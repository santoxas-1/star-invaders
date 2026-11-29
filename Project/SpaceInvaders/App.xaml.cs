using System;
using Microsoft.Extensions.DependencyInjection;
using SpaceInvaders.Services;
using SpaceInvaders.ViewModels;
using SpaceInvaders.Views;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders
{
    // Главный класс приложения Xamarin.Forms
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class App : Application
    {
        // Контейнер служб внедрения зависимостей (DI)
        public static IServiceProvider Services { get; private set; }

        public App()
        {
            InitializeComponent();

            // Инициализация контейнера DI
            ConfigureServices();

            // Запуск оболочки Shell
            MainPage = new AppShell();
        }

        // Настройка зависимостей приложения
        private void ConfigureServices()
        {
            var services = new ServiceCollection();

            // Игровые сервисы
            services.AddSingleton<GameEngine>();

            // Модели представления (ViewModels)
            services.AddTransient<MenuViewModel>();
            services.AddTransient<GameViewModel>();
            services.AddTransient<ResultsViewModel>();
            services.AddTransient<ScoresViewModel>();
            services.AddTransient<SettingsViewModel>();
            services.AddTransient<AboutViewModel>();

            // Страницы (Views)
            services.AddTransient<MenuPage>();
            services.AddTransient<GamePage>();
            services.AddTransient<ResultsPage>();
            services.AddTransient<ScoresPage>();
            services.AddTransient<SettingsPage>();
            services.AddTransient<AboutPage>();

            Services = services.BuildServiceProvider();
        }

        // Получение сервиса из контейнера DI
        public static T GetService<T>() where T : class
        {
            if (Services == null) return null;
            return Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetService<T>(Services);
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