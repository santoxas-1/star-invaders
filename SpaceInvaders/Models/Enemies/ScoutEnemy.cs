using System;
using SpaceInvaders.Services;

namespace SpaceInvaders.Models.Enemies
{
    // Дрон-разведчик: держит синхронный строй без слипания, подаёт сигнал перед выстрелом и меняет ритм огня по волнам
    public class ScoutEnemy : EnemyBase
    {
        private const double MinHorizontalSpacing = 44.0;
        private const double MinVerticalOverlapZone = 34.0;

        public int Row { get; }
        public int Column { get; }
        public double MoveDir { get; set; } = 1.0;
        public double SwayTimer { get; set; }
        public double ShootTimer { get; set; }
        public double PreFireTimer { get; set; }

        // Исходная позиция в строю и ступень ИИ бесконечного режима
        public double HomeX { get; set; }
        public double HomeY { get; set; }
        public int AiTier { get; set; }

        public ScoutEnemy(int row, int column, double x, double y, double width, double height, int points, double maxHp)
            : base(EnemyType.Scout, x, y, width, height, points, maxHp)
        {
            Row = row;
            Column = column;
            HomeX = x;
        }

        public override void Update(BattleWorld world, Player player, double dt)
        {
            if (BehaviorState == EnemyBehaviorState.Entering)
            {
                Y += (118 + (Row % 3) * 18) * dt;
                if (Y >= TargetY)
                {
                    Y = TargetY;
                    if (HomeY <= 0) HomeY = TargetY;
                    if (HomeX <= 0) HomeX = TargetX;
                    BehaviorState = EnemyBehaviorState.Patrol;
                    SwayTimer = Column * 0.55;
                }
                return;
            }

            bool aiActive = world != null && world.IsEndlessAiEnabled;
            int tier = aiActive
                ? (AiTier > 0 ? AiTier : EnemyAiCoordinator.GetAiTier(world.CurrentWaveNumber))
                : 0;

            if (aiActive && world != null)
            {
                if (HomeX <= 0) HomeX = TargetX;
                if (HomeY <= 0) HomeY = TargetY;

                // Мягкое взаимное отталкивание, если подкрепление или маневр сблизили двух разведчиков
                ResolveOverlap(world, dt);

                TargetX += (HomeX - TargetX) * Math.Min(1.0, dt * 3.0);

                double descent = world.EnemyAi.GetScoutDescentOffset(true);
                double maxAllowedY = EnemyAiCoordinator.ScoutMaxSafeBottomY - Height;
                double desiredY = Math.Min(maxAllowedY, HomeY + descent);
                Y += (desiredY - Y) * Math.Min(1.0, dt * 2.2);

                double sway = Math.Sin(world.EnemyAi.SquadSwayPhase) * EnemyAiCoordinator.ScoutSwayAmplitudePx;
                X = BattleWorld.ClampX(TargetX + sway, Width, 20);
            }
            else
            {
                SwayTimer += dt;
                double swaySpeed = 1.35 + (Column % 3) * 0.28;
                double swayAmp = (18 + (Column % 2) * 10) * MoveDir;
                X = BattleWorld.ClampX(TargetX + Math.Sin(SwayTimer * swaySpeed) * swayAmp, Width, 24);
            }

            if (PreFireTimer > 0)
            {
                PreFireTimer = Math.Max(0.0, PreFireTimer - dt);
                if (PreFireTimer <= 0.0)
                {
                    FirePlasma(world, player, aiActive, tier);
                }
                return;
            }

            ShootTimer -= dt;
            if (ShootTimer <= 0 && player != null && player.IsAlive)
            {
                if (!aiActive || world == null || world.EnemyAi.TryReserveScoutShotWindow(tier))
                {
                    PreFireTimer = EnemyAiCoordinator.ScoutPreFireSeconds;
                }
                else
                {
                    ShootTimer = 0.14 + world.Rng.NextDouble() * 0.12;
                }
            }
        }

        private void ResolveOverlap(BattleWorld world, double dt)
        {
            double minHomeX = 30.0;
            double maxHomeX = GameConfig.VirtualWidth - 30.0 - Width;

            for (int i = 0; i < world.Enemies.Count; i++)
            {
                if (!(world.Enemies[i] is ScoutEnemy other) || !other.IsAlive || other == this)
                {
                    continue;
                }

                if (other.BehaviorState != EnemyBehaviorState.Patrol)
                {
                    continue;
                }

                double dy = Math.Abs(other.Y - Y);
                if (dy >= MinVerticalOverlapZone)
                {
                    continue;
                }

                double otherHomeX = other.HomeX > 0 ? other.HomeX : other.TargetX;
                double dx = HomeX - otherHomeX;
                double absDx = Math.Abs(dx);
                if (absDx >= MinHorizontalSpacing)
                {
                    continue;
                }

                double dir = absDx > 0.5
                    ? Math.Sign(dx)
                    : (Column >= other.Column ? 1.0 : -1.0);

                double push = (MinHorizontalSpacing - absDx) * Math.Min(1.0, dt * 3.5);
                HomeX = Math.Max(minHomeX, Math.Min(maxHomeX, HomeX + dir * push));
            }
        }

        private void FirePlasma(BattleWorld world, Player player, bool aiActive, int tier)
        {
            var cfg = BalanceService.Current.Config.Enemies.Scout;
            ShootTimer = ComputeNextShootCooldown(world, cfg, aiActive, tier);

            if (player == null || !player.IsAlive)
            {
                return;
            }

            double bx = X + Width * 0.5 - 3;
            double by = Y + Height;
            double vx = 0;
            double vy = cfg.BulletSpeed;

            if (aiActive)
            {
                double maxDeg = EnemyAiCoordinator.GetScoutAimDegrees(tier);
                if (maxDeg > 0)
                {
                    double dx = (player.X + player.Width * 0.5) - (X + Width * 0.5);
                    double dy = Math.Max(40.0, (player.Y + player.Height * 0.5) - by);
                    double rawDeg = Math.Atan2(dx, dy) * (180.0 / Math.PI);
                    double clampedDeg = Math.Max(-maxDeg, Math.Min(maxDeg, rawDeg));
                    double rad = clampedDeg * (Math.PI / 180.0);
                    vx = Math.Sin(rad) * cfg.BulletSpeed;
                    vy = Math.Cos(rad) * cfg.BulletSpeed;
                }
            }

            world?.AddBullet(new Bullet(bx, by, 6, 11, vy, false, vx, cfg.BulletDamage, BulletKind.EnemyPlasma));
        }

        private static double ComputeNextShootCooldown(BattleWorld world, ScoutBalance cfg, bool aiActive, int tier)
        {
            double rand = world != null ? world.Rng.NextDouble() : 0.5;
            if (!aiActive)
            {
                return cfg.ShootMinSeconds + rand * cfg.ShootRandomExtraSeconds;
            }

            // Плавное уплотнение темпа по ступеням, сохраняя разброс + читаемые паузы
            switch (tier)
            {
                case 4:
                    return (cfg.ShootMinSeconds * 0.80) + rand * (cfg.ShootRandomExtraSeconds * 0.65);
                case 3:
                    return (cfg.ShootMinSeconds * 0.88) + rand * (cfg.ShootRandomExtraSeconds * 0.75);
                case 2:
                    return (cfg.ShootMinSeconds * 0.94) + rand * (cfg.ShootRandomExtraSeconds * 0.88);
                default:
                    return cfg.ShootMinSeconds + rand * cfg.ShootRandomExtraSeconds;
            }
        }
    }
}
