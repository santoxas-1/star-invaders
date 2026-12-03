using System;
using SpaceInvaders.Models;
using Xamarin.Essentials;

namespace SpaceInvaders.Services
{
    // Режим одноразового отладочного запуска бесконечного режима из меню разработчика
    public enum EndlessDebugMode
    {
        Wave = 0,
        OpenMap = 1,
        BossLayer = 2
    }

    // Параметры одноразового запуска выбранной волны, формации, карты секторов и seed из меню разработчика
    public sealed class EndlessDebugLaunchOptions
    {
        public EndlessDebugMode Mode { get; set; }
        public int WaveNumber { get; set; }
        public int TargetLayer { get; set; } = 1;
        public int LoopIndex { get; set; }
        public ulong Seed { get; set; }
        public WaveFormationType? ForcedFormation { get; set; }
    }

    // Скрытый режим разработчика и канал обновлений, переживают перезапуск приложения
    public static class DebugSettings
    {
        private const string EnabledKey = "debug.enabled";
        private const string UpdateChannelKey = "debug.update_channel";
        private const string GodModeKey = "debug.cheat.god_mode";
        private const string OneShotModeKey = "debug.cheat.one_shot";
        private const string FreeMapTeleportKey = "debug.cheat.free_map_teleport";
        private const string TutorialDevKey = "debug.cheat.tutorial";

        private static bool _fallbackEnabled;
        private static int _fallbackChannel;
        private static bool _fallbackGodMode;
        private static bool _fallbackOneShot;
        private static bool _fallbackFreeMapTeleport;
        private static bool _fallbackTutorialDev;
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

        // Бессмертие: урон по корпусу и щиту не проходит
        public static bool GodMode
        {
            get => ReadCheat(GodModeKey, _fallbackGodMode);
            set { _fallbackGodMode = value; WriteCheat(GodModeKey, value); }
        }

        // Ваншот-режим: урон пуль игрока умножается на 10
        public static bool OneShotMode
        {
            get => ReadCheat(OneShotModeKey, _fallbackOneShot);
            set { _fallbackOneShot = value; WriteCheat(OneShotModeKey, value); }
        }

        // Свободный телепорт по карте секторов без проверки стрелок
        public static bool FreeMapTeleport
        {
            get => ReadCheat(FreeMapTeleportKey, _fallbackFreeMapTeleport);
            set { _fallbackFreeMapTeleport = value; WriteCheat(FreeMapTeleportKey, value); }
        }

        // Применять настройки корабля и читы в обучении; по умолчанию выключено
        public static bool ApplyDevSettingsInTutorial
        {
            get => ReadCheat(TutorialDevKey, _fallbackTutorialDev);
            set { _fallbackTutorialDev = value; WriteCheat(TutorialDevKey, value); }
        }

        // Полный сброс читов; настройки корабля сбрасывает DevShipSettings.ResetAll
        public static void ResetCheats()
        {
            GodMode = false;
            OneShotMode = false;
            FreeMapTeleport = false;
            ApplyDevSettingsInTutorial = false;
        }

        private static bool ReadCheat(string key, bool fallback)
        {
            try { return Preferences.Get(key, fallback); }
            catch { return fallback; }
        }

        private static void WriteCheat(string key, bool value)
        {
            try { Preferences.Set(key, value); }
            catch { /* тестовое окружение без Preferences */ }
        }

        public static void SetPendingEndlessLaunch(int waveNumber, ulong seed, WaveFormationType? forcedFormation)
        {
            _pendingEndlessLaunch = new EndlessDebugLaunchOptions
            {
                Mode = EndlessDebugMode.Wave,
                WaveNumber = waveNumber > 0 ? waveNumber : 1,
                Seed = seed,
                ForcedFormation = forcedFormation
            };
        }

        public static void SetPendingSectorMapLaunch(EndlessDebugMode mode, int targetLayer, int loopIndex, ulong seed)
        {
            _pendingEndlessLaunch = new EndlessDebugLaunchOptions
            {
                Mode = mode,
                WaveNumber = 1,
                TargetLayer = Math.Max(1, targetLayer),
                LoopIndex = Math.Max(0, loopIndex),
                Seed = seed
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
