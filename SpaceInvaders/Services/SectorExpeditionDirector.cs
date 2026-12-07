using System;
using System.Collections.Generic;
using SpaceInvaders.Models;

namespace SpaceInvaders.Services
{
    // Сводка только что зачищенного сектора для всплывающего тоста
    public sealed class SectorClearSummary
    {
        public SectorType SectorType { get; set; }
        public int Distance { get; set; }
        public int CleanHullBonusScore { get; set; }
        public int BossBonusScore { get; set; }
        public int TokensEarned { get; set; }
        public int HullHealPercent { get; set; }
        public bool GrantsBuffChoice { get; set; }
    }

    // Режиссёр экспедиции бесконечного режима: карта секторов, волны внутри узлов, условия среды, боссы и усиления
    public sealed class SectorExpeditionDirector
    {
        public const double SectorClearPauseSeconds = 0.68;
        public const double WarpPulseDurationSeconds = 0.28;

        public bool IsActive { get; private set; }
        public ulong MapSeed { get; private set; }
        public int LoopIndex { get; private set; }
        public DeterministicRng RewardRng { get; } = new DeterministicRng(1);
        public SectorMapGraph Map { get; private set; }
        public RunBuffInventory Buffs { get; } = new RunBuffInventory();
        public RunUpgradeState Upgrades { get; } = new RunUpgradeState();
        public RunWallet Wallet { get; private set; }

        public ExpeditionPhase Phase { get; private set; } = ExpeditionPhase.Combat;
        public int CurrentNodeId { get; private set; }
        public List<int> VisitedNodeIds { get; } = new List<int>();
        public int SectorWaveIndex { get; private set; }
        public int SectorWaveCount { get; private set; }
        public bool TookHullDamageInSector { get; private set; }
        public int SectorStartScore { get; private set; }
        public bool HasSeenMapIntroPan { get; set; }
        public int PendingJumpTargetNodeId { get; private set; }
        public double PhaseTimer { get; private set; }
        public List<RunBuffType> PendingBuffOffers { get; } = new List<RunBuffType>();
        public SectorClearSummary LastClearSummary { get; private set; }
        public UnknownSignalKind ActiveUnknownSignal { get; private set; }
        public bool IsUnknownSignalAmbush { get; private set; }
        public int PendingAmbushRewardTokens { get; private set; }
        public bool PendingAmbushGrantsBuff { get; private set; }

        private int _lastRewardedSectorWaveIndex;

        public double BaseMaxHp { get; private set; } = 100.0;
        public double BaseMaxShield { get; private set; } = 100.0;
        public double BaseSpeed { get; private set; } = GameConfig.PlayerBaseSpeed;
        public double BaseShieldRegenDelay { get; private set; } = 2.5;
        public double BaseShieldRegenRate { get; private set; } = 30.0;

        public SectorNode CurrentNode => Map?.GetNode(CurrentNodeId);
        public int CurrentLayer => CurrentNode?.Layer ?? 1;
        public int CurrentDistance => LoopIndex * SectorMapGraph.DefaultLayersCount + CurrentLayer;
        public SectorZoneTheme CurrentZone => SectorNode.GetZoneForLayer(CurrentLayer);
        public bool IsBossFightNow => IsActive && CurrentNode?.Type == SectorType.Boss && SectorWaveIndex >= SectorWaveCount;

        public event Action OnStateChanged;
        public event Action<SectorZoneTheme> OnZoneThemeChanged;
        public event Action OnRequestStartDeparture;
        public event Action<int, int> OnRequestWarpPulse;
        public event Action OnRequestStartArrival;
        public event Action<SectorClearSummary> OnSectorCleared;
        public event Action OnRunExtracted;
        public event Action<int> OnRequestOpenStationShop;
        public event Action<UnknownSignalResolution> OnUnknownSignalResolved;

        public SectorExpeditionDirector(RunWallet wallet = null)
        {
            Wallet = wallet ?? new RunWallet();
        }

        public void AttachWallet(RunWallet wallet)
        {
            Wallet = wallet ?? new RunWallet();
        }

        public void Disable()
        {
            IsActive = false;
            Map = null;
            Buffs.Reset();
            Upgrades.Reset();
            VisitedNodeIds.Clear();
            PendingBuffOffers.Clear();
            PendingJumpTargetNodeId = 0;
            LastClearSummary = null;
            ActiveUnknownSignal = UnknownSignalKind.DriftingCargo;
            IsUnknownSignalAmbush = false;
            PendingAmbushRewardTokens = 0;
            PendingAmbushGrantsBuff = false;
            Phase = ExpeditionPhase.Combat;
            PhaseTimer = 0;
            SectorWaveIndex = 0;
            SectorWaveCount = 0;
            _lastRewardedSectorWaveIndex = 0;
        }

        public void StartNewRun(
            BattleWorld world,
            ArcadeWaveDirector arcade,
            Player player,
            ulong? seed = null,
            bool spawnFirstWave = true)
        {
            CapturePlayerBaseline(player);

            IsActive = true;
            MapSeed = seed ?? DeterministicRng.CreateDefaultSeed();
            if (MapSeed == 0) MapSeed = 42UL;
            LoopIndex = 0;
            RewardRng.Reset(MapSeed ^ 0xA5A5A5A5A5A5A5A5UL);
            Map = SectorMapGenerator.Generate(MapSeed, LoopIndex);

            Buffs.Reset();
            Upgrades.Reset();
            Wallet?.ResetForNewRun();
            VisitedNodeIds.Clear();
            PendingBuffOffers.Clear();
            PendingJumpTargetNodeId = 0;
            LastClearSummary = null;
            ActiveUnknownSignal = UnknownSignalKind.DriftingCargo;
            IsUnknownSignalAmbush = false;
            PendingAmbushRewardTokens = 0;
            PendingAmbushGrantsBuff = false;
            HasSeenMapIntroPan = false;
            PhaseTimer = 0;
            _lastRewardedSectorWaveIndex = 0;

            var start = Map.GetStartNode();
            CurrentNodeId = start != null ? start.Id : 1;
            VisitedNodeIds.Add(CurrentNodeId);

            SectorWaveIndex = 1;
            SectorWaveCount = start != null ? start.GetBaseWaveCount() : 3;
            TookHullDamageInSector = false;
            SectorStartScore = world != null ? world.Score : 0;
            Phase = ExpeditionPhase.Combat;

            ApplyActiveSectorAndBuffs(player, world);
            if (spawnFirstWave && start != null && world != null && arcade != null)
            {
                arcade.SpawnSectorWave(world, start, LoopIndex, SectorWaveIndex, SectorWaveCount);
            }

            OnZoneThemeChanged?.Invoke(CurrentZone);
            OnStateChanged?.Invoke();
        }

        public void NotifyHullDamaged()
        {
            if (IsActive && Phase == ExpeditionPhase.Combat)
            {
                TookHullDamageInSector = true;
            }
        }

        public void StepCombat(double dt, BattleWorld world, ArcadeWaveDirector arcade, Player player)
        {
            if (!IsActive || world == null || arcade == null || player == null)
            {
                return;
            }

            if (Phase == ExpeditionPhase.Combat)
            {
                arcade.TrySpawnSecondEchelon(world);

                if (IsBossFightNow)
                {
                    arcade.CheckAndHandleSectorBossPhaseTransition(world, CurrentLayer, LoopIndex);
                }

                if (!ArcadeWaveDirector.HasPrimaryCombatEnemies(world))
                {
                    ArcadeWaveDirector.ClearAmbientHazards(world);

                    if (!IsBossFightNow && _lastRewardedSectorWaveIndex < SectorWaveIndex)
                    {
                        _lastRewardedSectorWaveIndex = SectorWaveIndex;
                        int waveTokens = world.DropTable.GetWaveClearReward(SectorWaveIndex);
                        Wallet?.Add(waveTokens);
                    }

                    PhaseTimer += dt;
                    double waveDelay = BalanceService.Current.Config.Timings.ArcadeWaveDelaySeconds;
                    if (SectorWaveIndex < SectorWaveCount)
                    {
                        if (PhaseTimer >= waveDelay)
                        {
                            SectorWaveIndex++;
                            PhaseTimer = 0;
                            arcade.SpawnSectorWave(world, CurrentNode, LoopIndex, SectorWaveIndex, SectorWaveCount);
                            OnStateChanged?.Invoke();
                        }
                    }
                    else
                    {
                        CompleteCurrentSector(world, player);
                    }
                }
                else
                {
                    PhaseTimer = 0;
                }
                return;
            }

            if (Phase == ExpeditionPhase.SectorClearPause)
            {
                PhaseTimer += dt;
                if (PhaseTimer >= SectorClearPauseSeconds)
                {
                    PhaseTimer = 0;
                    AdvanceAfterSectorClearPause(world);
                }
            }
        }

        private void CompleteCurrentSector(BattleWorld world, Player player)
        {
            var node = CurrentNode;
            int sectorEarned = Math.Max(0, world.Score - SectorStartScore);
            var summary = new SectorClearSummary
            {
                SectorType = node?.Type ?? SectorType.Patrol,
                Distance = CurrentDistance
            };

            world.ClearEnemyBullets();
            PendingBuffOffers.Clear();

            if (node != null)
            {
                switch (node.Type)
                {
                    case SectorType.Patrol:
                        if (!TookHullDamageInSector)
                        {
                            int bonus = Math.Max(25, (int)Math.Round(sectorEarned * 0.20));
                            world.AddBonusScore(bonus);
                            summary.CleanHullBonusScore = bonus;
                        }
                        break;

                    case SectorType.AsteroidBelt:
                        player.HealHull(Math.Ceiling(player.MaxHp * 0.15));
                        summary.HullHealPercent = 15;
                        break;

                    case SectorType.Convoy:
                        int convoyTokens = 25 + CurrentDistance * 3;
                        Wallet?.Add(convoyTokens);
                        summary.TokensEarned = convoyTokens;
                        break;

                    case SectorType.UnknownSignal:
                        if (PendingAmbushRewardTokens > 0)
                        {
                            Wallet?.Add(PendingAmbushRewardTokens);
                            summary.TokensEarned = PendingAmbushRewardTokens;
                        }
                        if (PendingAmbushGrantsBuff)
                        {
                            GenerateBuffOffers(3);
                            summary.GrantsBuffChoice = PendingBuffOffers.Count > 0;
                        }
                        world.AddBonusScore(120 + CurrentDistance * 15);
                        IsUnknownSignalAmbush = false;
                        PendingAmbushRewardTokens = 0;
                        PendingAmbushGrantsBuff = false;
                        break;

                    case SectorType.Elite:
                        GenerateBuffOffers(3);
                        summary.GrantsBuffChoice = PendingBuffOffers.Count > 0;
                        if (PendingBuffOffers.Count == 0)
                        {
                            int masteryBonus = 100 + CurrentDistance * 15;
                            world.AddBonusScore(masteryBonus);
                            summary.CleanHullBonusScore = masteryBonus;
                        }
                        break;

                    case SectorType.Boss:
                        int bossBonus = 150 + CurrentDistance * 35;
                        world.AddBonusScore(bossBonus);
                        summary.BossBonusScore = bossBonus;
                        int bossTokens = world.DropTable.GetBossKillReward();
                        Wallet?.Add(bossTokens);
                        summary.TokensEarned = bossTokens;
                        player.HealHull(Math.Ceiling(player.MaxHp * 0.30));
                        summary.HullHealPercent = 30;
                        GenerateBuffOffers(3);
                        summary.GrantsBuffChoice = PendingBuffOffers.Count > 0;
                        break;
                }
            }

            LastClearSummary = summary;
            Phase = ExpeditionPhase.SectorClearPause;
            PhaseTimer = 0;
            OnSectorCleared?.Invoke(summary);
            OnStateChanged?.Invoke();
        }

        private void AdvanceAfterSectorClearPause(BattleWorld world)
        {
            world?.ClearEnemyBullets();

            if (PendingBuffOffers.Count > 0)
            {
                Phase = ExpeditionPhase.BuffChoiceOverlay;
                OnStateChanged?.Invoke();
                return;
            }

            if (CurrentNode?.Type == SectorType.Boss)
            {
                Phase = ExpeditionPhase.BossExtractOverlay;
                OnStateChanged?.Invoke();
                return;
            }

            BeginDepartureWarp();
        }

        public void BeginDepartureWarp()
        {
            Phase = ExpeditionPhase.DepartureWarp;
            PhaseTimer = 0;
            OnRequestStartDeparture?.Invoke();
            OnStateChanged?.Invoke();
        }

        public void CompleteDeparture()
        {
            if (!IsActive) return;
            Phase = ExpeditionPhase.SectorMap;
            PhaseTimer = 0;
            OnStateChanged?.Invoke();
        }

        public bool CanJumpToNode(int targetNodeId)
        {
            if (!IsActive || Phase != ExpeditionPhase.SectorMap || CurrentNode == null)
            {
                return false;
            }

            return CurrentNode.OutgoingNodeIds.Contains(targetNodeId);
        }

        public bool TryStartJumpToNode(int targetNodeId, BattleWorld world, Player player)
        {
            if (!CanJumpToNode(targetNodeId))
            {
                return false;
            }

            var target = Map.GetNode(targetNodeId);
            if (target == null)
            {
                return false;
            }

            int fromId = CurrentNodeId;
            PendingJumpTargetNodeId = target.Id;
            Phase = ExpeditionPhase.WarpPulseToSector;
            PhaseTimer = 0;
            OnRequestWarpPulse?.Invoke(fromId, target.Id);
            OnStateChanged?.Invoke();
            return true;
        }

        public void FinishJumpIntoSector(BattleWorld world, ArcadeWaveDirector arcade, Player player)
        {
            if (!IsActive || world == null || arcade == null || player == null)
            {
                return;
            }

            var target = Map?.GetNode(PendingJumpTargetNodeId);
            if (target == null)
            {
                Phase = ExpeditionPhase.SectorMap;
                PendingJumpTargetNodeId = 0;
                OnStateChanged?.Invoke();
                return;
            }

            CurrentNodeId = target.Id;
            if (!VisitedNodeIds.Contains(target.Id))
            {
                VisitedNodeIds.Add(target.Id);
            }
            PendingJumpTargetNodeId = 0;
            PendingBuffOffers.Clear();
            IsUnknownSignalAmbush = false;
            PendingAmbushRewardTokens = 0;
            PendingAmbushGrantsBuff = false;

            if (target.Type == SectorType.Shop)
            {
                SectorWaveIndex = 0;
                SectorWaveCount = 0;
                Phase = ExpeditionPhase.SectorMap;
                PhaseTimer = 0;
                player.RestoreFullShield();
                ApplyActiveSectorAndBuffs(player, world);
                OnZoneThemeChanged?.Invoke(CurrentZone);
                OnStateChanged?.Invoke();
                OnRequestOpenStationShop?.Invoke(target.Id);
                return;
            }

            if (target.Type == SectorType.UnknownSignal)
            {
                SectorWaveIndex = 0;
                SectorWaveCount = 0;
                ulong h = MapSeed ^ ((ulong)target.Id * 7919UL) ^ ((ulong)(LoopIndex + 1) * 104729UL);
                ActiveUnknownSignal = (UnknownSignalKind)(h % 5UL);
                Phase = ExpeditionPhase.UnknownSignalOverlay;
                PhaseTimer = 0;
                ApplyActiveSectorAndBuffs(player, world);
                OnZoneThemeChanged?.Invoke(CurrentZone);
                OnStateChanged?.Invoke();
                return;
            }

            int preservedScore = world.Score;
            world.Clear();
            world.RestoreScore(preservedScore);
            world.IsEndlessAiEnabled = true;
            world.IsLootEnabled = true;

            SectorWaveIndex = 1;
            SectorWaveCount = Math.Max(1, target.GetBaseWaveCount());
            _lastRewardedSectorWaveIndex = 0;
            TookHullDamageInSector = false;
            SectorStartScore = preservedScore;
            Phase = ExpeditionPhase.Combat;
            PhaseTimer = 0;

            ApplyActiveSectorAndBuffs(player, world);
            arcade.SpawnSectorWave(world, target, LoopIndex, SectorWaveIndex, SectorWaveCount);

            OnZoneThemeChanged?.Invoke(CurrentZone);
            OnRequestStartArrival?.Invoke();
            OnStateChanged?.Invoke();
        }

        public bool SelectBuffOffer(RunBuffType buffType, BattleWorld world, Player player)
        {
            if (!IsActive || Phase != ExpeditionPhase.BuffChoiceOverlay)
            {
                return false;
            }

            if (!PendingBuffOffers.Contains(buffType))
            {
                return false;
            }

            Buffs.AddStack(buffType, player);
            PendingBuffOffers.Clear();
            ApplyActiveSectorAndBuffs(player, world);

            if (CurrentNode?.Type == SectorType.UnknownSignal && SectorWaveCount == 0)
            {
                Phase = ExpeditionPhase.SectorMap;
                OnStateChanged?.Invoke();
                return true;
            }

            if (CurrentNode?.Type == SectorType.Boss)
            {
                Phase = ExpeditionPhase.BossExtractOverlay;
                OnStateChanged?.Invoke();
                return true;
            }

            BeginDepartureWarp();
            return true;
        }

        public IReadOnlyList<UnknownSignalOptionSpec> GetUnknownSignalOptions()
        {
            switch (ActiveUnknownSignal)
            {
                case UnknownSignalKind.DriftingCargo:
                    return new[]
                    {
                        new UnknownSignalOptionSpec
                        {
                            OptionIndex = 0,
                            TitleKey = "Signal_DriftingCargo_Opt0",
                            TitleFallback = "Аккуратно забрать груз",
                            HintKey = "Signal_DriftingCargo_Hint0",
                            HintFallback = "Безопасно: +45 жетонов и +100 очков",
                            IsRisky = false
                        },
                        new UnknownSignalOptionSpec
                        {
                            OptionIndex = 1,
                            TitleKey = "Signal_DriftingCargo_Opt1",
                            TitleFallback = "Взломать силовой отсек",
                            HintKey = "Signal_DriftingCargo_Hint1",
                            HintFallback = "Риск: возможна засада (1 волна) или −15% корпуса • Награда: +90 жетонов / усиление",
                            IsRisky = true
                        }
                    };

                case UnknownSignalKind.DamagedRepairDrone:
                    return new[]
                    {
                        new UnknownSignalOptionSpec
                        {
                            OptionIndex = 0,
                            TitleKey = "Signal_RepairDrone_Opt0",
                            TitleFallback = "Запустить авторемонт",
                            HintKey = "Signal_RepairDrone_Hint0",
                            HintFallback = "Безопасно: +25% корпуса и полный заряд щита",
                            IsRisky = false
                        },
                        new UnknownSignalOptionSpec
                        {
                            OptionIndex = 1,
                            TitleKey = "Signal_RepairDrone_Opt1",
                            TitleFallback = "Разобрать на энергоячейки",
                            HintKey = "Signal_RepairDrone_Hint1",
                            HintFallback = "Безопасно: +50 жетонов",
                            IsRisky = false
                        },
                        new UnknownSignalOptionSpec
                        {
                            OptionIndex = 2,
                            TitleKey = "Signal_RepairDrone_Opt2",
                            TitleFallback = "Перепрошить ядро дрона",
                            HintKey = "Signal_RepairDrone_Hint2",
                            HintFallback = "Риск: шанс засады (1 волна) • Награда: выбор 1 из 3 усилений",
                            IsRisky = true
                        }
                    };

                case UnknownSignalKind.SmugglerBeacon:
                    return new[]
                    {
                        new UnknownSignalOptionSpec
                        {
                            OptionIndex = 0,
                            TitleKey = "Signal_Smuggler_Opt0",
                            TitleFallback = "Купить чёрный модуль (45 жетонов)",
                            HintKey = "Signal_Smuggler_Hint0",
                            HintFallback = "Обмен: −45 жетонов → выбор 1 из 3 усилений",
                            RequiredTokens = 45,
                            IsRisky = false
                        },
                        new UnknownSignalOptionSpec
                        {
                            OptionIndex = 1,
                            TitleKey = "Signal_Smuggler_Opt1",
                            TitleFallback = "Перехватить тайник силой",
                            HintKey = "Signal_Smuggler_Hint1",
                            HintFallback = "Бой: засада (1 волна) • Награда: +95 жетонов и +150 очков",
                            IsRisky = true
                        },
                        new UnknownSignalOptionSpec
                        {
                            OptionIndex = 2,
                            TitleKey = "Signal_Smuggler_Opt2",
                            TitleFallback = "Пролететь мимо",
                            HintKey = "Signal_Smuggler_Hint2",
                            HintFallback = "Безопасно: полный щит и +120 очков",
                            IsRisky = false
                        }
                    };

                case UnknownSignalKind.AncientResonator:
                    return new[]
                    {
                        new UnknownSignalOptionSpec
                        {
                            OptionIndex = 0,
                            TitleKey = "Signal_Resonator_Opt0",
                            TitleFallback = "Синхронизировать щиты",
                            HintKey = "Signal_Resonator_Hint0",
                            HintFallback = "Безопасно: +15% корпуса, полный щит и +150 очков",
                            IsRisky = false
                        },
                        new UnknownSignalOptionSpec
                        {
                            OptionIndex = 1,
                            TitleKey = "Signal_Resonator_Opt1",
                            TitleFallback = "Выжать пиковую мощность",
                            HintKey = "Signal_Resonator_Hint1",
                            HintFallback = "Риск: разряд −15% корпуса или засада (1 волна) • Награда: усиление",
                            IsRisky = true
                        }
                    };

                default: // DistressSignal
                    return new[]
                    {
                        new UnknownSignalOptionSpec
                        {
                            OptionIndex = 0,
                            TitleKey = "Signal_Distress_Opt0",
                            TitleFallback = "Откликнуться на маяк",
                            HintKey = "Signal_Distress_Hint0",
                            HintFallback = "Риск: возможна пиратская засада (1 волна) • Награда: +75 жетонов и +20% корпуса",
                            IsRisky = true
                        },
                        new UnknownSignalOptionSpec
                        {
                            OptionIndex = 1,
                            TitleKey = "Signal_Distress_Opt1",
                            TitleFallback = "Снять телеметрию с дистанции",
                            HintKey = "Signal_Distress_Hint1",
                            HintFallback = "Безопасно: +35 жетонов и +100 очков",
                            IsRisky = false
                        }
                    };
            }
        }

        public UnknownSignalResolution ChooseUnknownSignalOption(
            int optionIndex,
            BattleWorld world,
            ArcadeWaveDirector arcade,
            Player player)
        {
            if (!IsActive || Phase != ExpeditionPhase.UnknownSignalOverlay || player == null)
            {
                return null;
            }

            var options = GetUnknownSignalOptions();
            if (optionIndex < 0 || optionIndex >= options.Count)
            {
                return null;
            }

            var spec = options[optionIndex];
            if (spec.RequiredTokens > 0 && (Wallet == null || Wallet.Tokens < spec.RequiredTokens))
            {
                return null;
            }

            var res = new UnknownSignalResolution { Succeeded = true };

            switch (ActiveUnknownSignal)
            {
                case UnknownSignalKind.DriftingCargo:
                    if (optionIndex == 0)
                    {
                        Wallet?.Add(45);
                        world?.AddBonusScore(100);
                        res.TokensDelta = 45;
                        res.ScoreDelta = 100;
                        res.SummaryText = "+45 жетонов • +100 очков";
                    }
                    else
                    {
                        int roll = RewardRng.Next(100);
                        if (roll < 40)
                        {
                            Wallet?.Add(90);
                            world?.AddBonusScore(200);
                            res.TokensDelta = 90;
                            res.ScoreDelta = 200;
                            GenerateBuffOffers(3);
                            res.RequestsBuffChoice = PendingBuffOffers.Count > 0;
                            res.SummaryText = res.RequestsBuffChoice
                                ? "+90 жетонов • Выбор усиления!"
                                : "+90 жетонов • +200 очков";
                        }
                        else if (roll < 75)
                        {
                            StartUnknownSignalAmbush(world, arcade, player, rewardTokens: 90, grantsBuff: true);
                            res.TriggeredAmbush = true;
                            res.SummaryText = "Тревога! Пиратская засада!";
                            OnUnknownSignalResolved?.Invoke(res);
                            return res;
                        }
                        else
                        {
                            int dmg = ApplySafeHullPercentDamage(player, 0.15);
                            Wallet?.Add(60);
                            res.HullDelta = -dmg;
                            res.TokensDelta = 60;
                            res.SummaryText = $"Пробоина −{dmg} корпуса, но найдено +60 жетонов";
                        }
                    }
                    break;

                case UnknownSignalKind.DamagedRepairDrone:
                    if (optionIndex == 0)
                    {
                        int heal = (int)Math.Ceiling(player.MaxHp * 0.25);
                        player.HealHull(heal);
                        player.RestoreFullShield();
                        res.HullDelta = heal;
                        res.RestoredShield = true;
                        res.SummaryText = $"+{heal} корпуса • Щит восстановлен";
                    }
                    else if (optionIndex == 1)
                    {
                        Wallet?.Add(50);
                        res.TokensDelta = 50;
                        res.SummaryText = "+50 жетонов";
                    }
                    else
                    {
                        if (RewardRng.Next(100) < 60)
                        {
                            GenerateBuffOffers(3);
                            res.RequestsBuffChoice = PendingBuffOffers.Count > 0;
                            if (!res.RequestsBuffChoice)
                            {
                                Wallet?.Add(60);
                                res.TokensDelta = 60;
                                res.SummaryText = "+60 жетонов";
                            }
                            else
                            {
                                res.SummaryText = "Ядро расшифровано: выберите усиление!";
                            }
                        }
                        else
                        {
                            StartUnknownSignalAmbush(world, arcade, player, rewardTokens: 45, grantsBuff: true);
                            res.TriggeredAmbush = true;
                            res.SummaryText = "Дрон подал сигнал тревоги — засада!";
                            OnUnknownSignalResolved?.Invoke(res);
                            return res;
                        }
                    }
                    break;

                case UnknownSignalKind.SmugglerBeacon:
                    if (optionIndex == 0)
                    {
                        if (Wallet == null || !Wallet.TrySpend(45)) return null;
                        res.TokensDelta = -45;
                        GenerateBuffOffers(3);
                        res.RequestsBuffChoice = PendingBuffOffers.Count > 0;
                        if (!res.RequestsBuffChoice)
                        {
                            world?.AddBonusScore(300);
                            res.ScoreDelta = 300;
                            res.SummaryText = "+300 очков";
                        }
                        else
                        {
                            res.SummaryText = "Сделка закрыта: выберите усиление!";
                        }
                    }
                    else if (optionIndex == 1)
                    {
                        StartUnknownSignalAmbush(world, arcade, player, rewardTokens: 95, grantsBuff: false);
                        res.TriggeredAmbush = true;
                        res.SummaryText = "Контрабандисты открыли огонь!";
                        OnUnknownSignalResolved?.Invoke(res);
                        return res;
                    }
                    else
                    {
                        player.RestoreFullShield();
                        world?.AddBonusScore(120);
                        res.RestoredShield = true;
                        res.ScoreDelta = 120;
                        res.SummaryText = "Щит заряжен • +120 очков";
                    }
                    break;

                case UnknownSignalKind.AncientResonator:
                    if (optionIndex == 0)
                    {
                        int heal = (int)Math.Ceiling(player.MaxHp * 0.15);
                        player.HealHull(heal);
                        player.RestoreFullShield();
                        world?.AddBonusScore(150);
                        res.HullDelta = heal;
                        res.RestoredShield = true;
                        res.ScoreDelta = 150;
                        res.SummaryText = $"+{heal} корпуса • +150 очков";
                    }
                    else
                    {
                        int roll = RewardRng.Next(100);
                        if (roll < 50)
                        {
                            GenerateBuffOffers(3);
                            res.RequestsBuffChoice = PendingBuffOffers.Count > 0;
                            if (!res.RequestsBuffChoice)
                            {
                                Wallet?.Add(70);
                                res.TokensDelta = 70;
                                res.SummaryText = "+70 жетонов";
                            }
                            else
                            {
                                res.SummaryText = "Резонатор настроен: выберите усиление!";
                            }
                        }
                        else if (roll < 75)
                        {
                            int dmg = ApplySafeHullPercentDamage(player, 0.15);
                            Wallet?.Add(65);
                            res.HullDelta = -dmg;
                            res.TokensDelta = 65;
                            res.SummaryText = $"Энергоразряд −{dmg} корпуса • +65 жетонов";
                        }
                        else
                        {
                            StartUnknownSignalAmbush(world, arcade, player, rewardTokens: 50, grantsBuff: true);
                            res.TriggeredAmbush = true;
                            res.SummaryText = "Всплеск маяка привлёк патруль Роя!";
                            OnUnknownSignalResolved?.Invoke(res);
                            return res;
                        }
                    }
                    break;

                default: // DistressSignal
                    if (optionIndex == 0)
                    {
                        if (RewardRng.Next(100) < 55)
                        {
                            int heal = (int)Math.Ceiling(player.MaxHp * 0.20);
                            player.HealHull(heal);
                            Wallet?.Add(75);
                            world?.AddBonusScore(150);
                            res.HullDelta = heal;
                            res.TokensDelta = 75;
                            res.ScoreDelta = 150;
                            res.SummaryText = $"Транспорт спасён: +{heal} корпуса • +75 жетонов";
                        }
                        else
                        {
                            StartUnknownSignalAmbush(world, arcade, player, rewardTokens: 85, grantsBuff: false);
                            res.TriggeredAmbush = true;
                            res.SummaryText = "Ложный маяк! Налёт рейдеров!";
                            OnUnknownSignalResolved?.Invoke(res);
                            return res;
                        }
                    }
                    else
                    {
                        Wallet?.Add(35);
                        world?.AddBonusScore(100);
                        res.TokensDelta = 35;
                        res.ScoreDelta = 100;
                        res.SummaryText = "+35 жетонов • +100 очков";
                    }
                    break;
            }

            ApplyActiveSectorAndBuffs(player, world);
            Phase = res.RequestsBuffChoice ? ExpeditionPhase.BuffChoiceOverlay : ExpeditionPhase.SectorMap;
            OnUnknownSignalResolved?.Invoke(res);
            OnStateChanged?.Invoke();
            return res;
        }

        private static int ApplySafeHullPercentDamage(Player player, double fraction)
        {
            if (player == null) return 0;
            int raw = Math.Max(1, (int)Math.Round(player.MaxHp * fraction));
            double nextHp = Math.Max(1.0, player.Hp - raw);
            int applied = (int)Math.Round(player.Hp - nextHp);
            player.Hp = nextHp;
            return applied;
        }

        private void StartUnknownSignalAmbush(
            BattleWorld world,
            ArcadeWaveDirector arcade,
            Player player,
            int rewardTokens,
            bool grantsBuff)
        {
            IsUnknownSignalAmbush = true;
            PendingAmbushRewardTokens = Math.Max(0, rewardTokens);
            PendingAmbushGrantsBuff = grantsBuff;

            int preservedScore = world?.Score ?? 0;
            if (world != null)
            {
                world.Clear();
                world.RestoreScore(preservedScore);
                world.IsEndlessAiEnabled = true;
                world.IsLootEnabled = true;
            }

            SectorWaveIndex = 1;
            SectorWaveCount = 1;
            _lastRewardedSectorWaveIndex = 0;
            TookHullDamageInSector = false;
            SectorStartScore = preservedScore;
            Phase = ExpeditionPhase.Combat;
            PhaseTimer = 0;

            ApplyActiveSectorAndBuffs(player, world);
            if (world != null && arcade != null && CurrentNode != null)
            {
                arcade.SpawnSectorWave(world, CurrentNode, LoopIndex, 1, 1);
            }

            OnRequestStartArrival?.Invoke();
            OnStateChanged?.Invoke();
        }

        public int ExtractWithBonus(BattleWorld world)
        {
            if (!IsActive || world == null) return 0;
            int bonus = Math.Max(100, (int)Math.Round(world.Score * 0.25));
            world.AddBonusScore(bonus);
            OnRunExtracted?.Invoke();
            return bonus;
        }

        public void ContinueAfterBoss(BattleWorld world, Player player)
        {
            if (!IsActive || Phase != ExpeditionPhase.BossExtractOverlay)
            {
                return;
            }

            if (CurrentNode != null && CurrentNode.Layer >= SectorMapGraph.DefaultLayersCount)
            {
                // Переход на Новый круг (Дистанция 21+): новая карта со всеми накопленными усилениями
                LoopIndex++;
                Map = SectorMapGenerator.Generate(MapSeed, LoopIndex);
                VisitedNodeIds.Clear();
                var start = Map.GetStartNode();
                CurrentNodeId = start != null ? start.Id : 1;
                VisitedNodeIds.Add(CurrentNodeId);
                PendingBuffOffers.Clear();
                PendingJumpTargetNodeId = 0;
                HasSeenMapIntroPan = true;
                ApplyActiveSectorAndBuffs(player, world);
                OnZoneThemeChanged?.Invoke(CurrentZone);
                Phase = ExpeditionPhase.SectorMap;
                OnStateChanged?.Invoke();
                return;
            }

            BeginDepartureWarp();
        }

        public void ApplyActiveSectorAndBuffs(Player player, BattleWorld world)
        {
            var node = CurrentNode;
            double extraShieldDelay = node != null && node.Modifier == SectorEnvironmentModifier.IonHaze ? 1.0 : 0.0;
            double bonusFireRate = node != null && node.Modifier == SectorEnvironmentModifier.SolarStorm ? 1.15 : 1.0;
            double enemyCadence = node != null && node.Modifier == SectorEnvironmentModifier.SolarStorm ? 1.15 : 1.0;
            double scoreMult = node != null ? node.GetBaseScoreMultiplier() : 1.0;

            Buffs.ApplyToPlayerAndWorld(
                player,
                world,
                BaseMaxHp + Upgrades.GetHullBonusFlat(),
                BaseMaxShield + Upgrades.GetShieldBonusFlat(),
                BaseSpeed * Upgrades.GetSpeedMultiplier(),
                BaseShieldRegenDelay,
                extraShieldDelay,
                bonusFireRate * Upgrades.GetFireRateMultiplier(),
                scoreMult,
                enemyCadence);

            if (player != null)
            {
                player.ShieldRegenRate = Upgrades.GetLevel(ShopUpgradeBranch.Shield) > 1
                    ? Upgrades.GetShieldRegenRate()
                    : BaseShieldRegenRate;
            }

            if (world != null)
            {
                world.PlayerDamageMultiplier *= Upgrades.GetDamageMultiplier();
                world.LootMagnetRadiusPx = Upgrades.GetMagnetRadiusPx();
                world.PlayerBonusBarrels = Upgrades.HasMultiBarrel ? 1 : 0;
                world.PlayerHasChainArc = Upgrades.HasChainArc;
            }
        }

        // Ручные характеристики корабля становятся новой базой для перелётов и усилений
        public void SetPlayerBaseline(double maxHp, double maxShield, double speed, double shieldRegenDelay, double shieldRegenRate = 30.0)
        {
            if (maxHp > 0) BaseMaxHp = maxHp;
            if (maxShield >= 0) BaseMaxShield = maxShield;
            if (speed > 20) BaseSpeed = speed;
            if (shieldRegenDelay > 0.5) BaseShieldRegenDelay = shieldRegenDelay;
            if (shieldRegenRate > 1.0) BaseShieldRegenRate = shieldRegenRate;
        }

        // Двусторонняя синхронизация стеков усилений с меню разработчика
        public void ApplyCustomBuffStacks(int[] stacks, Player player, BattleWorld world)
        {
            Buffs.RestoreStacks(stacks);
            ApplyActiveSectorAndBuffs(player, world);
        }

        // Свободный телепорт в любой узел карты без проверки стрелок
        public bool TryDebugTeleportToNode(int targetNodeId, BattleWorld world, Player player)
        {
            if (!IsActive || !DebugSettings.Enabled || !DebugSettings.FreeMapTeleport || Phase != ExpeditionPhase.SectorMap)
            {
                return false;
            }

            var target = Map?.GetNode(targetNodeId);
            if (target == null)
            {
                return false;
            }

            int fromId = CurrentNodeId;
            PendingJumpTargetNodeId = target.Id;
            Phase = ExpeditionPhase.WarpPulseToSector;
            PhaseTimer = 0;
            OnRequestWarpPulse?.Invoke(fromId, target.Id);
            OnStateChanged?.Invoke();
            return true;
        }

        // Мгновенно убирает текущую волну: следующая волна или итог сектора
        public void DebugSkipCurrentWave(BattleWorld world, ArcadeWaveDirector arcade, Player player)
        {
            if (!IsActive || Phase != ExpeditionPhase.Combat || world == null || arcade == null || player == null)
            {
                return;
            }

            world.Enemies.Clear();
            world.ClearEnemyBullets();
            PhaseTimer = 0;
            if (SectorWaveIndex < SectorWaveCount)
            {
                SectorWaveIndex++;
                arcade.SpawnSectorWave(world, CurrentNode, LoopIndex, SectorWaveIndex, SectorWaveCount);
            }
            else
            {
                CompleteCurrentSector(world, player);
            }
            OnStateChanged?.Invoke();
        }

        // Выход из боя на карту секторов без потери забега
        public bool DebugExitToSectorMap(BattleWorld world)
        {
            if (!IsActive || world == null)
            {
                return false;
            }

            world.Enemies.Clear();
            world.ClearEnemyBullets();
            PendingBuffOffers.Clear();
            PendingJumpTargetNodeId = 0;
            Phase = ExpeditionPhase.SectorMap;
            PhaseTimer = 0;
            OnStateChanged?.Invoke();
            return true;
        }

        // Вызов выбора усилений прямо из паузы
        public bool DebugGrantBuffChoice(Player player, BattleWorld world)
        {
            if (!IsActive || Phase != ExpeditionPhase.Combat || player == null || world == null)
            {
                return false;
            }

            PendingBuffOffers.Clear();
            GenerateBuffOffers(3);
            if (PendingBuffOffers.Count == 0)
            {
                return false;
            }

            Phase = ExpeditionPhase.BuffChoiceOverlay;
            PhaseTimer = 0;
            ApplyActiveSectorAndBuffs(player, world);
            OnStateChanged?.Invoke();
            return true;
        }

        // Методы быстрого перехода для Меню разработчика
        public void DebugOpenMapAtLayer(BattleWorld world, ArcadeWaveDirector arcade, Player player, int targetLayer, int loopIndex = 0, ulong? seed = null)
        {
            CapturePlayerBaseline(player);
            IsActive = true;
            MapSeed = seed ?? DeterministicRng.CreateDefaultSeed();
            if (MapSeed == 0) MapSeed = 42UL;
            LoopIndex = Math.Max(0, loopIndex);
            RewardRng.Reset(MapSeed ^ 0xA5A5A5A5A5A5A5A5UL);
            Map = SectorMapGenerator.Generate(MapSeed, LoopIndex);
            Buffs.Reset();
            PendingBuffOffers.Clear();
            PendingJumpTargetNodeId = 0;
            HasSeenMapIntroPan = true;

            int clampedLayer = Math.Max(1, Math.Min(SectorMapGraph.DefaultLayersCount, targetLayer));
            var layerNodes = Map.GetNodesInLayer(clampedLayer);
            var target = layerNodes.Count > 0 ? layerNodes[0] : Map.GetStartNode();

            BuildVisitedPathToNode(target);
            if (world != null)
            {
                world.Clear();
                world.IsEndlessAiEnabled = true;
            }
            arcade?.Reset();
            Phase = ExpeditionPhase.SectorMap;
            PhaseTimer = 0;
            ApplyActiveSectorAndBuffs(player, world);
            OnZoneThemeChanged?.Invoke(CurrentZone);
            OnStateChanged?.Invoke();
        }

        public void DebugJumpToBossLayer(BattleWorld world, ArcadeWaveDirector arcade, Player player, int bossLayer, int loopIndex = 0, ulong? seed = null)
        {
            CapturePlayerBaseline(player);
            IsActive = true;
            MapSeed = seed ?? DeterministicRng.CreateDefaultSeed();
            if (MapSeed == 0) MapSeed = 42UL;
            LoopIndex = Math.Max(0, loopIndex);
            RewardRng.Reset(MapSeed ^ 0xA5A5A5A5A5A5A5A5UL);
            Map = SectorMapGenerator.Generate(MapSeed, LoopIndex);
            Buffs.Reset();
            PendingBuffOffers.Clear();
            PendingJumpTargetNodeId = 0;
            HasSeenMapIntroPan = true;

            int layersPerZone = SectorMapGraph.LayersPerZone;
            int snappedBossLayer = ((Math.Max(1, bossLayer) + layersPerZone - 1) / layersPerZone) * layersPerZone;
            int clampedBossLayer = Math.Max(layersPerZone, Math.Min(SectorMapGraph.DefaultLayersCount, snappedBossLayer));
            var layerNodes = Map.GetNodesInLayer(clampedBossLayer);
            var bossNode = layerNodes.Count > 0 ? layerNodes[0] : Map.GetStartNode();

            BuildVisitedPathToNode(bossNode);
            if (world != null)
            {
                world.Clear();
                world.IsEndlessAiEnabled = true;
            }

            SectorWaveCount = bossNode.GetBaseWaveCount();
            SectorWaveIndex = SectorWaveCount; // Сразу бой с боссом без разминочной волны
            TookHullDamageInSector = false;
            SectorStartScore = world != null ? world.Score : 0;
            Phase = ExpeditionPhase.Combat;
            PhaseTimer = 0;

            ApplyActiveSectorAndBuffs(player, world);
            if (world != null && arcade != null)
            {
                arcade.SpawnSectorWave(world, bossNode, LoopIndex, SectorWaveIndex, SectorWaveCount);
            }
            OnZoneThemeChanged?.Invoke(CurrentZone);
            OnStateChanged?.Invoke();
        }

        private void BuildVisitedPathToNode(SectorNode target)
        {
            VisitedNodeIds.Clear();
            if (target == null)
            {
                CurrentNodeId = 1;
                return;
            }

            var reversePath = new List<int>();
            var cursor = target;
            while (cursor != null)
            {
                reversePath.Add(cursor.Id);
                if (cursor.IncomingNodeIds.Count == 0) break;
                cursor = Map.GetNode(cursor.IncomingNodeIds[0]);
            }

            for (int i = reversePath.Count - 1; i >= 0; i--)
            {
                VisitedNodeIds.Add(reversePath[i]);
            }
            CurrentNodeId = target.Id;
        }

        private void GenerateBuffOffers(int count)
        {
            PendingBuffOffers.Clear();
            var available = new List<RunBuffType>(RunBuffInventory.BuffTypeCount);
            for (int i = 0; i < RunBuffInventory.BuffTypeCount; i++)
            {
                var t = (RunBuffType)i;
                if (Buffs.CanOffer(t))
                {
                    available.Add(t);
                }
            }

            // Перемешивание Фишера-Йетса изолированным RewardRng (анти-дубли)
            for (int i = available.Count - 1; i > 0; i--)
            {
                int j = RewardRng.Next(i + 1);
                var tmp = available[i];
                available[i] = available[j];
                available[j] = tmp;
            }

            int take = Math.Min(count, available.Count);
            for (int i = 0; i < take; i++)
            {
                PendingBuffOffers.Add(available[i]);
            }
        }

        private void CapturePlayerBaseline(Player player)
        {
            if (player == null) return;
            if (player.MaxHp > 0) BaseMaxHp = player.MaxHp;
            if (player.MaxShield >= 0) BaseMaxShield = player.MaxShield;
            if (player.Speed > 20) BaseSpeed = player.Speed;
            if (player.ShieldRegenDelay > 0.5) BaseShieldRegenDelay = player.ShieldRegenDelay;
            if (player.ShieldRegenRate > 1.0) BaseShieldRegenRate = player.ShieldRegenRate;
        }

        // Экспорт/восстановление черновика GameDraft v7+
        public SectorExpeditionDraftDto ExportDraftDto()
        {
            if (!IsActive) return null;

            var dto = new SectorExpeditionDraftDto
            {
                IsExpedition = true,
                MapSeed = MapSeed,
                LoopIndex = LoopIndex,
                RewardRngSeed = RewardRng.Seed,
                RewardRngState = RewardRng.State,
                CurrentNodeId = CurrentNodeId,
                VisitedNodeIds = new List<int>(VisitedNodeIds),
                SectorWaveIndex = SectorWaveIndex,
                SectorWaveCount = SectorWaveCount,
                TookHullDamageInSector = TookHullDamageInSector,
                SectorStartScore = SectorStartScore,
                HasSeenMapIntroPan = HasSeenMapIntroPan,
                Phase = (int)Phase,
                PendingBuffOffers = new List<int>(PendingBuffOffers.Count),
                BuffStacks = Buffs.ExportStacks(),
                BaseMaxHp = BaseMaxHp,
                BaseMaxShield = BaseMaxShield,
                BaseSpeed = BaseSpeed,
                BaseShieldRegenDelay = BaseShieldRegenDelay,
                ShopBranchLevels = Upgrades.ExportLevels(),
                HasMultiBarrelModule = Upgrades.HasMultiBarrel,
                HasChainArcModule = Upgrades.HasChainArc,
                LastRewardedSectorWaveIndex = _lastRewardedSectorWaveIndex,
                ActiveUnknownSignalKind = (int)ActiveUnknownSignal,
                IsUnknownSignalAmbush = IsUnknownSignalAmbush,
                PendingAmbushRewardTokens = PendingAmbushRewardTokens,
                PendingAmbushGrantsBuff = PendingAmbushGrantsBuff
            };

            for (int i = 0; i < PendingBuffOffers.Count; i++)
            {
                dto.PendingBuffOffers.Add((int)PendingBuffOffers[i]);
            }

            return dto;
        }

        public void RestoreFromDraftDto(SectorExpeditionDraftDto dto, Player player, BattleWorld world)
        {
            if (dto == null || !dto.IsExpedition)
            {
                Disable();
                return;
            }

            IsActive = true;
            MapSeed = dto.MapSeed != 0 ? dto.MapSeed : DeterministicRng.CreateDefaultSeed();
            LoopIndex = Math.Max(0, dto.LoopIndex);
            RewardRng.RestoreState(
                dto.RewardRngSeed != 0 ? dto.RewardRngSeed : (MapSeed ^ 0xA5A5A5A5A5A5A5A5UL),
                dto.RewardRngState);
            Map = SectorMapGenerator.Generate(MapSeed, LoopIndex);

            Buffs.RestoreStacks(dto.BuffStacks);
            Upgrades.Restore(dto.ShopBranchLevels, dto.HasMultiBarrelModule, dto.HasChainArcModule);
            _lastRewardedSectorWaveIndex = Math.Max(0, dto.LastRewardedSectorWaveIndex);
            BaseMaxHp = dto.BaseMaxHp > 0 ? dto.BaseMaxHp : 100.0;
            BaseMaxShield = dto.BaseMaxShield >= 0 ? dto.BaseMaxShield : 100.0;
            BaseSpeed = dto.BaseSpeed > 20 ? dto.BaseSpeed : GameConfig.PlayerBaseSpeed;
            BaseShieldRegenDelay = dto.BaseShieldRegenDelay > 0.5 ? dto.BaseShieldRegenDelay : 2.5;

            VisitedNodeIds.Clear();
            if (dto.VisitedNodeIds != null)
            {
                for (int i = 0; i < dto.VisitedNodeIds.Count; i++)
                {
                    int id = dto.VisitedNodeIds[i];
                    if (Map.GetNode(id) != null && !VisitedNodeIds.Contains(id))
                    {
                        VisitedNodeIds.Add(id);
                    }
                }
            }

            CurrentNodeId = Map.GetNode(dto.CurrentNodeId) != null
                ? dto.CurrentNodeId
                : (Map.GetStartNode()?.Id ?? 1);
            if (!VisitedNodeIds.Contains(CurrentNodeId))
            {
                VisitedNodeIds.Add(CurrentNodeId);
            }

            var current = CurrentNode;
            ActiveUnknownSignal = Enum.IsDefined(typeof(UnknownSignalKind), dto.ActiveUnknownSignalKind)
                ? (UnknownSignalKind)dto.ActiveUnknownSignalKind
                : UnknownSignalKind.DriftingCargo;
            IsUnknownSignalAmbush = dto.IsUnknownSignalAmbush;
            PendingAmbushRewardTokens = Math.Max(0, dto.PendingAmbushRewardTokens);
            PendingAmbushGrantsBuff = dto.PendingAmbushGrantsBuff;

            int fallbackWaveCount = IsUnknownSignalAmbush ? 1 : (current?.GetBaseWaveCount() ?? 3);
            SectorWaveCount = dto.SectorWaveCount > 0 ? dto.SectorWaveCount : fallbackWaveCount;
            SectorWaveIndex = SectorWaveCount > 0
                ? Math.Max(1, Math.Min(SectorWaveCount, dto.SectorWaveIndex))
                : 0;
            TookHullDamageInSector = dto.TookHullDamageInSector;
            SectorStartScore = Math.Max(0, dto.SectorStartScore);
            HasSeenMapIntroPan = dto.HasSeenMapIntroPan;
            PendingJumpTargetNodeId = 0;

            PendingBuffOffers.Clear();
            if (dto.PendingBuffOffers != null)
            {
                for (int i = 0; i < dto.PendingBuffOffers.Count; i++)
                {
                    int raw = dto.PendingBuffOffers[i];
                    if (Enum.IsDefined(typeof(RunBuffType), raw))
                    {
                        var bt = (RunBuffType)raw;
                        if (Buffs.CanOffer(bt) && !PendingBuffOffers.Contains(bt))
                        {
                            PendingBuffOffers.Add(bt);
                        }
                    }
                }
            }

            ExpeditionPhase restoredPhase = Enum.IsDefined(typeof(ExpeditionPhase), dto.Phase)
                ? (ExpeditionPhase)dto.Phase
                : ExpeditionPhase.Combat;

            // Переходные анимации полёта после рестарта безопасно приземляются на карту или в оверлей
            if (restoredPhase == ExpeditionPhase.DepartureWarp || restoredPhase == ExpeditionPhase.WarpPulseToSector)
            {
                restoredPhase = ExpeditionPhase.SectorMap;
            }
            else if (restoredPhase == ExpeditionPhase.SectorClearPause)
            {
                if (PendingBuffOffers.Count > 0) restoredPhase = ExpeditionPhase.BuffChoiceOverlay;
                else if (current?.Type == SectorType.Boss) restoredPhase = ExpeditionPhase.BossExtractOverlay;
                else restoredPhase = ExpeditionPhase.SectorMap;
            }
            else if (restoredPhase == ExpeditionPhase.BuffChoiceOverlay && PendingBuffOffers.Count == 0)
            {
                restoredPhase = current?.Type == SectorType.Boss
                    ? ExpeditionPhase.BossExtractOverlay
                    : ExpeditionPhase.SectorMap;
            }
            else if (restoredPhase == ExpeditionPhase.UnknownSignalOverlay && current?.Type != SectorType.UnknownSignal)
            {
                restoredPhase = ExpeditionPhase.SectorMap;
            }

            Phase = restoredPhase;
            PhaseTimer = 0;
            ApplyActiveSectorAndBuffs(player, world);
            OnZoneThemeChanged?.Invoke(CurrentZone);
            OnStateChanged?.Invoke();
        }
    }
}
