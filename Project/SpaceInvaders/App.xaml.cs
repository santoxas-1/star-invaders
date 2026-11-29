using System;
using System.Threading.Tasks;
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
            services.AddSingleton<IKeyboardService, KeyboardService>();
            services.AddSingleton<IAudioService, AudioService>();
            services.AddSingleton<IDatabaseService, DatabaseService>();
            services.AddSingleton<IScoreService, ScoreService>();
            services.AddSingleton<IThemeService, ThemeService>();
            services.AddSingleton<ILocalizationService, LocalizationService>();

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
            // Инициализация сервисов темы и локализации
            var loc = GetService<ILocalizationService>();
            if (loc != null)
            {
                LocalizationResourceManager.Instance.Initialize(loc);
            }
            GetService<IThemeService>();

            // Фоновая инициализация базы данных SQLite при запуске
            Task.Run(async () =>
            {
                var db = GetService<IDatabaseService>();
                if (db != null)
                {
                    await db.InitAsync();
                }
            });
        }

        protected override void OnSleep()
        {
            // Автосохранение черновика партии при сворачивании приложения
            var engine = GetService<GameEngine>();
            var db = GetService<IDatabaseService>();
            if (engine != null && db != null && engine.State != null && (engine.State.IsPlaying || engine.State.IsPaused))
            {
                engine.Pause();
                var draft = engine.CreateDraft();
                Task.Run(async () => await db.SaveDraftAsync(draft));
            }
        }

        protected override void OnResume()
        {
        }
    }
}