using System;
using Xamarin.Essentials;

namespace SpaceInvaders.Services
{
    // Настройка «Звук нажатий»: включена по умолчанию и запоминается между запусками
    public static class ClickSoundSettings
    {
        // Ключ в Preferences; менять нельзя без миграции сохранённых настроек
        public const string EnabledPreferenceKey = "ui.click_sounds_enabled";

        // Выбранный набор звука: id из манифеста или "classic" для встроенного
        public const string PackPreferenceKey = "ui.click_sounds_pack";

        private static readonly object SyncRoot = new object();
        private static bool? _enabled;
        private static string _packId;

        public static bool Enabled
        {
            get
            {
                lock (SyncRoot)
                {
                    if (_enabled.HasValue)
                    {
                        return _enabled.Value;
                    }
                }

                bool loaded = true;
                try
                {
                    loaded = Preferences.Get(EnabledPreferenceKey, true);
                }
                catch (Exception)
                {
                    // На платформах без Preferences (тестовый хост) остаётся значение по умолчанию
                }

                lock (SyncRoot)
                {
                    _enabled = loaded;
                }

                return loaded;
            }
            set
            {
                lock (SyncRoot)
                {
                    _enabled = value;
                }

                try
                {
                    Preferences.Set(EnabledPreferenceKey, value);
                }
                catch (Exception)
                {
                    // Сохранение недоступно — настройка продолжит жить в памяти до перезапуска
                }
            }
        }

        // Выбранный набор: по умолчанию встроенный, чтобы игра не зависела от сети
        public static string PackId
        {
            get
            {
                lock (SyncRoot)
                {
                    if (_packId != null)
                    {
                        return _packId;
                    }
                }

                string loaded = Models.ClickSoundPack.ClassicId;
                try
                {
                    string stored = Preferences.Get(PackPreferenceKey, Models.ClickSoundPack.ClassicId);
                    if (!string.IsNullOrWhiteSpace(stored))
                    {
                        loaded = stored;
                    }
                }
                catch (Exception)
                {
                    // На платформах без Preferences остаётся встроенный набор
                }

                lock (SyncRoot)
                {
                    _packId = loaded;
                }

                return loaded;
            }
            set
            {
                string normalized = string.IsNullOrWhiteSpace(value) ? Models.ClickSoundPack.ClassicId : value;
                lock (SyncRoot)
                {
                    _packId = normalized;
                }

                try
                {
                    Preferences.Set(PackPreferenceKey, normalized);
                }
                catch (Exception)
                {
                    // Сохранение недоступно — набор продолжит жить в памяти до перезапуска
                }
            }
        }

        // Сброс кэша нужен тестам: в одном процессе несколько проверок меняют настройку
        public static void ResetCache()
        {
            lock (SyncRoot)
            {
                _enabled = null;
                _packId = null;
            }
        }
    }
}
