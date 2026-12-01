using System;
using SkiaSharp;

namespace SpaceInvaders.Rendering.Intro
{
    // Слайд 1: тревожный свет, крио-туман, диод капсулы и искры кабелей
    public class Slide1CryoEffect : IIntroSlideEffect
    {
        private float _particleTimer;
        private float _cableSparkTimer;

        public void Update(float dt, float animTime, SlideParticleSystem particles)
        {
            _particleTimer += dt;
            if (_particleTimer >= 0.055f)
            {
                _particleTimer = 0f;
                SpawnParticle(particles);
            }

            _cableSparkTimer += dt;
            if (_cableSparkTimer >= 0.42f)
            {
                _cableSparkTimer = 0f;
                SpawnCableBurst(particles);
            }
        }

        public void GetShake(float animTime, out float shakeX, out float shakeY)
        {
            float alarmPulse = 0.35f + 0.65f * (0.5f + 0.5f * (float)Math.Sin(animTime * 4.2f));
            shakeX = (float)Math.Sin(animTime * 23f) * 0.28f * alarmPulse;
            shakeY = (float)Math.Cos(animTime * 29f) * 0.38f * alarmPulse;
        }

        public void Draw(SKCanvas canvas, SKBitmap bmp, SKRect srcRect, SKRect dstRect, float unitScale, float alpha, float animTime, bool drawParticles, SlideParticleSystem particles, IntroEffectPalette palette)
        {
            float alarm = 0.5f + 0.5f * (float)Math.Sin(animTime * 4.2f);
            using (var redShader = SKShader.CreateRadialGradient(
                new SKPoint(SlideParticleSystem.MapX(bmp, srcRect, dstRect, 0.50f), SlideParticleSystem.MapY(bmp, srcRect, dstRect, 0.14f)),
                dstRect.Width * 0.78f,
                new[] { new SKColor(255, 55, 45, (byte)((18 + 52 * alarm) * alpha)), SKColors.Transparent },
                null,
                SKShaderTileMode.Clamp))
            {
                palette.FxPaint.Shader = redShader;
                canvas.DrawRect(dstRect, palette.FxPaint);
                palette.FxPaint.Shader = null;
            }

            float fogPulse = 0.65f + 0.35f * (float)Math.Sin(animTime * 1.4f);
            float baseFogY = SlideParticleSystem.MapY(bmp, srcRect, dstRect, 0.525f);
            palette.SoftGlowPaint.Color = new SKColor(200, 228, 250, (byte)(44 * fogPulse * alpha));
            canvas.DrawOval(SlideParticleSystem.MapX(bmp, srcRect, dstRect, 0.42f), baseFogY, 210f * unitScale, 55f * unitScale, palette.SoftGlowPaint);
            canvas.DrawOval(SlideParticleSystem.MapX(bmp, srcRect, dstRect, 0.60f), baseFogY + 12f * unitScale, 230f * unitScale, 60f * unitScale, palette.SoftGlowPaint);

            float ledPulse = 0.4f + 0.6f * (0.5f + 0.5f * (float)Math.Sin(animTime * 5.4f));
            palette.SoftGlowPaint.Color = new SKColor(65, 255, 130, (byte)(170 * ledPulse * alpha));
            canvas.DrawCircle(SlideParticleSystem.MapX(bmp, srcRect, dstRect, 0.500f), SlideParticleSystem.MapY(bmp, srcRect, dstRect, 0.521f), 16f * unitScale, palette.SoftGlowPaint);

            float wake = 0.5f + 0.5f * (float)Math.Sin(animTime * 2.1f);
            palette.SoftGlowPaint.Color = new SKColor(165, 225, 255, (byte)((14 + 26 * wake) * alpha));
            canvas.DrawOval(SlideParticleSystem.MapX(bmp, srcRect, dstRect, 0.500f), SlideParticleSystem.MapY(bmp, srcRect, dstRect, 0.340f), 120f * unitScale, 190f * unitScale, palette.SoftGlowPaint);

            if (!drawParticles) return;

            var list = particles.Items;
            for (int i = 0; i < list.Length; i++)
            {
                var p = list[i];
                if (p.Life <= 0f || p.MaxLife <= 0f) continue;
                float ratio = p.Life / p.MaxLife;
                float px = SlideParticleSystem.MapX(bmp, srcRect, dstRect, p.NormX);
                float py = SlideParticleSystem.MapY(bmp, srcRect, dstRect, p.NormY);

                if (p.Kind == 0)
                {
                    byte a = (byte)(68 * Math.Sin(ratio * Math.PI) * alpha);
                    palette.SoftGlowPaint.Color = new SKColor(215, 238, 255, a);
                    canvas.DrawCircle(px, py, p.Size * (1.35f - ratio * 0.35f), palette.SoftGlowPaint);
                }
                else if (p.Kind == 1)
                {
                    float tailX = px - p.Vx * dstRect.Width * 0.045f;
                    float tailY = py - p.Vy * dstRect.Height * 0.045f;
                    palette.LinePaint.StrokeWidth = Math.Max(1.4f, p.Size * 0.55f);
                    palette.LinePaint.Color = new SKColor(255, 165, 55, (byte)(210 * ratio * alpha));
                    canvas.DrawLine(tailX, tailY, px, py, palette.LinePaint);

                    palette.FxPaint.Color = new SKColor(255, 240, 195, (byte)(250 * ratio * alpha));
                    canvas.DrawCircle(px, py, p.Size * 0.72f * ratio, palette.FxPaint);
                }
            }
        }

        private static void SpawnParticle(SlideParticleSystem particles)
        {
            int idx = particles.FindFreeSlot();
            if (idx < 0) return;

            var rng = particles.Rng;
            bool fromCrack = (idx % 3 != 0);
            float maxLife = 1.9f + (float)rng.NextDouble() * 1.1f;
            particles.Items[idx] = new SlideParticle
            {
                NormX = fromCrack ? (0.50f + ((float)rng.NextDouble() - 0.3f) * 0.08f) : (0.34f + (float)rng.NextDouble() * 0.34f),
                NormY = fromCrack ? (0.40f + (float)rng.NextDouble() * 0.04f) : (0.49f + (float)rng.NextDouble() * 0.05f),
                Vx = fromCrack ? (0.018f + (float)rng.NextDouble() * 0.035f) : (((float)rng.NextDouble() - 0.5f) * 0.035f),
                Vy = fromCrack ? (0.035f + (float)rng.NextDouble() * 0.035f) : (-0.008f + (float)rng.NextDouble() * 0.016f),
                MaxLife = maxLife,
                Life = maxLife,
                Size = fromCrack ? (16f + (float)rng.NextDouble() * 16f) : (24f + (float)rng.NextDouble() * 18f),
                Kind = 0
            };
        }

        private static void SpawnCableBurst(SlideParticleSystem particles)
        {
            var rng = particles.Rng;
            int source = rng.Next(3);
            float baseX = source == 0 ? 0.24f : (source == 1 ? 0.76f : 0.27f);
            float baseY = source == 0 ? 0.35f : (source == 1 ? 0.39f : 0.21f);
            float dirX = source == 1 ? -1f : 1f;

            int spawned = 0;
            for (int i = 0; i < particles.Items.Length && spawned < 6; i++)
            {
                if (particles.Items[i].Life > 0f) continue;
                float maxLife = 0.38f + (float)rng.NextDouble() * 0.24f;
                particles.Items[i] = new SlideParticle
                {
                    NormX = baseX + ((float)rng.NextDouble() - 0.5f) * 0.02f,
                    NormY = baseY + ((float)rng.NextDouble() - 0.5f) * 0.02f,
                    Vx = dirX * (0.04f + (float)rng.NextDouble() * 0.09f) + ((float)rng.NextDouble() - 0.5f) * 0.04f,
                    Vy = -0.03f + (float)rng.NextDouble() * 0.12f,
                    MaxLife = maxLife,
                    Life = maxLife,
                    Size = 2.4f + (float)rng.NextDouble() * 1.8f,
                    Kind = 1
                };
                spawned++;
            }
        }
    }

    // Слайд 2: голограмма ИИ «Арес-2», 4 кольца сканирования и радиопомехи
    public class Slide2HologramEffect : IIntroSlideEffect
    {
        public void Update(float dt, float animTime, SlideParticleSystem particles)
        {
        }

        public void GetShake(float animTime, out float shakeX, out float shakeY)
        {
            shakeX = (float)Math.Sin(animTime * 26f) * 0.15f;
            shakeY = (float)Math.Cos(animTime * 19f) * 0.20f;
        }

        public void Draw(SKCanvas canvas, SKBitmap bmp, SKRect srcRect, SKRect dstRect, float unitScale, float alpha, float animTime, bool drawParticles, SlideParticleSystem particles, IntroEffectPalette palette)
        {
            float cx = SlideParticleSystem.MapX(bmp, srcRect, dstRect, 0.500f);
            float cy = SlideParticleSystem.MapY(bmp, srcRect, dstRect, 0.275f);

            float interferenceCycle = animTime % 2.9f;
            bool inInterference = interferenceCycle > 2.35f && interferenceCycle < 2.80f;
            float holoAlpha = 1.0f;
            float holoJitterX = 0f;
            if (inInterference)
            {
                float wave = (float)Math.Sin(animTime * 68f);
                holoAlpha = wave > 0.15f ? 0.35f : (wave < -0.35f ? 0.65f : 1.0f);
                holoJitterX = (float)Math.Sin(animTime * 92f) * 6f * unitScale;
            }

            float eyePulse = 0.5f + 0.5f * (float)Math.Sin(animTime * 3.8f);
            palette.SoftGlowPaint.Color = new SKColor(56, 215, 255, (byte)((30 + 48 * eyePulse) * holoAlpha * alpha));
            canvas.DrawOval(cx - 75f * unitScale + holoJitterX, cy + 5f * unitScale, 92f * unitScale, 42f * unitScale, palette.SoftGlowPaint);
            palette.SoftGlowPaint.Color = new SKColor(255, 185, 65, (byte)((30 + 48 * (1f - eyePulse * 0.5f)) * holoAlpha * alpha));
            canvas.DrawOval(cx + 75f * unitScale + holoJitterX, cy + 5f * unitScale, 92f * unitScale, 42f * unitScale, palette.SoftGlowPaint);

            float r1 = 448f * unitScale;
            float r2 = 415f * unitScale;
            float r3 = 382f * unitScale;
            float r4 = 345f * unitScale;
            float ringCx = cx + holoJitterX * 0.5f;

            float rot1 = (animTime * 34f) % 360f;
            float rot2 = (-(animTime * 52f)) % 360f;
            float rot3 = (animTime * 74f) % 360f;
            float rot4 = (-(animTime * 24f)) % 360f;

            palette.LinePaint.StrokeWidth = Math.Max(2.0f, 3.6f * unitScale);
            palette.LinePaint.Color = new SKColor(95, 238, 255, (byte)(175 * holoAlpha * alpha));
            var oval1 = new SKRect(ringCx - r1, cy - r1, ringCx + r1, cy + r1);
            for (int k = 0; k < 3; k++)
            {
                canvas.DrawArc(oval1, rot1 + k * 120f, 44f, false, palette.LinePaint);
                float rad = (rot1 + k * 120f + 54f) * (float)(Math.PI / 180.0);
                palette.FxPaint.Color = new SKColor(175, 250, 255, (byte)(210 * holoAlpha * alpha));
                canvas.DrawCircle(ringCx + (float)Math.Cos(rad) * r1, cy + (float)Math.Sin(rad) * r1, 3.8f * unitScale, palette.FxPaint);
            }

            DrawArcRing(canvas, ringCx, cy, r2, rot2, 4, 32f, Math.Max(1.8f, 3.0f * unitScale), new SKColor(255, 200, 95, (byte)(145 * holoAlpha * alpha)), palette);
            DrawArcRing(canvas, ringCx, cy, r3, rot3, 6, 20f, Math.Max(1.4f, 2.2f * unitScale), new SKColor(125, 245, 255, (byte)(155 * holoAlpha * alpha)), palette);
            DrawArcRing(canvas, ringCx, cy, r4, rot4, 8, 14f, Math.Max(1.4f, 2.2f * unitScale), new SKColor(255, 215, 130, (byte)(110 * holoAlpha * alpha)), palette);

            if (inInterference)
            {
                DrawInterference(canvas, bmp, srcRect, dstRect, cx, cy, r1, r3, unitScale, alpha, holoAlpha, holoJitterX, animTime, palette);
            }

            if (((int)(animTime * 2.4f)) % 2 == 0)
            {
                palette.FxPaint.Color = new SKColor(85, 235, 255, (byte)(215 * alpha));
                canvas.DrawRect(SlideParticleSystem.MapX(bmp, srcRect, dstRect, 0.808f), SlideParticleSystem.MapY(bmp, srcRect, dstRect, 0.488f) - 11f * unitScale, 10f * unitScale, 20f * unitScale, palette.FxPaint);
            }

            float lampPulse = 0.35f + 0.65f * (0.5f + 0.5f * (float)Math.Sin(animTime * 2.6f));
            palette.SoftGlowPaint.Color = new SKColor(50, 155, 255, (byte)(95 * lampPulse * alpha));
            canvas.DrawCircle(SlideParticleSystem.MapX(bmp, srcRect, dstRect, 0.082f), SlideParticleSystem.MapY(bmp, srcRect, dstRect, 0.435f), 14f * unitScale, palette.SoftGlowPaint);
            canvas.DrawCircle(SlideParticleSystem.MapX(bmp, srcRect, dstRect, 0.530f), SlideParticleSystem.MapY(bmp, srcRect, dstRect, 0.456f), 14f * unitScale, palette.SoftGlowPaint);
            palette.SoftGlowPaint.Color = new SKColor(50, 155, 255, (byte)(95 * (1f - lampPulse * 0.6f) * alpha));
            canvas.DrawCircle(SlideParticleSystem.MapX(bmp, srcRect, dstRect, 0.812f), SlideParticleSystem.MapY(bmp, srcRect, dstRect, 0.378f), 12f * unitScale, palette.SoftGlowPaint);
        }

        private static void DrawArcRing(SKCanvas canvas, float cx, float cy, float r, float rot, int count, float sweep, float width, SKColor color, IntroEffectPalette palette)
        {
            palette.LinePaint.StrokeWidth = width;
            palette.LinePaint.Color = color;
            var oval = new SKRect(cx - r, cy - r, cx + r, cy + r);
            float step = 360f / count;
            for (int k = 0; k < count; k++)
            {
                canvas.DrawArc(oval, rot + k * step, sweep, false, palette.LinePaint);
            }
        }

        private static void DrawInterference(SKCanvas canvas, SKBitmap bmp, SKRect srcRect, SKRect dstRect, float cx, float cy, float r1, float r3, float unitScale, float alpha, float holoAlpha, float holoJitterX, float animTime, IntroEffectPalette palette)
        {
            canvas.Save();
            palette.ClipPath.Reset();
            palette.ClipPath.AddCircle(cx, cy, r1 * 1.02f);
            canvas.ClipPath(palette.ClipPath);

            palette.FxPaint.Color = new SKColor(5, 10, 20, (byte)((1f - holoAlpha) * 165f * alpha));
            canvas.DrawCircle(cx, cy, r1 * 1.02f, palette.FxPaint);

            float barY1 = cy + (float)Math.Sin(animTime * 47f) * r3 * 0.7f;
            float barY2 = cy + (float)Math.Cos(animTime * 61f) * r3 * 0.55f;
            palette.FxPaint.Color = new SKColor(145, 240, 255, (byte)(75 * alpha));
            canvas.DrawRect(cx - r1, barY1, r1 * 2f, 6f * unitScale, palette.FxPaint);
            palette.FxPaint.Color = new SKColor(255, 205, 110, (byte)(60 * alpha));
            canvas.DrawRect(cx - r1, barY2, r1 * 2f, 4f * unitScale, palette.FxPaint);

            if (srcRect.Height > 0 && dstRect.Height > 0)
            {
                float frac = 0.25f + 0.08f * (float)Math.Sin(animTime * 53f);
                var sSlice = new SKRect(srcRect.Left, srcRect.Top + srcRect.Height * frac, srcRect.Right, srcRect.Top + srcRect.Height * (frac + 0.035f));
                var dSlice = new SKRect(dstRect.Left + holoJitterX * 1.8f, dstRect.Top + dstRect.Height * frac, dstRect.Right + holoJitterX * 1.8f, dstRect.Top + dstRect.Height * (frac + 0.035f));
                palette.ImagePaint.Color = new SKColor(255, 255, 255, (byte)(190 * alpha));
                canvas.DrawBitmap(bmp, sSlice, dSlice, palette.ImagePaint);
                palette.ImagePaint.Color = SKColors.White;
            }

            canvas.Restore();
        }
    }

    // Слайд 3: прогрев сопел «Авангарда», верхние прожекторы и дым в ангаре
    public class Slide3HangarEffect : IIntroSlideEffect
    {
        private float _particleTimer;

        public void Update(float dt, float animTime, SlideParticleSystem particles)
        {
            _particleTimer += dt;
            if (_particleTimer >= 0.036f)
            {
                _particleTimer = 0f;
                SpawnParticle(particles);
            }
        }

        public void GetShake(float animTime, out float shakeX, out float shakeY)
        {
            shakeX = (float)Math.Sin(animTime * 31f) * 0.18f;
            shakeY = (float)Math.Cos(animTime * 37f) * 0.25f;
        }

        public void Draw(SKCanvas canvas, SKBitmap bmp, SKRect srcRect, SKRect dstRect, float unitScale, float alpha, float animTime, bool drawParticles, SlideParticleSystem particles, IntroEffectPalette palette)
        {
            float flicker = 0.72f + 0.28f * (float)Math.Sin(animTime * 28f);
            palette.SoftGlowPaint.Color = new SKColor(56, 225, 255, (byte)(105 * flicker * alpha));
            canvas.DrawOval(SlideParticleSystem.MapX(bmp, srcRect, dstRect, 0.445f), SlideParticleSystem.MapY(bmp, srcRect, dstRect, 0.464f) + 18f * unitScale, 28f * unitScale, 42f * flicker * unitScale, palette.SoftGlowPaint);
            canvas.DrawOval(SlideParticleSystem.MapX(bmp, srcRect, dstRect, 0.558f), SlideParticleSystem.MapY(bmp, srcRect, dstRect, 0.465f) + 18f * unitScale, 28f * unitScale, 42f * flicker * unitScale, palette.SoftGlowPaint);

            float beamPulse = 0.5f + 0.5f * (float)Math.Sin(animTime * 2.2f);
            palette.SoftGlowPaint.Color = new SKColor(70, 225, 255, (byte)((22 + 30 * beamPulse) * alpha));
            canvas.DrawOval(SlideParticleSystem.MapX(bmp, srcRect, dstRect, 0.29f), SlideParticleSystem.MapY(bmp, srcRect, dstRect, 0.14f), 95f * unitScale, 160f * unitScale, palette.SoftGlowPaint);
            canvas.DrawOval(SlideParticleSystem.MapX(bmp, srcRect, dstRect, 0.71f), SlideParticleSystem.MapY(bmp, srcRect, dstRect, 0.14f), 95f * unitScale, 160f * unitScale, palette.SoftGlowPaint);

            float steamPulse = 0.65f + 0.35f * (float)Math.Sin(animTime * 1.6f);
            palette.SoftGlowPaint.Color = new SKColor(185, 208, 228, (byte)(48 * steamPulse * alpha));
            canvas.DrawOval(SlideParticleSystem.MapX(bmp, srcRect, dstRect, 0.23f), SlideParticleSystem.MapY(bmp, srcRect, dstRect, 0.51f), 175f * unitScale, 68f * unitScale, palette.SoftGlowPaint);
            canvas.DrawOval(SlideParticleSystem.MapX(bmp, srcRect, dstRect, 0.77f), SlideParticleSystem.MapY(bmp, srcRect, dstRect, 0.51f), 175f * unitScale, 68f * unitScale, palette.SoftGlowPaint);
            canvas.DrawOval(SlideParticleSystem.MapX(bmp, srcRect, dstRect, 0.50f), SlideParticleSystem.MapY(bmp, srcRect, dstRect, 0.56f), 220f * unitScale, 52f * unitScale, palette.SoftGlowPaint);

            if (!drawParticles) return;

            var list = particles.Items;
            for (int i = 0; i < list.Length; i++)
            {
                var p = list[i];
                if (p.Life <= 0f || p.MaxLife <= 0f) continue;
                float ratio = p.Life / p.MaxLife;
                float px = SlideParticleSystem.MapX(bmp, srcRect, dstRect, p.NormX);
                float py = SlideParticleSystem.MapY(bmp, srcRect, dstRect, p.NormY);

                if (p.Kind == 20)
                {
                    palette.SoftGlowPaint.Color = new SKColor(195, 218, 238, (byte)(66 * Math.Sin(ratio * Math.PI) * alpha));
                    canvas.DrawCircle(px, py, p.Size * (1.35f - ratio * 0.3f), palette.SoftGlowPaint);
                }
                else if (p.Kind == 21)
                {
                    palette.FxPaint.Color = new SKColor(150, 240, 255, (byte)(145 * Math.Sin(ratio * Math.PI) * alpha));
                    canvas.DrawCircle(px, py, p.Size, palette.FxPaint);
                }
                else if (p.Kind == 22)
                {
                    palette.FxPaint.Color = new SKColor(95, 235, 255, (byte)(215 * ratio * alpha));
                    canvas.DrawCircle(px, py, p.Size * ratio, palette.FxPaint);
                }
            }
        }

        private static void SpawnParticle(SlideParticleSystem particles)
        {
            int idx = particles.FindFreeSlot();
            if (idx < 0) return;

            var rng = particles.Rng;
            if (idx % 3 != 2)
            {
                int zone = rng.Next(3);
                float sx = zone == 0 ? (0.22f + (float)rng.NextDouble() * 0.08f) : (zone == 1 ? (0.70f + (float)rng.NextDouble() * 0.08f) : (0.34f + (float)rng.NextDouble() * 0.32f));
                float sy = zone < 2 ? (0.48f + (float)rng.NextDouble() * 0.07f) : (0.53f + (float)rng.NextDouble() * 0.03f);
                float vx = zone == 0 ? (-0.025f - (float)rng.NextDouble() * 0.025f) : (zone == 1 ? (0.025f + (float)rng.NextDouble() * 0.025f) : (((float)rng.NextDouble() - 0.5f) * 0.035f));
                float vy = zone < 2 ? (-0.014f - (float)rng.NextDouble() * 0.014f) : (0.010f + (float)rng.NextDouble() * 0.015f);
                float maxLife = 2.0f + (float)rng.NextDouble();
                particles.Items[idx] = new SlideParticle { NormX = sx, NormY = sy, Vx = vx, Vy = vy, MaxLife = maxLife, Life = maxLife, Size = 22f + (float)rng.NextDouble() * 18f, Kind = 20 };
            }
            else if (idx % 6 == 2)
            {
                bool leftBeam = rng.Next(2) == 0;
                float maxLife = 1.4f + (float)rng.NextDouble() * 0.8f;
                particles.Items[idx] = new SlideParticle
                {
                    NormX = leftBeam ? (0.24f + (float)rng.NextDouble() * 0.16f) : (0.60f + (float)rng.NextDouble() * 0.16f),
                    NormY = 0.08f + (float)rng.NextDouble() * 0.22f,
                    Vx = ((float)rng.NextDouble() - 0.5f) * 0.012f,
                    Vy = 0.012f + (float)rng.NextDouble() * 0.012f,
                    MaxLife = maxLife,
                    Life = maxLife,
                    Size = 1.8f + (float)rng.NextDouble() * 1.4f,
                    Kind = 21
                };
            }
            else
            {
                float nx = rng.Next(2) == 0 ? 0.445f : 0.558f;
                float maxLife = 0.45f + (float)rng.NextDouble() * 0.25f;
                particles.Items[idx] = new SlideParticle
                {
                    NormX = nx + ((float)rng.NextDouble() - 0.5f) * 0.018f,
                    NormY = 0.466f,
                    Vx = ((float)rng.NextDouble() - 0.5f) * 0.025f,
                    Vy = 0.065f + (float)rng.NextDouble() * 0.045f,
                    MaxLife = maxLife,
                    Life = maxLife,
                    Size = 2.0f + (float)rng.NextDouble() * 1.5f,
                    Kind = 22
                };
            }
        }
    }

    // Слайд 4: форсаж вылета, огни шлюза и звёздные штрихи
    public class Slide4LaunchEffect : IIntroSlideEffect
    {
        private float _particleTimer;

        public void Update(float dt, float animTime, SlideParticleSystem particles)
        {
            _particleTimer += dt;
            if (_particleTimer >= 0.028f)
            {
                _particleTimer = 0f;
                SpawnParticle(particles);
            }
        }

        public void GetShake(float animTime, out float shakeX, out float shakeY)
        {
            shakeX = (float)Math.Sin(animTime * 34f) * 0.35f;
            shakeY = (float)Math.Cos(animTime * 41f) * 0.45f;
        }

        public void Draw(SKCanvas canvas, SKBitmap bmp, SKRect srcRect, SKRect dstRect, float unitScale, float alpha, float animTime, bool drawParticles, SlideParticleSystem particles, IntroEffectPalette palette)
        {
            float flicker = 0.75f + 0.25f * (float)Math.Sin(animTime * 36f);
            float nebPulse = 0.5f + 0.5f * (float)Math.Sin(animTime * 2.5f);
            palette.SoftGlowPaint.Color = new SKColor(95, 195, 255, (byte)((22 + 30 * nebPulse) * alpha));
            canvas.DrawOval(SlideParticleSystem.MapX(bmp, srcRect, dstRect, 0.52f), SlideParticleSystem.MapY(bmp, srcRect, dstRect, 0.25f), 220f * unitScale, 240f * unitScale, palette.SoftGlowPaint);

            palette.SoftGlowPaint.Color = new SKColor(75, 230, 255, (byte)(120 * flicker * alpha));
            canvas.DrawOval(SlideParticleSystem.MapX(bmp, srcRect, dstRect, 0.432f), SlideParticleSystem.MapY(bmp, srcRect, dstRect, 0.592f) + 45f * unitScale, 36f * unitScale, 90f * flicker * unitScale, palette.SoftGlowPaint);
            canvas.DrawOval(SlideParticleSystem.MapX(bmp, srcRect, dstRect, 0.568f), SlideParticleSystem.MapY(bmp, srcRect, dstRect, 0.591f) + 45f * unitScale, 36f * unitScale, 90f * flicker * unitScale, palette.SoftGlowPaint);

            float flarePulse = 0.65f + 0.35f * (float)Math.Sin(animTime * 12f);
            float flareY = SlideParticleSystem.MapY(bmp, srcRect, dstRect, 0.602f);
            using (var flareShader = SKShader.CreateLinearGradient(
                new SKPoint(SlideParticleSystem.MapX(bmp, srcRect, dstRect, 0.16f), flareY),
                new SKPoint(SlideParticleSystem.MapX(bmp, srcRect, dstRect, 0.84f), flareY),
                new[] { SKColors.Transparent, new SKColor(145, 240, 255, (byte)(130 * flarePulse * alpha)), SKColors.Transparent },
                null,
                SKShaderTileMode.Clamp))
            {
                palette.FxPaint.Shader = flareShader;
                canvas.DrawRect(dstRect.Left, flareY - 8f * unitScale, dstRect.Width, 16f * unitScale, palette.FxPaint);
                palette.FxPaint.Shader = null;
            }

            float chase1 = 0.5f + 0.5f * (float)Math.Sin(animTime * 8.5f);
            float chase2 = 0.5f + 0.5f * (float)Math.Sin(animTime * 8.5f + 1.8f);
            palette.SoftGlowPaint.Color = new SKColor(65, 230, 255, (byte)(95 * chase1 * alpha));
            canvas.DrawOval(SlideParticleSystem.MapX(bmp, srcRect, dstRect, 0.054f), SlideParticleSystem.MapY(bmp, srcRect, dstRect, 0.401f), 28f * unitScale, 70f * unitScale, palette.SoftGlowPaint);
            canvas.DrawOval(SlideParticleSystem.MapX(bmp, srcRect, dstRect, 0.943f), SlideParticleSystem.MapY(bmp, srcRect, dstRect, 0.404f), 28f * unitScale, 70f * unitScale, palette.SoftGlowPaint);

            palette.SoftGlowPaint.Color = new SKColor(255, 165, 55, (byte)(85 * chase2 * alpha));
            canvas.DrawOval(SlideParticleSystem.MapX(bmp, srcRect, dstRect, 0.068f), SlideParticleSystem.MapY(bmp, srcRect, dstRect, 0.505f), 24f * unitScale, 50f * unitScale, palette.SoftGlowPaint);
            canvas.DrawOval(SlideParticleSystem.MapX(bmp, srcRect, dstRect, 0.932f), SlideParticleSystem.MapY(bmp, srcRect, dstRect, 0.505f), 24f * unitScale, 50f * unitScale, palette.SoftGlowPaint);

            if (!drawParticles) return;

            var list = particles.Items;
            for (int i = 0; i < list.Length; i++)
            {
                var p = list[i];
                if (p.Life <= 0f || p.MaxLife <= 0f) continue;
                float ratio = p.Life / p.MaxLife;
                float px = SlideParticleSystem.MapX(bmp, srcRect, dstRect, p.NormX);
                float py = SlideParticleSystem.MapY(bmp, srcRect, dstRect, p.NormY);

                if (p.Kind == 30)
                {
                    palette.LinePaint.Color = new SKColor(175, 240, 255, (byte)(155 * ratio * alpha));
                    palette.LinePaint.StrokeWidth = 1.6f;
                    canvas.DrawLine(px, py, px, py + p.Size, palette.LinePaint);
                }
                else if (p.Kind == 31 || p.Kind == 32)
                {
                    palette.FxPaint.Color = p.Kind == 31
                        ? new SKColor(115, 240, 255, (byte)(220 * ratio * alpha))
                        : new SKColor(255, 175, 70, (byte)(220 * ratio * alpha));
                    canvas.DrawCircle(px, py, p.Size * ratio, palette.FxPaint);
                }
            }
        }

        private static void SpawnParticle(SlideParticleSystem particles)
        {
            int idx = particles.FindFreeSlot();
            if (idx < 0) return;

            var rng = particles.Rng;
            if (idx % 2 == 0)
            {
                particles.Items[idx] = new SlideParticle
                {
                    NormX = 0.21f + (float)rng.NextDouble() * 0.58f,
                    NormY = 0.02f,
                    Vx = 0f,
                    Vy = 0.48f + (float)rng.NextDouble() * 0.35f,
                    MaxLife = 0.75f,
                    Life = 0.75f,
                    Size = 14f + (float)rng.NextDouble() * 16f,
                    Kind = 30
                };
            }
            else
            {
                float nx = rng.Next(2) == 0 ? 0.432f : 0.568f;
                float maxLife = 0.45f + (float)rng.NextDouble() * 0.20f;
                particles.Items[idx] = new SlideParticle
                {
                    NormX = nx + ((float)rng.NextDouble() - 0.5f) * 0.04f,
                    NormY = 0.592f,
                    Vx = ((float)rng.NextDouble() - 0.5f) * 0.045f,
                    Vy = 0.19f + (float)rng.NextDouble() * 0.14f,
                    MaxLife = maxLife,
                    Life = maxLife,
                    Size = 2.2f + (float)rng.NextDouble() * 1.8f,
                    Kind = rng.Next(3) == 0 ? 32 : 31
                };
            }
        }
    }
}
