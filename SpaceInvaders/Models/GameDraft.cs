using SQLite;

namespace SpaceInvaders.Models
{
    // Черновик текущей партии для раздельного автосохранения бесконечного режима и обучения
    public class GameDraft
    {
        public const int CurrentSchemaVersion = 10;
        public const int MinSupportedSchemaVersion = 1;
        public const int EndlessDraftId = 1;
        public const int TutorialDraftId = 2;

        public static int GetSlotId(bool isTutorial) => isTutorial ? TutorialDraftId : EndlessDraftId;

        // Идентификатор слота: 1 — бесконечный режим, 2 — обучение
        [PrimaryKey]
        public int Id { get; set; } = EndlessDraftId;

        public int SchemaVersion { get; set; } = CurrentSchemaVersion;
        public bool IsTutorial { get; set; }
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
