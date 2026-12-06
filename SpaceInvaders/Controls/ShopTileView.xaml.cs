using System;
using System.Threading.Tasks;
using SpaceInvaders.ViewModels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Controls
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class ShopTileView : ContentView
    {
        private ShopOfferItemViewModel _subscribedItem;

        public ShopTileView()
        {
            InitializeComponent();
        }

        protected override void OnBindingContextChanged()
        {
            if (_subscribedItem != null)
            {
                _subscribedItem.ShakePriceRequested -= HandleShakePriceRequested;
                _subscribedItem = null;
            }

            base.OnBindingContextChanged();

            if (BindingContext is ShopOfferItemViewModel item)
            {
                _subscribedItem = item;
                _subscribedItem.ShakePriceRequested += HandleShakePriceRequested;
            }
        }

        private void HandleShakePriceRequested()
        {
            View target = PriceButtonFrame != null && PriceButtonFrame.IsVisible
                ? (View)PriceButtonFrame
                : HullFullButtonFrame;

            if (target == null)
            {
                return;
            }

            _ = ShakeAsync(target);
        }

        private static async Task ShakeAsync(View target)
        {
            ViewExtensions.CancelAnimations(target);
            target.TranslationX = 0;
            await target.TranslateTo(-6, 0, 40, OverlayAnimator.EaseOutCubic);
            await target.TranslateTo(6, 0, 50, OverlayAnimator.EaseOutCubic);
            await target.TranslateTo(-4, 0, 42, OverlayAnimator.EaseOutCubic);
            await target.TranslateTo(4, 0, 40, OverlayAnimator.EaseOutCubic);
            await target.TranslateTo(0, 0, 36, OverlayAnimator.EaseOutQuart);
        }
    }
}
