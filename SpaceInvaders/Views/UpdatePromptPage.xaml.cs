using SpaceInvaders.Models;
using SpaceInvaders.ViewModels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views
{
    // Модальный экран предложения и загрузки обновления игры
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class UpdatePromptPage : ContentPage
    {
        private readonly UpdatePromptViewModel _viewModel;

        public UpdatePromptPage(AppUpdateInfo updateInfo)
        {
            InitializeComponent();
            NavigationPage.SetHasNavigationBar(this, false);
            Shell.SetNavBarIsVisible(this, false);

            _viewModel = new UpdatePromptViewModel(updateInfo);
            BindingContext = _viewModel;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            _viewModel.HandlePageAppearing();
        }

        public void HandleAppResumed()
        {
            _viewModel.RefreshPermissionState();
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            _viewModel.HandlePageDisappearing();
        }

        protected override bool OnBackButtonPressed()
        {
            if (_viewModel.IsDownloadingState)
            {
                _viewModel.CancelDownload();
                return true;
            }

            _viewModel.LaterCommand?.Execute(null);
            return true;
        }
    }
}
