using System.Collections.Generic;
using System.Windows.Input;
using SpaceInvaders.Models;
using SpaceInvaders.Services;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Модель представления главного меню с поддержкой локализованного баннера и выбора сложности
    public class MenuViewModel : BaseViewModel
    {
        private readonly ILocalizationService _localizationService;

        // Список уровней сложности для выбора
        public List<string> DifficultyOptions { get; } = new List<string> { "Легко", "Нормально", "Сложно" };

        private int _selectedDifficultyIndex = 1; // По умолчанию: Нормально
        public int SelectedDifficultyIndex
        {
            get => _selectedDifficultyIndex;
            set => SetProperty(ref _selectedDifficultyIndex, value);
        }

        // Выбранный уровень сложности в виде перечисления
        public Difficulty SelectedDifficulty
        {
            get
            {
                switch (_selectedDifficultyIndex)
                {
                    case 0: return Difficulty.Easy;
                    case 2: return Difficulty.Hard;
                    default: return Difficulty.Normal;
                }
            }
        }

        // Динамический локализованный баннер (banner_ru.png при ru, banner_en.png при en)
        public ImageSource BannerSource => _localizationService?.GetBannerImage() 
            ?? ImageSource.FromResource("SpaceInvaders.Resources.Images.banner_ru.png", typeof(MenuViewModel).Assembly);

        public ICommand StartGameCommand { get; }
        public ICommand OpenScoresCommand { get; }
        public ICommand OpenSettingsCommand { get; }
        public ICommand OpenAboutCommand { get; }

        public MenuViewModel() : this(App.GetService<ILocalizationService>())
        {
        }

        public MenuViewModel(ILocalizationService localizationService)
        {
            Title = "Главное меню";
            _localizationService = localizationService;

            if (_localizationService != null)
            {
                _localizationService.LanguageChanged += (lang) =>
                {
                    OnPropertyChanged(nameof(BannerSource));
                };
            }

            // Переход к экрану игры (уровень 2) с выбранной сложностью
            StartGameCommand = new Command(async () =>
            {
                await Shell.Current.GoToAsync($"game?difficulty={SelectedDifficulty}");
            });

            // Переход к экрану рекордов (уровень 2)
            OpenScoresCommand = new Command(async () =>
            {
                await Shell.Current.GoToAsync("scores");
            });

            // Модальное открытие настроек
            OpenSettingsCommand = new Command(async () =>
            {
                await Shell.Current.GoToAsync("settings");
            });

            // Переход к экрану о программе (уровень 2)
            OpenAboutCommand = new Command(async () =>
            {
                await Shell.Current.GoToAsync("about");
            });
        }
    }
}