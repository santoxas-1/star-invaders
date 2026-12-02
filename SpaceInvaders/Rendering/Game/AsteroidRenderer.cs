using System;
using SkiaSharp;
using SpaceInvaders.Models.Enemies;
using SpaceInvaders.Services;

namespace SpaceInvaders.Rendering.Game
{
    // Отрисовщик больших и малых астероидов (спрайты + запасные векторные силуэты)
    public class AsteroidRenderer : IEnemyRenderer
    {
        private readonly SKBitmap[] _bigBitmaps;
        private readonly SKBitmap[] _smallBitmaps;

        public AsteroidRenderer()
        {
            var cache = SpriteCache.Shared;
            _bigBitmaps = new[]
            {
                cache.Get("SpaceInvaders.Resources.Images.asteroid_1.png"),
                cache.Get("SpaceInvaders.Resources.Images.asteroid_4.png"),
                cache.Get("SpaceInvaders.Resources.Images.asteroid_5.png")
            };
            _smallBitmaps = new[]
            {
                cache.Get("SpaceInvaders.Resources.Images.asteroid_small_1.png"),
                cache.Get("SpaceInvaders.Resources.Images.asteroid_small_2.png"),
                cache.Get("SpaceInvaders.Resources.Images.asteroid_small_3.png"),
                cache.Get("SpaceInvaders.Resources.Images.asteroid_small_4.png"),
                cache.Get("SpaceInvaders.Resources.Images.asteroid_small_5.png"),
                cache.Get("SpaceInvaders.Resources.Images.asteroid_small_6.png"),
                cache.Get("SpaceInvaders.Resources.Images.asteroid_small_7.png")
            };
        }

        public void Draw(SKCanvas canvas, EnemyBase enemy, TutorialDirector director, RenderPalette palette, float animTime)
        {
            if (!(enemy is AsteroidEnemy rock)) return;

            float cx = (float)(rock.X + rock.Width * 0.5);
            float cy = (float)(rock.Y + rock.Height * 0.5);
            float r = (float)(Math.Min(rock.Width, rock.Height) * 0.48);
            bool isSmall = rock.IsSmall;

            canvas.Save();
            if (rock.HitKickTimer > 0)
            {
                float k = Math.Min(1f, (float)rock.HitKickTimer / 0.11f);
                canvas.Translate(0f, -2.5f * k);
            }
            canvas.Translate(cx, cy);
            if (rock.HitKickTimer > 0)
            {
                float k = Math.Min(1f, (float)rock.HitKickTimer / 0.11f);
                canvas.Scale(1f + 0.06f * k, 1f - 0.06f * k);
            }
            canvas.RotateDegrees((float)rock.RotationAngle);
            if (rock.FlipX || rock.FlipY)
            {
                canvas.Scale(rock.FlipX ? -1f : 1f, rock.FlipY ? -1f : 1f);
            }

            SKBitmap bmp = isSmall
                ? GetBitmap(_smallBitmaps, rock.VariantIndex)
                : GetBitmap(_bigBitmaps, rock.VariantIndex);

            if (bmp != null)
            {
                if (rock.HitFlashTimer > 0)
                {
                    palette.ShipPaint.ColorFilter = palette.HitFlashFilter;
                }
                else
                {
                    int tintIdx = Math.Abs(rock.VisualTintIndex) % palette.AsteroidTintFilters.Length;
                    palette.ShipPaint.ColorFilter = palette.AsteroidTintFilters[tintIdx];
                }

                var rect = new SKRect(-(float)rock.Width * 0.5f, -(float)rock.Height * 0.5f, (float)rock.Width * 0.5f, (float)rock.Height * 0.5f);
                canvas.DrawBitmap(bmp, rect, palette.ShipPaint);
                palette.ShipPaint.ColorFilter = null;
            }
            else if (isSmall)
            {
                DrawSmallFallback(canvas, rock, r, palette);
            }
            else
            {
                DrawLargeFallback(canvas, rock, r, palette);
            }

            canvas.Restore();
        }

        private static void DrawSmallFallback(SKCanvas canvas, AsteroidEnemy rock, float r, RenderPalette palette)
        {
            var shape = palette.ShapePath;
            shape.Reset();
            shape.MoveTo(-r * 0.95f, -r * 0.25f);
            shape.LineTo(-r * 0.15f, -r * 1.05f);
            shape.LineTo(r * 0.92f, -r * 0.40f);
            shape.LineTo(r * 0.58f, r * 0.88f);
            shape.LineTo(-r * 0.62f, r * 0.72f);
            shape.Close();

            palette.FxPaint.Color = rock.HitFlashTimer > 0 ? new SKColor(235, 245, 255) : new SKColor(86, 98, 118);
            canvas.DrawPath(shape, palette.FxPaint);

            var facet = palette.FlamePath;
            facet.Reset();
            facet.MoveTo(-r * 0.15f, -r * 1.05f);
            facet.LineTo(r * 0.92f, -r * 0.40f);
            facet.LineTo(r * 0.08f, r * 0.05f);
            facet.Close();
            palette.FxPaint.Color = rock.HitFlashTimer > 0 ? SKColors.White : new SKColor(126, 140, 162);
            canvas.DrawPath(facet, palette.FxPaint);

            palette.StrokePaint.Color = new SKColor(175, 192, 215);
            palette.StrokePaint.StrokeWidth = 1.4f;
            canvas.DrawPath(shape, palette.StrokePaint);
        }

        private static void DrawLargeFallback(SKCanvas canvas, AsteroidEnemy rock, float r, RenderPalette palette)
        {
            var shape = palette.ShapePath;
            shape.Reset();
            float[] ratios = { 0.96f, 0.80f, 1.02f, 0.88f, 0.98f, 0.76f, 0.94f, 0.85f };
            for (int i = 0; i < 8; i++)
            {
                float a = (float)(i * Math.PI * 2.0 / 8.0);
                float rr = r * ratios[i];
                float px = (float)Math.Cos(a) * rr;
                float py = (float)Math.Sin(a) * rr;
                if (i == 0) shape.MoveTo(px, py);
                else shape.LineTo(px, py);
            }
            shape.Close();

            palette.FxPaint.Color = rock.HitFlashTimer > 0 ? new SKColor(225, 240, 255) : new SKColor(96, 108, 126);
            canvas.DrawPath(shape, palette.FxPaint);

            palette.StrokePaint.Color = new SKColor(158, 174, 198);
            palette.StrokePaint.StrokeWidth = 1.6f;
            canvas.DrawPath(shape, palette.StrokePaint);

            palette.FxPaint.Color = new SKColor(62, 70, 84);
            canvas.DrawCircle(-r * 0.28f, -r * 0.16f, r * 0.22f, palette.FxPaint);
            canvas.DrawCircle(r * 0.26f, r * 0.24f, r * 0.16f, palette.FxPaint);
        }

        private static SKBitmap GetBitmap(SKBitmap[] bitmaps, int variantIndex)
        {
            if (bitmaps == null || bitmaps.Length == 0) return null;
            int idx = Math.Abs(variantIndex) % bitmaps.Length;
            if (bitmaps[idx] != null) return bitmaps[idx];

            for (int i = 0; i < bitmaps.Length; i++)
            {
                if (bitmaps[i] != null) return bitmaps[i];
            }
            return null;
        }
    }
}
