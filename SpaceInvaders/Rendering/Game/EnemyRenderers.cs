using System;
using SkiaSharp;
using SpaceInvaders.Models;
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
            var scout = enemy as ScoutEnemy;
            float x = (float)enemy.X;
            float y = (float)enemy.Y;
            float w = (float)enemy.Width;
            float h = (float)enemy.Height;
            float cx = x + w * 0.5f;
            float cy = y + h * 0.5f;

            canvas.Save();
            EnemyKickTransform.ApplyMatrix(canvas, enemy, cx, cy);
            if (scout != null && Math.Abs(scout.RotationAngle) > 0.1)
            {
                canvas.Translate(cx, cy);
                canvas.RotateDegrees((float)scout.RotationAngle);
                canvas.Translate(-cx, -cy);
            }

            if (_bitmap != null)
            {
                palette.ShipPaint.ColorFilter = enemy.HitFlashTimer > 0 ? palette.HitFlashFilter : null;
                canvas.DrawBitmap(_bitmap, new SKRect(x, y, x + w, y + h), palette.ShipPaint);
                palette.ShipPaint.ColorFilter = null;
                DrawLeaderInsignia(canvas, scout, x, y, w, h, cx, animTime, palette);
                DrawPreFireGlow(canvas, scout, cx, y + h * 0.92f, palette);
                canvas.Restore();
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

            palette.StrokePaint.Color = scout != null && scout.IsSquadLeader
                ? new SKColor(255, 200, 65)
                : new SKColor(125, 211, 252);
            palette.StrokePaint.StrokeWidth = 1.4f;
            canvas.DrawPath(shape, palette.StrokePaint);

            palette.FxPaint.Color = new SKColor(255, 120, 60);
            canvas.DrawOval(cx, y + h * 0.45f, w * 0.14f, h * 0.16f, palette.FxPaint);

            DrawLeaderInsignia(canvas, scout, x, y, w, h, cx, animTime, palette);
            DrawPreFireGlow(canvas, scout, cx, y + h * 0.92f, palette);
            canvas.Restore();
        }

        private static void DrawLeaderInsignia(SKCanvas canvas, ScoutEnemy scout, float x, float y, float w, float h, float cx, float animTime, RenderPalette palette)
        {
            if (scout == null || !scout.IsSquadLeader)
            {
                return;
            }

            float pulse = 0.80f + 0.20f * (float)Math.Sin(animTime * 5.5f);
            byte haloAlpha = (byte)(85 * pulse);
            byte coreAlpha = (byte)(235 * pulse);

            // Золотые маячки на крыльях (без тяжёлого blur GlowPaint) и шеврон Командира звена
            float leftBeaconX = x + w * 0.14f;
            float rightBeaconX = x + w * 0.86f;
            float beaconY = y + h * 0.34f;

            palette.FxPaint.Color = new SKColor(255, 195, 55, haloAlpha);
            canvas.DrawCircle(leftBeaconX, beaconY, 3.2f, palette.FxPaint);
            canvas.DrawCircle(rightBeaconX, beaconY, 3.2f, palette.FxPaint);

            palette.FxPaint.Color = new SKColor(255, 226, 120, coreAlpha);
            canvas.DrawCircle(leftBeaconX, beaconY, 1.5f, palette.FxPaint);
            canvas.DrawCircle(rightBeaconX, beaconY, 1.5f, palette.FxPaint);

            var chevron = palette.ShapePath;
            chevron.Reset();
            chevron.MoveTo(cx - 5.5f, y - 3.5f);
            chevron.LineTo(cx, y - 8.0f);
            chevron.LineTo(cx + 5.5f, y - 3.5f);
            palette.StrokePaint.Color = new SKColor(255, 210, 75, 240);
            palette.StrokePaint.StrokeWidth = 1.8f;
            canvas.DrawPath(chevron, palette.StrokePaint);
        }

        private static void DrawPreFireGlow(SKCanvas canvas, ScoutEnemy scout, float muzzleX, float muzzleY, RenderPalette palette)
        {
            if (scout == null || scout.PreFireTimer <= 0)
            {
                return;
            }

            float p = 1f - Math.Min(1f, (float)(scout.PreFireTimer / EnemyAiCoordinator.ScoutPreFireSeconds));
            float radius = 4.2f + 3.8f * p;
            palette.GlowPaint.Color = new SKColor(255, 180, 65, (byte)(185 + 65 * p));
            canvas.DrawCircle(muzzleX, muzzleY, radius, palette.GlowPaint);

            palette.FxPaint.Color = new SKColor(255, 248, 220, 240);
            canvas.DrawCircle(muzzleX, muzzleY, 2.2f + 1.4f * p, palette.FxPaint);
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
            float bottomY = GameConfig.VirtualHeight > 0 ? (float)GameConfig.VirtualHeight : 640f;
            float dx = tx - cx;
            float dy = Math.Max(40f, ty - cy);
            float t = Math.Max(1f, (bottomY - cy) / dy);
            float endX = cx + dx * t;

            if (diver.LeadLocked)
            {
                // Фаза фиксации (0.35 с до тарана): сплошной яркий красный луч до самого низа экрана
                palette.GlowPaint.Color = new SKColor(255, 70, 70, 210);
                canvas.DrawCircle(cx, cy, 6.5f, palette.GlowPaint);

                palette.StrokePaint.Color = new SKColor(255, 65, 65, 240);
                palette.StrokePaint.StrokeWidth = 2.4f;
                palette.StrokePaint.PathEffect = null;
                canvas.DrawLine(cx, cy, endX, bottomY, palette.StrokePaint);

                palette.StrokePaint.Color = new SKColor(255, 95, 95, 240);
                palette.StrokePaint.StrokeWidth = 2.0f;
                canvas.DrawCircle(tx, ty, 10.5f, palette.StrokePaint);
            }
            else
            {
                // Фаза наведения с упреждением: тонкий жёлтый пунктир до низа экрана
                float blink = 0.55f + 0.45f * (float)Math.Abs(Math.Sin(animTime * 16f));
                palette.StrokePaint.Color = new SKColor(255, 200, 60, (byte)(185 * blink));
                palette.StrokePaint.StrokeWidth = 1.6f;
                palette.StrokePaint.PathEffect = palette.GetDiverTelegraphDash(animTime);
                canvas.DrawLine(cx, cy, endX, bottomY, palette.StrokePaint);
                canvas.DrawCircle(tx, ty, 9.5f, palette.StrokePaint);
                palette.StrokePaint.PathEffect = null;
            }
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

    // Отрисовщик грузового корабля конвоя (изумрудно-золотой корпус, светящиеся контейнеры и полоска прочности)
    public class ConvoyCargoRenderer : IEnemyRenderer
    {
        public void Draw(SKCanvas canvas, EnemyBase enemy, TutorialDirector director, RenderPalette palette, float animTime)
        {
            float x = (float)enemy.X;
            float y = (float)enemy.Y;
            float w = (float)enemy.Width;
            float h = (float)enemy.Height;
            float cx = x + w * 0.5f;
            float cy = y + h * 0.5f;
            float pulse = 0.7f + 0.3f * (float)Math.Sin(animTime * 6.0f);

            canvas.Save();
            EnemyKickTransform.ApplyMatrix(canvas, enemy, cx, cy);

            // Мягкое золотистое свечение вокруг груза
            palette.FxPaint.Color = new SKColor(245, 183, 0, (byte)(40 + 25 * pulse));
            canvas.DrawOval(cx, cy, w * 0.58f, h * 0.58f, palette.FxPaint);

            // Шестиугольный бронированный корпус
            var shape = palette.ShapePath;
            shape.Reset();
            shape.MoveTo(x + w * 0.14f, y);
            shape.LineTo(x + w * 0.86f, y);
            shape.LineTo(x + w, cy);
            shape.LineTo(x + w * 0.86f, y + h);
            shape.LineTo(x + w * 0.14f, y + h);
            shape.LineTo(x, cy);
            shape.Close();

            palette.FxPaint.Color = enemy.HitFlashTimer > 0
                ? SKColors.White
                : new SKColor(22, 78, 62);
            canvas.DrawPath(shape, palette.FxPaint);

            palette.StrokePaint.Color = new SKColor(52, 211, 153);
            palette.StrokePaint.StrokeWidth = 1.8f;
            canvas.DrawPath(shape, palette.StrokePaint);

            // Три золотые энерго-капсулы с жетонами на борту
            float podW = w * 0.16f;
            float podH = h * 0.44f;
            float podY = cy - podH * 0.5f;
            palette.FxPaint.Color = new SKColor(250, 204, 21, (byte)(210 + 45 * pulse));
            canvas.DrawRoundRect(x + w * 0.22f, podY, podW, podH, 2.2f, 2.2f, palette.FxPaint);
            canvas.DrawRoundRect(cx - podW * 0.5f, podY, podW, podH, 2.2f, 2.2f, palette.FxPaint);
            canvas.DrawRoundRect(x + w * 0.78f - podW, podY, podW, podH, 2.2f, 2.2f, palette.FxPaint);

            // Полоска прочности над конвоем
            float ratio = enemy.MaxHp > 0 ? Math.Max(0f, Math.Min(1f, (float)(enemy.Hp / enemy.MaxHp))) : 1f;
            float barW = w * 0.82f;
            float barX = cx - barW * 0.5f;
            float barY = y - 7f;
            palette.FxPaint.Color = new SKColor(15, 23, 42, 210);
            canvas.DrawRect(barX, barY, barW, 3.2f, palette.FxPaint);
            palette.FxPaint.Color = new SKColor(250, 204, 21, 240);
            canvas.DrawRect(barX, barY, barW * ratio, 3.2f, palette.FxPaint);

            canvas.Restore();
        }
    }
}
