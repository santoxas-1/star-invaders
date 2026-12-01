using System;
using SpaceInvaders.Models;
using SpaceInvaders.Models.Enemies;

namespace SpaceInvaders.Services
{
    // Генератор волн бесконечного аркадного режима поверх общего BattleWorld
    public class ArcadeWaveDirector
    {
        public int WaveNumber { get; private set; }

        public void SetWaveNumber(int waveNumber)
        {
            WaveNumber = waveNumber > 0 ? waveNumber : 0;
        }

        public void Reset()
        {
            WaveNumber = 0;
        }

        public void SpawnNextWave(BattleWorld world)
        {
            if (world == null) return;

            var arcade = BalanceService.Current.Config.Waves.Arcade;
            var scoutCfg = BalanceService.Current.Config.Enemies.Scout;
            var diverCfg = BalanceService.Current.Config.Enemies.Diver;

            WaveNumber++;
            int scoutCount = Math.Min(arcade.MaxScouts, arcade.BaseScouts + WaveNumber);
            double spacing = (GameConfig.VirtualWidth - 60) / Math.Max(1, scoutCount - 1);

            for (int i = 0; i < scoutCount; i++)
            {
                double x = 30 + i * spacing - scoutCfg.Width * 0.5;
                double y = 158 + (i % 2) * 32;
                double hp = arcade.ScoutBaseHp + (WaveNumber / 2) * arcade.ScoutHpPerTwoWaves;
                world.AddEnemy(new ScoutEnemy(
                    0,
                    i,
                    x,
                    -45 - i * 12,
                    scoutCfg.Width,
                    scoutCfg.Height,
                    arcade.ScoutPoints,
                    hp)
                {
                    BehaviorState = EnemyBehaviorState.Entering,
                    TargetX = x,
                    TargetY = y,
                    ShootTimer = 1.1 + world.Rng.NextDouble() * 1.4
                });
            }

            if (WaveNumber >= arcade.DiverStartWave)
            {
                int diverCount = Math.Min(arcade.MaxDivers, WaveNumber - 1);
                for (int i = 0; i < diverCount; i++)
                {
                    double x = 70 + i * 95;
                    world.AddEnemy(new DiverEnemy(i, x, -80 - i * 25, diverCfg.Width, diverCfg.Height, arcade.DiverPoints, arcade.DiverHp)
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
