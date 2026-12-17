using System;
using SkiaSharp;
using SpaceInvaders.Models;
using SpaceInvaders.Rendering.Game;
using SpaceInvaders.Services;

namespace SpaceInvaders.Rendering
{
    // Координатор отрисовки боевого кадра поверх специализированных рендереров слоёв
    public class GameRenderer : IDisposable
    {
        private readonly SpaceBackgroundRenderer _background = new SpaceBackgroundRenderer();
        private readonly RenderPalette _palette = new RenderPalette();
        private readonly PlayerShipRenderer _playerRenderer;
        private readonly EnemyRendererRegistry _enemyRegistry = new EnemyRendererRegistry();
        private readonly BattleEffectsRenderer _effectsRenderer = new BattleEffectsRenderer();
        private readonly GameHudRenderer _hudRenderer = new GameHudRenderer();
        private readonly PelmeniProjectileRenderer _pelmeniRenderer = new PelmeniProjectileRenderer();
        private readonly SectorMapRenderer _mapRenderer;

        private float _animTime;
        private float _tokenPickupPulse;
        private bool _disposed;

        public float AnimTime => _animTime;

        public void NotifyTokenPickup()
        {
            _tokenPickupPulse = 1f;
        }

        public GameRenderer(string shipResourceName = "SpaceInvaders.Resources.Images.player_ship_2.png")
        {
            _playerRenderer = new PlayerShipRenderer(shipResourceName);
            _mapRenderer = new SectorMapRenderer(shipResourceName);
        }

        public void SetShipSprite(string shipResourceName)
        {
            _playerRenderer.SetShipSprite(shipResourceName);
            _mapRenderer.SetShipSprite(shipResourceName);
        }

        public void SetZoneTheme(SectorZoneTheme theme, bool immediate = false) =>
            _background.SetZoneTheme(theme, immediate);

        public void SetArrivalEffects(float thrustBoost, float bgSpeedMultiplier, float warpStreakStrength)
        {
            _playerRenderer.SetArrivalThrustBoost(thrustBoost);
            _background.SpeedMultiplier = bgSpeedMultiplier;
            _background.WarpStreakStrength = warpStreakStrength;
        }

        public void NotifyPlayerPhysics(float vx, float vy, float maxSpeed, bool isCoasting) =>
            _playerRenderer.NotifyPhysics(vx, vy, maxSpeed, isCoasting);

        public void NotifyPlayerMove(float stepDx, float stepDy) =>
            _playerRenderer.NotifyMove(stepDx, stepDy);

        public void Update(double dt) => Update(dt, null);

        public void Update(double dt, Player player)
        {
            if (_disposed) return;

            float fdt = (float)dt;
            _animTime += fdt;
            if (_tokenPickupPulse > 0f)
            {
                _tokenPickupPulse = Math.Max(0f, _tokenPickupPulse - fdt * 4.5f);
            }

            float vh = (float)GameConfig.VirtualHeight;
            if (vh <= 0) vh = 640f;
            _background.Update(fdt, (float)GameConfig.VirtualWidth, vh);
            _playerRenderer.Update(fdt, _animTime, player);
        }

        public void Draw(SKCanvas canvas, int width, int height, Player player) =>
            Draw(canvas, width, height, player, null, 0, 0f, false, false, default, null);

        public void Draw(
            SKCanvas canvas,
            int width,
            int height,
            Player player,
            TutorialDirector director,
            int countdownDigit,
            float countdownProgress,
            bool isPausedDimmed,
            bool showOnScreenControls = false,
            OnScreenControlState onScreenControls = default,
            SectorMapController mapController = null)
        {
            if (_disposed || canvas == null || width <= 0 || height <= 0) return;

            float scale = (float)width / (float)GameConfig.VirtualWidth;
            float virtualHeight = (float)height / scale;
            GameConfig.VirtualHeight = virtualHeight;

            canvas.Save();
            canvas.Scale(scale, scale);

            bool isMapScreen = director != null &&
                !director.IsTutorial &&
                director.Expedition.IsActive &&
                (director.Expedition.Phase == ExpeditionPhase.SectorMap ||
                 director.Expedition.Phase == ExpeditionPhase.WarpPulseToSector);

            if (isMapScreen)
            {
                _background.Draw(canvas, (float)GameConfig.VirtualWidth, virtualHeight);
                _mapRenderer.Draw(canvas, (float)GameConfig.VirtualWidth, virtualHeight, director.Expedition, mapController, _animTime);
                _hudRenderer.DrawPauseOverlayAndCountdown(canvas, virtualHeight, countdownDigit, countdownProgress, isPausedDimmed, _palette);
                canvas.Restore();
                return;
            }

            if (director != null)
            {
                float sx = director.World.Feel.ShakeOffsetX;
                float sy = director.World.Feel.ShakeOffsetY;
                if (sx != 0f || sy != 0f)
                {
                    canvas.Translate(sx, sy);
                }
            }

            _background.Draw(canvas, (float)GameConfig.VirtualWidth, virtualHeight);
            _playerRenderer.DrawSparks(canvas, _palette);

            if (director != null)
            {
                _effectsRenderer.DrawBullets(canvas, director, _palette);
                _enemyRegistry.DrawAll(canvas, director, _palette, _animTime);
                _pelmeniRenderer.Draw(canvas, director, _palette, _animTime);
                _effectsRenderer.DrawEmpBeam(canvas, director, virtualHeight, _palette);
                _effectsRenderer.DrawExplosions(canvas, director, _palette);
                _effectsRenderer.DrawHitSparks(canvas, director, _palette);
                _effectsRenderer.DrawScorePopups(canvas, director, _palette);
                _effectsRenderer.DrawChainArcs(canvas, director, _palette);
                _effectsRenderer.DrawLootDrops(canvas, director, _palette, _animTime);
            }

            _playerRenderer.DrawShipAndHint(canvas, player, director, _palette, _animTime, countdownDigit, isPausedDimmed);
            _hudRenderer.DrawSideVitalBars(canvas, player, director, _palette, _animTime);

            if (showOnScreenControls && !isPausedDimmed)
            {
                _hudRenderer.DrawOnScreenControls(canvas, (float)GameConfig.VirtualWidth, virtualHeight, onScreenControls, _palette);
            }

            if (director != null)
            {
                _hudRenderer.DrawSectorProgressCapsule(canvas, director, _palette, _animTime);
                _hudRenderer.DrawTokenCounter(canvas, director, director.Wallet.Tokens, _tokenPickupPulse, _palette);
                _hudRenderer.DrawBossHpBar(canvas, director, _palette);
                if (!isPausedDimmed && countdownDigit <= 0)
                {
                    _hudRenderer.DrawWaveBanner(canvas, director, _palette);
                }
                _hudRenderer.DrawDamageAndHyperjumpFlash(canvas, player, director, virtualHeight, _palette);
            }

            _hudRenderer.DrawPauseOverlayAndCountdown(canvas, virtualHeight, countdownDigit, countdownProgress, isPausedDimmed, _palette);

            canvas.Restore();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            _palette.Dispose();
            _background.Dispose();
            _mapRenderer.Dispose();
        }

        public static void DrawPauseIcon(SKCanvas canvas, int width, int height, bool isHighlighted = false, float animTime = 0f) =>
            GameHudRenderer.DrawPauseIcon(canvas, width, height, isHighlighted, animTime);

        public static void DrawGearIcon(SKCanvas canvas, int width, int height, bool isHighlighted = false, float animTime = 0f) =>
            GameHudRenderer.DrawGearIcon(canvas, width, height, isHighlighted, animTime);

        public static void DrawAiAvatar(SKCanvas canvas, int width, int height, SlideMood mood, float animTime) =>
            GameHudRenderer.DrawAiAvatar(canvas, width, height, mood, animTime);
    }
}
