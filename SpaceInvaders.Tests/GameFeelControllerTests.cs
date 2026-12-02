using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SpaceInvaders.Models.Enemies;
using SpaceInvaders.Rendering;
using SpaceInvaders.Services;

namespace SpaceInvaders.Tests
{
    [TestClass]
    public sealed class GameFeelControllerTests
    {
        [TestMethod]
        public void OnEnemyKilled_AddsTraumaTriggersHitStopSpawnsSparksAndPopup()
        {
            // Arrange
            var feel = new GameFeelController();
            var rng = new DeterministicRng(123UL);
            var diver = new DiverEnemy(0, 100, 140, 34, 34, points: 40, maxHp: 25);

            // Act
            feel.OnEnemyKilled(diver, rng);

            // Assert
            Assert.AreEqual(0.35, feel.Trauma, 0.001);
            Assert.AreEqual(0.035, feel.HitStopTimer, 0.001);
            Assert.AreEqual(GameFeelController.ActiveHitStopTimeScale, feel.TimeScale, 0.001);
            Assert.AreEqual(14, feel.HitSparks.Count(s => s.Life > 0f), "Diver kill should spawn 14 hit sparks.");
            Assert.AreEqual(1, feel.ScorePopups.Count(p => p.Life > 0f && p.Points == 40), "Kill should spawn +40 score popup.");
        }

        [TestMethod]
        public void TriggerHitStop_RespectsCooldownAntispam()
        {
            // Arrange
            var feel = new GameFeelController();
            feel.TriggerHitStop(0.025);
            feel.StepRealTime(0.030); // HitStop expires, cooldown remains > 0

            // Act
            feel.TriggerHitStop(0.025);

            // Assert
            Assert.AreEqual(0.0, feel.HitStopTimer, 0.0001, "Hit-stop must not retrigger during cooldown.");
            Assert.AreEqual(1.0, feel.TimeScale, 0.0001);
        }

        [TestMethod]
        public void StepRealTime_UpdatesShakeRecoilSparksAndDecaysTrauma()
        {
            // Arrange
            var feel = new GameFeelController();
            var rng = new DeterministicRng(55UL);
            feel.OnPlayerFire();
            feel.OnEnemyKilled(new ScoutEnemy(0, 0, 120, 120, 36, 34, 25, 20), rng);
            double initialTrauma = feel.Trauma;
            float initialRecoil = feel.PlayerRecoilY;

            // Act
            double simDt = feel.StepRealTime(0.016);

            // Assert
            Assert.IsTrue(simDt < 0.016, "Simulation dt must be slowed while hit-stop is active.");
            Assert.IsTrue(feel.Trauma < initialTrauma, "Trauma should decay over real time.");
            Assert.IsTrue(feel.PlayerRecoilY < initialRecoil, "Recoil should decay over real time.");
            Assert.IsTrue(feel.ShakeOffsetX != 0f || feel.ShakeOffsetY != 0f, "Active trauma should produce shake offset.");
        }

        [TestMethod]
        public void GameRenderer_Dispose_CanBeCalledMultipleTimesSafely()
        {
            // Arrange
            var renderer = new GameRenderer();

            // Act & Assert
            renderer.Dispose();
            renderer.Dispose();
        }
    }
}
