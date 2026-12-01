using SkiaSharp;

namespace SpaceInvaders.Rendering.Game
{
    // Общий набор переиспользуемых кистей, путей и фильтров для 60 FPS без лишних аллокаций
    public class RenderPalette
    {
        public SKPaint ShipPaint { get; } = new SKPaint
        {
            IsAntialias = true,
            FilterQuality = SKFilterQuality.Medium
        };

        public SKPaint GlowPaint { get; } = new SKPaint
        {
            IsAntialias = true,
            MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3.0f)
        };

        public SKPaint FlameOuterPaint { get; } = new SKPaint { IsAntialias = true };
        public SKPaint FlameCorePaint { get; } = new SKPaint { IsAntialias = true };
        public SKPaint SparkPaint { get; } = new SKPaint { IsAntialias = true };
        public SKPaint FxPaint { get; } = new SKPaint { IsAntialias = true };

        public SKPaint StrokePaint { get; } = new SKPaint
        {
            IsAntialias = true,
            Style = SKPaintStyle.Stroke
        };

        public SKPaint TextPaint { get; } = new SKPaint
        {
            IsAntialias = true,
            TextAlign = SKTextAlign.Center,
            FakeBoldText = true
        };

        public SKColorFilter HitFlashFilter { get; } = SKColorFilter.CreateBlendMode(
            new SKColor(255, 255, 255, 200), SKBlendMode.SrcATop);

        public SKColorFilter[] AsteroidTintFilters { get; } =
        {
            null,
            SKColorFilter.CreateBlendMode(new SKColor(175, 205, 240, 42), SKBlendMode.SrcATop),
            SKColorFilter.CreateBlendMode(new SKColor(215, 175, 145, 45), SKBlendMode.SrcATop),
            SKColorFilter.CreateBlendMode(new SKColor(145, 165, 195, 50), SKBlendMode.SrcATop),
            SKColorFilter.CreateBlendMode(new SKColor(210, 195, 160, 38), SKBlendMode.SrcATop)
        };

        public SKPath FlamePath { get; } = new SKPath();
        public SKPath ShapePath { get; } = new SKPath();
    }
}
