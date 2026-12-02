using System.Collections.Generic;
using System.Threading.Tasks;
using SpaceInvaders.Models;

namespace SpaceInvaders.Services
{
    // Сервис работы с локальной базой данных SQLite
    public interface IDatabaseService
    {
        // Инициализация соединения и создание таблиц
        Task InitAsync();

        // Работа с рекордами
        Task<int> AddScoreAsync(ScoreRecord record);
        Task<List<ScoreRecord>> GetTopScoresAsync(int limit = 10);
        Task<List<ScoreRecord>> GetAllScoresAsync();

        // Работа с черновиками партий (отдельные слоты для бесконечного режима и обучения)
        Task SaveDraftAsync(GameDraft draft);
        Task<GameDraft> GetDraftAsync(bool isTutorial = false);
        Task DeleteDraftAsync(bool isTutorial = false);

        // Работа с настройками
        Task SetSettingAsync(string key, string value);
        Task<string> GetSettingAsync(string key, string defaultValue = null);
    }
}
