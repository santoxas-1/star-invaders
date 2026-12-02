using System;
using SpaceInvaders.Services;

namespace SpaceInvaders.Models.Enemies
{
    // Пикирующий камикадзе: патрулирует, координирует слоты атаки, телеграфирует и таранит игрока
    public class DiverEnemy : EnemyBase
    {
        public int Column { get; }
        public double StateTimer { get; set; }
        public double Vx { get; set; }
        public double Vy { get; set; }
        public double RotationAngle { get; set; }

        // Параметры тактического ИИ (упреждение с фиксацией цели за 0.35 с до рывка)
        public int AiTier { get; set; }
        public bool LeadLocked { get; set; }

        public DiverEnemy(int column, double x, double y, double width, double height, int points, double maxHp)
            : base(EnemyType.Diver, x, y, width, height, points, maxHp)
        {
            Column = column;
        }

        public override void Update(BattleWorld world, Player player, double dt)
        {
            bool aiActive = world != null && world.IsEndlessAiEnabled;
            int tier = aiActive
                ? (AiTier > 0 ? AiTier : EnemyAiCoordinator.GetAiTier(world.CurrentWaveNumber))
                : 0;
            bool lastStand = aiActive && world.EnemyAi.IsLastStand(world);
            double speedMult = lastStand ? 1.25 : 1.0;

            switch (BehaviorState)
            {
                case EnemyBehaviorState.Entering:
                    RotationAngle = 0;
                    LeadLocked = false;
                    Y += (132 + (Column % 3) * 18) * dt * speedMult;
                    if (Y >= TargetY)
                    {
                        Y = TargetY;
                        BehaviorState = EnemyBehaviorState.Patrol;
                    }
                    break;

                case EnemyBehaviorState.Patrol:
                    RotationAngle = 0;
                    LeadLocked = false;
                    StateTimer -= dt * (lastStand ? 1.0 / 0.75 : 1.0);
                    X = BattleWorld.ClampX(TargetX + Math.Sin(StateTimer * (2.2 + (Column % 2) * 0.5) * speedMult) * 20, Width, 20);

                    if (StateTimer <= 0 && player != null && player.IsAlive)
                    {
                        if (aiActive && !world.EnemyAi.TryAcquireDiveSlot(this, world))
                        {
                            StateTimer = 0.35;
                            break;
                        }

                        var cfg = BalanceService.Current.Config.Enemies.Diver;
                        BehaviorState = EnemyBehaviorState.Telegraphing;
                        StateTimer = cfg.TelegraphSeconds;
                        LeadLocked = false;
                        UpdateAimTarget(world, player, aiActive, tier);
                        world?.NotifyDiverTelegraphing();
                    }
                    break;

                case EnemyBehaviorState.Telegraphing:
                    StateTimer -= dt;

                    if (aiActive && !LeadLocked)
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
                        double diveSpeed = (cfg.DiveBaseSpeed + (Column % 3) * cfg.DiveColumnBonusSpeed) * speedMult;
                        Vx = (dx / len) * diveSpeed;
                        Vy = (dy / len) * diveSpeed;
                        RotationAngle = Math.Atan2(-Vx, Vy) * (180.0 / Math.PI);
                        LeadLocked = true;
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

                    // Если промахнулся — заходит на новый заход сверху
                    if (Y > GameConfig.VirtualHeight + 45 || X < -50 || X > GameConfig.VirtualWidth + 50)
                    {
                        double safeX = player != null ? player.X : GameConfig.VirtualWidth * 0.5;
                        TargetX = Math.Max(42, Math.Min(GameConfig.VirtualWidth - 74, safeX));
                        X = TargetX;
                        Y = -45;
                        TargetY = 140;
                        StateTimer = lastStand ? 1.2 : 1.6;
                        RotationAngle = 0;
                        LeadLocked = false;
                        BehaviorState = EnemyBehaviorState.Entering;
                    }
                    break;
            }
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

            if (leadFactor > 0.0 && world != null)
            {
                double predictedX = playerCx + world.PlayerVx * 0.45 * leadFactor;
                TargetX = Math.Max(44.0, Math.Min(GameConfig.VirtualWidth - 44.0, predictedX));
            }
            else
            {
                TargetX = playerCx;
            }

            TargetY = playerCy;
        }
    }
}
