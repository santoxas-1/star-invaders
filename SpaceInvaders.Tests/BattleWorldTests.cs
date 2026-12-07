using Microsoft.VisualStudio.TestTools.UnitTesting;
using SpaceInvaders.Models;
using SpaceInvaders.Models.Enemies;
using SpaceInvaders.Services;

namespace SpaceInvaders.Tests
{
    [TestClass]
    public class BattleWorldTests
    {
        [TestMethod]
        public void UpdatePlayerShooting_RespectsShipBarrelsAndCooldown()
        {
            var world = new BattleWorld();
            var player = new Player(150, 480, 62, 44, 195)
            {
                WeaponsEnabled = true
            };

            world.UpdatePlayerShooting(0.016, player, isTouching: true, isPrototypeShip: true);
            Assert.AreEqual(2, world.Bullets.Count);

            // На перезарядке второй залп не появляется
            world.UpdatePlayerShooting(0.05, player, isTouching: true, isPrototypeShip: true);
            Assert.AreEqual(2, world.Bullets.Count);

            // На «Стриже-1» стреляет 1 ствол
            world.Clear();
            world.UpdatePlayerShooting(1.0, player, isTouching: true, isPrototypeShip: false);
            Assert.AreEqual(1, world.Bullets.Count);
        }

        [TestMethod]
        public void UpdateCombat_PlayerBulletKillsScoutAndAwardsScore()
        {
            var world = new BattleWorld();
            var player = new Player(150, 480, 62, 44, 195);
            var scout = new ScoutEnemy(0, 0, 100, 100, 36, 34, points: 25, maxHp: 10)
            {
                TargetX = 100,
                ShootTimer = 10
            };
            world.AddEnemy(scout);

            world.AddBullet(new Bullet(115, 110, 4, 14, -400, isFromPlayer: true, velocityX: 0, damage: 15, kind: BulletKind.PlayerLaser));
            world.UpdateCombat(0.016, player);

            Assert.IsFalse(scout.IsAlive, "Scout should be defeated when bullet damage exceeds HP.");
            Assert.AreEqual(25, world.Score);
            Assert.IsTrue(world.Explosions.Count >= 1, $"Expected at least 1 explosion, got {world.Explosions.Count}.");
        }

        [TestMethod]
        public void UpdateCombat_LargeAsteroidSplitsIntoShardsWhenDestroyed()
        {
            var world = new BattleWorld();
            var player = new Player(150, 480, 62, 44, 195);
            var large = new AsteroidEnemy(AsteroidKind.Large, 0, 100, 120, 48, 46, points: 50, maxHp: 20);
            world.AddEnemy(large);

            world.AddBullet(new Bullet(120, 130, 4, 14, -100, isFromPlayer: true, velocityX: 0, damage: 25, kind: BulletKind.PlayerLaser));
            world.UpdateCombat(0.016, player);

            Assert.IsFalse(large.IsAlive);
            Assert.AreEqual(50, world.Score);
            Assert.IsTrue(world.CountAliveEnemies() >= BalanceService.Current.Config.Enemies.AsteroidLarge.MinShards);
        }

        [TestMethod]
        public void UpdateCombat_EnemyBulletRaisesOnPlayerDestroyedAtZeroHp()
        {
            var world = new BattleWorld();
            var player = new Player(100, 400, 62, 44, 195, maxHp: 20, maxShield: 0);
            bool destroyedRaised = false;
            world.OnPlayerDestroyed += () => destroyedRaised = true;

            world.AddBullet(new Bullet(120, 415, 5, 10, 100, isFromPlayer: false, velocityX: 0, damage: 25, kind: BulletKind.EnemyPlasma));
            world.UpdateCombat(0.016, player);

            Assert.IsFalse(player.IsAlive, "Player should die when HP drops to zero.");
            Assert.IsTrue(destroyedRaised, "OnPlayerDestroyed must be raised when player dies.");
        }

        [TestMethod]
        public void UpdatePlayerShooting_RaisesOnPlayerFiredWithBarrelCount()
        {
            var world = new BattleWorld();
            var player = new Player(150, 480, 62, 44, 195) { WeaponsEnabled = true };
            int lastBarrels = 0;
            int fireCount = 0;
            world.OnPlayerFired += barrels =>
            {
                fireCount++;
                lastBarrels = barrels;
            };

            world.UpdatePlayerShooting(0.016, player, isTouching: true, isPrototypeShip: false);
            Assert.AreEqual(1, fireCount);
            Assert.AreEqual(1, lastBarrels);

            world.Clear();
            world.PlayerBonusBarrels = 1;
            world.UpdatePlayerShooting(0.016, player, isTouching: true, isPrototypeShip: false);
            Assert.AreEqual(2, fireCount);
            Assert.AreEqual(2, lastBarrels);

            world.Clear();
            world.PlayerBonusBarrels = 1;
            world.UpdatePlayerShooting(0.016, player, isTouching: true, isPrototypeShip: true);
            Assert.AreEqual(3, fireCount);
            Assert.AreEqual(3, lastBarrels);
        }

        [TestMethod]
        public void UpdateCombat_RaisesOnEnemyHitOnlyWhenSurviving_AndOnEnemyKilledWithLargeFlag()
        {
            var world = new BattleWorld();
            var player = new Player(150, 480, 62, 44, 195);
            int hits = 0;
            int kills = 0;
            bool lastLarge = false;
            world.OnEnemyHit += () => hits++;
            world.OnEnemyKilled += isLarge =>
            {
                kills++;
                lastLarge = isLarge;
            };

            var largeAsteroid = new AsteroidEnemy(AsteroidKind.Large, 0, 100, 120, 48, 46, points: 50, maxHp: 30);
            world.AddEnemy(largeAsteroid);

            // Первый удар не добивает крупный астероид -> срабатывает только OnEnemyHit
            world.AddBullet(new Bullet(120, 130, 4, 14, -100, isFromPlayer: true, velocityX: 0, damage: 10, kind: BulletKind.PlayerLaser));
            world.UpdateCombat(0.016, player);
            Assert.AreEqual(1, hits);
            Assert.AreEqual(0, kills);

            // Добивающий удар -> OnEnemyHit не дублируется, срабатывает OnEnemyKilled(true)
            world.AddBullet(new Bullet(120, 130, 4, 14, -100, isFromPlayer: true, velocityX: 0, damage: 25, kind: BulletKind.PlayerLaser));
            world.UpdateCombat(0.016, player);
            Assert.AreEqual(1, hits);
            Assert.AreEqual(1, kills);
            Assert.IsTrue(lastLarge);

            // Обычный разведчик -> OnEnemyKilled(false)
            var scout = new ScoutEnemy(0, 0, 200, 120, 36, 34, points: 25, maxHp: 10)
            {
                TargetX = 200,
                ShootTimer = 10
            };
            world.AddEnemy(scout);
            world.AddBullet(new Bullet(215, 130, 4, 14, -100, isFromPlayer: true, velocityX: 0, damage: 15, kind: BulletKind.PlayerLaser));
            world.UpdateCombat(0.016, player);
            Assert.AreEqual(1, hits);
            Assert.AreEqual(2, kills);
            Assert.IsFalse(lastLarge);
        }
    }
}
