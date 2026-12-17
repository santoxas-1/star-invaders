using System;

namespace SpaceInvaders.Services
{
    // Единый кошелёк жетонов текущего забега (сбрасывается при смерти и старте нового забега)
    public sealed class RunWallet
    {
        public const int MaxTokens = 99999;

        public int Tokens { get; private set; }
        public int TotalEarned { get; private set; }
        public int TotalSpent { get; private set; }

        public event Action Changed;

        public RunWallet(int initialTokens = 0)
        {
            Tokens = ClampTokens(initialTokens);
        }

        public void Add(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            Tokens = ClampTokens(Tokens + amount);
            TotalEarned = Math.Min(int.MaxValue - amount, TotalEarned) + amount;
            Changed?.Invoke();
        }

        public bool TrySpend(int amount)
        {
            if (amount < 0)
            {
                return false;
            }

            if (amount == 0)
            {
                return true;
            }

            if (Tokens < amount)
            {
                return false;
            }

            Tokens -= amount;
            TotalSpent = Math.Min(int.MaxValue - amount, TotalSpent) + amount;
            Changed?.Invoke();
            return true;
        }

        // Кража из кошелька не считается покупкой и не увеличивает «потрачено»
        public int StealTokens(int requestedAmount)
        {
            if (requestedAmount <= 0 || Tokens <= 0)
            {
                return 0;
            }

            int stolen = Math.Min(requestedAmount, Tokens);
            Tokens -= stolen;
            Changed?.Invoke();
            return stolen;
        }

        // Возврат украденного не считается новым заработком
        public void ReturnStolen(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            Tokens = ClampTokens(Tokens + amount);
            Changed?.Invoke();
        }

        public void ResetForNewRun(int initialTokens = 0)
        {
            Tokens = ClampTokens(initialTokens);
            TotalEarned = 0;
            TotalSpent = 0;
            Changed?.Invoke();
        }

        public void RestoreState(int tokens, int totalEarned, int totalSpent)
        {
            Tokens = ClampTokens(tokens);
            TotalEarned = Math.Max(0, totalEarned);
            TotalSpent = Math.Max(0, totalSpent);
            Changed?.Invoke();
        }

        private static int ClampTokens(int value)
        {
            if (value < 0) return 0;
            if (value > MaxTokens) return MaxTokens;
            return value;
        }
    }
}
