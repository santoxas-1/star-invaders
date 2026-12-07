using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;
using SkiaSharp;
using SkiaSharp.Views.Forms;
using SpaceInvaders.Controls;
using SpaceInvaders.Models;
using SpaceInvaders.Rendering;
using SpaceInvaders.Rendering.Game;
using SpaceInvaders.Services;
using SpaceInvaders.ViewModels;
using SpaceInvaders.Views.Panels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views
{
    // Полноэкранный игровой экран со SkiaSharp, HUD, паузой, черновиком и сенсорным управлением
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class GamePage : ContentPage, IQueryAttributable
    {
        private GameViewModel _viewModel;
        private readonly INavigationService _navigation;
        private readonly SlidePanelHost _pausePanelHost;
        private readonly SlidePanelHost _stationShopHost;
        private readonly Dictionary<long, SKPoint> _activeTouches = new Dictionary<long, SKPoint>();
        private long? _activeMapTouchId;
        private bool _isTransitioning;
        private bool _isPauseShopOpen;
        private bool _musicInitializedForSession;
        private bool _lastIsMapScreenVisible;
        private bool _wasPauseHighlighted;
        private bool _sessionStarted;
        private bool _showCompletionModal;
        private DebugMoment? _initialMoment;
        private double _scoreCapsuleWidth = -1;

        public GamePage()
        {
            InitializeComponent();
            NavigationPage.SetHasNavigationBar(this, false);
            Shell.SetNavBarIsVisible(this, false);

            _navigation = App.GetService<INavigationService>() ?? new NavigationService();
            _pausePanelHost = new SlidePanelHost(PauseScrollView, PausePanelHostGrid);
            _stationShopHost = new SlidePanelHost(GameStageGrid, StationShopHostGrid);
        }

        public GamePage(bool isTutorial, bool showCompletionModal = false, DebugMoment? initialMoment = null) : this()
        {
            InitializeGame(isTutorial, showCompletionModal, initialMoment);
        }

        protected override void OnSizeAllocated(double width, double height)
        {
            base.OnSizeAllocated(width, height);
            ApplyScoreCapsuleMetrics(width);
        }

        // Окно очков повторяет капсулу жетонов боевого HUD: та же геометрия в 360-единицах канваса,
        // поэтому на любом экране плашки совпадают по высоте, скруглению, ширине и размеру шрифта
        private void ApplyScoreCapsuleMetrics(double pageWidth)
        {
            if (ScoreBadge == null || LblScore == null || pageWidth <= 0)
            {
                return;
            }

            if (Math.Abs(pageWidth - _scoreCapsuleWidth) < 0.5)
            {
                return;
            }

            _scoreCapsuleWidth = pageWidth;

            const double rightMarginDp = 10.0;
            double unit = pageWidth / GameConfig.VirtualWidth;

            ScoreBadge.HeightRequest = HudCapsuleMetrics.Height * unit;
            ScoreBadge.CornerRadius = (float)(HudCapsuleMetrics.Radius * unit);
            ScoreBadge.Padding = new Thickness(0);
            ScoreBadge.Margin = new Thickness(0, HudCapsuleMetrics.TopOffset * unit, rightMarginDp, 0);
            LblScore.FontSize = HudCapsuleMetrics.TextSize * unit;

            ApplyScoreCapsuleWidth();
        }

        // Ширина капсулы очков считается по той же формуле, что и у капсулы жетонов:
        // базовая ширина плюс один символ на цифру, иначе короткое число даёт квадрат вместо капсулы
        private void ApplyScoreCapsuleWidth()
        {
            if (ScoreBadge == null || LblScore == null || _scoreCapsuleWidth <= 0)
            {
                return;
            }

            double unit = _scoreCapsuleWidth / GameConfig.VirtualWidth;
            string text = LblScore.Text ?? string.Empty;
            float width = Math.Max(
                HudCapsuleMetrics.MinWidth,
                HudCapsuleMetrics.BaseWidth + text.Length * HudCapsuleMetrics.CharWidth);

            ScoreBadge.WidthRequest = width * unit;
        }

        public void ApplyQueryAttributes(IDictionary<string, string> query)
        {
            if (_viewModel != null) return;

            bool isTutorial = query == null || !query.TryGetValue("isTutorial", out string tutStr) || !bool.TryParse(tutStr, out bool bTut) || bTut;
            bool showCompletionModal = query != null && query.TryGetValue("showCompletionModal", out string scStr) && bool.TryParse(scStr, out bool bSc) && bSc;
            DebugMoment? moment = null;
            if (query != null && query.TryGetValue("moment", out string mStr) && !string.IsNullOrWhiteSpace(mStr))
            {
                if (Enum.TryParse(Uri.UnescapeDataString(mStr), out DebugMoment parsedMoment))
                {
                    moment = parsedMoment;
                }
            }

            InitializeGame(isTutorial, showCompletionModal, moment);
        }

        private void InitializeGame(bool isTutorial, bool showCompletionModal, DebugMoment? initialMoment)
        {
            if (_viewModel != null) return;

            _showCompletionModal = showCompletionModal;
            _initialMoment = initialMoment;

            _viewModel = new GameViewModel(isTutorial, showCompletionModal);
            _lastIsMapScreenVisible = _viewModel.IsMapScreenVisible;
            BindingContext = _viewModel;

            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
            _viewModel.RequestInvalidateSurface += OnRequestInvalidateSurface;
            _viewModel.RequestScorePulse += OnRequestScorePulse;
            _viewModel.RequestOpenEpilogue += OnRequestOpenEpilogue;
            _viewModel.RequestRestartTutorialFromIntro += OnRequestRestartTutorialFromIntro;
            _viewModel.RequestGoToMainMenu += OnRequestGoToMainMenu;
            _viewModel.RequestOpenSettings += OnRequestOpenSettings;
            _viewModel.RequestOpenDebugMenu += OnRequestOpenDebugMenu;
            _viewModel.RequestOpenResults += OnRequestOpenResults;
            _viewModel.RequestOpenStationShop += OnRequestOpenStationShop;
            _viewModel.RequestResetBattleMusic += OnRequestResetBattleMusic;

            if (initialMoment.HasValue)
            {
                _sessionStarted = true;
                _viewModel.JumpToMoment(initialMoment.Value);
            }
        }

        private void OnViewModelPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (_viewModel == null) return;

            if (e.PropertyName == nameof(GameViewModel.ScoreText))
            {
                ApplyScoreCapsuleWidth();
            }
            else if (e.PropertyName == nameof(GameViewModel.IsPaused))
            {
                _isPauseShopOpen = false;
                SyncBattleMusic();
                Device.BeginInvokeOnMainThread(async () =>
                {
                    if (_viewModel.IsPaused)
                    {
                        _pausePanelHost?.ResetImmediate();
                        await OverlayAnimator.ShowAsync(PauseOverlay, PauseContentPanel);
                    }
                    else
                    {
                        _pausePanelHost?.ResetImmediate();
                        await OverlayAnimator.HideAsync(PauseOverlay, PauseContentPanel);
                    }
                });
            }
            else if (e.PropertyName == nameof(GameViewModel.IsMapScreenVisible))
            {
                // Сбрасываем боевую музыку в начало только при реальном переходе с карты в сектор,
                // а не при повторных уведомлениях во время смены волн внутри одного сектора
                bool isMapVisible = _viewModel.IsMapScreenVisible;
                if (isMapVisible == _lastIsMapScreenVisible)
                {
                    return;
                }

                _lastIsMapScreenVisible = isMapVisible;
                if (isMapVisible)
                {
                    App.GetService<IMusicService>()?.SetMapPosition(0);
                }
                else
                {
                    App.GetService<IMusicService>()?.SetBattlePosition(0);
                }

                SyncBattleMusic();
            }
            else if (e.PropertyName == nameof(GameViewModel.IsRestartConfirmVisible))
            {
                Device.BeginInvokeOnMainThread(async () =>
                {
                    if (_viewModel.IsRestartConfirmVisible)
                    {
                        await OverlayAnimator.ShowAsync(RestartConfirmOverlay, RestartConfirmCard);
                    }
                    else
                    {
                        await OverlayAnimator.HideAsync(RestartConfirmOverlay, RestartConfirmCard);
                    }
                });
            }
            else if (e.PropertyName == nameof(GameViewModel.IsGameOver))
            {
                SyncBattleMusic();

                Device.BeginInvokeOnMainThread(async () =>
                {
                    if (_viewModel.IsGameOver)
                    {
                        await OverlayAnimator.ShowAsync(GameOverOverlay, GameOverContentPanel);
                        if (_viewModel.IsNewRecord && NewRecordBadge != null)
                        {
                            ViewExtensions.CancelAnimations(NewRecordBadge);
                            NewRecordBadge.Scale = 0.8;
                            await NewRecordBadge.ScaleTo(1.08, 220, Easing.CubicOut);
                            await NewRecordBadge.ScaleTo(1.0, 140, Easing.CubicIn);
                        }
                    }
                    else
                    {
                        await OverlayAnimator.HideAsync(GameOverOverlay, GameOverContentPanel);
                    }
                });
            }
            else if (e.PropertyName == nameof(GameViewModel.IsTutorialCompletedModal))
            {
                AnimateOverlay(_viewModel.IsTutorialCompletedModal, TutorialCompletedOverlay, TutorialCompletedCard);
            }
            else if (e.PropertyName == nameof(GameViewModel.IsBuffChoiceVisible))
            {
                AnimateOverlay(_viewModel.IsBuffChoiceVisible, BuffChoiceOverlay, BuffChoiceContentPanel);
            }
            else if (e.PropertyName == nameof(GameViewModel.IsUnknownSignalVisible))
            {
                SyncBattleMusic();
                AnimateOverlay(_viewModel.IsUnknownSignalVisible, UnknownSignalOverlay, UnknownSignalCard);
            }
            else if (e.PropertyName == nameof(GameViewModel.IsBossExtractVisible))
            {
                AnimateOverlay(_viewModel.IsBossExtractVisible, BossExtractOverlay, BossExtractCard);
            }
            else if (e.PropertyName == nameof(GameViewModel.IsMapLegendVisible))
            {
                AnimateOverlay(_viewModel.IsMapLegendVisible, MapLegendOverlay, MapLegendCard);
            }
            else if (e.PropertyName == nameof(GameViewModel.IsBuffListVisible))
            {
                AnimateOverlay(_viewModel.IsBuffListVisible, BuffListOverlay, BuffListCard);
            }
        }

        private static void AnimateOverlay(bool visible, VisualElement backdrop, VisualElement content)
        {
            Device.BeginInvokeOnMainThread(async () =>
            {
                if (visible)
                {
                    await OverlayAnimator.ShowAsync(backdrop, content);
                }
                else
                {
                    await OverlayAnimator.HideAsync(backdrop, content);
                }
            });
        }

        private void SyncOverlayStatesImmediate()
        {
            if (_viewModel == null) return;

            if (ScoreBadge != null)
            {
                ViewExtensions.CancelAnimations(ScoreBadge);
                ScoreBadge.Scale = 1.0;
            }
            if (!_viewModel.IsPaused)
            {
                _pausePanelHost?.ResetImmediate();
            }
            if (!_viewModel.IsStationShopVisible)
            {
                _stationShopHost?.ResetImmediate();
            }
            SyncSingleOverlay(PauseOverlay, PauseContentPanel, _viewModel.IsPaused);
            SyncSingleOverlay(RestartConfirmOverlay, RestartConfirmCard, _viewModel.IsRestartConfirmVisible);
            SyncSingleOverlay(GameOverOverlay, GameOverContentPanel, _viewModel.IsGameOver);
            SyncSingleOverlay(TutorialCompletedOverlay, TutorialCompletedCard, _viewModel.IsTutorialCompletedModal);
            SyncSingleOverlay(BuffChoiceOverlay, BuffChoiceContentPanel, _viewModel.IsBuffChoiceVisible);
            SyncSingleOverlay(UnknownSignalOverlay, UnknownSignalCard, _viewModel.IsUnknownSignalVisible);
            SyncSingleOverlay(BossExtractOverlay, BossExtractCard, _viewModel.IsBossExtractVisible);
            SyncSingleOverlay(MapLegendOverlay, MapLegendCard, _viewModel.IsMapLegendVisible);
            SyncSingleOverlay(BuffListOverlay, BuffListCard, _viewModel.IsBuffListVisible);
        }

        private static void SyncSingleOverlay(VisualElement backdrop, VisualElement content, bool visible)
        {
            ViewExtensions.CancelAnimations(backdrop);
            ViewExtensions.CancelAnimations(content);
            backdrop.IsVisible = visible;
            backdrop.Opacity = 1.0;
            content.Opacity = 1.0;
            content.Scale = 1.0;
        }

        // Автовосстановление черновика или запуск прилёта при первом появлении и возобновление цикла
        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (_viewModel == null)
            {
                InitializeGame(true, false, null);
            }

            _isTransitioning = false;
            _isPauseShopOpen = false;
            RootGrid.Opacity = 1;
            _viewModel.RefreshDebugState();
            SyncOverlayStatesImmediate();

            bool restoredDraft = false;
            if (!_sessionStarted)
            {
                _sessionStarted = true;
                var pendingDebugEndless = !_viewModel.IsTutorial ? DebugSettings.ConsumePendingEndlessLaunch() : null;
                if (pendingDebugEndless != null)
                {
                    if (pendingDebugEndless.Mode != EndlessDebugMode.Wave)
                    {
                        _viewModel.StartDebugSectorMap(
                            pendingDebugEndless.Mode,
                            pendingDebugEndless.TargetLayer,
                            pendingDebugEndless.LoopIndex,
                            pendingDebugEndless.Seed);
                    }
                    else
                    {
                        _viewModel.StartDebugEndlessWave(pendingDebugEndless.WaveNumber, pendingDebugEndless.Seed, pendingDebugEndless.ForcedFormation);
                    }
                }
                else
                {
                    if (!_initialMoment.HasValue && !_showCompletionModal)
                    {
                        restoredDraft = await _viewModel.TryRestoreDraftAsync();
                    }

                    if (!restoredDraft)
                    {
                        _viewModel.StartArrivalAnimation();
                    }
                }
            }

            if (!_musicInitializedForSession)
            {
                _musicInitializedForSession = true;
                int startFrame = restoredDraft && !_viewModel.IsMapScreenVisible
                    ? _viewModel.PendingBattleMusicFrame
                    : 0;
                App.GetService<IMusicService>()?.SetBattlePosition(startFrame);
            }

            _lastIsMapScreenVisible = _viewModel.IsMapScreenVisible;
            SyncBattleMusic();
            _viewModel.StartGameLoop();
        }

        // Остановка цикла и автосохранение черновика при уходе со страницы
        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            int musicFrame = CaptureBattleMusicFrame();
            if (!_isTransitioning)
            {
                App.GetService<IMusicService>()?.Stop();
            }
            _activeTouches.Clear();
            _activeMapTouchId = null;
            if (ScoreBadge != null)
            {
                ViewExtensions.CancelAnimations(ScoreBadge);
                ScoreBadge.Scale = 1.0;
            }
            _viewModel?.ResetMoveTarget();
            _viewModel?.ResetOnScreenControls();
            _viewModel?.StopGameLoop();
            _ = _viewModel?.SaveDraftAsync(musicFrame);
        }

        // Кнопка «Назад» на телефоне: ставит на паузу, снимает с паузы или закрывает окно завершения
        protected override bool OnBackButtonPressed()
        {
            if (_viewModel == null)
            {
                return base.OnBackButtonPressed();
            }

            if (_viewModel.IsTutorialCompletedModal)
            {
                _viewModel.MainMenuCommand?.Execute(null);
                return true;
            }

            if (_viewModel.IsRestartConfirmVisible)
            {
                _viewModel.CancelRestartCommand?.Execute(null);
                return true;
            }

            if (_viewModel.IsMapLegendVisible)
            {
                _viewModel.CloseMapLegendCommand?.Execute(null);
                return true;
            }

            if (_viewModel.IsBuffListVisible)
            {
                _viewModel.CloseBuffListCommand?.Execute(null);
                return true;
            }

            if (_viewModel.IsPaused)
            {
                if (_pausePanelHost != null && _pausePanelHost.HandleBackPressed())
                {
                    return true;
                }
                _viewModel.ResumeCommand?.Execute(null);
                return true;
            }

            if (_stationShopHost != null && _stationShopHost.IsOpen)
            {
                _ = CloseStationShopAsync();
                return true;
            }

            if (_viewModel.ShowPauseButton || _viewModel.IsAnyExpeditionModalOpen)
            {
                _viewModel.TriggerAutoPause();
                return true;
            }

            if (_viewModel.IsGameOver)
            {
                _viewModel.MainMenuCommand?.Execute(null);
                return true;
            }

            return base.OnBackButtonPressed();
        }

        // Вызывается из App.OnSleep при сворачивании приложения: пауза и сохранение черновика
        public void HandleAppSleep()
        {
            int musicFrame = CaptureBattleMusicFrame();
            _activeTouches.Clear();
            _activeMapTouchId = null;
            _viewModel?.ResetOnScreenControls();
            _viewModel?.TriggerAutoPause();
            _ = _viewModel?.SaveDraftAsync(musicFrame);
        }

        private int CaptureBattleMusicFrame()
        {
            if (_viewModel == null || _viewModel.IsMapScreenVisible)
            {
                return 0;
            }

            return App.GetService<IMusicService>()?.BattlePositionFrames ?? 0;
        }

        private void OnRequestResetBattleMusic()
        {
            App.GetService<IMusicService>()?.SetBattlePosition(0);
        }

        // Не возобновляем музыку при возврате из фона на экране поражения или поверх паузы
        public bool ShouldResumeMusicOnAppResume()
        {
            if (_viewModel == null || _viewModel.IsGameOver)
            {
                return false;
            }

            return !_viewModel.IsPaused || _isPauseShopOpen;
        }

        private void SyncBattleMusic()
        {
            var music = App.GetService<IMusicService>();
            if (music == null || _viewModel == null)
            {
                return;
            }

            if (_viewModel.IsGameOver)
            {
                music.Stop();
                return;
            }

            if (_viewModel.IsStationShopVisible)
            {
                return;
            }

            if (_viewModel.IsPaused)
            {
                if (!_isPauseShopOpen)
                {
                    music.PauseWithFade();
                }

                return;
            }

            if (_viewModel.IsMapScreenVisible)
            {
                music.PlayMapLoop();
                music.Resume();
                return;
            }

            music.PlayBattleLoop();
            music.Resume();
        }

        private void OnRequestScorePulse()
        {
            Device.BeginInvokeOnMainThread(async () =>
            {
                if (ScoreBadge == null || !ScoreBadge.IsVisible || _viewModel == null || _viewModel.IsPaused || _viewModel.IsGameOver)
                {
                    return;
                }

                ViewExtensions.CancelAnimations(ScoreBadge);
                await ScoreBadge.ScaleTo(1.09, 100, Easing.CubicOut);
                await ScoreBadge.ScaleTo(1.0, 140, Easing.CubicIn);
            });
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
                    PauseIconCanvas?.InvalidateSurface();
                }
                else if (_wasPauseHighlighted)
                {
                    BtnPause.BorderColor = Color.FromHex("#66BAE6FD");
                    PauseIconCanvas?.InvalidateSurface();
                }
                _wasPauseHighlighted = highlightPause;
            });
        }

        private void OnPaintSurface(object sender, SKPaintSurfaceEventArgs e)
        {
            _viewModel?.Draw(e.Surface.Canvas, e.Info.Width, e.Info.Height);
        }

        private void OnPaintPauseIcon(object sender, SKPaintSurfaceEventArgs e)
        {
            bool highlight = _viewModel != null && _viewModel.HighlightPauseButton;
            float animTime = _viewModel != null ? _viewModel.Renderer.AnimTime : 0f;
            GameRenderer.DrawPauseIcon(e.Surface.Canvas, e.Info.Width, e.Info.Height, highlight, animTime);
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

            App.GetService<IMusicService>()?.Stop();
            await RootGrid.FadeTo(0, 260, Easing.CubicOut);
            await _navigation.ReplaceTopWithIntroAsync(true);
            _viewModel?.Dispose();
        }

        // Перезапуск обучения из меню паузы с возвратом к 1-му слайду пролога
        private async void OnRequestRestartTutorialFromIntro()
        {
            if (_isTransitioning) return;
            _isTransitioning = true;

            App.GetService<IMusicService>()?.Stop();
            await RootGrid.FadeTo(0, 240, Easing.CubicOut);
            await _navigation.ReplaceTopWithIntroAsync(false);
            _viewModel?.Dispose();
        }

        // Выход на главный экран из меню паузы или поражения
        private async void OnRequestGoToMainMenu()
        {
            if (_isTransitioning) return;
            _isTransitioning = true;

            int musicFrame = CaptureBattleMusicFrame();
            App.GetService<IMusicService>()?.Stop();
            if (_viewModel != null)
            {
                await _viewModel.SaveDraftAsync(musicFrame);
                _viewModel.StopGameLoop();
            }
            await RootGrid.FadeTo(0, 240, Easing.CubicOut);
            await _navigation.PopToRootAsync(false);
            _viewModel?.Dispose();
        }

        // Модальное открытие экрана результатов с анимацией (как в SettingsPage)
        private async void OnRequestOpenResults(int score, int wave, bool isNewRecord)
        {
            if (_isTransitioning) return;
            _isTransitioning = true;
            try
            {
                await _navigation.PushResultsAsync(score, wave, isNewRecord, () => _viewModel?.RetryFromResults());
            }
            finally
            {
                _isTransitioning = false;
            }
        }

        // Открытие экрана настроек поверх паузы через SlidePanelHost
        private async void OnRequestOpenSettings()
        {
            if (_isTransitioning || _pausePanelHost == null || _pausePanelHost.IsOpen) return;
            await _pausePanelHost.PushAsync(new SettingsPanelView(async () =>
            {
                await _pausePanelHost.PopAsync();
                _viewModel?.RefreshDebugState();
            }));
        }

        // Автооткрытие магазина станции после обслуживания на точке «Передышка»
        private void OnRequestOpenStationShop()
        {
            Device.BeginInvokeOnMainThread(async () =>
            {
                if (_isTransitioning || _stationShopHost == null || _stationShopHost.IsOpen || _viewModel == null)
                {
                    return;
                }

                ClickSounds.Play(ClickSoundKind.ShopOpen);
                await _stationShopHost.PushAsync(
                    new ShopPanelView(() => _ = CloseStationShopAsync()),
                    SlidePanelTransition.Vertical);
            });
        }

        private async Task CloseStationShopAsync()
        {
            if (_stationShopHost != null && _stationShopHost.IsOpen)
            {
                await _stationShopHost.PopAsync();
            }
            _viewModel?.CloseStationShop();
        }

        // Открытие меню разработчика поверх паузы через SlidePanelHost
        private async void OnRequestOpenDebugMenu()
        {
            if (_isTransitioning || _pausePanelHost == null || _pausePanelHost.IsOpen) return;
            var debugPanel = new DebugMenuPanelView(
                onBack: () => _ = _pausePanelHost.PopAsync(),
                onOpenTutorial: () =>
                {
                    _ = _pausePanelHost.PushAsync(
                        new DebugTutorialPanelView(
                            onBack: () => _ = _pausePanelHost.PopAsync(),
                            onJump: moment =>
                            {
                                _pausePanelHost.ResetImmediate();
                                _viewModel?.JumpToMoment(moment);
                                SyncOverlayStatesImmediate();
                            },
                            onPreviewSlide: async (isEpilogue, slideIndex) =>
                            {
                                await _navigation.PushIntroAsync(isEpilogue, slideIndex, isPreview: true);
                            }),
                        SlidePanelTransition.Horizontal);
                },
                onLaunchEndless: async (wave, seed, formation) =>
                {
                    if (_viewModel != null && !_viewModel.IsTutorial)
                    {
                        _pausePanelHost.ResetImmediate();
                        _viewModel.StartDebugEndlessWave(wave, seed, formation);
                        SyncOverlayStatesImmediate();
                        return;
                    }

                    DebugSettings.SetPendingEndlessLaunch(wave, seed, formation);
                    _pausePanelHost.ResetImmediate();
                    _viewModel?.StopGameLoop();
                    await _navigation.ReplaceTopWithGameAsync(false, false, null);
                },
                onCloseRequested: resume =>
                {
                    _ = _pausePanelHost.PopAsync();
                    if (resume)
                    {
                        _viewModel?.ResumeCommand.Execute(null);
                    }
                },
                onOpenShop: () =>
                {
                    _isPauseShopOpen = true;
                    App.GetService<IMusicService>()?.Resume();
                    _ = _pausePanelHost.PushAsync(new ShopPanelView(() => _ = ClosePauseShopAsync()));
                });
            debugPanel.AttachGameContext(_viewModel);
            await _pausePanelHost.PushAsync(debugPanel);
        }

        private async Task ClosePauseShopAsync()
        {
            _isPauseShopOpen = false;
            if (_pausePanelHost != null && _pausePanelHost.IsOpen)
            {
                await _pausePanelHost.PopAsync();
            }

            if (_viewModel?.IsPaused == true)
            {
                App.GetService<IMusicService>()?.PauseWithFade();
            }
        }

        // Сенсорное управление: либо прямой палец (свайп), либо экранные кнопки ◀ ▶ ОГОНЬ (мультитач)
        private void OnCanvasTouch(object sender, SKTouchEventArgs e)
        {
            if (_viewModel != null && _viewModel.IsMapScreenVisible)
            {
                HandleMapCanvasTouch(e);
                return;
            }

            if (_viewModel != null && _viewModel.UseOnScreenButtons)
            {
                HandleOnScreenButtonTouch(e);
                return;
            }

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

        private void HandleMapCanvasTouch(SKTouchEventArgs e)
        {
            float pxWidth = GameCanvas.CanvasSize.Width;
            float pxHeight = GameCanvas.CanvasSize.Height;
            if (pxWidth <= 0 || pxHeight <= 0 || _viewModel == null)
            {
                e.Handled = true;
                return;
            }

            float vw = (float)GameConfig.VirtualWidth;
            float scale = pxWidth / vw;
            if (scale <= 0f) scale = 1f;
            float vh = pxHeight / scale;
            float vx = e.Location.X / scale;
            float vy = e.Location.Y / scale;

            switch (e.ActionType)
            {
                case SKTouchAction.Pressed:
                    if (!_activeMapTouchId.HasValue)
                    {
                        _activeMapTouchId = e.Id;
                        _viewModel.OnMapTouchPressed(vx, vy);
                    }
                    break;

                case SKTouchAction.Moved:
                    if (_activeMapTouchId == e.Id)
                    {
                        if (!e.InContact)
                        {
                            _activeMapTouchId = null;
                            _viewModel.OnMapTouchReleased(vx, vy, vw, vh);
                        }
                        else
                        {
                            _viewModel.OnMapTouchMoved(vx, vy, vh);
                        }
                    }
                    break;

                case SKTouchAction.Released:
                case SKTouchAction.Cancelled:
                case SKTouchAction.Exited:
                    if (_activeMapTouchId == e.Id)
                    {
                        _activeMapTouchId = null;
                        _viewModel.OnMapTouchReleased(vx, vy, vw, vh);
                    }
                    break;
            }

            e.Handled = true;
        }

        private void HandleOnScreenButtonTouch(SKTouchEventArgs e)
        {
            switch (e.ActionType)
            {
                case SKTouchAction.Pressed:
                    if (_activeTouches.Count < 4 || _activeTouches.ContainsKey(e.Id))
                    {
                        _activeTouches[e.Id] = e.Location;
                    }
                    break;

                case SKTouchAction.Moved:
                    if (!e.InContact)
                    {
                        _activeTouches.Remove(e.Id);
                    }
                    else if (_activeTouches.ContainsKey(e.Id))
                    {
                        _activeTouches[e.Id] = e.Location;
                    }
                    break;

                case SKTouchAction.Released:
                case SKTouchAction.Cancelled:
                case SKTouchAction.Exited:
                    _activeTouches.Remove(e.Id);
                    if (!e.InContact)
                    {
                        _activeTouches.Clear();
                    }
                    break;
            }

            UpdateOnScreenControlsFromTouches();
            e.Handled = true;
        }

        private void UpdateOnScreenControlsFromTouches()
        {
            float pxWidth = GameCanvas.CanvasSize.Width;
            float pxHeight = GameCanvas.CanvasSize.Height;
            if (pxWidth <= 0 || pxHeight <= 0 || _activeTouches.Count == 0)
            {
                _viewModel?.SetOnScreenControls(default);
                return;
            }

            float vw = (float)GameConfig.VirtualWidth;
            float scale = pxWidth / vw;
            if (scale <= 0f) scale = 1f;
            float vh = pxHeight / scale;

            var pts = new List<(float x, float y)>(_activeTouches.Count);
            foreach (var p in _activeTouches.Values)
            {
                pts.Add((p.X / scale, p.Y / scale));
            }

            var state = OnScreenControlsLayout.EvaluateTouches(pts, vw, vh);
            _viewModel?.SetOnScreenControls(state);
        }
    }
}
