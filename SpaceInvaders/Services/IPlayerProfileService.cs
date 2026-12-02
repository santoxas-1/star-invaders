using System;
using Xamarin.Essentials;

namespace SpaceInvaders.Services
{
    // Профиль игрока для онлайн-рекордов (устойчивый ID устройства, позывной и очередь офлайн-отправки)
    public interface IPlayerProfileService
    {
        string PlayerIdentifier { get; }
        string PlayerCallsign { get; }
        bool HasCallsign { get; }
        int CallsignChangesCount { get; }
        bool CanChangeCallsign { get; }
        int LastSyncedBestScore { get; }
        int PendingSyncScore { get; }
        int PendingSyncWave { get; }

        void SetCallsign(string callsign);
        void ForceSetCallsign(string callsign);
        void ResetCallsignChanges();
        void QueueScoreForSync(int score, int wave);
        void MarkScoreSynced(int score);
    }

    public sealed class PlayerProfileService : IPlayerProfileService
    {
        private const string PlayerIdKey = "online.player_id";
        private const string CallsignKey = "online.player_callsign";
        private const string CallsignChangesKey = "online.callsign_changes_count";
        private const string LastSyncedBestKey = "online.last_synced_best";
        private const string PendingScoreKey = "online.pending_score";
        private const string PendingWaveKey = "online.pending_wave";

        public const int MaxCallsignLength = 16;
        public const int MaxCallsignChanges = 1;

        private string _fallbackPlayerId;
        private string _fallbackCallsign = string.Empty;
        private int _fallbackCallsignChanges;
        private int _fallbackLastSyncedBest;
        private int _fallbackPendingScore;
        private int _fallbackPendingWave = 1;

        public string PlayerIdentifier
        {
            get
            {
                string id = SafeGetString(PlayerIdKey, _fallbackPlayerId);
                if (string.IsNullOrWhiteSpace(id))
                {
                    id = Guid.NewGuid().ToString("N");
                    _fallbackPlayerId = id;
                    SafeSetString(PlayerIdKey, id);
                }
                else
                {
                    _fallbackPlayerId = id;
                }
                return id;
            }
        }

        public string PlayerCallsign => SafeGetString(CallsignKey, _fallbackCallsign) ?? string.Empty;

        public bool HasCallsign => !string.IsNullOrWhiteSpace(PlayerCallsign);

        public int CallsignChangesCount => Math.Max(0, SafeGetInt(CallsignChangesKey, _fallbackCallsignChanges));

        public bool CanChangeCallsign => !HasCallsign || CallsignChangesCount < MaxCallsignChanges;

        public int LastSyncedBestScore => SafeGetInt(LastSyncedBestKey, _fallbackLastSyncedBest);
        public int PendingSyncScore => SafeGetInt(PendingScoreKey, _fallbackPendingScore);
        public int PendingSyncWave => Math.Max(1, SafeGetInt(PendingWaveKey, _fallbackPendingWave));

        public void SetCallsign(string callsign)
        {
            string normalized = NormalizeCallsign(callsign);
            if (string.IsNullOrEmpty(normalized))
            {
                return;
            }

            string current = PlayerCallsign;
            bool hadCallsign = !string.IsNullOrWhiteSpace(current);

            if (hadCallsign && !string.Equals(current, normalized, StringComparison.OrdinalIgnoreCase))
            {
                // Смена позывного на другой разрешена только ограниченное число раз
                if (!CanChangeCallsign)
                {
                    return;
                }

                int nextChanges = CallsignChangesCount + 1;
                _fallbackCallsignChanges = nextChanges;
                SafeSetInt(CallsignChangesKey, nextChanges);
            }

            _fallbackCallsign = normalized;
            SafeSetString(CallsignKey, normalized);
        }

        // Принудительная смена позывного из меню разработчика (без учёта лимита)
        public void ForceSetCallsign(string callsign)
        {
            string normalized = NormalizeCallsign(callsign);
            if (string.IsNullOrEmpty(normalized))
            {
                return;
            }

            _fallbackCallsign = normalized;
            SafeSetString(CallsignKey, normalized);
        }

        // Сброс счётчика смен позывного для отладки
        public void ResetCallsignChanges()
        {
            _fallbackCallsignChanges = 0;
            SafeSetInt(CallsignChangesKey, 0);
        }

        public void QueueScoreForSync(int score, int wave)
        {
            if (score <= 0) return;

            int clampedWave = Math.Max(1, wave);
            if (score > LastSyncedBestScore && score >= PendingSyncScore)
            {
                _fallbackPendingScore = score;
                _fallbackPendingWave = clampedWave;
                SafeSetInt(PendingScoreKey, score);
                SafeSetInt(PendingWaveKey, clampedWave);
            }
        }

        public void MarkScoreSynced(int score)
        {
            if (score > LastSyncedBestScore)
            {
                _fallbackLastSyncedBest = score;
                SafeSetInt(LastSyncedBestKey, score);
            }

            if (score >= PendingSyncScore)
            {
                _fallbackPendingScore = 0;
                _fallbackPendingWave = 1;
                SafeSetInt(PendingScoreKey, 0);
                SafeSetInt(PendingWaveKey, 1);
            }
        }

        public static string NormalizeCallsign(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return string.Empty;
            }

            string trimmed = raw.Trim();
            return trimmed.Length > MaxCallsignLength
                ? trimmed.Substring(0, MaxCallsignLength)
                : trimmed;
        }

        private static string SafeGetString(string key, string fallback)
        {
            try
            {
                return Preferences.Get(key, fallback);
            }
            catch
            {
                return fallback;
            }
        }

        private static void SafeSetString(string key, string value)
        {
            try
            {
                Preferences.Set(key, value);
            }
            catch
            {
                // Тестовое окружение net8.0 без реализации Preferences
            }
        }

        private static int SafeGetInt(string key, int fallback)
        {
            try
            {
                return Preferences.Get(key, fallback);
            }
            catch
            {
                return fallback;
            }
        }

        private static void SafeSetInt(string key, int value)
        {
            try
            {
                Preferences.Set(key, value);
            }
            catch
            {
                // Тестовое окружение net8.0 без реализации Preferences
            }
        }
    }
}
