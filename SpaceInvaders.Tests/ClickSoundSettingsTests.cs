using Microsoft.VisualStudio.TestTools.UnitTesting;
using SpaceInvaders.Services;

namespace SpaceInvaders.Tests
{
    // Настройка «Звук нажатий»: включена по умолчанию, переключается и переживает чтение
    [TestClass]
    public class ClickSoundSettingsTests
    {
        [TestInitialize]
        public void SetUp()
        {
            ClickSoundSettings.ResetCache();
            ClickSoundSettings.Enabled = true;
            ClickSoundSettings.ResetCache();
        }

        [TestMethod]
        public void Enabled_DefaultsToTrue()
        {
            ClickSoundSettings.ResetCache();

            Assert.IsTrue(ClickSoundSettings.Enabled, "По умолчанию звук нажатий включён");
        }

        [TestMethod]
        public void Enabled_TogglesOffAndOn()
        {
            ClickSoundSettings.Enabled = false;
            Assert.IsFalse(ClickSoundSettings.Enabled, "Выключение запоминается");

            ClickSoundSettings.Enabled = true;
            Assert.IsTrue(ClickSoundSettings.Enabled, "Включение запоминается");
        }

        [TestMethod]
        public void Play_DoesNotThrowWithoutRegisteredPlayer()
        {
            ClickSounds.Play(ClickSoundKind.Tap);
            ClickSounds.Play(ClickSoundKind.Select);
            ClickSounds.Play(ClickSoundKind.Blocked);
            ClickSounds.PlayEvenIfDisabled(ClickSoundKind.Select);
        }

        [TestMethod]
        public void PreferenceKey_IsStable()
        {
            Assert.AreEqual("ui.click_sounds_enabled", ClickSoundSettings.EnabledPreferenceKey);
        }
    }
}
