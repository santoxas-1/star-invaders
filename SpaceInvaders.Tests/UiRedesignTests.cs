using System;
using System.Collections.Generic;
using System.Globalization;
using System.Resources;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SpaceInvaders.Models;
using SpaceInvaders.Services;
using SpaceInvaders.ViewModels;
using Xamarin.Forms;

namespace SpaceInvaders.Tests
{
    [TestClass]
    public class UiRedesignTests
    {
        private sealed class FakeScoreService : IScoreService
        {
            public List<ScoreRecord> Records { get; } = new List<ScoreRecord>();
            public int SessionBestScore { get; private set; }

            public void UpdateSessionScore(int score)
            {
                if (score > SessionBestScore) SessionBestScore = score;
            }

            public Task<ScoreRecord> SaveGameScoreAsync(int score, int wave)
            {
                UpdateSessionScore(score);
                var rec = new ScoreRecord { Score = score, Wave = wave, DateUtc = DateTime.UtcNow.ToString("o") };
                Records.Add(rec);
                return Task.FromResult(rec);
            }

            public Task<List<ScoreRecord>> GetTopScoresAsync(int limit = 10) =>
                Task.FromResult(new List<ScoreRecord>(Records));
        }

        private sealed class FakeOnlineService : IOnlineLeaderboardService
        {
            public OnlineLeaderboardSnapshot Snapshot { get; set; }
            public Task<bool> UpdatePlayerNameAsync(string callsign, CancellationToken ct = default) => Task.FromResult(true);
            public Task<bool> SubmitScoreAsync(int score, int wave, CancellationToken ct = default) => Task.FromResult(true);
            public Task<bool> FlushPendingScoreAsync(CancellationToken ct = default) => Task.FromResult(true);
            public Task<OnlineLeaderboardSnapshot> GetLeaderboardAsync(int count = 50, CancellationToken ct = default) =>
                Task.FromResult(Snapshot);
        }

        private sealed class FakeThemeService : IThemeService
        {
            public string CurrentTheme { get; private set; } = "dark";
            public event Action<string> ThemeChanged;
            public void SetTheme(string theme)
            {
                CurrentTheme = theme;
                ThemeChanged?.Invoke(theme);
            }
        }

        private sealed class SwitchableLocService : ILocalizationService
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

            public string GetString(string key) => _rm.GetString(key, CurrentCulture);
            public ImageSource GetBannerImage() => null;
        }

        [TestMethod]
        public async Task ScoresViewModel_SwitchesBetweenOnlineAndLocalTabs_AndSetsRankContrast()
        {
            var scoreService = new FakeScoreService();
            await scoreService.SaveGameScoreAsync(1800, 6);

            var online = new FakeOnlineService
            {
                Snapshot = new OnlineLeaderboardSnapshot
                {
                    IsOnline = true,
                    TopEntries = new List<OnlineLeaderboardEntry>
                    {
                        new OnlineLeaderboardEntry { Rank = 1, Score = 5000, Wave = 12, PlayerName = "Ace" },
                        new OnlineLeaderboardEntry { Rank = 4, Score = 1200, Wave = 3, PlayerName = "Rook" }
                    }
                }
            };

            var vm = new ScoresViewModel(scoreService, null, new SwitchableLocService(), online, null);
            Assert.AreEqual(2, vm.ModeTabs.Count);
            Assert.IsTrue(vm.IsOnlineTabSelected);

            await vm.LoadScoresAsync();
            Assert.IsTrue(vm.IsOnlineMode);
            Assert.AreEqual(2, vm.Scores.Count);
            Assert.AreEqual(Color.FromHex("#16202A"), vm.Scores[0].RankTextColor);
            Assert.AreEqual(Color.White, vm.Scores[1].RankTextColor);

            vm.SelectedTabKey = "local";
            await Task.Delay(50);
            Assert.IsFalse(vm.IsOnlineTabSelected);
            Assert.IsFalse(vm.IsOnlineMode);
            Assert.AreEqual(2, vm.Scores.Count, "Онлайн-топ остаётся на своей вкладке");
            Assert.AreEqual(1, vm.LocalScores.Count);
            Assert.AreEqual(1800, vm.LocalScores[0].Score);
            Assert.IsTrue(vm.LocalHasScores);
            Assert.IsFalse(vm.ShowEmptyState);
        }

        [TestMethod]
        public async Task ScoresViewModel_InvalidCallsign_TriggersErrorShakeEvent()
        {
            var vm = new ScoresViewModel(new FakeScoreService(), null, new SwitchableLocService(), new FakeOnlineService(), null);
            int shakes = 0;
            vm.RequestCallsignErrorShake += () => shakes++;

            vm.CallsignDraft = "A";
            await vm.SaveCallsignAndReloadAsync();

            Assert.AreEqual(1, shakes);
            Assert.IsTrue(vm.HasCallsignError);
        }

        [TestMethod]
        public void SettingsViewModel_ExposesTabLists_RebuildsOnLanguageChange_AndUnsubscribesOnCleanup()
        {
            var theme = new FakeThemeService();
            var loc = new SwitchableLocService();
            var vm = new SettingsViewModel(theme, loc);

            Assert.AreEqual(3, vm.ThemeTabs.Count);
            Assert.AreEqual(2, vm.LanguageTabs.Count);
            Assert.AreEqual(2, vm.ControlSchemeTabs.Count);
            Assert.AreEqual("Тёмная", vm.ThemeTabs[0].Title);

            vm.SelectedLanguageKey = "en";
            Assert.AreEqual("Dark", vm.ThemeTabs[0].Title);

            vm.Cleanup();
            loc.SetLanguage("ru");
            Assert.AreEqual("Dark", vm.ThemeTabs[0].Title);
        }

        [TestMethod]
        public void DebugMenuViewModel_ManagesEightTabsExclusively()
        {
            var vm = new DebugMenuViewModel(new SwitchableLocService(), new FakeThemeService());
            Assert.AreEqual(8, vm.DebugTabs.Count);
            Assert.IsTrue(vm.IsShipTabSelected);
            Assert.IsFalse(vm.IsTutorialTabSelected);
            Assert.AreEqual("ship", vm.DebugTabs[0].Key);
            Assert.AreEqual("cheats", vm.DebugTabs[1].Key);
            Assert.AreEqual("shop", vm.DebugTabs[2].Key);
            Assert.AreEqual("sounds", vm.DebugTabs[3].Key);

            vm.SelectedTabKey = "cheats";
            Assert.IsTrue(vm.IsCheatsTabSelected);
            Assert.IsFalse(vm.IsShipTabSelected);

            vm.SelectedTabKey = "sounds";
            Assert.IsTrue(vm.IsSoundsTabSelected);
            Assert.IsFalse(vm.IsCheatsTabSelected);

            vm.SelectedTabKey = "endless";
            Assert.IsFalse(vm.IsTutorialTabSelected);
            Assert.IsTrue(vm.IsEndlessTabSelected);
            Assert.IsFalse(vm.IsUpdatesTabSelected);
            Assert.IsFalse(vm.IsProfileTabSelected);
            Assert.IsFalse(vm.IsShopTabSelected);
            Assert.IsFalse(vm.IsSoundsTabSelected);

            vm.SelectedTabKey = "profile";
            Assert.IsTrue(vm.IsProfileTabSelected);
            Assert.IsFalse(vm.IsEndlessTabSelected);

            vm.SelectedTabKey = "shop";
            Assert.IsTrue(vm.IsShopTabSelected);
            Assert.IsFalse(vm.IsProfileTabSelected);
        }

        [TestMethod]
        public void OnScreenControlsLayout_LeftAndRightHitBoxes_DoNotOverlap()
        {
            const float vh = 640f;
            var left = OnScreenControlsLayout.GetLeftButtonRect(vh);
            var right = OnScreenControlsLayout.GetRightButtonRect(vh);

            float leftMaxX = left.X + left.Width + OnScreenControlsLayout.TouchPadding;
            float rightMinX = right.X - OnScreenControlsLayout.TouchPadding;
            Assert.IsTrue(leftMaxX < rightMinX, $"Left ({leftMaxX}) and Right ({rightMinX}) touch zones must not overlap");
        }

        [TestMethod]
        public void NewLocalizationKeys_ExistInBothRussianAndEnglish()
        {
            var loc = new SwitchableLocService();
            string[] keys =
            {
                "Scores_TabOnline", "Scores_TabLocal", "Scores_RunsLabel",
                "Scores_BadgeOnline", "Scores_BadgeOffline", "Scores_EmptyLocal",
                "Scores_OfflineTitle", "Scores_OfflineHint", "Scores_BtnRetry", "Scores_BtnOpenLocal",
                "Scores_CallsignA11yFormat", "Scores_CallsignUnsetA11y", "Scores_CallsignLockedA11yFormat",
                "About_BtnUpToDate", "About_BtnUpToDateDev", "About_BtnUpdateError",
                "Debug_TabTutorial", "Debug_TabWaves", "Debug_TabUpdates", "Debug_TabProfile",
                "A11y_Pause", "A11y_Refresh"
            };

            foreach (string key in keys)
            {
                loc.SetLanguage("ru");
                Assert.IsFalse(string.IsNullOrWhiteSpace(loc.GetString(key)), $"Missing RU key: {key}");

                loc.SetLanguage("en");
                Assert.IsFalse(string.IsNullOrWhiteSpace(loc.GetString(key)), $"Missing EN key: {key}");
            }
        }

        [TestMethod]
        public void MenuViewModel_SetPanelOverlayActive_DrawsBackgroundCleanly()
        {
            var vm = new MenuViewModel(null, new SwitchableLocService());
            using (var surface = SkiaSharp.SKSurface.Create(new SkiaSharp.SKImageInfo(120, 200)))
            {
                vm.SetPanelOverlayActive(true);
                vm.DrawBackground(surface.Canvas, 120, 200);

                vm.SetPanelOverlayActive(false, pulseStars: false);
                vm.DrawBackground(surface.Canvas, 120, 200);
            }
            vm.StopBackgroundLoop();
        }

        private sealed class DelayedOnlineService : IOnlineLeaderboardService
        {
            public TaskCompletionSource<OnlineLeaderboardSnapshot> Tcs { get; } = new TaskCompletionSource<OnlineLeaderboardSnapshot>();
            public Task<bool> UpdatePlayerNameAsync(string callsign, CancellationToken ct = default) => Task.FromResult(true);
            public Task<bool> SubmitScoreAsync(int score, int wave, CancellationToken ct = default) => Task.FromResult(true);
            public Task<bool> FlushPendingScoreAsync(CancellationToken ct = default) => Task.FromResult(true);
            public Task<OnlineLeaderboardSnapshot> GetLeaderboardAsync(int count = 50, CancellationToken ct = default) => Tcs.Task;
        }

        [TestMethod]
        public async Task ScoresViewModel_SwitchingToLocalWhileOnlineInFlight_IgnoresStaleOnlineResponse()
        {
            var scoreService = new FakeScoreService();
            await scoreService.SaveGameScoreAsync(2400, 9);
            var online = new DelayedOnlineService();
            var vm = new ScoresViewModel(scoreService, null, new SwitchableLocService(), online, null);

            var initialLoad = vm.LoadScoresAsync();
            Assert.IsTrue(vm.IsLoading);

            vm.SelectedTabKey = "local";
            await Task.Delay(50);

            online.Tcs.SetResult(new OnlineLeaderboardSnapshot { IsOnline = false, ErrorMessage = "Timeout" });
            await initialLoad;
            await Task.Delay(50);

            Assert.IsFalse(vm.IsOnlineTabSelected);
            Assert.IsFalse(vm.ShowOfflineEmptyState);
            Assert.AreEqual(0, vm.Scores.Count, "Устаревший онлайн-ответ не должен попасть на вкладку");
            Assert.AreEqual(1, vm.LocalScores.Count);
            Assert.AreEqual(2400, vm.LocalScores[0].Score);
        }

        private sealed class FakeUpdateService : IUpdateService
        {
            public string CurrentVersionName => "0.6021";
            public int CurrentVersionCode => 60021;
            public UpdateCheckResult NextResult { get; set; }

            public bool ShouldAutoCheckOnMenuAppear() => false;
            public void MarkAutoCheckAttempted() { }
            public void CleanupOldDownloads() { }

            public Task<UpdateCheckResult> CheckForUpdatesAsync(CancellationToken ct = default) =>
                Task.FromResult(NextResult);

            public Task<string> DownloadUpdateAsync(AppUpdateInfo update, IProgress<UpdateDownloadProgress> progress = null, CancellationToken ct = default) =>
                Task.FromResult<string>(null);
        }

        [TestMethod]
        public async Task AboutViewModel_ShowsResultInsideButton_AndResetsAfterDelay()
        {
            var updateService = new FakeUpdateService
            {
                NextResult = UpdateCheckResult.UpToDate()
            };
            var vm = new AboutViewModel(null, new SwitchableLocService(), updateService)
            {
                UpdateButtonResetDelayMs = 80
            };

            Assert.AreEqual("none", vm.UpdateButtonTone);
            Assert.AreEqual("ПРОВЕРИТЬ ОБНОВЛЕНИЯ", vm.CheckUpdatesButtonText);

            await vm.CheckUpdatesAsync();
            Assert.AreEqual("success", vm.UpdateButtonTone);
            StringAssert.Contains(vm.CheckUpdatesButtonText, "АКТУАЛЬНАЯ");
            Assert.IsFalse(vm.CheckUpdatesButtonText.Contains("✓"));

            await Task.Delay(180);
            Assert.AreEqual("none", vm.UpdateButtonTone);
            Assert.AreEqual("ПРОВЕРИТЬ ОБНОВЛЕНИЯ", vm.CheckUpdatesButtonText);

            updateService.NextResult = UpdateCheckResult.Error("Timeout");
            await vm.CheckUpdatesAsync();
            Assert.AreEqual("error", vm.UpdateButtonTone);
            StringAssert.Contains(vm.CheckUpdatesButtonText, "ОШИБКА");

            vm.Cleanup();
        }

        [TestMethod]
        public void MenuViewModel_BannerTransition_HasNonOverlappingFadeAndReturnEaseOut()
        {
            MenuViewModel.EvaluateBannerTransition(0f, isHiding: true, out float hideStartY, out float hideStartAlpha);
            MenuViewModel.EvaluateBannerTransition(0.40f, isHiding: true, out _, out float hideMidAlpha);
            MenuViewModel.EvaluateBannerTransition(1f, isHiding: true, out float hideEndY, out float hideEndAlpha);
            Assert.AreEqual(0f, hideStartY, 0.01f);
            Assert.AreEqual(1f, hideStartAlpha, 0.01f);
            Assert.AreEqual(0f, hideMidAlpha, 0.001f);
            Assert.AreEqual(-140f, hideEndY, 0.01f);
            Assert.AreEqual(0f, hideEndAlpha, 0.01f);

            // При возврате (1 -> 0) первые 40% пути баннер остаётся скрытым, чтобы не накладываться на уезжающую панель
            MenuViewModel.EvaluateBannerTransition(0.70f, isHiding: false, out _, out float earlyReturnAlpha);
            Assert.AreEqual(0f, earlyReturnAlpha, 0.001f);

            MenuViewModel.EvaluateBannerTransition(0.25f, isHiding: false, out float lateReturnY, out float lateReturnAlpha);
            Assert.IsTrue(lateReturnY > -10f && lateReturnY < 0f, $"Unexpected lateReturnY: {lateReturnY}");
            Assert.IsTrue(lateReturnAlpha > 0.7f && lateReturnAlpha <= 1f, $"Unexpected lateReturnAlpha: {lateReturnAlpha}");
        }

        [TestMethod]
        public void UpdatePromptStrings_ButtonAndDownloadHintAreLocalizedWithoutGitHub()
        {
            var loc = new SwitchableLocService();
            loc.SetLanguage("ru");
            Assert.AreEqual("ОБНОВИТЬ", loc.GetString("Update_BtnUpdate"));
            Assert.AreEqual("Загружаем установочный файл", loc.GetString("Update_DownloadingHint"));

            loc.SetLanguage("en");
            Assert.AreEqual("UPDATE", loc.GetString("Update_BtnUpdate"));
            Assert.AreEqual("Downloading installer", loc.GetString("Update_DownloadingHint"));
        }

        [TestMethod]
        public void MenuViewModel_StarImpulse_RampsUpFromOneWithoutInstantSpike()
        {
            float atZero = MenuViewModel.EvaluateStarImpulseMultiplier(0f, 0.56f);
            float atPeak = MenuViewModel.EvaluateStarImpulseMultiplier(0.12f, 0.56f);
            float atEnd = MenuViewModel.EvaluateStarImpulseMultiplier(0.56f, 0.56f);

            Assert.AreEqual(1f, atZero, 0.001f);
            Assert.IsTrue(atPeak > 1.8f && atPeak < 3.0f, $"Unexpected peak multiplier: {atPeak}");
            Assert.AreEqual(1f, atEnd, 0.001f);
        }
    }
}
