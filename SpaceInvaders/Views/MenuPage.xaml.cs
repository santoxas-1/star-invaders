using System;
using System.Threading.Tasks;
using SkiaSharp.Views.Forms;
using SpaceInvaders.Controls;
using SpaceInvaders.Models;
using SpaceInvaders.Services;
using SpaceInvaders.ViewModels;
using SpaceInvaders.Views.Panels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views
{
    // Полноэкранное главное меню с живым космосом, 7 кнопками и выезжающими снизу панелями
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class MenuPage : ContentPage
    {
        private const double VersionTapWindowSeconds = 2.5;

        private readonly MenuViewModel _viewModel;
        private readonly INavigationService _navigation;
        private readonly IUpdateService _updateService;
        private readonly SlidePanelHost _panelHost;
        private bool _isNavigating;
        private bool _isConfirmActionBusy;
        private bool _isPreviewOpening;
        private bool _isCheckingUpdates;
        private int _versionTapCount;
        private DateTime _lastVersionTap;

        private bool HasActiveOverlay =>
            (_panelHost?.IsOpen ?? false) ||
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

            _panelHost = new SlidePanelHost(MenuContentGrid, PanelHostGrid, active =>
            {
                _viewModel.SetPanelOverlayActive(active, pulseStars: true);
            });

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
            _isConfirmActionBusy = false;
            _isPreviewOpening = false;
            RootGrid.Opacity = 1;
            App.GetService<IMusicService>()?.PlayMenuLoop();
            _viewModel.StartBackgroundLoop();
            await _viewModel.RefreshStateAsync();
            CheckUpdatesInBackgroundAsync();
        }

        public void HandleAppResumed()
        {
            if (PanelHostGrid?.Children != null)
            {
                foreach (var child in PanelHostGrid.Children)
                {
                    if (child is UpdatePromptPanelView updatePanel && child.IsVisible && child.Opacity > 0.5)
                    {
                        updatePanel.HandleAppResumed();
                    }
                }
            }
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            _viewModel.StopBackgroundLoop();
        }

        // Аппаратная кнопка «Назад» плавно закрывает активную выдвинутую панель или диалог
        protected override bool OnBackButtonPressed()
        {
            if (_isNavigating || _isConfirmActionBusy)
            {
                return true;
            }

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

            if (_panelHost != null && _panelHost.HandleBackPressed())
            {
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

                await _panelHost.PushAsync(new UpdatePromptPanelView(result.UpdateInfo, () => _ = _panelHost.PopAsync()));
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
            if (Device.IsInvokeRequired)
            {
                Device.BeginInvokeOnMainThread(() => MenuBgCanvas?.InvalidateSurface());
            }
            else
            {
                MenuBgCanvas?.InvalidateSurface();
            }
        }

        private void OnPaintBackground(object sender, SKPaintSurfaceEventArgs e)
        {
            _viewModel.DrawBackground(e.Surface.Canvas, e.Info.Width, e.Info.Height);
        }

        private async Task FadeOutToLaunchAsync()
        {
            _viewModel.TriggerLaunchStarImpulse();
            await RootGrid.FadeTo(0, 260, OverlayAnimator.EaseOutCubic);
        }

        private async void OnRequestContinueEndless()
        {
            if (_isNavigating || HasActiveOverlay) return;
            _isNavigating = true;

            await FadeOutToLaunchAsync();
            await _navigation.PushGameAsync(isTutorial: false, showCompletionModal: false);
        }

        private async void OnRequestStartFreshEndless()
        {
            if (_isNavigating) return;
            _isNavigating = true;

            await FadeOutToLaunchAsync();
            NewGameConfirmOverlay.IsVisible = false;
            await _navigation.PushGameAsync(isTutorial: false, showCompletionModal: false);
        }

        private async void OnRequestShowNewGameConfirm()
        {
            if (_isNavigating || HasActiveOverlay) return;
            await OverlayAnimator.ShowAsync(NewGameConfirmOverlay, NewGameConfirmCard);
        }

        private async void OnConfirmNewGameClicked(object sender, EventArgs e)
        {
            if (_isNavigating || _isConfirmActionBusy || OverlayAnimator.IsAnimating(NewGameConfirmOverlay)) return;
            _isConfirmActionBusy = true;
            try
            {
                await _viewModel.ConfirmStartFreshEndlessAsync();
            }
            finally
            {
                if (!_isNavigating)
                {
                    _isConfirmActionBusy = false;
                }
            }
        }

        private async void OnCancelNewGameClicked(object sender, EventArgs e)
        {
            if (_isNavigating || _isConfirmActionBusy) return;
            await OverlayAnimator.HideAsync(NewGameConfirmOverlay, NewGameConfirmCard);
        }

        private async void OnRequestStartTutorialIntro()
        {
            if (_isNavigating) return;
            _isNavigating = true;

            await FadeOutToLaunchAsync();
            TutorialPromptOverlay.IsVisible = false;
            await _navigation.PushIntroAsync();
        }

        private async void OnRequestContinueTutorial()
        {
            if (_isNavigating) return;
            _isNavigating = true;

            await FadeOutToLaunchAsync();
            TutorialPromptOverlay.IsVisible = false;
            await _navigation.PushGameAsync(isTutorial: true, showCompletionModal: false);
        }

        private async void OnRequestShowTutorialPrompt()
        {
            if (_isNavigating || HasActiveOverlay) return;
            await OverlayAnimator.ShowAsync(TutorialPromptOverlay, TutorialPromptCard);
        }

        private void OnTutorialContinueClicked(object sender, EventArgs e)
        {
            if (_isNavigating || _isConfirmActionBusy || OverlayAnimator.IsAnimating(TutorialPromptOverlay)) return;
            _viewModel.ConfirmContinueTutorial();
        }

        private async void OnTutorialRestartClicked(object sender, EventArgs e)
        {
            if (_isNavigating || _isConfirmActionBusy || OverlayAnimator.IsAnimating(TutorialPromptOverlay)) return;
            _isConfirmActionBusy = true;
            try
            {
                await _viewModel.ConfirmRestartTutorialFromPrologueAsync();
            }
            finally
            {
                if (!_isNavigating)
                {
                    _isConfirmActionBusy = false;
                }
            }
        }

        private async void OnTutorialCancelClicked(object sender, EventArgs e)
        {
            if (_isNavigating || _isConfirmActionBusy) return;
            await OverlayAnimator.HideAsync(TutorialPromptOverlay, TutorialPromptCard);
        }

        private async void OnRequestOpenScores()
        {
            if (_isNavigating || HasActiveOverlay) return;
            await _panelHost.PushAsync(new ScoresPanelView(() => _ = _panelHost.PopAsync()));
        }

        private async void OnRequestOpenSettings()
        {
            if (_isNavigating || HasActiveOverlay) return;
            await _panelHost.PushAsync(new SettingsPanelView(async () =>
            {
                await _panelHost.PopAsync();
                await _viewModel.RefreshStateAsync();
            }));
        }

        private async void OnRequestOpenAbout()
        {
            if (_isNavigating || HasActiveOverlay) return;
            await _panelHost.PushAsync(new AboutPanelView(
                onClose: () => _ = _panelHost.PopAsync(),
                onOpenUpdatePrompt: info =>
                {
                    if (info != null)
                    {
                        _ = _panelHost.PushAsync(new UpdatePromptPanelView(info, () => _ = _panelHost.PopAsync()));
                    }
                }));
        }

        private async void OnRequestOpenDebugMenu()
        {
            if (_isNavigating || HasActiveOverlay) return;
            await _panelHost.PushAsync(new DebugMenuPanelView(
                onBack: () => _ = _panelHost.PopAsync(),
                onOpenTutorial: () =>
                {
                    _ = _panelHost.PushAsync(
                        new DebugTutorialPanelView(
                            onBack: () => _ = _panelHost.PopAsync(),
                            onJump: async moment =>
                            {
                                if (_isNavigating) return;
                                _isNavigating = true;
                                await FadeOutToLaunchAsync();
                                _panelHost.ResetImmediate();
                                await _navigation.PushGameAsync(true, false, moment);
                            },
                            onPreviewSlide: async (isEpilogue, slideIndex) =>
                            {
                                if (_isNavigating || _isPreviewOpening) return;
                                _isPreviewOpening = true;
                                try
                                {
                                    await _navigation.PushIntroAsync(isEpilogue, slideIndex, isPreview: true);
                                }
                                finally
                                {
                                    _isPreviewOpening = false;
                                }
                            }),
                        SlidePanelTransition.Horizontal);
                },
                onLaunchEndless: async (wave, seed, formation) =>
                {
                    if (_isNavigating) return;
                    _isNavigating = true;
                    DebugSettings.SetPendingEndlessLaunch(wave, seed, formation);
                    await FadeOutToLaunchAsync();
                    _panelHost.ResetImmediate();
                    await _navigation.PushGameAsync(false, false, null);
                },
                onLaunchSectorDebug: async (mode, layer, loopIndex, seed) =>
                {
                    if (_isNavigating) return;
                    _isNavigating = true;
                    DebugSettings.SetPendingSectorMapLaunch(mode, layer, loopIndex, seed);
                    await FadeOutToLaunchAsync();
                    _panelHost.ResetImmediate();
                    await _navigation.PushGameAsync(false, false, null);
                },
                onOpenShop: () =>
                {
                    _ = _panelHost.PushAsync(new ShopPanelView(() => _ = _panelHost.PopAsync()));
                }));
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
