using System.Collections.Generic;

namespace SpaceInvaders.Models
{
    // Запись игрока в онлайн-таблице лидеров LootLocker
    public sealed class OnlineLeaderboardEntry
    {
        public int Rank { get; set; }
        public int Score { get; set; }
        public int Wave { get; set; }
        public string PlayerName { get; set; }
        public long PlayerId { get; set; }
        public bool IsCurrentPlayer { get; set; }
    }

    // Срез онлайн-таблицы лидеров и позиция текущего игрока
    public sealed class OnlineLeaderboardSnapshot
    {
        public bool IsOnline { get; set; }
        public List<OnlineLeaderboardEntry> TopEntries { get; set; } = new List<OnlineLeaderboardEntry>();
        public OnlineLeaderboardEntry CurrentPlayerEntry { get; set; }
        public string ErrorMessage { get; set; }
    }
}
