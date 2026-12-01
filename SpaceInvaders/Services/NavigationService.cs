using System.Threading.Tasks;
using SpaceInvaders.Models;
using SpaceInvaders.ViewModels;
using SpaceInvaders.Views;
using Xamarin.Forms;

namespace SpaceInvaders.Services
{
    // Реализация стековой навигации приложения на базе NavigationPage
    public class NavigationService : INavigationService
    {
        private static INavigation Navigation => Application.Current?.MainPage?.Navigation;

        public async Task PushIntroAsync(bool isEpilogue = false, int startSlide = 0, bool isPreview = false)
        {
            var nav = Navigation;
            if (nav == null) return;
            await nav.PushAsync(new IntroPage(isEpilogue, startSlide, isPreview), false);
        }

        public async Task PushGameAsync(bool isTutorial, bool showCompletionModal = false, DebugMoment? initialMoment = null)
        {
            var nav = Navigation;
            if (nav == null) return;
            await nav.PushAsync(new GamePage(isTutorial, showCompletionModal, initialMoment), false);
        }

        public async Task ReplaceTopWithIntroAsync(bool isEpilogue = false)
        {
            await ReplaceTopAsync(new IntroPage(isEpilogue));
        }

        public async Task ReplaceTopWithGameAsync(bool isTutorial, bool showCompletionModal = false, DebugMoment? initialMoment = null)
        {
            await ReplaceTopAsync(new GamePage(isTutorial, showCompletionModal, initialMoment));
        }

        public async Task PushSettingsAsync()
        {
            var nav = Navigation;
            if (nav == null) return;
            await nav.PushAsync(new SettingsPage());
        }

        public async Task PushDebugMenuAsync(GameViewModel activeGame = null)
        {
            var nav = Navigation;
            if (nav == null) return;
            await nav.PushAsync(new DebugMenuPage(activeGame), false);
        }

        public async Task PopAsync(bool animated = false)
        {
            var nav = Navigation;
            if (nav != null && nav.NavigationStack.Count > 1)
            {
                await nav.PopAsync(animated);
            }
        }

        public async Task PopToRootAsync(bool animated = false)
        {
            var nav = Navigation;
            if (nav != null && nav.NavigationStack.Count > 1)
            {
                await nav.PopToRootAsync(animated);
            }
        }

        private static async Task ReplaceTopAsync(Page nextPage)
        {
            var nav = Navigation;
            if (nav == null) return;

            var stack = nav.NavigationStack;
            if (stack.Count > 0)
            {
                nav.InsertPageBefore(nextPage, stack[stack.Count - 1]);
                await nav.PopAsync(false);
                return;
            }

            await nav.PushAsync(nextPage, false);
        }
    }
}
