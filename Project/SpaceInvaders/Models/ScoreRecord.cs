using SQLite;

namespace SpaceInvaders.Models
{
    // Запись рекорда в локальной базе данных SQLite
    public class ScoreRecord
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        public int Score { get; set; }

        // Дата в формате ISO 8601 UTC
        public string DateUtc { get; set; }

        // Уровень сложности (0 = Easy, 1 = Normal, 2 = Hard)
        public int Difficulty { get; set; }

        // Номер достигнутой волны
        public int Wave { get; set; }
    }
}
