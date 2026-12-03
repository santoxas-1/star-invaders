using System;
using System.ComponentModel;
using SpaceInvaders.Controls;
using SpaceInvaders.Models;
using SpaceInvaders.Services;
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
        private readonly Action<EndlessDebugMode, int, int, ulong> _onLaunchSectorDebug;
        private readonly Action<bool> _onCloseRequested;
        private readonly ScrollView[] _tabContainers;
        private int _activeTabIndex;
        private int _tabSwapVersion;

        public DebugMenuPanelView() : this(null, null, null, null, null)
        {
        }

        public DebugMenuPanelView(
            Action onBack,
            Action onOpenTutorial,
            Action<int, ulong, WaveFormationType?> onLaunchEndless,
            Action<EndlessDebugMode, int, int, ulong> onLaunchSectorDebug = null,
            Action<bool> onCloseRequested = null)
        {
            InitializeComponent();
            _onBack = onBack;
            _onOpenTutorial = onOpenTutorial;
            _onLaunchEndless = onLaunchEndless;
            _onLaunchSectorDebug = onLaunchSectorDebug;
            _onCloseRequested = onCloseRequested;

            _tabContainers = new[]
            {
                TabShipScroll,
                TabCheatsScroll,
                TabTutorialScroll,
                TabEndlessScroll,
                TabUpdatesScroll,
                TabProfileScroll
            };

            _viewModel = App.GetService<DebugMenuViewModel>() ?? new DebugMenuViewModel();
            _viewModel.RequestBack += HandleBack;
            _viewModel.RequestOpenTutorial += HandleOpenTutorial;
            _viewModel.RequestLaunchEndlessWave += HandleLaunchEndlessWave;
            _viewModel.RequestLaunchSectorDebug += HandleLaunchSectorDebug;
            _viewModel.RequestCloseDevPanel += HandleCloseDevPanel;
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
            BindingContext = _viewModel;

            _activeTabIndex = Math.Max(0, IndexOfTabKey(_viewModel.SelectedTabKey));
            SyncTabContainersImmediate();
        }

        private int IndexOfTabKey(string key)
        {
            var tabs = _viewModel?.DebugTabs;
            if (tabs == null || string.IsNullOrEmpty(key))
            {
                return -1;
            }

            for (int i = 0; i < tabs.Count; i++)
            {
                if (string.Equals(tabs[i]?.Key, key, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }

        private void SyncTabContainersImmediate()
        {
            for (int i = 0; i < _tabContainers.Length; i++)
            {
                var scroll = _tabContainers[i];
                if (scroll == null) continue;

                ViewExtensions.CancelAnimations(scroll);
                bool active = i == _activeTabIndex;
                scroll.IsVisible = active;
                scroll.Opacity = 1.0;
                scroll.TranslationX = 0;
                scroll.InputTransparent = !active;
            }
        }

        private void OnViewModelPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(DebugMenuViewModel.SelectedTabKey) || TabsViewportGrid == null)
            {
                return;
            }

            int newIndex = IndexOfTabKey(_viewModel.SelectedTabKey);
            if (newIndex < 0 || newIndex >= _tabContainers.Length || newIndex == _activeTabIndex)
            {
                return;
            }

            int oldIndex = _activeTabIndex;
            _activeTabIndex = newIndex;
            int direction = newIndex > oldIndex ? 1 : -1;
            int version = ++_tabSwapVersion;

            var outgoing = (oldIndex >= 0 && oldIndex < _tabContainers.Length) ? _tabContainers[oldIndex] : null;
            var incoming = _tabContainers[newIndex];

            Device.BeginInvokeOnMainThread(async () =>
            {
                if (incoming == null || version != _tabSwapVersion)
                {
                    return;
                }

                // Скрываем промежуточные вкладки, оставшиеся видимыми от прерванного быстрого клика
                for (int i = 0; i < _tabContainers.Length; i++)
                {
                    var container = _tabContainers[i];
                    if (container != null && container != outgoing && container != incoming && container.IsVisible)
                    {
                        ViewExtensions.CancelAnimations(container);
                        container.IsVisible = false;
                        container.TranslationX = 0;
                        container.Opacity = 1.0;
                    }
                }

                incoming.Opacity = 0.0;
                incoming.IsVisible = true;
                try
                {
                    await incoming.ScrollToAsync(0, 0, false);
                }
                catch
                {
                }

                if (version != _tabSwapVersion)
                {
                    return;
                }

                await OverlayAnimator.CrossSlideSwapAsync(TabsViewportGrid, outgoing, incoming, direction, 400, 64);

                if (version == _tabSwapVersion)
                {
                    SyncTabContainersImmediate();
                }
            });
        }

        private void HandleBack() => _onBack?.Invoke();
        private void HandleOpenTutorial() => _onOpenTutorial?.Invoke();
        private void HandleLaunchEndlessWave(int wave, ulong seed, WaveFormationType? formation) =>
            _onLaunchEndless?.Invoke(wave, seed, formation);
        private void HandleLaunchSectorDebug(EndlessDebugMode mode, int layer, int loopIndex, ulong seed) =>
            _onLaunchSectorDebug?.Invoke(mode, layer, loopIndex, seed);
        private void HandleCloseDevPanel(bool resume) => _onCloseRequested?.Invoke(resume);

        public void AttachGameContext(GameViewModel game)
        {
            _viewModel?.AttachGameContext(game);
        }

        public void OnPanelAppearing()
        {
            _viewModel?.RefreshDebugState();
        }

        public void OnPanelDisappearing()
        {
            _tabSwapVersion++;
            if (_viewModel != null)
            {
                _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
                _viewModel.RequestBack -= HandleBack;
                _viewModel.RequestOpenTutorial -= HandleOpenTutorial;
                _viewModel.RequestLaunchEndlessWave -= HandleLaunchEndlessWave;
                _viewModel.RequestLaunchSectorDebug -= HandleLaunchSectorDebug;
                _viewModel.RequestCloseDevPanel -= HandleCloseDevPanel;
                _viewModel.DetachGameContext();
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
