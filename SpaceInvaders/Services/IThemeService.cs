using System;

namespace SpaceInvaders.Services
{
    // Сервис управления темами оформления (тёмная, светлая, системная)
    public interface IThemeService
    {
        // Текущий режим темы: "dark", "light", "system"
        string CurrentTheme { get; }

        // Установка темы оформления
        void SetTheme(string theme);

        // Событие смены темы для перерисовки страниц
        event Action<string> ThemeChanged;
    }
}
