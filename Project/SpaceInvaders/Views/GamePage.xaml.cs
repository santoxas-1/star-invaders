using System;
using SkiaSharp.Views.Forms;
using SpaceInvaders.ViewModels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views
{
    // Экран игры (уровень 2) с холстом SkiaSharp и обработкой ввода
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class GamePage : ContentPage
    {
        private readonly GameViewModel _viewModel;

        public GamePage()
        {
            InitializeComponent();

            _viewModel = (App.Services?.GetService(typeof(GameViewModel)) as GameViewModel) ?? new GameViewModel();
            BindingContext = _viewModel;

            // Запрос перерисовки поверхности от ViewModel
            _viewModel.RequestInvalidateSurface += OnRequestInvalidateSurface;
        }

        // Запуск игрового цикла и проверка сохранённого черновика при переходе на страницу
        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (_viewModel != null)
            {
                await _viewModel.TryRestoreDraftAsync();
                _viewModel.StartGameLoop();
            }
        }

        // Остановка игрового цикла и автосохранение черновика при уходе со страницы
        protected override async void OnDisappearing()
        {
            base.OnDisappearing();
            if (_viewModel != null)
            {
                _viewModel.StopGameLoop();
                await _viewModel.SaveDraftAsync();
            }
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

        // Прямое сенсорное управление кораблем через SkiaSharp Touch
        private void OnCanvasTouch(object sender, SKTouchEventArgs e)
        {
            if (e.ActionType == SKTouchAction.Pressed || e.ActionType == SKTouchAction.Moved)
            {
                if (GameCanvas.CanvasSize.Width > 0 && GameCanvas.CanvasSize.Height > 0)
                {
                    _viewModel?.OnCanvasTouch(e.Location.X, GameCanvas.CanvasSize.Width, GameCanvas.CanvasSize.Height);
                }
                e.Handled = true;
            }
        }

        // Перемещение корабля пальцем по холсту (жест перетаскивания Pan)
        private void OnPanUpdated(object sender, PanUpdatedEventArgs e)
        {
            if (e.StatusType == GestureStatus.Running || e.StatusType == GestureStatus.Started)
            {
                double canvasWidth = GameCanvas.Width;
                if (canvasWidth > 0)
                {
                    double touchX = e.TotalX + (canvasWidth / 2);
                    _viewModel?.OnPan(touchX, canvasWidth);
                }
            }
        }

        // Зажатие кнопки "Влево"
        private void OnLeftPressed(object sender, EventArgs e)
        {
            _viewModel?.StartMoveLeft();
        }

        // Отпускание кнопки "Влево"
        private void OnLeftReleased(object sender, EventArgs e)
        {
            _viewModel?.StopMoveLeft();
        }

        // Зажатие кнопки "Вправо"
        private void OnRightPressed(object sender, EventArgs e)
        {
            _viewModel?.StartMoveRight();
        }

        // Отпускание кнопки "Вправо"
        private void OnRightReleased(object sender, EventArgs e)
        {
            _viewModel?.StopMoveRight();
        }
    }
}