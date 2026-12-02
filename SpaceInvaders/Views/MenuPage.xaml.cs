using System;
using SkiaSharp.Views.Forms;
using SpaceInvaders.Models;
using SpaceInvaders.Services;
using SpaceInvaders.ViewModels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views
{
    // Полноэкранное главное меню с живым космосом и колонкой стеклянных кнопок
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class MenuPage : ContentPage
    {
        private const double VersionTapWindowSeconds = 2.5;

        private readonly MenuViewModel _viewModel;
        private readonly INavigationService _navigation;
        private readonly IDatabaseService _database;
        private readonly IUpdateService _updateService;
        private bool _isNavigating;
        private bool _isCheckingUpdates;
        private int _versionTapCount;
        private DateTime _lastVersionTap;

        public MenuPage()
        {
            InitializeComponent();
            NavigationPage.SetHasNavigationBar(this, false);
            Shell.SetNavBarIsVisible(this, false);

            _navigation = App.GetService<INavigationService>() ?? new NavigationService();
            _database = App.GetService<IDatabaseService>();
            _updateService = App.GetService<IUpdateService>();
            _viewModel = App.GetService<MenuViewModel>() ?? new MenuViewModel();
            BindingContext = _viewModel;

            _viewModel.RequestInvalidateBackground += OnRequestInvalidateBackground;
            _viewModel.RequestStartNewGame += OnRequestStartNewGame;
            _viewModel.RequestStartEndlessMode += OnRequestStartEndlessMode;
            _viewModel.RequestOpenScores += OnRequestOpenScores;
            _viewModel.RequestOpenSettings += OnRequestOpenSettings;
            _viewModel.RequestOpenAbout += OnRequestOpenAbout;
            _viewModel.RequestOpenDebugMenu += OnRequestOpenDebugMenu;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            _isNavigating = false;
            RootGrid.Opacity = 1;
            BtnNewGame.Scale = 1;
            BtnEndlessMode.Scale = 1;
            BtnScores.Scale = 1;
            BtnSettings.Scale = 1;
            BtnAbout.Scale = 1;
            BtnDebugMenu.Scale = 1;
            _viewModel.RefreshUnlockState();
            _viewModel.StartBackgroundLoop();
            CheckUpdatesInBackgroundAsync();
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

                // Не прерываем игрока, если он уже ушёл с главного экрана или открыл другое окно
                if (_isNavigating || (Shell.Current != null && Shell.Current.CurrentPage != this))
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

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            _viewModel.StopBackgroundLoop();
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

        private async void OnRequestStartNewGame()
        {
            if (_isNavigating) return;
            _isNavigating = true;

            await BtnNewGame.ScaleTo(0.95, 70, Easing.CubicOut);
            await RootGrid.FadeTo(0, 170, Easing.CubicOut);

            // Если обучение уже сохранено в черновике — сразу возвращаем игрока в бой без повторного интро
            bool hasTutorialDraft = false;
            if (_database != null)
            {
                try
                {
                    var draft = await _database.GetDraftAsync();
                    hasTutorialDraft = draft != null &&
                                       draft.SchemaVersion == GameDraft.CurrentSchemaVersion &&
                                       draft.IsTutorial &&
                                       !string.IsNullOrWhiteSpace(draft.PayloadJson);
                }
                catch
                {
                    hasTutorialDraft = false;
                }
            }

            if (hasTutorialDraft)
            {
                await _navigation.PushGameAsync(true, false);
                return;
            }

            await _navigation.PushIntroAsync();
        }

        private async void OnRequestStartEndlessMode()
        {
            if (_isNavigating) return;
            _isNavigating = true;

            await BtnEndlessMode.ScaleTo(0.95, 70, Easing.CubicOut);
            await RootGrid.FadeTo(0, 170, Easing.CubicOut);
            await _navigation.PushGameAsync(false, false);
        }

        private async void OnRequestOpenScores()
        {
            if (_isNavigating) return;
            _isNavigating = true;

            await BtnScores.ScaleTo(0.95, 70, Easing.CubicOut);
            await _navigation.PushScoresAsync();
        }

        private async void OnRequestOpenSettings()
        {
            if (_isNavigating) return;
            _isNavigating = true;

            await BtnSettings.ScaleTo(0.95, 70, Easing.CubicOut);
            BtnSettings.Scale = 1;
            _isNavigating = false;
            await _navigation.PushSettingsAsync();
        }

        private async void OnRequestOpenAbout()
        {
            if (_isNavigating) return;
            _isNavigating = true;

            await BtnAbout.ScaleTo(0.95, 70, Easing.CubicOut);
            await _navigation.PushAboutAsync();
        }

        private async void OnRequestOpenDebugMenu()
        {
            if (_isNavigating) return;
            _isNavigating = true;

            await BtnDebugMenu.ScaleTo(0.95, 70, Easing.CubicOut);
            await _navigation.PushDebugMenuAsync();
        }

        // 7 быстрых тапов по версии переключают скрытый режим разработчика
        private async void OnVersionTapped(object sender, EventArgs e)
        {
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

            var loc = LocalizationResourceManager.Instance;
            string msg = loc[enabled ? "Debug_AlertEnabled" : "Debug_AlertDisabled"];
            await DisplayAlert(loc["Debug_AlertTitle"], msg, loc["Common_Ok"]);
        }
    }
}
