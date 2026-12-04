using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Input;
using SpaceInvaders.Controls;
using SpaceInvaders.Models;
using SpaceInvaders.Services;
using Xamarin.Essentials;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Модель представления настроек (модальное окно): тема, язык и схема управления
    public class SettingsViewModel : BaseViewModel
    {
        private readonly IThemeService _themeService;
        private readonly ILocalizationService _localizationService;

        private string _currentTheme = "dark";
        private string _currentLanguage = "ru";
        private string _currentControlScheme = GameConfig.ControlSchemeTouch;
        private double _musicVolumeSlider;
        private int _musicVolumePercent;
        private bool _clickSoundsEnabled;
        private List<ClickSoundPack> _clickPacks = new List<ClickSoundPack>();
        private ClickSoundPack _appliedClickPack;
        private string _selectedClickPackTitle;
        private string _clickPackStatus;
        private bool _loadingClickPacks;
        private bool _clickPacksRequested;

        public sealed class PillVisual
        {
            public Color Background { get; }
            public Color Border { get; }
            public Color Text { get; }

            public PillVisual(Color background, Color border, Color text)
            {
                Background = background;
                Border = border;
                Text = text;
            }

            public static PillVisual Build(bool isSelected, IThemeService themeService)
            {
                if (isSelected)
                {
                    return new PillVisual(
                        Color.FromHex("#1F6FEB"),
                        Color.FromHex("#58A6FF"),
                        Color.White);
                }

                if (IsDarkEffectiveTheme(themeService))
                {
                    return new PillVisual(
                        GetThemeColor("DarkPillFill", "#1A2230"),
                        GetThemeColor("DarkBorderColor", "#2A3447"),
                        GetThemeColor("DarkSecondaryTextColor", "#9CA3AF"));
                }

                return new PillVisual(
                    GetThemeColor("LightPillFill", "#EEF3F8"),
                    GetThemeColor("LightBorderColor", "#D0D7DE"),
                    GetThemeColor("LightSecondaryTextColor", "#57606A"));
            }

            private static bool IsDarkEffectiveTheme(IThemeService themeService)
            {
                string theme = themeService?.CurrentTheme ?? "dark";
                if (theme == "light") return false;
                if (theme == "dark") return true;
                return Application.Current == null || Application.Current.RequestedTheme != OSAppTheme.Light;
            }
        }

        public bool IsDarkTheme => _currentTheme == "dark";
        public bool IsLightTheme => _currentTheme == "light";
        public bool IsSystemTheme => _currentTheme == "system";

        public bool IsRussianLanguage => _currentLanguage != "en";
        public bool IsEnglishLanguage => _currentLanguage == "en";

        public bool IsTouchControl => _currentControlScheme != GameConfig.ControlSchemeButtons;
        public bool IsButtonsControl => _currentControlScheme == GameConfig.ControlSchemeButtons;

        public string SelectedThemeKey
        {
            get => _currentTheme;
            set => SelectTheme(value);
        }

        public string SelectedLanguageKey
        {
            get => _currentLanguage == "en" ? "en" : "ru";
            set => SelectLanguage(value);
        }

        public string SelectedControlSchemeKey
        {
            get => _currentControlScheme == GameConfig.ControlSchemeButtons
                ? GameConfig.ControlSchemeButtons
                : GameConfig.ControlSchemeTouch;
            set => SelectControlScheme(value);
        }

        // Ползунок громкости музыки: 0–100 процентов, шаг 5 %, громкость считается по кривой в MusicSettings
        public double MusicVolumeSlider
        {
            get => _musicVolumeSlider;
            set
            {
                double clamped = value < 0d
                    ? 0d
                    : (value > MusicSettings.SliderMaximum ? MusicSettings.SliderMaximum : value);

                if (Math.Abs(_musicVolumeSlider - clamped) < 0.001d)
                {
                    return;
                }

                _musicVolumeSlider = clamped;
                int percent = MusicSettings.SnapToStep(MusicSettings.FromSliderValue(clamped));
                if (percent != _musicVolumePercent)
                {
                    _musicVolumePercent = percent;
                    MusicSettings.VolumePercent = percent;
                    App.GetService<IMusicService>()?.ApplyVolume(percent);
                    VibrateOnStep();
                    OnPropertyChanged(nameof(MusicVolumeLabel));
                }

                // Прижимаем ползунок к ступеньке, иначе палец «висит» между делениями
                double snappedSlider = MusicSettings.ToSliderValue(_musicVolumePercent);
                if (Math.Abs(_musicVolumeSlider - snappedSlider) > 0.001d)
                {
                    _musicVolumeSlider = snappedSlider;
                    OnPropertyChanged(nameof(MusicVolumeSlider));
                }
                else
                {
                    OnPropertyChanged(nameof(MusicVolumeSlider));
                }
            }
        }

        // Короткий отклик на каждое деление, чтобы шаг чувствовался рукой, а не только на слух
        private static void VibrateOnStep()
        {
            try
            {
                HapticFeedback.Perform(HapticFeedbackType.Click);
            }
            catch (Exception)
            {
                // На платформах без вибромотора и в тестовом хосте шаг просто остаётся без отклика
            }
        }

        public string MusicVolumeLabel =>
            string.Format(
                System.Globalization.CultureInfo.InvariantCulture,
                Loc("Settings_MusicVolumeFormat", "{0} %"),
                _musicVolumePercent);

        // Тумблер «Звук нажатий»: при выключении сам тумблер ещё щёлкает, при включении — тоже
        public bool ClickSoundsEnabled
        {
            get => _clickSoundsEnabled;
            set
            {
                if (_clickSoundsEnabled == value)
                {
                    return;
                }

                bool wasEnabled = _clickSoundsEnabled;
                _clickSoundsEnabled = value;
                ClickSoundSettings.Enabled = value;

                if (wasEnabled && !value)
                {
                    ClickSounds.PlayEvenIfDisabled(ClickSoundKind.Select);
                }
                else if (value)
                {
                    ClickSounds.Play(ClickSoundKind.Select);
                }

                OnPropertyChanged(nameof(ClickSoundsEnabled));
            }
        }

        public IList<SegmentedTabItem> ThemeTabs { get; private set; }
        public IList<SegmentedTabItem> LanguageTabs { get; private set; }
        public IList<SegmentedTabItem> ControlSchemeTabs { get; private set; }

        // Наборы звука нажатия: встроенный всегда, скачанные добавляются после загрузки каталога
        public List<string> ClickPackTitles { get; private set; } = new List<string>();

        public string SelectedClickPackTitle
        {
            get => _selectedClickPackTitle;
            set
            {
                if (string.Equals(_selectedClickPackTitle, value, StringComparison.Ordinal))
                {
                    return;
                }

                _selectedClickPackTitle = value;
                OnPropertyChanged(nameof(SelectedClickPackTitle));

                if (!_loadingClickPacks)
                {
                    _ = ApplySelectedClickPackAsync();
                }
            }
        }

        public string ClickPackStatus => _clickPackStatus;
        public bool HasClickPackStatus => !string.IsNullOrEmpty(_clickPackStatus);

        public PillVisual DarkThemePill => BuildPillVisual(IsDarkTheme);
        public PillVisual LightThemePill => BuildPillVisual(IsLightTheme);
        public PillVisual SystemThemePill => BuildPillVisual(IsSystemTheme);
        public PillVisual RussianPill => BuildPillVisual(IsRussianLanguage);
        public PillVisual EnglishPill => BuildPillVisual(IsEnglishLanguage);
        public PillVisual TouchControlPill => BuildPillVisual(IsTouchControl);
        public PillVisual ButtonsControlPill => BuildPillVisual(IsButtonsControl);

        public event Action RequestClose;

        public Func<Action, Task> AnimateThemeTransitionAsync { get; set; }
        public Func<Action, Task> AnimateLanguageTransitionAsync { get; set; }

        public ICommand SelectThemeCommand { get; }
        public ICommand SelectLanguageCommand { get; }
        public ICommand SelectControlSchemeCommand { get; }
        public ICommand CloseCommand { get; }

        public SettingsViewModel() : this(
            App.GetService<IThemeService>(),
            App.GetService<ILocalizationService>())
        {
        }

        public SettingsViewModel(IThemeService themeService, ILocalizationService localizationService)
        {
            _themeService = themeService;
            _localizationService = localizationService;

            LoadPreferences();
            RebuildTabLists();
            UpdateLocalizedTitle();
            InitMusicVolume();
            InitClickSounds();
            InitClickPacks();

            if (_localizationService != null)
            {
                _localizationService.LanguageChanged += OnLanguageChanged;
            }

            if (_themeService != null)
            {
                _themeService.ThemeChanged += OnThemeChanged;
            }

            SelectThemeCommand = new Command<string>(SelectTheme);
            SelectLanguageCommand = new Command<string>(SelectLanguage);
            SelectControlSchemeCommand = new Command<string>(SelectControlScheme);
            CloseCommand = new Command(() =>
            {
                Cleanup();
                RequestClose?.Invoke();
            });
        }

        public void Cleanup()
        {
            if (_localizationService != null)
            {
                _localizationService.LanguageChanged -= OnLanguageChanged;
            }
            if (_themeService != null)
            {
                _themeService.ThemeChanged -= OnThemeChanged;
            }
        }

        private void SelectTheme(string themeKey)
        {
            if (string.IsNullOrWhiteSpace(themeKey) || _currentTheme == themeKey)
            {
                return;
            }

            _currentTheme = themeKey;
            if (AnimateThemeTransitionAsync != null)
            {
                _ = AnimateThemeTransitionAsync.Invoke(() =>
                {
                    _themeService?.SetTheme(themeKey);
                    NotifyThemeFlags();
                });
            }
            else
            {
                _themeService?.SetTheme(themeKey);
                NotifyThemeFlags();
            }
        }

        private void SelectLanguage(string langKey)
        {
            if (string.IsNullOrWhiteSpace(langKey) || _currentLanguage == langKey)
            {
                return;
            }

            _currentLanguage = langKey;
            if (AnimateLanguageTransitionAsync != null)
            {
                _ = AnimateLanguageTransitionAsync.Invoke(() =>
                {
                    _localizationService?.SetLanguage(langKey);
                    NotifyLanguageFlags();
                });
            }
            else
            {
                _localizationService?.SetLanguage(langKey);
                NotifyLanguageFlags();
            }
        }

        private void SelectControlScheme(string scheme)
        {
            if (string.IsNullOrWhiteSpace(scheme) || _currentControlScheme == scheme)
            {
                return;
            }

            _currentControlScheme = scheme;
            SafeSetPreference(GameConfig.ControlSchemeKey, scheme);
            NotifyControlFlags();
        }

        private void OnLanguageChanged(string _)
        {
            RebuildTabLists();
            UpdateLocalizedTitle();
            OnPropertyChanged(nameof(MusicVolumeLabel));
            RebuildClickPackTitles();
            RestoreAppliedSelection();
        }

        private void InitMusicVolume()
        {
            _musicVolumePercent = MusicSettings.VolumePercent;
            _musicVolumeSlider = MusicSettings.ToSliderValue(_musicVolumePercent);
        }

        private void InitClickSounds()
        {
            _clickSoundsEnabled = ClickSoundSettings.Enabled;
        }

        // При открытии настроек сразу доступен встроенный набор, каталог с GitHub догружается
        private void InitClickPacks()
        {
            _clickPacks = new List<ClickSoundPack> { ClickSoundPack.CreateClassic() };
            RebuildClickPackTitles();

            string savedId = ClickSoundSettings.PackId;
            ClickSoundPack saved = _clickPacks.Find(pack => string.Equals(pack.Id, savedId, StringComparison.Ordinal));
            _appliedClickPack = saved ?? _clickPacks[0];
            RestoreAppliedSelection();
        }

        // Вызывается при появлении панели настроек: тянет манифест с GitHub без блокировки UI
        public async Task LoadClickPacksAsync()
        {
            if (_clickPacksRequested)
            {
                return;
            }

            _clickPacksRequested = true;
            try
            {
                IReadOnlyList<ClickSoundPack> catalog = await ClickSoundPackService.Shared.GetCatalogAsync().ConfigureAwait(true);
                if (catalog == null || catalog.Count == 0)
                {
                    return;
                }

                _clickPacks = new List<ClickSoundPack>(catalog);
                RebuildClickPackTitles();

                string savedId = ClickSoundSettings.PackId;
                ClickSoundPack saved = _clickPacks.Find(pack => string.Equals(pack.Id, savedId, StringComparison.Ordinal));
                RestoreAppliedSelection();

                // Ранее выбранный скачанный набор применяем сразу, файл берётся из кеша
                if (saved != null && !saved.IsBuiltIn)
                {
                    await ApplyClickPackAsync(saved, false).ConfigureAwait(true);
                }
            }
            catch (Exception)
            {
                // Без сети остаётся встроенный набор
            }
        }

        private void RebuildClickPackTitles()
        {
            string language = _localizationService?.CurrentLanguage ?? "ru";
            var titles = new List<string>(_clickPacks.Count);
            foreach (ClickSoundPack pack in _clickPacks)
            {
                titles.Add(pack.DisplayTitle(language));
            }

            ClickPackTitles = titles;
            OnPropertyChanged(nameof(ClickPackTitles));
        }

        private void RestoreAppliedSelection()
        {
            if (_appliedClickPack == null || ClickPackTitles.Count == 0)
            {
                return;
            }

            _loadingClickPacks = true;
            _selectedClickPackTitle = _appliedClickPack.DisplayTitle(_localizationService?.CurrentLanguage ?? "ru");
            OnPropertyChanged(nameof(SelectedClickPackTitle));
            _loadingClickPacks = false;
        }

        private async Task ApplySelectedClickPackAsync()
        {
            int index = ClickPackTitles.IndexOf(_selectedClickPackTitle);
            if (index < 0 || index >= _clickPacks.Count)
            {
                return;
            }

            await ApplyClickPackAsync(_clickPacks[index], true).ConfigureAwait(true);
        }

        private async Task ApplyClickPackAsync(ClickSoundPack pack, bool preview)
        {
            if (pack == null)
            {
                return;
            }

            if (pack.IsBuiltIn)
            {
                if (ClickSounds.ApplyPack(pack, null))
                {
                    CommitClickPack(pack);
                    PreviewClickPack(preview);
                }

                return;
            }

            SetClickPackStatus(Loc("Settings_ClickPackLoading", "Загружаю…"));
            bool applied;
            try
            {
                string path = await ClickSoundPackService.Shared.EnsureFileAsync(pack).ConfigureAwait(true);
                applied = ClickSounds.ApplyPack(pack, path);
            }
            catch (Exception)
            {
                applied = false;
            }

            if (applied)
            {
                CommitClickPack(pack);
                PreviewClickPack(preview);
                return;
            }

            SetClickPackStatus(Loc("Settings_ClickPackOffline", "Нет сети — остался прежний звук"));
            RestoreAppliedSelection();
        }

        private void CommitClickPack(ClickSoundPack pack)
        {
            _appliedClickPack = pack;
            ClickSoundSettings.PackId = pack.Id;
            SetClickPackStatus(string.Empty);
            RestoreAppliedSelection();
        }

        private void PreviewClickPack(bool preview)
        {
            if (preview)
            {
                ClickSounds.PlayEvenIfDisabled(ClickSoundKind.Tap);
            }
        }

        private void SetClickPackStatus(string status)
        {
            _clickPackStatus = status ?? string.Empty;
            OnPropertyChanged(nameof(ClickPackStatus));
            OnPropertyChanged(nameof(HasClickPackStatus));
        }

        private void RebuildTabLists()
        {
            ThemeTabs = new List<SegmentedTabItem>
            {
                new SegmentedTabItem("dark", Loc("Settings_ThemeDark", "Тёмная")),
                new SegmentedTabItem("light", Loc("Settings_ThemeLight", "Светлая")),
                new SegmentedTabItem("system", Loc("Settings_ThemeAuto", "Системная"))
            };

            LanguageTabs = new List<SegmentedTabItem>
            {
                new SegmentedTabItem("ru", "Русский"),
                new SegmentedTabItem("en", "English")
            };

            ControlSchemeTabs = new List<SegmentedTabItem>
            {
                new SegmentedTabItem(GameConfig.ControlSchemeTouch, Loc("Settings_ControlTouch", "Касание")),
                new SegmentedTabItem(GameConfig.ControlSchemeButtons, Loc("Settings_ControlButtons", "Кнопки"))
            };

            OnPropertyChanged(nameof(ThemeTabs));
            OnPropertyChanged(nameof(LanguageTabs));
            OnPropertyChanged(nameof(ControlSchemeTabs));
        }

        private string Loc(string key, string fallback)
        {
            string value = _localizationService?.GetString(key);
            return string.IsNullOrEmpty(value) ? fallback : value;
        }

        private void OnThemeChanged(string themeKey)
        {
            if (!string.IsNullOrWhiteSpace(themeKey))
            {
                _currentTheme = themeKey.ToLowerInvariant();
            }
            NotifyThemeFlags();
        }

        private void UpdateLocalizedTitle()
        {
            Title = _localizationService?.GetString("Settings_Title") ?? "Настройки";
        }

        private void LoadPreferences()
        {
            _currentTheme = (_themeService?.CurrentTheme ?? SafeGetPreference("theme.mode", "dark")).ToLowerInvariant();
            _currentLanguage = (_localizationService?.CurrentLanguage ?? SafeGetPreference("language", "ru")).ToLowerInvariant();
            _currentControlScheme = SafeGetPreference(GameConfig.ControlSchemeKey, GameConfig.ControlSchemeTouch);

            NotifyThemeFlags();
            NotifyLanguageFlags();
            NotifyControlFlags();
        }

        private PillVisual BuildPillVisual(bool isSelected) =>
            PillVisual.Build(isSelected, _themeService);

        private static Color GetThemeColor(string resourceKey, string fallbackHex)
        {
            var resources = Application.Current?.Resources;
            if (resources != null && resources.TryGetValue(resourceKey, out var value) && value is Color color)
            {
                return color;
            }
            return Color.FromHex(fallbackHex);
        }

        private static string SafeGetPreference(string key, string defaultValue)
        {
            try
            {
                return Preferences.Get(key, defaultValue);
            }
            catch (NotImplementedException)
            {
                return defaultValue;
            }
        }

        private static void SafeSetPreference(string key, string value)
        {
            try
            {
                Preferences.Set(key, value);
            }
            catch (NotImplementedException)
            {
            }
        }

        private void NotifyThemeFlags()
        {
            OnPropertyChanged(nameof(SelectedThemeKey));
            OnPropertyChanged(nameof(IsDarkTheme));
            OnPropertyChanged(nameof(IsLightTheme));
            OnPropertyChanged(nameof(IsSystemTheme));
            OnPropertyChanged(nameof(DarkThemePill));
            OnPropertyChanged(nameof(LightThemePill));
            OnPropertyChanged(nameof(SystemThemePill));
            OnPropertyChanged(nameof(RussianPill));
            OnPropertyChanged(nameof(EnglishPill));
            OnPropertyChanged(nameof(TouchControlPill));
            OnPropertyChanged(nameof(ButtonsControlPill));
        }

        private void NotifyLanguageFlags()
        {
            OnPropertyChanged(nameof(SelectedLanguageKey));
            OnPropertyChanged(nameof(IsRussianLanguage));
            OnPropertyChanged(nameof(IsEnglishLanguage));
            OnPropertyChanged(nameof(RussianPill));
            OnPropertyChanged(nameof(EnglishPill));
        }

        private void NotifyControlFlags()
        {
            OnPropertyChanged(nameof(SelectedControlSchemeKey));
            OnPropertyChanged(nameof(IsTouchControl));
            OnPropertyChanged(nameof(IsButtonsControl));
            OnPropertyChanged(nameof(TouchControlPill));
            OnPropertyChanged(nameof(ButtonsControlPill));
        }
    }
}
