using System;
using SpaceInvaders.Services;

namespace SpaceInvaders.Models.Enemies
{
    // Матрёна-Пельменница: прыгает между тремя насестами, швыряет делящиеся пельмени,
    // а во второй фазе зовёт из кастрюли двух хомячат-поварят
    public class MatryonaBossEnemy : BossEnemyBase
    {
        public override string DisplayNameKey => "Boss_Matryona_Name";

        public double ThrowTimer { get; set; }
        public double DwellTimer { get; set; }
        public bool IsJumping { get; set; }
        public double JumpElapsed { get; set; }
        public double JumpDuration { get; set; }
        public double JumpStartX { get; set; }
        public double JumpStartY { get; set; }
        public double JumpEndX { get; set; }
        public double JumpEndY { get; set; }
        public double JumpArcHeight { get; set; }
        public int PerchIndex { get; set; } = 1;
        public bool SummonsTriggered { get; set; }
        public double ScalingMultiplier { get; set; } = 1.0;

        public MatryonaBossEnemy(double x, double y, double width, double height, int points, double maxHp)
            : base(EnemyType.MatryonaBoss, x, y, width, height, points, maxHp)
        {
        }

        public override void Update(BattleWorld world, Player player, double dt)
        {
            if (!IsAlive || world == null || dt <= 0)
            {
                return;
            }

            var cfg = BalanceService.Current.Config.Enemies.MatryonaBoss;

            if (BehaviorState == EnemyBehaviorState.Entering)
            {
                Y += cfg.EnterSpeed * dt;
                if (Y >= TargetY)
                {
                    Y = TargetY;
                    X = (GameConfig.VirtualWidth - Width) * 0.5;
                    PerchIndex = 1;
                    BehaviorState = EnemyBehaviorState.Patrol;
                    DwellTimer = CurrentJumpDwell(cfg);
                    ThrowTimer = cfg.FirstThrowDelaySeconds;
                }
                return;
            }

            if (BehaviorState == EnemyBehaviorState.Defeated)
            {
                return;
            }

            if (Phase == 1 && MaxHp > 0 && Hp <= MaxHp * cfg.Phase2HpRatio)
            {
                EnterPhaseTwo(world, cfg);
            }

            if (IsJumping)
            {
                AdvanceJump(dt, cfg);
                return;
            }

            ThrowTimer -= dt;
            if (ThrowTimer <= 0)
            {
                FireBigPelmen(world, player, cfg);
                ThrowTimer = CurrentThrowInterval(cfg);
            }

            DwellTimer -= dt;
            if (DwellTimer <= 0)
            {
                BeginJump(cfg);
            }
        }

        private void EnterPhaseTwo(BattleWorld world, MatryonaBossBalance cfg)
        {
            Phase = 2;
            SummonsTriggered = true;
            world.ClearEnemyBullets();
            world.Feel.OnBossPhaseTransition();
            world.AddExplosion(new Explosion(X + Width * 0.18, Y + Height * 0.12, Width * 0.64, Height * 0.5, 0.32));

            ThrowTimer = cfg.Phase2FirstThrowDelaySeconds;
            if (!IsJumping)
            {
                DwellTimer = Math.Min(Math.Max(0.05, DwellTimer), cfg.Phase2JumpDwellSeconds);
            }

            SpawnSummons(world, cfg);
        }

        private void SpawnSummons(BattleWorld world, MatryonaBossBalance cfg)
        {
            int count = Math.Max(0, cfg.SummonCount);
            if (count == 0)
            {
                return;
            }

            var hamsterCfg = BalanceService.Current.Config.Enemies.HamsterHopper;
            double hp = Math.Max(1.0, Math.Round(cfg.SummonHp * (ScalingMultiplier > 0 ? ScalingMultiplier : 1.0), 1));
            double spawnY = Y + Height * 0.62 - cfg.SummonHeight * 0.5;

            for (int i = 0; i < count; i++)
            {
                double anchor = i % 2 == 0 ? 0.12 : 0.88;
                double spawnX = X + Width * anchor - cfg.SummonWidth * 0.5;
                spawnX = Math.Max(8.0, Math.Min(GameConfig.VirtualWidth - cfg.SummonWidth - 8.0, spawnX));

                world.AddEnemy(new HamsterHopperEnemy(
                    spawnX,
                    spawnY + (i / 2) * 8.0,
                    cfg.SummonWidth,
                    cfg.SummonHeight,
                    cfg.SummonPoints,
                    hp,
                    isSummoned: true)
                {
                    Mode = HamsterHopperMode.Idle,
                    CanSteal = true,
                    BehaviorState = EnemyBehaviorState.Patrol,
                    StateTimer = hamsterCfg.PerchPauseSeconds,
                    TargetX = spawnX,
                    TargetY = spawnY + (i / 2) * 8.0
                });
            }
        }

        private void BeginJump(MatryonaBossBalance cfg)
        {
            double[] perches = GetPerchPositions(cfg);
            int next = (PerchIndex + 1) % perches.Length;

            PerchIndex = next;
            IsJumping = true;
            JumpElapsed = 0;
            JumpDuration = Math.Max(0.1, cfg.JumpDurationSeconds);
            JumpArcHeight = Math.Max(0, cfg.JumpArcHeight);
            JumpStartX = X;
            JumpStartY = Y;
            JumpEndX = perches[next];
            JumpEndY = cfg.PerchY;
            TargetX = JumpEndX;
            TargetY = JumpEndY;
        }

        private static double[] GetPerchPositions(MatryonaBossBalance cfg)
        {
            double margin = Math.Max(0, cfg.PerchMarginX);
            double center = (GameConfig.VirtualWidth - cfg.Width) * 0.5;
            double right = Math.Max(margin, GameConfig.VirtualWidth - cfg.Width - margin);
            return new[] { margin, Math.Max(margin, Math.Min(right, center)), right };
        }

        private void AdvanceJump(double dt, MatryonaBossBalance cfg)
        {
            JumpElapsed += dt;
            double raw = JumpDuration > 0 ? Math.Max(0.0, Math.Min(1.0, JumpElapsed / JumpDuration)) : 1.0;
            double eased = raw * raw * (3.0 - 2.0 * raw);

            X = JumpStartX + (JumpEndX - JumpStartX) * eased;
            Y = JumpStartY + (JumpEndY - JumpStartY) * raw - 4.0 * JumpArcHeight * raw * (1.0 - raw);

            if (raw >= 1.0)
            {
                X = JumpEndX;
                Y = JumpEndY;
                IsJumping = false;
                JumpElapsed = 0;
                DwellTimer = CurrentJumpDwell(cfg);
            }
        }

        private double CurrentJumpDwell(MatryonaBossBalance cfg) =>
            Phase >= 2 ? cfg.Phase2JumpDwellSeconds : cfg.Phase1JumpDwellSeconds;

        private double CurrentThrowInterval(MatryonaBossBalance cfg) =>
            Phase >= 2 ? cfg.Phase2ThrowIntervalSeconds : cfg.Phase1ThrowIntervalSeconds;

        private void FireBigPelmen(BattleWorld world, Player player, MatryonaBossBalance cfg)
        {
            double startX = X + Width * 0.5;
            double startY = Y + Height * 0.52;
            double targetX = player != null ? player.X + player.Width * 0.5 : startX;
            double targetY = player != null ? player.Y + player.Height * 0.5 : GameConfig.VirtualHeight - 130.0;

            targetX = Math.Max(14.0, Math.Min(GameConfig.VirtualWidth - 14.0, targetX));
            targetY = Math.Max(80.0, Math.Min(GameConfig.VirtualHeight - 18.0, targetY));

            world.AddPelmeni(PelmeniProjectile.CreateLob(
                PelmeniProjectileKind.Big,
                startX,
                startY,
                targetX,
                targetY,
                cfg.BigPelmeniWidth,
                cfg.BigPelmeniHeight,
                cfg.BigPelmeniDamage,
                cfg.BigPelmeniFlightSeconds,
                cfg.BigPelmeniGravity,
                cfg.BigPelmeniHp,
                cfg.SmallPelmeniCount));
        }

        public override void OnKilled(BattleWorld world)
        {
            if (world == null)
            {
                return;
            }

            for (int i = 0; i < world.Enemies.Count; i++)
            {
                if (world.Enemies[i] is HamsterHopperEnemy hamster &&
                    hamster.IsSummoned &&
                    hamster.IsAlive)
                {
                    hamster.DismissAndReturnStolen(world);
                }
            }
        }
    }
}
