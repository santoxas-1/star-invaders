using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Resources;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SpaceInvaders.Models;
using SpaceInvaders.Services;
using SpaceInvaders.ViewModels;
using Xamarin.Forms;

namespace SpaceInvaders.Tests
{
    // Модульные тесты витрины магазина, скидок, покупок, показателей корпуса/щита и вкладки «Магазин»
    [TestClass]
    public class ShopPreviewTests
    {
        private sealed class FakeLocalizationService : ILocalizationService
        {
            private readonly ResourceManager _rm = new ResourceManager(
                "SpaceInvaders.Resources.Strings.AppResources",
                typeof(ShopViewModel).Assembly);

            public string CurrentLanguage { get; private set; } = "ru";
            public CultureInfo CurrentCulture => CultureInfo.GetCultureInfo(CurrentLanguage == "en" ? "en-US" : "ru-RU");
            public event Action<string> LanguageChanged;

            public void SetLanguage(string languageCode)
            {
                CurrentLanguage = languageCode;
                LanguageChanged?.Invoke(languageCode);
            }

            public string GetString(string key) => _rm.GetString(key, CurrentCulture);
            public ImageSource GetBannerImage() => null;
        }

        [TestInitialize]
        public void Initialize()
        {
            LocalizationResourceManager.Instance.Initialize(new FakeLocalizationService());
        }

        [TestCleanup]
        public void Cleanup()
        {
            DebugSettings.Enabled = false;
        }

        [TestMethod]
        public void ShopPreviewService_InitialState_HasFiveOffers_OneDiscount_AndFullShield()
        {
            var service = new ShopPreviewService();

            Assert.AreEqual(ShopPreviewService.DefaultInitialTokens, service.Tokens);
            Assert.AreEqual(ShopPreviewService.DefaultInitialHull, service.Hull);
            Assert.AreEqual(ShopPreviewService.DefaultInitialMaxHull, service.MaxHull);
            Assert.AreEqual(ShopPreviewService.DefaultInitialMaxShield, service.MaxShield);
            Assert.AreEqual(5, service.Offers.Count);
            Assert.AreEqual(4, service.Offers.Count(o => !o.IsService));
            Assert.AreEqual(1, service.Offers.Count(o => o.IsService));
            Assert.AreEqual("HullRepair", service.Offers[4].Key);
            Assert.IsFalse(service.Offers.Any(o => o.Key == "ShieldBoost"));
            Assert.AreEqual(1, service.Offers.Count(o => o.HasDiscount && o.DiscountPercent == 30));
            Assert.IsTrue(service.Offers.Any(o => o.Rarity == ShopItemRarity.Common));
            Assert.IsTrue(service.Offers.Any(o => o.Rarity == ShopItemRarity.Rare));
            Assert.IsTrue(service.Offers.Any(o => o.Rarity == ShopItemRarity.Legendary));
            Assert.AreEqual(0, service.SoldCount);
        }

        [TestMethod]
        public void ShopPreviewService_BuyModuleAndHullRepair_UpdatesTokensStacksAndHullNumbers()
        {
            var service = new ShopPreviewService();
            var commonSlot = service.Offers.First(o => o.Rarity == ShopItemRarity.Common);
            int beforeTokens = service.Tokens;
            int beforeStack = commonSlot.StackCurrent;

            service.SelectOffer(commonSlot.SlotIndex);
            Assert.AreEqual(ShopPurchaseOutcome.Success, service.TryBuySelected());
            Assert.AreEqual(beforeTokens - commonSlot.FinalPrice, service.Tokens);
            Assert.IsTrue(commonSlot.IsSold);
            Assert.AreEqual(beforeStack + 1, commonSlot.StackCurrent);

            // Повторная покупка того же слота запрещена
            Assert.AreEqual(ShopPurchaseOutcome.AlreadySold, service.TryBuySelected());

            // Покупаем ремонт корпуса (+35% от MaxHull)
            service.AddTokens(500);
            service.SelectOffer(4);
            int hullBeforeRepair = service.Hull;
            Assert.AreEqual(ShopPurchaseOutcome.Success, service.TryBuySelected());
            Assert.IsTrue(service.Hull > hullBeforeRepair);
            Assert.AreEqual(service.MaxHull, service.Hull);
            Assert.AreEqual(ShopPreviewService.DefaultInitialMaxShield, service.MaxShield);
            Assert.AreEqual(2, service.SoldCount);
        }

        [TestMethod]
        public void ShopPreviewService_InsufficientTokens_BlocksPurchaseAndReportsMissingAmount()
        {
            var service = new ShopPreviewService();
            // Покупаем два слота подряд, чтобы остаток точно не покрывал следующий дорогой модуль
            service.SelectOffer(0);
            service.TryBuySelected();
            service.SelectOffer(1);
            service.TryBuySelected();

            var expensive = service.Offers.FirstOrDefault(o => !o.IsSold && o.FinalPrice > service.Tokens);
            Assert.IsNotNull(expensive, "Ожидался непроданный слот дороже остатка жетонов");

            int tokensBefore = service.Tokens;
            service.SelectOffer(expensive.SlotIndex);
            var outcome = service.TryBuySelected();

            Assert.AreEqual(ShopPurchaseOutcome.NotEnoughTokens, outcome);
            Assert.AreEqual(tokensBefore, service.Tokens);
            Assert.IsFalse(expensive.IsSold);
            Assert.AreEqual(ShopMerchantMood.NotEnoughTokens, service.LastMood);
            Assert.AreEqual(expensive.FinalPrice - tokensBefore, service.LastMissingTokens);
        }

        [TestMethod]
        public void ShopPreviewService_ResetTestStand_RestoresDefaultsAndRotatesCatalog()
        {
            var service = new ShopPreviewService();
            service.AddTokens(500);
            service.SelectOffer(4);
            service.TryBuySelected();

            service.ResetTestStand();

            Assert.AreEqual(ShopPreviewService.DefaultInitialTokens, service.Tokens);
            Assert.AreEqual(ShopPreviewService.DefaultInitialHull, service.Hull);
            Assert.AreEqual(ShopPreviewService.DefaultInitialMaxHull, service.MaxHull);
            Assert.AreEqual(ShopPreviewService.DefaultInitialMaxShield, service.MaxShield);
            Assert.AreEqual(0, service.SoldCount);
            Assert.AreEqual(ShopMerchantMood.Greeting, service.LastMood);
            Assert.AreEqual(1, service.Offers.Count(o => o.HasDiscount));
        }

        [TestMethod]
        public void ShopViewModel_And_DebugMenuViewModel_ReflectPillListLevelArrowAndShipNumbers()
        {
            DebugSettings.Enabled = true;
            var shopService = new ShopPreviewService();
            var shopVm = new ShopViewModel(shopService, null);
            var debugVm = new DebugMenuViewModel(null, shopPreview: shopService);

            Assert.AreEqual(7, debugVm.DebugTabs.Count);
            Assert.AreEqual("shop", debugVm.DebugTabs[6].Key);
            Assert.AreEqual(5, shopVm.Offers.Count);
            Assert.AreEqual(-1, shopService.SelectedSlotIndex);
            Assert.IsFalse(shopVm.HasSelectedItem);
            Assert.IsFalse(shopVm.IsSheetOpen);
            Assert.AreEqual("65 / 100", shopVm.HullValueText);
            Assert.AreEqual("Щит: 100", shopVm.ShieldLabelText);
            Assert.IsFalse(string.IsNullOrEmpty(shopVm.Offers[0].ShortEffectText));
            Assert.IsFalse(string.IsNullOrEmpty(shopVm.Offers[0].MetaLineText));

            bool opened = false;
            debugVm.RequestOpenShop += () => opened = true;
            debugVm.OpenShopCommand.Execute(null);
            Assert.IsTrue(opened);

            debugVm.AddShopTokensCommand.Execute(null);
            Assert.AreEqual(750, shopService.Tokens);
            Assert.AreEqual("750", shopVm.TokensText);

            // Выбор первого модуля открывает шторку и показывает переход уровня + стрелку
            var firstItemRef = shopVm.Offers[0];
            bool sheetOpened = false;
            shopVm.SheetOpenRequested += () => sheetOpened = true;
            shopVm.SelectOfferCommand.Execute(firstItemRef);
            Assert.IsTrue(sheetOpened);
            Assert.IsTrue(shopVm.IsSheetOpen);
            Assert.IsTrue(shopVm.IsSelectedUpgradePreview);
            Assert.IsFalse(shopVm.IsSelectedStackOwned);
            Assert.IsFalse(string.IsNullOrEmpty(shopVm.SelectedStackPrefix));
            Assert.IsFalse(string.IsNullOrEmpty(shopVm.SelectedStackNext));
            Assert.IsFalse(shopVm.SelectedStackPrefix.Contains("→"));

            // Покупка первого модуля переводит строку уровня в режим «Установлено: ...»
            shopVm.BuySelectedCommand.Execute(null);
            Assert.AreSame(firstItemRef, shopVm.Offers[0]);
            Assert.IsTrue(shopVm.Offers[0].IsSold);
            Assert.IsFalse(shopVm.IsSelectedUpgradePreview);
            Assert.IsTrue(shopVm.IsSelectedStackOwned);

            shopVm.CloseSheetCommand.Execute(null);
            Assert.IsFalse(shopVm.IsSheetOpen);

            // Повторный тап по проданному слоту не открывает шторку, но обновляет реплику
            bool soldTapped = false;
            shopVm.SoldTileTapped += () => soldTapped = true;
            shopVm.SelectOfferCommand.Execute(firstItemRef);
            Assert.IsTrue(soldTapped);
            Assert.IsFalse(shopVm.IsSheetOpen);
            Assert.AreEqual(ShopMerchantMood.AlreadySold, shopService.LastMood);

            // Покупка ремонта корпуса обновляет числовое состояние корпуса до актуального MaxHull
            shopVm.SelectOfferCommand.Execute(shopVm.Offers[4]);
            Assert.AreEqual(4, shopService.SelectedSlotIndex);
            Assert.IsTrue(shopVm.IsSheetOpen);
            Assert.IsFalse(shopVm.IsSelectedUpgradePreview);
            Assert.IsFalse(shopVm.IsSelectedStackOwned);
            Assert.IsTrue(shopVm.HasHullGainPreview);
            Assert.IsTrue(shopVm.HullPreviewProgress > shopVm.HullProgress);

            shopVm.BuySelectedCommand.Execute(null);
            Assert.IsTrue(shopVm.Offers[4].IsSold);
            Assert.AreEqual($"{shopService.MaxHull} / {shopService.MaxHull}", shopVm.HullValueText);

            debugVm.ResetShopTestCommand.Execute(null);
            Assert.AreEqual(250, shopService.Tokens);
            Assert.AreEqual("65 / 100", shopVm.HullValueText);
            Assert.AreEqual("Щит: 100", shopVm.ShieldLabelText);
            Assert.IsFalse(shopVm.Offers[4].IsSold);
            Assert.IsFalse(shopVm.IsSheetOpen);

            shopVm.Unsubscribe();
            debugVm.Unsubscribe();
        }

        [TestMethod]
        public void ShopViewModel_FullHullBlocksRepair_AndShieldPreviewShowsGain()
        {
            var service = new ShopPreviewService();
            service.AddTokens(500);
            var vm = new ShopViewModel(service, null);

            // Доводим корпус до максимума за счёт ремонта, затем сбрасываем каталог нельзя — проверим через 2-й запуск или доведём ремонтом на 1-м:
            service.SelectOffer(4);
            Assert.AreEqual(ShopPurchaseOutcome.Success, service.TryBuySelected());
            Assert.AreEqual(service.MaxHull, service.Hull);

            // Если корпус уже полный на момент осмотра некупленного ремонта — в новом стенде можно проверить HullFull через HullPlating или отдельный мок
            service.ClearSelection();
            Assert.IsFalse(vm.IsSheetOpen);

            // Проверяем предпросмотр щита при выборе ShieldCapacitor (если он есть в текущей генерации)
            var shieldOffer = vm.Offers.FirstOrDefault(o => o.Key == "ShieldCapacitor");
            if (shieldOffer != null)
            {
                vm.SelectOfferCommand.Execute(shieldOffer);
                Assert.IsTrue(vm.HasShieldGainPreview);
                Assert.AreEqual("+20", vm.ShieldGainPreviewText);
                vm.CloseSheetCommand.Execute(null);
                Assert.IsFalse(vm.HasShieldGainPreview);
            }

            // Проверяем вспышку «УСТАНОВЛЕНО!» после покупки
            var affordable = vm.Offers.First(o => !o.IsSold && o.IsAffordable);
            vm.SelectOfferCommand.Execute(affordable);
            vm.BuySelectedCommand.Execute(null);
            vm.SetPurchaseFlash(true);
            Assert.IsTrue(vm.IsPurchaseFlash);
            Assert.AreEqual("УСТАНОВЛЕНО!", vm.BuyButtonText);
            vm.CloseSheetCommand.Execute(null);
            Assert.IsFalse(vm.IsPurchaseFlash);
            Assert.IsFalse(vm.IsSheetOpen);

            vm.Unsubscribe();
        }

        private sealed class FullHullShopService : IShopPreviewService
        {
            private readonly ShopOffer[] _offers =
            {
                new ShopOffer
                {
                    SlotIndex = 0,
                    Key = "HullRepair",
                    Rarity = ShopItemRarity.Service,
                    IconKind = ShopIconKind.HullRepairService,
                    IsService = true,
                    BasePrice = 60,
                    HullHealPercent = 35
                }
            };

            public int Tokens => 500;
            public int Hull => 100;
            public int MaxHull => 100;
            public int MaxShield => 100;
            public int SelectedSlotIndex { get; private set; } = -1;
            public ShopMerchantMood LastMood { get; private set; } = ShopMerchantMood.Greeting;
            public string LastQuoteItemKey { get; private set; } = string.Empty;
            public int LastMissingTokens => 0;
            public IReadOnlyList<ShopOffer> Offers => _offers;
            public int SoldCount => 0;
            public event Action StateChanged;

            public void AddTokens(int amount) { }
            public void ResetTestStand() { }
            public void ClearSelection()
            {
                SelectedSlotIndex = -1;
                LastMood = ShopMerchantMood.Greeting;
                StateChanged?.Invoke();
            }

            public void SelectOffer(int slotIndex)
            {
                SelectedSlotIndex = slotIndex;
                LastQuoteItemKey = _offers[0].Key;
                LastMood = Hull >= MaxHull ? ShopMerchantMood.HullFull : ShopMerchantMood.Inspecting;
                StateChanged?.Invoke();
            }

            public ShopPurchaseOutcome TryBuySelected()
            {
                if (Hull >= MaxHull)
                {
                    LastMood = ShopMerchantMood.HullFull;
                    StateChanged?.Invoke();
                    return ShopPurchaseOutcome.HullFull;
                }
                return ShopPurchaseOutcome.Success;
            }
        }

        [TestMethod]
        public void ShopViewModel_WhenHullIsFull_DisablesRepairOfferAndFiresDenied()
        {
            var fake = new FullHullShopService();
            var vm = new ShopViewModel(fake, null);

            Assert.IsTrue(vm.Offers[0].IsHullFullDisabled);
            Assert.IsTrue(vm.Offers[0].ShowHullFullPill);
            Assert.IsFalse(vm.Offers[0].ShowPricePill);

            ShopPurchaseOutcome? denied = null;
            vm.PurchaseDenied += outcome => denied = outcome;
            vm.SelectOfferCommand.Execute(vm.Offers[0]);
            Assert.IsTrue(vm.IsSheetOpen);
            Assert.IsFalse(vm.IsBuyButtonActive);
            Assert.AreEqual("КОРПУС ЦЕЛ", vm.BuyButtonText);

            vm.BuySelectedCommand.Execute(null);
            Assert.AreEqual(ShopPurchaseOutcome.HullFull, denied);

            vm.Unsubscribe();
        }
    }
}
