using System;
using SpaceInvaders.Services;

namespace SpaceInvaders.Models.Enemies
{
    // Пикирующий камикадзе: патрулирует, телеграфирует прицел и таранит игрока
    public class DiverEnemy : EnemyBase
    {
        public int Column { get; }
        public double StateTimer { get; set; }
        public double Vx { get; set; }
        public double Vy { get; set; }
        public double RotationAngle { get; set; }

        public DiverEnemy(int column, double x, double y, double width, double height, int points, double maxHp)
            : base(EnemyType.Diver, x, y, width, height, points, maxHp)
        {
            Column = column;
        }

        public override void Update(BattleWorld world, Player player, double dt)
        {
            switch (BehaviorState)
            {
                case EnemyBehaviorState.Entering:
                    RotationAngle = 0;
                    Y += (132 + (Column % 3) * 18) * dt;
                    if (Y >= TargetY)
                    {
                        Y = TargetY;
                        BehaviorState = EnemyBehaviorState.Patrol;
                    }
                    break;

                case EnemyBehaviorState.Patrol:
                    RotationAngle = 0;
                    StateTimer -= dt;
                    X = BattleWorld.ClampX(TargetX + Math.Sin(StateTimer * (2.2 + (Column % 2) * 0.5)) * 20, Width, 20);
                    if (StateTimer <= 0 && player.IsAlive)
                    {
                        var cfg = BalanceService.Current.Config.Enemies.Diver;
                        BehaviorState = EnemyBehaviorState.Telegraphing;
                        StateTimer = cfg.TelegraphSeconds;
                        TargetX = player.X + player.Width * 0.5;
                        TargetY = player.Y + player.Height * 0.5;
                        world.NotifyDiverTelegraphing();
                    }
                    break;

                case EnemyBehaviorState.Telegraphing:
                    StateTimer -= dt;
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
                        BehaviorState = EnemyBehaviorState.Diving;
                    }
                    break;

                case EnemyBehaviorState.Diving:
                    X += Vx * dt;
                    Y += Vy * dt;
                    RotationAngle = Math.Atan2(-Vx, Vy) * (180.0 / Math.PI);

                    if (player.IsAlive && Intersects(player.X + 6, player.Y + 6, player.Width - 12, player.Height - 12))
                    {
                        world.DamagePlayer(player, BalanceService.Current.Config.Enemies.Diver.RamDamage);
                        IsAlive = false;
                        BehaviorState = EnemyBehaviorState.Defeated;
                        world.AddExplosion(new Explosion(X, Y, Width + 10, Height + 10, 0.35));
                        return;
                    }

                    // Если промахнулся — заходит на новый заход сверху
                    if (Y > GameConfig.VirtualHeight + 45 || X < -50 || X > GameConfig.VirtualWidth + 50)
                    {
                        TargetX = Math.Max(42, Math.Min(GameConfig.VirtualWidth - 74, player.X));
                        X = TargetX;
                        Y = -45;
                        TargetY = 140;
                        StateTimer = 1.6;
                        RotationAngle = 0;
                        BehaviorState = EnemyBehaviorState.Entering;
                    }
                    break;
            }
        }
    }
}
