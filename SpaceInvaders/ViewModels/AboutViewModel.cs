using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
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

    // Модель представления экрана «О программе» с проверкой обновлений
    public class AboutViewModel : BaseViewModel
    {
        private const string AppIconResource = "SpaceInvaders.Resources.Images.app_icon.png";

        private readonly INavigationService _navigation;
        private readonly ILocalizationService _localization;
        private readonly IUpdateService _updateService;

        private bool _isCheckingUpdates;
        private bool _isClosing;
        private string _updateStatusText;
        private Color _updateStatusColor = Color.FromHex("#8B9BB0");
        private readonly Action<string> _languageChangedHandler;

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

        public bool IsCheckingUpdates
        {
            get => _isCheckingUpdates;
            private set
            {
                if (SetProperty(ref _isCheckingUpdates, value))
                {
                    OnPropertyChanged(nameof(CanCheckUpdates));
                    OnPropertyChanged(nameof(CheckUpdatesButtonText));
                }
            }
        }

        public bool CanCheckUpdates => !IsCheckingUpdates;

        public string CheckUpdatesButtonText => IsCheckingUpdates
            ? Loc("About_UpdateChecking", "ПРОВЕРКА...")
            : Loc("About_CheckUpdates", "ПРОВЕРИТЬ ОБНОВЛЕНИЯ");

        public string UpdateStatusText
        {
            get => _updateStatusText;
            private set
            {
                if (SetProperty(ref _updateStatusText, value))
                {
                    OnPropertyChanged(nameof(HasUpdateStatus));
                }
            }
        }

        public bool HasUpdateStatus => !string.IsNullOrWhiteSpace(UpdateStatusText);

        public Color UpdateStatusColor
        {
            get => _updateStatusColor;
            private set => SetProperty(ref _updateStatusColor, value);
        }

        public ObservableCollection<TechSpecItem> TechSpecs { get; } = new ObservableCollection<TechSpecItem>();

        public ICommand BackToMenuCommand { get; }
        public ICommand CheckUpdatesCommand { get; }

        public Action BackToMenuCommandOverride { get; set; }
        public Action<AppUpdateInfo> OpenUpdatePromptOverride { get; set; }

        public AboutViewModel() : this(
            App.GetService<INavigationService>(),
            App.GetService<ILocalizationService>(),
            App.GetService<IUpdateService>())
        {
        }

        public AboutViewModel(
            INavigationService navigation,
            ILocalizationService localization = null,
            IUpdateService updateService = null)
        {
            _navigation = navigation;
            _localization = localization;
            _updateService = updateService;
            AppIconSource = ImageSource.FromResource(AppIconResource, typeof(AboutViewModel).Assembly);

            _languageChangedHandler = _ => RefreshLocalizedContent();
            if (_localization != null)
            {
                _localization.LanguageChanged += _languageChangedHandler;
            }

            RefreshLocalizedContent();

            BackToMenuCommand = new Command(async () =>
            {
                if (_isClosing) return;
                _isClosing = true;
                Cleanup();
                if (BackToMenuCommandOverride != null)
                {
                    BackToMenuCommandOverride.Invoke();
                    return;
                }
                if (_navigation != null)
                {
                    await _navigation.PopModalAsync(true);
                }
            });

            CheckUpdatesCommand = new Command(async () => await CheckUpdatesAsync());
        }

        public void Cleanup()
        {
            if (_localization != null && _languageChangedHandler != null)
            {
                _localization.LanguageChanged -= _languageChangedHandler;
            }
        }

        public void ResetCloseGuard()
        {
            _isClosing = false;
        }

        public async Task CheckUpdatesAsync()
        {
            if (IsCheckingUpdates || _updateService == null)
            {
                return;
            }

            IsCheckingUpdates = true;
            UpdateStatusText = string.Empty;

            try
            {
                var result = await _updateService.CheckForUpdatesAsync();
                if (result.Status == UpdateCheckStatus.UpdateAvailable && result.UpdateInfo != null)
                {
                    UpdateStatusColor = GetStatusColor(isSuccess: true);
                    UpdateStatusText = string.Format(
                        Loc("About_UpdateFoundFormat", "Доступна версия v{0}"),
                        result.UpdateInfo.VersionName);

                    if (OpenUpdatePromptOverride != null)
                    {
                        OpenUpdatePromptOverride.Invoke(result.UpdateInfo);
                    }
                    else if (_navigation != null)
                    {
                        await _navigation.PushUpdateModalAsync(result.UpdateInfo);
                    }
                    return;
                }

                if (result.Status == UpdateCheckStatus.Error)
                {
                    UpdateStatusColor = GetStatusColor(isSuccess: false);
                    UpdateStatusText = Loc("About_UpdateError", "Не удалось проверить обновления. Проверьте интернет.");
                    return;
                }

                UpdateStatusColor = GetStatusColor(isSuccess: true);
                string channelKey = DebugSettings.EffectiveUpdateChannel == UpdateChannel.Developer
                    ? "About_UpdateUpToDateDev"
                    : "About_UpdateUpToDate";
                string fallback = DebugSettings.EffectiveUpdateChannel == UpdateChannel.Developer
                    ? "У вас актуальная сборка разработчика (v{0})"
                    : "У вас актуальная версия (v{0})";
                UpdateStatusText = string.Format(Loc(channelKey, fallback), _updateService.CurrentVersionName);
            }
            finally
            {
                IsCheckingUpdates = false;
            }
        }

        private void RefreshLocalizedContent()
        {
            Title = _localization?.GetString("About_PageTitle") ?? "О программе";
            OnPropertyChanged(nameof(AppName));
            OnPropertyChanged(nameof(Version));
            OnPropertyChanged(nameof(CheckUpdatesButtonText));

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

        private static Color GetStatusColor(bool isSuccess)
        {
            return isSuccess ? Color.FromHex("#3FB950") : Color.FromHex("#F85149");
        }

        private string Loc(string key, string fallback)
        {
            string value = _localization?.GetString(key);
            return string.IsNullOrEmpty(value) ? fallback : value;
        }
    }
}
