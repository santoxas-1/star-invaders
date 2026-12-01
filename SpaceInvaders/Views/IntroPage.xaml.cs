using System;
using System.Collections.Generic;
using System.ComponentModel;
using SkiaSharp.Views.Forms;
using SpaceInvaders.Services;
using SpaceInvaders.ViewModels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views
{
    // Экран 4-слайдового сюжетного вступления или 2-слайдового эпилога
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class IntroPage : ContentPage, IQueryAttributable
    {
        private IntroViewModel _viewModel;
        private readonly INavigationService _navigation;
        private bool _isTransitioning;

        public IntroPage()
        {
            InitializeComponent();
            NavigationPage.SetHasNavigationBar(this, false);
            Shell.SetNavBarIsVisible(this, false);
            _navigation = App.GetService<INavigationService>() ?? new NavigationService();
        }

        public IntroPage(bool isEpilogue, int startSlide = 0, bool isPreview = false) : this()
        {
            InitializeStory(isEpilogue, startSlide, isPreview);
        }

        public void ApplyQueryAttributes(IDictionary<string, string> query)
        {
            if (_viewModel != null) return;

            bool isEpilogue = query != null && query.TryGetValue("isEpilogue", out string ep) && bool.TryParse(ep, out bool bEp) && bEp;
            int startSlide = query != null && query.TryGetValue("startSlide", out string ss) && int.TryParse(ss, out int iSs) ? iSs : 0;
            bool isPreview = query != null && query.TryGetValue("isPreview", out string pr) && bool.TryParse(pr, out bool bPr) && bPr;

            InitializeStory(isEpilogue, startSlide, isPreview);
        }

        private void InitializeStory(bool isEpilogue, int startSlide, bool isPreview)
        {
            if (_viewModel != null) return;

            _viewModel = new IntroViewModel(isEpilogue, startSlide, isPreview);
            BindingContext = _viewModel;

            _viewModel.RequestInvalidateCanvases += OnRequestInvalidateCanvases;
            _viewModel.RequestFinishStory += OnRequestFinishStory;
            _viewModel.RequestNextTapFeedback += OnRequestNextTapFeedback;
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
            DialogTextLabel.SizeChanged += OnDialogTextSizeChanged;
        }

        private void OnViewModelPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(IntroViewModel.VisibleText) || _viewModel == null) return;

            if (string.IsNullOrEmpty(_viewModel.VisibleText))
            {
                Device.BeginInvokeOnMainThread(async () =>
                {
                    if (DialogScrollView != null)
                    {
                        await DialogScrollView.ScrollToAsync(0, 0, false);
                    }
                });
            }
        }

        private void OnDialogTextSizeChanged(object sender, EventArgs e)
        {
            if (_viewModel == null || DialogScrollView == null || DialogTextLabel == null) return;
            if (string.IsNullOrEmpty(_viewModel.VisibleText)) return;

            Device.BeginInvokeOnMainThread(async () =>
            {
                if (DialogScrollView != null && DialogTextLabel != null)
                {
                    await DialogScrollView.ScrollToAsync(DialogTextLabel, ScrollToPosition.End, false);
                }
            });
        }

        private async void OnRequestNextTapFeedback()
        {
            await BtnNextGlass.ScaleTo(0.96, 60, Easing.CubicOut);
            await BtnNextGlass.ScaleTo(1.0, 90, Easing.CubicIn);
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (_viewModel == null)
            {
                InitializeStory(false, 0, false);
            }

            _isTransitioning = false;
            RootGrid.Opacity = 0;
            _viewModel.StartLoop();
            await RootGrid.FadeTo(1, 200, Easing.CubicIn);
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            _viewModel?.StopLoop();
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
            _viewModel?.Renderer.DrawScene(e.Surface.Canvas, e.Info.Width, e.Info.Height);
        }

        private void OnPaintAiIcon(object sender, SKPaintSurfaceEventArgs e)
        {
            if (_viewModel == null) return;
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
            if (_isTransitioning || _viewModel == null) return;
            _isTransitioning = true;

            await RootGrid.FadeTo(0, 140, Easing.CubicOut);
            bool isEpilogue = _viewModel.IsEpilogue;
            bool isPreview = _viewModel.IsPreview;
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            if (DialogTextLabel != null)
            {
                DialogTextLabel.SizeChanged -= OnDialogTextSizeChanged;
            }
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
