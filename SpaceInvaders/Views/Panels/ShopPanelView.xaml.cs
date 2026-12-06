using System;
using System.Threading.Tasks;
using SpaceInvaders.Controls;
using SpaceInvaders.Models;
using SpaceInvaders.Services;
using SpaceInvaders.ViewModels;
using Xamarin.Essentials;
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
            _viewModel.OfferSelected += HandleOfferSelected;
            _viewModel.SoldTileTapped += HandleSoldTileTapped;
            _viewModel.PurchaseSucceeded += HandlePurchaseSucceeded;
            _viewModel.PurchaseDenied += HandlePurchaseDenied;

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
                _viewModel.OfferSelected -= HandleOfferSelected;
                _viewModel.SoldTileTapped -= HandleSoldTileTapped;
                _viewModel.PurchaseSucceeded -= HandlePurchaseSucceeded;
                _viewModel.PurchaseDenied -= HandlePurchaseDenied;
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

        private void HandleOfferSelected()
        {
            ClickSounds.Play(ClickSoundKind.Select);
            PerformHaptic(HapticFeedbackType.Click);
        }

        private void HandleSoldTileTapped()
        {
            ClickSounds.Play(ClickSoundKind.Blocked);
            PerformHaptic(HapticFeedbackType.Click);
        }

        private void HandlePurchaseSucceeded(string itemKey)
        {
            ClickSounds.Play(ClickSoundKind.ShopBuy);
            PerformHaptic(HapticFeedbackType.Click);
            _ = PulseTokensBadgeAsync();
        }

        private void HandlePurchaseDenied(ShopPurchaseOutcome outcome)
        {
            ClickSounds.Play(ClickSoundKind.ShopDenied);
            PerformHaptic(HapticFeedbackType.LongPress);
        }

        private async Task PulseTokensBadgeAsync()
        {
            if (TokensBadge == null) return;
            ViewExtensions.CancelAnimations(TokensBadge);
            TokensBadge.Scale = 1.0;
            await TokensBadge.ScaleTo(1.11, 95, OverlayAnimator.EaseOutCubic);
            await TokensBadge.ScaleTo(1.0, 140, OverlayAnimator.EaseOutQuart);
        }

        private static void PerformHaptic(HapticFeedbackType type)
        {
            try
            {
                HapticFeedback.Perform(type);
            }
            catch (Exception)
            {
                // На платформах без виброотклика и в тестовом хосте шаг просто пропускается
            }
        }
    }
}
