using System.Windows.Input;
using SpaceInvaders.Services;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Модель представления экрана "О программе"
    public class AboutViewModel : BaseViewModel
    {
        private readonly INavigationService _navigation;

        public string AppName => "STAR INVADERS";
        public string Version => "Версия 1.0.0";
        public string StudentInfo => "Курсовой проект по дисциплине «Разработка мобильных приложений» (РМП) • Вариант 1";
        public string StackInfo => "Xamarin.Forms 5.0.0.2196 • netstandard2.0 + Android 13 (API 33)";

        public ICommand BackToMenuCommand { get; }

        public AboutViewModel() : this(App.GetService<INavigationService>())
        {
        }

        public AboutViewModel(INavigationService navigation)
        {
            _navigation = navigation;
            Title = "О программе";

            BackToMenuCommand = new Command(async () =>
            {
                if (_navigation != null)
                {
                    await _navigation.PopToRootAsync(false);
                }
            });
        }
    }
}
