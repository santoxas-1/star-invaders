namespace SpaceInvaders.Models
{
    // Вражеский пришелец в сетке захватчиков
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

        // Номер кадра для двухкадровой походки пришельцев (0 или 1)
        public int AnimationFrame { get; set; }

        public Enemy(int row, int column, EnemyType type, double x, double y, double width, double height, int points)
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
            AnimationFrame = 0;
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
