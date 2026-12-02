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
        public void SerializeAndDeserialize_V2EndlessDraft_PreservesRngFormationBannerAndAiFields()
        {
            // Arrange
            var director = new TutorialDirector();
            var player = new Player(160, 470, 62, 44, 195, 100, 50);
            director.StartEndlessWaveForDebug(player, waveNumber: 5, seed: 987654321UL, forcedFormation: WaveFormationType.FlankPincer);
            director.World.Rng.Next(100);
            var firstScout = director.Enemies[0] as ScoutEnemy;
            Assert.IsNotNull(firstScout, "Wave should contain at least one ScoutEnemy.");
            firstScout.DodgeOffsetX = 14.5;
            firstScout.DodgeCooldown = 1.1;

            // Act
            var payload = director.ExportDraftPayload(player);
            var draft = GameDraftSerializer.Serialize(payload);
            bool ok = GameDraftSerializer.TryDeserialize(draft, out var restoredPayload);

            var targetDirector = new TutorialDirector();
            var targetPlayer = new Player(0, 0, 62, 44, 195, 100, 50);
            targetDirector.RestoreDraftPayload(restoredPayload, targetPlayer);

            // Assert
            Assert.IsTrue(ok, "Serialized v2 draft should deserialize cleanly.");
            Assert.AreEqual(987654321UL, targetDirector.World.Rng.Seed);
            Assert.AreEqual(director.World.Rng.State, targetDirector.World.Rng.State);
            Assert.AreEqual(WaveFormationType.FlankPincer, targetDirector.ArcadeDirector.LastFormation);
            Assert.AreEqual(ArcadeWaveDirector.WaveBannerDurationSeconds, targetDirector.ArcadeDirector.WaveBannerTimer, 0.001);
            var restoredScout = targetDirector.Enemies[0] as ScoutEnemy;
            Assert.IsNotNull(restoredScout);
            Assert.AreEqual(3, restoredScout.AiTier);
            Assert.AreEqual(14.5, restoredScout.DodgeOffsetX, 0.001);
            Assert.AreEqual(1.1, restoredScout.DodgeCooldown, 0.001);
        }
    }
}
