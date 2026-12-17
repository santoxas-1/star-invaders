using System;
using SkiaSharp;
using SpaceInvaders.Models;
using SpaceInvaders.Models.Enemies;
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

        private int _cachedBannerWave = -1;
        private WaveFormationType _cachedBannerFormation;
        private int _cachedBannerSectorDistance = -1;
        private int _cachedBannerSectorWave = -1;
        private bool _cachedBannerBossFight;
        private bool _cachedBannerMatryonaFight;
        private SectorType? _cachedBannerSectorType;
        private string _cachedBannerCulture;
        private string _cachedBannerTitle = string.Empty;
        private string _cachedBannerSubtitle = string.Empty;
        private int _cachedCapsuleDistance = -1;
        private string _cachedCapsuleCulture;
        private string _cachedCapsuleTitle = string.Empty;
        private int _cachedTokensValue = -1;
        private string _cachedTokensText = "0";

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
            float y = director.IsTutorial ? 26f : 48f;

            string bossTitle = LocalizationResourceManager.Instance[boss.DisplayNameKey];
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

        // Короткий стеклянный баннер номера волны и формации при старте волны бесконечного режима
        public void DrawWaveBanner(SKCanvas canvas, TutorialDirector director, RenderPalette palette)
        {
            if (director == null || director.IsTutorial) return;

            var arcade = director.ArcadeDirector;
            if (arcade.WaveNumber <= 0 || arcade.WaveBannerTimer <= 0) return;

            double duration = ArcadeWaveDirector.WaveBannerDurationSeconds;
            float elapsed = (float)Math.Max(0, duration - arcade.WaveBannerTimer);
            float remaining = (float)arcade.WaveBannerTimer;

            float alphaFactor = 1f;
            if (elapsed < 0.22f)
            {
                alphaFactor = elapsed / 0.22f;
            }
            else if (remaining < 0.40f)
            {
                alphaFactor = Math.Max(0f, remaining / 0.40f);
            }
            if (alphaFactor <= 0.01f) return;

            UpdateWaveBannerCache(arcade);

            float slideY = elapsed < 0.22f ? -6f * (1f - alphaFactor) : 0f;
            float boxW = arcade.BannerIsMatryonaFight ? 218f : (arcade.BannerSectorType.HasValue ? 196f : 168f);
            const float boxH = 34f;
            float x = ((float)GameConfig.VirtualWidth - boxW) * 0.5f;
            float y = 66f + slideY;
            float cx = x + boxW * 0.5f;

            palette.GlowPaint.Color = new SKColor(56, 189, 248, (byte)(55 * alphaFactor));
            canvas.DrawRoundRect(x - 1f, y - 1f, boxW + 2f, boxH + 2f, 11f, 11f, palette.GlowPaint);

            palette.FxPaint.Color = new SKColor(14, 22, 38, (byte)(205 * alphaFactor));
            canvas.DrawRoundRect(x, y, boxW, boxH, 10f, 10f, palette.FxPaint);

            palette.FxPaint.Color = new SKColor(255, 255, 255, (byte)(64 * alphaFactor));
            canvas.DrawRect(x + 12f, y + 1f, boxW - 24f, 1f, palette.FxPaint);

            palette.StrokePaint.Color = new SKColor(125, 211, 252, (byte)(165 * alphaFactor));
            palette.StrokePaint.StrokeWidth = 1.1f;
            canvas.DrawRoundRect(x, y, boxW, boxH, 10f, 10f, palette.StrokePaint);

            palette.TextPaint.TextSize = 12.0f;
            palette.TextPaint.Color = new SKColor(186, 230, 253, (byte)(245 * alphaFactor));
            canvas.DrawText(_cachedBannerTitle, cx, y + 15.5f, palette.TextPaint);

            palette.TextPaint.TextSize = 9.2f;
            palette.TextPaint.Color = new SKColor(148, 163, 184, (byte)(225 * alphaFactor));
            canvas.DrawText(_cachedBannerSubtitle, cx, y + 27.5f, palette.TextPaint);
        }

        // Компактная стеклянная капсула сверху по центру в бою: «СЕКТОР N» + кружочки волн
        public void DrawSectorProgressCapsule(SKCanvas canvas, TutorialDirector director, RenderPalette palette, float animTime)
        {
            if (canvas == null || director == null || director.IsTutorial) return;
            var exp = director.Expedition;
            if (!exp.IsActive || exp.Phase != ExpeditionPhase.Combat || exp.IsBossFightNow || director.ActiveBoss != null)
            {
                return;
            }

            const float boxW = 116f;
            const float boxH = 26f;
            float x = ((float)GameConfig.VirtualWidth - boxW) * 0.5f;
            const float y = 13f;
            float cx = x + boxW * 0.5f;

            var loc = LocalizationResourceManager.Instance;
            string cultureKey = loc.Service?.CurrentCulture?.Name ?? string.Empty;
            if (_cachedCapsuleDistance != exp.CurrentDistance || !string.Equals(_cachedCapsuleCulture, cultureKey, StringComparison.Ordinal))
            {
                _cachedCapsuleDistance = exp.CurrentDistance;
                _cachedCapsuleCulture = cultureKey;
                string fmt = GetLocalizedOrFallback(loc, "Hud_SectorCapsuleFormat", "СЕКТОР {0}");
                _cachedCapsuleTitle = string.Format(fmt, exp.CurrentDistance);
            }

            palette.FxPaint.Color = new SKColor(14, 22, 38, 178);
            canvas.DrawRoundRect(x, y, boxW, boxH, 9f, 9f, palette.FxPaint);

            palette.StrokePaint.Color = new SKColor(125, 211, 252, 115);
            palette.StrokePaint.StrokeWidth = 1.0f;
            canvas.DrawRoundRect(x, y, boxW, boxH, 9f, 9f, palette.StrokePaint);

            palette.TextPaint.TextSize = 8.6f;
            palette.TextPaint.Color = new SKColor(224, 242, 254, 235);
            canvas.DrawText(_cachedCapsuleTitle, cx, y + 11.0f, palette.TextPaint);

            int totalWaves = Math.Max(1, Math.Min(4, exp.SectorWaveCount));
            int currentWave = Math.Max(1, Math.Min(totalWaves, exp.SectorWaveIndex));
            const float dotSpacing = 10f;
            bool finalWave = currentWave >= totalWaves;
            float dotsTotalW = (totalWaves - 1) * dotSpacing + (finalWave ? 10f : 0f);
            float startDotX = cx - dotsTotalW * 0.5f;
            float dotY = y + 19.2f;

            for (int i = 1; i <= totalWaves; i++)
            {
                float dx = startDotX + (i - 1) * dotSpacing;
                if (i <= currentWave)
                {
                    palette.FxPaint.Color = i == currentWave
                        ? new SKColor(125, 211, 252, 245)
                        : new SKColor(63, 185, 80, 235);
                    canvas.DrawCircle(dx, dotY, 2.7f, palette.FxPaint);
                }
                else
                {
                    palette.StrokePaint.Color = new SKColor(148, 163, 184, 145);
                    palette.StrokePaint.StrokeWidth = 1.0f;
                    canvas.DrawCircle(dx, dotY, 2.5f, palette.StrokePaint);
                }
            }

            if (finalWave)
            {
                float jumpX = startDotX + (totalWaves - 1) * dotSpacing + 9.5f;
                float pulse = 0.55f + 0.45f * (float)Math.Sin(animTime * 6.0f);
                palette.StrokePaint.Color = new SKColor(245, 183, 0, (byte)(230 * pulse));
                palette.StrokePaint.StrokeWidth = 1.4f;
                canvas.DrawLine(jumpX - 2.6f, dotY + 1.5f, jumpX, dotY - 1.8f, palette.StrokePaint);
                canvas.DrawLine(jumpX, dotY - 1.8f, jumpX + 2.6f, dotY + 1.5f, palette.StrokePaint);
            }
        }

        // Компактный счётчик жетонов справа от кнопки паузы (только вне обучения и карты)
        public void DrawTokenCounter(SKCanvas canvas, TutorialDirector director, int tokens, float pickupPulse, RenderPalette palette)
        {
            if (canvas == null || director == null || director.IsTutorial)
            {
                return;
            }

            if (tokens != _cachedTokensValue)
            {
                _cachedTokensValue = tokens;
                _cachedTokensText = tokens.ToString();
            }

            const float x = 60f;
            const float y = HudCapsuleMetrics.TopOffset;
            const float boxH = HudCapsuleMetrics.Height;
            float boxW = Math.Max(HudCapsuleMetrics.MinWidth, HudCapsuleMetrics.BaseWidth + _cachedTokensText.Length * HudCapsuleMetrics.CharWidth);
            float cx = x + boxW * 0.5f;
            float cy = y + boxH * 0.5f;

            bool scaled = pickupPulse > 0.01f;
            if (scaled)
            {
                float s = 1f + 0.11f * pickupPulse;
                canvas.Save();
                canvas.Scale(s, s, cx, cy);
            }

            palette.FxPaint.Color = new SKColor(14, 22, 38, 182);
            canvas.DrawRoundRect(x, y, boxW, boxH, HudCapsuleMetrics.Radius, HudCapsuleMetrics.Radius, palette.FxPaint);

            palette.StrokePaint.Color = new SKColor(245, 183, 0, scaled ? (byte)230 : (byte)145);
            palette.StrokePaint.StrokeWidth = HudCapsuleMetrics.BorderWidth;
            canvas.DrawRoundRect(x, y, boxW, boxH, HudCapsuleMetrics.Radius, HudCapsuleMetrics.Radius, palette.StrokePaint);

            // Мини-иконка жетона
            float iconCx = x + 11.5f;
            float iconCy = cy;
            const float rx = 4.2f;
            const float ry = 5.0f;
            var path = palette.ShapePath;
            path.Reset();
            path.MoveTo(iconCx, iconCy - ry);
            path.LineTo(iconCx + rx, iconCy - ry * 0.48f);
            path.LineTo(iconCx + rx, iconCy + ry * 0.48f);
            path.LineTo(iconCx, iconCy + ry);
            path.LineTo(iconCx - rx, iconCy + ry * 0.48f);
            path.LineTo(iconCx - rx, iconCy - ry * 0.48f);
            path.Close();

            palette.FxPaint.Color = new SKColor(245, 183, 0, 72);
            canvas.DrawPath(path, palette.FxPaint);
            palette.StrokePaint.Color = new SKColor(253, 224, 71, 245);
            palette.StrokePaint.StrokeWidth = 1.2f;
            canvas.DrawPath(path, palette.StrokePaint);

            palette.TextPaint.TextSize = HudCapsuleMetrics.TextSize;
            palette.TextPaint.Color = new SKColor(254, 240, 138, 245);
            float textCenterX = x + 20f + (boxW - 23f) * 0.5f;
            canvas.DrawText(_cachedTokensText, textCenterX, y + 17.2f, palette.TextPaint);

            if (scaled)
            {
                canvas.Restore();
            }
        }

        private void UpdateWaveBannerCache(ArcadeWaveDirector arcade)
        {
            var loc = LocalizationResourceManager.Instance;
            string cultureKey = loc.Service?.CurrentCulture?.Name ?? string.Empty;
            if (_cachedBannerWave == arcade.WaveNumber &&
                _cachedBannerFormation == arcade.LastFormation &&
                _cachedBannerSectorDistance == arcade.BannerSectorDistance &&
                _cachedBannerSectorWave == arcade.BannerWaveInSector &&
                _cachedBannerBossFight == arcade.BannerIsBossFight &&
                _cachedBannerMatryonaFight == arcade.BannerIsMatryonaFight &&
                _cachedBannerSectorType == arcade.BannerSectorType &&
                string.Equals(_cachedBannerCulture, cultureKey, StringComparison.Ordinal))
            {
                return;
            }

            _cachedBannerWave = arcade.WaveNumber;
            _cachedBannerFormation = arcade.LastFormation;
            _cachedBannerSectorDistance = arcade.BannerSectorDistance;
            _cachedBannerSectorWave = arcade.BannerWaveInSector;
            _cachedBannerBossFight = arcade.BannerIsBossFight;
            _cachedBannerMatryonaFight = arcade.BannerIsMatryonaFight;
            _cachedBannerSectorType = arcade.BannerSectorType;
            _cachedBannerCulture = cultureKey;

            if (arcade.BannerSectorType.HasValue)
            {
                if (arcade.BannerIsBossFight)
                {
                    if (arcade.BannerIsMatryonaFight)
                    {
                        _cachedBannerTitle = GetLocalizedOrFallback(loc, "Boss_Matryona_Name", "МАТРЁНА-ПЕЛЬМЕННИЦА");
                        _cachedBannerSubtitle = GetLocalizedOrFallback(loc, "Boss_Matryona_Tagline", "Гроза космической кухни");
                    }
                    else
                    {
                        string bossFmt = GetLocalizedOrFallback(loc, "Game_SectorBossBannerFormat", "СЕКТОР {0} • БОСС");
                        _cachedBannerTitle = string.Format(bossFmt, Math.Max(1, arcade.BannerSectorDistance));
                        _cachedBannerSubtitle = GetLocalizedOrFallback(loc, "Tut_Boss_Name", "Перехватчик Роя");
                    }
                }
                else
                {
                    string secFmt = GetLocalizedOrFallback(loc, "Game_SectorWaveBannerFormat", "СЕКТОР {0} • ВОЛНА {1}/{2}");
                    _cachedBannerTitle = string.Format(
                        secFmt,
                        Math.Max(1, arcade.BannerSectorDistance),
                        Math.Max(1, arcade.BannerWaveInSector),
                        Math.Max(1, arcade.BannerTotalSectorWaves));
                    if (arcade.BannerSectorType == SectorType.AsteroidBelt)
                    {
                        _cachedBannerSubtitle = GetLocalizedOrFallback(loc, "Sector_Type_AsteroidBelt", "Пояс астероидов");
                    }
                    else if (arcade.BannerSectorType == SectorType.Convoy)
                    {
                        _cachedBannerSubtitle = GetLocalizedOrFallback(loc, "Sector_Type_Convoy", "Охота за конвоем");
                    }
                    else if (arcade.BannerSectorType == SectorType.UnknownSignal)
                    {
                        _cachedBannerSubtitle = GetLocalizedOrFallback(loc, "Signal_AmbushBanner", "Засада!");
                    }
                    else
                    {
                        _cachedBannerSubtitle = GetFormationTitle(arcade.LastFormation, loc);
                    }
                }
                return;
            }

            string fmt = GetLocalizedOrFallback(loc, "Game_WaveBannerFormat", "ВОЛНА {0}");
            _cachedBannerTitle = string.Format(fmt, arcade.WaveNumber);
            _cachedBannerSubtitle = GetFormationTitle(arcade.LastFormation, loc);
        }

        private static string GetLocalizedOrFallback(LocalizationResourceManager loc, string key, string fallback)
        {
            string val = loc[key];
            return string.IsNullOrEmpty(val) || val == key ? fallback : val;
        }

        private static string GetFormationTitle(WaveFormationType formation, LocalizationResourceManager loc)
        {
            string key;
            string fallback;
            switch (formation)
            {
                case WaveFormationType.VeeWedge:
                    key = "Formation_VeeWedge";
                    fallback = "Клин «V»";
                    break;
                case WaveFormationType.FlankPincer:
                    key = "Formation_FlankPincer";
                    fallback = "Фланги";
                    break;
                case WaveFormationType.EscortDiamond:
                    key = "Formation_EscortDiamond";
                    fallback = "Эскорт";
                    break;
                case WaveFormationType.StaggeredEchelon:
                    key = "Formation_StaggeredEchelon";
                    fallback = "Эшелон";
                    break;
                default:
                    key = "Formation_Line";
                    fallback = "Шеренга";
                    break;
            }

            return GetLocalizedOrFallback(loc, key, fallback);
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

        public static void DrawPauseIcon(SKCanvas canvas, int width, int height, bool isHighlighted = false, float animTime = 0f)
        {
            if (canvas == null || width <= 0 || height <= 0) return;

            lock (IconDrawLock)
            {
                canvas.Clear(SKColors.Transparent);

                float cx = width * 0.5f;
                float cy = height * 0.5f;
                float minSide = Math.Min(width, height);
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

                float barW = Math.Max(3f, minSide * 0.135f);
                float barH = minSide * 0.44f;
                float gap = minSide * 0.14f;
                float radius = barW * 0.45f;

                canvas.DrawRoundRect(cx - gap * 0.5f - barW, cy - barH * 0.5f, barW, barH, radius, radius, GearFillPaint);
                canvas.DrawRoundRect(cx + gap * 0.5f, cy - barH * 0.5f, barW, barH, radius, radius, GearFillPaint);
            }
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
