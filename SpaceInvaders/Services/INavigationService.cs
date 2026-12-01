using System.Threading.Tasks;
using SpaceInvaders.Models;
using SpaceInvaders.ViewModels;

namespace SpaceInvaders.Services
{
    // Единый сервис навигации поверх стека NavigationPage
    public interface INavigationService
    {
        Task PushIntroAsync(bool isEpilogue = false, int startSlide = 0, bool isPreview = false);
        Task PushGameAsync(bool isTutorial, bool showCompletionModal = false, DebugMoment? initialMoment = null);
        Task ReplaceTopWithIntroAsync(bool isEpilogue = false);
        Task ReplaceTopWithGameAsync(bool isTutorial, bool showCompletionModal = false, DebugMoment? initialMoment = null);
        Task PushSettingsAsync();
        Task PushDebugMenuAsync(GameViewModel activeGame = null);
        Task PopAsync(bool animated = false);
        Task PopToRootAsync(bool animated = false);
    }
}
