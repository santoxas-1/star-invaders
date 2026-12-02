using System.Collections.Generic;
using SpaceInvaders.Models;
using SpaceInvaders.Services;
using SpaceInvaders.ViewModels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views
{
    // Модальный верхнеуровневый экран меню разработчика с выбором разделов отладки
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class DebugMenuPage : ContentPage, IQueryAttributable
    {
        private GameViewModel _game;
        private readonly DebugMenuViewModel _viewModel;
        private readonly INavigationService _navigation;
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
            _viewModel = App.GetService<DebugMenuViewModel>() ?? new DebugMenuViewModel();
            _viewModel.RequestBack += OnRequestBack;
            _viewModel.RequestOpenTutorial += OnRequestOpenTutorial;
            _viewModel.RequestLaunchEndlessWave += OnRequestLaunchEndlessWave;
            BindingContext = _viewModel;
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
            _viewModel.RefreshDebugState();
        }

        protected override bool OnBackButtonPressed()
        {
            OnRequestBack();
            return true;
        }

        private async void OnRequestBack()
        {
            if (_isClosing) return;
            _isClosing = true;

            _viewModel.Unsubscribe();
            await _navigation.PopModalAsync(true);
        }

        private async void OnRequestOpenTutorial()
        {
            if (_isClosing) return;
            await _navigation.PushDebugTutorialAsync(_game);
        }

        private async void OnRequestLaunchEndlessWave(int waveNumber, ulong seed, WaveFormationType? forcedFormation)
        {
            if (_isClosing) return;
            _isClosing = true;

            _viewModel.Unsubscribe();
            if (_game != null && !_game.IsTutorial)
            {
                _game.StartDebugEndlessWave(waveNumber, seed, forcedFormation);
                await _navigation.ReturnFromDebugToActiveGameAsync();
                return;
            }

            DebugSettings.SetPendingEndlessLaunch(waveNumber, seed, forcedFormation);
            await _navigation.ReplaceDebugWithEndlessAsync();
        }
    }
}
