using System;
using SpaceInvaders.Models;
using SpaceInvaders.Models.Enemies;

namespace SpaceInvaders.Services
{
    // Генератор волн бесконечного аркадного режима поверх общего BattleWorld
    public class ArcadeWaveDirector
    {
        public int WaveNumber { get; private set; }

        public void Reset()
        {
            WaveNumber = 0;
        }

        public void SpawnNextWave(BattleWorld world)
        {
            if (world == null) return;

            WaveNumber++;
            int scoutCount = Math.Min(6, 3 + WaveNumber);
            double spacing = (GameConfig.VirtualWidth - 60) / Math.Max(1, scoutCount - 1);

            for (int i = 0; i < scoutCount; i++)
            {
                double x = 30 + i * spacing - 18;
                double y = 158 + (i % 2) * 32;
                world.AddEnemy(new ScoutEnemy(
                    0,
                    i,
                    x,
                    -45 - i * 12,
                    36,
                    34,
                    25,
                    (4 + WaveNumber / 2) * 10)
                {
                    BehaviorState = EnemyBehaviorState.Entering,
                    TargetX = x,
                    TargetY = y,
                    ShootTimer = 1.1 + world.Rng.NextDouble() * 1.4
                });
            }

            if (WaveNumber >= 2)
            {
                int diverCount = Math.Min(3, WaveNumber - 1);
                for (int i = 0; i < diverCount; i++)
                {
                    double x = 70 + i * 95;
                    world.AddEnemy(new DiverEnemy(i, x, -80 - i * 25, 28, 42, 40, 40)
                    {
                        BehaviorState = EnemyBehaviorState.Entering,
                        TargetX = x,
                        TargetY = 208,
                        StateTimer = 1.5 + i * 1.3
                    });
                }
            }
        }
    }
}
