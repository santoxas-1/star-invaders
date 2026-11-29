using SpaceInvaders.ViewModels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Views
{
    // Экран настроек (модальный)
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class SettingsPage : ContentPage
    {
        public SettingsPage()
        {
            InitializeComponent();
            BindingContext = (App.Services?.GetService(typeof(SettingsViewModel)) as SettingsViewModel) ?? new SettingsViewModel();
        }
    }
}