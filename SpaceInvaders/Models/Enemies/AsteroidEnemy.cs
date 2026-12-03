using System;
using SpaceInvaders.Services;

namespace SpaceInvaders.Models.Enemies
{
    public enum AsteroidKind
    {
        Large,
        InitialSmall,
        Shard
    }

    // Астероид: крупный (раскалывается на осколки), малый из пояса или осколок после взрыва
    public class AsteroidEnemy : EnemyBase
    {
        public AsteroidKind Kind { get; }
        public int VariantIndex { get; }
        public double EnterSpeed { get; set; }
        public double Vx { get; set; }
        public double Vy { get; set; }
        public double CruiseVx { get; set; }
        public double CruiseVy { get; set; }
        public double BurstTimer { get; set; }
        public double RotationAngle { get; set; }
        public double RotationSpeed { get; set; }
        public bool FlipX { get; set; }
        public bool FlipY { get; set; }
        public int VisualTintIndex { get; set; }
        public bool IsAmbientHazard { get; set; }

        public bool IsSmall => Kind != AsteroidKind.Large;

        public AsteroidEnemy(
            AsteroidKind kind,
            int variantIndex,
            double x,
            double y,
            double width,
            double height,
            int points,
            double maxHp)
            : base(EnemyType.Asteroid, x, y, width, height, points, maxHp)
        {
            Kind = kind;
            VariantIndex = variantIndex;
        }

        public override void Update(BattleWorld world, Player player, double dt)
        {
            RotationAngle = (RotationAngle + RotationSpeed * dt) % 360.0;
            double vh = GameConfig.VirtualHeight > 0 ? GameConfig.VirtualHeight : 640;

            if (Kind == AsteroidKind.Large)
            {
                if (BehaviorState == EnemyBehaviorState.Entering)
                {
                    Y += EnterSpeed * dt;
                    if (Y >= TargetY)
                    {
                        Y = TargetY;
                        Vx = 0;
                        BehaviorState = EnemyBehaviorState.Patrol;
                    }
                }
                else
                {
                    Vx = 0;
                    Y += CruiseVy * dt;
                    BounceHorizontalAndWrapBottom(world, vh);
                }
            }
            else if (Kind == AsteroidKind.InitialSmall)
            {
                Vx = 0;
                Y += CruiseVy * dt;
                BounceHorizontalAndWrapBottom(world, vh);
            }
            else
            {
                if (BurstTimer > 0)
                {
                    BurstTimer = Math.Max(0, BurstTimer - dt);
                }
                else
                {
                    double steer = Math.Min(1.0, dt * 2.4);
                    Vx += (CruiseVx - Vx) * steer;
                    Vy += (CruiseVy - Vy) * steer;
                }

                X += Vx * dt;
                Y += Vy * dt;

                if (Y < 40 && Vy < 0)
                {
                    Y = 40;
                    Vy = Math.Abs(Vy) * 0.4;
                }

                BounceHorizontalAndWrapBottom(world, vh);
            }

            if (player.IsAlive && Intersects(player.X + 6, player.Y + 6, player.Width - 12, player.Height - 12))
            {
                var cfg = BalanceService.Current.Config.Enemies;
                if (IsSmall)
                {
                    world.DamagePlayer(player, cfg.AsteroidSmall.RamDamage);
                    IsAlive = false;
                    BehaviorState = EnemyBehaviorState.Defeated;
                    world.AddExplosion(new Explosion(X - 4, Y - 4, Width + 8, Height + 8, 0.28));
                }
                else
                {
                    world.DamagePlayer(player, cfg.AsteroidLarge.RamDamage);
                    Y = Math.Max(40, Y - 26);
                    if (ApplyDamage(cfg.AsteroidLarge.SelfRamDamage))
                    {
                        world.AddExplosion(new Explosion(X - 6, Y - 6, Width + 12, Height + 12, 0.36));
                        OnKilled(world);
                    }
                }
            }
        }

        // Раскалывает большой астероид на осколки при уничтожении
        public override void OnKilled(BattleWorld world)
        {
            if (Kind != AsteroidKind.Large)
            {
                return;
            }

            var cfg = BalanceService.Current.Config.Enemies;
            var rng = world.Rng;
            int minS = Math.Max(1, cfg.AsteroidLarge.MinShards);
            int maxS = Math.Max(minS, cfg.AsteroidLarge.MaxShards);
            int count = rng.Next(minS, maxS + 1);
            double cx = X + Width * 0.5;
            double cy = Y + Height * 0.5;

            for (int i = 0; i < count; i++)
            {
                double baseSize = 23 + rng.NextDouble() * 8;
                double w = baseSize * (0.88 + rng.NextDouble() * 0.24);
                double h = baseSize * (0.88 + rng.NextDouble() * 0.24);
                double angle = Math.PI * 0.15 + (count > 1 ? (i / (double)(count - 1)) * Math.PI * 0.70 : Math.PI * 0.35);
                angle += (rng.NextDouble() - 0.5) * 0.45;
                double burstSpeed = 42 + rng.NextDouble() * 28;
                double vx = Math.Cos(angle) * burstSpeed;
                double cruiseVx = (vx >= 0 ? 1 : -1) * (12 + rng.NextDouble() * 12);
                double cruiseVy = 30 + rng.NextDouble() * 14;

                world.AddEnemy(new AsteroidEnemy(
                    AsteroidKind.Shard,
                    rng.Next(0, 7),
                    cx - w * 0.5,
                    cy - h * 0.5,
                    w,
                    h,
                    cfg.AsteroidSmall.Points,
                    cfg.AsteroidSmall.Hp)
                {
                    BehaviorState = EnemyBehaviorState.Patrol,
                    CruiseVx = cruiseVx,
                    CruiseVy = cruiseVy,
                    Vx = vx,
                    Vy = Math.Sin(angle) * burstSpeed * 0.55,
                    BurstTimer = 0.45,
                    RotationAngle = rng.Next(0, 360),
                    RotationSpeed = (rng.NextDouble() < 0.5 ? -1 : 1) * (50 + rng.NextDouble() * 55),
                    FlipX = rng.Next(2) == 0,
                    FlipY = rng.Next(2) == 0,
                    VisualTintIndex = rng.Next(0, 5),
                    IsAmbientHazard = IsAmbientHazard
                });
            }
        }

        private void BounceHorizontalAndWrapBottom(BattleWorld world, double vh)
        {
            const double minX = 14;
            double maxX = GameConfig.VirtualWidth - minX - Width;
            if (X < minX)
            {
                X = minX;
                Vx = Math.Abs(Vx);
                CruiseVx = Math.Abs(CruiseVx);
            }
            else if (X > maxX)
            {
                X = maxX;
                Vx = -Math.Abs(Vx);
                CruiseVx = -Math.Abs(CruiseVx);
            }

            if (Y > vh + 14)
            {
                Y = -Height - 16 - world.Rng.NextDouble() * 48;
                X = 24 + world.Rng.NextDouble() * Math.Max(40, GameConfig.VirtualWidth - 48 - Width);
            }
        }
    }
}
