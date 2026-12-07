using System;
using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SpaceInvaders.Services;
using SpaceInvaders.ViewModels;
using SpaceInvaders.Views;
using Xamarin.Forms;
using Xamarin.Forms.PlatformConfiguration.AndroidSpecific;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders
{
    // Главный класс приложения и композиционный корень DI
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class App : Xamarin.Forms.Application
    {
        public static IServiceProvider Services { get; private set; }

        public static T GetService<T>() where T : class => Services?.GetService(typeof(T)) as T;

        public App() : this(null)
        {
        }

        public App(Action<IServiceCollection> configurePlatform)
        {
            InitializeComponent();
            Current.On<Xamarin.Forms.PlatformConfiguration.Android>()
                   .UseWindowSoftInputModeAdjust(WindowSoftInputModeAdjust.Resize);

            Services = BuildServiceProvider(configurePlatform);

            // Инициализируем базовые сервисы темы и локализации при старте
            GetService<IThemeService>();
            var localization = GetService<ILocalizationService>();
            LocalizationResourceManager.Instance.Initialize(localization);

            MainPage = new AppShell();
        }

        private static IServiceProvider BuildServiceProvider(Action<IServiceCollection> configurePlatform)
        {
            var services = new ServiceCollection();

            configurePlatform?.Invoke(services);

            services.AddSingleton<IBalanceService>(BalanceService.Current);
            services.AddSingleton<IDatabaseService, DatabaseService>();
            services.AddSingleton<IScoreService, ScoreService>();
            services.AddSingleton<IThemeService, ThemeService>();
            services.AddSingleton<ILocalizationService, LocalizationService>();
            services.AddSingleton<IKeyboardService, KeyboardService>();
            services.AddSingleton<INavigationService, NavigationService>();
            services.AddSingleton<IPlayerProfileService, PlayerProfileService>();
            services.AddSingleton<IOnlineLeaderboardService, LootLockerLeaderboardService>();
            services.TryAddSingleton<IAppPackageInstaller, DefaultAppPackageInstaller>();
            services.TryAddSingleton<IMusicService, NullMusicService>();
            services.TryAddSingleton<IClickSoundPlayer, NullClickSoundPlayer>();
            services.AddSingleton<IUpdateService, GitHubUpdateService>();
            services.AddSingleton<RunWallet>();
            services.AddSingleton<IShopPreviewService>(sp => new ShopPreviewService(
                Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetService<RunWallet>(sp),
                Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetService<IBalanceService>(sp)));

            services.AddTransient<MenuViewModel>();
            services.AddTransient<SettingsViewModel>();
            services.AddTransient<DebugMenuViewModel>();
            services.AddTransient<DebugTutorialViewModel>();
            services.AddTransient<AboutViewModel>();
            services.AddTransient<ScoresViewModel>();
            services.AddTransient<ResultsViewModel>();
            services.AddTransient<ShopViewModel>();

            return services.BuildServiceProvider();
        }

        protected override async void OnStart()
        {
            try
            {
                GetService<IUpdateService>()?.CleanupOldDownloads();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка очистки кэша обновлений: {ex}");
            }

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
            var currentPage = Shell.Current?.CurrentPage;
            if (currentPage == null && MainPage is NavigationPage nav)
            {
                currentPage = nav.CurrentPage;
            }

            if (currentPage is GamePage gamePage)
            {
                gamePage.HandleAppSleep();
            }

            GetService<IMusicService>()?.Pause();
        }

        protected override void OnResume()
        {
            var modalStack = Shell.Current?.Navigation?.ModalStack ?? MainPage?.Navigation?.ModalStack;
            if (modalStack != null && modalStack.Count > 0 &&
                modalStack[modalStack.Count - 1] is UpdatePromptPage updatePromptPage)
            {
                updatePromptPage.HandleAppResumed();
                return;
            }

            if (Shell.Current?.CurrentPage is MenuPage menuPage)
            {
                menuPage.HandleAppResumed();
            }

            var currentPage = Shell.Current?.CurrentPage ?? (MainPage as NavigationPage)?.CurrentPage;
            if (!(currentPage is GamePage gamePage) || gamePage.ShouldResumeMusicOnAppResume())
            {
                GetService<IMusicService>()?.Resume();
            }
        }
    }
}
