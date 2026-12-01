using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Input;
using SpaceInvaders.Models;
using SpaceInvaders.Services;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Модель карточки строки таблицы рекордов
    public class ScoreItem
    {
        public int Rank { get; set; }
        public int Score { get; set; }
        public int Wave { get; set; }
        public string RankText { get; set; }
        public string ScoreText { get; set; }
        public string WaveText { get; set; }
        public string DateText { get; set; }
        public Color RankColor { get; set; }
    }

    // Модель представления таблицы рекордов (без сложности — по волне и счёту)
    public class ScoresViewModel : BaseViewModel
    {
        private readonly IScoreService _scoreService;
        private readonly INavigationService _navigation;
        private readonly ILocalizationService _localization;

        public ObservableCollection<ScoreItem> Scores { get; } = new ObservableCollection<ScoreItem>();

        private bool _hasScores;
        public bool HasScores
        {
            get => _hasScores;
            set => SetProperty(ref _hasScores, value);
        }

        private string _bestScoreText = "0";
        public string BestScoreText
        {
            get => _bestScoreText;
            private set => SetProperty(ref _bestScoreText, value);
        }

        private string _totalRunsText = "0";
        public string TotalRunsText
        {
            get => _totalRunsText;
            private set => SetProperty(ref _totalRunsText, value);
        }

        public ICommand BackToMenuCommand { get; }
        public ICommand ClearScoresCommand { get; }

        public ScoresViewModel() : this(
            App.GetService<IScoreService>(),
            App.GetService<INavigationService>(),
            App.GetService<ILocalizationService>())
        {
        }

        public ScoresViewModel(IScoreService scoreService, INavigationService navigation, ILocalizationService localization = null)
        {
            _scoreService = scoreService;
            _navigation = navigation;
            _localization = localization;
            Title = _localization?.GetString("Scores_PageTitle") ?? "Таблица рекордов";

            BackToMenuCommand = new Command(async () =>
            {
                if (_navigation != null)
                {
                    await _navigation.PopToRootAsync(false);
                }
            });

            ClearScoresCommand = new Command(() =>
            {
                Scores.Clear();
                HasScores = false;
                BestScoreText = "0";
                TotalRunsText = "0";
            });
        }

        // Асинхронная загрузка реальных рекордов из SQLite без демо-заглушек
        public async Task LoadScoresAsync()
        {
            Scores.Clear();
            var culture = _localization?.CurrentCulture ?? CultureInfo.CurrentCulture;
            int bestScore = 0;

            if (_scoreService != null)
            {
                var records = await _scoreService.GetTopScoresAsync(20);
                if (records != null && records.Count > 0)
                {
                    int rank = 1;
                    foreach (var r in records)
                    {
                        if (r.Score > bestScore)
                        {
                            bestScore = r.Score;
                        }

                        Scores.Add(CreateItem(rank, r.Score, Math.Max(1, r.Wave), FormatDate(r.DateUtc, culture), culture));
                        rank++;
                    }
                }
            }

            BestScoreText = bestScore.ToString("N0", culture);
            TotalRunsText = Scores.Count.ToString("N0", culture);
            HasScores = Scores.Count > 0;
        }

        public void AddScore(int score, Difficulty difficulty, int wave)
        {
            var culture = _localization?.CurrentCulture ?? CultureInfo.CurrentCulture;
            int rank = Scores.Count + 1;
            Scores.Add(CreateItem(rank, score, Math.Max(1, wave), DateTime.UtcNow.ToString("d", culture), culture));

            int currentBest = 0;
            for (int i = 0; i < Scores.Count; i++)
            {
                if (Scores[i].Score > currentBest) currentBest = Scores[i].Score;
            }
            BestScoreText = currentBest.ToString("N0", culture);
            TotalRunsText = Scores.Count.ToString("N0", culture);
            HasScores = true;
        }

        private ScoreItem CreateItem(int rank, int score, int wave, string dateText, CultureInfo culture)
        {
            string waveFmt = _localization?.GetString("Scores_WaveFormat");
            if (string.IsNullOrEmpty(waveFmt) || waveFmt == "Scores_WaveFormat")
            {
                waveFmt = "Волна {0}";
            }

            return new ScoreItem
            {
                Rank = rank,
                Score = score,
                Wave = wave,
                RankText = $"#{rank}",
                ScoreText = score.ToString("N0", culture),
                WaveText = string.Format(culture, waveFmt, wave),
                DateText = dateText,
                RankColor = GetRankColor(rank)
            };
        }

        private static Color GetRankColor(int rank)
        {
            switch (rank)
            {
                case 1: return Color.FromHex("#D99B00");
                case 2: return Color.FromHex("#7B8FA6");
                case 3: return Color.FromHex("#B86B27");
                default: return Color.FromHex("#1F6FEB");
            }
        }

        private static string FormatDate(string dateUtc, CultureInfo culture)
        {
            if (DateTime.TryParse(dateUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime dt) ||
                DateTime.TryParse(dateUtc, out dt))
            {
                return dt.ToLocalTime().ToString("d", culture);
            }
            return dateUtc;
        }
    }
}
