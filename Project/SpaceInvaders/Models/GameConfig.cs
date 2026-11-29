namespace SpaceInvaders.Models
{
    // Параметры игрового баланса и константы виртуального поля
    public class GameConfig
    {
        // Размеры виртуального экрана (фиксированные 360x640)
        public const double VirtualWidth = 360;
        public const double VirtualHeight = 640;

        // Размеры корабля игрока
        public const double PlayerWidth = 32;
        public const double PlayerHeight = 20;
        public const double PlayerStartY = 580;

        // Размеры снарядов
        public const double PlayerBulletWidth = 4;
        public const double PlayerBulletHeight = 10;
        public const double EnemyBulletWidth = 4;
        public const double EnemyBulletHeight = 8;

        // Размеры пришельцев и параметры сетки
        public const double EnemyWidth = 24;
        public const double EnemyHeight = 18;
        public const int EnemyRows = 4;
        public const int EnemyCols = 6;
        public const double EnemySpacingX = 16;
        public const double EnemySpacingY = 14;
        public const double EnemyStartX = 60;
        public const double EnemyStartY = 70;
        public const double EnemyDropStep = 18;

        // Параметры текущей сложности
        public Difficulty Difficulty { get; set; }
        public int StartingLives { get; set; }
        public double PlayerSpeed { get; set; }
        public double PlayerBulletSpeed { get; set; }
        public double PlayerShootCooldown { get; set; }

        public double EnemyBaseSpeed { get; set; }
        public double EnemyBulletSpeed { get; set; }
        public double EnemyShootInterval { get; set; }

        // Создание конфигурации под выбранный уровень сложности
        public static GameConfig GetConfig(Difficulty difficulty)
        {
            var config = new GameConfig
            {
                Difficulty = difficulty,
                PlayerBulletSpeed = -380
            };

            switch (difficulty)
            {
                case Difficulty.Easy:
                    config.StartingLives = 5;
                    config.PlayerSpeed = 220;
                    config.PlayerShootCooldown = 0.28;
                    config.EnemyBaseSpeed = 32;
                    config.EnemyBulletSpeed = 160;
                    config.EnemyShootInterval = 2.0;
                    break;

                case Difficulty.Hard:
                    config.StartingLives = 2;
                    config.PlayerSpeed = 240;
                    config.PlayerShootCooldown = 0.42;
                    config.EnemyBaseSpeed = 60;
                    config.EnemyBulletSpeed = 250;
                    config.EnemyShootInterval = 0.8;
                    break;

                case Difficulty.Normal:
                default:
                    config.StartingLives = 3;
                    config.PlayerSpeed = 220;
                    config.PlayerShootCooldown = 0.35;
                    config.EnemyBaseSpeed = 45;
                    config.EnemyBulletSpeed = 200;
                    config.EnemyShootInterval = 1.3;
                    break;
            }

            return config;
        }
    }
}
