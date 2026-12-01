using System;
using SkiaSharp;
using SpaceInvaders.Models;
using SpaceInvaders.Services;

namespace SpaceInvaders.Rendering.Game
{
    // Отрисовщик снарядов, взрывов и ЭМИ-луча босса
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
    }
}
