using System;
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
            Assert.IsTrue(shopVm.HasSelectedItem);
            Assert.AreEqual("65 / 100", shopVm.HullValueText);
            Assert.AreEqual("Щит: 100", shopVm.ShieldLabelText);
            Assert.IsTrue(shopVm.IsSelectedUpgradePreview);
            Assert.IsFalse(shopVm.IsSelectedStackOwned);
            Assert.IsFalse(string.IsNullOrEmpty(shopVm.SelectedStackPrefix));
            Assert.IsFalse(string.IsNullOrEmpty(shopVm.SelectedStackNext));
            Assert.IsFalse(shopVm.SelectedStackPrefix.Contains("→"));

            bool opened = false;
            debugVm.RequestOpenShop += () => opened = true;
            debugVm.OpenShopCommand.Execute(null);
            Assert.IsTrue(opened);

            debugVm.AddShopTokensCommand.Execute(null);
            Assert.AreEqual(750, shopService.Tokens);
            Assert.AreEqual("750", shopVm.TokensText);

            // Покупка первого модуля переводит строку уровня в режим «Установлено: ...»
            var firstItemRef = shopVm.Offers[0];
            shopVm.SelectOfferCommand.Execute(firstItemRef);
            shopVm.BuySelectedCommand.Execute(null);
            Assert.AreSame(firstItemRef, shopVm.Offers[0]);
            Assert.IsTrue(shopVm.Offers[0].IsSold);
            Assert.IsFalse(shopVm.IsSelectedUpgradePreview);
            Assert.IsTrue(shopVm.IsSelectedStackOwned);
            Assert.IsFalse(shopVm.IsBuyButtonActive);

            // Покупка ремонта корпуса обновляет числовое состояние корпуса до актуального MaxHull
            shopVm.SelectOfferCommand.Execute(shopVm.Offers[4]);
            Assert.AreEqual(4, shopService.SelectedSlotIndex);
            Assert.IsFalse(shopVm.IsSelectedUpgradePreview);
            Assert.IsFalse(shopVm.IsSelectedStackOwned);
            shopVm.BuySelectedCommand.Execute(null);
            Assert.IsTrue(shopVm.Offers[4].IsSold);
            Assert.AreEqual($"{shopService.MaxHull} / {shopService.MaxHull}", shopVm.HullValueText);

            debugVm.ResetShopTestCommand.Execute(null);
            Assert.AreEqual(250, shopService.Tokens);
            Assert.AreEqual("65 / 100", shopVm.HullValueText);
            Assert.AreEqual("Щит: 100", shopVm.ShieldLabelText);
            Assert.IsFalse(shopVm.Offers[4].IsSold);

            shopVm.Unsubscribe();
            debugVm.Unsubscribe();
        }
    }
}
