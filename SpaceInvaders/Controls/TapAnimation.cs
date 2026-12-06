using System;
using System.Windows.Input;
using SpaceInvaders.Services;
using Xamarin.Forms;

namespace SpaceInvaders.Controls
{
    // Присоединяемое поведение лёгкой упругой анимации нажатия для интерактивных пилюль и карточек
    public static class TapAnimation
    {
        public static readonly BindableProperty CommandProperty = BindableProperty.CreateAttached(
            "Command",
            typeof(ICommand),
            typeof(TapAnimation),
            null,
            propertyChanged: OnCommandChanged);

        public static readonly BindableProperty CommandParameterProperty = BindableProperty.CreateAttached(
            "CommandParameter",
            typeof(object),
            typeof(TapAnimation),
            null);

        public static readonly BindableProperty PressedScaleProperty = BindableProperty.CreateAttached(
            "PressedScale",
            typeof(double),
            typeof(TapAnimation),
            0.96d);

        public static readonly BindableProperty SuppressSoundProperty = BindableProperty.CreateAttached(
            "SuppressSound",
            typeof(bool),
            typeof(TapAnimation),
            false);

        private static readonly BindableProperty RecognizerAttachedProperty = BindableProperty.CreateAttached(
            "RecognizerAttached",
            typeof(bool),
            typeof(TapAnimation),
            false);

        private static readonly BindableProperty IsBusyProperty = BindableProperty.CreateAttached(
            "IsBusy",
            typeof(bool),
            typeof(TapAnimation),
            false);

        public static ICommand GetCommand(BindableObject view) => (ICommand)view.GetValue(CommandProperty);
        public static void SetCommand(BindableObject view, ICommand value) => view.SetValue(CommandProperty, value);

        public static object GetCommandParameter(BindableObject view) => view.GetValue(CommandParameterProperty);
        public static void SetCommandParameter(BindableObject view, object value) => view.SetValue(CommandParameterProperty, value);

        public static double GetPressedScale(BindableObject view) => (double)view.GetValue(PressedScaleProperty);
        public static void SetPressedScale(BindableObject view, double value) => view.SetValue(PressedScaleProperty, value);

        public static bool GetSuppressSound(BindableObject view) => (bool)view.GetValue(SuppressSoundProperty);
        public static void SetSuppressSound(BindableObject view, bool value) => view.SetValue(SuppressSoundProperty, value);

        private static void OnCommandChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (!(bindable is View view)) return;

            if ((bool)view.GetValue(RecognizerAttachedProperty))
            {
                return;
            }

            view.SetValue(RecognizerAttachedProperty, true);
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (sender, args) => await HandleTapAsync(view);
            view.GestureRecognizers.Add(tap);

            view.PropertyChanged += (s, e) =>
            {
                if ((e.PropertyName == VisualElement.IsVisibleProperty.PropertyName && !view.IsVisible) ||
                    e.PropertyName == nameof(Element.Parent))
                {
                    ViewExtensions.CancelAnimations(view);
                    view.Scale = 1.0;
                    view.SetValue(IsBusyProperty, false);
                }
            };
        }

        private static async System.Threading.Tasks.Task HandleTapAsync(View view)
        {
            if (view == null || (bool)view.GetValue(IsBusyProperty))
            {
                return;
            }

            var command = GetCommand(view);
            var parameter = GetCommandParameter(view);
            if (!view.IsEnabled || command == null || !command.CanExecute(parameter))
            {
                // Нажатие по заблокированной карточке/кнопке — короткий звук отказа
                ClickSounds.Play(ClickSoundKind.Blocked);
                return;
            }

            // Звук в момент касания, до анимации
            if (!GetSuppressSound(view))
            {
                ClickSounds.Play(ClickSoundKind.Tap);
            }

            view.SetValue(IsBusyProperty, true);
            double scale = GetPressedScale(view);
            try
            {
                await view.ScaleTo(scale, 70, OverlayAnimator.EaseOutCubic);

                if (view.IsEnabled && view.IsVisible && view.Parent != null && command.CanExecute(parameter))
                {
                    command.Execute(parameter);
                }

                if (view.IsVisible && view.Parent != null)
                {
                    await view.ScaleTo(1.0, 95, OverlayAnimator.EaseOutQuart);
                }
            }
            catch
            {
            }
            finally
            {
                view.Scale = 1.0;
                view.SetValue(IsBusyProperty, false);
            }
        }
    }
}
