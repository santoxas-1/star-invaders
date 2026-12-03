using System;
using SpaceInvaders.Models;
using SpaceInvaders.ViewModels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views.Panels
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class UpdatePromptPanelView : ContentView, IHostedPanel
    {
        private readonly UpdatePromptViewModel _viewModel;
        private readonly Action _onClose;

        public UpdatePromptPanelView(AppUpdateInfo updateInfo, Action onClose = null)
        {
            InitializeComponent();
            _onClose = onClose;

            _viewModel = new UpdatePromptViewModel(updateInfo);
            _viewModel.CloseOverride = () => _onClose?.Invoke();
            BindingContext = _viewModel;
        }

        public void HandleAppResumed()
        {
            _viewModel?.RefreshPermissionState();
        }

        public void OnPanelAppearing()
        {
            _viewModel?.HandlePageAppearing();
        }

        public void OnPanelDisappearing()
        {
            _viewModel?.HandlePageDisappearing();
            if (_viewModel != null)
            {
                _viewModel.CloseOverride = null;
            }
        }

        public bool OnBackButtonPressed()
        {
            if (_viewModel != null && _viewModel.IsDownloadingState)
            {
                _viewModel.CancelDownload();
                return true;
            }

            _viewModel?.LaterCommand?.Execute(null);
            return true;
        }
    }
}
