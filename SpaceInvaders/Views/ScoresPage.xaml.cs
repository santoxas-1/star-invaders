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
            NavigationPage.SetHasNavigationBar(this, false);
            Shell.SetNavBarIsVisible(this, false);
            BindingContext = App.GetService<ScoresViewModel>() ?? new ScoresViewModel();
        }

        // Загрузка рекордов из базы данных при открытии страницы
        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (BindingContext is ScoresViewModel vm)
            {
                await vm.LoadScoresAsync();
            }
        }
    }
}
