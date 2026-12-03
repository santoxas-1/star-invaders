using System;
using SpaceInvaders.Services;

namespace SpaceInvaders.Models.Enemies
{
    // Пикирующий камикадзе: плавно патрулирует без скачков, телеграфирует двумя цветами до низа экрана и возвращается на безопасное место
    public class DiverEnemy : EnemyBase
    {
        public int Column { get; }
        public double StateTimer { get; set; }
        public double SwayPhase { get; set; }
        public double PatrolRampTimer { get; set; }
        public double Vx { get; set; }
        public double Vy { get; set; }
        public double RotationAngle { get; set; }

        // Исходный слот в строю, ступень ИИ и парный перекрёстный заход
        public double HomeX { get; set; }
        public double HomeY { get; set; }
        public int AiTier { get; set; }
        public bool LeadLocked { get; set; }
        public int CrossPairSide { get; set; }

        public DiverEnemy(int column, double x, double y, double width, double height, int points, double maxHp)
            : base(EnemyType.Diver, x, y, width, height, points, maxHp)
        {
            Column = column;
            HomeX = x;
        }

        public override void Update(BattleWorld world, Player player, double dt)
        {
            bool aiActive = world != null && world.IsEndlessAiEnabled;
            int tier = aiActive
                ? (AiTier > 0 ? AiTier : EnemyAiCoordinator.GetAiTier(world.CurrentWaveNumber))
                : 0;

            switch (BehaviorState)
            {
                case EnemyBehaviorState.Entering:
                    RotationAngle = 0;
                    LeadLocked = false;
                    CrossPairSide = 0;
                    Y += (132 + (Column % 3) * 18) * dt;
                    if (Y >= TargetY)
                    {
                        Y = TargetY;
                        if (HomeY <= 0) HomeY = TargetY;
                        if (HomeX <= 0) HomeX = TargetX;
                        SwayPhase = 0.0;
                        PatrolRampTimer = 0.0;
                        BehaviorState = EnemyBehaviorState.Patrol;
                    }
                    break;

                case EnemyBehaviorState.Patrol:
                {
                    RotationAngle = 0;
                    LeadLocked = false;
                    CrossPairSide = 0;

                    double patrolRate = (aiActive && tier >= 3 && EnemyAiCoordinator.IsPlayerEdgeCamping(player))
                        ? 1.25
                        : 1.0;
                    StateTimer -= dt * patrolRate;

                    // Плавная фаза качания не зависит от StateTimer, поэтому при прилёте и ожидании слота нет скачков
                    SwayPhase += dt * (2.0 + (Column % 2) * 0.35);
                    PatrolRampTimer = Math.Min(0.45, PatrolRampTimer + dt);
                    double ramp = PatrolRampTimer / 0.45;
                    double anchorX = HomeX > 0 ? HomeX : TargetX;
                    double desiredX = BattleWorld.ClampX(anchorX + Math.Sin(SwayPhase) * 16.0 * ramp, Width, 20);
                    X += (desiredX - X) * Math.Min(1.0, dt * 12.0);

                    if (StateTimer <= 0 && player != null && player.IsAlive)
                    {
                        if (aiActive && world != null)
                        {
                            if (world.EnemyAi.TryAcquireCrossDivePair(this, world, player, out var partner))
                            {
                                BeginTelegraph(world, player, aiActive, tier);
                                int partnerTier = partner.AiTier > 0 ? partner.AiTier : tier;
                                partner.BeginTelegraph(world, player, aiActive, partnerTier);
                                break;
                            }

                            if (!world.EnemyAi.TryAcquireDiveSlot(this, world))
                            {
                                StateTimer = 0.35;
                                break;
                            }
                        }

                        BeginTelegraph(world, player, aiActive, tier);
                    }
                    break;
                }

                case EnemyBehaviorState.Telegraphing:
                    StateTimer -= dt;

                    if (!LeadLocked)
                    {
                        if (StateTimer <= EnemyAiCoordinator.DiverLeadLockRemainingSeconds)
                        {
                            LeadLocked = true;
                        }
                        else
                        {
                            UpdateAimTarget(world, player, aiActive, tier);
                        }
                    }

                    {
                        double cx = X + Width * 0.5;
                        double cy = Y + Height * 0.5;
                        double dx = TargetX - cx;
                        double dy = Math.Max(80, TargetY - cy);
                        double targetAngle = Math.Atan2(-dx, dy) * (180.0 / Math.PI);
                        RotationAngle += (targetAngle - RotationAngle) * Math.Min(1.0, dt * 10.0);
                    }

                    if (StateTimer <= 0)
                    {
                        var cfg = BalanceService.Current.Config.Enemies.Diver;
                        double cx = X + Width * 0.5;
                        double cy = Y + Height * 0.5;
                        double dx = TargetX - cx;
                        double dy = Math.Max(80, TargetY - cy);
                        double len = Math.Sqrt(dx * dx + dy * dy);
                        double diveSpeed = cfg.DiveBaseSpeed + (Column % 3) * cfg.DiveColumnBonusSpeed;
                        Vx = (dx / len) * diveSpeed;
                        Vy = (dy / len) * diveSpeed;
                        RotationAngle = Math.Atan2(-Vx, Vy) * (180.0 / Math.PI);
                        LeadLocked = true;
                        CrossPairSide = 0;
                        BehaviorState = EnemyBehaviorState.Diving;
                    }
                    break;

                case EnemyBehaviorState.Diving:
                    X += Vx * dt;
                    Y += Vy * dt;
                    RotationAngle = Math.Atan2(-Vx, Vy) * (180.0 / Math.PI);

                    if (player != null && player.IsAlive && Intersects(player.X + 6, player.Y + 6, player.Width - 12, player.Height - 12))
                    {
                        world?.DamagePlayer(player, BalanceService.Current.Config.Enemies.Diver.RamDamage);
                        IsAlive = false;
                        BehaviorState = EnemyBehaviorState.Defeated;
                        world?.AddExplosion(new Explosion(X, Y, Width + 10, Height + 10, 0.35));
                        return;
                    }

                    // Если промахнулся — возвращается на исходное место если безопасно, иначе на свободный фланг и закрепляет его за собой (без телепорта)
                    if (Y > GameConfig.VirtualHeight + 45 || X < -50 || X > GameConfig.VirtualWidth + 50)
                    {
                        double returnX = world != null
                            ? world.EnemyAi.FindSafeReturnX(this, world, player)
                            : (HomeX > 0 ? HomeX : 52.0);
                        HomeX = returnX;
                        TargetX = returnX;
                        X = returnX;
                        Y = -45;
                        TargetY = HomeY > 0 ? HomeY : 165;
                        StateTimer = 1.65;
                        SwayPhase = 0.0;
                        PatrolRampTimer = 0.0;
                        RotationAngle = 0;
                        LeadLocked = false;
                        CrossPairSide = 0;
                        BehaviorState = EnemyBehaviorState.Entering;
                    }
                    break;
            }
        }

        internal void BeginTelegraph(BattleWorld world, Player player, bool aiActive, int tier)
        {
            var cfg = BalanceService.Current.Config.Enemies.Diver;
            BehaviorState = EnemyBehaviorState.Telegraphing;
            StateTimer = cfg.TelegraphSeconds;
            LeadLocked = false;
            UpdateAimTarget(world, player, aiActive, tier);
            world?.NotifyDiverTelegraphing();
        }

        private void UpdateAimTarget(BattleWorld world, Player player, bool aiActive, int tier)
        {
            if (player == null)
            {
                return;
            }

            double playerCx = player.X + player.Width * 0.5;
            double playerCy = player.Y + player.Height * 0.5;
            double leadFactor = aiActive ? EnemyAiCoordinator.GetDiverLeadFactor(tier) : 0.0;

            double aimX = playerCx;
            if (leadFactor > 0.0 && world != null)
            {
                aimX = playerCx + world.PlayerVx * 0.45 * leadFactor;
            }

            if (CrossPairSide != 0)
            {
                aimX += CrossPairSide * 44.0;
            }

            TargetX = Math.Max(40.0, Math.Min(GameConfig.VirtualWidth - 40.0, aimX));
            TargetY = playerCy;
        }
    }
}
