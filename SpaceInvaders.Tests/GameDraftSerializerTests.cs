using Microsoft.VisualStudio.TestTools.UnitTesting;
using SpaceInvaders.Models;
using SpaceInvaders.Models.Enemies;
using SpaceInvaders.Services;

namespace SpaceInvaders.Tests
{
    [TestClass]
    public class GameDraftSerializerTests
    {
        [TestMethod]
        public void SerializeAndDeserialize_ArcadeState_PreservesWaveScorePlayerAndEnemies()
        {
            var director = new TutorialDirector();
            var player = new Player(142, 460, 62, 44, 195, 100, 50);
            director.Reset(player, isTutorial: false, deferArcadeStart: false);
            player.Hp = 75;
            player.Shield = 22;
            player.WeaponsEnabled = true;
            director.World.RestoreScore(420);
            director.ArcadeDirector.SetWaveNumber(3);
            director.World.AddBullet(new Bullet(120, 300, 6, 12, -400, true, 0, 10, BulletKind.PlayerLaser));

            var payload = director.ExportDraftPayload(player);
            var draft = GameDraftSerializer.Serialize(payload);

            Assert.IsNotNull(draft);
            Assert.AreEqual(GameDraft.CurrentSchemaVersion, draft.SchemaVersion);
            Assert.IsFalse(draft.IsTutorial);
            Assert.AreEqual(420, draft.Score);
            Assert.AreEqual(3, draft.Wave);

            Assert.IsTrue(GameDraftSerializer.TryDeserialize(draft, out var restored));
            var targetDirector = new TutorialDirector();
            var targetPlayer = new Player(0, 0, 62, 44, 195, 100, 50);
            targetDirector.RestoreDraftPayload(restored, targetPlayer);

            Assert.IsFalse(targetDirector.IsTutorial);
            Assert.AreEqual(TutorialStage.ArcadeEndless, targetDirector.Stage);
            Assert.AreEqual(3, targetDirector.ArcadeWaveNumber);
            Assert.AreEqual(420, targetDirector.Score);
            Assert.AreEqual(75, targetPlayer.Hp, 0.01);
            Assert.AreEqual(22, targetPlayer.Shield, 0.01);
            Assert.AreEqual(142, targetPlayer.X, 0.01);
            Assert.AreEqual(director.Enemies.Count, targetDirector.Enemies.Count);
            Assert.AreEqual(1, targetDirector.Bullets.Count);
        }

        [TestMethod]
        public void SerializeAndDeserialize_TutorialBossState_PreservesStageAndBossPhase()
        {
            var director = new TutorialDirector();
            var player = new Player(150, 480, 62, 44, 195, 100, 100);
            director.DebugJumpTo(DebugMoment.TutorialBossPhase2, player);

            var payload = director.ExportDraftPayload(player);
            var draft = GameDraftSerializer.Serialize(payload);

            Assert.IsTrue(draft.IsTutorial);
            Assert.IsTrue(GameDraftSerializer.TryDeserialize(draft, out var restored));

            var targetDirector = new TutorialDirector();
            var targetPlayer = new Player(0, 0, 62, 44, 195, 100, 100);
            targetDirector.RestoreDraftPayload(restored, targetPlayer);

            Assert.IsTrue(targetDirector.IsTutorial);
            Assert.AreEqual(TutorialStage.BossFight, targetDirector.Stage);
            Assert.IsNotNull(targetDirector.ActiveBoss);
            Assert.AreEqual(2, targetDirector.ActiveBoss.Phase);
            Assert.AreEqual(2000, targetDirector.ActiveBoss.Hp, 0.01);
        }

        [TestMethod]
        public void TryDeserialize_ReturnsFalse_ForIncompatibleSchemaOrInvalidJson()
        {
            var futureDraft = new GameDraft
            {
                SchemaVersion = 999,
                PayloadJson = "{\"SchemaVersion\":999}"
            };
            Assert.IsFalse(GameDraftSerializer.TryDeserialize(futureDraft, out _));

            var corruptDraft = new GameDraft
            {
                SchemaVersion = GameDraft.CurrentSchemaVersion,
                PayloadJson = "{broken"
            };
            Assert.IsFalse(GameDraftSerializer.TryDeserialize(corruptDraft, out _));
        }

        [TestMethod]
        public void TryDeserialize_V1Draft_MigratesToV2WithDeterministicSeed()
        {
            // Arrange
            string v1Json = "{" +
                "\"SchemaVersion\":1," +
                "\"IsTutorial\":false," +
                "\"TutorialStage\":15," +
                "\"ArcadeWaveNumber\":4," +
                "\"Score\":320," +
                "\"Player\":{\"X\":140,\"Y\":480,\"Hp\":80,\"MaxHp\":100,\"Shield\":30,\"MaxShield\":50,\"TimeSinceLastHit\":2.0,\"WeaponsEnabled\":true,\"WeaponsFried\":false,\"ShieldsFried\":false}," +
                "\"Enemies\":[]," +
                "\"Bullets\":[]" +
                "}";
            var v1Draft = new GameDraft
            {
                Id = GameDraft.EndlessDraftId,
                SchemaVersion = 1,
                IsTutorial = false,
                Score = 320,
                Wave = 4,
                PayloadJson = v1Json
            };

            // Act
            bool ok = GameDraftSerializer.TryDeserialize(v1Draft, out var restored);

            // Assert
            Assert.IsTrue(ok, "Legacy v1 draft must migrate cleanly without losing progress.");
            Assert.IsNotNull(restored);
            Assert.AreEqual(GameDraft.CurrentSchemaVersion, restored.SchemaVersion);
            Assert.IsTrue(restored.HasRngState, "Migration v1 -> v2 must seed deterministic RNG.");
            Assert.AreEqual(restored.RngSeed, restored.RngState);
            Assert.AreEqual(4, restored.ArcadeWaveNumber);
            Assert.AreEqual(320, restored.Score);
            Assert.AreEqual(0, restored.LastFormation);
            Assert.AreEqual(0.0, restored.WaveBannerTimer, 0.001);
        }

        [TestMethod]
        public void SerializeAndDeserialize_V4EndlessDraft_PreservesReinforcementQueueAndAiFields()
        {
            // Arrange
            var director = new TutorialDirector();
            var player = new Player(160, 470, 62, 44, 195, 100, 100);
            director.StartEndlessWaveForDebug(player, waveNumber: 8, seed: 987654321UL, forcedFormation: WaveFormationType.FlankPincer);
            director.World.Rng.Next(100);
            director.World.EnemyAi.Step(2.0, director.World);
            var firstScout = director.Enemies[0] as ScoutEnemy;
            Assert.IsNotNull(firstScout, "Wave should contain at least one ScoutEnemy.");
            firstScout.PreFireTimer = 0.14;
            firstScout.HomeX = 72.5;
            firstScout.HomeY = 148.0;
            firstScout.SquadId = 1;
            firstScout.IsSquadLeader = true;

            // Act
            var payload = director.ExportDraftPayload(player);
            var draft = GameDraftSerializer.Serialize(payload);
            bool ok = GameDraftSerializer.TryDeserialize(draft, out var restoredPayload);

            var targetDirector = new TutorialDirector();
            var targetPlayer = new Player(0, 0, 62, 44, 195, 100, 100);
            targetDirector.RestoreDraftPayload(restoredPayload, targetPlayer);

            // Assert
            Assert.IsTrue(ok, "Serialized draft should deserialize cleanly.");
            Assert.AreEqual(987654321UL, targetDirector.World.Rng.Seed);
            Assert.AreEqual(director.World.Rng.State, targetDirector.World.Rng.State);
            Assert.AreEqual(WaveFormationType.FlankPincer, targetDirector.ArcadeDirector.LastFormation);
            Assert.AreEqual(ArcadeWaveDirector.WaveBannerDurationSeconds, targetDirector.ArcadeDirector.WaveBannerTimer, 0.001);
            Assert.AreEqual(2, targetDirector.ArcadeDirector.RemainingReinforcementWaves);
            Assert.AreEqual(director.ArcadeDirector.NextReinforcementTriggerAliveCount, targetDirector.ArcadeDirector.NextReinforcementTriggerAliveCount);
            Assert.AreEqual(director.World.EnemyAi.SquadSwayPhase, targetDirector.World.EnemyAi.SquadSwayPhase, 0.001);

            var restoredScout = targetDirector.Enemies[0] as ScoutEnemy;
            Assert.IsNotNull(restoredScout);
            Assert.AreEqual(4, restoredScout.AiTier);
            Assert.AreEqual(0.14, restoredScout.PreFireTimer, 0.001);
            Assert.AreEqual(72.5, restoredScout.HomeX, 0.001);
            Assert.AreEqual(148.0, restoredScout.HomeY, 0.001);
            Assert.AreEqual(1, restoredScout.SquadId);
            Assert.IsTrue(restoredScout.IsSquadLeader);
        }

        [TestMethod]
        public void TryDeserialize_V2LegacyDraft_MigratesSmoothlyToV4()
        {
            // Arrange
            const string v2Json = "{\"SchemaVersion\":2,\"IsTutorial\":false,\"TutorialStage\":11,\"ArcadeWaveNumber\":4,\"Score\":510,\"HasRngState\":true,\"RngSeed\":123,\"RngState\":456,\"LastFormation\":1,\"WaveBannerTimer\":0.5,\"Player\":{\"X\":140,\"Y\":480,\"Hp\":90,\"MaxHp\":100,\"Shield\":50,\"MaxShield\":50,\"WeaponsEnabled\":true},\"Enemies\":[{\"EnemyType\":4,\"X\":60,\"Y\":140,\"TargetX\":60,\"TargetY\":140,\"Width\":36,\"Height\":34,\"Points\":25,\"Hp\":50,\"MaxHp\":50,\"BehaviorState\":1,\"AiTier\":2}],\"Bullets\":[]}";
            var v2Draft = new GameDraft
            {
                Id = GameDraft.EndlessDraftId,
                SchemaVersion = 2,
                IsTutorial = false,
                Score = 510,
                Wave = 4,
                PayloadJson = v2Json
            };

            // Act
            bool ok = GameDraftSerializer.TryDeserialize(v2Draft, out var restored);

            // Assert
            Assert.IsTrue(ok, "Legacy v2 draft should migrate cleanly to v4.");
            Assert.AreEqual(GameDraft.CurrentSchemaVersion, restored.SchemaVersion);
            Assert.AreEqual(1, restored.Enemies.Count);
            Assert.AreEqual(60.0, restored.Enemies[0].HomeX, 0.001);
            Assert.AreEqual(140.0, restored.Enemies[0].HomeY, 0.001);
        }

        [TestMethod]
        public void SerializeAndDeserialize_V6ScoutSwarmState_PreservesEntryReformLeaderAndAllSwoopFields()
        {
            // Arrange
            var director = new TutorialDirector();
            var player = new Player(150, 480, 62, 44, 195, 100, 100);
            director.StartEndlessWaveForDebug(player, waveNumber: 6, seed: 445566UL, forcedFormation: WaveFormationType.Line);

            var world = director.World;
            world.EnemyAi.RestoreState(
                squadSwayPhase: 2.35,
                squadPatrolElapsed: 10.4,
                initialWaveScoutCount: 12,
                waveHasLeader: true,
                leaderDisruptRemaining: 1.75,
                waveFireSequencePhase: 2.45,
                currentFormation: WaveFormationType.VeeWedge,
                isReforming: true,
                reformTimer: 0.62,
                reformTelegraphTimer: 0.15,
                reformUsedCount: 1,
                reformTargetFormation: WaveFormationType.EscortDiamond,
                pendingReinforcementReform: true,
                swoopPauseRemaining: 1.85,
                lastSwoopKind: ScoutSwoopKind.PairedPincer,
                nextSwoopPairId: 7);

            var enteringScout = world.Enemies[0] as ScoutEnemy;
            var swoopScout = world.Enemies[1] as ScoutEnemy;
            Assert.IsNotNull(enteringScout);
            Assert.IsNotNull(swoopScout);

            enteringScout.ConfigureEntryArc(-20, -45, 70, 160, 1.2);
            enteringScout.EntryProgress = 0.42;
            enteringScout.IsParticipatingInReform = true;
            enteringScout.ReformStartX = 50;
            enteringScout.ReformStartY = 120;
            enteringScout.ReformTargetX = 110;
            enteringScout.ReformTargetY = 154;

            swoopScout.BehaviorState = EnemyBehaviorState.Patrol;
            swoopScout.StartSwoop(ScoutSwoopKind.FigureEight, EnemyAiCoordinator.ScoutFigureEightDurationSeconds, -1.0, 268, 152, 4);
            swoopScout.SwoopTimer = 1.9;
            swoopScout.SwoopShotCount = 1;
            swoopScout.PreFireTimer = 0.12;
            swoopScout.RestoreLatchedAim(-11.5, hasPreFire: true);

            // Act
            var payload = director.ExportDraftPayload(player);
            var draft = GameDraftSerializer.Serialize(payload);
            Assert.AreEqual(GameDraft.CurrentSchemaVersion, draft.SchemaVersion);
            Assert.IsTrue(GameDraftSerializer.TryDeserialize(draft, out var restoredPayload));

            var targetDirector = new TutorialDirector();
            var targetPlayer = new Player(0, 0, 62, 44, 195, 100, 100);
            targetDirector.RestoreDraftPayload(restoredPayload, targetPlayer);

            // Assert: координатор волны
            var ai = targetDirector.World.EnemyAi;
            Assert.IsTrue(ai.WaveHasLeader);
            Assert.AreEqual(1.75, ai.LeaderDisruptRemaining, 0.001);
            Assert.AreEqual(2.45, ai.WaveFireSequencePhase, 0.001);
            Assert.AreEqual(WaveFormationType.VeeWedge, ai.CurrentFormation);
            Assert.IsTrue(ai.IsReforming);
            Assert.AreEqual(0.62, ai.ReformTimer, 0.001);
            Assert.AreEqual(0.15, ai.ReformTelegraphTimer, 0.001);
            Assert.AreEqual(1, ai.ReformUsedCount);
            Assert.AreEqual(WaveFormationType.EscortDiamond, ai.ReformTargetFormation);
            Assert.IsTrue(ai.PendingReinforcementReform);
            Assert.AreEqual(1.85, ai.SwoopPauseRemaining, 0.001);
            Assert.AreEqual(ScoutSwoopKind.PairedPincer, ai.LastSwoopKind);
            Assert.AreEqual(7, ai.NextSwoopPairId);

            // Assert: поля влёта, перестроения и вылазки у Разведчиков
            var r0 = targetDirector.Enemies[0] as ScoutEnemy;
            var r1 = targetDirector.Enemies[1] as ScoutEnemy;
            Assert.IsNotNull(r0);
            Assert.IsNotNull(r1);

            Assert.AreEqual(0.42, r0.EntryProgress, 0.001);
            Assert.AreEqual(-20.0, r0.EntryStartX, 0.001);
            Assert.AreEqual(70.0, r0.EntryControlX, 0.001);
            Assert.IsTrue(r0.IsParticipatingInReform);
            Assert.AreEqual(110.0, r0.ReformTargetX, 0.001);
            Assert.AreEqual(154.0, r0.ReformTargetY, 0.001);

            Assert.AreEqual(ScoutSwoopKind.FigureEight, r1.SwoopKind);
            Assert.AreEqual(1.9, r1.SwoopTimer, 0.001);
            Assert.AreEqual(1, r1.SwoopShotCount);
            Assert.AreEqual(268.0, r1.ReturnHomeX, 0.001);
            Assert.AreEqual(152.0, r1.ReturnHomeY, 0.001);
            Assert.AreEqual(4, r1.SwoopPairId);
            Assert.AreEqual(-11.5, r1.AimAngleDegrees, 0.001);
        }

        [TestMethod]
        public void TryDeserialize_V5LegacyDraft_MigratesSmoothlyToV6()
        {
            // Arrange: черновик v5 с двумя старыми лидерами, одним IsLoopFlyer и одним legacy IsSwooping
            const string v5Json = "{\"SchemaVersion\":5,\"IsTutorial\":false,\"TutorialStage\":11,\"ArcadeWaveNumber\":6,\"Score\":1250,\"HasRngState\":true,\"RngSeed\":77,\"RngState\":88,\"LastFormation\":2,\"WaveBannerTimer\":0.0,\"Player\":{\"X\":140,\"Y\":480,\"Hp\":90,\"MaxHp\":100,\"Shield\":50,\"MaxShield\":50,\"WeaponsEnabled\":true},\"Enemies\":[" +
                "{\"EnemyType\":4,\"X\":80,\"Y\":130,\"TargetX\":80,\"TargetY\":130,\"HomeX\":80,\"HomeY\":130,\"Width\":36,\"Height\":34,\"Points\":25,\"Hp\":50,\"MaxHp\":50,\"BehaviorState\":1,\"AiTier\":3,\"IsSquadLeader\":true,\"SquadId\":1}," +
                "{\"EnemyType\":4,\"X\":180,\"Y\":130,\"TargetX\":180,\"TargetY\":130,\"HomeX\":180,\"HomeY\":130,\"Width\":36,\"Height\":34,\"Points\":25,\"Hp\":50,\"MaxHp\":50,\"BehaviorState\":1,\"AiTier\":3,\"IsSquadLeader\":true,\"SquadId\":2}," +
                "{\"EnemyType\":4,\"X\":240,\"Y\":180,\"TargetX\":240,\"TargetY\":180,\"HomeX\":240,\"HomeY\":180,\"Width\":36,\"Height\":34,\"Points\":25,\"Hp\":50,\"MaxHp\":50,\"BehaviorState\":1,\"AiTier\":3,\"IsLoopFlyer\":true}," +
                "{\"EnemyType\":4,\"X\":60,\"Y\":190,\"TargetX\":60,\"TargetY\":140,\"HomeX\":60,\"HomeY\":140,\"Width\":36,\"Height\":34,\"Points\":25,\"Hp\":50,\"MaxHp\":50,\"BehaviorState\":1,\"AiTier\":3,\"IsSwooping\":true,\"SwoopTimer\":1.1,\"SwoopShotFired\":true}" +
                "],\"Bullets\":[]}";

            var v5Draft = new GameDraft
            {
                Id = GameDraft.EndlessDraftId,
                SchemaVersion = 5,
                IsTutorial = false,
                Score = 1250,
                Wave = 6,
                PayloadJson = v5Json
            };

            // Act
            bool ok = GameDraftSerializer.TryDeserialize(v5Draft, out var restored);

            // Assert
            Assert.IsTrue(ok, "Legacy v5 draft must migrate cleanly to current schema.");
            Assert.AreEqual(GameDraft.CurrentSchemaVersion, restored.SchemaVersion);
            Assert.IsTrue(restored.WaveHasLeader);
            Assert.IsTrue(restored.Enemies[0].IsSquadLeader, "First v5 leader should remain the single v6 Commander.");
            Assert.IsFalse(restored.Enemies[1].IsSquadLeader, "Extra v5 leaders must be cleared to enforce single-leader invariant.");
            Assert.AreEqual(1, restored.Enemies[1].SquadId, "Migrated v5 wingmen must share normalized SquadId with the single Commander.");
            Assert.IsFalse(restored.Enemies[2].IsLoopFlyer, "Legacy IsLoopFlyer must be safely converted back to normal patrol.");
            Assert.AreEqual((int)ScoutSwoopKind.None, restored.Enemies[3].SwoopKind, "Legacy IsSwooping must be cleared back to normal patrol.");
            Assert.IsFalse(restored.Enemies[3].IsSwooping);
        }

        [TestMethod]
        public void SerializeAndDeserialize_V10RoundtripAndV9Migration_PreserveBattleMusicFrame()
        {
            var director = new TutorialDirector();
            var player = new Player(150, 480, 52, 44, 210, 100, 50);
            director.Reset(player, isTutorial: false, deferArcadeStart: true);

            var payload = director.ExportDraftPayload(player);
            payload.BattleMusicFrame = 1843200;

            var draft = GameDraftSerializer.Serialize(payload);
            Assert.AreEqual(GameDraft.CurrentSchemaVersion, draft.SchemaVersion);
            Assert.IsTrue(GameDraftSerializer.TryDeserialize(draft, out var restored));
            Assert.AreEqual(1843200, restored.BattleMusicFrame);

            // Черновик v9 без позиции музыки мигрирует в v10 со стартом с начала (0)
            draft.SchemaVersion = 9;
            draft.PayloadJson = draft.PayloadJson
                .Replace($"\"SchemaVersion\":{GameDraft.CurrentSchemaVersion}", "\"SchemaVersion\":9")
                .Replace("\"BattleMusicFrame\":1843200,", string.Empty)
                .Replace(",\"BattleMusicFrame\":1843200", string.Empty);

            Assert.IsTrue(GameDraftSerializer.TryDeserialize(draft, out var migrated));
            Assert.AreEqual(GameDraft.CurrentSchemaVersion, migrated.SchemaVersion);
            Assert.AreEqual(0, migrated.BattleMusicFrame);
        }
    }
}
