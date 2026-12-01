using System;
using SkiaSharp;

namespace SpaceInvaders.Rendering
{
    // Отрисовка крупных пиксельных цифр в точном стиле жёлтого заголовка главного экрана
    public static class PixelFontRenderer
    {
        private static readonly string[] Glyph3 =
        {
            ".111.",
            "1...1",
            "....1",
            "..11.",
            "....1",
            "1...1",
            ".111."
        };

        private static readonly string[] Glyph2 =
        {
            ".111.",
            "1...1",
            "....1",
            "..11.",
            ".1...",
            "1....",
            "11111"
        };

        private static readonly string[] Glyph1 =
        {
            "..1..",
            ".11..",
            "..1..",
            "..1..",
            "..1..",
            "..1..",
            ".111."
        };

        private static readonly SKColor TopGold = new SKColor(255, 235, 50);
        private static readonly SKColor BotOrange = new SKColor(255, 75, 20);
        private static readonly SKColor OutlineColor = new SKColor(10, 10, 28);
        private static readonly SKColor ShadowColor = new SKColor(25, 12, 45, 210);

        private static readonly SKPaint FillPaint = new SKPaint { IsAntialias = false };
        private static readonly SKPaint GlowPaint = new SKPaint
        {
            IsAntialias = true,
            MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 12f)
        };

        // Рисует пиксельную цифру 1..3 по центру заданных координат с тенью, обводкой и градиентом
        public static void DrawCountdownDigit(SKCanvas canvas, int digit, float centerX, float centerY, float pixelSize, float alpha = 1f)
        {
            string[] grid = GetDigitGrid(digit);
            if (grid == null || canvas == null)
            {
                return;
            }

            int rows = grid.Length;
            int cols = grid[0].Length;
            float totalW = cols * pixelSize;
            float totalH = rows * pixelSize;
            float startX = centerX - totalW * 0.5f;
            float startY = centerY - totalH * 0.5f;

            byte a = (byte)(255 * Math.Max(0f, Math.Min(1f, alpha)));

            // Мягкое тёплое свечение позади цифры, как у баннера меню
            GlowPaint.Color = new SKColor(255, 185, 45, (byte)(85 * alpha));
            canvas.DrawOval(centerX, centerY, totalW * 0.72f, totalH * 0.68f, GlowPaint);

            // Падающая тень на 2 субпикселя вправо и вниз
            float shadowOffset = Math.Max(2f, pixelSize * 0.35f);
            FillPaint.Color = new SKColor(ShadowColor.Red, ShadowColor.Green, ShadowColor.Blue, (byte)(ShadowColor.Alpha * alpha));
            DrawGridCells(canvas, grid, startX + shadowOffset, startY + shadowOffset, pixelSize, 0f);

            // Тёмно-синяя пиксельная обводка толщиной ~1/4 клетки
            float pad = Math.Max(1.5f, pixelSize * 0.24f);
            FillPaint.Color = new SKColor(OutlineColor.Red, OutlineColor.Green, OutlineColor.Blue, a);
            DrawGridCells(canvas, grid, startX, startY, pixelSize, pad);

            // Заливка вертикальным градиентом от жёлтого золота сверху к огненно-оранжевому снизу
            for (int r = 0; r < rows; r++)
            {
                float t = rows > 1 ? (float)r / (rows - 1) : 0.5f;
                byte cr = (byte)(TopGold.Red * (1f - t) + BotOrange.Red * t);
                byte cg = (byte)(TopGold.Green * (1f - t) + BotOrange.Green * t);
                byte cb = (byte)(TopGold.Blue * (1f - t) + BotOrange.Blue * t);
                FillPaint.Color = new SKColor(cr, cg, cb, a);

                string row = grid[r];
                for (int c = 0; c < cols; c++)
                {
                    if (row[c] != '1') continue;

                    float x = startX + c * pixelSize;
                    float y = startY + r * pixelSize;
                    canvas.DrawRect(x, y, pixelSize + 0.4f, pixelSize + 0.4f, FillPaint);
                }
            }
        }

        private static void DrawGridCells(SKCanvas canvas, string[] grid, float startX, float startY, float pixelSize, float pad)
        {
            for (int r = 0; r < grid.Length; r++)
            {
                string row = grid[r];
                for (int c = 0; c < row.Length; c++)
                {
                    if (row[c] != '1') continue;

                    float x = startX + c * pixelSize - pad;
                    float y = startY + r * pixelSize - pad;
                    float size = pixelSize + pad * 2f;
                    canvas.DrawRect(x, y, size, size, FillPaint);
                }
            }
        }

        private static string[] GetDigitGrid(int digit)
        {
            switch (digit)
            {
                case 3: return Glyph3;
                case 2: return Glyph2;
                case 1: return Glyph1;
                default: return null;
            }
        }
    }
}
