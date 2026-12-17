using SpaceInvaders.Services;

namespace SpaceInvaders.Models.Enemies
{
    // Состояние поведения врага в аркадном бою и обучении
    public enum EnemyBehaviorState
    {
        Entering,
        Patrol,
        Telegraphing,
        Diving,
        Overcharging,
        Fleeing,
        Defeated
    }

    // Базовый класс любого вражеского объекта на поле (общие координаты, прочность и AABB)
    public abstract class EnemyBase
    {
        public EnemyType Type { get; }
        public double X { get; set; }
        public double Y { get; set; }
        public double Width { get; }
        public double Height { get; }
        public int Points { get; }
        public bool IsAlive { get; set; }

        public double Hp { get; set; }
        public double MaxHp { get; }
        public double HitFlashTimer { get; set; }
        public double HitKickTimer { get; set; }

        public EnemyBehaviorState BehaviorState { get; set; }
        public double TargetX { get; set; }
        public double TargetY { get; set; }
        public bool IsInvulnerable { get; set; }

        protected EnemyBase(
            EnemyType type,
            double x,
            double y,
            double width,
            double height,
            int points,
            double maxHp = 1)
        {
            Type = type;
            X = x;
            Y = y;
            Width = width;
            Height = height;
            Points = points;
            IsAlive = true;
            MaxHp = maxHp > 0 ? maxHp : 1;
            Hp = MaxHp;
            BehaviorState = EnemyBehaviorState.Patrol;
        }

        // Нанесение урона с учётом неуязвимости и вспышки попадания
        public bool ApplyDamage(double amount)
        {
            if (!IsAlive || IsInvulnerable)
            {
                return false;
            }

            Hp -= amount;
            HitFlashTimer = 0.08;
            HitKickTimer = 0.11;
            if (Hp <= 0)
            {
                Hp = 0;
                IsAlive = false;
                BehaviorState = EnemyBehaviorState.Defeated;
                return true;
            }

            return false;
        }

        // Проверка столкновения с прямоугольником (AABB)
        public bool Intersects(double targetX, double targetY, double targetWidth, double targetHeight)
        {
            if (!IsAlive)
            {
                return false;
            }

            return X < targetX + targetWidth &&
                   X + Width > targetX &&
                   Y < targetY + targetHeight &&
                   Y + Height > targetY;
        }

        // Обновление поведения конкретного врага за кадр
        public abstract void Update(BattleWorld world, Player player, double dt);

        // Реакция на уничтожение (например, раскол крупного астероида на осколки)
        public virtual void OnKilled(BattleWorld world)
        {
        }
    }
}
