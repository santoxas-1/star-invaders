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

        // Номер достигнутой волны
        public int Wave { get; set; }
    }
}
