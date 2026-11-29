using SpaceInvaders.Views;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders
{
    // Главная оболочка приложения Shell с тремя уровнями навигации
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            // Регистрация маршрутов для межуровневой навигации
            RegisterRoutes();
        }

        // Регистрация маршрутов переходов
        private void RegisterRoutes()
        {
            // Уровень 2: Экран игры
            Routing.RegisterRoute("game", typeof(GamePage));

            // Уровень 3: Экран результатов (переход с экрана игры с параметрами)
            Routing.RegisterRoute("results", typeof(ResultsPage));

            // Уровень 2: Рекорды
            Routing.RegisterRoute("scores", typeof(ScoresPage));

            // Модальный уровень: Настройки
            Routing.RegisterRoute("settings", typeof(SettingsPage));

            // Уровень 2: О программе
            Routing.RegisterRoute("about", typeof(AboutPage));
        }
    }
}