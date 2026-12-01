using System;
using System.Threading.Tasks;
using SkiaSharp;
using SpaceInvaders.Models;
using SpaceInvaders.Rendering.Intro;

namespace SpaceInvaders.Rendering
{
    // Координатор сцен вступления и эпилога поверх общего SpriteCache и модульных эффектов слайдов
    public class IntroSceneRenderer
    {
        private const float TransitionDuration = 0.72f;

        private readonly SpaceBackgroundRenderer _background = new SpaceBackgroundRenderer();
        private readonly SlideParticleSystem _particles = new SlideParticleSystem();
        private readonly IntroEffectPalette _palette = new IntroEffectPalette();
        private readonly IIntroSlideEffect[] _slideEffects =
        {
            new Slide1CryoEffect(),
            new Slide2HologramEffect(),
            new Slide3HangarEffect(),
            new Slide4LaunchEffect()
        };

        private readonly SKBitmap[] _slideBitmaps = new SKBitmap[4];
        private readonly bool _isEpilogue;
        private readonly object _bitmapLock = new object();
        private SKBitmap _epilogueVanguardBitmap;
        private SKBitmap _epilogueSwiftBitmap;
        private bool _disposed;

        private int _currentSlide;
        private int _previousSlide = -1;
        private float _transition = 1f;
        private float _animTime;

        public IntroSceneRenderer() : this(false, 0)
        {
        }

        public IntroSceneRenderer(bool isEpilogue, int startSlide = 0)
        {
            _isEpilogue = isEpilogue;
            int maxSlide = isEpilogue ? 1 : 3;
            if (startSlide < 0) startSlide = 0;
            else if (startSlide > maxSlide) startSlide = maxSlide;

            _currentSlide = startSlide;
            LoadSlideBitmaps(startSlide);
        }

        private void LoadSlideBitmaps(int startSlide)
        {
            var cache = SpriteCache.Shared;
            if (_isEpilogue)
            {
                LoadSingleSlide(0, "SpaceInvaders.Resources.Images.slide_5.jpg");
                LoadSingleSlide(1, "SpaceInvaders.Resources.Images.slide_6.jpg");
                _epilogueVanguardBitmap = cache.Get("SpaceInvaders.Resources.Images.player_ship_2.png");
                _epilogueSwiftBitmap = cache.Get("SpaceInvaders.Resources.Images.player_ship_1.png");
                return;
            }

            LoadSingleSlide(startSlide, $"SpaceInvaders.Resources.Images.slide_{startSlide + 1}.jpg");
            Task.Run(() =>
            {
                for (int i = 0; i < 4; i++)
                {
                    if (_disposed) return;
                    if (i != startSlide)
                    {
                        LoadSingleSlide(i, $"SpaceInvaders.Resources.Images.slide_{i + 1}.jpg");
                    }
                }
            });
        }

        private void LoadSingleSlide(int index, string resName)
        {
            var bmp = SpriteCache.Shared.Get(resName);
            if (bmp == null) return;

            lock (_bitmapLock)
            {
                if (!_disposed)
                {
                    _slideBitmaps[index] = bmp;
                }
            }
        }

        public void SetSlide(int slideIndex)
        {
            if (slideIndex < 0 || slideIndex >= 4 || slideIndex == _currentSlide) return;

            _previousSlide = _currentSlide;
            _currentSlide = slideIndex;
            _transition = 0f;
            _particles.Clear();
        }

        public void Update(float dt)
        {
            _animTime += dt;

            if (_transition < 1f)
            {
                _transition = Math.Min(1f, _transition + dt / TransitionDuration);
            }

            _background.Update(dt, 360f, 360f);
            _particles.Step(dt);

            if (!_isEpilogue && _currentSlide >= 0 && _currentSlide < _slideEffects.Length)
            {
                _slideEffects[_currentSlide].Update(dt, _animTime, _particles);
            }
        }

        public void DrawScene(SKCanvas canvas, int width, int height)
        {
            if (canvas == null || width <= 0 || height <= 0) return;

            canvas.Clear(SpaceBackgroundRenderer.SpaceBgColor);
            _background.Draw(canvas, width, height);

            if (_transition < 1f && _previousSlide >= 0)
            {
                float t = _transition;
                float ease = t < 0.5f
                    ? 4f * t * t * t
                    : 1f - (float)Math.Pow(-2f * t + 2f, 3) / 2f;

                DrawSlideWithEffects(canvas, width, height, _previousSlide, 1f - ease, -ease * width * 0.075f, 0f, 1.006f - ease * 0.025f, false);
                DrawSlideWithEffects(canvas, width, height, _currentSlide, ease, (1f - ease) * width * 0.075f, 0f, 1.030f - ease * 0.024f, true);
            }
            else
            {
                float shakeX = 0f;
                float shakeY = 0f;
                if (!_isEpilogue && _currentSlide >= 0 && _currentSlide < _slideEffects.Length)
                {
                    _slideEffects[_currentSlide].GetShake(_animTime, out shakeX, out shakeY);
                }
                DrawSlideWithEffects(canvas, width, height, _currentSlide, 1f, shakeX, shakeY, 1.006f, true);
            }

            DrawEdgeVignette(canvas, width, height);
        }

        private void DrawSlideWithEffects(
            SKCanvas canvas,
            int width,
            int height,
            int slideIndex,
            float alpha,
            float offsetX,
            float offsetY,
            float scale,
            bool drawParticles)
        {
            if (slideIndex < 0 || slideIndex >= _slideBitmaps.Length || alpha <= 0.01f) return;

            SKBitmap bmp;
            lock (_bitmapLock)
            {
                bmp = _slideBitmaps[slideIndex];
            }

            if (bmp == null)
            {
                if (_isEpilogue) DrawEpilogueFallback(canvas, width, height, slideIndex, alpha);
                return;
            }

            float cropH = bmp.Height * 0.72f;
            float srcAspect = bmp.Width / cropH;
            float dstAspect = (float)width / height;

            SKRect srcRect;
            if (dstAspect > srcAspect)
            {
                float usedH = bmp.Width / dstAspect;
                float top = Math.Max(0f, (cropH - usedH) * 0.35f);
                srcRect = new SKRect(0, top, bmp.Width, Math.Min(bmp.Height, top + usedH));
            }
            else
            {
                float usedW = cropH * dstAspect;
                float left = Math.Max(0f, (bmp.Width - usedW) * 0.5f);
                srcRect = new SKRect(left, 0, Math.Min(bmp.Width, left + usedW), cropH);
            }

            float cx = width * 0.5f + offsetX;
            float cy = height * 0.5f + offsetY;
            float dstW = width * scale;
            float dstH = height * scale;
            var dstRect = new SKRect(cx - dstW * 0.5f, cy - dstH * 0.5f, cx + dstW * 0.5f, cy + dstH * 0.5f);

            _palette.ImagePaint.Color = new SKColor(255, 255, 255, (byte)(255 * alpha));
            canvas.DrawBitmap(bmp, srcRect, dstRect, _palette.ImagePaint);
            _palette.ImagePaint.Color = SKColors.White;

            if (!_isEpilogue && slideIndex >= 0 && slideIndex < _slideEffects.Length)
            {
                float unitScale = dstRect.Width / Math.Max(1f, srcRect.Width);
                _slideEffects[slideIndex].Draw(canvas, bmp, srcRect, dstRect, unitScale, alpha, _animTime, drawParticles, _particles, _palette);
            }
        }

        private void DrawEpilogueFallback(SKCanvas canvas, int width, int height, int slideIndex, float alpha)
        {
            float cx = width * 0.5f;
            float cy = height * 0.5f;

            if (slideIndex == 0)
            {
                float driftX = (float)Math.Sin(_animTime * 0.9f) * width * 0.03f;
                float driftY = (float)Math.Cos(_animTime * 1.1f) * height * 0.02f;

                _palette.SoftGlowPaint.Color = new SKColor(56, 189, 248, (byte)(55 * alpha));
                canvas.DrawOval(width * 0.80f, height * 0.28f, width * 0.28f, height * 0.22f, _palette.SoftGlowPaint);

                _palette.LinePaint.Color = new SKColor(56, 189, 248, (byte)(150 * alpha));
                _palette.LinePaint.StrokeWidth = 2.4f;
                canvas.DrawLine(cx + driftX, cy + driftY, width * 0.85f, height * 0.24f, _palette.LinePaint);

                if (_epilogueVanguardBitmap != null)
                {
                    float sw = Math.Min(width, height) * 0.42f;
                    float sh = sw * ((float)_epilogueVanguardBitmap.Height / _epilogueVanguardBitmap.Width);
                    canvas.Save();
                    canvas.Translate(cx + driftX, cy + driftY);
                    canvas.RotateDegrees(-18f + (float)Math.Sin(_animTime * 1.4f) * 3f);
                    _palette.ImagePaint.Color = new SKColor(180, 195, 210, (byte)(235 * alpha));
                    canvas.DrawBitmap(_epilogueVanguardBitmap, new SKRect(-sw * 0.5f, -sh * 0.5f, sw * 0.5f, sh * 0.5f), _palette.ImagePaint);
                    _palette.ImagePaint.Color = SKColors.White;
                    canvas.Restore();
                }

                float sparkBlink = 0.5f + 0.5f * (float)Math.Sin(_animTime * 18f);
                _palette.SoftGlowPaint.Color = new SKColor(255, 130, 50, (byte)(170 * sparkBlink * alpha));
                canvas.DrawCircle(cx + driftX - 18f, cy + driftY + 12f, 16f, _palette.SoftGlowPaint);
            }
            else
            {
                _palette.FxPaint.Color = new SKColor(22, 28, 42, (byte)(210 * alpha));
                canvas.DrawRect(width * 0.14f, height * 0.64f, width * 0.72f, height * 0.22f, _palette.FxPaint);

                _palette.SoftGlowPaint.Color = new SKColor(63, 185, 80, (byte)(65 * alpha));
                canvas.DrawOval(cx, height * 0.58f, width * 0.30f, height * 0.14f, _palette.SoftGlowPaint);

                if (_epilogueSwiftBitmap != null)
                {
                    float sw = Math.Min(width, height) * 0.34f;
                    float sh = sw * ((float)_epilogueSwiftBitmap.Height / _epilogueSwiftBitmap.Width);
                    float hover = (float)Math.Sin(_animTime * 2.2f) * 4f;
                    _palette.ImagePaint.Color = new SKColor(255, 255, 255, (byte)(255 * alpha));
                    canvas.DrawBitmap(
                        _epilogueSwiftBitmap,
                        new SKRect(cx - sw * 0.5f, height * 0.45f - sh * 0.5f + hover, cx + sw * 0.5f, height * 0.45f + sh * 0.5f + hover),
                        _palette.ImagePaint);
                    _palette.ImagePaint.Color = SKColors.White;
                }
            }
        }

        private void DrawEdgeVignette(SKCanvas canvas, int w, int h)
        {
            var bg = SpaceBackgroundRenderer.SpaceBgColor;
            var transparent = new SKColor(bg.Red, bg.Green, bg.Blue, 0);

            using (var topGrad = SKShader.CreateLinearGradient(
                new SKPoint(0, 0), new SKPoint(0, h * 0.16f), new[] { bg, transparent }, null, SKShaderTileMode.Clamp))
            {
                _palette.VignettePaint.Shader = topGrad;
                canvas.DrawRect(0, 0, w, h * 0.16f, _palette.VignettePaint);
            }

            using (var botGrad = SKShader.CreateLinearGradient(
                new SKPoint(0, h * 0.74f), new SKPoint(0, h), new[] { transparent, bg }, null, SKShaderTileMode.Clamp))
            {
                _palette.VignettePaint.Shader = botGrad;
                canvas.DrawRect(0, h * 0.74f, w, h * 0.26f, _palette.VignettePaint);
            }

            _palette.VignettePaint.Shader = null;
        }

        public void DrawAiAvatar(SKCanvas canvas, int width, int height, SlideMood mood, bool isSpeaking)
        {
            if (canvas == null || width <= 0 || height <= 0) return;
            canvas.Clear(SKColors.Transparent);

            SKColor primary;
            switch (mood)
            {
                case SlideMood.Alert: primary = new SKColor(248, 81, 73); break;
                case SlideMood.Irritated: primary = new SKColor(210, 153, 34); break;
                case SlideMood.Launch: primary = new SKColor(63, 185, 80); break;
                default: primary = new SKColor(56, 189, 248); break;
            }

            float cx = width * 0.5f;
            float cy = height * 0.42f;
            float r = Math.Min(width, height) * 0.34f;
            float pulse = 0.8f + 0.2f * (float)Math.Sin(_animTime * (isSpeaking ? 12f : 3f));

            var hex = _palette.ClipPath;
            hex.Reset();
            for (int i = 0; i < 6; i++)
            {
                float angle = (float)(Math.PI / 6.0 + i * Math.PI / 3.0);
                float px = cx + (float)Math.Cos(angle) * r;
                float py = cy + (float)Math.Sin(angle) * r;
                if (i == 0) hex.MoveTo(px, py);
                else hex.LineTo(px, py);
            }
            hex.Close();

            _palette.FxPaint.Color = new SKColor(primary.Red, primary.Green, primary.Blue, (byte)(35 * pulse));
            canvas.DrawPath(hex, _palette.FxPaint);

            _palette.LinePaint.Color = new SKColor(primary.Red, primary.Green, primary.Blue, (byte)(210 * pulse));
            _palette.LinePaint.StrokeWidth = Math.Max(1.8f, r * 0.14f);
            canvas.DrawPath(hex, _palette.LinePaint);

            float eyeW = r * 1.05f;
            float eyeH = r * 0.34f * (isSpeaking ? (0.85f + 0.25f * (float)Math.Abs(Math.Sin(_animTime * 14f))) : 1f);
            _palette.FxPaint.Color = primary;
            canvas.DrawRoundRect(cx - eyeW * 0.5f, cy - eyeH * 0.5f, eyeW, eyeH, eyeH * 0.45f, eyeH * 0.45f, _palette.FxPaint);

            float eqY = height * 0.88f;
            float barW = Math.Max(2f, width * 0.08f);
            float gap = barW * 1.7f;
            float startX = cx - gap * 1.5f - barW * 0.5f;

            for (int i = 0; i < 4; i++)
            {
                float wave = isSpeaking
                    ? (0.35f + 0.65f * (float)Math.Abs(Math.Sin(_animTime * 15f + i * 1.3f)))
                    : (0.25f + 0.15f * (float)Math.Sin(_animTime * 3f + i));
                float bh = Math.Max(2f, height * 0.16f * wave);
                float bx = startX + i * gap;
                _palette.FxPaint.Color = new SKColor(primary.Red, primary.Green, primary.Blue, 220);
                canvas.DrawRoundRect(bx, eqY - bh, barW, bh, 1.5f, 1.5f, _palette.FxPaint);
            }
        }

        public void Dispose()
        {
            lock (_bitmapLock)
            {
                _disposed = true;
                for (int i = 0; i < _slideBitmaps.Length; i++)
                {
                    _slideBitmaps[i] = null;
                }
                _epilogueVanguardBitmap = null;
                _epilogueSwiftBitmap = null;
            }
        }
    }
}
