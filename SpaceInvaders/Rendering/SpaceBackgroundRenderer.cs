using System;
using SkiaSharp;
using SpaceInvaders.Models;

namespace SpaceInvaders.Rendering
{
    // Общий фоновый отрисовщик: глубокий космос #050811, бесшовная туманность и 3 слоя звёзд
    public class SpaceBackgroundRenderer : IDisposable
    {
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

        public static readonly SKColor SpaceBgColor = new SKColor(5, 8, 17);

        // Общая предсгенерированная текстура туманности (создаётся один раз за запуск приложения)
        private static SKBitmap _sharedNebulaBitmap;
        private static readonly object _nebulaLock = new object();

        private readonly SKBitmap _nebulaBitmap;
        private readonly Star[] _stars;
        private readonly float[] _layerOffsets = new float[3];
        private readonly float[] _layerSpeeds = { 11f, 22f, 38f };
        private readonly Random _rng = new Random(42);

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
        private readonly SKPaint _zoneWashPaint = new SKPaint
        {
            IsAntialias = false,
            BlendMode = SKBlendMode.Screen
        };

        private SectorZoneTheme _targetZone = SectorZoneTheme.Frontier;
        private float _bgR = 5f, _bgG = 8f, _bgB = 17f;
        private float _washR = 12f, _washG = 38f, _washB = 72f, _washA = 28f;

        private float _nebulaOffsetY = 0f;
        private const float NebulaScrollSpeed = 14f;
        private bool _disposed;

        public float AnimTime { get; private set; }
        public float SpeedMultiplier { get; set; } = 1f;
        public float WarpStreakStrength { get; set; } = 0f;

        public SpaceBackgroundRenderer()
        {
            _stars = CreateStarfield();
            _nebulaBitmap = GetOrCreateNebulaBitmap();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            _starPaint.Dispose();
            _crossStarPaint.Dispose();
            _nebulaPaint.Dispose();
            _zoneWashPaint.Dispose();
        }

        // Плавная смена палитры космоса под текущую из 4 зон карты
        public void SetZoneTheme(SectorZoneTheme theme, bool immediate = false)
        {
            _targetZone = theme;
            if (immediate)
            {
                GetZoneColors(theme, out _bgR, out _bgG, out _bgB, out _washR, out _washG, out _washB, out _washA);
            }
        }

        private static void GetZoneColors(
            SectorZoneTheme theme,
            out float bgR, out float bgG, out float bgB,
            out float washR, out float washG, out float washB, out float washA)
        {
            switch (theme)
            {
                case SectorZoneTheme.DebrisBelt:
                    bgR = 16f; bgG = 11f; bgB = 6f;
                    washR = 126f; washG = 72f; washB = 24f; washA = 42f;
                    break;
                case SectorZoneTheme.IonStorm:
                    bgR = 12f; bgG = 7f; bgB = 22f;
                    washR = 84f; washG = 38f; washB = 132f; washA = 44f;
                    break;
                case SectorZoneTheme.SwarmCitadel:
                    bgR = 19f; bgG = 6f; bgB = 10f;
                    washR = 134f; washG = 28f; washB = 42f; washA = 48f;
                    break;
                default: // Frontier
                    bgR = 5f; bgG = 8f; bgB = 17f;
                    washR = 12f; washG = 38f; washB = 72f; washA = 26f;
                    break;
            }
        }

        private static SKBitmap GetOrCreateNebulaBitmap()
        {
            lock (_nebulaLock)
            {
                if (_sharedNebulaBitmap == null)
                {
                    _sharedNebulaBitmap = CreateScrollingNebulaBitmap();
                }
                return _sharedNebulaBitmap;
            }
        }

        // Обновление сдвига туманности и слоёв звёзд
        public void Update(float fdt, float virtualWidth, float virtualHeight)
        {
            AnimTime += fdt;

            if (virtualWidth <= 0f) virtualWidth = 360f;
            if (virtualHeight <= 0f) virtualHeight = 640f;

            float speed = SpeedMultiplier > 0.05f ? SpeedMultiplier : 1f;
            float nebulaTileH = virtualWidth * 2.0f;
            _nebulaOffsetY += NebulaScrollSpeed * speed * fdt;
            if (_nebulaOffsetY >= nebulaTileH)
            {
                _nebulaOffsetY -= nebulaTileH;
            }

            for (int i = 0; i < _layerOffsets.Length; i++)
            {
                _layerOffsets[i] += _layerSpeeds[i] * speed * fdt;
                if (_layerOffsets[i] >= virtualHeight)
                {
                    _layerOffsets[i] -= virtualHeight;
                }
            }

            GetZoneColors(_targetZone, out float tBgR, out float tBgG, out float tBgB, out float tWashR, out float tWashG, out float tWashB, out float tWashA);
            float blend = Math.Min(1f, fdt * 2.5f);
            _bgR += (tBgR - _bgR) * blend;
            _bgG += (tBgG - _bgG) * blend;
            _bgB += (tBgB - _bgB) * blend;
            _washR += (tWashR - _washR) * blend;
            _washG += (tWashG - _washG) * blend;
            _washB += (tWashB - _washB) * blend;
            _washA += (tWashA - _washA) * blend;
        }

        // Отрисовка космоса, туманности и звёзд в виртуальных координатах
        public void Draw(SKCanvas canvas, float vw, float vh)
        {
            if (_disposed || canvas == null) return;
            canvas.Clear(new SKColor((byte)_bgR, (byte)_bgG, (byte)_bgB));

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

            if (_washA > 1f)
            {
                _zoneWashPaint.Color = new SKColor((byte)_washR, (byte)_washG, (byte)_washB, (byte)_washA);
                canvas.DrawRect(0, 0, vw, vh, _zoneWashPaint);
            }

            for (int i = 0; i < _stars.Length; i++)
            {
                var star = _stars[i];
                float x = star.XNorm * vw;
                float y = (star.YNorm * vh + _layerOffsets[star.Layer]) % vh;

                byte alpha = star.BaseAlpha;
                if (star.Layer == 2)
                {
                    float twinkle = 0.72f + 0.28f * (float)Math.Sin(AnimTime * 2.3f + star.Phase);
                    alpha = (byte)(star.BaseAlpha * twinkle);
                }

                var col = new SKColor(star.Red, star.Green, star.Blue, alpha);
                if (WarpStreakStrength > 0.03f && star.Layer >= 1)
                {
                    float streakLen = star.Radius * (2.5f + 11f * WarpStreakStrength * (star.Layer == 2 ? 1.35f : 0.8f));
                    _crossStarPaint.Color = col;
                    canvas.DrawLine(x, y - streakLen * 0.5f, x, y + streakLen * 0.5f, _crossStarPaint);
                }
                else if (star.IsCross)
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

        // Генерация бесшовной по вертикали извилистой туманности
        private static SKBitmap CreateScrollingNebulaBitmap()
        {
            const int bw = 180;
            const int bh = 360;
            var bmp = new SKBitmap(bw, bh, SKColorType.Rgba8888, SKAlphaType.Unpremul);
            var noiseRng = new Random(2026);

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
                float ribbonCenter = 0.50f
                                   + 0.24f * (float)Math.Sin(twoPiY)
                                   + 0.11f * (float)Math.Cos(twoPiY * 2.0f + 0.9f);

                for (int x = 0; x < bw; x++)
                {
                    float nx = (float)x / bw;
                    float warpX = 0.08f * (float)Math.Sin(twoPiY + nx * 4.0f);
                    float u1 = (nx + warpX) * gw1;
                    float v1 = ny * gh1;

                    float n1 = SamplePeriodicNoise(g1, gw1, gh1, u1, v1);
                    float n2 = SamplePeriodicNoise(g2, gw2, gh2, (nx + 0.05f * n1) * gw2, ny * gh2);
                    float n3 = SamplePeriodicNoise(g3, gw3, gh3, nx * gw3, ny * gh3);
                    float fbm = n1 * 0.52f + n2 * 0.32f + n3 * 0.16f;

                    float dMain = Math.Abs(nx - ribbonCenter);
                    float armEnvelope = (float)Math.Exp(-(dMain * dMain) / (0.14f + 0.08f * n1));
                    float secondary = Math.Max(0f, n1 - 0.45f) * 0.65f;
                    float mask = Math.Min(1f, armEnvelope * 0.85f + secondary);

                    float cloud = Math.Max(0f, (fbm - 0.34f) / 0.66f) * mask;
                    cloud = (float)Math.Pow(cloud, 1.25f);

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

        // Генерация 3-слойного звёздного поля (170 звёзд)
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
    }
}
