using System;
using System.Collections.Generic;
using SpaceInvaders.Models;
using SpaceInvaders.Models.Enemies;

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

    // Сценарий обучения и переключение режимов (Обучение / Бесконечные волны) поверх общего BattleWorld
    public class TutorialDirector
    {
        public BattleWorld World { get; } = new BattleWorld();
        public ArcadeWaveDirector ArcadeDirector { get; } = new ArcadeWaveDirector();

        public bool IsTutorial { get; private set; }
        public TutorialStage Stage { get; private set; }

        public List<EnemyBase> Enemies => World.Enemies;
        public List<Bullet> Bullets => World.Bullets;
        public List<Explosion> Explosions => World.Explosions;

        public string CurrentDialogKey { get; private set; } = string.Empty;
        public SlideMood CurrentDialogMood { get; private set; } = SlideMood.Prototype;
        public double DialogVisibleTimer { get; private set; }
        public bool HighlightHealthBar { get; private set; }
        public bool HighlightShieldBar { get; private set; }
        public bool HighlightPauseButton { get; private set; }
        public bool ShowFlightDragHint => IsTutorial && _flightPromptShown && Stage == TutorialStage.FlightCheck && !_hasTouchedInFlightCheck;

        public double MuzzleFlashTimer => World.MuzzleFlashTimer;
        public double ScreenShakeTimer => World.ScreenShakeTimer;
        public double EmpBeamTimer => World.EmpBeamTimer;
        public double EmpBeamX => World.EmpBeamX;
        public double EmpBeamTopY => World.EmpBeamTopY;
        public double BossChargeProgress => ActiveBoss?.ChargeProgress ?? 0;
        public double BossOverchargeProgress { get; private set; }
        public double HyperjumpProgress { get; private set; }
        public int ArcadeWaveNumber => ArcadeDirector.WaveNumber;
        public int Score => World.Score;

        private static TimingsBalance Timings => BalanceService.Current.Config.Timings;
        private static EnemiesAndBossesBalance EnemiesCfg => BalanceService.Current.Config.Enemies;
        private static TutorialWavesBalance WavesCfg => BalanceService.Current.Config.Waves.Tutorial;

        private static double DialogHoldSeconds => Timings.DialogHoldSeconds;
        private static double QuietGapSeconds => Timings.QuietGapSeconds;
        private static double ReinforcementKilledRatio => WavesCfg.ReinforcementKilledRatio;
        private static int Wave1InitialCount => WavesCfg.Wave1InitialCount;
        private static int Wave2InitialCount => WavesCfg.Wave2InitialCount;

        private double _stageTimer;
        private double _quietAfterDialogTimer;
        private bool _isDialogTyping;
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

        public event Action<string, SlideMood> OnDialogChanged;
        public event Action OnTutorialCompleted;
        public event Action OnPlayerDestroyed;

        public TutorialDirector()
        {
            World.OnPlayerDestroyed += () => OnPlayerDestroyed?.Invoke();
            World.OnDiverTelegraphing += HandleDiverTelegraphing;
        }

        public TutorialBossEnemy ActiveBoss
        {
            get
            {
                for (int i = 0; i < World.Enemies.Count; i++)
                {
                    if (World.Enemies[i].IsAlive && World.Enemies[i] is TutorialBossEnemy boss)
                    {
                        return boss;
                    }
                }
                return null;
            }
        }

        private bool IsDialogAndGapFinished(double? gapSeconds = null) =>
            !_isDialogTyping && DialogVisibleTimer <= 0 && _quietAfterDialogTimer >= (gapSeconds ?? QuietGapSeconds);

        public void Reset(Player player, bool isTutorial, bool deferArcadeStart = false)
        {
            IsTutorial = isTutorial;
            World.Clear();
            ArcadeDirector.Reset();

            CurrentDialogKey = string.Empty;
            DialogVisibleTimer = 0;
            HighlightHealthBar = false;
            HighlightShieldBar = false;
            HighlightPauseButton = false;
            BossOverchargeProgress = 0;
            HyperjumpProgress = 0;

            _stageTimer = 0;
            _quietAfterDialogTimer = 0;
            _isDialogTyping = false;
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
                    ArcadeDirector.SpawnNextWave(World);
                    _stageTimer = 0;
                }
            }
        }

        // Переключает сценарий на выбранный чекпоинт обучения из меню разработчика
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
                        var bossCfg = EnemiesCfg.TutorialBoss;
                        boss2.Hp = Math.Round(bossCfg.Hp * bossCfg.Phase2HpRatio);
                        boss2.Phase = 2;
                        boss2.ShootTimer = bossCfg.Phase2ShootCooldown;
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
                    World.ClearEnemyBullets();
                    SetDialog("Tut_Step3_BossCoreCharge", SlideMood.Alert, 4.0);
                    break;

                case DebugMoment.TutorialEmpHit:
                    Stage = TutorialStage.BossOvercharge;
                    SpawnTutorialBoss();
                    PlaceBossAtTarget(EnemyBehaviorState.Overcharging);
                    var bossEmp = ActiveBoss;
                    PrepareBossPhase3(bossEmp);
                    _empHitApplied = true;
                    World.ClearEnemyBullets();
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

        public void NotifyTouchInput()
        {
            if (IsTutorial && Stage == TutorialStage.FlightCheck)
            {
                _hasTouchedInFlightCheck = true;
            }
        }

        public void Update(double dt, Player player, bool isTouching, bool isArriving, bool isDialogTyping = false)
        {
            if (player == null) return;

            World.StepTimers(dt);

            _isDialogTyping = isDialogTyping;
            bool keepDialogAlive = isDialogTyping || (IsTutorial && Stage == TutorialStage.FlightCheck && !_hasTouchedInFlightCheck);
            if (DialogVisibleTimer > 0)
            {
                _quietAfterDialogTimer = 0;
                if (!keepDialogAlive)
                {
                    DialogVisibleTimer = Math.Max(0, DialogVisibleTimer - dt);
                }
            }
            else if (!isDialogTyping)
            {
                _quietAfterDialogTimer += dt;
            }

            if (!isArriving)
            {
                player.UpdateVitals(dt);
                World.UpdatePlayerShooting(dt, player, isTouching, IsTutorial);
            }

            UpdateStageFlow(dt, player, isArriving);
            World.UpdateCombat(dt, player);
        }

        private void HandleDiverTelegraphing()
        {
            if (IsTutorial && !_saidDiverWarning)
            {
                _saidDiverWarning = true;
                SetDialog("Tut_Step2_Diver", SlideMood.Alert, 4.5);
            }
        }

        private void SetDialog(string key, SlideMood mood, double duration)
        {
            CurrentDialogKey = key;
            CurrentDialogMood = mood;
            DialogVisibleTimer = duration;
            _quietAfterDialogTimer = 0;
            OnDialogChanged?.Invoke(key, mood);
        }

        private void PlaceBossAtTarget(EnemyBehaviorState state)
        {
            var boss = ActiveBoss;
            if (boss == null) return;

            boss.X = (GameConfig.VirtualWidth - boss.Width) * 0.5;
            boss.Y = boss.TargetY;
            boss.BehaviorState = state;
        }

        private void PrepareBossPhase3(TutorialBossEnemy boss)
        {
            if (boss == null) return;

            boss.Hp = 900.0;
            boss.Phase = 3;
            boss.IsInvulnerable = true;
            boss.ChargeProgress = 0;
            BossOverchargeProgress = 0;
        }

        private void ApplyEmpState(Player player, TutorialBossEnemy boss, bool withBeam)
        {
            player.Shield = 0;
            player.ShieldsFried = true;
            player.WeaponsFried = true;
            player.WeaponsEnabled = false;
            player.Hp = Math.Min(player.Hp, EnemiesCfg.TutorialBoss.EmpRemainHpCap);

            if (withBeam && boss != null)
            {
                World.TriggerEmpBeam(boss.X + boss.Width * 0.5, boss.Y + boss.Height * 0.85, Timings.BossEmpBeamSeconds);
                World.TriggerShake(Timings.BossEmpScreenShakeSeconds);
                player.HullHitTimer = Timings.BossEmpBeamSeconds;
            }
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
                    UpdateFlightCheckStage(player);
                    break;

                case TutorialStage.HudExplainHealth:
                    if (IsDialogAndGapFinished())
                    {
                        HighlightHealthBar = false;
                        HighlightShieldBar = true;
                        HighlightPauseButton = false;
                        Stage = TutorialStage.HudExplainShield;
                        _stageTimer = 0;
                        SetDialog("Tut_Step1_ExplainShield", SlideMood.Prototype, Timings.HudExplainHoldSeconds);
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
                        SetDialog("Tut_Step1_ExplainSettings", SlideMood.Prototype, Timings.HudExplainHoldSeconds);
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
                    if (IsDialogAndGapFinished(Timings.AsteroidWarningGapSeconds))
                    {
                        Stage = TutorialStage.AsteroidTest;
                        _stageTimer = 0;
                        player.WeaponsEnabled = true;
                        SpawnInitialAsteroids();
                    }
                    break;

                case TutorialStage.AsteroidTest:
                    if (!World.HasAliveEnemies())
                    {
                        Stage = TutorialStage.RockBrokenPause;
                        _stageTimer = 0;
                        SetDialog("Tut_Step1_RockBroken", SlideMood.Prototype, Timings.RockBrokenHoldSeconds);
                    }
                    break;

                case TutorialStage.RockBrokenPause:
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
                    if (!World.HasAliveEnemies())
                    {
                        Stage = TutorialStage.Wave1ClearedPause;
                        _stageTimer = 0;
                    }
                    break;

                case TutorialStage.Wave1ClearedPause:
                    if (_stageTimer >= Timings.Wave1ClearedDelaySeconds && IsDialogAndGapFinished())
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
                    if (!World.HasAliveEnemies())
                    {
                        Stage = TutorialStage.Wave2ClearedPause;
                        _stageTimer = 0;
                        SetDialog("Tut_Step2_Cleared", SlideMood.Launch, Timings.Wave2ClearedHoldSeconds);
                    }
                    break;

                case TutorialStage.Wave2ClearedPause:
                    if (IsDialogAndGapFinished(Timings.Wave2ClearedGapSeconds))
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
                    UpdateBossOverchargeStage(player);
                    break;

                case TutorialStage.Hyperjump:
                    HyperjumpProgress = Math.Min(1.0, _stageTimer / Math.Max(0.1, Timings.HyperjumpDurationSeconds));
                    if (HyperjumpProgress >= 1.0)
                    {
                        Stage = TutorialStage.Completed;
                        OnTutorialCompleted?.Invoke();
                    }
                    break;

                case TutorialStage.ArcadeEndless:
                    if (!World.HasAliveEnemies())
                    {
                        if (_stageTimer >= Timings.ArcadeWaveDelaySeconds)
                        {
                            ArcadeDirector.SpawnNextWave(World);
                            _stageTimer = 0;
                        }
                    }
                    else
                    {
                        _stageTimer = 0;
                    }
                    break;
            }
        }

        private void UpdateFlightCheckStage(Player player)
        {
            if (!_flightPromptShown)
            {
                _flightPromptShown = true;
                SetDialog("Tut_Step1_Start", SlideMood.Prototype, 3.6);
            }

            if (!_hasTouchedInFlightCheck)
            {
                _stageTimer = 0;
                _flightDistance = 0;
                _hasLastPos = false;
                return;
            }

            if (!_hasLastPos)
            {
                _lastPlayerX = player.X;
                _lastPlayerY = player.Y;
                _hasLastPos = true;
            }

            double dx = player.X - _lastPlayerX;
            double dy = player.Y - _lastPlayerY;
            _flightDistance += Math.Sqrt(dx * dx + dy * dy);
            _lastPlayerX = player.X;
            _lastPlayerY = player.Y;

            if (_flightDistance >= Timings.FlightCheckMinDistance && _stageTimer >= Timings.FlightCheckMinSeconds && IsDialogAndGapFinished())
            {
                Stage = TutorialStage.HudExplainHealth;
                _stageTimer = 0;
                player.WeaponsEnabled = false;
                HighlightHealthBar = true;
                HighlightShieldBar = false;
                HighlightPauseButton = false;
                SetDialog("Tut_Step1_ExplainHealth", SlideMood.Prototype, Timings.HudExplainHoldSeconds);
            }
        }

        private void UpdateBossFightStage()
        {
            var boss = ActiveBoss;
            if (boss == null) return;

            var bossCfg = EnemiesCfg.TutorialBoss;
            double hpRatio = boss.Hp / boss.MaxHp;

            if (boss.Phase == 1 && hpRatio <= bossCfg.Phase2HpRatio)
            {
                boss.Phase = 2;
                boss.HitFlashTimer = 0.25;
                boss.ShootTimer = bossCfg.Phase2ShootCooldown;
                boss.AttackPatternIndex = 0;
                World.TriggerShake(0.20);
                World.AddExplosion(new Explosion(boss.X, boss.Y, boss.Width, boss.Height, 0.35));
                SetDialog("Tut_Step3_BossPhase2", SlideMood.Alert, DialogHoldSeconds);
            }

            if (boss.Hp <= bossCfg.Phase3HpThreshold)
            {
                boss.Hp = bossCfg.Phase3HpThreshold;
                boss.Phase = 3;
                boss.IsInvulnerable = true;
                boss.BehaviorState = EnemyBehaviorState.Overcharging;
                boss.ChargeProgress = 0;
                BossOverchargeProgress = 0;
                _empHitApplied = false;

                World.ClearEnemyBullets();
                Stage = TutorialStage.BossOvercharge;
                _stageTimer = 0;
                SetDialog("Tut_Step3_BossCoreCharge", SlideMood.Alert, Timings.BossCoreChargeSeconds);
            }
        }

        private void UpdateBossOverchargeStage(Player player)
        {
            var boss = ActiveBoss;
            if (boss == null) return;

            double chargeDuration = Math.Max(0.1, Timings.BossCoreChargeSeconds);
            if (!_empHitApplied)
            {
                BossOverchargeProgress = Math.Min(1.0, _stageTimer / chargeDuration);
                if (_stageTimer >= chargeDuration && !_isDialogTyping)
                {
                    _empHitApplied = true;
                    BossOverchargeProgress = 0;
                    ApplyEmpState(player, boss, true);
                    World.AddExplosion(new Explosion(player.X - 6, player.Y - 6, player.Width + 12, player.Height + 12, 0.5));
                    SetDialog("Tut_Step3_BossEmpHit", SlideMood.Alert, Timings.BossEmpPostHitHoldSeconds);
                }
            }
            else if (IsDialogAndGapFinished(Timings.BossEmpPostHitGapSeconds))
            {
                Stage = TutorialStage.Hyperjump;
                _stageTimer = 0;
                HyperjumpProgress = 0;
                SetDialog("Tut_Step3_Hyperjump", SlideMood.Alert, Timings.HyperjumpDurationSeconds);
            }
        }

        private void SpawnInitialAsteroids()
        {
            var rng = World.Rng;
            var bigCfg = EnemiesCfg.AsteroidLarge;
            var smallCfg = EnemiesCfg.AsteroidSmall;
            double[] bigXs = { 56, 178, 298 };
            double[] bigStartYs = { -38, -112, -176 };
            double[] bigTargetYs = { 126, 178, 146 };

            for (int i = 0; i < bigXs.Length; i++)
            {
                double scale = 47 + rng.NextDouble() * 9;
                double w = scale * (0.93 + rng.NextDouble() * 0.14);
                double h = scale * (0.93 + rng.NextDouble() * 0.14);
                double spawnX = BattleWorld.ClampX(bigXs[i] + (rng.NextDouble() - 0.5) * 20 - w * 0.5, w, 18);

                World.AddEnemy(new AsteroidEnemy(AsteroidKind.Large, i, spawnX, bigStartYs[i], w, h, bigCfg.Points, bigCfg.Hp)
                {
                    BehaviorState = EnemyBehaviorState.Entering,
                    TargetY = bigTargetYs[i] + (rng.NextDouble() - 0.5) * 14,
                    EnterSpeed = 105 + i * 14,
                    CruiseVy = 21 + (i % 3) * 3.5,
                    RotationAngle = rng.Next(0, 360),
                    RotationSpeed = (rng.NextDouble() < 0.5 ? -1 : 1) * (28 + rng.NextDouble() * 24),
                    FlipX = rng.Next(2) == 0,
                    FlipY = rng.Next(2) == 0,
                    VisualTintIndex = rng.Next(0, 5)
                });
            }

            double[] smallXs = { 38, 108, 180, 252, 320 };
            double[] smallStartYs = { -52, -92, -134, -178, -214 };
            double[] smallCruiseVys = { 32, 40, 29, 43, 35 };
            int variantOffset = rng.Next(0, 7);

            for (int i = 0; i < smallXs.Length; i++)
            {
                double baseSize = 24 + rng.NextDouble() * 7;
                double w = baseSize * (0.88 + rng.NextDouble() * 0.24);
                double h = baseSize * (0.88 + rng.NextDouble() * 0.24);
                double spawnX = BattleWorld.ClampX(smallXs[i] + (rng.NextDouble() - 0.5) * 18 - w * 0.5, w, 18);

                World.AddEnemy(new AsteroidEnemy(AsteroidKind.InitialSmall, (variantOffset + i) % 7, spawnX, smallStartYs[i], w, h, smallCfg.Points, smallCfg.Hp)
                {
                    BehaviorState = EnemyBehaviorState.Patrol,
                    CruiseVy = smallCruiseVys[i],
                    Vy = smallCruiseVys[i],
                    RotationAngle = rng.Next(0, 360),
                    RotationSpeed = (rng.NextDouble() < 0.5 ? -1 : 1) * (48 + rng.NextDouble() * 52),
                    FlipX = rng.Next(2) == 0,
                    FlipY = rng.Next(2) == 0,
                    VisualTintIndex = rng.Next(0, 5)
                });
            }
        }

        private void AddScout(int row, int col, double centerX, double targetY, double startY, double shootTimer, double moveDir)
        {
            var scoutCfg = EnemiesCfg.Scout;
            double w = scoutCfg.Width;
            double h = scoutCfg.Height;
            World.AddEnemy(new ScoutEnemy(row, col, centerX - w * 0.5, startY, w, h, scoutCfg.Points, scoutCfg.Hp)
            {
                BehaviorState = EnemyBehaviorState.Entering,
                TargetX = centerX - w * 0.5,
                TargetY = targetY,
                ShootTimer = shootTimer,
                MoveDir = moveDir
            });
        }

        private void AddDiver(int col, double centerX, double targetY, double startY, double stateTimer)
        {
            var diverCfg = EnemiesCfg.Diver;
            double w = diverCfg.Width;
            double h = diverCfg.Height;
            World.AddEnemy(new DiverEnemy(col, centerX - w * 0.5, startY, w, h, diverCfg.Points, diverCfg.Hp)
            {
                BehaviorState = EnemyBehaviorState.Entering,
                TargetX = centerX - w * 0.5,
                TargetY = targetY,
                StateTimer = stateTimer
            });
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
                AddDiver(i, diverXs[i], diverYs[i], -78 - i * 32, 2.5 + i * 1.8);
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
                AddDiver(i, diverXs[i], diverYs[i], -68 - i * 28, 2.8 + i * 1.9);
            }
        }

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
                AddDiver(i + 2, diverXs[i], diverYs[i], -84 - i * 34, 2.2 + i * 1.85);
            }
        }

        private void SpawnTutorialBoss()
        {
            var bossCfg = EnemiesCfg.TutorialBoss;
            double w = bossCfg.Width;
            double h = bossCfg.Height;
            World.AddEnemy(new TutorialBossEnemy((GameConfig.VirtualWidth - w) * 0.5, -120, w, h, bossCfg.Points, bossCfg.Hp)
            {
                BehaviorState = EnemyBehaviorState.Entering,
                TargetX = (GameConfig.VirtualWidth - w) * 0.5,
                TargetY = bossCfg.TargetY,
                ShootTimer = bossCfg.Phase1ShootCooldown,
                MoveDir = 1,
                Phase = 1
            });
        }

        private bool IsInitialGroupCleared(int initialCount) =>
            (initialCount - World.CountAliveEnemies()) >= initialCount * ReinforcementKilledRatio;

        // Экспорт полного состояния боя для автосохранения черновика GameDraft
        public GameDraftPayload ExportDraftPayload(Player player)
        {
            if (player == null) return null;

            var payload = new GameDraftPayload
            {
                SchemaVersion = GameDraft.CurrentSchemaVersion,
                IsTutorial = IsTutorial,
                TutorialStage = (int)Stage,
                ArcadeWaveNumber = ArcadeDirector.WaveNumber,
                Score = World.Score,
                StageTimer = _stageTimer,
                QuietAfterDialogTimer = _quietAfterDialogTimer,
                FlightDistance = _flightDistance,
                HasTouchedInFlightCheck = _hasTouchedInFlightCheck,
                FlightPromptShown = _flightPromptShown,
                SaidDiverWarning = _saidDiverWarning,
                Wave1Reinforced = _wave1Reinforced,
                Wave2Reinforced = _wave2Reinforced,
                EmpHitApplied = _empHitApplied,
                BossOverchargeProgress = BossOverchargeProgress,
                HyperjumpProgress = HyperjumpProgress,
                CurrentDialogKey = CurrentDialogKey,
                CurrentDialogMood = (int)CurrentDialogMood,
                DialogVisibleTimer = DialogVisibleTimer,
                HighlightHealthBar = HighlightHealthBar,
                HighlightShieldBar = HighlightShieldBar,
                HighlightPauseButton = HighlightPauseButton,
                Player = new PlayerDraftDto
                {
                    X = player.X,
                    Y = player.Y,
                    Hp = player.Hp,
                    MaxHp = player.MaxHp,
                    Shield = player.Shield,
                    MaxShield = player.MaxShield,
                    TimeSinceLastHit = player.TimeSinceLastHit,
                    WeaponsEnabled = player.WeaponsEnabled,
                    WeaponsFried = player.WeaponsFried,
                    ShieldsFried = player.ShieldsFried
                }
            };

            for (int i = 0; i < World.Enemies.Count; i++)
            {
                var dto = GameDraftSerializer.ToDto(World.Enemies[i]);
                if (dto != null)
                {
                    payload.Enemies.Add(dto);
                }
            }

            for (int i = 0; i < World.Bullets.Count; i++)
            {
                var b = World.Bullets[i];
                if (!b.IsActive) continue;
                payload.Bullets.Add(new BulletDraftDto
                {
                    X = b.X,
                    Y = b.Y,
                    Width = b.Width,
                    Height = b.Height,
                    VelocityX = b.VelocityX,
                    VelocityY = b.VelocityY,
                    Damage = b.Damage,
                    Kind = (int)b.Kind,
                    IsFromPlayer = b.IsFromPlayer
                });
            }

            return payload;
        }

        // Восстановление состояния боя из сохранённого черновика GameDraft
        public void RestoreDraftPayload(GameDraftPayload payload, Player player)
        {
            if (payload == null || payload.Player == null || player == null) return;

            IsTutorial = payload.IsTutorial;
            World.Clear();
            World.RestoreScore(payload.Score);
            ArcadeDirector.SetWaveNumber(payload.ArcadeWaveNumber);

            Stage = (TutorialStage)payload.TutorialStage;
            _stageTimer = payload.StageTimer;
            _quietAfterDialogTimer = payload.QuietAfterDialogTimer;
            _flightDistance = payload.FlightDistance;
            _hasTouchedInFlightCheck = payload.HasTouchedInFlightCheck;
            _flightPromptShown = payload.FlightPromptShown;
            _saidDiverWarning = payload.SaidDiverWarning;
            _wave1Reinforced = payload.Wave1Reinforced;
            _wave2Reinforced = payload.Wave2Reinforced;
            _empHitApplied = payload.EmpHitApplied;
            BossOverchargeProgress = payload.BossOverchargeProgress;
            HyperjumpProgress = payload.HyperjumpProgress;
            _hasLastPos = false;
            _isDialogTyping = false;

            CurrentDialogKey = payload.CurrentDialogKey ?? string.Empty;
            CurrentDialogMood = (SlideMood)payload.CurrentDialogMood;
            DialogVisibleTimer = payload.DialogVisibleTimer;
            HighlightHealthBar = payload.HighlightHealthBar;
            HighlightShieldBar = payload.HighlightShieldBar;
            HighlightPauseButton = payload.HighlightPauseButton;

            var p = payload.Player;
            player.MaxHp = p.MaxHp > 0 ? p.MaxHp : player.MaxHp;
            player.Hp = Math.Max(1, Math.Min(player.MaxHp, p.Hp));
            player.MaxShield = p.MaxShield >= 0 ? p.MaxShield : player.MaxShield;
            player.Shield = Math.Max(0, Math.Min(player.MaxShield, p.Shield));
            player.IsAlive = true;
            player.TimeSinceLastHit = p.TimeSinceLastHit;
            player.InvulnTimer = 0;
            player.ShieldHitTimer = 0;
            player.HullHitTimer = 0;
            player.WeaponsEnabled = p.WeaponsEnabled;
            player.WeaponsFried = p.WeaponsFried;
            player.ShieldsFried = p.ShieldsFried;
            player.SetPosition(p.X, p.Y, 0, GameConfig.VirtualWidth, GameConfig.PlayerMinY, GameConfig.VirtualHeight > 0 ? GameConfig.VirtualHeight : 640);

            if (payload.Enemies != null)
            {
                for (int i = 0; i < payload.Enemies.Count; i++)
                {
                    var enemy = GameDraftSerializer.FromDto(payload.Enemies[i]);
                    if (enemy != null)
                    {
                        World.AddEnemy(enemy);
                    }
                }
            }

            if (payload.Bullets != null)
            {
                for (int i = 0; i < payload.Bullets.Count; i++)
                {
                    var b = payload.Bullets[i];
                    World.AddBullet(new Bullet(b.X, b.Y, b.Width, b.Height, b.VelocityY, b.IsFromPlayer, b.VelocityX, b.Damage, (BulletKind)b.Kind));
                }
            }

            if (!string.IsNullOrEmpty(CurrentDialogKey) && DialogVisibleTimer > 0)
            {
                OnDialogChanged?.Invoke(CurrentDialogKey, CurrentDialogMood);
            }
        }
    }
}
