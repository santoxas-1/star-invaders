using System;
using SpaceInvaders.Models;
using SpaceInvaders.Models.Enemies;

namespace SpaceInvaders.Services
{
    // Координатор тактического ИИ: 4-ступенчатая прогрессия, автономный рой Разведчиков и слоты пикировщиков
    public sealed class EnemyAiCoordinator
    {
        // Константы пикировщиков (DiverEnemy — полностью независимы от роя Разведчиков)
        public const double DiverTelegraphStaggerSeconds = 0.55;
        public const double DiverLeadLockRemainingSeconds = 0.35;

        // Базовые параметры Разведчиков
        public const double ScoutPreFireSeconds = 0.20;
        public const double MaxScoutAimDegrees = 18.0;
        public const double ScoutSwayAmplitudePx = 9.0;
        public const double ScoutDescentDelaySeconds = 12.0;
        public const double ScoutDescentSpeedPerSecond = 3.5;
        public const double MaxScoutDescentOffsetY = 34.0;
        public const double ScoutMaxSafeBottomY = 285.0;
        public const double ScoutShotWindowSeconds = 0.12;
        public const double ScoutDefaultEntryDurationSeconds = 1.15;
        public const double ScoutMaxBankDegrees = 22.0;

        // Командир звена («хрупкий офицер») и двухфазное замешательство
        public const double LeaderChanceWave3To4 = 0.55;
        public const double LeaderChanceWave5To7 = 0.75;
        public const double LeaderChanceWave8Plus = 0.90;
        public const double ScoutDisruptSeconds = 3.00;
        public const double ScoutDisruptSilenceSeconds = 1.00;
        public const double ScoutDisruptCooldownMultiplier = 1.25;
        public const double ScoutLeaderBackgroundCooldownMultiplier = 1.15;
        public const double LeaderFireWaveIntervalW3To4 = 3.60;
        public const double LeaderFireWaveIntervalW5To7 = 3.20;
        public const double LeaderFireWaveIntervalW8Plus = 2.80;
        public const double LeaderFireWaveStepSeconds = 0.24;

        // Перестроения строя по событиям (1–2 раза за волну при живом Командире и >= 4 патрулирующих дронах)
        public const int ScoutReformMinPatrolScouts = 4;
        public const int ScoutReformMaxPerWave = 2;
        public const double ScoutReformFirstTimeSeconds = 9.50;
        public const double ScoutReformSecondTimeSeconds = 20.00;
        public const double ScoutReformMinGapSeconds = 9.50;
        public const double ScoutReformTelegraphSeconds = 0.35;
        public const double ScoutReformFlightSeconds = 1.50;
        public const double ScoutReformNoFireSeconds = 0.50;

        // Единый планировщик 3 видов фланговых вылазок-облётов (автономен от Командира, Y <= 278)
        public const double ScoutMaxSwoopBottomY = 278.0;
        public const double ScoutSwoopWindupSeconds = 0.25;
        public const double ScoutSingleArcDurationSeconds = 2.55;
        public const double ScoutPairedPincerDurationSeconds = 2.75;
        public const double ScoutFigureEightDurationSeconds = 4.30;
        public const double ScoutSwoopDurationSeconds = ScoutSingleArcDurationSeconds;
        public const int ScoutMinAliveForSwoop = 3;
        public const double PairedPincerMinFlankGapPx = 150.0;
        public const double PairedPincerHalfCorridorPx = 43.0; // 86 px между центрами пуль = 80 px чистого просвета (>= 76 px)
        public const double PairedPincerCorridorEdgeMarginPx = 96.0;

        // Веса случайного выбора вылазок по ступеням волн (через BattleWorld.Rng)
        public const int SwoopWeightSingleArcW3To4 = 65;
        public const int SwoopWeightPairedPincerW3To4 = 20;
        public const int SwoopWeightFigureEightW3To4 = 15;

        public const int SwoopWeightSingleArcW5To7 = 40;
        public const int SwoopWeightPairedPincerW5To7 = 35;
        public const int SwoopWeightFigureEightW5To7 = 25;

        public const int SwoopWeightSingleArcW8Plus = 30;
        public const int SwoopWeightPairedPincerW8Plus = 35;
        public const int SwoopWeightFigureEightW8Plus = 35;

        // Паузы между завершением предыдущей вылазки и стартом следующей
        public const double SwoopPauseMinW3To4 = 3.80;
        public const double SwoopPauseMaxW3To4 = 4.80;
        public const double SwoopPauseMinW5To7 = 3.00;
        public const double SwoopPauseMaxW5To7 = 3.80;
        public const double SwoopPauseMinW8Plus = 2.40;
        public const double SwoopPauseMaxW8Plus = 3.20;
        public const double InitialSwoopPauseSeconds = 2.20;

        private const int ScratchCapacity = 32;
        private static readonly double[] ReturnSlotCandidateCenters = { 52.0, 102.0, 152.0, 208.0, 258.0, 308.0 };
        private static readonly double[] ReturnSlotCandidateYs = { 114.0, 158.0, 202.0 };

        // Предаллоцированные буферы (0 аллокаций в кадре)
        private readonly ScoutEnemy[] _scratchScouts = new ScoutEnemy[ScratchCapacity];
        private readonly double[] _scratchSlotX = new double[ScratchCapacity];
        private readonly double[] _scratchSlotY = new double[ScratchCapacity];
        private readonly double[] _scratchMetric = new double[ScratchCapacity];
        private readonly bool[] _scratchScoutAssigned = new bool[ScratchCapacity];
        private readonly bool[] _scratchSlotUsed = new bool[ScratchCapacity];

        private double _timeSinceLastDiverTelegraph = DiverTelegraphStaggerSeconds;
        private double _scoutShotWindowTimer;
        private int _scoutShotsInWindow;
        private bool _hadActiveSwoop;

        public double SquadSwayPhase { get; private set; }
        public double SquadPatrolElapsed { get; private set; }
        public int InitialWaveScoutCount { get; set; }

        // Состояние Командира и слаженного ритма волны
        public bool WaveHasLeader { get; private set; }
        public double LeaderDisruptRemaining { get; private set; }
        public double WaveFireSequencePhase { get; private set; }

        // Состояние перестроений строя
        public WaveFormationType CurrentFormation { get; private set; } = WaveFormationType.Line;
        public bool IsReforming { get; private set; }
        public double ReformTimer { get; private set; }
        public double ReformTelegraphTimer { get; private set; }
        public int ReformUsedCount { get; private set; }
        public WaveFormationType ReformTargetFormation { get; private set; } = WaveFormationType.Line;
        public bool PendingReinforcementReform { get; private set; }
        public double LastReformCompletedElapsed { get; private set; } = -100.0;

        // Состояние единого планировщика вылазок
        public double SwoopPauseRemaining { get; set; } = InitialSwoopPauseSeconds;
        public ScoutSwoopKind LastSwoopKind { get; private set; } = ScoutSwoopKind.None;
        public int NextSwoopPairId { get; private set; } = 1;

        public void Reset()
        {
            _timeSinceLastDiverTelegraph = DiverTelegraphStaggerSeconds;
            _scoutShotWindowTimer = 0.0;
            _scoutShotsInWindow = 0;
            LastReformCompletedElapsed = -100.0;
            _hadActiveSwoop = false;

            SquadSwayPhase = 0.0;
            SquadPatrolElapsed = 0.0;
            InitialWaveScoutCount = 0;

            WaveHasLeader = false;
            LeaderDisruptRemaining = 0.0;
            WaveFireSequencePhase = 0.0;

            CurrentFormation = WaveFormationType.Line;
            IsReforming = false;
            ReformTimer = 0.0;
            ReformTelegraphTimer = 0.0;
            ReformUsedCount = 0;
            ReformTargetFormation = WaveFormationType.Line;
            PendingReinforcementReform = false;

            SwoopPauseRemaining = InitialSwoopPauseSeconds;
            LastSwoopKind = ScoutSwoopKind.None;
            NextSwoopPairId = 1;
        }

        public void OnWaveStarted(int scoutCount)
        {
            OnWaveStarted(scoutCount, waveNumber: 0, formation: WaveFormationType.Line, waveHasLeader: false, rng: null);
        }

        public void OnWaveStarted(int scoutCount, int waveNumber, WaveFormationType formation, bool waveHasLeader, DeterministicRng rng = null)
        {
            Reset();
            InitialWaveScoutCount = scoutCount > 0 ? scoutCount : 0;
            CurrentFormation = formation;
            ReformTargetFormation = formation;
            WaveHasLeader = waveNumber >= 3 && waveHasLeader;

            if (waveNumber >= 3)
            {
                double rand = rng != null ? rng.NextDouble() : 0.35;
                SwoopPauseRemaining = 1.9 + rand * 0.9;
            }
            else
            {
                SwoopPauseRemaining = InitialSwoopPauseSeconds;
            }
        }

        public void RestoreState(
            double squadSwayPhase,
            double squadPatrolElapsed,
            int initialWaveScoutCount,
            bool waveHasLeader = false,
            double leaderDisruptRemaining = 0.0,
            double waveFireSequencePhase = 0.0,
            WaveFormationType currentFormation = WaveFormationType.Line,
            bool isReforming = false,
            double reformTimer = 0.0,
            double reformTelegraphTimer = 0.0,
            int reformUsedCount = 0,
            WaveFormationType reformTargetFormation = WaveFormationType.Line,
            bool pendingReinforcementReform = false,
            double swoopPauseRemaining = InitialSwoopPauseSeconds,
            ScoutSwoopKind lastSwoopKind = ScoutSwoopKind.None,
            int nextSwoopPairId = 1,
            double lastReformCompletedElapsed = -100.0)
        {
            SquadSwayPhase = squadSwayPhase >= 0 ? squadSwayPhase : 0.0;
            SquadPatrolElapsed = squadPatrolElapsed >= 0 ? squadPatrolElapsed : 0.0;
            InitialWaveScoutCount = initialWaveScoutCount > 0 ? initialWaveScoutCount : 0;

            WaveHasLeader = waveHasLeader;
            LeaderDisruptRemaining = leaderDisruptRemaining > 0 ? leaderDisruptRemaining : 0.0;
            WaveFireSequencePhase = waveFireSequencePhase >= 0 ? waveFireSequencePhase : 0.0;

            CurrentFormation = Enum.IsDefined(typeof(WaveFormationType), currentFormation)
                ? currentFormation
                : WaveFormationType.Line;
            IsReforming = isReforming;
            ReformTimer = reformTimer > 0 ? reformTimer : 0.0;
            ReformTelegraphTimer = reformTelegraphTimer > 0 ? reformTelegraphTimer : 0.0;
            ReformUsedCount = reformUsedCount > 0 ? reformUsedCount : 0;
            ReformTargetFormation = Enum.IsDefined(typeof(WaveFormationType), reformTargetFormation)
                ? reformTargetFormation
                : CurrentFormation;
            PendingReinforcementReform = pendingReinforcementReform;
            LastReformCompletedElapsed = lastReformCompletedElapsed;

            SwoopPauseRemaining = swoopPauseRemaining >= 0 ? swoopPauseRemaining : InitialSwoopPauseSeconds;
            LastSwoopKind = Enum.IsDefined(typeof(ScoutSwoopKind), lastSwoopKind)
                ? lastSwoopKind
                : ScoutSwoopKind.None;
            NextSwoopPairId = nextSwoopPairId > 0 ? nextSwoopPairId : 1;
            _hadActiveSwoop = false;
        }

        public void NotifyReinforcementSpawned()
        {
            if (WaveHasLeader && ReformUsedCount < ScoutReformMaxPerWave)
            {
                PendingReinforcementReform = true;
            }
        }

        public void OnSquadLeaderKilled(ScoutEnemy leader, BattleWorld world)
        {
            if (leader == null || world == null)
            {
                return;
            }

            WaveHasLeader = false;
            LeaderDisruptRemaining = ScoutDisruptSeconds;
            PendingReinforcementReform = false;

            if (IsReforming)
            {
                CancelActiveReformSafely(world);
            }

            double leaderCenterX = leader.X + leader.Width * 0.5;
            for (int i = 0; i < world.Enemies.Count; i++)
            {
                if (!(world.Enemies[i] is ScoutEnemy wingman) ||
                    !wingman.IsAlive ||
                    wingman == leader ||
                    wingman.IsSquadLeader)
                {
                    continue;
                }

                // Критическое правило: активная вылазка-облёт НЕ прерывается гибелью Командира
                if (wingman.IsSwooping || wingman.BehaviorState != EnemyBehaviorState.Patrol)
                {
                    continue;
                }

                // Совместимость со звеньями: при SquadId > 0 сбиваются ведомые того же звена (в новой системе вся волна = SquadId 1)
                if (leader.SquadId > 0 && wingman.SquadId > 0 && wingman.SquadId != leader.SquadId)
                {
                    continue;
                }

                double rand = world.Rng != null ? world.Rng.NextDouble() : 0.25;
                wingman.TriggerLeaderDisruption(leaderCenterX, rand);
            }
        }

        public void Step(double dt, BattleWorld world = null)
        {
            if (dt <= 0)
            {
                return;
            }

            _timeSinceLastDiverTelegraph += dt;
            SquadSwayPhase += dt * 1.45;

            if (_scoutShotWindowTimer > 0)
            {
                _scoutShotWindowTimer = Math.Max(0.0, _scoutShotWindowTimer - dt);
                if (_scoutShotWindowTimer <= 0.0)
                {
                    _scoutShotsInWindow = 0;
                }
            }

            if (LeaderDisruptRemaining > 0)
            {
                LeaderDisruptRemaining = Math.Max(0.0, LeaderDisruptRemaining - dt);
            }

            if (world == null)
            {
                SquadPatrolElapsed += dt;
                return;
            }

            if (HasPatrollingScout(world))
            {
                SquadPatrolElapsed += dt;
            }

            if (!world.IsEndlessAiEnabled || world.CurrentWaveNumber < 3)
            {
                return;
            }

            if (WaveHasLeader && !HasAliveLeader(world))
            {
                WaveHasLeader = false;
                PendingReinforcementReform = false;
                if (IsReforming)
                {
                    CancelActiveReformSafely(world);
                }
            }

            CountScoutStates(world, out int aliveScouts, out int patrolScouts, out int activeSwoopers, out bool anyEntering, out bool hasHeavySwoop);

            // Отслеживаем завершение вылазки для отсчёта честной паузы до следующей
            if (activeSwoopers > 0)
            {
                _hadActiveSwoop = true;
            }
            else if (_hadActiveSwoop)
            {
                _hadActiveSwoop = false;
                SwoopPauseRemaining = RollNextSwoopPause(world.CurrentWaveNumber, world.Rng);
            }

            // 1. Сопровождаем или запускаем перестроение строя (только при живом Командире и без активной вылазки)
            StepFormationReform(dt, world, patrolScouts, activeSwoopers, anyEntering);

            // 2. Согласованный ритм стрельбы строя (только при живом Командире, не во время перестроения/замешательства)
            StepLeaderFireRhythm(dt, world, hasHeavySwoop);

            // 3. Единый планировщик фланговых вылазок (не зависит от Командира, не перекрывается с перестроением)
            if (activeSwoopers == 0 && !IsReforming)
            {
                if (SwoopPauseRemaining > 0)
                {
                    SwoopPauseRemaining = Math.Max(0.0, SwoopPauseRemaining - dt);
                }

                if (SwoopPauseRemaining <= 0.0 && aliveScouts >= ScoutMinAliveForSwoop)
                {
                    TryLaunchNextSwoop(world);
                }
            }
        }

        // 4 ступени сложности поведения: волны 1–2, 3–4, 5–7 и 8+
        public static int GetAiTier(int waveNumber)
        {
            if (waveNumber >= 8) return 4;
            if (waveNumber >= 5) return 3;
            if (waveNumber >= 3) return 2;
            return 1;
        }

        public static double GetLeaderSpawnChance(int waveNumber)
        {
            if (waveNumber < 3) return 0.0;
            if (waveNumber <= 4) return LeaderChanceWave3To4;
            if (waveNumber <= 7) return LeaderChanceWave5To7;
            return LeaderChanceWave8Plus;
        }

        public static void GetSwoopWeights(int waveNumber, out int singleWeight, out int pincerWeight, out int figureEightWeight)
        {
            if (waveNumber < 3)
            {
                singleWeight = 0;
                pincerWeight = 0;
                figureEightWeight = 0;
                return;
            }

            if (waveNumber <= 4)
            {
                singleWeight = SwoopWeightSingleArcW3To4;
                pincerWeight = SwoopWeightPairedPincerW3To4;
                figureEightWeight = SwoopWeightFigureEightW3To4;
                return;
            }

            if (waveNumber <= 7)
            {
                singleWeight = SwoopWeightSingleArcW5To7;
                pincerWeight = SwoopWeightPairedPincerW5To7;
                figureEightWeight = SwoopWeightFigureEightW5To7;
                return;
            }

            singleWeight = SwoopWeightSingleArcW8Plus;
            pincerWeight = SwoopWeightPairedPincerW8Plus;
            figureEightWeight = SwoopWeightFigureEightW8Plus;
        }

        public static void GetSwoopPauseRange(int waveNumber, out double minPause, out double maxPause)
        {
            if (waveNumber <= 4)
            {
                minPause = SwoopPauseMinW3To4;
                maxPause = SwoopPauseMaxW3To4;
                return;
            }

            if (waveNumber <= 7)
            {
                minPause = SwoopPauseMinW5To7;
                maxPause = SwoopPauseMaxW5To7;
                return;
            }

            minPause = SwoopPauseMinW8Plus;
            maxPause = SwoopPauseMaxW8Plus;
        }

        public static int GetMaxConcurrentDivers(int tier)
        {
            if (tier >= 4) return 3;
            if (tier == 3) return 2;
            return 1;
        }

        public static double GetScoutAimDegrees(int tier, bool lastStand = false)
        {
            double baseDeg;
            if (tier >= 4) baseDeg = 17.0;
            else if (tier == 3) baseDeg = 14.0;
            else if (tier == 2) baseDeg = 10.0;
            else baseDeg = 0.0;

            return Math.Min(MaxScoutAimDegrees, baseDeg);
        }

        public static double ComputeScoutAimDegrees(ScoutEnemy shooter, Player player, int tier)
        {
            if (shooter == null || player == null || !player.IsAlive)
            {
                return 0.0;
            }

            double maxDeg = GetScoutAimDegrees(tier);
            if (maxDeg <= 0.0)
            {
                return 0.0;
            }

            double dx = (player.X + player.Width * 0.5) - (shooter.X + shooter.Width * 0.5);
            double dy = Math.Max(40.0, (player.Y + player.Height * 0.5) - (shooter.Y + shooter.Height));
            double rawDeg = Math.Atan2(dx, dy) * (180.0 / Math.PI);
            return Clamp(rawDeg, -maxDeg, maxDeg);
        }

        // Расчёт угла выстрела в парных «клещах» с гарантией безопасного коридора >= 76 px (86 px между центрами пуль)
        public static double ComputePairedPincerAimDegrees(ScoutEnemy shooter, Player player, int tier)
        {
            if (shooter == null || player == null || !player.IsAlive)
            {
                return 0.0;
            }

            double maxDeg = GetScoutAimDegrees(tier);
            if (maxDeg <= 0.0)
            {
                return 0.0;
            }

            double playerCx = player.X + player.Width * 0.5;
            double corridorCenter = Clamp(playerCx, PairedPincerCorridorEdgeMarginPx, GameConfig.VirtualWidth - PairedPincerCorridorEdgeMarginPx);
            double leftLimit = corridorCenter - PairedPincerHalfCorridorPx;
            double rightLimit = corridorCenter + PairedPincerHalfCorridorPx;

            double muzzleX = shooter.X + shooter.Width * 0.5;
            double muzzleY = shooter.Y + shooter.Height;
            // Во время PreFire дрон продолжает смещаться по дуге «клещей» — предсказываем точку вылета для точного разворота носа
            if (shooter.PreFireTimer > 0 && shooter.SwoopDuration > ScoutSwoopWindupSeconds + 0.1)
            {
                double flightDuration = shooter.SwoopDuration - ScoutSwoopWindupSeconds;
                double uNow = Clamp((shooter.SwoopTimer - ScoutSwoopWindupSeconds) / flightDuration, 0.0, 1.0);
                double uFire = Clamp(uNow + shooter.PreFireTimer / flightDuration, 0.0, 1.0);
                double sFire = uFire * uFire * (3.0 - 2.0 * uFire);
                double retX = shooter.ReturnHomeX > 0 ? shooter.ReturnHomeX : shooter.HomeX;
                double predictedX = BattleWorld.ClampX(shooter.SwoopStartX + (retX - shooter.SwoopStartX) * sFire, shooter.Width, 20);
                muzzleX = predictedX + shooter.Width * 0.5;
            }
            double dy = Math.Max(60.0, (player.Y + player.Height * 0.5) - muzzleY);

            double targetX = shooter.SwoopSide > 0
                ? Math.Min(playerCx, leftLimit)
                : Math.Max(playerCx, rightLimit);

            double rawDeg = Math.Atan2(targetX - muzzleX, dy) * (180.0 / Math.PI);
            return Clamp(rawDeg, -maxDeg, maxDeg);
        }

        public static double GetDiverLeadFactor(int tier)
        {
            if (tier >= 4) return 0.65;
            if (tier == 3) return 0.55;
            if (tier == 2) return 0.35;
            return 0.0;
        }

        // Ускорение последних врагов отключено: игрок спокойно добивает волну
        public bool IsLastStand(BattleWorld world) => false;

        public static bool IsPlayerEdgeCamping(Player player)
        {
            if (player == null)
            {
                return false;
            }

            double playerCx = player.X + player.Width * 0.5;
            return playerCx < 82.0 || playerCx > GameConfig.VirtualWidth - 82.0;
        }

        public double GetScoutDescentOffset(bool aiActive)
        {
            if (!aiActive || SquadPatrolElapsed <= ScoutDescentDelaySeconds)
            {
                return 0.0;
            }

            return Math.Min(MaxScoutDescentOffsetY, (SquadPatrolElapsed - ScoutDescentDelaySeconds) * ScoutDescentSpeedPerSecond);
        }

        // Сжатие строя отключено, чтобы выжившие разведчики не стакались друг в друге
        public double GetScoutCenterRebalanceFactor(BattleWorld world, bool aiActive) => 1.0;

        // Ограничивает одновременный старт залпов разведчиков, чтобы на экране оставались просветы
        public bool TryReserveScoutShotWindow(int tier)
        {
            int maxInWindow = tier >= 3 ? 3 : 2;
            if (_scoutShotWindowTimer <= 0.0)
            {
                _scoutShotWindowTimer = ScoutShotWindowSeconds;
                _scoutShotsInWindow = 0;
            }

            if (_scoutShotsInWindow >= maxInWindow)
            {
                return false;
            }

            _scoutShotsInWindow++;
            return true;
        }

        // Принудительный или плановый запуск перестроения формации (доступно также для юнит-тестов)
        public bool TryStartFormationReform(BattleWorld world, WaveFormationType? forcedNextFormation = null)
        {
            if (world == null ||
                !world.IsEndlessAiEnabled ||
                world.CurrentWaveNumber < 3 ||
                !WaveHasLeader ||
                LeaderDisruptRemaining > 0 ||
                IsReforming ||
                ReformUsedCount >= ScoutReformMaxPerWave)
            {
                return false;
            }

            int patrolCount = 0;
            ScoutEnemy leader = null;
            for (int i = 0; i < world.Enemies.Count; i++)
            {
                if (!(world.Enemies[i] is ScoutEnemy scout) || !scout.IsAlive)
                {
                    continue;
                }

                if (scout.IsSwooping)
                {
                    return false;
                }

                if (scout.BehaviorState != EnemyBehaviorState.Patrol || scout.DisruptTimer > 0)
                {
                    continue;
                }

                if (patrolCount < ScratchCapacity)
                {
                    _scratchScouts[patrolCount++] = scout;
                    if (scout.IsSquadLeader)
                    {
                        leader = scout;
                    }
                }
            }

            if (patrolCount < ScoutReformMinPatrolScouts || leader == null)
            {
                return false;
            }

            WaveFormationType nextFormation = forcedNextFormation.HasValue && forcedNextFormation.Value != CurrentFormation
                ? forcedNextFormation.Value
                : PickNextFormation(world.Rng, patrolCount);

            double scoutWidth = _scratchScouts[0].Width;
            for (int s = 0; s < patrolCount; s++)
            {
                ArcadeWaveDirector.GetScoutSlot(nextFormation, s, patrolCount, out double cx, out double ty, out _);
                cx = ArcadeWaveDirector.ClampCenterX(cx);
                ty = ArcadeWaveDirector.ClampTargetY(ty);
                _scratchSlotX[s] = cx - scoutWidth * 0.5;
                _scratchSlotY[s] = ty;
                _scratchSlotUsed[s] = false;
                _scratchScoutAssigned[s] = false;
            }

            // Командир приоритетно занимает верхне-центральный слот новой фигуры, чтобы его роль в тылу оставалась читаемой
            int leaderIndex = -1;
            for (int i = 0; i < patrolCount; i++)
            {
                if (_scratchScouts[i] == leader)
                {
                    leaderIndex = i;
                    break;
                }
            }

            if (leaderIndex >= 0)
            {
                int bestLeaderSlot = 0;
                double bestLeaderScore = double.MaxValue;
                for (int s = 0; s < patrolCount; s++)
                {
                    double slotCx = _scratchSlotX[s] + scoutWidth * 0.5;
                    double score = Math.Abs(slotCx - GameConfig.VirtualWidth * 0.5) + _scratchSlotY[s] * 0.55;
                    if (score < bestLeaderScore)
                    {
                        bestLeaderScore = score;
                        bestLeaderSlot = s;
                    }
                }

                AssignReformSlot(leader, _scratchSlotX[bestLeaderSlot], _scratchSlotY[bestLeaderSlot]);
                _scratchScoutAssigned[leaderIndex] = true;
                _scratchSlotUsed[bestLeaderSlot] = true;
            }

            // Остальных распределяем жадно по глобальному минимуму квадрата расстояния (минимум пересечений и 0 наложений)
            int remaining = leaderIndex >= 0 ? patrolCount - 1 : patrolCount;
            for (int step = 0; step < remaining; step++)
            {
                int bestScout = -1;
                int bestSlot = -1;
                double bestDistSq = double.MaxValue;

                for (int i = 0; i < patrolCount; i++)
                {
                    if (_scratchScoutAssigned[i]) continue;
                    double sx = _scratchScouts[i].HomeX > 0 ? _scratchScouts[i].HomeX : _scratchScouts[i].X;
                    double sy = _scratchScouts[i].HomeY > 0 ? _scratchScouts[i].HomeY : _scratchScouts[i].Y;

                    for (int s = 0; s < patrolCount; s++)
                    {
                        if (_scratchSlotUsed[s]) continue;
                        double dx = _scratchSlotX[s] - sx;
                        double dy = _scratchSlotY[s] - sy;
                        double distSq = dx * dx + dy * dy;
                        if (distSq < bestDistSq)
                        {
                            bestDistSq = distSq;
                            bestScout = i;
                            bestSlot = s;
                        }
                    }
                }

                if (bestScout < 0 || bestSlot < 0)
                {
                    break;
                }

                AssignReformSlot(_scratchScouts[bestScout], _scratchSlotX[bestSlot], _scratchSlotY[bestSlot]);
                _scratchScoutAssigned[bestScout] = true;
                _scratchSlotUsed[bestSlot] = true;
            }

            IsReforming = true;
            ReformTargetFormation = nextFormation;
            ReformTelegraphTimer = ScoutReformTelegraphSeconds;
            ReformTimer = 0.0;
            PendingReinforcementReform = false;
            return true;
        }

        // Единый планировщик запуска следующей вылазки (SingleArc / PairedPincer / FigureEight)
        public bool TryLaunchNextSwoop(BattleWorld world, ScoutSwoopKind? forcedKind = null)
        {
            if (world == null || !world.IsEndlessAiEnabled || world.CurrentWaveNumber < 3 || IsReforming)
            {
                return false;
            }

            int aliveScouts = 0;
            int eligibleCount = 0;
            for (int i = 0; i < world.Enemies.Count; i++)
            {
                if (!(world.Enemies[i] is ScoutEnemy scout) || !scout.IsAlive)
                {
                    continue;
                }

                aliveScouts++;
                if (scout.IsSwooping)
                {
                    return false;
                }

                if (scout.BehaviorState == EnemyBehaviorState.Patrol &&
                    !scout.IsSquadLeader &&
                    !scout.IsLoopFlyer &&
                    scout.DisruptTimer <= 0 &&
                    eligibleCount < ScratchCapacity)
                {
                    _scratchScouts[eligibleCount++] = scout;
                }
            }

            if (aliveScouts < ScoutMinAliveForSwoop || eligibleCount == 0)
            {
                return false;
            }

            bool hasPincerPair = TryFindFlankPair(eligibleCount, out ScoutEnemy leftScout, out ScoutEnemy rightScout);

            ScoutSwoopKind chosen;
            if (forcedKind.HasValue && forcedKind.Value != ScoutSwoopKind.None)
            {
                chosen = forcedKind.Value;
                if (chosen == ScoutSwoopKind.PairedPincer && !hasPincerPair)
                {
                    return false;
                }
            }
            else
            {
                chosen = PickSwoopKind(world.CurrentWaveNumber, world.Rng, hasPincerPair);
                if (chosen == ScoutSwoopKind.None)
                {
                    return false;
                }
            }

            switch (chosen)
            {
                case ScoutSwoopKind.PairedPincer:
                {
                    int pairId = NextSwoopPairId++;
                    double leftReturnX = rightScout.HomeX > 0 ? rightScout.HomeX : rightScout.TargetX;
                    double leftReturnY = rightScout.HomeY > 0 ? rightScout.HomeY : rightScout.TargetY;
                    double rightReturnX = leftScout.HomeX > 0 ? leftScout.HomeX : leftScout.TargetX;
                    double rightReturnY = leftScout.HomeY > 0 ? leftScout.HomeY : leftScout.TargetY;

                    leftScout.StartSwoop(ScoutSwoopKind.PairedPincer, ScoutPairedPincerDurationSeconds, 1.0, leftReturnX, leftReturnY, pairId);
                    rightScout.StartSwoop(ScoutSwoopKind.PairedPincer, ScoutPairedPincerDurationSeconds, -1.0, rightReturnX, rightReturnY, pairId);
                    LastSwoopKind = ScoutSwoopKind.PairedPincer;
                    _hadActiveSwoop = true;
                    return true;
                }

                case ScoutSwoopKind.FigureEight:
                {
                    ScoutEnemy chosenFlank = PickFlankScout(eligibleCount, world.Rng);
                    double side = (chosenFlank.X + chosenFlank.Width * 0.5 < GameConfig.VirtualWidth * 0.5) ? 1.0 : -1.0;
                    double retX = chosenFlank.HomeX > 0 ? chosenFlank.HomeX : chosenFlank.TargetX;
                    double retY = chosenFlank.HomeY > 0 ? chosenFlank.HomeY : chosenFlank.TargetY;
                    chosenFlank.StartSwoop(ScoutSwoopKind.FigureEight, ScoutFigureEightDurationSeconds, side, retX, retY, 0);
                    LastSwoopKind = ScoutSwoopKind.FigureEight;
                    _hadActiveSwoop = true;
                    return true;
                }

                default: // ScoutSwoopKind.SingleArc
                {
                    ScoutEnemy chosenFlank = PickFlankScout(eligibleCount, world.Rng);
                    double side = (chosenFlank.X + chosenFlank.Width * 0.5 < GameConfig.VirtualWidth * 0.5) ? 1.0 : -1.0;
                    double retX = chosenFlank.HomeX > 0 ? chosenFlank.HomeX : chosenFlank.TargetX;
                    double retY = chosenFlank.HomeY > 0 ? chosenFlank.HomeY : chosenFlank.TargetY;
                    chosenFlank.StartSwoop(ScoutSwoopKind.SingleArc, ScoutSingleArcDurationSeconds, side, retX, retY, 0);
                    LastSwoopKind = ScoutSwoopKind.SingleArc;
                    _hadActiveSwoop = true;
                    return true;
                }
            }
        }

        // Гарантирует свободный слот возврата после завершения вылазки без наложения на других дронов
        public void ResolveReturnSlot(ScoutEnemy scout, BattleWorld world, out double homeX, out double homeY)
        {
            double prefX = scout.ReturnHomeX > 0 ? scout.ReturnHomeX : (scout.HomeX > 0 ? scout.HomeX : scout.TargetX);
            double prefY = scout.ReturnHomeY > 0 ? scout.ReturnHomeY : (scout.HomeY > 0 ? scout.HomeY : scout.TargetY);
            prefX = BattleWorld.ClampX(prefX, scout.Width, 24);
            prefY = Clamp(prefY, 110.0, 246.0);

            if (world == null || !IsScoutSlotBusy(world, scout, prefX, prefY))
            {
                homeX = prefX;
                homeY = prefY;
                return;
            }

            double bestX = prefX;
            double bestY = prefY;
            double bestDistSq = double.MaxValue;

            for (int r = 0; r < ReturnSlotCandidateYs.Length; r++)
            {
                for (int c = 0; c < ReturnSlotCandidateCenters.Length; c++)
                {
                    double candX = BattleWorld.ClampX(ReturnSlotCandidateCenters[c] - scout.Width * 0.5, scout.Width, 24);
                    double candY = ReturnSlotCandidateYs[r];
                    if (IsScoutSlotBusy(world, scout, candX, candY))
                    {
                        continue;
                    }

                    double dx = candX - prefX;
                    double dy = candY - prefY;
                    double distSq = dx * dx + dy * dy;
                    if (distSq < bestDistSq)
                    {
                        bestDistSq = distSq;
                        bestX = candX;
                        bestY = candY;
                    }
                }
            }

            homeX = bestX;
            homeY = bestY;
        }

        // Разрешает пикировщику начать телеграф только при свободном слоте и выдержанной паузе между рывками
        public bool TryAcquireDiveSlot(DiverEnemy requester, BattleWorld world)
        {
            if (requester == null || world == null)
            {
                return false;
            }

            if (_timeSinceLastDiverTelegraph < DiverTelegraphStaggerSeconds)
            {
                return false;
            }

            int tier = requester.AiTier > 0 ? requester.AiTier : GetAiTier(world.CurrentWaveNumber);
            int maxActive = GetMaxConcurrentDivers(tier);
            int activeCount = CountActiveDivers(world, requester);

            if (activeCount >= maxActive)
            {
                return false;
            }

            _timeSinceLastDiverTelegraph = 0.0;
            return true;
        }

        // На волнах 8+ пара пикировщиков с разных флангов может сделать согласованный перекрёстный заход с коридором для уклонения
        public bool TryAcquireCrossDivePair(DiverEnemy requester, BattleWorld world, Player player, out DiverEnemy partner)
        {
            partner = null;
            if (requester == null || world == null || player == null)
            {
                return false;
            }

            int tier = requester.AiTier > 0 ? requester.AiTier : GetAiTier(world.CurrentWaveNumber);
            if (tier < 4 || _timeSinceLastDiverTelegraph < DiverTelegraphStaggerSeconds)
            {
                return false;
            }

            if (CountActiveDivers(world, requester) > 0)
            {
                return false;
            }

            double reqCx = requester.X + requester.Width * 0.5;
            double arenaCenter = GameConfig.VirtualWidth * 0.5;
            bool reqIsLeft = reqCx <= arenaCenter;

            DiverEnemy bestPartner = null;
            double bestTimer = double.MaxValue;

            for (int i = 0; i < world.Enemies.Count; i++)
            {
                if (!(world.Enemies[i] is DiverEnemy candidate) ||
                    !candidate.IsAlive ||
                    candidate == requester ||
                    candidate.BehaviorState != EnemyBehaviorState.Patrol ||
                    candidate.StateTimer > 0.85)
                {
                    continue;
                }

                double candCx = candidate.X + candidate.Width * 0.5;
                bool candIsLeft = candCx <= arenaCenter;
                if (candIsLeft != reqIsLeft && Math.Abs(candCx - reqCx) >= 80.0 && candidate.StateTimer < bestTimer)
                {
                    bestTimer = candidate.StateTimer;
                    bestPartner = candidate;
                }
            }

            if (bestPartner == null)
            {
                return false;
            }

            requester.CrossPairSide = reqIsLeft ? -1 : 1;
            bestPartner.CrossPairSide = reqIsLeft ? 1 : -1;
            partner = bestPartner;
            _timeSinceLastDiverTelegraph = 0.0;
            return true;
        }

        // Возвращает пикировщика на исходное место в шеренге, если под ним безопасно, иначе — на свободный фланг
        public double FindSafeReturnX(DiverEnemy diver, BattleWorld world, Player player)
        {
            double width = diver != null ? diver.Width : 28.0;
            double minX = 36.0;
            double maxX = GameConfig.VirtualWidth - 36.0 - width;
            double homeX = diver != null && diver.HomeX > 0
                ? Math.Max(minX, Math.Min(maxX, diver.HomeX))
                : minX;

            double[] candidates =
            {
                homeX,
                44.0,
                GameConfig.VirtualWidth - 44.0 - width,
                96.0,
                GameConfig.VirtualWidth - 96.0 - width
            };

            double playerCx = player != null ? player.X + player.Width * 0.5 : GameConfig.VirtualWidth * 0.5;
            double bestX = candidates[0];
            double bestScore = double.NegativeInfinity;

            for (int i = 0; i < candidates.Length; i++)
            {
                double candX = Math.Max(minX, Math.Min(maxX, candidates[i]));
                double candCx = candX + width * 0.5;
                double distFromPlayer = Math.Abs(candCx - playerCx);
                double score = distFromPlayer;

                if (distFromPlayer < 58.0)
                {
                    score -= 220.0;
                }

                bool occupied = false;
                if (world != null)
                {
                    for (int e = 0; e < world.Enemies.Count; e++)
                    {
                        var other = world.Enemies[e];
                        if (!other.IsAlive || other == diver || other.Y > 260.0)
                        {
                            continue;
                        }

                        double otherCx = other.X + other.Width * 0.5;
                        if (Math.Abs(candCx - otherCx) < 42.0)
                        {
                            occupied = true;
                            score -= 110.0;
                        }
                    }
                }

                if (i == 0 && distFromPlayer >= 58.0 && !occupied)
                {
                    return candX;
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    bestX = candX;
                }
            }

            return bestX;
        }

        private void StepFormationReform(double dt, BattleWorld world, int patrolScouts, int activeSwoopers, bool anyEntering)
        {
            if (IsReforming)
            {
                if (ReformTelegraphTimer > 0)
                {
                    ReformTelegraphTimer = Math.Max(0.0, ReformTelegraphTimer - dt);
                    return;
                }

                ReformTimer += dt;
                if (ReformTimer >= ScoutReformFlightSeconds)
                {
                    FinishActiveReform(world);
                }
                return;
            }

            if (!WaveHasLeader || LeaderDisruptRemaining > 0 || activeSwoopers > 0 || ReformUsedCount >= ScoutReformMaxPerWave)
            {
                return;
            }

            if (patrolScouts < ScoutReformMinPatrolScouts)
            {
                return;
            }

            bool reinforcementReady = PendingReinforcementReform && !anyEntering;
            bool timeReady = !anyEntering &&
                (ReformUsedCount == 0
                    ? SquadPatrolElapsed >= ScoutReformFirstTimeSeconds
                    : SquadPatrolElapsed >= ScoutReformSecondTimeSeconds &&
                      (SquadPatrolElapsed - LastReformCompletedElapsed) >= ScoutReformMinGapSeconds);

            if (reinforcementReady || timeReady)
            {
                TryStartFormationReform(world);
            }
        }

        private void FinishActiveReform(BattleWorld world)
        {
            for (int i = 0; i < world.Enemies.Count; i++)
            {
                if (world.Enemies[i] is ScoutEnemy scout && scout.IsAlive && scout.IsParticipatingInReform)
                {
                    scout.HomeX = scout.ReformTargetX;
                    scout.HomeY = scout.ReformTargetY;
                    scout.TargetX = scout.ReformTargetX;
                    scout.TargetY = scout.ReformTargetY;
                    scout.IsParticipatingInReform = false;
                }
            }

            IsReforming = false;
            ReformTelegraphTimer = 0.0;
            ReformTimer = 0.0;
            CurrentFormation = ReformTargetFormation;
            ReformUsedCount++;
            LastReformCompletedElapsed = SquadPatrolElapsed;
        }

        private void CancelActiveReformSafely(BattleWorld world)
        {
            for (int i = 0; i < world.Enemies.Count; i++)
            {
                if (!(world.Enemies[i] is ScoutEnemy scout) || !scout.IsAlive || !scout.IsParticipatingInReform)
                {
                    continue;
                }

                scout.IsParticipatingInReform = false;
                if (scout.IsSwooping)
                {
                    continue;
                }

                // Фиксируем ближайший к текущей позиции безопасный слот без резкого рывка
                double safeX = BattleWorld.ClampX(scout.HomeX > 0 ? scout.HomeX : scout.X, scout.Width, 24);
                double safeY = Clamp(scout.HomeY > 0 ? scout.HomeY : scout.Y, 110.0, 246.0);
                scout.HomeX = safeX;
                scout.HomeY = safeY;
                scout.TargetX = safeX;
                scout.TargetY = safeY;
            }

            IsReforming = false;
            ReformTelegraphTimer = 0.0;
            ReformTimer = 0.0;
        }

        private void StepLeaderFireRhythm(double dt, BattleWorld world, bool hasHeavySwoop)
        {
            if (!WaveHasLeader || LeaderDisruptRemaining > 0 || IsReforming)
            {
                return;
            }

            double interval = GetLeaderFireWaveInterval(world.CurrentWaveNumber);
            double prevPhase = WaveFireSequencePhase;
            double nextPhase = prevPhase + dt / interval;

            // Приглушаем командную волну строя во время тяжёлой вылазки (PairedPincer / FigureEight), чтобы не перегружать экран пулями
            int prevCycle = (int)Math.Floor(prevPhase);
            if (hasHeavySwoop && nextPhase >= prevCycle + 0.90)
            {
                WaveFireSequencePhase = prevCycle + 0.72;
                return;
            }

            WaveFireSequencePhase = nextPhase;
            int nextCycle = (int)Math.Floor(nextPhase);
            if (nextCycle <= prevCycle)
            {
                return;
            }

            int eligibleCount = 0;
            for (int i = 0; i < world.Enemies.Count; i++)
            {
                if (world.Enemies[i] is ScoutEnemy scout &&
                    scout.IsAlive &&
                    scout.BehaviorState == EnemyBehaviorState.Patrol &&
                    !scout.IsSwooping &&
                    scout.DisruptTimer <= 0 &&
                    scout.PreFireTimer <= 0 &&
                    eligibleCount < ScratchCapacity)
                {
                    _scratchScouts[eligibleCount++] = scout;
                }
            }

            if (eligibleCount < 2)
            {
                return;
            }

            int pattern = nextCycle % 3;
            double centerX = GameConfig.VirtualWidth * 0.5;
            for (int i = 0; i < eligibleCount; i++)
            {
                double cx = _scratchScouts[i].X + _scratchScouts[i].Width * 0.5;
                if (pattern == 0) _scratchMetric[i] = Math.Abs(cx - centerX);       // от центра к краям
                else if (pattern == 1) _scratchMetric[i] = -Math.Abs(cx - centerX); // от краёв к центру
                else _scratchMetric[i] = cx;                                        // слева направо
                _scratchScoutAssigned[i] = false;
            }

            int volleySize = Math.Min(eligibleCount, world.CurrentWaveNumber >= 5 ? 4 : 3);
            for (int k = 0; k < volleySize; k++)
            {
                int bestIdx = -1;
                double bestVal = double.MaxValue;
                for (int i = 0; i < eligibleCount; i++)
                {
                    if (_scratchScoutAssigned[i]) continue;
                    if (_scratchMetric[i] < bestVal)
                    {
                        bestVal = _scratchMetric[i];
                        bestIdx = i;
                    }
                }

                if (bestIdx < 0) break;
                _scratchScoutAssigned[bestIdx] = true;
                _scratchScouts[bestIdx].ShootTimer = 0.14 + k * LeaderFireWaveStepSeconds;
            }
        }

        private ScoutSwoopKind PickSwoopKind(int waveNumber, DeterministicRng rng, bool hasPincerPair)
        {
            GetSwoopWeights(waveNumber, out int wSingle, out int wPincer, out int wFigure);
            if (!hasPincerPair)
            {
                wPincer = 0;
            }

            // Анти-повтор сложных вылазок (PairedPincer / FigureEight) подряд, если доступен другой вид
            if (LastSwoopKind == ScoutSwoopKind.PairedPincer && (wSingle + wFigure) > 0)
            {
                wPincer = 0;
            }
            else if (LastSwoopKind == ScoutSwoopKind.FigureEight && (wSingle + wPincer) > 0)
            {
                wFigure = 0;
            }

            int total = wSingle + wPincer + wFigure;
            if (total <= 0)
            {
                return ScoutSwoopKind.None;
            }

            int roll = rng != null ? rng.Next(total) : 0;
            if (roll < wSingle) return ScoutSwoopKind.SingleArc;
            if (roll < wSingle + wPincer) return ScoutSwoopKind.PairedPincer;
            return ScoutSwoopKind.FigureEight;
        }

        private bool TryFindFlankPair(int eligibleCount, out ScoutEnemy leftScout, out ScoutEnemy rightScout)
        {
            leftScout = null;
            rightScout = null;
            if (eligibleCount < 2)
            {
                return false;
            }

            double minCx = double.MaxValue;
            double maxCx = double.MinValue;
            for (int i = 0; i < eligibleCount; i++)
            {
                var s = _scratchScouts[i];
                double cx = s.X + s.Width * 0.5;
                if (cx < minCx)
                {
                    minCx = cx;
                    leftScout = s;
                }
                if (cx > maxCx)
                {
                    maxCx = cx;
                    rightScout = s;
                }
            }

            if (leftScout == null || rightScout == null || leftScout == rightScout)
            {
                leftScout = null;
                rightScout = null;
                return false;
            }

            double arenaCenter = GameConfig.VirtualWidth * 0.5;
            if (minCx >= arenaCenter || maxCx <= arenaCenter || (maxCx - minCx) < PairedPincerMinFlankGapPx)
            {
                leftScout = null;
                rightScout = null;
                return false;
            }

            return true;
        }

        private ScoutEnemy PickFlankScout(int eligibleCount, DeterministicRng rng)
        {
            ScoutEnemy leftmost = _scratchScouts[0];
            ScoutEnemy rightmost = _scratchScouts[0];
            double minCx = leftmost.X + leftmost.Width * 0.5;
            double maxCx = minCx;

            for (int i = 1; i < eligibleCount; i++)
            {
                var s = _scratchScouts[i];
                double cx = s.X + s.Width * 0.5;
                if (cx < minCx)
                {
                    minCx = cx;
                    leftmost = s;
                }
                if (cx > maxCx)
                {
                    maxCx = cx;
                    rightmost = s;
                }
            }

            if (leftmost == rightmost)
            {
                return leftmost;
            }

            bool pickLeft = rng != null ? rng.Next(2) == 0 : true;
            return pickLeft ? leftmost : rightmost;
        }

        private WaveFormationType PickNextFormation(DeterministicRng rng, int scoutCount)
        {
            // При > 14 дронов фиксированные 14-слотовые таблицы могли бы завернуться по модулю — берём динамические сетки
            if (scoutCount > 14)
            {
                return CurrentFormation == WaveFormationType.Line
                    ? WaveFormationType.StaggeredEchelon
                    : WaveFormationType.Line;
            }

            int pick = rng != null ? rng.Next(4) : 0;
            int candidate = 0;
            for (int i = 0; i < 5; i++)
            {
                var f = (WaveFormationType)i;
                if (f == CurrentFormation) continue;
                if (candidate == pick) return f;
                candidate++;
            }

            return CurrentFormation == WaveFormationType.Line
                ? WaveFormationType.VeeWedge
                : WaveFormationType.Line;
        }

        private static void AssignReformSlot(ScoutEnemy scout, double targetX, double targetY)
        {
            scout.CancelPreFire();
            scout.IsParticipatingInReform = true;
            scout.ReformStartX = scout.HomeX > 0 ? scout.HomeX : scout.X;
            scout.ReformStartY = scout.HomeY > 0 ? scout.HomeY : scout.Y;
            scout.ReformTargetX = targetX;
            scout.ReformTargetY = targetY;
        }

        private static double RollNextSwoopPause(int waveNumber, DeterministicRng rng)
        {
            GetSwoopPauseRange(waveNumber, out double minPause, out double maxPause);
            double t = rng != null ? rng.NextDouble() : 0.5;
            return minPause + t * (maxPause - minPause);
        }

        private static double GetLeaderFireWaveInterval(int waveNumber)
        {
            if (waveNumber >= 8) return LeaderFireWaveIntervalW8Plus;
            if (waveNumber >= 5) return LeaderFireWaveIntervalW5To7;
            return LeaderFireWaveIntervalW3To4;
        }

        private static bool IsScoutSlotBusy(BattleWorld world, ScoutEnemy exclude, double x, double y)
        {
            for (int i = 0; i < world.Enemies.Count; i++)
            {
                if (!(world.Enemies[i] is ScoutEnemy other) || !other.IsAlive || other == exclude)
                {
                    continue;
                }

                double ox = other.IsSwooping && other.ReturnHomeX > 0 ? other.ReturnHomeX : (other.HomeX > 0 ? other.HomeX : other.TargetX);
                double oy = other.IsSwooping && other.ReturnHomeY > 0 ? other.ReturnHomeY : (other.HomeY > 0 ? other.HomeY : other.TargetY);
                if (Math.Abs(ox - x) < 40.0 && Math.Abs(oy - y) < 34.0)
                {
                    return true;
                }
            }

            return false;
        }

        private static void CountScoutStates(
            BattleWorld world,
            out int aliveScouts,
            out int patrolScouts,
            out int activeSwoopers,
            out bool anyEntering,
            out bool hasHeavySwoop)
        {
            aliveScouts = 0;
            patrolScouts = 0;
            activeSwoopers = 0;
            anyEntering = false;
            hasHeavySwoop = false;

            for (int i = 0; i < world.Enemies.Count; i++)
            {
                if (!(world.Enemies[i] is ScoutEnemy scout) || !scout.IsAlive)
                {
                    continue;
                }

                aliveScouts++;
                if (scout.BehaviorState == EnemyBehaviorState.Entering)
                {
                    anyEntering = true;
                }
                else if (scout.IsSwooping)
                {
                    activeSwoopers++;
                    if (scout.SwoopKind == ScoutSwoopKind.PairedPincer || scout.SwoopKind == ScoutSwoopKind.FigureEight)
                    {
                        hasHeavySwoop = true;
                    }
                }
                else if (scout.BehaviorState == EnemyBehaviorState.Patrol)
                {
                    patrolScouts++;
                }
            }
        }

        private static bool HasAliveLeader(BattleWorld world)
        {
            for (int i = 0; i < world.Enemies.Count; i++)
            {
                if (world.Enemies[i].IsAlive &&
                    world.Enemies[i] is ScoutEnemy scout &&
                    scout.IsSquadLeader)
                {
                    return true;
                }
            }

            return false;
        }

        private static int CountActiveDivers(BattleWorld world, DiverEnemy exclude)
        {
            int activeCount = 0;
            for (int i = 0; i < world.Enemies.Count; i++)
            {
                var enemy = world.Enemies[i];
                if (!enemy.IsAlive || enemy == exclude)
                {
                    continue;
                }

                if (enemy is DiverEnemy other &&
                    (other.BehaviorState == EnemyBehaviorState.Telegraphing ||
                     other.BehaviorState == EnemyBehaviorState.Diving))
                {
                    activeCount++;
                }
            }

            return activeCount;
        }

        private static bool HasPatrollingScout(BattleWorld world)
        {
            for (int i = 0; i < world.Enemies.Count; i++)
            {
                if (world.Enemies[i].IsAlive &&
                    world.Enemies[i] is ScoutEnemy scout &&
                    scout.BehaviorState == EnemyBehaviorState.Patrol)
                {
                    return true;
                }
            }

            return false;
        }

        private static double Clamp(double value, double min, double max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}
