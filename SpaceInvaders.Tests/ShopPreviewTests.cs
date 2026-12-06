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
    // Модульные тесты витрины магазина, прямой покупки, уникальных фраз торговца, показателей и вкладки «Магазин»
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

            Assert.AreEqual(ShopPurchaseOutcome.Success, service.TryBuyOffer(commonSlot.SlotIndex));
            Assert.AreEqual(beforeTokens - commonSlot.FinalPrice, service.Tokens);
            Assert.IsTrue(commonSlot.IsSold);
            Assert.AreEqual(beforeStack + 1, commonSlot.StackCurrent);

            // Повторная покупка того же слота запрещена
            Assert.AreEqual(ShopPurchaseOutcome.AlreadySold, service.TryBuyOffer(commonSlot.SlotIndex));

            // Покупаем ремонт корпуса (+35% от MaxHull)
            service.AddTokens(500);
            int hullBeforeRepair = service.Hull;
            Assert.AreEqual(ShopPurchaseOutcome.Success, service.TryBuyOffer(4));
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
            service.TryBuyOffer(0);
            service.TryBuyOffer(1);

            var expensive = service.Offers.FirstOrDefault(o => !o.IsSold && o.FinalPrice > service.Tokens);
            Assert.IsNotNull(expensive, "Ожидался непроданный слот дороже остатка жетонов");

            int tokensBefore = service.Tokens;
            var outcome = service.TryBuyOffer(expensive.SlotIndex);

            Assert.AreEqual(ShopPurchaseOutcome.NotEnoughTokens, outcome);
            Assert.AreEqual(tokensBefore, service.Tokens);
            Assert.IsFalse(expensive.IsSold);
            Assert.AreEqual(ShopMerchantMood.NotEnoughTokens, service.LastMood);
            Assert.AreEqual(expensive.FinalPrice - tokensBefore, service.LastMissingTokens);

            // Тап по самой карточке дорогого товара всё равно показывает его фразу торговца, а не блокировку
            service.SelectOffer(expensive.SlotIndex);
            Assert.AreEqual(ShopMerchantMood.Inspecting, service.LastMood);
            Assert.AreEqual(expensive.Key, service.LastQuoteItemKey);
        }

        [TestMethod]
        public void ShopPreviewService_ResetTestStand_RestoresDefaultsAndRotatesCatalog()
        {
            var service = new ShopPreviewService();
            service.AddTokens(500);
            service.TryBuyOffer(4);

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
        public void ShopViewModel_And_DebugMenuViewModel_DirectBuy_TabThirdPlace_AndDistinctQuotes()
        {
            DebugSettings.Enabled = true;
            var shopService = new ShopPreviewService();
            var shopVm = new ShopViewModel(shopService, null);
            var debugVm = new DebugMenuViewModel(null, shopPreview: shopService);

            Assert.AreEqual(7, debugVm.DebugTabs.Count);
            Assert.AreEqual("shop", debugVm.DebugTabs[2].Key);
            Assert.AreEqual(5, shopVm.Offers.Count);
            Assert.AreEqual(-1, shopService.SelectedSlotIndex);
            Assert.IsFalse(shopVm.HasSelectedItem);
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

            // Тап по карточке каждого предложения меняет фразу торговца на уникальную фразу товара
            var quotesSeen = new HashSet<string>();
            for (int i = 0; i < shopVm.Offers.Count; i++)
            {
                bool selectedEvent = false;
                shopVm.OfferSelected += () => selectedEvent = true;
                shopVm.SelectOfferCommand.Execute(shopVm.Offers[i]);
                Assert.IsTrue(selectedEvent);
                Assert.IsTrue(shopVm.Offers[i].IsSelected);
                quotesSeen.Add(shopVm.MerchantQuote);
            }
            Assert.AreEqual(shopVm.Offers.Count, quotesSeen.Count);

            // Покупка напрямую через кнопку цены на карточке
            var firstItemRef = shopVm.Offers[0];
            string boughtKey = null;
            shopVm.PurchaseSucceeded += key => boughtKey = key;
            firstItemRef.BuyCommand.Execute(firstItemRef);
            Assert.AreEqual(firstItemRef.Key, boughtKey);
            Assert.IsTrue(firstItemRef.IsSold);
            Assert.AreEqual(ShopMerchantMood.Purchased, shopService.LastMood);

            // Повторный тап по проданному слоту обновляет фразу торговца и сообщает SoldTileTapped
            bool soldTapped = false;
            shopVm.SoldTileTapped += () => soldTapped = true;
            shopVm.SelectOfferCommand.Execute(firstItemRef);
            Assert.IsTrue(soldTapped);
            Assert.AreEqual(ShopMerchantMood.AlreadySold, shopService.LastMood);

            // При выборе ремонта виден предпросмотр корпуса, а покупка обновляет полоску до MaxHull
            shopVm.SelectOfferCommand.Execute(shopVm.Offers[4]);
            Assert.IsTrue(shopVm.HasHullGainPreview);
            Assert.IsTrue(shopVm.HullPreviewProgress > shopVm.HullProgress);

            shopVm.Offers[4].BuyCommand.Execute(shopVm.Offers[4]);
            Assert.IsTrue(shopVm.Offers[4].IsSold);
            Assert.AreEqual($"{shopService.MaxHull} / {shopService.MaxHull}", shopVm.HullValueText);
            Assert.IsFalse(shopVm.HasHullGainPreview);

            debugVm.ResetShopTestCommand.Execute(null);
            Assert.AreEqual(250, shopService.Tokens);
            Assert.AreEqual("65 / 100", shopVm.HullValueText);
            Assert.AreEqual("Щит: 100", shopVm.ShieldLabelText);
            Assert.IsFalse(shopVm.Offers[4].IsSold);

            shopVm.Unsubscribe();
            debugVm.Unsubscribe();
        }

        private sealed class AllItemsCatalogShopService : IShopPreviewService
        {
            private readonly ShopOffer[] _offers;

            public AllItemsCatalogShopService(int hull = 65, int tokens = 500)
            {
                Hull = hull;
                Tokens = tokens;
                _offers = new[]
                {
                    new ShopOffer { SlotIndex = 0, Key = "FireRate", Rarity = ShopItemRarity.Common, BasePrice = 80 },
                    new ShopOffer { SlotIndex = 1, Key = "HullPlating", Rarity = ShopItemRarity.Common, BasePrice = 85 },
                    new ShopOffer { SlotIndex = 2, Key = "Thruster", Rarity = ShopItemRarity.Common, BasePrice = 75 },
                    new ShopOffer { SlotIndex = 3, Key = "ShieldCapacitor", Rarity = ShopItemRarity.Rare, BasePrice = 120 },
                    new ShopOffer { SlotIndex = 4, Key = "WeaponDamage", Rarity = ShopItemRarity.Rare, BasePrice = 130 },
                    new ShopOffer { SlotIndex = 5, Key = "ChainArc", Rarity = ShopItemRarity.Rare, BasePrice = 145 },
                    new ShopOffer { SlotIndex = 6, Key = "MultiBarrel", Rarity = ShopItemRarity.Legendary, BasePrice = 230 },
                    new ShopOffer { SlotIndex = 7, Key = "HullRepair", Rarity = ShopItemRarity.Service, IsService = true, BasePrice = 60, HullHealPercent = 35 }
                };
            }

            public int Tokens { get; }
            public int Hull { get; }
            public int MaxHull => 100;
            public int MaxShield => 100;
            public int SelectedSlotIndex { get; private set; } = -1;
            public ShopMerchantMood LastMood { get; private set; } = ShopMerchantMood.Greeting;
            public string LastQuoteItemKey { get; private set; } = string.Empty;
            public int LastMissingTokens { get; private set; }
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
                LastQuoteItemKey = _offers[slotIndex].Key;
                LastMood = ShopMerchantMood.Inspecting;
                StateChanged?.Invoke();
            }

            public ShopPurchaseOutcome TryBuySelected() => TryBuyOffer(SelectedSlotIndex);

            public ShopPurchaseOutcome TryBuyOffer(int slotIndex)
            {
                var offer = _offers[slotIndex];
                if (offer.HullHealPercent > 0 && Hull >= MaxHull)
                {
                    LastMood = ShopMerchantMood.HullFull;
                    StateChanged?.Invoke();
                    return ShopPurchaseOutcome.HullFull;
                }
                if (Tokens < offer.FinalPrice)
                {
                    LastMood = ShopMerchantMood.NotEnoughTokens;
                    LastMissingTokens = offer.FinalPrice - Tokens;
                    StateChanged?.Invoke();
                    return ShopPurchaseOutcome.NotEnoughTokens;
                }
                return ShopPurchaseOutcome.Success;
            }
        }

        [TestMethod]
        public void ShopViewModel_AllEightItemsHaveDistinctQuotes_AndShieldPreviewWorks()
        {
            var fake = new AllItemsCatalogShopService(hull: 65, tokens: 50);
            var vm = new ShopViewModel(fake, null);

            var uniqueQuotes = new HashSet<string>();
            for (int i = 0; i < vm.Offers.Count; i++)
            {
                vm.SelectOfferCommand.Execute(vm.Offers[i]);
                Assert.IsFalse(string.IsNullOrEmpty(vm.MerchantQuote));
                uniqueQuotes.Add(vm.MerchantQuote);
            }

            // Даже при нехватке жетонов (50 < цен всех 8 позиций) все 8 фраз при тапе уникальны
            Assert.AreEqual(8, uniqueQuotes.Count);

            // Предпросмотр щита при выборе ShieldCapacitor
            vm.SelectOfferCommand.Execute(vm.Offers[3]);
            Assert.IsTrue(vm.HasShieldGainPreview);
            Assert.AreEqual("+20", vm.ShieldGainPreviewText);

            // Нажатие на кнопку цены при нехватке жетонов вызывает тряску и отказ
            bool shaken = false;
            ShopPurchaseOutcome? denied = null;
            vm.Offers[6].ShakePriceRequested += () => shaken = true;
            vm.PurchaseDenied += outcome => denied = outcome;
            vm.Offers[6].BuyCommand.Execute(vm.Offers[6]);
            Assert.IsTrue(shaken);
            Assert.AreEqual(ShopPurchaseOutcome.NotEnoughTokens, denied);

            vm.Unsubscribe();
        }

        [TestMethod]
        public void ShopViewModel_WhenHullIsFull_DisablesRepairOfferAndShakesOnTap()
        {
            var fake = new AllItemsCatalogShopService(hull: 100, tokens: 500);
            var vm = new ShopViewModel(fake, null);
            var repair = vm.Offers[7];

            Assert.IsTrue(repair.IsHullFullDisabled);
            Assert.IsTrue(repair.ShowHullFullPill);
            Assert.IsFalse(repair.ShowPricePill);

            bool shaken = false;
            ShopPurchaseOutcome? denied = null;
            repair.ShakePriceRequested += () => shaken = true;
            vm.PurchaseDenied += outcome => denied = outcome;

            repair.BuyCommand.Execute(repair);
            Assert.IsTrue(shaken);
            Assert.AreEqual(ShopPurchaseOutcome.HullFull, denied);

            vm.Unsubscribe();
        }
    }
}
