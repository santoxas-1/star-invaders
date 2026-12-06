using System;
using System.Collections.Generic;
using SpaceInvaders.Models;

namespace SpaceInvaders.Services
{
    // Единый сервис витрины магазина: работает поверх кошелька забега RunWallet, веток RunUpgradeState и тестового стенда DEV-меню
    public interface IShopPreviewService
    {
        int Tokens { get; }
        int Hull { get; }
        int MaxHull { get; }
        int MaxShield { get; }
        int NextHullGain { get; }
        int NextShieldGain { get; }
        int SelectedSlotIndex { get; }
        ShopMerchantMood LastMood { get; }
        string LastQuoteItemKey { get; }
        int LastMissingTokens { get; }
        IReadOnlyList<ShopOffer> Offers { get; }
        int SoldCount { get; }

        event Action StateChanged;

        void AddTokens(int amount);
        void ResetTestStand();
        void PrepareStationVisit(int stationKey, ulong seed, bool forceRefresh = false);
        void AttachRunContext(SectorExpeditionDirector expedition, Player player, BattleWorld world, PlayerFlightController flight);
        void DetachRunContext();
        void SelectOffer(int slotIndex);
        void ClearSelection();
        ShopPurchaseOutcome TryBuyOffer(int slotIndex);
        ShopPurchaseOutcome TryBuySelected();
    }

    public sealed class ShopPreviewService : IShopPreviewService
    {
        public const int DefaultInitialTokens = 250;
        public const int DefaultInitialHull = 65;
        public const int DefaultInitialMaxHull = 100;
        public const int DefaultInitialMaxShield = 100;

        private readonly RunWallet _wallet;
        private readonly IBalanceService _balance;
        private readonly RunUpgradeState _standaloneUpgrades = new RunUpgradeState();
        private readonly List<ShopOffer> _offers = new List<ShopOffer>(9);

        private SectorExpeditionDirector _runExpedition;
        private Player _runPlayer;
        private BattleWorld _runWorld;
        private PlayerFlightController _runFlight;

        private int _standaloneHull = DefaultInitialHull;
        private int _standaloneMaxHull = DefaultInitialMaxHull;
        private int _standaloneMaxShield = DefaultInitialMaxShield;
        private int _generation;
        private int _lastStationVisitKey = int.MinValue;

        private bool IsRunAttached => _runExpedition != null && _runExpedition.IsActive && _runPlayer != null;
        private RunUpgradeState ActiveUpgrades => IsRunAttached ? _runExpedition.Upgrades : _standaloneUpgrades;

        public int Tokens => _wallet.Tokens;
        public int Hull => IsRunAttached ? Math.Max(0, (int)Math.Ceiling(_runPlayer.Hp)) : _standaloneHull;
        public int MaxHull => IsRunAttached ? Math.Max(1, (int)Math.Ceiling(_runPlayer.MaxHp)) : _standaloneMaxHull;
        public int MaxShield => IsRunAttached ? Math.Max(0, (int)Math.Ceiling(_runPlayer.MaxShield)) : _standaloneMaxShield;
        public int NextHullGain => Math.Max(0, (int)Math.Round(ActiveUpgrades.GetHullGainForNextLevel(_balance)));
        public int NextShieldGain => Math.Max(0, (int)Math.Round(ActiveUpgrades.GetShieldGainForNextLevel(_balance)));

        public int SelectedSlotIndex { get; private set; } = -1;
        public ShopMerchantMood LastMood { get; private set; }
        public string LastQuoteItemKey { get; private set; } = string.Empty;
        public int LastMissingTokens { get; private set; }
        public IReadOnlyList<ShopOffer> Offers => _offers;

        public int SoldCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _offers.Count; i++)
                {
                    if (_offers[i].IsSold) count++;
                }
                return count;
            }
        }

        public event Action StateChanged;

        public ShopPreviewService() : this(new RunWallet(DefaultInitialTokens), BalanceService.Current)
        {
        }

        public ShopPreviewService(RunWallet wallet, IBalanceService balance = null)
        {
            _wallet = wallet ?? new RunWallet(DefaultInitialTokens);
            _balance = balance ?? BalanceService.Current;
            _wallet.Changed += OnWalletChanged;
            RebuildOffers(0x51A7B00BUL);
        }

        private void OnWalletChanged()
        {
            LastMissingTokens = 0;
            if (LastMood == ShopMerchantMood.NotEnoughTokens)
            {
                LastMood = ShopMerchantMood.Greeting;
            }
            StateChanged?.Invoke();
        }

        public void AttachRunContext(SectorExpeditionDirector expedition, Player player, BattleWorld world, PlayerFlightController flight)
        {
            _runExpedition = expedition;
            _runPlayer = player;
            _runWorld = world;
            _runFlight = flight;
            _lastStationVisitKey = int.MinValue;
            SelectedSlotIndex = -1;
            LastMood = ShopMerchantMood.Greeting;
            LastQuoteItemKey = string.Empty;
            LastMissingTokens = 0;
            StateChanged?.Invoke();
        }

        public void DetachRunContext()
        {
            _runExpedition = null;
            _runPlayer = null;
            _runWorld = null;
            _runFlight = null;
            _lastStationVisitKey = int.MinValue;
            SelectedSlotIndex = -1;
            StateChanged?.Invoke();
        }

        public void AddTokens(int amount)
        {
            if (amount <= 0) return;
            _wallet.Add(amount);
        }

        public void ResetTestStand()
        {
            _generation++;
            _lastStationVisitKey = int.MinValue;
            _standaloneUpgrades.Reset();
            _standaloneHull = DefaultInitialHull;
            _standaloneMaxHull = DefaultInitialMaxHull;
            _standaloneMaxShield = DefaultInitialMaxShield;
            _wallet.ResetForNewRun(DefaultInitialTokens);

            SelectedSlotIndex = -1;
            LastMood = ShopMerchantMood.Greeting;
            LastQuoteItemKey = string.Empty;
            LastMissingTokens = 0;

            RebuildOffers((ulong)(0x51A7B00BUL + (ulong)_generation * 7919UL));
            StateChanged?.Invoke();
        }

        public void PrepareStationVisit(int stationKey, ulong seed, bool forceRefresh = false)
        {
            if (!forceRefresh && _lastStationVisitKey == stationKey && _offers.Count > 0)
            {
                SelectedSlotIndex = -1;
                LastMood = SoldCount >= _offers.Count ? ShopMerchantMood.AllSold : ShopMerchantMood.Greeting;
                LastQuoteItemKey = string.Empty;
                LastMissingTokens = 0;
                StateChanged?.Invoke();
                return;
            }

            _lastStationVisitKey = stationKey;
            SelectedSlotIndex = -1;
            LastMood = ShopMerchantMood.Greeting;
            LastQuoteItemKey = string.Empty;
            LastMissingTokens = 0;

            ulong visitSeed = seed ^ (ulong)(stationKey * 1000003L) ^ 0x9E3779B97F4A7C15UL;
            if (visitSeed == 0) visitSeed = 0x51A7B00BUL;
            RebuildOffers(visitSeed);
            StateChanged?.Invoke();
        }

        public void SelectOffer(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _offers.Count) return;

            var offer = _offers[slotIndex];
            LastQuoteItemKey = offer.Key;
            LastMissingTokens = 0;

            if (offer.IsSold)
            {
                SelectedSlotIndex = -1;
                LastMood = ShopMerchantMood.AlreadySold;
                StateChanged?.Invoke();
                return;
            }

            SelectedSlotIndex = slotIndex;
            LastMood = ShopMerchantMood.Inspecting;
            StateChanged?.Invoke();
        }

        public void ClearSelection()
        {
            if (SelectedSlotIndex < 0) return;

            SelectedSlotIndex = -1;
            if (LastMood == ShopMerchantMood.Inspecting ||
                LastMood == ShopMerchantMood.NotEnoughTokens ||
                LastMood == ShopMerchantMood.HullFull)
            {
                LastMood = SoldCount >= _offers.Count
                    ? ShopMerchantMood.AllSold
                    : ShopMerchantMood.Greeting;
                LastQuoteItemKey = string.Empty;
                LastMissingTokens = 0;
            }

            StateChanged?.Invoke();
        }

        public ShopPurchaseOutcome TryBuySelected()
        {
            return TryBuyOffer(SelectedSlotIndex);
        }

        public ShopPurchaseOutcome TryBuyOffer(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _offers.Count)
            {
                return ShopPurchaseOutcome.InvalidSelection;
            }

            var offer = _offers[slotIndex];
            LastQuoteItemKey = offer.Key;

            if (offer.IsSold || (!offer.IsService && offer.StackCurrent >= offer.StackMax))
            {
                SelectedSlotIndex = -1;
                LastMood = ShopMerchantMood.AlreadySold;
                LastMissingTokens = 0;
                StateChanged?.Invoke();
                return ShopPurchaseOutcome.AlreadySold;
            }

            if (offer.HullHealPercent > 0 && Hull >= MaxHull)
            {
                SelectedSlotIndex = slotIndex;
                LastMood = ShopMerchantMood.HullFull;
                LastMissingTokens = 0;
                StateChanged?.Invoke();
                return ShopPurchaseOutcome.HullFull;
            }

            int price = offer.FinalPrice;
            if (!_wallet.TrySpend(price))
            {
                SelectedSlotIndex = slotIndex;
                LastMood = ShopMerchantMood.NotEnoughTokens;
                LastMissingTokens = price - _wallet.Tokens;
                StateChanged?.Invoke();
                return ShopPurchaseOutcome.NotEnoughTokens;
            }

            offer.IsSold = true;
            SelectedSlotIndex = -1;
            LastMissingTokens = 0;

            ApplyPurchasedOffer(offer);

            LastMood = SoldCount >= _offers.Count
                ? ShopMerchantMood.AllSold
                : ShopMerchantMood.Purchased;

            StateChanged?.Invoke();
            return ShopPurchaseOutcome.Success;
        }

        private void ApplyPurchasedOffer(ShopOffer offer)
        {
            var upgrades = ActiveUpgrades;

            if (offer.HullHealPercent > 0)
            {
                int heal = Math.Max(1, (int)Math.Round(MaxHull * offer.HullHealPercent / 100.0));
                if (IsRunAttached)
                {
                    _runPlayer.HealHull(heal);
                }
                else
                {
                    _standaloneHull = Math.Min(_standaloneMaxHull, _standaloneHull + heal);
                }
                return;
            }

            if (RunUpgradeState.TryGetBranchByOfferKey(offer.Key, out ShopUpgradeBranch branch))
            {
                double prevHullBonus = upgrades.GetHullBonusFlat(_balance);
                double prevShieldBonus = upgrades.GetShieldBonusFlat(_balance);

                if (upgrades.TryUpgrade(branch))
                {
                    offer.StackCurrent = upgrades.GetLevel(branch);
                }

                if (IsRunAttached)
                {
                    _runExpedition.ApplyActiveSectorAndBuffs(_runPlayer, _runWorld);
                    _runFlight?.SetMaxSpeed(_runPlayer, _runPlayer.Speed);

                    if (branch == ShopUpgradeBranch.Hull)
                    {
                        double gain = Math.Max(0, upgrades.GetHullBonusFlat(_balance) - prevHullBonus);
                        if (gain > 0) _runPlayer.HealHull(gain);
                    }
                    else if (branch == ShopUpgradeBranch.Shield)
                    {
                        double gain = Math.Max(0, upgrades.GetShieldBonusFlat(_balance) - prevShieldBonus);
                        if (gain > 0) _runPlayer.RestoreFullShield();
                    }
                }
                else
                {
                    if (branch == ShopUpgradeBranch.Hull)
                    {
                        int gain = Math.Max(0, (int)Math.Round(upgrades.GetHullBonusFlat(_balance) - prevHullBonus));
                        _standaloneMaxHull += gain;
                        _standaloneHull = Math.Min(_standaloneMaxHull, _standaloneHull + gain);
                    }
                    else if (branch == ShopUpgradeBranch.Shield)
                    {
                        int gain = Math.Max(0, (int)Math.Round(upgrades.GetShieldBonusFlat(_balance) - prevShieldBonus));
                        _standaloneMaxShield += gain;
                    }
                }
                return;
            }

            if (string.Equals(offer.Key, "MultiBarrel", StringComparison.Ordinal))
            {
                upgrades.HasMultiBarrel = true;
                offer.StackCurrent = 1;
            }
            else if (string.Equals(offer.Key, "ChainArc", StringComparison.Ordinal))
            {
                upgrades.HasChainArc = true;
                offer.StackCurrent = 1;
            }

            if (IsRunAttached)
            {
                _runExpedition.ApplyActiveSectorAndBuffs(_runPlayer, _runWorld);
            }
        }

        private void RebuildOffers(ulong seed)
        {
            _offers.Clear();
            var rng = new DeterministicRng(seed == 0 ? 0x51A7B00BUL : seed);
            var upgrades = ActiveUpgrades;

            // 1. Шесть веток прокачки по 5 уровней (не предлагаем уже максимальные 5/5)
            AddBranchOfferIfAvailable(upgrades, ShopUpgradeBranch.Hull, ShopItemRarity.Common, ShopIconKind.HullPlatingModule);
            AddBranchOfferIfAvailable(upgrades, ShopUpgradeBranch.Shield, ShopItemRarity.Rare, ShopIconKind.ShieldModule);
            AddBranchOfferIfAvailable(upgrades, ShopUpgradeBranch.Engines, ShopItemRarity.Common, ShopIconKind.ThrusterModule);
            AddBranchOfferIfAvailable(upgrades, ShopUpgradeBranch.FireRate, ShopItemRarity.Common, ShopIconKind.FireRateModule);
            AddBranchOfferIfAvailable(upgrades, ShopUpgradeBranch.Magnet, ShopItemRarity.Common, ShopIconKind.MagnetModule);
            AddBranchOfferIfAvailable(upgrades, ShopUpgradeBranch.Damage, ShopItemRarity.Rare, ShopIconKind.DamageModule);

            // 2. Разовый ремонт корпуса
            _offers.Add(new ShopOffer
            {
                Key = "HullRepair",
                Rarity = ShopItemRarity.Service,
                IconKind = ShopIconKind.HullRepairService,
                IsService = true,
                BasePrice = RunUpgradeState.GetShopItemPrice("repair_hull", 60, _balance),
                HullHealPercent = 35
            });

            // 3. Два уникальных модуля — появляются случайно, 0–2 витрины за заход
            var availableUniques = new List<ShopOffer>(2);
            if (!upgrades.HasMultiBarrel)
            {
                availableUniques.Add(new ShopOffer
                {
                    Key = "MultiBarrel",
                    Rarity = ShopItemRarity.Legendary,
                    IconKind = ShopIconKind.MultiBarrelModule,
                    IsService = false,
                    StackCurrent = 0,
                    StackMax = 1,
                    BasePrice = RunUpgradeState.GetShopItemPrice("module_multibarrel", 230, _balance)
                });
            }
            if (!upgrades.HasChainArc)
            {
                availableUniques.Add(new ShopOffer
                {
                    Key = "ChainArc",
                    Rarity = ShopItemRarity.Rare,
                    IconKind = ShopIconKind.ChainArcModule,
                    IsService = false,
                    StackCurrent = 0,
                    StackMax = 1,
                    BasePrice = RunUpgradeState.GetShopItemPrice("module_chainarc", 145, _balance)
                });
            }

            if (availableUniques.Count > 0)
            {
                if (availableUniques.Count > 1 && rng.Next(2) == 1)
                {
                    var tmp = availableUniques[0];
                    availableUniques[0] = availableUniques[1];
                    availableUniques[1] = tmp;
                }

                int takeCount = rng.Next(availableUniques.Count + 1);
                for (int i = 0; i < takeCount; i++)
                {
                    _offers.Add(availableUniques[i]);
                }
            }

            // 4. Плоская перемешанная лента при каждом заходе
            for (int i = _offers.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                var tmp = _offers[i];
                _offers[i] = _offers[j];
                _offers[j] = tmp;
            }

            int discountSlot = _offers.Count > 0 ? rng.Next(_offers.Count) : -1;
            for (int i = 0; i < _offers.Count; i++)
            {
                _offers[i].SlotIndex = i;
                _offers[i].DiscountPercent = i == discountSlot ? 30 : 0;
            }
        }

        private void AddBranchOfferIfAvailable(
            RunUpgradeState upgrades,
            ShopUpgradeBranch branch,
            ShopItemRarity rarity,
            ShopIconKind icon)
        {
            if (!upgrades.CanUpgrade(branch))
            {
                return;
            }

            int level = upgrades.GetLevel(branch);
            _offers.Add(new ShopOffer
            {
                Key = RunUpgradeState.GetOfferKey(branch),
                Rarity = rarity,
                IconKind = icon,
                IsService = false,
                StackCurrent = level,
                StackMax = RunUpgradeState.MaxLevel,
                BasePrice = upgrades.GetUpgradePrice(branch, _balance),
                IsSold = false
            });
        }
    }
}
