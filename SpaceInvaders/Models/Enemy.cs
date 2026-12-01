namespace SpaceInvaders.Models
{
    // Состояние поведения врага в аркадном бою и обучении
    public enum EnemyBehaviorState
    {
        Entering,
        Patrol,
        Telegraphing,
        Diving,
        Overcharging,
        Defeated
    }

    // Вражеский объект на поле (пришелец, астероид, дрон, камикадзе или босс)
    public class Enemy
    {
        public int Row { get; set; }
        public int Column { get; set; }
        public EnemyType Type { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public int Points { get; set; }
        public bool IsAlive { get; set; }

        // Прочность и визуальная отдача при попаданиях
        public double Hp { get; set; }
        public double MaxHp { get; set; }
        public double HitFlashTimer { get; set; }

        // Параметры движения, стрельбы и пикирования
        public EnemyBehaviorState BehaviorState { get; set; }
        public double TargetX { get; set; }
        public double TargetY { get; set; }
        public double Vx { get; set; }
        public double Vy { get; set; }
        public double MoveDir { get; set; }
        public double StateTimer { get; set; }
        public double ShootTimer { get; set; }
        public double RotationAngle { get; set; }
        public double RotationSpeed { get; set; }
        public bool IsInvulnerable { get; set; }

        // Вариации вида астероидов (отражение, оттенок) и номер фазы босса
        public bool FlipX { get; set; }
        public bool FlipY { get; set; }
        public int VisualTintIndex { get; set; }
        public int BossPhase { get; set; } = 1;

        // Номер кадра для двухкадровой походки пришельцев (0 или 1)
        public int AnimationFrame { get; set; }

        public Enemy(int row, int column, EnemyType type, double x, double y, double width, double height, int points, double maxHp = 1)
        {
            Row = row;
            Column = column;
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
            MoveDir = 1.0;
            AnimationFrame = 0;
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
            if (Hp <= 0)
            {
                Hp = 0;
                IsAlive = false;
                BehaviorState = EnemyBehaviorState.Defeated;
                return true;
            }
            return false;
        }

        // Проверка столкновения с другим прямоугольником (AABB)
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
    }
}
