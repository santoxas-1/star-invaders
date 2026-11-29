using System;
using System.Reflection;
using SkiaSharp;
using SpaceInvaders.Models;

namespace SpaceInvaders.Rendering
{
    // Отрисовщик полёта: космический фон и звездолёт игрока в2 с анимацией двигателей и RCS
    public class GameRenderer
    {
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

        private readonly SpaceBackgroundRenderer _background = new SpaceBackgroundRenderer();
        private SKBitmap _shipBitmap;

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

        private readonly EngineSpark[] _sparks = new EngineSpark[20];
        private int _nextSparkIndex = 0;
        private float _sparkSpawnTimer = 0f;
        private bool _spawnLeftNext = true;

        private float _animTime = 0f;
        private float _targetTiltX = 0f;
        private float _tiltX = 0f;
        private float _targetThrustY = 0f;
        private float _thrustY = 0f;
        private float _arrivalThrustBoost = 0f;
        private readonly Random _rng = new Random(42);

        public GameRenderer(string shipResourceName = "SpaceInvaders.Resources.Images.player_ship_2.png")
        {
            LoadAssets(shipResourceName);
        }

        // Загрузка спрайта звездолёта из ресурсов сборки
        private void LoadAssets(string shipResourceName)
        {
            var assembly = typeof(GameRenderer).GetTypeInfo().Assembly;
            try
            {
                using (var stream = assembly.GetManifestResourceStream(shipResourceName))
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

        // Управление форсажем двигателей и ускорением звёзд во время базовой анимации прилёта в бой
        public void SetArrivalEffects(float thrustBoost, float bgSpeedMultiplier, float warpStreakStrength)
        {
            _arrivalThrustBoost = thrustBoost;
            _background.SpeedMultiplier = bgSpeedMultiplier;
            _background.WarpStreakStrength = warpStreakStrength;
        }

        // Передача скорости и состояния торможения корабля для крена, тяги и маневровых RCS
        public void NotifyPlayerPhysics(float vx, float vy, float maxSpeed, bool isCoasting)
        {
            float refSpeed = maxSpeed > 20f ? maxSpeed : 240f;

            // При свободном выкате лёгкий обратный импульс RCS показывает гашение инерции
            float tiltSource = isCoasting ? -vx * 0.45f : vx;
            float tiltImpulse = tiltSource / (refSpeed * 0.55f);
            if (tiltImpulse > 1f) tiltImpulse = 1f;
            else if (tiltImpulse < -1f) tiltImpulse = -1f;
            _targetTiltX = tiltImpulse;

            float thrustImpulse = -vy / (refSpeed * 0.65f);
            if (thrustImpulse > 1f) thrustImpulse = 1f;
            else if (thrustImpulse < -1f) thrustImpulse = -1f;
            _targetThrustY = thrustImpulse;
        }

        // Передача фактического сдвига корабля за кадр для обратной совместимости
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

        public void Update(double dt)
        {
            Update(dt, null);
        }

        // Обновление фона, инерции крена и искр двигателей
        public void Update(double dt, Player player)
        {
            float fdt = (float)dt;
            _animTime += fdt;

            float vh = (float)GameConfig.VirtualHeight;
            if (vh <= 0) vh = 640f;
            _background.Update(fdt, (float)GameConfig.VirtualWidth, vh);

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

            float activeThrust = Math.Max(_thrustY, _arrivalThrustBoost);
            float spawnInterval = activeThrust > 0.25f ? 0.022f : 0.055f;
            _sparkSpawnTimer += fdt;
            if (_sparkSpawnTimer >= spawnInterval)
            {
                _sparkSpawnTimer = 0f;

                float nozzleNormX = _spawnLeftNext ? 0.394f : 0.602f;
                _spawnLeftNext = !_spawnLeftNext;

                float hoverY = GetIdleHoverY();
                float nozzleX = (float)(player.X + player.Width * nozzleNormX);
                float nozzleY = (float)(player.Y + hoverY + player.Height * 0.96);
                float boost = 1f + Math.Max(-0.3f, activeThrust * 0.55f);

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

        private float GetIdleHoverY()
        {
            float idleWeight = 1f - Math.Min(1f, Math.Abs(_tiltX) * 0.8f + Math.Abs(_thrustY) * 0.5f);
            return (float)Math.Sin(_animTime * 2.4f) * 2.8f * idleWeight;
        }

        // Отрисовка кадра: космос + искры + корабль игрока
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

            _background.Draw(canvas, (float)GameConfig.VirtualWidth, virtualHeight);
            DrawEngineSparks(canvas);

            if (player != null && player.IsAlive)
            {
                DrawPlayerShip(canvas, player);
            }

            canvas.Restore();
        }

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

            canvas.Translate(cx, cy);
            canvas.RotateDegrees(_tiltX * 6.5f + idleRoll);
            canvas.Scale(1f - Math.Abs(_tiltX) * 0.055f, 1f);
            canvas.Translate(-cx, -cy);

            float nozzleY = py + ph * 0.94f;
            float leftNozzleX = px + pw * 0.394f;
            float rightNozzleX = px + pw * 0.602f;

            float flicker = 1f + 0.13f * (float)Math.Sin(_animTime * 34f)
                               + 0.07f * (float)Math.Sin(_animTime * 53f);
            float totalThrust = _thrustY + _arrivalThrustBoost;
            float thrustScale = (1f + totalThrust * 0.45f) * flicker;
            if (thrustScale < 0.55f) thrustScale = 0.55f;

            DrawEngineFlame(canvas, leftNozzleX, nozzleY, pw * 0.065f, ph * 0.50f * thrustScale, 0f);
            DrawEngineFlame(canvas, rightNozzleX, nozzleY, pw * 0.065f, ph * 0.50f * thrustScale, 1.3f);

            DrawRcsThrusters(canvas, px, py, pw, ph);

            if (_shipBitmap != null)
            {
                var shipRect = new SKRect(px, py, px + pw, py + ph);
                canvas.DrawBitmap(_shipBitmap, shipRect, _shipPaint);
            }

            DrawCockpitAndGrilleGlow(canvas, px, py, pw, ph);

            canvas.Restore();
        }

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

        private void DrawEngineFlame(SKCanvas canvas, float cx, float topY, float halfWidth, float length, float phaseOffset)
        {
            float jitterX = (float)Math.Sin(_animTime * 42f + phaseOffset) * 0.6f;

            _glowPaint.Color = new SKColor(0, 150, 255, 115);
            canvas.DrawOval(cx, topY + length * 0.34f, halfWidth * 1.45f, length * 0.46f, _glowPaint);

            _flameOuterPaint.Color = new SKColor(0, 215, 255, 225);
            _flamePath.Reset();
            _flamePath.MoveTo(cx - halfWidth, topY);
            _flamePath.QuadTo(cx - halfWidth * 0.75f, topY + length * 0.55f, cx + jitterX, topY + length);
            _flamePath.QuadTo(cx + halfWidth * 0.75f, topY + length * 0.55f, cx + halfWidth, topY);
            _flamePath.Close();
            canvas.DrawPath(_flamePath, _flameOuterPaint);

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
