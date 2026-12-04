using Microsoft.VisualStudio.TestTools.UnitTesting;
using SpaceInvaders.Services;

namespace SpaceInvaders.Tests
{
    // Разбор и ограничение громкости музыки, которая вводится в дебаг-меню
    [TestClass]
    public class MusicSettingsTests
    {
        [DataTestMethod]
        [DataRow("0", 0)]
        [DataRow("50", 50)]
        [DataRow("100", 100)]
        [DataRow(" 42 ", 42)]
        public void TryParsePercent_AcceptsWholeNumbersInRange(string raw, int expected)
        {
            bool parsed = MusicSettings.TryParsePercent(raw, out int percent);

            Assert.IsTrue(parsed, "Целое число 0–100 должно приниматься");
            Assert.AreEqual(expected, percent);
        }

        [DataTestMethod]
        [DataRow("")]
        [DataRow("   ")]
        [DataRow(null)]
        [DataRow("-1")]
        [DataRow("101")]
        [DataRow("50.5")]
        [DataRow("пятьдесят")]
        public void TryParsePercent_RejectsInvalidInput(string raw)
        {
            bool parsed = MusicSettings.TryParsePercent(raw, out _);

            Assert.IsFalse(parsed, "Нецелое или выходящее за 0–100 значение должно отклоняться");
        }

        [DataTestMethod]
        [DataRow(-25, 0)]
        [DataRow(0, 0)]
        [DataRow(37, 37)]
        [DataRow(100, 100)]
        [DataRow(250, 100)]
        public void Clamp_KeepsPercentInsideRange(int raw, int expected)
        {
            Assert.AreEqual(expected, MusicSettings.Clamp(raw));
        }

        [TestMethod]
        public void DefaultVolume_IsHalfLoudness()
        {
            Assert.AreEqual(50, MusicSettings.DefaultVolumePercent);
        }

        [DataTestMethod]
        [DataRow(50, 50.0)]
        [DataRow(100, 100.0)]
        [DataRow(0, 0.0)]
        [DataRow(10, 10.0)]
        public void ToSliderValue_MapsPercentToLinearScale(int percent, double expected)
        {
            Assert.AreEqual(expected, MusicSettings.ToSliderValue(percent), 0.001);
        }

        [DataTestMethod]
        [DataRow(10.0, 10)]
        [DataRow(20.0, 20)]
        [DataRow(60.0, 60)]
        [DataRow(100.0, 100)]
        [DataRow(100.6, 100)]
        [DataRow(0.0, 0)]
        [DataRow(-5.0, 0)]
        public void FromSliderValue_MapsSliderToPercent(double sliderValue, int expected)
        {
            Assert.AreEqual(expected, MusicSettings.FromSliderValue(sliderValue));
        }

        [DataTestMethod]
        [DataRow(0)]
        [DataRow(7)]
        [DataRow(50)]
        [DataRow(100)]
        public void SliderMapping_RoundTrips(int percent)
        {
            Assert.AreEqual(percent, MusicSettings.FromSliderValue(MusicSettings.ToSliderValue(percent)));
        }
    }
}
