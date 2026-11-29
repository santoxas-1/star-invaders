using SpaceInvaders.ViewModels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views
{
    // Экран таблицы рекордов (уровень 2)
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class ScoresPage : ContentPage
    {
        public ScoresPage()
        {
            InitializeComponent();
            BindingContext = (App.Services?.GetService(typeof(ScoresViewModel)) as ScoresViewModel) ?? new ScoresViewModel();
        }
    }
}