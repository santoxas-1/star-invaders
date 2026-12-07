using System;
using Xamarin.Essentials;

namespace SpaceInvaders.Services
{
    // Идентификаторы всех звуков и музыкальных треков игры для калибровки в меню разработчика
    public enum GameSoundId
    {
        MusicMenu = 0,
        MusicShop = 1,
        MusicBattle = 2,
        UiTap = 3,
        UiSelect = 4,
        UiBlocked = 5,
        ShopOpen = 6,
        ShopBuy = 7,
        ShopDenied = 8,
        PlayerShot = 9,
        EnemyHit = 10,
        EnemyExplosion = 11,
        LootToken = 12,
        MusicMap = 13
    }

    // Отклонения громкости (в дБ от текущего стандарта) и индивидуальное отключение каждого звука.
    // Настройки сохраняются в Preferences, но действуют только при включённом режиме разработчика.
    public static class DevSoundSettings
    {
        public const int SoundCount = 14;
        public const double MinDb = -24.0;
        public const double MaxDb = 12.0;
        public const double DefaultDb = 0.0;
        public const double StepDb = 0.5;

        // Базовая громкость коротких звуков в SoundPool (0.6 ≈ -4.44 дБ от потолка 1.0)
        public const float ClickBaseVolume = 0.6f;

        // Усиленный в файле (-0.1 dBFS) чёткий клик: на 0.507 даёт ровно +4.4 дБ к прежней громкости
        // и оставляет +5.9 дБ запаса до потолка SoundPool 1.0
        public const float UiTapBaseVolume = 0.507f;

        // Стартовая громкость выстрела игрока: 50% убавлено на -2.0 дБ (~39.7%, запас +8.0 дБ)
        public const float PlayerShotBaseVolume = 0.397f;
        // Стартовая громкость остальных боевых эффектов (попадание, взрыв, жетон): 50% (+6.0 дБ запаса)
        public const float CombatSfxBaseVolume = 0.5f;

        // Порог усиления короткого звука в дБ, при котором SoundPool упирается в потолок 1.0
        public static readonly double ClickPlayerCeilingDb = 20.0 * Math.Log10(1.0 / ClickBaseVolume);

        private const string KeyPrefix = "debug.sound.";
        private const string MigrationV07012Key = "debug.sound.migration_v07012_done";
        private const string MigrationV07014Key = "debug.sound.migration_v07014_done";

        private static readonly object SyncRoot = new object();
        private static readonly double[] CachedDb = new double[SoundCount];
        private static readonly bool[] CachedEnabled = new bool[SoundCount];
        private static readonly bool[] LoadedDb = new bool[SoundCount];
        private static readonly bool[] LoadedEnabled = new bool[SoundCount];
        private static bool _migrated;

        public static double GetOffsetDb(GameSoundId id)
        {
            EnsureDefaultsMigrated();
            int idx = (int)id;
            if (idx < 0 || idx >= SoundCount) return DefaultDb;

            lock (SyncRoot)
            {
                if (LoadedDb[idx])
                {
                    return CachedDb[idx];
                }
            }

            double loaded = DefaultDb;
            try
            {
                loaded = Preferences.Get(DbKey(id), DefaultDb);
            }
            catch (Exception)
            {
                // В тестовом хосте net8.0 используется кэш в памяти
            }

            double normalized = NormalizeDb(loaded);
            lock (SyncRoot)
            {
                if (!LoadedDb[idx])
                {
                    CachedDb[idx] = normalized;
                    LoadedDb[idx] = true;
                }
                return CachedDb[idx];
            }
        }

        public static void SetOffsetDb(GameSoundId id, double offsetDb)
        {
            EnsureDefaultsMigrated();
            int idx = (int)id;
            if (idx < 0 || idx >= SoundCount) return;

            double normalized = NormalizeDb(offsetDb);
            lock (SyncRoot)
            {
                CachedDb[idx] = normalized;
                LoadedDb[idx] = true;
            }

            try
            {
                Preferences.Set(DbKey(id), normalized);
            }
            catch (Exception)
            {
                // В тестовом хосте net8.0 значение остаётся в памяти процесса
            }
        }

        public static bool GetEnabled(GameSoundId id)
        {
            EnsureDefaultsMigrated();
            int idx = (int)id;
            if (idx < 0 || idx >= SoundCount) return true;

            lock (SyncRoot)
            {
                if (LoadedEnabled[idx])
                {
                    return CachedEnabled[idx];
                }
            }

            bool loaded = true;
            try
            {
                loaded = Preferences.Get(EnabledKey(id), true);
            }
            catch (Exception)
            {
                // В тестовом хосте net8.0 используется кэш в памяти
            }

            lock (SyncRoot)
            {
                if (!LoadedEnabled[idx])
                {
                    CachedEnabled[idx] = loaded;
                    LoadedEnabled[idx] = true;
                }
                return CachedEnabled[idx];
            }
        }

        public static void SetEnabled(GameSoundId id, bool enabled)
        {
            EnsureDefaultsMigrated();
            int idx = (int)id;
            if (idx < 0 || idx >= SoundCount) return;

            lock (SyncRoot)
            {
                CachedEnabled[idx] = enabled;
                LoadedEnabled[idx] = true;
            }

            try
            {
                Preferences.Set(EnabledKey(id), enabled);
            }
            catch (Exception)
            {
                // В тестовом хосте net8.0 значение остаётся в памяти процесса
            }
        }

        public static void ResetAll()
        {
            for (int i = 0; i < SoundCount; i++)
            {
                var id = (GameSoundId)i;
                SetOffsetDb(id, DefaultDb);
                SetEnabled(id, true);
            }
        }

        // Сброс кэша в памяти (для модульных тестов)
        public static void ResetCache()
        {
            lock (SyncRoot)
            {
                for (int i = 0; i < SoundCount; i++)
                {
                    CachedDb[i] = DefaultDb;
                    CachedEnabled[i] = true;
                    LoadedDb[i] = false;
                    LoadedEnabled[i] = false;
                }
            }
        }

        public static bool IsMusic(GameSoundId id)
        {
            return id == GameSoundId.MusicMenu ||
                   id == GameSoundId.MusicMap ||
                   id == GameSoundId.MusicShop ||
                   id == GameSoundId.MusicBattle;
        }

        public static GameSoundId FromClickSoundKind(ClickSoundKind kind)
        {
            switch (kind)
            {
                case ClickSoundKind.Select: return GameSoundId.UiSelect;
                case ClickSoundKind.Blocked: return GameSoundId.UiBlocked;
                case ClickSoundKind.ShopOpen: return GameSoundId.ShopOpen;
                case ClickSoundKind.ShopBuy: return GameSoundId.ShopBuy;
                case ClickSoundKind.ShopDenied: return GameSoundId.ShopDenied;
                default: return GameSoundId.UiTap;
            }
        }

        public static ClickSoundKind ToClickSoundKind(GameSoundId id)
        {
            switch (id)
            {
                case GameSoundId.UiSelect: return ClickSoundKind.Select;
                case GameSoundId.UiBlocked: return ClickSoundKind.Blocked;
                case GameSoundId.ShopOpen: return ClickSoundKind.ShopOpen;
                case GameSoundId.ShopBuy: return ClickSoundKind.ShopBuy;
                case GameSoundId.ShopDenied: return ClickSoundKind.ShopDenied;
                default: return ClickSoundKind.Tap;
            }
        }

        public static bool TryFromMusicTrackKind(MusicTrackKind track, out GameSoundId id)
        {
            switch (track)
            {
                case MusicTrackKind.Menu:
                    id = GameSoundId.MusicMenu;
                    return true;
                case MusicTrackKind.Map:
                    id = GameSoundId.MusicMap;
                    return true;
                case MusicTrackKind.Shop:
                    id = GameSoundId.MusicShop;
                    return true;
                case MusicTrackKind.Battle:
                    id = GameSoundId.MusicBattle;
                    return true;
                default:
                    id = GameSoundId.MusicMenu;
                    return false;
            }
        }

        public static double NormalizeDb(double db)
        {
            if (double.IsNaN(db) || double.IsInfinity(db))
            {
                return DefaultDb;
            }

            double clamped = db < MinDb ? MinDb : (db > MaxDb ? MaxDb : db);
            double rounded = Math.Round(clamped, 1, MidpointRounding.AwayFromZero);
            return Math.Abs(rounded) < 0.05 ? 0.0 : rounded;
        }

        public static double SnapToStep(double db)
        {
            double normalized = NormalizeDb(db);
            double snapped = Math.Round(normalized / StepDb, MidpointRounding.AwayFromZero) * StepDb;
            return NormalizeDb(snapped);
        }

        public static double DbToLinear(double db)
        {
            return Math.Pow(10.0, db / 20.0);
        }

        // Итоговый линейный множитель громкости для указанного звука с учётом DebugSettings.Enabled
        public static float GetEffectiveGainMultiplier(GameSoundId id)
        {
            if (!DebugSettings.Enabled)
            {
                return 1f;
            }

            if (!GetEnabled(id))
            {
                return 0f;
            }

            return (float)DbToLinear(GetOffsetDb(id));
        }

        public static bool IsClickSoundMuted(ClickSoundKind kind)
        {
            return DebugSettings.Enabled && !GetEnabled(FromClickSoundKind(kind));
        }

        public static bool IsPlayerShotMuted() => IsSoundMuted(GameSoundId.PlayerShot);

        public static bool IsSoundMuted(GameSoundId id)
        {
            return DebugSettings.Enabled && !GetEnabled(id);
        }

        public static float GetBaseVolume(GameSoundId id)
        {
            switch (id)
            {
                case GameSoundId.UiTap: return UiTapBaseVolume;
                case GameSoundId.PlayerShot: return PlayerShotBaseVolume;
                case GameSoundId.EnemyHit:
                case GameSoundId.EnemyExplosion:
                case GameSoundId.LootToken:
                    return CombatSfxBaseVolume;
                default: return ClickBaseVolume;
            }
        }

        public static double GetPlayerCeilingDb(GameSoundId id)
        {
            if (IsMusic(id))
            {
                return MaxDb;
            }

            return 20.0 * Math.Log10(1.0 / GetBaseVolume(id));
        }

        public static bool IsClickAbovePlayerCeiling(GameSoundId id)
        {
            if (IsMusic(id) || !DebugSettings.Enabled || !GetEnabled(id))
            {
                return false;
            }

            return GetOffsetDb(id) > GetPlayerCeilingDb(id) + 0.05;
        }

        // Итоговая громкость для коротких звуков (клики, магазин и боевые эффекты) в SoundPool (0.0..1.0)
        public static float GetEffectiveSfxVolume(GameSoundId id, float multiplier = 1f)
        {
            float baseVol = GetBaseVolume(id) * Math.Max(0f, multiplier);
            if (!DebugSettings.Enabled)
            {
                return Clamp01(baseVol);
            }

            if (!GetEnabled(id))
            {
                return 0f;
            }

            float linear = (float)DbToLinear(GetOffsetDb(id));
            return Clamp01(baseVol * linear);
        }

        // Итоговая громкость для SoundPool (0.0..1.0)
        public static float GetEffectiveClickVolume(ClickSoundKind kind, float packMultiplier = 1f)
        {
            return GetEffectiveSfxVolume(FromClickSoundKind(kind), packMultiplier);
        }

        // Итоговая громкость выстрела игрока в SoundPool (0.0..1.0)
        public static float GetEffectivePlayerShotVolume()
        {
            return GetEffectiveSfxVolume(GameSoundId.PlayerShot);
        }

        // Итоговый коэффициент громкости музыкального трека (может быть > 1.0 при усилении в дБ в режиме разработчика)
        public static float GetEffectiveMusicTrackGain(MusicTrackKind track, int volumePercent)
        {
            float baseGain = MusicSettings.GainFromPercent(volumePercent);
            switch (track)
            {
                case MusicTrackKind.Menu:
                    baseGain *= MusicSettings.MenuGainMultiplier;
                    break;
                case MusicTrackKind.Map:
                    baseGain *= MusicSettings.MapGainMultiplier;
                    break;
                case MusicTrackKind.Shop:
                    baseGain *= MusicSettings.ShopGainMultiplier;
                    break;
                case MusicTrackKind.Battle:
                    baseGain *= MusicSettings.BattleGainMultiplier;
                    break;
            }

            if (!DebugSettings.Enabled)
            {
                return Clamp01(baseGain);
            }

            if (!TryFromMusicTrackKind(track, out GameSoundId id))
            {
                return Clamp01(baseGain);
            }

            if (!GetEnabled(id))
            {
                return 0f;
            }

            float total = baseGain * (float)DbToLinear(GetOffsetDb(id));
            return total < 0f ? 0f : total;
        }

        private static float Clamp01(float value)
        {
            if (value <= 0f) return 0f;
            if (value >= 1f) return 1f;
            return value;
        }

        private static string DbKey(GameSoundId id) => KeyPrefix + KeySuffix(id) + ".db";
        private static string EnabledKey(GameSoundId id) => KeyPrefix + KeySuffix(id) + ".enabled";

        private static string KeySuffix(GameSoundId id)
        {
            switch (id)
            {
                case GameSoundId.MusicMenu: return "music_menu";
                case GameSoundId.MusicMap: return "music_map";
                case GameSoundId.MusicShop: return "music_shop";
                case GameSoundId.MusicBattle: return "music_battle";
                case GameSoundId.UiTap: return "ui_tap";
                case GameSoundId.UiSelect: return "ui_select";
                case GameSoundId.UiBlocked: return "ui_blocked";
                case GameSoundId.ShopOpen: return "shop_open";
                case GameSoundId.ShopBuy: return "shop_buy";
                case GameSoundId.ShopDenied: return "shop_denied";
                case GameSoundId.PlayerShot: return "player_shot";
                case GameSoundId.EnemyHit: return "enemy_hit";
                case GameSoundId.EnemyExplosion: return "enemy_explosion";
                case GameSoundId.LootToken: return "loot_token";
                default: return "unknown";
            }
        }

        // Одноразовый сброс старых поправок для музыки боя (-2.0 дБ) и кнопки (+4.4 дБ),
        // чтобы прежние калибровки из меню разработчика не сложились с новыми стандартами в коде.
        private static void EnsureDefaultsMigrated()
        {
            lock (SyncRoot)
            {
                if (_migrated)
                {
                    return;
                }
                _migrated = true;
            }

            try
            {
                if (!Preferences.Get(MigrationV07012Key, false))
                {
                    Preferences.Set(DbKey(GameSoundId.MusicBattle), DefaultDb);
                    Preferences.Set(EnabledKey(GameSoundId.MusicBattle), true);
                    Preferences.Set(DbKey(GameSoundId.UiTap), DefaultDb);
                    Preferences.Set(EnabledKey(GameSoundId.UiTap), true);
                    Preferences.Set(MigrationV07012Key, true);
                }

                if (!Preferences.Get(MigrationV07014Key, false))
                {
                    Preferences.Set(DbKey(GameSoundId.MusicMenu), DefaultDb);
                    Preferences.Set(EnabledKey(GameSoundId.MusicMenu), true);
                    Preferences.Set(DbKey(GameSoundId.PlayerShot), DefaultDb);
                    Preferences.Set(EnabledKey(GameSoundId.PlayerShot), true);
                    Preferences.Set(MigrationV07014Key, true);
                }
            }
            catch (Exception)
            {
                // В тестовом хосте net8.0 хранилище Preferences недоступно
            }
        }
    }
}
