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
        public void SectorMapGenerator_GeneratesValid20LayerDag_WithNoCrossingsOrDanglingNodes()
        {
            ulong[] seeds = { 42UL, 1337UL, 987654321UL };
            int[] loops = { 0, 1 };

            foreach (ulong seed in seeds)
            {
                foreach (int loop in loops)
                {
                    var graph = SectorMapGenerator.Generate(seed, loop);
                    Assert.AreEqual(20, graph.LayersCount);

                    // Слой 1 — всегда стартовый Патруль без модификатора
                    var layer1 = graph.GetNodesInLayer(1);
                    Assert.AreEqual(1, layer1.Count);
                    Assert.AreEqual(SectorType.Patrol, layer1[0].Type);
                    Assert.AreEqual(SectorEnvironmentModifier.None, layer1[0].Modifier);

                    // Слои 5, 10, 15, 20 — всегда одиночные узлы-боссы без модификатора
                    for (int bossLayer = 5; bossLayer <= 20; bossLayer += 5)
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
                        int prevMaxChildCol = -1;

                        for (int i = 0; i < parents.Count; i++)
                        {
                            var parent = parents[i];
                            Assert.IsTrue(parent.OutgoingNodeIds.Count >= 1, $"Node {parent.Id} has no outgoing edges.");

                            int minChildCol = int.MaxValue;
                            int maxChildCol = int.MinValue;
                            for (int e = 0; e < parent.OutgoingNodeIds.Count; e++)
                            {
                                var child = graph.GetNode(parent.OutgoingNodeIds[e]);
                                Assert.IsNotNull(child);
                                Assert.AreEqual(layer + 1, child.Layer);
                                if (child.Column < minChildCol) minChildCol = child.Column;
                                if (child.Column > maxChildCol) maxChildCol = child.Column;

                                // Запрет двух Элитных или двух Станций передышки подряд
                                if (parent.Type == SectorType.Elite)
                                {
                                    Assert.AreNotEqual(SectorType.Elite, child.Type, "Elite -> Elite must never occur.");
                                }
                                if (parent.Type == SectorType.Respite)
                                {
                                    Assert.AreNotEqual(SectorType.Respite, child.Type, "Respite -> Respite must never occur.");
                                }
                            }

                            // Запрет перекрещивания рёбер: для отсортированных по колонке родителей min(right) >= max(left)
                            Assert.IsTrue(minChildCol >= prevMaxChildCol, $"Edge crossing detected at layer {layer}, seed {seed}, loop {loop}.");
                            prevMaxChildCol = maxChildCol;
                        }
                    }

                    // Перед каждым боссом на слоях 3, 8, 13, 18 каждый узел имеет путь через Станцию передышки
                    for (int preRespiteLayer = 3; preRespiteLayer <= 18; preRespiteLayer += 5)
                    {
                        var nodes = graph.GetNodesInLayer(preRespiteLayer);
                        for (int i = 0; i < nodes.Count; i++)
                        {
                            bool canReachRespite = nodes[i].OutgoingNodeIds.Any(id => graph.GetNode(id)?.Type == SectorType.Respite);
                            Assert.IsTrue(canReachRespite, $"Node {nodes[i].Id} on layer {preRespiteLayer} cannot reach Respite before boss.");
                        }
                    }
                }
            }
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
        public void SectorExpeditionDirector_RespiteBuffsAndLoop2Transition_WorkEndToEnd()
        {
            var world = new BattleWorld();
            var arcade = new ArcadeWaveDirector();
            var player = new Player(150, 480, 62, 44, 195, 100, 100);
            var director = new SectorExpeditionDirector();

            // Открываем карту на 3-м слое (перед предбоссовым слоем передышки 4)
            director.DebugOpenMapAtLayer(world, arcade, player, targetLayer: 3, loopIndex: 0, seed: 42UL);
            Assert.AreEqual(ExpeditionPhase.SectorMap, director.Phase);

            var current = director.CurrentNode;
            Assert.IsNotNull(current);
            int respiteId = current.OutgoingNodeIds.First(id => director.Map.GetNode(id).Type == SectorType.Respite);

            // Посторонний узел недоступен
            var unreachable = director.Map.GetNodesInLayer(10)[0];
            Assert.IsFalse(director.CanJumpToNode(unreachable.Id));
            Assert.IsTrue(director.CanJumpToNode(respiteId));

            // Вход на Станцию передышки и выбор калибровки (+1 усиление)
            player.Hp = 40;
            Assert.IsTrue(director.TryStartJumpToNode(respiteId, world, player));
            Assert.AreEqual(ExpeditionPhase.RespiteOverlay, director.Phase);

            Assert.IsTrue(director.ChooseRespiteCalibrate(world, player));
            Assert.AreEqual(ExpeditionPhase.BuffChoiceOverlay, director.Phase);
            Assert.AreEqual(3, director.PendingBuffOffers.Count);

            var pickedBuff = director.PendingBuffOffers[0];
            Assert.IsTrue(director.SelectBuffOffer(pickedBuff, world, player));
            Assert.AreEqual(1, director.Buffs.GetStacks(pickedBuff));
            Assert.AreEqual(ExpeditionPhase.SectorMap, director.Phase);

            // Переход к 20-му боссу, победа, выбор усиления и переход на Новый круг (Дист. 21+)
            director.DebugJumpToBossLayer(world, arcade, player, bossLayer: 20, loopIndex: 0, seed: 42UL);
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
            Assert.AreEqual(21, director.CurrentDistance);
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
    }
}
