using System.Collections.Generic;
using SpaceInvaders.ViewModels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views
{
    // Экран результатов игры (уровень 3)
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

        public void ApplyQueryAttributes(IDictionary<string, string> query)
        {
            _viewModel?.ApplyQueryAttributes(query);
        }
    }
}
