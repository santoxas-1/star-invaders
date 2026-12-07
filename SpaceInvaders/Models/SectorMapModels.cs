using System;
using System.Collections.Generic;

namespace SpaceInvaders.Models
{
    // Тип сектора на Галактической карте
    public enum SectorType
    {
        Patrol = 0,
        AsteroidBelt = 1,
        Elite = 2,
        Shop = 3,
        Boss = 4,
        UnknownSignal = 5,
        Convoy = 6
    }

    // 4 цветовые космические зоны по 5 шагов карты
    public enum SectorZoneTheme
    {
        Frontier = 0,     // Слои 1–5: Окраинный рубеж (сине-голубой)
        DebrisBelt = 1,   // Слои 6–10: Пояс обломков (янтарно-медный)
        IonStorm = 2,     // Слои 11–15: Штормовая туманность (фиолетовый)
        SwarmCitadel = 3  // Слои 16–20: Цитадель Роя (багровый)
    }

    // Особые условия среды сектора (видны заранее на карте)
    public enum SectorEnvironmentModifier
    {
        None = 0,
        DriftingDebris = 1, // Редкие астероиды в обычном бою (+15% очков)
        IonHaze = 2,        // Щит начинает регенерироваться на 1 с позже (+25% очков)
        SolarStorm = 3      // Враги на 15% шустрее, скорострельность игрока +15% (+20% очков)
    }

    // 5 лёгких накапливаемых усилений текущего забега
    public enum RunBuffType
    {
        FireRate = 0,        // Охлаждение стволов
        WeaponDamage = 1,    // Усиление зарядов
        ShieldCapacitor = 2, // Конденсатор щита
        ThrusterRegen = 3,   // Форсажные сопла
        HullPlating = 4      // Титановая обшивка
    }

    // Тип случайного события в узле «Неизвестный сигнал (?)»
    public enum UnknownSignalKind
    {
        DriftingCargo = 0,       // Дрейфующий контейнер
        DamagedRepairDrone = 1,  // Повреждённый ремдрон
        SmugglerBeacon = 2,      // Контрабандист-перехватчик
        AncientResonator = 3,    // Древний резонатор
        DistressSignal = 4       // Сигнал бедствия
    }

    // Вариант выбора внутри события «Неизвестный сигнал (?)»
    public sealed class UnknownSignalOptionSpec
    {
        public int OptionIndex { get; set; }
        public string TitleKey { get; set; }
        public string TitleFallback { get; set; }
        public string HintKey { get; set; }
        public string HintFallback { get; set; }
        public int RequiredTokens { get; set; }
        public bool IsRisky { get; set; }
    }

    // Итог выбора варианта в «Неизвестном сигнале (?)»
    public sealed class UnknownSignalResolution
    {
        public bool Succeeded { get; set; }
        public bool TriggeredAmbush { get; set; }
        public bool RequestsBuffChoice { get; set; }
        public int TokensDelta { get; set; }
        public int ScoreDelta { get; set; }
        public int HullDelta { get; set; }
        public bool RestoredShield { get; set; }
        public string SummaryText { get; set; }
    }

    // Текущая фаза экспедиции в бесконечном режиме
    public enum ExpeditionPhase
    {
        Combat = 0,
        SectorClearPause = 1,
        DepartureWarp = 2,
        SectorMap = 3,
        WarpPulseToSector = 4,
        BuffChoiceOverlay = 5,
        UnknownSignalOverlay = 6,
        BossExtractOverlay = 7
    }

    // Один узел-сектор на Галактической карте
    public sealed class SectorNode
    {
        public int Id { get; set; }
        public int Layer { get; set; } // 1..20
        public int Column { get; set; } // 0..3
        public SectorType Type { get; set; }
        public SectorEnvironmentModifier Modifier { get; set; }
        public float NormalizedX { get; set; }
        public float JitterY { get; set; }
        public List<int> OutgoingNodeIds { get; } = new List<int>();
        public List<int> IncomingNodeIds { get; } = new List<int>();

        public int GetBaseWaveCount()
        {
            switch (Type)
            {
                case SectorType.Patrol: return 3;
                case SectorType.AsteroidBelt: return 2;
                case SectorType.Elite: return 3;
                case SectorType.Shop: return 0;
                case SectorType.UnknownSignal: return 0;
                case SectorType.Convoy: return 2;
                case SectorType.Boss: return 2; // 1 короткая разминочная волна + Босс
                default: return 3;
            }
        }

        public double GetBaseScoreMultiplier()
        {
            double typeMult;
            switch (Type)
            {
                case SectorType.AsteroidBelt: typeMult = 1.20; break;
                case SectorType.Elite: typeMult = 1.50; break;
                case SectorType.Convoy: typeMult = 1.25; break;
                case SectorType.UnknownSignal: typeMult = 1.15; break;
                case SectorType.Boss: typeMult = 1.40; break;
                default: typeMult = 1.00; break;
            }

            switch (Modifier)
            {
                case SectorEnvironmentModifier.DriftingDebris: return typeMult + 0.15;
                case SectorEnvironmentModifier.IonHaze: return typeMult + 0.25;
                case SectorEnvironmentModifier.SolarStorm: return typeMult + 0.20;
                default: return typeMult;
            }
        }

        public static SectorZoneTheme GetZoneForLayer(int layer)
        {
            if (layer <= SectorMapGraph.LayersPerZone) return SectorZoneTheme.Frontier;
            if (layer <= SectorMapGraph.LayersPerZone * 2) return SectorZoneTheme.DebrisBelt;
            if (layer <= SectorMapGraph.LayersPerZone * 3) return SectorZoneTheme.IonStorm;
            return SectorZoneTheme.SwarmCitadel;
        }
    }

    // Граф Галактической карты на один 24-шаговый круг (4 этапа по 6 слоёв)
    public sealed class SectorMapGraph
    {
        public const int LayersPerZone = 6;
        public const int ZonesCount = 4;
        public const int DefaultLayersCount = LayersPerZone * ZonesCount;
        public const int ColumnsCount = 4;

        public ulong MapSeed { get; }
        public int LoopIndex { get; }
        public int LayersCount { get; }
        public List<SectorNode> Nodes { get; } = new List<SectorNode>();

        private readonly Dictionary<int, SectorNode> _byId = new Dictionary<int, SectorNode>();
        private readonly List<SectorNode>[] _byLayer;

        public SectorMapGraph(ulong mapSeed, int loopIndex, int layersCount = DefaultLayersCount)
        {
            MapSeed = mapSeed;
            LoopIndex = Math.Max(0, loopIndex);
            LayersCount = Math.Max(5, layersCount);
            _byLayer = new List<SectorNode>[LayersCount + 1];
            for (int i = 0; i <= LayersCount; i++)
            {
                _byLayer[i] = new List<SectorNode>();
            }
        }

        public void AddNode(SectorNode node)
        {
            if (node == null) return;
            Nodes.Add(node);
            _byId[node.Id] = node;
            if (node.Layer >= 1 && node.Layer <= LayersCount)
            {
                _byLayer[node.Layer].Add(node);
            }
        }

        public SectorNode GetNode(int id)
        {
            return _byId.TryGetValue(id, out var node) ? node : null;
        }

        public IReadOnlyList<SectorNode> GetNodesInLayer(int layer)
        {
            if (layer < 1 || layer > LayersCount)
            {
                return Array.Empty<SectorNode>();
            }
            return _byLayer[layer];
        }

        public SectorNode GetStartNode()
        {
            var layer1 = GetNodesInLayer(1);
            return layer1.Count > 0 ? layer1[0] : null;
        }

        public IReadOnlyList<int> GetReachableNextIds(int currentId)
        {
            var node = GetNode(currentId);
            return node != null ? (IReadOnlyList<int>)node.OutgoingNodeIds : Array.Empty<int>();
        }

        public HashSet<int> GetReachableFutureSet(int currentId)
        {
            var set = new HashSet<int>();
            var start = GetNode(currentId);
            if (start == null) return set;

            var queue = new Queue<int>();
            for (int i = 0; i < start.OutgoingNodeIds.Count; i++)
            {
                int nextId = start.OutgoingNodeIds[i];
                if (set.Add(nextId))
                {
                    queue.Enqueue(nextId);
                }
            }

            while (queue.Count > 0)
            {
                int id = queue.Dequeue();
                var node = GetNode(id);
                if (node == null) continue;
                for (int i = 0; i < node.OutgoingNodeIds.Count; i++)
                {
                    int nextId = node.OutgoingNodeIds[i];
                    if (set.Add(nextId))
                    {
                        queue.Enqueue(nextId);
                    }
                }
            }

            return set;
        }
    }

    // Инвентарь 5 накапливаемых усилений текущего забега (кап 4 стака на усиление)
    public sealed class RunBuffInventory
    {
        public const int BuffTypeCount = 5;
        public const int MaxStacksPerBuff = 4;

        private static readonly double[] FireRateBonuses = { 0.0, 0.12, 0.22, 0.31, 0.38 };
        private static readonly double[] DamageBonuses = { 0.0, 0.15, 0.28, 0.40, 0.50 };
        private static readonly double[] SpeedBonuses = { 0.0, 0.10, 0.18, 0.24, 0.30 };

        private readonly int[] _stacks = new int[BuffTypeCount];

        public void Reset()
        {
            for (int i = 0; i < _stacks.Length; i++)
            {
                _stacks[i] = 0;
            }
        }

        public int GetStacks(RunBuffType type)
        {
            int idx = (int)type;
            if (idx < 0 || idx >= BuffTypeCount) return 0;
            return _stacks[idx];
        }

        public int TotalStacks
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < _stacks.Length; i++)
                {
                    sum += _stacks[i];
                }
                return sum;
            }
        }

        public bool CanOffer(RunBuffType type) => GetStacks(type) < MaxStacksPerBuff;

        public bool AddStack(RunBuffType type, Player player = null)
        {
            int idx = (int)type;
            if (idx < 0 || idx >= BuffTypeCount || _stacks[idx] >= MaxStacksPerBuff)
            {
                return false;
            }

            _stacks[idx]++;

            if (player != null)
            {
                if (type == RunBuffType.HullPlating)
                {
                    player.MaxHp += 25.0;
                    player.Hp = Math.Min(player.MaxHp, player.Hp + 25.0);
                }
                else if (type == RunBuffType.ShieldCapacitor)
                {
                    player.MaxShield += 25.0;
                    player.Shield = player.MaxShield;
                    player.ShieldReadyPulseTimer = 0.45;
                }
            }

            return true;
        }

        public double GetFireRateBonusFraction() => FireRateBonuses[ClampStack(GetStacks(RunBuffType.FireRate))];
        public double GetDamageBonusFraction() => DamageBonuses[ClampStack(GetStacks(RunBuffType.WeaponDamage))];
        public double GetSpeedBonusFraction() => SpeedBonuses[ClampStack(GetStacks(RunBuffType.ThrusterRegen))];
        public double GetShieldBonusFlat() => GetStacks(RunBuffType.ShieldCapacitor) * 25.0;
        public double GetHullBonusFlat() => GetStacks(RunBuffType.HullPlating) * 25.0;
        public double GetRegenDelayReductionSeconds() => GetStacks(RunBuffType.ThrusterRegen) * 0.25;

        public void ApplyToPlayerAndWorld(
            Player player,
            Services.BattleWorld world,
            double baseMaxHp,
            double baseMaxShield,
            double baseSpeed,
            double baseShieldRegenDelay,
            double extraShieldDelaySeconds = 0.0,
            double bonusFireRateMultiplier = 1.0,
            double scoreMultiplier = 1.0,
            double enemyCadenceMultiplier = 1.0)
        {
            if (player != null)
            {
                double nextMaxHp = Math.Max(1.0, baseMaxHp + GetHullBonusFlat());
                double nextMaxShield = Math.Max(0.0, baseMaxShield + GetShieldBonusFlat());
                player.MaxHp = nextMaxHp;
                if (player.Hp > nextMaxHp) player.Hp = nextMaxHp;
                player.MaxShield = nextMaxShield;
                if (player.Shield > nextMaxShield) player.Shield = nextMaxShield;
                player.Speed = Math.Max(40.0, baseSpeed * (1.0 + GetSpeedBonusFraction()));
                double reducedDelay = Math.Max(1.0, baseShieldRegenDelay - GetRegenDelayReductionSeconds());
                player.ShieldRegenDelay = reducedDelay + Math.Max(0.0, extraShieldDelaySeconds);
            }

            if (world != null)
            {
                world.PlayerFireRateMultiplier = (1.0 + GetFireRateBonusFraction()) * Math.Max(0.25, bonusFireRateMultiplier);
                world.PlayerDamageMultiplier = 1.0 + GetDamageBonusFraction();
                world.ScoreMultiplier = Math.Max(0.1, scoreMultiplier);
                world.EnemyCadenceMultiplier = Math.Max(0.25, enemyCadenceMultiplier);
            }
        }

        public int[] ExportStacks()
        {
            var copy = new int[BuffTypeCount];
            Array.Copy(_stacks, copy, BuffTypeCount);
            return copy;
        }

        public void RestoreStacks(int[] stacks)
        {
            Reset();
            if (stacks == null) return;
            int len = Math.Min(BuffTypeCount, stacks.Length);
            for (int i = 0; i < len; i++)
            {
                _stacks[i] = ClampStack(stacks[i]);
            }
        }

        private static int ClampStack(int value)
        {
            if (value < 0) return 0;
            if (value > MaxStacksPerBuff) return MaxStacksPerBuff;
            return value;
        }
    }
}
