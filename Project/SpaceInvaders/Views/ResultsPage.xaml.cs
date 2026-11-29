using SpaceInvaders.ViewModels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views
{
    // Экран результатов игры (уровень 3)
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class ResultsPage : ContentPage
    {
        public ResultsPage()
        {
            InitializeComponent();
            BindingContext = (App.Services?.GetService(typeof(ResultsViewModel)) as ResultsViewModel) ?? new ResultsViewModel();
        }
    }
}