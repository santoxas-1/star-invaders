using System;
using System.Collections.Generic;
using SkiaSharp;
using SkiaSharp.Views.Forms;
using SpaceInvaders.Models;
using SpaceInvaders.Rendering;
using SpaceInvaders.Services;
using SpaceInvaders.ViewModels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views
{
    // Полноэкранный игровой экран со SkiaSharp, HUD, паузой и сенсорным управлением (до 2 пальцев)
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class GamePage : ContentPage
    {
        private readonly GameViewModel _viewModel;
        private readonly INavigationService _navigation;
        private readonly Dictionary<long, SKPoint> _activeTouches = new Dictionary<long, SKPoint>();
        private bool _isTransitioning;
        private bool _wasPauseHighlighted;
        private bool _sessionStarted;

        public GamePage() : this(true, false, null)
        {
        }

        public GamePage(bool isTutorial, bool showCompletionModal = false, DebugMoment? initialMoment = null)
        {
            InitializeComponent();
            NavigationPage.SetHasNavigationBar(this, false);

            _navigation = App.GetService<INavigationService>() ?? new NavigationService();
            _viewModel = new GameViewModel(isTutorial, showCompletionModal);
            BindingContext = _viewModel;

            _viewModel.RequestInvalidateSurface += OnRequestInvalidateSurface;
            _viewModel.RequestOpenEpilogue += OnRequestOpenEpilogue;
            _viewModel.RequestGoToMainMenu += OnRequestGoToMainMenu;
            _viewModel.RequestOpenSettings += OnRequestOpenSettings;
            _viewModel.RequestOpenDebugMenu += OnRequestOpenDebugMenu;

            if (initialMoment.HasValue)
            {
                _sessionStarted = true;
                _viewModel.JumpToMoment(initialMoment.Value);
            }
        }

        // Запуск базовой анимации прилёта при первом появлении и возобновление игрового цикла
        protected override void OnAppearing()
        {
            base.OnAppearing();
            _isTransitioning = false;
            RootGrid.Opacity = 1;
            _viewModel?.RefreshDebugState();
            if (!_sessionStarted)
            {
                _sessionStarted = true;
                _viewModel?.StartArrivalAnimation();
            }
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

        // Кнопка «Назад» на телефоне ставит бой на паузу вместо мгновенного выхода
        protected override bool OnBackButtonPressed()
        {
            if (_viewModel != null && _viewModel.ShowPauseButton)
            {
                _viewModel.TriggerAutoPause();
                return true;
            }
            return base.OnBackButtonPressed();
        }

        // Вызывается из App.OnSleep при сворачивании приложения
        public void HandleAppSleep()
        {
            _activeTouches.Clear();
            _viewModel?.TriggerAutoPause();
        }

        private void OnRequestInvalidateSurface()
        {
            Device.BeginInvokeOnMainThread(() =>
            {
                GameCanvas?.InvalidateSurface();
                if (_viewModel != null && _viewModel.ShowDialogBar)
                {
                    HudAiCanvas?.InvalidateSurface();
                }

                bool highlightPause = _viewModel != null && _viewModel.HighlightPauseButton;
                if (highlightPause)
                {
                    double blink = 0.35 + 0.65 * Math.Abs(Math.Sin(_viewModel.Renderer.AnimTime * 7.5));
                    BtnPause.BorderColor = Color.FromRgba(255, 200, 35, (int)(blink * 255));
                    GearIconCanvas?.InvalidateSurface();
                }
                else if (_wasPauseHighlighted)
                {
                    BtnPause.BorderColor = Color.FromHex("#66BAE6FD");
                    GearIconCanvas?.InvalidateSurface();
                }
                _wasPauseHighlighted = highlightPause;
            });
        }

        private void OnPaintSurface(object sender, SKPaintSurfaceEventArgs e)
        {
            _viewModel?.Draw(e.Surface.Canvas, e.Info.Width, e.Info.Height);
        }

        private void OnPaintGearIcon(object sender, SKPaintSurfaceEventArgs e)
        {
            bool highlight = _viewModel != null && _viewModel.HighlightPauseButton;
            DrawGear(e, highlight);
        }

        private void OnPaintSettingsGearIcon(object sender, SKPaintSurfaceEventArgs e)
        {
            DrawGear(e, false);
        }

        // Общая отрисовка шестерёнки для паузы и кнопки настроек
        private void DrawGear(SKPaintSurfaceEventArgs e, bool highlight)
        {
            float animTime = _viewModel != null ? _viewModel.Renderer.AnimTime : 0f;
            GameRenderer.DrawGearIcon(e.Surface.Canvas, e.Info.Width, e.Info.Height, highlight, animTime);
        }

        private void OnPaintAiAvatar(object sender, SKPaintSurfaceEventArgs e)
        {
            if (_viewModel == null) return;
            GameRenderer.DrawAiAvatar(
                e.Surface.Canvas,
                e.Info.Width,
                e.Info.Height,
                _viewModel.DialogMood,
                _viewModel.Renderer.AnimTime);
        }

        // Переход к 2 слайдам эпилога на станции после гиперпрыжка
        private async void OnRequestOpenEpilogue()
        {
            if (_isTransitioning) return;
            _isTransitioning = true;

            await RootGrid.FadeTo(0, 180, Easing.CubicOut);
            await _navigation.ReplaceTopWithIntroAsync(true);
        }

        // Выход на главный экран из меню паузы или поражения
        private async void OnRequestGoToMainMenu()
        {
            if (_isTransitioning) return;
            _isTransitioning = true;

            _viewModel?.StopGameLoop();
            await RootGrid.FadeTo(0, 150, Easing.CubicOut);
            await _navigation.PopToRootAsync(false);
        }

        // Открытие экрана настроек поверх текущей игры на паузе
        private async void OnRequestOpenSettings()
        {
            if (_isTransitioning) return;
            await _navigation.PushSettingsAsync();
        }

        // Открытие меню разработчика поверх текущей игры на паузе
        private async void OnRequestOpenDebugMenu()
        {
            if (_isTransitioning) return;
            await _navigation.PushDebugMenuAsync(_viewModel);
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
                        _viewModel?.NotifyTouchPressed();
                    }
                    e.Handled = true;
                    break;

                case SKTouchAction.Moved:
                    if (!e.InContact)
                    {
                        _activeTouches.Remove(e.Id);
                        if (_activeTouches.Count == 0)
                        {
                            _viewModel?.ResetMoveTarget();
                        }
                    }
                    else if (_activeTouches.TryGetValue(e.Id, out SKPoint prev))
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
                case SKTouchAction.Exited:
                    _activeTouches.Remove(e.Id);
                    if (_activeTouches.Count == 0 || !e.InContact)
                    {
                        _activeTouches.Clear();
                        _viewModel?.ResetMoveTarget();
                    }
                    e.Handled = true;
                    break;
            }
        }
    }
}
