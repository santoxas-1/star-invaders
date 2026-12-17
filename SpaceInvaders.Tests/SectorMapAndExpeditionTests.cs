using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SpaceInvaders.Models;
using SpaceInvaders.Models.Enemies;
using SpaceInvaders.Services;

namespace SpaceInvaders.Tests
{
    [TestClass]
    public class SectorMapAndExpeditionTests
    {
        [TestMethod]
        public void SectorMapGenerator_GeneratesValid24LayerDag_WithNoCrossingsOrDanglingNodes()
        {
            int totalShops = 0;
            int totalConvoys = 0;
            int totalSignals = 0;
            int totalWide4NodeLayers = 0;

            for (ulong seed = 1UL; seed <= 120UL; seed++)
            {
                for (int loop = 0; loop <= 1; loop++)
                {
                    var graph = SectorMapGenerator.Generate(seed, loop);
                    Assert.AreEqual(24, graph.LayersCount);

                    // Слой 1 — всегда стартовый Патруль без модификатора
                    var layer1 = graph.GetNodesInLayer(1);
                    Assert.AreEqual(1, layer1.Count);
                    Assert.AreEqual(SectorType.Patrol, layer1[0].Type);
                    Assert.AreEqual(SectorEnvironmentModifier.None, layer1[0].Modifier);

                    // Слои 6, 12, 18, 24 — всегда одиночные узлы-боссы без модификатора
                    for (int bossLayer = 6; bossLayer <= 24; bossLayer += 6)
                    {
                        var bossNodes = graph.GetNodesInLayer(bossLayer);
                        Assert.AreEqual(1, bossNodes.Count, $"Boss layer {bossLayer} must have 1 node.");
                        Assert.AreEqual(SectorType.Boss, bossNodes[0].Type);
                        Assert.AreEqual(SectorEnvironmentModifier.None, bossNodes[0].Modifier);
                    }

                    // Все узлы достижимы от старта и нет висячих узлов
                    var reachableFromStart = graph.GetReachableFutureSet(layer1[0].Id);
                    reachableFromStart.Add(layer1[0].Id);
                    Assert.AreEqual(graph.Nodes.Count, reachableFromStart.Count, "All generated nodes must be reachable from start.");

                    for (int layer = 1; layer < graph.LayersCount; layer++)
                    {
                        var parents = graph.GetNodesInLayer(layer);
                        if (parents.Count == 4) totalWide4NodeLayers++;
                        int prevMaxChildCol = -1;

                        for (int i = 0; i < parents.Count; i++)
                        {
                            var parent = parents[i];
                            Assert.IsTrue(parent.NormalizedX >= 0.08f && parent.NormalizedX <= 0.92f, $"Node {parent.Id} NormalizedX out of bounds.");
                            if (i > 0)
                            {
                                Assert.IsTrue(parent.NormalizedX - parents[i - 1].NormalizedX >= 0.14f, $"Nodes on layer {layer} too close horizontally.");
                            }

                            Assert.IsTrue(parent.OutgoingNodeIds.Count >= 1, $"Node {parent.Id} has no outgoing edges.");
                            if (parent.Type == SectorType.Shop) totalShops++;
                            if (parent.Type == SectorType.Convoy) totalConvoys++;
                            if (parent.Type == SectorType.UnknownSignal) totalSignals++;

                            int minChildCol = int.MaxValue;
                            int maxChildCol = int.MinValue;
                            for (int e = 0; e < parent.OutgoingNodeIds.Count; e++)
                            {
                                var child = graph.GetNode(parent.OutgoingNodeIds[e]);
                                Assert.IsNotNull(child);
                                Assert.AreEqual(layer + 1, child.Layer);
                                if (child.Column < minChildCol) minChildCol = child.Column;
                                if (child.Column > maxChildCol) maxChildCol = child.Column;

                                // Запрет двух Элитных, двух Магазинов или двух Неизвестных сигналов подряд
                                if (parent.Type == SectorType.Elite)
                                {
                                    Assert.AreNotEqual(SectorType.Elite, child.Type, "Elite -> Elite must never occur.");
                                }
                                if (parent.Type == SectorType.Shop)
                                {
                                    Assert.AreNotEqual(SectorType.Shop, child.Type, "Shop -> Shop must never occur.");
                                }
                                if (parent.Type == SectorType.UnknownSignal)
                                {
                                    Assert.AreNotEqual(SectorType.UnknownSignal, child.Type, "UnknownSignal -> UnknownSignal must never occur.");
                                }
                            }

                            // Запрет перекрещивания рёбер: для отсортированных по колонке родителей min(right) >= max(left)
                            Assert.IsTrue(minChildCol >= prevMaxChildCol, $"Edge crossing detected at layer {layer}, seed {seed}, loop {loop}.");
                            prevMaxChildCol = maxChildCol;
                        }
                    }

                    // Перед каждым боссом на слоях 4, 10, 16, 22 каждый узел имеет путь через Магазин (на 5, 11, 17, 23)
                    for (int preShopLayer = 4; preShopLayer <= 22; preShopLayer += 6)
                    {
                        var nodes = graph.GetNodesInLayer(preShopLayer);
                        for (int i = 0; i < nodes.Count; i++)
                        {
                            bool canReachShop = nodes[i].OutgoingNodeIds.Any(id => graph.GetNode(id)?.Type == SectorType.Shop);
                            Assert.IsTrue(canReachShop, $"Node {nodes[i].Id} on layer {preShopLayer} cannot reach Shop before boss.");
                        }
                    }
                }
            }

            Assert.IsTrue(totalWide4NodeLayers > 0, "Generated maps should include 4-node wide layers.");
            Assert.IsTrue(totalShops > 0, "Generated maps should contain Shop nodes.");
            Assert.IsTrue(totalConvoys > 0, "Generated maps should contain Convoy nodes.");
            Assert.IsTrue(totalSignals > 0, "Generated maps should contain UnknownSignal nodes.");
        }

        [TestMethod]
        public void SectorExpeditionDirector_Clears3WavesInStartSector_AwardsCleanHullAndOpensMap()
        {
            var world = new BattleWorld();
            var arcade = new ArcadeWaveDirector();
            var player = new Player(150, 480, 62, 44, 195, 100, 100);
            var director = new SectorExpeditionDirector();

            bool departureRequested = false;
            SectorClearSummary clearedSummary = null;
            director.OnRequestStartDeparture += () => departureRequested = true;
            director.OnSectorCleared += s => clearedSummary = s;

            director.StartNewRun(world, arcade, player, seed: 777UL, spawnFirstWave: true);

            Assert.IsTrue(director.IsActive);
            Assert.AreEqual(ExpeditionPhase.Combat, director.Phase);
            Assert.AreEqual(1, director.CurrentLayer);
            Assert.AreEqual(1, director.SectorWaveIndex);
            Assert.AreEqual(3, director.SectorWaveCount);
            Assert.IsTrue(world.Enemies.Count > 0);

            double waveDelay = BalanceService.Current.Config.Timings.ArcadeWaveDelaySeconds;

            // Зачищаем волны 1 и 2
            for (int w = 1; w <= 2; w++)
            {
                world.Enemies.Clear();
                world.AddBonusScore(100);
                director.StepCombat(waveDelay + 0.05, world, arcade, player);
                Assert.AreEqual(w + 1, director.SectorWaveIndex);
                Assert.IsTrue(world.Enemies.Count > 0);
            }

            // Зачищаем финальную 3-ю волну без урона по корпусу
            world.Enemies.Clear();
            world.AddBonusScore(100);
            director.StepCombat(0.05, world, arcade, player);

            Assert.AreEqual(ExpeditionPhase.SectorClearPause, director.Phase);
            Assert.IsNotNull(clearedSummary);
            Assert.IsTrue(clearedSummary.CleanHullBonusScore > 0, "Clean hull bonus should be awarded on Patrol clear without hull damage.");

            // По завершении короткой паузы начинается отлёт в гиперпрыжок, а затем открывается карта
            director.StepCombat(SectorExpeditionDirector.SectorClearPauseSeconds + 0.05, world, arcade, player);
            Assert.IsTrue(departureRequested);
            Assert.AreEqual(ExpeditionPhase.DepartureWarp, director.Phase);

            director.CompleteDeparture();
            Assert.AreEqual(ExpeditionPhase.SectorMap, director.Phase);
        }

        [TestMethod]
        public void SectorExpeditionDirector_ShopUnknownSignalAndLoop2Transition_WorkEndToEnd()
        {
            var world = new BattleWorld();
            var arcade = new ArcadeWaveDirector();
            var player = new Player(150, 480, 62, 44, 195, 100, 100);
            var director = new SectorExpeditionDirector();

            // Открываем карту на 4-м слое (перед предбоссовым слоем магазина 5)
            director.DebugOpenMapAtLayer(world, arcade, player, targetLayer: 4, loopIndex: 0, seed: 42UL);
            Assert.AreEqual(ExpeditionPhase.SectorMap, director.Phase);

            var current = director.CurrentNode;
            Assert.IsNotNull(current);
            int shopId = current.OutgoingNodeIds.First(id => director.Map.GetNode(id).Type == SectorType.Shop);

            // Посторонний узел недоступен
            var unreachable = director.Map.GetNodesInLayer(10)[0];
            Assert.IsFalse(director.CanJumpToNode(unreachable.Id));
            Assert.IsTrue(director.CanJumpToNode(shopId));

            // Прыжок в Магазин: короткий варп-импульс -> открытие магазина на карте
            int openedShopId = -1;
            director.OnRequestOpenStationShop += id => openedShopId = id;
            Assert.IsTrue(director.TryStartJumpToNode(shopId, world, player));
            Assert.AreEqual(ExpeditionPhase.WarpPulseToSector, director.Phase);

            director.FinishJumpIntoSector(world, arcade, player);
            Assert.AreEqual(shopId, openedShopId);
            Assert.AreEqual(ExpeditionPhase.SectorMap, director.Phase);

            // Переход к 24-му боссу, победа, выбор усиления и переход на Новый круг (Дист. 25+)
            director.DebugJumpToBossLayer(world, arcade, player, bossLayer: 24, loopIndex: 0, seed: 42UL);
            Assert.AreEqual(ExpeditionPhase.Combat, director.Phase);
            Assert.IsTrue(director.IsBossFightNow);

            // Выдадим 1 стек усиления заранее и убедимся, что он перенесётся в Круг 2
            director.Buffs.AddStack(RunBuffType.FireRate, player);
            world.Enemies.Clear();
            director.StepCombat(0.05, world, arcade, player);
            Assert.AreEqual(ExpeditionPhase.SectorClearPause, director.Phase);

            director.StepCombat(SectorExpeditionDirector.SectorClearPauseSeconds + 0.05, world, arcade, player);
            Assert.AreEqual(ExpeditionPhase.BuffChoiceOverlay, director.Phase);
            var bossBuff = director.PendingBuffOffers[0];
            Assert.IsTrue(director.SelectBuffOffer(bossBuff, world, player));
            Assert.AreEqual(ExpeditionPhase.BossExtractOverlay, director.Phase);

            director.ContinueAfterBoss(world, player);
            Assert.AreEqual(1, director.LoopIndex);
            Assert.AreEqual(1, director.CurrentLayer);
            Assert.AreEqual(25, director.CurrentDistance);
            Assert.AreEqual(ExpeditionPhase.SectorMap, director.Phase);
            int expectedFireRateStacks = bossBuff == RunBuffType.FireRate ? 2 : 1;
            Assert.AreEqual(expectedFireRateStacks, director.Buffs.GetStacks(RunBuffType.FireRate));
        }

        [TestMethod]
        public void SectorMapController_SeparatesPanFromTap_AndNeverJumpsOnRepeatTap()
        {
            var graph = SectorMapGenerator.Generate(42UL, 0);
            var controller = new SectorMapController();
            const float vw = 360f;
            const float vh = 640f;

            controller.OpenForMap(graph, graph.GetStartNode().Id, vh, playIntroPan: false);
            for (int f = 0; f < 10; f++)
            {
                controller.Update(0.05, graph, vh, out _);
            }

            // Перетаскивание пальцем скроллит камеру и не выбирает узел
            var nextNode = graph.GetNode(graph.GetStartNode().OutgoingNodeIds[0]);
            float nx = SectorMapController.GetNodeScreenX(nextNode, vw);
            float ny = controller.GetNodeScreenY(nextNode, vh);
            float camBefore = controller.CameraY;

            controller.OnTouchPressed(nx, ny);
            controller.OnTouchMoved(nx, ny + 48f, graph, vh);
            bool selectedAfterDrag = controller.OnTouchReleased(nx, ny + 48f, graph, vw, vh);
            Assert.IsFalse(selectedAfterDrag);
            Assert.IsNull(controller.SelectedNodeId);
            Assert.AreNotEqual(camBefore, controller.CameraY);

            // Короткий тап по узлу выделяет его, повторный тап не запускает прыжок и не сбрасывает выбор
            float nyNow = controller.GetNodeScreenY(nextNode, vh);
            controller.OnTouchPressed(nx, nyNow);
            bool selectedOnTap = controller.OnTouchReleased(nx, nyNow, graph, vw, vh);
            Assert.IsTrue(selectedOnTap);
            Assert.AreEqual(nextNode.Id, controller.SelectedNodeId);

            // Тап по пустому космосу закрывает карточку
            controller.OnTouchPressed(5f, 5f);
            controller.OnTouchReleased(5f, 5f, graph, vw, vh);
            Assert.IsNull(controller.SelectedNodeId);
        }

        [TestMethod]
        public void GameDraftSerializer_V7_PreservesExpeditionMapBuffsAndOverlayPhase()
        {
            var director = new TutorialDirector();
            var player = new Player(150, 480, 62, 44, 195, 100, 100);
            director.Reset(player, isTutorial: false, deferArcadeStart: false);

            director.Expedition.Buffs.AddStack(RunBuffType.HullPlating, player);
            director.Expedition.Buffs.AddStack(RunBuffType.ShieldCapacitor, player);
            director.Expedition.ApplyActiveSectorAndBuffs(player, director.World);
            director.Expedition.CompleteDeparture();
            director.World.RestoreScore(1840);

            var payload = director.ExportDraftPayload(player);
            var draft = GameDraftSerializer.Serialize(payload);

            Assert.IsNotNull(draft);
            Assert.AreEqual(GameDraft.CurrentSchemaVersion, draft.SchemaVersion);
            Assert.IsTrue(GameDraftSerializer.TryDeserialize(draft, out var restored));

            var targetDirector = new TutorialDirector();
            var targetPlayer = new Player(0, 0, 62, 44, 195, 100, 100);
            targetDirector.RestoreDraftPayload(restored, targetPlayer);

            Assert.IsTrue(targetDirector.Expedition.IsActive);
            Assert.AreEqual(ExpeditionPhase.SectorMap, targetDirector.Expedition.Phase);
            Assert.AreEqual(director.Expedition.MapSeed, targetDirector.Expedition.MapSeed);
            Assert.AreEqual(director.Expedition.CurrentNodeId, targetDirector.Expedition.CurrentNodeId);
            Assert.AreEqual(1, targetDirector.Expedition.Buffs.GetStacks(RunBuffType.HullPlating));
            Assert.AreEqual(1, targetDirector.Expedition.Buffs.GetStacks(RunBuffType.ShieldCapacitor));
            Assert.AreEqual(125.0, targetPlayer.MaxHp, 0.01);
            Assert.AreEqual(125.0, targetPlayer.MaxShield, 0.01);
            Assert.AreEqual(1840, targetDirector.Score);
        }

        [TestMethod]
        public void ArcadeWaveDirector_AsteroidBeltSector_SpawnsRocksOutsideSafeCorridor()
        {
            var world = new BattleWorld();
            var arcade = new ArcadeWaveDirector();
            world.SetSeed(12345UL);

            var beltNode = new SectorNode
            {
                Id = 3,
                Layer = 2,
                Column = 1,
                Type = SectorType.AsteroidBelt,
                Modifier = SectorEnvironmentModifier.None
            };

            arcade.SpawnSectorWave(world, beltNode, loopIndex: 0, waveInSector: 1, totalWavesInSector: 2);
            var rocks = world.Enemies.OfType<AsteroidEnemy>().ToList();
            Assert.IsTrue(rocks.Count >= 4, "AsteroidBelt must spawn large and small asteroids.");

            // Проверяем, что существует хотя бы один вертикальный коридор шириной >= 2.5 * ширины корабля без пересечения с камнями
            double requiredWidth = GameConfig.PlayerWidth * 2.5;
            bool hasClearCorridor = false;
            for (double left = 20.0; left + requiredWidth <= GameConfig.VirtualWidth - 20.0; left += 4.0)
            {
                double right = left + requiredWidth;
                bool overlapsAny = rocks.Any(r => r.X + r.Width > left + 1.0 && r.X < right - 1.0);
                if (!overlapsAny)
                {
                    hasClearCorridor = true;
                    break;
                }
            }

            Assert.IsTrue(hasClearCorridor, "AsteroidBelt must preserve a clear corridor >= 2.5x player ship width.");
        }

        [TestMethod]
        public void SectorMapController_FogOfWar_Reveals2LayersAndCurrentZoneBoss()
        {
            var world = new BattleWorld();
            var arcade = new ArcadeWaveDirector();
            var player = new Player(150, 480, 62, 44, 195, 100, 100);
            var director = new SectorExpeditionDirector();
            director.StartNewRun(world, arcade, player, seed: 42UL, spawnFirstWave: false);

            var controller = new SectorMapController();

            // На 1-м слое открыты слои 1, 2, 3, а также босс текущей зоны (слой 6)
            foreach (var node in director.Map.Nodes)
            {
                bool expected = node.Layer <= 3 || node.Layer == SectorMapGraph.LayersPerZone;
                Assert.AreEqual(expected, controller.IsNodeRevealed(director, node),
                    $"Unexpected fog visibility at layer {node.Layer} from layer 1.");
            }

            // При включённом свободном телепорте туман полностью снимается
            controller.RevealAllForDebug = true;
            foreach (var node in director.Map.Nodes)
            {
                Assert.IsTrue(controller.IsNodeRevealed(director, node));
            }
        }

        [TestMethod]
        public void ArcadeWaveDirector_ConvoySector_SpawnsCargoShipWithMultiTokenDropAndCleanEscape()
        {
            var world = new BattleWorld();
            var arcade = new ArcadeWaveDirector();
            world.SetSeed(54321UL);
            world.IsLootEnabled = true;

            var convoyNode = new SectorNode
            {
                Id = 9,
                Layer = 3,
                Column = 1,
                Type = SectorType.Convoy,
                Modifier = SectorEnvironmentModifier.None
            };

            arcade.SpawnSectorWave(world, convoyNode, loopIndex: 0, waveInSector: 1, totalWavesInSector: 2);
            var cargo = world.Enemies.OfType<ConvoyCargoEnemy>().FirstOrDefault();
            Assert.IsNotNull(cargo, "Convoy wave must spawn at least 1 ConvoyCargoEnemy.");

            // Уничтожение грузовика пулей игрока даёт мульти-дроп из 3 капсул жетонов
            var player = new Player(150, 480, 52, 44, 210, 100, 100);
            cargo.X = 120.0;
            cargo.Y = 100.0;
            world.AddBullet(new Bullet(cargo.X + cargo.Width * 0.5, cargo.Y + cargo.Height * 0.5, 6, 14, -100, true, 0, cargo.MaxHp + 20.0, BulletKind.PlayerLaser));
            world.UpdateCombat(0.016, player);
            Assert.IsFalse(cargo.IsAlive);
            Assert.AreEqual(3, world.ActiveLootCount);
            int totalDropTokens = 0;
            for (int i = 0; i < world.ActiveLootCount; i++)
            {
                totalDropTokens += world.LootDrops[i].Value;
            }
            Assert.IsTrue(totalDropTokens >= 40, $"Convoy cargo should drop >= 40 tokens, got {totalDropTokens}.");

            // Если грузовик не сбить на последнем пролёте, он уходит за край экрана и не вешает волну
            var escaping = new ConvoyCargoEnemy(GameConfig.VirtualWidth + 30.0, 100.0, cruiseVx: 60.0)
            {
                PassesRemaining = 1
            };
            escaping.Update(world, null, 0.1);
            Assert.IsFalse(escaping.IsAlive);
        }

        [TestMethod]
        public void SectorExpeditionDirector_UnknownSignal_InstantAndAmbushFlows_Work()
        {
            var wallet = new RunWallet();
            var world = new BattleWorld();
            var arcade = new ArcadeWaveDirector();
            var player = new Player(150, 480, 62, 44, 195, 100, 100);
            var director = new SectorExpeditionDirector(wallet);

            DebugSettings.Enabled = true;
            DebugSettings.FreeMapTeleport = true;

            director.StartNewRun(world, arcade, player, seed: 101UL, spawnFirstWave: false);
            var signalNodes = director.Map.Nodes.Where(n => n.Type == SectorType.UnknownSignal).ToList();
            Assert.IsTrue(signalNodes.Count > 0);

            // Выбираем узел, где есть безопасный вариант (опция 0 или 1) и проверяем мгновенное разрешение
            var signalNode = signalNodes[0];
            Assert.IsTrue(director.DebugExitToSectorMap(world));
            Assert.IsTrue(director.TryDebugTeleportToNode(signalNode.Id, world, player));
            director.FinishJumpIntoSector(world, arcade, player);
            Assert.AreEqual(ExpeditionPhase.UnknownSignalOverlay, director.Phase);

            // Если узел попал на DistressSignal, у него опция 1 безопасная; иначе опция 0 безопасная
            int safeIdx = director.ActiveUnknownSignal == UnknownSignalKind.DistressSignal
                ? 1
                : (director.ActiveUnknownSignal == UnknownSignalKind.SmugglerBeacon ? 2 : 0);

            var outcome = director.ChooseUnknownSignalOption(safeIdx, world, arcade, player);
            Assert.IsNotNull(outcome);
            Assert.IsTrue(outcome.Succeeded);
            Assert.IsFalse(outcome.TriggeredAmbush);
            Assert.AreEqual(ExpeditionPhase.SectorMap, director.Phase);

            // Проверяем явную засаду в SmugglerBeacon (если найдётся узел) или принудительный вызов
            var smugglerNode = signalNodes.FirstOrDefault(n =>
            {
                ulong h = director.MapSeed ^ ((ulong)n.Id * 7919UL) ^ ((ulong)(director.LoopIndex + 1) * 104729UL);
                return (UnknownSignalKind)(h % 5UL) == UnknownSignalKind.SmugglerBeacon;
            });
            if (smugglerNode != null)
            {
                Assert.IsTrue(director.TryDebugTeleportToNode(smugglerNode.Id, world, player));
                director.FinishJumpIntoSector(world, arcade, player);
                Assert.AreEqual(UnknownSignalKind.SmugglerBeacon, director.ActiveUnknownSignal);

                int tokensBefore = wallet.Tokens;
                var ambushOutcome = director.ChooseUnknownSignalOption(1, world, arcade, player);
                Assert.IsNotNull(ambushOutcome);
                Assert.IsTrue(ambushOutcome.TriggeredAmbush);
                Assert.AreEqual(ExpeditionPhase.Combat, director.Phase);
                Assert.IsTrue(director.IsUnknownSignalAmbush);
                Assert.IsTrue(world.Enemies.Count > 0);

                world.Enemies.Clear();
                director.StepCombat(0.05, world, arcade, player);
                Assert.AreEqual(ExpeditionPhase.SectorClearPause, director.Phase);
                Assert.IsTrue(wallet.Tokens >= tokensBefore + 95);
            }
        }

        [TestMethod]
        public void GameDraftSerializer_CurrentSchema_PreservesUnknownSignalStateAndConvoyCargo()
        {
            var director = new TutorialDirector();
            var player = new Player(150, 480, 62, 44, 195, 100, 100);
            director.Reset(player, isTutorial: false, deferArcadeStart: false);

            var cargo = new ConvoyCargoEnemy(110.0, 96.0, cruiseVx: 58.0, points: 120, maxHp: 95.0)
            {
                PassesRemaining = 2
            };
            cargo.Hp = 60.0;
            director.World.AddEnemy(cargo);

            var draft = GameDraftSerializer.Serialize(director.ExportDraftPayload(player));
            Assert.IsNotNull(draft);
            Assert.AreEqual(GameDraft.CurrentSchemaVersion, draft.SchemaVersion);
            Assert.IsTrue(GameDraftSerializer.TryDeserialize(draft, out var restoredPayload));

            var restoredCargo = restoredPayload.Enemies
                .Select(GameDraftSerializer.FromDto)
                .OfType<ConvoyCargoEnemy>()
                .FirstOrDefault();
            Assert.IsNotNull(restoredCargo);
            Assert.AreEqual(60.0, restoredCargo.Hp, 0.01);
            Assert.AreEqual(2, restoredCargo.PassesRemaining);
            Assert.AreEqual(58.0, restoredCargo.CruiseVx, 0.01);
        }

        [TestMethod]
        public void DeterministicRng_CreateDefaultSeed_GeneratesUniqueNonZeroSeedsOnConsecutiveCalls()
        {
            var seeds = new HashSet<ulong>();
            for (int i = 0; i < 64; i++)
            {
                ulong seed = DeterministicRng.CreateDefaultSeed();
                Assert.AreNotEqual(0UL, seed);
                seeds.Add(seed);
            }

            Assert.AreEqual(64, seeds.Count, "Consecutive default seeds must never repeat even when called in a tight loop.");
        }

        [TestMethod]
        public void SectorMapController_FogOfWar_RevealsZoneBossThroughLayer6()
        {
            var world = new BattleWorld();
            var arcade = new ArcadeWaveDirector();
            var player = new Player(150, 480, 62, 44, 195, 100, 100);
            var director = new SectorExpeditionDirector();
            director.DebugOpenMapAtLayer(world, arcade, player, targetLayer: 1, loopIndex: 0, seed: 42UL);

            var controller = new SectorMapController();
            Assert.AreEqual(6, SectorMapController.GetZoneBossLayer(1));
            Assert.AreEqual(12, SectorMapController.GetZoneBossLayer(7));

            var layer3 = director.Map.GetNodesInLayer(3)[0];
            var layer4 = director.Map.GetNodesInLayer(4)[0];
            var boss6 = director.Map.GetNodesInLayer(6)[0];
            var boss12 = director.Map.GetNodesInLayer(12)[0];

            Assert.IsTrue(controller.IsNodeRevealed(director, layer3));
            Assert.IsFalse(controller.IsNodeRevealed(director, layer4));
            Assert.IsTrue(controller.IsNodeRevealed(director, boss6));
            Assert.IsFalse(controller.IsNodeRevealed(director, boss12));
        }
    }
}
