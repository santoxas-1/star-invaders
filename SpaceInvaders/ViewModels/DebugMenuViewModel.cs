using System;
using System.Collections.Generic;
using System.Windows.Input;
using SpaceInvaders.Models;
using SpaceInvaders.Services;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Карточка раздела на главном экране меню разработчика
    public class DebugCategoryItem
    {
        public string Title { get; set; }
        public string Note { get; set; }
        public ICommand Command { get; set; }
    }

    // Модель представления главного экрана меню разработчика (выбор категории отладки и канала обновлений)
    public class DebugMenuViewModel : BaseViewModel
    {
        private readonly ILocalizationService _localization;
        private readonly IThemeService _themeService;

        public bool IsDebugEnabled => DebugSettings.Enabled;
        public bool IsDebugDisabled => !DebugSettings.Enabled;

        public bool IsStableChannel => DebugSettings.UpdateChannel == UpdateChannel.Stable;
        public bool IsDeveloperChannel => DebugSettings.UpdateChannel == UpdateChannel.Developer;

        public SettingsViewModel.PillVisual StableChannelPill =>
            SettingsViewModel.PillVisual.Build(IsStableChannel, _themeService);

        public SettingsViewModel.PillVisual DeveloperChannelPill =>
            SettingsViewModel.PillVisual.Build(IsDeveloperChannel, _themeService);

        public string UpdateChannelNote => IsDeveloperChannel
            ? Loc("Debug_UpdateChannelDevNote", "Получать все сборки из GitHub Releases, включая подрелизы 0.60x и 0.70x")
            : Loc("Debug_UpdateChannelStableNote", "Получать только крупные стабильные вехи (v0.7, v0.8, v0.9, v1.0)");

        public List<DebugCategoryItem> Categories { get; private set; } = new List<DebugCategoryItem>();

        public ICommand BackCommand { get; }
        public ICommand OpenTutorialCommand { get; }
        public ICommand SelectUpdateChannelCommand { get; }

        public event Action RequestBack;
        public event Action RequestOpenTutorial;

        public DebugMenuViewModel() : this(
            App.GetService<ILocalizationService>(),
            App.GetService<IThemeService>())
        {
        }

        public DebugMenuViewModel(ILocalizationService localization, IThemeService themeService = null)
        {
            _localization = localization;
            _themeService = themeService;
            if (_localization != null)
            {
                _localization.LanguageChanged += OnLanguageChanged;
            }
            if (_themeService != null)
            {
                _themeService.ThemeChanged += OnThemeChanged;
            }

            BackCommand = new Command(() => RequestBack?.Invoke());
            OpenTutorialCommand = new Command(() => RequestOpenTutorial?.Invoke());
            SelectUpdateChannelCommand = new Command<string>(SelectUpdateChannel);

            RebuildCategories();
        }

        public void Unsubscribe()
        {
            if (_localization != null)
            {
                _localization.LanguageChanged -= OnLanguageChanged;
            }
            if (_themeService != null)
            {
                _themeService.ThemeChanged -= OnThemeChanged;
            }
        }

        // Обновляет видимость списка и локализованные подписи при возврате на экран
        public void RefreshDebugState()
        {
            RebuildCategories();
            OnPropertyChanged(nameof(IsDebugEnabled));
            OnPropertyChanged(nameof(IsDebugDisabled));
            NotifyChannelChanged();
        }

        private void SelectUpdateChannel(string channelKey)
        {
            var next = string.Equals(channelKey, "dev", StringComparison.OrdinalIgnoreCase)
                ? UpdateChannel.Developer
                : UpdateChannel.Stable;

            DebugSettings.UpdateChannel = next;
            NotifyChannelChanged();
        }

        private void OnLanguageChanged(string _)
        {
            RebuildCategories();
            NotifyChannelChanged();
        }

        private void OnThemeChanged(string _)
        {
            OnPropertyChanged(nameof(StableChannelPill));
            OnPropertyChanged(nameof(DeveloperChannelPill));
        }

        private void NotifyChannelChanged()
        {
            OnPropertyChanged(nameof(IsStableChannel));
            OnPropertyChanged(nameof(IsDeveloperChannel));
            OnPropertyChanged(nameof(StableChannelPill));
            OnPropertyChanged(nameof(DeveloperChannelPill));
            OnPropertyChanged(nameof(UpdateChannelNote));
        }

        private void RebuildCategories()
        {
            Title = Loc("Debug_Title", "Меню разработчика");
            Categories = new List<DebugCategoryItem>
            {
                new DebugCategoryItem
                {
                    Title = Loc("Debug_CatTutorialTitle", "Обучение"),
                    Note = Loc("Debug_CatTutorialNote", "Слайды сюжета, шаги 1–3, босс, финал и сброс"),
                    Command = OpenTutorialCommand
                }
            };
            OnPropertyChanged(nameof(Categories));
        }

        private string Loc(string key, string fallback)
        {
            string value = _localization?.GetString(key);
            return string.IsNullOrEmpty(value) ? fallback : value;
        }
    }
}
