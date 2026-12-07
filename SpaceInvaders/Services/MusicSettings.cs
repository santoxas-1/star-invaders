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

        // Ступенька ползунка: каждое движение на 5 % даёт слышимый шаг громкости
        public const int SliderStepPercent = 5;

        // Кривизна «музыкальной» шкалы: 50 % остаётся −6 дБ, ниже падает быстро,
        // выше — зеркально подбирается к максимуму
        public const double GainCurveExponent = 2.5;

        // Громкость музыки по проценту: слух воспринимает не амплитуду, а дБ,
        // поэтому линейный ползунок казался почти незаметным
        public static float GainFromPercent(int volumePercent)
        {
            int clamped = Clamp(volumePercent);
            if (clamped <= MinVolumePercent)
            {
                return 0f;
            }

            if (clamped >= MaxVolumePercent)
            {
                return 1f;
            }

            const double anchor = DefaultVolumePercent;
            double gain;
            if (clamped <= anchor)
            {
                gain = 0.5 * Math.Pow(clamped / anchor, GainCurveExponent);
            }
            else
            {
                double distance = (MaxVolumePercent - clamped) / (MaxVolumePercent - anchor);
                gain = 1.0 - 0.5 * Math.Pow(distance, GainCurveExponent);
            }

            if (gain < 0.0) return 0f;
            if (gain > 1.0) return 1f;
            return (float)gain;
        }

        // Музыка главного меню убавлена на −1.0 дБ по умолчанию (×0,891)
        public const float MenuGainMultiplier = 0.891f;

        // Музыка карты секторов звучит на одном уровне с музыкой главного меню (×0,891)
        public const float MapGainMultiplier = 0.891f;

        // Магазин звучит громче меню на 20 %: торговая тема должна пробиваться через звуки боя
        public const float ShopGainMultiplier = 1.2f;

        // Боевая музыка звучит громче меню на ~13 % (×1,42 убавлено на −2.0 дБ по итогам прослушивания в бою)
        public const float BattleGainMultiplier = 1.128f;

        // Громкость темы главного меню: ползунок ×0,891 (−1.0 дБ)
        public static float MenuGainFromPercent(int volumePercent)
        {
            return ScaledGainFromPercent(volumePercent, MenuGainMultiplier);
        }

        // Громкость темы карты секторов: ползунок ×0,891 (на уровне меню)
        public static float MapGainFromPercent(int volumePercent)
        {
            return ScaledGainFromPercent(volumePercent, MapGainMultiplier);
        }

        // Громкость темы магазина: громкость меню по слайдеру ×1,2 с упором в предел AudioTrack
        public static float ShopGainFromPercent(int volumePercent)
        {
            return ScaledGainFromPercent(volumePercent, ShopGainMultiplier);
        }

        // Громкость боевой темы: громкость меню по слайдеру ×1,128 с упором в предел AudioTrack
        public static float BattleGainFromPercent(int volumePercent)
        {
            return ScaledGainFromPercent(volumePercent, BattleGainMultiplier);
        }

        private static float ScaledGainFromPercent(int volumePercent, float multiplier)
        {
            float gain = GainFromPercent(volumePercent) * multiplier;
            return gain > 1f ? 1f : gain;
        }

        // Прижимает громкость к ближайшей ступеньке ползунка
        public static int SnapToStep(int volumePercent)
        {
            int clamped = Clamp(volumePercent);
            int snapped = (int)Math.Round(clamped / (double)SliderStepPercent, MidpointRounding.AwayFromZero) * SliderStepPercent;
            return Clamp(snapped);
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
