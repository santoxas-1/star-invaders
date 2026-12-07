using System;
using System.Collections.Generic;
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
        private readonly Action _onOpenShop;
        private readonly ScrollView[] _tabPages;
        private bool _syncSelectionGuard;

        public DebugMenuPanelView() : this(null, null, null, null, null, null)
        {
        }

        public DebugMenuPanelView(
            Action onBack,
            Action onOpenTutorial,
            Action<int, ulong, WaveFormationType?> onLaunchEndless,
            Action<EndlessDebugMode, int, int, ulong> onLaunchSectorDebug = null,
            Action<bool> onCloseRequested = null,
            Action onOpenShop = null)
        {
            InitializeComponent();
            _onBack = onBack;
            _onOpenTutorial = onOpenTutorial;
            _onLaunchEndless = onLaunchEndless;
            _onLaunchSectorDebug = onLaunchSectorDebug;
            _onCloseRequested = onCloseRequested;
            _onOpenShop = onOpenShop;

            _tabPages = new[]
            {
                TabShipScroll,
                TabCheatsScroll,
                TabShopScroll,
                TabSoundsScroll,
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
            _viewModel.RequestOpenShop += HandleOpenShop;
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
            BindingContext = _viewModel;

            BuildTabsPager();
            TabsPager.PageSelected += OnPagerPageSelected;
        }

        /// <summary>Переносит шесть готовых вкладок из разметки в ленту-карусель.</summary>
        private void BuildTabsPager()
        {
            var pages = new List<View>(_tabPages.Length);

            foreach (var page in _tabPages)
            {
                if (page == null)
                {
                    continue;
                }

                TabsViewportGrid.Children.Remove(page);
                page.IsVisible = true;
                pages.Add(page);
            }

            int initialIndex = Math.Max(0, IndexOfTabKey(_viewModel.SelectedTabKey));
            TabsPager.SetPages(pages, initialIndex);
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

        /// <summary>Свайп перелистнул страницу: сообщаем модель, чтобы переключатель вкладок догнал.</summary>
        private void OnPagerPageSelected(object sender, int index)
        {
            if (_syncSelectionGuard || _viewModel == null)
            {
                return;
            }

            var tabs = _viewModel.DebugTabs;
            if (tabs == null || index < 0 || index >= tabs.Count)
            {
                return;
            }

            string key = tabs[index]?.Key;
            if (string.IsNullOrEmpty(key) || string.Equals(key, _viewModel.SelectedTabKey, StringComparison.Ordinal))
            {
                return;
            }

            _syncSelectionGuard = true;
            try
            {
                _viewModel.SelectedTabKey = key;
            }
            finally
            {
                _syncSelectionGuard = false;
            }
        }

        private void OnViewModelPropertyChanged(object sender, PropertyChangedEventArgs e)
        {

            if (e.PropertyName != nameof(DebugMenuViewModel.SelectedTabKey) || _syncSelectionGuard)
            {
                return;
            }

            int newIndex = IndexOfTabKey(_viewModel.SelectedTabKey);

            if (newIndex < 0)
            {
                return;
            }

            _syncSelectionGuard = true;
            try
            {
                TabsPager?.SelectIndex(newIndex, animated: true);
            }
            finally
            {
                _syncSelectionGuard = false;
            }
        }

        private void HandleBack() => _onBack?.Invoke();
        private void HandleOpenTutorial() => _onOpenTutorial?.Invoke();
        private void HandleLaunchEndlessWave(int wave, ulong seed, WaveFormationType? formation) =>
            _onLaunchEndless?.Invoke(wave, seed, formation);
        private void HandleLaunchSectorDebug(EndlessDebugMode mode, int layer, int loopIndex, ulong seed) =>
            _onLaunchSectorDebug?.Invoke(mode, layer, loopIndex, seed);
        private void HandleCloseDevPanel(bool resume) => _onCloseRequested?.Invoke(resume);
        private void HandleOpenShop() => _onOpenShop?.Invoke();

        public void AttachGameContext(GameViewModel game)
        {
            _viewModel?.AttachGameContext(game);
        }

        public void OnPanelAppearing()
        {
            _viewModel?.RefreshDebugState();

            if (TabsPager != null)
            {
                TabsPager.PageSelected -= OnPagerPageSelected;
                TabsPager.PageSelected += OnPagerPageSelected;
            }
        }

        public void OnPanelDisappearing()
        {
            if (TabsPager != null)
            {
                TabsPager.PageSelected -= OnPagerPageSelected;
            }

            if (_viewModel != null)
            {
                _viewModel.RestoreMusicAfterPreview();
                _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
                _viewModel.RequestBack -= HandleBack;
                _viewModel.RequestOpenTutorial -= HandleOpenTutorial;
                _viewModel.RequestLaunchEndlessWave -= HandleLaunchEndlessWave;
                _viewModel.RequestLaunchSectorDebug -= HandleLaunchSectorDebug;
                _viewModel.RequestCloseDevPanel -= HandleCloseDevPanel;
                _viewModel.RequestOpenShop -= HandleOpenShop;
                _viewModel.DetachGameContext();
                _viewModel.Unsubscribe();
            }
        }

        public bool OnBackButtonPressed()
        {
            _viewModel?.RestoreMusicAfterPreview();
            _onBack?.Invoke();
            return true;
        }
    }
}