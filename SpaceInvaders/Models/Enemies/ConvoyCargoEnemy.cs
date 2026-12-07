using System;
using SpaceInvaders.Services;

namespace SpaceInvaders.Models.Enemies
{
    // Бронированный грузовой корабль конвоя: делает до 2 пролётов по верхнему эшелону и при гибели роняет кучу жетонов
    public class ConvoyCargoEnemy : EnemyBase
    {
        public double CruiseVx { get; set; }
        public double BaseY { get; set; }
        public double BobPhase { get; set; }
        public int PassesRemaining { get; set; } = 2;

        public ConvoyCargoEnemy(
            double x,
            double y,
            double cruiseVx,
            int points = 120,
            double maxHp = 110.0)
            : base(EnemyType.ConvoyCargo, x, y, width: 46.0, height: 28.0, points: points, maxHp: maxHp)
        {
            CruiseVx = cruiseVx;
            BaseY = y;
            BehaviorState = EnemyBehaviorState.Patrol;
        }

        public override void Update(BattleWorld world, Player player, double dt)
        {
            if (!IsAlive || dt <= 0) return;

            if (HitFlashTimer > 0) HitFlashTimer = Math.Max(0, HitFlashTimer - dt);
            if (HitKickTimer > 0) HitKickTimer = Math.Max(0, HitKickTimer - dt);

            X += CruiseVx * dt;
            BobPhase += dt * 2.4;
            Y = BaseY + Math.Sin(BobPhase) * 8.0;

            double rightLimit = GameConfig.VirtualWidth - 18.0 - Width;
            double leftLimit = 18.0;

            if (PassesRemaining > 1)
            {
                if (CruiseVx > 0 && X >= rightLimit)
                {
                    X = rightLimit;
                    CruiseVx = -Math.Abs(CruiseVx);
                    PassesRemaining--;
                    BaseY = Math.Min(154.0, BaseY + 18.0);
                }
                else if (CruiseVx < 0 && X <= leftLimit)
                {
                    X = leftLimit;
                    CruiseVx = Math.Abs(CruiseVx);
                    PassesRemaining--;
                    BaseY = Math.Min(154.0, BaseY + 18.0);
                }
                return;
            }

            // Последний проход — если грузовик ушёл за край экрана, он безопасно скрывается без зависания волны
            if ((CruiseVx > 0 && X > GameConfig.VirtualWidth + 20.0) ||
                (CruiseVx < 0 && X < -Width - 20.0))
            {
                IsAlive = false;
                BehaviorState = EnemyBehaviorState.Defeated;
            }
        }
    }
}
