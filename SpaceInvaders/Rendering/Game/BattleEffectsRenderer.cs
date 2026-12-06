using System;
using SkiaSharp;
using SpaceInvaders.Models;
using SpaceInvaders.Services;

namespace SpaceInvaders.Rendering.Game
{
    // Отрисовщик снарядов, взрывов, ЭМИ-луча босса, искр попадания и всплывающих очков
    public class BattleEffectsRenderer
    {
        public void DrawBullets(SKCanvas canvas, TutorialDirector director, RenderPalette palette)
        {
            var bullets = director.Bullets;
            for (int i = 0; i < bullets.Count; i++)
            {
                var b = bullets[i];
                if (!b.IsActive) continue;

                float x = (float)b.X;
                float y = (float)b.Y;
                float w = (float)b.Width;
                float h = (float)b.Height;
                float cx = x + w * 0.5f;
                float cy = y + h * 0.5f;

                if (b.IsFromPlayer)
                {
                    palette.GlowPaint.Color = new SKColor(40, 220, 255, 165);
                    canvas.DrawOval(cx, cy, w * 1.45f, h * 0.65f, palette.GlowPaint);

                    palette.FxPaint.Color = new SKColor(56, 220, 255, 240);
                    canvas.DrawRoundRect(x, y, w, h, w * 0.5f, w * 0.5f, palette.FxPaint);

                    palette.FxPaint.Color = new SKColor(235, 252, 255, 255);
                    canvas.DrawRoundRect(x + w * 0.25f, y + 1.5f, w * 0.5f, h - 3f, 1f, 1f, palette.FxPaint);
                }
                else
                {
                    SKColor outer = b.Kind == BulletKind.BossPlasma
                        ? new SKColor(255, 70, 95, 220)
                        : new SKColor(255, 120, 45, 220);

                    palette.GlowPaint.Color = new SKColor(outer.Red, outer.Green, outer.Blue, 150);
                    canvas.DrawOval(cx, cy, w * 1.2f, h * 0.8f, palette.GlowPaint);

                    palette.FxPaint.Color = outer;
                    canvas.DrawRoundRect(x, y, w, h, w * 0.5f, w * 0.5f, palette.FxPaint);

                    palette.FxPaint.Color = new SKColor(255, 235, 175, 245);
                    canvas.DrawCircle(cx, cy, Math.Max(1.6f, w * 0.30f), palette.FxPaint);
                }
            }
        }

        public void DrawEmpBeam(SKCanvas canvas, TutorialDirector director, float vh, RenderPalette palette)
        {
            if (director.EmpBeamTimer <= 0) return;

            float ratio = (float)(director.EmpBeamTimer / 0.65);
            float cx = (float)director.EmpBeamX;
            float topY = (float)director.EmpBeamTopY;
            float beamW = 34f * ratio + 10f;

            palette.GlowPaint.Color = new SKColor(180, 75, 255, (byte)(200 * ratio));
            canvas.DrawRect(cx - beamW, topY, beamW * 2f, vh - topY, palette.GlowPaint);

            palette.FxPaint.Color = new SKColor(230, 150, 255, (byte)(220 * ratio));
            canvas.DrawRect(cx - beamW * 0.35f, topY, beamW * 0.7f, vh - topY, palette.FxPaint);
        }

        public void DrawExplosions(SKCanvas canvas, TutorialDirector director, RenderPalette palette)
        {
            var explosions = director.Explosions;
            for (int i = 0; i < explosions.Count; i++)
            {
                var exp = explosions[i];
                if (exp.IsFinished || exp.Duration <= 0) continue;

                float t = (float)(exp.Elapsed / exp.Duration);
                float cx = (float)(exp.X + exp.Width * 0.5);
                float cy = (float)(exp.Y + exp.Height * 0.5);
                float maxR = (float)(Math.Max(exp.Width, exp.Height) * 0.55);
                byte alpha = (byte)(220 * (1f - t));

                palette.GlowPaint.Color = new SKColor(255, 145, 50, alpha);
                canvas.DrawCircle(cx, cy, maxR * (0.35f + 0.75f * t), palette.GlowPaint);

                palette.FxPaint.Color = new SKColor(255, 225, 130, alpha);
                canvas.DrawCircle(cx, cy, maxR * 0.55f * (1f - t * 0.6f), palette.FxPaint);
            }
        }

        public void DrawHitSparks(SKCanvas canvas, TutorialDirector director, RenderPalette palette)
        {
            var sparks = director.World.Feel.HitSparks;
            for (int i = 0; i < sparks.Length; i++)
            {
                var spark = sparks[i];
                if (spark.Life <= 0f || spark.MaxLife <= 0f) continue;

                float ratio = spark.Life / spark.MaxLife;
                byte alpha = (byte)(235 * ratio);

                palette.GlowPaint.Color = new SKColor(spark.R, spark.G, spark.B, (byte)(145 * ratio));
                canvas.DrawCircle(spark.X, spark.Y, spark.Size * (1.2f + 0.4f * ratio), palette.GlowPaint);

                palette.SparkPaint.Color = new SKColor(spark.R, spark.G, spark.B, alpha);
                canvas.DrawCircle(spark.X, spark.Y, spark.Size * ratio, palette.SparkPaint);
            }
        }

        public void DrawScorePopups(SKCanvas canvas, TutorialDirector director, RenderPalette palette)
        {
            var popups = director.World.Feel.ScorePopups;
            for (int i = 0; i < popups.Length; i++)
            {
                var popup = popups[i];
                if (popup.Life <= 0f || popup.MaxLife <= 0f || popup.Points <= 0) continue;

                float progress = 1f - popup.Life / popup.MaxLife;
                float alphaFactor = progress > 0.65f ? Math.Max(0f, 1f - (progress - 0.65f) / 0.35f) : 1f;
                byte alpha = (byte)(245 * alphaFactor);
                float popScale = progress < 0.18f ? (1.28f - 0.28f * (progress / 0.18f)) : 1.0f;

                palette.TextPaint.TextSize = 11.5f * popScale;
                palette.TextPaint.Color = new SKColor(8, 14, 26, (byte)(alpha * 0.72f));
                string label = FormatPoints(popup.Points);
                canvas.DrawText(label, popup.X + 0.8f, popup.Y + 0.8f, palette.TextPaint);

                palette.TextPaint.Color = popup.Points >= 40
                    ? new SKColor(255, 224, 115, alpha)
                    : new SKColor(186, 230, 253, alpha);
                canvas.DrawText(label, popup.X, popup.Y, palette.TextPaint);
            }
        }

        public void DrawChainArcs(SKCanvas canvas, TutorialDirector director, RenderPalette palette)
        {
            var arcs = director?.World?.ChainArcs;
            if (arcs == null) return;

            var path = palette.ShapePath;
            for (int i = 0; i < arcs.Length; i++)
            {
                var arc = arcs[i];
                if (arc.Life <= 0f || arc.MaxLife <= 0f) continue;

                float alphaFactor = Math.Max(0f, Math.Min(1f, arc.Life / arc.MaxLife));
                float mx = (arc.X1 + arc.X2) * 0.5f;
                float my = (arc.Y1 + arc.Y2) * 0.5f;
                float dx = arc.X2 - arc.X1;
                float dy = arc.Y2 - arc.Y1;
                float len = (float)Math.Sqrt(dx * dx + dy * dy);
                float nx = len > 1f ? -dy / len : 0f;
                float ny = len > 1f ? dx / len : 0f;
                float jitter = (i % 2 == 0 ? 1f : -1f) * Math.Min(12f, len * 0.14f);

                path.Reset();
                path.MoveTo(arc.X1, arc.Y1);
                path.LineTo(mx + nx * jitter, my + ny * jitter);
                path.LineTo(arc.X2, arc.Y2);

                palette.StrokePaint.Color = new SKColor(56, 220, 255, (byte)(150 * alphaFactor));
                palette.StrokePaint.StrokeWidth = 4.2f;
                canvas.DrawPath(path, palette.StrokePaint);

                palette.StrokePaint.Color = new SKColor(230, 252, 255, (byte)(245 * alphaFactor));
                palette.StrokePaint.StrokeWidth = 1.6f;
                canvas.DrawPath(path, palette.StrokePaint);
            }
        }

        public void DrawLootDrops(SKCanvas canvas, TutorialDirector director, RenderPalette palette, float animTime)
        {
            var world = director?.World;
            if (world == null || world.ActiveLootCount <= 0) return;

            var drops = world.LootDrops;
            int count = world.ActiveLootCount;
            var path = palette.ShapePath;

            for (int i = 0; i < count; i++)
            {
                var drop = drops[i];
                if (!drop.Active) continue;

                SKColor outer;
                SKColor core;
                float baseR;
                switch (drop.Kind)
                {
                    case LootDropKind.Large:
                        outer = new SKColor(255, 196, 0);
                        core = new SKColor(255, 248, 179);
                        baseR = 6.4f;
                        break;
                    case LootDropKind.Medium:
                        outer = new SKColor(251, 176, 18);
                        core = new SKColor(254, 243, 150);
                        baseR = 5.4f;
                        break;
                    default:
                        outer = new SKColor(245, 183, 0);
                        core = new SKColor(254, 240, 138);
                        baseR = 4.6f;
                        break;
                }

                float pulse = 0.90f + 0.14f * (float)Math.Sin(animTime * 7.5f + drop.X * 0.12f);
                float r = baseR * pulse;

                // Растянутый кометный хвост за падающим жетоном (без аллокаций на кадр)
                float speed = (float)Math.Sqrt(drop.VX * drop.VX + drop.VY * drop.VY);
                if (speed > 8f)
                {
                    float dirX = drop.VX / speed;
                    float dirY = drop.VY / speed;
                    float nx = -dirY;
                    float ny = dirX;

                    float trailLen = Math.Min(36f, 14f + speed * 0.22f);
                    float tailFlicker = 0.94f + 0.06f * (float)Math.Sin(animTime * 11.0f + drop.X * 0.2f);
                    trailLen *= tailFlicker;

                    float baseHalfW = r * 0.78f;
                    float waistDist = trailLen * 0.42f;
                    float waistHalfW = baseHalfW * 0.28f;
                    float tipX = drop.X - dirX * trailLen;
                    float tipY = drop.Y - dirY * trailLen;

                    // 1. Мягкое внешнее свечение кометы
                    float haloHalfW = baseHalfW * 1.25f;
                    float haloLen = trailLen * 1.06f;
                    float haloTipX = drop.X - dirX * haloLen;
                    float haloTipY = drop.Y - dirY * haloLen;
                    float haloMidX = drop.X - dirX * (haloLen * 0.44f);
                    float haloMidY = drop.Y - dirY * (haloLen * 0.44f);
                    float haloMidW = haloHalfW * 0.34f;

                    path.Reset();
                    path.MoveTo(drop.X + nx * haloHalfW, drop.Y + ny * haloHalfW);
                    path.QuadTo(haloMidX + nx * haloMidW, haloMidY + ny * haloMidW, haloTipX, haloTipY);
                    path.QuadTo(haloMidX - nx * haloMidW, haloMidY - ny * haloMidW, drop.X - nx * haloHalfW, drop.Y - ny * haloHalfW);
                    path.Close();
                    palette.GlowPaint.Color = new SKColor(outer.Red, outer.Green, outer.Blue, 145);
                    canvas.DrawPath(path, palette.GlowPaint);

                    // 2. Вытянутый золотой шлейф с плавным сужением к кончику
                    float midX = drop.X - dirX * waistDist;
                    float midY = drop.Y - dirY * waistDist;

                    path.Reset();
                    path.MoveTo(drop.X + nx * baseHalfW, drop.Y + ny * baseHalfW);
                    path.QuadTo(midX + nx * waistHalfW, midY + ny * waistHalfW, tipX, tipY);
                    path.QuadTo(midX - nx * waistHalfW, midY - ny * waistHalfW, drop.X - nx * baseHalfW, drop.Y - ny * baseHalfW);
                    path.Close();
                    palette.FxPaint.Color = new SKColor(outer.Red, outer.Green, outer.Blue, 138);
                    canvas.DrawPath(path, palette.FxPaint);

                    // 3. Яркая центральная жилка хвоста
                    float coreHalfW = baseHalfW * 0.42f;
                    float coreLen = trailLen * 0.68f;
                    float coreMidX = drop.X - dirX * (coreLen * 0.40f);
                    float coreMidY = drop.Y - dirY * (coreLen * 0.40f);
                    float coreMidW = coreHalfW * 0.25f;
                    float coreTipX = drop.X - dirX * coreLen;
                    float coreTipY = drop.Y - dirY * coreLen;

                    path.Reset();
                    path.MoveTo(drop.X + nx * coreHalfW, drop.Y + ny * coreHalfW);
                    path.QuadTo(coreMidX + nx * coreMidW, coreMidY + ny * coreMidW, coreTipX, coreTipY);
                    path.QuadTo(coreMidX - nx * coreMidW, coreMidY - ny * coreMidW, drop.X - nx * coreHalfW, drop.Y - ny * coreHalfW);
                    path.Close();
                    palette.FxPaint.Color = new SKColor(core.Red, core.Green, core.Blue, 185);
                    canvas.DrawPath(path, palette.FxPaint);

                    // 4. Пара мелких золотых искр за остриём хвоста
                    float sparkPhase = (float)Math.Sin(animTime * 9.0f + drop.Y * 0.15f) * (r * 0.18f);
                    palette.FxPaint.Color = new SKColor(core.Red, core.Green, core.Blue, 140);
                    canvas.DrawCircle(
                        drop.X - dirX * (trailLen * 0.84f) + nx * sparkPhase,
                        drop.Y - dirY * (trailLen * 0.84f) + ny * sparkPhase,
                        Math.Max(0.9f, r * 0.20f),
                        palette.FxPaint);
                    palette.FxPaint.Color = new SKColor(outer.Red, outer.Green, outer.Blue, 90);
                    canvas.DrawCircle(
                        drop.X - dirX * (trailLen * 1.04f) - nx * sparkPhase * 0.8f,
                        drop.Y - dirY * (trailLen * 1.04f) - ny * sparkPhase * 0.8f,
                        Math.Max(0.7f, r * 0.13f),
                        palette.FxPaint);
                }

                // Мягкое свечение
                palette.GlowPaint.Color = new SKColor(outer.Red, outer.Green, outer.Blue, 155);
                canvas.DrawCircle(drop.X, drop.Y, r * 1.45f, palette.GlowPaint);

                // Шестигранный корпус жетона с яркой сердцевиной и белой обводкой
                float rx = r * 0.86f;
                float ry = r * 1.06f;
                path.Reset();
                path.MoveTo(drop.X, drop.Y - ry);
                path.LineTo(drop.X + rx, drop.Y - ry * 0.48f);
                path.LineTo(drop.X + rx, drop.Y + ry * 0.48f);
                path.LineTo(drop.X, drop.Y + ry);
                path.LineTo(drop.X - rx, drop.Y + ry * 0.48f);
                path.LineTo(drop.X - rx, drop.Y - ry * 0.48f);
                path.Close();

                palette.FxPaint.Color = new SKColor(outer.Red, outer.Green, outer.Blue, 232);
                canvas.DrawPath(path, palette.FxPaint);

                palette.FxPaint.Color = core;
                canvas.DrawCircle(drop.X, drop.Y, r * 0.40f, palette.FxPaint);

                palette.StrokePaint.Color = new SKColor(255, 255, 255, 232);
                palette.StrokePaint.StrokeWidth = 1.15f;
                canvas.DrawPath(path, palette.StrokePaint);
            }
        }

        private static string FormatPoints(int points)
        {
            switch (points)
            {
                case 20: return "+20";
                case 25: return "+25";
                case 35: return "+35";
                case 40: return "+40";
                case 50: return "+50";
                case 500: return "+500";
                default: return "+" + points;
            }
        }
    }
}
