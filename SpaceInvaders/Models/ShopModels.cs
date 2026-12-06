using System;

namespace SpaceInvaders.Models
{
    // Категория редкости или услуги на полке космического магазина
    public enum ShopItemRarity
    {
        Common = 0,
        Rare = 1,
        Legendary = 2,
        Service = 3
    }

    // Векторные иконки для витрины магазина, валюты и эмблемы орбитального торговца
    public enum ShopIconKind
    {
        MerchantEmblem = 0,
        EnergyToken = 1,
        FireRateModule = 2,
        DamageModule = 3,
        ShieldModule = 4,
        ThrusterModule = 5,
        HullPlatingModule = 6,
        ChainArcModule = 7,
        MultiBarrelModule = 8,
        HullRepairService = 9,
        LevelArrow = 10,
        Lock = 11,
        CloseCross = 12,
        MagnetModule = 13
    }

    // Настроение независимого торговца для живой реплики в шапке и шторке магазина
    public enum ShopMerchantMood
    {
        Greeting = 0,
        Inspecting = 1,
        Purchased = 2,
        NotEnoughTokens = 3,
        AlreadySold = 4,
        AllSold = 5,
        HullFull = 6
    }

    public enum ShopPurchaseOutcome
    {
        Success = 0,
        AlreadySold = 1,
        NotEnoughTokens = 2,
        InvalidSelection = 3,
        HullFull = 4
    }

    // Товар или услуга в одной строке витрины магазина
    public sealed class ShopOffer
    {
        public int SlotIndex { get; set; }
        public string Key { get; set; }
        public ShopItemRarity Rarity { get; set; }
        public ShopIconKind IconKind { get; set; }
        public bool IsService { get; set; }
        public int StackCurrent { get; set; }
        public int StackMax { get; set; }
        public int BasePrice { get; set; }
        public int DiscountPercent { get; set; }
        public bool IsSold { get; set; }
        public int HullHealPercent { get; set; }

        public bool HasDiscount => DiscountPercent > 0;

        public int FinalPrice => DiscountPercent > 0
            ? Math.Max(1, (int)Math.Round(BasePrice * (100 - DiscountPercent) / 100.0))
            : BasePrice;
    }
}
