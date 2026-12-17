using System;
using SpaceInvaders.Models;
using SpaceInvaders.Models.Enemies;

namespace SpaceInvaders.Services
{
    // Генератор корабельных волн: полный основной строй (до 14 разведчиков + 4 камикадзе) и независимые волны подкрепления на 5+ волнах
    public class ArcadeWaveDirector
    {
        public const double WaveBannerDurationSeconds = 1.85;

        public int WaveNumber { get; private set; }
        public WaveFormationType LastFormation { get; private set; } = WaveFormationType.Line;
        public double WaveBannerTimer { get; private set; }
        public WaveFormationType? ForcedFormation { get; set; }

        // Контекст текущего сектора экспедиции для локализованного баннера волны
        public int BannerSectorDistance { get; private set; }
        public int BannerWaveInSector { get; private set; }
        public int BannerTotalSectorWaves { get; private set; }
        public SectorType? BannerSectorType { get; private set; }
        public SectorEnvironmentModifier BannerSectorModifier { get; private set; }
        public bool BannerIsBossFight { get; private set; }
        public bool BannerIsMatryonaFight { get; private set; }

        public bool HasPendingEchelon => RemainingReinforcementWaves > 0;
        public int InitialEchelonEnemyCount { get; private set; }
        public int PendingSecondEchelonScouts { get; private set; }
        public int PendingSecondEchelonDivers { get; private set; }
        public int RemainingReinforcementWaves { get; private set; }
        public int NextReinforcementTriggerAliveCount { get; private set; }

        public void SetWaveNumber(int waveNumber)
        {
            WaveNumber = waveNumber > 0 ? waveNumber : 0;
        }

        public void RestoreState(
            int waveNumber,
            WaveFormationType formation,
            double bannerTimer,
            bool hasPendingEchelon = false,
            int initialEchelonEnemyCount = 0,
            int pendingSecondEchelonScouts = 0,
            int pendingSecondEchelonDivers = 0,
            int remainingReinforcementWaves = 0,
            int nextReinforcementTriggerAliveCount = 0)
        {
            WaveNumber = waveNumber > 0 ? waveNumber : 0;
            LastFormation = Enum.IsDefined(typeof(WaveFormationType), formation)
                ? formation
                : WaveFormationType.Line;
            WaveBannerTimer = bannerTimer > 0 ? Math.Min(WaveBannerDurationSeconds, bannerTimer) : 0;

            int waves = remainingReinforcementWaves > 0
                ? remainingReinforcementWaves
                : (hasPendingEchelon && (pendingSecondEchelonScouts > 0 || pendingSecondEchelonDivers > 0) ? 1 : 0);

            RemainingReinforcementWaves = waves;
            InitialEchelonEnemyCount = initialEchelonEnemyCount > 0 ? initialEchelonEnemyCount : 0;
            PendingSecondEchelonScouts = waves > 0 && pendingSecondEchelonScouts > 0 ? pendingSecondEchelonScouts : 0;
            PendingSecondEchelonDivers = waves > 0 && pendingSecondEchelonDivers > 0 ? pendingSecondEchelonDivers : 0;
            NextReinforcementTriggerAliveCount = nextReinforcementTriggerAliveCount > 0
                ? nextReinforcementTriggerAliveCount
                : (InitialEchelonEnemyCount > 0 ? Math.Max(2, (int)Math.Floor(InitialEchelonEnemyCount * 0.45)) : 0);
        }

        public void Reset()
        {
            WaveNumber = 0;
            LastFormation = WaveFormationType.Line;
            WaveBannerTimer = 0;
            ForcedFormation = null;
            InitialEchelonEnemyCount = 0;
            PendingSecondEchelonScouts = 0;
            PendingSecondEchelonDivers = 0;
            RemainingReinforcementWaves = 0;
            NextReinforcementTriggerAliveCount = 0;
            BannerSectorDistance = 0;
            BannerWaveInSector = 0;
            BannerTotalSectorWaves = 0;
            BannerSectorType = null;
            BannerSectorModifier = SectorEnvironmentModifier.None;
            BannerIsBossFight = false;
            BannerIsMatryonaFight = false;
        }

        public void SetSectorBannerContext(
            int distance,
            int waveInSector,
            int totalWaves,
            SectorType? sectorType,
            SectorEnvironmentModifier modifier,
            bool isBossFight = false,
            bool isMatryonaFight = false)
        {
            BannerSectorDistance = distance;
            BannerWaveInSector = waveInSector;
            BannerTotalSectorWaves = totalWaves;
            BannerSectorType = sectorType;
            BannerSectorModifier = modifier;
            BannerIsBossFight = isBossFight;
            BannerIsMatryonaFight = isMatryonaFight;
        }

        // Спавн волны конкретного сектора Галактической карты с ритмом по типу узла и гарантированным коридором в Поясе
        public void SpawnSectorWave(
            BattleWorld world,
            SectorNode node,
            int loopIndex,
            int waveInSector,
            int totalWavesInSector)
        {
            if (world == null || node == null) return;

            var arcade = BalanceService.Current.Config.Waves.Arcade;
            var scoutCfg = BalanceService.Current.Config.Enemies.Scout;
            var diverCfg = BalanceService.Current.Config.Enemies.Diver;

            int distance = Math.Max(1, loopIndex * SectorMapGraph.DefaultLayersCount + node.Layer);
            bool isBossFight = node.Type == SectorType.Boss && waveInSector >= totalWavesInSector;
            bool isMatryonaBossFight = isBossFight &&
                node.Layer == BalanceService.Current.Config.Enemies.MatryonaBoss.BossLayer;

            WaveNumber = Math.Max(1, (distance - 1) * 3 + waveInSector);
            int aiWave = node.Type == SectorType.Elite
                ? Math.Max(4, distance + 2)
                : Math.Max(waveInSector, distance);

            world.CurrentWaveNumber = aiWave;
            world.IsEndlessAiEnabled = true;
            world.WaveDroppedAnyLoot = false;
            world.WaveHasPendingReinforcements = false;

            WaveFormationType formation = PickFormation(world.Rng);
            LastFormation = formation;
            WaveBannerTimer = WaveBannerDurationSeconds;
            SetSectorBannerContext(distance, waveInSector, totalWavesInSector, node.Type, node.Modifier, isBossFight, isMatryonaBossFight);

            double hpMult = 1.0 + 0.08 * (node.Layer - 1) + 0.35 * Math.Max(0, loopIndex);
            if (node.Type == SectorType.Elite) hpMult *= 1.25;
            double scoutHp = Math.Round(arcade.ScoutBaseHp * hpMult, 1);
            double diverHp = Math.Round(arcade.DiverHp * hpMult, 1);
            int aiTier = EnemyAiCoordinator.GetAiTier(aiWave);

            RemainingReinforcementWaves = 0;
            PendingSecondEchelonScouts = 0;
            PendingSecondEchelonDivers = 0;
            NextReinforcementTriggerAliveCount = 0;
            InitialEchelonEnemyCount = 0;

            if (isBossFight)
            {
                SpawnSectorBoss(world, node.Layer, loopIndex);
                return;
            }

            if (node.Type == SectorType.AsteroidBelt)
            {
                SpawnAsteroidBeltWave(world, node.Layer, loopIndex, waveInSector, scoutHp, diverHp, aiTier, formation);
                return;
            }

            int scouts;
            int divers;
            bool forceLeader = false;

            if (node.Type == SectorType.Boss)
            {
                // Короткая разминочная волна (0.75x) перед боссом
                int zone2Start = SectorMapGraph.LayersPerZone * 2;
                scouts = Math.Min(8, 5 + (node.Layer >= zone2Start ? 2 : 0) + (loopIndex > 0 ? 1 : 0));
                divers = node.Layer >= zone2Start ? 2 : 1;
            }
            else if (node.Type == SectorType.Convoy)
            {
                // Конвой: лёгкий эскорт + бронированные грузовые корабли с золотыми жетонами
                scouts = Math.Min(7, 4 + waveInSector + node.Layer / SectorMapGraph.LayersPerZone);
                divers = waveInSector >= 2 ? 2 : 1;
            }
            else if (node.Type == SectorType.UnknownSignal)
            {
                // Засада в «Неизвестном сигнале»: 1 плотная короткая волна
                scouts = Math.Min(8, 5 + node.Layer / 4);
                divers = 2;
                forceLeader = node.Layer >= 8;
            }
            else if (node.Type == SectorType.Elite)
            {
                scouts = Math.Min(12, 7 + waveInSector + Math.Min(3, node.Layer / 4));
                divers = Math.Min(4, 1 + waveInSector + (node.Layer >= 10 ? 1 : 0));
                forceLeader = true;

                // Максимум 1 короткое подкрепление на 3-й волне Элитного сектора
                if (waveInSector >= totalWavesInSector)
                {
                    RemainingReinforcementWaves = 1;
                    PendingSecondEchelonScouts = 3;
                    PendingSecondEchelonDivers = 1;
                }
            }
            else
            {
                // Патруль: бодрый ритм на 3 волны (0 подкреплений на W1-W2; 1 короткое на W3 с дистанции 6+)
                scouts = Math.Min(12, 5 + waveInSector + Math.Min(4, node.Layer / 3) + (loopIndex > 0 ? 1 : 0));
                divers = waveInSector == 1
                    ? (distance >= 4 ? 1 : 0)
                    : Math.Min(3, waveInSector - 1 + (distance >= 8 ? 1 : 0));

                if (waveInSector >= totalWavesInSector && distance >= 6)
                {
                    RemainingReinforcementWaves = 1;
                    PendingSecondEchelonScouts = 3;
                    PendingSecondEchelonDivers = distance >= 12 ? 1 : 0;
                }
            }

            bool waveHasLeader = scouts > 0 && (forceLeader ||
                (aiWave >= 3 && (world.Rng == null || world.Rng.NextDouble() < EnemyAiCoordinator.GetLeaderSpawnChance(aiWave))));

            world.EnemyAi.OnWaveStarted(scouts, aiWave, formation, waveHasLeader, world.Rng);
            SpawnScoutsByFormation(world, formation, scouts, scoutHp, arcade.ScoutPoints, scoutCfg.Width, scoutCfg.Height, aiTier, waveHasLeader, columnOffset: 0);

            if (divers > 0)
            {
                SpawnDiversByFormation(world, formation, divers, diverHp, arcade.DiverPoints, diverCfg.Width, diverCfg.Height, aiTier, columnOffset: 0);
            }

            if (ShouldSpawnHamsterHopper(world, node, waveInSector, totalWavesInSector))
            {
                SpawnHamsterHopper(world, hpMult);
            }

            if (node.Type == SectorType.Convoy)
            {
                int cargoCount = waveInSector >= 2 ? 2 : 1;
                double cargoHp = Math.Round(95.0 * hpMult, 1);
                double cargoSpeed = 52.0 + Math.Min(20.0, node.Layer * 1.0);
                for (int c = 0; c < cargoCount; c++)
                {
                    bool fromLeft = c % 2 == 0;
                    double startX = fromLeft ? -42.0 - c * 28.0 : GameConfig.VirtualWidth + c * 28.0;
                    double startY = 88.0 + c * 24.0;
                    double vx = fromLeft ? cargoSpeed : -cargoSpeed;
                    world.AddEnemy(new ConvoyCargoEnemy(startX, startY, vx, points: 120, maxHp: cargoHp));
                }
            }

            if (node.Modifier == SectorEnvironmentModifier.DriftingDebris)
            {
                SpawnAmbientDebris(world, count: 2, hpMult: hpMult);
            }

            InitialEchelonEnemyCount = scouts + divers;
            world.WaveHasPendingReinforcements = RemainingReinforcementWaves > 0;
            NextReinforcementTriggerAliveCount = RemainingReinforcementWaves > 0
                ? Math.Max(3, (int)Math.Floor(InitialEchelonEnemyCount * 0.45))
                : 0;
        }

        private void SpawnAsteroidBeltWave(
            BattleWorld world,
            int layer,
            int loopIndex,
            int waveInSector,
            double scoutHp,
            double diverHp,
            int aiTier,
            WaveFormationType formation)
        {
            var enemiesCfg = BalanceService.Current.Config.Enemies;
            var arcade = BalanceService.Current.Config.Waves.Arcade;
            var rng = world.Rng;
            double hpMult = 1.0 + 0.06 * (layer - 1) + 0.30 * Math.Max(0, loopIndex);

            // Гарантированный свободный вертикальный коридор >= 2.5 * ширины корабля (>= 158 px на экране 360 px)
            double minCorridorWidth = GameConfig.PlayerWidth * 2.55;
            double corridorLeft = 22.0 + (rng != null ? rng.NextDouble() : 0.5) * (GameConfig.VirtualWidth - 44.0 - minCorridorWidth);
            double corridorRight = corridorLeft + minCorridorWidth;

            int largeCount = waveInSector == 1 ? 2 : 1;
            int smallCount = waveInSector == 1 ? 4 : 3;

            for (int i = 0; i < largeCount; i++)
            {
                double size = 46.0 + (rng != null ? rng.NextDouble() * 8.0 : 4.0);
                double x = PickSafeXOutsideCorridor(rng, size, corridorLeft, corridorRight, preferLeft: i % 2 == 0);
                double targetY = 122.0 + i * 36.0;
                world.AddEnemy(new AsteroidEnemy(
                    AsteroidKind.Large,
                    i % 3,
                    x,
                    -46.0 - i * 48.0,
                    size,
                    size,
                    enemiesCfg.AsteroidLarge.Points,
                    Math.Round(85.0 * hpMult, 1))
                {
                    BehaviorState = EnemyBehaviorState.Entering,
                    TargetX = x,
                    TargetY = targetY,
                    EnterSpeed = 52.0 + (rng != null ? rng.NextDouble() * 12.0 : 6.0),
                    CruiseVy = 30.0 + (rng != null ? rng.NextDouble() * 10.0 : 5.0),
                    RotationAngle = rng != null ? rng.Next(0, 360) : 0,
                    RotationSpeed = ((rng != null && rng.NextDouble() < 0.5) ? -1 : 1) * 34.0,
                    FlipX = rng != null && rng.Next(2) == 0,
                    FlipY = rng != null && rng.Next(2) == 0,
                    VisualTintIndex = rng != null ? rng.Next(0, 5) : 0
                });
            }

            for (int i = 0; i < smallCount; i++)
            {
                double size = 24.0 + (rng != null ? rng.NextDouble() * 6.0 : 3.0);
                double x = PickSafeXOutsideCorridor(rng, size, corridorLeft, corridorRight, preferLeft: i % 2 == 1);
                world.AddEnemy(new AsteroidEnemy(
                    AsteroidKind.InitialSmall,
                    rng != null ? rng.Next(0, 7) : (i % 7),
                    x,
                    -44.0 - i * 38.0,
                    size,
                    size,
                    enemiesCfg.AsteroidSmall.Points,
                    Math.Round(32.0 * hpMult, 1))
                {
                    BehaviorState = EnemyBehaviorState.Patrol,
                    CruiseVy = 34.0 + (i % 3) * 5.0,
                    Vy = 34.0 + (i % 3) * 5.0,
                    RotationAngle = rng != null ? rng.Next(0, 360) : 0,
                    RotationSpeed = ((rng != null && rng.NextDouble() < 0.5) ? -1 : 1) * 58.0,
                    FlipX = rng != null && rng.Next(2) == 0,
                    FlipY = rng != null && rng.Next(2) == 0,
                    VisualTintIndex = rng != null ? rng.Next(0, 5) : 0
                });
            }

            if (waveInSector >= 2)
            {
                int scouts = Math.Min(6, 4 + (layer >= 10 ? 1 : 0));
                int divers = layer >= 8 ? 2 : 1;
                world.EnemyAi.OnWaveStarted(scouts, Math.Max(2, layer), formation, waveHasLeader: false, rng);
                SpawnScoutsByFormation(world, formation, scouts, scoutHp, arcade.ScoutPoints, enemiesCfg.Scout.Width, enemiesCfg.Scout.Height, aiTier, waveHasLeader: false, columnOffset: 0);
                SpawnDiversByFormation(world, formation, divers, diverHp, arcade.DiverPoints, enemiesCfg.Diver.Width, enemiesCfg.Diver.Height, aiTier, columnOffset: 0);
            }
            else
            {
                world.EnemyAi.OnWaveStarted(0, Math.Max(1, layer), formation, waveHasLeader: false, rng);
            }
        }

        private static double PickSafeXOutsideCorridor(DeterministicRng rng, double width, double corridorLeft, double corridorRight, bool preferLeft)
        {
            const double edgeMargin = 16.0;
            double leftSpace = corridorLeft - edgeMargin - width;
            double rightStart = corridorRight;
            double rightSpace = (GameConfig.VirtualWidth - edgeMargin - width) - rightStart;

            bool useLeft = (preferLeft && leftSpace >= 4.0) || (!preferLeft && rightSpace < 4.0);
            double r = rng != null ? rng.NextDouble() : 0.5;
            if (useLeft && leftSpace >= 4.0)
            {
                return edgeMargin + r * leftSpace;
            }
            if (rightSpace >= 4.0)
            {
                return rightStart + r * rightSpace;
            }
            if (leftSpace >= 0)
            {
                return edgeMargin;
            }
            return GameConfig.VirtualWidth - edgeMargin - width;
        }

        private static void SpawnAmbientDebris(BattleWorld world, int count, double hpMult)
        {
            var smallCfg = BalanceService.Current.Config.Enemies.AsteroidSmall;
            var rng = world.Rng;
            for (int i = 0; i < count; i++)
            {
                double size = 24.0 + (rng != null ? rng.NextDouble() * 5.0 : 2.0);
                double x = i == 0 ? 34.0 : GameConfig.VirtualWidth - 34.0 - size;
                world.AddEnemy(new AsteroidEnemy(
                    AsteroidKind.InitialSmall,
                    rng != null ? rng.Next(0, 7) : i % 7,
                    x,
                    -40.0 - i * 65.0,
                    size,
                    size,
                    smallCfg.Points,
                    Math.Round(34.0 * hpMult, 1))
                {
                    BehaviorState = EnemyBehaviorState.Patrol,
                    CruiseVy = 38.0 + i * 6.0,
                    Vy = 38.0 + i * 6.0,
                    RotationAngle = rng != null ? rng.Next(0, 360) : 0,
                    RotationSpeed = (i % 2 == 0 ? 1 : -1) * 52.0,
                    VisualTintIndex = rng != null ? rng.Next(0, 5) : 0,
                    IsAmbientHazard = true
                });
            }
        }

        private static void SpawnSectorBoss(BattleWorld world, int layer, int loopIndex)
        {
            var matryonaCfg = BalanceService.Current.Config.Enemies.MatryonaBoss;
            if (layer == matryonaCfg.BossLayer)
            {
                SpawnMatryonaBoss(world, layer, loopIndex, matryonaCfg);
                return;
            }

            var bossCfg = BalanceService.Current.Config.Enemies.TutorialBoss;
            int layersPerZone = SectorMapGraph.LayersPerZone;
            double baseBossHp;
            if (layer <= layersPerZone) baseBossHp = 1800.0;
            else if (layer <= layersPerZone * 2) baseBossHp = 2400.0;
            else if (layer <= layersPerZone * 3) baseBossHp = 3100.0;
            else baseBossHp = 3900.0;

            double hp = Math.Round(baseBossHp * (1.0 + 0.38 * Math.Max(0, loopIndex)));
            int points = bossCfg.Points + layer * 40 + Math.Max(0, loopIndex) * 400;

            double x = (GameConfig.VirtualWidth - bossCfg.Width) * 0.5;
            world.EnemyAi.OnWaveStarted(0, Math.Max(3, layer), WaveFormationType.Line, waveHasLeader: false, world.Rng);

            world.AddEnemy(new TutorialBossEnemy(x, -bossCfg.Height - 28, bossCfg.Width, bossCfg.Height, points, hp)
            {
                BehaviorState = EnemyBehaviorState.Entering,
                TargetX = x,
                TargetY = 128.0,
                Phase = 1,
                IsInvulnerable = false,
                ShootTimer = 1.15
            });
        }

        private static void SpawnMatryonaBoss(BattleWorld world, int layer, int loopIndex, MatryonaBossBalance cfg)
        {
            double hp = Math.Round(cfg.Hp * (1.0 + 0.38 * Math.Max(0, loopIndex)), 1);
            int points = cfg.Points + layer * 40 + Math.Max(0, loopIndex) * 400;
            double x = (GameConfig.VirtualWidth - cfg.Width) * 0.5;
            double hpMult = 1.0 + 0.08 * (layer - 1) + 0.35 * Math.Max(0, loopIndex);

            world.EnemyAi.OnWaveStarted(0, Math.Max(3, layer), WaveFormationType.Line, waveHasLeader: false, world.Rng);
            world.AddEnemy(new MatryonaBossEnemy(x, -cfg.Height - 28, cfg.Width, cfg.Height, points, hp)
            {
                BehaviorState = EnemyBehaviorState.Entering,
                TargetX = x,
                TargetY = cfg.PerchY,
                Phase = 1,
                IsInvulnerable = false,
                ThrowTimer = cfg.FirstThrowDelaySeconds,
                DwellTimer = cfg.Phase1JumpDwellSeconds,
                PerchIndex = 1,
                ScalingMultiplier = Math.Round(hpMult, 4)
            });
        }

        private static bool ShouldSpawnHamsterHopper(BattleWorld world, SectorNode node, int waveInSector, int totalWavesInSector)
        {
            var cfg = BalanceService.Current.Config.Enemies.HamsterHopper;
            if (node == null || node.Layer < cfg.FirstHamsterLayer)
            {
                return false;
            }

            bool supportedType = node.Type == SectorType.Patrol ||
                                 node.Type == SectorType.Elite ||
                                 node.Type == SectorType.UnknownSignal ||
                                 node.Type == SectorType.Boss;
            if (!supportedType)
            {
                return false;
            }

            if (node.Type == SectorType.Boss && waveInSector >= totalWavesInSector)
            {
                return false;
            }

            if (waveInSector <= 1)
            {
                return true;
            }

            return world.Rng != null && world.Rng.NextDouble() < cfg.SpawnChanceLaterWaves;
        }

        private static void SpawnHamsterHopper(BattleWorld world, double hpMult)
        {
            var cfg = BalanceService.Current.Config.Enemies.HamsterHopper;
            var rng = world.Rng;
            double x = 12.0 + (rng != null ? rng.NextDouble() : 0.5) * Math.Max(0.0, GameConfig.VirtualWidth - cfg.Width - 24.0);
            double targetY = cfg.PerchMinY + (rng != null ? rng.NextDouble() : 0.5) * Math.Max(0.0, cfg.PerchMaxY - cfg.PerchMinY);
            double hp = Math.Round(cfg.Hp * hpMult, 1);

            world.AddEnemy(new HamsterHopperEnemy(
                x,
                -cfg.Height - 14.0,
                cfg.Width,
                cfg.Height,
                cfg.Points,
                hp)
            {
                BehaviorState = EnemyBehaviorState.Entering,
                TargetX = x,
                TargetY = targetY,
                Mode = HamsterHopperMode.Entering,
                CanSteal = true,
                StateTimer = cfg.PerchPauseSeconds
            });
        }

        // Переход боевого Босса экспедиции во 2-ю фазу: очистка вражеских пуль + эскорт на 10/15/20 слоях (без ЭМИ)
        public bool CheckAndHandleSectorBossPhaseTransition(BattleWorld world, int bossLayer, int loopIndex)
        {
            if (world == null) return false;

            TutorialBossEnemy boss = null;
            for (int i = 0; i < world.Enemies.Count; i++)
            {
                if (world.Enemies[i].IsAlive && world.Enemies[i] is TutorialBossEnemy candidate)
                {
                    boss = candidate;
                    break;
                }
            }

            if (boss == null || boss.Phase >= 2)
            {
                return false;
            }

            if (boss.Hp / boss.MaxHp > 0.55)
            {
                return false;
            }

            boss.Phase = 2;
            boss.HitFlashTimer = 0.28;
            boss.ShootTimer = 1.65;
            boss.AttackPatternIndex = 0;
            world.ClearEnemyBullets();
            world.Feel.OnBossPhaseTransition();
            world.AddExplosion(new Explosion(boss.X, boss.Y, boss.Width, boss.Height, 0.38));

            SpawnSectorBossPhase2Escort(world, bossLayer, loopIndex);
            return true;
        }

        private static void SpawnSectorBossPhase2Escort(BattleWorld world, int bossLayer, int loopIndex)
        {
            int layersPerZone = SectorMapGraph.LayersPerZone;
            if (bossLayer <= layersPerZone && loopIndex == 0)
            {
                return; // Босс 1-й зоны на 1-м круге — чистая дуэль с боссом
            }

            var enemiesCfg = BalanceService.Current.Config.Enemies;
            var arcade = BalanceService.Current.Config.Waves.Arcade;
            double hpMult = 1.0 + 0.08 * (bossLayer - 1) + 0.35 * Math.Max(0, loopIndex);
            int aiTier = EnemyAiCoordinator.GetAiTier(Math.Max(layersPerZone, bossLayer));

            if (bossLayer <= layersPerZone * 2)
            {
                // Босс 2-й зоны (слой 12): звено из 2–3 Камикадзе
                int diverCount = loopIndex > 0 ? 3 : 2;
                SpawnDiversByFormation(world, WaveFormationType.FlankPincer, diverCount, Math.Round(arcade.DiverHp * hpMult, 1), arcade.DiverPoints, enemiesCfg.Diver.Width, enemiesCfg.Diver.Height, aiTier, columnOffset: 50);
                return;
            }

            if (bossLayer <= layersPerZone * 3)
            {
                // Босс 3-й зоны (слой 18): 2 Разведчика (один — Командир) + 1 Камикадзе
                SpawnBossEscortScouts(world, 2, Math.Round(arcade.ScoutBaseHp * hpMult, 1), arcade.ScoutPoints, enemiesCfg.Scout.Width, enemiesCfg.Scout.Height, aiTier);
                SpawnDiversByFormation(world, WaveFormationType.Line, 1, Math.Round(arcade.DiverHp * hpMult, 1), arcade.DiverPoints, enemiesCfg.Diver.Width, enemiesCfg.Diver.Height, aiTier, columnOffset: 60);
                return;
            }

            // Босс 4-й зоны (слой 24): 2 Разведчика (Командир) + 2 Камикадзе + 2 дрейфующих астероида
            SpawnBossEscortScouts(world, 2, Math.Round(arcade.ScoutBaseHp * hpMult, 1), arcade.ScoutPoints, enemiesCfg.Scout.Width, enemiesCfg.Scout.Height, aiTier);
            SpawnDiversByFormation(world, WaveFormationType.FlankPincer, 2, Math.Round(arcade.DiverHp * hpMult, 1), arcade.DiverPoints, enemiesCfg.Diver.Width, enemiesCfg.Diver.Height, aiTier, columnOffset: 70);
            SpawnAmbientDebris(world, count: 2, hpMult: hpMult);
        }

        private static void SpawnBossEscortScouts(
            BattleWorld world,
            int count,
            double hp,
            int points,
            double width,
            double height,
            int aiTier)
        {
            double[] xs = { 54.0, 306.0 };
            for (int i = 0; i < Math.Min(count, xs.Length); i++)
            {
                double x = xs[i] - width * 0.5;
                double ty = 198.0;
                var scout = new ScoutEnemy(0, 80 + i, x, -42 - i * 16, width, height, points, hp)
                {
                    BehaviorState = EnemyBehaviorState.Entering,
                    HomeX = x,
                    HomeY = ty,
                    TargetX = x,
                    TargetY = ty,
                    MoveDir = i == 0 ? 1.0 : -1.0,
                    ShootTimer = 1.45 + i * 0.45,
                    AiTier = aiTier,
                    SquadId = 1,
                    IsSquadLeader = i == 0
                };
                ConfigureScoutEntryArc(scout, 0, i == 0 ? -1 : 1, i, 0, x, ty, width);
                world.AddEnemy(scout);
            }
        }

        public static bool HasPrimaryCombatEnemies(BattleWorld world) =>
            world != null && world.HasAlivePrimaryEnemies();

        public static void ClearAmbientHazards(BattleWorld world)
        {
            if (world == null) return;
            for (int i = 0; i < world.Enemies.Count; i++)
            {
                if (world.Enemies[i].IsAlive && world.Enemies[i] is AsteroidEnemy asteroid && asteroid.IsAmbientHazard)
                {
                    asteroid.IsAlive = false;
                    asteroid.BehaviorState = EnemyBehaviorState.Defeated;
                    world.AddExplosion(new Explosion(asteroid.X - 3, asteroid.Y - 3, asteroid.Width + 6, asteroid.Height + 6, 0.24));
                }
            }
        }

        public void StepBanner(double dt)
        {
            if (WaveBannerTimer > 0 && dt > 0)
            {
                WaveBannerTimer = Math.Max(0, WaveBannerTimer - dt);
            }
        }

        public void SpawnNextWave(BattleWorld world)
        {
            if (world == null) return;

            var arcade = BalanceService.Current.Config.Waves.Arcade;
            var scoutCfg = BalanceService.Current.Config.Enemies.Scout;
            var diverCfg = BalanceService.Current.Config.Enemies.Diver;

            WaveNumber++;
            world.CurrentWaveNumber = WaveNumber;
            world.IsEndlessAiEnabled = true;
            world.WaveDroppedAnyLoot = false;

            WaveFormationType formation = PickFormation(world.Rng);
            LastFormation = formation;
            WaveBannerTimer = WaveBannerDurationSeconds;

            int aiTier = EnemyAiCoordinator.GetAiTier(WaveNumber);
            double scoutHp = arcade.ScoutBaseHp + (WaveNumber / 2) * arcade.ScoutHpPerTwoWaves;

            GetMainWaveCounts(WaveNumber, out int mainScouts, out int mainDivers);
            ConfigureIndependentReinforcements(WaveNumber);

            double leaderChance = EnemyAiCoordinator.GetLeaderSpawnChance(WaveNumber);
            bool waveHasLeader = mainScouts > 0 && leaderChance > 0.0 &&
                (world.Rng != null ? world.Rng.NextDouble() < leaderChance : true);

            world.EnemyAi.OnWaveStarted(mainScouts, WaveNumber, formation, waveHasLeader, world.Rng);

            SpawnScoutsByFormation(world, formation, mainScouts, scoutHp, arcade.ScoutPoints, scoutCfg.Width, scoutCfg.Height, aiTier, waveHasLeader, columnOffset: 0);

            if (mainDivers > 0)
            {
                SpawnDiversByFormation(world, formation, mainDivers, arcade.DiverHp, arcade.DiverPoints, diverCfg.Width, diverCfg.Height, aiTier, columnOffset: 0);
            }

            InitialEchelonEnemyCount = mainScouts + mainDivers;
            world.WaveHasPendingReinforcements = RemainingReinforcementWaves > 0;
            NextReinforcementTriggerAliveCount = RemainingReinforcementWaves > 0
                ? Math.Max(3, (int)Math.Floor(InitialEchelonEnemyCount * 0.45))
                : 0;
        }

        // Выводит независимый отряд подкрепления в свободные незанятые слоты примерно на середине волны (~50–60% зачистки)
        public bool TrySpawnSecondEchelon(BattleWorld world)
        {
            if (RemainingReinforcementWaves <= 0 || world == null)
            {
                return false;
            }

            int alive = world.CountAliveEnemies();
            if (alive > NextReinforcementTriggerAliveCount)
            {
                return false;
            }

            var arcade = BalanceService.Current.Config.Waves.Arcade;
            var scoutCfg = BalanceService.Current.Config.Enemies.Scout;
            var diverCfg = BalanceService.Current.Config.Enemies.Diver;

            int aiTier = EnemyAiCoordinator.GetAiTier(WaveNumber);
            double scoutHp = arcade.ScoutBaseHp + (WaveNumber / 2) * arcade.ScoutHpPerTwoWaves;
            int batchOffset = RemainingReinforcementWaves == 2 ? 20 : 40;

            int spawnedReinforcementScouts = PendingSecondEchelonScouts;
            SpawnReinforcementScouts(world, PendingSecondEchelonScouts, scoutHp, arcade.ScoutPoints, scoutCfg.Width, scoutCfg.Height, aiTier, batchOffset);
            SpawnReinforcementDivers(world, PendingSecondEchelonDivers, arcade.DiverHp, arcade.DiverPoints, diverCfg.Width, diverCfg.Height, aiTier, batchOffset);

            if (spawnedReinforcementScouts > 0)
            {
                world.EnemyAi.NotifyReinforcementSpawned();
            }

            RemainingReinforcementWaves--;
            world.WaveHasPendingReinforcements = RemainingReinforcementWaves > 0;
            if (RemainingReinforcementWaves > 0)
            {
                // Второй (финальный) пул подкрепления на волнах 8+: задаём следующий порог по живому экрану
                PendingSecondEchelonScouts = 3;
                PendingSecondEchelonDivers = 1;
                int totalNow = world.CountAliveEnemies();
                NextReinforcementTriggerAliveCount = Math.Max(2, (int)Math.Floor(totalNow * 0.45));
            }
            else
            {
                PendingSecondEchelonScouts = 0;
                PendingSecondEchelonDivers = 0;
                NextReinforcementTriggerAliveCount = 0;
            }

            return true;
        }

        private static void GetMainWaveCounts(int wave, out int mainScouts, out int mainDivers)
        {
            if (wave <= 1) { mainScouts = 6; mainDivers = 0; return; }
            if (wave == 2) { mainScouts = 7; mainDivers = 1; return; }
            if (wave == 3) { mainScouts = 8; mainDivers = 2; return; }
            if (wave == 4) { mainScouts = 10; mainDivers = 2; return; }
            if (wave == 5) { mainScouts = 10; mainDivers = 3; return; }
            if (wave <= 7) { mainScouts = 12; mainDivers = 3; return; }
            if (wave <= 9) { mainScouts = 12; mainDivers = 4; return; }
            mainScouts = 14;
            mainDivers = 4;
        }

        private void ConfigureIndependentReinforcements(int wave)
        {
            if (wave < 5)
            {
                RemainingReinforcementWaves = 0;
                PendingSecondEchelonScouts = 0;
                PendingSecondEchelonDivers = 0;
                return;
            }

            if (wave <= 7)
            {
                RemainingReinforcementWaves = 1;
                PendingSecondEchelonScouts = wave == 5 ? 3 : 4;
                PendingSecondEchelonDivers = 1;
                return;
            }

            // Волны 8+: два независимых подкрепления для плотного аркадного шквала (до 25–26 врагов за волну)
            RemainingReinforcementWaves = 2;
            PendingSecondEchelonScouts = 4;
            PendingSecondEchelonDivers = 1;
        }

        private WaveFormationType PickFormation(DeterministicRng rng)
        {
            if (ForcedFormation.HasValue)
            {
                return ForcedFormation.Value;
            }

            if (WaveNumber <= 1 || rng == null)
            {
                return WaveFormationType.Line;
            }

            // Выбираем одну из 4 остальных формаций, чтобы волны не повторялись подряд
            int pick = rng.Next(4);
            int candidate = 0;
            for (int i = 0; i < 5; i++)
            {
                var f = (WaveFormationType)i;
                if (f == LastFormation) continue;
                if (candidate == pick) return f;
                candidate++;
            }

            return WaveFormationType.Line;
        }

        private static void SpawnScoutsByFormation(
            BattleWorld world,
            WaveFormationType formation,
            int count,
            double hp,
            int points,
            double width,
            double height,
            int aiTier,
            bool waveHasLeader,
            int columnOffset)
        {
            if (count <= 0) return;

            int leaderIndex = -1;
            if (waveHasLeader)
            {
                double bestScore = double.MaxValue;
                for (int i = 0; i < count; i++)
                {
                    GetScoutSlot(formation, i, count, out double slotCx, out double slotTy, out _);
                    slotCx = ClampCenterX(slotCx);
                    slotTy = ClampTargetY(slotTy);
                    double score = Math.Abs(slotCx - GameConfig.VirtualWidth * 0.5) + slotTy * 0.55;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        leaderIndex = i;
                    }
                }
            }

            // 3 варианта плавного захода по дуге: 0 — веер с верхних углов, 1 — дуга из центра к краям, 2 — косой заход с фланга
            int entryPattern = world.Rng != null ? world.Rng.Next(3) : 0;
            int obliqueSide = world.Rng != null && world.Rng.Next(2) == 0 ? -1 : 1;

            for (int i = 0; i < count; i++)
            {
                GetScoutSlot(formation, i, count, out double cx, out double ty, out int row);
                cx = ClampCenterX(cx);
                ty = ClampTargetY(ty);
                double x = cx - width * 0.5;
                double moveDir = (cx < GameConfig.VirtualWidth * 0.5) ? 1.0 : -1.0;

                int squadId = waveHasLeader ? 1 : 0;
                bool isLeader = waveHasLeader && i == leaderIndex;

                var scout = new ScoutEnemy(row, i + columnOffset, x, -45 - i * 10, width, height, points, hp)
                {
                    BehaviorState = EnemyBehaviorState.Entering,
                    HomeX = x,
                    HomeY = ty,
                    TargetX = x,
                    TargetY = ty,
                    MoveDir = moveDir,
                    ShootTimer = ComputeInitialScoutShootTimer(world, aiTier, i, cx),
                    AiTier = aiTier,
                    SquadId = squadId,
                    IsSquadLeader = isLeader
                };

                ConfigureScoutEntryArc(scout, entryPattern, obliqueSide, i, row, x, ty, width);
                world.AddEnemy(scout);
            }
        }

        private static void ConfigureScoutEntryArc(
            ScoutEnemy scout,
            int entryPattern,
            int obliqueSide,
            int index,
            int row,
            double homeX,
            double homeY,
            double width)
        {
            double arenaCenter = GameConfig.VirtualWidth * 0.5 - width * 0.5;
            bool isLeft = homeX < arenaCenter;
            double duration = 1.45 + (index % 4) * 0.10;
            double startX;
            double startY;
            double ctrlX;
            double ctrlY;

            if (entryPattern == 0)
            {
                // Симметричный веер с левого и правого верхних углов к флангам
                startX = isLeft ? (-18.0 - row * 6.0) : (GameConfig.VirtualWidth + 18.0 - width + row * 6.0);
                startY = -28.0 - (index % 5) * 10.0;
                ctrlX = startX + (homeX - startX) * 0.42;
                ctrlY = homeY + 18.0;
            }
            else if (entryPattern == 1)
            {
                // Мягкая дуга из верхнего центра к краям
                startX = arenaCenter + (homeX - arenaCenter) * 0.25;
                startY = -32.0 - (index % 5) * 9.0;
                double outward = isLeft ? -22.0 : 22.0;
                ctrlX = BattleWorld.ClampX(homeX + outward, width, 16);
                ctrlY = (startY + homeY) * 0.55;
            }
            else
            {
                // Косой заход с одного верхнего фланга
                startX = obliqueSide < 0 ? (-20.0 - (index % 3) * 6.0) : (GameConfig.VirtualWidth + 20.0 - width + (index % 3) * 6.0);
                startY = -28.0 - (index % 5) * 9.0;
                ctrlX = (startX + homeX) * 0.52;
                ctrlY = homeY + 14.0;
            }

            scout.ConfigureEntryArc(startX, startY, ctrlX, ctrlY, duration);
        }

        private static void SpawnReinforcementScouts(
            BattleWorld world,
            int count,
            double hp,
            int points,
            double width,
            double height,
            int aiTier,
            int columnOffset)
        {
            int entryPattern = world.Rng != null ? world.Rng.Next(3) : 0;
            int obliqueSide = world.Rng != null && world.Rng.Next(2) == 0 ? -1 : 1;
            int squadId = world.EnemyAi.WaveHasLeader ? 1 : 0;

            for (int i = 0; i < count; i++)
            {
                FindFreeReinforcementSlot(world, isScout: true, i, out double cx, out double ty, out int row);
                double x = cx - width * 0.5;
                double moveDir = (cx < GameConfig.VirtualWidth * 0.5) ? 1.0 : -1.0;

                // Подкрепления никогда не приводят нового Командира
                var scout = new ScoutEnemy(row, i + columnOffset, x, -45 - i * 12, width, height, points, hp)
                {
                    BehaviorState = EnemyBehaviorState.Entering,
                    HomeX = x,
                    HomeY = ty,
                    TargetX = x,
                    TargetY = ty,
                    MoveDir = moveDir,
                    ShootTimer = ComputeInitialScoutShootTimer(world, aiTier, i, cx),
                    AiTier = aiTier,
                    SquadId = squadId,
                    IsSquadLeader = false
                };

                ConfigureScoutEntryArc(scout, entryPattern, obliqueSide, i, row, x, ty, width);
                world.AddEnemy(scout);
            }
        }

        private static void SpawnReinforcementDivers(
            BattleWorld world,
            int count,
            double hp,
            int points,
            double width,
            double height,
            int aiTier,
            int columnOffset)
        {
            for (int i = 0; i < count; i++)
            {
                FindFreeReinforcementSlot(world, isScout: false, i, out double cx, out double ty, out _);
                double x = cx - width * 0.5;

                world.AddEnemy(new DiverEnemy(i + columnOffset, x, -75 - i * 25, width, height, points, hp)
                {
                    BehaviorState = EnemyBehaviorState.Entering,
                    HomeX = x,
                    HomeY = ty,
                    TargetX = x,
                    TargetY = ty,
                    StateTimer = 1.45 + i * 1.15,
                    AiTier = aiTier
                });
            }
        }

        private static void FindFreeReinforcementSlot(BattleWorld world, bool isScout, int index, out double cx, out double ty, out int row)
        {
            if (isScout)
            {
                double[] xs = { 52.0, 308.0, 102.0, 258.0, 152.0, 208.0 };
                double[] ys = { 114.0, 158.0, 202.0 };

                for (int r = 0; r < ys.Length; r++)
                {
                    for (int c = 0; c < xs.Length; c++)
                    {
                        double candCx = xs[(c + index) % xs.Length];
                        double candTy = ys[r];
                        if (!IsSlotOccupied(world, candCx, candTy, 46.0, 38.0))
                        {
                            cx = candCx;
                            ty = candTy;
                            row = r;
                            return;
                        }
                    }
                }

                cx = xs[index % xs.Length];
                ty = ys[index % ys.Length];
                row = index % ys.Length;
                return;
            }

            double[] diverXs = { 54.0, 306.0, 118.0, 242.0, 180.0 };
            double[] diverYs = { 218.0, 232.0 };
            for (int r = 0; r < diverYs.Length; r++)
            {
                for (int c = 0; c < diverXs.Length; c++)
                {
                    double candCx = diverXs[(c + index) % diverXs.Length];
                    double candTy = diverYs[r];
                    if (!IsSlotOccupied(world, candCx, candTy, 42.0, 38.0))
                    {
                        cx = candCx;
                        ty = candTy;
                        row = 0;
                        return;
                    }
                }
            }

            cx = diverXs[index % diverXs.Length];
            ty = diverYs[0];
            row = 0;
        }

        private static bool IsSlotOccupied(BattleWorld world, double centerX, double targetY, double minDx, double minDy)
        {
            if (world == null)
            {
                return false;
            }

            for (int i = 0; i < world.Enemies.Count; i++)
            {
                var enemy = world.Enemies[i];
                if (!enemy.IsAlive)
                {
                    continue;
                }

                double enemyCx = enemy.X + enemy.Width * 0.5;
                double enemyTargetCx = enemy.TargetX + enemy.Width * 0.5;
                double enemyY = enemy.Y > 0 ? enemy.Y : enemy.TargetY;
                double enemyTargetY = enemy.TargetY;

                bool closeNow = Math.Abs(centerX - enemyCx) < minDx && Math.Abs(targetY - enemyY) < minDy;
                bool closeTarget = Math.Abs(centerX - enemyTargetCx) < minDx && Math.Abs(targetY - enemyTargetY) < minDy;
                if (closeNow || closeTarget)
                {
                    return true;
                }
            }

            return false;
        }

        private static double ComputeInitialScoutShootTimer(BattleWorld world, int aiTier, int idx, double centerX)
        {
            double rand = world?.Rng != null ? world.Rng.NextDouble() : 0.5;

            switch (aiTier)
            {
                case 4:
                    return 0.85 + (idx % 4) * 0.28 + rand * 0.26;
                case 3:
                {
                    double edgeProgress = Math.Abs(centerX - 180.0) / 140.0;
                    return 1.00 + edgeProgress * 0.65 + (rand - 0.5) * 0.30;
                }
                case 2:
                    return (idx % 2 == 0)
                        ? 1.05 + (idx / 2) * 0.45 + rand * 0.12
                        : 1.20 + rand * 1.15;
                default:
                    return 1.05 + rand * 1.45;
            }
        }

        private static void SpawnDiversByFormation(
            BattleWorld world,
            WaveFormationType formation,
            int count,
            double hp,
            int points,
            double width,
            double height,
            int aiTier,
            int columnOffset)
        {
            for (int i = 0; i < count; i++)
            {
                GetDiverSlot(formation, i, count, out double cx, out double ty);
                cx = ClampCenterX(cx);
                ty = ClampTargetY(ty);
                double x = cx - width * 0.5;

                world.AddEnemy(new DiverEnemy(i + columnOffset, x, -80 - i * 25, width, height, points, hp)
                {
                    BehaviorState = EnemyBehaviorState.Entering,
                    HomeX = x,
                    HomeY = ty,
                    TargetX = x,
                    TargetY = ty,
                    StateTimer = 1.45 + i * 1.15,
                    AiTier = aiTier
                });
            }
        }

        // Гарантированно непересекающиеся слоты для 1..14 разведчиков во всех 5 формациях
        internal static void GetScoutSlot(WaveFormationType formation, int idx, int count, out double cx, out double ty, out int row)
        {
            switch (formation)
            {
                case WaveFormationType.VeeWedge:
                {
                    double[] xs = { 180, 132, 228, 88, 272, 48, 312, 180, 132, 228, 88, 272, 48, 312 };
                    double[] ys = { 200, 174, 174, 148, 148, 118, 118, 154, 130, 130, 108, 108, 178, 178 };
                    int slot = idx % xs.Length;
                    row = slot / 4;
                    cx = xs[slot];
                    ty = ys[slot];
                    return;
                }

                case WaveFormationType.FlankPincer:
                {
                    double[] leftXs = { 50, 98, 50, 98, 50, 146, 146 };
                    double[] leftYs = { 116, 136, 160, 180, 204, 154, 198 };
                    bool rightSide = idx % 2 == 1;
                    int slot = (idx / 2) % leftXs.Length;
                    row = slot / 2;
                    cx = rightSide ? (360.0 - leftXs[slot]) : leftXs[slot];
                    ty = leftYs[slot];
                    return;
                }

                case WaveFormationType.EscortDiamond:
                {
                    double[] xs = { 180, 124, 236, 68, 292, 180, 124, 236, 180, 68, 292, 48, 312, 180 };
                    double[] ys = { 112, 136, 136, 162, 162, 162, 186, 186, 204, 208, 208, 114, 114, 246 };
                    int slot = idx % xs.Length;
                    row = slot / 4;
                    cx = xs[slot];
                    ty = ys[slot];
                    return;
                }

                case WaveFormationType.StaggeredEchelon:
                {
                    int rows = count <= 5 ? 1 : (count <= 10 ? 2 : 3);
                    int perRow = (count + rows - 1) / rows;
                    row = Math.Min(rows - 1, idx / perRow);
                    int col = idx - row * perRow;
                    int rowLen = row < rows - 1 ? perRow : count - row * perRow;
                    double leftMargin = row % 2 == 0 ? 50.0 : 62.0;
                    double rightMargin = row % 2 == 0 ? 298.0 : 310.0;
                    cx = rowLen <= 1 ? 180.0 : leftMargin + col * ((rightMargin - leftMargin) / (rowLen - 1));
                    ty = 114.0 + row * 44.0 + (col % 2) * 8.0;
                    return;
                }

                default: // WaveFormationType.Line
                {
                    int rows = count <= 6 ? 1 : (count <= 12 ? 2 : 3);
                    int perRow = (count + rows - 1) / rows;
                    row = Math.Min(rows - 1, idx / perRow);
                    int col = idx - row * perRow;
                    int rowLen = row < rows - 1 ? perRow : count - row * perRow;
                    cx = rowLen <= 1 ? 180.0 : 48.0 + col * (264.0 / (rowLen - 1));
                    ty = rows == 1
                        ? 148.0 + (idx % 2) * 18.0
                        : 114.0 + row * 44.0;
                    return;
                }
            }
        }

        private static void GetDiverSlot(WaveFormationType formation, int idx, int count, out double cx, out double ty)
        {
            double[] fallbackXs = { 62.0, 298.0, 126.0, 234.0 };
            if (count >= 4)
            {
                cx = fallbackXs[idx % fallbackXs.Length];
                ty = 232.0;
                return;
            }

            switch (formation)
            {
                case WaveFormationType.VeeWedge:
                    if (count == 1) { cx = 180.0; ty = 228.0; }
                    else if (count == 2) { cx = idx == 0 ? 78.0 : 282.0; ty = 228.0; }
                    else { cx = idx == 0 ? 68.0 : (idx == 1 ? 180.0 : 292.0); ty = 228.0; }
                    return;

                case WaveFormationType.FlankPincer:
                    if (count == 1) { cx = 180.0; ty = 228.0; }
                    else if (count == 2) { cx = idx == 0 ? 68.0 : 292.0; ty = 228.0; }
                    else { cx = idx == 0 ? 68.0 : (idx == 1 ? 180.0 : 292.0); ty = 228.0; }
                    return;

                case WaveFormationType.EscortDiamond:
                    if (count == 1) { cx = 180.0; ty = 232.0; }
                    else if (count == 2) { cx = idx == 0 ? 124.0 : 236.0; ty = 232.0; }
                    else { cx = idx == 0 ? 86.0 : (idx == 1 ? 180.0 : 274.0); ty = 232.0; }
                    return;

                case WaveFormationType.StaggeredEchelon:
                    if (count == 1) { cx = 92.0; ty = 228.0; }
                    else if (count == 2) { cx = idx == 0 ? 82.0 : 278.0; ty = 228.0; }
                    else { cx = idx == 0 ? 68.0 : (idx == 1 ? 180.0 : 292.0); ty = 228.0; }
                    return;

                default: // Line
                    if (count == 1) { cx = 180.0; ty = 228.0; }
                    else if (count == 2) { cx = idx == 0 ? 94.0 : 266.0; ty = 228.0; }
                    else { cx = 74.0 + idx * 106.0; ty = 228.0; }
                    return;
            }
        }

        internal static double ClampCenterX(double cx)
        {
            if (cx < 48.0) return 48.0;
            if (cx > 312.0) return 312.0;
            return cx;
        }

        internal static double ClampTargetY(double ty)
        {
            if (ty < 110.0) return 110.0;
            if (ty > 246.0) return 246.0;
            return ty;
        }
    }
}
