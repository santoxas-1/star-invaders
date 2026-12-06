using System;
using SpaceInvaders.ViewModels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views.Panels
{
    // Встраиваемая панель орбитального магазина (работает и поверх меню, и поверх паузы в бою)
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class ShopPanelView : ContentView, IHostedPanel
    {
        private readonly ShopViewModel _viewModel;
        private readonly Action _onClose;

        public ShopPanelView() : this(null)
        {
        }

        public ShopPanelView(Action onClose)
        {
            InitializeComponent();
            _onClose = onClose;
            _viewModel = App.GetService<ShopViewModel>() ?? new ShopViewModel();
            _viewModel.RequestClose += HandleClose;
            BindingContext = _viewModel;
        }

        public void OnPanelAppearing()
        {
        }

        public void OnPanelDisappearing()
        {
            if (_viewModel != null)
            {
                _viewModel.RequestClose -= HandleClose;
                _viewModel.Unsubscribe();
            }
        }

        public bool OnBackButtonPressed()
        {
            HandleClose();
            return true;
        }

        private void HandleClose()
        {
            _onClose?.Invoke();
        }
    }
}
