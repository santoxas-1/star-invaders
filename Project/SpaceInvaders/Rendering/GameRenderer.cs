using System;
using System.Reflection;
using SkiaSharp;
using SpaceInvaders.Models;

namespace SpaceInvaders.Rendering
{
    // Отрисовщик игры: бесшовная плывущая туманность по всему экрану, плотный параллакс звёзд и звездолёт
    public class GameRenderer
    {
        // Одна звезда фонового поля
        private struct Star
        {
            public float XNorm;
            public float YNorm;
            public float Radius;
            public byte BaseAlpha;
            public byte Red;
            public byte Green;
            public byte Blue;
            public int Layer;
            public float Phase;
            public bool IsCross;
        }

        // Искра из сопла двигателя
        private struct EngineSpark
        {
            public float X;
            public float Y;
            public float Vx;
            public float Vy;
            public float Life;
            public float MaxLife;
            public float Size;
        }

        private SKBitmap _shipBitmap;
        private SKBitmap _nebulaBitmap;

        // Кисти и пути создаём один раз, чтобы не нагружать сборщик мусора на 60 FPS
        private readonly SKPaint _starPaint = new SKPaint { IsAntialias = true };
        private readonly SKPaint _crossStarPaint = new SKPaint
        {
            IsAntialias = false,
            StrokeWidth = 0.8f,
            StrokeCap = SKStrokeCap.Square
        };
        private readonly SKPaint _nebulaPaint = new SKPaint
        {
            IsAntialias = true,
            FilterQuality = SKFilterQuality.Low
        };
        private readonly SKPaint _shipPaint = new SKPaint
        {
            IsAntialias = true,
            FilterQuality = SKFilterQuality.Medium
        };
        private readonly SKPaint _glowPaint = new SKPaint
        {
            IsAntialias = true,
            MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3.0f)
        };
        private readonly SKPaint _flameOuterPaint = new SKPaint { IsAntialias = true };
        private readonly SKPaint _flameCorePaint = new SKPaint { IsAntialias = true };
        private readonly SKPaint _sparkPaint = new SKPaint { IsAntialias = true };
        private readonly SKPath _flamePath = new SKPath();

        // Ровный глубокий цвет космоса без градиентных полос
        private static readonly SKColor SpaceBgColor = new SKColor(5, 8, 17);

        // Слои параллакса звёзд и скролл туманности
        private readonly Star[] _stars;
        private readonly float[] _layerOffsets = new float[3];
        private readonly float[] _layerSpeeds = { 11f, 22f, 38f };
        private float _nebulaOffsetY = 0f;
        private const float NebulaScrollSpeed = 14f;

        // Пул частиц для выхлопа двигателей
        private readonly EngineSpark[] _sparks = new EngineSpark[20];
        private int _nextSparkIndex = 0;
        private float _sparkSpawnTimer = 0f;
        private bool _spawnLeftNext = true;

        // Параметры анимации корабля и двигателей
        private float _animTime = 0f;
        private float _targetTiltX = 0f;
        private float _tiltX = 0f;
        private float _targetThrustY = 0f;
        private float _thrustY = 0f;
        private readonly Random _rng = new Random(42);

        public GameRenderer()
        {
            _stars = CreateStarfield();
            _nebulaBitmap = CreateScrollingNebulaBitmap();
            LoadAssets();
        }

        // Загрузка спрайта звездолёта из ресурсов сборки
        private void LoadAssets()
        {
            var assembly = typeof(GameRenderer).GetTypeInfo().Assembly;
            try
            {
                using (var stream = assembly.GetManifestResourceStream("SpaceInvaders.Resources.Images.player_ship.png"))
                {
                    if (stream != null)
                    {
                        _shipBitmap = SKBitmap.Decode(stream);
                    }
                }
            }
            catch
            {
            }
        }

        // Генерация бесшовной по вертикали извилистой туманности на весь экран
        private SKBitmap CreateScrollingNebulaBitmap()
        {
            const int bw = 180;
            const int bh = 360;
            var bmp = new SKBitmap(bw, bh, SKColorType.Rgba8888, SKAlphaType.Unpremul);
            var noiseRng = new Random(2026);

            // Периодические решётки шума: период по Y кратен частоте сэмплирования, поэтому верх и низ сходятся без шва
            const int gw1 = 6;
            const int gh1 = 12;
            const int gw2 = 12;
            const int gh2 = 24;
            const int gw3 = 24;
            const int gh3 = 48;

            var g1 = MakeNoiseGrid(noiseRng, gw1, gh1);
            var g2 = MakeNoiseGrid(noiseRng, gw2, gh2);
            var g3 = MakeNoiseGrid(noiseRng, gw3, gh3);

            for (int y = 0; y < bh; y++)
            {
                float ny = (float)y / bh;
                float twoPiY = (float)(ny * Math.PI * 2.0);

                // Извилистая ось космического рукава (плавная S-волна без горизонтальной полосы)
                float ribbonCenter = 0.50f
                                   + 0.24f * (float)Math.Sin(twoPiY)
                                   + 0.11f * (float)Math.Cos(twoPiY * 2.0f + 0.9f);

                for (int x = 0; x < bw; x++)
                {
                    float nx = (float)x / bw;

                    // Искажение координат (domain warp) для органичных облаков
                    float warpX = 0.08f * (float)Math.Sin(twoPiY + nx * 4.0f);
                    float u1 = (nx + warpX) * gw1;
                    float v1 = ny * gh1;

                    float n1 = SamplePeriodicNoise(g1, gw1, gh1, u1, v1);
                    float n2 = SamplePeriodicNoise(g2, gw2, gh2, (nx + 0.05f * n1) * gw2, ny * gh2);
                    float n3 = SamplePeriodicNoise(g3, gw3, gh3, nx * gw3, ny * gh3);
                    float fbm = n1 * 0.52f + n2 * 0.32f + n3 * 0.16f;

                    // Дистанция до извилистого рукава с лёгкой модулирующей шириной
                    float dMain = Math.Abs(nx - ribbonCenter);
                    float armEnvelope = (float)Math.Exp(-(dMain * dMain) / (0.14f + 0.08f * n1));

                    // Второстепенное фоновое облачко, чтобы края экрана не пустовали
                    float secondary = Math.Max(0f, n1 - 0.45f) * 0.65f;
                    float mask = Math.Min(1f, armEnvelope * 0.85f + secondary);

                    float cloud = Math.Max(0f, (fbm - 0.34f) / 0.66f) * mask;
                    cloud = (float)Math.Pow(cloud, 1.25f);

                    // Светлые прожилки (фиолетовые и тёмно-бирюзовые участки)
                    float wisp = Math.Max(0f, (n2 * 0.65f + n3 * 0.35f - 0.48f) / 0.52f) * cloud;
                    float tealPatch = Math.Max(0f, (float)Math.Sin(twoPiY + 2.2f) * 0.5f + 0.5f) * n2;

                    float grain = (float)(noiseRng.NextDouble() - 0.5) * 0.08f * cloud;
                    float density = Math.Max(0f, cloud + grain);

                    float red = 36f + 56f * wisp * (1f - tealPatch * 0.6f);
                    float green = 22f + 36f * wisp + 34f * tealPatch * cloud;
                    float blue = 88f + 84f * wisp + 42f * tealPatch * cloud;
                    float alpha = Math.Min(1f, density * 1.1f) * 86f;

                    bmp.SetPixel(x, y, new SKColor(
                        ClampByte(red),
                        ClampByte(green),
                        ClampByte(blue),
                        ClampByte(alpha)));
                }
            }

            return bmp;
        }

        private static float[,] MakeNoiseGrid(Random rng, int gw, int gh)
        {
            var grid = new float[gh, gw];
            for (int y = 0; y < gh; y++)
            {
                for (int x = 0; x < gw; x++)
                {
                    grid[y, x] = (float)rng.NextDouble();
                }
            }
            return grid;
        }

        private static float SamplePeriodicNoise(float[,] grid, int gw, int gh, float u, float v)
        {
            int x0 = ((int)Math.Floor(u)) % gw;
            int y0 = ((int)Math.Floor(v)) % gh;
            if (x0 < 0) x0 += gw;
            if (y0 < 0) y0 += gh;
            int x1 = (x0 + 1) % gw;
            int y1 = (y0 + 1) % gh;

            float fx = u - (float)Math.Floor(u);
            float fy = v - (float)Math.Floor(v);
            float sx = fx * fx * (3f - 2f * fx);
            float sy = fy * fy * (3f - 2f * fy);

            float top = grid[y0, x0] + (grid[y0, x1] - grid[y0, x0]) * sx;
            float bot = grid[y1, x0] + (grid[y1, x1] - grid[y1, x0]) * sx;
            return top + (bot - top) * sy;
        }

        private static byte ClampByte(float value)
        {
            if (value <= 0f) return 0;
            if (value >= 255f) return 255;
            return (byte)value;
        }

        // Генерация насыщенного 3-слойного звёздного поля (170 звёзд + ретро-крестики)
        private Star[] CreateStarfield()
        {
            const int farCount = 95;
            const int midCount = 50;
            const int nearCount = 25;
            var stars = new Star[farCount + midCount + nearCount];
            int idx = 0;

            for (int i = 0; i < farCount; i++)
            {
                bool lavender = (i % 4 == 0);
                stars[idx++] = new Star
                {
                    XNorm = (float)_rng.NextDouble(),
                    YNorm = (float)_rng.NextDouble(),
                    Radius = 0.45f + (float)_rng.NextDouble() * 0.35f,
                    BaseAlpha = (byte)_rng.Next(40, 92),
                    Red = lavender ? (byte)195 : (byte)170,
                    Green = lavender ? (byte)180 : (byte)190,
                    Blue = 235,
                    Layer = 0,
                    Phase = (float)(_rng.NextDouble() * Math.PI * 2),
                    IsCross = false
                };
            }

            for (int i = 0; i < midCount; i++)
            {
                bool warm = (i % 5 == 0);
                stars[idx++] = new Star
                {
                    XNorm = (float)_rng.NextDouble(),
                    YNorm = (float)_rng.NextDouble(),
                    Radius = 0.78f + (float)_rng.NextDouble() * 0.45f,
                    BaseAlpha = (byte)_rng.Next(75, 138),
                    Red = warm ? (byte)235 : (byte)200,
                    Green = warm ? (byte)222 : (byte)220,
                    Blue = warm ? (byte)195 : (byte)255,
                    Layer = 1,
                    Phase = (float)(_rng.NextDouble() * Math.PI * 2),
                    IsCross = false
                };
            }

            for (int i = 0; i < nearCount; i++)
            {
                bool warmTint = (i % 4 == 0);
                bool cross = (i % 3 == 0);
                stars[idx++] = new Star
                {
                    XNorm = (float)_rng.NextDouble(),
                    YNorm = (float)_rng.NextDouble(),
                    Radius = 1.05f + (float)_rng.NextDouble() * 0.50f,
                    BaseAlpha = (byte)_rng.Next(105, 175),
                    Red = warmTint ? (byte)245 : (byte)190,
                    Green = warmTint ? (byte)225 : (byte)232,
                    Blue = warmTint ? (byte)200 : (byte)255,
                    Layer = 2,
                    Phase = (float)(_rng.NextDouble() * Math.PI * 2),
                    IsCross = cross
                };
            }

            return stars;
        }

        // Передача фактического сдвига корабля за кадр для крена, тяги и микродвигателей
        public void NotifyPlayerMove(float stepDx, float stepDy)
        {
            float tiltImpulse = stepDx / 4.2f;
            if (tiltImpulse > 1f) tiltImpulse = 1f;
            else if (tiltImpulse < -1f) tiltImpulse = -1f;
            _targetTiltX = tiltImpulse;

            float thrustImpulse = -stepDy / 4.5f;
            if (thrustImpulse > 1f) thrustImpulse = 1f;
            else if (thrustImpulse < -1f) thrustImpulse = -1f;
            _targetThrustY = thrustImpulse;
        }

        // Обновление анимации без привязки к игроку
        public void Update(double dt)
        {
            Update(dt, null);
        }

        // Обновление скролла туманности, параллакса звёзд, инерции крена и искр
        public void Update(double dt, Player player)
        {
            float fdt = (float)dt;
            _animTime += fdt;

            float vh = (float)GameConfig.VirtualHeight;
            if (vh <= 0) vh = 640f;

            // Плавный бесшовный скролл туманности (высота тайла = 2 * VirtualWidth)
            float nebulaTileH = (float)GameConfig.VirtualWidth * 2.0f;
            _nebulaOffsetY += NebulaScrollSpeed * fdt;
            if (_nebulaOffsetY >= nebulaTileH)
            {
                _nebulaOffsetY -= nebulaTileH;
            }

            // Сдвиг слоёв звёзд по модулю высоты экрана
            for (int i = 0; i < _layerOffsets.Length; i++)
            {
                _layerOffsets[i] += _layerSpeeds[i] * fdt;
                if (_layerOffsets[i] >= vh)
                {
                    _layerOffsets[i] -= vh;
                }
            }

            // Плавное сглаживание крена и тяги с возвратом к нейтрали
            float smooth = Math.Min(1f, fdt * 12f);
            _tiltX += (_targetTiltX - _tiltX) * smooth;
            _thrustY += (_targetThrustY - _thrustY) * smooth;

            float decay = Math.Max(0f, 1f - fdt * 5.0f);
            _targetTiltX *= decay;
            _targetThrustY *= decay;

            UpdateEngineSparks(fdt, player);
        }

        // Обновление и выпуск мелких искр из сопел корабля
        private void UpdateEngineSparks(float fdt, Player player)
        {
            for (int i = 0; i < _sparks.Length; i++)
            {
                if (_sparks[i].Life > 0f)
                {
                    _sparks[i].X += _sparks[i].Vx * fdt;
                    _sparks[i].Y += _sparks[i].Vy * fdt;
                    _sparks[i].Life -= fdt;
                }
            }

            if (player == null || !player.IsAlive)
            {
                return;
            }

            float spawnInterval = _thrustY > 0.2f ? 0.03f : 0.055f;
            _sparkSpawnTimer += fdt;
            if (_sparkSpawnTimer >= spawnInterval)
            {
                _sparkSpawnTimer = 0f;

                float nozzleNormX = _spawnLeftNext ? 0.394f : 0.602f;
                _spawnLeftNext = !_spawnLeftNext;

                float hoverY = GetIdleHoverY();
                float nozzleX = (float)(player.X + player.Width * nozzleNormX);
                float nozzleY = (float)(player.Y + hoverY + player.Height * 0.96);
                float boost = 1f + Math.Max(-0.3f, _thrustY * 0.45f);

                _sparks[_nextSparkIndex] = new EngineSpark
                {
                    X = nozzleX + (float)(_rng.NextDouble() - 0.5) * 3.5f,
                    Y = nozzleY + 3f,
                    Vx = (float)(_rng.NextDouble() - 0.5) * 14f,
                    Vy = (75f + (float)_rng.NextDouble() * 45f) * boost,
                    MaxLife = 0.24f + (float)_rng.NextDouble() * 0.12f,
                    Life = 0.24f + (float)_rng.NextDouble() * 0.12f,
                    Size = 0.9f + (float)_rng.NextDouble() * 0.8f
                };

                _nextSparkIndex = (_nextSparkIndex + 1) % _sparks.Length;
            }
        }

        // Лёгкое вертикальное парение корабля в покое
        private float GetIdleHoverY()
        {
            float idleWeight = 1f - Math.Min(1f, Math.Abs(_tiltX) * 0.8f + Math.Abs(_thrustY) * 0.5f);
            return (float)Math.Sin(_animTime * 2.4f) * 2.8f * idleWeight;
        }

        // Отрисовка кадра: полноэкранная туманность + звёзды + анимированный звездолёт
        public void Draw(SKCanvas canvas, int width, int height, Player player)
        {
            if (canvas == null || width <= 0 || height <= 0)
            {
                return;
            }

            float scale = (float)width / (float)GameConfig.VirtualWidth;
            float virtualHeight = (float)height / scale;
            GameConfig.VirtualHeight = virtualHeight;

            canvas.Save();
            canvas.Scale(scale, scale);

            DrawBackground(canvas, (float)GameConfig.VirtualWidth, virtualHeight);
            DrawEngineSparks(canvas);

            if (player != null && player.IsAlive)
            {
                DrawPlayerShip(canvas, player);
            }

            canvas.Restore();
        }

        // Бесшовная туманность по всей высоте экрана + 3 слоя звёзд
        private void DrawBackground(SKCanvas canvas, float vw, float vh)
        {
            canvas.Clear(SpaceBgColor);

            // Тайлинг туманности на всю высоту экрана без стыков
            if (_nebulaBitmap != null)
            {
                float tileH = vw * 2.0f;
                float yStart = _nebulaOffsetY - tileH;
                while (yStart < vh)
                {
                    var dst = new SKRect(0, yStart, vw, yStart + tileH);
                    canvas.DrawBitmap(_nebulaBitmap, dst, _nebulaPaint);
                    yStart += tileH;
                }
            }

            // 3 слоя параллакс-звёзд и мелких крестиков
            for (int i = 0; i < _stars.Length; i++)
            {
                var star = _stars[i];
                float x = star.XNorm * vw;
                float y = (star.YNorm * vh + _layerOffsets[star.Layer]) % vh;

                byte alpha = star.BaseAlpha;
                if (star.Layer == 2)
                {
                    float twinkle = 0.72f + 0.28f * (float)Math.Sin(_animTime * 2.3f + star.Phase);
                    alpha = (byte)(star.BaseAlpha * twinkle);
                }

                var col = new SKColor(star.Red, star.Green, star.Blue, alpha);
                if (star.IsCross)
                {
                    float arm = star.Radius * 1.9f;
                    _crossStarPaint.Color = col;
                    canvas.DrawLine(x - arm, y, x + arm, y, _crossStarPaint);
                    canvas.DrawLine(x, y - arm, x, y + arm, _crossStarPaint);
                }
                else
                {
                    _starPaint.Color = col;
                    canvas.DrawCircle(x, y, star.Radius, _starPaint);
                }
            }
        }

        // Отрисовка затухающих искр выхлопа
        private void DrawEngineSparks(SKCanvas canvas)
        {
            for (int i = 0; i < _sparks.Length; i++)
            {
                var spark = _sparks[i];
                if (spark.Life <= 0f || spark.MaxLife <= 0f)
                {
                    continue;
                }

                float ratio = spark.Life / spark.MaxLife;
                byte alpha = (byte)(180 * ratio);
                _sparkPaint.Color = new SKColor(60, 225, 255, alpha);
                canvas.DrawCircle(spark.X, spark.Y, spark.Size * ratio, _sparkPaint);
            }
        }

        // Отрисовка корабля с парением, креном, RCS и живыми двигателями
        private void DrawPlayerShip(SKCanvas canvas, Player player)
        {
            float px = (float)player.X;
            float py = (float)player.Y + GetIdleHoverY();
            float pw = (float)player.Width;
            float ph = (float)player.Height;
            float cx = px + pw * 0.5f;
            float cy = py + ph * 0.5f;

            float idleWeight = 1f - Math.Min(1f, Math.Abs(_tiltX) + Math.Abs(_thrustY));
            float idleRoll = (float)Math.Sin(_animTime * 1.7f) * 1.4f * idleWeight;

            canvas.Save();

            // Крен и лёгкое перспективное сжатие при боковом манёвре
            canvas.Translate(cx, cy);
            canvas.RotateDegrees(_tiltX * 5.8f + idleRoll);
            canvas.Scale(1f - Math.Abs(_tiltX) * 0.05f, 1f);
            canvas.Translate(-cx, -cy);

            // 1. Живое пламя левого и правого двигателей
            float nozzleY = py + ph * 0.94f;
            float leftNozzleX = px + pw * 0.394f;
            float rightNozzleX = px + pw * 0.602f;

            float flicker = 1f + 0.13f * (float)Math.Sin(_animTime * 34f)
                               + 0.07f * (float)Math.Sin(_animTime * 53f);
            float thrustScale = (1f + _thrustY * 0.45f) * flicker;
            if (thrustScale < 0.55f) thrustScale = 0.55f;

            DrawEngineFlame(canvas, leftNozzleX, nozzleY, pw * 0.065f, ph * 0.50f * thrustScale, 0f);
            DrawEngineFlame(canvas, rightNozzleX, nozzleY, pw * 0.065f, ph * 0.50f * thrustScale, 1.3f);

            // 2. Маневровые микродвигатели (RCS), уменьшенные на 15%
            DrawRcsThrusters(canvas, px, py, pw, ph);

            // 3. Корпус корабля
            if (_shipBitmap != null)
            {
                var shipRect = new SKRect(px, py, px + pw, py + ph);
                canvas.DrawBitmap(_shipBitmap, shipRect, _shipPaint);
            }

            // 4. Лёгкий перелив стекла кабины и оранжевых вставок корпуса
            DrawCockpitAndGrilleGlow(canvas, px, py, pw, ph);

            canvas.Restore();
        }

        // Боковые струи стабилизации (RCS) на носу и крыле, уменьшенные на 15%
        private void DrawRcsThrusters(SKCanvas canvas, float px, float py, float pw, float ph)
        {
            float absTilt = Math.Abs(_tiltX);
            if (absTilt < 0.06f)
            {
                return;
            }

            float strength = Math.Min(1f, (absTilt - 0.06f) / 0.45f);
            float jitter = 0.85f + 0.25f * (float)Math.Sin(_animTime * 50f);
            float jetLen = pw * 0.221f * strength * jitter;
            byte alpha = (byte)(215 * strength);

            // При движении вправо толкаем левым бортом, при движении влево — правым
            bool fireLeft = _tiltX > 0f;
            float dir = fireLeft ? -1f : 1f;

            float noseSideX = px + pw * (fireLeft ? 0.405f : 0.595f);
            float noseSideY = py + ph * 0.27f;
            float wingSideX = px + pw * (fireLeft ? 0.01f : 0.99f);
            float wingSideY = py + ph * 0.80f;

            DrawSidePuff(canvas, noseSideX, noseSideY, dir, jetLen * 0.9f, alpha);
            DrawSidePuff(canvas, wingSideX, wingSideY, dir, jetLen, alpha);
        }

        private void DrawSidePuff(SKCanvas canvas, float startX, float startY, float dir, float length, byte alpha)
        {
            _glowPaint.Color = new SKColor(60, 220, 255, (byte)(alpha * 0.65f));
            canvas.DrawOval(startX + dir * length * 0.42f, startY, length * 0.55f, 2.38f, _glowPaint);

            _flameOuterPaint.Color = new SKColor(0, 220, 255, (byte)(alpha * 0.85f));
            _flamePath.Reset();
            _flamePath.MoveTo(startX, startY - 1.78f);
            _flamePath.LineTo(startX + dir * length, startY);
            _flamePath.LineTo(startX, startY + 1.78f);
            _flamePath.Close();
            canvas.DrawPath(_flamePath, _flameOuterPaint);

            _flameCorePaint.Color = new SKColor(235, 252, 255, alpha);
            _flamePath.Reset();
            _flamePath.MoveTo(startX, startY - 0.94f);
            _flamePath.LineTo(startX + dir * length * 0.6f, startY);
            _flamePath.LineTo(startX, startY + 0.94f);
            _flamePath.Close();
            canvas.DrawPath(_flamePath, _flameCorePaint);
        }

        // Лёгкий перелив блика кабины и оранжевых вставок корпуса
        private void DrawCockpitAndGrilleGlow(SKCanvas canvas, float px, float py, float pw, float ph)
        {
            float pulse = 0.5f + 0.5f * (float)Math.Sin(_animTime * 3.2f);

            byte cockpitAlpha = (byte)(16 + 24 * pulse);
            _glowPaint.Color = new SKColor(135, 225, 255, cockpitAlpha);
            canvas.DrawOval(px + pw * 0.50f, py + ph * 0.28f, pw * 0.040f, ph * 0.082f, _glowPaint);

            byte grilleAlpha = (byte)(20 + 30 * (1f - pulse));
            _glowPaint.Color = new SKColor(255, 140, 20, grilleAlpha);
            canvas.DrawOval(px + pw * 0.408f, py + ph * 0.582f, pw * 0.024f, ph * 0.052f, _glowPaint);
            canvas.DrawOval(px + pw * 0.589f, py + ph * 0.582f, pw * 0.024f, ph * 0.052f, _glowPaint);
        }

        // Отрисовка многослойного пламени одного сопла
        private void DrawEngineFlame(SKCanvas canvas, float cx, float topY, float halfWidth, float length, float phaseOffset)
        {
            float jitterX = (float)Math.Sin(_animTime * 42f + phaseOffset) * 0.6f;

            // Внешнее мягкое размытое свечение без жёстких границ
            _glowPaint.Color = new SKColor(0, 150, 255, 115);
            canvas.DrawOval(cx, topY + length * 0.34f, halfWidth * 1.45f, length * 0.46f, _glowPaint);

            // Основной факел плазмы
            _flameOuterPaint.Color = new SKColor(0, 215, 255, 225);
            _flamePath.Reset();
            _flamePath.MoveTo(cx - halfWidth, topY);
            _flamePath.QuadTo(cx - halfWidth * 0.75f, topY + length * 0.55f, cx + jitterX, topY + length);
            _flamePath.QuadTo(cx + halfWidth * 0.75f, topY + length * 0.55f, cx + halfWidth, topY);
            _flamePath.Close();
            canvas.DrawPath(_flamePath, _flameOuterPaint);

            // Яркое белое ядро у самого сопла
            float coreLength = length * 0.52f;
            float coreHalfW = halfWidth * 0.56f;
            _flameCorePaint.Color = new SKColor(225, 255, 255, 240);
            _flamePath.Reset();
            _flamePath.MoveTo(cx - coreHalfW, topY);
            _flamePath.QuadTo(cx - coreHalfW * 0.5f, topY + coreLength * 0.5f, cx + jitterX * 0.4f, topY + coreLength);
            _flamePath.QuadTo(cx + coreHalfW * 0.5f, topY + coreLength * 0.5f, cx + coreHalfW, topY);
            _flamePath.Close();
            canvas.DrawPath(_flamePath, _flameCorePaint);
        }
    }
}
