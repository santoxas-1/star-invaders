using System.Collections.Generic;
using SpaceInvaders.Models;
using SpaceInvaders.Services;
using SpaceInvaders.ViewModels;
using SpaceInvaders.Views.Panels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views
{
    // Модальный хост верхнеуровневого меню разработчика
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class DebugMenuPage : ContentPage, IQueryAttributable
    {
        private GameViewModel _game;
        private readonly INavigationService _navigation;
        private readonly DebugMenuPanelView _panel;
        private bool _isClosing;

        public DebugMenuPage() : this(null)
        {
        }

        public DebugMenuPage(GameViewModel game)
        {
            InitializeComponent();
            NavigationPage.SetHasNavigationBar(this, false);
            Shell.SetNavBarIsVisible(this, false);

            _game = game;
            _navigation = App.GetService<INavigationService>() ?? new NavigationService();
            _panel = new DebugMenuPanelView(OnRequestBack, OnRequestOpenTutorial, OnRequestLaunchEndlessWave, OnRequestLaunchSectorDebug, onOpenShop: OnRequestOpenShop);
            HostContainer.Content = _panel;
        }

        public void ApplyQueryAttributes(IDictionary<string, string> query)
        {
            if (_game != null) return;

            if (query != null && query.TryGetValue("hasGame", out string hasGame) && hasGame == "true")
            {
                _game = (_navigation as NavigationService)?.ConsumePendingDebugGame();
            }
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            _isClosing = false;
            _panel.OnPanelAppearing();
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            _panel.OnPanelDisappearing();
        }

        protected override bool OnBackButtonPressed() => _panel.OnBackButtonPressed();

        private async void OnRequestBack()
        {
            if (_isClosing) return;
            _isClosing = true;
            await _navigation.PopModalAsync(true);
        }

        private async void OnRequestOpenTutorial()
        {
            if (_isClosing) return;
            await _navigation.PushDebugTutorialAsync(_game);
        }

        private async void OnRequestOpenShop()
        {
            if (_isClosing) return;
            var modal = new ContentPage
            {
                BackgroundColor = Color.FromHex("#050811")
            };
            NavigationPage.SetHasNavigationBar(modal, false);
            Shell.SetNavBarIsVisible(modal, false);
            ShopPanelView shopView = null;
            shopView = new ShopPanelView(async () =>
            {
                shopView?.OnPanelDisappearing();
                await Navigation.PopModalAsync(true);
            });
            modal.Appearing += (s, e) => shopView?.OnPanelAppearing();
            modal.Disappearing += (s, e) => shopView?.OnPanelDisappearing();
            modal.Content = shopView;
            await Navigation.PushModalAsync(modal, true);
        }

        private async void OnRequestLaunchEndlessWave(int waveNumber, ulong seed, WaveFormationType? forcedFormation)
        {
            if (_isClosing) return;
            _isClosing = true;

            if (_game != null && !_game.IsTutorial)
            {
                _game.StartDebugEndlessWave(waveNumber, seed, forcedFormation);
                await _navigation.ReturnFromDebugToActiveGameAsync();
                return;
            }

            DebugSettings.SetPendingEndlessLaunch(waveNumber, seed, forcedFormation);
            await _navigation.ReplaceDebugWithEndlessAsync();
        }

        private async void OnRequestLaunchSectorDebug(EndlessDebugMode mode, int layer, int loopIndex, ulong seed)
        {
            if (_isClosing) return;
            _isClosing = true;

            if (_game != null && !_game.IsTutorial)
            {
                _game.StartDebugSectorMap(mode, layer, loopIndex, seed);
                await _navigation.ReturnFromDebugToActiveGameAsync();
                return;
            }

            DebugSettings.SetPendingSectorMapLaunch(mode, layer, loopIndex, seed);
            await _navigation.ReplaceDebugWithEndlessAsync();
        }
    }
}
