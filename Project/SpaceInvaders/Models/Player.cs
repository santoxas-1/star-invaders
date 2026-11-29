namespace SpaceInvaders.Models
{
    // Корабль игрока
    public class Player
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public double Speed { get; set; }
        public bool IsAlive { get; set; }

        public Player(double x, double y, double width, double height, double speed)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
            Speed = speed;
            IsAlive = true;
        }

        // Перемещение по горизонтали с ограничением по границам поля
        public void Move(double direction, double dt, double minX, double maxX)
        {
            X += direction * Speed * dt;
            ClampX(minX, maxX);
        }

        // Установка позиции пальцем или мышью при перетаскивании
        public void SetX(double x, double minX, double maxX)
        {
            X = x;
            ClampX(minX, maxX);
        }

        // Удержание корабля в пределах экрана
        private void ClampX(double minX, double maxX)
        {
            if (X < minX)
            {
                X = minX;
            }
            if (X + Width > maxX)
            {
                X = maxX - Width;
            }
        }

        // Проверка пересечения с прямоугольником (AABB)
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
