using System;
using System.Globalization;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SpaceInvaders.Models;
using SpaceInvaders.Rendering;
using SpaceInvaders.Services;
using SpaceInvaders.ViewModels;
using Xamarin.Forms;

namespace SpaceInvaders.Tests
{
    // Постоянные настройки корабля, читы и их влияние на бой/перелёты
    [TestClass]
    public class DevShipAndCheatsTests
    {
        [TestInitialize]
        public void Initialize()
        {
            LocalizationResourceManager.Instance.Initialize(new TestLocalizationService());
        }

        [TestCleanup]
        public void Cleanup()
        {
            DebugSettings.Enabled = false;
            DevShipSettings.ResetAll();
            DevShipSettings.ResetFallback();
        }

        [TestMethod]
        public void DevShipSettings_ClampValues_AndResetToStock()
        {
            DebugSettings.Enabled = true;

            DevShipSettings.MaxHp = 250;
            DevShipSettings.MaxShield = 0;
            DevShipSettings.Barrels = 9;
            DevShipSettings.EngineLevel = 9;
            DevShipSettings.SetBuffStacks(0, 7);

            Assert.AreEqual(250, DevShipSettings.MaxHp, 0.01);
            Assert.AreEqual(0, DevShipSettings.MaxShield, 0.01);
            Assert.AreEqual(3, DevShipSettings.Barrels);
            Assert.AreEqual(5, DevShipSettings.EngineLevel);
            Assert.AreEqual(3, DevShipSettings.GetBuffStacks(0));

            DevShipSettings.ResetAll();

            Assert.IsFalse(DevShipSettings.IsCustomShipEnabled);
            Assert.AreEqual(DevShipSettings.DefaultMaxHp, DevShipSettings.MaxHp, 0.01);
            Assert.AreEqual(DevShipSettings.DefaultMaxShield, DevShipSettings.MaxShield, 0.01);
            Assert.AreEqual(DevShipSettings.DefaultBarrels, DevShipSettings.Barrels);
            Assert.AreEqual(0, DevShipSettings.GetBuffStacks(0));
        }

        [TestMethod]
        public void DevShipSettings_ShipSpritesResolveToEmbeddedResources()
        {
            string swift = DevShipSettings.GetShipSpriteResource(DevShipBase.Swift1);
            string vanguard = DevShipSettings.GetShipSpriteResource(DevShipBase.Vanguard);
            var assembly = typeof(SpriteCache).Assembly;

            Assert.AreNotEqual(swift, vanguard);
            Assert.IsNotNull(assembly.GetManifestResourceInfo(swift), $"Нет ресурса {swift}");
            Assert.IsNotNull(assembly.GetManifestResourceInfo(vanguard), $"Нет ресурса {vanguard}");
        }

        [TestMethod]
        public void DebugSettings_CheatsPersist_AndResetTogether()
        {
            DebugSettings.Enabled = true;
            DebugSettings.GodMode = true;
            DebugSettings.OneShotMode = true;
            DebugSettings.FreeMapTeleport = true;
            DebugSettings.ApplyDevSettingsInTutorial = true;

            Assert.IsTrue(DebugSettings.GodMode);
            Assert.IsTrue(DebugSettings.OneShotMode);
            Assert.IsTrue(DebugSettings.FreeMapTeleport);
            Assert.IsTrue(DebugSettings.ApplyDevSettingsInTutorial);

            DebugSettings.ResetCheats();

            Assert.IsFalse(DebugSettings.GodMode);
            Assert.IsFalse(DebugSettings.OneShotMode);
            Assert.IsFalse(DebugSettings.FreeMapTeleport);
            Assert.IsFalse(DebugSettings.ApplyDevSettingsInTutorial);
        }

        [TestMethod]
        public void DebugMenu_WhenDebugDisabled_IgnoresCheatsAndShipEdits()
        {
            DebugSettings.Enabled = false;
            var vm = new DebugMenuViewModel(null);
            var hpRow = vm.ShipNumericRows.First(r => r.Key == "hp");

            vm.GodModeToggle = true;
            hpRow.Value = 500;

            Assert.IsFalse(DebugSettings.GodMode);
            Assert.AreEqual(DevShipSettings.DefaultMaxHp, DevShipSettings.MaxHp, 0.01);
            vm.Unsubscribe();
        }

        [TestMethod]
        public void BattleWorld_ThreeBarrels_AreStrictlyParallel_AndUseCustomStats()
        {
            var world = new BattleWorld
            {
                PlayerBarrels = 3,
                PlayerBaseBulletDamage = 10,
                PlayerBulletSpeed = 500,
                PlayerFireCooldownSeconds = 0.5,
                PlayerCheatDamageMultiplier = 10
            };
            var player = new Player(150, 480, 62, 44, 195) { WeaponsEnabled = true };

            world.UpdatePlayerShooting(0.016, player, isTouching: true, isPrototypeShip: false);

            Assert.AreEqual(3, world.Bullets.Count);
            Assert.IsTrue(world.Bullets[0].X < world.Bullets[1].X && world.Bullets[1].X < world.Bullets[2].X);
            foreach (var bullet in world.Bullets)
            {
                Assert.AreEqual(0, bullet.VelocityX, 0.0001);
                Assert.AreEqual(-500, bullet.VelocityY, 0.0001);
                Assert.AreEqual(100, bullet.Damage, 0.0001);
            }

            // Второй залп заблокирован пользовательской паузой между выстрелами
            world.UpdatePlayerShooting(0.1, player, isTouching: true, isPrototypeShip: false);
            Assert.AreEqual(3, world.Bullets.Count);
        }

        [TestMethod]
        public void BattleWorld_OneAndTwoBarrels_KeepProfilePositioning()
        {
            var world = new BattleWorld();
            var player = new Player(150, 480, 62, 44, 195) { WeaponsEnabled = true };

            world.UpdatePlayerShooting(0.016, player, isTouching: true, isPrototypeShip: true);
            Assert.AreEqual(2, world.Bullets.Count);

            world.Clear();
            world.UpdatePlayerShooting(1.0, player, isTouching: true, isPrototypeShip: false);
            Assert.AreEqual(1, world.Bullets.Count);
        }

        [TestMethod]
        public void Player_GodMode_IgnoresDamageWithoutChangingHullOrShield()
        {
            var player = new Player(150, 480, 62, 44, 195, 100, 50) { IsGodMode = true };

            bool damaged = player.TakeDamage(9999);

            Assert.IsFalse(damaged);
            Assert.AreEqual(50, player.Shield, 0.01);
            Assert.AreEqual(100, player.Hp, 0.01);
        }

        [TestMethod]
        public void GameViewModel_AppliesCustomShipAndCheats_AndMarksDevRun()
        {
            DebugSettings.Enabled = true;
            DebugSettings.GodMode = true;
            DebugSettings.OneShotMode = true;
            DevShipSettings.IsCustomShipEnabled = true;
            DevShipSettings.MaxHp = 200;
            DevShipSettings.MaxShield = 125;
            DevShipSettings.Barrels = 3;

            var vm = new GameViewModel(isTutorial: false, showCompletionModal: false, null, null, null);

            Assert.AreEqual(200, vm.Player.MaxHp, 0.01);
            Assert.AreEqual(125, vm.Player.MaxShield, 0.01);
            Assert.AreEqual(3, vm.Director.World.PlayerBarrels);
            Assert.AreEqual(10, vm.Director.World.PlayerCheatDamageMultiplier, 0.01);
            Assert.IsTrue(vm.Player.IsGodMode);
            Assert.IsTrue(vm.IsDevModifiedRun);

            vm.Dispose();
        }

        [TestMethod]
        public void GameViewModel_Tutorial_GatesDevSettingsUntilExplicitlyAllowed()
        {
            DebugSettings.Enabled = true;
            DebugSettings.ApplyDevSettingsInTutorial = false;
            DevShipSettings.IsCustomShipEnabled = true;
            DevShipSettings.MaxHp = 300;

            var vm = new GameViewModel(isTutorial: true, showCompletionModal: false, null, null, null);
            Assert.AreEqual(100, vm.Player.MaxHp, 0.01);
            Assert.IsFalse(vm.IsDevModifiedRun);

            DebugSettings.ApplyDevSettingsInTutorial = true;
            vm.ApplyDevShipSettings(live: false);

            Assert.AreEqual(300, vm.Player.MaxHp, 0.01);
            Assert.IsTrue(vm.IsDevModifiedRun);
            vm.Dispose();
        }

        [TestMethod]
        public void SectorExpeditionDirector_CustomBaselineAndBuffs_SurviveFreeTeleport()
        {
            DebugSettings.Enabled = true;
            DebugSettings.FreeMapTeleport = true;
            var world = new BattleWorld();
            var arcade = new ArcadeWaveDirector();
            var player = new Player(150, 480, 62, 44, 195, 100, 100);

            var director = new SectorExpeditionDirector();
            director.StartNewRun(world, arcade, player, seed: 777UL, spawnFirstWave: false);
            director.DebugOpenMapAtLayer(world, arcade, player, targetLayer: 3, seed: 42UL);
            director.SetPlayerBaseline(220, 140, 280, 1.25);
            director.ApplyCustomBuffStacks(new[] { 1, 0, 1, 1, 1 }, player, world);

            Assert.AreEqual(245, player.MaxHp, 0.01);
            Assert.AreEqual(165, player.MaxShield, 0.01);

            var target = director.Map.Nodes.First(n =>
                n.Id != director.CurrentNodeId &&
                n.Type != SectorType.Shop &&
                n.Type != SectorType.UnknownSignal);

            Assert.IsTrue(director.TryDebugTeleportToNode(target.Id, world, player));
            Assert.AreEqual(ExpeditionPhase.WarpPulseToSector, director.Phase);

            director.FinishJumpIntoSector(world, arcade, player);

            Assert.AreEqual(target.Id, director.CurrentNodeId);
            Assert.AreEqual(245, player.MaxHp, 0.01);
            Assert.AreEqual(165, player.MaxShield, 0.01);
            Assert.AreEqual(280 * 1.10, player.Speed, 0.01);
        }

        [TestMethod]
        public void GameDraft_V7Payload_MigratesToV8WithDevFlagOff()
        {
            var director = new TutorialDirector();
            var player = new Player(150, 480, 62, 44, 195, 100, 50);
            director.Reset(player, isTutorial: false, deferArcadeStart: false);

            var draft = GameDraftSerializer.Serialize(director.ExportDraftPayload(player));
            draft.SchemaVersion = 7;
            draft.PayloadJson = draft.PayloadJson.Replace(
                $"\"SchemaVersion\":{GameDraft.CurrentSchemaVersion}",
                "\"SchemaVersion\":7");

            Assert.IsTrue(GameDraftSerializer.TryDeserialize(draft, out var restored));
            Assert.AreEqual(GameDraft.CurrentSchemaVersion, restored.SchemaVersion);
            Assert.IsFalse(restored.IsDevModifiedRun);
        }

        private sealed class TestLocalizationService : ILocalizationService
        {
            public string CurrentLanguage { get; private set; } = "ru";
            public CultureInfo CurrentCulture => CultureInfo.GetCultureInfo("ru-RU");
            public event Action<string> LanguageChanged;

            public void SetLanguage(string languageCode)
            {
                CurrentLanguage = languageCode;
                LanguageChanged?.Invoke(languageCode);
            }

            public string GetString(string key) => key;
            public ImageSource GetBannerImage() => null;
        }
    }
}
