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
    }
}
