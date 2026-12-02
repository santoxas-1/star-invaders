using System;

namespace SpaceInvaders.Services
{
    // Детерминированный ГПСЧ на базе SplitMix64 для воспроизводимых волн, сидов и тестов
    public sealed class DeterministicRng
    {
        public ulong Seed { get; private set; }
        public ulong State { get; private set; }

        public DeterministicRng(ulong seed)
        {
            Seed = seed;
            State = seed;
        }

        public DeterministicRng(ulong seed, ulong state)
        {
            Seed = seed;
            State = state;
        }

        public static ulong CreateDefaultSeed()
        {
            ulong ticks = (ulong)DateTime.UtcNow.Ticks;
            ulong env = (ulong)(uint)Environment.TickCount;
            return ticks ^ (env << 32) ^ 0xA0761D6478BD642FUL;
        }

        public void Reset(ulong seed)
        {
            Seed = seed;
            State = seed;
        }

        public void RestoreState(ulong seed, ulong state)
        {
            Seed = seed;
            State = state;
        }

        public ulong NextUInt64()
        {
            State += 0x9E3779B97F4A7C15UL;
            ulong z = State;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        public int Next(int maxExclusive)
        {
            if (maxExclusive < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExclusive));
            }
            if (maxExclusive <= 1)
            {
                return 0;
            }

            ulong range = (ulong)maxExclusive;
            ulong threshold = (0UL - range) % range;
            ulong raw;
            do
            {
                raw = NextUInt64();
            } while (raw < threshold);

            return (int)(raw % range);
        }

        public int Next(int minInclusive, int maxExclusive)
        {
            if (minInclusive > maxExclusive)
            {
                throw new ArgumentOutOfRangeException(nameof(minInclusive));
            }
            if (minInclusive == maxExclusive)
            {
                return minInclusive;
            }

            long span = (long)maxExclusive - minInclusive;
            if (span <= int.MaxValue)
            {
                return minInclusive + Next((int)span);
            }

            ulong range = (ulong)span;
            ulong threshold = (0UL - range) % range;
            ulong raw;
            do
            {
                raw = NextUInt64();
            } while (raw < threshold);

            return (int)((long)minInclusive + (long)(raw % range));
        }

        public double NextDouble()
        {
            return (NextUInt64() >> 11) * (1.0 / (1UL << 53));
        }

        public DeterministicRng DeriveChild(ulong salt)
        {
            ulong x = Seed ^ (State + 0x9E3779B97F4A7C15UL) ^ salt;
            x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9UL;
            x = (x ^ (x >> 27)) * 0x94D049BB133111EBUL;
            return new DeterministicRng(x ^ (x >> 31));
        }
    }
}
