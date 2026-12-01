using System;
using Xamarin.Essentials;
using Xamarin.Forms;

namespace SpaceInvaders.Services
{
    // Сервис управления темами оформления приложения
    public class ThemeService : IThemeService
    {
        private const string ThemeKey = "theme.mode";

        public event Action<string> ThemeChanged;

        public string CurrentTheme => Preferences.Get(ThemeKey, "dark");

        public ThemeService()
        {
            ApplyTheme(CurrentTheme);
        }

        // Установка темы пользователем без перезапуска приложения
        public void SetTheme(string theme)
        {
            if (string.IsNullOrWhiteSpace(theme))
            {
                theme = "dark";
            }

            Preferences.Set(ThemeKey, theme);
            ApplyTheme(theme);
            ThemeChanged?.Invoke(theme);
        }

        // Непосредственное переключение UserAppTheme в Xamarin.Forms
        private static void ApplyTheme(string theme)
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
