using System;
using SpaceInvaders.Services;

namespace SpaceInvaders.Models.Enemies
{
    // Дрон-разведчик: маневрирует синусоидой и периодически стреляет плазмой вниз
    public class ScoutEnemy : EnemyBase
    {
        public int Row { get; }
        public int Column { get; }
        public double MoveDir { get; set; } = 1.0;
        public double SwayTimer { get; set; }
        public double ShootTimer { get; set; }

        public ScoutEnemy(int row, int column, double x, double y, double width, double height, int points, double maxHp)
            : base(EnemyType.Scout, x, y, width, height, points, maxHp)
        {
            Row = row;
            Column = column;
        }

        public override void Update(BattleWorld world, Player player, double dt)
        {
            if (BehaviorState == EnemyBehaviorState.Entering)
            {
                Y += (118 + (Row % 3) * 18) * dt;
                if (Y >= TargetY)
                {
                    Y = TargetY;
                    BehaviorState = EnemyBehaviorState.Patrol;
                    SwayTimer = Column * 0.55;
                }
                return;
            }

            SwayTimer += dt;
            double swaySpeed = 1.35 + (Column % 3) * 0.28;
            double swayAmp = (18 + (Column % 2) * 10) * MoveDir;
            X = BattleWorld.ClampX(TargetX + Math.Sin(SwayTimer * swaySpeed) * swayAmp, Width, 24);

            ShootTimer -= dt;
            if (ShootTimer <= 0 && player.IsAlive)
            {
                var cfg = BalanceService.Current.Config.Enemies.Scout;
                ShootTimer = cfg.ShootMinSeconds + world.Rng.NextDouble() * cfg.ShootRandomExtraSeconds;
                double bx = X + Width * 0.5 - 3;
                double by = Y + Height;
                world.AddBullet(new Bullet(bx, by, 6, 11, cfg.BulletSpeed, false, 0, cfg.BulletDamage, BulletKind.EnemyPlasma));
            }
        }
    }
}
