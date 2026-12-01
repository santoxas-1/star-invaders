using System;
using SpaceInvaders.Services;

namespace SpaceInvaders.Models.Enemies
{
    // Тренировочный босс обучения (3 стадии, ротация залпов и перегрузка ядра)
    public class TutorialBossEnemy : EnemyBase
    {
        public int Phase { get; set; } = 1;
        public double MoveDir { get; set; } = 1.0;
        public double ShootTimer { get; set; } = 1.35;
        public int AttackPatternIndex { get; set; }
        public double ChargeProgress { get; set; }

        public TutorialBossEnemy(double x, double y, double width, double height, int points, double maxHp)
            : base(EnemyType.TutorialBoss, x, y, width, height, points, maxHp)
        {
        }

        public override void Update(BattleWorld world, Player player, double dt)
        {
            if (BehaviorState == EnemyBehaviorState.Entering)
            {
                Y += 85 * dt;
                if (Y >= TargetY)
                {
                    Y = TargetY;
                    BehaviorState = EnemyBehaviorState.Patrol;
                }
                return;
            }

            if (BehaviorState == EnemyBehaviorState.Overcharging)
            {
                double centerX = (GameConfig.VirtualWidth - Width) * 0.5;
                X += (centerX - X) * Math.Min(1.0, dt * 4.0);
                ChargeProgress = 0;
                return;
            }

            const double margin = 28;
            double moveSpeed = Phase >= 2 ? 96 : 74;
            X += MoveDir * moveSpeed * dt;
            if (X <= margin)
            {
                X = margin;
                MoveDir = 1;
            }
            else if (X + Width >= GameConfig.VirtualWidth - margin)
            {
                X = GameConfig.VirtualWidth - margin - Width;
                MoveDir = -1;
            }

            double telegraphWindow = Phase >= 2 ? 0.50 : 0.55;
            ShootTimer -= dt;
            if (ShootTimer <= telegraphWindow && ShootTimer > 0)
            {
                ChargeProgress = 1.0 - (ShootTimer / telegraphWindow);
                return;
            }

            ChargeProgress = 0;
            if (ShootTimer > 0)
            {
                return;
            }

            FirePattern(world, player);
        }

        private void FirePattern(BattleWorld world, Player player)
        {
            double cx = X + Width * 0.5 - 4;
            double cy = Y + Height * 0.85;
            double leftWingX = X + Width * 0.12 - 4;
            double rightWingX = X + Width * 0.88 - 4;
            double wy = Y + Height * 0.72;

            if (Phase >= 2)
            {
                ShootTimer = 1.22;
                AttackPatternIndex = (AttackPatternIndex + 1) % 3;

                if (AttackPatternIndex == 0)
                {
                    FireAimedVolley(world, player, leftWingX, rightWingX, wy, 218.0, 22);
                    world.AddBullet(new Bullet(cx, cy, 8, 12, 195, false, 0, 22, BulletKind.BossPlasma));
                }
                else if (AttackPatternIndex == 1)
                {
                    double[] vxs = { -112, -56, 0, 56, 112 };
                    FireFanVolley(world, cx, cy, vxs, 185, 22);
                }
                else
                {
                    world.AddBullet(new Bullet(leftWingX, wy, 8, 12, 198, false, 74, 22, BulletKind.BossPlasma));
                    world.AddBullet(new Bullet(rightWingX, wy, 8, 12, 198, false, -74, 22, BulletKind.BossPlasma));
                    world.AddBullet(new Bullet(leftWingX, wy, 8, 12, 195, false, -22, 22, BulletKind.BossPlasma));
                    world.AddBullet(new Bullet(rightWingX, wy, 8, 12, 195, false, 22, 22, BulletKind.BossPlasma));
                }
            }
            else
            {
                ShootTimer = 1.55;
                AttackPatternIndex = (AttackPatternIndex + 1) % 2;

                if (AttackPatternIndex == 0)
                {
                    double[] vxs = { -62, 0, 62 };
                    FireFanVolley(world, cx, cy, vxs, 180, 24);
                }
                else
                {
                    FireAimedVolley(world, player, leftWingX, rightWingX, wy, 200.0, 22);
                }
            }
        }

        private static void FireFanVolley(BattleWorld world, double cx, double cy, double[] vxs, double vy, double damage)
        {
            for (int i = 0; i < vxs.Length; i++)
            {
                world.AddBullet(new Bullet(cx, cy, 8, 12, vy, false, vxs[i], damage, BulletKind.BossPlasma));
            }
        }

        private static void FireAimedVolley(BattleWorld world, Player player, double leftX, double rightX, double wy, double speed, double damage)
        {
            double targetCx = player.X + player.Width * 0.5;
            double targetCy = player.Y + player.Height * 0.5;

            FireSingleAimed(world, leftX, wy, targetCx, targetCy, speed, damage);
            FireSingleAimed(world, rightX, wy, targetCx, targetCy, speed, damage);
        }

        private static void FireSingleAimed(BattleWorld world, double muzzleX, double wy, double targetCx, double targetCy, double speed, double damage)
        {
            double dx = targetCx - muzzleX;
            double dy = Math.Max(120, targetCy - wy);
            double len = Math.Sqrt(dx * dx + dy * dy);
            world.AddBullet(new Bullet(muzzleX, wy, 8, 12, (dy / len) * speed, false, (dx / len) * speed, damage, BulletKind.BossPlasma));
        }
    }
}
