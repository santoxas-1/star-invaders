using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SpaceInvaders.Views.Panels;
using Xamarin.Forms;

namespace SpaceInvaders.Controls
{
    // Единый контроллер вертикального перехода экранов: базовое меню уезжает вверх, новая панель выезжает снизу (~400 мс)
    public sealed class SlidePanelHost
    {
        private const uint OutDurationMs = 350;
        private const uint InDurationMs = 400;

        private readonly View _baseContent;
        private readonly Layout<View> _hostContainer;
        private readonly Action<bool> _onOverlayStateChanged;
        private readonly Stack<View> _stack = new Stack<View>();
        private bool _isAnimating;

        public bool IsOpen => _stack.Count > 0;

        public SlidePanelHost(View baseContent, Layout<View> hostContainer, Action<bool> onOverlayStateChanged = null)
        {
            _baseContent = baseContent;
            _hostContainer = hostContainer;
            _onOverlayStateChanged = onOverlayStateChanged;

            if (_hostContainer != null)
            {
                _hostContainer.IsVisible = true;
                _hostContainer.InputTransparent = true;
            }
        }

        public async Task PushAsync(View panel)
        {
            if (_isAnimating || panel == null || _baseContent == null || _hostContainer == null)
            {
                return;
            }

            _isAnimating = true;
            try
            {
                _onOverlayStateChanged?.Invoke(true);

                panel.HorizontalOptions = LayoutOptions.FillAndExpand;
                panel.VerticalOptions = LayoutOptions.FillAndExpand;
                panel.TranslationY = 220;
                panel.Opacity = 0;
                panel.IsVisible = true;
                panel.InputTransparent = false;

                if (_stack.Count == 0)
                {
                    _baseContent.InputTransparent = true;
                    _hostContainer.Children.Clear();
                    _hostContainer.Children.Add(panel);
                    _hostContainer.IsVisible = true;
                    _hostContainer.InputTransparent = false;
                    await Task.Yield();

                    await Task.WhenAll(
                        _baseContent.TranslateTo(0, -140, OutDurationMs, Easing.CubicInOut),
                        _baseContent.FadeTo(0, 310, Easing.CubicInOut),
                        panel.TranslateTo(0, 0, InDurationMs, Easing.CubicOut),
                        panel.FadeTo(1, 340, Easing.CubicOut));

                    _baseContent.IsVisible = false;
                }
                else
                {
                    var previous = _stack.Peek();
                    previous.InputTransparent = true;
                    _hostContainer.Children.Add(panel);
                    await Task.Yield();

                    await Task.WhenAll(
                        previous.TranslateTo(0, -120, OutDurationMs, Easing.CubicInOut),
                        previous.FadeTo(0, 300, Easing.CubicInOut),
                        panel.TranslateTo(0, 0, InDurationMs, Easing.CubicOut),
                        panel.FadeTo(1, 340, Easing.CubicOut));

                    previous.IsVisible = false;
                }

                panel.TranslationY = 0;
                panel.Opacity = 1;
                _stack.Push(panel);
                (panel as IHostedPanel)?.OnPanelAppearing();
            }
            finally
            {
                _isAnimating = false;
            }
        }

        public async Task PopAsync()
        {
            if (_isAnimating || _stack.Count == 0 || _baseContent == null || _hostContainer == null)
            {
                return;
            }

            _isAnimating = true;
            try
            {
                var top = _stack.Pop();
                top.InputTransparent = true;
                (top as IHostedPanel)?.OnPanelDisappearing();

                _onOverlayStateChanged?.Invoke(_stack.Count > 0);

                if (_stack.Count == 0)
                {
                    _baseContent.IsVisible = true;
                    _baseContent.TranslationY = -140;
                    _baseContent.Opacity = 0;
                    await Task.Yield();

                    await Task.WhenAll(
                        top.TranslateTo(0, 220, OutDurationMs, Easing.CubicIn),
                        top.FadeTo(0, 290, Easing.CubicIn),
                        _baseContent.TranslateTo(0, 0, InDurationMs, Easing.CubicOut),
                        _baseContent.FadeTo(1, 340, Easing.CubicOut));

                    _hostContainer.Children.Remove(top);
                    _hostContainer.InputTransparent = true;
                    _baseContent.TranslationY = 0;
                    _baseContent.Opacity = 1;
                    _baseContent.InputTransparent = false;
                }
                else
                {
                    var under = _stack.Peek();
                    under.IsVisible = true;
                    under.TranslationY = -120;
                    under.Opacity = 0;
                    await Task.Yield();

                    await Task.WhenAll(
                        top.TranslateTo(0, 220, OutDurationMs, Easing.CubicIn),
                        top.FadeTo(0, 290, Easing.CubicIn),
                        under.TranslateTo(0, 0, InDurationMs, Easing.CubicOut),
                        under.FadeTo(1, 330, Easing.CubicOut));

                    _hostContainer.Children.Remove(top);
                    under.TranslationY = 0;
                    under.Opacity = 1;
                    under.InputTransparent = false;
                    (under as IHostedPanel)?.OnPanelAppearing();
                }
            }
            finally
            {
                _isAnimating = false;
            }
        }

        public bool HandleBackPressed()
        {
            if (_stack.Count == 0)
            {
                return false;
            }

            if (_stack.Peek() is IHostedPanel hosted && hosted.OnBackButtonPressed())
            {
                return true;
            }

            _ = PopAsync();
            return true;
        }

        public void ResetImmediate()
        {
            if (_baseContent != null)
            {
                ViewExtensions.CancelAnimations(_baseContent);
                _baseContent.TranslationY = 0;
                _baseContent.Opacity = 1;
                _baseContent.InputTransparent = false;
                _baseContent.IsVisible = true;
            }

            while (_stack.Count > 0)
            {
                var panel = _stack.Pop();
                ViewExtensions.CancelAnimations(panel);
                (panel as IHostedPanel)?.OnPanelDisappearing();
            }

            if (_hostContainer != null)
            {
                _hostContainer.Children.Clear();
                _hostContainer.InputTransparent = true;
                _hostContainer.IsVisible = true;
            }

            _isAnimating = false;
            _onOverlayStateChanged?.Invoke(false);
        }
    }
}
