using SpaceInvaders.Services;
using SpaceInvaders.ViewModels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views
{
    // Экран настроек игры
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class SettingsPage : ContentPage
    {
        private readonly SettingsViewModel _viewModel;
        private readonly INavigationService _navigation;
        private bool _isClosing;

        public SettingsPage()
        {
            InitializeComponent();
            NavigationPage.SetHasNavigationBar(this, false);
            Shell.SetNavBarIsVisible(this, false);

            _navigation = App.GetService<INavigationService>() ?? new NavigationService();
            _viewModel = App.GetService<SettingsViewModel>() ?? new SettingsViewModel();
            _viewModel.RequestClose += OnRequestClose;
            BindingContext = _viewModel;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            _isClosing = false;
        }

        protected override bool OnBackButtonPressed()
        {
            _viewModel?.CloseCommand?.Execute(null);
            return true;
        }

        private async void OnRequestClose()
        {
            if (_isClosing) return;
            _isClosing = true;

            await _navigation.PopModalAsync(true);
        }
    }
}
