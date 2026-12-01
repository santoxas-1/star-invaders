using System.Collections.Generic;
using SpaceInvaders.Models;
using SpaceInvaders.Services;
using SpaceInvaders.ViewModels;
using Xamarin.Essentials;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views
{
    // Подраздел меню разработчика для прыжков по обучению, предпросмотра слайдов и сброса прогресса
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

            _viewModel.Unsubscribe();
            await _navigation.PopAsync(false);
        }

        // Прыжок в текущий бой или запуск новой игры сразу на выбранном чекпоинте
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
            await _navigation.PushIntroAsync(isEpilogue, index, true);
        }

        // Сброс флага обучения с подтверждением
        private async void OnRequestResetTutorial()
        {
            bool confirm = await DisplayAlert(
                _viewModel.GetLocalized("Debug_ResetDialogTitle", "Сброс обучения"),
                _viewModel.GetLocalized("Debug_ResetDialogBody", "Удалить флаг пройденного обучения? Бесконечный режим снова скроется в главном меню."),
                _viewModel.GetLocalized("Debug_ResetConfirm", "Сбросить"),
                _viewModel.GetLocalized("Debug_ResetCancel", "Отмена"));

            if (!confirm) return;

            Preferences.Remove(GameConfig.TutorialCompletedKey);
            await DisplayAlert(
                _viewModel.GetLocalized("Debug_ResetDoneTitle", "Обучение сброшено"),
                _viewModel.GetLocalized("Debug_ResetDoneBody", "Флаг обучения удалён и применится при выходе в главное меню."),
                _viewModel.GetLocalized("Common_Ok", "ОК"));
        }
    }
}
