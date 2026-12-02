using System;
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
    public class HudScoreCounterTests
    {
        private sealed class SwitchableLocService : ILocalizationService
        {
            private string _lang = "ru";
            public event Action<string> LanguageChanged;
            public string CurrentLanguage => _lang;
            public CultureInfo CurrentCulture => new CultureInfo(_lang == "en" ? "en-US" : "ru-RU");

            public void SetLanguage(string languageCode)
            {
                _lang = languageCode;
                LanguageChanged?.Invoke(languageCode);
            }

            public string GetString(string key) => key;
            public ImageSource GetBannerImage() => null;
        }

        private sealed class FakeDatabaseService : IDatabaseService
        {
            private GameDraft _endlessDraft;
            private GameDraft _tutorialDraft;

            public Task InitAsync() => Task.CompletedTask;
            public Task<int> AddScoreAsync(ScoreRecord record) => Task.FromResult(1);
            public Task<System.Collections.Generic.List<ScoreRecord>> GetTopScoresAsync(int limit = 10) =>
                Task.FromResult(new System.Collections.Generic.List<ScoreRecord>());
            public Task<System.Collections.Generic.List<ScoreRecord>> GetAllScoresAsync() =>
                Task.FromResult(new System.Collections.Generic.List<ScoreRecord>());
            public Task<GameDraft> GetDraftAsync(bool isTutorial) =>
                Task.FromResult(isTutorial ? _tutorialDraft : _endlessDraft);
            public Task SaveDraftAsync(GameDraft draft)
            {
                if (draft.IsTutorial) _tutorialDraft = draft;
                else _endlessDraft = draft;
                return Task.CompletedTask;
            }
            public Task DeleteDraftAsync(bool isTutorial)
            {
                if (isTutorial) _tutorialDraft = null;
                else _endlessDraft = null;
                return Task.CompletedTask;
            }
            public Task SetSettingAsync(string key, string value) => Task.CompletedTask;
            public Task<string> GetSettingAsync(string key, string defaultValue = null) => Task.FromResult(defaultValue);
        }

        [TestMethod]
        public void ShowScoreCounter_IsVisibleOnlyOutsideTutorial()
        {
            LocalizationResourceManager.Instance.Initialize(new SwitchableLocService());

            var tutorialVm = new GameViewModel(isTutorial: true, showCompletionModal: false, null, null, null);
            var endlessVm = new GameViewModel(isTutorial: false, showCompletionModal: false, null, null, null);

            Assert.IsFalse(tutorialVm.ShowScoreCounter);
            Assert.IsTrue(endlessVm.ShowScoreCounter);
            Assert.AreEqual("0", endlessVm.ScoreText);
        }

        [TestMethod]
        public async Task TopHud_RemainsVisible_AndDimmedOrInactive_OnPauseCountdownAndGameOver()
        {
            LocalizationResourceManager.Instance.Initialize(new SwitchableLocService());
            var db = new FakeDatabaseService();

            var endlessVm = new GameViewModel(isTutorial: false, showCompletionModal: false, null, null, db);
            Assert.IsTrue(endlessVm.IsPauseButtonVisible);
            Assert.IsTrue(endlessVm.ShowPauseButton);
            Assert.AreEqual(1.0, endlessVm.TopHudOpacity, 0.001);

            // Пауза: шестерёнка и счётчик не скрываются, но приглушаются и неактивны
            endlessVm.PauseCommand.Execute(null);
            Assert.IsTrue(endlessVm.IsPaused);
            Assert.IsTrue(endlessVm.IsPauseButtonVisible);
            Assert.IsTrue(endlessVm.ShowScoreCounter);
            Assert.IsFalse(endlessVm.ShowPauseButton);
            Assert.IsTrue(endlessVm.IsTopHudBlocked);
            Assert.IsTrue(endlessVm.TopHudOpacity < 1.0);

            // Продолжение -> отсчёт 3-2-1: оба элемента затемнены (TopHudOpacity < 1) и шестерёнка отключена
            endlessVm.ResumeCommand.Execute(null);
            Assert.IsTrue(endlessVm.IsCountingDown);
            Assert.IsTrue(endlessVm.IsPauseButtonVisible);
            Assert.IsTrue(endlessVm.ShowScoreCounter);
            Assert.IsFalse(endlessVm.ShowPauseButton);
            Assert.IsTrue(endlessVm.IsTopHudBlocked);
            Assert.IsTrue(endlessVm.TopHudOpacity < 1.0);

            // После завершения отсчёта яркость и активность возвращаются
            endlessVm.StepSimulation(3.5);
            Assert.IsFalse(endlessVm.IsCountingDown);
            Assert.IsTrue(endlessVm.ShowPauseButton);
            Assert.IsFalse(endlessVm.IsTopHudBlocked);
            Assert.AreEqual(1.0, endlessVm.TopHudOpacity, 0.001);

            // Game Over: шестерёнка и счётчик остаются видимыми, затемнёнными и неактивными
            endlessVm.Director.World.RestoreScore(420);
            await endlessVm.SaveDraftAsync();
            // Первый удар по полному щиту гасится щитом, поэтому для добивания корпуса сбрасываем щит
            endlessVm.Player.Shield = 0;
            endlessVm.Player.InvulnTimer = 0;
            endlessVm.Director.World.DamagePlayer(endlessVm.Player, 9999);
            await Task.Delay(30);

            Assert.IsTrue(endlessVm.IsGameOver);
            Assert.IsTrue(endlessVm.IsPauseButtonVisible);
            Assert.IsTrue(endlessVm.ShowScoreCounter);
            Assert.IsFalse(endlessVm.ShowPauseButton);
            Assert.IsTrue(endlessVm.IsTopHudBlocked);
            Assert.IsTrue(endlessVm.TopHudOpacity < 1.0);
            Assert.AreEqual("420", endlessVm.ScoreText);
        }

        [TestMethod]
        public void ScoreHud_RollsSmoothly_PulsesOnGain_AndSnapsOnPause()
        {
            var loc = new SwitchableLocService();
            LocalizationResourceManager.Instance.Initialize(loc);

            var vm = new GameViewModel(isTutorial: false, showCompletionModal: false, null, null, null);
            int pulseCount = 0;
            vm.RequestScorePulse += () => pulseCount++;

            vm.Director.World.RestoreScore(1250);
            vm.StepSimulation(0.016);

            Assert.AreEqual(1, pulseCount);
            Assert.AreNotEqual("0", vm.ScoreText);

            // Прокрутка за несколько кадров доводит значение до точных 1 250
            for (int i = 0; i < 60; i++)
            {
                vm.StepSimulation(0.016);
            }
            string expectedRu = 1250.ToString("N0", new CultureInfo("ru-RU"));
            Assert.AreEqual(expectedRu, vm.ScoreText);

            // Смена языка переформатирует разделитель разрядов
            loc.SetLanguage("en");
            string expectedEn = 1250.ToString("N0", new CultureInfo("en-US"));
            Assert.AreEqual(expectedEn, vm.ScoreText);

            // Мгновенная синхронизация при паузе, даже если добег ещё не закончился
            vm.Director.World.RestoreScore(2500);
            vm.StepSimulation(0.016);
            Assert.AreEqual(2, pulseCount);
            vm.PauseCommand.Execute(null);
            Assert.AreEqual(2500.ToString("N0", new CultureInfo("en-US")), vm.ScoreText);
        }

        [TestMethod]
        public async Task ScoreHud_ShowsRestoredDraftScoreImmediately()
        {
            var loc = new SwitchableLocService();
            LocalizationResourceManager.Instance.Initialize(loc);
            var db = new FakeDatabaseService();

            var initialVm = new GameViewModel(isTutorial: false, showCompletionModal: false, null, null, db);
            initialVm.Director.World.RestoreScore(3400);
            await initialVm.SaveDraftAsync();

            var restoredVm = new GameViewModel(isTutorial: false, showCompletionModal: false, null, null, db);
            bool restored = await restoredVm.TryRestoreDraftAsync();

            Assert.IsTrue(restored);
            Assert.IsTrue(restoredVm.IsCountingDown);
            Assert.AreEqual(3400.ToString("N0", new CultureInfo("ru-RU")), restoredVm.ScoreText);
        }
    }
}
