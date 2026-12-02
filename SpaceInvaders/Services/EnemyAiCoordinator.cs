using System;
using SpaceInvaders.Models;
using SpaceInvaders.Models.Enemies;

namespace SpaceInvaders.Services
{
    // Координатор тактического ИИ врагов для бесконечного режима (слоты пикировщиков, уклонение и Last-Stand)
    public sealed class EnemyAiCoordinator
    {
        public const double DiverTelegraphStaggerSeconds = 0.55;
        public const double DiverLeadLockRemainingSeconds = 0.35;
        public const double MaxScoutAimDegrees = 18.0;

        private double _timeSinceLastDiverTelegraph = DiverTelegraphStaggerSeconds;

        public void Reset()
        {
            _timeSinceLastDiverTelegraph = DiverTelegraphStaggerSeconds;
        }

        public void Step(double dt)
        {
            if (dt > 0)
            {
                _timeSinceLastDiverTelegraph += dt;
            }
        }

        public static int GetAiTier(int waveNumber)
        {
            if (waveNumber >= 5) return 3;
            if (waveNumber >= 3) return 2;
            return 1;
        }

        public static int GetMaxConcurrentDivers(int tier) => tier >= 3 ? 2 : 1;

        public static double GetScoutDodgeDistance(int tier)
        {
            if (tier >= 3) return 38.0;
            if (tier == 2) return 28.0;
            return 0.0;
        }

        public static double GetScoutDodgeCooldown(int tier)
        {
            if (tier >= 3) return 2.2;
            if (tier == 2) return 3.2;
            return 0.0;
        }

        public static double GetScoutAimDegrees(int tier, bool lastStand)
        {
            double baseDeg;
            if (tier >= 3) baseDeg = 16.0;
            else if (tier == 2) baseDeg = 10.0;
            else baseDeg = 0.0;

            if (baseDeg > 0.0 && lastStand)
            {
                baseDeg += 3.0;
            }

            return Math.Min(MaxScoutAimDegrees, baseDeg);
        }

        public static double GetDiverLeadFactor(int tier)
        {
            if (tier >= 3) return 0.60;
            if (tier == 2) return 0.35;
            return 0.0;
        }

        public bool IsLastStand(BattleWorld world)
        {
            if (world == null || !world.IsEndlessAiEnabled)
            {
                return false;
            }

            int alive = world.CountAliveEnemies();
            return alive > 0 && alive <= 2;
        }

        // Разрешает пикировщику начать телеграф только при свободном слоте и выдержанной паузе между рывками
        public bool TryAcquireDiveSlot(DiverEnemy requester, BattleWorld world)
        {
            if (requester == null || world == null)
            {
                return false;
            }

            if (_timeSinceLastDiverTelegraph < DiverTelegraphStaggerSeconds)
            {
                return false;
            }

            int tier = requester.AiTier > 0 ? requester.AiTier : GetAiTier(world.CurrentWaveNumber);
            int maxActive = GetMaxConcurrentDivers(tier);
            int activeCount = 0;

            for (int i = 0; i < world.Enemies.Count; i++)
            {
                var enemy = world.Enemies[i];
                if (!enemy.IsAlive || enemy == requester)
                {
                    continue;
                }

                if (enemy is DiverEnemy other &&
                    (other.BehaviorState == EnemyBehaviorState.Telegraphing ||
                     other.BehaviorState == EnemyBehaviorState.Diving))
                {
                    activeCount++;
                }
            }

            if (activeCount >= maxActive)
            {
                return false;
            }

            _timeSinceLastDiverTelegraph = 0.0;
            return true;
        }

        public static Bullet FindThreateningPlayerBullet(ScoutEnemy scout, BattleWorld world)
        {
            if (scout == null || world == null)
            {
                return null;
            }

            double scoutCx = scout.X + scout.Width * 0.5;
            double scoutBottom = scout.Y + scout.Height;
            double horizontalRange = scout.Width * 0.78;
            Bullet closest = null;
            double closestDistY = double.MaxValue;

            for (int i = 0; i < world.Bullets.Count; i++)
            {
                var b = world.Bullets[i];
                if (!b.IsActive || !b.IsFromPlayer || b.VelocityY >= 0)
                {
                    continue;
                }

                double distY = b.Y - scoutBottom;
                if (distY < -scout.Height * 0.35 || distY > 150.0)
                {
                    continue;
                }

                double bulletCx = b.X + b.Width * 0.5;
                if (Math.Abs(bulletCx - scoutCx) <= horizontalRange && distY < closestDistY)
                {
                    closestDistY = distY;
                    closest = b;
                }
            }

            return closest;
        }
    }
}
