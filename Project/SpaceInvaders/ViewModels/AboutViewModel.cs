using System.Windows.Input;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Модель представления экрана "О программе"
    public class AboutViewModel : BaseViewModel
    {
        public string AppName => "STAR INVADERS";
        public string Version => "Версия 1.0.0 (Этап 5)";
        public string StudentInfo => "Курсовой проект по дисциплине «Разработка мобильных приложений» (РМП) • Вариант 1";
        public string StackInfo => "Xamarin.Forms 5.0.0.2196 • netstandard2.0 + Android 13 (API 33)";

        public ICommand BackToMenuCommand { get; }

        public AboutViewModel()
        {
            Title = "О программе";

            // Возврат в главное меню
            BackToMenuCommand = new Command(async () =>
            {
                await Shell.Current.GoToAsync("//menu");
            });
        }
    }
}