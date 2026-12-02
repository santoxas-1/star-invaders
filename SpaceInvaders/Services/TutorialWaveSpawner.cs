using System;
using SpaceInvaders.Models;
using SpaceInvaders.Models.Enemies;

namespace SpaceInvaders.Services
{
    // Спавнер волн, астероидов и босса для сценария обучения
    internal sealed class TutorialWaveSpawner
    {
        public void SpawnInitialAsteroids(BattleWorld world, EnemiesAndBossesBalance enemiesCfg)
        {
            var rng = world.Rng;
            var bigCfg = enemiesCfg.AsteroidLarge;
            var smallCfg = enemiesCfg.AsteroidSmall;
            double[] bigXs = { 56, 178, 298 };
            double[] bigStartYs = { -38, -112, -176 };
            double[] bigTargetYs = { 126, 178, 146 };

            for (int i = 0; i < bigXs.Length; i++)
            {
                double scale = 47 + rng.NextDouble() * 9;
                double w = scale * (0.93 + rng.NextDouble() * 0.14);
                double h = scale * (0.93 + rng.NextDouble() * 0.14);
                double spawnX = BattleWorld.ClampX(bigXs[i] + (rng.NextDouble() - 0.5) * 20 - w * 0.5, w, 18);

                world.AddEnemy(new AsteroidEnemy(AsteroidKind.Large, i, spawnX, bigStartYs[i], w, h, bigCfg.Points, bigCfg.Hp)
                {
                    BehaviorState = EnemyBehaviorState.Entering,
                    TargetX = spawnX,
                    TargetY = bigTargetYs[i] + (rng.NextDouble() - 0.5) * 14,
                    EnterSpeed = 48 + rng.NextDouble() * 14,
                    CruiseVy = 28 + rng.NextDouble() * 12,
                    RotationAngle = rng.Next(0, 360),
                    RotationSpeed = (rng.NextDouble() < 0.5 ? -1 : 1) * (28 + rng.NextDouble() * 24),
                    FlipX = rng.Next(2) == 0,
                    FlipY = rng.Next(2) == 0,
                    VisualTintIndex = rng.Next(0, 5)
                });
            }

            double[] smallXs = { 38, 108, 180, 252, 320 };
            double[] smallStartYs = { -52, -92, -134, -178, -214 };
            double[] smallCruiseVys = { 32, 40, 29, 43, 35 };
            int variantOffset = rng.Next(0, 7);

            for (int i = 0; i < smallXs.Length; i++)
            {
                double baseSize = 24 + rng.NextDouble() * 7;
                double w = baseSize * (0.88 + rng.NextDouble() * 0.24);
                double h = baseSize * (0.88 + rng.NextDouble() * 0.24);
                double spawnX = BattleWorld.ClampX(smallXs[i] + (rng.NextDouble() - 0.5) * 18 - w * 0.5, w, 18);

                world.AddEnemy(new AsteroidEnemy(AsteroidKind.InitialSmall, (variantOffset + i) % 7, spawnX, smallStartYs[i], w, h, smallCfg.Points, smallCfg.Hp)
                {
                    BehaviorState = EnemyBehaviorState.Patrol,
                    CruiseVy = smallCruiseVys[i],
                    Vy = smallCruiseVys[i],
                    RotationAngle = rng.Next(0, 360),
                    RotationSpeed = (rng.NextDouble() < 0.5 ? -1 : 1) * (48 + rng.NextDouble() * 52),
                    FlipX = rng.Next(2) == 0,
                    FlipY = rng.Next(2) == 0,
                    VisualTintIndex = rng.Next(0, 5)
                });
            }
        }

        public void SpawnWave1Scouts(BattleWorld world, EnemiesAndBossesBalance enemiesCfg)
        {
            double[] xs = { 56, 138, 222, 304 };
            double[] ys = { 148, 192, 166, 208 };
            for (int i = 0; i < xs.Length; i++)
            {
                AddScout(world, enemiesCfg, i % 3, i, xs[i], ys[i], -36 - i * 24, 1.15 + i * 0.5, i % 2 == 0 ? 1 : -1);
            }
        }

        public void SpawnWave1Reinforcement(BattleWorld world, EnemiesAndBossesBalance enemiesCfg)
        {
            double[] scoutXs = { 92, 180, 268 };
            double[] scoutYs = { 136, 180, 218 };
            for (int i = 0; i < scoutXs.Length; i++)
            {
                AddScout(world, enemiesCfg, (i + 1) % 3, i + 4, scoutXs[i], scoutYs[i], -46 - i * 28, 1.4 + i * 0.45, i % 2 == 0 ? -1 : 1);
            }

            double[] diverXs = { 54, 306 };
            double[] diverYs = { 198, 234 };
            for (int i = 0; i < diverXs.Length; i++)
            {
                AddDiver(world, enemiesCfg, i, diverXs[i], diverYs[i], -78 - i * 32, 2.5 + i * 1.8);
            }
        }

        public void SpawnWave2Divers(BattleWorld world, EnemiesAndBossesBalance enemiesCfg)
        {
            double[] scoutXs = { 104, 256 };
            double[] scoutYs = { 154, 186 };
            for (int i = 0; i < scoutXs.Length; i++)
            {
                AddScout(world, enemiesCfg, i, i, scoutXs[i], scoutYs[i], -40 - i * 22, 1.25 + i * 0.7, i == 0 ? 1 : -1);
            }

            double[] diverXs = { 64, 296 };
            double[] diverYs = { 212, 240 };
            for (int i = 0; i < diverXs.Length; i++)
            {
                AddDiver(world, enemiesCfg, i, diverXs[i], diverYs[i], -68 - i * 28, 2.8 + i * 1.9);
            }
        }

        public void SpawnWave2Reinforcement(BattleWorld world, EnemiesAndBossesBalance enemiesCfg)
        {
            double[] scoutXs = { 62, 180, 298 };
            double[] scoutYs = { 140, 174, 216 };
            for (int i = 0; i < scoutXs.Length; i++)
            {
                AddScout(world, enemiesCfg, (i + 1) % 3, i + 2, scoutXs[i], scoutYs[i], -48 - i * 30, 1.15 + i * 0.55, i % 2 == 0 ? -1 : 1);
            }

            double[] diverXs = { 122, 238 };
            double[] diverYs = { 198, 248 };
            for (int i = 0; i < diverXs.Length; i++)
            {
                AddDiver(world, enemiesCfg, i + 2, diverXs[i], diverYs[i], -84 - i * 34, 2.2 + i * 1.85);
            }
        }

        public void SpawnTutorialBoss(BattleWorld world, EnemiesAndBossesBalance enemiesCfg)
        {
            var bossCfg = enemiesCfg.TutorialBoss;
            double w = bossCfg.Width;
            double h = bossCfg.Height;
            world.AddEnemy(new TutorialBossEnemy((GameConfig.VirtualWidth - w) * 0.5, -120, w, h, bossCfg.Points, bossCfg.Hp)
            {
                BehaviorState = EnemyBehaviorState.Entering,
                TargetX = (GameConfig.VirtualWidth - w) * 0.5,
                TargetY = bossCfg.TargetY,
                ShootTimer = bossCfg.Phase1ShootCooldown,
                MoveDir = 1,
                Phase = 1
            });
        }

        public bool IsInitialGroupCleared(BattleWorld world, int initialCount, double reinforcementKilledRatio) =>
            (initialCount - world.CountAliveEnemies()) >= initialCount * reinforcementKilledRatio;

        private static void AddScout(BattleWorld world, EnemiesAndBossesBalance enemiesCfg, int row, int col, double centerX, double targetY, double startY, double shootTimer, double moveDir)
        {
            var scoutCfg = enemiesCfg.Scout;
            double w = scoutCfg.Width;
            double h = scoutCfg.Height;
            world.AddEnemy(new ScoutEnemy(row, col, centerX - w * 0.5, startY, w, h, scoutCfg.Points, scoutCfg.Hp)
            {
                BehaviorState = EnemyBehaviorState.Entering,
                TargetX = centerX - w * 0.5,
                TargetY = targetY,
                ShootTimer = shootTimer,
                MoveDir = moveDir
            });
        }

        private static void AddDiver(BattleWorld world, EnemiesAndBossesBalance enemiesCfg, int col, double centerX, double targetY, double startY, double stateTimer)
        {
            var diverCfg = enemiesCfg.Diver;
            double w = diverCfg.Width;
            double h = diverCfg.Height;
            world.AddEnemy(new DiverEnemy(col, centerX - w * 0.5, startY, w, h, diverCfg.Points, diverCfg.Hp)
            {
                BehaviorState = EnemyBehaviorState.Entering,
                TargetX = centerX - w * 0.5,
                TargetY = targetY,
                StateTimer = stateTimer
            });
        }
    }
}
