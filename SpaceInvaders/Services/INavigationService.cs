using System;
using System.Threading.Tasks;
using SpaceInvaders.Models;
using SpaceInvaders.ViewModels;

namespace SpaceInvaders.Services
{
    // Единый сервис навигации поверх AppShell и модального стека
    public interface INavigationService
    {
        Task PushIntroAsync(bool isEpilogue = false, int startSlide = 0, bool isPreview = false);
        Task PushGameAsync(bool isTutorial, bool showCompletionModal = false, DebugMoment? initialMoment = null);
        Task ReplaceTopWithIntroAsync(bool isEpilogue = false);
        Task ReplaceTopWithGameAsync(bool isTutorial, bool showCompletionModal = false, DebugMoment? initialMoment = null);
        Task PushResultsAsync(int score, int wave, bool isNewRecord, Action onPlayAgain = null);
        Task PushScoresAsync();
        Task PushAboutAsync();
        Task PushSettingsAsync();
        Task PushUpdateModalAsync(AppUpdateInfo updateInfo);
        Task PushDebugMenuAsync(GameViewModel activeGame = null);
        Task PushDebugTutorialAsync(GameViewModel activeGame = null);
        Task ReturnFromDebugToActiveGameAsync();
        Task ReplaceDebugWithGameAsync(DebugMoment moment);
        Task ReplaceDebugWithEndlessAsync();
        Task CloseModalToRootAsync(bool animated = true);
        Task PopAsync(bool animated = false);
        Task PopModalAsync(bool animated = true);
        Task PopToRootAsync(bool animated = false);
    }
}
