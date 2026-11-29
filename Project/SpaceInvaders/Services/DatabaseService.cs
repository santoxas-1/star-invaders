using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using SQLite;
using SpaceInvaders.Models;

namespace SpaceInvaders.Services
{
    // Реализация сервиса SQLite для хранения рекордов, черновика и настроек
    public class DatabaseService : IDatabaseService
    {
        private SQLiteAsyncConnection _connection;
        private readonly string _dbPath;
        private bool _isInitialized;

        public DatabaseService()
        {
            string folder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            _dbPath = Path.Combine(folder, "star_invaders.db3");
        }

        public DatabaseService(string dbPath)
        {
            _dbPath = dbPath;
        }

        // Инициализация соединения и создание таблиц
        public async Task InitAsync()
        {
            if (_isInitialized)
            {
                return;
            }

            // Инициализация SQLitePCL для мобильной платформы
            SQLitePCL.Batteries_V2.Init();

            _connection = new SQLiteAsyncConnection(_dbPath);

            await _connection.CreateTableAsync<ScoreRecord>();
            await _connection.CreateTableAsync<GameDraft>();
            await _connection.CreateTableAsync<GameSetting>();

            _isInitialized = true;
        }

        // Сохранение рекорда
        public async Task<int> AddScoreAsync(ScoreRecord record)
        {
            await InitAsync();
            if (record == null)
            {
                return 0;
            }
            return await _connection.InsertAsync(record);
        }

        // Выборка топ-N рекордов по убыванию счёта
        public async Task<List<ScoreRecord>> GetTopScoresAsync(int limit = 10)
        {
            await InitAsync();
            return await _connection.Table<ScoreRecord>()
                                    .OrderByDescending(s => s.Score)
                                    .Take(limit)
                                    .ToListAsync();
        }

        // Выборка всех рекордов
        public async Task<List<ScoreRecord>> GetAllScoresAsync()
        {
            await InitAsync();
            return await _connection.Table<ScoreRecord>()
                                    .OrderByDescending(s => s.Score)
                                    .ToListAsync();
        }

        // Сохранение черновика партии (всегда Id = 1)
        public async Task SaveDraftAsync(GameDraft draft)
        {
            await InitAsync();
            if (draft == null)
            {
                return;
            }
            draft.Id = 1;
            await _connection.InsertOrReplaceAsync(draft);
        }

        // Чтение сохранённого черновика партии
        public async Task<GameDraft> GetDraftAsync()
        {
            await InitAsync();
            return await _connection.Table<GameDraft>().FirstOrDefaultAsync();
        }

        // Очистка черновика при завершении партии
        public async Task DeleteDraftAsync()
        {
            await InitAsync();
            await _connection.DeleteAllAsync<GameDraft>();
        }

        // Запись настройки игры
        public async Task SetSettingAsync(string key, string value)
        {
            await InitAsync();
            var setting = new GameSetting { Key = key, Value = value };
            await _connection.InsertOrReplaceAsync(setting);
        }

        // Чтение настройки игры
        public async Task<string> GetSettingAsync(string key, string defaultValue = null)
        {
            await InitAsync();
            var item = await _connection.FindAsync<GameSetting>(key);
            return item != null ? item.Value : defaultValue;
        }
    }
}
