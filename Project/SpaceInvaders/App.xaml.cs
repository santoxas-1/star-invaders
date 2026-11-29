using System;
using SpaceInvaders.Views;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders
{
    // Главный класс приложения Xamarin.Forms
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class App : Application
    {
        public static IServiceProvider Services { get; set; }
        public static T GetService<T>() where T : class => null;

        public App()
        {
            InitializeComponent();

            // Прямой запуск полноэкранной игры
            MainPage = new GamePage();
        }

        protected override void OnStart()
        {
        }

        protected override void OnSleep()
        {
        }

        protected override void OnResume()
        {
        }
    }
}
