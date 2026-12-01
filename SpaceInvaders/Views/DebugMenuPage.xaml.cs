using System.Collections.Generic;
using SpaceInvaders.Models;
using SpaceInvaders.Services;
using SpaceInvaders.ViewModels;
using Xamarin.Essentials;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views
{
    // Экран меню разработчика для прыжков по обучению и просмотра слайдов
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
            _viewModel.RequestJump += OnRequestJump;
            _viewModel.RequestPreviewSlide += OnRequestPreviewSlide;
            _viewModel.RequestResetTutorial += OnRequestResetTutorial;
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

        private async void OnRequestBack()
        {
            if (_isClosing) return;
            _isClosing = true;

            await _navigation.PopAsync(false);
        }

        // Прыжок в текущий бой или запуск новой игры сразу на выбранном чекпоинте
        private async void OnRequestJump(DebugMoment moment)
        {
            if (_isClosing) return;
            _isClosing = true;

            if (_game != null)
            {
                _game.JumpToMoment(moment);
                await _navigation.PopAsync(false);
                return;
            }

            await _navigation.ReplaceTopWithGameAsync(true, false, moment);
        }

        private async void OnRequestPreviewSlide(bool isEpilogue, int index)
        {
            await _navigation.PushIntroAsync(isEpilogue, index, true);
        }

        // Сброс флага обучения с подтверждением
        private async void OnRequestResetTutorial()
        {
            bool confirm = await DisplayAlert(
                "Сброс обучения",
                "Удалить флаг пройденного обучения? Бесконечный режим снова скроется в главном меню.",
                "Сбросить",
                "Отмена");

            if (!confirm) return;

            Preferences.Remove(GameConfig.TutorialCompletedKey);
            await DisplayAlert(
                "Обучение сброшено",
                "Флаг обучения удалён и применится при выходе в главное меню.",
                "ОК");
        }
    }
}
