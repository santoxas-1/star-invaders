using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Resources;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SQLite;
using SpaceInvaders.Models;
using SpaceInvaders.Services;
using SpaceInvaders.ViewModels;
using Xamarin.Forms;

namespace SpaceInvaders.Tests
{
    [TestClass]
    public class MenuAndDraftSeparationTests
    {
        private sealed class TestLocService : ILocalizationService
        {
            private readonly ResourceManager _rm = new ResourceManager(
                "SpaceInvaders.Resources.Strings.AppResources",
                typeof(MenuViewModel).Assembly);

            private string _lang = "ru";
            public event Action<string> LanguageChanged;
            public string CurrentLanguage => _lang;
            public CultureInfo CurrentCulture => new CultureInfo(_lang == "en" ? "en-US" : "ru-RU");

            public void SetLanguage(string languageCode)
            {
                _lang = languageCode;
                LanguageChanged?.Invoke(languageCode);
            }

            public string GetString(string key) => _rm.GetString(key, CurrentCulture) ?? key;
            public ImageSource GetBannerImage() => null;
        }

        private static GameDraft CreateDraft(bool isTutorial, int wave = 4, int score = 1850)
        {
            var director = new TutorialDirector();
            var player = new Player(140, 460, 62, 44, 195, 100, 50);
            if (isTutorial)
            {
                director.DebugJumpTo(DebugMoment.TutorialWave1, player);
            }
            else
            {
                director.Reset(player, isTutorial: false, deferArcadeStart: false);
                director.ArcadeDirector.SetWaveNumber(wave);
                director.World.RestoreScore(score);
            }

            var payload = director.ExportDraftPayload(player);
            return GameDraftSerializer.Serialize(payload);
        }

        [TestMethod]
        public async Task DatabaseService_SeparatesEndlessAndTutorialDrafts_WithoutOverwriting()
        {
            string dbPath = Path.Combine(Path.GetTempPath(), $"si_drafts_{Guid.NewGuid():N}.db3");
            try
            {
                var db = new DatabaseService(dbPath);
                await db.InitAsync();

                var endlessDraft = CreateDraft(isTutorial: false, wave: 6, score: 3400);
                var tutorialDraft = CreateDraft(isTutorial: true);

                await db.SaveDraftAsync(endlessDraft);
                await db.SaveDraftAsync(tutorialDraft);

                var loadedEndless = await db.GetDraftAsync(isTutorial: false);
                var loadedTutorial = await db.GetDraftAsync(isTutorial: true);

                Assert.IsNotNull(loadedEndless);
                Assert.IsNotNull(loadedTutorial);
                Assert.AreEqual(GameDraft.EndlessDraftId, loadedEndless.Id);
                Assert.AreEqual(GameDraft.TutorialDraftId, loadedTutorial.Id);
                Assert.IsFalse(loadedEndless.IsTutorial);
                Assert.IsTrue(loadedTutorial.IsTutorial);
                Assert.AreEqual(6, loadedEndless.Wave);
                Assert.AreEqual(3400, loadedEndless.Score);

                // Удаление черновика обучения не трогает сохранённый забег бесконечного режима
                await db.DeleteDraftAsync(isTutorial: true);
                Assert.IsNull(await db.GetDraftAsync(isTutorial: true));
                Assert.IsNotNull(await db.GetDraftAsync(isTutorial: false));

                // Удаление черновика бесконечного режима очищает основной слот
                await db.DeleteDraftAsync(isTutorial: false);
                Assert.IsNull(await db.GetDraftAsync(isTutorial: false));
            }
            finally
            {
                try { if (File.Exists(dbPath)) File.Delete(dbPath); } catch { }
            }
        }

        [TestMethod]
        public async Task DatabaseService_MigratesLegacyTutorialDraftFromSlot1ToSlot2()
        {
            string dbPath = Path.Combine(Path.GetTempPath(), $"si_legacy_{Guid.NewGuid():N}.db3");
            try
            {
                SQLitePCL.Batteries_V2.Init();
                var rawConn = new SQLiteAsyncConnection(dbPath);
                await rawConn.CreateTableAsync<GameDraft>();
                var legacyTut = CreateDraft(isTutorial: true);
                legacyTut.Id = 1; // В старых сборках v0.6012 обучение сохранялось в Id = 1
                await rawConn.InsertOrReplaceAsync(legacyTut);
                await rawConn.CloseAsync();

                var db = new DatabaseService(dbPath);
                await db.InitAsync();

                Assert.IsNull(await db.GetDraftAsync(isTutorial: false));
                var migratedTutorial = await db.GetDraftAsync(isTutorial: true);
                Assert.IsNotNull(migratedTutorial);
                Assert.AreEqual(GameDraft.TutorialDraftId, migratedTutorial.Id);
                Assert.IsTrue(migratedTutorial.IsTutorial);
            }
            finally
            {
                try { if (File.Exists(dbPath)) File.Delete(dbPath); } catch { }
            }
        }

        [TestMethod]
        public async Task MenuViewModel_CanContinue_DependsOnlyOnValidEndlessDraft_AndConfirmFlowPreservesIsolation()
        {
            string dbPath = Path.Combine(Path.GetTempPath(), $"si_menu_{Guid.NewGuid():N}.db3");
            try
            {
                var loc = new TestLocService();
                LocalizationResourceManager.Instance.Initialize(loc);
                var db = new DatabaseService(dbPath);
                var vm = new MenuViewModel(db, loc);

                await vm.RefreshDraftStateAsync();
                Assert.IsFalse(vm.CanContinue);
                Assert.IsFalse(vm.ContinueCommand.CanExecute(null));
                Assert.IsFalse(vm.HasTutorialDraft);

                // Если есть только черновик обучения — кнопка «Продолжить» остаётся недоступной
                await db.SaveDraftAsync(CreateDraft(isTutorial: true));
                await vm.RefreshDraftStateAsync();
                Assert.IsFalse(vm.CanContinue);
                Assert.IsFalse(vm.ContinueCommand.CanExecute(null));
                Assert.IsTrue(vm.HasTutorialDraft);

                // Сохраняем черновик бесконечного режима: «Продолжить» становится активной
                await db.SaveDraftAsync(CreateDraft(isTutorial: false, wave: 5, score: 2450));
                await vm.RefreshDraftStateAsync();
                Assert.IsTrue(vm.CanContinue);
                Assert.IsTrue(vm.ContinueCommand.CanExecute(null));
                Assert.AreEqual(5, vm.SavedEndlessWave);
                Assert.AreEqual(2450, vm.SavedEndlessScore);
                StringAssert.Contains(vm.ConfirmNewGameBody, "5");

                // Перезапуск обучения с пролога удаляет только черновик обучения, оставляя бесконечный забег
                bool introRequested = false;
                vm.RequestStartTutorialIntro += () => introRequested = true;
                await vm.ConfirmRestartTutorialFromPrologueAsync();
                Assert.IsTrue(introRequested);
                Assert.IsFalse(vm.HasTutorialDraft);
                Assert.IsNotNull(await db.GetDraftAsync(isTutorial: false));

                // Подтверждение «Новой игры» удаляет черновик бесконечного режима и выключает CanContinue
                bool freshEndlessRequested = false;
                vm.RequestStartFreshEndless += () => freshEndlessRequested = true;
                await vm.ConfirmStartFreshEndlessAsync();
                Assert.IsTrue(freshEndlessRequested);
                Assert.IsFalse(vm.CanContinue);
                Assert.IsNull(await db.GetDraftAsync(isTutorial: false));
            }
            finally
            {
                try { if (File.Exists(dbPath)) File.Delete(dbPath); } catch { }
            }
        }

        [TestMethod]
        public async Task GameViewModel_TutorialPauseRestart_ReturnsToIntro_AndNeverDeletesEndlessDraft()
        {
            string dbPath = Path.Combine(Path.GetTempPath(), $"si_game_{Guid.NewGuid():N}.db3");
            try
            {
                var loc = new TestLocService();
                LocalizationResourceManager.Instance.Initialize(loc);
                var db = new DatabaseService(dbPath);

                // Сохраняем активный забег бесконечного режима
                await db.SaveDraftAsync(CreateDraft(isTutorial: false, wave: 7, score: 5100));

                // Входим в обучение, сохраняем черновик обучения и нажимаем «Начать заново» в паузе
                var tutVm = new GameViewModel(isTutorial: true, showCompletionModal: false, null, null, db);
                await tutVm.SaveDraftAsync();
                Assert.IsNotNull(await db.GetDraftAsync(isTutorial: true));

                bool restartToIntroFired = false;
                tutVm.RequestRestartTutorialFromIntro += () => restartToIntroFired = true;
                tutVm.PauseCommand.Execute(null);
                tutVm.RestartFromPauseCommand.Execute(null);
                Assert.IsTrue(tutVm.IsRestartConfirmVisible);
                Assert.IsFalse(restartToIntroFired);

                tutVm.ConfirmRestartCommand.Execute(null);
                await Task.Delay(50);

                Assert.IsFalse(tutVm.IsRestartConfirmVisible);
                Assert.IsTrue(restartToIntroFired);
                Assert.IsNull(await db.GetDraftAsync(isTutorial: true));

                // Черновик бесконечного режима (волна 7, счёт 5100) остался нетронутым
                var endlessAfterTutorial = await db.GetDraftAsync(isTutorial: false);
                Assert.IsNotNull(endlessAfterTutorial);
                Assert.AreEqual(7, endlessAfterTutorial.Wave);
                Assert.AreEqual(5100, endlessAfterTutorial.Score);
            }
            finally
            {
                try { if (File.Exists(dbPath)) File.Delete(dbPath); } catch { }
            }
        }

        [TestMethod]
        public void TutorialCompletedKey_IsRemoved_AndNewMenuLocalizationKeysExistInRuAndEn()
        {
            var field = typeof(GameConfig).GetField("TutorialCompletedKey", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNull(field, "GameConfig.TutorialCompletedKey должен быть полностью удалён.");

            var resetProp = typeof(DebugTutorialViewModel).GetProperty("ResetTutorialCommand");
            Assert.IsNull(resetProp, "ResetTutorialCommand должен быть удалён из DebugTutorialViewModel.");

            var rm = new ResourceManager("SpaceInvaders.Resources.Strings.AppResources", typeof(MenuViewModel).Assembly);
            var ru = new CultureInfo("ru");
            var en = new CultureInfo("en");

            Assert.AreEqual("ПРОДОЛЖИТЬ", rm.GetString("Menu_Continue", ru));
            Assert.AreEqual("CONTINUE", rm.GetString("Menu_Continue", en));
            Assert.AreEqual("НОВАЯ ИГРА", rm.GetString("Menu_NewGame", ru));
            Assert.AreEqual("NEW GAME", rm.GetString("Menu_NewGame", en));
            Assert.AreEqual("ОБУЧЕНИЕ", rm.GetString("Menu_Tutorial", ru));
            Assert.AreEqual("TUTORIAL", rm.GetString("Menu_Tutorial", en));

            string[] requiredKeys =
            {
                "Menu_ConfirmNewGameTitle",
                "Menu_ConfirmNewGameBodyFormat",
                "Menu_ConfirmNewGameStart",
                "Menu_ConfirmCancel",
                "Menu_TutorialPromptTitle",
                "Menu_TutorialPromptBody",
                "Menu_TutorialContinue",
                "Menu_TutorialRestart",
                "Story_Btn_Finish",
                "Tutorial_Done_MainMenu"
            };

            foreach (string key in requiredKeys)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(rm.GetString(key, ru)), $"Missing RU key: {key}");
                Assert.IsFalse(string.IsNullOrWhiteSpace(rm.GetString(key, en)), $"Missing EN key: {key}");
            }
        }

        [TestMethod]
        public async Task IncompatibleSchemaVersionDraft_IsAutoDeleted_OnMenuCheckAndGameRestore()
        {
            string dbPath = Path.Combine(Path.GetTempPath(), $"si_incompat_{Guid.NewGuid():N}.db3");
            try
            {
                var loc = new TestLocService();
                LocalizationResourceManager.Instance.Initialize(loc);
                var db = new DatabaseService(dbPath);
                await db.InitAsync();

                // 1. Несовместимый черновик бесконечного режима удаляется при проверке меню, не затрагивая валидный черновик обучения
                var badEndless = new GameDraft
                {
                    Id = GameDraft.EndlessDraftId,
                    SchemaVersion = GameDraft.CurrentSchemaVersion + 10,
                    IsTutorial = false,
                    Score = 999,
                    Wave = 3,
                    PayloadJson = "{\"SchemaVersion\":999}"
                };
                await db.SaveDraftAsync(badEndless);
                await db.SaveDraftAsync(CreateDraft(isTutorial: true));

                var menuVm = new MenuViewModel(db, loc);
                await menuVm.RefreshDraftStateAsync();

                Assert.IsFalse(menuVm.CanContinue);
                Assert.IsTrue(menuVm.HasTutorialDraft);
                Assert.IsNull(await db.GetDraftAsync(isTutorial: false));
                Assert.IsNotNull(await db.GetDraftAsync(isTutorial: true));

                // 2. Несовместимый черновик обучения также удаляется при проверке меню
                var badTutorial = new GameDraft
                {
                    Id = GameDraft.TutorialDraftId,
                    SchemaVersion = 0,
                    IsTutorial = true,
                    PayloadJson = "{broken"
                };
                await db.SaveDraftAsync(badTutorial);
                await menuVm.RefreshDraftStateAsync();

                Assert.IsFalse(menuVm.HasTutorialDraft);
                Assert.IsNull(await db.GetDraftAsync(isTutorial: true));

                // 3. Несовместимый черновик удаляется при попытке восстановления в GameViewModel
                await db.SaveDraftAsync(badEndless);
                var gameVm = new GameViewModel(isTutorial: false, showCompletionModal: false, null, null, db);
                bool restored = await gameVm.TryRestoreDraftAsync();

                Assert.IsFalse(restored);
                Assert.IsNull(await db.GetDraftAsync(isTutorial: false));
            }
            finally
            {
                try { if (File.Exists(dbPath)) File.Delete(dbPath); } catch { }
            }
        }
    }
}
