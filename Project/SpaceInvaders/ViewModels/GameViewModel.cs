using System.Windows.Input;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Модель представления игрового экрана
    public class GameViewModel : BaseViewModel
    {
        private int score;
        public int Score
        {
            get => score;
            set => SetProperty(ref score, value);
        }

        private int lives = 3;
        public int Lives
        {
            get => lives;
            set => SetProperty(ref lives, value);
        }

        private int wave = 1;
        public int Wave
        {
            get => wave;
            set => SetProperty(ref wave, value);
        }

        private string statusText = "Готов к бою!";
        public string StatusText
        {
            get => statusText;
            set => SetProperty(ref statusText, value);
        }

        public ICommand FinishGameCommand { get; }
        public ICommand BackToMenuCommand { get; }

        public GameViewModel()
        {
            Title = "Игра";

            // Переход на экран результатов (уровень 3) с передачей очков
            FinishGameCommand = new Command(async () =>
            {
                await Shell.Current.GoToAsync($"results?score={Score}&wave={Wave}");
            });

            // Возврат в главное меню
            BackToMenuCommand = new Command(async () =>
            {
                await Shell.Current.GoToAsync("//menu");
            });
        }
    }
}