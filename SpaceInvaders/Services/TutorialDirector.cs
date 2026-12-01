using System;
using System.Collections.Generic;
using SpaceInvaders.Models;

namespace SpaceInvaders.Services
{
    // Этапы сценария обучения и аркадного боя после пересадки на «Стриж-1»
    public enum TutorialStage
    {
        FlightCheck,
        HudExplainHealth,
        HudExplainShield,
        HudExplainSettings,
        AsteroidWarningPause,
        AsteroidTest,
        RockBrokenPause,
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
        private readonly Random _rng = new Random();

        public bool IsTutorial { get; private set; }
        public TutorialStage Stage { get; private set; }

        public List<Enemy> Enemies { get; } = new List<Enemy>();
        public List<Bullet> Bullets { get; } = new List<Bullet>();
        public List<Explosion> Explosions { get; } = new List<Explosion>();

        // Состояние реплик Ареса-2 и подсветки HUD
        public string CurrentDialogKey { get; private set; } = string.Empty;
        public SlideMood CurrentDialogMood { get; private set; } = SlideMood.Prototype;
        public double DialogVisibleTimer { get; private set; }
        public bool HighlightHealthBar { get; private set; }
        public bool HighlightShieldBar { get; private set; }
        public bool HighlightPauseButton { get; private set; }
        public bool ShowFlightDragHint => IsTutorial && _flightPromptShown && Stage == TutorialStage.FlightCheck && !_hasTouchedInFlightCheck;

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

        private const double DialogHoldSeconds = 5.5;
        private const double QuietGapSeconds = 3.0;
        private const double ReinforcementKilledRatio = 0.70;
        private const int Wave1InitialCount = 4;
        private const int Wave2InitialCount = 4;

        private double _stageTimer;
        private double _quietAfterDialogTimer;
        private bool _isDialogTyping;
        private double _playerFireTimer;
        private double _flightDistance;
        private double _lastPlayerX;
        private double _lastPlayerY;
        private bool _hasLastPos;
        private bool _hasTouchedInFlightCheck;
        private bool _flightPromptShown;
        private bool _saidDiverWarning;
        private bool _wave1Reinforced;
        private bool _wave2Reinforced;
        private bool _empHitApplied;

        private bool IsDialogAndGapFinished(double gapSeconds = QuietGapSeconds) =>
            !_isDialogTyping && DialogVisibleTimer <= 0 && _quietAfterDialogTimer >= gapSeconds;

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

        public void Reset(Player player, bool isTutorial, bool deferArcadeStart = false)
        {
            IsTutorial = isTutorial;
            Enemies.Clear();
            Bullets.Clear();
            Explosions.Clear();

            CurrentDialogKey = string.Empty;
            DialogVisibleTimer = 0;
            HighlightHealthBar = false;
            HighlightShieldBar = false;
            HighlightPauseButton = false;
            MuzzleFlashTimer = 0;
            ScreenShakeTimer = 0;
            BossChargeProgress = 0;
            BossOverchargeProgress = 0;
            EmpBeamTimer = 0;
            HyperjumpProgress = 0;
            ArcadeWaveNumber = 0;

            _stageTimer = 0;
            _quietAfterDialogTimer = 0;
            _isDialogTyping = false;
            _playerFireTimer = 0;
            _flightDistance = 0;
            _hasLastPos = false;
            _hasTouchedInFlightCheck = false;
            _flightPromptShown = false;
            _saidDiverWarning = false;
            _wave1Reinforced = false;
            _wave2Reinforced = false;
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
            }
            else
            {
                Stage = TutorialStage.ArcadeEndless;
                if (!deferArcadeStart)
                {
                    SpawnNextArcadeWave();
                }
            }
        }

        // Ставит игру на выбранный чекпоинт обучения из меню разработчика
        public void DebugJumpTo(DebugMoment moment, Player player)
        {
            if (player == null) return;

            Reset(player, true);

            switch (moment)
            {
                case DebugMoment.TutorialFlightStart:
                    Stage = TutorialStage.FlightCheck;
                    break;

                case DebugMoment.TutorialFlightMoved:
                    Stage = TutorialStage.AsteroidWarningPause;
                    SetDialog("Tut_Step1_Moved", SlideMood.Launch, DialogHoldSeconds);
                    break;

                case DebugMoment.TutorialHudHealth:
                    Stage = TutorialStage.HudExplainHealth;
                    HighlightHealthBar = true;
                    SetDialog("Tut_Step1_ExplainHealth", SlideMood.Prototype, 2.5);
                    break;

                case DebugMoment.TutorialHudShield:
                    Stage = TutorialStage.HudExplainShield;
                    HighlightShieldBar = true;
                    SetDialog("Tut_Step1_ExplainShield", SlideMood.Prototype, 2.5);
                    break;

                case DebugMoment.TutorialHudSettings:
                    Stage = TutorialStage.HudExplainSettings;
                    HighlightPauseButton = true;
                    SetDialog("Tut_Step1_ExplainSettings", SlideMood.Prototype, 2.5);
                    break;

                case DebugMoment.TutorialAsteroids:
                    Stage = TutorialStage.AsteroidTest;
                    player.WeaponsEnabled = true;
                    SpawnInitialAsteroids();
                    break;

                case DebugMoment.TutorialRockBroken:
                    Stage = TutorialStage.RockBrokenPause;
                    player.WeaponsEnabled = true;
                    SetDialog("Tut_Step1_RockBroken", SlideMood.Prototype, 3.5);
                    break;

                case DebugMoment.TutorialWave1:
                    Stage = TutorialStage.Wave1Scouts;
                    player.WeaponsEnabled = true;
                    SpawnWave1Scouts();
                    SetDialog("Tut_Step2_Spawn", SlideMood.Alert, DialogHoldSeconds);
                    break;

                case DebugMoment.TutorialWave1Cleared:
                    Stage = TutorialStage.Wave1ClearedPause;
                    player.WeaponsEnabled = true;
                    break;

                case DebugMoment.TutorialWave2:
                    Stage = TutorialStage.Wave2Divers;
                    player.WeaponsEnabled = true;
                    SpawnWave2Divers();
                    SetDialog("Tut_Step2_Wave2", SlideMood.Irritated, DialogHoldSeconds);
                    break;

                case DebugMoment.TutorialWave2Cleared:
                    Stage = TutorialStage.Wave2ClearedPause;
                    player.WeaponsEnabled = true;
                    SetDialog("Tut_Step2_Cleared", SlideMood.Launch, 4.5);
                    break;

                case DebugMoment.TutorialBoss:
                    Stage = TutorialStage.BossFight;
                    player.WeaponsEnabled = true;
                    SpawnTutorialBoss();
                    PlaceBossAtTarget(EnemyBehaviorState.Patrol);
                    SetDialog("Tut_Step3_BossSpawn", SlideMood.Alert, DialogHoldSeconds);
                    break;

                case DebugMoment.TutorialBossPhase2:
                    Stage = TutorialStage.BossFight;
                    player.WeaponsEnabled = true;
                    SpawnTutorialBoss();
                    PlaceBossAtTarget(EnemyBehaviorState.Patrol);
                    var boss2 = ActiveBoss;
                    if (boss2 != null)
                    {
                        boss2.Hp = 2000;
                        boss2.BossPhase = 2;
                        boss2.ShootTimer = 1.05;
                    }
                    SetDialog("Tut_Step3_BossPhase2", SlideMood.Alert, DialogHoldSeconds);
                    break;

                case DebugMoment.TutorialBossCore:
                    Stage = TutorialStage.BossOvercharge;
                    player.WeaponsEnabled = true;
                    SpawnTutorialBoss();
                    PlaceBossAtTarget(EnemyBehaviorState.Overcharging);
                    PrepareBossPhase3(ActiveBoss);
                    _empHitApplied = false;
                    ClearEnemyBullets();
                    SetDialog("Tut_Step3_BossCoreCharge", SlideMood.Alert, 4.0);
                    break;

                case DebugMoment.TutorialEmpHit:
                    Stage = TutorialStage.BossOvercharge;
                    SpawnTutorialBoss();
                    PlaceBossAtTarget(EnemyBehaviorState.Overcharging);
                    var bossEmp = ActiveBoss;
                    PrepareBossPhase3(bossEmp);
                    _empHitApplied = true;
                    ClearEnemyBullets();
                    ApplyEmpState(player, bossEmp, true);
                    SetDialog("Tut_Step3_BossEmpHit", SlideMood.Alert, 2.0);
                    break;

                case DebugMoment.TutorialHyperjump:
                    Stage = TutorialStage.Hyperjump;
                    SpawnTutorialBoss();
                    PlaceBossAtTarget(EnemyBehaviorState.Overcharging);
                    var bossHyper = ActiveBoss;
                    PrepareBossPhase3(bossHyper);
                    _empHitApplied = true;
                    HyperjumpProgress = 0;
                    ApplyEmpState(player, bossHyper, false);
                    SetDialog("Tut_Step3_Hyperjump", SlideMood.Alert, 3.0);
                    break;

                case DebugMoment.TutorialCompleted:
                    Stage = TutorialStage.Completed;
                    break;
            }
        }

        // Выводит босса сразу на боевую высоту без долгого вылета сверху
        private void PlaceBossAtTarget(EnemyBehaviorState state)
        {
            var boss = ActiveBoss;
            if (boss == null) return;

            boss.X = (GameConfig.VirtualWidth - boss.Width) * 0.5;
            boss.Y = boss.TargetY;
            boss.BehaviorState = state;
        }

        private void PrepareBossPhase3(Enemy boss)
        {
            if (boss == null) return;

            boss.Hp = 900.0;
            boss.BossPhase = 3;
            boss.IsInvulnerable = true;
            boss.StateTimer = 0;
            BossChargeProgress = 0;
            BossOverchargeProgress = 0;
        }

        // Выжигает щит и пушки игрока после попадания ЭМИ
        private void ApplyEmpState(Player player, Enemy boss, bool withBeam)
        {
            player.Shield = 0;
            player.ShieldsFried = true;
            player.WeaponsFried = true;
            player.WeaponsEnabled = false;
            player.Hp = Math.Min(player.Hp, 18);

            if (withBeam && boss != null)
            {
                EmpBeamTimer = 0.75;
                EmpBeamX = boss.X + boss.Width * 0.5;
                EmpBeamTopY = boss.Y + boss.Height * 0.85;
                ScreenShakeTimer = 0.60;
                player.HullHitTimer = 0.75;
            }
        }

        private void ClearEnemyBullets()
        {
            for (int i = 0; i < Bullets.Count; i++)
            {
                if (!Bullets[i].IsFromPlayer)
                {
                    Bullets[i].IsActive = false;
                }
            }
        }

        // Фиксирует первое прикосновение игрока для старта этапа обучения полёту
        public void NotifyTouchInput()
        {
            if (IsTutorial && Stage == TutorialStage.FlightCheck)
            {
                _hasTouchedInFlightCheck = true;
            }
        }

        // Главный шаг обновления боя: таймеры, стрельба игрока, враги, пули и коллизии
        public void Update(double dt, Player player, bool isTouching, bool isArriving, bool isDialogTyping = false)
        {
            if (player == null)
            {
                return;
            }

            if (MuzzleFlashTimer > 0) MuzzleFlashTimer = Math.Max(0, MuzzleFlashTimer - dt);
            if (ScreenShakeTimer > 0) ScreenShakeTimer = Math.Max(0, ScreenShakeTimer - dt);
            if (EmpBeamTimer > 0) EmpBeamTimer = Math.Max(0, EmpBeamTimer - dt);

            _isDialogTyping = isDialogTyping;
            bool keepDialogAlive = isDialogTyping || (IsTutorial && Stage == TutorialStage.FlightCheck && !_hasTouchedInFlightCheck);
            if (DialogVisibleTimer > 0)
            {
                _quietAfterDialogTimer = 0;
                if (!keepDialogAlive)
                {
                    DialogVisibleTimer -= dt;
                    if (DialogVisibleTimer <= 0)
                    {
                        DialogVisibleTimer = 0;
                    }
                }
            }
            else if (!isDialogTyping)
            {
                _quietAfterDialogTimer += dt;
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
            _quietAfterDialogTimer = 0;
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
                // Скорострельные парные лазерные миниганы «Авангарда» (темп ещё -20%, урон +5%)
                _playerFireTimer = 0.1719;
                double leftX = player.X + player.Width * 0.21 - 1.6;
                double rightX = player.X + player.Width * 0.79 - 1.6;
                double muzzleY = player.Y + player.Height * 0.12;

                Bullets.Add(new Bullet(leftX, muzzleY, 3.2, 14, -460, true, 0, 9.45, BulletKind.PlayerLaser));
                Bullets.Add(new Bullet(rightX, muzzleY, 3.2, 14, -460, true, 0, 9.45, BulletKind.PlayerLaser));
            }
            else
            {
                // Базовый курсовой бластер «Стрижа-1» (темп ещё -20%, урон +5%)
                _playerFireTimer = 0.3125;
                double centerX = player.X + player.Width * 0.5 - 2.0;
                double muzzleY = player.Y + 2;
                Bullets.Add(new Bullet(centerX, muzzleY, 4.0, 14, -420, true, 0, 9.45, BulletKind.PlayerLaser));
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
                    if (!_flightPromptShown)
                    {
                        _flightPromptShown = true;
                        SetDialog("Tut_Step1_Start", SlideMood.Prototype, 3.6);
                    }

                    // Не начинаем проверку полёта, пока игрок не прикоснулся к экрану
                    if (!_hasTouchedInFlightCheck)
                    {
                        _stageTimer = 0;
                        _flightDistance = 0;
                        _hasLastPos = false;
                        break;
                    }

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

                    if (_flightDistance >= 65 && _stageTimer >= 2.2 && IsDialogAndGapFinished())
                    {
                        Stage = TutorialStage.HudExplainHealth;
                        _stageTimer = 0;
                        player.WeaponsEnabled = false;
                        HighlightHealthBar = true;
                        HighlightShieldBar = false;
                        HighlightPauseButton = false;
                        SetDialog("Tut_Step1_ExplainHealth", SlideMood.Prototype, 2.5);
                    }
                    break;

                case TutorialStage.HudExplainHealth:
                    if (IsDialogAndGapFinished())
                    {
                        HighlightHealthBar = false;
                        HighlightShieldBar = true;
                        HighlightPauseButton = false;
                        Stage = TutorialStage.HudExplainShield;
                        _stageTimer = 0;
                        SetDialog("Tut_Step1_ExplainShield", SlideMood.Prototype, 2.5);
                    }
                    break;

                case TutorialStage.HudExplainShield:
                    if (IsDialogAndGapFinished())
                    {
                        HighlightHealthBar = false;
                        HighlightShieldBar = false;
                        HighlightPauseButton = true;
                        Stage = TutorialStage.HudExplainSettings;
                        _stageTimer = 0;
                        SetDialog("Tut_Step1_ExplainSettings", SlideMood.Prototype, 2.5);
                    }
                    break;

                case TutorialStage.HudExplainSettings:
                    if (IsDialogAndGapFinished())
                    {
                        HighlightHealthBar = false;
                        HighlightShieldBar = false;
                        HighlightPauseButton = false;
                        Stage = TutorialStage.AsteroidWarningPause;
                        _stageTimer = 0;
                        SetDialog("Tut_Step1_Moved", SlideMood.Launch, DialogHoldSeconds);
                    }
                    break;

                case TutorialStage.AsteroidWarningPause:
                    // Задержка (чтение 5.5 сек + зазор 2.0 сек) перед появлением астероидов и включением бластеров
                    if (IsDialogAndGapFinished(2.0))
                    {
                        Stage = TutorialStage.AsteroidTest;
                        _stageTimer = 0;
                        player.WeaponsEnabled = true;
                        SpawnInitialAsteroids();
                    }
                    break;

                case TutorialStage.AsteroidTest:
                    if (!HasAliveEnemies())
                    {
                        Stage = TutorialStage.RockBrokenPause;
                        _stageTimer = 0;
                        SetDialog("Tut_Step1_RockBroken", SlideMood.Prototype, 3.5);
                    }
                    break;

                case TutorialStage.RockBrokenPause:
                    // Ждём 3.5 сек чтения + 3.0 сек спокойного зазора перед появлением 1-й волны
                    if (IsDialogAndGapFinished())
                    {
                        Stage = TutorialStage.Wave1Scouts;
                        _stageTimer = 0;
                        SpawnWave1Scouts();
                        SetDialog("Tut_Step2_Spawn", SlideMood.Alert, DialogHoldSeconds);
                    }
                    break;

                case TutorialStage.Wave1Scouts:
                    if (!_wave1Reinforced && IsInitialGroupCleared(Wave1InitialCount))
                    {
                        _wave1Reinforced = true;
                        SpawnWave1Reinforcement();
                    }
                    if (!HasAliveEnemies())
                    {
                        Stage = TutorialStage.Wave1ClearedPause;
                        _stageTimer = 0;
                    }
                    break;

                case TutorialStage.Wave1ClearedPause:
                    if (_stageTimer >= 3.5 && IsDialogAndGapFinished())
                    {
                        Stage = TutorialStage.Wave2Divers;
                        _stageTimer = 0;
                        SpawnWave2Divers();
                        SetDialog("Tut_Step2_Wave2", SlideMood.Irritated, DialogHoldSeconds);
                    }
                    break;

                case TutorialStage.Wave2Divers:
                    if (!_wave2Reinforced && IsInitialGroupCleared(Wave2InitialCount))
                    {
                        _wave2Reinforced = true;
                        SpawnWave2Reinforcement();
                    }
                    if (!HasAliveEnemies())
                    {
                        Stage = TutorialStage.Wave2ClearedPause;
                        _stageTimer = 0;
                        SetDialog("Tut_Step2_Cleared", SlideMood.Launch, 4.5);
                    }
                    break;

                case TutorialStage.Wave2ClearedPause:
                    if (IsDialogAndGapFinished(1.5))
                    {
                        Stage = TutorialStage.BossFight;
                        _stageTimer = 0;
                        SpawnTutorialBoss();
                        SetDialog("Tut_Step3_BossSpawn", SlideMood.Alert, DialogHoldSeconds);
                    }
                    break;

                case TutorialStage.BossFight:
                    UpdateBossFightStage();
                    break;

                case TutorialStage.BossOvercharge:
                    UpdateBossOverchargeStage(dt, player);
                    break;

                case TutorialStage.Hyperjump:
                    HyperjumpProgress = Math.Min(1.0, _stageTimer / 3.0);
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

            double hpRatio = boss.Hp / boss.MaxHp;

            // Переход во 2-ю стадию босса на 2/3 HP (2000 из 3000) — смена паттерна атак
            if (boss.BossPhase == 1 && hpRatio <= 2.0 / 3.0)
            {
                boss.BossPhase = 2;
                boss.HitFlashTimer = 0.25;
                boss.ShootTimer = 1.05;
                boss.AnimationFrame = 0;
                ScreenShakeTimer = 0.20;
                Explosions.Add(new Explosion(boss.X, boss.Y, boss.Width, boss.Height, 0.35));
                SetDialog("Tut_Step3_BossPhase2", SlideMood.Alert, DialogHoldSeconds);
            }

            // Переход в 3-ю (финальную) стадию на 900 HP — заскриптованный ЭМИ-удар и гиперпрыжок
            if (boss.Hp <= 900.0)
            {
                boss.Hp = 900.0;
                boss.BossPhase = 3;
                boss.IsInvulnerable = true;
                boss.BehaviorState = EnemyBehaviorState.Overcharging;
                boss.StateTimer = 0;
                BossChargeProgress = 0;
                BossOverchargeProgress = 0;
                _empHitApplied = false;

                // Убираем обычные вражеские пули, чтобы внимание было на ЭМИ-заряде
                ClearEnemyBullets();

                Stage = TutorialStage.BossOvercharge;
                _stageTimer = 0;
                SetDialog("Tut_Step3_BossCoreCharge", SlideMood.Alert, 4.0);
            }
        }

        private void UpdateBossOverchargeStage(double dt, Player player)
        {
            var boss = ActiveBoss;
            if (boss == null)
            {
                return;
            }

            const double chargeDuration = 4.0;
            if (!_empHitApplied)
            {
                BossOverchargeProgress = Math.Min(1.0, _stageTimer / chargeDuration);
                if (_stageTimer >= chargeDuration && !_isDialogTyping)
                {
                    _empHitApplied = true;
                    BossOverchargeProgress = 0;
                    EmpBeamTimer = 0.75;
                    EmpBeamX = boss.X + boss.Width * 0.5;
                    EmpBeamTopY = boss.Y + boss.Height * 0.85;
                    ScreenShakeTimer = 0.60;

                    // Выжигаем щит и миниганы «Авангарда»
                    player.Shield = 0;
                    player.ShieldsFried = true;
                    player.WeaponsFried = true;
                    player.WeaponsEnabled = false;
                    player.HullHitTimer = 0.75;
                    player.Hp = Math.Min(player.Hp, 18);

                    Explosions.Add(new Explosion(player.X - 6, player.Y - 6, player.Width + 12, player.Height + 12, 0.5));
                    SetDialog("Tut_Step3_BossEmpHit", SlideMood.Alert, 2.0);
                }
            }
            else if (IsDialogAndGapFinished(1.2))
            {
                Stage = TutorialStage.Hyperjump;
                _stageTimer = 0;
                HyperjumpProgress = 0;
                SetDialog("Tut_Step3_Hyperjump", SlideMood.Alert, 3.0);
            }
        }

        // Спавн пояса: 3 больших (125 HP) и 5 маленьких (45 HP) летят строго сверху вниз
        private void SpawnInitialAsteroids()
        {
            double[] bigXs = { 56, 178, 298 };
            double[] bigStartYs = { -38, -112, -176 };
            double[] bigTargetYs = { 126, 178, 146 };

            for (int i = 0; i < bigXs.Length; i++)
            {
                double scale = 47 + _rng.NextDouble() * 9;
                double w = scale * (0.93 + _rng.NextDouble() * 0.14);
                double h = scale * (0.93 + _rng.NextDouble() * 0.14);
                double spawnX = ClampX(bigXs[i] + (_rng.NextDouble() - 0.5) * 20 - w * 0.5, w, 18);

                Enemies.Add(new Enemy(0, i, EnemyType.Asteroid, spawnX, bigStartYs[i], w, h, 50, 125)
                {
                    BehaviorState = EnemyBehaviorState.Entering,
                    TargetX = 0,
                    TargetY = bigTargetYs[i] + (_rng.NextDouble() - 0.5) * 14,
                    StateTimer = _rng.NextDouble() * 4.0,
                    RotationAngle = _rng.Next(0, 360),
                    RotationSpeed = (_rng.NextDouble() < 0.5 ? -1 : 1) * (28 + _rng.NextDouble() * 24),
                    FlipX = _rng.Next(2) == 0,
                    FlipY = _rng.Next(2) == 0,
                    VisualTintIndex = _rng.Next(0, 5)
                });
            }

            double[] smallXs = { 38, 108, 180, 252, 320 };
            double[] smallStartYs = { -52, -92, -134, -178, -214 };
            double[] smallCruiseVys = { 32, 40, 29, 43, 35 };
            int variantOffset = _rng.Next(0, 7);

            for (int i = 0; i < smallXs.Length; i++)
            {
                double baseSize = 24 + _rng.NextDouble() * 7;
                double w = baseSize * (0.88 + _rng.NextDouble() * 0.24);
                double h = baseSize * (0.88 + _rng.NextDouble() * 0.24);
                double spawnX = ClampX(smallXs[i] + (_rng.NextDouble() - 0.5) * 18 - w * 0.5, w, 18);

                Enemies.Add(new Enemy(1, (variantOffset + i) % 7, EnemyType.Asteroid, spawnX, smallStartYs[i], w, h, 20, 45)
                {
                    BehaviorState = EnemyBehaviorState.Patrol,
                    TargetX = 0,
                    TargetY = smallCruiseVys[i],
                    Vx = 0,
                    Vy = smallCruiseVys[i],
                    StateTimer = 0,
                    RotationAngle = _rng.Next(0, 360),
                    RotationSpeed = (_rng.NextDouble() < 0.5 ? -1 : 1) * (48 + _rng.NextDouble() * 52),
                    FlipX = _rng.Next(2) == 0,
                    FlipY = _rng.Next(2) == 0,
                    VisualTintIndex = _rng.Next(0, 5)
                });
            }
        }

        // Раскалывает большой астероид на 2..4 маленьких осколка (45 HP), которые разлетаются в разные стороны
        private void SplitAsteroid(Enemy bigRock)
        {
            int count = _rng.Next(2, 5);
            double cx = bigRock.X + bigRock.Width * 0.5;
            double cy = bigRock.Y + bigRock.Height * 0.5;

            for (int i = 0; i < count; i++)
            {
                double baseSize = 23 + _rng.NextDouble() * 8;
                double w = baseSize * (0.88 + _rng.NextDouble() * 0.24);
                double h = baseSize * (0.88 + _rng.NextDouble() * 0.24);
                double angle = Math.PI * 0.15 + (count > 1 ? (i / (double)(count - 1)) * Math.PI * 0.70 : Math.PI * 0.35);
                angle += (_rng.NextDouble() - 0.5) * 0.45;
                double burstSpeed = 42 + _rng.NextDouble() * 28;
                double vx = Math.Cos(angle) * burstSpeed;
                double cruiseVx = (vx >= 0 ? 1 : -1) * (12 + _rng.NextDouble() * 12);
                double cruiseVy = 30 + _rng.NextDouble() * 14;

                Enemies.Add(new Enemy(2, _rng.Next(0, 7), EnemyType.Asteroid, cx - w * 0.5, cy - h * 0.5, w, h, 20, 45)
                {
                    BehaviorState = EnemyBehaviorState.Patrol,
                    TargetX = cruiseVx,
                    TargetY = cruiseVy,
                    Vx = vx,
                    Vy = Math.Sin(angle) * burstSpeed * 0.55,
                    StateTimer = 0.45,
                    RotationAngle = _rng.Next(0, 360),
                    RotationSpeed = (_rng.NextDouble() < 0.5 ? -1 : 1) * (50 + _rng.NextDouble() * 55),
                    FlipX = _rng.Next(2) == 0,
                    FlipY = _rng.Next(2) == 0,
                    VisualTintIndex = _rng.Next(0, 5)
                });
            }
        }

        private void AddScout(int row, int col, double centerX, double targetY, double startY, double shootTimer, double moveDir)
        {
            const double w = 36;
            const double h = 34;
            Enemies.Add(new Enemy(row, col, EnemyType.Scout, centerX - w * 0.5, startY, w, h, 20, 60)
            {
                BehaviorState = EnemyBehaviorState.Entering,
                TargetX = centerX - w * 0.5,
                TargetY = targetY,
                ShootTimer = shootTimer,
                MoveDir = moveDir
            });
        }

        private void AddDiver(int row, int col, double centerX, double targetY, double startY, double stateTimer)
        {
            const double w = 28;
            const double h = 42;
            Enemies.Add(new Enemy(row, col, EnemyType.Diver, centerX - w * 0.5, startY, w, h, 35, 50)
            {
                BehaviorState = EnemyBehaviorState.Entering,
                TargetX = centerX - w * 0.5,
                TargetY = targetY,
                StateTimer = stateTimer
            });
        }

        private double ClampX(double x, double width, double margin)
        {
            if (x < margin) return margin;
            double maxX = GameConfig.VirtualWidth - margin - width;
            return x > maxX ? maxX : x;
        }

        private void SpawnWave1Scouts()
        {
            double[] xs = { 56, 138, 222, 304 };
            double[] ys = { 148, 192, 166, 208 };
            for (int i = 0; i < xs.Length; i++)
            {
                AddScout(i % 3, i, xs[i], ys[i], -36 - i * 24, 1.15 + i * 0.5, i % 2 == 0 ? 1 : -1);
            }
        }

        // Подкрепление 1-й волны (+3 разведчика и +2 камикадзе из глубины на разных эшелонах)
        private void SpawnWave1Reinforcement()
        {
            double[] scoutXs = { 92, 180, 268 };
            double[] scoutYs = { 136, 180, 218 };
            for (int i = 0; i < scoutXs.Length; i++)
            {
                AddScout((i + 1) % 3, i + 4, scoutXs[i], scoutYs[i], -46 - i * 28, 1.4 + i * 0.45, i % 2 == 0 ? -1 : 1);
            }

            double[] diverXs = { 54, 306 };
            double[] diverYs = { 198, 234 };
            for (int i = 0; i < diverXs.Length; i++)
            {
                AddDiver(1, i, diverXs[i], diverYs[i], -78 - i * 32, 2.5 + i * 1.8);
            }
        }

        private void SpawnWave2Divers()
        {
            double[] scoutXs = { 104, 256 };
            double[] scoutYs = { 154, 186 };
            for (int i = 0; i < scoutXs.Length; i++)
            {
                AddScout(i, i, scoutXs[i], scoutYs[i], -40 - i * 22, 1.25 + i * 0.7, i == 0 ? 1 : -1);
            }

            double[] diverXs = { 64, 296 };
            double[] diverYs = { 212, 240 };
            for (int i = 0; i < diverXs.Length; i++)
            {
                AddDiver(1, i, diverXs[i], diverYs[i], -68 - i * 28, 2.8 + i * 1.9);
            }
        }

        // Подкрепление 2-й волны (+3 разведчика и +2 камикадзе с разными высотами и задержками)
        private void SpawnWave2Reinforcement()
        {
            double[] scoutXs = { 62, 180, 298 };
            double[] scoutYs = { 140, 174, 216 };
            for (int i = 0; i < scoutXs.Length; i++)
            {
                AddScout((i + 1) % 3, i + 2, scoutXs[i], scoutYs[i], -48 - i * 30, 1.15 + i * 0.55, i % 2 == 0 ? -1 : 1);
            }

            double[] diverXs = { 122, 238 };
            double[] diverYs = { 198, 248 };
            for (int i = 0; i < diverXs.Length; i++)
            {
                AddDiver(2, i + 2, diverXs[i], diverYs[i], -84 - i * 34, 2.2 + i * 1.85);
            }
        }

        private void SpawnTutorialBoss()
        {
            double w = 94;
            double h = 115;
            var boss = new Enemy(0, 0, EnemyType.TutorialBoss, (GameConfig.VirtualWidth - w) * 0.5, -120, w, h, 500, 3000)
            {
                BehaviorState = EnemyBehaviorState.Entering,
                TargetX = (GameConfig.VirtualWidth - w) * 0.5,
                TargetY = 158,
                ShootTimer = 1.35,
                MoveDir = 1,
                BossPhase = 1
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
                double y = 158 + (i % 2) * 32;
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
                        TargetY = 208,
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
                        UpdateBoss(enemy, dt, player);
                        break;
                }
            }
        }

        private void UpdateAsteroid(Enemy rock, double dt, Player player)
        {
            rock.RotationAngle = (rock.RotationAngle + rock.RotationSpeed * dt) % 360.0;
            double vh = GameConfig.VirtualHeight > 0 ? GameConfig.VirtualHeight : 640;

            if (rock.Row == 0)
            {
                // Большой астероид: вылет на свою высоту и строго вертикальный полёт сверху вниз
                if (rock.BehaviorState == EnemyBehaviorState.Entering)
                {
                    rock.Y += (105 + rock.Column * 14) * dt;
                    if (rock.Y >= rock.TargetY)
                    {
                        rock.Y = rock.TargetY;
                        rock.Vx = 0;
                        rock.BehaviorState = EnemyBehaviorState.Patrol;
                    }
                }
                else
                {
                    rock.Vx = 0;
                    rock.Vy = 21 + (rock.Column % 3) * 3.5;
                    rock.Y += rock.Vy * dt;

                    BounceHorizontalAndWrapBottom(rock, vh);
                }
            }
            else if (rock.Row == 1)
            {
                // Начальный маленький астероид: строго вертикальный полёт сверху вниз
                rock.Vx = 0;
                rock.Vy = rock.TargetY;
                rock.Y += rock.Vy * dt;

                BounceHorizontalAndWrapBottom(rock, vh);
            }
            else
            {
                // Осколки взорванного большого астероида: разлетаются в разные стороны и летят под углами
                if (rock.StateTimer > 0)
                {
                    rock.StateTimer = Math.Max(0, rock.StateTimer - dt);
                }
                else
                {
                    double steer = Math.Min(1.0, dt * 2.4);
                    rock.Vx += (rock.TargetX - rock.Vx) * steer;
                    rock.Vy += (rock.TargetY - rock.Vy) * steer;
                }

                rock.X += rock.Vx * dt;
                rock.Y += rock.Vy * dt;

                if (rock.Y < 40 && rock.Vy < 0)
                {
                    rock.Y = 40;
                    rock.Vy = Math.Abs(rock.Vy) * 0.4;
                }

                BounceHorizontalAndWrapBottom(rock, vh);
            }

            if (player.IsAlive && rock.Intersects(player.X + 6, player.Y + 6, player.Width - 12, player.Height - 12))
            {
                if (rock.Row > 0)
                {
                    DamagePlayer(player, 15);
                    rock.IsAlive = false;
                    rock.BehaviorState = EnemyBehaviorState.Defeated;
                    Explosions.Add(new Explosion(rock.X - 4, rock.Y - 4, rock.Width + 8, rock.Height + 8, 0.28));
                }
                else
                {
                    DamagePlayer(player, 20);
                    rock.Y = Math.Max(40, rock.Y - 26);
                    if (rock.ApplyDamage(25))
                    {
                        Explosions.Add(new Explosion(rock.X - 6, rock.Y - 6, rock.Width + 12, rock.Height + 12, 0.36));
                        SplitAsteroid(rock);
                    }
                }
            }
        }

        private void BounceHorizontalAndWrapBottom(Enemy rock, double vh)
        {
            const double minX = 14;
            double maxX = GameConfig.VirtualWidth - minX - rock.Width;
            if (rock.X < minX)
            {
                rock.X = minX;
                rock.Vx = Math.Abs(rock.Vx);
                rock.TargetX = Math.Abs(rock.TargetX);
            }
            else if (rock.X > maxX)
            {
                rock.X = maxX;
                rock.Vx = -Math.Abs(rock.Vx);
                rock.TargetX = -Math.Abs(rock.TargetX);
            }

            if (rock.Y > vh + 14)
            {
                rock.Y = -rock.Height - 16 - _rng.NextDouble() * 48;
                rock.X = 24 + _rng.NextDouble() * Math.Max(40, GameConfig.VirtualWidth - 48 - rock.Width);
            }
        }

        private void UpdateScout(Enemy scout, double dt, Player player)
        {
            if (scout.BehaviorState == EnemyBehaviorState.Entering)
            {
                scout.Y += (118 + (scout.Row % 3) * 18) * dt;
                if (scout.Y >= scout.TargetY)
                {
                    scout.Y = scout.TargetY;
                    scout.BehaviorState = EnemyBehaviorState.Patrol;
                    scout.StateTimer = scout.Column * 0.55;
                }
                return;
            }

            scout.StateTimer += dt;
            double swaySpeed = 1.35 + (scout.Column % 3) * 0.28;
            double swayAmp = (18 + (scout.Column % 2) * 10) * scout.MoveDir;
            scout.X = ClampX(scout.TargetX + Math.Sin(scout.StateTimer * swaySpeed) * swayAmp, scout.Width, 24);

            scout.ShootTimer -= dt;
            if (scout.ShootTimer <= 0 && player.IsAlive)
            {
                scout.ShootTimer = 1.85 + _rng.NextDouble() * 1.1;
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
                    diver.RotationAngle = 0;
                    diver.Y += (132 + (diver.Column % 3) * 18) * dt;
                    if (diver.Y >= diver.TargetY)
                    {
                        diver.Y = diver.TargetY;
                        diver.BehaviorState = EnemyBehaviorState.Patrol;
                    }
                    break;

                case EnemyBehaviorState.Patrol:
                    diver.RotationAngle = 0;
                    diver.StateTimer -= dt;
                    diver.X = ClampX(diver.TargetX + Math.Sin(diver.StateTimer * (2.2 + (diver.Column % 2) * 0.5)) * 20, diver.Width, 20);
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
                    {
                        double cx = diver.X + diver.Width * 0.5;
                        double cy = diver.Y + diver.Height * 0.5;
                        double dx = diver.TargetX - cx;
                        double dy = Math.Max(80, diver.TargetY - cy);
                        double targetAngle = Math.Atan2(-dx, dy) * (180.0 / Math.PI);
                        diver.RotationAngle += (targetAngle - diver.RotationAngle) * Math.Min(1.0, dt * 10.0);
                    }
                    if (diver.StateTimer <= 0)
                    {
                        double cx = diver.X + diver.Width * 0.5;
                        double cy = diver.Y + diver.Height * 0.5;
                        double dx = diver.TargetX - cx;
                        double dy = Math.Max(80, diver.TargetY - cy);
                        double len = Math.Sqrt(dx * dx + dy * dy);
                        double diveSpeed = 268.0 + (diver.Column % 3) * 20.0;
                        diver.Vx = (dx / len) * diveSpeed;
                        diver.Vy = (dy / len) * diveSpeed;
                        diver.RotationAngle = Math.Atan2(-diver.Vx, diver.Vy) * (180.0 / Math.PI);
                        diver.BehaviorState = EnemyBehaviorState.Diving;
                    }
                    break;

                case EnemyBehaviorState.Diving:
                    diver.X += diver.Vx * dt;
                    diver.Y += diver.Vy * dt;
                    diver.RotationAngle = Math.Atan2(-diver.Vx, diver.Vy) * (180.0 / Math.PI);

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
                        diver.TargetY = 140;
                        diver.StateTimer = 1.6;
                        diver.RotationAngle = 0;
                        diver.BehaviorState = EnemyBehaviorState.Entering;
                    }
                    break;
            }
        }

        private void UpdateBoss(Enemy boss, double dt, Player player)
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

            // Скорость движения и цикл атак зависят от текущей стадии босса (1 или 2)
            const double margin = 28;
            double moveSpeed = boss.BossPhase >= 2 ? 96 : 74;
            boss.X += boss.MoveDir * moveSpeed * dt;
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

            double telegraphWindow = boss.BossPhase >= 2 ? 0.50 : 0.55;
            boss.ShootTimer -= dt;
            if (boss.ShootTimer <= telegraphWindow && boss.ShootTimer > 0)
            {
                BossChargeProgress = 1.0 - (boss.ShootTimer / telegraphWindow);
            }
            else if (boss.ShootTimer <= 0)
            {
                BossChargeProgress = 0;
                double cx = boss.X + boss.Width * 0.5 - 4;
                double cy = boss.Y + boss.Height * 0.85;
                double leftWingX = boss.X + boss.Width * 0.12 - 4;
                double rightWingX = boss.X + boss.Width * 0.88 - 4;
                double wy = boss.Y + boss.Height * 0.72;

                if (boss.BossPhase >= 2)
                {
                    boss.ShootTimer = 1.22;
                    boss.AnimationFrame = (boss.AnimationFrame + 1) % 3;

                    if (boss.AnimationFrame == 0)
                    {
                        // Стадия 2 — приём А: прицельный дуплет из крыльев + центральная плазма
                        FireAimedBossVolley(player, new[] { leftWingX, rightWingX }, wy, 218.0, 22);
                        Bullets.Add(new Bullet(cx, cy, 8, 12, 195, false, 0, 22, BulletKind.BossPlasma));
                    }
                    else if (boss.AnimationFrame == 1)
                    {
                        // Стадия 2 — приём Б: широкий 5-лучевой веер плазмы
                        double[] vxs = { -112, -56, 0, 56, 112 };
                        FireFanVolley(cx, cy, vxs, 185, 22);
                    }
                    else
                    {
                        // Стадия 2 — приём В: перекрёстный залп с обоих бортов
                        Bullets.Add(new Bullet(leftWingX, wy, 8, 12, 198, false, 74, 22, BulletKind.BossPlasma));
                        Bullets.Add(new Bullet(rightWingX, wy, 8, 12, 198, false, -74, 22, BulletKind.BossPlasma));
                        Bullets.Add(new Bullet(leftWingX, wy, 8, 12, 195, false, -22, 22, BulletKind.BossPlasma));
                        Bullets.Add(new Bullet(rightWingX, wy, 8, 12, 195, false, 22, 22, BulletKind.BossPlasma));
                    }
                }
                else
                {
                    boss.ShootTimer = 1.55;
                    boss.AnimationFrame = (boss.AnimationFrame + 1) % 2;

                    if (boss.AnimationFrame == 0)
                    {
                        // Стадия 1 — приём А: 3-лучевой веер по центру
                        double[] vxs = { -62, 0, 62 };
                        FireFanVolley(cx, cy, vxs, 180, 24);
                    }
                    else
                    {
                        // Стадия 1 — приём Б: парный прицельный выстрел из боковых турелей
                        FireAimedBossVolley(player, new[] { leftWingX, rightWingX }, wy, 200.0, 22);
                    }
                }
            }
            else
            {
                BossChargeProgress = 0;
            }
        }

        private void FireFanVolley(double cx, double cy, double[] vxs, double vy, double damage)
        {
            for (int k = 0; k < vxs.Length; k++)
            {
                Bullets.Add(new Bullet(cx, cy, 8, 12, vy, false, vxs[k], damage, BulletKind.BossPlasma));
            }
        }

        private void FireAimedBossVolley(Player player, double[] muzzleXs, double wy, double speed, double damage)
        {
            double targetCx = player.X + player.Width * 0.5;
            double targetCy = player.Y + player.Height * 0.5;

            for (int k = 0; k < muzzleXs.Length; k++)
            {
                double dx = targetCx - muzzleXs[k];
                double dy = Math.Max(120, targetCy - wy);
                double len = Math.Sqrt(dx * dx + dy * dy);
                Bullets.Add(new Bullet(muzzleXs[k], wy, 8, 12, (dy / len) * speed, false, (dx / len) * speed, damage, BulletKind.BossPlasma));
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

        private bool IsInitialGroupCleared(int initialCount) =>
            (initialCount - CountAliveEnemies()) >= initialCount * ReinforcementKilledRatio;

        private bool HasAliveEnemies() => CountAliveEnemies() > 0;

        private int CountAliveEnemies()
        {
            int count = 0;
            for (int i = 0; i < Enemies.Count; i++)
            {
                if (Enemies[i].IsAlive)
                {
                    count++;
                }
            }
            return count;
        }
    }
}
