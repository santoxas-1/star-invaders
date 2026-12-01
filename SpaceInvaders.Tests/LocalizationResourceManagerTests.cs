using System;
using System.Globalization;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SpaceInvaders.Services;
using Xamarin.Forms;

namespace SpaceInvaders.Tests
{
    [TestClass]
    public class LocalizationResourceManagerTests
    {
        private sealed class FakeLocalizationService : ILocalizationService
        {
            public event Action<string> LanguageChanged;

            public string CurrentLanguage { get; private set; } = "ru";
            public CultureInfo CurrentCulture => new CultureInfo(CurrentLanguage == "en" ? "en-US" : "ru-RU");

            public void SetLanguage(string languageCode)
            {
                CurrentLanguage = languageCode;
                LanguageChanged?.Invoke(languageCode);
            }

            public string GetString(string key) => $"{CurrentLanguage}:{key}";
            public ImageSource GetBannerImage() => null;
        }

        [TestMethod]
        public void Initialize_SubscribesToLanguageChanged_AndNotifiesBindings()
        {
            var manager = new LocalizationResourceManager();
            var fake = new FakeLocalizationService();
            int notifications = 0;

            manager.PropertyChanged += (s, e) =>
            {
                if (string.IsNullOrEmpty(e.PropertyName))
                {
                    notifications++;
                }
            };

            manager.Initialize(fake);
            Assert.AreEqual("ru:Menu_NewGame", manager["Menu_NewGame"]);
            Assert.AreEqual(1, notifications);

            fake.SetLanguage("en");
            Assert.AreEqual("en:Menu_NewGame", manager["Menu_NewGame"]);
            Assert.AreEqual(2, notifications);
        }
    }
}
