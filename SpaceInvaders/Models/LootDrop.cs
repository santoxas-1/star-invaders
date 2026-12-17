using System;
using System.Collections.Generic;
using System.Globalization;
using SpaceInvaders.Models.Enemies;
using SpaceInvaders.Services;

namespace SpaceInvaders.Models
{
    // Три градации ценности выпадающих в бою жетонов
    public enum LootDropKind
    {
        Small = 0,
        Medium = 1,
        Large = 2
    }

    // Элемент плотного пула физических жетонов в бою (без аллокаций на кадр)
    public struct LootDropData
    {
        public float X;
        public float Y;
        public float VX;
        public float VY;
        public float Age;
        public float MaxAge;
        public int Value;
        public LootDropKind Kind;
        public bool Active;
    }

    // Короткая визуальная вспышка цепной молнии между двумя поражёнными целями
    public struct ChainArcEffect
    {
        public float X1;
        public float Y1;
        public float X2;
        public float Y2;
        public float Life;
        public float MaxLife;
    }

    // Правила выпадения жетонов и фиксированных наград, читаемые из Resources/Balance/*.json
    public sealed class LootDropTable
    {
        public readonly struct DropRule
        {
            public readonly LootDropKind Kind;
            public readonly double ChanceFraction;
            public readonly int MinAmount;
            public readonly int MaxAmount;

            public DropRule(LootDropKind kind, double chanceFraction, int minAmount, int maxAmount)
            {
                Kind = kind;
                ChanceFraction = chanceFraction < 0 ? 0 : (chanceFraction > 1 ? 1 : chanceFraction);
                MinAmount = Math.Max(1, minAmount);
                MaxAmount = Math.Max(MinAmount, maxAmount);
            }
        }

        private readonly IBalanceService _balance;

        public LootDropTable(IBalanceService balance = null)
        {
            _balance = balance ?? BalanceService.Current;
        }

        public DropRule GetScoutRule() => ResolveRule("token_small", LootDropKind.Small, 0.45, 5, 12);
        public DropRule GetMediumRule() => ResolveRule("token_medium", LootDropKind.Medium, 0.65, 15, 30);
        public DropRule GetSmallRockRule() => ResolveRule("token_rock", LootDropKind.Small, 0.20, 3, 6);
        public DropRule GetLargeRule() => ResolveRule("token_large", LootDropKind.Large, 0.0, 40, 80);

        public bool TryRollDrop(EnemyBase enemy, DeterministicRng rng, out LootDropKind kind, out int value)
        {
            kind = LootDropKind.Small;
            value = 0;

            if (enemy == null || enemy.Type == EnemyType.TutorialBoss)
            {
                return false;
            }

            DropRule rule;
            if (enemy is AsteroidEnemy asteroid)
            {
                rule = asteroid.Kind == AsteroidKind.Large ? GetMediumRule() : GetSmallRockRule();
            }
            else if (enemy.Type == EnemyType.Diver)
            {
                rule = GetMediumRule();
            }
            else if (enemy.Type == EnemyType.Scout)
            {
                rule = GetScoutRule();
            }
            else if (enemy.Type == EnemyType.HamsterHopper)
            {
                if (enemy is HamsterHopperEnemy hamster && hamster.IsSummoned)
                {
                    return false;
                }
                rule = GetScoutRule();
            }
            else
            {
                return false;
            }

            if (rule.ChanceFraction <= 0.0)
            {
                return false;
            }

            double roll = rng != null ? rng.NextDouble() : 0.0;
            if (roll >= rule.ChanceFraction)
            {
                return false;
            }

            kind = rule.Kind;
            value = RollRange(rng, rule.MinAmount, rule.MaxAmount);
            return value > 0;
        }

        public int RollPitySmallValue(DeterministicRng rng)
        {
            var rule = GetScoutRule();
            return RollRange(rng, rule.MinAmount, rule.MaxAmount);
        }

        public int GetWaveClearReward(int waveInSector)
        {
            var rewards = _balance?.Config?.Economy?.PlannedRewards;
            int baseTokens = rewards != null ? Math.Max(0, rewards.ArcadeWaveClearBaseCredits) : 40;
            int bonusPerWave = rewards != null ? Math.Max(0, rewards.ArcadeWaveBonusPerWave) : 15;
            int wave = Math.Max(1, waveInSector);
            return baseTokens + bonusPerWave * wave;
        }

        public int GetBossKillReward()
        {
            var rewards = _balance?.Config?.Economy?.PlannedRewards;
            return rewards != null ? Math.Max(0, rewards.BossKillCredits) : 250;
        }

        private DropRule ResolveRule(string id, LootDropKind kind, double fallbackChance, int fallbackMin, int fallbackMax)
        {
            List<PlannedDropBalance> list = _balance?.Config?.Waves?.PlannedDrops;
            if (list != null)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    var item = list[i];
                    if (item != null && string.Equals(item.Id, id, StringComparison.OrdinalIgnoreCase))
                    {
                        double chance = Math.Max(0.0, Math.Min(1.0, item.ChancePercent / 100.0));
                        ParseRange(item.Amount, fallbackMin, fallbackMax, out int min, out int max);
                        return new DropRule(kind, chance, min, max);
                    }
                }
            }

            return new DropRule(kind, fallbackChance, fallbackMin, fallbackMax);
        }

        private static void ParseRange(string raw, int fallbackMin, int fallbackMax, out int min, out int max)
        {
            min = fallbackMin;
            max = fallbackMax;
            if (string.IsNullOrWhiteSpace(raw))
            {
                return;
            }

            string trimmed = raw.Trim();
            int dashIdx = trimmed.IndexOf('-');
            if (dashIdx > 0 && dashIdx < trimmed.Length - 1)
            {
                if (int.TryParse(trimmed.Substring(0, dashIdx).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedMin) &&
                    int.TryParse(trimmed.Substring(dashIdx + 1).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedMax) &&
                    parsedMin > 0 && parsedMax >= parsedMin)
                {
                    min = parsedMin;
                    max = parsedMax;
                    return;
                }
            }

            if (int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out int single) && single > 0)
            {
                min = single;
                max = single;
            }
        }

        private static int RollRange(DeterministicRng rng, int min, int max)
        {
            if (max <= min) return min;
            return rng != null ? rng.Next(min, max + 1) : min;
        }
    }
}
