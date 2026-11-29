using SkiaSharp.Views.Forms;
using SpaceInvaders.ViewModels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views
{
    // Полноэкранное игровое меню с одной стеклянной кнопкой «Новая игра»
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class MenuPage : ContentPage
    {
        private readonly MenuViewModel _viewModel;
        private bool _isNavigating;

        public MenuPage()
        {
            InitializeComponent();
            NavigationPage.SetHasNavigationBar(this, false);

            _viewModel = new MenuViewModel();
            BindingContext = _viewModel;

            _viewModel.RequestInvalidateBackground += OnRequestInvalidateBackground;
            _viewModel.RequestStartNewGame += OnRequestStartNewGame;
            _viewModel.RequestStartEndlessMode += OnRequestStartEndlessMode;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            _isNavigating = false;
            RootGrid.Opacity = 1;
            BtnNewGame.Scale = 1;
            BtnEndlessMode.Scale = 1;
            _viewModel.RefreshUnlockState();
            _viewModel.StartBackgroundLoop();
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
            await Navigation.PushAsync(new IntroPage(), false);
        }

        private async void OnRequestStartEndlessMode()
        {
            if (_isNavigating) return;
            _isNavigating = true;

            await BtnEndlessMode.ScaleTo(0.95, 70, Easing.CubicOut);
            await RootGrid.FadeTo(0, 170, Easing.CubicOut);
            await Navigation.PushAsync(new GamePage(false, false), false);
        }
    }
}
