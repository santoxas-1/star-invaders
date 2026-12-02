using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using SQLite;
using SpaceInvaders.Models;

namespace SpaceInvaders.Services
{
    // Реализация сервиса SQLite для хранения рекордов, черновика и настроек (потокобезопасный InitAsync)
    public class DatabaseService : IDatabaseService
    {
        private readonly SemaphoreSlim _initLock = new SemaphoreSlim(1, 1);
        private SQLiteAsyncConnection _connection;
        private readonly string _dbPath;
        private volatile bool _isInitialized;

        public DatabaseService()
        {
            string folder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            _dbPath = Path.Combine(folder, "star_invaders.db3");
        }

        public DatabaseService(string dbPath)
        {
            _dbPath = dbPath;
        }

        // Потокобезопасная инициализация соединения и создание таблиц
        public async Task InitAsync()
        {
            if (_isInitialized)
            {
                return;
            }

            await _initLock.WaitAsync().ConfigureAwait(false);
            try
            {
                if (_isInitialized)
                {
                    return;
                }

                // Инициализация SQLitePCL для мобильной платформы
                SQLitePCL.Batteries_V2.Init();

                _connection = new SQLiteAsyncConnection(_dbPath);

                await _connection.CreateTableAsync<ScoreRecord>().ConfigureAwait(false);
                await _connection.CreateTableAsync<GameDraft>().ConfigureAwait(false);
                await _connection.CreateTableAsync<GameSetting>().ConfigureAwait(false);

                // Мягкая миграция старого слота Id=1, если в прошлой версии там лежал черновик обучения
                var legacySlot = await _connection.FindAsync<GameDraft>(GameDraft.EndlessDraftId).ConfigureAwait(false);
                if (legacySlot != null && legacySlot.IsTutorial)
                {
                    var tutorialSlot = await _connection.FindAsync<GameDraft>(GameDraft.TutorialDraftId).ConfigureAwait(false);
                    if (tutorialSlot == null)
                    {
                        legacySlot.Id = GameDraft.TutorialDraftId;
                        await _connection.InsertOrReplaceAsync(legacySlot).ConfigureAwait(false);
                    }
                    await _connection.DeleteAsync<GameDraft>(GameDraft.EndlessDraftId).ConfigureAwait(false);
                }

                _isInitialized = true;
            }
            finally
            {
                _initLock.Release();
            }
        }

        // Явное закрытие соединения (полезно в модульных тестах для удаления временной БД на Windows)
        public async Task CloseAsync()
        {
            await _initLock.WaitAsync().ConfigureAwait(false);
            try
            {
                if (_connection != null)
                {
                    await _connection.CloseAsync().ConfigureAwait(false);
                    _connection = null;
                }
                _isInitialized = false;
            }
            finally
            {
                _initLock.Release();
            }
        }

        // Сохранение рекорда
        public async Task<int> AddScoreAsync(ScoreRecord record)
        {
            await InitAsync().ConfigureAwait(false);
            if (record == null)
            {
                return 0;
            }
            return await _connection.InsertAsync(record).ConfigureAwait(false);
        }

        // Выборка топ-N рекордов по убыванию счёта
        public async Task<List<ScoreRecord>> GetTopScoresAsync(int limit = 10)
        {
            await InitAsync().ConfigureAwait(false);
            return await _connection.Table<ScoreRecord>()
                                    .OrderByDescending(s => s.Score)
                                    .Take(limit)
                                    .ToListAsync()
                                    .ConfigureAwait(false);
        }

        // Выборка всех рекордов
        public async Task<List<ScoreRecord>> GetAllScoresAsync()
        {
            await InitAsync().ConfigureAwait(false);
            return await _connection.Table<ScoreRecord>()
                                    .OrderByDescending(s => s.Score)
                                    .ToListAsync()
                                    .ConfigureAwait(false);
        }

        // Сохранение черновика партии в слот соответствующего режима (1 — бесконечный, 2 — обучение)
        public async Task SaveDraftAsync(GameDraft draft)
        {
            await InitAsync().ConfigureAwait(false);
            if (draft == null)
            {
                return;
            }
            draft.Id = GameDraft.GetSlotId(draft.IsTutorial);
            await _connection.InsertOrReplaceAsync(draft).ConfigureAwait(false);
        }

        // Чтение сохранённого черновика выбранного режима
        public async Task<GameDraft> GetDraftAsync(bool isTutorial = false)
        {
            await InitAsync().ConfigureAwait(false);
            var draft = await _connection.FindAsync<GameDraft>(GameDraft.GetSlotId(isTutorial)).ConfigureAwait(false);
            return draft != null && draft.IsTutorial == isTutorial ? draft : null;
        }

        // Очистка черновика выбранного режима без затрагивания второго слота
        public async Task DeleteDraftAsync(bool isTutorial = false)
        {
            await InitAsync().ConfigureAwait(false);
            await _connection.DeleteAsync<GameDraft>(GameDraft.GetSlotId(isTutorial)).ConfigureAwait(false);
        }

        // Запись настройки игры
        public async Task SetSettingAsync(string key, string value)
        {
            await InitAsync().ConfigureAwait(false);
            var setting = new GameSetting { Key = key, Value = value };
            await _connection.InsertOrReplaceAsync(setting).ConfigureAwait(false);
        }

        // Чтение настройки игры
        public async Task<string> GetSettingAsync(string key, string defaultValue = null)
        {
            await InitAsync().ConfigureAwait(false);
            var item = await _connection.FindAsync<GameSetting>(key).ConfigureAwait(false);
            return item != null ? item.Value : defaultValue;
        }
    }
}
