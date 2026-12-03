using System;
using SpaceInvaders.Models;
using SpaceInvaders.Models.Enemies;

namespace SpaceInvaders.Services
{
    // Координатор тактического ИИ: 4-ступенчатая прогрессия, синхронный строй разведчиков и слоты пикировщиков
    public sealed class EnemyAiCoordinator
    {
        public const double DiverTelegraphStaggerSeconds = 0.55;
        public const double DiverLeadLockRemainingSeconds = 0.35;
        public const double ScoutPreFireSeconds = 0.20;
        public const double MaxScoutAimDegrees = 18.0;
        public const double ScoutSwayAmplitudePx = 9.0;
        public const double ScoutDescentDelaySeconds = 12.0;
        public const double ScoutDescentSpeedPerSecond = 3.5;
        public const double MaxScoutDescentOffsetY = 34.0;
        public const double ScoutMaxSafeBottomY = 285.0;
        public const double ScoutShotWindowSeconds = 0.12;
        public const double ScoutDisruptSeconds = 1.30;
        public const double ScoutSwoopStaggerSeconds = 2.40;
        public const double ScoutSwoopDurationSeconds = 2.55;
        public const double ScoutSwoopMinIntervalSeconds = 5.50;
        public const double ScoutMaxSwoopBottomY = 278.0;

        private double _timeSinceLastDiverTelegraph = DiverTelegraphStaggerSeconds;
        private double _timeSinceLastScoutSwoop = ScoutSwoopStaggerSeconds;
        private double _scoutShotWindowTimer;
        private int _scoutShotsInWindow;

        public double SquadSwayPhase { get; private set; }
        public double SquadPatrolElapsed { get; private set; }
        public int InitialWaveScoutCount { get; set; }

        public void Reset()
        {
            _timeSinceLastDiverTelegraph = DiverTelegraphStaggerSeconds;
            _timeSinceLastScoutSwoop = ScoutSwoopStaggerSeconds;
            _scoutShotWindowTimer = 0.0;
            _scoutShotsInWindow = 0;
            SquadSwayPhase = 0.0;
            SquadPatrolElapsed = 0.0;
            InitialWaveScoutCount = 0;
        }

        public void OnWaveStarted(int scoutCount)
        {
            _timeSinceLastDiverTelegraph = DiverTelegraphStaggerSeconds;
            _timeSinceLastScoutSwoop = ScoutSwoopStaggerSeconds;
            _scoutShotWindowTimer = 0.0;
            _scoutShotsInWindow = 0;
            SquadSwayPhase = 0.0;
            SquadPatrolElapsed = 0.0;
            InitialWaveScoutCount = scoutCount > 0 ? scoutCount : 0;
        }

        public void RestoreState(double squadSwayPhase, double squadPatrolElapsed, int initialWaveScoutCount)
        {
            SquadSwayPhase = squadSwayPhase >= 0 ? squadSwayPhase : 0.0;
            SquadPatrolElapsed = squadPatrolElapsed >= 0 ? squadPatrolElapsed : 0.0;
            InitialWaveScoutCount = initialWaveScoutCount > 0 ? initialWaveScoutCount : 0;
        }

        public void Step(double dt, BattleWorld world = null)
        {
            if (dt <= 0)
            {
                return;
            }

            _timeSinceLastDiverTelegraph += dt;
            _timeSinceLastScoutSwoop += dt;
            SquadSwayPhase += dt * 1.45;

            if (_scoutShotWindowTimer > 0)
            {
                _scoutShotWindowTimer = Math.Max(0.0, _scoutShotWindowTimer - dt);
                if (_scoutShotWindowTimer <= 0.0)
                {
                    _scoutShotsInWindow = 0;
                }
            }

            if (world == null || HasPatrollingScout(world))
            {
                SquadPatrolElapsed += dt;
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

        public static int GetMaxConcurrentSwoopers(int tier, int waveNumber)
        {
            if (waveNumber < 3 || tier < 2) return 0;
            if (waveNumber >= 6 || tier >= 4) return 2;
            return 1;
        }

        // Разрешает одному из фланговых разведчиков сорваться в дуговой вираж без перегрузки экрана
        public bool TryAcquireSwoopSlot(ScoutEnemy requester, BattleWorld world)
        {
            if (requester == null ||
                world == null ||
                !world.IsEndlessAiEnabled ||
                requester.IsSquadLeader ||
                requester.IsLoopFlyer ||
                requester.IsSwooping ||
                requester.DisruptTimer > 0)
            {
                return false;
            }

            if (_timeSinceLastScoutSwoop < ScoutSwoopStaggerSeconds)
            {
                return false;
            }

            int tier = requester.AiTier > 0 ? requester.AiTier : GetAiTier(world.CurrentWaveNumber);
            int maxActive = GetMaxConcurrentSwoopers(tier, world.CurrentWaveNumber);
            if (maxActive <= 0)
            {
                return false;
            }

            int activeCount = 0;
            for (int i = 0; i < world.Enemies.Count; i++)
            {
                if (world.Enemies[i].IsAlive &&
                    world.Enemies[i] is ScoutEnemy other &&
                    other != requester &&
                    other.IsSwooping)
                {
                    activeCount++;
                }
            }

            if (activeCount >= maxActive)
            {
                return false;
            }

            _timeSinceLastScoutSwoop = 0.0;
            return true;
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

                // Если исходное место безопасно и свободно — отдаём ему безусловный приоритет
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
    }
}
