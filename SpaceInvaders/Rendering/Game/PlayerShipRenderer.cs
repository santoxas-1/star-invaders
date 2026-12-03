using System;
using SkiaSharp;
using SpaceInvaders.Models;
using SpaceInvaders.Services;

namespace SpaceInvaders.Rendering.Game
{
    // Отрисовщик корабля игрока, двигателей, искр, щита и подсказки перетаскивания
    public class PlayerShipRenderer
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

        private readonly EngineSpark[] _sparks = new EngineSpark[20];
        private readonly Random _rng = new Random(42);
        private SKBitmap _shipBitmap;
        private int _nextSparkIndex;
        private float _sparkSpawnTimer;
        private bool _spawnLeftNext = true;

        private float _targetTiltX;
        private float _tiltX;
        private float _targetThrustY;
        private float _thrustY;
        private float _arrivalThrustBoost;
        private float _dragHintAlpha;
        private float _dragHintStartTime = -1f;

        public PlayerShipRenderer(string shipResourceName)
        {
            SetShipSprite(shipResourceName);
        }

        public void SetShipSprite(string shipResourceName)
        {
            _shipBitmap = SpriteCache.Shared.Get(shipResourceName);
        }

        public void SetArrivalThrustBoost(float thrustBoost)
        {
            _arrivalThrustBoost = thrustBoost;
        }

        public void NotifyPhysics(float vx, float vy, float maxSpeed, bool isCoasting)
        {
            float refSpeed = maxSpeed > 20f ? maxSpeed : 240f;
            float tiltSource = isCoasting ? -vx * 0.45f : vx;
            _targetTiltX = ClampUnit(tiltSource / (refSpeed * 0.55f));
            _targetThrustY = ClampUnit(-vy / (refSpeed * 0.65f));
        }

        public void NotifyMove(float stepDx, float stepDy)
        {
            _targetTiltX = ClampUnit(stepDx / 4.2f);
            _targetThrustY = ClampUnit(-stepDy / 4.5f);
        }

        public void Update(float fdt, float animTime, Player player)
        {
            float smooth = Math.Min(1f, fdt * 12f);
            _tiltX += (_targetTiltX - _tiltX) * smooth;
            _thrustY += (_targetThrustY - _thrustY) * smooth;

            float decay = Math.Max(0f, 1f - fdt * 5.0f);
            _targetTiltX *= decay;
            _targetThrustY *= decay;

            UpdateEngineSparks(fdt, animTime, player);
        }

        public void DrawSparks(SKCanvas canvas, RenderPalette palette)
        {
            for (int i = 0; i < _sparks.Length; i++)
            {
                var spark = _sparks[i];
                if (spark.Life <= 0f || spark.MaxLife <= 0f) continue;

                float ratio = spark.Life / spark.MaxLife;
                palette.SparkPaint.Color = new SKColor(60, 225, 255, (byte)(180 * ratio));
                canvas.DrawCircle(spark.X, spark.Y, spark.Size * ratio, palette.SparkPaint);
            }
        }

        public void DrawShipAndHint(
            SKCanvas canvas,
            Player player,
            TutorialDirector director,
            RenderPalette palette,
            float animTime,
            int countdownDigit,
            bool isPausedDimmed)
        {
            if (player == null || !player.IsAlive) return;

            DrawShip(canvas, player, director, palette, animTime);

            bool showHint = director != null && director.ShowFlightDragHint && !isPausedDimmed && countdownDigit <= 0;
            if (showHint)
            {
                if (_dragHintStartTime < 0f) _dragHintStartTime = animTime;
                _dragHintAlpha = Math.Min(1f, _dragHintAlpha + 0.06f);
            }
            else
            {
                _dragHintAlpha = Math.Max(0f, _dragHintAlpha - 0.12f);
                if (_dragHintAlpha <= 0f) _dragHintStartTime = -1f;
            }

            if (_dragHintAlpha > 0.01f)
            {
                DrawFlightDragHint(canvas, player, _dragHintAlpha, animTime, palette);
            }
        }

        private void UpdateEngineSparks(float fdt, float animTime, Player player)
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

            if (player == null || !player.IsAlive || player.WeaponsFried) return;

            float activeThrust = Math.Max(_thrustY, _arrivalThrustBoost);
            float spawnInterval = activeThrust > 0.25f ? 0.022f : 0.055f;
            _sparkSpawnTimer += fdt;
            if (_sparkSpawnTimer < spawnInterval) return;

            _sparkSpawnTimer = 0f;
            float nozzleNormX = _spawnLeftNext ? 0.394f : 0.602f;
            _spawnLeftNext = !_spawnLeftNext;

            float hoverY = GetIdleHoverY(animTime);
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

        private void DrawShip(SKCanvas canvas, Player player, TutorialDirector director, RenderPalette palette, float animTime)
        {
            float recoilY = director != null ? director.World.Feel.PlayerRecoilY : 0f;
            float px = (float)player.X;
            float py = (float)player.Y + GetIdleHoverY(animTime) + recoilY;
            float pw = (float)player.Width;
            float ph = (float)player.Height;
            float cx = px + pw * 0.5f;
            float cy = py + ph * 0.5f;

            if (player.WeaponsFried)
            {
                px += (float)(Math.Sin(animTime * 68f) * 1.8);
                py += (float)(Math.Cos(animTime * 54f) * 1.2);
                cx = px + pw * 0.5f;
                cy = py + ph * 0.5f;
            }

            float idleWeight = 1f - Math.Min(1f, Math.Abs(_tiltX) + Math.Abs(_thrustY));
            float idleRoll = (float)Math.Sin(animTime * 1.7f) * 1.4f * idleWeight;

            canvas.Save();
            canvas.Translate(cx, cy);
            canvas.RotateDegrees(_tiltX * 6.5f + idleRoll);
            canvas.Scale(1f - Math.Abs(_tiltX) * 0.055f, 1f);
            canvas.Translate(-cx, -cy);

            if (!player.WeaponsFried)
            {
                float nozzleY = py + ph * 0.94f;
                float flicker = 1f + 0.13f * (float)Math.Sin(animTime * 34f) + 0.07f * (float)Math.Sin(animTime * 53f);
                float thrustScale = Math.Max(0.55f, (1f + (_thrustY + _arrivalThrustBoost) * 0.45f) * flicker);

                DrawEngineFlame(canvas, px + pw * 0.394f, nozzleY, pw * 0.065f, ph * 0.50f * thrustScale, 0f, animTime, palette);
                DrawEngineFlame(canvas, px + pw * 0.602f, nozzleY, pw * 0.065f, ph * 0.50f * thrustScale, 1.3f, animTime, palette);
                DrawRcsThrusters(canvas, px, py, pw, ph, animTime, palette);
            }

            if (director != null && director.MuzzleFlashTimer > 0 && !player.WeaponsFried)
            {
                float flashAlpha = (float)(director.MuzzleFlashTimer / 0.05);
                palette.GlowPaint.Color = new SKColor(145, 245, 255, (byte)(210 * flashAlpha));
                if (director.IsTutorial || GameConfig.UseVanguardInEndlessForTests)
                {
                    canvas.DrawCircle(px + pw * 0.21f, py + ph * 0.12f, 4.8f, palette.GlowPaint);
                    canvas.DrawCircle(px + pw * 0.79f, py + ph * 0.12f, 4.8f, palette.GlowPaint);
                }
                else
                {
                    canvas.DrawCircle(px + pw * 0.50f, py + 2f, 5.2f, palette.GlowPaint);
                }
            }

            if (_shipBitmap != null)
            {
                if (player.HullHitTimer > 0 && ((int)(animTime * 28f) % 2 == 0))
                {
                    palette.ShipPaint.ColorFilter = palette.HitFlashFilter;
                }
                canvas.DrawBitmap(_shipBitmap, new SKRect(px, py, px + pw, py + ph), palette.ShipPaint);
                palette.ShipPaint.ColorFilter = null;
            }

            DrawCockpitAndGrilleGlow(canvas, px, py, pw, ph, animTime, palette);

            if (player.ShieldHitTimer > 0 || player.ShieldReadyPulseTimer > 0)
            {
                float t = player.ShieldHitTimer > 0
                    ? (float)(player.ShieldHitTimer / 0.35)
                    : (float)(player.ShieldReadyPulseTimer / 0.45);
                palette.FxPaint.Color = new SKColor(56, 189, 248, (byte)(65 * t));
                canvas.DrawOval(cx, cy, pw * 0.62f, ph * 0.68f, palette.FxPaint);

                palette.StrokePaint.Color = new SKColor(125, 235, 255, (byte)(220 * t));
                palette.StrokePaint.StrokeWidth = 1.8f;
                canvas.DrawOval(cx, cy, pw * 0.62f, ph * 0.68f, palette.StrokePaint);
            }

            canvas.Restore();
        }

        private float GetIdleHoverY(float animTime)
        {
            float idleWeight = 1f - Math.Min(1f, Math.Abs(_tiltX) * 0.8f + Math.Abs(_thrustY) * 0.5f);
            return (float)Math.Sin(animTime * 2.4f) * 2.8f * idleWeight;
        }

        private void DrawRcsThrusters(SKCanvas canvas, float px, float py, float pw, float ph, float animTime, RenderPalette palette)
        {
            float absTilt = Math.Abs(_tiltX);
            if (absTilt < 0.06f) return;

            float strength = Math.Min(1f, (absTilt - 0.06f) / 0.45f);
            float jitter = 0.85f + 0.25f * (float)Math.Sin(animTime * 50f);
            float jetLen = pw * 0.221f * strength * jitter;
            byte alpha = (byte)(215 * strength);

            bool fireLeft = _tiltX > 0f;
            float dir = fireLeft ? -1f : 1f;
            DrawSidePuff(canvas, px + pw * (fireLeft ? 0.405f : 0.595f), py + ph * 0.27f, dir, jetLen * 0.9f, alpha, palette);
            DrawSidePuff(canvas, px + pw * (fireLeft ? 0.01f : 0.99f), py + ph * 0.80f, dir, jetLen, alpha, palette);
        }

        private static void DrawSidePuff(SKCanvas canvas, float startX, float startY, float dir, float length, byte alpha, RenderPalette palette)
        {
            palette.GlowPaint.Color = new SKColor(60, 220, 255, (byte)(alpha * 0.65f));
            canvas.DrawOval(startX + dir * length * 0.42f, startY, length * 0.55f, 2.38f, palette.GlowPaint);

            var path = palette.FlamePath;
            palette.FlameOuterPaint.Color = new SKColor(0, 220, 255, (byte)(alpha * 0.85f));
            path.Reset();
            path.MoveTo(startX, startY - 1.78f);
            path.LineTo(startX + dir * length, startY);
            path.LineTo(startX, startY + 1.78f);
            path.Close();
            canvas.DrawPath(path, palette.FlameOuterPaint);

            palette.FlameCorePaint.Color = new SKColor(235, 252, 255, alpha);
            path.Reset();
            path.MoveTo(startX, startY - 0.94f);
            path.LineTo(startX + dir * length * 0.6f, startY);
            path.LineTo(startX, startY + 0.94f);
            path.Close();
            canvas.DrawPath(path, palette.FlameCorePaint);
        }

        private static void DrawCockpitAndGrilleGlow(SKCanvas canvas, float px, float py, float pw, float ph, float animTime, RenderPalette palette)
        {
            float pulse = 0.5f + 0.5f * (float)Math.Sin(animTime * 3.2f);
            palette.GlowPaint.Color = new SKColor(135, 225, 255, (byte)(16 + 24 * pulse));
            canvas.DrawOval(px + pw * 0.50f, py + ph * 0.28f, pw * 0.040f, ph * 0.082f, palette.GlowPaint);

            palette.GlowPaint.Color = new SKColor(255, 140, 20, (byte)(20 + 30 * (1f - pulse)));
            canvas.DrawOval(px + pw * 0.408f, py + ph * 0.582f, pw * 0.024f, ph * 0.052f, palette.GlowPaint);
            canvas.DrawOval(px + pw * 0.589f, py + ph * 0.582f, pw * 0.024f, ph * 0.052f, palette.GlowPaint);
        }

        private static void DrawEngineFlame(SKCanvas canvas, float cx, float topY, float halfWidth, float length, float phaseOffset, float animTime, RenderPalette palette)
        {
            float jitterX = (float)Math.Sin(animTime * 42f + phaseOffset) * 0.6f;

            palette.GlowPaint.Color = new SKColor(0, 150, 255, 115);
            canvas.DrawOval(cx, topY + length * 0.34f, halfWidth * 1.45f, length * 0.46f, palette.GlowPaint);

            var path = palette.FlamePath;
            palette.FlameOuterPaint.Color = new SKColor(0, 215, 255, 225);
            path.Reset();
            path.MoveTo(cx - halfWidth, topY);
            path.QuadTo(cx - halfWidth * 0.75f, topY + length * 0.55f, cx + jitterX, topY + length);
            path.QuadTo(cx + halfWidth * 0.75f, topY + length * 0.55f, cx + halfWidth, topY);
            path.Close();
            canvas.DrawPath(path, palette.FlameOuterPaint);

            float coreLength = length * 0.52f;
            float coreHalfW = halfWidth * 0.56f;
            palette.FlameCorePaint.Color = new SKColor(225, 255, 255, 240);
            path.Reset();
            path.MoveTo(cx - coreHalfW, topY);
            path.QuadTo(cx - coreHalfW * 0.5f, topY + coreLength * 0.5f, cx + jitterX * 0.4f, topY + coreLength);
            path.QuadTo(cx + coreHalfW * 0.5f, topY + coreLength * 0.5f, cx + coreHalfW, topY);
            path.Close();
            canvas.DrawPath(path, palette.FlameCorePaint);
        }

        private void DrawFlightDragHint(SKCanvas canvas, Player player, float alpha, float animTime, RenderPalette palette)
        {
            float anchorX = (float)(player.X + player.Width * 0.5);
            float anchorY = (float)(player.Y - 48.0);

            const float rangeX = 34f;
            const float rangeY = 22f;
            float elapsed = _dragHintStartTime >= 0f ? Math.Max(0f, animTime - _dragHintStartTime) : 0f;
            float cycle = elapsed % 3.2f;
            bool isHoriz = cycle < 1.6f;

            float ox = isHoriz ? (float)Math.Sin((cycle / 1.6f) * Math.PI * 2.0) * rangeX : 0f;
            float oy = !isHoriz ? -(float)Math.Sin(((cycle - 1.6f) / 1.6f) * Math.PI * 2.0) * rangeY : 0f;

            byte hAlpha = (byte)((isHoriz ? 185 : 85) * alpha);
            byte vAlpha = (byte)((!isHoriz ? 185 : 85) * alpha);

            palette.StrokePaint.StrokeWidth = 1.6f;
            palette.StrokePaint.StrokeCap = SKStrokeCap.Round;

            palette.StrokePaint.Color = new SKColor(125, 220, 255, hAlpha);
            canvas.DrawLine(anchorX - rangeX - 6f, anchorY, anchorX + rangeX + 6f, anchorY, palette.StrokePaint);
            DrawArrowTip(canvas, anchorX - rangeX - 8f, anchorY, -1f, 0f, palette.StrokePaint.Color, palette);
            DrawArrowTip(canvas, anchorX + rangeX + 8f, anchorY, 1f, 0f, palette.StrokePaint.Color, palette);

            palette.StrokePaint.Color = new SKColor(125, 220, 255, vAlpha);
            canvas.DrawLine(anchorX, anchorY - rangeY - 6f, anchorX, anchorY + rangeY + 6f, palette.StrokePaint);
            DrawArrowTip(canvas, anchorX, anchorY - rangeY - 8f, 0f, -1f, palette.StrokePaint.Color, palette);
            DrawArrowTip(canvas, anchorX, anchorY + rangeY + 8f, 0f, 1f, palette.StrokePaint.Color, palette);

            float tipX = anchorX + ox;
            float tipY = anchorY + oy;
            float ripple = 0.65f + 0.35f * (float)Math.Sin(elapsed * 6.0f);

            palette.GlowPaint.Color = new SKColor(56, 205, 255, (byte)(145 * ripple * alpha));
            canvas.DrawCircle(tipX, tipY, 11f, palette.GlowPaint);

            palette.StrokePaint.Color = new SKColor(165, 240, 255, (byte)(185 * alpha));
            palette.StrokePaint.StrokeWidth = 1.4f;
            canvas.DrawCircle(tipX, tipY, 6.2f + 2.2f * ripple, palette.StrokePaint);

            canvas.Save();
            canvas.Translate(tipX, tipY);
            canvas.RotateDegrees(-12f);

            var shape = palette.ShapePath;
            shape.Reset();
            shape.MoveTo(-3.0f, 1.5f);
            shape.QuadTo(0f, -2.5f, 3.0f, 1.5f);
            shape.LineTo(3.0f, 12.0f);
            shape.QuadTo(6.0f, 9.8f, 8.6f, 12.2f);
            shape.LineTo(8.6f, 14.5f);
            shape.QuadTo(11.4f, 11.4f, 14.0f, 13.8f);
            shape.LineTo(14.0f, 20.5f);
            shape.QuadTo(13.5f, 26.0f, 9.5f, 29.0f);
            shape.LineTo(-1.8f, 29.0f);
            shape.LineTo(-8.8f, 20.5f);
            shape.QuadTo(-10.8f, 17.2f, -7.8f, 15.2f);
            shape.QuadTo(-5.2f, 14.5f, -3.0f, 17.5f);
            shape.Close();

            palette.FxPaint.Color = new SKColor(240, 248, 255, (byte)(240 * alpha));
            canvas.DrawPath(shape, palette.FxPaint);

            palette.StrokePaint.Color = new SKColor(14, 28, 48, (byte)(235 * alpha));
            palette.StrokePaint.StrokeWidth = 1.6f;
            canvas.DrawPath(shape, palette.StrokePaint);

            canvas.Restore();
            palette.StrokePaint.StrokeCap = SKStrokeCap.Butt;
        }

        private static void DrawArrowTip(SKCanvas canvas, float tipX, float tipY, float dirX, float dirY, SKColor color, RenderPalette palette)
        {
            const float size = 4.5f;
            float perpX = -dirY * size;
            float perpY = dirX * size;
            float backX = tipX - dirX * size;
            float backY = tipY - dirY * size;

            palette.StrokePaint.Color = color;
            palette.StrokePaint.StrokeWidth = 1.6f;
            canvas.DrawLine(backX + perpX, backY + perpY, tipX, tipY, palette.StrokePaint);
            canvas.DrawLine(backX - perpX, backY - perpY, tipX, tipY, palette.StrokePaint);
        }

        private static float ClampUnit(float val)
        {
            if (val > 1f) return 1f;
            if (val < -1f) return -1f;
            return val;
        }
    }
}
