using System;
using System.Collections.Generic;
using SpaceInvaders.Models;

namespace SpaceInvaders.Services
{
    // Главный игровой движок: физика, логика врагов, столкновения и прогресс
    public class GameEngine
    {
        private readonly Random _random = new Random();

        // Текущее состояние игры
        public GameState State { get; private set; }

        // События для озвучки и визуальных эффектов
        public event Action OnPlayerShoot;
        public event Action OnEnemyShoot;
        public event Action<Enemy> OnEnemyHit;
        public event Action OnPlayerHit;
        public event Action OnGameOver;
        public event Action OnWaveCompleted;

        public GameEngine()
        {
            State = new GameState();
        }

        // Запуск новой игры с выбранным уровнем сложности
        public void StartGame(Difficulty difficulty)
        {
            var config = GameConfig.GetConfig(difficulty);

            State = new GameState
            {
                Difficulty = difficulty,
                Config = config,
                Lives = config.StartingLives,
                Score = 0,
                Wave = 1,
                Status = GameStatus.Playing
            };

            // Создание корабля игрока по центру нижней части поля
            double startX = (GameConfig.VirtualWidth - GameConfig.PlayerWidth) / 2;
            double startY = GameConfig.VirtualHeight - GameConfig.PlayerHeight - 60;
            State.Player = new Player(startX, startY, GameConfig.PlayerWidth, GameConfig.PlayerHeight, config.PlayerSpeed);

            // Враги отключены: режим свободного полета по требованию пользователя
            // SpawnWave(1);
        }

        // Перезапуск игры с сохранением текущей сложности
        public void Restart()
        {
            StartGame(State.Difficulty);
        }

        // Постановка на паузу
        public void Pause()
        {
            if (State.Status == GameStatus.Playing)
            {
                State.Status = GameStatus.Paused;
            }
        }

        // Снятие с паузы
        public void Resume()
        {
            if (State.Status == GameStatus.Paused)
            {
                State.Status = GameStatus.Playing;
            }
        }

        // Переключение режима паузы
        public void TogglePause()
        {
            if (State.Status == GameStatus.Playing)
            {
                Pause();
            }
            else if (State.Status == GameStatus.Paused)
            {
                Resume();
            }
        }

        // Перемещение корабля игрока (-1 влево, +1 вправо)
        public void MovePlayer(double direction, double dt)
        {
            if (State.Status != GameStatus.Playing || State.Player == null)
            {
                return;
            }

            State.Player.Move(direction, dt, 0, GameConfig.VirtualWidth);
        }

        // Установка позиции игрока при перетаскивании пальцем
        public void SetPlayerPosition(double x)
        {
            if (State.Status != GameStatus.Playing || State.Player == null)
            {
                return;
            }

            State.Player.SetX(x, 0, GameConfig.VirtualWidth);
        }

        // Установка 2D позиции корабля игрока (влево, вправо, вверх, вниз)
        public void SetPlayerPosition(double x, double y)
        {
            if (State.Status != GameStatus.Playing || State.Player == null)
            {
                return;
            }

            State.Player.SetPosition(x, y, 0, GameConfig.VirtualWidth, 0, GameConfig.VirtualHeight);
        }

        // Относительное смещение корабля пальцем в любом направлении
        public void MovePlayerDelta(double dx, double dy)
        {
            if (State.Status != GameStatus.Playing || State.Player == null)
            {
                return;
            }

            State.Player.MoveDelta(dx, dy, 0, GameConfig.VirtualWidth, 0, GameConfig.VirtualHeight);
        }

        // Выстрел игрока
        public bool PlayerShoot()
        {
            if (State.Status != GameStatus.Playing || State.Player == null || !State.Player.IsAlive)
            {
                return false;
            }

            // Проверка задержки между выстрелами
            if (State.PlayerCooldownTimer > 0)
            {
                return false;
            }

            // Ограничение числа активных снарядов игрока на экране (максимум 2)
            int activePlayerBullets = 0;
            for (int i = 0; i < State.Bullets.Count; i++)
            {
                if (State.Bullets[i].IsActive && State.Bullets[i].IsFromPlayer)
                {
                    activePlayerBullets++;
                }
            }

            if (activePlayerBullets >= 2)
            {
                return false;
            }

            // Выпуск снаряда из носовой части корабля
            double bulletX = State.Player.X + State.Player.Width / 2 - GameConfig.PlayerBulletWidth / 2;
            double bulletY = State.Player.Y - GameConfig.PlayerBulletHeight;
            var bullet = new Bullet(bulletX, bulletY, GameConfig.PlayerBulletWidth, GameConfig.PlayerBulletHeight, State.Config.PlayerBulletSpeed, true);

            State.Bullets.Add(bullet);
            State.PlayerCooldownTimer = State.Config.PlayerShootCooldown;

            OnPlayerShoot?.Invoke();
            return true;
        }

        // Главный шаг обновления игрового мира
        public void Update(double dt)
        {
            if (State.Status != GameStatus.Playing)
            {
                return;
            }

            // Ограничение дельты времени для защиты от лагов при сворачивании
            if (dt > 0.1)
            {
                dt = 0.1;
            }
            if (dt <= 0)
            {
                return;
            }

            // Обновление таймера перезарядки игрока
            if (State.PlayerCooldownTimer > 0)
            {
                State.PlayerCooldownTimer -= dt;
            }

            // Обновление анимаций взрывов
            UpdateExplosions(dt);

            // Движение пуль
            UpdateBullets(dt);

            // Режим свободного полёта: корабль всегда активен, враги и волны отключены
            if (State.Player != null)
            {
                State.Player.IsAlive = true;
            }
        }

        // Формирование новой волны пришельцев
        private void SpawnWave(int wave)
        {
            State.Bullets.Clear();
            State.Explosions.Clear();
            State.Enemies.Clear();

            // Сброс позиции игрока
            if (State.Player != null)
            {
                State.Player.X = (GameConfig.VirtualWidth - GameConfig.PlayerWidth) / 2;
                State.Player.IsAlive = true;
            }

            State.EnemyDirection = 1.0;
            State.PlayerCooldownTimer = 0;

            // С каждым уровнем базовой скорости добавляется по 10%
            double waveMultiplier = 1.0 + (wave - 1) * 0.10;
            State.EnemyCurrentSpeed = State.Config.EnemyBaseSpeed * waveMultiplier;
            State.EnemyShootTimer = State.Config.EnemyShootInterval;
            State.EnemyAnimTimer = 0;
            State.CurrentAnimFrame = 0;

            // Заполнение сетки: 4 ряда по 6 пришельцев
            for (int row = 0; row < GameConfig.EnemyRows; row++)
            {
                EnemyType type;
                int points;

                if (row == 0)
                {
                    type = EnemyType.Squid;
                    points = 30;
                }
                else if (row == 1 || row == 2)
                {
                    type = EnemyType.Crab;
                    points = 20;
                }
                else
                {
                    type = EnemyType.Octopus;
                    points = 10;
                }

                for (int col = 0; col < GameConfig.EnemyCols; col++)
                {
                    double x = GameConfig.EnemyStartX + col * (GameConfig.EnemyWidth + GameConfig.EnemySpacingX);
                    double y = GameConfig.EnemyStartY + row * (GameConfig.EnemyHeight + GameConfig.EnemySpacingY);

                    var enemy = new Enemy(row, col, type, x, y, GameConfig.EnemyWidth, GameConfig.EnemyHeight, points);
                    State.Enemies.Add(enemy);
                }
            }
        }

        // Подсчёт количества оставшихся живых врагов
        private int CountAliveEnemies()
        {
            int count = 0;
            for (int i = 0; i < State.Enemies.Count; i++)
            {
                if (State.Enemies[i].IsAlive)
                {
                    count++;
                }
            }
            return count;
        }

        // Движение всей сетки пришельцев с отскоком от краёв экрана
        private void UpdateEnemyMarch(double dt, int aliveCount)
        {
            // При уменьшении числа врагов скорость сетки возрастает (эффект классических захватчиков)
            int totalEnemies = GameConfig.EnemyRows * GameConfig.EnemyCols;
            double killRatio = (double)(totalEnemies - aliveCount) / totalEnemies;
            double dynamicSpeed = State.EnemyCurrentSpeed * (1.0 + killRatio * 1.4);

            // Переключение кадра анимации походки
            State.EnemyAnimTimer += dt;
            double animInterval = 0.45 - killRatio * 0.30;
            if (State.EnemyAnimTimer >= animInterval)
            {
                State.EnemyAnimTimer = 0;
                State.CurrentAnimFrame = State.CurrentAnimFrame == 0 ? 1 : 0;
                for (int i = 0; i < State.Enemies.Count; i++)
                {
                    if (State.Enemies[i].IsAlive)
                    {
                        State.Enemies[i].AnimationFrame = State.CurrentAnimFrame;
                    }
                }
            }

            double dx = State.EnemyDirection * dynamicSpeed * dt;
            bool hitEdge = false;

            // Проверка достижения боковых границ экрана
            for (int i = 0; i < State.Enemies.Count; i++)
            {
                var enemy = State.Enemies[i];
                if (!enemy.IsAlive)
                {
                    continue;
                }

                double nextX = enemy.X + dx;
                if (nextX <= 10 && State.EnemyDirection < 0)
                {
                    hitEdge = true;
                    break;
                }
                if (nextX + enemy.Width >= GameConfig.VirtualWidth - 10 && State.EnemyDirection > 0)
                {
                    hitEdge = true;
                    break;
                }
            }

            if (hitEdge)
            {
                // Разворот движения и шаг сетки вниз
                State.EnemyDirection = -State.EnemyDirection;

                for (int i = 0; i < State.Enemies.Count; i++)
                {
                    var enemy = State.Enemies[i];
                    if (enemy.IsAlive)
                    {
                        enemy.Y += GameConfig.EnemyDropStep;

                        // Если пришельцы дошли до корабля игрока — поражение
                        if (enemy.Y + enemy.Height >= State.Player.Y)
                        {
                            TriggerGameOver();
                            return;
                        }
                    }
                }
            }
            else
            {
                // Обычное поступательное движение по горизонтали
                for (int i = 0; i < State.Enemies.Count; i++)
                {
                    var enemy = State.Enemies[i];
                    if (enemy.IsAlive)
                    {
                        enemy.X += dx;
                    }
                }
            }
        }

        // Стрельба врагов из нижних рядов
        private void UpdateEnemyShooting(double dt)
        {
            State.EnemyShootTimer -= dt;
            if (State.EnemyShootTimer > 0)
            {
                return;
            }

            // Находим самого нижнего живого врага в каждом столбце
            var bottomShooters = GetBottomAliveEnemies();
            if (bottomShooters.Count > 0)
            {
                int index = _random.Next(bottomShooters.Count);
                var shooter = bottomShooters[index];

                double bulletX = shooter.X + shooter.Width / 2 - GameConfig.EnemyBulletWidth / 2;
                double bulletY = shooter.Y + shooter.Height;
                var bullet = new Bullet(bulletX, bulletY, GameConfig.EnemyBulletWidth, GameConfig.EnemyBulletHeight, State.Config.EnemyBulletSpeed, false);

                State.Bullets.Add(bullet);
                OnEnemyShoot?.Invoke();
            }

            // Случайный разброс времени до следующего выстрела (±25%)
            double jitter = (_random.NextDouble() * 0.5) - 0.25;
            State.EnemyShootTimer = State.Config.EnemyShootInterval * (1.0 + jitter);
        }

        // Поиск нижних пришельцев в колонках (только они могут стрелять)
        private List<Enemy> GetBottomAliveEnemies()
        {
            var result = new List<Enemy>();

            for (int col = 0; col < GameConfig.EnemyCols; col++)
            {
                Enemy bottomEnemy = null;
                for (int row = GameConfig.EnemyRows - 1; row >= 0; row--)
                {
                    for (int i = 0; i < State.Enemies.Count; i++)
                    {
                        var e = State.Enemies[i];
                        if (e.Column == col && e.Row == row && e.IsAlive)
                        {
                            bottomEnemy = e;
                            break;
                        }
                    }
                    if (bottomEnemy != null)
                    {
                        break;
                    }
                }

                if (bottomEnemy != null)
                {
                    result.Add(bottomEnemy);
                }
            }

            return result;
        }

        // Движение всех пуль и деактивация вылетевших за границы экрана
        private void UpdateBullets(double dt)
        {
            for (int i = 0; i < State.Bullets.Count; i++)
            {
                var bullet = State.Bullets[i];
                if (!bullet.IsActive)
                {
                    continue;
                }

                bullet.Update(dt);

                if (bullet.IsFromPlayer && bullet.Y + bullet.Height < 0)
                {
                    bullet.IsActive = false;
                }
                else if (!bullet.IsFromPlayer && bullet.Y > GameConfig.VirtualHeight)
                {
                    bullet.IsActive = false;
                }
            }
        }

        // Проверка всех столкновений на поле
        private void CheckCollisions()
        {
            // 1. Пули игрока против пришельцев
            for (int i = 0; i < State.Bullets.Count; i++)
            {
                var bullet = State.Bullets[i];
                if (!bullet.IsActive || !bullet.IsFromPlayer)
                {
                    continue;
                }

                for (int j = 0; j < State.Enemies.Count; j++)
                {
                    var enemy = State.Enemies[j];
                    if (!enemy.IsAlive)
                    {
                        continue;
                    }

                    if (bullet.Intersects(enemy.X, enemy.Y, enemy.Width, enemy.Height))
                    {
                        bullet.IsActive = false;
                        enemy.IsAlive = false;
                        State.Score += enemy.Points;

                        // Вспышка на месте сбитого врага
                        State.Explosions.Add(new Explosion(enemy.X, enemy.Y, enemy.Width, enemy.Height));
                        OnEnemyHit?.Invoke(enemy);
                        break;
                    }
                }
            }

            // 2. Вражеские пули против корабля игрока
            if (State.Player != null && State.Player.IsAlive)
            {
                for (int i = 0; i < State.Bullets.Count; i++)
                {
                    var bullet = State.Bullets[i];
                    if (!bullet.IsActive || bullet.IsFromPlayer)
                    {
                        continue;
                    }

                    if (State.Player.Intersects(bullet.X, bullet.Y, bullet.Width, bullet.Height))
                    {
                        bullet.IsActive = false;
                        State.Lives--;

                        // Эффект взрыва на корабле игрока
                        State.Explosions.Add(new Explosion(State.Player.X, State.Player.Y, State.Player.Width, State.Player.Height, 0.4));
                        OnPlayerHit?.Invoke();

                        if (State.Lives <= 0)
                        {
                            State.Player.IsAlive = false;
                            TriggerGameOver();
                            return;
                        }
                    }
                }

                // 3. Столкновение корпусов пришельцев с игроком
                for (int i = 0; i < State.Enemies.Count; i++)
                {
                    var enemy = State.Enemies[i];
                    if (enemy.IsAlive && enemy.Intersects(State.Player.X, State.Player.Y, State.Player.Width, State.Player.Height))
                    {
                        State.Lives = 0;
                        State.Player.IsAlive = false;
                        State.Explosions.Add(new Explosion(State.Player.X, State.Player.Y, State.Player.Width, State.Player.Height, 0.5));
                        TriggerGameOver();
                        return;
                    }
                }
            }
        }

        // Обновление таймеров взрывов
        private void UpdateExplosions(double dt)
        {
            for (int i = State.Explosions.Count - 1; i >= 0; i--)
            {
                State.Explosions[i].Update(dt);
                if (State.Explosions[i].IsFinished)
                {
                    State.Explosions.RemoveAt(i);
                }
            }
        }

        // Удаление неактивных пуль
        private void CleanupBullets()
        {
            for (int i = State.Bullets.Count - 1; i >= 0; i--)
            {
                if (!State.Bullets[i].IsActive)
                {
                    State.Bullets.RemoveAt(i);
                }
            }
        }

        // Окончание игры поражением
        private void TriggerGameOver()
        {
            State.Status = GameStatus.GameOver;
            OnGameOver?.Invoke();
        }

        // Экспорт текущего состояния партии в черновик для SQLite
        public GameDraft CreateDraft()
        {
            var draft = new GameDraft
            {
                Id = 1,
                Difficulty = (int)State.Difficulty,
                Score = State.Score,
                Lives = State.Lives,
                Wave = State.Wave,
                PlayerX = State.Player != null ? State.Player.X : 0,
                SavedAtUtc = DateTime.UtcNow.ToString("o")
            };

            // Сериализация позиций и состояния живых врагов в компактную строку
            var enemyTokens = new List<string>();
            for (int i = 0; i < State.Enemies.Count; i++)
            {
                var e = State.Enemies[i];
                if (e.IsAlive)
                {
                    enemyTokens.Add($"{e.Row},{e.Column},{(int)e.Type},{e.X:F1},{e.Y:F1},{e.Points}");
                }
            }
            draft.EnemiesJson = string.Join(";", enemyTokens);

            return draft;
        }

        // Восстановление состояния партии из черновика
        public bool RestoreFromDraft(GameDraft draft)
        {
            if (draft == null)
            {
                return false;
            }

            var diff = (Difficulty)draft.Difficulty;
            var config = GameConfig.GetConfig(diff);

            State = new GameState
            {
                Difficulty = diff,
                Config = config,
                Score = draft.Score,
                Lives = draft.Lives,
                Wave = draft.Wave,
                Status = GameStatus.Paused
            };

            State.Player = new Player(draft.PlayerX, GameConfig.PlayerStartY, GameConfig.PlayerWidth, GameConfig.PlayerHeight, config.PlayerSpeed);
            State.Enemies.Clear();
            State.Bullets.Clear();
            State.Explosions.Clear();

            // Восстановление списка врагов
            if (!string.IsNullOrEmpty(draft.EnemiesJson))
            {
                string[] entries = draft.EnemiesJson.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < entries.Length; i++)
                {
                    string[] parts = entries[i].Split(',');
                    if (parts.Length >= 6 &&
                        int.TryParse(parts[0], out int row) &&
                        int.TryParse(parts[1], out int col) &&
                        int.TryParse(parts[2], out int typeVal) &&
                        double.TryParse(parts[3], System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double x) &&
                        double.TryParse(parts[4], System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double y) &&
                        int.TryParse(parts[5], out int pts))
                    {
                        var enemy = new Enemy(row, col, (EnemyType)typeVal, x, y, GameConfig.EnemyWidth, GameConfig.EnemyHeight, pts);
                        State.Enemies.Add(enemy);
                    }
                }
            }

            return true;
        }
    }
}
