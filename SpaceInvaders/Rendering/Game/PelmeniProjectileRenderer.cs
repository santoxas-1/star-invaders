using System;
using SkiaSharp;
using SpaceInvaders.Models;
using SpaceInvaders.Services;

namespace SpaceInvaders.Rendering.Game
{
    // Рисует пельменные снаряды: крупные слегка покачиваются, мелкие весело кувыркаются
    public sealed class PelmeniProjectileRenderer
    {
        private readonly SKBitmap _bitmap = SpriteCache.Shared.Get("SpaceInvaders.Resources.Images.pelmeni.png");

        public void Draw(SKCanvas canvas, TutorialDirector director, RenderPalette palette, float animTime)
        {
            if (canvas == null || director == null || palette == null) return;

            var projectiles = director.World.PelmeniProjectiles;
            for (int i = 0; i < projectiles.Count; i++)
            {
                var pelmen = projectiles[i];
                if (pelmen == null || !pelmen.IsActive) continue;

                float w = (float)pelmen.Width;
                float h = (float)pelmen.Height;
                bool isBig = pelmen.Kind == PelmeniProjectileKind.Big;
                float angle = isBig
                    ? (float)Math.Sin(pelmen.Age * 5.0 + pelmen.X * 0.02) * 16f
                    : (float)((pelmen.Age * 250.0 + pelmen.X * 0.8) % 360.0);
                float pulse = 0.72f + 0.28f * (float)Math.Sin(animTime * 8.5f + pelmen.X * 0.04f);

                canvas.Save();
                canvas.Translate((float)pelmen.X, (float)pelmen.Y);
                canvas.RotateDegrees(angle);

                palette.GlowPaint.Color = new SKColor(255, 188, 76, (byte)((isBig ? 95 : 58) * pulse));
                canvas.DrawCircle(0f, 0f, w * (isBig ? 0.62f : 0.56f), palette.GlowPaint);

                if (_bitmap != null)
                {
                    palette.ShipPaint.ColorFilter = null;
                    canvas.DrawBitmap(_bitmap, new SKRect(-w * 0.5f, -h * 0.5f, w * 0.5f, h * 0.5f), palette.ShipPaint);
                }
                else
                {
                    palette.FxPaint.Color = new SKColor(244, 207, 142, 255);
                    canvas.DrawOval(0f, 0f, w * 0.42f, h * 0.34f, palette.FxPaint);
                }

                canvas.Restore();
            }
        }
    }
}
