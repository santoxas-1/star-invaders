using System.Windows.Input;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Модель представления главного меню
    public class MenuViewModel : BaseViewModel
    {
        public ICommand StartGameCommand { get; }
        public ICommand OpenScoresCommand { get; }
        public ICommand OpenSettingsCommand { get; }
        public ICommand OpenAboutCommand { get; }

        public MenuViewModel()
        {
            Title = "Главное меню";

            // Переход к экрану игры (уровень 2)
            StartGameCommand = new Command(async () =>
            {
                await Shell.Current.GoToAsync("game");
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