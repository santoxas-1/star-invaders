using System;
using System.Windows.Input;
using SpaceInvaders.Services;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Модель представления результатов игры
    public class ResultsViewModel : BaseViewModel
    {
        private readonly IScoreService _scoreService;
        private readonly INavigationService _navigation;

        private static int _sessionBestScore;

        private int _score;
        public int Score
        {
            get => _score;
            set => SetProperty(ref _score, value);
        }

        private int _wave = 1;
        public int Wave
        {
            get => _wave;
            set => SetProperty(ref _wave, value);
        }

        private int _bestScore;
        public int BestScore
        {
            get => _bestScore;
            set => SetProperty(ref _bestScore, value);
        }

        private bool _isNewRecord;
        public bool IsNewRecord
        {
            get => _isNewRecord;
            set => SetProperty(ref _isNewRecord, value);
        }

        public ICommand PlayAgainCommand { get; }
        public ICommand BackToMenuCommand { get; }

        public ResultsViewModel() : this(
            App.GetService<IScoreService>(),
            App.GetService<INavigationService>())
        {
        }

        public ResultsViewModel(IScoreService scoreService, INavigationService navigation)
        {
            _scoreService = scoreService;
            _navigation = navigation;
            Title = "Результаты";
            BestScore = Math.Max(_sessionBestScore, _scoreService?.SessionBestScore ?? 0);

            PlayAgainCommand = new Command(async () =>
            {
                if (_navigation != null)
                {
                    await _navigation.ReplaceTopWithGameAsync(false);
                }
            });

            BackToMenuCommand = new Command(async () =>
            {
                if (_navigation != null)
                {
                    await _navigation.PopToRootAsync(false);
                }
            });
        }

        public void SetResult(int score, int wave)
        {
            Score = score;
            Wave = wave;
            _scoreService?.UpdateSessionScore(score);

            int currentBest = Math.Max(_sessionBestScore, _scoreService?.SessionBestScore ?? 0);
            if (score >= currentBest && score > 0)
            {
                _sessionBestScore = score;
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
