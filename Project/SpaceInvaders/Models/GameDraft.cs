using SQLite;

namespace SpaceInvaders.Models
{
    // Черновик текущей партии для восстановления при возврате в приложение
    public class GameDraft
    {
        // Идентификатор всегда 1, так как хранится только одна незаконченная партия
        [PrimaryKey]
        public int Id { get; set; } = 1;

        public int Difficulty { get; set; }
        public int Score { get; set; }
        public int Lives { get; set; }
        public int Wave { get; set; }
        public double PlayerX { get; set; }

        // Позиции и состояние выживших врагов в формате JSON
        public string EnemiesJson { get; set; }

        // Время сохранения черновика в формате UTC
        public string SavedAtUtc { get; set; }
    }
}
