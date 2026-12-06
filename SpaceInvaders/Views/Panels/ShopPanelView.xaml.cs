using System;
using System.ComponentModel;
using System.Threading;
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
        private bool _isSheetVisible;
        private int _sheetAnimationToken;
        private CancellationTokenSource _flashCts;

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
            _viewModel.SheetOpenRequested += HandleSheetOpenRequested;
            _viewModel.SoldTileTapped += HandleSoldTileTapped;
            _viewModel.PurchaseSucceeded += HandlePurchaseSucceeded;
            _viewModel.PurchaseDenied += HandlePurchaseDenied;
            _viewModel.PropertyChanged += HandleViewModelPropertyChanged;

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
            CancelPurchaseFlash();
            _sheetAnimationToken++;

            if (_isShopMusicActive)
            {
                _isShopMusicActive = false;
                _music?.StopShopLoop();
            }

            if (_viewModel != null)
            {
                _viewModel.RequestClose -= HandleClose;
                _viewModel.SheetOpenRequested -= HandleSheetOpenRequested;
                _viewModel.SoldTileTapped -= HandleSoldTileTapped;
                _viewModel.PurchaseSucceeded -= HandlePurchaseSucceeded;
                _viewModel.PurchaseDenied -= HandlePurchaseDenied;
                _viewModel.PropertyChanged -= HandleViewModelPropertyChanged;
                _viewModel.Unsubscribe();
            }
        }

        public bool OnBackButtonPressed()
        {
            if (_viewModel != null && _viewModel.IsSheetOpen)
            {
                CancelPurchaseFlash();
                _viewModel.CloseSheetCommand.Execute(null);
                return true;
            }

            HandleClose();
            return true;
        }

        private void HandleClose()
        {
            _onClose?.Invoke();
        }

        private void OnSheetDismissTapped(object sender, EventArgs e)
        {
            if (_viewModel == null || _viewModel.IsPurchaseFlash)
            {
                return;
            }

            _viewModel.CloseSheetCommand.Execute(null);
        }

        private void HandleViewModelPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ShopViewModel.IsSheetOpen) && !_viewModel.IsSheetOpen && _isSheetVisible)
            {
                _ = AnimateSheetOutAsync();
            }
        }

        private void HandleSheetOpenRequested()
        {
            CancelPurchaseFlash();
            ClickSounds.Play(ClickSoundKind.ShopOpen);
            PerformHaptic(HapticFeedbackType.Click);
            _ = AnimateSheetInAsync();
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
            _ = FlashAndCloseSheetAsync();
        }

        private void HandlePurchaseDenied(ShopPurchaseOutcome outcome)
        {
            ClickSounds.Play(ClickSoundKind.ShopDenied);
            PerformHaptic(HapticFeedbackType.LongPress);
            _ = ShakeBuyButtonAsync();
        }

        private async Task AnimateSheetInAsync()
        {
            int token = ++_sheetAnimationToken;
            ViewExtensions.CancelAnimations(SheetBackdrop);
            ViewExtensions.CancelAnimations(BottomSheet);

            if (!_isSheetVisible)
            {
                _isSheetVisible = true;
                HeaderDismissCatcher.IsVisible = true;
                SheetOverlay.IsVisible = true;
                SheetBackdrop.Opacity = 0;
                BottomSheet.Opacity = 0;

                await OverlayAnimator.WaitForMeasuredAsync(BottomSheet, 90);
                if (token != _sheetAnimationToken) return;

                double slideOffset = Math.Max(180, BottomSheet.Height + 28);
                BottomSheet.TranslationY = slideOffset;
                BottomSheet.Opacity = 1;

                await Task.WhenAll(
                    SheetBackdrop.FadeTo(1.0, 200, OverlayAnimator.EaseOutCubic),
                    BottomSheet.TranslateTo(0, 0, 240, OverlayAnimator.EaseOutQuart));
            }
            else
            {
                // Переключение между товарами, если шторка уже открыта
                SheetBackdrop.Opacity = 1;
                BottomSheet.Opacity = 1;
                BottomSheet.TranslationY = 0;
            }
        }

        private async Task AnimateSheetOutAsync()
        {
            int token = ++_sheetAnimationToken;
            _isSheetVisible = false;

            ViewExtensions.CancelAnimations(SheetBackdrop);
            ViewExtensions.CancelAnimations(BottomSheet);

            double slideOffset = Math.Max(180, BottomSheet.Height + 28);
            await Task.WhenAll(
                SheetBackdrop.FadeTo(0, 170, OverlayAnimator.EaseOutCubic),
                BottomSheet.TranslateTo(0, slideOffset, 190, OverlayAnimator.EaseOutCubic));

            if (token != _sheetAnimationToken) return;

            BottomSheet.TranslationY = 0;
            SheetOverlay.IsVisible = false;
            HeaderDismissCatcher.IsVisible = false;
        }

        private async Task FlashAndCloseSheetAsync()
        {
            CancelPurchaseFlash();
            var cts = new CancellationTokenSource();
            _flashCts = cts;

            _viewModel.SetPurchaseFlash(true);
            try
            {
                await Task.Delay(360, cts.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (cts.IsCancellationRequested || !_viewModel.IsSheetOpen)
            {
                return;
            }

            _viewModel.CloseSheetCommand.Execute(null);
        }

        private async Task PulseTokensBadgeAsync()
        {
            if (TokensBadge == null) return;
            ViewExtensions.CancelAnimations(TokensBadge);
            TokensBadge.Scale = 1.0;
            await TokensBadge.ScaleTo(1.11, 95, OverlayAnimator.EaseOutCubic);
            await TokensBadge.ScaleTo(1.0, 140, OverlayAnimator.EaseOutQuart);
        }

        private async Task ShakeBuyButtonAsync()
        {
            if (SheetBuyButton == null) return;
            ViewExtensions.CancelAnimations(SheetBuyButton);
            SheetBuyButton.TranslationX = 0;
            await SheetBuyButton.TranslateTo(-7, 0, 42, OverlayAnimator.EaseOutCubic);
            await SheetBuyButton.TranslateTo(7, 0, 52, OverlayAnimator.EaseOutCubic);
            await SheetBuyButton.TranslateTo(-4, 0, 45, OverlayAnimator.EaseOutCubic);
            await SheetBuyButton.TranslateTo(4, 0, 42, OverlayAnimator.EaseOutCubic);
            await SheetBuyButton.TranslateTo(0, 0, 38, OverlayAnimator.EaseOutQuart);
        }

        private void CancelPurchaseFlash()
        {
            if (_flashCts != null)
            {
                _flashCts.Cancel();
                _flashCts.Dispose();
                _flashCts = null;
            }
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
