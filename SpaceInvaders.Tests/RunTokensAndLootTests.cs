using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SpaceInvaders.Models;
using SpaceInvaders.Models.Enemies;
using SpaceInvaders.Services;

namespace SpaceInvaders.Tests
{
    // Комплексные тесты вехи v0.7: жетоны забега, физический дроп, магнит, магазин станций, ветки прокачки и миграция черновика v9
    [TestClass]
    public class RunTokensAndLootTests
    {
        [TestCleanup]
        public void Cleanup()
        {
            DebugSettings.Enabled = false;
            DebugSettings.FreeMapTeleport = false;
        }

        [TestMethod]
        public void LootDropTable_ReadsBalanceJsonChancesAmountsAndRewards()
        {
            var table = new LootDropTable(BalanceService.Current);

            var scout = table.GetScoutRule();
            Assert.AreEqual(LootDropKind.Small, scout.Kind);
            Assert.AreEqual(0.45, scout.ChanceFraction, 0.0001);
            Assert.AreEqual(5, scout.MinAmount);
            Assert.AreEqual(12, scout.MaxAmount);

            var medium = table.GetMediumRule();
            Assert.AreEqual(LootDropKind.Medium, medium.Kind);
            Assert.AreEqual(0.65, medium.ChanceFraction, 0.0001);
            Assert.AreEqual(15, medium.MinAmount);
            Assert.AreEqual(30, medium.MaxAmount);

            var smallRock = table.GetSmallRockRule();
            Assert.AreEqual(LootDropKind.Small, smallRock.Kind);
            Assert.AreEqual(0.20, smallRock.ChanceFraction, 0.0001);
            Assert.AreEqual(3, smallRock.MinAmount);
            Assert.AreEqual(6, smallRock.MaxAmount);

            var large = table.GetLargeRule();
            Assert.AreEqual(LootDropKind.Large, large.Kind);
            Assert.AreEqual(0.0, large.ChanceFraction, 0.0001);
            Assert.AreEqual(40, large.MinAmount);
            Assert.AreEqual(80, large.MaxAmount);

            Assert.AreEqual(55, table.GetWaveClearReward(1));
            Assert.AreEqual(70, table.GetWaveClearReward(2));
            Assert.AreEqual(85, table.GetWaveClearReward(3));
            Assert.AreEqual(250, table.GetBossKillReward());
        }

        [TestMethod]
        public void RunWallet_TracksBalanceEarnedSpentAndResetsCleanly()
        {
            var wallet = new RunWallet();
            Assert.AreEqual(0, wallet.Tokens);
            Assert.AreEqual(0, wallet.TotalEarned);
            Assert.AreEqual(0, wallet.TotalSpent);

            wallet.Add(150);
            Assert.AreEqual(150, wallet.Tokens);
            Assert.AreEqual(150, wallet.TotalEarned);
            Assert.AreEqual(0, wallet.TotalSpent);

            Assert.IsFalse(wallet.TrySpend(200));
            Assert.AreEqual(150, wallet.Tokens);
            Assert.AreEqual(0, wallet.TotalSpent);

            Assert.IsTrue(wallet.TrySpend(100));
            Assert.AreEqual(50, wallet.Tokens);
            Assert.AreEqual(150, wallet.TotalEarned);
            Assert.AreEqual(100, wallet.TotalSpent);

            wallet.ResetForNewRun();
            Assert.AreEqual(0, wallet.Tokens);
            Assert.AreEqual(0, wallet.TotalEarned);
            Assert.AreEqual(0, wallet.TotalSpent);
        }

        [TestMethod]
        public void BattleWorld_DropsOnlyOnPlayerKillsInBattle_NotOnTutorialOrRammingOrBoss()
        {
            var player = new Player(150, 500, 52, 44, 210, 100, 50);

            // 1. Обучение (IsLootEnabled = false): дроп выключен даже при убийстве разведчика выстрелом
            var tutWorld = new BattleWorld
            {
                IsLootEnabled = false,
                WaveHasPendingReinforcements = false
            };
            var tutScout = new ScoutEnemy(0, 0, 150, 120, 32, 24, 100, 5)
            {
                TargetX = 150,
                TargetY = 120,
                BehaviorState = EnemyBehaviorState.Patrol
            };
            tutWorld.Enemies.Add(tutScout);
            tutWorld.Bullets.Add(new Bullet(150, 120, 40, 24, 0, true, 0, 50, BulletKind.PlayerLaser));
            tutWorld.UpdateCombat(0.016, player);
            Assert.IsFalse(tutScout.IsAlive);
            Assert.AreEqual(0, tutWorld.ActiveLootCount);

            // 2. Таран (ramming пикирующего камикадзе) в обычном бою: дропа нет, даже если это единственный враг волны
            var battleWorld = new BattleWorld
            {
                IsLootEnabled = true,
                WaveHasPendingReinforcements = false
            };
            var ramDiver = new DiverEnemy(0, player.X + 8, player.Y + 8, 34, 34, 150, 20)
            {
                BehaviorState = EnemyBehaviorState.Diving,
                Vy = 200
            };
            battleWorld.Enemies.Add(ramDiver);
            battleWorld.UpdateCombat(0.016, player);
            Assert.IsFalse(ramDiver.IsAlive);
            Assert.AreEqual(0, battleWorld.ActiveLootCount);

            // 3. Босс не роняет физические жетоны
            var bossWorld = new BattleWorld
            {
                IsLootEnabled = true,
                WaveHasPendingReinforcements = false
            };
            var boss = new TutorialBossEnemy(100, 80, 110, 66, 500, 5)
            {
                TargetX = 100,
                TargetY = 80,
                BehaviorState = EnemyBehaviorState.Patrol
            };
            bossWorld.Enemies.Add(boss);
            bossWorld.Bullets.Add(new Bullet(boss.X + boss.Width * 0.5, boss.Y + boss.Height * 0.5, 20, 20, 0, true, 0, 50, BulletKind.PlayerLaser));
            bossWorld.UpdateCombat(0.016, player);
            Assert.IsFalse(boss.IsAlive);
            Assert.AreEqual(0, bossWorld.ActiveLootCount);
        }

        [TestMethod]
        public void BattleWorld_WavePityGuarantee_DropsSmallTokenOnLastPrimaryEnemyIfWaveHadNoDrops()
        {
            var world = new BattleWorld
            {
                IsLootEnabled = true,
                WaveHasPendingReinforcements = false
            };
            world.Rng.Reset(12345UL);

            var player = new Player(150, 500, 52, 44, 210, 100, 50);
            var scout = new ScoutEnemy(0, 0, 150, 120, 32, 24, 100, 5)
            {
                TargetX = 150,
                TargetY = 120,
                BehaviorState = EnemyBehaviorState.Patrol
            };
            world.Enemies.Add(scout);
            world.Bullets.Add(new Bullet(150, 120, 40, 24, 0, true, 0, 50, BulletKind.PlayerLaser));

            world.UpdateCombat(0.016, player);

            Assert.IsFalse(scout.IsAlive);
            Assert.AreEqual(1, world.ActiveLootCount);
            Assert.IsTrue(world.WaveDroppedAnyLoot);
            Assert.AreEqual(LootDropKind.Small, world.LootDrops[0].Kind);
            Assert.IsTrue(world.LootDrops[0].Value >= 5 && world.LootDrops[0].Value <= 12);
        }

        [TestMethod]
        public void BattleWorld_LootPickup14PxMarginAndMagnetPullWorkCorrectly()
        {
            var world = new BattleWorld();
            var player = new Player(150, 480, 52, 44, 210, 100, 50);

            int collectedSum = 0;
            world.OnLootCollected += amount => collectedSum += amount;

            // Токен за границей корпуса (+10 px <= 14 px): должен собраться за счёт увеличенного хитбокса
            world.SpawnLootDrop(player.X + player.Width + 10, player.Y + player.Height * 0.5, LootDropKind.Small, 9);
            world.UpdateCombat(0.016, player);
            Assert.AreEqual(9, collectedSum);
            Assert.AreEqual(0, world.ActiveLootCount);

            // Магнит радиуса 120 px притягивает токен на расстоянии < 120 px к кораблю
            var magnetWorld = new BattleWorld { LootMagnetRadiusPx = 120 };
            int magnetCollected = 0;
            magnetWorld.OnLootCollected += amount => magnetCollected += amount;
            magnetWorld.SpawnLootDrop(player.X + player.Width * 0.5 + 85, player.Y - 40, LootDropKind.Medium, 22);

            double initialDx = Math.Abs(magnetWorld.LootDrops[0].X - (player.X + player.Width * 0.5));
            for (int step = 0; step < 30 && magnetCollected == 0; step++)
            {
                magnetWorld.UpdateCombat(0.03, player);
            }

            Assert.IsTrue(
                magnetCollected == 22 || Math.Abs(magnetWorld.LootDrops[0].X - (player.X + player.Width * 0.5)) < initialDx,
                "Магнит должен притягивать жетон к кораблю");
        }

        [TestMethod]
        public void RunUpgradeState_And_ChainArc_EnforceMaxLevel5PricesAndBonusDamage()
        {
            var upgrades = new RunUpgradeState();
            Assert.AreEqual(0, upgrades.GetMagnetRadiusPx(BalanceService.Current), 0.01);
            Assert.AreEqual(100, upgrades.GetUpgradePrice(ShopUpgradeBranch.Hull, BalanceService.Current));

            for (int step = 1; step < RunUpgradeState.MaxLevel; step++)
            {
                Assert.IsTrue(upgrades.TryUpgrade(ShopUpgradeBranch.Magnet));
            }
            Assert.AreEqual(5, upgrades.GetLevel(ShopUpgradeBranch.Magnet));
            Assert.IsFalse(upgrades.TryUpgrade(ShopUpgradeBranch.Magnet));
            Assert.AreEqual(260, upgrades.GetMagnetRadiusPx(BalanceService.Current), 0.01);

            // Цепная дуга бьёт второго врага в радиусе 150 px (шанс 25% за попадание -> делаем до 30 попаданий по прочной цели)
            var world = new BattleWorld { PlayerHasChainArc = true };
            var player = new Player(150, 500, 52, 44, 210, 100, 50);
            var targetA = new DiverEnemy(0, 120, 140, 34, 34, 150, 500) { BehaviorState = EnemyBehaviorState.Patrol };
            var targetB = new DiverEnemy(1, 175, 140, 34, 34, 150, 500) { BehaviorState = EnemyBehaviorState.Patrol };
            double initialBHp = targetB.Hp;
            world.Enemies.Add(targetA);
            world.Enemies.Add(targetB);
            for (int shot = 0; shot < 30 && targetB.Hp >= initialBHp; shot++)
            {
                world.Bullets.Add(new Bullet(targetA.X, targetA.Y, targetA.Width, targetA.Height, 0, true, 0, 10, BulletKind.PlayerLaser));
                world.UpdateCombat(0.016, player);
            }

            Assert.IsTrue(targetB.Hp < initialBHp, "ChainArc должен нанести вторичный урон соседней цели");
            Assert.IsTrue(world.ChainArcs.Any(c => c.Life > 0f));
        }

        [TestMethod]
        public void ShopPreviewService_AttachedToRunContext_AppliesLevelsAndRepair()
        {
            var wallet = new RunWallet();
            var player = new Player(150, 480, 52, 44, 210, 100, 50);
            player.Hp = 60;
            var world = new BattleWorld();
            var expedition = new SectorExpeditionDirector(wallet);
            expedition.StartNewRun(world, new ArcadeWaveDirector(), player, seed: 55UL, spawnFirstWave: false);

            var shop = new ShopPreviewService(wallet, BalanceService.Current);
            shop.AttachRunContext(expedition, player, world, null);
            wallet.Add(400);
            shop.PrepareStationVisit(stationKey: 5, seed: 99UL, forceRefresh: true);

            Assert.AreEqual(400, shop.Tokens);
            Assert.IsTrue(shop.Offers.Any(o => o.Key == "HullPlating"));
            Assert.IsTrue(shop.Offers.Any(o => o.Key == "TokenMagnet"));

            var hullOffer = shop.Offers.First(o => o.Key == "HullPlating");
            Assert.AreEqual(ShopPurchaseOutcome.Success, shop.TryBuyOffer(hullOffer.SlotIndex));
            Assert.AreEqual(2, expedition.Upgrades.GetLevel(ShopUpgradeBranch.Hull));
            Assert.AreEqual(120, player.MaxHp, 0.01);

            var repairOffer = shop.Offers.First(o => o.Key == "HullRepair");
            Assert.AreEqual(ShopPurchaseOutcome.Success, shop.TryBuyOffer(repairOffer.SlotIndex));
            Assert.IsTrue(player.Hp > 60);

            shop.DetachRunContext();
        }

        [TestMethod]
        public void SectorExpeditionDirector_ShopNodeWarpComplete_RequestsStationShop()
        {
            var wallet = new RunWallet();
            var director = new SectorExpeditionDirector(wallet);
            var world = new BattleWorld();
            var arcade = new ArcadeWaveDirector();
            var player = new Player(150, 480, 52, 44, 210, 100, 50);

            DebugSettings.Enabled = true;
            DebugSettings.FreeMapTeleport = true;

            director.StartNewRun(world, arcade, player, seed: 77UL, spawnFirstWave: false);
            var shopNode = director.Map.Nodes.First(n => n.Type == SectorType.Shop);
            Assert.IsTrue(director.DebugExitToSectorMap(world));

            int openedStationKey = -1;
            director.OnRequestOpenStationShop += stationKey => openedStationKey = stationKey;

            Assert.IsTrue(director.TryDebugTeleportToNode(shopNode.Id, world, player));
            Assert.AreEqual(ExpeditionPhase.WarpPulseToSector, director.Phase);
            Assert.AreEqual(-1, openedStationKey);

            player.Shield = 10;
            director.FinishJumpIntoSector(world, arcade, player);

            Assert.AreEqual(shopNode.Id, openedStationKey);
            Assert.AreEqual(ExpeditionPhase.SectorMap, director.Phase);
            Assert.AreEqual(player.MaxShield, player.Shield, 0.01);
        }

        [TestMethod]
        public void GameDraft_V9RoundtripAndV8Migration_PreserveRunTokensAndShopUpgrades()
        {
            var wallet = new RunWallet();
            var director = new TutorialDirector(wallet);

            var player = new Player(150, 480, 52, 44, 210, 100, 50);
            director.Reset(player, isTutorial: false, deferArcadeStart: true);
            wallet.RestoreState(245, 345, 100);
            director.Expedition.Upgrades.SetLevel(ShopUpgradeBranch.Damage, 3);
            director.Expedition.Upgrades.HasMultiBarrel = true;
            director.Expedition.Upgrades.HasChainArc = true;

            var draft = GameDraftSerializer.Serialize(director.ExportDraftPayload(player));
            Assert.AreEqual(GameDraft.CurrentSchemaVersion, draft.SchemaVersion);
            Assert.IsTrue(GameDraftSerializer.TryDeserialize(draft, out var roundtrip));
            Assert.AreEqual(245, roundtrip.RunTokens);
            Assert.AreEqual(345, roundtrip.RunTokensEarned);
            Assert.AreEqual(100, roundtrip.RunTokensSpent);
            Assert.AreEqual(3, roundtrip.Expedition.ShopBranchLevels[(int)ShopUpgradeBranch.Damage]);
            Assert.IsTrue(roundtrip.Expedition.HasMultiBarrelModule);
            Assert.IsTrue(roundtrip.Expedition.HasChainArcModule);

            // Проверка миграции с v8 -> текущая схема
            draft.SchemaVersion = 8;
            draft.PayloadJson = draft.PayloadJson.Replace($"\"SchemaVersion\":{GameDraft.CurrentSchemaVersion}", "\"SchemaVersion\":8");
            Assert.IsTrue(GameDraftSerializer.TryDeserialize(draft, out var migrated));
            Assert.AreEqual(GameDraft.CurrentSchemaVersion, migrated.SchemaVersion);
        }
    }
}
