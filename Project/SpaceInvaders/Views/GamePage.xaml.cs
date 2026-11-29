using System;
using System.Collections.Generic;
using SkiaSharp;
using SkiaSharp.Views.Forms;
using SpaceInvaders.ViewModels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views
{
    // Полноэкранный игровой экран со SkiaSharp и сенсорным управлением (до 2 пальцев)
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class GamePage : ContentPage
    {
        private readonly GameViewModel _viewModel;
        private readonly Dictionary<long, SKPoint> _activeTouches = new Dictionary<long, SKPoint>();

        public GamePage()
        {
            InitializeComponent();
            NavigationPage.SetHasNavigationBar(this, false);

            _viewModel = new GameViewModel();
            BindingContext = _viewModel;

            // Запрос перерисовки поверхности от ViewModel
            _viewModel.RequestInvalidateSurface += OnRequestInvalidateSurface;
        }

        // Запуск базовой анимации прилёта и игрового цикла при отображении страницы
        protected override void OnAppearing()
        {
            base.OnAppearing();
            _viewModel?.StartArrivalAnimation();
            _viewModel?.StartGameLoop();
        }

        // Остановка игрового цикла при уходе со страницы
        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            _activeTouches.Clear();
            _viewModel?.ResetMoveTarget();
            _viewModel?.StopGameLoop();
        }

        // Потокобезопасный вызов перерисовки холста
        private void OnRequestInvalidateSurface()
        {
            Device.BeginInvokeOnMainThread(() =>
            {
                GameCanvas?.InvalidateSurface();
            });
        }

        // Отрисовка кадра на поверхности холста
        private void OnPaintSurface(object sender, SKPaintSurfaceEventArgs e)
        {
            _viewModel?.Draw(e.Surface.Canvas, e.Info.Width, e.Info.Height);
        }

        // Сенсорное управление одним кораблём любым из двух активных пальцев без телепортации
        private void OnCanvasTouch(object sender, SKTouchEventArgs e)
        {
            switch (e.ActionType)
            {
                case SKTouchAction.Pressed:
                    if (_activeTouches.Count < 2 || _activeTouches.ContainsKey(e.Id))
                    {
                        _activeTouches[e.Id] = e.Location;
                    }
                    e.Handled = true;
                    break;

                case SKTouchAction.Moved:
                    if (_activeTouches.TryGetValue(e.Id, out SKPoint prev))
                    {
                        if (GameCanvas.CanvasSize.Width > 0 && GameCanvas.CanvasSize.Height > 0)
                        {
                            float dx = e.Location.X - prev.X;
                            float dy = e.Location.Y - prev.Y;
                            _viewModel?.MovePlayerDelta(dx, dy, GameCanvas.CanvasSize.Width, GameCanvas.CanvasSize.Height);
                        }
                        _activeTouches[e.Id] = e.Location;
                    }
                    e.Handled = true;
                    break;

                case SKTouchAction.Released:
                case SKTouchAction.Cancelled:
                    _activeTouches.Remove(e.Id);
                    if (_activeTouches.Count == 0)
                    {
                        _viewModel?.ResetMoveTarget();
                    }
                    e.Handled = true;
                    break;
            }
        }
    }
}
