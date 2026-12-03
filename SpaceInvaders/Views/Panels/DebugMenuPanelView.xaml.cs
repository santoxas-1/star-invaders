using System;
using System.ComponentModel;
using SpaceInvaders.Controls;
using SpaceInvaders.Models;
using SpaceInvaders.ViewModels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views.Panels
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class DebugMenuPanelView : ContentView, IHostedPanel
    {
        private readonly DebugMenuViewModel _viewModel;
        private readonly Action _onBack;
        private readonly Action _onOpenTutorial;
        private readonly Action<int, ulong, WaveFormationType?> _onLaunchEndless;

        public DebugMenuPanelView() : this(null, null, null)
        {
        }

        public DebugMenuPanelView(
            Action onBack,
            Action onOpenTutorial,
            Action<int, ulong, WaveFormationType?> onLaunchEndless)
        {
            InitializeComponent();
            _onBack = onBack;
            _onOpenTutorial = onOpenTutorial;
            _onLaunchEndless = onLaunchEndless;

            _viewModel = App.GetService<DebugMenuViewModel>() ?? new DebugMenuViewModel();
            _viewModel.RequestBack += HandleBack;
            _viewModel.RequestOpenTutorial += HandleOpenTutorial;
            _viewModel.RequestLaunchEndlessWave += HandleLaunchEndlessWave;
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
            BindingContext = _viewModel;
        }

        private void OnViewModelPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(DebugMenuViewModel.SelectedTabKey) || DebugContentScroll == null)
            {
                return;
            }

            Device.BeginInvokeOnMainThread(async () =>
            {
                await OverlayAnimator.FadeInAsync(DebugContentScroll, 220);
            });
        }

        private void HandleBack() => _onBack?.Invoke();
        private void HandleOpenTutorial() => _onOpenTutorial?.Invoke();
        private void HandleLaunchEndlessWave(int wave, ulong seed, WaveFormationType? formation) =>
            _onLaunchEndless?.Invoke(wave, seed, formation);

        public void OnPanelAppearing()
        {
            _viewModel?.RefreshDebugState();
        }

        public void OnPanelDisappearing()
        {
            if (_viewModel != null)
            {
                _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
                _viewModel.RequestBack -= HandleBack;
                _viewModel.RequestOpenTutorial -= HandleOpenTutorial;
                _viewModel.RequestLaunchEndlessWave -= HandleLaunchEndlessWave;
                _viewModel.Unsubscribe();
            }
        }

        public bool OnBackButtonPressed()
        {
            _onBack?.Invoke();
            return true;
        }
    }
}
