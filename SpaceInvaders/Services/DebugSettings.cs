using Xamarin.Essentials;

namespace SpaceInvaders.Services
{
    // Скрытый режим разработчика, переживает перезапуск приложения
    public static class DebugSettings
    {
        private const string Key = "debug.enabled";

        public static bool Enabled
        {
            get { return Preferences.Get(Key, false); }
            set { Preferences.Set(Key, value); }
        }
    }
}
