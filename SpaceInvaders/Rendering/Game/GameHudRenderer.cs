using System;
using SkiaSharp;
using SpaceInvaders.Models;
using SpaceInvaders.Services;

namespace SpaceInvaders.Rendering.Game
{
    // Отрисовщик игрового HUD: полоски корпуса и щита, HP босса, вспышки, отсчёт и иконки UI
    public class GameHudRenderer
    {
        private static readonly object IconDrawLock = new object();
        private static readonly SKPaint GearBgGlowPaint = new SKPaint { IsAntialias = true };
        private static readonly SKPaint GearRingPaint = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke };
        private static readonly SKPaint GearFillPaint = new SKPaint { IsAntialias = true };
        private static readonly SKPaint GearHolePaint = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Clear };
        private static readonly SKPath AvatarHexPath = new SKPath();
        private static readonly SKPaint AvatarFillPaint = new SKPaint { IsAntialias = true };
        private static readonly SKPaint AvatarLinePaint = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke };

        public void DrawSideVitalBars(SKCanvas canvas, Player player, TutorialDirector director, RenderPalette palette, float animTime)
        {
            if (player == null) return;

            const float barW = 9f;
            const float barH = 132f;
            const float topY = 98f;
            const float leftX = 11f;
            float rightX = (float)GameConfig.VirtualWidth - 11f - barW;

            bool highlightHealth = director != null && director.HighlightHealthBar;
            bool highlightShield = director != null && director.HighlightShieldBar;
            float pulse = (highlightHealth || highlightShield)
                ? (0.25f + 0.75f * (0.5f + 0.5f * (float)Math.Sin(animTime * 9.5f)))
                : 0f;

            float hpRatio = player.MaxHp > 0 ? (float)(player.Hp / player.MaxHp) : 0f;
            SKColor hpColor = hpRatio > 0.55f
                ? new SKColor(63, 185, 80)
                : (hpRatio > 0.25f ? new SKColor(235, 165, 45) : new SKColor(248, 81, 73));
            DrawVerticalBar(canvas, leftX, topY, barW, barH, hpRatio, hpColor, highlightHealth, pulse, false, animTime, palette);
            DrawHullPlusIcon(canvas, leftX + barW * 0.5f, topY - 10f, hpColor, palette);

            float shieldRatio = player.MaxShield > 0 ? (float)(player.Shield / player.MaxShield) : 0f;
            SKColor shieldColor = player.ShieldsFried ? new SKColor(110, 120, 138) : new SKColor(56, 189, 248);
            DrawVerticalBar(canvas, rightX, topY, barW, barH, shieldRatio, shieldColor, highlightShield, pulse, player.IsShieldRecharging, animTime, palette);
            DrawShieldHexIcon(canvas, rightX + barW * 0.5f, topY - 10f, shieldColor, palette);
        }

        public void DrawBossHpBar(SKCanvas canvas, TutorialDirector director, RenderPalette palette)
        {
            var boss = director.ActiveBoss;
            if (boss == null) return;

            const float barW = 216f;
            const float barH = 10f;
            float x = ((float)GameConfig.VirtualWidth - barW) * 0.5f;
            const float y = 26f;

            string bossTitle = LocalizationResourceManager.Instance["Tut_Boss_Name"];
            palette.TextPaint.Color = new SKColor(240, 246, 252, 225);
            palette.TextPaint.TextSize = 10.5f;
            canvas.DrawText(bossTitle, (float)GameConfig.VirtualWidth * 0.5f, y - 5f, palette.TextPaint);

            palette.FxPaint.Color = new SKColor(18, 12, 24, 210);
            canvas.DrawRoundRect(x, y, barW, barH, 5f, 5f, palette.FxPaint);

            float ratio = boss.MaxHp > 0 ? Math.Max(0f, (float)(boss.Hp / boss.MaxHp)) : 0f;
            if (ratio > 0f)
            {
                float fillW = (barW - 2f) * ratio;
                SKColor barColor = boss.Phase >= 3
                    ? new SKColor(200, 75, 255, 245)
                    : (boss.Phase == 2 ? new SKColor(255, 110, 50, 245) : new SKColor(248, 81, 73, 245));

                palette.GlowPaint.Color = new SKColor(barColor.Red, barColor.Green, barColor.Blue, 135);
                canvas.DrawRoundRect(x + 1f, y + 1f, fillW, barH - 2f, 4f, 4f, palette.GlowPaint);

                palette.FxPaint.Color = barColor;
                canvas.DrawRoundRect(x + 1f, y + 1f, fillW, barH - 2f, 4f, 4f, palette.FxPaint);
            }

            palette.FxPaint.Color = new SKColor(255, 255, 255, 155);
            canvas.DrawRect(x + barW * 0.30f - 0.5f, y + 1f, 1f, barH - 2f, palette.FxPaint);
            canvas.DrawRect(x + barW * 2f / 3f - 0.5f, y + 1f, 1f, barH - 2f, palette.FxPaint);

            palette.StrokePaint.Color = new SKColor(255, 160, 145, 180);
            palette.StrokePaint.StrokeWidth = 1.1f;
            canvas.DrawRoundRect(x, y, barW, barH, 5f, 5f, palette.StrokePaint);
        }

        public void DrawDamageAndHyperjumpFlash(SKCanvas canvas, Player player, TutorialDirector director, float vh, RenderPalette palette)
        {
            if (player != null && player.HullHitTimer > 0)
            {
                byte a = (byte)(85 * Math.Min(1.0, player.HullHitTimer / 0.35));
                palette.FxPaint.Color = new SKColor(248, 81, 73, a);
                canvas.DrawRect(0, 0, (float)GameConfig.VirtualWidth, vh, palette.FxPaint);
            }

            if (director != null && director.Stage == TutorialStage.Hyperjump && director.HyperjumpProgress > 0.58)
            {
                float t = (float)((director.HyperjumpProgress - 0.58) / 0.42);
                byte a = (byte)(255 * Math.Min(1f, t));
                palette.FxPaint.Color = new SKColor(225, 248, 255, a);
                canvas.DrawRect(0, 0, (float)GameConfig.VirtualWidth, vh, palette.FxPaint);
            }
        }

        public void DrawPauseOverlayAndCountdown(SKCanvas canvas, float vh, int countdownDigit, float countdownProgress, bool isPausedDimmed, RenderPalette palette)
        {
            if (isPausedDimmed || countdownDigit > 0)
            {
                palette.FxPaint.Color = new SKColor(5, 8, 17, 110);
                canvas.DrawRect(0, 0, (float)GameConfig.VirtualWidth, vh, palette.FxPaint);
            }

            if (countdownDigit > 0)
            {
                float pop = 1.24f - 0.24f * Math.Min(1f, countdownProgress * 2.2f);
                float alpha = countdownProgress > 0.78f
                    ? Math.Max(0f, 1f - (countdownProgress - 0.78f) / 0.22f)
                    : 1f;
                PixelFontRenderer.DrawCountdownDigit(
                    canvas,
                    countdownDigit,
                    (float)GameConfig.VirtualWidth * 0.5f,
                    vh * 0.46f,
                    14.5f * pop,
                    alpha);
            }
        }

        // Полупрозрачные стеклянные кнопки ◀ ▶ и ОГОНЬ в нижней части экрана
        public void DrawOnScreenControls(SKCanvas canvas, float vw, float vh, OnScreenControlState state, RenderPalette palette)
        {
            var leftRect = OnScreenControlsLayout.GetLeftButtonRect(vh);
            var rightRect = OnScreenControlsLayout.GetRightButtonRect(vh);
            var fireRect = OnScreenControlsLayout.GetFireButtonRect(vw, vh);

            DrawControlGlassButton(canvas, leftRect, state.LeftHeld, isFire: false, palette);
            DrawDirectionTriangle(canvas, leftRect, pointLeft: true, state.LeftHeld, palette);

            DrawControlGlassButton(canvas, rightRect, state.RightHeld, isFire: false, palette);
            DrawDirectionTriangle(canvas, rightRect, pointLeft: false, state.RightHeld, palette);

            DrawControlGlassButton(canvas, fireRect, state.FireHeld, isFire: true, palette);
            string fireText = LocalizationResourceManager.Instance["Game_Fire"];
            palette.TextPaint.Color = state.FireHeld
                ? new SKColor(255, 255, 255, 250)
                : new SKColor(254, 215, 170, 230);
            palette.TextPaint.TextSize = 13f;
            float textY = fireRect.Y + fireRect.Height * 0.5f + palette.TextPaint.TextSize * 0.35f;
            canvas.DrawText(fireText, fireRect.X + fireRect.Width * 0.5f, textY, palette.TextPaint);
        }

        private static void DrawControlGlassButton(SKCanvas canvas, VirtualRect rect, bool isPressed, bool isFire, RenderPalette palette)
        {
            const float radius = 14f;
            SKColor fill = isFire
                ? (isPressed ? new SKColor(248, 81, 73, 115) : new SKColor(218, 54, 51, 56))
                : (isPressed ? new SKColor(125, 211, 252, 105) : new SKColor(125, 211, 252, 42));
            SKColor border = isFire
                ? (isPressed ? new SKColor(255, 180, 170, 230) : new SKColor(248, 113, 113, 145))
                : (isPressed ? new SKColor(186, 230, 253, 230) : new SKColor(125, 211, 252, 130));

            palette.FxPaint.Color = fill;
            canvas.DrawRoundRect(rect.X, rect.Y, rect.Width, rect.Height, radius, radius, palette.FxPaint);

            // Верхний стеклянный блик
            palette.FxPaint.Color = new SKColor(255, 255, 255, (byte)(isPressed ? 95 : 55));
            canvas.DrawRect(rect.X + 12f, rect.Y + 1f, Math.Max(4f, rect.Width - 24f), 1f, palette.FxPaint);

            palette.StrokePaint.Color = border;
            palette.StrokePaint.StrokeWidth = isPressed ? 1.8f : 1.2f;
            canvas.DrawRoundRect(rect.X, rect.Y, rect.Width, rect.Height, radius, radius, palette.StrokePaint);
        }

        private static void DrawDirectionTriangle(SKCanvas canvas, VirtualRect rect, bool pointLeft, bool isPressed, RenderPalette palette)
        {
            float cx = rect.X + rect.Width * 0.5f;
            float cy = rect.Y + rect.Height * 0.5f;
            float r = 10f;
            float dir = pointLeft ? -1f : 1f;

            var path = palette.ShapePath;
            path.Reset();
            path.MoveTo(cx + dir * r, cy);
            path.LineTo(cx - dir * (r * 0.75f), cy - r * 0.82f);
            path.LineTo(cx - dir * (r * 0.75f), cy + r * 0.82f);
            path.Close();

            palette.FxPaint.Color = isPressed
                ? new SKColor(255, 255, 255, 245)
                : new SKColor(224, 242, 254, 215);
            canvas.DrawPath(path, palette.FxPaint);
        }

        private static void DrawVerticalBar(
            SKCanvas canvas,
            float x,
            float y,
            float w,
            float h,
            float ratio,
            SKColor fillColor,
            bool highlight,
            float pulse,
            bool isRecharging,
            float animTime,
            RenderPalette palette)
        {
            if (ratio < 0f) ratio = 0f;
            if (ratio > 1f) ratio = 1f;

            if (highlight)
            {
                palette.GlowPaint.Color = new SKColor(255, 200, 35, (byte)(220 * pulse));
                canvas.DrawRoundRect(x - 2.5f, y - 2.5f, w + 5f, h + 5f, 6.5f, 6.5f, palette.GlowPaint);
            }

            palette.FxPaint.Color = new SKColor(13, 19, 32, 195);
            canvas.DrawRoundRect(x, y, w, h, 4.5f, 4.5f, palette.FxPaint);

            if (ratio > 0.005f)
            {
                float fillH = (h - 2f) * ratio;
                float fillY = y + h - 1f - fillH;

                palette.GlowPaint.Color = new SKColor(fillColor.Red, fillColor.Green, fillColor.Blue, 110);
                canvas.DrawRoundRect(x + 1f, fillY, w - 2f, fillH, 3.5f, 3.5f, palette.GlowPaint);

                palette.FxPaint.Color = fillColor;
                canvas.DrawRoundRect(x + 1f, fillY, w - 2f, fillH, 3.5f, 3.5f, palette.FxPaint);

                if (isRecharging && fillH > 10f)
                {
                    float wavePos = (animTime * 1.4f) % 1.0f;
                    float glowY = fillY + fillH * (1f - wavePos);
                    palette.FxPaint.Color = new SKColor(220, 250, 255, 190);
                    canvas.DrawRect(x + 1.5f, Math.Max(fillY, glowY - 4f), w - 3f, 6f, palette.FxPaint);
                }
            }

            palette.FxPaint.Color = new SKColor(5, 8, 17, 130);
            for (int seg = 1; seg <= 3; seg++)
            {
                canvas.DrawRect(x + 1f, y + h * (seg * 0.25f), w - 2f, 1f, palette.FxPaint);
            }

            palette.StrokePaint.Color = highlight
                ? new SKColor(255, 205, 45, (byte)(120 + 135 * pulse))
                : new SKColor(125, 211, 252, 95);
            palette.StrokePaint.StrokeWidth = highlight ? 2.2f : 1.0f;
            canvas.DrawRoundRect(x, y, w, h, 4.5f, 4.5f, palette.StrokePaint);
        }

        private static void DrawHullPlusIcon(SKCanvas canvas, float cx, float cy, SKColor color, RenderPalette palette)
        {
            palette.FxPaint.Color = color;
            canvas.DrawRoundRect(cx - 4.5f, cy - 1.5f, 9f, 3f, 1f, 1f, palette.FxPaint);
            canvas.DrawRoundRect(cx - 1.5f, cy - 4.5f, 3f, 9f, 1f, 1f, palette.FxPaint);
        }

        private static void DrawShieldHexIcon(SKCanvas canvas, float cx, float cy, SKColor color, RenderPalette palette)
        {
            var shape = palette.ShapePath;
            shape.Reset();
            shape.MoveTo(cx, cy - 5.2f);
            shape.LineTo(cx + 4.4f, cy - 2.8f);
            shape.LineTo(cx + 3.6f, cy + 2.2f);
            shape.LineTo(cx, cy + 5.2f);
            shape.LineTo(cx - 3.6f, cy + 2.2f);
            shape.LineTo(cx - 4.4f, cy - 2.8f);
            shape.Close();

            palette.FxPaint.Color = new SKColor(color.Red, color.Green, color.Blue, 180);
            canvas.DrawPath(shape, palette.FxPaint);
            palette.StrokePaint.Color = color;
            palette.StrokePaint.StrokeWidth = 1.1f;
            canvas.DrawPath(shape, palette.StrokePaint);
        }

        public static void DrawGearIcon(SKCanvas canvas, int width, int height, bool isHighlighted = false, float animTime = 0f)
        {
            if (canvas == null || width <= 0 || height <= 0) return;

            lock (IconDrawLock)
            {
                canvas.Clear(SKColors.Transparent);

                float cx = width * 0.5f;
                float cy = height * 0.5f;
                float minSide = Math.Min(width, height);
                float outerR = minSide * 0.36f;
                float innerR = outerR * 0.68f;
                float holeR = outerR * 0.34f;
                float pulse = isHighlighted ? (0.25f + 0.75f * (0.5f + 0.5f * (float)Math.Sin(animTime * 9.5f))) : 0f;

                if (isHighlighted)
                {
                    GearBgGlowPaint.Color = new SKColor(255, 195, 35, (byte)(75 * pulse));
                    GearRingPaint.StrokeWidth = Math.Max(3f, minSide * 0.08f);
                    GearRingPaint.Color = new SKColor(255, 205, 45, (byte)(120 + 135 * pulse));

                    float pad = GearRingPaint.StrokeWidth * 0.5f;
                    float rad = minSide * 0.28f;
                    canvas.DrawRoundRect(pad, pad, width - pad * 2f, height - pad * 2f, rad, rad, GearBgGlowPaint);
                    canvas.DrawRoundRect(pad, pad, width - pad * 2f, height - pad * 2f, rad, rad, GearRingPaint);
                }

                GearFillPaint.Color = isHighlighted
                    ? new SKColor(255, (byte)(215 + 35 * pulse), (byte)(95 + 110 * pulse), 250)
                    : new SKColor(240, 246, 252, 235);

                canvas.SaveLayer();
                for (int i = 0; i < 8; i++)
                {
                    canvas.Save();
                    canvas.Translate(cx, cy);
                    canvas.RotateDegrees(i * 45f);
                    float toothW = outerR * 0.34f;
                    canvas.DrawRoundRect(-toothW * 0.5f, -outerR, toothW, outerR * 0.42f, 1.5f, 1.5f, GearFillPaint);
                    canvas.Restore();
                }

                canvas.DrawCircle(cx, cy, innerR, GearFillPaint);
                canvas.DrawCircle(cx, cy, holeR, GearHolePaint);
                canvas.Restore();
            }
        }

        public static void DrawAiAvatar(SKCanvas canvas, int width, int height, SlideMood mood, float animTime)
        {
            if (canvas == null || width <= 0 || height <= 0) return;

            lock (IconDrawLock)
            {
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
                float cy = height * 0.5f;
                float r = Math.Min(width, height) * 0.40f;
                float pulse = 0.8f + 0.2f * (float)Math.Sin(animTime * 8f);

                AvatarHexPath.Reset();
                for (int i = 0; i < 6; i++)
                {
                    float a = (float)(Math.PI / 6.0 + i * Math.PI / 3.0);
                    float px = cx + (float)Math.Cos(a) * r;
                    float py = cy + (float)Math.Sin(a) * r;
                    if (i == 0) AvatarHexPath.MoveTo(px, py);
                    else AvatarHexPath.LineTo(px, py);
                }
                AvatarHexPath.Close();

                AvatarFillPaint.Color = new SKColor(primary.Red, primary.Green, primary.Blue, (byte)(40 * pulse));
                canvas.DrawPath(AvatarHexPath, AvatarFillPaint);

                AvatarLinePaint.StrokeWidth = Math.Max(1.6f, r * 0.16f);
                AvatarLinePaint.Color = new SKColor(primary.Red, primary.Green, primary.Blue, (byte)(220 * pulse));
                canvas.DrawPath(AvatarHexPath, AvatarLinePaint);

                float eyeW = r * 1.05f;
                float eyeH = r * 0.34f * (0.85f + 0.25f * (float)Math.Abs(Math.Sin(animTime * 12f)));
                AvatarFillPaint.Color = primary;
                canvas.DrawRoundRect(cx - eyeW * 0.5f, cy - eyeH * 0.5f, eyeW, eyeH, eyeH * 0.45f, eyeH * 0.45f, AvatarFillPaint);
            }
        }
    }
}
