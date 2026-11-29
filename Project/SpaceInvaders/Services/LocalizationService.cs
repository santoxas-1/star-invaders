using System;
using System.Collections.Generic;
using System.Globalization;
using System.Resources;
using Xamarin.Essentials;
using Xamarin.Forms;

namespace SpaceInvaders.Services
{
    // Реализация сервиса локализации приложения
    public class LocalizationService : ILocalizationService
    {
        private const string LanguageKey = "language";
        private readonly ResourceManager _resourceManager;

        public event Action<string> LanguageChanged;

        public string CurrentLanguage => Preferences.Get(LanguageKey, "ru");

        public CultureInfo CurrentCulture => new CultureInfo(CurrentLanguage == "en" ? "en-US" : "ru-RU");

        public LocalizationService()
        {
            _resourceManager = new ResourceManager("SpaceInvaders.Resources.Strings.AppResources", typeof(LocalizationService).Assembly);
            
            // Применение сохранённого языка при старте
            ApplyLanguage(CurrentLanguage);
        }

        // Установка нового языка интерфейса ("ru" или "en")
        public void SetLanguage(string languageCode)
        {
            if (string.IsNullOrWhiteSpace(languageCode))
            {
                languageCode = "ru";
            }

            Preferences.Set(LanguageKey, languageCode);
            ApplyLanguage(languageCode);
            LanguageChanged?.Invoke(languageCode);
        }

        private void ApplyLanguage(string languageCode)
        {
            var culture = new CultureInfo(languageCode == "en" ? "en-US" : "ru-RU");
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;
        }

        // Получение локализованной строки по ключу
        public string GetString(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return string.Empty;
            }

            try
            {
                string value = _resourceManager.GetString(key, CurrentCulture);
                if (!string.IsNullOrEmpty(value))
                {
                    return value;
                }
            }
            catch
            {
                // Игнорируем ошибку чтения и возвращаем ключ
            }

            return key;
        }

        // Получение локализованного баннера для меню
        public ImageSource GetBannerImage()
        {
            string resName = CurrentLanguage == "en" 
                ? "SpaceInvaders.Resources.Images.banner_en.png" 
                : "SpaceInvaders.Resources.Images.banner_ru.png";

            return ImageSource.FromResource(resName, typeof(LocalizationService).Assembly);
        }
    }
}