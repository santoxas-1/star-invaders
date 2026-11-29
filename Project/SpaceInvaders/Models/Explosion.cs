namespace SpaceInvaders.Models
{
    // Вспышка взрыва при гибели пришельца или попадании в игрока
    public class Explosion
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }

        // Время жизни эффекта взрыва в секундах
        public double Duration { get; set; }
        public double Elapsed { get; set; }

        public bool IsFinished => Elapsed >= Duration;

        public Explosion(double x, double y, double width, double height, double duration = 0.25)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
            Duration = duration;
            Elapsed = 0;
        }

        // Обновление таймера анимации взрыва
        public void Update(double dt)
        {
            Elapsed += dt;
        }
    }
}
