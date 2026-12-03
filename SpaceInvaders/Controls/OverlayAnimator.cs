using System;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Xamarin.Forms;

namespace SpaceInvaders.Controls
{
    // Единый аниматор плавного появления, закрытия и направленного переключения стеклянных оверлеев и вкладок
    public static class OverlayAnimator
    {
        public static readonly Easing EaseOutQuart = new Easing(t => 1.0 - Math.Pow(1.0 - t, 4));
        public static readonly Easing EaseOutCubic = Easing.CubicOut;
        public static readonly Easing EaseInOutCubic = Easing.CubicInOut;

        private sealed class GenerationState
        {
            public int Token;
            public bool IsAnimating;
            public CancellationTokenSource Cts;
        }

        private static readonly ConditionalWeakTable<VisualElement, GenerationState> States =
            new ConditionalWeakTable<VisualElement, GenerationState>();

        public static bool IsAnimating(VisualElement element)
        {
            return element != null && States.TryGetValue(element, out var state) && state.IsAnimating;
        }

        private static int BeginGeneration(VisualElement element, out CancellationToken ct)
        {
            var state = States.GetOrCreateValue(element);
            state.Cts?.Cancel();
            state.Cts?.Dispose();
            state.Cts = new CancellationTokenSource();
            state.IsAnimating = true;
            ct = state.Cts.Token;
            return ++state.Token;
        }

        private static bool IsCurrent(VisualElement element, int token)
        {
            return element != null && States.TryGetValue(element, out var state) && state.Token == token;
        }

        private static void EndGeneration(VisualElement element, int token)
        {
            if (element != null && States.TryGetValue(element, out var state) && state.Token == token)
            {
                state.IsAnimating = false;
                state.Cts?.Dispose();
                state.Cts = null;
            }
        }

        private static async Task DelayedFadeInAsync(
            VisualElement guardTarget,
            VisualElement target,
            uint delayMs,
            uint fadeMs,
            int token,
            CancellationToken ct)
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

            if (ct.IsCancellationRequested || !IsCurrent(guardTarget, token))
            {
                return;
            }

            await target.FadeTo(1.0, fadeMs, EaseOutCubic);
        }

        public static async Task WaitForMeasuredAsync(VisualElement element, int timeoutMs = 100)
        {
            if (element == null)
            {
                return;
            }

            if (element.Width > 0 && element.Height > 0)
            {
                await Task.Yield();
                return;
            }

            var tcs = new TaskCompletionSource<bool>();
            void OnSizeChanged(object sender, EventArgs args)
            {
                if (element.Width > 0 && element.Height > 0)
                {
                    tcs.TrySetResult(true);
                }
            }

            element.SizeChanged += OnSizeChanged;
            try
            {
                if (element.Width > 0 && element.Height > 0)
                {
                    tcs.TrySetResult(true);
                }
                await Task.WhenAny(tcs.Task, Task.Delay(timeoutMs));
                await Task.Yield();
            }
            finally
            {
                element.SizeChanged -= OnSizeChanged;
            }
        }

        public static async Task ShowAsync(VisualElement backdrop, VisualElement content = null)
        {
            if (backdrop == null) return;

            ViewExtensions.CancelAnimations(backdrop);
            if (content != null)
            {
                ViewExtensions.CancelAnimations(content);
                content.Opacity = 1.0;
                content.Scale = 1.0;
                content.TranslationY = 0;
            }

            int gen = BeginGeneration(backdrop, out _);
            backdrop.Opacity = 0;
            backdrop.IsVisible = true;

            try
            {
                if (content != null)
                {
                    await WaitForMeasuredAsync(content, 90);
                    if (!IsCurrent(backdrop, gen)) return;

                    content.AnchorX = 0.5;
                    content.AnchorY = 0.5;
                    content.Scale = 0.94;
                    content.TranslationY = 10;

                    await Task.WhenAll(
                        backdrop.FadeTo(1.0, 250, EaseOutCubic),
                        content.ScaleTo(1.0, 270, EaseOutQuart),
                        content.TranslateTo(0, 0, 270, EaseOutQuart));
                }
                else
                {
                    await backdrop.FadeTo(1.0, 250, EaseOutCubic);
                }
            }
            catch
            {
            }
            finally
            {
                if (IsCurrent(backdrop, gen))
                {
                    EndGeneration(backdrop, gen);
                    backdrop.Opacity = 1.0;
                    if (content != null)
                    {
                        content.Opacity = 1.0;
                        content.Scale = 1.0;
                        content.TranslationY = 0;
                    }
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

            int gen = BeginGeneration(backdrop, out _);

            try
            {
                if (content != null)
                {
                    await Task.WhenAll(
                        backdrop.FadeTo(0.0, 220, EaseOutCubic),
                        content.ScaleTo(0.95, 220, EaseInOutCubic),
                        content.TranslateTo(0, 8, 220, EaseInOutCubic));
                }
                else
                {
                    await backdrop.FadeTo(0.0, 220, EaseOutCubic);
                }
            }
            catch
            {
            }
            finally
            {
                if (IsCurrent(backdrop, gen))
                {
                    EndGeneration(backdrop, gen);
                    backdrop.IsVisible = false;
                    backdrop.Opacity = 1.0;
                    if (content != null)
                    {
                        content.Opacity = 1.0;
                        content.Scale = 1.0;
                        content.TranslationY = 0;
                    }
                }
            }
        }

        public static async Task FadeInAsync(VisualElement element, uint durationMs = 220)
        {
            if (element == null) return;

            ViewExtensions.CancelAnimations(element);
            int gen = BeginGeneration(element, out _);
            element.Opacity = 0.0;
            try
            {
                await element.FadeTo(1.0, durationMs, EaseOutCubic);
            }
            catch
            {
            }
            finally
            {
                if (IsCurrent(element, gen))
                {
                    EndGeneration(element, gen);
                    element.Opacity = 1.0;
                }
            }
        }

        // Двусторонний кросс-слайд вкладок с разнесённой прозрачностью: старый текст гаснет до появления нового
        public static async Task CrossSlideSwapAsync(
            VisualElement viewport,
            VisualElement outgoing,
            VisualElement incoming,
            int direction,
            uint durationMs = 400,
            double maxDistance = 64)
        {
            if (incoming == null) return;
            var guardTarget = viewport ?? incoming;

            if (outgoing != null && outgoing != incoming)
            {
                ViewExtensions.CancelAnimations(outgoing);
                outgoing.InputTransparent = true;
                outgoing.IsVisible = true;
            }
            ViewExtensions.CancelAnimations(incoming);

            int gen = BeginGeneration(guardTarget, out var ct);
            int dir = direction >= 0 ? 1 : -1;

            incoming.Opacity = 0.0;
            incoming.TranslationX = dir * maxDistance;
            incoming.InputTransparent = false;
            incoming.IsVisible = true;

            try
            {
                await WaitForMeasuredAsync(incoming, 80);
                if (!IsCurrent(guardTarget, gen)) return;

                double width = viewport != null && viewport.Width > 0 ? viewport.Width : incoming.Width;
                double dx = width > 0 ? Math.Min(maxDistance, Math.Max(36, width * 0.18)) : maxDistance;
                incoming.TranslationX = dir * dx;

                if (outgoing != null && outgoing != incoming)
                {
                    uint outFadeMs = Math.Max(120, (uint)(durationMs * 0.43));
                    uint delayInMs = Math.Max(130, (uint)(durationMs * 0.47));
                    uint inFadeMs = Math.Max(140, durationMs - delayInMs);
                    uint outSlideMs = Math.Max(160, (uint)(durationMs * 0.94));

                    await Task.WhenAll(
                        outgoing.TranslateTo(-dir * dx, 0, outSlideMs, EaseInOutCubic),
                        outgoing.FadeTo(0.0, outFadeMs, EaseOutCubic),
                        incoming.TranslateTo(0, 0, durationMs, EaseOutQuart),
                        DelayedFadeInAsync(guardTarget, incoming, delayInMs, inFadeMs, gen, ct));
                }
                else
                {
                    await Task.WhenAll(
                        incoming.TranslateTo(0, 0, durationMs, EaseOutQuart),
                        incoming.FadeTo(1.0, (uint)(durationMs * 0.8), EaseOutCubic));
                }
            }
            catch
            {
            }
            finally
            {
                if (IsCurrent(guardTarget, gen))
                {
                    EndGeneration(guardTarget, gen);
                    incoming.TranslationX = 0;
                    incoming.Opacity = 1.0;
                    incoming.InputTransparent = false;
                    incoming.IsVisible = true;

                    if (outgoing != null && outgoing != incoming)
                    {
                        outgoing.IsVisible = false;
                        outgoing.TranslationX = 0;
                        outgoing.Opacity = 1.0;
                        outgoing.InputTransparent = false;
                    }
                }
            }
        }

        // Направленный сдвиг-замена для общего списка (уходящий контент -> смена данных -> входящий контент)
        public static async Task DirectionalReplaceAsync(
            VisualElement element,
            int direction,
            Action onMidpointSwitch = null,
            uint outMs = 170,
            uint inMs = 250,
            double maxDistance = 42)
        {
            if (element == null) return;

            ViewExtensions.CancelAnimations(element);
            int gen = BeginGeneration(element, out _);
            int dir = direction >= 0 ? 1 : -1;

            try
            {
                double dx = element.Width > 0 ? Math.Min(maxDistance, Math.Max(26, element.Width * 0.12)) : maxDistance;

                await Task.WhenAll(
                    element.TranslateTo(-dir * dx, 0, outMs, EaseOutCubic),
                    element.FadeTo(0.0, outMs, EaseOutCubic));

                if (!IsCurrent(element, gen)) return;

                onMidpointSwitch?.Invoke();
                await Task.Yield();
                if (!IsCurrent(element, gen)) return;

                element.TranslationX = dir * dx;
                await Task.WhenAll(
                    element.TranslateTo(0, 0, inMs, EaseOutQuart),
                    element.FadeTo(1.0, inMs, EaseOutCubic));
            }
            catch
            {
            }
            finally
            {
                if (IsCurrent(element, gen))
                {
                    EndGeneration(element, gen);
                    element.TranslationX = 0;
                    element.Opacity = 1.0;
                }
            }
        }
    }
}
