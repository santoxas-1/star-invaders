using System;
using SkiaSharp.Views.Forms;
using SpaceInvaders.Services;
using SpaceInvaders.ViewModels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views
{
    // Экран 4-слайдового сюжетного вступления перед вылетом
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class IntroPage : ContentPage
    {
        private readonly IntroViewModel _viewModel;
        private readonly INavigationService _navigation;
        private bool _isTransitioning;

        public IntroPage() : this(false, 0, false)
        {
        }

        public IntroPage(bool isEpilogue, int startSlide = 0, bool isPreview = false)
        {
            InitializeComponent();
            NavigationPage.SetHasNavigationBar(this, false);

            _navigation = App.GetService<INavigationService>() ?? new NavigationService();
            _viewModel = new IntroViewModel(isEpilogue, startSlide, isPreview);
            BindingContext = _viewModel;

            _viewModel.RequestInvalidateCanvases += OnRequestInvalidateCanvases;
            _viewModel.RequestFinishStory += OnRequestFinishStory;
            _viewModel.RequestNextTapFeedback += OnRequestNextTapFeedback;
        }

        private async void OnRequestNextTapFeedback()
        {
            await BtnNextGlass.ScaleTo(0.96, 60, Easing.CubicOut);
            await BtnNextGlass.ScaleTo(1.0, 90, Easing.CubicIn);
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            RootGrid.Opacity = 0;
            _viewModel.StartLoop();
            await RootGrid.FadeTo(1, 200, Easing.CubicIn);
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            _viewModel.StopLoop();
        }

        protected override bool OnBackButtonPressed()
        {
            if (_viewModel != null && _viewModel.IsPreview)
            {
                OnRequestFinishStory();
                return true;
            }
            return base.OnBackButtonPressed();
        }

        private void OnRequestInvalidateCanvases()
        {
            Device.BeginInvokeOnMainThread(() =>
            {
                IntroCanvas?.InvalidateSurface();
                AiIconCanvas?.InvalidateSurface();
            });
        }

        private void OnPaintScene(object sender, SKPaintSurfaceEventArgs e)
        {
            _viewModel.Renderer.DrawScene(e.Surface.Canvas, e.Info.Width, e.Info.Height);
        }

        private void OnPaintAiIcon(object sender, SKPaintSurfaceEventArgs e)
        {
            _viewModel.Renderer.DrawAiAvatar(
                e.Surface.Canvas,
                e.Info.Width,
                e.Info.Height,
                _viewModel.CurrentMood,
                _viewModel.IsTyping);
        }

        // Плавный переход в бесконечный полёт или возврат назад при предпросмотре
        private async void OnRequestFinishStory()
        {
            if (_isTransitioning) return;
            _isTransitioning = true;

            await RootGrid.FadeTo(0, 140, Easing.CubicOut);
            bool isEpilogue = _viewModel.IsEpilogue;
            bool isPreview = _viewModel.IsPreview;
            _viewModel.DisposeResources();

            if (isPreview)
            {
                await _navigation.PopAsync(false);
                return;
            }

            // После вступления запускаем обучение на «Авангарде»; после эпилога — бесконечный режим с окном завершения
            await _navigation.ReplaceTopWithGameAsync(!isEpilogue, showCompletionModal: isEpilogue);
        }
    }
}
