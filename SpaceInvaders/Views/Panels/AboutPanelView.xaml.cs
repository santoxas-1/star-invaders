using System;
using SpaceInvaders.Models;
using SpaceInvaders.ViewModels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views.Panels
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class AboutPanelView : ContentView, IHostedPanel
    {
        private readonly AboutViewModel _viewModel;
        private readonly Action _onClose;
        private readonly Action<AppUpdateInfo> _onOpenUpdatePrompt;

        public AboutPanelView() : this(null, null)
        {
        }

        public AboutPanelView(Action onClose, Action<AppUpdateInfo> onOpenUpdatePrompt = null)
        {
            InitializeComponent();
            _onClose = onClose;
            _onOpenUpdatePrompt = onOpenUpdatePrompt;

            _viewModel = App.GetService<AboutViewModel>() ?? new AboutViewModel();
            _viewModel.BackToMenuCommandOverride = () => _onClose?.Invoke();
            if (_onOpenUpdatePrompt != null)
            {
                _viewModel.OpenUpdatePromptOverride = _onOpenUpdatePrompt;
            }
            BindingContext = _viewModel;
        }

        public void OnPanelAppearing()
        {
            _viewModel?.ResetCloseGuard();
        }

        public void OnPanelDisappearing()
        {
            if (_viewModel != null)
            {
                _viewModel.BackToMenuCommandOverride = null;
                _viewModel.OpenUpdatePromptOverride = null;
                _viewModel.Cleanup();
            }
        }

        public bool OnBackButtonPressed()
        {
            _onClose?.Invoke();
            return true;
        }
    }
}
