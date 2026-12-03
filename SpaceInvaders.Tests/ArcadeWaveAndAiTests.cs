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

            // Assert: enters pre-fire telegraph before spawning bullet, and stays near anchor without abrupt dodge jump
            Assert.IsTrue(Math.Abs(scout.X - 160.0) < 1.5, $"Scout should follow smooth sway without abrupt bullet-dodge jump, got X={scout.X}.");
            Assert.IsTrue(scout.PreFireTimer > 0, "Scout must enter pre-fire telegraph flash before shooting.");
            Assert.AreEqual(1, world.Bullets.Count, "Bullet must not spawn until pre-fire flash completes.");

            // Complete pre-fire window
            scout.Update(world, player, EnemyAiCoordinator.ScoutPreFireSeconds + 0.02);
            Assert.AreEqual(0.0, scout.PreFireTimer, 0.001);
            Assert.AreEqual(2, world.Bullets.Count, "Enemy plasma bullet should spawn once pre-fire flash finishes.");
        }

        [TestMethod]
        public void ScoutEnemy_SynchronizedSway_NeverStacksAndDescendsSafely()
        {
            // Arrange: two Scouts spawned right next to each other on same Y should softly separate
            var world = new BattleWorld { IsEndlessAiEnabled = true, CurrentWaveNumber = 5 };
            var player = new Player(150, 480, 62, 44, 195);
            world.EnemyAi.OnWaveStarted(4);

            var left = new ScoutEnemy(0, 0, 140, 140, 36, 34, 25, 40)
            {
                BehaviorState = EnemyBehaviorState.Patrol,
                HomeX = 140,
                HomeY = 140,
                TargetX = 140,
                TargetY = 140,
                ShootTimer = 10
            };
            var right = new ScoutEnemy(0, 1, 150, 140, 36, 34, 25, 40)
            {
                BehaviorState = EnemyBehaviorState.Patrol,
                HomeX = 150,
                HomeY = 140,
                TargetX = 150,
                TargetY = 140,
                ShootTimer = 10
            };
            world.AddEnemy(left);
            world.AddEnemy(right);

            // Act: simulate 18 seconds of patrol (tests soft separation and safe descent > 12s)
            for (int i = 0; i < 360; i++)
            {
                world.EnemyAi.Step(0.05, world);
                left.Update(world, player, 0.05);
                right.Update(world, player, 0.05);
            }

            // Assert
            Assert.IsTrue(Math.Abs(right.X - left.X) >= 40.0,
                $"Overlapping scouts must softly separate instead of stacking ({left.X} vs {right.X}).");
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
        public void DiverEnemy_OnMiss_ReturnsToSafeFlankAndPersistsHomeXWithoutTeleporting()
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

            // Act: miss triggers return to safe flank
            diver.Update(world, player, 0.05);
            double returnX = diver.X;

            Assert.AreEqual(EnemyBehaviorState.Entering, diver.BehaviorState);
            double returnCenter = returnX + diver.Width * 0.5;
            double playerCenter = player.X + player.Width * 0.5;
            Assert.IsTrue(Math.Abs(returnCenter - playerCenter) >= 58.0,
                $"Missed diver must return to a safe flank away from player center ({playerCenter}), got {returnCenter}.");
            Assert.AreEqual(returnX, diver.HomeX, 0.001, "HomeX must update to returnX so diver does not teleport on Patrol entry.");

            // Complete Entering -> Patrol transition and verify no cross-screen teleport
            for (int i = 0; i < 60 && diver.BehaviorState == EnemyBehaviorState.Entering; i++)
            {
                diver.Update(world, player, 0.05);
            }
            Assert.AreEqual(EnemyBehaviorState.Patrol, diver.BehaviorState);
            diver.Update(world, player, 0.05);
            Assert.IsTrue(Math.Abs(diver.X - returnX) <= 25.0,
                $"Diver should patrol near its return flank ({returnX}) without teleporting back to 166, got {diver.X}.");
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
        public void ArcadeWaveDirector_HighWaves_SpawnFullSquadAndIndependentReinforcementsWithoutOverlap()
        {
            // Arrange: Wave 8+ spawns full 16-ship main squad + 2 independent reinforcement waves (25 total)
            var world = new BattleWorld();
            world.SetSeed(123456UL);
            var director = new ArcadeWaveDirector();
            director.SetWaveNumber(7);

            // Act: spawn wave 8
            director.SpawnNextWave(world);
            int initialCount = world.Enemies.Count;

            Assert.IsTrue(initialCount >= 14, $"Wave 8 main squad should be full-sized (>= 14), got {initialCount}.");
            Assert.AreEqual(2, director.RemainingReinforcementWaves, "Wave 8+ should queue 2 independent reinforcement waves.");
            Assert.IsFalse(director.TrySpawnSecondEchelon(world), "Reinforcement must wait until mid-wave threshold.");

            // Check no overlapping initial formation scouts
            for (int i = 0; i < world.Enemies.Count; i++)
            {
                if (!(world.Enemies[i] is ScoutEnemy a) || a.IsLoopFlyer) continue;
                for (int j = i + 1; j < world.Enemies.Count; j++)
                {
                    if (!(world.Enemies[j] is ScoutEnemy b) || b.IsLoopFlyer) continue;
                    bool sameX = Math.Abs(a.TargetX - b.TargetX) < 38.0;
                    bool sameY = Math.Abs(a.TargetY - b.TargetY) < 32.0;
                    Assert.IsFalse(sameX && sameY, $"Initial scouts overlapped at ({a.TargetX},{a.TargetY}) and ({b.TargetX},{b.TargetY}).");
                }
            }

            // Defeat ~55% of main squad to reach mid-wave reinforcement threshold
            int targetAlive = director.NextReinforcementTriggerAliveCount;
            for (int i = targetAlive; i < world.Enemies.Count; i++)
            {
                world.Enemies[i].IsAlive = false;
            }

            bool spawnedFirst = director.TrySpawnSecondEchelon(world);
            Assert.IsTrue(spawnedFirst, "First independent reinforcement should spawn at mid-wave.");
            Assert.AreEqual(1, director.RemainingReinforcementWaves);
            int afterFirstCount = world.Enemies.Count;
            Assert.IsTrue(afterFirstCount > initialCount, "Reinforcement 1 should add enemies.");

            // Defeat down to second trigger threshold
            int aliveNow = 0;
            for (int i = 0; i < world.Enemies.Count; i++)
            {
                if (world.Enemies[i].IsAlive)
                {
                    aliveNow++;
                    if (aliveNow > director.NextReinforcementTriggerAliveCount)
                    {
                        world.Enemies[i].IsAlive = false;
                    }
                }
            }

            bool spawnedSecond = director.TrySpawnSecondEchelon(world);
            Assert.IsTrue(spawnedSecond, "Second independent reinforcement should spawn on wave 8+.");
            Assert.AreEqual(0, director.RemainingReinforcementWaves);
            Assert.IsTrue(world.Enemies.Count >= 24, $"Total wave 8+ enemies should reach 24+, got {world.Enemies.Count}.");
        }

        [TestMethod]
        public void DiverEnemy_PatrolArrivalAndBusySlot_NeverJumps()
        {
            // Arrange: an active diver holds the only Tier 1 slot so waiting diver gets rejected at StateTimer=0
            var world = new BattleWorld { IsEndlessAiEnabled = true, CurrentWaveNumber = 2 };
            var player = new Player(149, 480, 62, 44, 195);
            var active = new DiverEnemy(0, 50, 180, 28, 42, 40, 25)
            {
                BehaviorState = EnemyBehaviorState.Telegraphing,
                StateTimer = 5.0,
                AiTier = 1
            };
            var waiting = new DiverEnemy(1, 260, 178, 28, 42, 40, 25)
            {
                BehaviorState = EnemyBehaviorState.Entering,
                HomeX = 260,
                HomeY = 180,
                TargetX = 260,
                TargetY = 180,
                StateTimer = 0.25,
                AiTier = 1
            };
            world.AddEnemy(active);
            world.AddEnemy(waiting);

            double prevX = waiting.X;
            double maxJump = 0.0;

            // Act: step across Entering -> Patrol and through repeated 0.35s slot rejections
            for (int i = 0; i < 60; i++)
            {
                waiting.Update(world, player, 0.02);
                double stepJump = Math.Abs(waiting.X - prevX);
                if (stepJump > maxJump) maxJump = stepJump;
                prevX = waiting.X;
            }

            // Assert: zero abrupt jumps (>= 4px in 20ms)
            Assert.IsTrue(maxJump < 4.0, $"Diver patrol movement must be smooth without jumps, max single-step delta was {maxJump:F2}px.");
        }

        [TestMethod]
        public void ScoutEnemy_LeaderKilled_DisruptsWingmenAndResetsPreFire()
        {
            // Arrange
            var world = new BattleWorld { IsEndlessAiEnabled = true, CurrentWaveNumber = 3 };
            var leader = new ScoutEnemy(0, 0, 160, 140, 36, 34, 25, 40)
            {
                SquadId = 1,
                IsSquadLeader = true,
                BehaviorState = EnemyBehaviorState.Patrol
            };
            var wingman = new ScoutEnemy(0, 1, 110, 140, 36, 34, 25, 40)
            {
                SquadId = 1,
                IsSquadLeader = false,
                BehaviorState = EnemyBehaviorState.Patrol,
                PreFireTimer = 0.15,
                ShootTimer = 0.10
            };
            world.AddEnemy(leader);
            world.AddEnemy(wingman);

            // Act
            leader.IsAlive = false;
            leader.OnKilled(world);

            // Assert
            Assert.IsTrue(wingman.DisruptTimer > 1.0, "Killing squad leader must disrupt same-squad wingmen.");
            Assert.AreEqual(0.0, wingman.PreFireTimer, 0.001, "Disrupted wingman must cancel active pre-fire charge.");
            Assert.IsTrue(wingman.DisruptVx < 0, "Left-side wingman should scatter away from fallen leader.");
        }

        [TestMethod]
        public void ScoutEnemy_Wave3Plus_PerformsFlankSwoopAndReturnsHome()
        {
            // Arrange: нужно >= 3 живых Разведчиков (при <= 2 вылазки не запускаются)
            var world = new BattleWorld { IsEndlessAiEnabled = true, CurrentWaveNumber = 3 };
            world.SetSeed(1234UL);
            var player = new Player(149, 480, 62, 44, 195);
            world.EnemyAi.OnWaveStarted(4, waveNumber: 3, formation: WaveFormationType.Line, waveHasLeader: false, rng: world.Rng);

            var left = new ScoutEnemy(0, 0, 56, 140, 36, 34, 25, 40)
            {
                BehaviorState = EnemyBehaviorState.Patrol,
                HomeX = 56,
                HomeY = 140,
                TargetX = 56,
                TargetY = 140,
                ShootTimer = 10.0,
                AiTier = 2
            };
            var mid1 = new ScoutEnemy(0, 1, 130, 140, 36, 34, 25, 40)
            {
                BehaviorState = EnemyBehaviorState.Patrol,
                HomeX = 130,
                HomeY = 140,
                TargetX = 130,
                TargetY = 140,
                ShootTimer = 10.0,
                AiTier = 2
            };
            var mid2 = new ScoutEnemy(0, 2, 200, 140, 36, 34, 25, 40)
            {
                BehaviorState = EnemyBehaviorState.Patrol,
                HomeX = 200,
                HomeY = 140,
                TargetX = 200,
                TargetY = 140,
                ShootTimer = 10.0,
                AiTier = 2
            };
            var right = new ScoutEnemy(0, 3, 272, 140, 36, 34, 25, 40)
            {
                BehaviorState = EnemyBehaviorState.Patrol,
                HomeX = 272,
                HomeY = 140,
                TargetX = 272,
                TargetY = 140,
                ShootTimer = 10.0,
                AiTier = 2
            };
            world.AddEnemy(left);
            world.AddEnemy(mid1);
            world.AddEnemy(mid2);
            world.AddEnemy(right);

            // Act: запускаем одиночную дугу-вылазку
            bool launched = world.EnemyAi.TryLaunchNextSwoop(world, ScoutSwoopKind.SingleArc);
            Assert.IsTrue(launched, "SingleArc swoop should launch with >= 3 scouts.");

            ScoutEnemy swooper = left.IsSwooping ? left : right;
            Assert.IsTrue(swooper.IsSwooping, "A flank scout must be selected for SingleArc.");
            Assert.AreEqual(ScoutSwoopKind.SingleArc, swooper.SwoopKind);

            double maxYSeen = swooper.Y;
            for (int i = 0; i < 80 && swooper.IsSwooping; i++)
            {
                world.EnemyAi.Step(0.05, world);
                swooper.Update(world, player, 0.05);
                if (swooper.Y > maxYSeen) maxYSeen = swooper.Y;
            }

            // Assert
            Assert.IsFalse(swooper.IsSwooping, "SingleArc swoop should finish cleanly and return to patrol.");
            Assert.IsTrue(maxYSeen > 190.0 && maxYSeen + swooper.Height <= EnemyAiCoordinator.ScoutMaxSwoopBottomY + 0.5,
                $"SingleArc must dip noticeably while staying strictly in upper half Y <= 278 (peak bottom={maxYSeen + swooper.Height}).");
            Assert.IsTrue(world.Bullets.Count >= 1 || swooper.PreFireTimer > 0, "SingleArc swooper should fire 1 aimed shot mid-arc.");
        }

        [TestMethod]
        public void ArcadeWaveDirector_Wave3Plus_SpawnsAtMostOneLeaderAndZeroPermanentLoopFlyers()
        {
            // Arrange & Act: прогоняем 20 разных сидов на 5-й волне
            int wavesWithLeader = 0;
            for (int seed = 1; seed <= 20; seed++)
            {
                var world = new BattleWorld();
                world.SetSeed((ulong)(1000 + seed));
                var director = new ArcadeWaveDirector();
                director.SetWaveNumber(4);

                director.SpawnNextWave(world);

                int leaders = 0;
                int loopFlyers = 0;
                double expectedHp = -1;
                for (int i = 0; i < world.Enemies.Count; i++)
                {
                    if (world.Enemies[i] is ScoutEnemy s)
                    {
                        if (expectedHp < 0) expectedHp = s.MaxHp;
                        Assert.AreEqual(expectedHp, s.MaxHp, 0.001, "Commander must have the exact same MaxHp as regular scouts.");
                        if (s.IsSquadLeader) leaders++;
                        if (s.IsLoopFlyer) loopFlyers++;
                    }
                }

                Assert.IsTrue(leaders <= 1, $"Wave 5 must have at most 1 squad leader, got {leaders}.");
                Assert.AreEqual(0, loopFlyers, "Permanent IsLoopFlyer scouts must be replaced by periodic FigureEight swoops.");
                Assert.AreEqual(leaders == 1, world.EnemyAi.WaveHasLeader);
                if (leaders == 1) wavesWithLeader++;
            }

            Assert.IsTrue(wavesWithLeader > 0 && wavesWithLeader < 20,
                $"Leader spawn on wave 5 (~75%) should be probabilistic across seeds, got {wavesWithLeader}/20.");
        }

        [TestMethod]
        public void ScoutSwarm_TutorialAndWaves1To2_AreCalmWithArcEntryAndNoWaveBreath()
        {
            // 1. Обучение остаётся полностью прежним: прямой спуск без Командира, перестроений и вылазок
            var tutWorld = new BattleWorld { IsEndlessAiEnabled = false, CurrentWaveNumber = 1 };
            var player = new Player(149, 480, 62, 44, 195);
            var tutScout = new ScoutEnemy(0, 0, 120, -20, 36, 34, 25, 20)
            {
                BehaviorState = EnemyBehaviorState.Entering,
                TargetX = 120,
                TargetY = 140,
                ShootTimer = 0.01
            };
            tutWorld.AddEnemy(tutScout);
            tutScout.Update(tutWorld, player, 0.2);
            Assert.AreEqual(120.0, tutScout.X, 0.001, "Tutorial scout must keep straight vertical entry unchanged.");
            Assert.AreEqual(0, tutWorld.Bullets.Count, "Entering scout must not fire before reaching Patrol.");

            // 2. Бесконечные волны 1 и 2: нет Командира, перестроений, вылазок и waveBreath; влёт идёт по дуге
            for (int wave = 1; wave <= 2; wave++)
            {
                var world = new BattleWorld();
                world.SetSeed((ulong)(500 + wave));
                var director = new ArcadeWaveDirector();
                director.SetWaveNumber(wave - 1);
                director.SpawnNextWave(world);

                Assert.IsFalse(world.EnemyAi.WaveHasLeader, $"Wave {wave} must not have a Commander.");

                bool sawCurvedEntry = false;
                for (int step = 0; step < 60; step++)
                {
                    world.EnemyAi.Step(0.05, world);
                    for (int i = 0; i < world.Enemies.Count; i++)
                    {
                        var e = world.Enemies[i];
                        bool wasEntering = e.BehaviorState == EnemyBehaviorState.Entering;
                        e.Update(world, player, 0.05);
                        if (e is ScoutEnemy s && wasEntering && Math.Abs(s.X - s.HomeX) > 2.0)
                        {
                            sawCurvedEntry = true;
                        }
                    }
                }

                Assert.IsTrue(sawCurvedEntry, $"Wave {wave} endless scouts should enter along curved arcs.");

                // Проверяем отсутствие waveBreath и вылазок/перестроений в первые 5 секунд патруля
                var firstScout = world.Enemies[0] as ScoutEnemy;
                Assert.IsNotNull(firstScout);
                Assert.AreEqual(EnemyBehaviorState.Patrol, firstScout.BehaviorState);
                double baselineY = firstScout.HomeY;

                for (int step = 0; step < 80; step++)
                {
                    world.EnemyAi.Step(0.05, world);
                    for (int i = 0; i < world.Enemies.Count; i++)
                    {
                        if (world.Enemies[i] is ScoutEnemy s)
                        {
                            s.ShootTimer = 10.0;
                            s.Update(world, player, 0.05);
                            Assert.IsFalse(s.IsSwooping, $"Wave {wave} must never launch swoops.");
                            Assert.IsFalse(s.IsSquadLeader, $"Wave {wave} must never have a Commander.");
                        }
                    }
                    Assert.IsFalse(world.EnemyAi.IsReforming, $"Wave {wave} must never reform formation.");
                    Assert.AreEqual(baselineY, firstScout.Y, 0.05, $"Wave {wave} patrol Y must stay flat without waveBreath.");
                }
            }
        }

        [TestMethod]
        public void ScoutEnemy_PreFireOnTier2Plus_RotatesNoseTowardAimAngleAndFiresAlongIt()
        {
            // Arrange: игрок справа от разведчика на волне 5 (Tier 3, maxDeg = 14)
            var world = new BattleWorld { IsEndlessAiEnabled = true, CurrentWaveNumber = 5 };
            var player = new Player(260, 480, 62, 44, 195);
            var scout = new ScoutEnemy(0, 0, 80, 140, 36, 34, 25, 40)
            {
                BehaviorState = EnemyBehaviorState.Patrol,
                HomeX = 80,
                HomeY = 140,
                TargetX = 80,
                TargetY = 140,
                ShootTimer = 0.01,
                AiTier = 3
            };
            world.AddEnemy(scout);

            // Act: запуск предвыстрельной фазы и поворот носа к цели
            for (int i = 0; i < 4; i++)
            {
                scout.Update(world, player, 0.04);
            }

            Assert.IsTrue(scout.PreFireTimer > 0, "Scout should still be in pre-fire telegraph.");
            Assert.IsTrue(scout.AimAngleDegrees > 5.0, $"Aim angle toward right-side player should be positive, got {scout.AimAngleDegrees}.");
            Assert.IsTrue(scout.RotationAngle < -2.0, $"Nose rotation toward right-side player must be negative in screen space, got {scout.RotationAngle}.");

            // Завершаем выстрел
            scout.Update(world, player, 0.10);
            Assert.AreEqual(1, world.Bullets.Count);
            Assert.IsTrue(world.Bullets[0].VelocityX > 0, "Bullet should travel toward right-side player along aimed nose direction.");
        }

        [TestMethod]
        public void ScoutSwarm_CommanderDeath_Disrupts3sCancelsReformNoSuccessor_ButNeverInterruptsOrDisablesSwoops()
        {
            // Arrange: волна 5 с живым Командиром, активным перестроением и активной вылазкой у отдельного дрона
            var world = new BattleWorld { IsEndlessAiEnabled = true, CurrentWaveNumber = 5 };
            world.SetSeed(777UL);
            var player = new Player(149, 480, 62, 44, 195);
            world.EnemyAi.OnWaveStarted(5, waveNumber: 5, formation: WaveFormationType.Line, waveHasLeader: true, rng: world.Rng);

            var leader = new ScoutEnemy(0, 0, 162, 114, 36, 34, 25, 40) { BehaviorState = EnemyBehaviorState.Patrol, HomeX = 162, HomeY = 114, TargetX = 162, TargetY = 114, SquadId = 1, IsSquadLeader = true, AiTier = 3, ShootTimer = 10 };
            var wing1 = new ScoutEnemy(0, 1, 90, 114, 36, 34, 25, 40) { BehaviorState = EnemyBehaviorState.Patrol, HomeX = 90, HomeY = 114, TargetX = 90, TargetY = 114, SquadId = 1, AiTier = 3, ShootTimer = 10, PreFireTimer = 0.15 };
            var wing2 = new ScoutEnemy(0, 2, 234, 114, 36, 34, 25, 40) { BehaviorState = EnemyBehaviorState.Patrol, HomeX = 234, HomeY = 114, TargetX = 234, TargetY = 114, SquadId = 1, AiTier = 3, ShootTimer = 10 };
            var wing3 = new ScoutEnemy(1, 3, 126, 158, 36, 34, 25, 40) { BehaviorState = EnemyBehaviorState.Patrol, HomeX = 126, HomeY = 158, TargetX = 126, TargetY = 158, SquadId = 1, AiTier = 3, ShootTimer = 10 };
            var swooper = new ScoutEnemy(1, 4, 280, 158, 36, 34, 25, 40) { BehaviorState = EnemyBehaviorState.Patrol, HomeX = 280, HomeY = 158, TargetX = 280, TargetY = 158, SquadId = 1, AiTier = 3, ShootTimer = 10 };
            world.AddEnemy(leader);
            world.AddEnemy(wing1);
            world.AddEnemy(wing2);
            world.AddEnemy(wing3);
            world.AddEnemy(swooper);

            Assert.IsTrue(world.EnemyAi.TryStartFormationReform(world, WaveFormationType.VeeWedge));
            Assert.IsTrue(world.EnemyAi.IsReforming);

            // Имитируем, что один дрон уже в вылазке (тестируем жёсткий инвариант независимости)
            swooper.StartSwoop(ScoutSwoopKind.SingleArc, EnemyAiCoordinator.ScoutSingleArcDurationSeconds, -1.0, 280, 158, 0);

            // Act: уничтожаем Командира
            leader.IsAlive = false;
            leader.OnKilled(world);

            // Assert: замешательство 3.0 с, отмена перестроения, без преемника, но активная вылазка НЕ тронута
            Assert.IsFalse(world.EnemyAi.WaveHasLeader, "Commander death must disable wave leader state with no successor.");
            Assert.AreEqual(EnemyAiCoordinator.ScoutDisruptSeconds, world.EnemyAi.LeaderDisruptRemaining, 0.001);
            Assert.IsFalse(world.EnemyAi.IsReforming, "Active reform must be cancelled when Commander dies.");
            Assert.AreEqual(EnemyAiCoordinator.ScoutDisruptSeconds, wing1.DisruptTimer, 0.001);
            Assert.AreEqual(0.0, wing1.PreFireTimer, 0.001);
            Assert.IsFalse(wing1.IsSquadLeader);
            Assert.IsFalse(wing2.IsSquadLeader);
            Assert.IsFalse(wing3.IsSquadLeader);

            // Критично: активная вылазка НЕ сброшена и НЕ замешана
            Assert.IsTrue(swooper.IsSwooping, "Commander death must NEVER cancel an active swoop.");
            Assert.AreEqual(0.0, swooper.DisruptTimer, 0.001, "Swooping scout must not enter disruption.");

            // После завершения текущей вылазки и окончания замешательства новые вылазки продолжают запускаться без Командира
            swooper.IsSwooping = false;
            wing1.DisruptTimer = 0;
            wing2.DisruptTimer = 0;
            wing3.DisruptTimer = 0;
            world.EnemyAi.SwoopPauseRemaining = 0.0;
            Assert.IsTrue(world.EnemyAi.TryLaunchNextSwoop(world), "New swoops must still launch after Commander dies.");
            Assert.IsFalse(world.EnemyAi.TryStartFormationReform(world), "Formation reforms must stay disabled without Commander.");
        }

        [TestMethod]
        public void ScoutSwarm_FormationReform_TriggersOnTimeAndReinforcementWithNoOverlapAndNoEarlyFiring()
        {
            // Arrange: волна 5 с живым Командиром и 6 дронами в патруле
            var world = new BattleWorld { IsEndlessAiEnabled = true, CurrentWaveNumber = 5 };
            world.SetSeed(2026UL);
            var player = new Player(149, 480, 62, 44, 195);
            world.EnemyAi.OnWaveStarted(6, waveNumber: 5, formation: WaveFormationType.Line, waveHasLeader: true, rng: world.Rng);
            world.EnemyAi.SwoopPauseRemaining = 99.0; // изолируем проверку перестроений

            for (int i = 0; i < 6; i++)
            {
                double x = 44 + i * 48;
                world.AddEnemy(new ScoutEnemy(0, i, x, 120, 36, 34, 25, 40)
                {
                    BehaviorState = EnemyBehaviorState.Patrol,
                    HomeX = x,
                    HomeY = 120,
                    TargetX = x,
                    TargetY = 120,
                    ShootTimer = 0.05,
                    SquadId = 1,
                    IsSquadLeader = i == 2,
                    AiTier = 3
                });
            }

            // Act 1: проматываем до триггера затянувшегося боя (~9.5 с)
            bool reformStarted = false;
            bool firedDuringNoFireWindow = false;
            for (int step = 0; step < 260; step++)
            {
                int bulletsBefore = world.Bullets.Count;
                world.EnemyAi.Step(0.05, world);
                bool inNoFire = world.EnemyAi.IsReforming &&
                    (world.EnemyAi.ReformTelegraphTimer > 0 || world.EnemyAi.ReformTimer < EnemyAiCoordinator.ScoutReformNoFireSeconds);

                for (int i = 0; i < world.Enemies.Count; i++)
                {
                    if (world.Enemies[i] is ScoutEnemy s)
                    {
                        if (inNoFire) s.ShootTimer = 0.0;
                        s.Update(world, player, 0.05);
                    }
                }

                if (world.EnemyAi.IsReforming)
                {
                    reformStarted = true;
                    if (inNoFire && world.Bullets.Count > bulletsBefore)
                    {
                        firedDuringNoFireWindow = true;
                    }
                }
            }

            Assert.IsTrue(reformStarted, "Reform should trigger automatically after ~9.5s of patrol with alive Commander.");
            Assert.IsFalse(firedDuringNoFireWindow, "Scouts must not fire during telegraph and first 0.5s of reform flight.");
            Assert.AreEqual(1, world.EnemyAi.ReformUsedCount);
            Assert.AreNotEqual(WaveFormationType.Line, world.EnemyAi.CurrentFormation);

            // Проверяем, что слоты новой формации не наложились друг на друга
            for (int i = 0; i < world.Enemies.Count; i++)
            {
                var a = (ScoutEnemy)world.Enemies[i];
                for (int j = i + 1; j < world.Enemies.Count; j++)
                {
                    var b = (ScoutEnemy)world.Enemies[j];
                    bool closeX = Math.Abs(a.HomeX - b.HomeX) < 36.0;
                    bool closeY = Math.Abs(a.HomeY - b.HomeY) < 30.0;
                    Assert.IsFalse(closeX && closeY, $"Reformed slots overlapped: ({a.HomeX},{a.HomeY}) vs ({b.HomeX},{b.HomeY}).");
                }
            }

            // Act 2: прилёт подкрепления и выход в патруль запускает 2-е перестроение
            var reinf = new ScoutEnemy(1, 20, 40, -40, 36, 34, 25, 40)
            {
                BehaviorState = EnemyBehaviorState.Entering,
                HomeX = 80,
                HomeY = 200,
                TargetX = 80,
                TargetY = 200,
                SquadId = 1,
                AiTier = 3,
                ShootTimer = 10.0
            };
            reinf.ConfigureEntryArc(40, -40, 50, 120, 0.5);
            world.AddEnemy(reinf);
            world.EnemyAi.NotifyReinforcementSpawned();

            // Пока подкрепление ещё Entering, перестроение ждёт
            world.EnemyAi.Step(0.05, world);
            Assert.IsFalse(world.EnemyAi.IsReforming, "Reinforcement reform must wait until newcomers finish Entering.");

            for (int step = 0; step < 60; step++)
            {
                world.EnemyAi.Step(0.05, world);
                for (int i = 0; i < world.Enemies.Count; i++)
                {
                    world.Enemies[i].Update(world, player, 0.05);
                }
            }

            Assert.AreEqual(2, world.EnemyAi.ReformUsedCount, "Reinforcement entering Patrol should trigger the 2nd reform.");
        }

        [TestMethod]
        public void ScoutSwarm_PairedPincer_SwapsFlanksKeepsSafeCorridorAndStaysAbove278()
        {
            // Arrange
            var world = new BattleWorld { IsEndlessAiEnabled = true, CurrentWaveNumber = 6 };
            world.SetSeed(333UL);
            var player = new Player(149, 480, 62, 44, 195); // center 180
            world.EnemyAi.OnWaveStarted(4, waveNumber: 6, formation: WaveFormationType.Line, waveHasLeader: false, rng: world.Rng);

            var left = new ScoutEnemy(0, 0, 48, 130, 36, 34, 25, 40) { BehaviorState = EnemyBehaviorState.Patrol, HomeX = 48, HomeY = 130, TargetX = 48, TargetY = 130, ShootTimer = 10, AiTier = 3 };
            var mid1 = new ScoutEnemy(0, 1, 130, 130, 36, 34, 25, 40) { BehaviorState = EnemyBehaviorState.Patrol, HomeX = 130, HomeY = 130, TargetX = 130, TargetY = 130, ShootTimer = 10, AiTier = 3 };
            var mid2 = new ScoutEnemy(0, 2, 194, 130, 36, 34, 25, 40) { BehaviorState = EnemyBehaviorState.Patrol, HomeX = 194, HomeY = 130, TargetX = 194, TargetY = 130, ShootTimer = 10, AiTier = 3 };
            var right = new ScoutEnemy(0, 3, 276, 130, 36, 34, 25, 40) { BehaviorState = EnemyBehaviorState.Patrol, HomeX = 276, HomeY = 130, TargetX = 276, TargetY = 130, ShootTimer = 10, AiTier = 3 };
            world.AddEnemy(left);
            world.AddEnemy(mid1);
            world.AddEnemy(mid2);
            world.AddEnemy(right);

            // Act
            Assert.IsTrue(world.EnemyAi.TryLaunchNextSwoop(world, ScoutSwoopKind.PairedPincer));
            Assert.AreEqual(ScoutSwoopKind.PairedPincer, left.SwoopKind);
            Assert.AreEqual(ScoutSwoopKind.PairedPincer, right.SwoopKind);
            Assert.AreEqual(left.SwoopPairId, right.SwoopPairId);
            Assert.IsFalse(world.EnemyAi.TryLaunchNextSwoop(world), "No concurrent second swoop may launch during PairedPincer.");

            double maxBottomY = 0;
            for (int step = 0; step < 90 && (left.IsSwooping || right.IsSwooping); step++)
            {
                world.EnemyAi.Step(0.05, world);
                left.Update(world, player, 0.05);
                right.Update(world, player, 0.05);
                maxBottomY = Math.Max(maxBottomY, Math.Max(left.Y + left.Height, right.Y + right.Height));
            }

            // Assert: обмен флангами, верхняя половина поля, ровно 2 пули и коридор >= 76 px на уровне игрока
            Assert.IsFalse(left.IsSwooping);
            Assert.IsFalse(right.IsSwooping);
            Assert.AreEqual(276.0, left.HomeX, 0.5, "Left pincer scout should swap to right flank slot.");
            Assert.AreEqual(48.0, right.HomeX, 0.5, "Right pincer scout should swap to left flank slot.");
            Assert.IsTrue(maxBottomY <= EnemyAiCoordinator.ScoutMaxSwoopBottomY + 0.5, $"PairedPincer must stay <= 278, got {maxBottomY}.");
            Assert.AreEqual(2, world.Bullets.Count, "PairedPincer pair must fire 1 bullet each.");

            double playerCenterY = player.Y + player.Height * 0.5;
            double impact0 = ProjectBulletCenterXAtY(world.Bullets[0], playerCenterY);
            double impact1 = ProjectBulletCenterXAtY(world.Bullets[1], playerCenterY);
            double clearCorridor = Math.Abs(impact1 - impact0) - world.Bullets[0].Width;
            Assert.IsTrue(clearCorridor >= 76.0,
                $"PairedPincer must guarantee >= 76px clear dodge corridor at player Y, got {clearCorridor:F1}px.");
        }

        [TestMethod]
        public void ScoutSwarm_PairedPincer_Guarantees76PxCorridorAcrossEdgesHighPlayerAndMinimalFlankGap()
        {
            int[] waves = { 3, 5, 8 };
            double[] playerXs = { 0.0, 149.0, 233.0, 298.0 };
            double[] playerYs = { 300.0, 480.0 };

            // Минимально допустимый разрыв флангов (150 px между центрами: leftCx = 105, rightCx = 255)
            double leftX = 105.0 - 18.0;
            double rightX = 255.0 - 18.0;

            for (int w = 0; w < waves.Length; w++)
            {
                int wave = waves[w];
                int tier = EnemyAiCoordinator.GetAiTier(wave);
                for (int px = 0; px < playerXs.Length; px++)
                {
                    for (int py = 0; py < playerYs.Length; py++)
                    {
                        var world = new BattleWorld { IsEndlessAiEnabled = true, CurrentWaveNumber = wave };
                        world.SetSeed(900UL + (ulong)(w * 31 + px * 7 + py));
                        var player = new Player(playerXs[px], playerYs[py], 62, 44, 195);
                        world.EnemyAi.OnWaveStarted(3, waveNumber: wave, formation: WaveFormationType.Line, waveHasLeader: false, rng: world.Rng);

                        var left = new ScoutEnemy(0, 0, leftX, 130, 36, 34, 25, 40) { BehaviorState = EnemyBehaviorState.Patrol, HomeX = leftX, HomeY = 130, TargetX = leftX, TargetY = 130, ShootTimer = 10, AiTier = tier };
                        var mid = new ScoutEnemy(0, 1, 162, 130, 36, 34, 25, 40) { BehaviorState = EnemyBehaviorState.Patrol, HomeX = 162, HomeY = 130, TargetX = 162, TargetY = 130, ShootTimer = 10, AiTier = tier };
                        var right = new ScoutEnemy(0, 2, rightX, 130, 36, 34, 25, 40) { BehaviorState = EnemyBehaviorState.Patrol, HomeX = rightX, HomeY = 130, TargetX = rightX, TargetY = 130, ShootTimer = 10, AiTier = tier };
                        world.AddEnemy(left);
                        world.AddEnemy(mid);
                        world.AddEnemy(right);

                        Assert.IsTrue(world.EnemyAi.TryLaunchNextSwoop(world, ScoutSwoopKind.PairedPincer));
                        for (int step = 0; step < 90 && (left.IsSwooping || right.IsSwooping); step++)
                        {
                            world.EnemyAi.Step(0.05, world);
                            left.Update(world, player, 0.05);
                            right.Update(world, player, 0.05);
                        }

                        Assert.AreEqual(2, world.Bullets.Count, $"Expected 2 bullets on wave {wave}, px={playerXs[px]}, py={playerYs[py]}.");
                        double targetY = player.Y + player.Height * 0.5;
                        double x0 = ProjectBulletCenterXAtY(world.Bullets[0], targetY);
                        double x1 = ProjectBulletCenterXAtY(world.Bullets[1], targetY);
                        double clearCorridor = Math.Abs(x1 - x0) - world.Bullets[0].Width;
                        Assert.IsTrue(clearCorridor >= 76.0,
                            $"PairedPincer corridor violated on wave {wave}, px={playerXs[px]}, py={playerYs[py]}: {clearCorridor:F1}px < 76px.");
                    }
                }
            }
        }

        [TestMethod]
        public void ScoutSwarm_FigureEight_FiresTwoShotsStaysInUpperBeltAndReturnsToFormation()
        {
            // Arrange
            var world = new BattleWorld { IsEndlessAiEnabled = true, CurrentWaveNumber = 8 };
            world.SetSeed(808UL);
            var player = new Player(149, 480, 62, 44, 195);
            world.EnemyAi.OnWaveStarted(3, waveNumber: 8, formation: WaveFormationType.Line, waveHasLeader: false, rng: world.Rng);

            var s0 = new ScoutEnemy(0, 0, 52, 130, 36, 34, 25, 40) { BehaviorState = EnemyBehaviorState.Patrol, HomeX = 52, HomeY = 130, TargetX = 52, TargetY = 130, ShootTimer = 10, AiTier = 4 };
            var s1 = new ScoutEnemy(0, 1, 162, 130, 36, 34, 25, 40) { BehaviorState = EnemyBehaviorState.Patrol, HomeX = 162, HomeY = 130, TargetX = 162, TargetY = 130, ShootTimer = 10, AiTier = 4 };
            var s2 = new ScoutEnemy(0, 2, 272, 130, 36, 34, 25, 40) { BehaviorState = EnemyBehaviorState.Patrol, HomeX = 272, HomeY = 130, TargetX = 272, TargetY = 130, ShootTimer = 10, AiTier = 4 };
            world.AddEnemy(s0);
            world.AddEnemy(s1);
            world.AddEnemy(s2);

            // Act
            Assert.IsTrue(world.EnemyAi.TryLaunchNextSwoop(world, ScoutSwoopKind.FigureEight));
            ScoutEnemy flyer = s0.IsSwooping ? s0 : s2;
            Assert.AreEqual(ScoutSwoopKind.FigureEight, flyer.SwoopKind);

            double minX = double.MaxValue;
            double maxX = double.MinValue;
            double maxBottomY = 0;

            for (int step = 0; step < 120 && flyer.IsSwooping; step++)
            {
                world.EnemyAi.Step(0.05, world);
                flyer.Update(world, player, 0.05);
                if (flyer.X < minX) minX = flyer.X;
                if (flyer.X > maxX) maxX = flyer.X;
                if (flyer.Y + flyer.Height > maxBottomY) maxBottomY = flyer.Y + flyer.Height;
            }
            // Даём дострелять второй PreFire, если попал на самый финал
            for (int i = 0; i < 6; i++) flyer.Update(world, player, 0.05);

            // Assert
            Assert.IsFalse(flyer.IsSwooping, "FigureEight swoop must complete and return to formation.");
            Assert.IsTrue(maxX - minX >= 150.0, $"FigureEight should sweep wide across screen, span was {maxX - minX:F1}px.");
            Assert.IsTrue(minX >= 19.9 && maxX + flyer.Width <= GameConfig.VirtualWidth - 19.9, "FigureEight must respect 20px side margins.");
            Assert.IsTrue(maxBottomY <= EnemyAiCoordinator.ScoutMaxSwoopBottomY + 0.5, $"FigureEight must stay <= 278, got {maxBottomY:F1}.");
            Assert.AreEqual(2, world.Bullets.Count, "FigureEight swoop must fire exactly 2 aimed shots.");
        }

        [TestMethod]
        public void ScoutSwarm_AtTwoOrFewerAliveScouts_DoesNotLaunchNewSwoops()
        {
            var world = new BattleWorld { IsEndlessAiEnabled = true, CurrentWaveNumber = 8 };
            world.SetSeed(99UL);
            world.EnemyAi.OnWaveStarted(2, waveNumber: 8, formation: WaveFormationType.Line, waveHasLeader: false, rng: world.Rng);
            world.EnemyAi.SwoopPauseRemaining = 0.0;

            world.AddEnemy(new ScoutEnemy(0, 0, 60, 140, 36, 34, 25, 40) { BehaviorState = EnemyBehaviorState.Patrol, HomeX = 60, HomeY = 140, TargetX = 60, TargetY = 140, AiTier = 4 });
            world.AddEnemy(new ScoutEnemy(0, 1, 260, 140, 36, 34, 25, 40) { BehaviorState = EnemyBehaviorState.Patrol, HomeX = 260, HomeY = 140, TargetX = 260, TargetY = 140, AiTier = 4 });

            world.EnemyAi.Step(0.1, world);
            Assert.IsFalse(world.EnemyAi.TryLaunchNextSwoop(world), "Swoops must not start when <= 2 Scouts remain alive.");
        }

        [TestMethod]
        public void ScoutSwarm_ProgressionWeightsDeterminismAndAntiRepeat_MeetSpecScaling()
        {
            // Монотонный рост шансов Командира и сложных вылазок + сокращение пауз
            Assert.AreEqual(0.0, EnemyAiCoordinator.GetLeaderSpawnChance(2), 0.001);
            Assert.IsTrue(EnemyAiCoordinator.GetLeaderSpawnChance(3) < EnemyAiCoordinator.GetLeaderSpawnChance(5));
            Assert.IsTrue(EnemyAiCoordinator.GetLeaderSpawnChance(5) < EnemyAiCoordinator.GetLeaderSpawnChance(8));

            EnemyAiCoordinator.GetSwoopWeights(3, out int s3, out int p3, out int f3);
            EnemyAiCoordinator.GetSwoopWeights(5, out int s5, out int p5, out int f5);
            EnemyAiCoordinator.GetSwoopWeights(8, out int s8, out int p8, out int f8);
            Assert.IsTrue(p3 > 0 && f3 > 0, "All 3 swoop kinds must have positive weights starting at wave 3.");
            Assert.IsTrue((p3 + f3) < (p5 + f5) && (p5 + f5) < (p8 + f8), "Complex swoop weight share must grow monotonically.");
            Assert.IsTrue(s3 > s5 && s5 > s8);

            EnemyAiCoordinator.GetSwoopPauseRange(3, out double min3, out double max3);
            EnemyAiCoordinator.GetSwoopPauseRange(5, out double min5, out double max5);
            EnemyAiCoordinator.GetSwoopPauseRange(8, out double min8, out double max8);
            Assert.IsTrue(min3 > min5 && min5 > min8 && max3 > max5 && max5 > max8);

            // Достижимость всех 3 типов вылазок уже с 3-й волны + анти-повтор сложных вылазок подряд + детерминизм
            bool sawSingle = false, sawPincer = false, sawFigure = false;
            const int sampleCount = 40;
            var seqA = new ScoutSwoopKind[sampleCount];
            var seqB = new ScoutSwoopKind[sampleCount];

            for (int run = 0; run < 2; run++)
            {
                var world = new BattleWorld { IsEndlessAiEnabled = true, CurrentWaveNumber = 3 };
                world.SetSeed(1337UL);
                world.EnemyAi.OnWaveStarted(4, waveNumber: 3, formation: WaveFormationType.Line, waveHasLeader: false, rng: world.Rng);

                var sc0 = new ScoutEnemy(0, 0, 50, 130, 36, 34, 25, 40) { BehaviorState = EnemyBehaviorState.Patrol, HomeX = 50, HomeY = 130, TargetX = 50, TargetY = 130, AiTier = 2 };
                var sc1 = new ScoutEnemy(0, 1, 130, 130, 36, 34, 25, 40) { BehaviorState = EnemyBehaviorState.Patrol, HomeX = 130, HomeY = 130, TargetX = 130, TargetY = 130, AiTier = 2 };
                var sc2 = new ScoutEnemy(0, 2, 194, 130, 36, 34, 25, 40) { BehaviorState = EnemyBehaviorState.Patrol, HomeX = 194, HomeY = 130, TargetX = 194, TargetY = 130, AiTier = 2 };
                var sc3 = new ScoutEnemy(0, 3, 274, 130, 36, 34, 25, 40) { BehaviorState = EnemyBehaviorState.Patrol, HomeX = 274, HomeY = 130, TargetX = 274, TargetY = 130, AiTier = 2 };
                world.AddEnemy(sc0); world.AddEnemy(sc1); world.AddEnemy(sc2); world.AddEnemy(sc3);

                ScoutSwoopKind prev = ScoutSwoopKind.None;
                for (int k = 0; k < sampleCount; k++)
                {
                    Assert.IsTrue(world.EnemyAi.TryLaunchNextSwoop(world));
                    ScoutSwoopKind kind = world.EnemyAi.LastSwoopKind;
                    if (run == 0) seqA[k] = kind; else seqB[k] = kind;

                    if (kind == ScoutSwoopKind.SingleArc) sawSingle = true;
                    if (kind == ScoutSwoopKind.PairedPincer) sawPincer = true;
                    if (kind == ScoutSwoopKind.FigureEight) sawFigure = true;

                    if (prev == ScoutSwoopKind.PairedPincer || prev == ScoutSwoopKind.FigureEight)
                    {
                        Assert.AreNotEqual(prev, kind, $"Complex swoop {kind} must not repeat consecutively.");
                    }

                    prev = kind;
                    sc0.IsSwooping = false; sc1.IsSwooping = false; sc2.IsSwooping = false; sc3.IsSwooping = false;
                }
            }

            for (int k = 0; k < sampleCount; k++)
            {
                Assert.AreEqual(seqA[k], seqB[k], $"Swoop sequence must be deterministic for same seed (index {k}).");
            }
            Assert.IsTrue(sawSingle && sawPincer && sawFigure, "All 3 swoop types must be reachable starting at wave 3.");
        }

        [TestMethod]
        public void ScoutSwarm_ForbiddenEffects_NoCompressionNoProximityRetreatNoDiverCoupling()
        {
            var world = new BattleWorld { IsEndlessAiEnabled = true, CurrentWaveNumber = 6 };
            world.SetSeed(55UL);
            world.EnemyAi.OnWaveStarted(2, waveNumber: 6, formation: WaveFormationType.Line, waveHasLeader: false, rng: world.Rng);
            var nearPlayer = new Player(48, 220, 62, 44, 195);

            var scout = new ScoutEnemy(0, 0, 52, 140, 36, 34, 25, 40)
            {
                BehaviorState = EnemyBehaviorState.Patrol,
                HomeX = 52,
                HomeY = 140,
                TargetX = 52,
                TargetY = 140,
                ShootTimer = 10.0,
                AiTier = 3
            };
            var diver = new DiverEnemy(1, 260, 180, 28, 42, 40, 25)
            {
                BehaviorState = EnemyBehaviorState.Telegraphing,
                StateTimer = 0.2,
                AiTier = 3
            };
            world.AddEnemy(scout);
            world.AddEnemy(diver);

            Assert.AreEqual(1.0, world.EnemyAi.GetScoutCenterRebalanceFactor(world, true), 0.001);
            Assert.IsFalse(world.EnemyAi.IsLastStand(world));

            for (int i = 0; i < 40; i++)
            {
                world.EnemyAi.Step(0.05, world);
                diver.Update(world, nearPlayer, 0.05);
                scout.Update(world, nearPlayer, 0.05);
            }

            Assert.AreEqual(52.0, scout.HomeX, 0.5, "Scout must not compress toward center or retreat when player is near or Diver attacks.");
            Assert.AreEqual(140.0, scout.HomeY, 0.5, "Scout must not retreat vertically when player is close.");
            Assert.IsFalse(scout.IsSwooping, "Diver activity must never trigger Scout swoops.");
        }

        private static double ProjectBulletCenterXAtY(Bullet bullet, double targetY)
        {
            double cx = bullet.X + bullet.Width * 0.5;
            double dy = Math.Max(0.0, targetY - bullet.Y);
            double t = dy / Math.Max(1.0, bullet.VelocityY);
            return cx + bullet.VelocityX * t;
        }

        [TestMethod]
        public void SpawnNextWave_AllFormationsAtWave10_HaveZeroOverlappingScouts()
        {
            var formations = (WaveFormationType[])Enum.GetValues(typeof(WaveFormationType));
            for (int f = 0; f < formations.Length; f++)
            {
                var world = new BattleWorld();
                world.SetSeed(500UL + (ulong)f);
                var director = new ArcadeWaveDirector();
                director.SetWaveNumber(9);
                director.ForcedFormation = formations[f];

                director.SpawnNextWave(world);

                for (int i = 0; i < world.Enemies.Count; i++)
                {
                    if (!(world.Enemies[i] is ScoutEnemy a) || a.IsLoopFlyer) continue;
                    for (int j = i + 1; j < world.Enemies.Count; j++)
                    {
                        if (!(world.Enemies[j] is ScoutEnemy b) || b.IsLoopFlyer) continue;
                        bool closeX = Math.Abs(a.TargetX - b.TargetX) < 38.0;
                        bool closeY = Math.Abs(a.TargetY - b.TargetY) < 32.0;
                        Assert.IsFalse(closeX && closeY,
                            $"Formation {formations[f]} at Wave 10 overlapped scouts {i} ({a.TargetX},{a.TargetY}) and {j} ({b.TargetX},{b.TargetY}).");
                    }
                }
            }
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
