using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SpaceInvaders.Models;
using SpaceInvaders.Models.Enemies;
using SpaceInvaders.Services;

namespace SpaceInvaders.Tests
{
    [TestClass]
    public sealed class ArcadeWaveAndAiTests
    {
        [TestMethod]
        public void SpawnNextWave_WithSameSeed_ProducesIdenticalFormationsAndPositions()
        {
            // Arrange
            var worldA = new BattleWorld();
            worldA.SetSeed(424242UL);
            var dirA = new ArcadeWaveDirector();

            var worldB = new BattleWorld();
            worldB.SetSeed(424242UL);
            var dirB = new ArcadeWaveDirector();

            // Act
            for (int w = 0; w < 4; w++)
            {
                worldA.Enemies.Clear();
                worldB.Enemies.Clear();
                dirA.SpawnNextWave(worldA);
                dirB.SpawnNextWave(worldB);

                // Assert
                Assert.AreEqual(dirA.LastFormation, dirB.LastFormation, $"Formation mismatch at wave {w + 1}.");
                Assert.AreEqual(worldA.Enemies.Count, worldB.Enemies.Count, $"Enemy count mismatch at wave {w + 1}.");
                for (int i = 0; i < worldA.Enemies.Count; i++)
                {
                    Assert.AreEqual(worldA.Enemies[i].Type, worldB.Enemies[i].Type);
                    Assert.AreEqual(worldA.Enemies[i].TargetX, worldB.Enemies[i].TargetX, 0.001);
                    Assert.AreEqual(worldA.Enemies[i].TargetY, worldB.Enemies[i].TargetY, 0.001);
                }
            }
        }

        [TestMethod]
        public void SpawnNextWave_NeverRepeatsSameFormationConsecutively()
        {
            // Arrange
            var world = new BattleWorld();
            world.SetSeed(9001UL);
            var director = new ArcadeWaveDirector();
            director.SpawnNextWave(world);
            WaveFormationType previous = director.LastFormation;

            // Act & Assert
            for (int wave = 2; wave <= 12; wave++)
            {
                world.Enemies.Clear();
                director.SpawnNextWave(world);
                Assert.AreNotEqual(previous, director.LastFormation, $"Formation repeated consecutively on wave {wave}.");
                Assert.AreEqual(ArcadeWaveDirector.WaveBannerDurationSeconds, director.WaveBannerTimer, 0.001);
                previous = director.LastFormation;
            }
        }

        [TestMethod]
        public void TryAcquireDiveSlot_RespectsTierConcurrencyAndStagger()
        {
            // Arrange
            var world = new BattleWorld { IsEndlessAiEnabled = true, CurrentWaveNumber = 2 };
            var d1 = new DiverEnemy(0, 80, 140, 34, 34, 40, 25) { AiTier = 1 };
            var d2 = new DiverEnemy(1, 200, 140, 34, 34, 40, 25) { AiTier = 1 };
            world.AddEnemy(d1);
            world.AddEnemy(d2);

            // Act & Assert: Tier 1 allows max 1 concurrent diver
            Assert.IsTrue(world.EnemyAi.TryAcquireDiveSlot(d1, world), "First diver should acquire slot.");
            d1.BehaviorState = EnemyBehaviorState.Telegraphing;

            world.EnemyAi.Step(EnemyAiCoordinator.DiverTelegraphStaggerSeconds + 0.1);
            Assert.IsFalse(world.EnemyAi.TryAcquireDiveSlot(d2, world), "Tier 1 must reject second concurrent diver.");

            // Tier 3 allows 2 concurrent divers once stagger window passes
            d2.AiTier = 3;
            Assert.IsTrue(world.EnemyAi.TryAcquireDiveSlot(d2, world), "Tier 3 should allow second concurrent diver after stagger.");
        }

        [TestMethod]
        public void ScoutEnemy_Tier2_DodgesThreateningPlayerBullet()
        {
            // Arrange
            var world = new BattleWorld { IsEndlessAiEnabled = true, CurrentWaveNumber = 3 };
            var player = new Player(150, 480, 62, 44, 195);
            var scout = new ScoutEnemy(0, 0, 160, 150, 36, 34, 25, 20)
            {
                BehaviorState = EnemyBehaviorState.Patrol,
                TargetX = 160,
                TargetY = 150,
                ShootTimer = 10,
                AiTier = 2
            };
            world.AddEnemy(scout);
            world.AddBullet(new Bullet(175, 210, 4, 14, -400, isFromPlayer: true, velocityX: 0, damage: 10, kind: BulletKind.PlayerLaser));

            // Act: 1st tick detects bullet and starts dodge; 2nd tick advances strafe offset
            scout.Update(world, player, 0.05);
            scout.Update(world, player, 0.05);

            // Assert
            Assert.IsTrue(scout.DodgeTimer > 0, "Tier 2 scout should start dodge strafe when player bullet threatens.");
            Assert.IsTrue(scout.DodgeCooldown > 0, "Dodge cooldown must be set after triggering dodge.");
            Assert.IsTrue(Math.Abs(scout.DodgeOffsetX) > 0, $"Dodge offset should shift horizontally, got {scout.DodgeOffsetX}.");
        }

        [TestMethod]
        public void DiverEnemy_LocksLeadTargetWithinLockWindow()
        {
            // Arrange
            var world = new BattleWorld { IsEndlessAiEnabled = true, CurrentWaveNumber = 5 };
            var player = new Player(150, 480, 62, 44, 195);
            var diver = new DiverEnemy(0, 150, 150, 34, 34, 40, 25)
            {
                BehaviorState = EnemyBehaviorState.Telegraphing,
                StateTimer = 0.25, // <= DiverLeadLockRemainingSeconds (0.35)
                TargetX = 180,
                TargetY = 500,
                AiTier = 3
            };

            // Act: move player far away while diver is inside lock window
            player.SetPosition(20, 480, 0, GameConfig.VirtualWidth, 0, 640);
            diver.Update(world, player, 0.05);

            // Assert
            Assert.IsTrue(diver.LeadLocked, "Diver must lock lead target when remaining telegraph time <= 0.35s.");
            Assert.AreEqual(180, diver.TargetX, 0.001, "Locked TargetX must not track sudden player movement right before dive.");
        }

        [TestMethod]
        public void IsLastStand_ActivatesOnlyWhenEndlessAiEnabledAndAtMostTwoAlive()
        {
            // Arrange
            var world = new BattleWorld { IsEndlessAiEnabled = true, CurrentWaveNumber = 4 };
            world.AddEnemy(new ScoutEnemy(0, 0, 50, 120, 36, 34, 25, 20));
            world.AddEnemy(new ScoutEnemy(0, 1, 150, 120, 36, 34, 25, 20));
            world.AddEnemy(new ScoutEnemy(0, 2, 250, 120, 36, 34, 25, 20));

            Assert.IsFalse(world.EnemyAi.IsLastStand(world), "Three alive enemies should not trigger Last-Stand.");

            // Act
            world.Enemies[2].IsAlive = false;

            // Assert
            Assert.IsTrue(world.EnemyAi.IsLastStand(world), "Two alive enemies in endless mode must trigger Last-Stand.");

            world.IsEndlessAiEnabled = false;
            Assert.IsFalse(world.EnemyAi.IsLastStand(world), "Last-Stand must remain disabled outside endless mode.");
        }

        [TestMethod]
        public void DebugSettings_SetPendingEndlessLaunch_ConsumesOnceAndClampsWave()
        {
            // Arrange
            DebugSettings.SetPendingEndlessLaunch(waveNumber: 0, seed: 777UL, forcedFormation: WaveFormationType.VeeWedge);

            // Act
            var first = DebugSettings.ConsumePendingEndlessLaunch();
            var second = DebugSettings.ConsumePendingEndlessLaunch();

            // Assert
            Assert.IsNotNull(first);
            Assert.AreEqual(1, first.WaveNumber);
            Assert.AreEqual(777UL, first.Seed);
            Assert.AreEqual(WaveFormationType.VeeWedge, first.ForcedFormation);
            Assert.IsNull(second);
        }
    }
}
