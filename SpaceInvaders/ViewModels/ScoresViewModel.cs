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
    // Модель элемента строки таблицы рекордов
    public class ScoreItem
    {
        public int Rank { get; set; }
        public int Score { get; set; }
        public string RankText { get; set; }
        public string ScoreText { get; set; }
        public string DifficultyText { get; set; }
        public string DateText { get; set; }
        public int Wave { get; set; }
    }

    // Модель представления таблицы рекордов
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
            });
        }

        // Асинхронная загрузка реальных рекордов из SQLite без подмены демо-записями
        public async Task LoadScoresAsync()
        {
            Scores.Clear();
            var culture = _localization?.CurrentCulture ?? CultureInfo.CurrentCulture;

            if (_scoreService != null)
            {
                var records = await _scoreService.GetTopScoresAsync(20);
                if (records != null && records.Count > 0)
                {
                    int rank = 1;
                    foreach (var r in records)
                    {
                        Scores.Add(new ScoreItem
                        {
                            Rank = rank,
                            Score = r.Score,
                            RankText = $"#{rank}",
                            ScoreText = r.Score.ToString("N0", culture),
                            DifficultyText = FormatDifficulty((Difficulty)r.Difficulty),
                            DateText = FormatDate(r.DateUtc, culture),
                            Wave = r.Wave
                        });
                        rank++;
                    }
                }
            }

            HasScores = Scores.Count > 0;
        }

        public void AddScore(int score, Difficulty difficulty, int wave)
        {
            var culture = _localization?.CurrentCulture ?? CultureInfo.CurrentCulture;
            int rank = Scores.Count + 1;
            Scores.Add(new ScoreItem
            {
                Rank = rank,
                Score = score,
                RankText = $"#{rank}",
                ScoreText = score.ToString("N0", culture),
                DifficultyText = FormatDifficulty(difficulty),
                DateText = DateTime.UtcNow.ToString("d", culture),
                Wave = wave
            });

            HasScores = true;
        }

        private string FormatDifficulty(Difficulty difficulty)
        {
            string key;
            string fallback;
            switch (difficulty)
            {
                case Difficulty.Hard:
                    key = "Diff_Hard";
                    fallback = "Сложно";
                    break;
                case Difficulty.Easy:
                    key = "Diff_Easy";
                    fallback = "Легко";
                    break;
                default:
                    key = "Diff_Normal";
                    fallback = "Нормально";
                    break;
            }

            return _localization?.GetString(key) ?? fallback;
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
