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
        private bool _isClosing;

        public SettingsPage()
        {
            InitializeComponent();
            NavigationPage.SetHasNavigationBar(this, false);

            _viewModel = new SettingsViewModel();
            _viewModel.RequestClose += OnRequestClose;
            BindingContext = _viewModel;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            _isClosing = false;
        }

        private async void OnRequestClose()
        {
            if (_isClosing) return;
            _isClosing = true;

            if (Navigation.NavigationStack.Count > 1)
            {
                await Navigation.PopAsync();
            }
        }
    }
}