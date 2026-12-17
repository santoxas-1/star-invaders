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
        private readonly TutorialWaveSpawner _waveSpawner = new TutorialWaveSpawner();
        private readonly TutorialBossCoordinator _bossCoordinator = new TutorialBossCoordinator();
        private readonly TutorialCheckpointSeeder _checkpointSeeder = new TutorialCheckpointSeeder();
        private readonly TutorialDraftMapper _draftMapper = new TutorialDraftMapper();

        public BattleWorld World { get; } = new BattleWorld();
        public ArcadeWaveDirector ArcadeDirector { get; } = new ArcadeWaveDirector();
        public SectorExpeditionDirector Expedition { get; }
        public RunWallet Wallet { get; }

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

        public TutorialDirector(RunWallet wallet = null)
        {
            Wallet = wallet ?? new RunWallet();
            World.Wallet = Wallet;
            Expedition = new SectorExpeditionDirector(Wallet);
            World.OnPlayerDestroyed += () => OnPlayerDestroyed?.Invoke();
            World.OnDiverTelegraphing += HandleDiverTelegraphing;
            World.OnPlayerHullDamaged += () => Expedition.NotifyHullDamaged();
            World.OnLootCollected += amount => Wallet.Add(amount);
        }

        public BossEnemyBase ActiveBoss
        {
            get
            {
                for (int i = 0; i < World.Enemies.Count; i++)
                {
                    if (World.Enemies[i].IsAlive && World.Enemies[i] is BossEnemyBase boss)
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
            World.IsEndlessAiEnabled = !isTutorial;
            World.IsLootEnabled = !isTutorial;
            World.CurrentWaveNumber = 0;
            ArcadeDirector.Reset();
            Wallet.ResetForNewRun();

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
                Expedition.Disable();
                Stage = TutorialStage.FlightCheck;
            }
            else
            {
                Stage = TutorialStage.ArcadeEndless;
                Expedition.StartNewRun(World, ArcadeDirector, player, spawnFirstWave: !deferArcadeStart);
                _stageTimer = 0;
            }
        }

        // Запуск заданной волны бесконечного режима с выбранным seed и формацией (DEV-режим)
        public void StartEndlessWaveForDebug(Player player, int waveNumber, ulong seed, WaveFormationType? forcedFormation = null)
        {
            Reset(player, isTutorial: false, deferArcadeStart: true);
            Expedition.Disable();
            World.SetSeed(seed);
            ArcadeDirector.SetWaveNumber(Math.Max(0, waveNumber - 1));
            ArcadeDirector.ForcedFormation = forcedFormation;
            ArcadeDirector.SpawnNextWave(World);
            ArcadeDirector.ForcedFormation = null;
            World.IsEndlessAiEnabled = true;
            World.CurrentWaveNumber = ArcadeDirector.WaveNumber;
            _stageTimer = 0;
        }

        // Открытие Галактической карты на выбранном слое/круге (DEV-режим)
        public void StartDebugSectorMapAtLayer(Player player, int targetLayer, int loopIndex = 0, ulong? seed = null)
        {
            Reset(player, isTutorial: false, deferArcadeStart: true);
            Expedition.DebugOpenMapAtLayer(World, ArcadeDirector, player, targetLayer, loopIndex, seed);
            _stageTimer = 0;
        }

        // Быстрый переход к бою с боссом выбранного слоя Галактической карты (DEV-режим)
        public void StartDebugSectorBoss(Player player, int bossLayer, int loopIndex = 0, ulong? seed = null)
        {
            Reset(player, isTutorial: false, deferArcadeStart: true);
            Expedition.DebugJumpToBossLayer(World, ArcadeDirector, player, bossLayer, loopIndex, seed);
            _stageTimer = 0;
        }

        // Переключает сценарий на выбранный чекпоинт обучения из меню разработчика
        public void DebugJumpTo(DebugMoment moment, Player player) =>
            _checkpointSeeder.Apply(this, moment, player, _waveSpawner, _bossCoordinator, Timings, EnemiesCfg);

        internal void SetStage(TutorialStage stage) => Stage = stage;

        internal void TriggerDialog(string key, SlideMood mood, double duration) => SetDialog(key, mood, duration);

        internal void SetHudHighlights(bool health, bool shield, bool pause)
        {
            HighlightHealthBar = health;
            HighlightShieldBar = shield;
            HighlightPauseButton = pause;
        }

        internal void SetBossSequenceProgress(bool empHitApplied, double overchargeProgress, double hyperjumpProgress)
        {
            _empHitApplied = empHitApplied;
            BossOverchargeProgress = overchargeProgress;
            HyperjumpProgress = hyperjumpProgress;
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

            double simDt = World.StepRealTime(dt);
            World.StepTimers(simDt);
            if (!IsTutorial && (!Expedition.IsActive || Expedition.Phase == ExpeditionPhase.Combat || Expedition.Phase == ExpeditionPhase.SectorClearPause))
            {
                ArcadeDirector.StepBanner(dt);
            }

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

            bool expeditionInCombat = !Expedition.IsActive || Expedition.Phase == ExpeditionPhase.Combat;
            if (!isArriving && expeditionInCombat)
            {
                player.UpdateVitals(simDt);
                World.UpdatePlayerShooting(simDt, player, isTouching, IsTutorial || GameConfig.UseVanguardInEndlessForTests);
            }

            UpdateStageFlow(simDt, player, isArriving);
            if (expeditionInCombat)
            {
                World.UpdateCombat(simDt, player);
            }
            else if (!IsTutorial && Expedition.IsActive && Expedition.Phase == ExpeditionPhase.SectorClearPause)
            {
                // Во время короткой паузы зачистки сектора доигрывают взрывы и пули игрока, без спавна новых угроз
                World.UpdateCombat(simDt, player);
            }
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
                        SetHudHighlights(false, true, false);
                        Stage = TutorialStage.HudExplainShield;
                        _stageTimer = 0;
                        SetDialog("Tut_Step1_ExplainShield", SlideMood.Prototype, Timings.HudExplainHoldSeconds);
                    }
                    break;

                case TutorialStage.HudExplainShield:
                    if (IsDialogAndGapFinished())
                    {
                        SetHudHighlights(false, false, true);
                        Stage = TutorialStage.HudExplainSettings;
                        _stageTimer = 0;
                        SetDialog("Tut_Step1_ExplainSettings", SlideMood.Prototype, Timings.HudExplainHoldSeconds);
                    }
                    break;

                case TutorialStage.HudExplainSettings:
                    if (IsDialogAndGapFinished())
                    {
                        SetHudHighlights(false, false, false);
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
                        _waveSpawner.SpawnInitialAsteroids(World, EnemiesCfg);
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
                        _waveSpawner.SpawnWave1Scouts(World, EnemiesCfg);
                        SetDialog("Tut_Step2_Spawn", SlideMood.Alert, DialogHoldSeconds);
                    }
                    break;

                case TutorialStage.Wave1Scouts:
                    if (!_wave1Reinforced && _waveSpawner.IsInitialGroupCleared(World, Wave1InitialCount, ReinforcementKilledRatio))
                    {
                        _wave1Reinforced = true;
                        _waveSpawner.SpawnWave1Reinforcement(World, EnemiesCfg);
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
                        _waveSpawner.SpawnWave2Divers(World, EnemiesCfg);
                        SetDialog("Tut_Step2_Wave2", SlideMood.Irritated, DialogHoldSeconds);
                    }
                    break;

                case TutorialStage.Wave2Divers:
                    if (!_wave2Reinforced && _waveSpawner.IsInitialGroupCleared(World, Wave2InitialCount, ReinforcementKilledRatio))
                    {
                        _wave2Reinforced = true;
                        _waveSpawner.SpawnWave2Reinforcement(World, EnemiesCfg);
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
                        _waveSpawner.SpawnTutorialBoss(World, EnemiesCfg);
                        SetDialog("Tut_Step3_BossSpawn", SlideMood.Alert, DialogHoldSeconds);
                    }
                    break;

                case TutorialStage.BossFight:
                    if (_bossCoordinator.CheckBossStageTransition(
                            World,
                            EnemiesCfg,
                            () => SetDialog("Tut_Step3_BossPhase2", SlideMood.Alert, DialogHoldSeconds),
                            out bool enteredPhase3) && enteredPhase3)
                    {
                        BossOverchargeProgress = 0;
                        _empHitApplied = false;
                        Stage = TutorialStage.BossOvercharge;
                        _stageTimer = 0;
                        SetDialog("Tut_Step3_BossCoreCharge", SlideMood.Alert, Timings.BossCoreChargeSeconds);
                    }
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
                    if (Expedition.IsActive)
                    {
                        Expedition.StepCombat(dt, World, ArcadeDirector, player);
                    }
                    else
                    {
                        ArcadeDirector.TrySpawnSecondEchelon(World);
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
                SetHudHighlights(true, false, false);
                SetDialog("Tut_Step1_ExplainHealth", SlideMood.Prototype, Timings.HudExplainHoldSeconds);
            }
        }

        private void UpdateBossOverchargeStage(Player player)
        {
            var boss = _bossCoordinator.GetActiveBoss(World);
            if (boss == null) return;

            double chargeDuration = Math.Max(0.1, Timings.BossCoreChargeSeconds);
            if (!_empHitApplied)
            {
                BossOverchargeProgress = Math.Min(1.0, _stageTimer / chargeDuration);
                if (_stageTimer >= chargeDuration && !_isDialogTyping)
                {
                    _empHitApplied = true;
                    BossOverchargeProgress = 0;
                    _bossCoordinator.ApplyEmpState(World, player, boss, true, Timings, EnemiesCfg);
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

        // Экспорт полного состояния боя для автосохранения черновика GameDraft
        public GameDraftPayload ExportDraftPayload(Player player)
        {
            var state = new TutorialDraftState
            {
                StageTimer = _stageTimer,
                QuietAfterDialogTimer = _quietAfterDialogTimer,
                FlightDistance = _flightDistance,
                HasTouchedInFlightCheck = _hasTouchedInFlightCheck,
                FlightPromptShown = _flightPromptShown,
                SaidDiverWarning = _saidDiverWarning,
                Wave1Reinforced = _wave1Reinforced,
                Wave2Reinforced = _wave2Reinforced,
                EmpHitApplied = _empHitApplied
            };
            return _draftMapper.Export(this, player, state);
        }

        // Восстановление состояния боя из сохранённого черновика GameDraft
        public void RestoreDraftPayload(GameDraftPayload payload, Player player)
        {
            if (payload == null || payload.Player == null || player == null) return;

            IsTutorial = payload.IsTutorial;
            Stage = (TutorialStage)payload.TutorialStage;
            var state = _draftMapper.Restore(this, payload, player);

            _stageTimer = state.StageTimer;
            _quietAfterDialogTimer = state.QuietAfterDialogTimer;
            _flightDistance = state.FlightDistance;
            _hasTouchedInFlightCheck = state.HasTouchedInFlightCheck;
            _flightPromptShown = state.FlightPromptShown;
            _saidDiverWarning = state.SaidDiverWarning;
            _wave1Reinforced = state.Wave1Reinforced;
            _wave2Reinforced = state.Wave2Reinforced;
            _empHitApplied = state.EmpHitApplied;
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

            if (!string.IsNullOrEmpty(CurrentDialogKey) && DialogVisibleTimer > 0)
            {
                OnDialogChanged?.Invoke(CurrentDialogKey, CurrentDialogMood);
            }
        }
    }
}
