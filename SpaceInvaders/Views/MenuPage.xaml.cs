using System;
using SkiaSharp.Views.Forms;
using SpaceInvaders.Controls;
using SpaceInvaders.Models;
using SpaceInvaders.Services;
using SpaceInvaders.ViewModels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views
{
    // Полноэкранное главное меню с живым космосом, 7 кнопками и встроенными стеклянными диалогами
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class MenuPage : ContentPage
    {
        private const double VersionTapWindowSeconds = 2.5;

        private readonly MenuViewModel _viewModel;
        private readonly INavigationService _navigation;
        private readonly IUpdateService _updateService;
        private bool _isNavigating;
        private bool _isCheckingUpdates;
        private int _versionTapCount;
        private DateTime _lastVersionTap;

        private bool HasActiveOverlay =>
            NewGameConfirmOverlay.IsVisible ||
            TutorialPromptOverlay.IsVisible ||
            DebugAlertOverlay.IsVisible;

        public MenuPage()
        {
            InitializeComponent();
            NavigationPage.SetHasNavigationBar(this, false);
            Shell.SetNavBarIsVisible(this, false);

            _navigation = App.GetService<INavigationService>() ?? new NavigationService();
            _updateService = App.GetService<IUpdateService>();
            _viewModel = App.GetService<MenuViewModel>() ?? new MenuViewModel();
            BindingContext = _viewModel;

            _viewModel.RequestInvalidateBackground += OnRequestInvalidateBackground;
            _viewModel.RequestContinueEndless += OnRequestContinueEndless;
            _viewModel.RequestStartFreshEndless += OnRequestStartFreshEndless;
            _viewModel.RequestShowNewGameConfirm += OnRequestShowNewGameConfirm;
            _viewModel.RequestStartTutorialIntro += OnRequestStartTutorialIntro;
            _viewModel.RequestContinueTutorial += OnRequestContinueTutorial;
            _viewModel.RequestShowTutorialPrompt += OnRequestShowTutorialPrompt;
            _viewModel.RequestOpenScores += OnRequestOpenScores;
            _viewModel.RequestOpenSettings += OnRequestOpenSettings;
            _viewModel.RequestOpenAbout += OnRequestOpenAbout;
            _viewModel.RequestOpenDebugMenu += OnRequestOpenDebugMenu;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            _isNavigating = false;
            RootGrid.Opacity = 1;
            _viewModel.StartBackgroundLoop();
            await _viewModel.RefreshStateAsync();
            CheckUpdatesInBackgroundAsync();
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            _viewModel.StopBackgroundLoop();
        }

        // Аппаратная кнопка «Назад» плавно закрывает активное встроенное стеклянное окно
        protected override bool OnBackButtonPressed()
        {
            if (DebugAlertOverlay.IsVisible)
            {
                _ = OverlayAnimator.HideAsync(DebugAlertOverlay, DebugAlertCard);
                return true;
            }

            if (NewGameConfirmOverlay.IsVisible)
            {
                _ = OverlayAnimator.HideAsync(NewGameConfirmOverlay, NewGameConfirmCard);
                return true;
            }

            if (TutorialPromptOverlay.IsVisible)
            {
                _ = OverlayAnimator.HideAsync(TutorialPromptOverlay, TutorialPromptCard);
                return true;
            }

            return base.OnBackButtonPressed();
        }

        private async void CheckUpdatesInBackgroundAsync()
        {
            if (_updateService == null || _isCheckingUpdates || !_updateService.ShouldAutoCheckOnMenuAppear())
            {
                return;
            }

            _isCheckingUpdates = true;
            try
            {
                var result = await _updateService.CheckForUpdatesAsync();
                _updateService.MarkAutoCheckAttempted();

                if (result.Status != UpdateCheckStatus.UpdateAvailable || result.UpdateInfo == null)
                {
                    return;
                }

                if (_isNavigating || HasActiveOverlay || (Shell.Current != null && Shell.Current.CurrentPage != this))
                {
                    return;
                }

                var nav = Shell.Current?.Navigation ?? Navigation;
                if (nav?.ModalStack != null && nav.ModalStack.Count > 0)
                {
                    return;
                }

                await _navigation.PushUpdateModalAsync(result.UpdateInfo);
            }
            catch
            {
                // Тихо игнорируем фоновые сетевые ошибки, чтобы не мешать офлайн-игре
            }
            finally
            {
                _isCheckingUpdates = false;
            }
        }

        private void OnRequestInvalidateBackground()
        {
            Device.BeginInvokeOnMainThread(() =>
            {
                MenuBgCanvas?.InvalidateSurface();
            });
        }

        private void OnPaintBackground(object sender, SKPaintSurfaceEventArgs e)
        {
            _viewModel.DrawBackground(e.Surface.Canvas, e.Info.Width, e.Info.Height);
        }

        private async void OnRequestContinueEndless()
        {
            if (_isNavigating || HasActiveOverlay) return;
            _isNavigating = true;

            await RootGrid.FadeTo(0, 170, Easing.CubicOut);
            await _navigation.PushGameAsync(isTutorial: false, showCompletionModal: false);
        }

        private async void OnRequestStartFreshEndless()
        {
            if (_isNavigating) return;
            _isNavigating = true;

            NewGameConfirmOverlay.IsVisible = false;
            await RootGrid.FadeTo(0, 170, Easing.CubicOut);
            await _navigation.PushGameAsync(isTutorial: false, showCompletionModal: false);
        }

        private async void OnRequestShowNewGameConfirm()
        {
            if (_isNavigating || HasActiveOverlay) return;
            await OverlayAnimator.ShowAsync(NewGameConfirmOverlay, NewGameConfirmCard);
        }

        private async void OnConfirmNewGameClicked(object sender, EventArgs e)
        {
            if (_isNavigating) return;
            await _viewModel.ConfirmStartFreshEndlessAsync();
        }

        private async void OnCancelNewGameClicked(object sender, EventArgs e)
        {
            await OverlayAnimator.HideAsync(NewGameConfirmOverlay, NewGameConfirmCard);
        }

        private async void OnRequestStartTutorialIntro()
        {
            if (_isNavigating) return;
            _isNavigating = true;

            TutorialPromptOverlay.IsVisible = false;
            await RootGrid.FadeTo(0, 170, Easing.CubicOut);
            await _navigation.PushIntroAsync();
        }

        private async void OnRequestContinueTutorial()
        {
            if (_isNavigating) return;
            _isNavigating = true;

            TutorialPromptOverlay.IsVisible = false;
            await RootGrid.FadeTo(0, 170, Easing.CubicOut);
            await _navigation.PushGameAsync(isTutorial: true, showCompletionModal: false);
        }

        private async void OnRequestShowTutorialPrompt()
        {
            if (_isNavigating || HasActiveOverlay) return;
            await OverlayAnimator.ShowAsync(TutorialPromptOverlay, TutorialPromptCard);
        }

        private void OnTutorialContinueClicked(object sender, EventArgs e)
        {
            if (_isNavigating) return;
            _viewModel.ConfirmContinueTutorial();
        }

        private async void OnTutorialRestartClicked(object sender, EventArgs e)
        {
            if (_isNavigating) return;
            await _viewModel.ConfirmRestartTutorialFromPrologueAsync();
        }

        private async void OnTutorialCancelClicked(object sender, EventArgs e)
        {
            await OverlayAnimator.HideAsync(TutorialPromptOverlay, TutorialPromptCard);
        }

        private async void OnRequestOpenScores()
        {
            if (_isNavigating || HasActiveOverlay) return;
            _isNavigating = true;
            try
            {
                await _navigation.PushScoresAsync();
            }
            finally
            {
                _isNavigating = false;
            }
        }

        private async void OnRequestOpenSettings()
        {
            if (_isNavigating || HasActiveOverlay) return;
            _isNavigating = true;
            try
            {
                await _navigation.PushSettingsAsync();
            }
            finally
            {
                _isNavigating = false;
            }
        }

        private async void OnRequestOpenAbout()
        {
            if (_isNavigating || HasActiveOverlay) return;
            _isNavigating = true;
            try
            {
                await _navigation.PushAboutAsync();
            }
            finally
            {
                _isNavigating = false;
            }
        }

        private async void OnRequestOpenDebugMenu()
        {
            if (_isNavigating || HasActiveOverlay) return;
            _isNavigating = true;
            try
            {
                await _navigation.PushDebugMenuAsync();
            }
            finally
            {
                _isNavigating = false;
            }
        }

        // 7 быстрых тапов по версии переключают скрытый режим разработчика со стеклянным уведомлением
        private async void OnVersionTapped(object sender, EventArgs e)
        {
            if (_isNavigating || HasActiveOverlay) return;

            var now = DateTime.UtcNow;
            if (_versionTapCount == 0 || (now - _lastVersionTap).TotalSeconds > VersionTapWindowSeconds)
            {
                _versionTapCount = 1;
            }
            else
            {
                _versionTapCount++;
            }
            _lastVersionTap = now;

            if (_versionTapCount < 7)
            {
                return;
            }

            _versionTapCount = 0;
            bool enabled = !DebugSettings.Enabled;
            DebugSettings.Enabled = enabled;
            _viewModel.NotifyDebugChanged();
            _viewModel.PrepareDebugToggleMessage(enabled);

            await OverlayAnimator.ShowAsync(DebugAlertOverlay, DebugAlertCard);
        }

        private async void OnDebugAlertOkClicked(object sender, EventArgs e)
        {
            await OverlayAnimator.HideAsync(DebugAlertOverlay, DebugAlertCard);
        }
    }
}
