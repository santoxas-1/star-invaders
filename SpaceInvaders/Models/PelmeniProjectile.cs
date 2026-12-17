using System;

namespace SpaceInvaders.Models
{
    // Пельмень-снаряд: крупный можно сбить, и тогда он не делится; маленькие — осколки веера
    public enum PelmeniProjectileKind
    {
        Big = 0,
        Small = 1
    }

    public sealed class PelmeniProjectile
    {
        public PelmeniProjectileKind Kind { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public double VelocityX { get; set; }
        public double VelocityY { get; set; }
        public double Gravity { get; set; }
        public double Damage { get; set; }
        public double Hp { get; set; }
        public double MaxHp { get; set; }
        public double Age { get; set; }
        public double FlightSeconds { get; set; }
        public double LifetimeSeconds { get; set; }
        public int SplitCount { get; set; }
        public bool IsActive { get; set; } = true;

        public bool IsShootable => Kind == PelmeniProjectileKind.Big && Hp > 0;

        public static PelmeniProjectile CreateLob(
            PelmeniProjectileKind kind,
            double startX,
            double startY,
            double targetX,
            double targetY,
            double width,
            double height,
            double damage,
            double flightSeconds,
            double gravity,
            double hp,
            int splitCount)
        {
            double flight = Math.Max(0.05, flightSeconds);
            double g = Math.Max(0.0, gravity);
            double vx = (targetX - startX) / flight;
            double vy = (targetY - startY - 0.5 * g * flight * flight) / flight;

            return new PelmeniProjectile
            {
                Kind = kind,
                X = startX,
                Y = startY,
                Width = width,
                Height = height,
                VelocityX = vx,
                VelocityY = vy,
                Gravity = g,
                Damage = damage,
                Hp = hp,
                MaxHp = hp,
                FlightSeconds = flightSeconds,
                SplitCount = splitCount
            };
        }

        public void Advance(double dt)
        {
            Age += dt;
            X += VelocityX * dt;
            Y += VelocityY * dt + 0.5 * Gravity * dt * dt;
            VelocityY += Gravity * dt;
        }

        public bool Intersects(double targetX, double targetY, double targetWidth, double targetHeight)
        {
            if (!IsActive)
            {
                return false;
            }

            double halfW = Width * 0.5;
            double halfH = Height * 0.5;
            return X - halfW < targetX + targetWidth &&
                   X + halfW > targetX &&
                   Y - halfH < targetY + targetHeight &&
                   Y + halfH > targetY;
        }
    }
}
