using SpaceInvaders.ViewModels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views
{
    // Экран главного меню (уровень 1)
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class MenuPage : ContentPage
    {
        public MenuPage()
        {
            InitializeComponent();
            BindingContext = (App.Services?.GetService(typeof(MenuViewModel)) as MenuViewModel) ?? new MenuViewModel();
        }
    }
}