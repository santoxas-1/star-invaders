using System;
using System.Collections.Generic;
using SpaceInvaders.Models;

namespace SpaceInvaders.Services
{
    // Этапы сценария обучения и аркадного боя после пересадки на «Стриж-1»
    public enum TutorialStage
    {
        FlightCheck,
        AsteroidTest,
        RockBrokenPause,
        HudShieldExplain,
        Wave1Scouts,
        Wave1ClearedPause,
        Wave2Divers,
        Wave2ClearedPause,
        BossFight,
        BossOvercharge,
        Hyperjump,
        Completed,
        ArcadeEndless
    }

    // Управляющий боевыми волнами, столкновениями, репликами Ареса-2 и переломом на боссе
    public class TutorialDirector
    {
        private readonly Random _rng = new Random(1337);

        public bool IsTutorial { get; private set; }
        public TutorialStage Stage { get; private set; }

        public List<Enemy> Enemies { get; } = new List<Enemy>();
        public List<Bullet> Bullets { get; } = new List<Bullet>();
        public List<Explosion> Explosions { get; } = new List<Explosion>();

        // Состояние реплик Ареса-2 и подсветки HUD
        public string CurrentDialogKey { get; private set; } = string.Empty;
        public SlideMood CurrentDialogMood { get; private set; } = SlideMood.Prototype;
        public double DialogVisibleTimer { get; private set; }
        public bool HighlightHudBars { get; private set; }

        // Параметры эффектов боя, босса и гиперпрыжка
        public double MuzzleFlashTimer { get; private set; }
        public double ScreenShakeTimer { get; private set; }
        public double BossChargeProgress { get; private set; }
        public double BossOverchargeProgress { get; private set; }
        public double EmpBeamTimer { get; private set; }
        public double EmpBeamX { get; private set; }
        public double EmpBeamTopY { get; private set; }
        public double HyperjumpProgress { get; private set; }
        public int ArcadeWaveNumber { get; private set; }

        private double _stageTimer;
        private double _playerFireTimer;
        private double _flightDistance;
        private double _lastPlayerX;
        private double _lastPlayerY;
        private bool _hasLastPos;
        private bool _saidDiverWarning;
        private bool _saidBoss75;
        private bool _empHitApplied;

        public event Action<string, SlideMood> OnDialogChanged;
        public event Action OnTutorialCompleted;
        public event Action OnPlayerDestroyed;

        public Enemy ActiveBoss
        {
            get
            {
                for (int i = 0; i < Enemies.Count; i++)
                {
                    if (Enemies[i].IsAlive && Enemies[i].Type == EnemyType.TutorialBoss)
                    {
                        return Enemies[i];
                    }
                }
                return null;
            }
        }

        public void Reset(Player player, bool isTutorial)
        {
            IsTutorial = isTutorial;
            Enemies.Clear();
            Bullets.Clear();
            Explosions.Clear();

            CurrentDialogKey = string.Empty;
            DialogVisibleTimer = 0;
            HighlightHudBars = false;
            MuzzleFlashTimer = 0;
            ScreenShakeTimer = 0;
            BossChargeProgress = 0;
            BossOverchargeProgress = 0;
            EmpBeamTimer = 0;
            HyperjumpProgress = 0;
            ArcadeWaveNumber = 0;

            _stageTimer = 0;
            _playerFireTimer = 0;
            _flightDistance = 0;
            _hasLastPos = false;
            _saidDiverWarning = false;
            _saidBoss75 = false;
            _empHitApplied = false;

            if (player != null)
            {
                player.Hp = player.MaxHp;
                player.Shield = player.MaxShield;
                player.IsAlive = true;
                player.WeaponsFried = false;
                player.ShieldsFried = false;
                player.TimeSinceLastHit = 10.0;
                player.InvulnTimer = 0;
                player.ShieldHitTimer = 0;
                player.HullHitTimer = 0;
                player.WeaponsEnabled = !isTutorial;
            }

            if (isTutorial)
            {
                Stage = TutorialStage.FlightCheck;
                SetDialog("Tut_Step1_Start", SlideMood.Prototype, 6.5);
            }
            else
            {
                Stage = TutorialStage.ArcadeEndless;
                SpawnNextArcadeWave();
            }
        }

        // Главный шаг обновления боя: таймеры, стрельба игрока, враги, пули и коллизии
        public void Update(double dt, Player player, bool isTouching, bool isArriving)
        {
            if (player == null)
            {
                return;
            }

            if (MuzzleFlashTimer > 0) MuzzleFlashTimer = Math.Max(0, MuzzleFlashTimer - dt);
            if (ScreenShakeTimer > 0) ScreenShakeTimer = Math.Max(0, ScreenShakeTimer - dt);
            if (EmpBeamTimer > 0) EmpBeamTimer = Math.Max(0, EmpBeamTimer - dt);

            if (DialogVisibleTimer > 0)
            {
                DialogVisibleTimer -= dt;
                if (DialogVisibleTimer <= 0)
                {
                    DialogVisibleTimer = 0;
                }
            }

            if (!isArriving)
            {
                player.UpdateVitals(dt);
                UpdatePlayerShooting(dt, player, isTouching);
            }

            UpdateStageFlow(dt, player, isArriving);
            UpdateEnemies(dt, player);
            UpdateBullets(dt, player);
            UpdateExplosions(dt);
        }

        private void SetDialog(string key, SlideMood mood, double duration)
        {
            CurrentDialogKey = key;
            CurrentDialogMood = mood;
            DialogVisibleTimer = duration;
            OnDialogChanged?.Invoke(key, mood);
        }

        // Автострельба при удержании пальца: 2 минигана у «Авангарда» или 1 бластер у «Стрижа-1»
        private void UpdatePlayerShooting(double dt, Player player, bool isTouching)
        {
            if (_playerFireTimer > 0)
            {
                _playerFireTimer = Math.Max(0, _playerFireTimer - dt);
            }

            if (!player.IsAlive || !player.WeaponsEnabled || player.WeaponsFried || !isTouching)
            {
                return;
            }

            if (_playerFireTimer > 0)
            {
                return;
            }

            if (IsTutorial)
            {
                // Скорострельные парные лазерные миниганы «Авангарда» (темп -20%, урон -10%)
                _playerFireTimer = 0.1375;
                double leftX = player.X + player.Width * 0.21 - 1.6;
                double rightX = player.X + player.Width * 0.79 - 1.6;
                double muzzleY = player.Y + player.Height * 0.12;

                Bullets.Add(new Bullet(leftX, muzzleY, 3.2, 14, -460, true, 0, 9, BulletKind.PlayerLaser));
                Bullets.Add(new Bullet(rightX, muzzleY, 3.2, 14, -460, true, 0, 9, BulletKind.PlayerLaser));
            }
            else
            {
                // Базовый курсовой бластер «Стрижа-1» (темп -20%, урон -10%)
                _playerFireTimer = 0.25;
                double centerX = player.X + player.Width * 0.5 - 2.0;
                double muzzleY = player.Y + 2;
                Bullets.Add(new Bullet(centerX, muzzleY, 4.0, 14, -420, true, 0, 9, BulletKind.PlayerLaser));
            }

            MuzzleFlashTimer = 0.05;
        }

        private void UpdateStageFlow(double dt, Player player, bool isArriving)
        {
            if (isArriving || !player.IsAlive)
            {
                return;
            }

            _stageTimer += dt;

            switch (Stage)
            {
                case TutorialStage.FlightCheck:
                    if (!_hasLastPos)
                    {
                        _lastPlayerX = player.X;
                        _lastPlayerY = player.Y;
                        _hasLastPos = true;
                    }
                    double step = Math.Sqrt(Math.Pow(player.X - _lastPlayerX, 2) + Math.Pow(player.Y - _lastPlayerY, 2));
                    _flightDistance += step;
                    _lastPlayerX = player.X;
                    _lastPlayerY = player.Y;

                    if (_flightDistance >= 65 && _stageTimer >= 2.4)
                    {
                        Stage = TutorialStage.AsteroidTest;
                        _stageTimer = 0;
                        player.WeaponsEnabled = true;
                        SpawnInitialAsteroids();
                        SetDialog("Tut_Step1_Moved", SlideMood.Launch, 6.5);
                    }
                    break;

                case TutorialStage.AsteroidTest:
                    if (!HasAliveEnemies())
                    {
                        Stage = TutorialStage.RockBrokenPause;
                        _stageTimer = 0;
                        SetDialog("Tut_Step1_RockBroken", SlideMood.Prototype, 4.3);
                    }
                    break;

                case TutorialStage.RockBrokenPause:
                    if (_stageTimer >= 4.5)
                    {
                        Stage = TutorialStage.HudShieldExplain;
                        _stageTimer = 0;
                        HighlightHudBars = true;
                        SetDialog("Tut_Step1_HudShield", SlideMood.Prototype, 6.6);
                    }
                    break;

                case TutorialStage.HudShieldExplain:
                    if (_stageTimer >= 6.8)
                    {
                        HighlightHudBars = false;
                        Stage = TutorialStage.Wave1Scouts;
                        _stageTimer = 0;
                        SpawnWave1Scouts();
                        SetDialog("Tut_Step2_Spawn", SlideMood.Alert, 6.0);
                    }
                    break;

                case TutorialStage.Wave1Scouts:
                    if (!HasAliveEnemies())
                    {
                        Stage = TutorialStage.Wave1ClearedPause;
                        _stageTimer = 0;
                    }
                    break;

                case TutorialStage.Wave1ClearedPause:
                    if (_stageTimer >= 2.2)
                    {
                        Stage = TutorialStage.Wave2Divers;
                        _stageTimer = 0;
                        SpawnWave2Divers();
                        SetDialog("Tut_Step2_Wave2", SlideMood.Irritated, 5.5);
                    }
                    break;

                case TutorialStage.Wave2Divers:
                    if (!HasAliveEnemies())
                    {
                        Stage = TutorialStage.Wave2ClearedPause;
                        _stageTimer = 0;
                        SetDialog("Tut_Step2_Cleared", SlideMood.Launch, 4.6);
                    }
                    break;

                case TutorialStage.Wave2ClearedPause:
                    if (_stageTimer >= 4.8)
                    {
                        Stage = TutorialStage.BossFight;
                        _stageTimer = 0;
                        SpawnTutorialBoss();
                        SetDialog("Tut_Step3_BossSpawn", SlideMood.Alert, 6.0);
                    }
                    break;

                case TutorialStage.BossFight:
                    UpdateBossFightStage();
                    break;

                case TutorialStage.BossOvercharge:
                    UpdateBossOverchargeStage(dt, player);
                    break;

                case TutorialStage.Hyperjump:
                    HyperjumpProgress = Math.Min(1.0, _stageTimer / 1.75);
                    if (HyperjumpProgress >= 1.0)
                    {
                        Stage = TutorialStage.Completed;
                        OnTutorialCompleted?.Invoke();
                    }
                    break;

                case TutorialStage.ArcadeEndless:
                    if (!HasAliveEnemies())
                    {
                        if (_stageTimer >= 1.2)
                        {
                            SpawnNextArcadeWave();
                        }
                    }
                    else
                    {
                        _stageTimer = 0;
                    }
                    break;
            }
        }

        private void UpdateBossFightStage()
        {
            var boss = ActiveBoss;
            if (boss == null)
            {
                return;
            }

            double hpRatio = (double)boss.Hp / boss.MaxHp;
            if (!_saidBoss75 && hpRatio <= 0.75)
            {
                _saidBoss75 = true;
                SetDialog("Tut_Step3_Boss75", SlideMood.Launch, 5.0);
            }

            // Перелом боя на ~50% HP босса
            if (hpRatio <= 0.50)
            {
                boss.Hp = boss.MaxHp / 2;
                boss.IsInvulnerable = true;
                boss.BehaviorState = EnemyBehaviorState.Overcharging;
                boss.StateTimer = 0;
                BossChargeProgress = 0;
                BossOverchargeProgress = 0;
                _empHitApplied = false;

                // Убираем обычные вражеские пули, чтобы внимание было на ЭМИ-заряде
                for (int i = 0; i < Bullets.Count; i++)
                {
                    if (!Bullets[i].IsFromPlayer)
                    {
                        Bullets[i].IsActive = false;
                    }
                }

                Stage = TutorialStage.BossOvercharge;
                _stageTimer = 0;
                SetDialog("Tut_Step3_Boss50", SlideMood.Alert, 5.5);
            }
        }

        private void UpdateBossOverchargeStage(double dt, Player player)
        {
            var boss = ActiveBoss;
            if (boss == null)
            {
                return;
            }

            const double chargeDuration = 1.35;
            if (!_empHitApplied)
            {
                BossOverchargeProgress = Math.Min(1.0, _stageTimer / chargeDuration);
                if (_stageTimer >= chargeDuration)
                {
                    _empHitApplied = true;
                    BossOverchargeProgress = 0;
                    EmpBeamTimer = 0.65;
                    EmpBeamX = boss.X + boss.Width * 0.5;
                    EmpBeamTopY = boss.Y + boss.Height * 0.85;
                    ScreenShakeTimer = 0.55;

                    // Выжигаем щит и миниганы «Авангарда»
                    player.Shield = 0;
                    player.ShieldsFried = true;
                    player.WeaponsFried = true;
                    player.WeaponsEnabled = false;
                    player.HullHitTimer = 0.70;
                    player.Hp = Math.Min(player.Hp, 18);

                    Explosions.Add(new Explosion(player.X - 6, player.Y - 6, player.Width + 12, player.Height + 12, 0.5));
                }
            }
            else if (_stageTimer >= chargeDuration + 2.2)
            {
                Stage = TutorialStage.Hyperjump;
                _stageTimer = 0;
                HyperjumpProgress = 0;
                SetDialog("Tut_Step3_Hyperjump", SlideMood.Alert, 3.5);
            }
        }

        // Спавн 3 больших тренировочных астероидов (Row = 0 -> при разрушении дробятся на 2..4 мелких)
        private void SpawnInitialAsteroids()
        {
            double[] xs = { 78, 180, 282 };
            double[] ys = { 196, 224, 196 };
            double[] speeds = { 38, -46, 42 };

            for (int i = 0; i < xs.Length; i++)
            {
                double w = 50;
                double h = 51;
                var rock = new Enemy(0, i, EnemyType.Asteroid, xs[i] - w * 0.5, -60 - i * 20, w, h, 50, 100)
                {
                    BehaviorState = EnemyBehaviorState.Entering,
                    TargetX = xs[i] - w * 0.5,
                    TargetY = ys[i],
                    StateTimer = i * 1.1,
                    RotationSpeed = speeds[i]
                };
                Enemies.Add(rock);
            }
        }

        // Раскалывает большой астероид на 2..4 случайных маленьких осколка разных форм
        private void SplitAsteroid(Enemy bigRock)
        {
            int count = _rng.Next(2, 5);
            double cx = bigRock.X + bigRock.Width * 0.5;
            double cy = bigRock.Y + bigRock.Height * 0.5;
            int baseVariant = _rng.Next(0, 3);

            for (int i = 0; i < count; i++)
            {
                double w = 27;
                double h = 26;
                double angle = -Math.PI * 0.85 + (count > 1 ? (i / (double)(count - 1)) * Math.PI * 0.70 : Math.PI * 0.35);
                angle += (_rng.NextDouble() - 0.5) * 0.35;
                double speed = 42 + _rng.NextDouble() * 34;

                var frag = new Enemy(1, (baseVariant + i) % 3, EnemyType.Asteroid, cx - w * 0.5, cy - h * 0.5, w, h, 20, 35)
                {
                    BehaviorState = EnemyBehaviorState.Patrol,
                    Vx = Math.Cos(angle) * speed,
                    Vy = Math.Sin(angle) * speed * 0.65,
                    RotationSpeed = (_rng.NextDouble() < 0.5 ? -1 : 1) * (55 + _rng.NextDouble() * 50)
                };
                Enemies.Add(frag);
            }
        }

        private void SpawnWave1Scouts()
        {
            double[] xs = { 54, 130, 206, 282 };
            double[] ys = { 188, 216, 216, 188 };
            for (int i = 0; i < xs.Length; i++)
            {
                double w = 36;
                double h = 34;
                var scout = new Enemy(0, i, EnemyType.Scout, xs[i] - w * 0.5, -40 - i * 16, w, h, 20, 60)
                {
                    BehaviorState = EnemyBehaviorState.Entering,
                    TargetX = xs[i] - w * 0.5,
                    TargetY = ys[i],
                    ShootTimer = 1.2 + i * 0.55,
                    MoveDir = 1
                };
                Enemies.Add(scout);
            }
        }

        private void SpawnWave2Divers()
        {
            double[] scoutXs = { 105, 255 };
            for (int i = 0; i < scoutXs.Length; i++)
            {
                double w = 36;
                double h = 34;
                Enemies.Add(new Enemy(0, i, EnemyType.Scout, scoutXs[i] - w * 0.5, -40, w, h, 20, 60)
                {
                    BehaviorState = EnemyBehaviorState.Entering,
                    TargetX = scoutXs[i] - w * 0.5,
                    TargetY = 182,
                    ShootTimer = 1.3 + i * 0.8
                });
            }

            double[] diverXs = { 70, 290 };
            for (int i = 0; i < diverXs.Length; i++)
            {
                double w = 28;
                double h = 42;
                Enemies.Add(new Enemy(1, i, EnemyType.Diver, diverXs[i] - w * 0.5, -70 - i * 24, w, h, 35, 50)
                {
                    BehaviorState = EnemyBehaviorState.Entering,
                    TargetX = diverXs[i] - w * 0.5,
                    TargetY = 232,
                    StateTimer = 1.6 + i * 1.5
                });
            }
        }

        private void SpawnTutorialBoss()
        {
            double w = 94;
            double h = 115;
            var boss = new Enemy(0, 0, EnemyType.TutorialBoss, (GameConfig.VirtualWidth - w) * 0.5, -120, w, h, 500, 1800)
            {
                BehaviorState = EnemyBehaviorState.Entering,
                TargetX = (GameConfig.VirtualWidth - w) * 0.5,
                TargetY = 166,
                ShootTimer = 1.35,
                MoveDir = 1
            };
            Enemies.Add(boss);
        }

        private void SpawnNextArcadeWave()
        {
            ArcadeWaveNumber++;
            _stageTimer = 0;

            int scoutCount = Math.Min(6, 3 + ArcadeWaveNumber);
            double spacing = (GameConfig.VirtualWidth - 60) / Math.Max(1, scoutCount - 1);
            for (int i = 0; i < scoutCount; i++)
            {
                double x = 30 + i * spacing - 18;
                double y = 178 + (i % 2) * 32;
                Enemies.Add(new Enemy(0, i, EnemyType.Scout, x, -45 - i * 12, 36, 34, 25, (4 + ArcadeWaveNumber / 2) * 10)
                {
                    BehaviorState = EnemyBehaviorState.Entering,
                    TargetX = x,
                    TargetY = y,
                    ShootTimer = 1.1 + _rng.NextDouble() * 1.4
                });
            }

            if (ArcadeWaveNumber >= 2)
            {
                int diverCount = Math.Min(3, ArcadeWaveNumber - 1);
                for (int i = 0; i < diverCount; i++)
                {
                    double x = 70 + i * 95;
                    Enemies.Add(new Enemy(1, i, EnemyType.Diver, x, -80 - i * 25, 28, 42, 40, 40)
                    {
                        BehaviorState = EnemyBehaviorState.Entering,
                        TargetX = x,
                        TargetY = 228,
                        StateTimer = 1.5 + i * 1.3
                    });
                }
            }
        }

        // Обновление позиций, атак и телеграфов врагов
        private void UpdateEnemies(double dt, Player player)
        {
            for (int i = 0; i < Enemies.Count; i++)
            {
                var enemy = Enemies[i];
                if (!enemy.IsAlive)
                {
                    continue;
                }

                if (enemy.HitFlashTimer > 0)
                {
                    enemy.HitFlashTimer = Math.Max(0, enemy.HitFlashTimer - dt);
                }

                switch (enemy.Type)
                {
                    case EnemyType.Asteroid:
                        UpdateAsteroid(enemy, dt, player);
                        break;
                    case EnemyType.Scout:
                        UpdateScout(enemy, dt, player);
                        break;
                    case EnemyType.Diver:
                        UpdateDiver(enemy, dt, player);
                        break;
                    case EnemyType.TutorialBoss:
                        UpdateBoss(enemy, dt);
                        break;
                }
            }
        }

        private void UpdateAsteroid(Enemy rock, double dt, Player player)
        {
            rock.RotationAngle = (rock.RotationAngle + rock.RotationSpeed * dt) % 360.0;

            if (rock.Row == 0)
            {
                // Большой астероид: плавный вылет сверху и лёгкое парение на своей позиции
                if (rock.BehaviorState == EnemyBehaviorState.Entering)
                {
                    rock.Y += 95 * dt;
                    if (rock.Y >= rock.TargetY)
                    {
                        rock.Y = rock.TargetY;
                        rock.BehaviorState = EnemyBehaviorState.Patrol;
                    }
                }
                else
                {
                    rock.StateTimer += dt;
                    rock.X = rock.TargetX + Math.Sin(rock.StateTimer * 0.9 + rock.Column) * 14;
                    rock.Y = rock.TargetY + Math.Sin(rock.StateTimer * 1.3 + rock.Column) * 7;
                }
            }
            else
            {
                // Маленький осколок: разлёт и мягкий отскок внутри верхней зоны боя
                rock.X += rock.Vx * dt;
                rock.Y += rock.Vy * dt;

                double minX = 24;
                double maxX = GameConfig.VirtualWidth - 24 - rock.Width;
                double minY = 175;
                double maxY = 335;

                if (rock.X < minX) { rock.X = minX; rock.Vx = Math.Abs(rock.Vx); }
                else if (rock.X > maxX) { rock.X = maxX; rock.Vx = -Math.Abs(rock.Vx); }

                if (rock.Y < minY) { rock.Y = minY; rock.Vy = Math.Abs(rock.Vy); }
                else if (rock.Y > maxY) { rock.Y = maxY; rock.Vy = -Math.Abs(rock.Vy); }
            }

            if (player.IsAlive && rock.Intersects(player.X + 6, player.Y + 6, player.Width - 12, player.Height - 12))
            {
                DamagePlayer(player, 20);
            }
        }

        private void UpdateScout(Enemy scout, double dt, Player player)
        {
            if (scout.BehaviorState == EnemyBehaviorState.Entering)
            {
                scout.Y += 130 * dt;
                if (scout.Y >= scout.TargetY)
                {
                    scout.Y = scout.TargetY;
                    scout.BehaviorState = EnemyBehaviorState.Patrol;
                    scout.StateTimer = scout.Column * 0.6;
                }
                return;
            }

            scout.StateTimer += dt;
            scout.X = scout.TargetX + Math.Sin(scout.StateTimer * 1.6) * 24;
            if (scout.X < 24) scout.X = 24;
            if (scout.X + scout.Width > GameConfig.VirtualWidth - 24)
            {
                scout.X = GameConfig.VirtualWidth - 24 - scout.Width;
            }

            scout.ShootTimer -= dt;
            if (scout.ShootTimer <= 0 && player.IsAlive)
            {
                scout.ShootTimer = 2.0 + _rng.NextDouble() * 1.1;
                double bx = scout.X + scout.Width * 0.5 - 3;
                double by = scout.Y + scout.Height;
                Bullets.Add(new Bullet(bx, by, 6, 11, 165, false, 0, 25, BulletKind.EnemyPlasma));
            }
        }

        private void UpdateDiver(Enemy diver, double dt, Player player)
        {
            switch (diver.BehaviorState)
            {
                case EnemyBehaviorState.Entering:
                    diver.Y += 140 * dt;
                    if (diver.Y >= diver.TargetY)
                    {
                        diver.Y = diver.TargetY;
                        diver.BehaviorState = EnemyBehaviorState.Patrol;
                    }
                    break;

                case EnemyBehaviorState.Patrol:
                    diver.StateTimer -= dt;
                    diver.X = diver.TargetX + Math.Sin(diver.StateTimer * 2.5) * 20;
                    if (diver.StateTimer <= 0 && player.IsAlive)
                    {
                        diver.BehaviorState = EnemyBehaviorState.Telegraphing;
                        diver.StateTimer = 0.85;
                        diver.TargetX = player.X + player.Width * 0.5;
                        diver.TargetY = player.Y + player.Height * 0.5;

                        if (IsTutorial && !_saidDiverWarning)
                        {
                            _saidDiverWarning = true;
                            SetDialog("Tut_Step2_Diver", SlideMood.Alert, 4.5);
                        }
                    }
                    break;

                case EnemyBehaviorState.Telegraphing:
                    diver.StateTimer -= dt;
                    if (diver.StateTimer <= 0)
                    {
                        double cx = diver.X + diver.Width * 0.5;
                        double cy = diver.Y + diver.Height * 0.5;
                        double dx = diver.TargetX - cx;
                        double dy = Math.Max(80, diver.TargetY - cy);
                        double len = Math.Sqrt(dx * dx + dy * dy);
                        const double diveSpeed = 285.0;
                        diver.Vx = (dx / len) * diveSpeed;
                        diver.Vy = (dy / len) * diveSpeed;
                        diver.BehaviorState = EnemyBehaviorState.Diving;
                    }
                    break;

                case EnemyBehaviorState.Diving:
                    diver.X += diver.Vx * dt;
                    diver.Y += diver.Vy * dt;

                    if (player.IsAlive && diver.Intersects(player.X + 6, player.Y + 6, player.Width - 12, player.Height - 12))
                    {
                        DamagePlayer(player, 35);
                        diver.IsAlive = false;
                        diver.BehaviorState = EnemyBehaviorState.Defeated;
                        Explosions.Add(new Explosion(diver.X, diver.Y, diver.Width + 10, diver.Height + 10, 0.35));
                        return;
                    }

                    // Если промахнулся — заходит на новый заход сверху
                    if (diver.Y > GameConfig.VirtualHeight + 45 || diver.X < -50 || diver.X > GameConfig.VirtualWidth + 50)
                    {
                        diver.TargetX = Math.Max(42, Math.Min(GameConfig.VirtualWidth - 74, player.X));
                        diver.X = diver.TargetX;
                        diver.Y = -45;
                        diver.TargetY = 160;
                        diver.StateTimer = 1.4;
                        diver.BehaviorState = EnemyBehaviorState.Entering;
                    }
                    break;
            }
        }

        private void UpdateBoss(Enemy boss, double dt)
        {
            if (boss.BehaviorState == EnemyBehaviorState.Entering)
            {
                boss.Y += 85 * dt;
                if (boss.Y >= boss.TargetY)
                {
                    boss.Y = boss.TargetY;
                    boss.BehaviorState = EnemyBehaviorState.Patrol;
                }
                return;
            }

            if (boss.BehaviorState == EnemyBehaviorState.Overcharging)
            {
                double centerX = (GameConfig.VirtualWidth - boss.Width) * 0.5;
                double diff = centerX - boss.X;
                boss.X += diff * Math.Min(1.0, dt * 4.0);
                return;
            }

            // Плавное маятниковое движение и веерная стрельба с коротким телеграфом турелей
            const double margin = 28;
            boss.X += boss.MoveDir * 72 * dt;
            if (boss.X <= margin)
            {
                boss.X = margin;
                boss.MoveDir = 1;
            }
            else if (boss.X + boss.Width >= GameConfig.VirtualWidth - margin)
            {
                boss.X = GameConfig.VirtualWidth - margin - boss.Width;
                boss.MoveDir = -1;
            }

            boss.ShootTimer -= dt;
            if (boss.ShootTimer <= 0.55 && boss.ShootTimer > 0)
            {
                BossChargeProgress = 1.0 - (boss.ShootTimer / 0.55);
            }
            else if (boss.ShootTimer <= 0)
            {
                BossChargeProgress = 0;
                boss.ShootTimer = 1.75;

                double cx = boss.X + boss.Width * 0.5 - 4;
                double cy = boss.Y + boss.Height * 0.85;
                double[] vxs = { -55, 0, 55 };
                for (int k = 0; k < vxs.Length; k++)
                {
                    Bullets.Add(new Bullet(cx, cy, 8, 12, 175, false, vxs[k], 25, BulletKind.BossPlasma));
                }
            }
            else
            {
                BossChargeProgress = 0;
            }
        }

        private void UpdateBullets(double dt, Player player)
        {
            double vh = GameConfig.VirtualHeight > 0 ? GameConfig.VirtualHeight : 640;

            for (int i = Bullets.Count - 1; i >= 0; i--)
            {
                var bullet = Bullets[i];
                if (!bullet.IsActive)
                {
                    Bullets.RemoveAt(i);
                    continue;
                }

                bullet.Update(dt);

                if (bullet.Y < -30 || bullet.Y > vh + 30 || bullet.X < -30 || bullet.X > GameConfig.VirtualWidth + 30)
                {
                    Bullets.RemoveAt(i);
                    continue;
                }

                if (bullet.IsFromPlayer)
                {
                    for (int j = 0; j < Enemies.Count; j++)
                    {
                        var enemy = Enemies[j];
                        if (!enemy.IsAlive) continue;

                        if (bullet.Intersects(enemy.X, enemy.Y, enemy.Width, enemy.Height))
                        {
                            bullet.IsActive = false;
                            bool killed = enemy.ApplyDamage(bullet.Damage);

                            double hitX = bullet.X - 6;
                            double hitY = bullet.Y - 4;
                            Explosions.Add(new Explosion(hitX, hitY, 12, 12, 0.14));

                            if (killed)
                            {
                                Explosions.Add(new Explosion(enemy.X - 6, enemy.Y - 6, enemy.Width + 12, enemy.Height + 12, 0.36));
                                if (enemy.Type == EnemyType.Asteroid && enemy.Row == 0)
                                {
                                    SplitAsteroid(enemy);
                                }
                            }
                            break;
                        }
                    }
                }
                else if (player.IsAlive)
                {
                    if (bullet.Intersects(player.X + 7, player.Y + 6, player.Width - 14, player.Height - 12))
                    {
                        bullet.IsActive = false;
                        DamagePlayer(player, bullet.Damage);
                        Explosions.Add(new Explosion(bullet.X - 6, bullet.Y - 6, 16, 16, 0.22));
                    }
                }
            }
        }

        private void DamagePlayer(Player player, double damage)
        {
            if (player.TakeDamage(damage))
            {
                ScreenShakeTimer = 0.22;
                if (!player.IsAlive)
                {
                    Explosions.Add(new Explosion(player.X - 10, player.Y - 10, player.Width + 20, player.Height + 20, 0.55));
                    OnPlayerDestroyed?.Invoke();
                }
            }
        }

        private void UpdateExplosions(double dt)
        {
            for (int i = Explosions.Count - 1; i >= 0; i--)
            {
                Explosions[i].Update(dt);
                if (Explosions[i].IsFinished)
                {
                    Explosions.RemoveAt(i);
                }
            }
        }

        private bool HasAliveEnemies()
        {
            for (int i = 0; i < Enemies.Count; i++)
            {
                if (Enemies[i].IsAlive)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
