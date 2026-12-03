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
