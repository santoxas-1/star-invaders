using System;
using System.Collections.Generic;
using System.ComponentModel;
using SpaceInvaders.Controls;
using SpaceInvaders.Controls.SwipeTabs;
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
        private readonly List<View> _pages = new List<View>();
        private bool _pagesBuilt;
        private bool _syncSelectionGuard;
        private int _activeTabIndex;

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

            ScoresPager.PageSelected += OnPagerPageSelected;

            // Страницы переносим в карусель сразу, до первого показа панели:
            // нативные вьюхи детей создаются рендерером только для уже добавленных страниц.
            BuildPages();
        }

        // Страницы вкладок достаются из скрытого «склада» и передаются карусели
        private void BuildPages()
        {
            if (_pagesBuilt)
            {
                return;
            }

            _pagesBuilt = true;
            _pages.Clear();

            ScoresPagesSource.Children.Remove(ScoresTabContent);
            _pages.Add(ScoresTabContent);

            bool hasTwoTabs = _viewModel.ShowModeTabs;
            if (hasTwoTabs)
            {
                ScoresPagesSource.Children.Remove(LocalTabContent);
                _pages.Add(LocalTabContent);
            }

            foreach (var page in _pages)
            {
                page.IsVisible = true;
            }

            _activeTabIndex = Math.Max(0, IndexOfTabKey(_viewModel.SelectedTabKey));
            if (_activeTabIndex >= _pages.Count)
            {
                _activeTabIndex = 0;
            }

            ScoresPager.SetPages(_pages, _activeTabIndex);
            ScoresPager.IsSwipeEnabled = hasTwoTabs;
        }

        private int IndexOfTabKey(string key)
        {
            var tabs = _viewModel?.ModeTabs;
            if (tabs == null || string.IsNullOrEmpty(key))
            {
                return 0;
            }

            for (int i = 0; i < tabs.Count; i++)
            {
                if (string.Equals(tabs[i]?.Key, key, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return 0;
        }

        private void OnPagerPageSelected(object sender, int index)
        {
            var tabs = _viewModel?.ModeTabs;
            if (tabs == null || index < 0 || index >= tabs.Count || index == _activeTabIndex)
            {
                return;
            }

            _activeTabIndex = index;
            _syncSelectionGuard = true;
            try
            {
                _viewModel.SelectedTabKey = tabs[index].Key;
            }
            finally
            {
                _syncSelectionGuard = false;
            }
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
            else if (e.PropertyName == nameof(ScoresViewModel.SelectedTabKey) && !_syncSelectionGuard)
            {
                int newIndex = IndexOfTabKey(_viewModel.SelectedTabKey);
                if (newIndex == _activeTabIndex)
                {
                    return;
                }

                _activeTabIndex = newIndex;
                Device.BeginInvokeOnMainThread(() => ScoresPager.SelectIndex(newIndex, animated: true));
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
            if (_viewModel == null)
            {
                return;
            }

            _viewModel.ResetCloseGuard();
            BuildPages();

            if (OnlineToolbarGrid != null)
            {
                OnlineToolbarGrid.IsVisible = _viewModel.ShowOnlineToolbar;
            }

            await _viewModel.LoadScoresAsync();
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

            if (CallsignOverlay != null && CallsignOverlay.IsVisible)
            {
                return true;
            }

            _onClose?.Invoke();
            return true;
        }
    }
}
