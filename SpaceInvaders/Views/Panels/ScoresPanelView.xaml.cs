using System;
using System.ComponentModel;
using SpaceInvaders.Controls;
using SpaceInvaders.ViewModels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views.Panels
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class ScoresPanelView : ContentView, IHostedPanel
    {
        private readonly ScoresViewModel _viewModel;
        private readonly Action _onClose;

        public ScoresPanelView() : this(null)
        {
        }

        public ScoresPanelView(Action onClose)
        {
            InitializeComponent();
            _onClose = onClose;
            _viewModel = App.GetService<ScoresViewModel>() ?? new ScoresViewModel();
            _viewModel.BackToMenuCommandOverride = () => _onClose?.Invoke();
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
            _viewModel.RequestCallsignErrorShake += OnRequestCallsignErrorShake;
            BindingContext = _viewModel;
        }

        private void OnViewModelPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (_viewModel == null)
            {
                return;
            }

            if (e.PropertyName == nameof(ScoresViewModel.IsCallsignPromptVisible))
            {
                Device.BeginInvokeOnMainThread(async () =>
                {
                    if (_viewModel.IsCallsignPromptVisible)
                    {
                        await OverlayAnimator.ShowAsync(CallsignOverlay, CallsignCard);
                    }
                    else
                    {
                        await OverlayAnimator.HideAsync(CallsignOverlay, CallsignCard);
                    }
                });
            }
            else if (e.PropertyName == nameof(ScoresViewModel.SelectedTabKey) && ScoresListArea != null)
            {
                Device.BeginInvokeOnMainThread(async () =>
                {
                    await OverlayAnimator.FadeInAsync(ScoresListArea, 220);
                });
            }
        }

        private void OnRequestCallsignErrorShake()
        {
            Device.BeginInvokeOnMainThread(async () =>
            {
                if (CallsignCard == null) return;
                ViewExtensions.CancelAnimations(CallsignCard);
                CallsignCard.TranslationX = 0;
                await CallsignCard.TranslateTo(-6, 0, 55, Easing.CubicOut);
                await CallsignCard.TranslateTo(6, 0, 55, Easing.CubicOut);
                await CallsignCard.TranslateTo(-4, 0, 55, Easing.CubicOut);
                await CallsignCard.TranslateTo(0, 0, 55, Easing.CubicOut);
            });
        }

        private async void OnRefreshTapped(object sender, EventArgs e)
        {
            _viewModel?.RefreshCommand?.Execute(null);
            if (RefreshIcon != null)
            {
                ViewExtensions.CancelAnimations(RefreshIcon);
                RefreshIcon.Rotation = 0;
                await RefreshIcon.RotateTo(360, 450, Easing.CubicOut);
                RefreshIcon.Rotation = 0;
            }
        }

        public async void OnPanelAppearing()
        {
            if (_viewModel != null)
            {
                _viewModel.ResetCloseGuard();
                await _viewModel.LoadScoresAsync();
            }
        }

        public void OnPanelDisappearing()
        {
            if (_viewModel != null)
            {
                _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
                _viewModel.RequestCallsignErrorShake -= OnRequestCallsignErrorShake;
                _viewModel.BackToMenuCommandOverride = null;
            }
        }

        public bool OnBackButtonPressed()
        {
            if (_viewModel != null && _viewModel.IsCallsignPromptVisible)
            {
                _viewModel.SkipCallsignCommand?.Execute(null);
                return true;
            }

            _onClose?.Invoke();
            return true;
        }
    }
}
