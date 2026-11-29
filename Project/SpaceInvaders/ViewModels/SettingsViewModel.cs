using System;
using System.Collections.Generic;
using System.Windows.Input;
using SpaceInvaders.Services;
using Xamarin.Essentials;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Модель представления настроек (модальное окно) с поддержкой тем, расписания, звука и языка
    public class SettingsViewModel : BaseViewModel
    {
        private readonly IThemeService _themeService;
        private readonly ILocalizationService _localizationService;
        private readonly IAudioService _audioService;

        // Списки параметров для выбора
        public List<string> ThemeOptions { get; } = new List<string> { "Тёмная", "Светлая", "Системная" };
        public List<string> LanguageOptions { get; } = new List<string> { "Русский", "English" };
        public List<string> DifficultyOptions { get; } = new List<string> { "Легко", "Нормально", "Сложно" };

        // Звуковые эффекты
        public bool SoundEnabled
        {
            get => _audioService?.IsSoundEnabled ?? Preferences.Get("sound.enabled", true);
            set
            {
                if (_audioService != null)
                {
                    _audioService.IsSoundEnabled = value;
                }
                else
                {
                    Preferences.Set("sound.enabled", value);
                }
                OnPropertyChanged();
            }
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

        public ICommand CloseCommand { get; }

        public SettingsViewModel() : this(
            App.GetService<IThemeService>(),
            App.GetService<ILocalizationService>(),
            App.GetService<IAudioService>())
        {
        }

        public SettingsViewModel(IThemeService themeService, ILocalizationService localizationService, IAudioService audioService)
        {
            Title = "Настройки";
            _themeService = themeService;
            _localizationService = localizationService;
            _audioService = audioService;

            // Восстановление выбранных индексов
            LoadPreferences();

            // Закрытие модального окна
            CloseCommand = new Command(async () =>
            {
                if (Shell.Current.Navigation.ModalStack.Count > 0)
                {
                    await Shell.Current.Navigation.PopModalAsync();
                }
                else
                {
                    await Shell.Current.GoToAsync("..");
                }
            });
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