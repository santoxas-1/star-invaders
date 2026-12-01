using System.ComponentModel;
using Xamarin.Forms;

namespace SpaceInvaders.Services
{
    // Менеджер ресурсов локализации с поддержкой динамического обновления XAML-привязок
    public class LocalizationResourceManager : INotifyPropertyChanged
    {
        public static LocalizationResourceManager Instance { get; } = new LocalizationResourceManager();

        public event PropertyChangedEventHandler PropertyChanged;

        private ILocalizationService _localizationService;

        public ILocalizationService Service
        {
            get
            {
                if (_localizationService == null)
                {
                    var resolved = App.GetService<ILocalizationService>() ?? new LocalizationService();
                    Service = resolved;
                }
                return _localizationService;
            }
            set
            {
                if (_localizationService != null)
                {
                    _localizationService.LanguageChanged -= OnLanguageChanged;
                }
                _localizationService = value;
                if (_localizationService != null)
                {
                    _localizationService.LanguageChanged += OnLanguageChanged;
                }
                InvalidateAll();
            }
        }

        public LocalizationResourceManager()
        {
        }

        public void Initialize(ILocalizationService service)
        {
            Service = service;
        }

        // Индексатор для получения локализованных строк в XAML: {Binding [Key], Source={x:Static loc:LocalizationResourceManager.Instance}}
        public string this[string text]
        {
            get
            {
                if (string.IsNullOrEmpty(text))
                {
                    return string.Empty;
                }
                return Service?.GetString(text) ?? text;
            }
        }

        // Локализованное изображение баннера
        public ImageSource BannerImage => Service?.GetBannerImage();

        private void OnLanguageChanged(string lang)
        {
            InvalidateAll();
        }

        // Уведомление интерфейса о смене всех привязанных строк
        public void InvalidateAll()
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(BannerImage)));
        }
    }
}