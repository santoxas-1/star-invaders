using System;
using Xamarin.Essentials;
using Xamarin.Forms;

namespace SpaceInvaders.Services
{
    // Сервис управления темами оформления приложения
    public class ThemeService : IThemeService
    {
        private const string ThemeKey = "theme.mode";
        private const string ScheduleKey = "theme.schedule.enabled";
        private const string DarkFromKey = "theme.schedule.darkFrom";
        private const string DarkToKey = "theme.schedule.darkTo";

        public event Action<string> ThemeChanged;

        public string CurrentTheme => Preferences.Get(ThemeKey, "dark");

        public bool IsScheduleEnabled
        {
            get => Preferences.Get(ScheduleKey, false);
            set
            {
                Preferences.Set(ScheduleKey, value);
                if (value)
                {
                    ApplySchedule();
                }
            }
        }

        public TimeSpan DarkTimeFrom
        {
            get
            {
                string s = Preferences.Get(DarkFromKey, "20:00");
                return TimeSpan.TryParse(s, out var ts) ? ts : new TimeSpan(20, 0, 0);
            }
            set => Preferences.Set(DarkFromKey, value.ToString(@"hh\:mm"));
        }

        public TimeSpan DarkTimeTo
        {
            get
            {
                string s = Preferences.Get(DarkToKey, "08:00");
                return TimeSpan.TryParse(s, out var ts) ? ts : new TimeSpan(8, 0, 0);
            }
            set => Preferences.Set(DarkToKey, value.ToString(@"hh\:mm"));
        }

        public ThemeService()
        {
            // Применение сохранённой темы при старте
            ApplySavedTheme();

            // Запуск таймера проверки расписания раз в минуту
            Device.StartTimer(TimeSpan.FromMinutes(1), () =>
            {
                if (IsScheduleEnabled)
                {
                    ApplySchedule();
                }
                return true;
            });
        }

        // Применение темы из Preferences
        private void ApplySavedTheme()
        {
            if (IsScheduleEnabled)
            {
                ApplySchedule();
            }
            else
            {
                ApplyTheme(CurrentTheme);
            }
        }

        // Установка темы пользователем
        public void SetTheme(string theme)
        {
            Preferences.Set(ThemeKey, theme);
            ApplyTheme(theme);
            ThemeChanged?.Invoke(theme);
        }

        // Применение расписания светлой/тёмной темы
        public void ApplySchedule()
        {
            TimeSpan now = DateTime.Now.TimeOfDay;
            bool isDark = IsInDarkRange(now, DarkTimeFrom, DarkTimeTo);
            string targetTheme = isDark ? "dark" : "light";

            ApplyTheme(targetTheme);
            ThemeChanged?.Invoke(targetTheme);
        }

        // Проверка попадания времени в ночной интервал (с учётом перехода через полночь)
        private bool IsInDarkRange(TimeSpan now, TimeSpan from, TimeSpan to)
        {
            if (from <= to)
            {
                return now >= from && now < to;
            }
            return now >= from || now < to;
        }

        // Непосредственное переключение UserAppTheme в Xamarin.Forms
        private void ApplyTheme(string theme)
        {
            if (Application.Current == null)
            {
                return;
            }

            Device.BeginInvokeOnMainThread(() =>
            {
                switch (theme.ToLowerInvariant())
                {
                    case "light":
                        Application.Current.UserAppTheme = OSAppTheme.Light;
                        break;
                    case "system":
                        Application.Current.UserAppTheme = OSAppTheme.Unspecified;
                        break;
                    case "dark":
                    default:
                        Application.Current.UserAppTheme = OSAppTheme.Dark;
                        break;
                }
            });
        }
    }
}