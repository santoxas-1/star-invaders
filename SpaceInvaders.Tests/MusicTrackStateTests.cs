using Microsoft.VisualStudio.TestTools.UnitTesting;
using SpaceInvaders.Services;

namespace SpaceInvaders.Tests
{
    // Переключения фоновой музыки: Меню <-> Магазин <-> Тишина боя
    [TestClass]
    public class MusicTrackStateTests
    {
        [TestMethod]
        public void RequestMenu_FromColdStart_StartsMenuTrack()
        {
            var state = new MusicTrackState();

            var action = state.RequestMenu(hasLiveTrack: false, currentEnvelope: 0f);

            Assert.AreEqual(MusicTransitionAction.StartActive, action);
            Assert.AreEqual(MusicTrackKind.Menu, state.ActiveTrack);
            Assert.AreEqual(MusicTrackKind.None, state.PendingTrack);
            Assert.IsTrue(state.IsWanted);
            Assert.IsFalse(state.ResumeMenuAfterShop);
        }

        [TestMethod]
        public void OpenAndCloseShop_FromMenu_SwitchesToShopAndBackToMenu()
        {
            var state = new MusicTrackState();
            state.RequestMenu(hasLiveTrack: false, currentEnvelope: 0f);

            // Открытие магазина поверх меню запоминает возврат в меню
            var enterAction = state.RequestShop(hasLiveTrack: true, currentEnvelope: 1f);
            Assert.AreEqual(MusicTransitionAction.FadeOutToSwitch, enterAction);
            Assert.AreEqual(MusicTrackKind.Menu, state.ActiveTrack);
            Assert.AreEqual(MusicTrackKind.Shop, state.PendingTrack);
            Assert.IsTrue(state.ResumeMenuAfterShop);

            Assert.IsTrue(state.CompletePendingSwitch());
            Assert.AreEqual(MusicTrackKind.Shop, state.ActiveTrack);
            Assert.AreEqual(MusicTrackKind.None, state.PendingTrack);

            // Выход из магазина возвращает музыку меню
            var exitAction = state.ExitShop(hasLiveTrack: true, currentEnvelope: 1f);
            Assert.AreEqual(MusicTransitionAction.FadeOutToSwitch, exitAction);
            Assert.AreEqual(MusicTrackKind.Menu, state.PendingTrack);
            Assert.IsFalse(state.ResumeMenuAfterShop);

            Assert.IsTrue(state.CompletePendingSwitch());
            Assert.AreEqual(MusicTrackKind.Menu, state.ActiveTrack);
            Assert.IsTrue(state.IsWanted);
        }

        [TestMethod]
        public void OpenAndCloseShop_FromBattleSilence_StartsShopAndReleasesOnExit()
        {
            var state = new MusicTrackState();

            var enterAction = state.RequestShop(hasLiveTrack: false, currentEnvelope: 0f);
            Assert.AreEqual(MusicTransitionAction.StartActive, enterAction);
            Assert.AreEqual(MusicTrackKind.Shop, state.ActiveTrack);
            Assert.IsTrue(state.IsWanted);
            Assert.IsFalse(state.ResumeMenuAfterShop);

            var exitAction = state.ExitShop(hasLiveTrack: true, currentEnvelope: 0.9f);
            Assert.AreEqual(MusicTransitionAction.FadeOutAndRelease, exitAction);
            Assert.IsFalse(state.IsWanted);
            Assert.AreEqual(MusicTrackKind.None, state.PendingTrack);

            state.MarkReleased();
            Assert.AreEqual(MusicTrackKind.None, state.ActiveTrack);
        }

        [TestMethod]
        public void ExitShop_BeforeSwitchCompleted_CancelsSwitchAndResumesMenu()
        {
            var state = new MusicTrackState();
            state.RequestMenu(hasLiveTrack: false, currentEnvelope: 0f);
            state.RequestShop(hasLiveTrack: true, currentEnvelope: 0.8f);

            // Закрыли магазин ещё на стадии затухания музыки меню
            var exitAction = state.ExitShop(hasLiveTrack: true, currentEnvelope: 0.4f);

            Assert.AreEqual(MusicTransitionAction.FadeInActive, exitAction);
            Assert.AreEqual(MusicTrackKind.Menu, state.ActiveTrack);
            Assert.AreEqual(MusicTrackKind.None, state.PendingTrack);
            Assert.IsTrue(state.IsWanted);
            Assert.IsFalse(state.ResumeMenuAfterShop);
        }

        [TestMethod]
        public void StopAll_ClearsWantedAndMenuReturnFlag()
        {
            var state = new MusicTrackState();
            state.RequestMenu(hasLiveTrack: false, currentEnvelope: 0f);
            state.RequestShop(hasLiveTrack: true, currentEnvelope: 1f);
            state.CompletePendingSwitch();

            var stopAction = state.StopAll(hasLiveTrack: true);

            Assert.AreEqual(MusicTransitionAction.FadeOutAndRelease, stopAction);
            Assert.IsFalse(state.IsWanted);
            Assert.IsFalse(state.ResumeMenuAfterShop);
            Assert.AreEqual(MusicTrackKind.None, state.PendingTrack);
            Assert.IsFalse(state.CompletePendingSwitch());
        }

        [TestMethod]
        public void ExitShop_WhenShopIsNotActive_DoesNothing()
        {
            var state = new MusicTrackState();
            state.RequestMenu(hasLiveTrack: false, currentEnvelope: 0f);

            var exitAction = state.ExitShop(hasLiveTrack: true, currentEnvelope: 1f);

            Assert.AreEqual(MusicTransitionAction.None, exitAction);
            Assert.AreEqual(MusicTrackKind.Menu, state.ActiveTrack);
            Assert.IsTrue(state.IsWanted);
        }

        [TestMethod]
        public void RequestShop_AtZeroEnvelope_SwitchesImmediatelyWithoutExtraFadeOut()
        {
            var state = new MusicTrackState();
            state.RequestMenu(hasLiveTrack: false, currentEnvelope: 0f);

            var action = state.RequestShop(hasLiveTrack: true, currentEnvelope: 0f);

            Assert.AreEqual(MusicTransitionAction.FadeInActive, action);
            Assert.AreEqual(MusicTrackKind.Shop, state.ActiveTrack);
            Assert.AreEqual(MusicTrackKind.None, state.PendingTrack);
            Assert.IsTrue(state.ResumeMenuAfterShop);
        }
    }
}
