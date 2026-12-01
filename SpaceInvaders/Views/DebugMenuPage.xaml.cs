using SpaceInvaders.Models;
using SpaceInvaders.ViewModels;
using Xamarin.Essentials;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views
{
    // Экран меню разработчика для прыжков по обучению и просмотра слайдов
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class DebugMenuPage : ContentPage
    {
        private readonly GameViewModel _game;
        private readonly DebugMenuViewModel _viewModel;
        private bool _isClosing;

        public DebugMenuPage(GameViewModel game = null)
        {
            InitializeComponent();
            NavigationPage.SetHasNavigationBar(this, false);

            _game = game;
            _viewModel = new DebugMenuViewModel();
            _viewModel.RequestBack += OnRequestBack;
            _viewModel.RequestJump += OnRequestJump;
            _viewModel.RequestPreviewSlide += OnRequestPreviewSlide;
            _viewModel.RequestResetTutorial += OnRequestResetTutorial;
            BindingContext = _viewModel;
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

            if (Navigation.NavigationStack.Count > 1)
            {
                await Navigation.PopAsync(false);
            }
        }

        // Прыжок в текущий бой или запуск новой игры сразу на выбранном чекпоинте
        private async void OnRequestJump(DebugMoment moment)
        {
            if (_isClosing) return;
            _isClosing = true;

            if (_game != null)
            {
                _game.JumpToMoment(moment);

                var stack = Navigation.NavigationStack;
                if (stack.Count > 1 && stack[stack.Count - 1] == this)
                {
                    await Navigation.PopAsync(false);
                }
                return;
            }

            var gamePage = new GamePage(true, false, moment);
            Navigation.InsertPageBefore(gamePage, this);
            await Navigation.PopAsync(false);
        }

        private async void OnRequestPreviewSlide(bool isEpilogue, int index)
        {
            await Navigation.PushAsync(new IntroPage(isEpilogue, index, true), false);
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
