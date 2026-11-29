using System;
using System.Windows.Input;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Модель представления результатов игры (уровень 3)
    [QueryProperty(nameof(ScoreQuery), "score")]
    [QueryProperty(nameof(WaveQuery), "wave")]
    public class ResultsViewModel : BaseViewModel
    {
        private int score;
        public int Score
        {
            get => score;
            set => SetProperty(ref score, value);
        }

        private int wave = 1;
        public int Wave
        {
            get => wave;
            set => SetProperty(ref wave, value);
        }

        private int bestScore = 1000;
        public int BestScore
        {
            get => bestScore;
            set => SetProperty(ref bestScore, value);
        }

        public string ScoreQuery
        {
            set
            {
                if (int.TryParse(Uri.UnescapeDataString(value ?? "0"), out int s))
                {
                    Score = s;
                    if (s > BestScore)
                    {
                        BestScore = s;
                    }
                }
            }
        }

        public string WaveQuery
        {
            set
            {
                if (int.TryParse(Uri.UnescapeDataString(value ?? "1"), out int w))
                {
                    Wave = w;
                }
            }
        }

        public ICommand PlayAgainCommand { get; }
        public ICommand BackToMenuCommand { get; }

        public ResultsViewModel()
        {
            Title = "Результаты";

            // Перезапуск игры
            PlayAgainCommand = new Command(async () =>
            {
                await Shell.Current.GoToAsync("//menu/game");
            });

            // Возврат в главное меню
            BackToMenuCommand = new Command(async () =>
            {
                await Shell.Current.GoToAsync("//menu");
            });
        }
    }
}