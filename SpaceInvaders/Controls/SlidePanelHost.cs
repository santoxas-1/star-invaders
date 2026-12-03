using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SpaceInvaders.Views.Panels;
using Xamarin.Forms;

namespace SpaceInvaders.Controls
{
    public enum SlidePanelTransition
    {
        Vertical,
        Horizontal
    }

    // Единый контроллер плавного перехода экранов: без наложения старого и нового текста и с замедленной горизонталью
    public sealed class SlidePanelHost
    {
        private const uint VerticalTotalMs = 480;
        private const uint VerticalOutSlideMs = 430;
        private const uint VerticalOutFadeMs = 175;
        private const uint VerticalInFadeDelayMs = 190;
        private const uint VerticalInFadeMs = 290;

        private const uint HorizontalTotalMs = 460;
        private const uint HorizontalOutSlideMs = 420;
        private const uint HorizontalOutFadeMs = 170;
        private const uint HorizontalInFadeDelayMs = 185;
        private const uint HorizontalInFadeMs = 275;

        private sealed class PanelEntry
        {
            public View Panel { get; }
            public SlidePanelTransition Transition { get; }

            public PanelEntry(View panel, SlidePanelTransition transition)
            {
                Panel = panel;
                Transition = transition;
            }
        }

        private readonly View _baseContent;
        private readonly Layout<View> _hostContainer;
        private readonly Action<bool> _onOverlayStateChanged;
        private readonly Stack<PanelEntry> _stack = new Stack<PanelEntry>();

        private int _transitionGeneration;
        private CancellationTokenSource _transitionCts;
        private bool _isOpening;
        private bool _isClosing;

        public bool IsOpen => _stack.Count > 0;
        public bool IsAnimating => _isOpening || _isClosing;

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

        private CancellationToken RenewTransitionToken(out int gen)
        {
            _transitionCts?.Cancel();
            _transitionCts?.Dispose();
            _transitionCts = new CancellationTokenSource();
            gen = ++_transitionGeneration;
            return _transitionCts.Token;
        }

        private async Task DelayedFadeInAsync(View view, uint delayMs, uint fadeMs, int gen, CancellationToken ct)
        {
            if (delayMs > 0)
            {
                try
                {
                    await Task.Delay((int)delayMs, ct);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }

            if (ct.IsCancellationRequested || gen != _transitionGeneration)
            {
                return;
            }

            await view.FadeTo(1.0, fadeMs, OverlayAnimator.EaseOutCubic);
        }

        public async Task PushAsync(View panel, SlidePanelTransition transition = SlidePanelTransition.Vertical)
        {
            if (_isOpening || _isClosing || panel == null || _baseContent == null || _hostContainer == null)
            {
                return;
            }

            var ct = RenewTransitionToken(out int gen);
            _isOpening = true;

            bool isFromBase = _stack.Count == 0;
            PanelEntry previousEntry = isFromBase ? null : _stack.Peek();
            _stack.Push(new PanelEntry(panel, transition));

            try
            {
                panel.HorizontalOptions = LayoutOptions.FillAndExpand;
                panel.VerticalOptions = LayoutOptions.FillAndExpand;
                panel.Opacity = 0;
                panel.TranslationX = 0;
                panel.TranslationY = 0;
                panel.IsVisible = true;
                panel.InputTransparent = true;

                if (isFromBase)
                {
                    ViewExtensions.CancelAnimations(_baseContent);
                    _baseContent.InputTransparent = true;
                    _baseContent.IsVisible = true;
                    _hostContainer.Children.Clear();
                    _hostContainer.Children.Add(panel);
                    _hostContainer.IsVisible = true;
                    _hostContainer.InputTransparent = false;
                }
                else
                {
                    ViewExtensions.CancelAnimations(previousEntry.Panel);
                    previousEntry.Panel.InputTransparent = true;
                    _hostContainer.Children.Add(panel);
                }

                await OverlayAnimator.WaitForMeasuredAsync(panel, 100);
                if (gen != _transitionGeneration)
                {
                    return;
                }

                double slideY = _hostContainer.Height > 0
                    ? Math.Min(190, Math.Max(120, _hostContainer.Height * 0.24))
                    : 160;
                double baseShiftY = Math.Min(130, slideY * 0.72);
                double slideX = _hostContainer.Width > 0
                    ? Math.Min(240, Math.Max(150, _hostContainer.Width * 0.55))
                    : 200;

                if (isFromBase)
                {
                    _onOverlayStateChanged?.Invoke(true);
                    panel.TranslationY = slideY;

                    await Task.WhenAll(
                        _baseContent.TranslateTo(0, -baseShiftY, VerticalOutSlideMs, OverlayAnimator.EaseInOutCubic),
                        _baseContent.FadeTo(0, VerticalOutFadeMs, OverlayAnimator.EaseOutCubic),
                        panel.TranslateTo(0, 0, VerticalTotalMs, OverlayAnimator.EaseOutQuart),
                        DelayedFadeInAsync(panel, VerticalInFadeDelayMs, VerticalInFadeMs, gen, ct));
                }
                else if (transition == SlidePanelTransition.Horizontal)
                {
                    panel.TranslationX = slideX;

                    await Task.WhenAll(
                        previousEntry.Panel.TranslateTo(-slideX * 0.35, 0, HorizontalOutSlideMs, OverlayAnimator.EaseInOutCubic),
                        previousEntry.Panel.FadeTo(0, HorizontalOutFadeMs, OverlayAnimator.EaseOutCubic),
                        panel.TranslateTo(0, 0, HorizontalTotalMs, OverlayAnimator.EaseOutQuart),
                        DelayedFadeInAsync(panel, HorizontalInFadeDelayMs, HorizontalInFadeMs, gen, ct));
                }
                else
                {
                    panel.TranslationY = slideY;

                    await Task.WhenAll(
                        previousEntry.Panel.TranslateTo(0, -baseShiftY, VerticalOutSlideMs, OverlayAnimator.EaseInOutCubic),
                        previousEntry.Panel.FadeTo(0, VerticalOutFadeMs, OverlayAnimator.EaseOutCubic),
                        panel.TranslateTo(0, 0, VerticalTotalMs, OverlayAnimator.EaseOutQuart),
                        DelayedFadeInAsync(panel, VerticalInFadeDelayMs, VerticalInFadeMs, gen, ct));
                }

                if (gen != _transitionGeneration)
                {
                    return;
                }

                panel.TranslationX = 0;
                panel.TranslationY = 0;
                panel.Opacity = 1;
                panel.InputTransparent = false;
                (panel as IHostedPanel)?.OnPanelAppearing();
            }
            catch
            {
            }
            finally
            {
                if (gen == _transitionGeneration)
                {
                    _isOpening = false;
                }
            }
        }

        public async Task PopAsync()
        {
            if (_isClosing || _stack.Count == 0 || _baseContent == null || _hostContainer == null)
            {
                return;
            }

            var ct = RenewTransitionToken(out int gen);
            _isOpening = false;
            _isClosing = true;

            try
            {
                var topEntry = _stack.Pop();
                var top = topEntry.Panel;
                ViewExtensions.CancelAnimations(top);
                top.InputTransparent = true;
                (top as IHostedPanel)?.OnPanelDisappearing();

                bool isBackToBase = _stack.Count == 0;
                if (isBackToBase)
                {
                    _onOverlayStateChanged?.Invoke(false);
                }

                double slideY = _hostContainer.Height > 0
                    ? Math.Min(190, Math.Max(120, _hostContainer.Height * 0.24))
                    : 160;
                double baseShiftY = Math.Min(130, slideY * 0.72);
                double slideX = _hostContainer.Width > 0
                    ? Math.Min(240, Math.Max(150, _hostContainer.Width * 0.55))
                    : 200;

                if (isBackToBase)
                {
                    ViewExtensions.CancelAnimations(_baseContent);
                    _baseContent.IsVisible = true;
                    _baseContent.InputTransparent = true;

                    await Task.WhenAll(
                        top.TranslateTo(0, slideY, VerticalOutSlideMs, OverlayAnimator.EaseInOutCubic),
                        top.FadeTo(0, VerticalOutFadeMs, OverlayAnimator.EaseOutCubic),
                        _baseContent.TranslateTo(0, 0, VerticalTotalMs, OverlayAnimator.EaseOutQuart),
                        DelayedFadeInAsync(_baseContent, VerticalInFadeDelayMs, VerticalInFadeMs, gen, ct));

                    if (gen != _transitionGeneration)
                    {
                        return;
                    }

                    _hostContainer.Children.Remove(top);
                    _hostContainer.InputTransparent = true;
                    _baseContent.TranslationX = 0;
                    _baseContent.TranslationY = 0;
                    _baseContent.Opacity = 1;
                    _baseContent.InputTransparent = false;
                }
                else
                {
                    var underEntry = _stack.Peek();
                    var under = underEntry.Panel;
                    ViewExtensions.CancelAnimations(under);
                    under.IsVisible = true;
                    under.InputTransparent = true;

                    if (topEntry.Transition == SlidePanelTransition.Horizontal)
                    {
                        if (under.Opacity <= 0.01)
                        {
                            under.TranslationX = -slideX * 0.35;
                            under.TranslationY = 0;
                        }

                        await Task.WhenAll(
                            top.TranslateTo(slideX, 0, HorizontalOutSlideMs, OverlayAnimator.EaseInOutCubic),
                            top.FadeTo(0, HorizontalOutFadeMs, OverlayAnimator.EaseOutCubic),
                            under.TranslateTo(0, 0, HorizontalTotalMs, OverlayAnimator.EaseOutQuart),
                            DelayedFadeInAsync(under, HorizontalInFadeDelayMs, HorizontalInFadeMs, gen, ct));
                    }
                    else
                    {
                        if (under.Opacity <= 0.01)
                        {
                            under.TranslationY = -baseShiftY;
                            under.TranslationX = 0;
                        }

                        await Task.WhenAll(
                            top.TranslateTo(0, slideY, VerticalOutSlideMs, OverlayAnimator.EaseInOutCubic),
                            top.FadeTo(0, VerticalOutFadeMs, OverlayAnimator.EaseOutCubic),
                            under.TranslateTo(0, 0, VerticalTotalMs, OverlayAnimator.EaseOutQuart),
                            DelayedFadeInAsync(under, VerticalInFadeDelayMs, VerticalInFadeMs, gen, ct));
                    }

                    if (gen != _transitionGeneration)
                    {
                        return;
                    }

                    _hostContainer.Children.Remove(top);
                    under.TranslationX = 0;
                    under.TranslationY = 0;
                    under.Opacity = 1;
                    under.InputTransparent = false;
                    (under as IHostedPanel)?.OnPanelAppearing();
                }
            }
            catch
            {
            }
            finally
            {
                if (gen == _transitionGeneration)
                {
                    _isClosing = false;
                }
            }
        }

        public bool HandleBackPressed()
        {
            if (_isClosing)
            {
                return true;
            }

            if (_stack.Count == 0)
            {
                return false;
            }

            if (_stack.Peek().Panel is IHostedPanel hosted && hosted.OnBackButtonPressed())
            {
                return true;
            }

            _ = PopAsync();
            return true;
        }

        public void ResetImmediate()
        {
            RenewTransitionToken(out _);
            _isOpening = false;
            _isClosing = false;

            if (_baseContent != null)
            {
                ViewExtensions.CancelAnimations(_baseContent);
                _baseContent.TranslationX = 0;
                _baseContent.TranslationY = 0;
                _baseContent.Opacity = 1;
                _baseContent.InputTransparent = false;
                _baseContent.IsVisible = true;
            }

            while (_stack.Count > 0)
            {
                var entry = _stack.Pop();
                ViewExtensions.CancelAnimations(entry.Panel);
                (entry.Panel as IHostedPanel)?.OnPanelDisappearing();
            }

            if (_hostContainer != null)
            {
                _hostContainer.Children.Clear();
                _hostContainer.InputTransparent = true;
                _hostContainer.IsVisible = true;
            }

            _onOverlayStateChanged?.Invoke(false);
        }
    }
}
