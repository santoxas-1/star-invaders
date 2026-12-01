using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SpaceInvaders.Models;

namespace SpaceInvaders.Services
{
    // Реализация сервиса управления очками и рекордами
    public class ScoreService : IScoreService
    {
        private readonly IDatabaseService _databaseService;

        public int SessionBestScore { get; private set; }

        public ScoreService(IDatabaseService databaseService)
        {
            _databaseService = databaseService;
        }

        // Обновление максимального счета текущей сессии
        public void UpdateSessionScore(int score)
        {
            if (score > SessionBestScore)
            {
                SessionBestScore = score;
            }
        }

        // Сохранение рекорда в базу данных SQLite
        public async Task<ScoreRecord> SaveGameScoreAsync(int score, int wave, Difficulty difficulty)
        {
            UpdateSessionScore(score);

            var record = new ScoreRecord
            {
                Score = score,
                Wave = wave,
                Difficulty = (int)difficulty,
                DateUtc = DateTime.UtcNow.ToString("o")
            };

            if (_databaseService != null)
            {
                await _databaseService.AddScoreAsync(record);
            }

            return record;
        }

        // Выборка топ-результатов для экрана рекордов
        public async Task<List<ScoreRecord>> GetTopScoresAsync(int limit = 10)
        {
            if (_databaseService != null)
            {
                return await _databaseService.GetTopScoresAsync(limit);
            }
            return new List<ScoreRecord>();
        }
    }
}
