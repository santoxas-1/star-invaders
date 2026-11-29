using System;
using System.Collections.Generic;
using SkiaSharp;
using SpaceInvaders.Models;

namespace SpaceInvaders.Rendering
{
    // Отрисовщик игрового мира на холсте SkiaSharp
    public class GameRenderer
    {
        // Кэш загруженных растровых изображений
        private readonly Dictionary<string, SKBitmap> _bitmapCache = new Dictionary<string, SKBitmap>();

        // Звёздное поле для анимированного фона
        private readonly List<Star> _stars = new List<Star>();
        private readonly Random _random = new Random(42);

        // Кисти для рисования графических примитивов
        private readonly SKPaint _bgPaint = new SKPaint { Color = new SKColor(3, 7, 18), Style = SKPaintStyle.Fill };
        private readonly SKPaint _fieldBorderPaint = new SKPaint { Color = new SKColor(48, 54, 61), Style = SKPaintStyle.Stroke, StrokeWidth = 1 };
        private readonly SKPaint _starPaint = new SKPaint { Color = SKColors.White, Style = SKPaintStyle.Fill, IsAntialias = true };
        private readonly SKPaint _playerLaserPaint = new SKPaint { Color = new SKColor(56, 189, 248), Style = SKPaintStyle.Fill, IsAntialias = true };
        private readonly SKPaint _enemyLaserPaint = new SKPaint { Color = new SKColor(248, 113, 113), Style = SKPaintStyle.Fill, IsAntialias = true };
        private readonly SKPaint _playerFallbackPaint = new SKPaint { Color = new SKColor(34, 197, 94), Style = SKPaintStyle.Fill };
        private readonly SKPaint _enemyFallbackPaint = new SKPaint { Color = new SKColor(234, 179, 8), Style = SKPaintStyle.Fill };
        private readonly SKPaint _overlayPaint = new SKPaint { Color = new SKColor(0, 0, 0, 180), Style = SKPaintStyle.Fill };
        private readonly SKPaint _textTitlePaint = new SKPaint
        {
            Color = new SKColor(255, 215, 0),
            TextSize = 24,
            IsAntialias = true,
            TextAlign = SKTextAlign.Center,
            FakeBoldText = true
        };
        private readonly SKPaint _textSubtitlePaint = new SKPaint
        {
            Color = new SKColor(201, 209, 217),
            TextSize = 14,
            IsAntialias = true,
            TextAlign = SKTextAlign.Center
        };

        public GameRenderer()
        {
            // Генерация звёздного фона
            InitStars();
        }

        // Инициализация звёздного неба (60 звёзд разного размера и яркости)
        private void InitStars()
        {
            _stars.Clear();
            for (int i = 0; i < 60; i++)
            {
                _stars.Add(new Star
                {
                    X = (float)(_random.NextDouble() * GameConfig.VirtualWidth),
                    Y = (float)(_random.NextDouble() * GameConfig.VirtualHeight),
                    Radius = (float)(_random.NextDouble() * 1.5 + 0.5),
                    Speed = (float)(_random.NextDouble() * 20 + 10),
                    Alpha = (byte)_random.Next(100, 255)
                });
            }
        }

        // Обновление позиций звёзд (анимация полёта в космосе)
        public void UpdateStars(double dt)
        {
            for (int i = 0; i < _stars.Count; i++)
            {
                var s = _stars[i];
                s.Y += (float)(s.Speed * dt);
                if (s.Y > GameConfig.VirtualHeight)
                {
                    s.Y = 0;
                    s.X = (float)(_random.NextDouble() * GameConfig.VirtualWidth);
                }
            }
        }

        // Главный метод отрисовки игрового поля
        public void Draw(SKCanvas canvas, int width, int height, GameState state)
        {
            if (canvas == null || state == null || width <= 0 || height <= 0)
            {
                return;
            }

            // Очистка экрана фоновым тёмно-космическим цветом
            canvas.Clear(new SKColor(11, 14, 20));

            // Расчёт масштаба и центрирования виртуального поля (360x640)
            float scale = Math.Min((float)width / (float)GameConfig.VirtualWidth, (float)height / (float)GameConfig.VirtualHeight);
            float offsetX = (width - (float)GameConfig.VirtualWidth * scale) / 2f;
            float offsetY = (height - (float)GameConfig.VirtualHeight * scale) / 2f;

            canvas.Save();
            canvas.Translate(offsetX, offsetY);
            canvas.Scale(scale, scale);

            // Ограничение области рисования виртуальным полем
            var fieldRect = new SKRect(0, 0, (float)GameConfig.VirtualWidth, (float)GameConfig.VirtualHeight);
            canvas.ClipRect(fieldRect);

            // 1. Отрисовка фона игрового поля
            canvas.DrawRect(fieldRect, _bgPaint);

            // 2. Отрисовка звёздного неба
            DrawStars(canvas);

            // 3. Отрисовка пришельцев
            DrawEnemies(canvas, state.Enemies);

            // 4. Отрисовка корабля игрока
            if (state.Player != null && state.Player.IsAlive)
            {
                DrawPlayer(canvas, state.Player);
            }

            // 5. Отрисовка снарядов (лазеров)
            DrawBullets(canvas, state.Bullets);

            // 6. Отрисовка взрывов
            DrawExplosions(canvas, state.Explosions);

            // 7. Рамка виртуального поля
            canvas.DrawRect(fieldRect, _fieldBorderPaint);

            // 8. Отрисовка оверлея паузы или завершения игры
            DrawStatusOverlay(canvas, state);

            canvas.Restore();
        }

        // Отрисовка звёзд
        private void DrawStars(SKCanvas canvas)
        {
            for (int i = 0; i < _stars.Count; i++)
            {
                var s = _stars[i];
                _starPaint.Color = new SKColor(255, 255, 255, s.Alpha);
                canvas.DrawCircle(s.X, s.Y, s.Radius, _starPaint);
            }
        }

        // Отрисовка корабля игрока
        private void DrawPlayer(SKCanvas canvas, Player player)
        {
            var bmp = GetBitmap("player.png");
            var destRect = new SKRect((float)player.X, (float)player.Y, (float)(player.X + player.Width), (float)(player.Y + player.Height));

            if (bmp != null)
            {
                canvas.DrawBitmap(bmp, destRect);
            }
            else
            {
                // Запасной вариант: полигон корабля в неоново-зелёных тонах
                using (var path = new SKPath())
                {
                    path.MoveTo((float)(player.X + player.Width / 2), (float)player.Y);
                    path.LineTo((float)(player.X + player.Width), (float)(player.Y + player.Height));
                    path.LineTo((float)(player.X + player.Width * 0.75), (float)(player.Y + player.Height * 0.8));
                    path.LineTo((float)(player.X + player.Width * 0.25), (float)(player.Y + player.Height * 0.8));
                    path.LineTo((float)player.X, (float)(player.Y + player.Height));
                    path.Close();
                    canvas.DrawPath(path, _playerFallbackPaint);
                }
            }
        }

        // Отрисовка пришельцев с анимацией кадров походки
        private void DrawEnemies(SKCanvas canvas, List<Enemy> enemies)
        {
            if (enemies == null) return;

            for (int i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[i];
                if (!enemy.IsAlive) continue;

                var destRect = new SKRect((float)enemy.X, (float)enemy.Y, (float)(enemy.X + enemy.Width), (float)(enemy.Y + enemy.Height));
                int frame = (enemy.AnimationFrame % 2) + 1; // 1 или 2

                string spriteName;
                switch (enemy.Type)
                {
                    case EnemyType.Squid:
                        spriteName = $"enemy_squid_{frame}.png";
                        break;
                    case EnemyType.Crab:
                        spriteName = $"enemy_crab_{frame}.png";
                        break;
                    case EnemyType.Octopus:
                    default:
                        spriteName = $"enemy_octopus_{frame}.png";
                        break;
                }

                var bmp = GetBitmap(spriteName);
                if (bmp != null)
                {
                    canvas.DrawBitmap(bmp, destRect);
                }
                else
                {
                    // Запасной вариант на случай отсутствия спрайта
                    canvas.DrawRoundRect(destRect, 3, 3, _enemyFallbackPaint);
                }
            }
        }

        // Отрисовка пуль (снарядов игрока и пришельцев)
        private void DrawBullets(SKCanvas canvas, List<Bullet> bullets)
        {
            if (bullets == null) return;

            for (int i = 0; i < bullets.Count; i++)
            {
                var bullet = bullets[i];
                if (!bullet.IsActive) continue;

                var destRect = new SKRect((float)bullet.X, (float)bullet.Y, (float)(bullet.X + bullet.Width), (float)(bullet.Y + bullet.Height));

                if (bullet.IsFromPlayer)
                {
                    var bmp = GetBitmap("bullet_player.png");
                    if (bmp != null)
                    {
                        canvas.DrawBitmap(bmp, destRect);
                    }
                    else
                    {
                        canvas.DrawRoundRect(destRect, 1, 1, _playerLaserPaint);
                    }
                }
                else
                {
                    var bmp = GetBitmap("bullet_enemy.png");
                    if (bmp != null)
                    {
                        canvas.DrawBitmap(bmp, destRect);
                    }
                    else
                    {
                        canvas.DrawRoundRect(destRect, 1, 1, _enemyLaserPaint);
                    }
                }
            }
        }

        // Отрисовка взрывов
        private void DrawExplosions(SKCanvas canvas, List<Explosion> explosions)
        {
            if (explosions == null) return;

            for (int i = 0; i < explosions.Count; i++)
            {
                var exp = explosions[i];
                if (exp.IsFinished) continue;

                var destRect = new SKRect((float)exp.X, (float)exp.Y, (float)(exp.X + exp.Width), (float)(exp.Y + exp.Height));
                int frame = (exp.Elapsed < exp.Duration / 2) ? 1 : 2;

                var bmp = GetBitmap($"explosion_{frame}.png") ?? GetBitmap("explosion.png");
                if (bmp != null)
                {
                    canvas.DrawBitmap(bmp, destRect);
                }
                else
                {
                    // Вспышка взрыва кругом
                    float radius = (float)(exp.Width / 2 * (1 + exp.Elapsed / exp.Duration));
                    using (var expPaint = new SKPaint { Color = SKColors.OrangeRed, Style = SKPaintStyle.Stroke, StrokeWidth = 2 })
                    {
                        canvas.DrawCircle((float)(exp.X + exp.Width / 2), (float)(exp.Y + exp.Height / 2), radius, expPaint);
                    }
                }
            }
        }

        // Отрисовка состояния паузы или завершения игры
        private void DrawStatusOverlay(SKCanvas canvas, GameState state)
        {
            if (state.Status == GameStatus.Paused)
            {
                var rect = new SKRect(0, 0, (float)GameConfig.VirtualWidth, (float)GameConfig.VirtualHeight);
                canvas.DrawRect(rect, _overlayPaint);
                canvas.DrawText("ПАУЗА", (float)GameConfig.VirtualWidth / 2, 300, _textTitlePaint);
                canvas.DrawText("Нажмите 'Пауза' для продолжения", (float)GameConfig.VirtualWidth / 2, 330, _textSubtitlePaint);
            }
            else if (state.Status == GameStatus.GameOver)
            {
                var rect = new SKRect(0, 0, (float)GameConfig.VirtualWidth, (float)GameConfig.VirtualHeight);
                canvas.DrawRect(rect, _overlayPaint);
                _textTitlePaint.Color = new SKColor(248, 81, 73);
                canvas.DrawText("ИГРА ОКОНЧЕНА", (float)GameConfig.VirtualWidth / 2, 300, _textTitlePaint);
                _textTitlePaint.Color = new SKColor(255, 215, 0);
                canvas.DrawText($"Счёт: {state.Score}", (float)GameConfig.VirtualWidth / 2, 330, _textSubtitlePaint);
            }
        }

        // Получение растрового изображения из ресурсов сборки с кэшированием
        private SKBitmap GetBitmap(string fileName)
        {
            if (_bitmapCache.TryGetValue(fileName, out var cached))
            {
                return cached;
            }

            var assembly = typeof(GameRenderer).Assembly;
            foreach (var resName in assembly.GetManifestResourceNames())
            {
                if (resName.EndsWith(fileName, StringComparison.OrdinalIgnoreCase))
                {
                    using (var stream = assembly.GetManifestResourceStream(resName))
                    {
                        if (stream != null)
                        {
                            var bitmap = SKBitmap.Decode(stream);
                            _bitmapCache[fileName] = bitmap;
                            return bitmap;
                        }
                    }
                }
            }

            return null;
        }

        // Класс звезды для космического фона
        private class Star
        {
            public float X { get; set; }
            public float Y { get; set; }
            public float Radius { get; set; }
            public float Speed { get; set; }
            public byte Alpha { get; set; }
        }
    }
}