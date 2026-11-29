using System.Windows.Input;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Модель представления экрана "О программе"
    public class AboutViewModel : BaseViewModel
    {
        public string AppName => "Star Invaders";
        public string Version => "Версия 1.0.0 (Этап 1)";
        public string Description => "Курсовой проект по РМП: аркадная игра «Космические захватчики» на Xamarin.Forms.";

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