using System;
using System.Windows.Input;
using SpaceInvaders.Services;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Модель представления результатов игры (уровень 3)
    [QueryProperty(nameof(ScoreQuery), "score")]
    [QueryProperty(nameof(WaveQuery), "wave")]
    public class ResultsViewModel : BaseViewModel
    {
        private readonly IScoreService _scoreService;

        // Рекорд текущей сессии пользователя
        private static int _sessionBestScore = 0;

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

        private int bestScore;
        public int BestScore
        {
            get => bestScore;
            set => SetProperty(ref bestScore, value);
        }

        private bool isNewRecord;
        public bool IsNewRecord
        {
            get => isNewRecord;
            set => SetProperty(ref isNewRecord, value);
        }

        // Параметр очков из маршрута навигации Shell
        public string ScoreQuery
        {
            set
            {
                if (int.TryParse(Uri.UnescapeDataString(value ?? "0"), out int s))
                {
                    Score = s;
                    _scoreService?.UpdateSessionScore(s);

                    int currentBest = Math.Max(_sessionBestScore, _scoreService?.SessionBestScore ?? 0);
                    if (s >= currentBest && s > 0)
                    {
                        _sessionBestScore = s;
                        IsNewRecord = true;
                    }
                    else
                    {
                        IsNewRecord = false;
                    }
                    BestScore = Math.Max(_sessionBestScore, currentBest);
                }
            }
        }

        // Параметр номера волны из маршрута навигации Shell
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

        public ResultsViewModel() : this(App.GetService<IScoreService>())
        {
        }

        public ResultsViewModel(IScoreService scoreService)
        {
            _scoreService = scoreService;
            Title = "Результаты";
            BestScore = Math.Max(_sessionBestScore, _scoreService?.SessionBestScore ?? 0);

            // Запуск новой партии
            PlayAgainCommand = new Command(async () =>
            {
                // Переход на экран игры без сохранения в стеке экрана результата
                await Shell.Current.GoToAsync("//menu/game");
            });

            // Безопасный возврат в главное меню (не в середину прошлой игры)
            BackToMenuCommand = new Command(async () =>
            {
                await Shell.Current.GoToAsync("//menu");
            });
        }
    }
}