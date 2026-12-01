using System;
using SkiaSharp;

namespace SpaceInvaders.Rendering.Intro
{
    public struct SlideParticle
    {
        public float NormX;
        public float NormY;
        public float Vx;
        public float Vy;
        public float Life;
        public float MaxLife;
        public float Size;
        public int Kind;
    }

    // Общий пул частиц и преобразование координат слайда без лишних аллокаций
    public class SlideParticleSystem
    {
        public SlideParticle[] Items { get; } = new SlideParticle[68];
        public Random Rng { get; } = new Random(99);

        public void Clear()
        {
            for (int i = 0; i < Items.Length; i++)
            {
                Items[i].Life = 0f;
            }
        }

        public void Step(float dt)
        {
            for (int i = 0; i < Items.Length; i++)
            {
                if (Items[i].Life > 0f)
                {
                    if (Items[i].Kind == 1)
                    {
                        Items[i].Vy += 0.28f * dt;
                    }
                    Items[i].NormX += Items[i].Vx * dt;
                    Items[i].NormY += Items[i].Vy * dt;
                    Items[i].Life -= dt;
                }
            }
        }

        public int FindFreeSlot()
        {
            for (int i = 0; i < Items.Length; i++)
            {
                if (Items[i].Life <= 0f) return i;
            }
            return -1;
        }

        public static float MapX(SKBitmap bmp, SKRect srcRect, SKRect dstRect, float normX) =>
            dstRect.Left + ((normX * bmp.Width - srcRect.Left) / srcRect.Width) * dstRect.Width;

        public static float MapY(SKBitmap bmp, SKRect srcRect, SKRect dstRect, float normY) =>
            dstRect.Top + ((normY * bmp.Height - srcRect.Top) / srcRect.Height) * dstRect.Height;
    }

    // Набор кистей и путей для эффектов сюжетных слайдов
    public class IntroEffectPalette
    {
        public SKPaint ImagePaint { get; } = new SKPaint
        {
            IsAntialias = true,
            FilterQuality = SKFilterQuality.Medium
        };
        public SKPaint FxPaint { get; } = new SKPaint { IsAntialias = true };
        public SKPaint SoftGlowPaint { get; } = new SKPaint
        {
            IsAntialias = true,
            MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 18f)
        };
        public SKPaint VignettePaint { get; } = new SKPaint { IsAntialias = true };
        public SKPaint LinePaint { get; } = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke };
        public SKPath ClipPath { get; } = new SKPath();
    }

    // Контракт эффекта конкретного сюжетного слайда
    public interface IIntroSlideEffect
    {
        void Update(float dt, float animTime, SlideParticleSystem particles);
        void GetShake(float animTime, out float shakeX, out float shakeY);
        void Draw(
            SKCanvas canvas,
            SKBitmap bmp,
            SKRect srcRect,
            SKRect dstRect,
            float unitScale,
            float alpha,
            float animTime,
            bool drawParticles,
            SlideParticleSystem particles,
            IntroEffectPalette palette);
    }
}
