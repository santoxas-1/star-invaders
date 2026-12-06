using System;
using SpaceInvaders.Services;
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
        private readonly IMusicService _music;
        private readonly Action _onClose;
        private bool _isShopMusicActive;

        public ShopPanelView() : this(null, null)
        {
        }

        public ShopPanelView(Action onClose) : this(onClose, null)
        {
        }

        public ShopPanelView(Action onClose, IMusicService music)
        {
            InitializeComponent();
            _onClose = onClose;
            _music = music ?? App.GetService<IMusicService>();
            _viewModel = App.GetService<ShopViewModel>() ?? new ShopViewModel();
            _viewModel.RequestClose += HandleClose;
            BindingContext = _viewModel;
        }

        public void OnPanelAppearing()
        {
            if (!_isShopMusicActive)
            {
                _isShopMusicActive = true;
                _music?.PlayShopLoop();
            }
        }

        public void OnPanelDisappearing()
        {
            if (_isShopMusicActive)
            {
                _isShopMusicActive = false;
                _music?.StopShopLoop();
            }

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
