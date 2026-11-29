using System;
using System.Reflection;
using SkiaSharp;
using SpaceInvaders.Models;
using SpaceInvaders.Services;

namespace SpaceInvaders.Rendering
{
    // Отрисовщик боя и полёта: космос, враги, босс, лазеры, щит, вертикальный HUD и отсчёт 3-2-1
    public class GameRenderer
    {
        private struct EngineSpark
        {
            public float X;
            public float Y;
            public float Vx;
            public float Vy;
            public float Life;
            public float MaxLife;
            public float Size;
        }

        private readonly SpaceBackgroundRenderer _background = new SpaceBackgroundRenderer();
        private SKBitmap _shipBitmap;
        private SKBitmap[] _bigAsteroidBitmaps;
        private SKBitmap[] _smallAsteroidBitmaps;
        private SKBitmap _scoutBitmap;
        private SKBitmap _diverBitmap;
        private SKBitmap _bossBitmap;

        private readonly SKPaint _shipPaint = new SKPaint
        {
            IsAntialias = true,
            FilterQuality = SKFilterQuality.Medium
        };
        private readonly SKPaint _glowPaint = new SKPaint
        {
            IsAntialias = true,
            MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3.0f)
        };
        private readonly SKPaint _flameOuterPaint = new SKPaint { IsAntialias = true };
        private readonly SKPaint _flameCorePaint = new SKPaint { IsAntialias = true };
        private readonly SKPaint _sparkPaint = new SKPaint { IsAntialias = true };
        private readonly SKPaint _fxPaint = new SKPaint { IsAntialias = true };
        private readonly SKPaint _strokePaint = new SKPaint
        {
            IsAntialias = true,
            Style = SKPaintStyle.Stroke
        };
        private readonly SKPaint _textPaint = new SKPaint
        {
            IsAntialias = true,
            TextAlign = SKTextAlign.Center,
            FakeBoldText = true
        };
        private readonly SKColorFilter _hitFlashFilter = SKColorFilter.CreateBlendMode(
            new SKColor(255, 255, 255, 200), SKBlendMode.SrcATop);
        private readonly SKColorFilter[] _asteroidTintFilters =
        {
            null,
            SKColorFilter.CreateBlendMode(new SKColor(175, 205, 240, 42), SKBlendMode.SrcATop),
            SKColorFilter.CreateBlendMode(new SKColor(215, 175, 145, 45), SKBlendMode.SrcATop),
            SKColorFilter.CreateBlendMode(new SKColor(145, 165, 195, 50), SKBlendMode.SrcATop),
            SKColorFilter.CreateBlendMode(new SKColor(210, 195, 160, 38), SKBlendMode.SrcATop)
        };
        private readonly SKPath _flamePath = new SKPath();
        private readonly SKPath _shapePath = new SKPath();

        private readonly EngineSpark[] _sparks = new EngineSpark[20];
        private int _nextSparkIndex = 0;
        private float _sparkSpawnTimer = 0f;
        private bool _spawnLeftNext = true;

        private float _animTime = 0f;
        private float _targetTiltX = 0f;
        private float _tiltX = 0f;
        private float _targetThrustY = 0f;
        private float _thrustY = 0f;
        private float _arrivalThrustBoost = 0f;
        private float _dragHintAlpha = 0f;
        private float _dragHintStartTime = -1f;
        private readonly Random _rng = new Random(42);

        public float AnimTime => _animTime;

        public GameRenderer(string shipResourceName = "SpaceInvaders.Resources.Images.player_ship_2.png")
        {
            LoadShipBitmap(shipResourceName);
            _bigAsteroidBitmaps = new[]
            {
                TryLoadBitmap("SpaceInvaders.Resources.Images.asteroid_1.png"),
                TryLoadBitmap("SpaceInvaders.Resources.Images.asteroid_4.png"),
                TryLoadBitmap("SpaceInvaders.Resources.Images.asteroid_5.png")
            };
            _smallAsteroidBitmaps = new[]
            {
                TryLoadBitmap("SpaceInvaders.Resources.Images.asteroid_small_1.png"),
                TryLoadBitmap("SpaceInvaders.Resources.Images.asteroid_small_2.png"),
                TryLoadBitmap("SpaceInvaders.Resources.Images.asteroid_small_3.png"),
                TryLoadBitmap("SpaceInvaders.Resources.Images.asteroid_small_4.png"),
                TryLoadBitmap("SpaceInvaders.Resources.Images.asteroid_small_5.png"),
                TryLoadBitmap("SpaceInvaders.Resources.Images.asteroid_small_6.png"),
                TryLoadBitmap("SpaceInvaders.Resources.Images.asteroid_small_7.png")
            };
            _scoutBitmap = TryLoadBitmap("SpaceInvaders.Resources.Images.enemy_scout.png");
            _diverBitmap = TryLoadBitmap("SpaceInvaders.Resources.Images.enemy_diver.png");
            _bossBitmap = TryLoadBitmap("SpaceInvaders.Resources.Images.boss_tutorial.png");
        }

        // Смена спрайта корабля (например, с «Авангарда» на «Стриж-1» после эпилога)
        public void SetShipSprite(string shipResourceName)
        {
            _shipBitmap?.Dispose();
            _shipBitmap = null;
            LoadShipBitmap(shipResourceName);
        }

        private void LoadShipBitmap(string shipResourceName)
        {
            _shipBitmap = TryLoadBitmap(shipResourceName);
        }

        private static SKBitmap TryLoadBitmap(string resourceName)
        {
            var assembly = typeof(GameRenderer).GetTypeInfo().Assembly;
            try
            {
                using (var stream = assembly.GetManifestResourceStream(resourceName))
                {
                    if (stream != null)
                    {
                        return SKBitmap.Decode(stream);
                    }
                }
            }
            catch
            {
            }
            return null;
        }

        // Управление форсажем двигателей и ускорением звёзд во время прилёта или гиперпрыжка
        public void SetArrivalEffects(float thrustBoost, float bgSpeedMultiplier, float warpStreakStrength)
        {
            _arrivalThrustBoost = thrustBoost;
            _background.SpeedMultiplier = bgSpeedMultiplier;
            _background.WarpStreakStrength = warpStreakStrength;
        }

        public void NotifyPlayerPhysics(float vx, float vy, float maxSpeed, bool isCoasting)
        {
            float refSpeed = maxSpeed > 20f ? maxSpeed : 240f;

            float tiltSource = isCoasting ? -vx * 0.45f : vx;
            float tiltImpulse = tiltSource / (refSpeed * 0.55f);
            if (tiltImpulse > 1f) tiltImpulse = 1f;
            else if (tiltImpulse < -1f) tiltImpulse = -1f;
            _targetTiltX = tiltImpulse;

            float thrustImpulse = -vy / (refSpeed * 0.65f);
            if (thrustImpulse > 1f) thrustImpulse = 1f;
            else if (thrustImpulse < -1f) thrustImpulse = -1f;
            _targetThrustY = thrustImpulse;
        }

        public void NotifyPlayerMove(float stepDx, float stepDy)
        {
            float tiltImpulse = stepDx / 4.2f;
            if (tiltImpulse > 1f) tiltImpulse = 1f;
            else if (tiltImpulse < -1f) tiltImpulse = -1f;
            _targetTiltX = tiltImpulse;

            float thrustImpulse = -stepDy / 4.5f;
            if (thrustImpulse > 1f) thrustImpulse = 1f;
            else if (thrustImpulse < -1f) thrustImpulse = -1f;
            _targetThrustY = thrustImpulse;
        }

        public void Update(double dt)
        {
            Update(dt, null);
        }

        // Обновление фона, инерции крена и искр двигателей
        public void Update(double dt, Player player)
        {
            float fdt = (float)dt;
            _animTime += fdt;

            float vh = (float)GameConfig.VirtualHeight;
            if (vh <= 0) vh = 640f;
            _background.Update(fdt, (float)GameConfig.VirtualWidth, vh);

            float smooth = Math.Min(1f, fdt * 12f);
            _tiltX += (_targetTiltX - _tiltX) * smooth;
            _thrustY += (_targetThrustY - _thrustY) * smooth;

            float decay = Math.Max(0f, 1f - fdt * 5.0f);
            _targetTiltX *= decay;
            _targetThrustY *= decay;

            UpdateEngineSparks(fdt, player);
        }

        private void UpdateEngineSparks(float fdt, Player player)
        {
            for (int i = 0; i < _sparks.Length; i++)
            {
                if (_sparks[i].Life > 0f)
                {
                    _sparks[i].X += _sparks[i].Vx * fdt;
                    _sparks[i].Y += _sparks[i].Vy * fdt;
                    _sparks[i].Life -= fdt;
                }
            }

            if (player == null || !player.IsAlive || player.WeaponsFried)
            {
                return;
            }

            float activeThrust = Math.Max(_thrustY, _arrivalThrustBoost);
            float spawnInterval = activeThrust > 0.25f ? 0.022f : 0.055f;
            _sparkSpawnTimer += fdt;
            if (_sparkSpawnTimer >= spawnInterval)
            {
                _sparkSpawnTimer = 0f;

                float nozzleNormX = _spawnLeftNext ? 0.394f : 0.602f;
                _spawnLeftNext = !_spawnLeftNext;

                float hoverY = GetIdleHoverY();
                float nozzleX = (float)(player.X + player.Width * nozzleNormX);
                float nozzleY = (float)(player.Y + hoverY + player.Height * 0.96);
                float boost = 1f + Math.Max(-0.3f, activeThrust * 0.55f);

                _sparks[_nextSparkIndex] = new EngineSpark
                {
                    X = nozzleX + (float)(_rng.NextDouble() - 0.5) * 3.5f,
                    Y = nozzleY + 3f,
                    Vx = (float)(_rng.NextDouble() - 0.5) * 14f,
                    Vy = (75f + (float)_rng.NextDouble() * 45f) * boost,
                    MaxLife = 0.24f + (float)_rng.NextDouble() * 0.12f,
                    Life = 0.24f + (float)_rng.NextDouble() * 0.12f,
                    Size = 0.9f + (float)_rng.NextDouble() * 0.8f
                };

                _nextSparkIndex = (_nextSparkIndex + 1) % _sparks.Length;
            }
        }

        private float GetIdleHoverY()
        {
            float idleWeight = 1f - Math.Min(1f, Math.Abs(_tiltX) * 0.8f + Math.Abs(_thrustY) * 0.5f);
            return (float)Math.Sin(_animTime * 2.4f) * 2.8f * idleWeight;
        }

        public void Draw(SKCanvas canvas, int width, int height, Player player)
        {
            Draw(canvas, width, height, player, null, 0, 0f, false);
        }

        // Полная отрисовка кадра: космос, пули, враги, корабль, HUD и обратный отсчёт
        public void Draw(
            SKCanvas canvas,
            int width,
            int height,
            Player player,
            TutorialDirector director,
            int countdownDigit,
            float countdownProgress,
            bool isPausedDimmed)
        {
            if (canvas == null || width <= 0 || height <= 0)
            {
                return;
            }

            float scale = (float)width / (float)GameConfig.VirtualWidth;
            float virtualHeight = (float)height / scale;
            GameConfig.VirtualHeight = virtualHeight;

            canvas.Save();
            canvas.Scale(scale, scale);

            // Лёгкая тряска камеры при ЭМИ-ударе босса или попадании
            if (director != null && director.ScreenShakeTimer > 0)
            {
                float shakeAmp = (float)(director.ScreenShakeTimer * 8.5);
                float sx = (float)(Math.Sin(_animTime * 95f) * shakeAmp);
                float sy = (float)(Math.Cos(_animTime * 110f) * shakeAmp * 0.7f);
                canvas.Translate(sx, sy);
            }

            _background.Draw(canvas, (float)GameConfig.VirtualWidth, virtualHeight);
            DrawEngineSparks(canvas);

            if (director != null)
            {
                DrawDiveTelegraphs(canvas, director);
                DrawBullets(canvas, director);
                DrawEnemies(canvas, director);
                DrawEmpBeam(canvas, director, virtualHeight);
                DrawExplosions(canvas, director);
            }

            if (player != null && player.IsAlive)
            {
                DrawPlayerShip(canvas, player, director);

                bool showHint = director != null && director.ShowFlightDragHint && !isPausedDimmed && countdownDigit <= 0;
                if (showHint)
                {
                    if (_dragHintStartTime < 0f) _dragHintStartTime = _animTime;
                    _dragHintAlpha = Math.Min(1f, _dragHintAlpha + 0.06f);
                }
                else
                {
                    _dragHintAlpha = Math.Max(0f, _dragHintAlpha - 0.12f);
                    if (_dragHintAlpha <= 0f) _dragHintStartTime = -1f;
                }

                if (_dragHintAlpha > 0.01f)
                {
                    DrawFlightDragHint(canvas, player, _dragHintAlpha);
                }
            }

            if (player != null)
            {
                DrawSideVitalBars(canvas, player, director);
            }

            if (director != null)
            {
                DrawBossHpBar(canvas, director);
                DrawDamageAndHyperjumpFlash(canvas, player, director, virtualHeight);
            }

            // Затемнение и жёлтый пиксельный отсчёт 3 -> 2 -> 1 при возобновлении
            if (isPausedDimmed || countdownDigit > 0)
            {
                _fxPaint.Color = new SKColor(5, 8, 17, 110);
                canvas.DrawRect(0, 0, (float)GameConfig.VirtualWidth, virtualHeight, _fxPaint);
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
                    virtualHeight * 0.46f,
                    14.5f * pop,
                    alpha);
            }

            canvas.Restore();
        }

        private void DrawEngineSparks(SKCanvas canvas)
        {
            for (int i = 0; i < _sparks.Length; i++)
            {
                var spark = _sparks[i];
                if (spark.Life <= 0f || spark.MaxLife <= 0f) continue;

                float ratio = spark.Life / spark.MaxLife;
                byte alpha = (byte)(180 * ratio);
                _sparkPaint.Color = new SKColor(60, 225, 255, alpha);
                canvas.DrawCircle(spark.X, spark.Y, spark.Size * ratio, _sparkPaint);
            }
        }

        // Пунктирная линия прицеливания перед пикированием камикадзе
        private void DrawDiveTelegraphs(SKCanvas canvas, TutorialDirector director)
        {
            for (int i = 0; i < director.Enemies.Count; i++)
            {
                var e = director.Enemies[i];
                if (!e.IsAlive || e.Type != EnemyType.Diver || e.BehaviorState != EnemyBehaviorState.Telegraphing)
                {
                    continue;
                }

                double rad = e.RotationAngle * Math.PI / 180.0;
                float cx = (float)(e.X + e.Width * 0.5 - Math.Sin(rad) * e.Height * 0.44);
                float cy = (float)(e.Y + e.Height * 0.5 + Math.Cos(rad) * e.Height * 0.44);
                float tx = (float)e.TargetX;
                float ty = (float)e.TargetY;
                float blink = 0.45f + 0.55f * (float)Math.Abs(Math.Sin(_animTime * 18f));

                _strokePaint.Color = new SKColor(248, 81, 73, (byte)(170 * blink));
                _strokePaint.StrokeWidth = 1.6f;
                _strokePaint.PathEffect = SKPathEffect.CreateDash(new[] { 6f, 5f }, -_animTime * 40f);
                canvas.DrawLine(cx, cy, tx, ty, _strokePaint);
                _strokePaint.PathEffect = null;

                _strokePaint.Color = new SKColor(255, 110, 90, (byte)(210 * blink));
                canvas.DrawCircle(tx, ty, 10f, _strokePaint);
            }
        }

        // Лазеры игрока и плазменные сгустки врагов
        private void DrawBullets(SKCanvas canvas, TutorialDirector director)
        {
            for (int i = 0; i < director.Bullets.Count; i++)
            {
                var b = director.Bullets[i];
                if (!b.IsActive) continue;

                float x = (float)b.X;
                float y = (float)b.Y;
                float w = (float)b.Width;
                float h = (float)b.Height;
                float cx = x + w * 0.5f;
                float cy = y + h * 0.5f;

                if (b.IsFromPlayer)
                {
                    _glowPaint.Color = new SKColor(40, 220, 255, 165);
                    canvas.DrawOval(cx, cy, w * 1.45f, h * 0.65f, _glowPaint);

                    _fxPaint.Color = new SKColor(56, 220, 255, 240);
                    canvas.DrawRoundRect(x, y, w, h, w * 0.5f, w * 0.5f, _fxPaint);

                    _fxPaint.Color = new SKColor(235, 252, 255, 255);
                    canvas.DrawRoundRect(x + w * 0.25f, y + 1.5f, w * 0.5f, h - 3f, 1f, 1f, _fxPaint);
                }
                else
                {
                    SKColor outer = b.Kind == BulletKind.BossPlasma
                        ? new SKColor(255, 70, 95, 220)
                        : new SKColor(255, 120, 45, 220);

                    _glowPaint.Color = new SKColor(outer.Red, outer.Green, outer.Blue, 150);
                    canvas.DrawOval(cx, cy, w * 1.2f, h * 0.8f, _glowPaint);

                    _fxPaint.Color = outer;
                    canvas.DrawRoundRect(x, y, w, h, w * 0.5f, w * 0.5f, _fxPaint);

                    _fxPaint.Color = new SKColor(255, 235, 175, 245);
                    canvas.DrawCircle(cx, cy, Math.Max(1.6f, w * 0.30f), _fxPaint);
                }
            }
        }

        private void DrawEnemies(SKCanvas canvas, TutorialDirector director)
        {
            for (int i = 0; i < director.Enemies.Count; i++)
            {
                var enemy = director.Enemies[i];
                if (!enemy.IsAlive) continue;

                switch (enemy.Type)
                {
                    case EnemyType.Asteroid:
                        DrawAsteroid(canvas, enemy);
                        break;
                    case EnemyType.Scout:
                        DrawScout(canvas, enemy);
                        break;
                    case EnemyType.Diver:
                        DrawDiver(canvas, enemy);
                        break;
                    case EnemyType.TutorialBoss:
                        DrawTutorialBoss(canvas, enemy, director);
                        break;
                }
            }
        }

        private void DrawAsteroid(SKCanvas canvas, Enemy rock)
        {
            float cx = (float)(rock.X + rock.Width * 0.5);
            float cy = (float)(rock.Y + rock.Height * 0.5);
            float r = (float)(Math.Min(rock.Width, rock.Height) * 0.48);
            bool isSmall = rock.Row > 0;

            canvas.Save();
            canvas.Translate(cx, cy);
            canvas.RotateDegrees((float)rock.RotationAngle);
            if (rock.FlipX || rock.FlipY)
            {
                canvas.Scale(rock.FlipX ? -1f : 1f, rock.FlipY ? -1f : 1f);
            }

            SKBitmap bmp = isSmall
                ? GetAsteroidBitmap(_smallAsteroidBitmaps, rock.Column)
                : GetAsteroidBitmap(_bigAsteroidBitmaps, rock.Column);
            if (bmp != null)
            {
                if (rock.HitFlashTimer > 0)
                {
                    _shipPaint.ColorFilter = _hitFlashFilter;
                }
                else
                {
                    int tintIdx = Math.Abs(rock.VisualTintIndex) % _asteroidTintFilters.Length;
                    _shipPaint.ColorFilter = _asteroidTintFilters[tintIdx];
                }
                var rect = new SKRect(-(float)rock.Width * 0.5f, -(float)rock.Height * 0.5f, (float)rock.Width * 0.5f, (float)rock.Height * 0.5f);
                canvas.DrawBitmap(bmp, rect, _shipPaint);
                _shipPaint.ColorFilter = null;
            }
            else if (isSmall)
            {
                // Угловатый колотый осколок маленького астероида с резкой гранью скола
                _shapePath.Reset();
                _shapePath.MoveTo(-r * 0.95f, -r * 0.25f);
                _shapePath.LineTo(-r * 0.15f, -r * 1.05f);
                _shapePath.LineTo(r * 0.92f, -r * 0.40f);
                _shapePath.LineTo(r * 0.58f, r * 0.88f);
                _shapePath.LineTo(-r * 0.62f, r * 0.72f);
                _shapePath.Close();

                _fxPaint.Color = rock.HitFlashTimer > 0
                    ? new SKColor(235, 245, 255)
                    : new SKColor(86, 98, 118);
                canvas.DrawPath(_shapePath, _fxPaint);

                // Светлая грань свежего скола без мелких кратеров
                _flamePath.Reset();
                _flamePath.MoveTo(-r * 0.15f, -r * 1.05f);
                _flamePath.LineTo(r * 0.92f, -r * 0.40f);
                _flamePath.LineTo(r * 0.08f, r * 0.05f);
                _flamePath.Close();
                _fxPaint.Color = rock.HitFlashTimer > 0
                    ? SKColors.White
                    : new SKColor(126, 140, 162);
                canvas.DrawPath(_flamePath, _fxPaint);

                _strokePaint.Color = new SKColor(175, 192, 215);
                _strokePaint.StrokeWidth = 1.4f;
                canvas.DrawPath(_shapePath, _strokePaint);
            }
            else
            {
                // Запасной процедурный силуэт большого астероида до загрузки PNG
                _shapePath.Reset();
                float[] ratios = { 0.96f, 0.80f, 1.02f, 0.88f, 0.98f, 0.76f, 0.94f, 0.85f };
                for (int i = 0; i < 8; i++)
                {
                    float a = (float)(i * Math.PI * 2.0 / 8.0);
                    float rr = r * ratios[i];
                    float px = (float)Math.Cos(a) * rr;
                    float py = (float)Math.Sin(a) * rr;
                    if (i == 0) _shapePath.MoveTo(px, py);
                    else _shapePath.LineTo(px, py);
                }
                _shapePath.Close();

                _fxPaint.Color = rock.HitFlashTimer > 0
                    ? new SKColor(225, 240, 255)
                    : new SKColor(96, 108, 126);
                canvas.DrawPath(_shapePath, _fxPaint);

                _strokePaint.Color = new SKColor(158, 174, 198);
                _strokePaint.StrokeWidth = 1.6f;
                canvas.DrawPath(_shapePath, _strokePaint);

                _fxPaint.Color = new SKColor(62, 70, 84);
                canvas.DrawCircle(-r * 0.28f, -r * 0.16f, r * 0.22f, _fxPaint);
                canvas.DrawCircle(r * 0.26f, r * 0.24f, r * 0.16f, _fxPaint);
            }

            canvas.Restore();
        }

        private void DrawScout(SKCanvas canvas, Enemy scout)
        {
            float x = (float)scout.X;
            float y = (float)scout.Y;
            float w = (float)scout.Width;
            float h = (float)scout.Height;
            float cx = x + w * 0.5f;

            if (_scoutBitmap != null)
            {
                _shipPaint.ColorFilter = scout.HitFlashTimer > 0 ? _hitFlashFilter : null;
                canvas.DrawBitmap(_scoutBitmap, new SKRect(x, y, x + w, y + h), _shipPaint);
                _shipPaint.ColorFilter = null;
                return;
            }

            // Запасной процедурный дрон-разведчик (носом вниз)
            _shapePath.Reset();
            _shapePath.MoveTo(cx, y + h);
            _shapePath.LineTo(x, y + h * 0.30f);
            _shapePath.LineTo(x + w * 0.28f, y);
            _shapePath.LineTo(x + w * 0.72f, y);
            _shapePath.LineTo(x + w, y + h * 0.30f);
            _shapePath.Close();

            _fxPaint.Color = scout.HitFlashTimer > 0
                ? SKColors.White
                : new SKColor(72, 118, 165);
            canvas.DrawPath(_shapePath, _fxPaint);

            _strokePaint.Color = new SKColor(125, 211, 252);
            _strokePaint.StrokeWidth = 1.4f;
            canvas.DrawPath(_shapePath, _strokePaint);

            _fxPaint.Color = new SKColor(255, 120, 60);
            canvas.DrawOval(cx, y + h * 0.45f, w * 0.14f, h * 0.16f, _fxPaint);
        }

        private void DrawDiver(SKCanvas canvas, Enemy diver)
        {
            float x = (float)diver.X;
            float y = (float)diver.Y;
            float w = (float)diver.Width;
            float h = (float)diver.Height;
            float cx = x + w * 0.5f;
            float cy = y + h * 0.5f;

            canvas.Save();
            canvas.Translate(cx, cy);
            canvas.RotateDegrees((float)diver.RotationAngle);
            canvas.Translate(-cx, -cy);

            if (_diverBitmap != null)
            {
                _shipPaint.ColorFilter = diver.HitFlashTimer > 0 ? _hitFlashFilter : null;
                canvas.DrawBitmap(_diverBitmap, new SKRect(x, y, x + w, y + h), _shipPaint);
                _shipPaint.ColorFilter = null;
                canvas.Restore();
                return;
            }

            // Запасной острый пикирующий камикадзе (носом вниз)
            _shapePath.Reset();
            _shapePath.MoveTo(cx, y + h);
            _shapePath.LineTo(x, y + h * 0.12f);
            _shapePath.LineTo(cx, y + h * 0.28f);
            _shapePath.LineTo(x + w, y + h * 0.12f);
            _shapePath.Close();

            _fxPaint.Color = diver.HitFlashTimer > 0
                ? SKColors.White
                : new SKColor(195, 58, 68);
            canvas.DrawPath(_shapePath, _fxPaint);

            _strokePaint.Color = new SKColor(255, 165, 90);
            _strokePaint.StrokeWidth = 1.4f;
            canvas.DrawPath(_shapePath, _strokePaint);

            _fxPaint.Color = new SKColor(255, 225, 95);
            canvas.DrawCircle(cx, y + h * 0.48f, 3.2f, _fxPaint);

            canvas.Restore();
        }

        private void DrawTutorialBoss(SKCanvas canvas, Enemy boss, TutorialDirector director)
        {
            float x = (float)boss.X;
            float y = (float)boss.Y;
            float w = (float)boss.Width;
            float h = (float)boss.Height;
            float cx = x + w * 0.5f;

            if (_bossBitmap != null)
            {
                _shipPaint.ColorFilter = boss.HitFlashTimer > 0 ? _hitFlashFilter : null;
                canvas.DrawBitmap(_bossBitmap, new SKRect(x, y, x + w, y + h), _shipPaint);
                _shipPaint.ColorFilter = null;
            }
            else
            {
                // Запасной тяжёлый перехватчик босса (носом вниз)
                _shapePath.Reset();
                _shapePath.MoveTo(cx, y + h);
                _shapePath.LineTo(x + w * 0.28f, y + h * 0.72f);
                _shapePath.LineTo(x, y + h * 0.46f);
                _shapePath.LineTo(x + w * 0.10f, y + h * 0.10f);
                _shapePath.LineTo(x + w * 0.34f, y);
                _shapePath.LineTo(x + w * 0.66f, y);
                _shapePath.LineTo(x + w * 0.90f, y + h * 0.10f);
                _shapePath.LineTo(x + w, y + h * 0.46f);
                _shapePath.LineTo(x + w * 0.72f, y + h * 0.72f);
                _shapePath.Close();

                _fxPaint.Color = boss.HitFlashTimer > 0
                    ? new SKColor(255, 245, 245)
                    : new SKColor(68, 48, 86);
                canvas.DrawPath(_shapePath, _fxPaint);

                _strokePaint.Color = new SKColor(248, 81, 73);
                _strokePaint.StrokeWidth = 2.0f;
                canvas.DrawPath(_shapePath, _strokePaint);

                // Орудийные крылья и центральное ядро
                _fxPaint.Color = new SKColor(255, 110, 65);
                canvas.DrawRect(x + w * 0.16f, y + h * 0.32f, 6, 16, _fxPaint);
                canvas.DrawRect(x + w * 0.84f - 6, y + h * 0.32f, 6, 16, _fxPaint);

                _fxPaint.Color = new SKColor(255, 65, 115);
                canvas.DrawCircle(cx, y + h * 0.48f, 9f, _fxPaint);
            }

            // Свечение зарядки орудий босса перед залпом
            if (director.BossChargeProgress > 0)
            {
                float p = (float)director.BossChargeProgress;
                _glowPaint.Color = new SKColor(255, 130, 50, (byte)(210 * p));
                canvas.DrawCircle(x + w * 0.08f, y + h * 0.72f, 4f + 5f * p, _glowPaint);
                canvas.DrawCircle(x + w * 0.92f, y + h * 0.72f, 4f + 5f * p, _glowPaint);
                if (boss.BossPhase >= 2)
                {
                    canvas.DrawCircle(cx, y + h * 0.85f, 4f + 6f * p, _glowPaint);
                }
            }

            // Перегрузка центрального реактора босса на 50% HP перед ЭМИ-ударом
            if (director.BossOverchargeProgress > 0)
            {
                float p = (float)director.BossOverchargeProgress;
                float coreY = y + h * 0.50f;
                _glowPaint.Color = new SKColor(195, 75, 255, (byte)(220 * p));
                canvas.DrawCircle(cx, coreY, 12f + 24f * p, _glowPaint);

                _strokePaint.Color = new SKColor(255, 90, 140, (byte)(230 * p));
                _strokePaint.StrokeWidth = 2.2f;
                canvas.DrawCircle(cx, coreY, 36f * (1f - p * 0.6f), _strokePaint);

                _fxPaint.Color = new SKColor(255, 235, 255, 240);
                canvas.DrawCircle(cx, coreY, 5f + 9f * p, _fxPaint);
            }
        }

        private SKBitmap GetAsteroidBitmap(SKBitmap[] bitmaps, int variantIndex)
        {
            if (bitmaps == null || bitmaps.Length == 0)
            {
                return null;
            }
            int idx = Math.Abs(variantIndex) % bitmaps.Length;
            if (bitmaps[idx] != null)
            {
                return bitmaps[idx];
            }
            for (int i = 0; i < bitmaps.Length; i++)
            {
                if (bitmaps[i] != null) return bitmaps[i];
            }
            return null;
        }

        private void DrawEmpBeam(SKCanvas canvas, TutorialDirector director, float vh)
        {
            if (director.EmpBeamTimer <= 0) return;

            float ratio = (float)(director.EmpBeamTimer / 0.65);
            float cx = (float)director.EmpBeamX;
            float topY = (float)director.EmpBeamTopY;
            float beamW = 34f * ratio + 10f;

            _glowPaint.Color = new SKColor(180, 75, 255, (byte)(200 * ratio));
            canvas.DrawRect(cx - beamW, topY, beamW * 2f, vh - topY, _glowPaint);

            _fxPaint.Color = new SKColor(230, 150, 255, (byte)(220 * ratio));
            canvas.DrawRect(cx - beamW * 0.35f, topY, beamW * 0.7f, vh - topY, _fxPaint);
        }

        private void DrawExplosions(SKCanvas canvas, TutorialDirector director)
        {
            for (int i = 0; i < director.Explosions.Count; i++)
            {
                var exp = director.Explosions[i];
                if (exp.IsFinished || exp.Duration <= 0) continue;

                float t = (float)(exp.Elapsed / exp.Duration);
                float cx = (float)(exp.X + exp.Width * 0.5);
                float cy = (float)(exp.Y + exp.Height * 0.5);
                float maxR = (float)(Math.Max(exp.Width, exp.Height) * 0.55);
                byte alpha = (byte)(220 * (1f - t));

                _glowPaint.Color = new SKColor(255, 165, 45, (byte)(alpha * 0.75f));
                canvas.DrawCircle(cx, cy, maxR * (0.35f + t * 0.8f), _glowPaint);

                _strokePaint.Color = new SKColor(115, 230, 255, alpha);
                _strokePaint.StrokeWidth = 2.0f * (1f - t * 0.6f);
                canvas.DrawCircle(cx, cy, maxR * (0.25f + t * 0.9f), _strokePaint);
            }
        }

        // Отрисовка корабля игрока с парением, креном, RCS, дульной вспышкой и куполом щита
        private void DrawPlayerShip(SKCanvas canvas, Player player, TutorialDirector director)
        {
            float px = (float)player.X;
            float py = (float)player.Y + GetIdleHoverY();
            float pw = (float)player.Width;
            float ph = (float)player.Height;
            float cx = px + pw * 0.5f;
            float cy = py + ph * 0.5f;

            // При выжженных системах в гиперпрыжке корпус слегка дрожит
            if (player.WeaponsFried)
            {
                px += (float)(Math.Sin(_animTime * 68f) * 1.8);
                py += (float)(Math.Cos(_animTime * 54f) * 1.2);
                cx = px + pw * 0.5f;
                cy = py + ph * 0.5f;
            }

            float idleWeight = 1f - Math.Min(1f, Math.Abs(_tiltX) + Math.Abs(_thrustY));
            float idleRoll = (float)Math.Sin(_animTime * 1.7f) * 1.4f * idleWeight;

            canvas.Save();

            canvas.Translate(cx, cy);
            canvas.RotateDegrees(_tiltX * 6.5f + idleRoll);
            canvas.Scale(1f - Math.Abs(_tiltX) * 0.055f, 1f);
            canvas.Translate(-cx, -cy);

            if (!player.WeaponsFried)
            {
                float nozzleY = py + ph * 0.94f;
                float leftNozzleX = px + pw * 0.394f;
                float rightNozzleX = px + pw * 0.602f;

                float flicker = 1f + 0.13f * (float)Math.Sin(_animTime * 34f)
                                   + 0.07f * (float)Math.Sin(_animTime * 53f);
                float totalThrust = _thrustY + _arrivalThrustBoost;
                float thrustScale = (1f + totalThrust * 0.45f) * flicker;
                if (thrustScale < 0.55f) thrustScale = 0.55f;

                DrawEngineFlame(canvas, leftNozzleX, nozzleY, pw * 0.065f, ph * 0.50f * thrustScale, 0f);
                DrawEngineFlame(canvas, rightNozzleX, nozzleY, pw * 0.065f, ph * 0.50f * thrustScale, 1.3f);

                DrawRcsThrusters(canvas, px, py, pw, ph);
            }

            // Вспышка у стволов при стрельбе из миниганов
            if (director != null && director.MuzzleFlashTimer > 0 && !player.WeaponsFried)
            {
                float flashAlpha = (float)(director.MuzzleFlashTimer / 0.05);
                _glowPaint.Color = new SKColor(145, 245, 255, (byte)(210 * flashAlpha));
                if (director.IsTutorial)
                {
                    canvas.DrawCircle(px + pw * 0.21f, py + ph * 0.12f, 4.8f, _glowPaint);
                    canvas.DrawCircle(px + pw * 0.79f, py + ph * 0.12f, 4.8f, _glowPaint);
                }
                else
                {
                    canvas.DrawCircle(px + pw * 0.50f, py + 2f, 5.2f, _glowPaint);
                }
            }

            if (_shipBitmap != null)
            {
                if (player.HullHitTimer > 0 && ((int)(_animTime * 28f) % 2 == 0))
                {
                    _shipPaint.ColorFilter = _hitFlashFilter;
                }
                var shipRect = new SKRect(px, py, px + pw, py + ph);
                canvas.DrawBitmap(_shipBitmap, shipRect, _shipPaint);
                _shipPaint.ColorFilter = null;
            }

            DrawCockpitAndGrilleGlow(canvas, px, py, pw, ph);

            // Купол щита при попадании или полном восстановлении
            if (player.ShieldHitTimer > 0 || player.ShieldReadyPulseTimer > 0)
            {
                float t = player.ShieldHitTimer > 0
                    ? (float)(player.ShieldHitTimer / 0.35)
                    : (float)(player.ShieldReadyPulseTimer / 0.45);
                _fxPaint.Color = new SKColor(56, 189, 248, (byte)(65 * t));
                canvas.DrawOval(cx, cy, pw * 0.62f, ph * 0.68f, _fxPaint);

                _strokePaint.Color = new SKColor(125, 235, 255, (byte)(220 * t));
                _strokePaint.StrokeWidth = 1.8f;
                canvas.DrawOval(cx, cy, pw * 0.62f, ph * 0.68f, _strokePaint);
            }

            canvas.Restore();
        }

        // Анимированный палец-подсказка со стрелками крестом над кораблём до первого касания
        private void DrawFlightDragHint(SKCanvas canvas, Player player, float alpha)
        {
            float anchorX = (float)(player.X + player.Width * 0.5);
            float anchorY = (float)(player.Y - 48.0);

            const float rangeX = 34f;
            const float rangeY = 22f;
            float elapsed = _dragHintStartTime >= 0f ? Math.Max(0f, _animTime - _dragHintStartTime) : 0f;
            float cycle = elapsed % 3.2f;
            bool isHoriz = cycle < 1.6f;

            float ox = 0f;
            float oy = 0f;
            if (isHoriz)
            {
                float u = cycle / 1.6f;
                ox = (float)Math.Sin(u * Math.PI * 2.0) * rangeX;
            }
            else
            {
                float u = (cycle - 1.6f) / 1.6f;
                oy = -(float)Math.Sin(u * Math.PI * 2.0) * rangeY;
            }

            // Направляющие оси креста со стрелками в 4 стороны
            byte hAlpha = (byte)((isHoriz ? 185 : 85) * alpha);
            byte vAlpha = (byte)((!isHoriz ? 185 : 85) * alpha);

            _strokePaint.StrokeWidth = 1.6f;
            _strokePaint.StrokeCap = SKStrokeCap.Round;

            _strokePaint.Color = new SKColor(125, 220, 255, hAlpha);
            canvas.DrawLine(anchorX - rangeX - 6f, anchorY, anchorX + rangeX + 6f, anchorY, _strokePaint);
            DrawArrowTip(canvas, anchorX - rangeX - 8f, anchorY, -1f, 0f, _strokePaint.Color);
            DrawArrowTip(canvas, anchorX + rangeX + 8f, anchorY, 1f, 0f, _strokePaint.Color);

            _strokePaint.Color = new SKColor(125, 220, 255, vAlpha);
            canvas.DrawLine(anchorX, anchorY - rangeY - 6f, anchorX, anchorY + rangeY + 6f, _strokePaint);
            DrawArrowTip(canvas, anchorX, anchorY - rangeY - 8f, 0f, -1f, _strokePaint.Color);
            DrawArrowTip(canvas, anchorX, anchorY + rangeY + 8f, 0f, 1f, _strokePaint.Color);

            float tipX = anchorX + ox;
            float tipY = anchorY + oy;

            // Светящееся кольцо касания под кончиком пальца
            float ripple = 0.65f + 0.35f * (float)Math.Sin(elapsed * 6.0f);
            _glowPaint.Color = new SKColor(56, 205, 255, (byte)(145 * ripple * alpha));
            canvas.DrawCircle(tipX, tipY, 11f, _glowPaint);

            _strokePaint.Color = new SKColor(165, 240, 255, (byte)(185 * alpha));
            _strokePaint.StrokeWidth = 1.4f;
            canvas.DrawCircle(tipX, tipY, 6.2f + 2.2f * ripple, _strokePaint);

            // Векторная иконка кисти/пальца, указывающая на точку касания
            canvas.Save();
            canvas.Translate(tipX, tipY);
            canvas.RotateDegrees(-12f);

            _shapePath.Reset();
            _shapePath.MoveTo(-3.0f, 1.5f);
            _shapePath.QuadTo(0f, -2.5f, 3.0f, 1.5f);
            _shapePath.LineTo(3.0f, 12.0f);
            _shapePath.QuadTo(6.0f, 9.8f, 8.6f, 12.2f);
            _shapePath.LineTo(8.6f, 14.5f);
            _shapePath.QuadTo(11.4f, 11.4f, 14.0f, 13.8f);
            _shapePath.LineTo(14.0f, 20.5f);
            _shapePath.QuadTo(13.5f, 26.0f, 9.5f, 29.0f);
            _shapePath.LineTo(-1.8f, 29.0f);
            _shapePath.LineTo(-8.8f, 20.5f);
            _shapePath.QuadTo(-10.8f, 17.2f, -7.8f, 15.2f);
            _shapePath.QuadTo(-5.2f, 14.5f, -3.0f, 17.5f);
            _shapePath.Close();

            _fxPaint.Color = new SKColor(240, 248, 255, (byte)(240 * alpha));
            canvas.DrawPath(_shapePath, _fxPaint);

            _strokePaint.Color = new SKColor(14, 28, 48, (byte)(235 * alpha));
            _strokePaint.StrokeWidth = 1.6f;
            canvas.DrawPath(_shapePath, _strokePaint);

            canvas.Restore();
            _strokePaint.StrokeCap = SKStrokeCap.Butt;
        }

        private void DrawArrowTip(SKCanvas canvas, float tipX, float tipY, float dirX, float dirY, SKColor color)
        {
            const float size = 4.5f;
            float perpX = -dirY * size;
            float perpY = dirX * size;
            float backX = tipX - dirX * size;
            float backY = tipY - dirY * size;

            _strokePaint.Color = color;
            _strokePaint.StrokeWidth = 1.6f;
            canvas.DrawLine(backX + perpX, backY + perpY, tipX, tipY, _strokePaint);
            canvas.DrawLine(backX - perpX, backY - perpY, tipX, tipY, _strokePaint);
        }

        // Вертикальные полоски: слева — здоровье корпуса, справа — силовой щит (опущены на 20; мигают жёлтым при объяснении в обучении)
        private void DrawSideVitalBars(SKCanvas canvas, Player player, TutorialDirector director)
        {
            const float barW = 9f;
            const float barH = 132f;
            const float topY = 98f;
            const float leftX = 11f;
            float rightX = (float)GameConfig.VirtualWidth - 11f - barW;

            bool highlightHealth = director != null && director.HighlightHealthBar;
            bool highlightShield = director != null && director.HighlightShieldBar;
            float pulse = (highlightHealth || highlightShield)
                ? (0.25f + 0.75f * (0.5f + 0.5f * (float)Math.Sin(_animTime * 9.5f)))
                : 0f;

            // Левая полоска: здоровье корпуса (зелёный -> оранжевый -> красный)
            float hpRatio = player.MaxHp > 0 ? (float)(player.Hp / player.MaxHp) : 0f;
            SKColor hpColor = hpRatio > 0.55f
                ? new SKColor(63, 185, 80)
                : (hpRatio > 0.25f ? new SKColor(235, 165, 45) : new SKColor(248, 81, 73));
            DrawVerticalBar(canvas, leftX, topY, barW, barH, hpRatio, hpColor, highlightHealth, pulse, false);
            DrawHullPlusIcon(canvas, leftX + barW * 0.5f, topY - 10f, hpColor);

            // Правая полоска: энергетический щит (голубой) + волна при регенерации
            float shieldRatio = player.MaxShield > 0 ? (float)(player.Shield / player.MaxShield) : 0f;
            SKColor shieldColor = player.ShieldsFried
                ? new SKColor(110, 120, 138)
                : new SKColor(56, 189, 248);
            DrawVerticalBar(canvas, rightX, topY, barW, barH, shieldRatio, shieldColor, highlightShield, pulse, player.IsShieldRecharging);
            DrawShieldHexIcon(canvas, rightX + barW * 0.5f, topY - 10f, shieldColor);
        }

        private void DrawVerticalBar(
            SKCanvas canvas,
            float x,
            float y,
            float w,
            float h,
            float ratio,
            SKColor fillColor,
            bool highlight,
            float pulse,
            bool isRecharging)
        {
            if (ratio < 0f) ratio = 0f;
            if (ratio > 1f) ratio = 1f;

            // Подложка в стиле стеклянного интерфейса и жёлто-оранжевое мигание в обучении
            if (highlight)
            {
                _glowPaint.Color = new SKColor(255, 200, 35, (byte)(220 * pulse));
                canvas.DrawRoundRect(x - 2.5f, y - 2.5f, w + 5f, h + 5f, 6.5f, 6.5f, _glowPaint);
            }

            _fxPaint.Color = new SKColor(13, 19, 32, 195);
            canvas.DrawRoundRect(x, y, w, h, 4.5f, 4.5f, _fxPaint);

            if (ratio > 0.005f)
            {
                float fillH = (h - 2f) * ratio;
                float fillY = y + h - 1f - fillH;

                _glowPaint.Color = new SKColor(fillColor.Red, fillColor.Green, fillColor.Blue, 110);
                canvas.DrawRoundRect(x + 1f, fillY, w - 2f, fillH, 3.5f, 3.5f, _glowPaint);

                _fxPaint.Color = fillColor;
                canvas.DrawRoundRect(x + 1f, fillY, w - 2f, fillH, 3.5f, 3.5f, _fxPaint);

                // Бегущий блик снизу вверх во время перезарядки щита
                if (isRecharging && fillH > 10f)
                {
                    float wavePos = (_animTime * 1.4f) % 1.0f;
                    float glowY = fillY + fillH * (1f - wavePos);
                    _fxPaint.Color = new SKColor(220, 250, 255, 190);
                    canvas.DrawRect(x + 1.5f, Math.Max(fillY, glowY - 4f), w - 3f, 6f, _fxPaint);
                }
            }

            // Деления-насечки для читаемости
            _fxPaint.Color = new SKColor(5, 8, 17, 130);
            for (int seg = 1; seg <= 3; seg++)
            {
                float tickY = y + h * (seg * 0.25f);
                canvas.DrawRect(x + 1f, tickY, w - 2f, 1f, _fxPaint);
            }

            _strokePaint.Color = highlight
                ? new SKColor(255, 205, 45, (byte)(120 + 135 * pulse))
                : new SKColor(125, 211, 252, 95);
            _strokePaint.StrokeWidth = highlight ? 2.2f : 1.0f;
            canvas.DrawRoundRect(x, y, w, h, 4.5f, 4.5f, _strokePaint);
        }

        private void DrawHullPlusIcon(SKCanvas canvas, float cx, float cy, SKColor color)
        {
            _fxPaint.Color = color;
            canvas.DrawRoundRect(cx - 4.5f, cy - 1.5f, 9f, 3f, 1f, 1f, _fxPaint);
            canvas.DrawRoundRect(cx - 1.5f, cy - 4.5f, 3f, 9f, 1f, 1f, _fxPaint);
        }

        private void DrawShieldHexIcon(SKCanvas canvas, float cx, float cy, SKColor color)
        {
            _shapePath.Reset();
            _shapePath.MoveTo(cx, cy - 5.2f);
            _shapePath.LineTo(cx + 4.4f, cy - 2.8f);
            _shapePath.LineTo(cx + 3.6f, cy + 2.2f);
            _shapePath.LineTo(cx, cy + 5.2f);
            _shapePath.LineTo(cx - 3.6f, cy + 2.2f);
            _shapePath.LineTo(cx - 4.4f, cy - 2.8f);
            _shapePath.Close();

            _fxPaint.Color = new SKColor(color.Red, color.Green, color.Blue, 180);
            canvas.DrawPath(_shapePath, _fxPaint);
            _strokePaint.Color = color;
            _strokePaint.StrokeWidth = 1.1f;
            canvas.DrawPath(_shapePath, _strokePaint);
        }

        // Полоска HP босса сверху по центру экрана с отметками 3 стадий
        private void DrawBossHpBar(SKCanvas canvas, TutorialDirector director)
        {
            var boss = director.ActiveBoss;
            if (boss == null) return;

            const float barW = 216f;
            const float barH = 10f;
            float x = ((float)GameConfig.VirtualWidth - barW) * 0.5f;
            const float y = 26f;

            string bossTitle = LocalizationResourceManager.Instance["Tut_Boss_Name"];
            _textPaint.Color = new SKColor(240, 246, 252, 225);
            _textPaint.TextSize = 10.5f;
            canvas.DrawText(bossTitle, (float)GameConfig.VirtualWidth * 0.5f, y - 5f, _textPaint);

            _fxPaint.Color = new SKColor(18, 12, 24, 210);
            canvas.DrawRoundRect(x, y, barW, barH, 5f, 5f, _fxPaint);

            float ratio = boss.MaxHp > 0 ? Math.Max(0f, (float)(boss.Hp / boss.MaxHp)) : 0f;
            if (ratio > 0f)
            {
                float fillW = (barW - 2f) * ratio;
                SKColor barColor = boss.BossPhase >= 3
                    ? new SKColor(200, 75, 255, 245)
                    : (boss.BossPhase == 2 ? new SKColor(255, 110, 50, 245) : new SKColor(248, 81, 73, 245));

                _glowPaint.Color = new SKColor(barColor.Red, barColor.Green, barColor.Blue, 135);
                canvas.DrawRoundRect(x + 1f, y + 1f, fillW, barH - 2f, 4f, 4f, _glowPaint);

                _fxPaint.Color = barColor;
                canvas.DrawRoundRect(x + 1f, y + 1f, fillW, barH - 2f, 4f, 4f, _fxPaint);
            }

            // Метки границ трёх стадий (900 HP = 30% и 2000 HP = 66.7%)
            _fxPaint.Color = new SKColor(255, 255, 255, 155);
            canvas.DrawRect(x + barW * 0.30f - 0.5f, y + 1f, 1f, barH - 2f, _fxPaint);
            canvas.DrawRect(x + barW * 2f / 3f - 0.5f, y + 1f, 1f, barH - 2f, _fxPaint);

            _strokePaint.Color = new SKColor(255, 160, 145, 180);
            _strokePaint.StrokeWidth = 1.1f;
            canvas.DrawRoundRect(x, y, barW, barH, 5f, 5f, _strokePaint);
        }

        private void DrawDamageAndHyperjumpFlash(SKCanvas canvas, Player player, TutorialDirector director, float vh)
        {
            if (player != null && player.HullHitTimer > 0)
            {
                byte a = (byte)(85 * Math.Min(1.0, player.HullHitTimer / 0.35));
                _fxPaint.Color = new SKColor(248, 81, 73, a);
                canvas.DrawRect(0, 0, (float)GameConfig.VirtualWidth, vh, _fxPaint);
            }

            if (director.Stage == TutorialStage.Hyperjump && director.HyperjumpProgress > 0.58)
            {
                float t = (float)((director.HyperjumpProgress - 0.58) / 0.42);
                byte a = (byte)(255 * Math.Min(1f, t));
                _fxPaint.Color = new SKColor(225, 248, 255, a);
                canvas.DrawRect(0, 0, (float)GameConfig.VirtualWidth, vh, _fxPaint);
            }
        }

        // Иконка шестерёнки для верхней левой кнопки паузы (с жёлто-оранжевым миганием при обучении)
        public static void DrawGearIcon(SKCanvas canvas, int width, int height, bool isHighlighted = false, float animTime = 0f)
        {
            if (canvas == null || width <= 0 || height <= 0) return;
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
                using (var bgGlow = new SKPaint { IsAntialias = true, Color = new SKColor(255, 195, 35, (byte)(75 * pulse)) })
                using (var ring = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(3f, minSide * 0.08f), Color = new SKColor(255, 205, 45, (byte)(120 + 135 * pulse)) })
                {
                    float pad = ring.StrokeWidth * 0.5f;
                    float rad = minSide * 0.28f;
                    canvas.DrawRoundRect(pad, pad, width - pad * 2f, height - pad * 2f, rad, rad, bgGlow);
                    canvas.DrawRoundRect(pad, pad, width - pad * 2f, height - pad * 2f, rad, rad, ring);
                }
            }

            var gearColor = isHighlighted
                ? new SKColor(255, (byte)(215 + 35 * pulse), (byte)(95 + 110 * pulse), 250)
                : new SKColor(240, 246, 252, 235);

            using (var paint = new SKPaint { IsAntialias = true, Color = gearColor })
            using (var holePaint = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Clear })
            {
                canvas.SaveLayer();
                for (int i = 0; i < 8; i++)
                {
                    canvas.Save();
                    canvas.Translate(cx, cy);
                    canvas.RotateDegrees(i * 45f);
                    float toothW = outerR * 0.34f;
                    canvas.DrawRoundRect(-toothW * 0.5f, -outerR, toothW, outerR * 0.42f, 1.5f, 1.5f, paint);
                    canvas.Restore();
                }

                canvas.DrawCircle(cx, cy, innerR, paint);
                canvas.DrawCircle(cx, cy, holeR, holePaint);
                canvas.Restore();
            }
        }

        // Компактный анимированный аватар ИИ «Арес-2» для боевой плашки рации
        public static void DrawAiAvatar(SKCanvas canvas, int width, int height, SlideMood mood, float animTime)
        {
            if (canvas == null || width <= 0 || height <= 0) return;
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
                default:
                    primary = new SKColor(56, 189, 248);
                    break;
            }

            float cx = width * 0.5f;
            float cy = height * 0.5f;
            float r = Math.Min(width, height) * 0.40f;
            float pulse = 0.8f + 0.2f * (float)Math.Sin(animTime * 8f);

            using (var hex = new SKPath())
            using (var fill = new SKPaint { IsAntialias = true })
            using (var line = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(1.6f, r * 0.16f) })
            {
                for (int i = 0; i < 6; i++)
                {
                    float a = (float)(Math.PI / 6.0 + i * Math.PI / 3.0);
                    float px = cx + (float)Math.Cos(a) * r;
                    float py = cy + (float)Math.Sin(a) * r;
                    if (i == 0) hex.MoveTo(px, py);
                    else hex.LineTo(px, py);
                }
                hex.Close();

                fill.Color = new SKColor(primary.Red, primary.Green, primary.Blue, (byte)(40 * pulse));
                canvas.DrawPath(hex, fill);

                line.Color = new SKColor(primary.Red, primary.Green, primary.Blue, (byte)(220 * pulse));
                canvas.DrawPath(hex, line);

                float eyeW = r * 1.05f;
                float eyeH = r * 0.34f * (0.85f + 0.25f * (float)Math.Abs(Math.Sin(animTime * 12f)));
                fill.Color = primary;
                canvas.DrawRoundRect(cx - eyeW * 0.5f, cy - eyeH * 0.5f, eyeW, eyeH, eyeH * 0.45f, eyeH * 0.45f, fill);
            }
        }

        private void DrawRcsThrusters(SKCanvas canvas, float px, float py, float pw, float ph)
        {
            float absTilt = Math.Abs(_tiltX);
            if (absTilt < 0.06f) return;

            float strength = Math.Min(1f, (absTilt - 0.06f) / 0.45f);
            float jitter = 0.85f + 0.25f * (float)Math.Sin(_animTime * 50f);
            float jetLen = pw * 0.221f * strength * jitter;
            byte alpha = (byte)(215 * strength);

            bool fireLeft = _tiltX > 0f;
            float dir = fireLeft ? -1f : 1f;

            float noseSideX = px + pw * (fireLeft ? 0.405f : 0.595f);
            float noseSideY = py + ph * 0.27f;
            float wingSideX = px + pw * (fireLeft ? 0.01f : 0.99f);
            float wingSideY = py + ph * 0.80f;

            DrawSidePuff(canvas, noseSideX, noseSideY, dir, jetLen * 0.9f, alpha);
            DrawSidePuff(canvas, wingSideX, wingSideY, dir, jetLen, alpha);
        }

        private void DrawSidePuff(SKCanvas canvas, float startX, float startY, float dir, float length, byte alpha)
        {
            _glowPaint.Color = new SKColor(60, 220, 255, (byte)(alpha * 0.65f));
            canvas.DrawOval(startX + dir * length * 0.42f, startY, length * 0.55f, 2.38f, _glowPaint);

            _flameOuterPaint.Color = new SKColor(0, 220, 255, (byte)(alpha * 0.85f));
            _flamePath.Reset();
            _flamePath.MoveTo(startX, startY - 1.78f);
            _flamePath.LineTo(startX + dir * length, startY);
            _flamePath.LineTo(startX, startY + 1.78f);
            _flamePath.Close();
            canvas.DrawPath(_flamePath, _flameOuterPaint);

            _flameCorePaint.Color = new SKColor(235, 252, 255, alpha);
            _flamePath.Reset();
            _flamePath.MoveTo(startX, startY - 0.94f);
            _flamePath.LineTo(startX + dir * length * 0.6f, startY);
            _flamePath.LineTo(startX, startY + 0.94f);
            _flamePath.Close();
            canvas.DrawPath(_flamePath, _flameCorePaint);
        }

        private void DrawCockpitAndGrilleGlow(SKCanvas canvas, float px, float py, float pw, float ph)
        {
            float pulse = 0.5f + 0.5f * (float)Math.Sin(_animTime * 3.2f);

            byte cockpitAlpha = (byte)(16 + 24 * pulse);
            _glowPaint.Color = new SKColor(135, 225, 255, cockpitAlpha);
            canvas.DrawOval(px + pw * 0.50f, py + ph * 0.28f, pw * 0.040f, ph * 0.082f, _glowPaint);

            byte grilleAlpha = (byte)(20 + 30 * (1f - pulse));
            _glowPaint.Color = new SKColor(255, 140, 20, grilleAlpha);
            canvas.DrawOval(px + pw * 0.408f, py + ph * 0.582f, pw * 0.024f, ph * 0.052f, _glowPaint);
            canvas.DrawOval(px + pw * 0.589f, py + ph * 0.582f, pw * 0.024f, ph * 0.052f, _glowPaint);
        }

        private void DrawEngineFlame(SKCanvas canvas, float cx, float topY, float halfWidth, float length, float phaseOffset)
        {
            float jitterX = (float)Math.Sin(_animTime * 42f + phaseOffset) * 0.6f;

            _glowPaint.Color = new SKColor(0, 150, 255, 115);
            canvas.DrawOval(cx, topY + length * 0.34f, halfWidth * 1.45f, length * 0.46f, _glowPaint);

            _flameOuterPaint.Color = new SKColor(0, 215, 255, 225);
            _flamePath.Reset();
            _flamePath.MoveTo(cx - halfWidth, topY);
            _flamePath.QuadTo(cx - halfWidth * 0.75f, topY + length * 0.55f, cx + jitterX, topY + length);
            _flamePath.QuadTo(cx + halfWidth * 0.75f, topY + length * 0.55f, cx + halfWidth, topY);
            _flamePath.Close();
            canvas.DrawPath(_flamePath, _flameOuterPaint);

            float coreLength = length * 0.52f;
            float coreHalfW = halfWidth * 0.56f;
            _flameCorePaint.Color = new SKColor(225, 255, 255, 240);
            _flamePath.Reset();
            _flamePath.MoveTo(cx - coreHalfW, topY);
            _flamePath.QuadTo(cx - coreHalfW * 0.5f, topY + coreLength * 0.5f, cx + jitterX * 0.4f, topY + coreLength);
            _flamePath.QuadTo(cx + coreHalfW * 0.5f, topY + coreLength * 0.5f, cx + coreHalfW, topY);
            _flamePath.Close();
            canvas.DrawPath(_flamePath, _flameCorePaint);
        }
    }
}
