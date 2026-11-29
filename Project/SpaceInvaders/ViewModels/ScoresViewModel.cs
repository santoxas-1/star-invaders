using System.Collections.ObjectModel;
using System.Windows.Input;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Модель элемента таблицы рекордов
    public class ScoreItem
    {
        public int Place { get; set; }
        public int Score { get; set; }
        public string DateText { get; set; }
        public string DifficultyText { get; set; }
    }

    // Модель представления таблицы рекордов
    public class ScoresViewModel : BaseViewModel
    {
        public ObservableCollection<ScoreItem> Scores { get; }

        public ICommand BackToMenuCommand { get; }

        public ScoresViewModel()
        {
            Title = "Таблица рекордов";

            // Пример начальных рекордов
            Scores = new ObservableCollection<ScoreItem>
            {
                new ScoreItem { Place = 1, Score = 1540, DateText = "28.11.2026", DifficultyText = "Сложно" },
                new ScoreItem { Place = 2, Score = 980, DateText = "27.11.2026", DifficultyText = "Нормально" },
                new ScoreItem { Place = 3, Score = 520, DateText = "26.11.2026", DifficultyText = "Легко" }
            };

            // Возврат в меню
            BackToMenuCommand = new Command(async () =>
            {
                await Shell.Current.GoToAsync("//menu");
            });
        }
    }
}