using System;
using SpaceInvaders.Models;
using SpaceInvaders.Models.Enemies;

namespace SpaceInvaders.Services
{
    // Генератор корабельных волн бесконечного аркадного режима с поддержкой 2 эшелонов на 5+ волнах
    public class ArcadeWaveDirector
    {
        public const double WaveBannerDurationSeconds = 1.85;

        public int WaveNumber { get; private set; }
        public WaveFormationType LastFormation { get; private set; } = WaveFormationType.Line;
        public double WaveBannerTimer { get; private set; }
        public WaveFormationType? ForcedFormation { get; set; }

        public bool HasPendingEchelon { get; private set; }
        public int InitialEchelonEnemyCount { get; private set; }
        public int PendingSecondEchelonScouts { get; private set; }
        public int PendingSecondEchelonDivers { get; private set; }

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
            int pendingSecondEchelonDivers = 0)
        {
            WaveNumber = waveNumber > 0 ? waveNumber : 0;
            LastFormation = Enum.IsDefined(typeof(WaveFormationType), formation)
                ? formation
                : WaveFormationType.Line;
            WaveBannerTimer = bannerTimer > 0 ? Math.Min(WaveBannerDurationSeconds, bannerTimer) : 0;
            HasPendingEchelon = hasPendingEchelon && (pendingSecondEchelonScouts > 0 || pendingSecondEchelonDivers > 0);
            InitialEchelonEnemyCount = initialEchelonEnemyCount > 0 ? initialEchelonEnemyCount : 0;
            PendingSecondEchelonScouts = pendingSecondEchelonScouts > 0 ? pendingSecondEchelonScouts : 0;
            PendingSecondEchelonDivers = pendingSecondEchelonDivers > 0 ? pendingSecondEchelonDivers : 0;
        }

        public void Reset()
        {
            WaveNumber = 0;
            LastFormation = WaveFormationType.Line;
            WaveBannerTimer = 0;
            ForcedFormation = null;
            HasPendingEchelon = false;
            InitialEchelonEnemyCount = 0;
            PendingSecondEchelonScouts = 0;
            PendingSecondEchelonDivers = 0;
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

            int totalScouts;
            int totalDivers;
            int firstScouts;
            int firstDivers;

            if (WaveNumber >= 5)
            {
                totalScouts = Math.Min(8, 5 + (WaveNumber - 4) / 2);
                totalDivers = WaveNumber >= 8 ? 4 : 3;
                firstScouts = totalScouts >= 8 ? 5 : 4;
                firstDivers = (totalDivers >= 4 || WaveNumber >= 6) ? 2 : 1;
            }
            else
            {
                totalScouts = Math.Min(arcade.MaxScouts, arcade.BaseScouts + WaveNumber);
                totalDivers = WaveNumber >= arcade.DiverStartWave
                    ? Math.Min(arcade.MaxDivers, WaveNumber - 1)
                    : 0;
                firstScouts = totalScouts;
                firstDivers = totalDivers;
            }

            int secondScouts = Math.Max(0, totalScouts - firstScouts);
            int secondDivers = Math.Max(0, totalDivers - firstDivers);

            world.EnemyAi.OnWaveStarted(totalScouts);

            SpawnScoutsByFormation(world, formation, firstScouts, scoutHp, arcade.ScoutPoints, scoutCfg.Width, scoutCfg.Height, aiTier, columnOffset: 0);

            if (firstDivers > 0)
            {
                SpawnDiversByFormation(world, formation, firstDivers, arcade.DiverHp, arcade.DiverPoints, diverCfg.Width, diverCfg.Height, aiTier, columnOffset: 0);
            }

            if (secondScouts > 0 || secondDivers > 0)
            {
                HasPendingEchelon = true;
                InitialEchelonEnemyCount = firstScouts + firstDivers;
                PendingSecondEchelonScouts = secondScouts;
                PendingSecondEchelonDivers = secondDivers;
            }
            else
            {
                HasPendingEchelon = false;
                InitialEchelonEnemyCount = 0;
                PendingSecondEchelonScouts = 0;
                PendingSecondEchelonDivers = 0;
            }
        }

        // Выводит 2-й эшелон подкрепления с флангов, когда сбито ~70% первого эшелона
        public bool TrySpawnSecondEchelon(BattleWorld world)
        {
            if (!HasPendingEchelon || world == null)
            {
                return false;
            }

            int alive = world.CountAliveEnemies();
            int triggerThreshold = Math.Max(1, (int)Math.Floor(InitialEchelonEnemyCount * 0.30));
            if (alive > triggerThreshold)
            {
                return false;
            }

            var arcade = BalanceService.Current.Config.Waves.Arcade;
            var scoutCfg = BalanceService.Current.Config.Enemies.Scout;
            var diverCfg = BalanceService.Current.Config.Enemies.Diver;

            int aiTier = EnemyAiCoordinator.GetAiTier(WaveNumber);
            double scoutHp = arcade.ScoutBaseHp + (WaveNumber / 2) * arcade.ScoutHpPerTwoWaves;
            WaveFormationType echelonFormation = LastFormation == WaveFormationType.FlankPincer
                ? WaveFormationType.StaggeredEchelon
                : WaveFormationType.FlankPincer;

            if (PendingSecondEchelonScouts > 0)
            {
                SpawnScoutsByFormation(world, echelonFormation, PendingSecondEchelonScouts, scoutHp, arcade.ScoutPoints, scoutCfg.Width, scoutCfg.Height, aiTier, columnOffset: 10);
            }

            if (PendingSecondEchelonDivers > 0)
            {
                SpawnDiversByFormation(world, WaveFormationType.FlankPincer, PendingSecondEchelonDivers, arcade.DiverHp, arcade.DiverPoints, diverCfg.Width, diverCfg.Height, aiTier, columnOffset: 4);
            }

            HasPendingEchelon = false;
            PendingSecondEchelonScouts = 0;
            PendingSecondEchelonDivers = 0;
            return true;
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
            int columnOffset)
        {
            for (int i = 0; i < count; i++)
            {
                GetScoutSlot(formation, i, count, out double cx, out double ty, out int row);
                cx = ClampCenterX(cx);
                ty = ClampTargetY(ty);
                double x = cx - width * 0.5;
                double moveDir = (cx < GameConfig.VirtualWidth * 0.5) ? 1.0 : -1.0;

                world.AddEnemy(new ScoutEnemy(row, i + columnOffset, x, -45 - i * 12, width, height, points, hp)
                {
                    BehaviorState = EnemyBehaviorState.Entering,
                    HomeX = x,
                    HomeY = ty,
                    TargetX = x,
                    TargetY = ty,
                    MoveDir = moveDir,
                    ShootTimer = ComputeInitialScoutShootTimer(world, aiTier, i, cx),
                    AiTier = aiTier
                });
            }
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

        private static void GetScoutSlot(WaveFormationType formation, int idx, int count, out double cx, out double ty, out int row)
        {
            switch (formation)
            {
                case WaveFormationType.VeeWedge:
                {
                    row = idx / 2;
                    if (idx == 0)
                    {
                        cx = 180.0;
                        ty = 204.0;
                    }
                    else
                    {
                        int pairIndex = (idx + 1) / 2;
                        double side = (idx % 2 == 1) ? -1.0 : 1.0;
                        cx = 180.0 + side * Math.Min(134.0, pairIndex * 46.0);
                        ty = 204.0 - pairIndex * 24.0;
                    }
                    return;
                }

                case WaveFormationType.FlankPincer:
                {
                    bool rightSide = idx % 2 == 1;
                    int slot = idx / 2;
                    row = slot;
                    double baseLeft = 50.0 + (slot % 2) * 46.0;
                    double baseRight = 310.0 - (slot % 2) * 46.0;
                    cx = rightSide ? baseRight : baseLeft;
                    ty = 136.0 + slot * 34.0;
                    return;
                }

                case WaveFormationType.EscortDiamond:
                {
                    double[] xs = { 180.0, 108.0, 252.0, 74.0, 286.0, 180.0 };
                    double[] ys = { 128.0, 152.0, 152.0, 186.0, 186.0, 214.0 };
                    int slot = idx % xs.Length;
                    row = slot / 2;
                    cx = xs[slot];
                    ty = ys[slot];
                    return;
                }

                case WaveFormationType.StaggeredEchelon:
                {
                    int perRow = Math.Max(1, (count + 1) / 2);
                    row = idx / perRow;
                    int col = idx % perRow;
                    double span = Math.Max(0.0, 210.0);
                    double startX = row == 0 ? 54.0 : 78.0;
                    double stepX = perRow > 1 ? span / (perRow - 1) : 0.0;
                    cx = perRow == 1 ? (row == 0 ? 156.0 : 204.0) : startX + col * stepX;
                    ty = (row == 0 ? 136.0 : 176.0) + col * 12.0;
                    return;
                }

                default: // WaveFormationType.Line
                {
                    if (count <= 6)
                    {
                        row = 0;
                        double span = 264.0;
                        cx = count == 1 ? 180.0 : 48.0 + idx * (span / (count - 1));
                        ty = 152.0 + (idx % 2) * 26.0;
                    }
                    else
                    {
                        int perRow = (count + 1) / 2;
                        row = idx / perRow;
                        int col = idx % perRow;
                        int rowLen = row == 0 ? perRow : count - perRow;
                        cx = rowLen <= 1 ? 180.0 : 48.0 + col * (264.0 / (rowLen - 1));
                        ty = row == 0 ? 142.0 : 182.0;
                    }
                    return;
                }
            }
        }

        private static void GetDiverSlot(WaveFormationType formation, int idx, int count, out double cx, out double ty)
        {
            switch (formation)
            {
                case WaveFormationType.VeeWedge:
                    if (count == 1) { cx = 180.0; ty = 152.0; }
                    else if (count == 2) { cx = idx == 0 ? 82.0 : 278.0; ty = 210.0; }
                    else { cx = idx == 0 ? 82.0 : (idx == 1 ? 180.0 : 278.0); ty = idx == 1 ? 144.0 : 210.0; }
                    return;

                case WaveFormationType.FlankPincer:
                    if (count == 1) { cx = 180.0; ty = 208.0; }
                    else if (count == 2) { cx = idx == 0 ? 68.0 : 292.0; ty = 208.0; }
                    else { cx = idx == 0 ? 68.0 : (idx == 1 ? 180.0 : 292.0); ty = 208.0; }
                    return;

                case WaveFormationType.EscortDiamond:
                    if (count == 1) { cx = 180.0; ty = 174.0; }
                    else if (count == 2) { cx = idx == 0 ? 144.0 : 216.0; ty = 174.0; }
                    else { cx = idx == 0 ? 114.0 : (idx == 1 ? 180.0 : 246.0); ty = 174.0; }
                    return;

                case WaveFormationType.StaggeredEchelon:
                    if (count == 1) { cx = 92.0; ty = 212.0; }
                    else if (count == 2) { cx = idx == 0 ? 92.0 : 268.0; ty = 212.0; }
                    else { cx = idx == 0 ? 76.0 : (idx == 1 ? 180.0 : 284.0); ty = 212.0; }
                    return;

                default: // Line
                    if (count == 1) { cx = 180.0; ty = 212.0; }
                    else if (count == 2) { cx = idx == 0 ? 104.0 : 256.0; ty = 212.0; }
                    else { cx = 84.0 + idx * 96.0; ty = 212.0; }
                    return;
            }
        }

        private static double ClampCenterX(double cx)
        {
            if (cx < 44.0) return 44.0;
            if (cx > 316.0) return 316.0;
            return cx;
        }

        private static double ClampTargetY(double ty)
        {
            if (ty < 126.0) return 126.0;
            if (ty > 218.0) return 218.0;
            return ty;
        }
    }
}
