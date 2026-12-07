using System;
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
        [DataRow(0, 0.0)]
        [DataRow(100, 1.0)]
        [DataRow(50, 0.5)]
        [DataRow(25, 0.0884)]
        [DataRow(75, 0.9116)]
        [DataRow(10, 0.008944)]
        public void GainFromPercent_FollowsMusicalCurve(int percent, double expected)
        {
            Assert.AreEqual(expected, MusicSettings.GainFromPercent(percent), 0.001);
        }

        [TestMethod]
        public void GainFromPercent_MirrorsAroundDefault()
        {
            // 50 % — точка опоры: −6 дБ; кривая симметрична по амплитуде: g(p) + g(100 − p) = 1
            double low = MusicSettings.GainFromPercent(25);
            double high = MusicSettings.GainFromPercent(75);

            Assert.AreEqual(1.0, low + high, 0.001);
        }

        [DataTestMethod]
        [DataRow(10)]
        [DataRow(25)]
        [DataRow(50)]
        [DataRow(75)]
        public void ShopGainFromPercent_IsTwentyPercentLouderThanMenu(int percent)
        {
            double menuGain = MusicSettings.GainFromPercent(percent);
            double shopGain = MusicSettings.ShopGainFromPercent(percent);
            double expected = Math.Min(1.0, menuGain * MusicSettings.ShopGainMultiplier);

            Assert.AreEqual(expected, shopGain, 0.0005, "Магазин должен звучать на 20 % громче меню в пределах предела AudioTrack");
            Assert.IsTrue(shopGain > menuGain, "Тема магазина всегда громче темы меню при той же настройке ползунка");
        }

        [TestMethod]
        public void ShopGainFromPercent_StopsAtVolumeCeiling()
        {
            Assert.AreEqual(1.0, MusicSettings.ShopGainFromPercent(100), 0.0001, "Громкость не может превышать предел AudioTrack");
            Assert.IsTrue(MusicSettings.ShopGainFromPercent(90) <= 1.0, "Даже с прибавкой 20 % громкость упирается в 1.0");
        }

        [DataTestMethod]
        [DataRow(10)]
        [DataRow(25)]
        [DataRow(50)]
        [DataRow(60)]
        public void BattleGainFromPercent_AppliesBattleMultiplierOverMenu(int percent)
        {
            double menuGain = MusicSettings.GainFromPercent(percent);
            double battleGain = MusicSettings.BattleGainFromPercent(percent);
            double expected = Math.Min(1.0, menuGain * MusicSettings.BattleGainMultiplier);

            Assert.AreEqual(expected, battleGain, 0.0005, "Бой должен звучать с множителем BattleGainMultiplier в пределах потолка AudioTrack");
            Assert.IsTrue(battleGain > menuGain, "Боевая тема громче темы меню при той же настройке ползунка");
        }

        [TestMethod]
        public void BattleGainFromPercent_StopsAtVolumeCeiling()
        {
            Assert.AreEqual(0.0, MusicSettings.BattleGainFromPercent(0), 0.0001);
            Assert.AreEqual(0.564, MusicSettings.BattleGainFromPercent(50), 0.0001);
            Assert.AreEqual(1.0, MusicSettings.BattleGainFromPercent(100), 0.0001);
            Assert.IsTrue(MusicSettings.BattleGainFromPercent(80) <= 1.0);
        }

        [TestMethod]
        public void MenuAndMapGainFromPercent_MatchOneDbReductionAndEqualEachOther()
        {
            Assert.AreEqual(0.0, MusicSettings.MenuGainFromPercent(0), 0.0001);
            Assert.AreEqual(0.4455, MusicSettings.MenuGainFromPercent(50), 0.0005);
            Assert.AreEqual(MusicSettings.MenuGainFromPercent(50), MusicSettings.MapGainFromPercent(50), 0.0001);
            Assert.AreEqual(MusicSettings.MenuGainFromPercent(100), MusicSettings.MapGainFromPercent(100), 0.0001);
        }

        [TestMethod]
        public void ShopGainFromPercent_IsSilentAtZero()
        {
            Assert.AreEqual(0.0, MusicSettings.ShopGainFromPercent(0), 0.0001, "При выключенной музыке магазин тоже молчит");
        }

        [DataTestMethod]
        [DataRow(0, 0)]
        [DataRow(2, 0)]
        [DataRow(3, 5)]
        [DataRow(26, 25)]
        [DataRow(48, 50)]
        [DataRow(100, 100)]
        public void SnapToStep_RoundsToFivePercent(int raw, int expected)
        {
            Assert.AreEqual(expected, MusicSettings.SnapToStep(raw));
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
