using Microsoft.VisualStudio.TestTools.UnitTesting;
using SpaceInvaders.Models;

namespace SpaceInvaders.Tests
{
    [TestClass]
    public class PlayerTests
    {
        [TestMethod]
        public void TakeDamage_AbsorbsShieldFirst_ThenDamagesHull()
        {
            var player = new Player(100, 400, 62, 44, 195, maxHp: 100, maxShield: 50);

            bool firstHit = player.TakeDamage(30);
            Assert.IsTrue(firstHit);
            Assert.AreEqual(20, player.Shield, 0.001);
            Assert.AreEqual(100, player.Hp, 0.001);
            Assert.IsTrue(player.IsAlive);

            // Пока активен таймер неуязвимости, повторный урон не проходит
            Assert.IsFalse(player.TakeDamage(30));

            // Сбрасываем неуязвимость и пробиваем щит, затем корпус
            player.InvulnTimer = 0;
            Assert.IsTrue(player.TakeDamage(20));
            Assert.AreEqual(0, player.Shield, 0.001);
            Assert.AreEqual(100, player.Hp, 0.001);

            player.InvulnTimer = 0;
            Assert.IsTrue(player.TakeDamage(40));
            Assert.AreEqual(60, player.Hp, 0.001);
            Assert.IsTrue(player.IsAlive);
        }

        [TestMethod]
        public void TakeDamage_KillsPlayerWhenHpReachesZero()
        {
            var player = new Player(100, 400, 62, 44, 195, maxHp: 50, maxShield: 0);

            Assert.IsTrue(player.TakeDamage(75));
            Assert.AreEqual(0, player.Hp, 0.001);
            Assert.IsFalse(player.IsAlive);
        }

        [TestMethod]
        public void UpdateVitals_RechargesShieldAfterDelay_UnlessFried()
        {
            var player = new Player(100, 400, 62, 44, 195, maxHp: 100, maxShield: 100)
            {
                Shield = 40,
                TimeSinceLastHit = 0,
                ShieldRegenDelay = 2.0,
                ShieldRegenRate = 20.0
            };

            player.UpdateVitals(1.0);
            Assert.IsFalse(player.IsShieldRecharging);
            Assert.AreEqual(40, player.Shield, 0.001);

            player.UpdateVitals(1.5);
            Assert.IsTrue(player.IsShieldRecharging);
            Assert.AreEqual(70, player.Shield, 0.001);

            player.ShieldsFried = true;
            player.UpdateVitals(1.0);
            Assert.IsFalse(player.IsShieldRecharging);
            Assert.AreEqual(70, player.Shield, 0.001);
        }
    }
}
