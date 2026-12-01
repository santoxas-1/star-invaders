using SQLite;

namespace SpaceInvaders.Models
{
    // Черновик текущей партии для автосохранения и восстановления при возврате в приложение
    public class GameDraft
    {
        public const int CurrentSchemaVersion = 1;

        // Идентификатор всегда 1, так как хранится только одна незаконченная партия
        [PrimaryKey]
        public int Id { get; set; } = 1;

        public int SchemaVersion { get; set; } = CurrentSchemaVersion;
        public bool IsTutorial { get; set; }
        public int Difficulty { get; set; }
        public int Score { get; set; }
        public int Lives { get; set; }
        public int Wave { get; set; }
        public double PlayerX { get; set; }

        // Позиции и состояние выживших врагов (устаревшее поле оставлено для совместимости)
        public string EnemiesJson { get; set; }

        // Полный сериализованный снимок состояния боя (игрок, враги, пули, этап)
        public string PayloadJson { get; set; }

        // Время сохранения черновика в формате UTC
        public string SavedAtUtc { get; set; }
    }
}
