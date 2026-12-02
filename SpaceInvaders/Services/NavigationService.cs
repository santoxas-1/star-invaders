using System;
using System.Threading.Tasks;
using SpaceInvaders.Models;
using SpaceInvaders.ViewModels;
using SpaceInvaders.Views;
using Xamarin.Forms;

namespace SpaceInvaders.Services
{
    // Реализация навигации приложения поверх AppShell (маршруты Shell + модальные окна)
    public class NavigationService : INavigationService
    {
        private GameViewModel _pendingDebugGame;

        public GameViewModel ConsumePendingDebugGame()
        {
            var game = _pendingDebugGame;
            _pendingDebugGame = null;
            return game;
        }

        public async Task PushIntroAsync(bool isEpilogue = false, int startSlide = 0, bool isPreview = false)
        {
            await GoToAsync(BuildIntroUri("intro", isEpilogue, startSlide, isPreview), false);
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

        public async Task PushResultsAsync(int score, int wave, bool isNewRecord, bool replaceCurrent = true)
        {
            string prefix = replaceCurrent ? "../results" : "results";
            string uri = $"{prefix}?score={score}&wave={wave}&isNewRecord={isNewRecord}";
            await GoToAsync(uri, false);
        }

        public async Task PushScoresAsync()
        {
            await GoToAsync("scores", false);
        }

        public async Task PushAboutAsync()
        {
            await GoToAsync("about", false);
        }

        public async Task PushSettingsAsync()
        {
            var nav = Shell.Current?.Navigation ?? Application.Current?.MainPage?.Navigation;
            if (nav == null) return;
            await nav.PushModalAsync(new SettingsPage(), true);
        }

        public async Task PushUpdateModalAsync(AppUpdateInfo updateInfo)
        {
            if (updateInfo == null) return;
            var nav = Shell.Current?.Navigation ?? Application.Current?.MainPage?.Navigation;
            if (nav == null) return;
            await nav.PushModalAsync(new UpdatePromptPage(updateInfo), false);
        }

        public async Task PushDebugMenuAsync(GameViewModel activeGame = null)
        {
            _pendingDebugGame = activeGame;
            string hasGame = activeGame != null ? "true" : "false";
            await GoToAsync($"debug?hasGame={hasGame}", false);
        }

        public async Task PushDebugTutorialAsync(GameViewModel activeGame = null)
        {
            _pendingDebugGame = activeGame;
            string hasGame = activeGame != null ? "true" : "false";
            await GoToAsync($"debugTutorial?hasGame={hasGame}", false);
        }

        public async Task ReturnFromDebugToActiveGameAsync()
        {
            RemoveIntermediateDebugHub();
            await PopAsync(false);
        }

        public async Task ReplaceDebugWithGameAsync(DebugMoment moment)
        {
            RemoveIntermediateDebugHub();
            await ReplaceTopWithGameAsync(true, false, moment);
        }

        private static void RemoveIntermediateDebugHub()
        {
            var nav = Shell.Current?.Navigation ?? Application.Current?.MainPage?.Navigation;
            if (nav?.NavigationStack == null || nav.NavigationStack.Count < 2) return;

            for (int i = nav.NavigationStack.Count - 2; i >= 0; i--)
            {
                if (nav.NavigationStack[i] is DebugMenuPage page)
                {
                    nav.RemovePage(page);
                    break;
                }
            }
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
            var nav = Shell.Current?.Navigation ?? Application.Current?.MainPage?.Navigation;
            if (nav != null && nav.ModalStack.Count > 0)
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
