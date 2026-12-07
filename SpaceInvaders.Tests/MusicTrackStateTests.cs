using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SpaceInvaders.Models;
using SpaceInvaders.Services;
using SpaceInvaders.ViewModels;
using Xamarin.Forms;

namespace SpaceInvaders.Tests
{
    // Переключения фоновой музыки: Меню <-> Магазин <-> Бой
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

        [TestMethod]
        public void RequestBattle_FromColdStart_StartsBattleTrack()
        {
            var state = new MusicTrackState();

            var action = state.RequestBattle(hasLiveTrack: false, currentEnvelope: 0f);

            Assert.AreEqual(MusicTransitionAction.StartActive, action);
            Assert.AreEqual(MusicTrackKind.Battle, state.ActiveTrack);
            Assert.AreEqual(MusicTrackKind.None, state.PendingTrack);
            Assert.IsTrue(state.IsWanted);
            Assert.IsFalse(state.ResumeMenuAfterShop);
            Assert.IsFalse(state.ResumeBattleAfterShop);
        }

        [TestMethod]
        public void RequestBattle_WhenMenuIsActive_FadesOutToSwitchToBattle()
        {
            var state = new MusicTrackState();
            state.RequestMenu(hasLiveTrack: false, currentEnvelope: 0f);

            var action = state.RequestBattle(hasLiveTrack: true, currentEnvelope: 1f);

            Assert.AreEqual(MusicTransitionAction.FadeOutToSwitch, action);
            Assert.AreEqual(MusicTrackKind.Menu, state.ActiveTrack);
            Assert.AreEqual(MusicTrackKind.Battle, state.PendingTrack);

            Assert.IsTrue(state.CompletePendingSwitch());
            Assert.AreEqual(MusicTrackKind.Battle, state.ActiveTrack);
            Assert.AreEqual(MusicTrackKind.None, state.PendingTrack);
        }

        [TestMethod]
        public void OpenAndCloseShop_FromBattle_SwitchesToShopAndBackToBattle()
        {
            var state = new MusicTrackState();
            state.RequestBattle(hasLiveTrack: false, currentEnvelope: 0f);

            var enterAction = state.RequestShop(hasLiveTrack: true, currentEnvelope: 1f);
            Assert.AreEqual(MusicTransitionAction.FadeOutToSwitch, enterAction);
            Assert.AreEqual(MusicTrackKind.Shop, state.PendingTrack);
            Assert.IsTrue(state.ResumeBattleAfterShop);
            Assert.IsFalse(state.ResumeMenuAfterShop);

            Assert.IsTrue(state.CompletePendingSwitch());
            Assert.AreEqual(MusicTrackKind.Shop, state.ActiveTrack);

            var exitAction = state.ExitShop(hasLiveTrack: true, currentEnvelope: 1f);
            Assert.AreEqual(MusicTransitionAction.FadeOutToSwitch, exitAction);
            Assert.AreEqual(MusicTrackKind.Battle, state.PendingTrack);
            Assert.IsFalse(state.ResumeBattleAfterShop);

            Assert.IsTrue(state.CompletePendingSwitch());
            Assert.AreEqual(MusicTrackKind.Battle, state.ActiveTrack);
            Assert.IsTrue(state.IsWanted);
        }

        [TestMethod]
        public void ExitShop_BeforeBattleSwitchCompleted_CancelsSwitchAndResumesBattle()
        {
            var state = new MusicTrackState();
            state.RequestBattle(hasLiveTrack: false, currentEnvelope: 0f);
            state.RequestShop(hasLiveTrack: true, currentEnvelope: 0.9f);

            var exitAction = state.ExitShop(hasLiveTrack: true, currentEnvelope: 0.4f);

            Assert.AreEqual(MusicTransitionAction.FadeInActive, exitAction);
            Assert.AreEqual(MusicTrackKind.Battle, state.ActiveTrack);
            Assert.AreEqual(MusicTrackKind.None, state.PendingTrack);
            Assert.IsTrue(state.IsWanted);
            Assert.IsFalse(state.ResumeBattleAfterShop);
        }

        [TestMethod]
        public void RequestBattle_WhenBattleAlreadyActive_FadesInActive()
        {
            var state = new MusicTrackState();
            state.RequestBattle(hasLiveTrack: false, currentEnvelope: 0f);

            var action = state.RequestBattle(hasLiveTrack: true, currentEnvelope: 0.25f);

            Assert.AreEqual(MusicTransitionAction.FadeInActive, action);
            Assert.AreEqual(MusicTrackKind.Battle, state.ActiveTrack);
            Assert.AreEqual(MusicTrackKind.None, state.PendingTrack);
        }

        [TestMethod]
        public void StopAll_AfterBattleToShop_ClearsBothResumeFlags()
        {
            var state = new MusicTrackState();
            state.RequestBattle(hasLiveTrack: false, currentEnvelope: 0f);
            state.RequestShop(hasLiveTrack: true, currentEnvelope: 1f);
            state.CompletePendingSwitch();

            var stopAction = state.StopAll(hasLiveTrack: true);

            Assert.AreEqual(MusicTransitionAction.FadeOutAndRelease, stopAction);
            Assert.IsFalse(state.IsWanted);
            Assert.IsFalse(state.ResumeMenuAfterShop);
            Assert.IsFalse(state.ResumeBattleAfterShop);
            Assert.AreEqual(MusicTrackKind.None, state.PendingTrack);
        }

        [TestMethod]
        public void RequestMenu_AfterBattleShop_ClearsBattleResumeFlag()
        {
            var state = new MusicTrackState();
            state.RequestBattle(hasLiveTrack: false, currentEnvelope: 0f);
            state.RequestShop(hasLiveTrack: true, currentEnvelope: 1f);

            var action = state.RequestMenu(hasLiveTrack: true, currentEnvelope: 0.8f);

            Assert.AreEqual(MusicTransitionAction.FadeOutToSwitch, action);
            Assert.AreEqual(MusicTrackKind.Menu, state.PendingTrack);
            Assert.IsFalse(state.ResumeBattleAfterShop);
            Assert.IsFalse(state.ResumeMenuAfterShop);
        }

        [TestMethod]
        public void GameViewModel_IsMapScreenVisible_DoesNotNotifyAcrossSectorWaves_OnlyOnSectorMapTransitions()
        {
            LocalizationResourceManager.Instance.Initialize(new TestLocalizationService());
            var vm = new GameViewModel(isTutorial: false, showCompletionModal: false, null, null, null);
            var mapVisibilityChanges = new List<bool>();
            vm.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(GameViewModel.IsMapScreenVisible))
                {
                    mapVisibilityChanges.Add(vm.IsMapScreenVisible);
                }
            };

            try
            {
                Assert.IsFalse(vm.IsMapScreenVisible);
                Assert.AreEqual(1, vm.Director.Expedition.SectorWaveIndex);

                double waveDelay = BalanceService.Current.Config.Timings.ArcadeWaveDelaySeconds;

                // Зачищаем 1-ю волну -> стартует 2-я волна в том же секторе: карта не открывалась
                vm.Director.World.Enemies.Clear();
                vm.Director.Expedition.StepCombat(waveDelay + 0.05, vm.Director.World, vm.Director.ArcadeDirector, vm.Player);
                Assert.AreEqual(2, vm.Director.Expedition.SectorWaveIndex);
                Assert.AreEqual(0, mapVisibilityChanges.Count);

                // Зачищаем 2-ю волну -> стартует 3-я волна в том же секторе: карта не открывалась
                vm.Director.World.Enemies.Clear();
                vm.Director.Expedition.StepCombat(waveDelay + 0.05, vm.Director.World, vm.Director.ArcadeDirector, vm.Player);
                Assert.AreEqual(3, vm.Director.Expedition.SectorWaveIndex);
                Assert.AreEqual(0, mapVisibilityChanges.Count);

                // Зачищаем последнюю волну -> пауза зачистки -> отлёт -> выход на карту секторов (true)
                vm.Director.World.Enemies.Clear();
                vm.Director.Expedition.StepCombat(0.016, vm.Director.World, vm.Director.ArcadeDirector, vm.Player);
                vm.Director.Expedition.StepCombat(SectorExpeditionDirector.SectorClearPauseSeconds + 0.05, vm.Director.World, vm.Director.ArcadeDirector, vm.Player);
                Assert.AreEqual(ExpeditionPhase.DepartureWarp, vm.Director.Expedition.Phase);
                Assert.AreEqual(0, mapVisibilityChanges.Count);

                vm.Director.Expedition.CompleteDeparture();
                Assert.AreEqual(ExpeditionPhase.SectorMap, vm.Director.Expedition.Phase);
                CollectionAssert.AreEqual(new[] { true }, mapVisibilityChanges);

                // Прыгаем с карты в следующий боевой сектор -> карта закрывается (false)
                int nextNodeId = vm.Director.Expedition.CurrentNode.OutgoingNodeIds
                    .First(id =>
                    {
                        var t = vm.Director.Expedition.Map.GetNode(id)?.Type;
                        return t != SectorType.Shop && t != SectorType.UnknownSignal;
                    });
                Assert.IsTrue(vm.Director.Expedition.TryStartJumpToNode(nextNodeId, vm.Director.World, vm.Player));
                CollectionAssert.AreEqual(new[] { true }, mapVisibilityChanges);

                vm.Director.Expedition.FinishJumpIntoSector(vm.Director.World, vm.Director.ArcadeDirector, vm.Player);
                Assert.AreEqual(ExpeditionPhase.Combat, vm.Director.Expedition.Phase);
                CollectionAssert.AreEqual(new[] { true, false }, mapVisibilityChanges);
            }
            finally
            {
                vm.Dispose();
            }
        }

        [TestMethod]
        public void OpenAndCloseShop_FromMap_SwitchesToShopAndBackToMap()
        {
            var state = new MusicTrackState();
            Assert.AreEqual(MusicTransitionAction.StartActive, state.RequestMap(hasLiveTrack: false, currentEnvelope: 0f));
            Assert.AreEqual(MusicTrackKind.Map, state.ActiveTrack);

            var enterShop = state.RequestShop(hasLiveTrack: true, currentEnvelope: 1f);
            Assert.AreEqual(MusicTransitionAction.FadeOutToSwitch, enterShop);
            Assert.AreEqual(MusicTrackKind.Shop, state.PendingTrack);
            Assert.IsTrue(state.ResumeMapAfterShop);
            Assert.IsFalse(state.ResumeBattleAfterShop);
            Assert.IsFalse(state.ResumeMenuAfterShop);

            Assert.IsTrue(state.CompletePendingSwitch());
            Assert.AreEqual(MusicTrackKind.Shop, state.ActiveTrack);

            var exitShop = state.ExitShop(hasLiveTrack: true, currentEnvelope: 1f);
            Assert.AreEqual(MusicTransitionAction.FadeOutToSwitch, exitShop);
            Assert.AreEqual(MusicTrackKind.Map, state.PendingTrack);
            Assert.IsFalse(state.ResumeMapAfterShop);

            Assert.IsTrue(state.CompletePendingSwitch());
            Assert.AreEqual(MusicTrackKind.Map, state.ActiveTrack);
        }

        private sealed class TestLocalizationService : ILocalizationService
        {
            public string CurrentLanguage { get; private set; } = "ru";
            public CultureInfo CurrentCulture => CultureInfo.GetCultureInfo("ru-RU");
            public event Action<string> LanguageChanged;

            public void SetLanguage(string languageCode)
            {
                CurrentLanguage = languageCode;
                LanguageChanged?.Invoke(languageCode);
            }

            public string GetString(string key) => key;
            public ImageSource GetBannerImage() => null;
        }
    }
}
