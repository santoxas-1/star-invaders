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
        private sealed class EmptyScoreService : IScoreService
        {
            public int SessionBestScore { get; private set; }
            public void UpdateSessionScore(int score)
            {
                if (score > SessionBestScore) SessionBestScore = score;
            }

            public Task<ScoreRecord> SaveGameScoreAsync(int score, int wave, Difficulty difficulty) =>
                Task.FromResult(new ScoreRecord { Score = score, Wave = wave, Difficulty = (int)difficulty });

            public Task<List<ScoreRecord>> GetTopScoresAsync(int limit = 10) =>
                Task.FromResult(new List<ScoreRecord>());
        }

        private sealed class TestLocService : ILocalizationService
        {
            public event System.Action<string> LanguageChanged;
            public string CurrentLanguage => "ru";
            public CultureInfo CurrentCulture => new CultureInfo("ru-RU");
            public void SetLanguage(string languageCode) => LanguageChanged?.Invoke(languageCode);
            public string GetString(string key) => key;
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
            var vm = new ScoresViewModel(new EmptyScoreService(), null, new TestLocService());
            await vm.LoadScoresAsync();

            Assert.AreEqual(0, vm.Scores.Count);
            Assert.IsFalse(vm.HasScores);
        }

        [TestMethod]
        public void ResultsViewModel_ApplyQueryAttributes_SetsScoreWaveAndRecord()
        {
            var vm = new ResultsViewModel(new EmptyScoreService(), null, new TestLocService());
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
    }
}
