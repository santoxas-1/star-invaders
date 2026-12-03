using System;
using SpaceInvaders.ViewModels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views.Panels
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class SettingsPanelView : ContentView, IHostedPanel
    {
        private readonly SettingsViewModel _viewModel;
        private readonly Action _onClose;

        public SettingsPanelView() : this(null)
        {
        }

        public SettingsPanelView(Action onClose)
        {
            InitializeComponent();
            _onClose = onClose;
            _viewModel = App.GetService<SettingsViewModel>() ?? new SettingsViewModel();
            _viewModel.RequestClose += HandleRequestClose;
            BindingContext = _viewModel;
        }

        private void HandleRequestClose()
        {
            _onClose?.Invoke();
        }

        public void OnPanelAppearing()
        {
        }

        public void OnPanelDisappearing()
        {
            _viewModel.RequestClose -= HandleRequestClose;
            _viewModel.Cleanup();
        }

        public bool OnBackButtonPressed()
        {
            _viewModel?.CloseCommand?.Execute(null);
            return true;
        }
    }
}
