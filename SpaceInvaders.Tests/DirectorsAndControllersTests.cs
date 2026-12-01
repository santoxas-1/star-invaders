using Microsoft.VisualStudio.TestTools.UnitTesting;
using SpaceInvaders.Models;
using SpaceInvaders.Services;

namespace SpaceInvaders.Tests
{
    [TestClass]
    public class DirectorsAndControllersTests
    {
        [TestMethod]
        public void ArcadeWaveDirector_SpawnsScoutsOnWave1_AndDiversOnWave2()
        {
            var world = new BattleWorld();
            var arcade = new ArcadeWaveDirector();

            arcade.SpawnNextWave(world);
            Assert.AreEqual(1, arcade.WaveNumber);
            int wave1Count = world.CountAliveEnemies();
            Assert.IsTrue(wave1Count > 0);

            world.Clear();
            arcade.SpawnNextWave(world);
            Assert.AreEqual(2, arcade.WaveNumber);
            Assert.IsTrue(world.CountAliveEnemies() > wave1Count);
        }

        [TestMethod]
        public void TutorialDirector_DebugJumpSwitchesStagesCleanly()
        {
            var director = new TutorialDirector();
            var player = new Player(150, 480, 62, 44, 195);

            director.DebugJumpTo(DebugMoment.TutorialBoss, player);
            Assert.AreEqual(TutorialStage.BossFight, director.Stage);
            Assert.IsNotNull(director.ActiveBoss);
            Assert.IsTrue(player.WeaponsEnabled);

            director.Reset(player, isTutorial: false, deferArcadeStart: false);
            Assert.AreEqual(TutorialStage.ArcadeEndless, director.Stage);
            Assert.AreEqual(1, director.ArcadeWaveNumber);
            Assert.IsTrue(director.World.HasAliveEnemies());
        }

        [TestMethod]
        public void DialogController_TypesAndCompletesCleanly()
        {
            var dialog = new DialogController();
            dialog.Start("Привет", SlideMood.Alert);

            Assert.IsTrue(dialog.IsVisible);
            Assert.IsTrue(dialog.IsTyping);
            Assert.AreEqual(string.Empty, dialog.VisibleText);

            Assert.IsTrue(dialog.Update(0.1, charsPerSecond: 20));
            Assert.AreEqual("Пр", dialog.VisibleText);

            Assert.IsTrue(dialog.Complete());
            Assert.IsFalse(dialog.IsTyping);
            Assert.AreEqual("Привет", dialog.VisibleText);

            dialog.Hide();
            Assert.IsFalse(dialog.IsVisible);
        }

        [TestMethod]
        public void KeyboardService_FiresMovementFireAndPauseEvents()
        {
            var keyboard = new KeyboardService();
            int leftDown = 0, leftUp = 0, rightDown = 0, fireDown = 0, pauseDown = 0;

            keyboard.OnLeftKeyDown += () => leftDown++;
            keyboard.OnLeftKeyUp += () => leftUp++;
            keyboard.OnRightKeyDown += () => rightDown++;
            keyboard.OnFireKeyDown += () => fireDown++;
            keyboard.OnPauseKeyDown += () => pauseDown++;

            keyboard.HandleKeyDown(29); // A
            keyboard.HandleKeyUp(29);
            keyboard.HandleKeyDown(22); // DpadRight
            keyboard.HandleKeyDown(62); // Space
            keyboard.HandleKeyDown(111); // Escape

            Assert.AreEqual(1, leftDown);
            Assert.AreEqual(1, leftUp);
            Assert.AreEqual(1, rightDown);
            Assert.AreEqual(1, fireDown);
            Assert.AreEqual(1, pauseDown);
        }
    }
}
