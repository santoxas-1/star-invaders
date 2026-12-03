using System;
using System.Threading.Tasks;
using SpaceInvaders.Models;
using SpaceInvaders.ViewModels;
using SpaceInvaders.Views;
using Xamarin.Forms;

namespace SpaceInvaders.Services
{
    // Реализация навигации приложения поверх AppShell (игровые маршруты Shell + единые анимированные модальные окна)
    public class NavigationService : INavigationService
    {
        private GameViewModel _pendingDebugGame;
        private bool _isPushingModal;

        public GameViewModel ConsumePendingDebugGame()
        {
            var game = _pendingDebugGame;
            _pendingDebugGame = null;
            return game;
        }

        public async Task PushIntroAsync(bool isEpilogue = false, int startSlide = 0, bool isPreview = false)
        {
            if (isPreview)
            {
                await PushModalPageAsync(new IntroPage(isEpilogue, startSlide, true));
                return;
            }

            await GoToAsync(BuildIntroUri("intro", isEpilogue, startSlide, false), false);
        }

        public async Task PushGameAsync(bool isTutorial, bool showCompletionModal = false, DebugMoment? initialMoment = null)
        {
            await GoToAsync(BuildGameUri("game", isTutorial, showCompletionModal, initialMoment), false);
        }

        public async Task ReplaceTopWithIntroAsync(bool isEpilogue = false)
        {
            await GoToAsync(BuildIntroUri("../intro", isEpilogue, 0, false), false);
        }

        public async Task ReplaceTopWithGameAsync(bool isTutorial, bool showCompletionModal = false, DebugMoment? initialMoment = null)
        {
            await GoToAsync(BuildGameUri("../game", isTutorial, showCompletionModal, initialMoment), false);
        }

        public async Task PushResultsAsync(int score, int wave, bool isNewRecord, Action onPlayAgain = null)
        {
            await PushModalPageAsync(new ResultsPage(score, wave, isNewRecord, onPlayAgain));
        }

        public async Task PushScoresAsync()
        {
            await PushModalPageAsync(new ScoresPage());
        }

        public async Task PushAboutAsync()
        {
            await PushModalPageAsync(new AboutPage());
        }

        public async Task PushSettingsAsync()
        {
            await PushModalPageAsync(new SettingsPage());
        }

        public async Task PushUpdateModalAsync(AppUpdateInfo updateInfo)
        {
            if (updateInfo == null) return;
            await PushModalPageAsync(new UpdatePromptPage(updateInfo));
        }

        public async Task PushDebugMenuAsync(GameViewModel activeGame = null)
        {
            _pendingDebugGame = activeGame;
            await PushModalPageAsync(new DebugMenuPage(activeGame));
        }

        public async Task PushDebugTutorialAsync(GameViewModel activeGame = null)
        {
            _pendingDebugGame = activeGame;
            await PushModalPageAsync(new DebugTutorialPage(activeGame));
        }

        public async Task ReturnFromDebugToActiveGameAsync()
        {
            await DismissAllModalsAsync(true);
        }

        public async Task ReplaceDebugWithGameAsync(DebugMoment moment)
        {
            await GoToAsync(BuildGameUri("//menu/game", true, false, moment), false);
            await DismissAllModalsAsync(true);
        }

        public async Task ReplaceDebugWithEndlessAsync()
        {
            if (Shell.Current != null && Shell.Current.Navigation?.NavigationStack?.Count > 1)
            {
                await GoToAsync("//menu", false);
            }
            await GoToAsync(BuildGameUri("//menu/game", false, false, null), false);
            await DismissAllModalsAsync(true);
        }

        public async Task CloseModalToRootAsync(bool animated = true)
        {
            await PopToRootAsync(false);
            await DismissAllModalsAsync(animated);
        }

        public async Task PopAsync(bool animated = false)
        {
            if (Shell.Current != null)
            {
                await Shell.Current.GoToAsync("..", animated);
                return;
            }

            var nav = Application.Current?.MainPage?.Navigation;
            if (nav != null && nav.NavigationStack.Count > 1)
            {
                await nav.PopAsync(animated);
            }
        }

        public async Task PopModalAsync(bool animated = true)
        {
            var nav = GetNavigation();
            if (nav != null && nav.ModalStack != null && nav.ModalStack.Count > 0)
            {
                await nav.PopModalAsync(animated);
                return;
            }

            await PopAsync(animated);
        }

        public async Task PopToRootAsync(bool animated = false)
        {
            if (Shell.Current != null)
            {
                await Shell.Current.GoToAsync("//menu", animated);
                return;
            }

            var nav = Application.Current?.MainPage?.Navigation;
            if (nav != null && nav.NavigationStack.Count > 1)
            {
                await nav.PopToRootAsync(animated);
            }
        }

        private static INavigation GetNavigation() =>
            Shell.Current?.Navigation ?? Application.Current?.MainPage?.Navigation;

        private async Task PushModalPageAsync(Page page)
        {
            if (_isPushingModal) return;
            var nav = GetNavigation();
            if (nav == null || page == null) return;

            _isPushingModal = true;
            try
            {
                await nav.PushModalAsync(page, true);
            }
            finally
            {
                _isPushingModal = false;
            }
        }

        private static async Task DismissAllModalsAsync(bool animateFinal)
        {
            var nav = GetNavigation();
            if (nav?.ModalStack == null || nav.ModalStack.Count == 0) return;

            while (nav.ModalStack.Count > 1)
            {
                int underIdx = nav.ModalStack.Count - 2;
                if (underIdx >= 0 && nav.ModalStack[underIdx] != null)
                {
                    nav.ModalStack[underIdx].Opacity = 0;
                }
                await nav.PopModalAsync(false);
            }

            if (nav.ModalStack.Count > 0)
            {
                var remaining = nav.ModalStack[0];
                if (remaining != null)
                {
                    remaining.Opacity = 1;
                }
                await nav.PopModalAsync(animateFinal);
            }
        }

        private static string BuildIntroUri(string route, bool isEpilogue, int startSlide, bool isPreview) =>
            $"{route}?isEpilogue={isEpilogue}&startSlide={startSlide}&isPreview={isPreview}";

        private static string BuildGameUri(string route, bool isTutorial, bool showCompletionModal, DebugMoment? initialMoment)
        {
            string momentParam = initialMoment.HasValue ? Uri.EscapeDataString(initialMoment.Value.ToString()) : string.Empty;
            return $"{route}?isTutorial={isTutorial}&showCompletionModal={showCompletionModal}&moment={momentParam}";
        }

        private static Task GoToAsync(string uri, bool animated)
        {
            if (Shell.Current != null)
            {
                return Shell.Current.GoToAsync(uri, animated);
            }
            return Task.CompletedTask;
        }
    }
}
