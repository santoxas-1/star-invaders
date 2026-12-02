using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SpaceInvaders.Models;
using SpaceInvaders.Services;
using SpaceInvaders.ViewModels;
using Xamarin.Forms;

namespace SpaceInvaders.Tests
{
    [TestClass]
    public class TzClosureTests
    {
        private sealed class FakeScoreService : IScoreService
        {
            private readonly List<ScoreRecord> _records;
            public int SessionBestScore { get; private set; }

            public FakeScoreService(List<ScoreRecord> records = null)
            {
                _records = records ?? new List<ScoreRecord>();
            }

            public void UpdateSessionScore(int score)
            {
                if (score > SessionBestScore) SessionBestScore = score;
            }

            public Task<ScoreRecord> SaveGameScoreAsync(int score, int wave, Difficulty difficulty) =>
                Task.FromResult(new ScoreRecord { Score = score, Wave = wave, Difficulty = (int)difficulty });

            public Task<List<ScoreRecord>> GetTopScoresAsync(int limit = 10) =>
                Task.FromResult(_records);
        }

        private sealed class TestLocService : ILocalizationService
        {
            public event System.Action<string> LanguageChanged;
            public string CurrentLanguage => "ru";
            public CultureInfo CurrentCulture => new CultureInfo("ru-RU");
            public void SetLanguage(string languageCode) => LanguageChanged?.Invoke(languageCode);
            public string GetString(string key) => key == "Scores_WaveFormat" ? "Волна {0}" : key;
            public ImageSource GetBannerImage() => null;
        }

        [TestMethod]
        public void OnScreenControlsLayout_EvaluatesSimultaneousMoveAndFire()
        {
            const float vw = 360f;
            const float vh = 640f;

            var left = OnScreenControlsLayout.GetLeftButtonRect(vh);
            var right = OnScreenControlsLayout.GetRightButtonRect(vh);
            var fire = OnScreenControlsLayout.GetFireButtonRect(vw, vh);

            var simultaneous = OnScreenControlsLayout.EvaluateTouches(new[]
            {
                (left.X + left.Width * 0.5f, left.Y + left.Height * 0.5f),
                (fire.X + fire.Width * 0.5f, fire.Y + fire.Height * 0.5f)
            }, vw, vh);

            Assert.IsTrue(simultaneous.LeftHeld);
            Assert.IsFalse(simultaneous.RightHeld);
            Assert.IsTrue(simultaneous.FireHeld);

            var switchRight = OnScreenControlsLayout.EvaluateTouches(new[]
            {
                (right.X + right.Width * 0.5f, right.Y + right.Height * 0.5f)
            }, vw, vh);

            Assert.IsFalse(switchRight.LeftHeld);
            Assert.IsTrue(switchRight.RightHeld);
            Assert.IsFalse(switchRight.FireHeld);
        }

        [TestMethod]
        public async Task ScoresViewModel_EmptyDatabase_DoesNotInsertSampleScores()
        {
            var vm = new ScoresViewModel(new FakeScoreService(), null, new TestLocService());
            await vm.LoadScoresAsync();

            Assert.AreEqual(0, vm.Scores.Count);
            Assert.IsFalse(vm.HasScores);
            Assert.AreEqual("0", vm.BestScoreText);
            Assert.AreEqual("0", vm.TotalRunsText);
        }

        [TestMethod]
        public async Task ScoresViewModel_FormatsWaveAndSummary_WithoutDifficulty()
        {
            var records = new List<ScoreRecord>
            {
                new ScoreRecord { Score = 1250, Wave = 5, DateUtc = "2026-12-01T10:00:00Z" },
                new ScoreRecord { Score = 450, Wave = 2, DateUtc = "2026-12-01T09:00:00Z" }
            };
            var vm = new ScoresViewModel(new FakeScoreService(records), null, new TestLocService());
            await vm.LoadScoresAsync();

            Assert.IsTrue(vm.HasScores);
            Assert.AreEqual(2, vm.Scores.Count);
            Assert.AreEqual("#1", vm.Scores[0].RankText);
            Assert.AreEqual("Волна 5", vm.Scores[0].WaveText);
            Assert.AreEqual("2", vm.TotalRunsText);
        }

        private sealed class FakeThemeService : IThemeService
        {
            public string CurrentTheme { get; private set; } = "light";
            public event System.Action<string> ThemeChanged;

            public void SetTheme(string theme)
            {
                CurrentTheme = theme;
                ThemeChanged?.Invoke(theme);
            }
        }

        [TestMethod]
        public void ResultsViewModel_ApplyQueryAttributes_SetsScoreWaveAndRecord()
        {
            var vm = new ResultsViewModel(new FakeScoreService(), null, new TestLocService());
            vm.ApplyQueryAttributes(new Dictionary<string, string>
            {
                { "score", "1540" },
                { "wave", "4" },
                { "isNewRecord", "true" }
            });

            Assert.AreEqual(1540, vm.Score);
            Assert.AreEqual(4, vm.Wave);
            Assert.IsTrue(vm.IsNewRecord);
            Assert.AreEqual(1540, vm.BestScore);
        }

        private sealed class SwitchableLocService : ILocalizationService
        {
            private string _lang = "ru";
            public event System.Action<string> LanguageChanged;
            public string CurrentLanguage => _lang;
            public CultureInfo CurrentCulture => new CultureInfo(_lang == "en" ? "en-US" : "ru-RU");
            public void SetLanguage(string languageCode)
            {
                _lang = languageCode;
                LanguageChanged?.Invoke(languageCode);
            }
            public string GetString(string key) => $"{_lang}:{key}";
            public ImageSource GetBannerImage() => null;
        }

        [TestMethod]
        public void SettingsViewModel_UpdatesInactivePillColors_WhenThemeSwitchesLightToDark()
        {
            var themeService = new FakeThemeService();
            var vm = new SettingsViewModel(themeService, new TestLocService());

            Assert.IsTrue(vm.IsLightTheme);
            var lightThemeActiveBg = vm.LightThemePill.Background;
            var englishInactiveOnLight = vm.EnglishPill.Background;
            Assert.AreEqual(Color.FromHex("#1F6FEB"), lightThemeActiveBg);
            Assert.AreEqual(Color.FromHex("#EEF3F8"), englishInactiveOnLight);

            vm.SelectThemeCommand.Execute("dark");

            Assert.IsTrue(vm.IsDarkTheme);
            Assert.AreEqual(Color.FromHex("#1F6FEB"), vm.DarkThemePill.Background);
            Assert.AreEqual(Color.FromHex("#1A2230"), vm.LightThemePill.Background);
            Assert.AreEqual(Color.FromHex("#1A2230"), vm.EnglishPill.Background);
        }

        [TestMethod]
        public void DebugMenus_RebuildLocalizedItems_AndAllCatalogKeysExist()
        {
            var loc = new SwitchableLocService();
            var hubVm = new DebugMenuViewModel(loc);
            var tutVm = new DebugTutorialViewModel(loc);

            Assert.AreEqual(1, hubVm.Categories.Count);
            Assert.AreEqual("ru:Debug_CatTutorialTitle", hubVm.Categories[0].Title);
            Assert.AreEqual(6, tutVm.Slides.Count);
            Assert.AreEqual(17, tutVm.Step1.Count + tutVm.Step2.Count + tutVm.Step3.Count + tutVm.Final.Count);
            Assert.AreEqual("ru:Debug_Slide_Intro1_Title", tutVm.Slides[0].Title);

            loc.SetLanguage("en");
            Assert.AreEqual("en:Debug_CatTutorialTitle", hubVm.Categories[0].Title);
            Assert.AreEqual("en:Debug_Slide_Intro1_Title", tutVm.Slides[0].Title);

            var rm = new System.Resources.ResourceManager("SpaceInvaders.Resources.Strings.AppResources", typeof(DebugCatalog).Assembly);
            foreach (var slide in DebugCatalog.Slides)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(rm.GetString(slide.TitleKey, new CultureInfo("ru"))), slide.TitleKey);
                Assert.IsFalse(string.IsNullOrWhiteSpace(rm.GetString(slide.TitleKey, new CultureInfo("en"))), slide.TitleKey);
                Assert.IsFalse(string.IsNullOrWhiteSpace(rm.GetString(slide.NoteKey, new CultureInfo("ru"))), slide.NoteKey);
                Assert.IsFalse(string.IsNullOrWhiteSpace(rm.GetString(slide.NoteKey, new CultureInfo("en"))), slide.NoteKey);
            }
            foreach (var m in DebugCatalog.Moments)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(rm.GetString(m.TitleKey, new CultureInfo("ru"))), m.TitleKey);
                Assert.IsFalse(string.IsNullOrWhiteSpace(rm.GetString(m.TitleKey, new CultureInfo("en"))), m.TitleKey);
                Assert.IsFalse(string.IsNullOrWhiteSpace(rm.GetString(m.NoteKey, new CultureInfo("ru"))), m.NoteKey);
                Assert.IsFalse(string.IsNullOrWhiteSpace(rm.GetString(m.NoteKey, new CultureInfo("en"))), m.NoteKey);
            }
        }
        private sealed class FakeDatabaseService : IDatabaseService
        {
            private GameDraft _endlessDraft;
            private GameDraft _tutorialDraft;
            public Task InitAsync() => Task.CompletedTask;
            public Task<int> AddScoreAsync(ScoreRecord record) => Task.FromResult(1);
            public Task<List<ScoreRecord>> GetTopScoresAsync(int limit = 10) => Task.FromResult(new List<ScoreRecord>());
            public Task<List<ScoreRecord>> GetAllScoresAsync() => Task.FromResult(new List<ScoreRecord>());
            public Task SaveDraftAsync(GameDraft draft)
            {
                if (draft != null)
                {
                    if (draft.IsTutorial) _tutorialDraft = draft;
                    else _endlessDraft = draft;
                }
                return Task.CompletedTask;
            }
            public Task<GameDraft> GetDraftAsync(bool isTutorial = false) =>
                Task.FromResult(isTutorial ? _tutorialDraft : _endlessDraft);
            public Task DeleteDraftAsync(bool isTutorial = false)
            {
                if (isTutorial) _tutorialDraft = null;
                else _endlessDraft = null;
                return Task.CompletedTask;
            }
            public Task SetSettingAsync(string key, string value) => Task.CompletedTask;
            public Task<string> GetSettingAsync(string key, string defaultValue = null) => Task.FromResult(defaultValue);
        }

        [TestMethod]
        public async Task GameViewModel_ResumeFromDraft_StartsThreeSecondCountdown()
        {
            Assert.AreEqual(1.0, BalanceService.Current.Config.Timings.CountdownStepDurationSeconds, 0.001);
            LocalizationResourceManager.Instance.Initialize(new TestLocService());

            var db = new FakeDatabaseService();
            var initialVm = new GameViewModel(false, false, null, null, db);
            await initialVm.SaveDraftAsync();

            var resumedVm = new GameViewModel(false, false, null, null, db);
            bool restored = await resumedVm.TryRestoreDraftAsync();

            Assert.IsTrue(restored);
            Assert.IsTrue(resumedVm.IsCountingDown);
        }

        [TestMethod]
        public void AboutViewModel_UsesLocalizedAppName_Icon_AndTechSpecs()
        {
            var rm = new System.Resources.ResourceManager("SpaceInvaders.Resources.Strings.AppResources", typeof(AboutViewModel).Assembly);
            var ru = new CultureInfo("ru");
            var en = new CultureInfo("en");

            Assert.AreEqual("КОСМИЧЕСКИЕ ЗАХВАТЧИКИ", rm.GetString("About_AppName", ru));
            Assert.AreEqual("STAR INVADERS", rm.GetString("About_AppName", en));
            Assert.IsFalse(rm.GetString("About_Project", ru).Contains("★"));
            Assert.IsFalse(rm.GetString("About_Project", en).Contains("★"));

            string[] specKeys =
            {
                "About_SpecFrameworkLabel", "About_SpecFrameworkValue",
                "About_SpecCoreLabel", "About_SpecCoreValue",
                "About_SpecPlatformLabel", "About_SpecPlatformValue",
                "About_SpecGraphicsLabel", "About_SpecGraphicsValue",
                "About_SpecArchLabel", "About_SpecArchValue",
                "About_SpecStorageLabel", "About_SpecStorageValue"
            };
            foreach (string key in specKeys)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(rm.GetString(key, ru)), key);
                Assert.IsFalse(string.IsNullOrWhiteSpace(rm.GetString(key, en)), key);
            }

            var loc = new SwitchableLocService();
            var vm = new AboutViewModel(null, loc);

            Assert.IsNotNull(vm.AppIconSource);
            Assert.IsFalse(string.IsNullOrWhiteSpace(vm.Version));
            Assert.AreEqual(6, vm.TechSpecs.Count);
            Assert.IsTrue(vm.TechSpecs[0].ShowDivider);
            Assert.IsFalse(vm.TechSpecs[5].ShowDivider);
            Assert.AreEqual("ru:About_AppName", vm.AppName);

            loc.SetLanguage("en");
            Assert.AreEqual("en:About_AppName", vm.AppName);
            Assert.AreEqual("en:About_SpecFrameworkLabel", vm.TechSpecs[0].Label);
        }

        [TestMethod]
        public void GameViewModel_PauseRestart_ShowsAndCancelsConfirmation_InBothModes()
        {
            LocalizationResourceManager.Instance.Initialize(new TestLocService());
            var db = new FakeDatabaseService();

            // Бесконечный режим
            var endlessVm = new GameViewModel(false, false, null, null, db);
            endlessVm.PauseCommand.Execute(null);
            Assert.IsTrue(endlessVm.IsPaused);
            Assert.IsFalse(endlessVm.IsRestartConfirmVisible);

            endlessVm.RestartFromPauseCommand.Execute(null);
            Assert.IsTrue(endlessVm.IsRestartConfirmVisible);

            endlessVm.CancelRestartCommand.Execute(null);
            Assert.IsFalse(endlessVm.IsRestartConfirmVisible);
            Assert.IsTrue(endlessVm.IsPaused);

            // Обучение
            var tutorialVm = new GameViewModel(true, false, null, null, db);
            bool restartIntroFired = false;
            tutorialVm.RequestRestartTutorialFromIntro += () => restartIntroFired = true;

            tutorialVm.PauseCommand.Execute(null);
            tutorialVm.RestartFromPauseCommand.Execute(null);
            Assert.IsTrue(tutorialVm.IsRestartConfirmVisible);
            Assert.IsFalse(restartIntroFired);

            tutorialVm.ConfirmRestartCommand.Execute(null);
            Assert.IsFalse(tutorialVm.IsRestartConfirmVisible);
            Assert.IsTrue(restartIntroFired);
        }
    }
}
