using System;
using System.Collections.Generic;
using System.Windows.Input;
using SpaceInvaders.Services;
using Xamarin.Essentials;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Модель представления настроек (модальное окно) с поддержкой тем, расписания и языка
    public class SettingsViewModel : BaseViewModel
    {
        private readonly IThemeService _themeService;
        private readonly ILocalizationService _localizationService;

        // Списки параметров для выбора
        private List<string> _themeOptions;
        public List<string> ThemeOptions
        {
            get => _themeOptions;
            private set => SetProperty(ref _themeOptions, value);
        }

        public List<string> LanguageOptions { get; } = new List<string> { "Русский", "English" };

        private List<string> _difficultyOptions;
        public List<string> DifficultyOptions
        {
            get => _difficultyOptions;
            private set => SetProperty(ref _difficultyOptions, value);
        }

        // Выбранная тема оформления
        private int _selectedThemeIndex = 0;
        public int SelectedThemeIndex
        {
            get => _selectedThemeIndex;
            set
            {
                if (SetProperty(ref _selectedThemeIndex, value))
                {
                    string themeKey = value == 1 ? "light" : (value == 2 ? "system" : "dark");
                    _themeService?.SetTheme(themeKey);
                }
            }
        }

        // Включение темного режима по расписанию
        public bool IsScheduleEnabled
        {
            get => _themeService?.IsScheduleEnabled ?? Preferences.Get("theme.schedule.enabled", false);
            set
            {
                if (_themeService != null)
                {
                    _themeService.IsScheduleEnabled = value;
                }
                else
                {
                    Preferences.Set("theme.schedule.enabled", value);
                }
                OnPropertyChanged();
            }
        }

        // Время начала действия ночной темы
        public TimeSpan DarkTimeFrom
        {
            get => _themeService?.DarkTimeFrom ?? new TimeSpan(20, 0, 0);
            set
            {
                if (_themeService != null)
                {
                    _themeService.DarkTimeFrom = value;
                }
                OnPropertyChanged();
            }
        }

        // Время окончания действия ночной темы
        public TimeSpan DarkTimeTo
        {
            get => _themeService?.DarkTimeTo ?? new TimeSpan(8, 0, 0);
            set
            {
                if (_themeService != null)
                {
                    _themeService.DarkTimeTo = value;
                }
                OnPropertyChanged();
            }
        }

        // Выбранный язык интерфейса
        private int _selectedLanguageIndex = 0;
        public int SelectedLanguageIndex
        {
            get => _selectedLanguageIndex;
            set
            {
                if (SetProperty(ref _selectedLanguageIndex, value))
                {
                    string langKey = value == 1 ? "en" : "ru";
                    _localizationService?.SetLanguage(langKey);
                }
            }
        }

        // Сложность по умолчанию
        private int _selectedDifficultyIndex = 1;
        public int SelectedDifficultyIndex
        {
            get => _selectedDifficultyIndex;
            set
            {
                if (SetProperty(ref _selectedDifficultyIndex, value))
                {
                    string diffKey = value == 0 ? "Easy" : (value == 2 ? "Hard" : "Normal");
                    Preferences.Set("difficulty", diffKey);
                }
            }
        }

        public event Action RequestClose;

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

            // Восстановление выбранных индексов и локализованных списков
            LoadPreferences();
            RefreshLocalizedOptions();

            if (_localizationService != null)
            {
                _localizationService.LanguageChanged += OnLanguageChanged;
            }

            // Закрытие экрана настроек через NavigationPage
            CloseCommand = new Command(() =>
            {
                if (_localizationService != null)
                {
                    _localizationService.LanguageChanged -= OnLanguageChanged;
                }
                RequestClose?.Invoke();
            });
        }

        private void OnLanguageChanged(string _)
        {
            RefreshLocalizedOptions();
        }

        private void RefreshLocalizedOptions()
        {
            string T(string key, string fallback) => _localizationService?.GetString(key) ?? fallback;

            Title = T("Settings_Title", "Настройки");
            ThemeOptions = new List<string>
            {
                T("Settings_ThemeDark", "Тёмная"),
                T("Settings_ThemeLight", "Светлая"),
                T("Settings_ThemeAuto", "Системная")
            };
            DifficultyOptions = new List<string>
            {
                T("Diff_Easy", "Легко"),
                T("Diff_Normal", "Нормально"),
                T("Diff_Hard", "Сложно")
            };
            OnPropertyChanged(nameof(SelectedThemeIndex));
            OnPropertyChanged(nameof(SelectedDifficultyIndex));
        }

        private void LoadPreferences()
        {
            string theme = _themeService?.CurrentTheme ?? Preferences.Get("theme.mode", "dark");
            _selectedThemeIndex = theme == "light" ? 1 : (theme == "system" ? 2 : 0);

            string lang = _localizationService?.CurrentLanguage ?? Preferences.Get("language", "ru");
            _selectedLanguageIndex = lang == "en" ? 1 : 0;

            string diff = Preferences.Get("difficulty", "Normal");
            _selectedDifficultyIndex = diff == "Easy" ? 0 : (diff == "Hard" ? 2 : 1);
        }
    }
}