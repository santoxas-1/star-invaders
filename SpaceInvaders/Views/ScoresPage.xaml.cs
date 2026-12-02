using System.ComponentModel;
using SpaceInvaders.Controls;
using SpaceInvaders.ViewModels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views
{
    // Модальный экран таблицы рекордов с анимированным оверлеем позывного
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class ScoresPage : ContentPage
    {
        private readonly ScoresViewModel _viewModel;

        public ScoresPage()
        {
            InitializeComponent();
            NavigationPage.SetHasNavigationBar(this, false);
            Shell.SetNavBarIsVisible(this, false);

            _viewModel = App.GetService<ScoresViewModel>() ?? new ScoresViewModel();
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
            BindingContext = _viewModel;
        }

        private void OnViewModelPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (_viewModel == null || e.PropertyName != nameof(ScoresViewModel.IsCallsignPromptVisible))
            {
                return;
            }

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

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (_viewModel != null)
            {
                _viewModel.ResetCloseGuard();
                await _viewModel.LoadScoresAsync();
            }
        }

        protected override bool OnBackButtonPressed()
        {
            if (_viewModel != null && _viewModel.IsCallsignPromptVisible)
            {
                _viewModel.SkipCallsignCommand?.Execute(null);
                return true;
            }

            _viewModel?.BackToMenuCommand?.Execute(null);
            return true;
        }
    }
}
