using System.Threading;
using System.Threading.Tasks;
using SpaceInvaders.Models;

namespace SpaceInvaders.Services
{
    // Сервис взаимодействия с онлайн-таблицей рекордов (LootLocker)
    public interface IOnlineLeaderboardService
    {
        Task<bool> UpdatePlayerNameAsync(string callsign, CancellationToken ct = default);
        Task<bool> SubmitScoreAsync(int score, int wave, CancellationToken ct = default);
        Task<bool> FlushPendingScoreAsync(CancellationToken ct = default);
        Task<OnlineLeaderboardSnapshot> GetLeaderboardAsync(int count = 50, CancellationToken ct = default);
    }
}
