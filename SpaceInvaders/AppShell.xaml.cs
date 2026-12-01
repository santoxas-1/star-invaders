using SpaceInvaders.Views;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders
{
    // Корневая оболочка навигации Shell со скрытыми системными панелями
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            Routing.RegisterRoute("intro", typeof(IntroPage));
            Routing.RegisterRoute("game", typeof(GamePage));
            Routing.RegisterRoute("results", typeof(ResultsPage));
            Routing.RegisterRoute("scores", typeof(ScoresPage));
            Routing.RegisterRoute("settings", typeof(SettingsPage));
            Routing.RegisterRoute("about", typeof(AboutPage));
            Routing.RegisterRoute("debug", typeof(DebugMenuPage));
            Routing.RegisterRoute("debugTutorial", typeof(DebugTutorialPage));
        }
    }
}
