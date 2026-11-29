using System.Collections.Generic;

namespace SpaceInvaders.Models
{
    // Состояние игрового мира и всех сущностей на поле
    public class GameState
    {
        // Конфигурация и режим игры
        public Difficulty Difficulty { get; set; }
        public GameConfig Config { get; set; }
        public GameStatus Status { get; set; }

        // Игровой прогресс
        public int Score { get; set; }
        public int Lives { get; set; }
        public int Wave { get; set; }

        // Объекты на поле
        public Player Player { get; set; }
        public List<Enemy> Enemies { get; set; }
        public List<Bullet> Bullets { get; set; }
        public List<Explosion> Explosions { get; set; }

        // Состояние сетки врагов
        public double EnemyDirection { get; set; }
        public double EnemyCurrentSpeed { get; set; }
        public double EnemyShootTimer { get; set; }
        public double EnemyAnimTimer { get; set; }
        public int CurrentAnimFrame { get; set; }

        // Перезарядка пушки игрока
        public double PlayerCooldownTimer { get; set; }

        // Вспомогательные флаги для удобства UI
        public bool IsPlaying => Status == GameStatus.Playing;
        public bool IsPaused => Status == GameStatus.Paused;
        public bool IsGameOver => Status == GameStatus.GameOver;
        public bool IsVictory => Status == GameStatus.Victory;

        public GameState()
        {
            Difficulty = Difficulty.Normal;
            Config = GameConfig.GetConfig(Difficulty.Normal);
            Status = GameStatus.Menu;
            Enemies = new List<Enemy>();
            Bullets = new List<Bullet>();
            Explosions = new List<Explosion>();
            EnemyDirection = 1.0;
        }
    }
}
