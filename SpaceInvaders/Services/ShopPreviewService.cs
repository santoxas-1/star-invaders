using System;
using System.Collections.Generic;
using SpaceInvaders.Models;

namespace SpaceInvaders.Services
{
    // Состояние тестовой витрины магазина для вкладки «Магазин» в Меню разработчика и экрана предпросмотра
    public interface IShopPreviewService
    {
        int Tokens { get; }
        int Hull { get; }
        int MaxHull { get; }
        int MaxShield { get; }
        int SelectedSlotIndex { get; }
        ShopMerchantMood LastMood { get; }
        string LastQuoteItemKey { get; }
        int LastMissingTokens { get; }
        IReadOnlyList<ShopOffer> Offers { get; }
        int SoldCount { get; }

        event Action StateChanged;

        void AddTokens(int amount);
        void ResetTestStand();
        void SelectOffer(int slotIndex);
        void ClearSelection();
        ShopPurchaseOutcome TryBuySelected();
    }

    public sealed class ShopPreviewService : IShopPreviewService
    {
        public const int DefaultInitialTokens = 250;
        public const int DefaultInitialHull = 65;
        public const int DefaultInitialMaxHull = 100;
        public const int DefaultInitialMaxShield = 100;
        public const int OfferCount = 5;

        private sealed class ModuleTemplate
        {
            public string Key { get; }
            public ShopItemRarity Rarity { get; }
            public ShopIconKind Icon { get; }
            public int InitialStack { get; }
            public int MaxStack { get; }
            public int BasePrice { get; }

            public ModuleTemplate(
                string key,
                ShopItemRarity rarity,
                ShopIconKind icon,
                int initialStack,
                int maxStack,
                int basePrice)
            {
                Key = key;
                Rarity = rarity;
                Icon = icon;
                InitialStack = initialStack;
                MaxStack = maxStack;
                BasePrice = basePrice;
            }
        }

        private static readonly ModuleTemplate[] CommonModules =
        {
            new ModuleTemplate("FireRate", ShopItemRarity.Common, ShopIconKind.FireRateModule, 1, 4, 80),
            new ModuleTemplate("HullPlating", ShopItemRarity.Common, ShopIconKind.HullPlatingModule, 0, 4, 85),
            new ModuleTemplate("Thruster", ShopItemRarity.Common, ShopIconKind.ThrusterModule, 1, 4, 75)
        };

        private static readonly ModuleTemplate[] RareModules =
        {
            new ModuleTemplate("ShieldCapacitor", ShopItemRarity.Rare, ShopIconKind.ShieldModule, 1, 4, 120),
            new ModuleTemplate("WeaponDamage", ShopItemRarity.Rare, ShopIconKind.DamageModule, 0, 4, 130),
            new ModuleTemplate("ChainArc", ShopItemRarity.Rare, ShopIconKind.ChainArcModule, 0, 4, 145)
        };

        private static readonly ModuleTemplate[] LegendaryModules =
        {
            new ModuleTemplate("MultiBarrel", ShopItemRarity.Legendary, ShopIconKind.MultiBarrelModule, 0, 4, 230)
        };

        private readonly List<ShopOffer> _offers = new List<ShopOffer>(OfferCount);
        private int _generation;

        public int Tokens { get; private set; }
        public int Hull { get; private set; }
        public int MaxHull { get; private set; }
        public int MaxShield { get; private set; }
        public int SelectedSlotIndex { get; private set; }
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

        public ShopPreviewService()
        {
            ResetTestStand();
        }

        public void AddTokens(int amount)
        {
            if (amount <= 0) return;
            Tokens = Math.Min(99999, Tokens + amount);
            LastMissingTokens = 0;
            if (LastMood == ShopMerchantMood.NotEnoughTokens)
            {
                LastMood = ShopMerchantMood.Greeting;
            }
            StateChanged?.Invoke();
        }

        public void ResetTestStand()
        {
            _generation++;
            Tokens = DefaultInitialTokens;
            Hull = DefaultInitialHull;
            MaxHull = DefaultInitialMaxHull;
            MaxShield = DefaultInitialMaxShield;
            SelectedSlotIndex = -1;
            LastMood = ShopMerchantMood.Greeting;
            LastQuoteItemKey = string.Empty;
            LastMissingTokens = 0;

            RebuildOffers();
            StateChanged?.Invoke();
        }

        public void SelectOffer(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _offers.Count) return;

            var offer = _offers[slotIndex];
            LastQuoteItemKey = offer.Key;

            if (offer.IsSold)
            {
                SelectedSlotIndex = -1;
                LastMood = ShopMerchantMood.AlreadySold;
                LastMissingTokens = 0;
                StateChanged?.Invoke();
                return;
            }

            SelectedSlotIndex = slotIndex;
            if (offer.HullHealPercent > 0 && Hull >= MaxHull)
            {
                LastMood = ShopMerchantMood.HullFull;
                LastMissingTokens = 0;
            }
            else if (Tokens < offer.FinalPrice)
            {
                LastMood = ShopMerchantMood.NotEnoughTokens;
                LastMissingTokens = offer.FinalPrice - Tokens;
            }
            else
            {
                LastMood = ShopMerchantMood.Inspecting;
                LastMissingTokens = 0;
            }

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
            if (SelectedSlotIndex < 0 || SelectedSlotIndex >= _offers.Count)
            {
                return ShopPurchaseOutcome.InvalidSelection;
            }

            var offer = _offers[SelectedSlotIndex];
            LastQuoteItemKey = offer.Key;

            if (offer.IsSold)
            {
                LastMood = ShopMerchantMood.AlreadySold;
                LastMissingTokens = 0;
                StateChanged?.Invoke();
                return ShopPurchaseOutcome.AlreadySold;
            }

            if (offer.HullHealPercent > 0 && Hull >= MaxHull)
            {
                LastMood = ShopMerchantMood.HullFull;
                LastMissingTokens = 0;
                StateChanged?.Invoke();
                return ShopPurchaseOutcome.HullFull;
            }

            int price = offer.FinalPrice;
            if (Tokens < price)
            {
                LastMood = ShopMerchantMood.NotEnoughTokens;
                LastMissingTokens = price - Tokens;
                StateChanged?.Invoke();
                return ShopPurchaseOutcome.NotEnoughTokens;
            }

            Tokens -= price;
            offer.IsSold = true;
            LastMissingTokens = 0;

            if (!offer.IsService && offer.StackCurrent < offer.StackMax)
            {
                offer.StackCurrent++;
            }

            if (offer.Key == "HullPlating")
            {
                MaxHull += 25;
                Hull = Math.Min(MaxHull, Hull + 25);
            }
            else if (offer.Key == "ShieldCapacitor")
            {
                MaxShield += 20;
            }

            if (offer.HullHealPercent > 0)
            {
                int heal = Math.Max(1, (int)Math.Round(MaxHull * offer.HullHealPercent / 100.0));
                Hull = Math.Min(MaxHull, Hull + heal);
            }

            LastMood = SoldCount >= _offers.Count
                ? ShopMerchantMood.AllSold
                : ShopMerchantMood.Purchased;

            StateChanged?.Invoke();
            return ShopPurchaseOutcome.Success;
        }

        private void RebuildOffers()
        {
            _offers.Clear();
            var rng = new DeterministicRng((ulong)(0x51A7B00BUL + (ulong)_generation * 7919UL));

            // Гарантируем разнообразие редкостей: 2 разных обычных + 1 редкий + 1 легендарный + 1 услуга ремонта
            int commonIdx1 = rng.Next(CommonModules.Length);
            int commonIdx2 = (commonIdx1 + 1 + rng.Next(CommonModules.Length - 1)) % CommonModules.Length;
            int rareIdx = rng.Next(RareModules.Length);
            int legIdx = rng.Next(LegendaryModules.Length);

            var picked = new List<ModuleTemplate>(4)
            {
                CommonModules[commonIdx1],
                RareModules[rareIdx],
                CommonModules[commonIdx2],
                LegendaryModules[legIdx]
            };

            // В каждом новом сбросе скидка -30% достаётся случайному из доступных слотов
            int discountSlot = rng.Next(OfferCount);

            for (int i = 0; i < picked.Count; i++)
            {
                var tmpl = picked[i];
                _offers.Add(new ShopOffer
                {
                    SlotIndex = i,
                    Key = tmpl.Key,
                    Rarity = tmpl.Rarity,
                    IconKind = tmpl.Icon,
                    IsService = false,
                    StackCurrent = tmpl.InitialStack,
                    StackMax = tmpl.MaxStack,
                    BasePrice = tmpl.BasePrice,
                    DiscountPercent = i == discountSlot ? 30 : 0,
                    IsSold = false
                });
            }

            _offers.Add(new ShopOffer
            {
                SlotIndex = 4,
                Key = "HullRepair",
                Rarity = ShopItemRarity.Service,
                IconKind = ShopIconKind.HullRepairService,
                IsService = true,
                BasePrice = 60,
                DiscountPercent = discountSlot == 4 ? 30 : 0,
                HullHealPercent = 35
            });
        }
    }
}
