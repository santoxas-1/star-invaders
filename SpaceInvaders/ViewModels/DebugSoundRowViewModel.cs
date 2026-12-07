using System;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Input;
using SpaceInvaders.Services;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Строка настройки громкости одного звука/трека в дебаг-меню: ползунок, «−/+», ввод числа в дБ, тумблер и тест «▶»
    public sealed class DebugSoundRowViewModel : BaseViewModel
    {
        private const double SliderScaleMax = 1000.0;

        private readonly Action<DebugSoundRowViewModel> _onChanged;
        private readonly Action<DebugSoundRowViewModel> _onPreview;
        private readonly string _dbUnit;
        private readonly string _defaultStatusText;
        private readonly string _mutedStatusText;
        private readonly string _multiplierFormat;
        private readonly string _ceilingWarningText;
        private readonly string _promptHint;
        private readonly string _promptAccept;
        private readonly string _promptCancel;

        private double _offsetDb;
        private double _sliderValue;
        private bool _isSoundEnabled;
        private bool _isPlayingPreview;
        private bool _suppressCallbacks;

        public DebugSoundRowViewModel(
            GameSoundId soundId,
            string title,
            string description,
            string dbUnit,
            string defaultStatusText,
            string mutedStatusText,
            string multiplierFormat,
            string ceilingWarningText,
            string promptHint,
            string promptAccept,
            string promptCancel,
            Action<DebugSoundRowViewModel> onChanged,
            Action<DebugSoundRowViewModel> onPreview)
        {
            SoundId = soundId;
            IsMusic = DevSoundSettings.IsMusic(soundId);
            TitleText = title ?? string.Empty;
            DescriptionText = description ?? string.Empty;
            _dbUnit = string.IsNullOrEmpty(dbUnit) ? "дБ" : dbUnit;
            _defaultStatusText = defaultStatusText ?? "По умолчанию (0.0 дБ)";
            _mutedStatusText = mutedStatusText ?? "Отключён";
            _multiplierFormat = multiplierFormat ?? "Множитель: ×{0:0.00}";
            string ceilingTemplate = ceilingWarningText ?? "Потолок плеера (+{0:0.0} дБ): выше усилим при зашивке в код";
            double ceilingDb = DevSoundSettings.GetPlayerCeilingDb(soundId);
            _ceilingWarningText = ceilingTemplate.Contains("{0")
                ? string.Format(CultureInfo.InvariantCulture, ceilingTemplate, ceilingDb)
                : ceilingTemplate;
            _promptHint = promptHint ?? "Введите отклонение в дБ (от -24 до +12)";
            _promptAccept = promptAccept ?? "OK";
            _promptCancel = promptCancel ?? "Отмена";
            _onChanged = onChanged;
            _onPreview = onPreview;

            _offsetDb = DevSoundSettings.GetOffsetDb(soundId);
            _sliderValue = DbToSlider(_offsetDb);
            _isSoundEnabled = DevSoundSettings.GetEnabled(soundId);

            DecreaseCommand = new Command(() => ApplyExternalDb(_offsetDb - DevSoundSettings.StepDb));
            IncreaseCommand = new Command(() => ApplyExternalDb(_offsetDb + DevSoundSettings.StepDb));
            EditCommand = new Command(async () => await EditDbAsync());
            PreviewCommand = new Command(() => _onPreview?.Invoke(this));
        }

        public GameSoundId SoundId { get; }
        public bool IsMusic { get; }
        public string TitleText { get; }
        public string DescriptionText { get; }
        public string CeilingWarningText => _ceilingWarningText;

        public double OffsetDb => _offsetDb;

        public double SliderValue
        {
            get => _sliderValue;
            set
            {
                double clamped = value < 0 ? 0 : (value > SliderScaleMax ? SliderScaleMax : value);
                if (Math.Abs(_sliderValue - clamped) < 0.001) return;

                _sliderValue = clamped;
                OnPropertyChanged();

                if (_suppressCallbacks) return;

                double rawDb = DevSoundSettings.MinDb +
                    (clamped / SliderScaleMax) * (DevSoundSettings.MaxDb - DevSoundSettings.MinDb);
                double snapped = DevSoundSettings.SnapToStep(rawDb);
                if (Math.Abs(_offsetDb - snapped) >= 0.01)
                {
                    _offsetDb = snapped;
                    NotifyDbChanged();
                    _onChanged?.Invoke(this);
                }
            }
        }

        public bool IsSoundEnabled
        {
            get => _isSoundEnabled;
            set
            {
                if (_isSoundEnabled == value) return;
                _isSoundEnabled = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(CardOpacity));
                OnPropertyChanged(nameof(EffectiveInfoText));
                OnPropertyChanged(nameof(IsWarningVisible));

                if (!_suppressCallbacks)
                {
                    _onChanged?.Invoke(this);
                }
            }
        }

        public bool IsPlayingPreview
        {
            get => _isPlayingPreview;
            set
            {
                if (_isPlayingPreview == value) return;
                _isPlayingPreview = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(PreviewButtonText));
            }
        }

        public string PreviewButtonText => _isPlayingPreview ? "■" : "▶";
        public double CardOpacity => _isSoundEnabled ? 1.0 : 0.65;

        public string DbValueText
        {
            get
            {
                if (_offsetDb > 0.04)
                {
                    return string.Format(CultureInfo.InvariantCulture, "+{0:0.0} {1}", _offsetDb, _dbUnit);
                }

                if (_offsetDb < -0.04)
                {
                    return string.Format(CultureInfo.InvariantCulture, "{0:0.0} {1}", _offsetDb, _dbUnit);
                }

                return string.Format(CultureInfo.InvariantCulture, "0.0 {0}", _dbUnit);
            }
        }

        public string EffectiveInfoText
        {
            get
            {
                if (!_isSoundEnabled)
                {
                    return _mutedStatusText;
                }

                if (Math.Abs(_offsetDb) < 0.05)
                {
                    return _defaultStatusText;
                }

                return string.Format(
                    CultureInfo.InvariantCulture,
                    _multiplierFormat,
                    DevSoundSettings.DbToLinear(_offsetDb));
            }
        }

        public bool IsWarningVisible =>
            !IsMusic &&
            _isSoundEnabled &&
            _offsetDb > DevSoundSettings.GetPlayerCeilingDb(SoundId) + 0.05;

        public ICommand DecreaseCommand { get; }
        public ICommand IncreaseCommand { get; }
        public ICommand EditCommand { get; }
        public ICommand PreviewCommand { get; }

        public void ApplyExternalDb(double db)
        {
            double normalized = DevSoundSettings.NormalizeDb(db);
            bool dbChanged = Math.Abs(_offsetDb - normalized) >= 0.01;
            _offsetDb = normalized;
            _suppressCallbacks = true;
            _sliderValue = DbToSlider(normalized);
            OnPropertyChanged(nameof(SliderValue));
            _suppressCallbacks = false;

            if (dbChanged)
            {
                NotifyDbChanged();
                _onChanged?.Invoke(this);
            }
        }

        public void RefreshFromSettings()
        {
            _suppressCallbacks = true;
            try
            {
                double db = DevSoundSettings.GetOffsetDb(SoundId);
                bool enabled = DevSoundSettings.GetEnabled(SoundId);
                _offsetDb = db;
                _sliderValue = DbToSlider(db);
                _isSoundEnabled = enabled;

                OnPropertyChanged(nameof(SliderValue));
                OnPropertyChanged(nameof(IsSoundEnabled));
                OnPropertyChanged(nameof(CardOpacity));
                NotifyDbChanged();
            }
            finally
            {
                _suppressCallbacks = false;
            }
        }

        private void NotifyDbChanged()
        {
            OnPropertyChanged(nameof(OffsetDb));
            OnPropertyChanged(nameof(DbValueText));
            OnPropertyChanged(nameof(EffectiveInfoText));
            OnPropertyChanged(nameof(IsWarningVisible));
        }

        private async Task EditDbAsync()
        {
            var page = Application.Current?.MainPage;
            if (page == null) return;

            string initial = _offsetDb.ToString("0.0", CultureInfo.InvariantCulture);
            string entered = await page.DisplayPromptAsync(
                TitleText,
                _promptHint,
                accept: _promptAccept,
                cancel: _promptCancel,
                initialValue: initial,
                keyboard: Keyboard.Text);

            if (string.IsNullOrWhiteSpace(entered)) return;

            string cleaned = entered.Trim().Replace(',', '.');
            if (double.TryParse(cleaned, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed))
            {
                ApplyExternalDb(parsed);
            }
        }

        private static double DbToSlider(double db)
        {
            double normalized = DevSoundSettings.NormalizeDb(db);
            double ratio = (normalized - DevSoundSettings.MinDb) / (DevSoundSettings.MaxDb - DevSoundSettings.MinDb);
            return Math.Max(0.0, Math.Min(SliderScaleMax, ratio * SliderScaleMax));
        }
    }
}
