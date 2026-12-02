using System;
using System.Windows.Input;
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
        private readonly IPlayerProfileService _profile;
        private readonly IOnlineLeaderboardService _onlineLeaderboard;

        private string _currentTheme = "dark";
        private string _currentLanguage = "ru";
        private string _currentControlScheme = GameConfig.ControlSchemeTouch;
        private string _callsignInput = string.Empty;
        private string _callsignStatusText = string.Empty;
        private Color _callsignStatusColor = Color.FromHex("#238636");
        private bool _isSavingCallsign;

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

        public PillVisual DarkThemePill => BuildPillVisual(IsDarkTheme);
        public PillVisual LightThemePill => BuildPillVisual(IsLightTheme);
        public PillVisual SystemThemePill => BuildPillVisual(IsSystemTheme);
        public PillVisual RussianPill => BuildPillVisual(IsRussianLanguage);
        public PillVisual EnglishPill => BuildPillVisual(IsEnglishLanguage);
        public PillVisual TouchControlPill => BuildPillVisual(IsTouchControl);
        public PillVisual ButtonsControlPill => BuildPillVisual(IsButtonsControl);

        public string CallsignInput
        {
            get => _callsignInput;
            set
            {
                if (SetProperty(ref _callsignInput, value))
                {
                    CallsignStatusText = string.Empty;
                }
            }
        }

        public string CallsignStatusText
        {
            get => _callsignStatusText;
            private set
            {
                if (SetProperty(ref _callsignStatusText, value))
                {
                    OnPropertyChanged(nameof(HasCallsignStatus));
                }
            }
        }

        public bool HasCallsignStatus => !string.IsNullOrWhiteSpace(CallsignStatusText);

        public Color CallsignStatusColor
        {
            get => _callsignStatusColor;
            private set => SetProperty(ref _callsignStatusColor, value);
        }

        public bool IsSavingCallsign
        {
            get => _isSavingCallsign;
            private set
            {
                if (SetProperty(ref _isSavingCallsign, value))
                {
                    OnPropertyChanged(nameof(CanSaveCallsign));
                }
            }
        }

        public bool CanSaveCallsign => !IsSavingCallsign;

        public event Action RequestClose;

        public ICommand SelectThemeCommand { get; }
        public ICommand SelectLanguageCommand { get; }
        public ICommand SelectControlSchemeCommand { get; }
        public ICommand SaveCallsignCommand { get; }
        public ICommand CloseCommand { get; }

        public SettingsViewModel() : this(
            App.GetService<IThemeService>(),
            App.GetService<ILocalizationService>(),
            App.GetService<IPlayerProfileService>(),
            App.GetService<IOnlineLeaderboardService>())
        {
        }

        public SettingsViewModel(
            IThemeService themeService,
            ILocalizationService localizationService,
            IPlayerProfileService profile = null,
            IOnlineLeaderboardService onlineLeaderboard = null)
        {
            _themeService = themeService;
            _localizationService = localizationService;
            _profile = profile;
            _onlineLeaderboard = onlineLeaderboard;

            LoadPreferences();
            UpdateLocalizedTitle();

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
            SaveCallsignCommand = new Command(async () => await SaveCallsignAsync());
            CloseCommand = new Command(() =>
            {
                SaveCallsignSilentlyIfValid();
                if (_localizationService != null)
                {
                    _localizationService.LanguageChanged -= OnLanguageChanged;
                }
                if (_themeService != null)
                {
                    _themeService.ThemeChanged -= OnThemeChanged;
                }
                RequestClose?.Invoke();
            });
        }

        public async System.Threading.Tasks.Task SaveCallsignAsync()
        {
            if (IsSavingCallsign) return;

            string normalized = PlayerProfileService.NormalizeCallsign(CallsignInput);
            if (normalized.Length < 2)
            {
                CallsignStatusColor = Color.FromHex("#DA3633");
                CallsignStatusText = _localizationService?.GetString("Settings_CallsignTooShort") ?? "Минимум 2 символа";
                return;
            }

            IsSavingCallsign = true;
            try
            {
                _callsignInput = normalized;
                OnPropertyChanged(nameof(CallsignInput));
                _profile?.SetCallsign(normalized);

                bool synced = false;
                if (_onlineLeaderboard != null)
                {
                    synced = await _onlineLeaderboard.UpdatePlayerNameAsync(normalized);
                }

                CallsignStatusColor = Color.FromHex("#238636");
                CallsignStatusText = synced
                    ? (_localizationService?.GetString("Settings_CallsignSavedOnline") ?? "Позывной сохранён и обновлён в сети")
                    : (_localizationService?.GetString("Settings_CallsignSavedLocal") ?? "Позывной сохранён");
            }
            finally
            {
                IsSavingCallsign = false;
            }
        }

        private void SaveCallsignSilentlyIfValid()
        {
            if (_profile == null) return;
            string normalized = PlayerProfileService.NormalizeCallsign(CallsignInput);
            if (normalized.Length >= 2 && !string.Equals(normalized, _profile.PlayerCallsign, StringComparison.Ordinal))
            {
                _profile.SetCallsign(normalized);
                _ = _onlineLeaderboard?.UpdatePlayerNameAsync(normalized);
            }
        }

        private void SelectTheme(string themeKey)
        {
            if (string.IsNullOrWhiteSpace(themeKey) || _currentTheme == themeKey)
            {
                return;
            }

            _currentTheme = themeKey;
            _themeService?.SetTheme(themeKey);
            NotifyThemeFlags();
        }

        private void SelectLanguage(string langKey)
        {
            if (string.IsNullOrWhiteSpace(langKey) || _currentLanguage == langKey)
            {
                return;
            }

            _currentLanguage = langKey;
            _localizationService?.SetLanguage(langKey);
            NotifyLanguageFlags();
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
            UpdateLocalizedTitle();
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
            _callsignInput = _profile?.PlayerCallsign ?? string.Empty;
            OnPropertyChanged(nameof(CallsignInput));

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
            OnPropertyChanged(nameof(IsRussianLanguage));
            OnPropertyChanged(nameof(IsEnglishLanguage));
            OnPropertyChanged(nameof(RussianPill));
            OnPropertyChanged(nameof(EnglishPill));
        }

        private void NotifyControlFlags()
        {
            OnPropertyChanged(nameof(IsTouchControl));
            OnPropertyChanged(nameof(IsButtonsControl));
            OnPropertyChanged(nameof(TouchControlPill));
            OnPropertyChanged(nameof(ButtonsControlPill));
        }
    }
}
