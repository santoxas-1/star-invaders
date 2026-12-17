using System;
using SkiaSharp;
using SpaceInvaders.Models;
using SpaceInvaders.Models.Enemies;
using SpaceInvaders.Services;

namespace SpaceInvaders.Rendering.Game
{
    // Отрисовка Хомяка-попрыгуна: пружинящие прыжки, надувание щёк и золотая монетка-подсказка во время кражи
    public class HamsterHopperRenderer : IEnemyRenderer
    {
        private readonly SKBitmap _bitmap = SpriteCache.Shared.Get("SpaceInvaders.Resources.Images.enemy_hamster.png");

        public void Draw(SKCanvas canvas, EnemyBase enemy, TutorialDirector director, RenderPalette palette, float animTime)
        {
            if (!(enemy is HamsterHopperEnemy hamster) || canvas == null || palette == null) return;

            float x = (float)hamster.X;
            float y = (float)hamster.Y;
            float w = (float)hamster.Width;
            float h = (float)hamster.Height;
            float cx = x + w * 0.5f;
            float cy = y + h * 0.5f;

            float scaleX = 1f;
            float scaleY = 1f;
            float rotation = 0f;
            float offsetY = 0f;
            var cfg = BalanceService.Current.Config.Enemies.HamsterHopper;

            if (hamster.Mode == HamsterHopperMode.WindingUp)
            {
                float p = cfg.AttackWindupSeconds > 0
                    ? 1f - Math.Max(0f, Math.Min(1f, (float)(hamster.StateTimer / cfg.AttackWindupSeconds)))
                    : 1f;
                scaleX = 1f + 0.13f * p;
                scaleY = 1f - 0.09f * p;
            }
            else if (hamster.Mode == HamsterHopperMode.Hopping && hamster.IsHopping && hamster.HopDuration > 0)
            {
                float raw = Math.Max(0f, Math.Min(1f, (float)(hamster.HopElapsed / hamster.HopDuration)));
                float stretch = (float)Math.Cos(raw * Math.PI) * 0.045f;
                scaleY = 1f + stretch;
                scaleX = 1f - stretch * 0.55f;
            }
            else if (hamster.Mode == HamsterHopperMode.Fleeing)
            {
                rotation = (float)Math.Sin(animTime * 23f + x * 0.06f) * 7f;
                offsetY = (float)Math.Sin(animTime * 31f) * 1.1f;
            }
            else if (hamster.Mode == HamsterHopperMode.Idle)
            {
                offsetY = (float)Math.Sin(animTime * 5f + x * 0.04f) * 0.7f;
            }

            float kick = hamster.HitKickTimer > 0 ? (float)Math.Min(1.0, hamster.HitKickTimer / 0.11) : 0f;
            offsetY -= 2.5f * kick;

            canvas.Save();
            canvas.Translate(cx, cy + offsetY);
            canvas.RotateDegrees(rotation);
            canvas.Scale(scaleX, scaleY);
            canvas.Translate(-cx, -cy);

            if (_bitmap != null)
            {
                palette.ShipPaint.ColorFilter = hamster.HitFlashTimer > 0 ? palette.HitFlashFilter : null;
                canvas.DrawBitmap(_bitmap, new SKRect(x, y, x + w, y + h), palette.ShipPaint);
                palette.ShipPaint.ColorFilter = null;
            }
            else
            {
                palette.FxPaint.Color = hamster.HitFlashTimer > 0 ? SKColors.White : new SKColor(222, 142, 66);
                canvas.DrawOval(cx, cy, w * 0.42f, h * 0.42f, palette.FxPaint);
            }

            canvas.Restore();

            bool warnsAboutTheft = hamster.CanSteal &&
                hamster.NormalAttacksCompleted >= cfg.NormalAttacksBeforeTheft &&
                ((hamster.Mode == HamsterHopperMode.WindingUp && director?.Wallet != null && director.Wallet.Tokens > 0) ||
                 (hamster.Mode == HamsterHopperMode.Fleeing && hamster.StolenTokens > 0));
            if (warnsAboutTheft)
            {
                DrawTheftCoin(canvas, x + w * 0.82f, y + h * 0.14f, animTime, palette);
            }
        }

        private static void DrawTheftCoin(SKCanvas canvas, float x, float y, float animTime, RenderPalette palette)
        {
            float pulse = 0.5f + 0.5f * (float)Math.Sin(animTime * 11f);
            float radius = 3.4f + 0.5f * pulse;
            float bob = (float)Math.Sin(animTime * 7f) * 0.8f;

            palette.GlowPaint.Color = new SKColor(255, 203, 64, (byte)(90 + 70 * pulse));
            canvas.DrawCircle(x, y + bob, radius + 2.6f, palette.GlowPaint);
            palette.FxPaint.Color = new SKColor(255, 214, 82, 255);
            canvas.DrawCircle(x, y + bob, radius, palette.FxPaint);
            palette.FxPaint.Color = new SKColor(255, 247, 193, 235);
            canvas.DrawCircle(x, y + bob, radius * 0.42f, palette.FxPaint);
            palette.StrokePaint.Color = new SKColor(130, 72, 15, 220);
            palette.StrokePaint.StrokeWidth = 1.0f;
            canvas.DrawCircle(x, y + bob, radius, palette.StrokePaint);
        }
    }

    // Отрисовка Матрёны-Пельменницы: покачивание на насесте, наклон в прыжке и отдельный кадр второй фазы
    public class MatryonaBossRenderer : IEnemyRenderer
    {
        private readonly SKBitmap _idleBitmap = SpriteCache.Shared.Get("SpaceInvaders.Resources.Images.boss_matryona.png");
        private readonly SKBitmap _phaseTwoBitmap = SpriteCache.Shared.Get("SpaceInvaders.Resources.Images.boss_matryona_stage2.png");

        public void Draw(SKCanvas canvas, EnemyBase enemy, TutorialDirector director, RenderPalette palette, float animTime)
        {
            if (!(enemy is MatryonaBossEnemy boss) || canvas == null || palette == null) return;

            float x = (float)boss.X;
            float y = (float)boss.Y;
            float w = (float)boss.Width;
            float h = (float)boss.Height;
            float cx = x + w * 0.5f;
            float cy = y + h * 0.5f;

            float rotation = 0f;
            float offsetY = 0f;
            float scaleX = 1f;
            float scaleY = 1f;

            if (boss.IsJumping && boss.JumpDuration > 0)
            {
                float raw = Math.Max(0f, Math.Min(1f, (float)(boss.JumpElapsed / boss.JumpDuration)));
                float direction = boss.JumpEndX >= boss.JumpStartX ? 1f : -1f;
                rotation = direction * (float)Math.Sin(raw * Math.PI) * 5.0f;
                float air = (float)Math.Sin(raw * Math.PI);
                scaleX = 1f - 0.035f * air;
                scaleY = 1f + 0.045f * air;
            }
            else if (boss.BehaviorState == EnemyBehaviorState.Entering)
            {
                rotation = (float)Math.Sin(animTime * 3.0f) * 1.8f;
            }
            else if (boss.BehaviorState == EnemyBehaviorState.Patrol || boss.BehaviorState == EnemyBehaviorState.Telegraphing)
            {
                float phaseSpeed = boss.Phase >= 2 ? 1.45f : 1.0f;
                float wave = (float)Math.Sin(animTime * 3.3f * phaseSpeed + x * 0.025f);
                offsetY = wave * 1.4f;
                float squash = wave * 0.012f;
                scaleX = 1f + squash;
                scaleY = 1f - squash;
            }

            float kick = boss.HitKickTimer > 0 ? (float)Math.Min(1.0, boss.HitKickTimer / 0.11) : 0f;
            offsetY -= 1.8f * kick;

            canvas.Save();
            canvas.Translate(cx, cy + offsetY);
            canvas.RotateDegrees(rotation);
            canvas.Scale(scaleX, scaleY);
            canvas.Translate(-cx, -cy);

            var bitmap = boss.Phase >= 2 && _phaseTwoBitmap != null ? _phaseTwoBitmap : _idleBitmap;
            if (bitmap != null)
            {
                palette.ShipPaint.ColorFilter = boss.HitFlashTimer > 0 ? palette.HitFlashFilter : null;
                canvas.DrawBitmap(bitmap, new SKRect(x, y, x + w, y + h), palette.ShipPaint);
                palette.ShipPaint.ColorFilter = null;
            }
            else
            {
                palette.FxPaint.Color = boss.HitFlashTimer > 0 ? SKColors.White : new SKColor(213, 126, 57);
                canvas.DrawOval(cx, cy, w * 0.38f, h * 0.42f, palette.FxPaint);
            }

            canvas.Restore();
        }
    }
}
