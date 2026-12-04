using System;
using System.Globalization;
using Xamarin.Essentials;

namespace SpaceInvaders.Services
{
    // Громкость фоновой музыки меню: хранение в Preferences и разбор ввода из дебаг-меню
    public static class MusicSettings
    {
        public const int MinVolumePercent = 0;
        public const int MaxVolumePercent = 100;
        public const int DefaultVolumePercent = 50;
        public const string VolumePreferenceKey = "audio.menu_music_volume_percent";

        // Ползунок в «Настройках» линейный: 0–100 совпадает с процентом громкости
        public const double SliderMaximum = 100d;

        private static readonly object Gate = new object();
        private static bool _loaded;
        private static int _cachedPercent = DefaultVolumePercent;

        public static int VolumePercent
        {
            get
            {
                EnsureLoaded();
                lock (Gate)
                {
                    return _cachedPercent;
                }
            }

            set
            {
                EnsureLoaded();
                int clamped = Clamp(value);
                lock (Gate)
                {
                    _cachedPercent = clamped;
                }

                try
                {
                    Preferences.Set(VolumePreferenceKey, clamped);
                }
                catch (Exception)
                {
                    // В тестовом хосте хранилище платформы недоступно — значение живёт только в памяти
                }
            }
        }

        public static int Clamp(int percent)
        {
            if (percent < MinVolumePercent) return MinVolumePercent;
            if (percent > MaxVolumePercent) return MaxVolumePercent;
            return percent;
        }

        // Позиция ползунка по громкости музыки: шкала линейная, 50 % -> 50
        public static double ToSliderValue(int volumePercent)
        {
            return Clamp(volumePercent);
        }

        // Громкость музыки по позиции ползунка: 50 -> 50 %, 100 -> 100 %
        public static int FromSliderValue(double sliderValue)
        {
            if (double.IsNaN(sliderValue) || sliderValue <= MinVolumePercent)
            {
                return MinVolumePercent;
            }

            if (sliderValue >= MaxVolumePercent)
            {
                return MaxVolumePercent;
            }

            return Clamp((int)Math.Round(sliderValue, MidpointRounding.AwayFromZero));
        }

        // Принимает только целое число 0–100, чтобы опечатка не выключала музыку молча
        public static bool TryParsePercent(string raw, out int percent)
        {
            percent = DefaultVolumePercent;
            if (string.IsNullOrWhiteSpace(raw))
            {
                return false;
            }

            if (!int.TryParse(raw.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
            {
                return false;
            }

            if (parsed < MinVolumePercent || parsed > MaxVolumePercent)
            {
                return false;
            }

            percent = parsed;
            return true;
        }

        private static void EnsureLoaded()
        {
            lock (Gate)
            {
                if (_loaded)
                {
                    return;
                }

                _loaded = true;
                try
                {
                    _cachedPercent = Clamp(Preferences.Get(VolumePreferenceKey, DefaultVolumePercent));
                }
                catch (Exception)
                {
                    _cachedPercent = DefaultVolumePercent;
                }
            }
        }
    }
}
