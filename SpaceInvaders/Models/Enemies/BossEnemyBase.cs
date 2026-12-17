namespace SpaceInvaders.Models.Enemies
{
    // Общее состояние больших боссов: фаза, зарядка и ключ локализованного имени
    public abstract class BossEnemyBase : EnemyBase
    {
        public int Phase { get; set; } = 1;
        public double ChargeProgress { get; set; }
        public abstract string DisplayNameKey { get; }

        protected BossEnemyBase(
            EnemyType type,
            double x,
            double y,
            double width,
            double height,
            int points,
            double maxHp = 1)
            : base(type, x, y, width, height, points, maxHp)
        {
        }
    }
}
