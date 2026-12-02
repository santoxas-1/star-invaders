namespace SpaceInvaders.Models
{
    // Частица искры при попадании или уничтожении врага (без аллокаций в пуле)
    public struct HitSpark
    {
        public float X;
        public float Y;
        public float Vx;
        public float Vy;
        public float Life;
        public float MaxLife;
        public float Size;
        public byte R;
        public byte G;
        public byte B;
    }

    // Всплывающее число очков за уничтоженного врага
    public struct FloatingScorePopup
    {
        public float X;
        public float Y;
        public float Vy;
        public float Life;
        public float MaxLife;
        public int Points;
    }
}
