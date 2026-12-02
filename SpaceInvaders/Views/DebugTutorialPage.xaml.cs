using System.Collections.Generic;
using SpaceInvaders.Models;
using SpaceInvaders.Services;
using SpaceInvaders.ViewModels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views
{
    // Модальный подраздел меню разработчика для прыжков по чекпоинтам обучения и предпросмотра слайдов
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class DebugTutorialPage : ContentPage, IQueryAttributable
    {
        private GameViewModel _game;
        private readonly DebugTutorialViewModel _viewModel;
        private readonly INavigationService _navigation;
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
            _viewModel = App.GetService<DebugTutorialViewModel>() ?? new DebugTutorialViewModel();
            _viewModel.RequestBack += OnRequestBack;
            _viewModel.RequestJump += OnRequestJump;
            _viewModel.RequestPreviewSlide += OnRequestPreviewSlide;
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

        // Прыжок в текущий бой или запуск новой игры сразу на выбранном чекпоинте поверх модального стека
        private async void OnRequestJump(DebugMoment moment)
        {
            if (_isClosing) return;
            _isClosing = true;

            _viewModel.Unsubscribe();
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
