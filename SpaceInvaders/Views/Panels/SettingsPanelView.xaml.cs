using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SpaceInvaders.ViewModels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views.Panels
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class SettingsPanelView : ContentView, IHostedPanel
    {
        private readonly SettingsViewModel _viewModel;
        private readonly Action _onClose;
        private readonly List<Action> _pendingApplies = new List<Action>();
        private int _transitionVersion;

        public SettingsPanelView() : this(null)
        {
        }

        public SettingsPanelView(Action onClose)
        {
            InitializeComponent();
            _onClose = onClose;
            _viewModel = App.GetService<SettingsViewModel>() ?? new SettingsViewModel();
            _viewModel.RequestClose += HandleRequestClose;
            _viewModel.AnimateThemeTransitionAsync = apply => CrossfadePanelAsync(apply, 170, 210);
            _viewModel.AnimateLanguageTransitionAsync = apply => CrossfadePanelAsync(apply, 120, 160);
            BindingContext = _viewModel;
        }

        private async Task CrossfadePanelAsync(Action applyChange, uint outMs, uint inMs)
        {
            if (applyChange != null)
            {
                _pendingApplies.Add(applyChange);
            }

            int version = ++_transitionVersion;
            try
            {
                if (CardsScroll != null) ViewExtensions.CancelAnimations(CardsScroll);
                if (BtnClose != null) ViewExtensions.CancelAnimations(BtnClose);

                await Task.WhenAll(
                    CardsScroll != null ? CardsScroll.FadeTo(0.28, outMs, Easing.CubicInOut) : Task.CompletedTask,
                    BtnClose != null ? BtnClose.FadeTo(0.28, outMs, Easing.CubicInOut) : Task.CompletedTask);

                FlushPendingApplies();
                if (version != _transitionVersion) return;

                await Task.Yield();

                await Task.WhenAll(
                    CardsScroll != null ? CardsScroll.FadeTo(1.0, inMs, Easing.CubicOut) : Task.CompletedTask,
                    BtnClose != null ? BtnClose.FadeTo(1.0, inMs, Easing.CubicOut) : Task.CompletedTask);
            }
            catch
            {
                FlushPendingApplies();
            }
            finally
            {
                if (version == _transitionVersion)
                {
                    if (CardsScroll != null) CardsScroll.Opacity = 1.0;
                    if (BtnClose != null) BtnClose.Opacity = 1.0;
                }
            }
        }

        private void FlushPendingApplies()
        {
            if (_pendingApplies.Count == 0)
            {
                return;
            }

            var toRun = _pendingApplies.ToArray();
            _pendingApplies.Clear();
            foreach (var action in toRun)
            {
                action?.Invoke();
            }
        }

        private void HandleRequestClose()
        {
            FlushPendingApplies();
            _onClose?.Invoke();
        }

        public void OnPanelAppearing()
        {
            // Каталог наборов звука догружается с GitHub уже при открытых настройках
            _ = _viewModel.LoadClickPacksAsync();
        }

        public void OnPanelDisappearing()
        {
            _transitionVersion++;
            FlushPendingApplies();
            _viewModel.RequestClose -= HandleRequestClose;
            _viewModel.AnimateThemeTransitionAsync = null;
            _viewModel.AnimateLanguageTransitionAsync = null;
            _viewModel.Cleanup();
        }

        public bool OnBackButtonPressed()
        {
            _viewModel?.CloseCommand?.Execute(null);
            return true;
        }
    }
}
