using System;
using Xamarin.Essentials;

namespace SpaceInvaders.Services
{
    // Настройка «Звук нажатий»: включена по умолчанию и запоминается между запусками
    public static class ClickSoundSettings
    {
        // Ключ в Preferences; менять нельзя без миграции сохранённых настроек
        public const string EnabledPreferenceKey = "ui.click_sounds_enabled";

        private static readonly object SyncRoot = new object();
        private static bool? _enabled;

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

        // Сброс кэша нужен тестам: в одном процессе несколько проверок меняют настройку
        public static void ResetCache()
        {
            lock (SyncRoot)
            {
                _enabled = null;
            }
        }
    }
}
