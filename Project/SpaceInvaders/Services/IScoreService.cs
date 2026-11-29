using System.Collections.Generic;
using System.Threading.Tasks;
using SpaceInvaders.Models;

namespace SpaceInvaders.Services
{
    // Сервис учёта очков и лучших результатов
    public interface IScoreService
    {
        // Лучший результат текущей сессии игры (в оперативной памяти)
        int SessionBestScore { get; }

        // Обновление рекорда текущей сессии
        void UpdateSessionScore(int score);

        // Сохранение итогового результата игры в SQLite
        Task<ScoreRecord> SaveGameScoreAsync(int score, int wave, Difficulty difficulty);

        // Загрузка таблицы рекордов
        Task<List<ScoreRecord>> GetTopScoresAsync(int limit = 10);
    }
}
