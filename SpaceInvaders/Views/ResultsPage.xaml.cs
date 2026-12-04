using System;
using System.Collections.Generic;
using SpaceInvaders.Services;
using SpaceInvaders.ViewModels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views
{
    // Модальный экран результатов вылета
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class ResultsPage : ContentPage, IQueryAttributable
    {
        private readonly ResultsViewModel _viewModel;

        public ResultsPage()
        {
            InitializeComponent();
            NavigationPage.SetHasNavigationBar(this, false);
            Shell.SetNavBarIsVisible(this, false);

            _viewModel = App.GetService<ResultsViewModel>() ?? new ResultsViewModel();
            BindingContext = _viewModel;
        }

        public ResultsPage(int score, int wave, bool isNewRecord, Action onPlayAgain = null) : this()
        {
            _viewModel?.ConfigureRun(score, wave, isNewRecord, onPlayAgain);
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            App.GetService<IMusicService>()?.Stop();
            _viewModel?.ResetCloseGuard();
        }

        protected override bool OnBackButtonPressed()
        {
            _viewModel?.BackToMenuCommand?.Execute(null);
            return true;
        }

        public void ApplyQueryAttributes(IDictionary<string, string> query)
        {
            _viewModel?.ApplyQueryAttributes(query);
        }
    }
}
