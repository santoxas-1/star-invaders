using System;
using System.Reflection;
using System.Threading.Tasks;
using SkiaSharp;
using SpaceInvaders.Models;

namespace SpaceInvaders.Rendering
{
    // Отрисовщик сцен вступления (Зона 2) с живыми зонами, 75% снижением тряски и плавными переходами
    public class IntroSceneRenderer
    {
        private struct SlideParticle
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

        private readonly SpaceBackgroundRenderer _background = new SpaceBackgroundRenderer();
        private readonly SKBitmap[] _slideBitmaps = new SKBitmap[4];
        private readonly bool _isEpilogue;
        private SKBitmap _epilogueVanguardBitmap;
        private SKBitmap _epilogueSwiftBitmap;
        private readonly object _bitmapLock = new object();
        private readonly SlideParticle[] _particles = new SlideParticle[68];
        private readonly Random _rng = new Random(99);
        private bool _disposed;

        private readonly SKPaint _imagePaint = new SKPaint
        {
            IsAntialias = true,
            FilterQuality = SKFilterQuality.Medium
        };
        private readonly SKPaint _fxPaint = new SKPaint { IsAntialias = true };
        private readonly SKPaint _softGlowPaint = new SKPaint
        {
            IsAntialias = true,
            MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 18f)
        };
        private readonly SKPaint _vignettePaint = new SKPaint { IsAntialias = true };
        private readonly SKPaint _linePaint = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke };
        private readonly SKPath _hexPath = new SKPath();

        private int _currentSlide = 0;
        private int _previousSlide = -1;
        private float _transition = 1f;
        private float _animTime = 0f;
        private float _particleTimer = 0f;
        private float _cableSparkTimer = 0f;

        private const float TransitionDuration = 0.72f;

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

        // Стартовый слайд декодируется сразу для мгновенного входа, остальные — в фоне
        private void LoadSlideBitmaps(int startSlide)
        {
            if (_isEpilogue)
            {
                LoadSingleSlide(0, "SpaceInvaders.Resources.Images.slide_5.jpg");
                LoadSingleSlide(1, "SpaceInvaders.Resources.Images.slide_6.jpg");
                _epilogueVanguardBitmap = TryDecodeResource("SpaceInvaders.Resources.Images.player_ship_2.png");
                _epilogueSwiftBitmap = TryDecodeResource("SpaceInvaders.Resources.Images.player_ship_1.png");
                return;
            }

            LoadSingleSlide(startSlide, $"SpaceInvaders.Resources.Images.slide_{startSlide + 1}.jpg");

            Task.Run(() =>
            {
                for (int i = 0; i < 4; i++)
                {
                    if (_disposed) return;
                    if (i == startSlide) continue;
                    LoadSingleSlide(i, $"SpaceInvaders.Resources.Images.slide_{i + 1}.jpg");
                }
            });
        }

        private static SKBitmap TryDecodeResource(string resName)
        {
            var assembly = typeof(IntroSceneRenderer).GetTypeInfo().Assembly;
            try
            {
                using (var stream = assembly.GetManifestResourceStream(resName))
                {
                    return stream != null ? SKBitmap.Decode(stream) : null;
                }
            }
            catch
            {
                return null;
            }
        }

        private void LoadSingleSlide(int index, string resName)
        {
            var bmp = TryDecodeResource(resName);
            if (bmp == null) return;

            lock (_bitmapLock)
            {
                if (_disposed)
                {
                    bmp.Dispose();
                    return;
                }
                _slideBitmaps[index] = bmp;
            }
        }

        // Переключение слайда с запуском плавного перехода и сбросом локальных частиц
        public void SetSlide(int slideIndex)
        {
            if (slideIndex < 0 || slideIndex >= 4 || slideIndex == _currentSlide)
            {
                return;
            }

            _previousSlide = _currentSlide;
            _currentSlide = slideIndex;
            _transition = 0f;
            _particleTimer = 0f;
            _cableSparkTimer = 0f;

            for (int i = 0; i < _particles.Length; i++)
            {
                _particles[i].Life = 0f;
            }
        }

        public void Update(float dt)
        {
            _animTime += dt;

            if (_transition < 1f)
            {
                _transition += dt / TransitionDuration;
                if (_transition > 1f) _transition = 1f;
            }

            _background.Update(dt, 360f, 360f);
            UpdateSlideParticles(dt);
        }

        private void UpdateSlideParticles(float dt)
        {
            for (int i = 0; i < _particles.Length; i++)
            {
                if (_particles[i].Life > 0f)
                {
                    if (_particles[i].Kind == 1)
                    {
                        // Искры слегка ускоряются вниз под действием гравитации
                        _particles[i].Vy += 0.28f * dt;
                    }
                    _particles[i].NormX += _particles[i].Vx * dt;
                    _particles[i].NormY += _particles[i].Vy * dt;
                    _particles[i].Life -= dt;
                }
            }

            if (_currentSlide == 1)
            {
                return;
            }

            float interval = _currentSlide == 3 ? 0.028f : (_currentSlide == 2 ? 0.036f : 0.055f);
            _particleTimer += dt;
            if (_particleTimer >= interval)
            {
                _particleTimer = 0f;
                SpawnSlideParticle();
            }

            // Частые серии ярких искр от боковых кабелей на 1-м слайде
            if (_currentSlide == 0)
            {
                _cableSparkTimer += dt;
                if (_cableSparkTimer >= 0.42f)
                {
                    _cableSparkTimer = 0f;
                    SpawnCableBurst();
                }
            }
        }

        private void SpawnSlideParticle()
        {
            for (int i = 0; i < _particles.Length; i++)
            {
                if (_particles[i].Life > 0f) continue;

                switch (_currentSlide)
                {
                    case 0:
                        // Выразительный крио-туман из трещины стекла и по полу вокруг основания капсулы
                        bool fromCrack = (i % 3 != 0);
                        _particles[i] = new SlideParticle
                        {
                            NormX = fromCrack
                                ? (0.50f + ((float)_rng.NextDouble() - 0.3f) * 0.08f)
                                : (0.34f + (float)_rng.NextDouble() * 0.34f),
                            NormY = fromCrack
                                ? (0.40f + (float)_rng.NextDouble() * 0.04f)
                                : (0.49f + (float)_rng.NextDouble() * 0.05f),
                            Vx = fromCrack
                                ? (0.018f + (float)_rng.NextDouble() * 0.035f)
                                : (((float)_rng.NextDouble() - 0.5f) * 0.035f),
                            Vy = fromCrack
                                ? (0.035f + (float)_rng.NextDouble() * 0.035f)
                                : (-0.008f + (float)_rng.NextDouble() * 0.016f),
                            MaxLife = 1.9f + (float)_rng.NextDouble() * 1.1f,
                            Size = fromCrack ? (16f + (float)_rng.NextDouble() * 16f) : (24f + (float)_rng.NextDouble() * 18f),
                            Kind = 0
                        };
                        _particles[i].Life = _particles[i].MaxLife;
                        return;

                    case 2:
                        if (i % 3 != 2)
                        {
                            // Плотный дым, выходящий из-под шестиугольной панели корабля (слева, справа и снизу)
                            int zone = _rng.Next(3);
                            float sx, sy, vx, vy;
                            if (zone == 0)
                            {
                                sx = 0.22f + (float)_rng.NextDouble() * 0.08f;
                                sy = 0.48f + (float)_rng.NextDouble() * 0.07f;
                                vx = -0.025f - (float)_rng.NextDouble() * 0.025f;
                                vy = -0.014f - (float)_rng.NextDouble() * 0.014f;
                            }
                            else if (zone == 1)
                            {
                                sx = 0.70f + (float)_rng.NextDouble() * 0.08f;
                                sy = 0.48f + (float)_rng.NextDouble() * 0.07f;
                                vx = 0.025f + (float)_rng.NextDouble() * 0.025f;
                                vy = -0.014f - (float)_rng.NextDouble() * 0.014f;
                            }
                            else
                            {
                                sx = 0.34f + (float)_rng.NextDouble() * 0.32f;
                                sy = 0.53f + (float)_rng.NextDouble() * 0.03f;
                                vx = ((float)_rng.NextDouble() - 0.5f) * 0.035f;
                                vy = 0.010f + (float)_rng.NextDouble() * 0.015f;
                            }

                            _particles[i] = new SlideParticle
                            {
                                NormX = sx,
                                NormY = sy,
                                Vx = vx,
                                Vy = vy,
                                MaxLife = 2.0f + (float)_rng.NextDouble() * 1.0f,
                                Size = 22f + (float)_rng.NextDouble() * 18f,
                                Kind = 20
                            };
                        }
                        else if (i % 6 == 2)
                        {
                            // Пылинки в лучах верхних прожекторов
                            bool leftBeam = _rng.Next(2) == 0;
                            _particles[i] = new SlideParticle
                            {
                                NormX = leftBeam ? (0.24f + (float)_rng.NextDouble() * 0.16f) : (0.60f + (float)_rng.NextDouble() * 0.16f),
                                NormY = 0.08f + (float)_rng.NextDouble() * 0.22f,
                                Vx = ((float)_rng.NextDouble() - 0.5f) * 0.012f,
                                Vy = 0.012f + (float)_rng.NextDouble() * 0.012f,
                                MaxLife = 1.4f + (float)_rng.NextDouble() * 0.8f,
                                Size = 1.8f + (float)_rng.NextDouble() * 1.4f,
                                Kind = 21
                            };
                        }
                        else
                        {
                            // Искры прогрева двух хвостовых сопел
                            float nx = _rng.Next(2) == 0 ? 0.445f : 0.558f;
                            _particles[i] = new SlideParticle
                            {
                                NormX = nx + ((float)_rng.NextDouble() - 0.5f) * 0.018f,
                                NormY = 0.466f,
                                Vx = ((float)_rng.NextDouble() - 0.5f) * 0.025f,
                                Vy = 0.065f + (float)_rng.NextDouble() * 0.045f,
                                MaxLife = 0.45f + (float)_rng.NextDouble() * 0.25f,
                                Size = 2.0f + (float)_rng.NextDouble() * 1.5f,
                                Kind = 22
                            };
                        }
                        _particles[i].Life = _particles[i].MaxLife;
                        return;

                    case 3:
                        if (i % 2 == 0)
                        {
                            _particles[i] = new SlideParticle
                            {
                                NormX = 0.21f + (float)_rng.NextDouble() * 0.58f,
                                NormY = 0.02f,
                                Vx = 0f,
                                Vy = 0.48f + (float)_rng.NextDouble() * 0.35f,
                                MaxLife = 0.75f,
                                Size = 14f + (float)_rng.NextDouble() * 16f,
                                Kind = 30
                            };
                        }
                        else
                        {
                            float nx = _rng.Next(2) == 0 ? 0.432f : 0.568f;
                            _particles[i] = new SlideParticle
                            {
                                NormX = nx + ((float)_rng.NextDouble() - 0.5f) * 0.04f,
                                NormY = 0.592f,
                                Vx = ((float)_rng.NextDouble() - 0.5f) * 0.045f,
                                Vy = 0.19f + (float)_rng.NextDouble() * 0.14f,
                                MaxLife = 0.45f + (float)_rng.NextDouble() * 0.20f,
                                Size = 2.2f + (float)_rng.NextDouble() * 1.8f,
                                Kind = (_rng.Next(3) == 0) ? 32 : 31
                            };
                        }
                        _particles[i].Life = _particles[i].MaxLife;
                        return;
                }
            }
        }

        private void SpawnCableBurst()
        {
            int source = _rng.Next(3);
            float baseX, baseY, dirX;
            if (source == 0)
            {
                baseX = 0.24f;
                baseY = 0.35f;
                dirX = 1f;
            }
            else if (source == 1)
            {
                baseX = 0.76f;
                baseY = 0.39f;
                dirX = -1f;
            }
            else
            {
                baseX = 0.27f;
                baseY = 0.21f;
                dirX = 1f;
            }

            int spawned = 0;
            for (int i = 0; i < _particles.Length && spawned < 6; i++)
            {
                if (_particles[i].Life > 0f) continue;
                _particles[i] = new SlideParticle
                {
                    NormX = baseX + ((float)_rng.NextDouble() - 0.5f) * 0.02f,
                    NormY = baseY + ((float)_rng.NextDouble() - 0.5f) * 0.02f,
                    Vx = dirX * (0.04f + (float)_rng.NextDouble() * 0.09f) + ((float)_rng.NextDouble() - 0.5f) * 0.04f,
                    Vy = -0.03f + (float)_rng.NextDouble() * 0.12f,
                    MaxLife = 0.38f + (float)_rng.NextDouble() * 0.24f,
                    Size = 2.4f + (float)_rng.NextDouble() * 1.8f,
                    Kind = 1
                };
                _particles[i].Life = _particles[i].MaxLife;
                spawned++;
            }
        }

        // Отрисовка Зоны 2: слайды с живыми зонами, 75% снижением тряски и мягким переходом
        public void DrawScene(SKCanvas canvas, int width, int height)
        {
            if (canvas == null || width <= 0 || height <= 0)
            {
                return;
            }

            canvas.Clear(SpaceBackgroundRenderer.SpaceBgColor);
            _background.Draw(canvas, width, height);

            if (_transition < 1f && _previousSlide >= 0)
            {
                // Плавный S-образный переход (Cubic Ease-In-Out) с мягким кроссфейдом
                float t = _transition;
                float ease = t < 0.5f
                    ? 4f * t * t * t
                    : 1f - (float)Math.Pow(-2f * t + 2f, 3) / 2f;

                float outOffsetX = -ease * width * 0.075f;
                float outScale = 1.006f - ease * 0.025f;
                DrawSlideWithEffects(canvas, width, height, _previousSlide, 1f - ease, outOffsetX, 0f, outScale, false);

                float inOffsetX = (1f - ease) * width * 0.075f;
                float inScale = 1.030f - ease * 0.024f;
                DrawSlideWithEffects(canvas, width, height, _currentSlide, ease, inOffsetX, 0f, inScale, true);
            }
            else
            {
                GetSlideShake(_currentSlide, out float shakeX, out float shakeY);
                DrawSlideWithEffects(canvas, width, height, _currentSlide, 1f, shakeX, shakeY, 1.006f, true);
            }

            DrawEdgeVignette(canvas, width, height);
        }

        // Уменьшенная на 75% от исходной (в 2 раза мягче предыдущей) деликатная микровибрация
        private void GetSlideShake(int slideIndex, out float shakeX, out float shakeY)
        {
            switch (slideIndex)
            {
                case 0:
                    float alarmPulse = 0.35f + 0.65f * (0.5f + 0.5f * (float)Math.Sin(_animTime * 4.2f));
                    shakeX = (float)Math.Sin(_animTime * 23f) * 0.28f * alarmPulse;
                    shakeY = (float)Math.Cos(_animTime * 29f) * 0.38f * alarmPulse;
                    break;
                case 1:
                    shakeX = (float)Math.Sin(_animTime * 26f) * 0.15f;
                    shakeY = (float)Math.Cos(_animTime * 19f) * 0.20f;
                    break;
                case 2:
                    shakeX = (float)Math.Sin(_animTime * 31f) * 0.18f;
                    shakeY = (float)Math.Cos(_animTime * 37f) * 0.25f;
                    break;
                case 3:
                    shakeX = (float)Math.Sin(_animTime * 34f) * 0.35f;
                    shakeY = (float)Math.Cos(_animTime * 41f) * 0.45f;
                    break;
                default:
                    shakeX = 0f;
                    shakeY = 0f;
                    break;
            }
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
            if (slideIndex < 0 || slideIndex >= _slideBitmaps.Length || alpha <= 0.01f)
            {
                return;
            }

            SKBitmap bmp;
            lock (_bitmapLock)
            {
                bmp = _slideBitmaps[slideIndex];
            }
            if (bmp == null)
            {
                if (_isEpilogue)
                {
                    DrawEpilogueFallback(canvas, width, height, slideIndex, alpha);
                }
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

            _imagePaint.Color = new SKColor(255, 255, 255, (byte)(255 * alpha));
            canvas.DrawBitmap(bmp, srcRect, dstRect, _imagePaint);
            _imagePaint.Color = SKColors.White;

            DrawMappedSlideEffects(canvas, bmp, srcRect, dstRect, slideIndex, alpha, drawParticles);
        }

        // Процедурные сцены эпилога на орбитальной станции, если не добавлены slide_5.jpg / slide_6.jpg
        private void DrawEpilogueFallback(SKCanvas canvas, int width, int height, int slideIndex, float alpha)
        {
            float cx = width * 0.5f;
            float cy = height * 0.5f;

            if (slideIndex == 0)
            {
                // Слайд 5: побитый «Авангард» на буксирном луче у орбитальной станции
                float driftX = (float)Math.Sin(_animTime * 0.9f) * width * 0.03f;
                float driftY = (float)Math.Cos(_animTime * 1.1f) * height * 0.02f;

                _softGlowPaint.Color = new SKColor(56, 189, 248, (byte)(55 * alpha));
                canvas.DrawOval(width * 0.80f, height * 0.28f, width * 0.28f, height * 0.22f, _softGlowPaint);

                _linePaint.Color = new SKColor(56, 189, 248, (byte)(150 * alpha));
                _linePaint.StrokeWidth = 2.4f;
                canvas.DrawLine(cx + driftX, cy + driftY, width * 0.85f, height * 0.24f, _linePaint);

                if (_epilogueVanguardBitmap != null)
                {
                    float sw = Math.Min(width, height) * 0.42f;
                    float sh = sw * ((float)_epilogueVanguardBitmap.Height / _epilogueVanguardBitmap.Width);
                    canvas.Save();
                    canvas.Translate(cx + driftX, cy + driftY);
                    canvas.RotateDegrees(-18f + (float)Math.Sin(_animTime * 1.4f) * 3f);
                    _imagePaint.Color = new SKColor(180, 195, 210, (byte)(235 * alpha));
                    canvas.DrawBitmap(_epilogueVanguardBitmap, new SKRect(-sw * 0.5f, -sh * 0.5f, sw * 0.5f, sh * 0.5f), _imagePaint);
                    _imagePaint.Color = SKColors.White;
                    canvas.Restore();
                }

                float sparkBlink = 0.5f + 0.5f * (float)Math.Sin(_animTime * 18f);
                _softGlowPaint.Color = new SKColor(255, 130, 50, (byte)(170 * sparkBlink * alpha));
                canvas.DrawCircle(cx + driftX - 18f, cy + driftY + 12f, 16f, _softGlowPaint);
            }
            else
            {
                // Слайд 6: посадочная площадка дока и готовящийся к вылету «Стриж-1»
                _fxPaint.Color = new SKColor(22, 28, 42, (byte)(210 * alpha));
                canvas.DrawRect(width * 0.14f, height * 0.64f, width * 0.72f, height * 0.22f, _fxPaint);

                _softGlowPaint.Color = new SKColor(63, 185, 80, (byte)(65 * alpha));
                canvas.DrawOval(cx, height * 0.58f, width * 0.30f, height * 0.14f, _softGlowPaint);

                if (_epilogueSwiftBitmap != null)
                {
                    float sw = Math.Min(width, height) * 0.34f;
                    float sh = sw * ((float)_epilogueSwiftBitmap.Height / _epilogueSwiftBitmap.Width);
                    float hover = (float)Math.Sin(_animTime * 2.2f) * 4f;
                    _imagePaint.Color = new SKColor(255, 255, 255, (byte)(255 * alpha));
                    canvas.DrawBitmap(
                        _epilogueSwiftBitmap,
                        new SKRect(cx - sw * 0.5f, height * 0.45f - sh * 0.5f + hover, cx + sw * 0.5f, height * 0.45f + sh * 0.5f + hover),
                        _imagePaint);
                    _imagePaint.Color = SKColors.White;
                }
            }
        }

        private static float MapX(SKBitmap bmp, SKRect srcRect, SKRect dstRect, float normX)
        {
            return dstRect.Left + ((normX * bmp.Width - srcRect.Left) / srcRect.Width) * dstRect.Width;
        }

        private static float MapY(SKBitmap bmp, SKRect srcRect, SKRect dstRect, float normY)
        {
            return dstRect.Top + ((normY * bmp.Height - srcRect.Top) / srcRect.Height) * dstRect.Height;
        }

        private void DrawMappedSlideEffects(
            SKCanvas canvas,
            SKBitmap bmp,
            SKRect srcRect,
            SKRect dstRect,
            int slideIndex,
            float alpha,
            bool drawParticles)
        {
            if (_isEpilogue)
            {
                return;
            }

            float unitScale = dstRect.Width / Math.Max(1f, srcRect.Width);

            switch (slideIndex)
            {
                case 0:
                    DrawSlide1Effects(canvas, bmp, srcRect, dstRect, unitScale, alpha, drawParticles);
                    break;
                case 1:
                    DrawSlide2Effects(canvas, bmp, srcRect, dstRect, unitScale, alpha);
                    break;
                case 2:
                    DrawSlide3Effects(canvas, bmp, srcRect, dstRect, unitScale, alpha, drawParticles);
                    break;
                case 3:
                    DrawSlide4Effects(canvas, bmp, srcRect, dstRect, unitScale, alpha, drawParticles);
                    break;
            }
        }

        // Слайд 1: тревожный красный свет, густой крио-туман, зелёный диод + силуэт, яркие серии искр кабелей
        private void DrawSlide1Effects(SKCanvas canvas, SKBitmap bmp, SKRect srcRect, SKRect dstRect, float unitScale, float alpha, bool drawParticles)
        {
            float alarm = 0.5f + 0.5f * (float)Math.Sin(_animTime * 4.2f);

            using (var redShader = SKShader.CreateRadialGradient(
                new SKPoint(MapX(bmp, srcRect, dstRect, 0.50f), MapY(bmp, srcRect, dstRect, 0.14f)),
                dstRect.Width * 0.78f,
                new[] { new SKColor(255, 55, 45, (byte)((18 + 52 * alarm) * alpha)), SKColors.Transparent },
                null,
                SKShaderTileMode.Clamp))
            {
                _fxPaint.Shader = redShader;
                canvas.DrawRect(dstRect, _fxPaint);
                _fxPaint.Shader = null;
            }

            // Постоянная лёгкая дымка у основания капсулы для выразительного тумана
            float fogPulse = 0.65f + 0.35f * (float)Math.Sin(_animTime * 1.4f);
            float baseFogY = MapY(bmp, srcRect, dstRect, 0.525f);
            _softGlowPaint.Color = new SKColor(200, 228, 250, (byte)(44 * fogPulse * alpha));
            canvas.DrawOval(MapX(bmp, srcRect, dstRect, 0.42f), baseFogY, 210f * unitScale, 55f * unitScale, _softGlowPaint);
            canvas.DrawOval(MapX(bmp, srcRect, dstRect, 0.60f), baseFogY + 12f * unitScale, 230f * unitScale, 60f * unitScale, _softGlowPaint);

            // Зелёный светодиод и пробуждение силуэта
            float ledX = MapX(bmp, srcRect, dstRect, 0.500f);
            float ledY = MapY(bmp, srcRect, dstRect, 0.521f);
            float ledPulse = 0.4f + 0.6f * (0.5f + 0.5f * (float)Math.Sin(_animTime * 5.4f));
            _softGlowPaint.Color = new SKColor(65, 255, 130, (byte)(170 * ledPulse * alpha));
            canvas.DrawCircle(ledX, ledY, 16f * unitScale, _softGlowPaint);

            float glassX = MapX(bmp, srcRect, dstRect, 0.500f);
            float glassY = MapY(bmp, srcRect, dstRect, 0.340f);
            float wake = 0.5f + 0.5f * (float)Math.Sin(_animTime * 2.1f);
            _softGlowPaint.Color = new SKColor(165, 225, 255, (byte)((14 + 26 * wake) * alpha));
            canvas.DrawOval(glassX, glassY, 120f * unitScale, 190f * unitScale, _softGlowPaint);

            if (!drawParticles) return;

            for (int i = 0; i < _particles.Length; i++)
            {
                var p = _particles[i];
                if (p.Life <= 0f || p.MaxLife <= 0f) continue;
                float ratio = p.Life / p.MaxLife;
                float px = MapX(bmp, srcRect, dstRect, p.NormX);
                float py = MapY(bmp, srcRect, dstRect, p.NormY);

                if (p.Kind == 0)
                {
                    byte a = (byte)(68 * Math.Sin(ratio * Math.PI) * alpha);
                    _softGlowPaint.Color = new SKColor(215, 238, 255, a);
                    canvas.DrawCircle(px, py, p.Size * (1.35f - ratio * 0.35f), _softGlowPaint);
                }
                else if (p.Kind == 1)
                {
                    // Яркий шлейф искры и горячее ядро
                    float tailX = px - p.Vx * dstRect.Width * 0.045f;
                    float tailY = py - p.Vy * dstRect.Height * 0.045f;
                    _linePaint.StrokeWidth = Math.Max(1.4f, p.Size * 0.55f);
                    _linePaint.Color = new SKColor(255, 165, 55, (byte)(210 * ratio * alpha));
                    canvas.DrawLine(tailX, tailY, px, py, _linePaint);

                    _fxPaint.Color = new SKColor(255, 240, 195, (byte)(250 * ratio * alpha));
                    canvas.DrawCircle(px, py, p.Size * 0.72f * ratio, _fxPaint);
                }
            }
        }

        // Слайд 2: усиленная анимация всех колец, пульс визора, помехи голограммы, курсор и огни ангара
        private void DrawSlide2Effects(SKCanvas canvas, SKBitmap bmp, SKRect srcRect, SKRect dstRect, float unitScale, float alpha)
        {
            float cx = MapX(bmp, srcRect, dstRect, 0.500f);
            float cy = MapY(bmp, srcRect, dstRect, 0.275f);

            // Параметры периодических радиопомех голограммы (не трогают стены ангара и текст терминала)
            float interferenceCycle = _animTime % 2.9f;
            bool inInterference = interferenceCycle > 2.35f && interferenceCycle < 2.80f;
            float holoAlpha = 1.0f;
            float holoJitterX = 0f;
            if (inInterference)
            {
                float wave = (float)Math.Sin(_animTime * 68f);
                holoAlpha = wave > 0.15f ? 0.35f : (wave < -0.35f ? 0.65f : 1.0f);
                holoJitterX = (float)Math.Sin(_animTime * 92f) * 6f * unitScale;
            }

            // 1. Пульс циановой (слева) и янтарной (справа) половин визора ИИ
            float eyePulse = 0.5f + 0.5f * (float)Math.Sin(_animTime * 3.8f);
            _softGlowPaint.Color = new SKColor(56, 215, 255, (byte)((30 + 48 * eyePulse) * holoAlpha * alpha));
            canvas.DrawOval(cx - 75f * unitScale + holoJitterX, cy + 5f * unitScale, 92f * unitScale, 42f * unitScale, _softGlowPaint);

            _softGlowPaint.Color = new SKColor(255, 185, 65, (byte)((30 + 48 * (1f - eyePulse * 0.5f)) * holoAlpha * alpha));
            canvas.DrawOval(cx + 75f * unitScale + holoJitterX, cy + 5f * unitScale, 92f * unitScale, 42f * unitScale, _softGlowPaint);

            // 2. Четыре концентрических вращающихся слоя колец вокруг голограммы
            float r1 = 448f * unitScale;
            float r2 = 415f * unitScale;
            float r3 = 382f * unitScale;
            float r4 = 345f * unitScale;

            float rot1 = (_animTime * 34f) % 360f;
            float rot2 = (-(_animTime * 52f)) % 360f;
            float rot3 = (_animTime * 74f) % 360f;
            float rot4 = (-(_animTime * 24f)) % 360f;

            float ringCx = cx + holoJitterX * 0.5f;

            // Слой 1: внешние циановые дуги + орбитальные маркеры-точки
            _linePaint.StrokeWidth = Math.Max(2.0f, 3.6f * unitScale);
            _linePaint.Color = new SKColor(95, 238, 255, (byte)(175 * holoAlpha * alpha));
            var oval1 = new SKRect(ringCx - r1, cy - r1, ringCx + r1, cy + r1);
            for (int k = 0; k < 3; k++)
            {
                canvas.DrawArc(oval1, rot1 + k * 120f, 44f, false, _linePaint);
                float rad = (rot1 + k * 120f + 54f) * (float)(Math.PI / 180.0);
                _fxPaint.Color = new SKColor(175, 250, 255, (byte)(210 * holoAlpha * alpha));
                canvas.DrawCircle(ringCx + (float)Math.Cos(rad) * r1, cy + (float)Math.Sin(rad) * r1, 3.8f * unitScale, _fxPaint);
            }

            // Слой 2: среднее встречное кольцо (янтарный + циан)
            _linePaint.StrokeWidth = Math.Max(1.8f, 3.0f * unitScale);
            _linePaint.Color = new SKColor(255, 200, 95, (byte)(145 * holoAlpha * alpha));
            var oval2 = new SKRect(ringCx - r2, cy - r2, ringCx + r2, cy + r2);
            for (int k = 0; k < 4; k++)
            {
                canvas.DrawArc(oval2, rot2 + k * 90f, 32f, false, _linePaint);
            }

            // Слой 3: быстрые тонкие секторы сканирования
            _linePaint.StrokeWidth = Math.Max(1.4f, 2.2f * unitScale);
            _linePaint.Color = new SKColor(125, 245, 255, (byte)(155 * holoAlpha * alpha));
            var oval3 = new SKRect(ringCx - r3, cy - r3, ringCx + r3, cy + r3);
            for (int k = 0; k < 6; k++)
            {
                canvas.DrawArc(oval3, rot3 + k * 60f, 20f, false, _linePaint);
            }

            // Слой 4: внутренний пунктир у самого шестиугольника
            _linePaint.Color = new SKColor(255, 215, 130, (byte)(110 * holoAlpha * alpha));
            var oval4 = new SKRect(ringCx - r4, cy - r4, ringCx + r4, cy + r4);
            for (int k = 0; k < 8; k++)
            {
                canvas.DrawArc(oval4, rot4 + k * 45f, 14f, false, _linePaint);
            }

            // Эффект мерцающих помех строго внутри круга голограммы
            if (inInterference)
            {
                canvas.Save();
                _hexPath.Reset();
                _hexPath.AddCircle(cx, cy, r1 * 1.02f);
                canvas.ClipPath(_hexPath);

                // Кратковременное затухание самой проекции и 2 полосы сдвига изображения
                byte dimAlpha = (byte)((1f - holoAlpha) * 165f * alpha);
                _fxPaint.Color = new SKColor(5, 10, 20, dimAlpha);
                canvas.DrawCircle(cx, cy, r1 * 1.02f, _fxPaint);

                float barY1 = cy + (float)Math.Sin(_animTime * 47f) * r3 * 0.7f;
                float barY2 = cy + (float)Math.Cos(_animTime * 61f) * r3 * 0.55f;
                _fxPaint.Color = new SKColor(145, 240, 255, (byte)(75 * alpha));
                canvas.DrawRect(cx - r1, barY1, r1 * 2f, 6f * unitScale, _fxPaint);
                _fxPaint.Color = new SKColor(255, 205, 110, (byte)(60 * alpha));
                canvas.DrawRect(cx - r1, barY2, r1 * 2f, 4f * unitScale, _fxPaint);

                if (srcRect.Height > 0 && dstRect.Height > 0)
                {
                    float frac = 0.25f + 0.08f * (float)Math.Sin(_animTime * 53f);
                    var sSlice = new SKRect(
                        srcRect.Left,
                        srcRect.Top + srcRect.Height * frac,
                        srcRect.Right,
                        srcRect.Top + srcRect.Height * (frac + 0.035f));
                    var dSlice = new SKRect(
                        dstRect.Left + holoJitterX * 1.8f,
                        dstRect.Top + dstRect.Height * frac,
                        dstRect.Right + holoJitterX * 1.8f,
                        dstRect.Top + dstRect.Height * (frac + 0.035f));
                    _imagePaint.Color = new SKColor(255, 255, 255, (byte)(190 * alpha));
                    canvas.DrawBitmap(bmp, sSlice, dSlice, _imagePaint);
                    _imagePaint.Color = SKColors.White;
                }

                canvas.Restore();
            }

            // 4. Мигающий курсор в терминале MOOD: IRRITATED и синие маячки ангара
            bool cursorOn = ((int)(_animTime * 2.4f)) % 2 == 0;
            if (cursorOn)
            {
                float curX = MapX(bmp, srcRect, dstRect, 0.808f);
                float curY = MapY(bmp, srcRect, dstRect, 0.488f);
                _fxPaint.Color = new SKColor(85, 235, 255, (byte)(215 * alpha));
                canvas.DrawRect(curX, curY - 11f * unitScale, 10f * unitScale, 20f * unitScale, _fxPaint);
            }

            float lampPulse = 0.35f + 0.65f * (0.5f + 0.5f * (float)Math.Sin(_animTime * 2.6f));
            _softGlowPaint.Color = new SKColor(50, 155, 255, (byte)(95 * lampPulse * alpha));
            canvas.DrawCircle(MapX(bmp, srcRect, dstRect, 0.082f), MapY(bmp, srcRect, dstRect, 0.435f), 14f * unitScale, _softGlowPaint);
            canvas.DrawCircle(MapX(bmp, srcRect, dstRect, 0.530f), MapY(bmp, srcRect, dstRect, 0.456f), 14f * unitScale, _softGlowPaint);
            _softGlowPaint.Color = new SKColor(50, 155, 255, (byte)(95 * (1f - lampPulse * 0.6f) * alpha));
            canvas.DrawCircle(MapX(bmp, srcRect, dstRect, 0.812f), MapY(bmp, srcRect, dstRect, 0.378f), 12f * unitScale, _softGlowPaint);
        }

        // Слайд 3: прогрев сопел, редкое затухание прожекторов с миганием и много дыма из-под панели
        private void DrawSlide3Effects(SKCanvas canvas, SKBitmap bmp, SKRect srcRect, SKRect dstRect, float unitScale, float alpha, bool drawParticles)
        {
            // 1. Мерцание плазмы в двух соплах
            float flicker = 0.72f + 0.28f * (float)Math.Sin(_animTime * 28f);
            float lnX = MapX(bmp, srcRect, dstRect, 0.445f);
            float lnY = MapY(bmp, srcRect, dstRect, 0.464f);
            float rnX = MapX(bmp, srcRect, dstRect, 0.558f);
            float rnY = MapY(bmp, srcRect, dstRect, 0.465f);

            _softGlowPaint.Color = new SKColor(56, 225, 255, (byte)(105 * flicker * alpha));
            canvas.DrawOval(lnX, lnY + 18f * unitScale, 28f * unitScale, 42f * flicker * unitScale, _softGlowPaint);
            canvas.DrawOval(rnX, rnY + 18f * unitScale, 28f * unitScale, 42f * flicker * unitScale, _softGlowPaint);

            // 2. Мягкое ровное дыхание верхних бирюзовых прожекторов без мигания
            float beamPulse = 0.5f + 0.5f * (float)Math.Sin(_animTime * 2.2f);
            byte beamA = (byte)((22 + 30 * beamPulse) * alpha);
            _softGlowPaint.Color = new SKColor(70, 225, 255, beamA);
            canvas.DrawOval(MapX(bmp, srcRect, dstRect, 0.29f), MapY(bmp, srcRect, dstRect, 0.14f), 95f * unitScale, 160f * unitScale, _softGlowPaint);
            canvas.DrawOval(MapX(bmp, srcRect, dstRect, 0.71f), MapY(bmp, srcRect, dstRect, 0.14f), 95f * unitScale, 160f * unitScale, _softGlowPaint);

            // Постоянная дымка вдоль нижней и боковых кромок панели под звездолётом
            float steamPulse = 0.65f + 0.35f * (float)Math.Sin(_animTime * 1.6f);
            _softGlowPaint.Color = new SKColor(185, 208, 228, (byte)(48 * steamPulse * alpha));
            canvas.DrawOval(MapX(bmp, srcRect, dstRect, 0.23f), MapY(bmp, srcRect, dstRect, 0.51f), 175f * unitScale, 68f * unitScale, _softGlowPaint);
            canvas.DrawOval(MapX(bmp, srcRect, dstRect, 0.77f), MapY(bmp, srcRect, dstRect, 0.51f), 175f * unitScale, 68f * unitScale, _softGlowPaint);
            canvas.DrawOval(MapX(bmp, srcRect, dstRect, 0.50f), MapY(bmp, srcRect, dstRect, 0.56f), 220f * unitScale, 52f * unitScale, _softGlowPaint);

            if (!drawParticles) return;

            for (int i = 0; i < _particles.Length; i++)
            {
                var p = _particles[i];
                if (p.Life <= 0f || p.MaxLife <= 0f) continue;
                float ratio = p.Life / p.MaxLife;
                float px = MapX(bmp, srcRect, dstRect, p.NormX);
                float py = MapY(bmp, srcRect, dstRect, p.NormY);

                if (p.Kind == 20)
                {
                    byte a = (byte)(66 * Math.Sin(ratio * Math.PI) * alpha);
                    _softGlowPaint.Color = new SKColor(195, 218, 238, a);
                    canvas.DrawCircle(px, py, p.Size * (1.35f - ratio * 0.3f), _softGlowPaint);
                }
                else if (p.Kind == 21)
                {
                    byte a = (byte)(145 * Math.Sin(ratio * Math.PI) * alpha);
                    _fxPaint.Color = new SKColor(150, 240, 255, a);
                    canvas.DrawCircle(px, py, p.Size, _fxPaint);
                }
                else if (p.Kind == 22)
                {
                    _fxPaint.Color = new SKColor(95, 235, 255, (byte)(215 * ratio * alpha));
                    canvas.DrawCircle(px, py, p.Size * ratio, _fxPaint);
                }
            }
        }

        // Слайд 4: форсаж сопел + искры, бегущие лампы шлюза, вспышка прорыва, звёздные штрихи и туманность
        private void DrawSlide4Effects(SKCanvas canvas, SKBitmap bmp, SKRect srcRect, SKRect dstRect, float unitScale, float alpha, bool drawParticles)
        {
            float flicker = 0.75f + 0.25f * (float)Math.Sin(_animTime * 36f);

            float nebPulse = 0.5f + 0.5f * (float)Math.Sin(_animTime * 2.5f);
            _softGlowPaint.Color = new SKColor(95, 195, 255, (byte)((22 + 30 * nebPulse) * alpha));
            canvas.DrawOval(MapX(bmp, srcRect, dstRect, 0.52f), MapY(bmp, srcRect, dstRect, 0.25f), 220f * unitScale, 240f * unitScale, _softGlowPaint);

            float lnX = MapX(bmp, srcRect, dstRect, 0.432f);
            float lnY = MapY(bmp, srcRect, dstRect, 0.592f);
            float rnX = MapX(bmp, srcRect, dstRect, 0.568f);
            float rnY = MapY(bmp, srcRect, dstRect, 0.591f);

            _softGlowPaint.Color = new SKColor(75, 230, 255, (byte)(120 * flicker * alpha));
            canvas.DrawOval(lnX, lnY + 45f * unitScale, 36f * unitScale, 90f * flicker * unitScale, _softGlowPaint);
            canvas.DrawOval(rnX, rnY + 45f * unitScale, 36f * unitScale, 90f * flicker * unitScale, _softGlowPaint);

            float flarePulse = 0.65f + 0.35f * (float)Math.Sin(_animTime * 12f);
            float flareY = MapY(bmp, srcRect, dstRect, 0.602f);
            using (var flareShader = SKShader.CreateLinearGradient(
                new SKPoint(MapX(bmp, srcRect, dstRect, 0.16f), flareY),
                new SKPoint(MapX(bmp, srcRect, dstRect, 0.84f), flareY),
                new[] { SKColors.Transparent, new SKColor(145, 240, 255, (byte)(130 * flarePulse * alpha)), SKColors.Transparent },
                null,
                SKShaderTileMode.Clamp))
            {
                _fxPaint.Shader = flareShader;
                canvas.DrawRect(dstRect.Left, flareY - 8f * unitScale, dstRect.Width, 16f * unitScale, _fxPaint);
                _fxPaint.Shader = null;
            }

            float chase1 = 0.5f + 0.5f * (float)Math.Sin(_animTime * 8.5f);
            float chase2 = 0.5f + 0.5f * (float)Math.Sin(_animTime * 8.5f + 1.8f);
            _softGlowPaint.Color = new SKColor(65, 230, 255, (byte)(95 * chase1 * alpha));
            canvas.DrawOval(MapX(bmp, srcRect, dstRect, 0.054f), MapY(bmp, srcRect, dstRect, 0.401f), 28f * unitScale, 70f * unitScale, _softGlowPaint);
            canvas.DrawOval(MapX(bmp, srcRect, dstRect, 0.943f), MapY(bmp, srcRect, dstRect, 0.404f), 28f * unitScale, 70f * unitScale, _softGlowPaint);

            _softGlowPaint.Color = new SKColor(255, 165, 55, (byte)(85 * chase2 * alpha));
            canvas.DrawOval(MapX(bmp, srcRect, dstRect, 0.068f), MapY(bmp, srcRect, dstRect, 0.505f), 24f * unitScale, 50f * unitScale, _softGlowPaint);
            canvas.DrawOval(MapX(bmp, srcRect, dstRect, 0.932f), MapY(bmp, srcRect, dstRect, 0.505f), 24f * unitScale, 50f * unitScale, _softGlowPaint);

            if (!drawParticles) return;

            for (int i = 0; i < _particles.Length; i++)
            {
                var p = _particles[i];
                if (p.Life <= 0f || p.MaxLife <= 0f) continue;
                float ratio = p.Life / p.MaxLife;
                float px = MapX(bmp, srcRect, dstRect, p.NormX);
                float py = MapY(bmp, srcRect, dstRect, p.NormY);

                if (p.Kind == 30)
                {
                    _linePaint.Color = new SKColor(175, 240, 255, (byte)(155 * ratio * alpha));
                    _linePaint.StrokeWidth = 1.6f;
                    canvas.DrawLine(px, py, px, py + p.Size, _linePaint);
                }
                else if (p.Kind == 31)
                {
                    _fxPaint.Color = new SKColor(115, 240, 255, (byte)(220 * ratio * alpha));
                    canvas.DrawCircle(px, py, p.Size * ratio, _fxPaint);
                }
                else if (p.Kind == 32)
                {
                    _fxPaint.Color = new SKColor(255, 175, 70, (byte)(220 * ratio * alpha));
                    canvas.DrawCircle(px, py, p.Size * ratio, _fxPaint);
                }
            }
        }

        // Мягкая виньетка сверху и снизу в цвет #050811
        private void DrawEdgeVignette(SKCanvas canvas, int w, int h)
        {
            var bg = SpaceBackgroundRenderer.SpaceBgColor;
            var transparent = new SKColor(bg.Red, bg.Green, bg.Blue, 0);

            using (var topGrad = SKShader.CreateLinearGradient(
                new SKPoint(0, 0),
                new SKPoint(0, h * 0.16f),
                new[] { bg, transparent },
                null,
                SKShaderTileMode.Clamp))
            {
                _vignettePaint.Shader = topGrad;
                canvas.DrawRect(0, 0, w, h * 0.16f, _vignettePaint);
            }

            using (var botGrad = SKShader.CreateLinearGradient(
                new SKPoint(0, h * 0.74f),
                new SKPoint(0, h),
                new[] { transparent, bg },
                null,
                SKShaderTileMode.Clamp))
            {
                _vignettePaint.Shader = botGrad;
                canvas.DrawRect(0, h * 0.74f, w, h * 0.26f, _vignettePaint);
            }

            _vignettePaint.Shader = null;
        }

        // Отрисовка анимированного шестиугольного «глаза» и эквалайзера ИИ «Арес-2»
        public void DrawAiAvatar(SKCanvas canvas, int width, int height, SlideMood mood, bool isSpeaking)
        {
            if (canvas == null || width <= 0 || height <= 0)
            {
                return;
            }

            canvas.Clear(SKColors.Transparent);

            SKColor primary;
            switch (mood)
            {
                case SlideMood.Alert:
                    primary = new SKColor(248, 81, 73);
                    break;
                case SlideMood.Irritated:
                    primary = new SKColor(210, 153, 34);
                    break;
                case SlideMood.Launch:
                    primary = new SKColor(63, 185, 80);
                    break;
                case SlideMood.Prototype:
                default:
                    primary = new SKColor(56, 189, 248);
                    break;
            }

            float cx = width * 0.5f;
            float cy = height * 0.42f;
            float r = Math.Min(width, height) * 0.34f;
            float pulse = 0.8f + 0.2f * (float)Math.Sin(_animTime * (isSpeaking ? 12f : 3f));

            _hexPath.Reset();
            for (int i = 0; i < 6; i++)
            {
                float angle = (float)(Math.PI / 6.0 + i * Math.PI / 3.0);
                float px = cx + (float)Math.Cos(angle) * r;
                float py = cy + (float)Math.Sin(angle) * r;
                if (i == 0) _hexPath.MoveTo(px, py);
                else _hexPath.LineTo(px, py);
            }
            _hexPath.Close();

            _fxPaint.Color = new SKColor(primary.Red, primary.Green, primary.Blue, (byte)(35 * pulse));
            canvas.DrawPath(_hexPath, _fxPaint);

            _linePaint.Color = new SKColor(primary.Red, primary.Green, primary.Blue, (byte)(210 * pulse));
            _linePaint.StrokeWidth = Math.Max(1.8f, r * 0.14f);
            canvas.DrawPath(_hexPath, _linePaint);

            float eyeW = r * 1.05f;
            float eyeH = r * 0.34f * (isSpeaking ? (0.85f + 0.25f * (float)Math.Abs(Math.Sin(_animTime * 14f))) : 1f);
            _fxPaint.Color = primary;
            canvas.DrawRoundRect(cx - eyeW * 0.5f, cy - eyeH * 0.5f, eyeW, eyeH, eyeH * 0.45f, eyeH * 0.45f, _fxPaint);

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
                _fxPaint.Color = new SKColor(primary.Red, primary.Green, primary.Blue, 220);
                canvas.DrawRoundRect(bx, eqY - bh, barW, bh, 1.5f, 1.5f, _fxPaint);
            }
        }

        public void Dispose()
        {
            lock (_bitmapLock)
            {
                _disposed = true;
                for (int i = 0; i < _slideBitmaps.Length; i++)
                {
                    _slideBitmaps[i]?.Dispose();
                    _slideBitmaps[i] = null;
                }
                _epilogueVanguardBitmap?.Dispose();
                _epilogueVanguardBitmap = null;
                _epilogueSwiftBitmap?.Dispose();
                _epilogueSwiftBitmap = null;
            }
        }
    }
}
