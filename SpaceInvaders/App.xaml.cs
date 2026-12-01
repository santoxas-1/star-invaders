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

            // Запуск чистого игрового меню без верхней панели навигации
            MainPage = new NavigationPage(new MenuPage())
            {
                BackgroundColor = Color.FromHex("#050811"),
                BarBackgroundColor = Color.FromHex("#050811"),
                BarTextColor = Color.FromHex("#F0F6FC")
            };
        }

        protected override void OnStart()
        {
        }

        protected override void OnSleep()
        {
            if (MainPage is NavigationPage nav && nav.CurrentPage is GamePage gamePage)
            {
                gamePage.HandleAppSleep();
            }
        }

        protected override void OnResume()
        {
        }
    }
}
