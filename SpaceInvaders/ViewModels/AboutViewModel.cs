using System;
using System.Collections.ObjectModel;
using System.Windows.Input;
using SpaceInvaders.Models;
using SpaceInvaders.Services;
using Xamarin.Essentials;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    public sealed class TechSpecItem
    {
        public string Label { get; set; }
        public string Value { get; set; }
        public bool ShowDivider { get; set; }
    }

    // Модель представления экрана «О программе»
    public class AboutViewModel : BaseViewModel
    {
        private const string AppIconResource = "SpaceInvaders.Resources.Images.app_icon.png";

        private readonly INavigationService _navigation;
        private readonly ILocalizationService _localization;

        public ImageSource AppIconSource { get; }

        public string AppName => _localization?.GetString("About_AppName") ?? "КОСМИЧЕСКИЕ ЗАХВАТЧИКИ";

        public string Version
        {
            get
            {
                string ver = null;
                try
                {
                    ver = AppInfo.VersionString;
                }
                catch (Exception)
                {
                    // В net8.0 тестовом окружении Xamarin.Essentials AppInfo не реализован
                }
                if (string.IsNullOrWhiteSpace(ver))
                {
                    ver = GameConfig.AppVersion;
                }
                string fmt = _localization?.GetString("About_VersionFormat") ?? "Версия {0}";
                return string.Format(fmt, ver);
            }
        }

        public ObservableCollection<TechSpecItem> TechSpecs { get; } = new ObservableCollection<TechSpecItem>();

        public ICommand BackToMenuCommand { get; }

        public AboutViewModel() : this(
            App.GetService<INavigationService>(),
            App.GetService<ILocalizationService>())
        {
        }

        public AboutViewModel(INavigationService navigation, ILocalizationService localization = null)
        {
            _navigation = navigation;
            _localization = localization;
            AppIconSource = ImageSource.FromResource(AppIconResource, typeof(AboutViewModel).Assembly);

            if (_localization != null)
            {
                _localization.LanguageChanged += _ => RefreshLocalizedContent();
            }

            RefreshLocalizedContent();

            BackToMenuCommand = new Command(async () =>
            {
                if (_navigation != null)
                {
                    await _navigation.PopToRootAsync(false);
                }
            });
        }

        private void RefreshLocalizedContent()
        {
            Title = _localization?.GetString("About_PageTitle") ?? "О программе";
            OnPropertyChanged(nameof(AppName));
            OnPropertyChanged(nameof(Version));

            var specs = new[]
            {
                ("About_SpecFrameworkLabel", "About_SpecFrameworkValue"),
                ("About_SpecCoreLabel", "About_SpecCoreValue"),
                ("About_SpecPlatformLabel", "About_SpecPlatformValue"),
                ("About_SpecGraphicsLabel", "About_SpecGraphicsValue"),
                ("About_SpecArchLabel", "About_SpecArchValue"),
                ("About_SpecStorageLabel", "About_SpecStorageValue")
            };

            TechSpecs.Clear();
            for (int i = 0; i < specs.Length; i++)
            {
                var (labelKey, valueKey) = specs[i];
                TechSpecs.Add(new TechSpecItem
                {
                    Label = _localization?.GetString(labelKey) ?? labelKey,
                    Value = _localization?.GetString(valueKey) ?? valueKey,
                    ShowDivider = i < specs.Length - 1
                });
            }
        }
    }
}
