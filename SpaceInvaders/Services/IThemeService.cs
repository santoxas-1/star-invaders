using System;

namespace SpaceInvaders.Services
{
    // Сервис управления темами оформления (тёмная, светлая, системная, расписание)
    public interface IThemeService
    {
        // Текущий режим темы: "dark", "light", "system"
        string CurrentTheme { get; }

        // Включено ли расписание автоматического переключения
        bool IsScheduleEnabled { get; set; }

        // Время начала действия тёмной темы (например, 20:00)
        TimeSpan DarkTimeFrom { get; set; }

        // Время окончания действия тёмной темы (например, 08:00)
        TimeSpan DarkTimeTo { get; set; }

        // Установка темы оформления
        void SetTheme(string theme);

        // Принудительное применение расписания
        void ApplySchedule();

        // Событие смены темы для перерисовки страниц
        event Action<string> ThemeChanged;
    }
}