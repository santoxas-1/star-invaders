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

            var payload = director.ExportDraftPayload(player, (int)Difficulty.Hard);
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

            var payload = director.ExportDraftPayload(player, (int)Difficulty.Normal);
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
    }
}
