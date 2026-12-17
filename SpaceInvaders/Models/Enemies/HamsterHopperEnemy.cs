using System;
using SpaceInvaders.Services;

namespace SpaceInvaders.Models.Enemies
{
    // Этапы жизни хомяка: вход, ожидание на насесте, замах, прыжок, побег с добычей
    public enum HamsterHopperMode
    {
        Entering = 0,
        Idle = 1,
        WindingUp = 2,
        Hopping = 3,
        Fleeing = 4,
        Gone = 5
    }

    // Хомяк-попрыгун: не держит строй, скачет по дугам и бросает пельмени,
    // а после первой атаки пытается утащить жетоны из кошелька и сбежать
    public class HamsterHopperEnemy : EnemyBase
    {
        public HamsterHopperMode Mode { get; set; } = HamsterHopperMode.Entering;
        public bool IsSummoned { get; set; }
        public bool CanSteal { get; set; } = true;
        public int NormalAttacksCompleted { get; set; }
        public int StolenTokens { get; set; }
        public double StateTimer { get; set; }
        public bool IsHopping { get; set; }
        public double HopElapsed { get; set; }
        public double HopDuration { get; set; }
        public double HopStartX { get; set; }
        public double HopStartY { get; set; }
        public double HopEndX { get; set; }
        public double HopEndY { get; set; }
        public double HopArcHeight { get; set; }

        public bool IsWindingUp => Mode == HamsterHopperMode.WindingUp;
        public bool IsFleeingWithLoot => Mode == HamsterHopperMode.Fleeing;

        public HamsterHopperEnemy(
            double x,
            double y,
            double width,
            double height,
            int points,
            double maxHp,
            bool isSummoned = false)
            : base(EnemyType.HamsterHopper, x, y, width, height, points, maxHp)
        {
            IsSummoned = isSummoned;
            BehaviorState = EnemyBehaviorState.Entering;
        }

        public override void Update(BattleWorld world, Player player, double dt)
        {
            if (!IsAlive || world == null || dt <= 0)
            {
                return;
            }

            var cfg = BalanceService.Current.Config.Enemies.HamsterHopper;
            switch (Mode)
            {
                case HamsterHopperMode.Entering:
                    Y += cfg.EnterSpeed * dt;
                    if (Y >= TargetY)
                    {
                        Y = TargetY;
                        Mode = HamsterHopperMode.Idle;
                        StateTimer = cfg.PerchPauseSeconds;
                        BehaviorState = EnemyBehaviorState.Patrol;
                    }
                    break;

                case HamsterHopperMode.Idle:
                    StateTimer -= dt;
                    if (StateTimer <= 0)
                    {
                        Mode = HamsterHopperMode.WindingUp;
                        StateTimer = cfg.AttackWindupSeconds;
                        BehaviorState = EnemyBehaviorState.Telegraphing;
                    }
                    break;

                case HamsterHopperMode.WindingUp:
                    StateTimer -= dt;
                    if (StateTimer <= 0)
                    {
                        ExecuteAttack(world, player, cfg);
                        if (Mode == HamsterHopperMode.WindingUp)
                        {
                            StartHop(world, cfg, fleeing: false);
                            Mode = HamsterHopperMode.Hopping;
                        }
                    }
                    break;

                case HamsterHopperMode.Hopping:
                    AdvanceHop(dt);
                    if (!IsHopping)
                    {
                        Mode = HamsterHopperMode.Idle;
                        StateTimer = cfg.PerchPauseSeconds;
                        BehaviorState = EnemyBehaviorState.Patrol;
                    }
                    break;

                case HamsterHopperMode.Fleeing:
                    StateTimer -= dt;
                    if (StateTimer <= 0)
                    {
                        EscapeWithLoot();
                        break;
                    }

                    if (IsHopping)
                    {
                        AdvanceHop(dt);
                        if (!IsHopping)
                        {
                            StartHop(world, cfg, fleeing: true);
                        }
                    }
                    else
                    {
                        StartHop(world, cfg, fleeing: true);
                    }
                    break;
            }
        }

        private void ExecuteAttack(BattleWorld world, Player player, HamsterHopperBalance cfg)
        {
            bool triesToSteal = CanSteal &&
                                NormalAttacksCompleted >= cfg.NormalAttacksBeforeTheft &&
                                world.Wallet != null &&
                                world.Wallet.Tokens > 0;

            if (triesToSteal)
            {
                int stolen = world.Wallet.StealTokens(cfg.StealTokens);
                if (stolen > 0)
                {
                    StolenTokens += stolen;
                    NormalAttacksCompleted++;
                    Mode = HamsterHopperMode.Fleeing;
                    StateTimer = cfg.FleeSeconds;
                    BehaviorState = EnemyBehaviorState.Fleeing;
                    IsHopping = false;
                    StartHop(world, cfg, fleeing: true);
                    return;
                }
            }

            if (player != null && player.IsAlive)
            {
                double damage = IsSummoned
                    ? BalanceService.Current.Config.Enemies.MatryonaBoss.SummonPelmeniDamage
                    : cfg.PelmeniDamage;
                double targetX = Math.Max(10.0, Math.Min(GameConfig.VirtualWidth - 10.0, player.X + player.Width * 0.5));
                double targetY = Math.Max(80.0, Math.Min(GameConfig.VirtualHeight - 16.0, player.Y + player.Height * 0.5));
                world.AddPelmeni(PelmeniProjectile.CreateLob(
                    PelmeniProjectileKind.Small,
                    X + Width * 0.5,
                    Y + Height * 0.35,
                    targetX,
                    targetY,
                    cfg.PelmeniWidth,
                    cfg.PelmeniHeight,
                    damage,
                    cfg.PelmeniFlightSeconds,
                    cfg.LobGravity,
                    hp: 0,
                    splitCount: 0));
            }

            NormalAttacksCompleted++;
        }

        private void StartHop(BattleWorld world, HamsterHopperBalance cfg, bool fleeing)
        {
            double margin = 10.0;
            double minX = margin;
            double maxX = Math.Max(minX, GameConfig.VirtualWidth - Width - margin);

            double nextX = minX + world.Rng.NextDouble() * Math.Max(0.0, maxX - minX);
            for (int attempt = 0; attempt < 6 && Math.Abs(nextX - X) < 38.0 && maxX - minX >= 38.0; attempt++)
            {
                nextX = minX + world.Rng.NextDouble() * (maxX - minX);
            }

            double nextY = cfg.PerchMinY + world.Rng.NextDouble() * Math.Max(0.0, cfg.PerchMaxY - cfg.PerchMinY);
            nextY = Math.Max(40.0, Math.Min(nextY, Math.Max(40.0, GameConfig.VirtualHeight * 0.30)));

            HopStartX = X;
            HopStartY = Y;
            HopEndX = nextX;
            HopEndY = nextY;
            HopElapsed = 0;
            HopDuration = fleeing ? cfg.FleeHopDurationSeconds : cfg.HopDurationSeconds;
            HopArcHeight = fleeing ? cfg.HopArcHeight * 0.65 : cfg.HopArcHeight;
            IsHopping = true;
            BehaviorState = fleeing ? EnemyBehaviorState.Fleeing : EnemyBehaviorState.Patrol;
        }

        private void AdvanceHop(double dt)
        {
            HopElapsed += dt;
            double raw = HopDuration > 0 ? Math.Max(0.0, Math.Min(1.0, HopElapsed / HopDuration)) : 1.0;
            double eased = raw * raw * (3.0 - 2.0 * raw);
            X = HopStartX + (HopEndX - HopStartX) * eased;
            Y = HopStartY + (HopEndY - HopStartY) * raw - 4.0 * HopArcHeight * raw * (1.0 - raw);

            if (raw >= 1.0)
            {
                X = HopEndX;
                Y = HopEndY;
                IsHopping = false;
                HopElapsed = 0;
                if (Mode != HamsterHopperMode.Fleeing)
                {
                    BehaviorState = EnemyBehaviorState.Patrol;
                }
            }
        }

        private void EscapeWithLoot()
        {
            IsAlive = false;
            IsHopping = false;
            Mode = HamsterHopperMode.Gone;
            BehaviorState = EnemyBehaviorState.Defeated;
        }

        public override void OnKilled(BattleWorld world)
        {
            if (StolenTokens > 0 && world?.Wallet != null)
            {
                world.Wallet.ReturnStolen(StolenTokens);
            }
            StolenTokens = 0;
        }

        // Гибель хозяйки: помощник исчезает, но ничего из украденного не пропадает
        public void DismissAndReturnStolen(BattleWorld world)
        {
            if (!IsAlive)
            {
                return;
            }

            if (StolenTokens > 0 && world?.Wallet != null)
            {
                world.Wallet.ReturnStolen(StolenTokens);
            }
            StolenTokens = 0;
            IsAlive = false;
            IsHopping = false;
            Mode = HamsterHopperMode.Gone;
            BehaviorState = EnemyBehaviorState.Defeated;
        }
    }
}
