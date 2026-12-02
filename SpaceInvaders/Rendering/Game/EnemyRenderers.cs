using System;
using SkiaSharp;
using SpaceInvaders.Models.Enemies;
using SpaceInvaders.Services;

namespace SpaceInvaders.Rendering.Game
{
    internal static class EnemyKickTransform
    {
        private const float MaxKickSeconds = 0.11f;

        public static void ApplyMatrix(SKCanvas canvas, EnemyBase enemy, float cx, float cy)
        {
            if (enemy == null || enemy.HitKickTimer <= 0)
            {
                return;
            }

            float k = Math.Min(1f, (float)enemy.HitKickTimer / MaxKickSeconds);
            canvas.Translate(0f, -3f * k);
            canvas.Translate(cx, cy);
            canvas.Scale(1f + 0.08f * k, 1f - 0.08f * k);
            canvas.Translate(-cx, -cy);
        }

        public static bool ApplyIfActive(SKCanvas canvas, EnemyBase enemy, float cx, float cy)
        {
            if (enemy == null || enemy.HitKickTimer <= 0)
            {
                return false;
            }

            canvas.Save();
            ApplyMatrix(canvas, enemy, cx, cy);
            return true;
        }
    }

    // Отрисовщик дрона-разведчика
    public class ScoutRenderer : IEnemyRenderer
    {
        private readonly SKBitmap _bitmap = SpriteCache.Shared.Get("SpaceInvaders.Resources.Images.enemy_scout.png");

        public void Draw(SKCanvas canvas, EnemyBase enemy, TutorialDirector director, RenderPalette palette, float animTime)
        {
            float x = (float)enemy.X;
            float y = (float)enemy.Y;
            float w = (float)enemy.Width;
            float h = (float)enemy.Height;
            float cx = x + w * 0.5f;
            float cy = y + h * 0.5f;

            bool kicked = EnemyKickTransform.ApplyIfActive(canvas, enemy, cx, cy);

            if (_bitmap != null)
            {
                palette.ShipPaint.ColorFilter = enemy.HitFlashTimer > 0 ? palette.HitFlashFilter : null;
                canvas.DrawBitmap(_bitmap, new SKRect(x, y, x + w, y + h), palette.ShipPaint);
                palette.ShipPaint.ColorFilter = null;
                if (kicked) canvas.Restore();
                return;
            }

            var shape = palette.ShapePath;
            shape.Reset();
            shape.MoveTo(cx, y + h);
            shape.LineTo(x, y + h * 0.30f);
            shape.LineTo(x + w * 0.28f, y);
            shape.LineTo(x + w * 0.72f, y);
            shape.LineTo(x + w, y + h * 0.30f);
            shape.Close();

            palette.FxPaint.Color = enemy.HitFlashTimer > 0 ? SKColors.White : new SKColor(72, 118, 165);
            canvas.DrawPath(shape, palette.FxPaint);

            palette.StrokePaint.Color = new SKColor(125, 211, 252);
            palette.StrokePaint.StrokeWidth = 1.4f;
            canvas.DrawPath(shape, palette.StrokePaint);

            palette.FxPaint.Color = new SKColor(255, 120, 60);
            canvas.DrawOval(cx, y + h * 0.45f, w * 0.14f, h * 0.16f, palette.FxPaint);

            if (kicked) canvas.Restore();
        }
    }

    // Отрисовщик пикирующего камикадзе вместе с телеграфом прицеливания
    public class DiverRenderer : IEnemyRenderer
    {
        private readonly SKBitmap _bitmap = SpriteCache.Shared.Get("SpaceInvaders.Resources.Images.enemy_diver.png");

        public void Draw(SKCanvas canvas, EnemyBase enemy, TutorialDirector director, RenderPalette palette, float animTime)
        {
            if (!(enemy is DiverEnemy diver)) return;

            if (diver.BehaviorState == EnemyBehaviorState.Telegraphing)
            {
                DrawTelegraph(canvas, diver, palette, animTime);
            }

            float x = (float)diver.X;
            float y = (float)diver.Y;
            float w = (float)diver.Width;
            float h = (float)diver.Height;
            float cx = x + w * 0.5f;
            float cy = y + h * 0.5f;

            canvas.Save();
            EnemyKickTransform.ApplyMatrix(canvas, diver, cx, cy);
            canvas.Translate(cx, cy);
            canvas.RotateDegrees((float)diver.RotationAngle);
            canvas.Translate(-cx, -cy);

            if (_bitmap != null)
            {
                palette.ShipPaint.ColorFilter = diver.HitFlashTimer > 0 ? palette.HitFlashFilter : null;
                canvas.DrawBitmap(_bitmap, new SKRect(x, y, x + w, y + h), palette.ShipPaint);
                palette.ShipPaint.ColorFilter = null;
                canvas.Restore();
                return;
            }

            var shape = palette.ShapePath;
            shape.Reset();
            shape.MoveTo(cx, y + h);
            shape.LineTo(x, y + h * 0.12f);
            shape.LineTo(cx, y + h * 0.28f);
            shape.LineTo(x + w, y + h * 0.12f);
            shape.Close();

            palette.FxPaint.Color = diver.HitFlashTimer > 0 ? SKColors.White : new SKColor(195, 58, 68);
            canvas.DrawPath(shape, palette.FxPaint);

            palette.StrokePaint.Color = new SKColor(255, 165, 90);
            palette.StrokePaint.StrokeWidth = 1.4f;
            canvas.DrawPath(shape, palette.StrokePaint);

            palette.FxPaint.Color = new SKColor(255, 225, 95);
            canvas.DrawCircle(cx, y + h * 0.48f, 3.2f, palette.FxPaint);

            canvas.Restore();
        }

        private static void DrawTelegraph(SKCanvas canvas, DiverEnemy diver, RenderPalette palette, float animTime)
        {
            double rad = diver.RotationAngle * Math.PI / 180.0;
            float cx = (float)(diver.X + diver.Width * 0.5 - Math.Sin(rad) * diver.Height * 0.44);
            float cy = (float)(diver.Y + diver.Height * 0.5 + Math.Cos(rad) * diver.Height * 0.44);
            float tx = (float)diver.TargetX;
            float ty = (float)diver.TargetY;
            float blink = 0.45f + 0.55f * (float)Math.Abs(Math.Sin(animTime * 18f));

            palette.StrokePaint.Color = new SKColor(248, 81, 73, (byte)(170 * blink));
            palette.StrokePaint.StrokeWidth = 1.6f;
            palette.StrokePaint.PathEffect = palette.GetDiverTelegraphDash(animTime);
            canvas.DrawLine(cx, cy, tx, ty, palette.StrokePaint);
            palette.StrokePaint.PathEffect = null;

            palette.StrokePaint.Color = new SKColor(255, 110, 90, (byte)(210 * blink));
            canvas.DrawCircle(tx, ty, 10f, palette.StrokePaint);
        }
    }

    // Отрисовщик тренировочного босса вместе с зарядкой орудий и перегрузкой ядра
    public class TutorialBossRenderer : IEnemyRenderer
    {
        private readonly SKBitmap _bitmap = SpriteCache.Shared.Get("SpaceInvaders.Resources.Images.boss_tutorial.png");

        public void Draw(SKCanvas canvas, EnemyBase enemy, TutorialDirector director, RenderPalette palette, float animTime)
        {
            if (!(enemy is TutorialBossEnemy boss)) return;

            float x = (float)boss.X;
            float y = (float)boss.Y;
            float w = (float)boss.Width;
            float h = (float)boss.Height;
            float cx = x + w * 0.5f;
            float cy = y + h * 0.5f;

            bool kicked = EnemyKickTransform.ApplyIfActive(canvas, boss, cx, cy);

            if (_bitmap != null)
            {
                palette.ShipPaint.ColorFilter = boss.HitFlashTimer > 0 ? palette.HitFlashFilter : null;
                canvas.DrawBitmap(_bitmap, new SKRect(x, y, x + w, y + h), palette.ShipPaint);
                palette.ShipPaint.ColorFilter = null;
            }
            else
            {
                DrawFallback(canvas, boss, x, y, w, h, cx, palette);
            }

            if (boss.ChargeProgress > 0)
            {
                float p = (float)boss.ChargeProgress;
                palette.GlowPaint.Color = new SKColor(255, 130, 50, (byte)(210 * p));
                canvas.DrawCircle(x + w * 0.08f, y + h * 0.72f, 4f + 5f * p, palette.GlowPaint);
                canvas.DrawCircle(x + w * 0.92f, y + h * 0.72f, 4f + 5f * p, palette.GlowPaint);
                if (boss.Phase >= 2)
                {
                    canvas.DrawCircle(cx, y + h * 0.85f, 4f + 6f * p, palette.GlowPaint);
                }
            }

            if (director.BossOverchargeProgress > 0)
            {
                float p = (float)director.BossOverchargeProgress;
                float coreY = y + h * 0.50f;
                palette.GlowPaint.Color = new SKColor(195, 75, 255, (byte)(220 * p));
                canvas.DrawCircle(cx, coreY, 12f + 24f * p, palette.GlowPaint);

                palette.StrokePaint.Color = new SKColor(255, 90, 140, (byte)(230 * p));
                palette.StrokePaint.StrokeWidth = 2.2f;
                canvas.DrawCircle(cx, coreY, 36f * (1f - p * 0.6f), palette.StrokePaint);

                palette.FxPaint.Color = new SKColor(255, 235, 255, 240);
                canvas.DrawCircle(cx, coreY, 5f + 9f * p, palette.FxPaint);
            }

            if (kicked) canvas.Restore();
        }

        private static void DrawFallback(SKCanvas canvas, TutorialBossEnemy boss, float x, float y, float w, float h, float cx, RenderPalette palette)
        {
            var shape = palette.ShapePath;
            shape.Reset();
            shape.MoveTo(cx, y + h);
            shape.LineTo(x + w * 0.28f, y + h * 0.72f);
            shape.LineTo(x, y + h * 0.46f);
            shape.LineTo(x + w * 0.10f, y + h * 0.10f);
            shape.LineTo(x + w * 0.34f, y);
            shape.LineTo(x + w * 0.66f, y);
            shape.LineTo(x + w * 0.90f, y + h * 0.10f);
            shape.LineTo(x + w, y + h * 0.46f);
            shape.LineTo(x + w * 0.72f, y + h * 0.72f);
            shape.Close();

            palette.FxPaint.Color = boss.HitFlashTimer > 0 ? new SKColor(255, 245, 245) : new SKColor(68, 48, 86);
            canvas.DrawPath(shape, palette.FxPaint);

            palette.StrokePaint.Color = new SKColor(248, 81, 73);
            palette.StrokePaint.StrokeWidth = 2.0f;
            canvas.DrawPath(shape, palette.StrokePaint);

            palette.FxPaint.Color = new SKColor(255, 110, 65);
            canvas.DrawRect(x + w * 0.16f, y + h * 0.32f, 6, 16, palette.FxPaint);
            canvas.DrawRect(x + w * 0.84f - 6, y + h * 0.32f, 6, 16, palette.FxPaint);

            palette.FxPaint.Color = new SKColor(255, 65, 115);
            canvas.DrawCircle(cx, y + h * 0.48f, 9f, palette.FxPaint);
        }
    }
}
