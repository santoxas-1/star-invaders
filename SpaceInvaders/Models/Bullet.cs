namespace SpaceInvaders.Models
{
    // Вид снаряда для визуального стиля и логики попадания
    public enum BulletKind
    {
        PlayerLaser,
        EnemyPlasma,
        BossPlasma,
        BossEmp
    }

    // Снаряд, выпущенный игроком, дроном или боссом
    public class Bullet
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }

        // Скорость по осям: отрицательная Y летит вверх, положительная — вниз
        public double VelocityX { get; set; }
        public double VelocityY { get; set; }
        public double Damage { get; set; }
        public BulletKind Kind { get; set; }
        public bool IsFromPlayer { get; set; }
        public bool IsActive { get; set; }

        public Bullet(double x, double y, double width, double height, double velocityY, bool isFromPlayer, double velocityX = 0, double damage = 1, BulletKind? kind = null)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
            VelocityX = velocityX;
            VelocityY = velocityY;
            IsFromPlayer = isFromPlayer;
            Damage = damage;
            Kind = kind ?? (isFromPlayer ? BulletKind.PlayerLaser : BulletKind.EnemyPlasma);
            IsActive = true;
        }

        // Движение пули с учётом горизонтальной и вертикальной скорости
        public void Update(double dt)
        {
            X += VelocityX * dt;
            Y += VelocityY * dt;
        }

        // Проверка попадания пули в цель
        public bool Intersects(double targetX, double targetY, double targetWidth, double targetHeight)
        {
            if (!IsActive)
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
