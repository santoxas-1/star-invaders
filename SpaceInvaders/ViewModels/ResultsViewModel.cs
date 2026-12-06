using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Input;
using SpaceInvaders.Services;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Модель представления модального экрана результатов игры
    public class ResultsViewModel : BaseViewModel, IQueryAttributable
    {
        private readonly IScoreService _scoreService;
        private readonly INavigationService _navigation;
        private readonly ILocalizationService _localization;
        private readonly RunWallet _wallet;

        private static int _sessionBestScore;
        private Action _onPlayAgain;
        private bool _isClosing;

        private int _score;
        public int Score
        {
            get => _score;
            set
            {
                if (SetProperty(ref _score, value))
                {
                    OnPropertyChanged(nameof(ScoreText));
                }
            }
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
            set
            {
                if (SetProperty(ref _bestScore, value))
                {
                    OnPropertyChanged(nameof(BestScoreText));
                }
            }
        }

        private bool _isNewRecord;
        public bool IsNewRecord
        {
            get => _isNewRecord;
            set => SetProperty(ref _isNewRecord, value);
        }

        public string ScoreText => Score.ToString("N0", GetCulture());
        public string BestScoreText => BestScore.ToString("N0", GetCulture());
        public bool ShowTokensSummary => _wallet != null && (_wallet.TotalEarned > 0 || _wallet.TotalSpent > 0 || _wallet.Tokens > 0);
        public string TokensSummaryText
        {
            get
            {
                int earned = _wallet?.TotalEarned ?? 0;
                int spent = _wallet?.TotalSpent ?? 0;
                string format = _localization?.GetString("Results_TokensSummaryFormat");
                if (string.IsNullOrEmpty(format) || format == "Results_TokensSummaryFormat")
                {
                    format = "Собрано {0} · Потрачено {1}";
                }
                return string.Format(GetCulture(), format, earned, spent);
            }
        }

        public ICommand PlayAgainCommand { get; }
        public ICommand BackToMenuCommand { get; }

        public ResultsViewModel() : this(
            App.GetService<IScoreService>(),
            App.GetService<INavigationService>(),
            App.GetService<ILocalizationService>(),
            App.GetService<RunWallet>())
        {
        }

        public ResultsViewModel(IScoreService scoreService, INavigationService navigation, ILocalizationService localization = null, RunWallet wallet = null)
        {
            _scoreService = scoreService;
            _navigation = navigation;
            _localization = localization;
            _wallet = wallet;
            Title = _localization?.GetString("Results_Title") ?? "Результаты";
            BestScore = Math.Max(_sessionBestScore, _scoreService?.SessionBestScore ?? 0);

            PlayAgainCommand = new Command(async () =>
            {
                if (_isClosing) return;
                _isClosing = true;

                if (_onPlayAgain != null)
                {
                    _onPlayAgain.Invoke();
                    if (_navigation != null)
                    {
                        await _navigation.PopModalAsync(true);
                    }
                    return;
                }

                if (_navigation != null)
                {
                    await _navigation.ReplaceTopWithGameAsync(false);
                }
            });

            BackToMenuCommand = new Command(async () =>
            {
                if (_isClosing) return;
                _isClosing = true;

                if (_navigation != null)
                {
                    await _navigation.CloseModalToRootAsync(true);
                }
            });
        }

        public void ResetCloseGuard()
        {
            _isClosing = false;
        }

        public void ConfigureRun(int score, int wave, bool isNewRecord, Action onPlayAgain = null)
        {
            _onPlayAgain = onPlayAgain;
            SetResult(score, wave);
            if (isNewRecord)
            {
                IsNewRecord = true;
            }
        }

        public void ApplyQueryAttributes(IDictionary<string, string> query)
        {
            if (query == null) return;

            int score = query.TryGetValue("score", out string s) && int.TryParse(s, out int parsedScore) ? parsedScore : 0;
            int wave = query.TryGetValue("wave", out string w) && int.TryParse(w, out int parsedWave) ? parsedWave : 1;
            bool parsedNewRecord = false;
            bool hasNewRecordFlag = query.TryGetValue("isNewRecord", out string nr) && bool.TryParse(nr, out parsedNewRecord);

            SetResult(score, wave);
            if (hasNewRecordFlag && parsedNewRecord)
            {
                IsNewRecord = true;
            }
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
            OnPropertyChanged(nameof(ScoreText));
            OnPropertyChanged(nameof(BestScoreText));
            OnPropertyChanged(nameof(ShowTokensSummary));
            OnPropertyChanged(nameof(TokensSummaryText));
        }

        private CultureInfo GetCulture() =>
            _localization?.CurrentCulture ?? CultureInfo.CurrentCulture;
    }
}
