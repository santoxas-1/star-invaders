using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SpaceInvaders.Models;
using SpaceInvaders.Services;

namespace SpaceInvaders.Tests
{
    [TestClass]
    public sealed class DatabaseServiceTests
    {
        private string _dbPath;
        private DatabaseService _db;

        [TestInitialize]
        public void SetUp()
        {
            _dbPath = Path.Combine(Path.GetTempPath(), $"si_test_{Guid.NewGuid():N}.db3");
            _db = new DatabaseService(_dbPath);
        }

        [TestCleanup]
        public async Task TearDown()
        {
            if (_db != null)
            {
                await _db.CloseAsync();
            }

            if (!string.IsNullOrEmpty(_dbPath) && File.Exists(_dbPath))
            {
                File.Delete(_dbPath);
            }
        }

        [TestMethod]
        public async Task InitAsync_ConcurrentCalls_InitializesSafelyWithoutDuplicates()
        {
            // Arrange & Act
            var tasks = Enumerable.Range(0, 8).Select(_ => _db.InitAsync()).ToArray();
            await Task.WhenAll(tasks);

            await _db.SaveDraftAsync(new GameDraft
            {
                IsTutorial = false,
                SchemaVersion = GameDraft.CurrentSchemaVersion,
                Score = 250,
                Wave = 3,
                PayloadJson = "{}"
            });

            var loaded = await _db.GetDraftAsync(isTutorial: false);

            // Assert
            Assert.IsNotNull(loaded);
            Assert.AreEqual(GameDraft.EndlessDraftId, loaded.Id);
            Assert.AreEqual(250, loaded.Score);
            Assert.AreEqual(3, loaded.Wave);
        }

        [TestMethod]
        public async Task SaveAndDeleteDraft_KeepsEndlessAndTutorialSlotsIsolated()
        {
            // Arrange
            var endless = new GameDraft
            {
                IsTutorial = false,
                SchemaVersion = GameDraft.CurrentSchemaVersion,
                Score = 500,
                Wave = 4,
                PayloadJson = "{\"mode\":\"endless\"}"
            };
            var tutorial = new GameDraft
            {
                IsTutorial = true,
                SchemaVersion = GameDraft.CurrentSchemaVersion,
                Score = 75,
                Wave = 2,
                PayloadJson = "{\"mode\":\"tutorial\"}"
            };

            // Act
            await _db.SaveDraftAsync(endless);
            await _db.SaveDraftAsync(tutorial);
            await _db.DeleteDraftAsync(isTutorial: true);

            var loadedEndless = await _db.GetDraftAsync(isTutorial: false);
            var loadedTutorial = await _db.GetDraftAsync(isTutorial: true);

            // Assert
            Assert.IsNotNull(loadedEndless);
            Assert.AreEqual(500, loadedEndless.Score);
            Assert.IsNull(loadedTutorial);
        }
    }
}
