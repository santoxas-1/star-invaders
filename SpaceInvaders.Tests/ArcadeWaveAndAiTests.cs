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
        public void GetAiTier_ScalesAcrossFourTiersUpToWaveEightPlus()
        {
            Assert.AreEqual(1, EnemyAiCoordinator.GetAiTier(1));
            Assert.AreEqual(1, EnemyAiCoordinator.GetAiTier(2));
            Assert.AreEqual(2, EnemyAiCoordinator.GetAiTier(3));
            Assert.AreEqual(2, EnemyAiCoordinator.GetAiTier(4));
            Assert.AreEqual(3, EnemyAiCoordinator.GetAiTier(5));
            Assert.AreEqual(3, EnemyAiCoordinator.GetAiTier(7));
            Assert.AreEqual(4, EnemyAiCoordinator.GetAiTier(8));
            Assert.AreEqual(4, EnemyAiCoordinator.GetAiTier(12));
        }

        [TestMethod]
        public void TryAcquireDiveSlot_RespectsFourTierConcurrencyAndStagger()
        {
            // Arrange
            var world = new BattleWorld { IsEndlessAiEnabled = true, CurrentWaveNumber = 2 };
            var d1 = new DiverEnemy(0, 80, 140, 28, 42, 40, 25) { AiTier = 1 };
            var d2 = new DiverEnemy(1, 200, 140, 28, 42, 40, 25) { AiTier = 1 };
            var d3 = new DiverEnemy(2, 260, 140, 28, 42, 40, 25) { AiTier = 4 };
            world.AddEnemy(d1);
            world.AddEnemy(d2);
            world.AddEnemy(d3);

            // Act & Assert: Tier 1 allows max 1 concurrent diver
            Assert.IsTrue(world.EnemyAi.TryAcquireDiveSlot(d1, world), "First diver should acquire slot.");
            d1.BehaviorState = EnemyBehaviorState.Telegraphing;

            world.EnemyAi.Step(EnemyAiCoordinator.DiverTelegraphStaggerSeconds + 0.1, world);
            Assert.IsFalse(world.EnemyAi.TryAcquireDiveSlot(d2, world), "Tier 1 must reject second concurrent diver.");

            // Tier 3 allows 2 concurrent divers once stagger window passes
            d2.AiTier = 3;
            Assert.IsTrue(world.EnemyAi.TryAcquireDiveSlot(d2, world), "Tier 3 should allow second concurrent diver after stagger.");
            d2.BehaviorState = EnemyBehaviorState.Telegraphing;

            // Tier 4 allows 3 concurrent divers once stagger window passes
            world.EnemyAi.Step(EnemyAiCoordinator.DiverTelegraphStaggerSeconds + 0.1, world);
            Assert.IsTrue(world.EnemyAi.TryAcquireDiveSlot(d3, world), "Tier 4 should allow third concurrent diver.");
        }

        [TestMethod]
        public void ScoutEnemy_DoesNotDodgePlayerBullet_AndShowsPreFireFlashBeforeFiring()
        {
            // Arrange
            var world = new BattleWorld { IsEndlessAiEnabled = true, CurrentWaveNumber = 4 };
            var player = new Player(150, 480, 62, 44, 195);
            var scout = new ScoutEnemy(0, 0, 160, 150, 36, 34, 25, 20)
            {
                BehaviorState = EnemyBehaviorState.Patrol,
                HomeX = 160,
                HomeY = 150,
                TargetX = 160,
                TargetY = 150,
                ShootTimer = 0.05,
                AiTier = 2
            };
            world.AddEnemy(scout);
            world.AddBullet(new Bullet(175, 210, 4, 14, -400, isFromPlayer: true, velocityX: 0, damage: 10, kind: BulletKind.PlayerLaser));

            // Act: step past ShootTimer into PreFire window
            world.EnemyAi.Step(0.06, world);
            scout.Update(world, player, 0.06);

            // Assert: enters pre-fire telegraph before spawning bullet, and stays synchronized with SquadSwayPhase (no abrupt dodge jump)
            double expectedX = BattleWorld.ClampX(160 + Math.Sin(world.EnemyAi.SquadSwayPhase) * 18.0, scout.Width, 24);
            Assert.AreEqual(expectedX, scout.X, 0.25, "Scout should follow smooth squad sway without abrupt bullet-dodge jump.");
            Assert.IsTrue(scout.PreFireTimer > 0, "Scout must enter pre-fire telegraph flash before shooting.");
            Assert.AreEqual(1, world.Bullets.Count, "Bullet must not spawn until pre-fire flash completes.");

            // Complete pre-fire window
            scout.Update(world, player, EnemyAiCoordinator.ScoutPreFireSeconds + 0.02);
            Assert.AreEqual(0.0, scout.PreFireTimer, 0.001);
            Assert.AreEqual(2, world.Bullets.Count, "Enemy plasma bullet should spawn once pre-fire flash finishes.");
        }

        [TestMethod]
        public void ScoutEnemy_SynchronizedSway_RebalancesAndDescendsSafely()
        {
            // Arrange
            var world = new BattleWorld { IsEndlessAiEnabled = true, CurrentWaveNumber = 5 };
            var player = new Player(150, 480, 62, 44, 195);
            world.EnemyAi.OnWaveStarted(4);

            var left = new ScoutEnemy(0, 0, 50, 140, 36, 34, 25, 40)
            {
                BehaviorState = EnemyBehaviorState.Patrol,
                HomeX = 50,
                HomeY = 140,
                TargetX = 50,
                TargetY = 140,
                ShootTimer = 10
            };
            var right = new ScoutEnemy(0, 1, 274, 140, 36, 34, 25, 40)
            {
                BehaviorState = EnemyBehaviorState.Patrol,
                HomeX = 274,
                HomeY = 140,
                TargetX = 274,
                TargetY = 140,
                ShootTimer = 10
            };
            world.AddEnemy(left);
            world.AddEnemy(right);

            // Act: simulate 18 seconds of patrol (triggers rebalance since 2 <= 4*0.65 and pressure descent > 10s)
            for (int i = 0; i < 360; i++)
            {
                world.EnemyAi.Step(0.05, world);
                left.Update(world, player, 0.05);
                right.Update(world, player, 0.05);
            }

            // Assert
            Assert.IsTrue(left.TargetX > 50.0 && right.TargetX < 274.0, "Surviving scouts should rebalance slightly closer to center.");
            Assert.IsTrue(left.Y > 140.0, "Scouts should gradually descend during prolonged patrol.");
            Assert.IsTrue(left.Y + left.Height <= EnemyAiCoordinator.ScoutMaxSafeBottomY + 0.01, "Scouts must stop at safe upper boundary.");
        }

        [TestMethod]
        public void DiverEnemy_LocksLeadTargetWithinLockWindow()
        {
            // Arrange
            var world = new BattleWorld { IsEndlessAiEnabled = true, CurrentWaveNumber = 5 };
            var player = new Player(150, 480, 62, 44, 195);
            var diver = new DiverEnemy(0, 150, 150, 28, 42, 40, 25)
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
        public void DiverEnemy_OnMiss_ReturnsToSafeFlankAwayFromPlayer()
        {
            // Arrange
            var world = new BattleWorld { IsEndlessAiEnabled = true, CurrentWaveNumber = 4 };
            var player = new Player(149, 480, 62, 44, 195); // center ~180
            var diver = new DiverEnemy(0, 166, GameConfig.VirtualHeight + 50, 28, 42, 40, 25)
            {
                BehaviorState = EnemyBehaviorState.Diving,
                HomeX = 166,
                HomeY = 170,
                Vx = 0,
                Vy = 260
            };
            world.AddEnemy(diver);

            // Act
            diver.Update(world, player, 0.05);

            // Assert
            Assert.AreEqual(EnemyBehaviorState.Entering, diver.BehaviorState);
            double returnCenter = diver.X + diver.Width * 0.5;
            double playerCenter = player.X + player.Width * 0.5;
            Assert.IsTrue(Math.Abs(returnCenter - playerCenter) >= 58.0,
                $"Missed diver must return to a safe flank away from player center ({playerCenter}), got {returnCenter}.");
        }

        [TestMethod]
        public void DiverEnemy_Tier4_TriggersCoordinatedCrossDivePair()
        {
            // Arrange
            var world = new BattleWorld { IsEndlessAiEnabled = true, CurrentWaveNumber = 8 };
            var player = new Player(149, 480, 62, 44, 195);
            var leftDiver = new DiverEnemy(0, 54, 180, 28, 42, 40, 25)
            {
                BehaviorState = EnemyBehaviorState.Patrol,
                HomeX = 54,
                HomeY = 180,
                TargetX = 54,
                TargetY = 180,
                StateTimer = 0.02,
                AiTier = 4
            };
            var rightDiver = new DiverEnemy(1, 278, 180, 28, 42, 40, 25)
            {
                BehaviorState = EnemyBehaviorState.Patrol,
                HomeX = 278,
                HomeY = 180,
                TargetX = 278,
                TargetY = 180,
                StateTimer = 0.40,
                AiTier = 4
            };
            world.AddEnemy(leftDiver);
            world.AddEnemy(rightDiver);

            // Act
            leftDiver.Update(world, player, 0.05);

            // Assert
            Assert.AreEqual(EnemyBehaviorState.Telegraphing, leftDiver.BehaviorState);
            Assert.AreEqual(EnemyBehaviorState.Telegraphing, rightDiver.BehaviorState);
            Assert.IsTrue(Math.Abs(leftDiver.TargetX - rightDiver.TargetX) >= 76.0,
                $"Cross-dive pair must leave a safe escape corridor between targets ({leftDiver.TargetX} vs {rightDiver.TargetX}).");
        }

        [TestMethod]
        public void DiverEnemy_Tier3_ChargesFasterWhenPlayerEdgeCamping()
        {
            // Arrange
            var world = new BattleWorld { IsEndlessAiEnabled = true, CurrentWaveNumber = 5 };
            var edgePlayer = new Player(8, 480, 62, 44, 195);
            var centerPlayer = new Player(149, 480, 62, 44, 195);

            var edgeDiver = new DiverEnemy(0, 80, 170, 28, 42, 40, 25)
            {
                BehaviorState = EnemyBehaviorState.Patrol,
                HomeX = 80,
                StateTimer = 2.0,
                AiTier = 3
            };
            var centerDiver = new DiverEnemy(0, 80, 170, 28, 42, 40, 25)
            {
                BehaviorState = EnemyBehaviorState.Patrol,
                HomeX = 80,
                StateTimer = 2.0,
                AiTier = 3
            };

            // Act
            edgeDiver.Update(world, edgePlayer, 0.4);
            centerDiver.Update(world, centerPlayer, 0.4);

            // Assert
            Assert.IsTrue(edgeDiver.StateTimer < centerDiver.StateTimer,
                "Tier 3 diver should charge dive faster when player camps near screen edge.");
        }

        [TestMethod]
        public void IsLastStand_IsDisabledForCalmWaveEnding()
        {
            // Arrange
            var world = new BattleWorld { IsEndlessAiEnabled = true, CurrentWaveNumber = 6 };
            world.AddEnemy(new ScoutEnemy(0, 0, 50, 120, 36, 34, 25, 20));

            // Assert
            Assert.IsFalse(world.EnemyAi.IsLastStand(world), "Last-Stand speedup must stay disabled for calm wave endings.");
        }

        [TestMethod]
        public void ArcadeWaveDirector_Wave5Plus_SpawnsSecondEchelonAfter70PercentCleared()
        {
            // Arrange
            var world = new BattleWorld();
            world.SetSeed(123456UL);
            var director = new ArcadeWaveDirector();
            director.SetWaveNumber(4);

            // Act: spawn wave 5
            director.SpawnNextWave(world);
            int initialCount = world.Enemies.Count;

            Assert.IsTrue(director.HasPendingEchelon, "Wave 5+ must queue a second echelon.");
            Assert.IsFalse(director.TrySpawnSecondEchelon(world), "Second echelon must wait until ~70% of first echelon is defeated.");

            // Defeat enough enemies to leave <= 30%
            int keepAlive = Math.Max(1, (int)Math.Floor(initialCount * 0.30));
            for (int i = keepAlive; i < world.Enemies.Count; i++)
            {
                world.Enemies[i].IsAlive = false;
            }

            bool spawned = director.TrySpawnSecondEchelon(world);

            // Assert
            Assert.IsTrue(spawned, "Second echelon should deploy once <= 30% of first echelon remains.");
            Assert.IsFalse(director.HasPendingEchelon);
            Assert.IsTrue(world.Enemies.Count > initialCount, "Second echelon should add reinforcement enemies.");
        }

        [TestMethod]
        public void VanguardInEndlessForTests_FiresTwinBulletsInEndlessMode()
        {
            // Arrange
            Assert.IsTrue(GameConfig.UseVanguardInEndlessForTests, "Test flag should temporarily enable Vanguard in endless mode.");
            var director = new TutorialDirector();
            var player = new Player(149, 480, 62, 44, 195, 100, 100);
            director.Reset(player, isTutorial: false);

            // Act
            director.Update(0.05, player, isTouching: true, isArriving: false);

            // Assert: Vanguard shoots 2 bullets per volley
            int playerBullets = 0;
            for (int i = 0; i < director.World.Bullets.Count; i++)
            {
                if (director.World.Bullets[i].IsFromPlayer) playerBullets++;
            }
            Assert.AreEqual(2, playerBullets, "Temporary Vanguard test profile should fire 2 wing cannons in endless mode.");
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
