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

        public ObservableCollection<ScoreItem> Scores { get; } = new ObservableCollection<ScoreItem>();

        private bool hasScores;
        public bool HasScores
        {
            get => hasScores;
            set => SetProperty(ref hasScores, value);
        }

        public ICommand BackToMenuCommand { get; }
        public ICommand ClearScoresCommand { get; }

        public ScoresViewModel() : this(App.GetService<IScoreService>())
        {
        }

        public ScoresViewModel(IScoreService scoreService)
        {
            _scoreService = scoreService;
            Title = "Таблица рекордов";

            // Начальная загрузка
            Task.Run(async () => await LoadScoresAsync());

            // Возврат в главное меню
            BackToMenuCommand = new Command(async () =>
            {
                await Shell.Current.GoToAsync("//menu");
            });

            // Очистка таблицы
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
                        string diffText = (Difficulty)r.Difficulty == Difficulty.Hard ? "Сложно" :
                                         ((Difficulty)r.Difficulty == Difficulty.Easy ? "Легко" : "Нормально");

                        string dateText = r.DateUtc;
                        if (DateTime.TryParse(r.DateUtc, out DateTime dt))
                        {
                            dateText = dt.ToLocalTime().ToString("d", culture);
                        }

                        Scores.Add(new ScoreItem
                        {
                            Rank = rank++,
                            Score = r.Score,
                            DifficultyText = diffText,
                            DateText = dateText,
                            Wave = r.Wave
                        });
                    }

                    HasScores = Scores.Count > 0;
                    return;
                }
            }

            LoadSampleScores();
        }

        // Загрузка начальных рекордов зала славы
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

        // Добавление новой записи рекорда
        public void AddScore(int score, Difficulty difficulty, int wave)
        {
            string diffText = difficulty == Difficulty.Hard ? "Сложно" : (difficulty == Difficulty.Easy ? "Легко" : "Нормально");
            string dateStr = DateTime.UtcNow.ToString("d", CultureInfo.CurrentCulture);

            Scores.Add(new ScoreItem
            {
                Rank = Scores.Count + 1,
                Score = score,
                DifficultyText = diffText,
                DateText = dateStr,
                Wave = wave
            });

            HasScores = true;
        }
    }
}