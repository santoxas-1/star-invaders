using System;
using System.Collections.Generic;
using SpaceInvaders.Models;

namespace SpaceInvaders.Services
{
    // Процедурный генератор 20-шаговой Галактической карты с 6 констрейнтами Slay the Spire под портрет 360 px
    public static class SectorMapGenerator
    {
        private static readonly float[] ColumnCenters = { 0.16f, 0.386f, 0.614f, 0.84f };

        private struct EdgeInterval
        {
            public int MinChild;
            public int MaxChild;
        }

        public static SectorMapGraph Generate(ulong mapSeed, int loopIndex)
        {
            ulong seed = mapSeed ^ ((ulong)(Math.Max(0, loopIndex) + 1) * 0x9E3779B97F4A7C15UL);
            if (seed == 0) seed = 0x517CC1B727220A95UL;
            var rng = new DeterministicRng(seed);

            var graph = new SectorMapGraph(mapSeed, loopIndex, SectorMapGraph.DefaultLayersCount);
            int nextId = 1;

            // 1. Создание узлов по слоям 1..20 (4 колонки, якорные слои 1, 5, 10, 15, 20)
            var layerColumns = new List<int>[graph.LayersCount + 1];
            for (int layer = 1; layer <= graph.LayersCount; layer++)
            {
                var cols = PickLayerColumns(layer, rng);
                layerColumns[layer] = cols;

                for (int i = 0; i < cols.Count; i++)
                {
                    int col = cols[i];
                    bool isSingleCenter = layer == 1 || layer % 5 == 0;
                    float normX = isSingleCenter
                        ? 0.50f
                        : ColumnCenters[col] + (float)((rng.NextDouble() - 0.5) * 0.055);
                    float jitterY = isSingleCenter
                        ? 0f
                        : (float)((rng.NextDouble() - 0.5) * 0.24);

                    var node = new SectorNode
                    {
                        Id = nextId++,
                        Layer = layer,
                        Column = col,
                        Type = layer % 5 == 0 ? SectorType.Boss : SectorType.Patrol,
                        Modifier = SectorEnvironmentModifier.None,
                        NormalizedX = normX,
                        JitterY = jitterY
                    };
                    graph.AddNode(node);
                }
            }

            // 2. Построение непересекающихся рёбер от слоя L к L+1 без висячих узлов
            for (int layer = 1; layer < graph.LayersCount; layer++)
            {
                var parents = graph.GetNodesInLayer(layer);
                var children = graph.GetNodesInLayer(layer + 1);
                ConnectLayersNonCrossing(parents, children, isTargetPreBossShopLayer: (layer + 1) % 5 == 4, rng);
            }

            // 3. Назначение типов комнат (гарантированный Магазин перед боссом, случайные Магазины/Конвои/Сигналы в зоне, запрет Elite->Elite и Shop->Shop)
            AssignSectorTypes(graph, loopIndex, rng);

            // 4. Особые условия среды на ~33% боевых узлов (на 1-м круге со слоя 3+)
            AssignEnvironmentModifiers(graph, loopIndex, rng);

            return graph;
        }

        private static List<int> PickLayerColumns(int layer, DeterministicRng rng)
        {
            if (layer == 1 || layer % 5 == 0)
            {
                return new List<int> { 1 };
            }

            // Предбоссовый слой (4, 9, 14, 19): 3 колонки дают 2 Магазина по краям + 1 опциональный боевой узел по центру
            if (layer % 5 == 4)
            {
                return PickDistinctSortedColumns(3, rng);
            }

            // Слой 2: всегда 2–3 ветки от стартового узла
            int count = rng.NextDouble() < 0.52 ? 3 : 2;
            return PickDistinctSortedColumns(count, rng);
        }

        private static List<int> PickDistinctSortedColumns(int count, DeterministicRng rng)
        {
            if (count >= 3)
            {
                int skip = rng.Next(4);
                var result = new List<int>(3);
                for (int c = 0; c < 4; c++)
                {
                    if (c != skip) result.Add(c);
                }
                return result;
            }

            // Для 2 узлов избегаем скучного слипания, предпочитая разнесённые колонки
            int[][] pairs =
            {
                new[] { 0, 2 },
                new[] { 1, 3 },
                new[] { 0, 3 },
                new[] { 0, 1 },
                new[] { 2, 3 }
            };
            int pick = rng.Next(pairs.Length);
            return new List<int>(pairs[pick]);
        }

        private static void ConnectLayersNonCrossing(
            IReadOnlyList<SectorNode> parents,
            IReadOnlyList<SectorNode> children,
            bool isTargetPreBossShopLayer,
            DeterministicRng rng)
        {
            int m = parents.Count;
            int k = children.Count;
            if (m == 0 || k == 0) return;

            if (m == 1)
            {
                for (int j = 0; j < k; j++)
                {
                    AddEdge(parents[0], children[j]);
                }
                return;
            }

            if (k == 1)
            {
                for (int i = 0; i < m; i++)
                {
                    AddEdge(parents[i], children[0]);
                }
                return;
            }

            var options = EnumerateValidCoverings(m, k);
            if (isTargetPreBossShopLayer && k == 3)
            {
                // На предбоссовом слое [Shop, Combat, Shop] ни один родитель не должен вести только в центральный боевой узел
                var shopSafe = new List<EdgeInterval[]>();
                for (int i = 0; i < options.Count; i++)
                {
                    bool allReachOuter = true;
                    for (int p = 0; p < m; p++)
                    {
                        if (options[i][p].MinChild == 1 && options[i][p].MaxChild == 1)
                        {
                            allReachOuter = false;
                            break;
                        }
                    }
                    if (allReachOuter)
                    {
                        shopSafe.Add(options[i]);
                    }
                }
                if (shopSafe.Count > 0)
                {
                    options = shopSafe;
                }
            }
            // Отдаём предпочтение вариантам с настоящим ветвлением (>= 2 выходов у большинства родителей)
            var branched = new List<EdgeInterval[]>();
            int maxBranchedCount = 0;
            for (int i = 0; i < options.Count; i++)
            {
                int bCount = 0;
                for (int p = 0; p < m; p++)
                {
                    if (options[i][p].MaxChild > options[i][p].MinChild) bCount++;
                }
                if (bCount > maxBranchedCount) maxBranchedCount = bCount;
            }

            for (int i = 0; i < options.Count; i++)
            {
                int bCount = 0;
                for (int p = 0; p < m; p++)
                {
                    if (options[i][p].MaxChild > options[i][p].MinChild) bCount++;
                }
                if (bCount >= Math.Max(1, maxBranchedCount - 1))
                {
                    branched.Add(options[i]);
                }
            }

            var pool = branched.Count > 0 ? branched : options;
            var chosen = pool[rng.Next(pool.Count)];

            for (int i = 0; i < m; i++)
            {
                for (int j = chosen[i].MinChild; j <= chosen[i].MaxChild; j++)
                {
                    AddEdge(parents[i], children[j]);
                }
            }
        }

        private static List<EdgeInterval[]> EnumerateValidCoverings(int m, int k)
        {
            var results = new List<EdgeInterval[]>();
            var current = new EdgeInterval[m];

            void Recurse(int parentIdx, int minAllowedStart)
            {
                if (parentIdx == m - 1)
                {
                    // Последний родитель обязан дотянуться до последнего ребёнка (k - 1)
                    for (int a = minAllowedStart; a <= Math.Min(minAllowedStart + 1, k - 1); a++)
                    {
                        if (parentIdx == 0 && a != 0) continue;
                        if (k - 1 - a > 2) continue;
                        current[parentIdx] = new EdgeInterval { MinChild = a, MaxChild = k - 1 };
                        var copy = new EdgeInterval[m];
                        Array.Copy(current, copy, m);
                        results.Add(copy);
                    }
                    return;
                }

                int startMin = parentIdx == 0 ? 0 : minAllowedStart;
                int startMax = parentIdx == 0 ? 0 : Math.Min(minAllowedStart + 1, k - 1);
                for (int a = startMin; a <= startMax; a++)
                {
                    int bMax = Math.Min(k - 1, a + 1);
                    for (int b = a; b <= bMax; b++)
                    {
                        current[parentIdx] = new EdgeInterval { MinChild = a, MaxChild = b };
                        Recurse(parentIdx + 1, b);
                    }
                }
            }

            Recurse(0, 0);
            return results;
        }

        private static void AssignSectorTypes(SectorMapGraph graph, int loopIndex, DeterministicRng rng)
        {
            for (int layer = 1; layer <= graph.LayersCount; layer++)
            {
                var nodes = graph.GetNodesInLayer(layer);
                if (nodes.Count == 0) continue;

                if (layer == 1)
                {
                    nodes[0].Type = SectorType.Patrol;
                    continue;
                }

                if (layer % 5 == 0)
                {
                    nodes[0].Type = SectorType.Boss;
                    continue;
                }

                if (layer % 5 == 4)
                {
                    AssignPreBossShopLayerTypes(graph, layer, rng);
                    continue;
                }

                var parents = graph.GetNodesInLayer(layer - 1);
                var validAssignments = new List<SectorType[]>();
                var candidateTypes = new SectorType[nodes.Count];
                var nodeChoices = new SectorType[nodes.Count][];
                for (int idx = 0; idx < nodes.Count; idx++)
                {
                    bool parentIsElite = HasIncomingType(graph, nodes[idx], SectorType.Elite);
                    bool parentIsShop = HasIncomingType(graph, nodes[idx], SectorType.Shop);
                    bool parentIsSignal = HasIncomingType(graph, nodes[idx], SectorType.UnknownSignal);

                    bool allowElite = (loopIndex > 0 || layer >= 3) && (layer % 5 != 1) && !parentIsElite;
                    bool allowMidShop = (layer % 5 == 1 || layer % 5 == 2) && (layer >= 6 || loopIndex > 0) && !parentIsShop;
                    bool allowSignal = !parentIsSignal;

                    var list = new List<SectorType>(6)
                    {
                        SectorType.Patrol,
                        SectorType.AsteroidBelt,
                        SectorType.Convoy
                    };
                    if (allowSignal) list.Add(SectorType.UnknownSignal);
                    if (allowElite) list.Add(SectorType.Elite);
                    if (allowMidShop) list.Add(SectorType.Shop);
                    nodeChoices[idx] = list.ToArray();
                }

                void EnumerateTypes(int idx)
                {
                    if (idx == nodes.Count)
                    {
                        int shopsInLayer = 0;
                        for (int i = 0; i < nodes.Count; i++)
                        {
                            if (candidateTypes[i] == SectorType.Shop) shopsInLayer++;
                        }

                        if (shopsInLayer <= 1 && ParentsSatisfySiblingDiversity(parents, nodes, candidateTypes))
                        {
                            var copy = new SectorType[nodes.Count];
                            Array.Copy(candidateTypes, copy, nodes.Count);
                            validAssignments.Add(copy);
                        }
                        return;
                    }

                    var choices = nodeChoices[idx];
                    for (int c = 0; c < choices.Length; c++)
                    {
                        candidateTypes[idx] = choices[c];
                        EnumerateTypes(idx + 1);
                    }
                }

                EnumerateTypes(0);

                if (validAssignments.Count > 0)
                {
                    var picked = PickWeightedAssignment(validAssignments, layer, loopIndex, rng);
                    for (int i = 0; i < nodes.Count; i++)
                    {
                        nodes[i].Type = picked[i];
                    }
                }
                else
                {
                    for (int i = 0; i < nodes.Count; i++)
                    {
                        nodes[i].Type = i % 2 == 0 ? SectorType.Patrol : SectorType.AsteroidBelt;
                    }
                }
            }
        }

        private static void AssignPreBossShopLayerTypes(SectorMapGraph graph, int layer, DeterministicRng rng)
        {
            var nodes = graph.GetNodesInLayer(layer);
            var parents = graph.GetNodesInLayer(layer - 1);
            if (nodes.Count == 3)
            {
                // [Магазин, Боевой, Магазин]: гарантирует Магазин от ЛЮБОГО родителя,
                // даёт опцию "жадного" боевого сектора по центру и соблюдает разнообразие потомков
                bool allowEliteCenter = !HasIncomingType(graph, nodes[1], SectorType.Elite) && rng.NextDouble() < 0.30;
                SectorType centerType;
                if (allowEliteCenter)
                {
                    centerType = SectorType.Elite;
                }
                else
                {
                    double r = rng.NextDouble();
                    centerType = r < 0.36 ? SectorType.Patrol : (r < 0.68 ? SectorType.AsteroidBelt : SectorType.Convoy);
                }

                nodes[0].Type = SectorType.Shop;
                nodes[1].Type = centerType;
                nodes[2].Type = SectorType.Shop;
                return;
            }

            // Фоллбэк для 1–2 узлов: делаем все узлы Магазином, либо 1 боевой, если достижимость Магазина сохраняется
            for (int i = 0; i < nodes.Count; i++)
            {
                nodes[i].Type = SectorType.Shop;
            }

            if (nodes.Count == 2)
            {
                bool allReach1 = AllParentsReachChildIndex(parents, nodes[1].Id);
                if (allReach1)
                {
                    nodes[0].Type = SectorType.Patrol;
                }
            }
        }

        private static bool AllParentsReachChildIndex(IReadOnlyList<SectorNode> parents, int targetChildId)
        {
            for (int i = 0; i < parents.Count; i++)
            {
                if (!parents[i].OutgoingNodeIds.Contains(targetChildId))
                {
                    return false;
                }
            }
            return true;
        }

        private static bool HasIncomingType(SectorMapGraph graph, SectorNode node, SectorType type)
        {
            for (int i = 0; i < node.IncomingNodeIds.Count; i++)
            {
                var p = graph.GetNode(node.IncomingNodeIds[i]);
                if (p != null && p.Type == type)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool ParentsSatisfySiblingDiversity(
            IReadOnlyList<SectorNode> parents,
            IReadOnlyList<SectorNode> children,
            SectorType[] candidateTypes)
        {
            for (int p = 0; p < parents.Count; p++)
            {
                var parent = parents[p];
                if (parent.OutgoingNodeIds.Count < 2) continue;

                SectorType? firstType = null;
                bool hasDifferent = false;
                for (int e = 0; e < parent.OutgoingNodeIds.Count; e++)
                {
                    int childId = parent.OutgoingNodeIds[e];
                    int childIdx = -1;
                    for (int c = 0; c < children.Count; c++)
                    {
                        if (children[c].Id == childId)
                        {
                            childIdx = c;
                            break;
                        }
                    }

                    if (childIdx < 0) continue;
                    SectorType t = candidateTypes[childIdx];
                    if (!firstType.HasValue)
                    {
                        firstType = t;
                    }
                    else if (firstType.Value != t)
                    {
                        hasDifferent = true;
                        break;
                    }
                }

                if (!hasDifferent)
                {
                    return false;
                }
            }

            return true;
        }

        private static SectorType[] PickWeightedAssignment(
            List<SectorType[]> valid,
            int layer,
            int loopIndex,
            DeterministicRng rng)
        {
            double totalWeight = 0;
            var weights = new double[valid.Count];

            for (int i = 0; i < valid.Count; i++)
            {
                double w = 1.0;
                int eliteCount = 0;
                int asteroidCount = 0;
                int convoyCount = 0;
                int signalCount = 0;
                int shopCount = 0;
                for (int j = 0; j < valid[i].Length; j++)
                {
                    switch (valid[i][j])
                    {
                        case SectorType.Patrol:
                            w *= 1.30;
                            break;
                        case SectorType.AsteroidBelt:
                            asteroidCount++;
                            w *= 1.00;
                            break;
                        case SectorType.Convoy:
                            convoyCount++;
                            w *= 0.85;
                            break;
                        case SectorType.UnknownSignal:
                            signalCount++;
                            w *= 0.90;
                            break;
                        case SectorType.Shop:
                            shopCount++;
                            w *= 0.65;
                            break;
                        case SectorType.Elite:
                            eliteCount++;
                            w *= (layer >= 8 || loopIndex > 0) ? 0.82 : 0.62;
                            break;
                    }
                }

                if (eliteCount > 1) w *= 0.25;
                if (asteroidCount > 1) w *= 0.45;
                if (convoyCount > 1) w *= 0.28;
                if (signalCount > 1) w *= 0.22;
                if (shopCount > 1) w *= 0.05;

                weights[i] = w;
                totalWeight += w;
            }

            double roll = rng.NextDouble() * totalWeight;
            double acc = 0;
            for (int i = 0; i < valid.Count; i++)
            {
                acc += weights[i];
                if (roll <= acc)
                {
                    return valid[i];
                }
            }

            return valid[valid.Count - 1];
        }

        private static void AssignEnvironmentModifiers(SectorMapGraph graph, int loopIndex, DeterministicRng rng)
        {
            for (int i = 0; i < graph.Nodes.Count; i++)
            {
                var node = graph.Nodes[i];
                if (node.Type != SectorType.Patrol && node.Type != SectorType.Elite && node.Type != SectorType.Convoy)
                {
                    node.Modifier = SectorEnvironmentModifier.None;
                    continue;
                }

                if (node.Layer == 1 || (loopIndex == 0 && node.Layer < 3))
                {
                    node.Modifier = SectorEnvironmentModifier.None;
                    continue;
                }

                double chance = loopIndex > 0 ? 0.40 : 0.33;
                if (rng.NextDouble() < chance)
                {
                    int pick = rng.Next(3);
                    node.Modifier = (SectorEnvironmentModifier)(pick + 1);
                }
                else
                {
                    node.Modifier = SectorEnvironmentModifier.None;
                }
            }
        }

        private static void AddEdge(SectorNode from, SectorNode to)
        {
            if (from == null || to == null) return;
            if (!from.OutgoingNodeIds.Contains(to.Id))
            {
                from.OutgoingNodeIds.Add(to.Id);
            }
            if (!to.IncomingNodeIds.Contains(from.Id))
            {
                to.IncomingNodeIds.Add(from.Id);
            }
        }
    }
}
