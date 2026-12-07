using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Input;
using SpaceInvaders.Controls;
using SpaceInvaders.Models;
using SpaceInvaders.Services;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Карточка раздела на главном экране меню разработчика
    public class DebugCategoryItem
    {
        public string Title { get; set; }
        public string Note { get; set; }
        public ICommand Command { get; set; }
    }

    // Модель представления главного экрана меню разработчика (выбор категории отладки и канала обновлений)
    public partial class DebugMenuViewModel : BaseViewModel
    {
        private readonly ILocalizationService _localization;
        private readonly IThemeService _themeService;
        private readonly IPlayerProfileService _profile;
        private readonly IOnlineLeaderboardService _onlineService;
        private readonly IShopPreviewService _shopPreview;

        private string _callsignDraft = string.Empty;
        private string _callsignStatus = string.Empty;
        private bool _isCallsignBusy;
        private string _musicVolumeDraft = MusicSettings.DefaultVolumePercent.ToString();
        private string _musicVolumeStatus = string.Empty;
        private int _endlessWaveNumber = 1;
        private string _endlessSeedInput = "42";
        private string _endlessStatus = string.Empty;
        private WaveFormationType? _selectedFormation;
        private string _selectedTabKey = "ship";

        public IList<SegmentedTabItem> DebugTabs { get; private set; }
        public IList<SegmentedTabItem> UpdateChannelTabs { get; private set; }

        public string SelectedTabKey
        {
            get => _selectedTabKey;
            set
            {
                if (string.IsNullOrWhiteSpace(value) || string.Equals(_selectedTabKey, value, StringComparison.Ordinal))
                {
                    return;
                }

                _selectedTabKey = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsShipTabSelected));
                OnPropertyChanged(nameof(IsCheatsTabSelected));
                OnPropertyChanged(nameof(IsSoundsTabSelected));
                OnPropertyChanged(nameof(IsTutorialTabSelected));
                OnPropertyChanged(nameof(IsEndlessTabSelected));
                OnPropertyChanged(nameof(IsUpdatesTabSelected));
                OnPropertyChanged(nameof(IsProfileTabSelected));
                OnPropertyChanged(nameof(IsShopTabSelected));
            }
        }

        public bool IsShipTabSelected => string.Equals(_selectedTabKey, "ship", StringComparison.Ordinal);
        public bool IsCheatsTabSelected => string.Equals(_selectedTabKey, "cheats", StringComparison.Ordinal);
        public bool IsSoundsTabSelected => string.Equals(_selectedTabKey, "sounds", StringComparison.Ordinal);
        public bool IsTutorialTabSelected => string.Equals(_selectedTabKey, "tutorial", StringComparison.Ordinal);
        public bool IsEndlessTabSelected => string.Equals(_selectedTabKey, "endless", StringComparison.Ordinal);
        public bool IsUpdatesTabSelected => string.Equals(_selectedTabKey, "updates", StringComparison.Ordinal);
        public bool IsProfileTabSelected => string.Equals(_selectedTabKey, "profile", StringComparison.Ordinal);
        public bool IsShopTabSelected => string.Equals(_selectedTabKey, "shop", StringComparison.Ordinal);

        public string SelectedUpdateChannelKey
        {
            get => IsDeveloperChannel ? "dev" : "stable";
            set => SelectUpdateChannel(value);
        }

        public bool IsDebugEnabled => DebugSettings.Enabled;
        public bool IsDebugDisabled => !DebugSettings.Enabled;

        public bool IsStableChannel => DebugSettings.UpdateChannel == UpdateChannel.Stable;
        public bool IsDeveloperChannel => DebugSettings.UpdateChannel == UpdateChannel.Developer;

        public SettingsViewModel.PillVisual StableChannelPill =>
            SettingsViewModel.PillVisual.Build(IsStableChannel, _themeService);

        public SettingsViewModel.PillVisual DeveloperChannelPill =>
            SettingsViewModel.PillVisual.Build(IsDeveloperChannel, _themeService);

        public string UpdateChannelNote => IsDeveloperChannel
            ? Loc("Debug_UpdateChannelDevNote", "Получать все сборки из GitHub Releases, включая подрелизы 0.60x и 0.70x")
            : Loc("Debug_UpdateChannelStableNote", "Получать только крупные стабильные вехи (v0.7, v0.8, v0.9, v1.0)");

        public string CallsignDraft
        {
            get => _callsignDraft;
            set
            {
                if (SetProperty(ref _callsignDraft, value))
                {
                    CallsignStatus = string.Empty;
                }
            }
        }

        public string CallsignStatus
        {
            get => _callsignStatus;
            private set
            {
                if (SetProperty(ref _callsignStatus, value))
                {
                    OnPropertyChanged(nameof(HasCallsignStatus));
                }
            }
        }

        public bool HasCallsignStatus => !string.IsNullOrWhiteSpace(CallsignStatus);

        public string CallsignLimitInfo => string.Format(
            Loc("Debug_CallsignChangesFormat", "Смен позывного использовано: {0} / {1}"),
            _profile?.CallsignChangesCount ?? 0,
            PlayerProfileService.MaxCallsignChanges);

        public string MusicVolumeDraft
        {
            get => _musicVolumeDraft;
            set
            {
                if (SetProperty(ref _musicVolumeDraft, value))
                {
                    MusicVolumeStatus = string.Empty;
                }
            }
        }

        public string MusicVolumeStatus
        {
            get => _musicVolumeStatus;
            private set
            {
                if (SetProperty(ref _musicVolumeStatus, value))
                {
                    OnPropertyChanged(nameof(HasMusicVolumeStatus));
                }
            }
        }

        public bool HasMusicVolumeStatus => !string.IsNullOrWhiteSpace(MusicVolumeStatus);

        public string MusicVolumeInfo => string.Format(
            Loc("Debug_MusicVolumeInfoFormat", "Сейчас: {0}%"),
            MusicSettings.VolumePercent);

        public int EndlessWaveNumber
        {
            get => _endlessWaveNumber;
            private set
            {
                if (SetProperty(ref _endlessWaveNumber, value))
                {
                    OnPropertyChanged(nameof(EndlessAiTierInfo));
                }
            }
        }

        public string EndlessAiTierInfo => string.Format(
            Loc("Debug_EndlessAiTierFormat", "Волна {0} • Уровень ИИ: {1}"),
            EndlessWaveNumber,
            EnemyAiCoordinator.GetAiTier(EndlessWaveNumber));

        public string EndlessSeedInput
        {
            get => _endlessSeedInput;
            set
            {
                if (SetProperty(ref _endlessSeedInput, value))
                {
                    EndlessStatus = string.Empty;
                }
            }
        }

        public string EndlessStatus
        {
            get => _endlessStatus;
            private set
            {
                if (SetProperty(ref _endlessStatus, value))
                {
                    OnPropertyChanged(nameof(HasEndlessStatus));
                }
            }
        }

        public bool HasEndlessStatus => !string.IsNullOrWhiteSpace(EndlessStatus);

        public SettingsViewModel.PillVisual AutoFormationPill =>
            SettingsViewModel.PillVisual.Build(!_selectedFormation.HasValue, _themeService);

        public SettingsViewModel.PillVisual LineFormationPill =>
            SettingsViewModel.PillVisual.Build(_selectedFormation == WaveFormationType.Line, _themeService);

        public SettingsViewModel.PillVisual VeeWedgeFormationPill =>
            SettingsViewModel.PillVisual.Build(_selectedFormation == WaveFormationType.VeeWedge, _themeService);

        public SettingsViewModel.PillVisual FlankPincerFormationPill =>
            SettingsViewModel.PillVisual.Build(_selectedFormation == WaveFormationType.FlankPincer, _themeService);

        public SettingsViewModel.PillVisual EscortDiamondFormationPill =>
            SettingsViewModel.PillVisual.Build(_selectedFormation == WaveFormationType.EscortDiamond, _themeService);

        public SettingsViewModel.PillVisual StaggeredEchelonFormationPill =>
            SettingsViewModel.PillVisual.Build(_selectedFormation == WaveFormationType.StaggeredEchelon, _themeService);

        public List<DebugCategoryItem> Categories { get; private set; } = new List<DebugCategoryItem>();

        public ICommand BackCommand { get; }
        public ICommand OpenTutorialCommand { get; }
        public ICommand SelectUpdateChannelCommand { get; }
        public ICommand ApplyCallsignCommand { get; }
        public ICommand ApplyMusicVolumeCommand { get; }
        public ICommand ResetCallsignLimitCommand { get; }
        public ICommand StepEndlessWaveCommand { get; }
        public ICommand SetEndlessWavePresetCommand { get; }
        public ICommand SelectFormationCommand { get; }
        public ICommand RandomSeedCommand { get; }
        public ICommand LaunchEndlessWaveCommand { get; }
        public ICommand LaunchSectorDebugCommand { get; }

        public event Action RequestBack;
        public event Action RequestOpenTutorial;
        public event Action RequestOpenShop;
        public event Action<int, ulong, WaveFormationType?> RequestLaunchEndlessWave;
        public event Action<EndlessDebugMode, int, int, ulong> RequestLaunchSectorDebug;

        public DebugMenuViewModel() : this(
            App.GetService<ILocalizationService>(),
            App.GetService<IThemeService>(),
            App.GetService<IPlayerProfileService>(),
            App.GetService<IOnlineLeaderboardService>(),
            App.GetService<IShopPreviewService>())
        {
        }

        public DebugMenuViewModel(
            ILocalizationService localization,
            IThemeService themeService = null,
            IPlayerProfileService profile = null,
            IOnlineLeaderboardService onlineService = null,
            IShopPreviewService shopPreview = null)
        {
            _localization = localization;
            _themeService = themeService;
            _profile = profile;
            _onlineService = onlineService;
            _shopPreview = shopPreview ?? new ShopPreviewService();
            if (_localization != null)
            {
                _localization.LanguageChanged += OnLanguageChanged;
            }
            if (_themeService != null)
            {
                _themeService.ThemeChanged += OnThemeChanged;
            }
            _shopPreview.StateChanged += NotifyShopPreviewChanged;

            BackCommand = new Command(() =>
            {
                RestoreMusicAfterPreview();
                RequestBack?.Invoke();
            });
            OpenTutorialCommand = new Command(() =>
            {
                RestoreMusicAfterPreview();
                RequestOpenTutorial?.Invoke();
            });
            SelectUpdateChannelCommand = new Command<string>(SelectUpdateChannel);
            ApplyCallsignCommand = new Command(async () => await ApplyCallsignAsync());
            ApplyMusicVolumeCommand = new Command(ApplyMusicVolume);
            ResetCallsignLimitCommand = new Command(ResetCallsignLimit);
            StepEndlessWaveCommand = new Command<string>(StepEndlessWave);
            SetEndlessWavePresetCommand = new Command<string>(SetEndlessWavePreset);
            SelectFormationCommand = new Command<string>(SelectFormation);
            RandomSeedCommand = new Command(GenerateRandomSeed);
            LaunchEndlessWaveCommand = new Command(LaunchEndlessWave);
            LaunchSectorDebugCommand = new Command<string>(LaunchSectorDebug);

            _musicVolumeDraft = MusicSettings.VolumePercent.ToString();
            _callsignDraft = _profile?.PlayerCallsign ?? string.Empty;
            RebuildTabs();
            RebuildCategories();
            InitializeDevSettings();
            InitializeSoundSettings();
        }

        public void Unsubscribe()
        {
            if (_localization != null)
            {
                _localization.LanguageChanged -= OnLanguageChanged;
            }
            if (_themeService != null)
            {
                _themeService.ThemeChanged -= OnThemeChanged;
            }
            if (_shopPreview != null)
            {
                _shopPreview.StateChanged -= NotifyShopPreviewChanged;
            }
        }

        // Обновляет видимость списка и локализованные подписи при возврате на экран
        public void RefreshDebugState()
        {
            RebuildTabs();
            RebuildCategories();
            _callsignDraft = _profile?.PlayerCallsign ?? string.Empty;
            OnPropertyChanged(nameof(CallsignDraft));
            OnPropertyChanged(nameof(CallsignLimitInfo));
            OnPropertyChanged(nameof(MusicVolumeInfo));
            OnPropertyChanged(nameof(IsDebugEnabled));
            OnPropertyChanged(nameof(IsDebugDisabled));
            NotifyChannelChanged();
            RefreshDevSettings();
            RefreshSoundRows();
            NotifyShopPreviewChanged();
        }

        // Принудительно меняет позывной в режиме разработчика (в обход лимита) и синхронизирует с сетью
        public async Task ApplyCallsignAsync()
        {
            if (_isCallsignBusy) return;

            string normalized = PlayerProfileService.NormalizeCallsign(CallsignDraft);
            if (normalized.Length < 2)
            {
                CallsignStatus = Loc("Settings_CallsignTooShort", "Минимум 2 символа");
                return;
            }

            _isCallsignBusy = true;
            try
            {
                _profile?.ForceSetCallsign(normalized);
                _callsignDraft = normalized;
                OnPropertyChanged(nameof(CallsignDraft));
                OnPropertyChanged(nameof(CallsignLimitInfo));

                bool synced = _onlineService != null && await _onlineService.UpdatePlayerNameAsync(normalized);
                CallsignStatus = synced
                    ? Loc("Settings_CallsignSavedOnline", "Позывной сохранён и обновлён в сети")
                    : Loc("Settings_CallsignSavedLocal", "Позывной сохранён");
            }
            finally
            {
                _isCallsignBusy = false;
            }
        }

        public void ResetCallsignLimit()
        {
            _profile?.ResetCallsignChanges();
            OnPropertyChanged(nameof(CallsignLimitInfo));
            CallsignStatus = Loc("Debug_CallsignLimitReset", "Лимит смены позывного сброшен");
        }

        // Применяет введённую громкость музыки сразу и запоминает её для следующих запусков
        public void ApplyMusicVolume()
        {
            if (!MusicSettings.TryParsePercent(MusicVolumeDraft, out int percent))
            {
                MusicVolumeDraft = MusicSettings.VolumePercent.ToString();
                MusicVolumeStatus = Loc("Debug_MusicVolumeInvalid", "Введите целое число от 0 до 100");
                return;
            }

            MusicSettings.VolumePercent = percent;
            App.GetService<IMusicService>()?.ApplyVolume(percent);
            OnPropertyChanged(nameof(MusicVolumeInfo));
            MusicVolumeStatus = string.Format(
                Loc("Debug_MusicVolumeApplied", "Громкость музыки: {0}%"),
                percent);
        }

        private void SelectUpdateChannel(string channelKey)
        {
            var next = string.Equals(channelKey, "dev", StringComparison.OrdinalIgnoreCase)
                ? UpdateChannel.Developer
                : UpdateChannel.Stable;

            DebugSettings.UpdateChannel = next;
            NotifyChannelChanged();
        }

        private void OnLanguageChanged(string _)
        {
            RebuildTabs();
            RebuildCategories();
            NotifyChannelChanged();
            OnPropertyChanged(nameof(CallsignLimitInfo));
            OnPropertyChanged(nameof(MusicVolumeInfo));
            OnPropertyChanged(nameof(EndlessAiTierInfo));
            RefreshDevLocalization();
            RebuildSoundRows();
            NotifyShopPreviewChanged();
        }

        private void RebuildTabs()
        {
            DebugTabs = new List<SegmentedTabItem>
            {
                new SegmentedTabItem("ship", Loc("Debug_TabShip", "Корабль")),
                new SegmentedTabItem("cheats", Loc("Debug_TabCheats", "Читы")),
                new SegmentedTabItem("shop", Loc("Debug_TabShop", "Магазин")),
                new SegmentedTabItem("sounds", Loc("Debug_TabSounds", "Звуки")),
                new SegmentedTabItem("tutorial", Loc("Debug_TabTutorial", "Обучение")),
                new SegmentedTabItem("endless", Loc("Debug_TabWaves", "Волны")),
                new SegmentedTabItem("updates", Loc("Debug_TabUpdates", "Обновления")),
                new SegmentedTabItem("profile", Loc("Debug_TabProfile", "Профиль"))
            };

            UpdateChannelTabs = new List<SegmentedTabItem>
            {
                new SegmentedTabItem("stable", Loc("Debug_UpdateChannelStable", "Стабильный")),
                new SegmentedTabItem("dev", Loc("Debug_UpdateChannelDev", "Разработчик"))
            };

            OnPropertyChanged(nameof(DebugTabs));
            OnPropertyChanged(nameof(UpdateChannelTabs));
        }

        private void OnThemeChanged(string _)
        {
            OnPropertyChanged(nameof(StableChannelPill));
            OnPropertyChanged(nameof(DeveloperChannelPill));
            NotifyFormationChanged();
            NotifyShipVisuals();
        }

        private void StepEndlessWave(string deltaText)
        {
            if (!int.TryParse(deltaText, out int delta)) return;
            EndlessWaveNumber = Math.Max(1, Math.Min(99, EndlessWaveNumber + delta));
        }

        private void SetEndlessWavePreset(string waveText)
        {
            if (!int.TryParse(waveText, out int wave)) return;
            EndlessWaveNumber = Math.Max(1, Math.Min(99, wave));
        }

        private void SelectFormation(string key)
        {
            switch (key)
            {
                case "line":
                    _selectedFormation = WaveFormationType.Line;
                    break;
                case "vee":
                    _selectedFormation = WaveFormationType.VeeWedge;
                    break;
                case "flank":
                    _selectedFormation = WaveFormationType.FlankPincer;
                    break;
                case "escort":
                    _selectedFormation = WaveFormationType.EscortDiamond;
                    break;
                case "echelon":
                    _selectedFormation = WaveFormationType.StaggeredEchelon;
                    break;
                default:
                    _selectedFormation = null;
                    break;
            }

            NotifyFormationChanged();
        }

        private void GenerateRandomSeed()
        {
            EndlessSeedInput = DeterministicRng.CreateDefaultSeed().ToString();
        }

        public void LaunchEndlessWave()
        {
            if (!TryParseEndlessSeed(out ulong seed))
            {
                return;
            }

            RestoreMusicAfterPreview();
            EndlessStatus = string.Empty;
            RequestLaunchEndlessWave?.Invoke(EndlessWaveNumber, seed, _selectedFormation);
        }

        public void LaunchSectorDebug(string presetKey)
        {
            if (!TryParseEndlessSeed(out ulong seed))
            {
                return;
            }

            RestoreMusicAfterPreview();
            EndlessStatus = string.Empty;
            switch (presetKey)
            {
                case "boss5":
                    RequestLaunchSectorDebug?.Invoke(EndlessDebugMode.BossLayer, Models.SectorMapGraph.LayersPerZone, 0, seed);
                    break;
                case "boss10":
                    RequestLaunchSectorDebug?.Invoke(EndlessDebugMode.BossLayer, Models.SectorMapGraph.LayersPerZone * 2, 0, seed);
                    break;
                case "boss15":
                    RequestLaunchSectorDebug?.Invoke(EndlessDebugMode.BossLayer, Models.SectorMapGraph.LayersPerZone * 3, 0, seed);
                    break;
                case "boss20":
                    RequestLaunchSectorDebug?.Invoke(EndlessDebugMode.BossLayer, Models.SectorMapGraph.DefaultLayersCount, 0, seed);
                    break;
                case "loop2":
                    RequestLaunchSectorDebug?.Invoke(EndlessDebugMode.OpenMap, 1, 1, seed);
                    break;
                default:
                    RequestLaunchSectorDebug?.Invoke(EndlessDebugMode.OpenMap, 1, 0, seed);
                    break;
            }
        }

        private bool TryParseEndlessSeed(out ulong seed)
        {
            string trimmed = (EndlessSeedInput ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(trimmed))
            {
                seed = DeterministicRng.CreateDefaultSeed();
                EndlessSeedInput = seed.ToString();
                return true;
            }

            if (!ulong.TryParse(trimmed, out seed))
            {
                EndlessStatus = Loc("Debug_EndlessInvalidSeed", "Введите целое неотрицательное число для seed");
                return false;
            }

            return true;
        }

        private void NotifyFormationChanged()
        {
            OnPropertyChanged(nameof(AutoFormationPill));
            OnPropertyChanged(nameof(LineFormationPill));
            OnPropertyChanged(nameof(VeeWedgeFormationPill));
            OnPropertyChanged(nameof(FlankPincerFormationPill));
            OnPropertyChanged(nameof(EscortDiamondFormationPill));
            OnPropertyChanged(nameof(StaggeredEchelonFormationPill));
        }

        private void NotifyChannelChanged()
        {
            OnPropertyChanged(nameof(SelectedUpdateChannelKey));
            OnPropertyChanged(nameof(IsStableChannel));
            OnPropertyChanged(nameof(IsDeveloperChannel));
            OnPropertyChanged(nameof(StableChannelPill));
            OnPropertyChanged(nameof(DeveloperChannelPill));
            OnPropertyChanged(nameof(UpdateChannelNote));
        }

        private void RebuildCategories()
        {
            Title = Loc("Debug_Title", "Меню разработчика");
            Categories = new List<DebugCategoryItem>
            {
                new DebugCategoryItem
                {
                    Title = Loc("Debug_CatTutorialTitle", "Обучение"),
                    Note = Loc("Debug_CatTutorialNote", "Слайды сюжета, шаги 1–3, босс, финал и сброс"),
                    Command = OpenTutorialCommand
                }
            };
            OnPropertyChanged(nameof(Categories));
        }

        private string Loc(string key, string fallback)
        {
            string value = _localization?.GetString(key);
            return string.IsNullOrEmpty(value) ? fallback : value;
        }
    }
}
