using SpaceInvaders.ViewModels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views
{
    // Модальный экран «О программе»
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class AboutPage : ContentPage
    {
        private readonly AboutViewModel _viewModel;

        public AboutPage()
        {
            InitializeComponent();
            NavigationPage.SetHasNavigationBar(this, false);
            Shell.SetNavBarIsVisible(this, false);
            _viewModel = App.GetService<AboutViewModel>() ?? new AboutViewModel();
            BindingContext = _viewModel;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            _viewModel?.ResetCloseGuard();
        }

        protected override bool OnBackButtonPressed()
        {
            _viewModel?.BackToMenuCommand?.Execute(null);
            return true;
        }
    }
}
