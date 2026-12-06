using System;
using System.Collections.Generic;
using System.Globalization;
using SpaceInvaders.Services;

namespace SpaceInvaders.Models
{
    // Шесть веток прокачки корабля в магазине станций (уровни 1..5, живут до конца забега)
    public enum ShopUpgradeBranch
    {
        Hull = 0,
        Shield = 1,
        Engines = 2,
        FireRate = 3,
        Magnet = 4,
        Damage = 5
    }

    // Прогрессия шести веток прокачки и уникальных модулей текущего забега
    public sealed class RunUpgradeState
    {
        public const int BranchCount = 6;
        public const int MinLevel = 1;
        public const int MaxLevel = 5;

        private static readonly double[] DefaultHullLevels = { 100, 120, 140, 165, 200 };
        private static readonly double[] DefaultShieldLevels = { 50, 65, 80, 100, 125 };
        private static readonly double[] DefaultShieldRegenRates = { 30, 35, 42, 50, 60 };
        private static readonly double[] DefaultEngineMultipliers = { 1.00, 1.10, 1.20, 1.30, 1.45 };
        private static readonly double[] DefaultFireRateCooldowns = { 0.40, 0.36, 0.32, 0.28, 0.24 };
        private static readonly double[] DefaultMagnetRadii = { 0, 60, 120, 180, 260 };
        private static readonly double[] DefaultDamageLevels = { 10, 12, 15, 18, 22 };
        private static readonly int[] DefaultPrices = { 100, 200, 400, 800, 1600 };

        private readonly int[] _levels = new int[BranchCount];

        public bool HasMultiBarrel { get; set; }
        public bool HasChainArc { get; set; }

        public RunUpgradeState()
        {
            Reset();
        }

        public void Reset()
        {
            for (int i = 0; i < BranchCount; i++)
            {
                _levels[i] = MinLevel;
            }
            HasMultiBarrel = false;
            HasChainArc = false;
        }

        public int GetLevel(ShopUpgradeBranch branch)
        {
            int idx = (int)branch;
            if (idx < 0 || idx >= BranchCount) return MinLevel;
            return ClampLevel(_levels[idx]);
        }

        public void SetLevel(ShopUpgradeBranch branch, int level)
        {
            int idx = (int)branch;
            if (idx < 0 || idx >= BranchCount) return;
            _levels[idx] = ClampLevel(level);
        }

        public bool CanUpgrade(ShopUpgradeBranch branch) => GetLevel(branch) < MaxLevel;

        public bool TryUpgrade(ShopUpgradeBranch branch)
        {
            int idx = (int)branch;
            if (idx < 0 || idx >= BranchCount || _levels[idx] >= MaxLevel)
            {
                return false;
            }

            _levels[idx]++;
            return true;
        }

        public int[] ExportLevels()
        {
            var copy = new int[BranchCount];
            Array.Copy(_levels, copy, BranchCount);
            return copy;
        }

        public void Restore(int[] levels, bool hasMultiBarrel, bool hasChainArc)
        {
            Reset();
            if (levels != null)
            {
                int count = Math.Min(BranchCount, levels.Length);
                for (int i = 0; i < count; i++)
                {
                    _levels[i] = ClampLevel(levels[i]);
                }
            }
            HasMultiBarrel = hasMultiBarrel;
            HasChainArc = hasChainArc;
        }

        public int GetUpgradePrice(ShopUpgradeBranch branch, IBalanceService balance = null)
        {
            int current = GetLevel(branch);
            int priceIdx = Math.Max(0, current - 1);
            var cfg = FindUpgradeBalance(GetJsonId(branch), balance);
            if (cfg?.Prices != null && cfg.Prices.Count > 0)
            {
                int clampedIdx = Math.Min(priceIdx, cfg.Prices.Count - 1);
                if (cfg.Prices[clampedIdx] > 0)
                {
                    return cfg.Prices[clampedIdx];
                }
            }

            return DefaultPrices[Math.Min(priceIdx, DefaultPrices.Length - 1)];
        }

        public double GetHullBonusFlat(IBalanceService balance = null)
        {
            int lvl = GetLevel(ShopUpgradeBranch.Hull);
            return GetBranchNumericValue("hull", lvl, DefaultHullLevels, balance)
                 - GetBranchNumericValue("hull", 1, DefaultHullLevels, balance);
        }

        public double GetHullGainForNextLevel(IBalanceService balance = null)
        {
            int lvl = GetLevel(ShopUpgradeBranch.Hull);
            if (lvl >= MaxLevel) return 0;
            return GetBranchNumericValue("hull", lvl + 1, DefaultHullLevels, balance)
                 - GetBranchNumericValue("hull", lvl, DefaultHullLevels, balance);
        }

        public double GetShieldBonusFlat(IBalanceService balance = null)
        {
            int lvl = GetLevel(ShopUpgradeBranch.Shield);
            return GetBranchNumericValue("shield", lvl, DefaultShieldLevels, balance)
                 - GetBranchNumericValue("shield", 1, DefaultShieldLevels, balance);
        }

        public double GetShieldGainForNextLevel(IBalanceService balance = null)
        {
            int lvl = GetLevel(ShopUpgradeBranch.Shield);
            if (lvl >= MaxLevel) return 0;
            return GetBranchNumericValue("shield", lvl + 1, DefaultShieldLevels, balance)
                 - GetBranchNumericValue("shield", lvl, DefaultShieldLevels, balance);
        }

        public double GetShieldRegenRate()
        {
            int lvl = GetLevel(ShopUpgradeBranch.Shield);
            return DefaultShieldRegenRates[lvl - 1];
        }

        public double GetSpeedMultiplier(IBalanceService balance = null)
        {
            int lvl = GetLevel(ShopUpgradeBranch.Engines);
            double pct = GetBranchNumericValue("engines", lvl, new[] { 100.0, 110.0, 120.0, 130.0, 145.0 }, balance);
            if (pct > 5.0) pct /= 100.0;
            return pct > 0.1 ? pct : DefaultEngineMultipliers[lvl - 1];
        }

        public double GetFireRateMultiplier(IBalanceService balance = null)
        {
            int lvl = GetLevel(ShopUpgradeBranch.FireRate);
            double baseCd = GetBranchNumericValue("fire_rate", 1, DefaultFireRateCooldowns, balance);
            double curCd = GetBranchNumericValue("fire_rate", lvl, DefaultFireRateCooldowns, balance);
            if (baseCd <= 0.01 || curCd <= 0.01) return 1.0;
            return baseCd / curCd;
        }

        public double GetMagnetRadiusPx(IBalanceService balance = null)
        {
            int lvl = GetLevel(ShopUpgradeBranch.Magnet);
            return Math.Max(0.0, GetBranchNumericValue("magnet", lvl, DefaultMagnetRadii, balance));
        }

        public double GetDamageMultiplier(IBalanceService balance = null)
        {
            int lvl = GetLevel(ShopUpgradeBranch.Damage);
            double baseDmg = GetBranchNumericValue("damage", 1, DefaultDamageLevels, balance);
            double curDmg = GetBranchNumericValue("damage", lvl, DefaultDamageLevels, balance);
            if (baseDmg <= 0.01 || curDmg <= 0.01) return 1.0;
            return curDmg / baseDmg;
        }

        public static int GetShopItemPrice(string itemId, int fallbackPrice, IBalanceService balance = null)
        {
            var items = (balance ?? BalanceService.Current)?.Config?.Economy?.PlannedShopItems;
            if (items != null)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    if (items[i] != null && string.Equals(items[i].Id, itemId, StringComparison.OrdinalIgnoreCase) && items[i].Price > 0)
                    {
                        return items[i].Price;
                    }
                }
            }
            return fallbackPrice;
        }

        public static bool TryGetBranchByOfferKey(string offerKey, out ShopUpgradeBranch branch)
        {
            switch (offerKey)
            {
                case "HullPlating": branch = ShopUpgradeBranch.Hull; return true;
                case "ShieldCapacitor": branch = ShopUpgradeBranch.Shield; return true;
                case "Thruster": branch = ShopUpgradeBranch.Engines; return true;
                case "FireRate": branch = ShopUpgradeBranch.FireRate; return true;
                case "TokenMagnet": branch = ShopUpgradeBranch.Magnet; return true;
                case "WeaponDamage": branch = ShopUpgradeBranch.Damage; return true;
                default: branch = ShopUpgradeBranch.Hull; return false;
            }
        }

        public static string GetOfferKey(ShopUpgradeBranch branch)
        {
            switch (branch)
            {
                case ShopUpgradeBranch.Hull: return "HullPlating";
                case ShopUpgradeBranch.Shield: return "ShieldCapacitor";
                case ShopUpgradeBranch.Engines: return "Thruster";
                case ShopUpgradeBranch.FireRate: return "FireRate";
                case ShopUpgradeBranch.Magnet: return "TokenMagnet";
                case ShopUpgradeBranch.Damage: return "WeaponDamage";
                default: return "HullPlating";
            }
        }

        private static string GetJsonId(ShopUpgradeBranch branch)
        {
            switch (branch)
            {
                case ShopUpgradeBranch.Hull: return "hull";
                case ShopUpgradeBranch.Shield: return "shield";
                case ShopUpgradeBranch.Engines: return "engines";
                case ShopUpgradeBranch.FireRate: return "fire_rate";
                case ShopUpgradeBranch.Magnet: return "magnet";
                case ShopUpgradeBranch.Damage: return "damage";
                default: return "hull";
            }
        }

        private static PlannedUpgradeBalance FindUpgradeBalance(string id, IBalanceService balance)
        {
            var list = (balance ?? BalanceService.Current)?.Config?.Economy?.PlannedUpgrades;
            if (list == null) return null;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && string.Equals(list[i].Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    return list[i];
                }
            }
            return null;
        }

        private static double GetBranchNumericValue(string id, int level, double[] fallback, IBalanceService balance)
        {
            int idx = ClampLevel(level) - 1;
            var cfg = FindUpgradeBalance(id, balance);
            if (cfg?.Levels != null && idx < cfg.Levels.Count)
            {
                string raw = (cfg.Levels[idx] ?? string.Empty).Replace("%", string.Empty).Trim();
                if (double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed))
                {
                    return parsed;
                }
            }
            return fallback[Math.Min(idx, fallback.Length - 1)];
        }

        private static int ClampLevel(int level)
        {
            if (level < MinLevel) return MinLevel;
            if (level > MaxLevel) return MaxLevel;
            return level;
        }
    }
}
