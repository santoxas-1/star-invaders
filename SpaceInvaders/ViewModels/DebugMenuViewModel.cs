using System;
using System.Collections.Generic;
using System.Windows.Input;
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

    // Модель представления главного экрана меню разработчика (выбор категории отладки)
    public class DebugMenuViewModel : BaseViewModel
    {
        private readonly ILocalizationService _localization;

        public bool IsDebugEnabled => DebugSettings.Enabled;
        public bool IsDebugDisabled => !DebugSettings.Enabled;

        public List<DebugCategoryItem> Categories { get; private set; } = new List<DebugCategoryItem>();

        public ICommand BackCommand { get; }
        public ICommand OpenTutorialCommand { get; }

        public event Action RequestBack;
        public event Action RequestOpenTutorial;

        public DebugMenuViewModel() : this(App.GetService<ILocalizationService>())
        {
        }

        public DebugMenuViewModel(ILocalizationService localization)
        {
            _localization = localization;
            if (_localization != null)
            {
                _localization.LanguageChanged += OnLanguageChanged;
            }

            BackCommand = new Command(() => RequestBack?.Invoke());
            OpenTutorialCommand = new Command(() => RequestOpenTutorial?.Invoke());

            RebuildCategories();
        }

        public void Unsubscribe()
        {
            if (_localization != null)
            {
                _localization.LanguageChanged -= OnLanguageChanged;
            }
        }

        // Обновляет видимость списка и локализованные подписи при возврате на экран
        public void RefreshDebugState()
        {
            RebuildCategories();
            OnPropertyChanged(nameof(IsDebugEnabled));
            OnPropertyChanged(nameof(IsDebugDisabled));
        }

        private void OnLanguageChanged(string _)
        {
            RebuildCategories();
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
