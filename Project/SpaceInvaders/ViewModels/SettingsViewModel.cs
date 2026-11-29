using System.Windows.Input;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Модель представления настроек (модальное окно)
    public class SettingsViewModel : BaseViewModel
    {
        private bool soundEnabled = true;
        public bool SoundEnabled
        {
            get => soundEnabled;
            set => SetProperty(ref soundEnabled, value);
        }

        private string selectedDifficulty = "Нормально";
        public string SelectedDifficulty
        {
            get => selectedDifficulty;
            set => SetProperty(ref selectedDifficulty, value);
        }

        private string selectedLanguage = "Русский";
        public string SelectedLanguage
        {
            get => selectedLanguage;
            set => SetProperty(ref selectedLanguage, value);
        }

        private string selectedTheme = "Тёмная";
        public string SelectedTheme
        {
            get => selectedTheme;
            set => SetProperty(ref selectedTheme, value);
        }

        public ICommand CloseCommand { get; }

        public SettingsViewModel()
        {
            Title = "Настройки";

            // Закрытие модального окна
            CloseCommand = new Command(async () =>
            {
                if (Shell.Current.Navigation.ModalStack.Count > 0)
                {
                    await Shell.Current.Navigation.PopModalAsync();
                }
                else
                {
                    await Shell.Current.GoToAsync("..");
                }
            });
        }
    }
}