using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading;
using SpaceInvaders.Models;
using SpaceInvaders.Models.Enemies;

namespace SpaceInvaders.Services
{
    [DataContract]
    public class GameDraftPayload
    {
        [DataMember] public int SchemaVersion { get; set; } = GameDraft.CurrentSchemaVersion;
        [DataMember] public bool IsTutorial { get; set; }
        [DataMember] public int TutorialStage { get; set; }
        [DataMember] public int ArcadeWaveNumber { get; set; }
        [DataMember] public int Score { get; set; }

        [DataMember] public double StageTimer { get; set; }
        [DataMember] public double QuietAfterDialogTimer { get; set; }
        [DataMember] public double FlightDistance { get; set; }
        [DataMember] public bool HasTouchedInFlightCheck { get; set; }
        [DataMember] public bool FlightPromptShown { get; set; }
        [DataMember] public bool SaidDiverWarning { get; set; }
        [DataMember] public bool Wave1Reinforced { get; set; }
        [DataMember] public bool Wave2Reinforced { get; set; }
        [DataMember] public bool EmpHitApplied { get; set; }
        [DataMember] public double BossOverchargeProgress { get; set; }
        [DataMember] public double HyperjumpProgress { get; set; }

        [DataMember] public string CurrentDialogKey { get; set; }
        [DataMember] public int CurrentDialogMood { get; set; }
        [DataMember] public double DialogVisibleTimer { get; set; }
        [DataMember] public bool HighlightHealthBar { get; set; }
        [DataMember] public bool HighlightShieldBar { get; set; }
        [DataMember] public bool HighlightPauseButton { get; set; }

        // Поля схемы v2: воспроизводимый RNG, последняя формация и таймер баннера волны
        [DataMember] public ulong RngSeed { get; set; }
        [DataMember] public ulong RngState { get; set; }
        [DataMember] public bool HasRngState { get; set; }
        [DataMember] public int LastFormation { get; set; }
        [DataMember] public double WaveBannerTimer { get; set; }

        // Поля схемы v3/v4: подкрепления волны и синхронный строй разведчиков
        [DataMember] public bool HasPendingEchelon { get; set; }
        [DataMember] public int InitialEchelonEnemyCount { get; set; }
        [DataMember] public int PendingSecondEchelonScouts { get; set; }
        [DataMember] public int PendingSecondEchelonDivers { get; set; }
        [DataMember] public int RemainingReinforcementWaves { get; set; }
        [DataMember] public int NextReinforcementTriggerAliveCount { get; set; }
        [DataMember] public double SquadSwayPhase { get; set; }
        [DataMember] public double SquadPatrolElapsed { get; set; }
        [DataMember] public int InitialWaveScoutCount { get; set; }

        // Поля схемы v6: автономный рой Разведчиков (Командир, ритм, перестроения и единый планировщик вылазок)
        [DataMember] public bool WaveHasLeader { get; set; }
        [DataMember] public double LeaderDisruptRemaining { get; set; }
        [DataMember] public double WaveFireSequencePhase { get; set; }
        [DataMember] public int CurrentFormation { get; set; }
        [DataMember] public bool IsReforming { get; set; }
        [DataMember] public double ReformTimer { get; set; }
        [DataMember] public double ReformTelegraphTimer { get; set; }
        [DataMember] public int ReformUsedCount { get; set; }
        [DataMember] public int ReformTargetFormation { get; set; }
        [DataMember] public bool PendingReinforcementReform { get; set; }
        [DataMember] public double LastReformCompletedElapsed { get; set; } = -100.0;
        [DataMember] public double SwoopPauseRemaining { get; set; }
        [DataMember] public int LastSwoopKind { get; set; }
        [DataMember] public int NextSwoopPairId { get; set; }

        [DataMember] public PlayerDraftDto Player { get; set; }
        [DataMember] public List<EnemyDraftDto> Enemies { get; set; } = new List<EnemyDraftDto>();
        [DataMember] public List<BulletDraftDto> Bullets { get; set; } = new List<BulletDraftDto>();
        [DataMember] public List<PelmeniProjectileDraftDto> PelmeniProjectiles { get; set; } = new List<PelmeniProjectileDraftDto>();

        // Поля схемы v7: Галактическая карта секторов и усиления экспедиции
        [DataMember] public SectorExpeditionDraftDto Expedition { get; set; }

        // Поле схемы v8: забег изменён настройками разработчика, рекорды не отправляются
        [DataMember] public bool IsDevModifiedRun { get; set; }

        // Поля схемы v9: кошелёк жетонов забега, ветки/модули магазина и флаг дропа волны
        [DataMember] public int RunTokens { get; set; }
        [DataMember] public int RunTokensEarned { get; set; }
        [DataMember] public int RunTokensSpent { get; set; }
        [DataMember] public bool WaveDroppedAnyLoot { get; set; }

        // Поле схемы v10: позиция боевого трека в кадрах для «Продолжить» из главного меню
        [DataMember] public int BattleMusicFrame { get; set; }
    }

    [DataContract]
    public class SectorExpeditionDraftDto
    {
        [DataMember] public bool IsExpedition { get; set; }
        [DataMember] public ulong MapSeed { get; set; }
        [DataMember] public int LoopIndex { get; set; }
        [DataMember] public ulong RewardRngSeed { get; set; }
        [DataMember] public ulong RewardRngState { get; set; }
        [DataMember] public int CurrentNodeId { get; set; }
        [DataMember] public List<int> VisitedNodeIds { get; set; } = new List<int>();
        [DataMember] public int SectorWaveIndex { get; set; }
        [DataMember] public int SectorWaveCount { get; set; }
        [DataMember] public bool TookHullDamageInSector { get; set; }
        [DataMember] public int SectorStartScore { get; set; }
        [DataMember] public bool HasSeenMapIntroPan { get; set; }
        [DataMember] public int Phase { get; set; }
        [DataMember] public List<int> PendingBuffOffers { get; set; } = new List<int>();
        [DataMember] public int[] BuffStacks { get; set; }
        [DataMember] public double BaseMaxHp { get; set; }
        [DataMember] public double BaseMaxShield { get; set; }
        [DataMember] public double BaseSpeed { get; set; }
        [DataMember] public double BaseShieldRegenDelay { get; set; }
        [DataMember] public int[] ShopBranchLevels { get; set; }
        [DataMember] public bool HasMultiBarrelModule { get; set; }
        [DataMember] public bool HasChainArcModule { get; set; }
        [DataMember] public int LastRewardedSectorWaveIndex { get; set; }

        // Поля схемы v11: события «Неизвестный сигнал (?)» и засада
        [DataMember] public int ActiveUnknownSignalKind { get; set; }
        [DataMember] public bool IsUnknownSignalAmbush { get; set; }
        [DataMember] public int PendingAmbushRewardTokens { get; set; }
        [DataMember] public bool PendingAmbushGrantsBuff { get; set; }
    }

    [DataContract]
    public class PlayerDraftDto
    {
        [DataMember] public double X { get; set; }
        [DataMember] public double Y { get; set; }
        [DataMember] public double Hp { get; set; }
        [DataMember] public double MaxHp { get; set; }
        [DataMember] public double Shield { get; set; }
        [DataMember] public double MaxShield { get; set; }
        [DataMember] public double TimeSinceLastHit { get; set; }
        [DataMember] public bool WeaponsEnabled { get; set; }
        [DataMember] public bool WeaponsFried { get; set; }
        [DataMember] public bool ShieldsFried { get; set; }
    }

    [DataContract]
    public class EnemyDraftDto
    {
        [DataMember] public int EnemyType { get; set; }
        [DataMember] public double X { get; set; }
        [DataMember] public double Y { get; set; }
        [DataMember] public double Width { get; set; }
        [DataMember] public double Height { get; set; }
        [DataMember] public int Points { get; set; }
        [DataMember] public double Hp { get; set; }
        [DataMember] public double MaxHp { get; set; }
        [DataMember] public int BehaviorState { get; set; }
        [DataMember] public double TargetX { get; set; }
        [DataMember] public double TargetY { get; set; }
        [DataMember] public bool IsInvulnerable { get; set; }

        // Поля разведчика и пикировщика
        [DataMember] public int Row { get; set; }
        [DataMember] public int Column { get; set; }
        [DataMember] public double MoveDir { get; set; }
        [DataMember] public double SwayTimer { get; set; }
        [DataMember] public double ShootTimer { get; set; }
        [DataMember] public double StateTimer { get; set; }
        [DataMember] public double Vx { get; set; }
        [DataMember] public double Vy { get; set; }
        [DataMember] public double RotationAngle { get; set; }

        // Поля ИИ схемы v2/v3/v5
        [DataMember] public int AiTier { get; set; }
        [DataMember] public double PreFireTimer { get; set; }
        [DataMember] public double HomeX { get; set; }
        [DataMember] public double HomeY { get; set; }
        [DataMember] public bool LeadLocked { get; set; }
        [DataMember] public int CrossPairSide { get; set; }
        [DataMember] public double SwayPhase { get; set; }
        [DataMember] public double PatrolRampTimer { get; set; }
        [DataMember] public int SquadId { get; set; }
        [DataMember] public bool IsSquadLeader { get; set; }
        [DataMember] public double DisruptTimer { get; set; }
        [DataMember] public double DisruptVx { get; set; }
        [DataMember] public bool IsLoopFlyer { get; set; }
        [DataMember] public double LoopPhase { get; set; }
        [DataMember] public bool IsSwooping { get; set; }
        [DataMember] public double SwoopTimer { get; set; }
        [DataMember] public double SwoopDuration { get; set; }
        [DataMember] public double SwoopCooldown { get; set; }
        [DataMember] public double SwoopSide { get; set; }
        [DataMember] public double SwoopStartX { get; set; }
        [DataMember] public double SwoopStartY { get; set; }
        [DataMember] public bool SwoopShotFired { get; set; }

        // Поля ИИ схемы v6 (дуги влёта, перестроение, 3 вида вылазок, разворот носа на цель)
        [DataMember] public double EntryProgress { get; set; }
        [DataMember] public double EntryDuration { get; set; }
        [DataMember] public double EntryStartX { get; set; }
        [DataMember] public double EntryStartY { get; set; }
        [DataMember] public double EntryControlX { get; set; }
        [DataMember] public double EntryControlY { get; set; }
        [DataMember] public bool IsParticipatingInReform { get; set; }
        [DataMember] public double ReformStartX { get; set; }
        [DataMember] public double ReformStartY { get; set; }
        [DataMember] public double ReformTargetX { get; set; }
        [DataMember] public double ReformTargetY { get; set; }
        [DataMember] public int SwoopKind { get; set; }
        [DataMember] public int SwoopShotCount { get; set; }
        [DataMember] public double ReturnHomeX { get; set; }
        [DataMember] public double ReturnHomeY { get; set; }
        [DataMember] public int SwoopPairId { get; set; }
        [DataMember] public double AimAngleDegrees { get; set; }

        // Поля астероида
        [DataMember] public int AsteroidKind { get; set; }
        [DataMember] public int VariantIndex { get; set; }
        [DataMember] public double EnterSpeed { get; set; }
        [DataMember] public double CruiseVx { get; set; }
        [DataMember] public double CruiseVy { get; set; }
        [DataMember] public double BurstTimer { get; set; }
        [DataMember] public double RotationSpeed { get; set; }
        [DataMember] public bool FlipX { get; set; }
        [DataMember] public bool FlipY { get; set; }
        [DataMember] public int VisualTintIndex { get; set; }
        [DataMember] public bool IsAmbientHazard { get; set; }

        // Поля босса и грузового конвоя
        [DataMember] public int BossPhase { get; set; }
        [DataMember] public int AttackPatternIndex { get; set; }
        [DataMember] public double ChargeProgress { get; set; }
        [DataMember] public int ConvoyPassesRemaining { get; set; }

        // Поля Хомяка-попрыгуна и Матрёны-Пельменницы (схема v12)
        [DataMember] public int HopperMode { get; set; }
        [DataMember] public bool IsSummoned { get; set; }
        [DataMember] public bool CanSteal { get; set; }
        [DataMember] public int NormalAttacksCompleted { get; set; }
        [DataMember] public int StolenTokens { get; set; }
        [DataMember] public bool IsHopping { get; set; }
        [DataMember] public double HopElapsed { get; set; }
        [DataMember] public double HopDuration { get; set; }
        [DataMember] public double HopStartX { get; set; }
        [DataMember] public double HopStartY { get; set; }
        [DataMember] public double HopEndX { get; set; }
        [DataMember] public double HopEndY { get; set; }
        [DataMember] public double HopArcHeight { get; set; }
        [DataMember] public double BossThrowTimer { get; set; }
        [DataMember] public double BossDwellTimer { get; set; }
        [DataMember] public bool BossIsJumping { get; set; }
        [DataMember] public double BossJumpElapsed { get; set; }
        [DataMember] public double BossJumpDuration { get; set; }
        [DataMember] public double BossJumpStartX { get; set; }
        [DataMember] public double BossJumpStartY { get; set; }
        [DataMember] public double BossJumpEndX { get; set; }
        [DataMember] public double BossJumpEndY { get; set; }
        [DataMember] public double BossJumpArcHeight { get; set; }
        [DataMember] public int PerchIndex { get; set; }
        [DataMember] public bool SummonsTriggered { get; set; }
        [DataMember] public double ScalingMultiplier { get; set; }
    }

    [DataContract]
    public class BulletDraftDto
    {
        [DataMember] public double X { get; set; }
        [DataMember] public double Y { get; set; }
        [DataMember] public double Width { get; set; }
        [DataMember] public double Height { get; set; }
        [DataMember] public double VelocityX { get; set; }
        [DataMember] public double VelocityY { get; set; }
        [DataMember] public double Damage { get; set; }
        [DataMember] public int Kind { get; set; }
        [DataMember] public bool IsFromPlayer { get; set; }
    }

    [DataContract]
    public class PelmeniProjectileDraftDto
    {
        [DataMember] public int Kind { get; set; }
        [DataMember] public double X { get; set; }
        [DataMember] public double Y { get; set; }
        [DataMember] public double Width { get; set; }
        [DataMember] public double Height { get; set; }
        [DataMember] public double VelocityX { get; set; }
        [DataMember] public double VelocityY { get; set; }
        [DataMember] public double Gravity { get; set; }
        [DataMember] public double Damage { get; set; }
        [DataMember] public double Hp { get; set; }
        [DataMember] public double MaxHp { get; set; }
        [DataMember] public double Age { get; set; }
        [DataMember] public double FlightSeconds { get; set; }
        [DataMember] public double LifetimeSeconds { get; set; }
        [DataMember] public int SplitCount { get; set; }
    }

    // Версионированный сериализатор черновика боя GameDraft с мягкой миграцией схем v1 -> v2
    public static class GameDraftSerializer
    {
        private static readonly ThreadLocal<DataContractJsonSerializer> PayloadSerializer =
            new ThreadLocal<DataContractJsonSerializer>(() => new DataContractJsonSerializer(typeof(GameDraftPayload)));

        public static GameDraft Serialize(GameDraftPayload payload)
        {
            if (payload == null) return null;

            payload.SchemaVersion = GameDraft.CurrentSchemaVersion;
            if (payload.Enemies == null) payload.Enemies = new List<EnemyDraftDto>();
            if (payload.Bullets == null) payload.Bullets = new List<BulletDraftDto>();
            if (payload.PelmeniProjectiles == null) payload.PelmeniProjectiles = new List<PelmeniProjectileDraftDto>();

            string json = SerializeJson(payload);

            return new GameDraft
            {
                Id = GameDraft.GetSlotId(payload.IsTutorial),
                SchemaVersion = GameDraft.CurrentSchemaVersion,
                IsTutorial = payload.IsTutorial,
                Score = payload.Score,
                Lives = payload.Player != null ? (int)Math.Ceiling(payload.Player.Hp) : 0,
                Wave = payload.IsTutorial ? payload.TutorialStage : Math.Max(1, payload.ArcadeWaveNumber),
                PlayerX = payload.Player?.X ?? 0,
                PayloadJson = json,
                SavedAtUtc = DateTime.UtcNow.ToString("o")
            };
        }

        public static bool TryDeserialize(GameDraft draft, out GameDraftPayload payload)
        {
            payload = null;
            if (draft == null ||
                draft.SchemaVersion < GameDraft.MinSupportedSchemaVersion ||
                draft.SchemaVersion > GameDraft.CurrentSchemaVersion ||
                string.IsNullOrWhiteSpace(draft.PayloadJson))
            {
                return false;
            }

            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(draft.PayloadJson);
                using (var ms = new MemoryStream(bytes))
                {
                    payload = PayloadSerializer.Value.ReadObject(ms) as GameDraftPayload;
                }

                if (payload == null ||
                    payload.Player == null ||
                    payload.SchemaVersion < GameDraft.MinSupportedSchemaVersion ||
                    payload.SchemaVersion > GameDraft.CurrentSchemaVersion ||
                    payload.SchemaVersion != draft.SchemaVersion)
                {
                    payload = null;
                    return false;
                }

                if (payload.Enemies == null) payload.Enemies = new List<EnemyDraftDto>();
                if (payload.Bullets == null) payload.Bullets = new List<BulletDraftDto>();
                if (payload.PelmeniProjectiles == null) payload.PelmeniProjectiles = new List<PelmeniProjectileDraftDto>();

                if (payload.SchemaVersion == 1)
                {
                    MigrateV1ToV2(payload);
                }

                if (payload.SchemaVersion == 2)
                {
                    MigrateV2ToV3(payload);
                }

                if (payload.SchemaVersion == 3)
                {
                    MigrateV3ToV4(payload);
                }

                if (payload.SchemaVersion == 4)
                {
                    MigrateV4ToV5(payload);
                }

                if (payload.SchemaVersion == 5)
                {
                    MigrateV5ToV6(payload);
                }

                if (payload.SchemaVersion == 6)
                {
                    MigrateV6ToV7(payload);
                }

                if (payload.SchemaVersion == 7)
                {
                    MigrateV7ToV8(payload);
                }

                if (payload.SchemaVersion == 8)
                {
                    MigrateV8ToV9(payload);
                }

                if (payload.SchemaVersion == 9)
                {
                    MigrateV9ToV10(payload);
                }

                if (payload.SchemaVersion == 10)
                {
                    MigrateV10ToV11(payload);
                }

                if (payload.SchemaVersion == 11)
                {
                    MigrateV11ToV12(payload);
                }

                if (!ValidatePayload(payload))
                {
                    payload = null;
                    return false;
                }

                return true;
            }
            catch
            {
                payload = null;
                return false;
            }
        }

        private static void MigrateV1ToV2(GameDraftPayload payload)
        {
            unchecked
            {
                ulong seed = (ulong)(payload.Score * 1315423911L)
                    ^ ((ulong)payload.ArcadeWaveNumber * 2654435761UL)
                    ^ (ulong)Math.Round(payload.Player.X * 100.0)
                    ^ 0x9E3779B97F4A7C15UL;
                payload.RngSeed = seed;
                payload.RngState = seed;
            }

            payload.HasRngState = true;
            payload.LastFormation = 0;
            payload.WaveBannerTimer = 0;
            payload.SchemaVersion = 2;
        }

        private static void MigrateV2ToV3(GameDraftPayload payload)
        {
            payload.HasPendingEchelon = false;
            payload.InitialEchelonEnemyCount = 0;
            payload.PendingSecondEchelonScouts = 0;
            payload.PendingSecondEchelonDivers = 0;
            payload.SquadSwayPhase = 0;
            payload.SquadPatrolElapsed = 0;
            payload.InitialWaveScoutCount = 0;

            if (payload.Enemies != null)
            {
                for (int i = 0; i < payload.Enemies.Count; i++)
                {
                    var e = payload.Enemies[i];
                    if (e != null && e.HomeX <= 0)
                    {
                        e.HomeX = e.X;
                    }
                    if (e != null && e.HomeY <= 0 && (EnemyType)e.EnemyType == EnemyType.Scout)
                    {
                        e.HomeY = e.TargetY;
                    }
                }
            }

            payload.SchemaVersion = 3;
        }

        private static void MigrateV3ToV4(GameDraftPayload payload)
        {
            payload.RemainingReinforcementWaves = payload.HasPendingEchelon ? 1 : 0;
            payload.NextReinforcementTriggerAliveCount = payload.InitialEchelonEnemyCount > 0
                ? Math.Max(2, (int)Math.Floor(payload.InitialEchelonEnemyCount * 0.45))
                : 0;
            payload.SchemaVersion = 4;
        }

        private static void MigrateV4ToV5(GameDraftPayload payload)
        {
            payload.SchemaVersion = 5;
        }

        private static void MigrateV5ToV6(GameDraftPayload payload)
        {
            payload.CurrentFormation = payload.LastFormation;
            payload.ReformTargetFormation = payload.LastFormation;
            payload.IsReforming = false;
            payload.ReformTimer = 0.0;
            payload.ReformTelegraphTimer = 0.0;
            payload.ReformUsedCount = 0;
            payload.PendingReinforcementReform = false;
            payload.LastReformCompletedElapsed = -100.0;
            payload.SwoopPauseRemaining = EnemyAiCoordinator.InitialSwoopPauseSeconds;
            payload.LastSwoopKind = (int)ScoutSwoopKind.None;
            payload.NextSwoopPairId = 1;
            payload.WaveFireSequencePhase = 0.0;

            bool foundLeader = false;
            double maxDisrupt = 0.0;

            if (payload.Enemies != null)
            {
                for (int i = 0; i < payload.Enemies.Count; i++)
                {
                    var e = payload.Enemies[i];
                    if (e == null || (EnemyType)e.EnemyType != EnemyType.Scout)
                    {
                        continue;
                    }

                    if (e.IsSquadLeader)
                    {
                        if (!foundLeader)
                        {
                            foundLeader = true;
                        }
                        else
                        {
                            // В v6 на волне максимум 1 Командир
                            e.IsSquadLeader = false;
                        }
                    }

                    if (e.DisruptTimer > maxDisrupt)
                    {
                        maxDisrupt = e.DisruptTimer;
                    }

                    if (e.IsLoopFlyer || e.IsSwooping || e.SwoopKind != (int)ScoutSwoopKind.None)
                    {
                        // Устаревших пролётчиков и отменённые вылазки безопасно возвращаем в обычный патруль
                        e.IsLoopFlyer = false;
                        e.IsSwooping = false;
                        e.SwoopKind = (int)ScoutSwoopKind.None;
                        e.SwoopTimer = 0.0;
                        e.SwoopShotCount = 0;
                        e.SwoopPairId = 0;
                        if (e.HomeX <= 0) e.HomeX = e.X;
                        if (e.HomeY <= 0) e.HomeY = e.TargetY > 0 ? e.TargetY : 160.0;
                    }

                    if ((EnemyBehaviorState)e.BehaviorState == EnemyBehaviorState.Entering && e.EntryDuration <= 0.0)
                    {
                        e.EntryStartX = e.X;
                        e.EntryStartY = e.Y;
                        e.EntryControlX = (e.X + e.TargetX) * 0.5;
                        e.EntryControlY = (e.Y + e.TargetY) * 0.5;
                        e.EntryDuration = EnemyAiCoordinator.ScoutDefaultEntryDurationSeconds;
                        e.EntryProgress = 0.0;
                    }
                }
            }

            if (payload.Enemies != null)
            {
                // Нормализуем SquadId для всех Разведчиков мигрированного v5-черновика под единого Командира v6
                int normalizedSquadId = foundLeader ? 1 : 0;
                for (int i = 0; i < payload.Enemies.Count; i++)
                {
                    var e = payload.Enemies[i];
                    if (e != null && (EnemyType)e.EnemyType == EnemyType.Scout)
                    {
                        e.SquadId = normalizedSquadId;
                    }
                }
            }

            payload.WaveHasLeader = foundLeader;
            payload.LeaderDisruptRemaining = maxDisrupt;
            payload.SchemaVersion = 6;
        }

        private static void MigrateV6ToV7(GameDraftPayload payload)
        {
            payload.SchemaVersion = 7;
        }

        // В v8 добавлен только флаг DEV-забега; старые черновики считаются честными
        private static void MigrateV7ToV8(GameDraftPayload payload)
        {
            payload.IsDevModifiedRun = false;
            payload.SchemaVersion = 8;
        }

        // В v9 добавлен кошелёк жетонов забега и 6 веток магазина (по умолчанию 0 жетонов, уровни 1)
        private static void MigrateV8ToV9(GameDraftPayload payload)
        {
            payload.RunTokens = 0;
            payload.RunTokensEarned = 0;
            payload.RunTokensSpent = 0;
            payload.WaveDroppedAnyLoot = false;
            if (payload.Expedition != null)
            {
                payload.Expedition.ShopBranchLevels = new[] { 1, 1, 1, 1, 1, 1 };
                payload.Expedition.HasMultiBarrelModule = false;
                payload.Expedition.HasChainArcModule = false;
            }
            payload.SchemaVersion = 9;
        }

        // В v10 добавлена позиция боевого трека (старые черновики стартуют с начала трека)
        private static void MigrateV9ToV10(GameDraftPayload payload)
        {
            payload.BattleMusicFrame = Math.Max(0, payload.BattleMusicFrame);
            payload.SchemaVersion = 10;
        }

        // В v11 добавлены события «Неизвестный сигнал (?)» и засада (старые RespiteOverlay приземляются на карту)
        private static void MigrateV10ToV11(GameDraftPayload payload)
        {
            if (payload.Expedition != null)
            {
                if (payload.Expedition.Phase == (int)ExpeditionPhase.UnknownSignalOverlay)
                {
                    payload.Expedition.Phase = (int)ExpeditionPhase.SectorMap;
                }
                payload.Expedition.ActiveUnknownSignalKind = 0;
                payload.Expedition.IsUnknownSignalAmbush = false;
                payload.Expedition.PendingAmbushRewardTokens = 0;
                payload.Expedition.PendingAmbushGrantsBuff = false;
            }
            payload.SchemaVersion = 11;
        }

        // В v12 добавлены боевые состояния Хомяка-попрыгуна, Матрёны и их пельменных снарядов
        private static void MigrateV11ToV12(GameDraftPayload payload)
        {
            if (payload.PelmeniProjectiles == null)
            {
                payload.PelmeniProjectiles = new List<PelmeniProjectileDraftDto>();
            }
            payload.SchemaVersion = 12;
        }

        private static bool ValidatePayload(GameDraftPayload payload)
        {
            if (payload == null || payload.Player == null) return false;
            if (payload.Score < 0 || payload.ArcadeWaveNumber < 0) return false;
            if (payload.RunTokens < 0 || payload.RunTokensEarned < 0 || payload.RunTokensSpent < 0) return false;
            if (payload.BattleMusicFrame < 0) return false;

            var p = payload.Player;
            if (!IsFinite(p.X) || !IsFinite(p.Y) || !IsFinite(p.Hp) || !IsFinite(p.MaxHp) || !IsFinite(p.Shield) || !IsFinite(p.MaxShield))
            {
                return false;
            }

            return true;
        }

        private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

        public static EnemyDraftDto ToDto(EnemyBase enemy)
        {
            if (enemy == null || !enemy.IsAlive) return null;

            var dto = new EnemyDraftDto
            {
                EnemyType = (int)enemy.Type,
                X = enemy.X,
                Y = enemy.Y,
                Width = enemy.Width,
                Height = enemy.Height,
                Points = enemy.Points,
                Hp = enemy.Hp,
                MaxHp = enemy.MaxHp,
                BehaviorState = (int)enemy.BehaviorState,
                TargetX = enemy.TargetX,
                TargetY = enemy.TargetY,
                IsInvulnerable = enemy.IsInvulnerable
            };

            switch (enemy)
            {
                case ScoutEnemy scout:
                    dto.Row = scout.Row;
                    dto.Column = scout.Column;
                    dto.MoveDir = scout.MoveDir;
                    dto.SwayTimer = scout.SwayTimer;
                    dto.ShootTimer = scout.ShootTimer;
                    dto.PreFireTimer = scout.PreFireTimer;
                    dto.HomeX = scout.HomeX;
                    dto.HomeY = scout.HomeY;
                    dto.AiTier = scout.AiTier;
                    dto.RotationAngle = scout.RotationAngle;
                    dto.SquadId = scout.SquadId;
                    dto.IsSquadLeader = scout.IsSquadLeader;
                    dto.DisruptTimer = scout.DisruptTimer;
                    dto.DisruptVx = scout.DisruptVx;
                    dto.IsLoopFlyer = scout.IsLoopFlyer;
                    dto.LoopPhase = scout.LoopPhase;
                    dto.IsSwooping = scout.IsSwooping;
                    dto.SwoopTimer = scout.SwoopTimer;
                    dto.SwoopDuration = scout.SwoopDuration;
                    dto.SwoopCooldown = scout.SwoopCooldown;
                    dto.SwoopSide = scout.SwoopSide;
                    dto.SwoopStartX = scout.SwoopStartX;
                    dto.SwoopStartY = scout.SwoopStartY;
                    dto.SwoopShotFired = scout.SwoopShotFired;
                    dto.EntryProgress = scout.EntryProgress;
                    dto.EntryDuration = scout.EntryDuration;
                    dto.EntryStartX = scout.EntryStartX;
                    dto.EntryStartY = scout.EntryStartY;
                    dto.EntryControlX = scout.EntryControlX;
                    dto.EntryControlY = scout.EntryControlY;
                    dto.IsParticipatingInReform = scout.IsParticipatingInReform;
                    dto.ReformStartX = scout.ReformStartX;
                    dto.ReformStartY = scout.ReformStartY;
                    dto.ReformTargetX = scout.ReformTargetX;
                    dto.ReformTargetY = scout.ReformTargetY;
                    dto.SwoopKind = (int)scout.SwoopKind;
                    dto.SwoopShotCount = scout.SwoopShotCount;
                    dto.ReturnHomeX = scout.ReturnHomeX;
                    dto.ReturnHomeY = scout.ReturnHomeY;
                    dto.SwoopPairId = scout.SwoopPairId;
                    dto.AimAngleDegrees = scout.AimAngleDegrees;
                    break;

                case DiverEnemy diver:
                    dto.Column = diver.Column;
                    dto.StateTimer = diver.StateTimer;
                    dto.SwayPhase = diver.SwayPhase;
                    dto.PatrolRampTimer = diver.PatrolRampTimer;
                    dto.Vx = diver.Vx;
                    dto.Vy = diver.Vy;
                    dto.RotationAngle = diver.RotationAngle;
                    dto.HomeX = diver.HomeX;
                    dto.HomeY = diver.HomeY;
                    dto.AiTier = diver.AiTier;
                    dto.LeadLocked = diver.LeadLocked;
                    dto.CrossPairSide = diver.CrossPairSide;
                    break;

                case AsteroidEnemy asteroid:
                    dto.AsteroidKind = (int)asteroid.Kind;
                    dto.VariantIndex = asteroid.VariantIndex;
                    dto.EnterSpeed = asteroid.EnterSpeed;
                    dto.Vx = asteroid.Vx;
                    dto.Vy = asteroid.Vy;
                    dto.CruiseVx = asteroid.CruiseVx;
                    dto.CruiseVy = asteroid.CruiseVy;
                    dto.BurstTimer = asteroid.BurstTimer;
                    dto.RotationAngle = asteroid.RotationAngle;
                    dto.RotationSpeed = asteroid.RotationSpeed;
                    dto.FlipX = asteroid.FlipX;
                    dto.FlipY = asteroid.FlipY;
                    dto.VisualTintIndex = asteroid.VisualTintIndex;
                    dto.IsAmbientHazard = asteroid.IsAmbientHazard;
                    break;

                case TutorialBossEnemy boss:
                    dto.BossPhase = boss.Phase;
                    dto.MoveDir = boss.MoveDir;
                    dto.ShootTimer = boss.ShootTimer;
                    dto.AttackPatternIndex = boss.AttackPatternIndex;
                    dto.ChargeProgress = boss.ChargeProgress;
                    break;

                case HamsterHopperEnemy hamster:
                    dto.HopperMode = (int)hamster.Mode;
                    dto.IsSummoned = hamster.IsSummoned;
                    dto.CanSteal = hamster.CanSteal;
                    dto.NormalAttacksCompleted = hamster.NormalAttacksCompleted;
                    dto.StolenTokens = hamster.StolenTokens;
                    dto.StateTimer = hamster.StateTimer;
                    dto.IsHopping = hamster.IsHopping;
                    dto.HopElapsed = hamster.HopElapsed;
                    dto.HopDuration = hamster.HopDuration;
                    dto.HopStartX = hamster.HopStartX;
                    dto.HopStartY = hamster.HopStartY;
                    dto.HopEndX = hamster.HopEndX;
                    dto.HopEndY = hamster.HopEndY;
                    dto.HopArcHeight = hamster.HopArcHeight;
                    break;

                case MatryonaBossEnemy matryona:
                    dto.BossPhase = matryona.Phase;
                    dto.BossThrowTimer = matryona.ThrowTimer;
                    dto.BossDwellTimer = matryona.DwellTimer;
                    dto.BossIsJumping = matryona.IsJumping;
                    dto.BossJumpElapsed = matryona.JumpElapsed;
                    dto.BossJumpDuration = matryona.JumpDuration;
                    dto.BossJumpStartX = matryona.JumpStartX;
                    dto.BossJumpStartY = matryona.JumpStartY;
                    dto.BossJumpEndX = matryona.JumpEndX;
                    dto.BossJumpEndY = matryona.JumpEndY;
                    dto.BossJumpArcHeight = matryona.JumpArcHeight;
                    dto.PerchIndex = matryona.PerchIndex;
                    dto.SummonsTriggered = matryona.SummonsTriggered;
                    dto.ScalingMultiplier = matryona.ScalingMultiplier;
                    break;

                case ConvoyCargoEnemy convoy:
                    dto.CruiseVx = convoy.CruiseVx;
                    dto.HomeY = convoy.BaseY;
                    dto.SwayPhase = convoy.BobPhase;
                    dto.ConvoyPassesRemaining = convoy.PassesRemaining;
                    break;
            }

            return dto;
        }

        public static EnemyBase FromDto(EnemyDraftDto dto)
        {
            if (dto == null) return null;

            EnemyBase enemy;
            switch ((EnemyType)dto.EnemyType)
            {
                case EnemyType.Scout:
                {
                    ScoutSwoopKind swoopKind = Enum.IsDefined(typeof(ScoutSwoopKind), dto.SwoopKind)
                        ? (ScoutSwoopKind)dto.SwoopKind
                        : ScoutSwoopKind.None;
                    if (swoopKind == ScoutSwoopKind.None && dto.IsSwooping)
                    {
                        swoopKind = ScoutSwoopKind.SingleArc;
                    }

                    var restoredScout = new ScoutEnemy(dto.Row, dto.Column, dto.X, dto.Y, dto.Width, dto.Height, dto.Points, dto.MaxHp)
                    {
                        MoveDir = dto.MoveDir,
                        SwayTimer = dto.SwayTimer,
                        ShootTimer = dto.ShootTimer,
                        PreFireTimer = dto.PreFireTimer,
                        HomeX = dto.HomeX > 0 ? dto.HomeX : dto.TargetX,
                        HomeY = dto.HomeY > 0 ? dto.HomeY : dto.TargetY,
                        AiTier = dto.AiTier,
                        RotationAngle = dto.RotationAngle,
                        SquadId = dto.SquadId,
                        IsSquadLeader = dto.IsSquadLeader,
                        DisruptTimer = dto.DisruptTimer,
                        DisruptVx = dto.DisruptVx,
                        IsLoopFlyer = dto.IsLoopFlyer,
                        LoopPhase = dto.LoopPhase,
                        EntryProgress = dto.EntryProgress,
                        EntryDuration = dto.EntryDuration,
                        EntryStartX = dto.EntryStartX,
                        EntryStartY = dto.EntryStartY,
                        EntryControlX = dto.EntryControlX,
                        EntryControlY = dto.EntryControlY,
                        IsParticipatingInReform = dto.IsParticipatingInReform,
                        ReformStartX = dto.ReformStartX,
                        ReformStartY = dto.ReformStartY,
                        ReformTargetX = dto.ReformTargetX,
                        ReformTargetY = dto.ReformTargetY,
                        SwoopKind = swoopKind,
                        SwoopTimer = dto.SwoopTimer,
                        SwoopDuration = dto.SwoopDuration > 0 ? dto.SwoopDuration : EnemyAiCoordinator.ScoutSingleArcDurationSeconds,
                        SwoopCooldown = dto.SwoopCooldown,
                        SwoopSide = dto.SwoopSide != 0 ? dto.SwoopSide : 1.0,
                        SwoopStartX = dto.SwoopStartX,
                        SwoopStartY = dto.SwoopStartY,
                        ReturnHomeX = dto.ReturnHomeX > 0 ? dto.ReturnHomeX : (dto.HomeX > 0 ? dto.HomeX : dto.TargetX),
                        ReturnHomeY = dto.ReturnHomeY > 0 ? dto.ReturnHomeY : (dto.HomeY > 0 ? dto.HomeY : dto.TargetY),
                        SwoopShotCount = dto.SwoopShotCount > 0 ? dto.SwoopShotCount : (dto.SwoopShotFired ? 1 : 0),
                        SwoopPairId = dto.SwoopPairId
                    };
                    restoredScout.RestoreLatchedAim(dto.AimAngleDegrees, dto.PreFireTimer > 0);
                    enemy = restoredScout;
                    break;
                }

                case EnemyType.Diver:
                    enemy = new DiverEnemy(dto.Column, dto.X, dto.Y, dto.Width, dto.Height, dto.Points, dto.MaxHp)
                    {
                        StateTimer = dto.StateTimer,
                        SwayPhase = dto.SwayPhase,
                        PatrolRampTimer = dto.PatrolRampTimer,
                        Vx = dto.Vx,
                        Vy = dto.Vy,
                        RotationAngle = dto.RotationAngle,
                        HomeX = dto.HomeX > 0 ? dto.HomeX : dto.X,
                        HomeY = dto.HomeY,
                        AiTier = dto.AiTier,
                        LeadLocked = dto.LeadLocked,
                        CrossPairSide = dto.CrossPairSide
                    };
                    break;

                case EnemyType.Asteroid:
                    enemy = new AsteroidEnemy((AsteroidKind)dto.AsteroidKind, dto.VariantIndex, dto.X, dto.Y, dto.Width, dto.Height, dto.Points, dto.MaxHp)
                    {
                        EnterSpeed = dto.EnterSpeed,
                        Vx = dto.Vx,
                        Vy = dto.Vy,
                        CruiseVx = dto.CruiseVx,
                        CruiseVy = dto.CruiseVy,
                        BurstTimer = dto.BurstTimer,
                        RotationAngle = dto.RotationAngle,
                        RotationSpeed = dto.RotationSpeed,
                        FlipX = dto.FlipX,
                        FlipY = dto.FlipY,
                        VisualTintIndex = dto.VisualTintIndex,
                        IsAmbientHazard = dto.IsAmbientHazard
                    };
                    break;

                case EnemyType.TutorialBoss:
                    enemy = new TutorialBossEnemy(dto.X, dto.Y, dto.Width, dto.Height, dto.Points, dto.MaxHp)
                    {
                        Phase = dto.BossPhase,
                        MoveDir = dto.MoveDir,
                        ShootTimer = dto.ShootTimer,
                        AttackPatternIndex = dto.AttackPatternIndex,
                        ChargeProgress = dto.ChargeProgress
                    };
                    break;

                case EnemyType.HamsterHopper:
                {
                    HamsterHopperMode mode = Enum.IsDefined(typeof(HamsterHopperMode), dto.HopperMode)
                        ? (HamsterHopperMode)dto.HopperMode
                        : HamsterHopperMode.Entering;
                    var restoredHamster = new HamsterHopperEnemy(
                        dto.X,
                        dto.Y,
                        dto.Width,
                        dto.Height,
                        dto.Points,
                        dto.MaxHp,
                        dto.IsSummoned)
                    {
                        Mode = mode,
                        CanSteal = dto.CanSteal,
                        NormalAttacksCompleted = dto.NormalAttacksCompleted,
                        StolenTokens = dto.StolenTokens,
                        StateTimer = dto.StateTimer,
                        IsHopping = dto.IsHopping,
                        HopElapsed = dto.HopElapsed,
                        HopDuration = dto.HopDuration,
                        HopStartX = dto.HopStartX,
                        HopStartY = dto.HopStartY,
                        HopEndX = dto.HopEndX,
                        HopEndY = dto.HopEndY,
                        HopArcHeight = dto.HopArcHeight
                    };
                    enemy = restoredHamster;
                    break;
                }

                case EnemyType.MatryonaBoss:
                    enemy = new MatryonaBossEnemy(dto.X, dto.Y, dto.Width, dto.Height, dto.Points, dto.MaxHp)
                    {
                        Phase = dto.BossPhase > 0 ? dto.BossPhase : 1,
                        ThrowTimer = dto.BossThrowTimer,
                        DwellTimer = dto.BossDwellTimer,
                        IsJumping = dto.BossIsJumping,
                        JumpElapsed = dto.BossJumpElapsed,
                        JumpDuration = dto.BossJumpDuration,
                        JumpStartX = dto.BossJumpStartX,
                        JumpStartY = dto.BossJumpStartY,
                        JumpEndX = dto.BossJumpEndX,
                        JumpEndY = dto.BossJumpEndY,
                        JumpArcHeight = dto.BossJumpArcHeight,
                        PerchIndex = dto.PerchIndex,
                        SummonsTriggered = dto.SummonsTriggered,
                        ScalingMultiplier = dto.ScalingMultiplier > 0 ? dto.ScalingMultiplier : 1.0
                    };
                    break;

                case EnemyType.ConvoyCargo:
                    enemy = new ConvoyCargoEnemy(
                        dto.X,
                        dto.Y,
                        dto.CruiseVx != 0 ? dto.CruiseVx : 54.0,
                        dto.Points > 0 ? dto.Points : 120,
                        dto.MaxHp > 0 ? dto.MaxHp : 110.0)
                    {
                        BaseY = dto.HomeY > 0 ? dto.HomeY : dto.Y,
                        BobPhase = dto.SwayPhase,
                        PassesRemaining = dto.ConvoyPassesRemaining > 0 ? dto.ConvoyPassesRemaining : 1
                    };
                    break;

                default:
                    return null;
            }

            enemy.Hp = dto.Hp > 0 ? Math.Min(dto.Hp, enemy.MaxHp) : enemy.MaxHp;
            enemy.BehaviorState = (EnemyBehaviorState)dto.BehaviorState;
            enemy.TargetX = dto.TargetX;
            enemy.TargetY = dto.TargetY;
            enemy.IsInvulnerable = dto.IsInvulnerable;
            return enemy;
        }

        private static string SerializeJson(GameDraftPayload payload)
        {
            using (var ms = new MemoryStream())
            {
                PayloadSerializer.Value.WriteObject(ms, payload);
                return Encoding.UTF8.GetString(ms.ToArray());
            }
        }
    }
}
