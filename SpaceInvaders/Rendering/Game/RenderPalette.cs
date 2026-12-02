using System;
using SkiaSharp;

namespace SpaceInvaders.Rendering.Game
{
    // Общий набор переиспользуемых кистей, путей и фильтров для 60 FPS без лишних аллокаций
    public class RenderPalette : IDisposable
    {
        private const float DiverDashPeriod = 11f;
        private readonly SKMaskFilter _glowBlurFilter;
        private readonly SKPathEffect[] _diverDashEffects;
        private bool _disposed;

        public SKPaint ShipPaint { get; } = new SKPaint
        {
            IsAntialias = true,
            FilterQuality = SKFilterQuality.Medium
        };

        public SKPaint GlowPaint { get; }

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

        public RenderPalette()
        {
            _glowBlurFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3.0f);
            GlowPaint = new SKPaint
            {
                IsAntialias = true,
                MaskFilter = _glowBlurFilter
            };

            float[] intervals = { 6f, 5f };
            _diverDashEffects = new SKPathEffect[8];
            for (int i = 0; i < _diverDashEffects.Length; i++)
            {
                float phase = i * (DiverDashPeriod / _diverDashEffects.Length);
                _diverDashEffects[i] = SKPathEffect.CreateDash(intervals, phase);
            }
        }

        // Возвращает заранее кэшированный эффект пунктира телеграфа пикировщика (0 аллокаций в кадре)
        public SKPathEffect GetDiverTelegraphDash(float animTime)
        {
            if (_disposed || _diverDashEffects == null || _diverDashEffects.Length == 0)
            {
                return null;
            }

            float offset = (animTime * 40f) % DiverDashPeriod;
            if (offset < 0f) offset += DiverDashPeriod;

            int idx = (int)(offset / DiverDashPeriod * _diverDashEffects.Length);
            if (idx < 0) idx = 0;
            else if (idx >= _diverDashEffects.Length) idx = _diverDashEffects.Length - 1;

            // Обратный ход по фазе даёт движение штрихов от пикировщика к точке удара
            return _diverDashEffects[_diverDashEffects.Length - 1 - idx];
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;

            ShipPaint.Dispose();
            GlowPaint.Dispose();
            _glowBlurFilter?.Dispose();
            FlameOuterPaint.Dispose();
            FlameCorePaint.Dispose();
            SparkPaint.Dispose();
            FxPaint.Dispose();
            StrokePaint.Dispose();
            TextPaint.Dispose();
            HitFlashFilter?.Dispose();
            FlamePath.Dispose();
            ShapePath.Dispose();

            for (int i = 0; i < AsteroidTintFilters.Length; i++)
            {
                AsteroidTintFilters[i]?.Dispose();
            }

            for (int i = 0; i < _diverDashEffects.Length; i++)
            {
                _diverDashEffects[i]?.Dispose();
            }
        }
    }
}
