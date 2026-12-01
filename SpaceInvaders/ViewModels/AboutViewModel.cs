using System.Windows.Input;
using SpaceInvaders.Models;
using SpaceInvaders.Services;
using Xamarin.Essentials;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Модель представления экрана «О программе»
    public class AboutViewModel : BaseViewModel
    {
        private readonly INavigationService _navigation;
        private readonly ILocalizationService _localization;

        public string AppName => "STAR INVADERS";

        public string Version
        {
            get
            {
                string ver = AppInfo.VersionString;
                if (string.IsNullOrWhiteSpace(ver))
                {
                    ver = GameConfig.AppVersion;
                }
                string fmt = _localization?.GetString("About_VersionFormat") ?? "Версия {0}";
                return string.Format(fmt, ver);
            }
        }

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
            Title = _localization?.GetString("About_PageTitle") ?? "О программе";

            BackToMenuCommand = new Command(async () =>
            {
                if (_navigation != null)
                {
                    await _navigation.PopToRootAsync(false);
                }
            });
        }
    }
}
