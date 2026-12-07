using System;
using System.Globalization;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SpaceInvaders.Services;
using SpaceInvaders.ViewModels;
using Xamarin.Forms;

namespace SpaceInvaders.Tests
{
    // Настройки громкости каждого звука в дебаг-меню: дБ, потолок плеера, сброс и вкладка «Звуки»
    [TestClass]
    public class DevSoundSettingsTests
    {
        [TestInitialize]
        public void Initialize()
        {
            LocalizationResourceManager.Instance.Initialize(new StubLocalizationService());
            DevSoundSettings.ResetCache();
            DevSoundSettings.ResetAll();
            DebugSettings.Enabled = false;
        }

        [TestCleanup]
        public void Cleanup()
        {
            DebugSettings.Enabled = false;
            DevSoundSettings.ResetAll();
            DevSoundSettings.ResetCache();
        }

        [TestMethod]
        public void Defaults_AreZeroDbAndEnabledForAllFourteenSounds()
        {
            Assert.AreEqual(14, DevSoundSettings.SoundCount);
            for (int i = 0; i < DevSoundSettings.SoundCount; i++)
            {
                var id = (GameSoundId)i;
                Assert.AreEqual(0.0, DevSoundSettings.GetOffsetDb(id), 0.001, $"Sound {id} should default to 0.0 dB");
                Assert.IsTrue(DevSoundSettings.GetEnabled(id), $"Sound {id} should default to enabled");
            }
        }

        [TestMethod]
        public void SetOffsetDb_ClampsAndConvertsToLinearGain()
        {
            DebugSettings.Enabled = true;

            DevSoundSettings.SetOffsetDb(GameSoundId.UiTap, -40.0);
            Assert.AreEqual(DevSoundSettings.MinDb, DevSoundSettings.GetOffsetDb(GameSoundId.UiTap), 0.001);

            DevSoundSettings.SetOffsetDb(GameSoundId.UiTap, 25.0);
            Assert.AreEqual(DevSoundSettings.MaxDb, DevSoundSettings.GetOffsetDb(GameSoundId.UiTap), 0.001);

            DevSoundSettings.SetOffsetDb(GameSoundId.UiTap, -6.0);
            Assert.AreEqual(0.501, DevSoundSettings.GetEffectiveGainMultiplier(GameSoundId.UiTap), 0.005);

            DevSoundSettings.SetOffsetDb(GameSoundId.MusicBattle, 6.0);
            Assert.AreEqual(1.995, DevSoundSettings.GetEffectiveGainMultiplier(GameSoundId.MusicBattle), 0.01);
        }

        [TestMethod]
        public void DisabledDebugMode_IgnoresSoundOffsetsAndMutes()
        {
            DebugSettings.Enabled = true;
            DevSoundSettings.SetOffsetDb(GameSoundId.UiTap, -12.0);
            DevSoundSettings.SetEnabled(GameSoundId.UiTap, false);
            DevSoundSettings.SetOffsetDb(GameSoundId.MusicBattle, -10.0);
            DevSoundSettings.SetEnabled(GameSoundId.MusicBattle, false);

            Assert.IsTrue(DevSoundSettings.IsClickSoundMuted(ClickSoundKind.Tap));
            Assert.AreEqual(0f, DevSoundSettings.GetEffectiveClickVolume(ClickSoundKind.Tap), 0.0001f);
            Assert.AreEqual(0f, DevSoundSettings.GetEffectiveMusicTrackGain(MusicTrackKind.Battle, 50), 0.0001f);

            DebugSettings.Enabled = false;

            Assert.IsFalse(DevSoundSettings.IsClickSoundMuted(ClickSoundKind.Tap));
            Assert.AreEqual(DevSoundSettings.UiTapBaseVolume, DevSoundSettings.GetEffectiveClickVolume(ClickSoundKind.Tap), 0.0001f);
            Assert.AreEqual(DevSoundSettings.ClickBaseVolume, DevSoundSettings.GetEffectiveClickVolume(ClickSoundKind.Select), 0.0001f);
            Assert.AreEqual(DevSoundSettings.PlayerShotBaseVolume, DevSoundSettings.GetEffectivePlayerShotVolume(), 0.0001f);
            Assert.AreEqual(DevSoundSettings.CombatSfxBaseVolume, DevSoundSettings.GetEffectiveSfxVolume(GameSoundId.EnemyHit), 0.0001f);
            Assert.AreEqual(DevSoundSettings.CombatSfxBaseVolume, DevSoundSettings.GetEffectiveSfxVolume(GameSoundId.EnemyExplosion), 0.0001f);
            Assert.AreEqual(DevSoundSettings.CombatSfxBaseVolume, DevSoundSettings.GetEffectiveSfxVolume(GameSoundId.LootToken), 0.0001f);
            Assert.AreEqual(MusicSettings.MenuGainFromPercent(50), DevSoundSettings.GetEffectiveMusicTrackGain(MusicTrackKind.Menu, 50), 0.0001f);
            Assert.AreEqual(MusicSettings.MapGainFromPercent(50), DevSoundSettings.GetEffectiveMusicTrackGain(MusicTrackKind.Map, 50), 0.0001f);
            Assert.AreEqual(MusicSettings.BattleGainFromPercent(50), DevSoundSettings.GetEffectiveMusicTrackGain(MusicTrackKind.Battle, 50), 0.0001f);
        }

        [TestMethod]
        public void ClickVolume_AppliesToPacksAndFlagsPlayerCeiling()
        {
            DebugSettings.Enabled = true;

            DevSoundSettings.SetOffsetDb(GameSoundId.UiBlocked, -6.0);
            float expected = DevSoundSettings.ClickBaseVolume * 0.75f * (float)DevSoundSettings.DbToLinear(-6.0);
            Assert.AreEqual(expected, DevSoundSettings.GetEffectiveClickVolume(ClickSoundKind.Blocked, 0.75f), 0.002f);

            DevSoundSettings.SetOffsetDb(GameSoundId.UiTap, 5.0);
            Assert.IsFalse(DevSoundSettings.IsClickAbovePlayerCeiling(GameSoundId.UiTap));

            DevSoundSettings.SetOffsetDb(GameSoundId.UiTap, 6.5);
            Assert.IsTrue(DevSoundSettings.IsClickAbovePlayerCeiling(GameSoundId.UiTap));
            Assert.AreEqual(1.0f, DevSoundSettings.GetEffectiveClickVolume(ClickSoundKind.Tap), 0.0001f);

            DevSoundSettings.SetOffsetDb(GameSoundId.PlayerShot, 7.5);
            Assert.IsFalse(DevSoundSettings.IsClickAbovePlayerCeiling(GameSoundId.PlayerShot));
            DevSoundSettings.SetOffsetDb(GameSoundId.PlayerShot, 8.5);
            Assert.IsTrue(DevSoundSettings.IsClickAbovePlayerCeiling(GameSoundId.PlayerShot));
            Assert.AreEqual(1.0f, DevSoundSettings.GetEffectivePlayerShotVolume(), 0.0001f);
        }

        [TestMethod]
        public void MusicTrackGain_AllowsBoostAboveOneInDebugMode()
        {
            DebugSettings.Enabled = true;
            DevSoundSettings.SetOffsetDb(GameSoundId.MusicBattle, 6.0);

            float gain = DevSoundSettings.GetEffectiveMusicTrackGain(MusicTrackKind.Battle, 50);
            Assert.IsTrue(gain > 1.05f, $"Expected boosted battle gain > 1.05 at +6 dB, got {gain}");
        }

        [TestMethod]
        public void DebugMenuViewModel_ExposesAllFourteenSoundsAndResetsCleanly()
        {
            DebugSettings.Enabled = true;
            var vm = new DebugMenuViewModel(new StubLocalizationService());

            Assert.IsTrue(vm.DebugTabs.Any(t => t.Key == "sounds"));
            Assert.AreEqual(4, vm.MusicSoundRows.Count);
            Assert.IsTrue(vm.MusicSoundRows.Any(r => r.SoundId == GameSoundId.MusicMap));
            Assert.AreEqual(10, vm.EffectSoundRows.Count);
            Assert.IsTrue(vm.EffectSoundRows.Any(r => r.SoundId == GameSoundId.PlayerShot));
            Assert.IsTrue(vm.EffectSoundRows.Any(r => r.SoundId == GameSoundId.EnemyHit));
            Assert.IsTrue(vm.EffectSoundRows.Any(r => r.SoundId == GameSoundId.EnemyExplosion));
            Assert.IsTrue(vm.EffectSoundRows.Any(r => r.SoundId == GameSoundId.LootToken));

            var tapRow = vm.EffectSoundRows.First(r => r.SoundId == GameSoundId.UiTap);
            tapRow.IncreaseCommand.Execute(null);
            Assert.AreEqual(0.5, DevSoundSettings.GetOffsetDb(GameSoundId.UiTap), 0.001);
            Assert.AreEqual("+0.5 дБ", tapRow.DbValueText);

            tapRow.IsSoundEnabled = false;
            Assert.IsFalse(DevSoundSettings.GetEnabled(GameSoundId.UiTap));

            vm.ResetAllSoundsCommand.Execute(null);

            Assert.AreEqual(0.0, DevSoundSettings.GetOffsetDb(GameSoundId.UiTap), 0.001);
            Assert.IsTrue(DevSoundSettings.GetEnabled(GameSoundId.UiTap));
            Assert.AreEqual("0.0 дБ", tapRow.DbValueText);
            Assert.IsTrue(tapRow.IsSoundEnabled);
            Assert.IsTrue(vm.HasSoundsStatusMessage);

            vm.Unsubscribe();
        }

        private sealed class StubLocalizationService : ILocalizationService
        {
            public string CurrentLanguage { get; private set; } = "ru";
            public CultureInfo CurrentCulture => CultureInfo.GetCultureInfo("ru-RU");
            public event Action<string> LanguageChanged;

            public void SetLanguage(string languageCode)
            {
                CurrentLanguage = languageCode;
                LanguageChanged?.Invoke(languageCode);
            }

            public string GetString(string key) => null;
            public ImageSource GetBannerImage() => null;
        }
    }
}
