using SpaceInvaders.Models;
using SpaceInvaders.Services;
using SpaceInvaders.Views.Panels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views
{
    // Модальный хост предложения и загрузки обновления игры
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class UpdatePromptPage : ContentPage
    {
        private readonly INavigationService _navigation;
        private readonly UpdatePromptPanelView _panel;
        private bool _isClosing;

        public UpdatePromptPage(AppUpdateInfo updateInfo)
        {
            InitializeComponent();
            NavigationPage.SetHasNavigationBar(this, false);
            Shell.SetNavBarIsVisible(this, false);

            _navigation = App.GetService<INavigationService>() ?? new NavigationService();
            _panel = new UpdatePromptPanelView(updateInfo, OnRequestClose);
            HostContainer.Content = _panel;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            _isClosing = false;
            _panel.OnPanelAppearing();
        }

        public void HandleAppResumed()
        {
            _panel.HandleAppResumed();
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            _panel.OnPanelDisappearing();
        }

        protected override bool OnBackButtonPressed() => _panel.OnBackButtonPressed();

        private async void OnRequestClose()
        {
            if (_isClosing) return;
            _isClosing = true;
            await _navigation.PopModalAsync(true);
        }
    }
}
