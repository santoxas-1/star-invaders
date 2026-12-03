using System;
using SpaceInvaders.Models;
using SpaceInvaders.ViewModels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views.Panels
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class DebugTutorialPanelView : ContentView, IHostedPanel
    {
        private readonly DebugTutorialViewModel _viewModel;
        private readonly Action _onBack;
        private readonly Action<DebugMoment> _onJump;
        private readonly Action<bool, int> _onPreviewSlide;

        public DebugTutorialPanelView() : this(null, null, null)
        {
        }

        public DebugTutorialPanelView(
            Action onBack,
            Action<DebugMoment> onJump,
            Action<bool, int> onPreviewSlide)
        {
            InitializeComponent();
            _onBack = onBack;
            _onJump = onJump;
            _onPreviewSlide = onPreviewSlide;

            _viewModel = App.GetService<DebugTutorialViewModel>() ?? new DebugTutorialViewModel();
            _viewModel.RequestBack += HandleBack;
            _viewModel.RequestJump += HandleJump;
            _viewModel.RequestPreviewSlide += HandlePreviewSlide;
            BindingContext = _viewModel;
        }

        private void HandleBack() => _onBack?.Invoke();
        private void HandleJump(DebugMoment moment) => _onJump?.Invoke(moment);
        private void HandlePreviewSlide(bool isEpilogue, int slideIndex) => _onPreviewSlide?.Invoke(isEpilogue, slideIndex);

        public void OnPanelAppearing()
        {
            _viewModel?.RefreshDebugState();
        }

        public void OnPanelDisappearing()
        {
            if (_viewModel != null)
            {
                _viewModel.RequestBack -= HandleBack;
                _viewModel.RequestJump -= HandleJump;
                _viewModel.RequestPreviewSlide -= HandlePreviewSlide;
                _viewModel.Unsubscribe();
            }
        }

        public bool OnBackButtonPressed()
        {
            _onBack?.Invoke();
            return true;
        }
    }
}
