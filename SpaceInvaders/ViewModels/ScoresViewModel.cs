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
        public string DifficultyText { get; set; }
        public string DateText { get; set; }
        public int Wave { get; set; }
    }

    // Модель представления таблицы рекордов
    public class ScoresViewModel : BaseViewModel
    {
        private readonly IScoreService _scoreService;
        private readonly INavigationService _navigation;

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
            App.GetService<INavigationService>())
        {
        }

        public ScoresViewModel(IScoreService scoreService, INavigationService navigation)
        {
            _scoreService = scoreService;
            _navigation = navigation;
            Title = "Таблица рекордов";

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

        // Асинхронная загрузка рекордов из базы данных SQLite
        public async Task LoadScoresAsync()
        {
            if (_scoreService != null)
            {
                var records = await _scoreService.GetTopScoresAsync(20);
                if (records != null && records.Count > 0)
                {
                    Scores.Clear();
                    int rank = 1;
                    var culture = CultureInfo.CurrentCulture;

                    foreach (var r in records)
                    {
                        Scores.Add(new ScoreItem
                        {
                            Rank = rank++,
                            Score = r.Score,
                            DifficultyText = FormatDifficulty((Difficulty)r.Difficulty),
                            DateText = FormatDate(r.DateUtc, culture),
                            Wave = r.Wave
                        });
                    }

                    HasScores = Scores.Count > 0;
                    return;
                }
            }

            LoadSampleScores();
        }

        public void LoadSampleScores()
        {
            Scores.Clear();

            var culture = CultureInfo.CurrentCulture;
            DateTime now = DateTime.UtcNow;

            Scores.Add(new ScoreItem
            {
                Rank = 1,
                Score = 1850,
                DifficultyText = "Сложно",
                DateText = now.AddDays(-1).ToString("d", culture),
                Wave = 4
            });

            Scores.Add(new ScoreItem
            {
                Rank = 2,
                Score = 1200,
                DifficultyText = "Нормально",
                DateText = now.AddDays(-2).ToString("d", culture),
                Wave = 3
            });

            Scores.Add(new ScoreItem
            {
                Rank = 3,
                Score = 750,
                DifficultyText = "Легко",
                DateText = now.AddDays(-3).ToString("d", culture),
                Wave = 2
            });

            HasScores = Scores.Count > 0;
        }

        public void AddScore(int score, Difficulty difficulty, int wave)
        {
            Scores.Add(new ScoreItem
            {
                Rank = Scores.Count + 1,
                Score = score,
                DifficultyText = FormatDifficulty(difficulty),
                DateText = DateTime.UtcNow.ToString("d", CultureInfo.CurrentCulture),
                Wave = wave
            });

            HasScores = true;
        }

        private static string FormatDifficulty(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Hard: return "Сложно";
                case Difficulty.Easy: return "Легко";
                default: return "Нормально";
            }
        }

        private static string FormatDate(string dateUtc, CultureInfo culture)
        {
            if (DateTime.TryParse(dateUtc, out DateTime dt))
            {
                return dt.ToLocalTime().ToString("d", culture);
            }
            return dateUtc;
        }
    }
}
