namespace SpaceInvaders.Models
{
    // Снаряд, выпущенный игроком или пришельцем
    public class Bullet
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }

        // Скорость по вертикали: отрицательная летит вверх, положительная — вниз
        public double VelocityY { get; set; }
        public bool IsFromPlayer { get; set; }
        public bool IsActive { get; set; }

        public Bullet(double x, double y, double width, double height, double velocityY, bool isFromPlayer)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
            VelocityY = velocityY;
            IsFromPlayer = isFromPlayer;
            IsActive = true;
        }

        // Движение пули по вертикали
        public void Update(double dt)
        {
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
