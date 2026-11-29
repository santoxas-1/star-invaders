using SpaceInvaders.ViewModels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views
{
    // Экран "О программе" (уровень 2)
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class AboutPage : ContentPage
    {
        public AboutPage()
        {
            InitializeComponent();
            BindingContext = (App.Services?.GetService(typeof(AboutViewModel)) as AboutViewModel) ?? new AboutViewModel();
        }
    }
}