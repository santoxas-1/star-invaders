using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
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
        [DataMember] public int Difficulty { get; set; }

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

        [DataMember] public PlayerDraftDto Player { get; set; }
        [DataMember] public List<EnemyDraftDto> Enemies { get; set; } = new List<EnemyDraftDto>();
        [DataMember] public List<BulletDraftDto> Bullets { get; set; } = new List<BulletDraftDto>();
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

        // Поля босса
        [DataMember] public int BossPhase { get; set; }
        [DataMember] public int AttackPatternIndex { get; set; }
        [DataMember] public double ChargeProgress { get; set; }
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

    // Версионированный сериализатор черновика боя GameDraft (SchemaVersion + PayloadJson)
    public static class GameDraftSerializer
    {
        public static GameDraft Serialize(GameDraftPayload payload)
        {
            if (payload == null) return null;

            payload.SchemaVersion = GameDraft.CurrentSchemaVersion;
            string json = SerializeJson(payload);

            return new GameDraft
            {
                Id = GameDraft.GetSlotId(payload.IsTutorial),
                SchemaVersion = GameDraft.CurrentSchemaVersion,
                IsTutorial = payload.IsTutorial,
                Difficulty = payload.Difficulty,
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
                draft.SchemaVersion != GameDraft.CurrentSchemaVersion ||
                string.IsNullOrWhiteSpace(draft.PayloadJson))
            {
                return false;
            }

            try
            {
                var serializer = new DataContractJsonSerializer(typeof(GameDraftPayload));
                byte[] bytes = Encoding.UTF8.GetBytes(draft.PayloadJson);
                using (var ms = new MemoryStream(bytes))
                {
                    payload = serializer.ReadObject(ms) as GameDraftPayload;
                }

                if (payload == null || payload.SchemaVersion != GameDraft.CurrentSchemaVersion || payload.Player == null)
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
                    break;

                case DiverEnemy diver:
                    dto.Column = diver.Column;
                    dto.StateTimer = diver.StateTimer;
                    dto.Vx = diver.Vx;
                    dto.Vy = diver.Vy;
                    dto.RotationAngle = diver.RotationAngle;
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
                    break;

                case TutorialBossEnemy boss:
                    dto.BossPhase = boss.Phase;
                    dto.MoveDir = boss.MoveDir;
                    dto.ShootTimer = boss.ShootTimer;
                    dto.AttackPatternIndex = boss.AttackPatternIndex;
                    dto.ChargeProgress = boss.ChargeProgress;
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
                    enemy = new ScoutEnemy(dto.Row, dto.Column, dto.X, dto.Y, dto.Width, dto.Height, dto.Points, dto.MaxHp)
                    {
                        MoveDir = dto.MoveDir,
                        SwayTimer = dto.SwayTimer,
                        ShootTimer = dto.ShootTimer
                    };
                    break;

                case EnemyType.Diver:
                    enemy = new DiverEnemy(dto.Column, dto.X, dto.Y, dto.Width, dto.Height, dto.Points, dto.MaxHp)
                    {
                        StateTimer = dto.StateTimer,
                        Vx = dto.Vx,
                        Vy = dto.Vy,
                        RotationAngle = dto.RotationAngle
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
                        VisualTintIndex = dto.VisualTintIndex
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
            var serializer = new DataContractJsonSerializer(typeof(GameDraftPayload));
            using (var ms = new MemoryStream())
            {
                serializer.WriteObject(ms, payload);
                return Encoding.UTF8.GetString(ms.ToArray());
            }
        }
    }
}
