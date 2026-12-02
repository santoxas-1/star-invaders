using System;
using SpaceInvaders.Models;
using Xamarin.Essentials;

namespace SpaceInvaders.Services
{
    // Параметры одноразового запуска выбранной волны, формации и seed из меню разработчика
    public sealed class EndlessDebugLaunchOptions
    {
        public int WaveNumber { get; set; }
        public ulong Seed { get; set; }
        public WaveFormationType? ForcedFormation { get; set; }
    }

    // Скрытый режим разработчика и канал обновлений, переживают перезапуск приложения
    public static class DebugSettings
    {
        private const string EnabledKey = "debug.enabled";
        private const string UpdateChannelKey = "debug.update_channel";

        private static bool _fallbackEnabled;
        private static int _fallbackChannel;
        private static EndlessDebugLaunchOptions _pendingEndlessLaunch;

        public static int ChannelRevision { get; private set; }

        public static bool Enabled
        {
            get
            {
                try
                {
                    return Preferences.Get(EnabledKey, _fallbackEnabled);
                }
                catch
                {
                    return _fallbackEnabled;
                }
            }
            set
            {
                bool previousEffective = EffectiveUpdateChannel == UpdateChannel.Developer;
                _fallbackEnabled = value;
                try
                {
                    Preferences.Set(EnabledKey, value);
                }
                catch
                {
                    // Игнорируем в тестовом окружении net8.0
                }

                if (previousEffective != (EffectiveUpdateChannel == UpdateChannel.Developer))
                {
                    ChannelRevision++;
                }
            }
        }

        // Выбранный в меню разработчика канал обновлений
        public static UpdateChannel UpdateChannel
        {
            get
            {
                int raw = _fallbackChannel;
                try
                {
                    raw = Preferences.Get(UpdateChannelKey, _fallbackChannel);
                }
                catch
                {
                    raw = _fallbackChannel;
                }

                return Enum.IsDefined(typeof(UpdateChannel), raw)
                    ? (UpdateChannel)raw
                    : UpdateChannel.Stable;
            }
            set
            {
                int raw = (int)value;
                if ((int)UpdateChannel == raw) return;

                _fallbackChannel = raw;
                try
                {
                    Preferences.Set(UpdateChannelKey, raw);
                }
                catch
                {
                    // Игнорируем в тестовом окружении net8.0
                }

                ChannelRevision++;
            }
        }

        // Обычный пользователь всегда получает только стабильные вехи; канал разработчика активен только при Enabled = true
        public static UpdateChannel EffectiveUpdateChannel =>
            Enabled ? UpdateChannel : UpdateChannel.Stable;

        public static void SetPendingEndlessLaunch(int waveNumber, ulong seed, WaveFormationType? forcedFormation)
        {
            _pendingEndlessLaunch = new EndlessDebugLaunchOptions
            {
                WaveNumber = waveNumber > 0 ? waveNumber : 1,
                Seed = seed,
                ForcedFormation = forcedFormation
            };
        }

        public static EndlessDebugLaunchOptions ConsumePendingEndlessLaunch()
        {
            var options = _pendingEndlessLaunch;
            _pendingEndlessLaunch = null;
            return options;
        }
    }
}
