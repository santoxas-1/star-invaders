using Microsoft.VisualStudio.TestTools.UnitTesting;
using SpaceInvaders.Models;
using SpaceInvaders.Services;

namespace SpaceInvaders.Tests
{
    [TestClass]
    public class BalanceServiceTests
    {
        [TestMethod]
        public void BalanceService_LoadsAllJsonSections()
        {
            var cfg = BalanceService.Current.Config;

            Assert.IsNotNull(cfg);
            Assert.IsNotNull(cfg.Timings);
            Assert.IsNotNull(cfg.ShipsAndWeapons);
            Assert.IsNotNull(cfg.Enemies);
            Assert.IsNotNull(cfg.Waves);

            Assert.IsTrue(cfg.Timings.DialogHoldSeconds > 0);
            Assert.IsTrue(cfg.Timings.HyperjumpDurationSeconds > 0);

            Assert.AreEqual(2, cfg.ShipsAndWeapons.Vanguard.Barrels);
            Assert.AreEqual(1, cfg.ShipsAndWeapons.Swift1.Barrels);
            Assert.IsTrue(cfg.Enemies.TutorialBoss.Hp > 0);
            Assert.IsTrue(cfg.Waves.Arcade.BaseScouts > 0);
        }

        [TestMethod]
        public void GetEngineUpgradeMultiplier_ClampsOutOfRangeLevels()
        {
            var mults = BalanceService.Current.Config.ShipsAndWeapons.EngineMultipliers;

            Assert.IsTrue(mults.Count >= 5);
            Assert.AreEqual(mults[0], GameConfig.GetEngineUpgradeMultiplier(0));
            Assert.AreEqual(mults[0], GameConfig.GetEngineUpgradeMultiplier(1));
            Assert.AreEqual(mults[2], GameConfig.GetEngineUpgradeMultiplier(3));
            Assert.AreEqual(mults[mults.Count - 1], GameConfig.GetEngineUpgradeMultiplier(99));
        }
    }
}
