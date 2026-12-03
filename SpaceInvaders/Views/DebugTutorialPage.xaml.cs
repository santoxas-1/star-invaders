using System.Collections.Generic;
using SpaceInvaders.Models;
using SpaceInvaders.Services;
using SpaceInvaders.ViewModels;
using SpaceInvaders.Views.Panels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views
{
    // Модальный хост подраздела обучения в меню разработчика
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class DebugTutorialPage : ContentPage, IQueryAttributable
    {
        private GameViewModel _game;
        private readonly INavigationService _navigation;
        private readonly DebugTutorialPanelView _panel;
        private bool _isClosing;

        public DebugTutorialPage() : this(null)
        {
        }

        public DebugTutorialPage(GameViewModel game)
        {
            InitializeComponent();
            NavigationPage.SetHasNavigationBar(this, false);
            Shell.SetNavBarIsVisible(this, false);

            _game = game;
            _navigation = App.GetService<INavigationService>() ?? new NavigationService();
            _panel = new DebugTutorialPanelView(OnRequestBack, OnRequestJump, OnRequestPreviewSlide);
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

        private async void OnRequestJump(DebugMoment moment)
        {
            if (_isClosing) return;
            _isClosing = true;

            if (_game != null)
            {
                _game.JumpToMoment(moment);
                await _navigation.ReturnFromDebugToActiveGameAsync();
                return;
            }

            await _navigation.ReplaceDebugWithGameAsync(moment);
        }

        private async void OnRequestPreviewSlide(bool isEpilogue, int index)
        {
            if (_isClosing) return;
            await _navigation.PushIntroAsync(isEpilogue, index, true);
        }
    }
}
