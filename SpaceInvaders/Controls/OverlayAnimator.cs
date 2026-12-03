using System.Threading.Tasks;
using Xamarin.Forms;

namespace SpaceInvaders.Controls
{
    // Единый аниматор плавного появления и закрытия встроенных стеклянных оверлеев (fade + лёгкий scale)
    public static class OverlayAnimator
    {
        public static async Task ShowAsync(VisualElement backdrop, VisualElement content = null)
        {
            if (backdrop == null) return;

            ViewExtensions.CancelAnimations(backdrop);
            if (content != null)
            {
                ViewExtensions.CancelAnimations(content);
                content.Opacity = 0;
                content.Scale = 0.94;
            }

            backdrop.Opacity = 0;
            backdrop.IsVisible = true;

            try
            {
                if (content != null)
                {
                    await Task.WhenAll(
                        backdrop.FadeTo(1.0, 260, Easing.CubicOut),
                        content.FadeTo(1.0, 260, Easing.CubicOut),
                        content.ScaleTo(1.0, 280, Easing.CubicOut));
                }
                else
                {
                    await backdrop.FadeTo(1.0, 260, Easing.CubicOut);
                }
            }
            catch
            {
            }
            finally
            {
                backdrop.Opacity = 1.0;
                if (content != null)
                {
                    content.Opacity = 1.0;
                    content.Scale = 1.0;
                }
            }
        }

        public static async Task HideAsync(VisualElement backdrop, VisualElement content = null)
        {
            if (backdrop == null || !backdrop.IsVisible) return;

            ViewExtensions.CancelAnimations(backdrop);
            if (content != null)
            {
                ViewExtensions.CancelAnimations(content);
            }

            try
            {
                if (content != null)
                {
                    await Task.WhenAll(
                        backdrop.FadeTo(0.0, 230, Easing.CubicIn),
                        content.FadeTo(0.0, 210, Easing.CubicIn),
                        content.ScaleTo(0.95, 230, Easing.CubicIn));
                }
                else
                {
                    await backdrop.FadeTo(0.0, 230, Easing.CubicIn);
                }
            }
            catch
            {
            }
            finally
            {
                backdrop.IsVisible = false;
                backdrop.Opacity = 1.0;
                if (content != null)
                {
                    content.Opacity = 1.0;
                    content.Scale = 1.0;
                }
            }
        }

        public static async Task FadeInAsync(VisualElement element, uint durationMs = 220)
        {
            if (element == null) return;

            ViewExtensions.CancelAnimations(element);
            element.Opacity = 0.0;
            try
            {
                await element.FadeTo(1.0, durationMs, Easing.CubicOut);
            }
            catch
            {
            }
            finally
            {
                element.Opacity = 1.0;
            }
        }
    }
}
