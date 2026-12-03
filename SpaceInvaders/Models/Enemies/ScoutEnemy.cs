using System;
using SpaceInvaders.Services;

namespace SpaceInvaders.Models.Enemies
{
    // Дрон-разведчик: звено «лидер + ведомые», пролёты с виража с флангов, дыхание строя и сигнал перед выстрелом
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

        // Исходная позиция в строю, ступень ИИ и роль живой эскадрильи
        public double HomeX { get; set; }
        public double HomeY { get; set; }
        public int AiTier { get; set; }
        public int SquadId { get; set; }
        public bool IsSquadLeader { get; set; }
        public double DisruptTimer { get; set; }
        public double DisruptVx { get; set; }

        // Отдельные пролётные виражи по восьмёрке (волны 5+) и периодические вылеты из строя по дуге (волны 3+)
        public bool IsLoopFlyer { get; set; }
        public double LoopPhase { get; set; }
        public double RotationAngle { get; set; }
        public bool IsSwooping { get; set; }
        public double SwoopTimer { get; set; }
        public double SwoopDuration { get; set; } = EnemyAiCoordinator.ScoutSwoopDurationSeconds;
        public double SwoopCooldown { get; set; } = 3.5;
        public double SwoopSide { get; set; } = 1.0;
        public double SwoopStartX { get; set; }
        public double SwoopStartY { get; set; }
        public bool SwoopShotFired { get; set; }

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

                if (DisruptTimer > 0)
                {
                    UpdateDisruptedFlight(world, dt);
                    return;
                }

                if (IsLoopFlyer)
                {
                    UpdateLoopFlyerFlight(dt);
                }
                else if (IsSwooping)
                {
                    UpdateSwoopFlight(world, player, dt);
                }
                else
                {
                    UpdateFormationPatrol(world, dt, tier);
                }
            }
            else
            {
                SwayTimer += dt;
                double swaySpeed = 1.35 + (Column % 3) * 0.28;
                double swayAmp = (18 + (Column % 2) * 10) * MoveDir;
                X = BattleWorld.ClampX(TargetX + Math.Sin(SwayTimer * swaySpeed) * swayAmp, Width, 24);
                RotationAngle = 0;
            }

            UpdateFiring(world, player, dt, aiActive, tier);
        }

        public override void OnKilled(BattleWorld world)
        {
            if (!IsSquadLeader || SquadId <= 0 || world == null)
            {
                return;
            }

            double leaderCenterX = X + Width * 0.5;
            for (int i = 0; i < world.Enemies.Count; i++)
            {
                if (world.Enemies[i].IsAlive &&
                    world.Enemies[i] is ScoutEnemy wingman &&
                    wingman != this &&
                    wingman.SquadId == SquadId &&
                    !wingman.IsSquadLeader)
                {
                    wingman.TriggerLeaderDisruption(leaderCenterX);
                }
            }
        }

        // При гибели командира ведомые теряют прицел и на 1.3 с разлетаются в стороны
        public void TriggerLeaderDisruption(double fallenLeaderCenterX)
        {
            DisruptTimer = EnemyAiCoordinator.ScoutDisruptSeconds;
            PreFireTimer = 0.0;
            ShootTimer = Math.Max(ShootTimer, 0.75);
            IsSwooping = false;

            double myCenterX = X + Width * 0.5;
            double dir = Math.Abs(myCenterX - fallenLeaderCenterX) > 2.0
                ? Math.Sign(myCenterX - fallenLeaderCenterX)
                : (Column % 2 == 0 ? -1.0 : 1.0);
            DisruptVx = dir * 56.0;
        }

        private void UpdateDisruptedFlight(BattleWorld world, double dt)
        {
            DisruptTimer = Math.Max(0.0, DisruptTimer - dt);
            double prevX = X;
            X = BattleWorld.ClampX(X + DisruptVx * dt, Width, 20);
            DisruptVx *= Math.Exp(-dt * 2.1);
            ResolveOverlap(world, dt);

            double vx = (X - prevX) / Math.Max(0.001, dt);
            double desiredRot = Math.Max(-18.0, Math.Min(18.0, -vx * 0.22));
            RotationAngle += (desiredRot - RotationAngle) * Math.Min(1.0, dt * 10.0);
        }

        private void UpdateLoopFlyerFlight(double dt)
        {
            double prevX = X;
            LoopPhase += dt * 1.15;

            double centerX = GameConfig.VirtualWidth * 0.5 - Width * 0.5;
            double targetLoopX = BattleWorld.ClampX(centerX + Math.Sin(LoopPhase) * 124.0, Width, 20);
            double targetLoopY = 184.0 + Math.Sin(LoopPhase * 2.0) * 46.0;

            X += (targetLoopX - X) * Math.Min(1.0, dt * 6.0);
            Y += (targetLoopY - Y) * Math.Min(1.0, dt * 6.0);

            double vx = (X - prevX) / Math.Max(0.001, dt);
            double desiredRot = Math.Max(-22.0, Math.Min(22.0, -vx * 0.14));
            RotationAngle += (desiredRot - RotationAngle) * Math.Min(1.0, dt * 8.0);
        }

        private void UpdateSwoopFlight(BattleWorld world, Player player, double dt)
        {
            SwoopTimer += dt;
            double duration = SwoopDuration > 0.5 ? SwoopDuration : EnemyAiCoordinator.ScoutSwoopDurationSeconds;
            double u = Math.Min(1.0, SwoopTimer / duration);
            double arc = Math.Sin(u * Math.PI);

            double prevX = X;
            double nextX = BattleWorld.ClampX(HomeX + arc * SwoopSide * 84.0, Width, 20);
            double nextY = Math.Min(EnemyAiCoordinator.ScoutMaxSwoopBottomY - Height, HomeY + Math.Pow(arc, 1.25) * 82.0);

            X = nextX;
            Y = nextY;

            double vx = (X - prevX) / Math.Max(0.001, dt);
            double desiredRot = Math.Max(-22.0, Math.Min(22.0, -vx * 0.14));
            RotationAngle += (desiredRot - RotationAngle) * Math.Min(1.0, dt * 10.0);

            if (u >= 0.42 && !SwoopShotFired && PreFireTimer <= 0.0 && player != null && player.IsAlive)
            {
                SwoopShotFired = true;
                PreFireTimer = EnemyAiCoordinator.ScoutPreFireSeconds;
            }

            if (u >= 1.0)
            {
                IsSwooping = false;
                double rand = world.Rng != null ? world.Rng.NextDouble() : 0.5;
                SwoopCooldown = EnemyAiCoordinator.ScoutSwoopMinIntervalSeconds + rand * 2.5;
                RotationAngle = 0.0;
            }
        }

        private void UpdateFormationPatrol(BattleWorld world, double dt, int tier)
        {
            ResolveOverlap(world, dt);

            TargetX += (HomeX - TargetX) * Math.Min(1.0, dt * 3.0);

            double descent = world.EnemyAi.GetScoutDescentOffset(true);
            double waveBreath = Math.Sin(world.EnemyAi.SquadSwayPhase * 1.15 + Row * 0.85 + Column * 0.25) * 3.5;
            double maxAllowedY = EnemyAiCoordinator.ScoutMaxSafeBottomY - Height;
            double desiredY = Math.Min(maxAllowedY, HomeY + descent) + waveBreath;
            Y += (desiredY - Y) * Math.Min(1.0, dt * 3.2);

            double sway = Math.Sin(world.EnemyAi.SquadSwayPhase) * EnemyAiCoordinator.ScoutSwayAmplitudePx;
            double desiredX = BattleWorld.ClampX(TargetX + sway, Width, 20);
            X += (desiredX - X) * Math.Min(1.0, dt * 10.0);
            RotationAngle += (0.0 - RotationAngle) * Math.Min(1.0, dt * 8.0);

            if (SwoopCooldown > 0)
            {
                SwoopCooldown = Math.Max(0.0, SwoopCooldown - dt);
            }
            else if (tier >= 2 && world.EnemyAi.TryAcquireSwoopSlot(this, world))
            {
                IsSwooping = true;
                SwoopTimer = 0.0;
                SwoopDuration = EnemyAiCoordinator.ScoutSwoopDurationSeconds;
                SwoopStartX = X;
                SwoopStartY = Y;
                SwoopSide = (X + Width * 0.5 < GameConfig.VirtualWidth * 0.5) ? 1.0 : -1.0;
                SwoopShotFired = false;
            }
        }

        private void UpdateFiring(BattleWorld world, Player player, double dt, bool aiActive, int tier)
        {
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

                if (other.BehaviorState != EnemyBehaviorState.Patrol || other.IsLoopFlyer || other.IsSwooping)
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
