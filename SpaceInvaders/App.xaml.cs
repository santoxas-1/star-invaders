using System;
using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using SpaceInvaders.Services;
using SpaceInvaders.ViewModels;
using SpaceInvaders.Views;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders
{
    // Главный класс приложения и композиционный корень DI
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class App : Application
    {
        public static IServiceProvider Services { get; private set; }

        public static T GetService<T>() where T : class => Services?.GetService(typeof(T)) as T;

        public App()
        {
            InitializeComponent();

            Services = BuildServiceProvider();

            // Инициализируем базовые сервисы темы и локализации при старте
            GetService<IThemeService>();
            var localization = GetService<ILocalizationService>();
            LocalizationResourceManager.Instance.Initialize(localization);

            MainPage = new NavigationPage(new MenuPage())
            {
                BackgroundColor = Color.FromHex("#050811"),
                BarBackgroundColor = Color.FromHex("#050811"),
                BarTextColor = Color.FromHex("#F0F6FC")
            };
        }

        private static IServiceProvider BuildServiceProvider()
        {
            var services = new ServiceCollection();

            services.AddSingleton<IBalanceService>(BalanceService.Current);
            services.AddSingleton<IDatabaseService, DatabaseService>();
            services.AddSingleton<IScoreService, ScoreService>();
            services.AddSingleton<IThemeService, ThemeService>();
            services.AddSingleton<ILocalizationService, LocalizationService>();
            services.AddSingleton<IKeyboardService, KeyboardService>();
            services.AddSingleton<INavigationService, NavigationService>();

            services.AddTransient<MenuViewModel>();
            services.AddTransient<SettingsViewModel>();
            services.AddTransient<DebugMenuViewModel>();
            services.AddTransient<AboutViewModel>();
            services.AddTransient<ScoresViewModel>();
            services.AddTransient<ResultsViewModel>();

            return services.BuildServiceProvider();
        }

        protected override async void OnStart()
        {
            try
            {
                var db = GetService<IDatabaseService>();
                if (db != null)
                {
                    await db.InitAsync();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка инициализации БД при старте: {ex}");
            }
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
