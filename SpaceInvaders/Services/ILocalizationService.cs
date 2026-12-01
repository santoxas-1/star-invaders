using System;
using System.Globalization;
using Xamarin.Forms;

namespace SpaceInvaders.Services
{
    // Сервис локализации строк, дат, чисел и изображений
    public interface ILocalizationService
    {
        string CurrentLanguage { get; }
        CultureInfo CurrentCulture { get; }
        void SetLanguage(string languageCode);
        string GetString(string key);
        ImageSource GetBannerImage();
        event Action<string> LanguageChanged;
    }
}