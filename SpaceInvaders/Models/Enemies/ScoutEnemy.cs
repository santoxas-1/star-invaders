using System;
using SpaceInvaders.Services;

namespace SpaceInvaders.Models.Enemies
{
    // Дрон-разведчик: маневрирует, при включённом ИИ уклоняется от пуль и ведёт прицельный огонь
    public class ScoutEnemy : EnemyBase
    {
        public int Row { get; }
        public int Column { get; }
        public double MoveDir { get; set; } = 1.0;
        public double SwayTimer { get; set; }
        public double ShootTimer { get; set; }

        // Параметры тактического ИИ для бесконечного режима (по умолчанию выключены)
        public int AiTier { get; set; }
        public double DodgeOffsetX { get; set; }
        public double DodgeCooldown { get; set; }
        public double DodgeTimer { get; set; }
        public double DodgeDir { get; set; }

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

            bool aiActive = world != null && world.IsEndlessAiEnabled;
            int tier = aiActive
                ? (AiTier > 0 ? AiTier : EnemyAiCoordinator.GetAiTier(world.CurrentWaveNumber))
                : 0;
            bool lastStand = aiActive && world.EnemyAi.IsLastStand(world);
            double speedMult = lastStand ? 1.25 : 1.0;

            UpdateDodgeStrafe(world, dt, aiActive, tier);

            SwayTimer += dt * speedMult;
            double swaySpeed = 1.35 + (Column % 3) * 0.28;
            double swayAmp = (18 + (Column % 2) * 10) * MoveDir;
            X = BattleWorld.ClampX(TargetX + Math.Sin(SwayTimer * swaySpeed) * swayAmp + DodgeOffsetX, Width, 24);

            ShootTimer -= dt * (lastStand ? 1.0 / 0.75 : 1.0);
            if (ShootTimer <= 0 && player != null && player.IsAlive)
            {
                var cfg = BalanceService.Current.Config.Enemies.Scout;
                double nextCooldown = cfg.ShootMinSeconds + (world != null ? world.Rng.NextDouble() : 0.5) * cfg.ShootRandomExtraSeconds;
                ShootTimer = lastStand ? nextCooldown * 0.75 : nextCooldown;

                double bx = X + Width * 0.5 - 3;
                double by = Y + Height;
                double vx = 0;
                double vy = cfg.BulletSpeed;

                if (aiActive)
                {
                    double maxDeg = EnemyAiCoordinator.GetScoutAimDegrees(tier, lastStand);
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
        }

        private void UpdateDodgeStrafe(BattleWorld world, double dt, bool aiActive, int tier)
        {
            if (DodgeCooldown > 0)
            {
                DodgeCooldown = Math.Max(0, DodgeCooldown - dt);
            }

            double dodgeDist = EnemyAiCoordinator.GetScoutDodgeDistance(tier);

            if (DodgeTimer > 0)
            {
                DodgeTimer = Math.Max(0, DodgeTimer - dt);
                double step = (dodgeDist / 0.22) * dt;
                DodgeOffsetX += DodgeDir * step;
                if (Math.Abs(DodgeOffsetX) > dodgeDist)
                {
                    DodgeOffsetX = Math.Sign(DodgeOffsetX) * dodgeDist;
                }
                return;
            }

            if (aiActive && tier >= 2 && dodgeDist > 0 && DodgeCooldown <= 0)
            {
                var threat = EnemyAiCoordinator.FindThreateningPlayerBullet(this, world);
                if (threat != null)
                {
                    double scoutCx = X + Width * 0.5;
                    double bulletCx = threat.X + threat.Width * 0.5;
                    double dir = scoutCx >= bulletCx ? 1.0 : -1.0;

                    double minAllowed = 24.0;
                    double maxAllowed = GameConfig.VirtualWidth - 24.0 - Width;
                    double projected = TargetX + DodgeOffsetX + dir * dodgeDist;
                    if (projected < minAllowed || projected > maxAllowed)
                    {
                        double altProjected = TargetX + DodgeOffsetX - dir * dodgeDist;
                        if (altProjected >= minAllowed && altProjected <= maxAllowed)
                        {
                            dir = -dir;
                        }
                    }

                    DodgeDir = dir;
                    DodgeTimer = 0.22;
                    DodgeCooldown = EnemyAiCoordinator.GetScoutDodgeCooldown(tier);
                    return;
                }
            }

            if (Math.Abs(DodgeOffsetX) > 0.01)
            {
                DodgeOffsetX *= Math.Exp(-dt * 4.5);
                if (Math.Abs(DodgeOffsetX) < 0.4)
                {
                    DodgeOffsetX = 0;
                }
            }
        }
    }
}
