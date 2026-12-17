using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SpaceInvaders.Models;
using SpaceInvaders.Models.Enemies;
using SpaceInvaders.Rendering;
using SpaceInvaders.Services;

namespace SpaceInvaders.Tests
{
    [TestClass]
    public sealed class HamsterDumplingMechanicsTests
    {
        private static void StepWorld(BattleWorld world, Player player, double seconds, double dt = 0.02)
        {
            int steps = Math.Max(1, (int)Math.Ceiling(seconds / dt));
            for (int i = 0; i < steps; i++)
            {
                world.UpdateCombat(dt, player);
            }
        }

        [TestMethod]
        public void Balance_ContainsApprovedHamsterAndMatryonaParameters()
        {
            var cfg = BalanceService.Current.Config.Enemies;

            Assert.AreEqual(80.0, cfg.HamsterHopper.Hp, 0.001);
            Assert.AreEqual(55, cfg.HamsterHopper.Points);
            Assert.AreEqual(44.0, cfg.HamsterHopper.Width, 0.001);
            Assert.AreEqual(42.0, cfg.HamsterHopper.Height, 0.001);
            Assert.AreEqual(7, cfg.HamsterHopper.FirstHamsterLayer);
            Assert.AreEqual(0.35, cfg.HamsterHopper.SpawnChanceLaterWaves, 0.001);
            Assert.AreEqual(20.0, cfg.HamsterHopper.PelmeniDamage, 0.001);
            Assert.AreEqual(1.3, cfg.HamsterHopper.PelmeniFlightSeconds, 0.001);
            Assert.AreEqual(620.0, cfg.HamsterHopper.LobGravity, 0.001);
            Assert.AreEqual(0.9, cfg.HamsterHopper.HopDurationSeconds, 0.001);
            Assert.AreEqual(48.0, cfg.HamsterHopper.HopArcHeight, 0.001);
            Assert.AreEqual(0.45, cfg.HamsterHopper.AttackWindupSeconds, 0.001);
            Assert.AreEqual(20, cfg.HamsterHopper.StealTokens);
            Assert.AreEqual(2.6, cfg.HamsterHopper.FleeSeconds, 0.001);

            Assert.AreEqual(2500.0, cfg.MatryonaBoss.Hp, 0.001);
            Assert.AreEqual(132.0, cfg.MatryonaBoss.Width, 0.001);
            Assert.AreEqual(148.0, cfg.MatryonaBoss.Height, 0.001);
            Assert.AreEqual(12, cfg.MatryonaBoss.BossLayer);
            Assert.AreEqual(0.55, cfg.MatryonaBoss.Phase2HpRatio, 0.001);
            Assert.AreEqual(0.85, cfg.MatryonaBoss.JumpDurationSeconds, 0.001);
            Assert.AreEqual(44.0, cfg.MatryonaBoss.JumpArcHeight, 0.001);
            Assert.AreEqual(1.25, cfg.MatryonaBoss.Phase1JumpDwellSeconds, 0.001);
            Assert.AreEqual(0.85, cfg.MatryonaBoss.Phase2JumpDwellSeconds, 0.001);
            Assert.AreEqual(2.1, cfg.MatryonaBoss.Phase1ThrowIntervalSeconds, 0.001);
            Assert.AreEqual(1.35, cfg.MatryonaBoss.Phase2ThrowIntervalSeconds, 0.001);
            Assert.AreEqual(24.0, cfg.MatryonaBoss.BigPelmeniHp, 0.001);
            Assert.AreEqual(26.0, cfg.MatryonaBoss.BigPelmeniDamage, 0.001);
            Assert.AreEqual(1.4, cfg.MatryonaBoss.BigPelmeniFlightSeconds, 0.001);
            Assert.AreEqual(3, cfg.MatryonaBoss.SmallPelmeniCount);
            Assert.AreEqual(16.0, cfg.MatryonaBoss.SmallPelmeniDamage, 0.001);
            Assert.AreEqual(2, cfg.MatryonaBoss.SummonCount);
            Assert.AreEqual(40.0, cfg.MatryonaBoss.SummonHp, 0.001);
            Assert.AreEqual(30, cfg.MatryonaBoss.SummonPoints);
            Assert.AreEqual(14.0, cfg.MatryonaBoss.SummonPelmeniDamage, 0.001);
        }

        [TestMethod]
        public void NewSprites_AreEmbeddedAndDecodedFromResources()
        {
            var assembly = typeof(BattleWorld).Assembly;
            var resourceNames = assembly.GetManifestResourceNames();
            string[] expected =
            {
                "SpaceInvaders.Resources.Images.enemy_hamster.png",
                "SpaceInvaders.Resources.Images.pelmeni.png",
                "SpaceInvaders.Resources.Images.boss_matryona.png",
                "SpaceInvaders.Resources.Images.boss_matryona_stage2.png"
            };

            foreach (string name in expected)
            {
                Assert.IsTrue(resourceNames.Contains(name), $"Missing embedded sprite {name}");
                var bitmap = SpriteCache.Shared.Get(name);
                Assert.IsNotNull(bitmap, $"Sprite {name} must decode as an image");
                Assert.IsTrue(bitmap.Width >= 200 && bitmap.Height >= 200, $"Unexpected sprite dimensions for {name}");
            }
        }

        [TestMethod]
        public void RunWallet_StealAndReturn_DoNotChangeSpentOrEarned()
        {
            var wallet = new RunWallet();
            wallet.Add(150);

            Assert.AreEqual(20, wallet.StealTokens(20));
            Assert.AreEqual(130, wallet.Tokens);
            Assert.AreEqual(150, wallet.TotalEarned);
            Assert.AreEqual(0, wallet.TotalSpent);

            Assert.AreEqual(130, wallet.StealTokens(500));
            Assert.AreEqual(0, wallet.Tokens);
            Assert.AreEqual(0, wallet.StealTokens(20));

            wallet.ReturnStolen(20);
            Assert.AreEqual(20, wallet.Tokens);
            Assert.AreEqual(150, wallet.TotalEarned);
            Assert.AreEqual(0, wallet.TotalSpent);
        }

        [TestMethod]
        public void HamsterHopper_FirstAttackThrowsSmallPelmenWithoutStealing()
        {
            var wallet = new RunWallet();
            wallet.Add(100);
            var world = new BattleWorld { Wallet = wallet };
            var player = new Player(250, 500, 62, 44, 195);
            var hamster = new HamsterHopperEnemy(80, 140, 44, 42, 55, 120)
            {
                Mode = HamsterHopperMode.Idle,
                BehaviorState = EnemyBehaviorState.Patrol,
                TargetY = 140,
                StateTimer = 0.01
            };
            world.AddEnemy(hamster);

            StepWorld(world, player, 0.70);

            Assert.AreEqual(1, hamster.NormalAttacksCompleted);
            Assert.AreEqual(HamsterHopperMode.Hopping, hamster.Mode);
            Assert.AreEqual(100, wallet.Tokens);
            Assert.AreEqual(0, hamster.StolenTokens);
            Assert.AreEqual(1, world.PelmeniProjectiles.Count);
            var pelmen = world.PelmeniProjectiles[0];
            Assert.AreEqual(PelmeniProjectileKind.Small, pelmen.Kind);
            Assert.AreEqual(20.0, pelmen.Damage, 0.001);
            Assert.AreEqual(1.3, pelmen.FlightSeconds, 0.001);
            Assert.AreEqual(620.0, pelmen.Gravity, 0.001);
        }

        [TestMethod]
        public void HamsterHopper_SecondAttackStealsFromWalletAndFlees()
        {
            var wallet = new RunWallet();
            wallet.Add(100);
            var world = new BattleWorld { Wallet = wallet };
            var player = new Player(250, 500, 62, 44, 195);
            var hamster = new HamsterHopperEnemy(80, 140, 44, 42, 55, 120)
            {
                Mode = HamsterHopperMode.Idle,
                BehaviorState = EnemyBehaviorState.Patrol,
                TargetY = 140,
                StateTimer = 0.01
            };
            world.AddEnemy(hamster);

            StepWorld(world, player, 0.70);
            Assert.AreEqual(1, hamster.NormalAttacksCompleted);
            Assert.AreEqual(100, wallet.Tokens);

            for (int i = 0; i < 200 && hamster.Mode != HamsterHopperMode.Fleeing; i++)
            {
                world.UpdateCombat(0.02, player);
            }

            Assert.AreEqual(HamsterHopperMode.Fleeing, hamster.Mode);
            Assert.AreEqual(EnemyBehaviorState.Fleeing, hamster.BehaviorState);
            Assert.AreEqual(80, wallet.Tokens);
            Assert.AreEqual(20, hamster.StolenTokens);
            Assert.AreEqual(2, hamster.NormalAttacksCompleted);
            Assert.IsTrue(hamster.IsAlive, "Hamster must stay shootable during the escape window.");
            Assert.IsTrue(hamster.StateTimer > 0.0, "Escape timer must still be running right after theft.");
        }

        [TestMethod]
        public void HamsterHopper_EmptyWallet_KeepsThrowingInsteadOfFleeing()
        {
            var wallet = new RunWallet();
            var world = new BattleWorld { Wallet = wallet };
            var player = new Player(250, 500, 62, 44, 195);
            var hamster = new HamsterHopperEnemy(80, 140, 44, 42, 55, 120)
            {
                Mode = HamsterHopperMode.Idle,
                BehaviorState = EnemyBehaviorState.Patrol,
                TargetY = 140,
                StateTimer = 0.01
            };
            world.AddEnemy(hamster);

            for (int i = 0; i < 220 && hamster.NormalAttacksCompleted < 2; i++)
            {
                world.UpdateCombat(0.02, player);
            }

            Assert.IsTrue(hamster.NormalAttacksCompleted >= 2);
            Assert.AreNotEqual(HamsterHopperMode.Fleeing, hamster.Mode);
            Assert.AreEqual(0, hamster.StolenTokens);
            Assert.AreEqual(0, wallet.Tokens);
        }

        [TestMethod]
        public void HamsterHopper_KilledAfterTheft_ReturnsStolenAndAwardsPoints()
        {
            var wallet = new RunWallet();
            wallet.Add(100);
            Assert.AreEqual(20, wallet.StealTokens(20));
            var world = new BattleWorld { Wallet = wallet };
            var player = new Player(250, 520, 62, 44, 195);
            var hamster = new HamsterHopperEnemy(80, 140, 44, 42, 55, 1)
            {
                Mode = HamsterHopperMode.Fleeing,
                BehaviorState = EnemyBehaviorState.Fleeing,
                TargetY = 140,
                StateTimer = 2.0,
                StolenTokens = 20
            };
            world.AddEnemy(hamster);
            world.AddBullet(new Bullet(hamster.X, hamster.Y, hamster.Width, hamster.Height, 0, true, 0, 50, BulletKind.PlayerLaser));

            world.UpdateCombat(0.016, player);

            Assert.IsFalse(hamster.IsAlive);
            Assert.AreEqual(100, wallet.Tokens, "Stolen tokens must be returned when the thief is destroyed.");
            Assert.AreEqual(0, hamster.StolenTokens);
            Assert.AreEqual(55, world.Score);
        }

        [TestMethod]
        public void HamsterHopper_EscapesAfterFleeWindow_StolenTokensStayLost()
        {
            var wallet = new RunWallet();
            wallet.Add(100);
            Assert.AreEqual(20, wallet.StealTokens(20));
            var world = new BattleWorld { Wallet = wallet };
            var player = new Player(250, 520, 62, 44, 195);
            var hamster = new HamsterHopperEnemy(80, 140, 44, 42, 55, 10)
            {
                Mode = HamsterHopperMode.Fleeing,
                BehaviorState = EnemyBehaviorState.Fleeing,
                TargetY = 140,
                StateTimer = 0.02,
                StolenTokens = 20
            };
            world.AddEnemy(hamster);

            world.UpdateCombat(0.05, player);

            Assert.IsFalse(hamster.IsAlive);
            Assert.AreEqual(HamsterHopperMode.Gone, hamster.Mode);
            Assert.AreEqual(80, wallet.Tokens);
            Assert.AreEqual(0, world.Score);
            Assert.IsFalse(world.HasAlivePrimaryEnemies());
        }

        [TestMethod]
        public void PelmenProjectile_FollowsArcAndHitsStationaryPlayer()
        {
            var arc = PelmeniProjectile.CreateLob(
                PelmeniProjectileKind.Small,
                startX: 100,
                startY: 140,
                targetX: 181,
                targetY: 502,
                width: 14,
                height: 12,
                damage: 20,
                flightSeconds: 1.3,
                gravity: 620,
                hp: 0,
                splitCount: 0);
            arc.Advance(0.3);
            Assert.IsTrue(arc.Y < 140.0, "Lobbed pelmen must first rise above the throw point before falling.");

            var world = new BattleWorld();
            var player = new Player(150, 480, 62, 44, 195, 100, 100);
            var pelmen = PelmeniProjectile.CreateLob(
                PelmeniProjectileKind.Small,
                startX: 100,
                startY: 140,
                targetX: player.X + player.Width * 0.5,
                targetY: player.Y + player.Height * 0.5,
                width: 14,
                height: 12,
                damage: 20,
                flightSeconds: 1.3,
                gravity: 620,
                hp: 0,
                splitCount: 0);
            world.AddPelmeni(pelmen);

            StepWorld(world, player, 1.38);

            Assert.AreEqual(80.0, player.Shield, 0.001);
            Assert.AreEqual(100.0, player.Hp, 0.001);
            Assert.AreEqual(0, world.PelmeniProjectiles.Count);
        }

        [TestMethod]
        public void BattleWorld_PlayerCanShootDownBigPelmenBeforeItSplits()
        {
            var world = new BattleWorld();
            var player = new Player(300, 560, 62, 44, 195);
            var big = new PelmeniProjectile
            {
                Kind = PelmeniProjectileKind.Big,
                X = 100,
                Y = 120,
                Width = 28,
                Height = 24,
                Gravity = 0,
                Damage = 26,
                Hp = 24,
                MaxHp = 24,
                FlightSeconds = 10,
                IsActive = true
            };
            world.AddPelmeni(big);

            world.AddBullet(new Bullet(90, 110, 20, 20, 0, true, 0, 15, BulletKind.PlayerLaser));
            world.UpdateCombat(0.016, player);
            Assert.IsTrue(big.IsActive);
            Assert.AreEqual(9.0, big.Hp, 0.001);

            world.AddBullet(new Bullet(90, 110, 20, 20, 0, true, 0, 15, BulletKind.PlayerLaser));
            world.UpdateCombat(0.016, player);

            Assert.IsFalse(big.IsActive);
            Assert.AreEqual(0, world.PelmeniProjectiles.Count);
            Assert.AreEqual(0, world.PelmeniProjectiles.Count(p => p.Kind == PelmeniProjectileKind.Small));
        }

        [TestMethod]
        public void MatryonaBoss_BigPelmenSplitsIntoThreeSmallAtFlightEnd()
        {
            var world = new BattleWorld();
            var player = new Player(260, 560, 62, 44, 195);
            var big = PelmeniProjectile.CreateLob(
                PelmeniProjectileKind.Big,
                startX: 180,
                startY: 150,
                targetX: 100,
                targetY: 320,
                width: 28,
                height: 24,
                damage: 26,
                flightSeconds: 1.4,
                gravity: 620,
                hp: 24,
                splitCount: 3);
            world.AddPelmeni(big);

            StepWorld(world, player, 1.44);

            var smalls = world.PelmeniProjectiles.Where(p => p.IsActive).ToList();
            Assert.AreEqual(3, smalls.Count);
            Assert.IsTrue(smalls.All(p => p.Kind == PelmeniProjectileKind.Small));
            Assert.IsTrue(smalls.All(p => Math.Abs(p.Damage - 16.0) < 0.001));
            Assert.IsTrue(smalls.All(p => Math.Abs(p.Gravity - 260.0) < 0.001));
            Assert.IsTrue(smalls.Any(p => p.VelocityX < -1.0));
            Assert.IsTrue(smalls.Any(p => Math.Abs(p.VelocityX) < 0.01));
            Assert.IsTrue(smalls.Any(p => p.VelocityX > 1.0));
        }

        [TestMethod]
        public void MatryonaBoss_BigPelmenHittingPlayerDealsDamageWithoutSplitting()
        {
            var world = new BattleWorld();
            var player = new Player(150, 480, 62, 44, 195, 100, 100);
            var big = PelmeniProjectile.CreateLob(
                PelmeniProjectileKind.Big,
                startX: 180,
                startY: 250,
                targetX: player.X + player.Width * 0.5,
                targetY: player.Y + player.Height * 0.5,
                width: 28,
                height: 24,
                damage: 26,
                flightSeconds: 0.4,
                gravity: 0,
                hp: 24,
                splitCount: 3);
            world.AddPelmeni(big);

            StepWorld(world, player, 0.44);

            Assert.AreEqual(74.0, player.Shield, 0.001);
            Assert.AreEqual(0, world.PelmeniProjectiles.Count);
        }

        [TestMethod]
        public void ArcadeWaveDirector_MatryonaReplacesTutorialBossOnlyOnLayerTwelve()
        {
            var layer12World = new BattleWorld();
            layer12World.SetSeed(42UL);
            var layer12Director = new ArcadeWaveDirector();
            layer12Director.SpawnSectorWave(layer12World, new SectorNode { Id = 1, Layer = 12, Type = SectorType.Boss }, loopIndex: 0, waveInSector: 2, totalWavesInSector: 2);

            Assert.AreEqual(1, layer12World.Enemies.Count);
            Assert.IsInstanceOfType(layer12World.Enemies[0], typeof(MatryonaBossEnemy));
            var boss = (MatryonaBossEnemy)layer12World.Enemies[0];
            Assert.AreEqual(2500.0, boss.MaxHp, 0.001);
            Assert.AreEqual(2500.0, boss.Hp, 0.001);
            Assert.AreEqual(980, boss.Points);
            Assert.IsTrue(layer12Director.BannerIsBossFight);
            Assert.IsTrue(layer12Director.BannerIsMatryonaFight);

            var layer12LoopWorld = new BattleWorld();
            layer12LoopWorld.SetSeed(42UL);
            var layer12LoopDirector = new ArcadeWaveDirector();
            layer12LoopDirector.SpawnSectorWave(layer12LoopWorld, new SectorNode { Id = 2, Layer = 12, Type = SectorType.Boss }, loopIndex: 1, waveInSector: 2, totalWavesInSector: 2);
            var loopBoss = (MatryonaBossEnemy)layer12LoopWorld.Enemies[0];
            Assert.AreEqual(3450.0, loopBoss.MaxHp, 0.001);
            Assert.AreEqual(1380, loopBoss.Points);

            var layer6World = new BattleWorld();
            layer6World.SetSeed(42UL);
            var layer6Director = new ArcadeWaveDirector();
            layer6Director.SpawnSectorWave(layer6World, new SectorNode { Id = 3, Layer = 6, Type = SectorType.Boss }, loopIndex: 0, waveInSector: 2, totalWavesInSector: 2);
            Assert.IsInstanceOfType(layer6World.Enemies[0], typeof(TutorialBossEnemy));
            Assert.IsFalse(layer6Director.BannerIsMatryonaFight);
        }

        [TestMethod]
        public void MatryonaBoss_JumpsInArcButIsAlwaysDamageable_AndThrowsHomingLob()
        {
            var world = new BattleWorld();
            var player = new Player(150, 480, 62, 44, 195);
            var boss = new MatryonaBossEnemy(114, 72, 132, 148, 980, 2500)
            {
                BehaviorState = EnemyBehaviorState.Patrol,
                TargetY = 72,
                ThrowTimer = 0.01,
                DwellTimer = 0.03,
                Phase = 1,
                PerchIndex = 1,
                ScalingMultiplier = 1.88
            };
            world.AddEnemy(boss);

            world.UpdateCombat(0.05, player);
            Assert.AreEqual(1, world.PelmeniProjectiles.Count);
            var big = world.PelmeniProjectiles[0];
            Assert.AreEqual(PelmeniProjectileKind.Big, big.Kind);
            Assert.AreEqual(24.0, big.Hp, 0.001);
            Assert.AreEqual(26.0, big.Damage, 0.001);
            Assert.IsFalse(boss.IsInvulnerable);

            for (int i = 0; i < 5 && !boss.IsJumping; i++)
            {
                world.UpdateCombat(0.02, player);
            }
            Assert.IsTrue(boss.IsJumping);
            double startX = boss.X;
            Assert.IsTrue(boss.JumpEndX > startX + 20.0, "From the central perch Matryona must jump towards the right perch.");

            StepWorld(world, player, 0.4);
            Assert.IsTrue(boss.Y < 72.0, "During a jump Matryona must rise above the perch height.");
            Assert.IsTrue(boss.X > startX, "During a jump Matryona must move horizontally.");

            StepWorld(world, player, 0.5);
            Assert.IsFalse(boss.IsJumping);
            Assert.AreEqual(boss.JumpEndX, boss.X, 0.001);
            Assert.AreEqual(72.0, boss.Y, 0.001);
            Assert.IsTrue(boss.Hp > 0 && boss.IsAlive, "Matryona must stay a normal damageable target during jumps.");
        }

        [TestMethod]
        public void MatryonaBoss_PhaseTwoClearsEnemyShotsAndSpawnsTwoHamstersOnce()
        {
            var wallet = new RunWallet();
            wallet.Add(100);
            var world = new BattleWorld { Wallet = wallet };
            var player = new Player(260, 540, 62, 44, 195) { IsGodMode = true };
            var boss = new MatryonaBossEnemy(114, 72, 132, 148, 980, 2500)
            {
                BehaviorState = EnemyBehaviorState.Patrol,
                TargetY = 72,
                ThrowTimer = 5,
                DwellTimer = 5,
                Phase = 1,
                PerchIndex = 1,
                ScalingMultiplier = 1.88,
                Hp = 2500 * 0.54
            };
            world.AddEnemy(boss);
            world.AddBullet(new Bullet(40, 260, 8, 12, 100, false, 0, 25, BulletKind.BossPlasma));
            world.AddPelmeni(new PelmeniProjectile
            {
                Kind = PelmeniProjectileKind.Small,
                X = 80,
                Y = 260,
                Width = 14,
                Height = 12,
                Gravity = 260,
                Damage = 16,
                FlightSeconds = 0,
                LifetimeSeconds = 5,
                IsActive = true
            });

            world.UpdateCombat(0.02, player);

            Assert.AreEqual(2, boss.Phase);
            Assert.IsTrue(boss.SummonsTriggered);
            Assert.IsFalse(boss.IsInvulnerable);
            Assert.AreEqual(0, world.Bullets.Count, "Phase transition must clear ordinary enemy bullets.");
            Assert.AreEqual(0, world.PelmeniProjectiles.Count, "Phase transition must clear pelmeni shots.");

            var hamsters = world.Enemies.OfType<HamsterHopperEnemy>().ToList();
            Assert.AreEqual(2, hamsters.Count);
            Assert.IsTrue(hamsters.All(h => h.IsSummoned && h.CanSteal && h.IsAlive));
            Assert.IsTrue(hamsters.All(h => Math.Abs(h.Width - 34.0) < 0.001 && Math.Abs(h.Height - 32.0) < 0.001));
            Assert.IsTrue(hamsters.All(h => Math.Abs(h.MaxHp - 75.2) < 0.001));
            Assert.IsTrue(hamsters.All(h => h.Points == 30));

            boss.Hp = 2500 * 0.30;
            StepWorld(world, player, 0.2);
            Assert.AreEqual(2, world.Enemies.OfType<HamsterHopperEnemy>().Count(), "Phase-two helpers must be summoned only once.");
        }

        [TestMethod]
        public void MatryonaBoss_SummonedHamstersStealFromWallet_AndBossDeathReturnsEverything()
        {
            var wallet = new RunWallet();
            wallet.Add(100);
            var world = new BattleWorld { Wallet = wallet };
            var player = new Player(260, 540, 62, 44, 195) { IsGodMode = true };
            var boss = new MatryonaBossEnemy(114, 72, 132, 148, 980, 2500)
            {
                BehaviorState = EnemyBehaviorState.Patrol,
                TargetY = 72,
                ThrowTimer = 5,
                DwellTimer = 5,
                Phase = 1,
                PerchIndex = 1,
                ScalingMultiplier = 1.88,
                Hp = 2500 * 0.54
            };
            world.AddEnemy(boss);
            world.UpdateCombat(0.02, player);
            var hamsters = world.Enemies.OfType<HamsterHopperEnemy>().ToList();
            Assert.AreEqual(2, hamsters.Count);

            for (int i = 0; i < 240 && hamsters.Any(h => h.StolenTokens == 0); i++)
            {
                world.UpdateCombat(0.02, player);
            }

            Assert.IsTrue(hamsters.All(h => h.StolenTokens == 20), "Both summoned hamsters must be able to steal 20 tokens.");
            Assert.IsTrue(hamsters.All(h => h.Mode == HamsterHopperMode.Fleeing && h.IsAlive));
            Assert.AreEqual(60, wallet.Tokens);

            world.AddBullet(new Bullet(boss.X - 2, boss.Y - 2, boss.Width + 4, boss.Height + 4, 0, true, 0, 100000, BulletKind.PlayerLaser));
            world.UpdateCombat(0.016, player);

            Assert.IsFalse(boss.IsAlive);
            Assert.IsTrue(hamsters.All(h => !h.IsAlive && h.Mode == HamsterHopperMode.Gone && h.StolenTokens == 0));
            Assert.AreEqual(100, wallet.Tokens, "Killing Matryona must return tokens stolen by her surviving helpers.");
            Assert.IsFalse(world.HasAlivePrimaryEnemies());
        }

        [TestMethod]
        public void SpawnRules_HamsterAppearsInFirstEligibleWaveFromZoneTwo_AndNotInRestrictedSectors()
        {
            var node = new SectorNode { Id = 10, Layer = 7, Type = SectorType.Patrol };
            var layer7World = new BattleWorld();
            layer7World.SetSeed(123UL);
            new ArcadeWaveDirector().SpawnSectorWave(layer7World, node, loopIndex: 0, waveInSector: 1, totalWavesInSector: 3);
            Assert.AreEqual(1, layer7World.Enemies.OfType<HamsterHopperEnemy>().Count(h => !h.IsSummoned));
            var hamster = layer7World.Enemies.OfType<HamsterHopperEnemy>().First(h => !h.IsSummoned);
            Assert.AreEqual(Math.Round(80.0 * (1.0 + 0.08 * 6), 1), hamster.MaxHp, 0.001);
            Assert.AreEqual(55, hamster.Points);

            var layer6World = new BattleWorld();
            layer6World.SetSeed(123UL);
            new ArcadeWaveDirector().SpawnSectorWave(layer6World, new SectorNode { Id = 11, Layer = 6, Type = SectorType.Patrol }, loopIndex: 0, waveInSector: 1, totalWavesInSector: 3);
            Assert.AreEqual(0, layer6World.Enemies.OfType<HamsterHopperEnemy>().Count());

            var asteroidWorld = new BattleWorld();
            asteroidWorld.SetSeed(123UL);
            new ArcadeWaveDirector().SpawnSectorWave(asteroidWorld, new SectorNode { Id = 12, Layer = 9, Type = SectorType.AsteroidBelt }, loopIndex: 0, waveInSector: 1, totalWavesInSector: 2);
            Assert.AreEqual(0, asteroidWorld.Enemies.OfType<HamsterHopperEnemy>().Count());

            var convoyWorld = new BattleWorld();
            convoyWorld.SetSeed(123UL);
            new ArcadeWaveDirector().SpawnSectorWave(convoyWorld, new SectorNode { Id = 13, Layer = 8, Type = SectorType.Convoy }, loopIndex: 0, waveInSector: 1, totalWavesInSector: 2);
            Assert.AreEqual(0, convoyWorld.Enemies.OfType<HamsterHopperEnemy>().Count());
        }

        [TestMethod]
        public void GameDraftSerializer_RoundTripsMatryonaHamsterAndPelmeniState()
        {
            var director = new TutorialDirector();
            var player = new Player(150, 480, 62, 44, 195, 100, 100);
            director.StartDebugSectorBoss(player, bossLayer: 12, loopIndex: 0, seed: 42UL);
            var boss = (MatryonaBossEnemy)director.ActiveBoss;
            Assert.IsNotNull(boss);
            boss.X = 150;
            boss.Y = 64;
            boss.Hp = 1200;
            boss.Phase = 2;
            boss.BehaviorState = EnemyBehaviorState.Patrol;
            boss.TargetX = 150;
            boss.TargetY = 64;
            boss.ThrowTimer = 1.23;
            boss.DwellTimer = 0.67;
            boss.IsJumping = true;
            boss.JumpElapsed = 0.31;
            boss.JumpDuration = 0.85;
            boss.JumpStartX = 114;
            boss.JumpStartY = 72;
            boss.JumpEndX = 206;
            boss.JumpEndY = 72;
            boss.JumpArcHeight = 44;
            boss.PerchIndex = 2;
            boss.SummonsTriggered = true;
            boss.ScalingMultiplier = 1.88;

            var hamster = new HamsterHopperEnemy(42, 150, 34, 32, 30, 75.2, isSummoned: true)
            {
                Mode = HamsterHopperMode.Fleeing,
                CanSteal = true,
                NormalAttacksCompleted = 2,
                StolenTokens = 20,
                StateTimer = 1.7,
                TargetX = 42,
                TargetY = 150,
                BehaviorState = EnemyBehaviorState.Fleeing,
                IsHopping = true,
                HopElapsed = 0.2,
                HopDuration = 0.55,
                HopStartX = 60,
                HopStartY = 140,
                HopEndX = 90,
                HopEndY = 160,
                HopArcHeight = 31.2
            };
            director.World.AddEnemy(hamster);
            director.World.AddPelmeni(new PelmeniProjectile
            {
                Kind = PelmeniProjectileKind.Big,
                X = 172,
                Y = 124,
                Width = 28,
                Height = 24,
                VelocityX = 12,
                VelocityY = -80,
                Gravity = 620,
                Damage = 26,
                Hp = 17,
                MaxHp = 24,
                Age = 0.35,
                FlightSeconds = 1.4,
                SplitCount = 3,
                IsActive = true
            });

            var payload = director.ExportDraftPayload(player);
            var draft = GameDraftSerializer.Serialize(payload);
            Assert.AreEqual(GameDraft.CurrentSchemaVersion, draft.SchemaVersion);
            Assert.IsTrue(GameDraftSerializer.TryDeserialize(draft, out var restoredPayload));

            var targetDirector = new TutorialDirector();
            var targetPlayer = new Player(0, 0, 62, 44, 195, 100, 100);
            targetDirector.RestoreDraftPayload(restoredPayload, targetPlayer);

            var restoredBoss = targetDirector.ActiveBoss as MatryonaBossEnemy;
            Assert.IsNotNull(restoredBoss);
            Assert.AreEqual(1200, restoredBoss.Hp, 0.001);
            Assert.AreEqual(2, restoredBoss.Phase);
            Assert.AreEqual(EnemyBehaviorState.Patrol, restoredBoss.BehaviorState);
            Assert.AreEqual(1.23, restoredBoss.ThrowTimer, 0.001);
            Assert.AreEqual(0.67, restoredBoss.DwellTimer, 0.001);
            Assert.IsTrue(restoredBoss.IsJumping);
            Assert.AreEqual(0.31, restoredBoss.JumpElapsed, 0.001);
            Assert.AreEqual(206, restoredBoss.JumpEndX, 0.001);
            Assert.AreEqual(2, restoredBoss.PerchIndex);
            Assert.IsTrue(restoredBoss.SummonsTriggered);
            Assert.AreEqual(1.88, restoredBoss.ScalingMultiplier, 0.001);

            var restoredHamster = targetDirector.Enemies.OfType<HamsterHopperEnemy>().Single();
            Assert.IsTrue(restoredHamster.IsSummoned);
            Assert.IsTrue(restoredHamster.CanSteal);
            Assert.AreEqual(HamsterHopperMode.Fleeing, restoredHamster.Mode);
            Assert.AreEqual(20, restoredHamster.StolenTokens);
            Assert.AreEqual(2, restoredHamster.NormalAttacksCompleted);
            Assert.AreEqual(1.7, restoredHamster.StateTimer, 0.001);
            Assert.IsTrue(restoredHamster.IsHopping);
            Assert.AreEqual(0.2, restoredHamster.HopElapsed, 0.001);
            Assert.AreEqual(0.55, restoredHamster.HopDuration, 0.001);
            Assert.AreEqual(90, restoredHamster.HopEndX, 0.001);
            Assert.AreEqual(31.2, restoredHamster.HopArcHeight, 0.001);

            Assert.AreEqual(1, targetDirector.World.PelmeniProjectiles.Count);
            var restoredPelmen = targetDirector.World.PelmeniProjectiles[0];
            Assert.AreEqual(PelmeniProjectileKind.Big, restoredPelmen.Kind);
            Assert.AreEqual(17, restoredPelmen.Hp, 0.001);
            Assert.AreEqual(24, restoredPelmen.MaxHp, 0.001);
            Assert.AreEqual(0.35, restoredPelmen.Age, 0.001);
            Assert.AreEqual(3, restoredPelmen.SplitCount);
        }
    }
}
