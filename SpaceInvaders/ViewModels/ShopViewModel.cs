using System;
using System.Collections.Generic;
using System.Windows.Input;
using SpaceInvaders.Models;
using SpaceInvaders.Services;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Строка предложения в компактной витрине орбитального магазина
    public sealed class ShopOfferItemViewModel : BaseViewModel
    {
        public int SlotIndex { get; set; }
        public string Key { get; set; }
        public ShopIconKind IconKind { get; set; }
        public Color IconTintColor { get; set; }
        public string ShortEffectText { get; set; }
        public string Description { get; set; }
        public string RarityLabel { get; set; }
        public string MetaLineText { get; set; }
        public string MetaColorHex { get; set; }
        public string BasePriceText { get; set; }
        public string FinalPriceText { get; set; }
        public bool HasDiscount { get; set; }
        public string DiscountTagText { get; set; }
        public bool IsSold { get; set; }
        public bool IsNotSold => !IsSold;
        public bool IsSelected { get; set; }
        public bool IsAffordable { get; set; }
        public bool IsHullFullDisabled { get; set; }
        public bool ShowPricePill => !IsSold && !IsHullFullDisabled;
        public bool ShowHullFullPill => !IsSold && IsHullFullDisabled;
        public bool ShowLockIcon => !IsSold && !IsHullFullDisabled && !IsAffordable;
        public string HullFullBadgeText { get; set; }
        public string SoldStampText { get; set; }
        public string AccentHex { get; set; }
        public string TileBackgroundHex { get; set; }
        public string TileBorderHex { get; set; }
        public string PriceColorHex { get; set; }
        public double TileOpacity { get; set; }
        public string AccessibilitySummary { get; set; }
        public ICommand SelectCommand { get; set; }

        public void NotifyVisualChanged()
        {
            OnPropertyChanged(nameof(IconKind));
            OnPropertyChanged(nameof(IconTintColor));
            OnPropertyChanged(nameof(Title));
            OnPropertyChanged(nameof(ShortEffectText));
            OnPropertyChanged(nameof(Description));
            OnPropertyChanged(nameof(RarityLabel));
            OnPropertyChanged(nameof(MetaLineText));
            OnPropertyChanged(nameof(MetaColorHex));
            OnPropertyChanged(nameof(BasePriceText));
            OnPropertyChanged(nameof(FinalPriceText));
            OnPropertyChanged(nameof(HasDiscount));
            OnPropertyChanged(nameof(DiscountTagText));
            OnPropertyChanged(nameof(IsSold));
            OnPropertyChanged(nameof(IsNotSold));
            OnPropertyChanged(nameof(IsSelected));
            OnPropertyChanged(nameof(IsAffordable));
            OnPropertyChanged(nameof(IsHullFullDisabled));
            OnPropertyChanged(nameof(ShowPricePill));
            OnPropertyChanged(nameof(ShowHullFullPill));
            OnPropertyChanged(nameof(ShowLockIcon));
            OnPropertyChanged(nameof(HullFullBadgeText));
            OnPropertyChanged(nameof(SoldStampText));
            OnPropertyChanged(nameof(AccentHex));
            OnPropertyChanged(nameof(TileBackgroundHex));
            OnPropertyChanged(nameof(TileBorderHex));
            OnPropertyChanged(nameof(PriceColorHex));
            OnPropertyChanged(nameof(TileOpacity));
            OnPropertyChanged(nameof(AccessibilitySummary));
        }
    }

    // ViewModel полноэкранного орбитального магазина с чистой витриной и выезжающей шторкой осмотра
    public sealed class ShopViewModel : BaseViewModel
    {
        private readonly IShopPreviewService _shop;
        private readonly ILocalizationService _localization;
        private readonly List<ShopOfferItemViewModel> _items = new List<ShopOfferItemViewModel>(5);

        private IReadOnlyList<ShopOfferItemViewModel> _offers = Array.Empty<ShopOfferItemViewModel>();
        private ShopOfferItemViewModel _selectedItem;
        private bool _isPurchaseFlash;
        private bool _disposed;

        public event Action RequestClose;
        public event Action SheetOpenRequested;
        public event Action SoldTileTapped;
        public event Action<string> PurchaseSucceeded;
        public event Action<ShopPurchaseOutcome> PurchaseDenied;

        public ICommand SelectOfferCommand { get; }
        public ICommand CloseSheetCommand { get; }
        public ICommand BuySelectedCommand { get; }
        public ICommand LeaveCommand { get; }

        public IReadOnlyList<ShopOfferItemViewModel> Offers => _offers;

        public ShopOfferItemViewModel SelectedItem => _selectedItem;
        public bool HasSelectedItem => _selectedItem != null;
        public bool IsSheetOpen => _selectedItem != null;
        public bool IsPurchaseFlash => _isPurchaseFlash;
        public string SheetAccentHex => _selectedItem != null ? _selectedItem.AccentHex : "#2DD4BF";

        public string StationTitle => Loc("Shop_StationTitle", "ОРБИТАЛЬНЫЙ ТОРГОВЕЦ");
        public string StationSubtitle => Loc("Shop_StationSubtitle", "ТОРГОВЫЙ ПОСТ «ОРИОН-7»");
        public string TokensText => _shop.Tokens.ToString();
        public string HullTitleText => Loc("Shop_HullLabel", "Корпус");
        public string HullValueText => string.Format("{0} / {1}", _shop.Hull, _shop.MaxHull);
        public double HullProgress => _shop.MaxHull > 0 ? Math.Max(0.0, Math.Min(1.0, (double)_shop.Hull / _shop.MaxHull)) : 0.0;
        public string ShieldLabelText => string.Format(Loc("Shop_ShieldValueFormat", "Щит: {0}"), _shop.MaxShield);
        public string LeaveButtonText => Loc("Shop_LeaveButton", "ПОКИНУТЬ СТАНЦИЮ");
        public string SheetCloseA11yText => Loc("Shop_SheetCloseA11y", "Закрыть карточку товара");
        public string TokensA11yText => string.Format(Loc("Shop_TokensA11yFormat", "Баланс: {0} энергожетонов"), _shop.Tokens);
        public string HullA11yText => string.Format(Loc("Shop_HullA11yFormat", "Корпус: {0} из {1}"), _shop.Hull, _shop.MaxHull);
        public string ShieldA11yText => string.Format(Loc("Shop_ShieldA11yFormat", "Энергощит: {0}"), _shop.MaxShield);

        public double HullPreviewProgress { get; private set; }
        public string HullGainPreviewText { get; private set; }
        public bool HasHullGainPreview => !string.IsNullOrEmpty(HullGainPreviewText);
        public string ShieldGainPreviewText { get; private set; }
        public bool HasShieldGainPreview => !string.IsNullOrEmpty(ShieldGainPreviewText);

        public string MerchantQuote { get; private set; }
        public string SheetMerchantQuote { get; private set; }
        public string BuyButtonText { get; private set; }
        public bool IsBuyButtonActive { get; private set; }
        public string BuyFillHex { get; private set; }
        public string BuyBorderHex { get; private set; }
        public string BuyTextHex { get; private set; }
        public double BuyButtonOpacity { get; private set; }

        public bool IsSelectedUpgradePreview { get; private set; }
        public bool IsSelectedStackOwned { get; private set; }
        public string SelectedStackPrefix { get; private set; }
        public string SelectedStackNext { get; private set; }
        public string SelectedStackDetail { get; private set; }

        public ShopViewModel() : this(
            App.GetService<IShopPreviewService>() ?? new ShopPreviewService(),
            App.GetService<ILocalizationService>())
        {
        }

        public ShopViewModel(IShopPreviewService shop, ILocalizationService localization = null)
        {
            _shop = shop ?? new ShopPreviewService();
            _localization = localization;

            SelectOfferCommand = new Command<object>(OnSelectOffer);
            CloseSheetCommand = new Command(OnCloseSheet);
            BuySelectedCommand = new Command(OnBuySelected);
            LeaveCommand = new Command(() => RequestClose?.Invoke());

            _shop.StateChanged += OnShopStateChanged;
            if (_localization != null)
            {
                _localization.LanguageChanged += OnLanguageChanged;
            }

            RebuildFromState();
        }

        public void Unsubscribe()
        {
            if (_disposed) return;
            _disposed = true;
            _shop.StateChanged -= OnShopStateChanged;
            if (_localization != null)
            {
                _localization.LanguageChanged -= OnLanguageChanged;
            }
        }

        // Кратковременное состояние «Установлено!» перед плавным закрытием шторки
        public void SetPurchaseFlash(bool active)
        {
            if (_isPurchaseFlash == active) return;
            _isPurchaseFlash = active;
            UpdateInspectorState(_shop.Offers);
            UpdateStatPreviews();
            SheetMerchantQuote = BuildSheetMerchantQuote();
            NotifyHeaderAndInspectorProperties();
        }

        private void OnShopStateChanged() => RebuildFromState();
        private void OnLanguageChanged(string _) => RebuildFromState();

        private void OnSelectOffer(object parameter)
        {
            int slotIndex = -1;
            if (parameter is ShopOfferItemViewModel item)
            {
                slotIndex = item.SlotIndex;
            }
            else if (parameter is int index)
            {
                slotIndex = index;
            }

            if (slotIndex < 0 || slotIndex >= _shop.Offers.Count) return;

            bool isSold = _shop.Offers[slotIndex].IsSold;
            _isPurchaseFlash = false;
            _shop.SelectOffer(slotIndex);

            if (isSold)
            {
                SoldTileTapped?.Invoke();
            }
            else
            {
                SheetOpenRequested?.Invoke();
            }
        }

        private void OnCloseSheet()
        {
            _isPurchaseFlash = false;
            _shop.ClearSelection();
        }

        private void OnBuySelected()
        {
            if (_isPurchaseFlash) return;

            string key = _selectedItem?.Key ?? string.Empty;
            var outcome = _shop.TryBuySelected();

            if (outcome == ShopPurchaseOutcome.Success)
            {
                PurchaseSucceeded?.Invoke(key);
            }
            else if (outcome == ShopPurchaseOutcome.NotEnoughTokens || outcome == ShopPurchaseOutcome.HullFull)
            {
                PurchaseDenied?.Invoke(outcome);
            }
        }

        private void RebuildFromState()
        {
            var offers = _shop.Offers;
            int selectedIdx = _shop.SelectedSlotIndex;

            bool sameCatalog = _items.Count == offers.Count;
            if (sameCatalog)
            {
                for (int i = 0; i < offers.Count; i++)
                {
                    if (_items[i].SlotIndex != offers[i].SlotIndex ||
                        !string.Equals(_items[i].Key, offers[i].Key, StringComparison.Ordinal))
                    {
                        sameCatalog = false;
                        break;
                    }
                }
            }

            if (!sameCatalog)
            {
                _items.Clear();
                for (int i = 0; i < offers.Count; i++)
                {
                    var vm = new ShopOfferItemViewModel();
                    ApplyOfferToItem(vm, offers[i], i == selectedIdx);
                    _items.Add(vm);
                }
                _offers = _items.ToArray();
                OnPropertyChanged(nameof(Offers));
            }
            else
            {
                for (int i = 0; i < offers.Count; i++)
                {
                    ApplyOfferToItem(_items[i], offers[i], i == selectedIdx);
                    _items[i].NotifyVisualChanged();
                }
            }

            _selectedItem = selectedIdx >= 0 && selectedIdx < _items.Count
                ? _items[selectedIdx]
                : null;

            if (_selectedItem == null)
            {
                _isPurchaseFlash = false;
            }

            UpdateInspectorState(offers);
            UpdateStatPreviews();
            MerchantQuote = BuildHeaderMerchantQuote();
            SheetMerchantQuote = BuildSheetMerchantQuote();
            NotifyHeaderAndInspectorProperties();
        }

        private void NotifyHeaderAndInspectorProperties()
        {
            OnPropertyChanged(nameof(SelectedItem));
            OnPropertyChanged(nameof(HasSelectedItem));
            OnPropertyChanged(nameof(IsSheetOpen));
            OnPropertyChanged(nameof(IsPurchaseFlash));
            OnPropertyChanged(nameof(SheetAccentHex));
            OnPropertyChanged(nameof(StationTitle));
            OnPropertyChanged(nameof(StationSubtitle));
            OnPropertyChanged(nameof(TokensText));
            OnPropertyChanged(nameof(HullTitleText));
            OnPropertyChanged(nameof(HullValueText));
            OnPropertyChanged(nameof(HullProgress));
            OnPropertyChanged(nameof(HullPreviewProgress));
            OnPropertyChanged(nameof(HullGainPreviewText));
            OnPropertyChanged(nameof(HasHullGainPreview));
            OnPropertyChanged(nameof(ShieldLabelText));
            OnPropertyChanged(nameof(ShieldGainPreviewText));
            OnPropertyChanged(nameof(HasShieldGainPreview));
            OnPropertyChanged(nameof(LeaveButtonText));
            OnPropertyChanged(nameof(SheetCloseA11yText));
            OnPropertyChanged(nameof(TokensA11yText));
            OnPropertyChanged(nameof(HullA11yText));
            OnPropertyChanged(nameof(ShieldA11yText));
            OnPropertyChanged(nameof(MerchantQuote));
            OnPropertyChanged(nameof(SheetMerchantQuote));
            OnPropertyChanged(nameof(BuyButtonText));
            OnPropertyChanged(nameof(IsBuyButtonActive));
            OnPropertyChanged(nameof(BuyFillHex));
            OnPropertyChanged(nameof(BuyBorderHex));
            OnPropertyChanged(nameof(BuyTextHex));
            OnPropertyChanged(nameof(BuyButtonOpacity));
            OnPropertyChanged(nameof(IsSelectedUpgradePreview));
            OnPropertyChanged(nameof(IsSelectedStackOwned));
            OnPropertyChanged(nameof(SelectedStackPrefix));
            OnPropertyChanged(nameof(SelectedStackNext));
            OnPropertyChanged(nameof(SelectedStackDetail));
        }

        private void ApplyOfferToItem(ShopOfferItemViewModel vm, ShopOffer offer, bool isSelected)
        {
            bool isHullFullDisabled = offer.HullHealPercent > 0 && _shop.Hull >= _shop.MaxHull && !offer.IsSold;
            bool isAffordable = _shop.Tokens >= offer.FinalPrice;
            string accent = GetRarityAccentHex(offer.Rarity);
            string title = GetOfferTitle(offer.Key);
            string shortEffect = GetOfferShortEffect(offer.Key);
            string rarityLabel = GetRarityLabel(offer.Rarity);

            string metaLine = offer.IsService
                ? FormatSentenceCase(Loc("Shop_BadgeService", "УСЛУГА"))
                : string.Format("{0}/{1} · {2}", offer.StackCurrent, offer.StackMax, FormatSentenceCase(rarityLabel));

            vm.SlotIndex = offer.SlotIndex;
            vm.Key = offer.Key;
            vm.IconKind = offer.IconKind;
            vm.IconTintColor = offer.IsSold ? Color.FromHex("#64748B") : Color.FromHex(accent);
            vm.Title = title;
            vm.ShortEffectText = shortEffect;
            vm.Description = GetOfferDescription(offer.Key);
            vm.RarityLabel = rarityLabel;
            vm.MetaLineText = metaLine;
            vm.MetaColorHex = offer.IsSold ? "#64748B" : accent;
            vm.BasePriceText = offer.BasePrice.ToString();
            vm.FinalPriceText = offer.FinalPrice.ToString();
            vm.HasDiscount = offer.HasDiscount && !offer.IsSold && !isHullFullDisabled;
            vm.DiscountTagText = offer.HasDiscount ? string.Format("-{0}%", offer.DiscountPercent) : string.Empty;
            vm.IsSold = offer.IsSold;
            vm.IsSelected = isSelected;
            vm.IsAffordable = isAffordable;
            vm.IsHullFullDisabled = isHullFullDisabled;
            vm.HullFullBadgeText = Loc("Shop_HullFullBadge", "Корпус цел");
            vm.SoldStampText = Loc("Shop_SoldStamp", "ПРОДАНО");
            vm.AccentHex = accent;
            vm.TileBackgroundHex = isSelected
                ? "#202DD4BF"
                : (offer.IsSold ? "#990A111D" : "#CC0E1728");
            vm.TileBorderHex = isSelected
                ? "#5EEAD4"
                : (offer.IsSold ? "#28475569" : GetRarityBorderHex(offer.Rarity));
            vm.PriceColorHex = offer.IsSold
                ? "#64748B"
                : (isAffordable ? "#FDE047" : "#FCA5A5");
            vm.TileOpacity = offer.IsSold ? 0.56 : (isHullFullDisabled ? 0.78 : 1.0);
            vm.AccessibilitySummary = BuildOfferAccessibilitySummary(
                title, metaLine, shortEffect, offer.FinalPrice, offer.IsSold, isHullFullDisabled, isAffordable);
            vm.SelectCommand = SelectOfferCommand;
        }

        private string BuildOfferAccessibilitySummary(
            string title,
            string metaLine,
            string shortEffect,
            int finalPrice,
            bool isSold,
            bool isHullFullDisabled,
            bool isAffordable)
        {
            if (isSold)
            {
                return string.Format(
                    Loc("Shop_OfferA11ySoldFormat", "{0}, {1}, {2}, продано"),
                    title, metaLine, shortEffect);
            }

            if (isHullFullDisabled)
            {
                return string.Format(
                    Loc("Shop_OfferA11yHullFullFormat", "{0}, {1}, {2}, корпус уже цел"),
                    title, metaLine, shortEffect);
            }

            string baseText = string.Format(
                Loc("Shop_OfferA11yPriceFormat", "{0}, {1}, {2}, цена {3} энергожетонов"),
                title, metaLine, shortEffect, finalPrice);

            return isAffordable
                ? baseText
                : baseText + Loc("Shop_OfferA11yLockedSuffix", ", недостаточно энергожетонов");
        }

        private void UpdateInspectorState(IReadOnlyList<ShopOffer> offers)
        {
            if (_selectedItem == null || _selectedItem.SlotIndex < 0 || _selectedItem.SlotIndex >= offers.Count)
            {
                IsSelectedUpgradePreview = false;
                IsSelectedStackOwned = false;
                SelectedStackPrefix = string.Empty;
                SelectedStackNext = string.Empty;
                SelectedStackDetail = string.Empty;
                IsBuyButtonActive = false;
                BuyButtonText = string.Empty;
                BuyFillHex = "#1E3FB950";
                BuyBorderHex = "#553FB950";
                BuyTextHex = "#86EFAC";
                BuyButtonOpacity = 1.0;
                return;
            }

            var offer = offers[_selectedItem.SlotIndex];
            if (offer.IsService)
            {
                IsSelectedUpgradePreview = false;
                IsSelectedStackOwned = false;
                SelectedStackPrefix = string.Empty;
                SelectedStackNext = string.Empty;
                SelectedStackDetail = string.Empty;
            }
            else if (offer.IsSold || offer.StackCurrent >= offer.StackMax)
            {
                IsSelectedUpgradePreview = false;
                IsSelectedStackOwned = true;
                SelectedStackPrefix = string.Empty;
                SelectedStackNext = string.Empty;
                SelectedStackDetail = string.Format(
                    Loc("Shop_StackOwnedFormat", "Установлено: {0}/{1}"),
                    offer.StackCurrent,
                    offer.StackMax);
            }
            else
            {
                IsSelectedUpgradePreview = true;
                IsSelectedStackOwned = false;
                SelectedStackPrefix = string.Format(
                    Loc("Shop_StackCurrentFormat", "Уровень {0}/{1}"),
                    offer.StackCurrent,
                    offer.StackMax);
                SelectedStackNext = string.Format(
                    "{0}/{1}",
                    Math.Min(offer.StackMax, offer.StackCurrent + 1),
                    offer.StackMax);
                SelectedStackDetail = string.Empty;
            }

            if (_isPurchaseFlash)
            {
                IsBuyButtonActive = false;
                BuyButtonText = Loc("Shop_InstalledFlash", "УСТАНОВЛЕНО!");
                BuyFillHex = "#2E3FB950";
                BuyBorderHex = "#AA86EFAC";
                BuyTextHex = "#ECFDF5";
                BuyButtonOpacity = 1.0;
                return;
            }

            if (offer.IsSold)
            {
                IsBuyButtonActive = false;
                BuyButtonText = Loc("Shop_SoldStamp", "ПРОДАНО");
                BuyFillHex = "#1C3FB950";
                BuyBorderHex = "#553FB950";
                BuyTextHex = "#86EFAC";
                BuyButtonOpacity = 0.78;
                return;
            }

            if (offer.HullHealPercent > 0 && _shop.Hull >= _shop.MaxHull)
            {
                IsBuyButtonActive = false;
                BuyButtonText = Loc("Shop_HullFullButton", "КОРПУС ЦЕЛ");
                BuyFillHex = "#1E64748B";
                BuyBorderHex = "#6694A3B8";
                BuyTextHex = "#CBD5E1";
                BuyButtonOpacity = 0.85;
                return;
            }

            int missing = offer.FinalPrice - _shop.Tokens;
            if (missing > 0)
            {
                IsBuyButtonActive = false;
                BuyButtonText = string.Format(Loc("Shop_BuyNeedMoreFormat", "НЕ ХВАТАЕТ {0}"), missing);
                BuyFillHex = "#26F85149";
                BuyBorderHex = "#88F85149";
                BuyTextHex = "#FCA5A5";
                BuyButtonOpacity = 0.88;
                return;
            }

            IsBuyButtonActive = true;
            BuyButtonText = string.Format(Loc("Shop_BuyForFormat", "КУПИТЬ ЗА {0}"), offer.FinalPrice);
            BuyFillHex = "#342DD4BF";
            BuyBorderHex = "#CC5EEAD4";
            BuyTextHex = "#ECFEFF";
            BuyButtonOpacity = 1.0;
        }

        private void UpdateStatPreviews()
        {
            double currentProgress = HullProgress;
            HullPreviewProgress = currentProgress;
            HullGainPreviewText = string.Empty;
            ShieldGainPreviewText = string.Empty;

            if (_selectedItem == null || _isPurchaseFlash)
            {
                return;
            }

            var offers = _shop.Offers;
            if (_selectedItem.SlotIndex < 0 || _selectedItem.SlotIndex >= offers.Count)
            {
                return;
            }

            var offer = offers[_selectedItem.SlotIndex];
            if (offer.IsSold)
            {
                return;
            }

            if (offer.HullHealPercent > 0 && _shop.Hull < _shop.MaxHull && _shop.MaxHull > 0)
            {
                int heal = Math.Max(1, (int)Math.Round(_shop.MaxHull * offer.HullHealPercent / 100.0));
                int nextHull = Math.Min(_shop.MaxHull, _shop.Hull + heal);
                int gain = nextHull - _shop.Hull;
                if (gain > 0)
                {
                    HullPreviewProgress = Math.Min(1.0, (double)nextHull / _shop.MaxHull);
                    HullGainPreviewText = string.Format("+{0}", gain);
                }
            }
            else if (string.Equals(offer.Key, "HullPlating", StringComparison.Ordinal))
            {
                int nextMax = _shop.MaxHull + 25;
                int nextHull = Math.Min(nextMax, _shop.Hull + 25);
                HullPreviewProgress = nextMax > 0 ? Math.Min(1.0, (double)nextHull / nextMax) : currentProgress;
                HullGainPreviewText = "+25";
            }
            else if (string.Equals(offer.Key, "ShieldCapacitor", StringComparison.Ordinal))
            {
                ShieldGainPreviewText = "+20";
            }
        }

        private string BuildHeaderMerchantQuote()
        {
            switch (_shop.LastMood)
            {
                case ShopMerchantMood.AllSold:
                    return Loc("Shop_Quote_AllSold", "«Полки пусты — удачного перелёта, пилот. Заглядывай ещё!»");
                case ShopMerchantMood.Purchased:
                    return Loc("Shop_Quote_Purchased", "«Сделка честная. Уже монтирую на твой Стриж!»");
                case ShopMerchantMood.AlreadySold:
                    return Loc("Shop_Quote_AlreadySold", "«Этот слот уже выкуплен. Посмотри другие товары на витрине»");
                default:
                    return Loc("Shop_Quote_Greeting", "«Стыковка прошла чисто. Выбирай модули и латай броню без спешки»");
            }
        }

        private string BuildSheetMerchantQuote()
        {
            if (_selectedItem == null)
            {
                return string.Empty;
            }

            if (_isPurchaseFlash)
            {
                return Loc("Shop_Quote_Purchased", "«Сделка честная. Уже монтирую на твой Стриж!»");
            }

            switch (_shop.LastMood)
            {
                case ShopMerchantMood.NotEnoughTokens:
                    return string.Format(
                        Loc("Shop_Quote_NotEnoughFormat", "«Не хватает {0} энергожетонов. Сперва сбей пару патрулей!»"),
                        _shop.LastMissingTokens);
                case ShopMerchantMood.HullFull:
                    return Loc("Shop_Quote_HullFull", "«Корпус и так блестит — не трать жетоны зря, пилот!»");
                default:
                    return GetInspectQuote(_selectedItem.Key);
            }
        }

        private string GetInspectQuote(string key)
        {
            switch (key)
            {
                case "MultiBarrel":
                    return Loc("Shop_Quote_InspectLegend", "«Редчайший ствол с периферии — превращает Стриж в шквал плазмы»");
                case "HullRepair":
                    return Loc("Shop_Quote_InspectService", "«Свежая энергия и нано-сварка. Восстановим корабль за секунды»");
                default:
                    return Loc("Shop_Quote_InspectDefault", "«Хороший выбор для твоего курса. Сегодня на один слот скидка 30%»");
            }
        }

        private string GetRarityLabel(ShopItemRarity rarity)
        {
            switch (rarity)
            {
                case ShopItemRarity.Rare: return Loc("Shop_Rarity_Rare", "РЕДКИЙ");
                case ShopItemRarity.Legendary: return Loc("Shop_Rarity_Legendary", "ЛЕГЕНДАРНЫЙ");
                case ShopItemRarity.Service: return Loc("Shop_Rarity_Service", "СЕРВИС");
                default: return Loc("Shop_Rarity_Common", "ОБЫЧНЫЙ");
            }
        }

        private static string FormatSentenceCase(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            if (text.Length == 1) return text.ToUpper();
            return char.ToUpper(text[0]) + text.Substring(1).ToLower();
        }

        private static string GetRarityAccentHex(ShopItemRarity rarity)
        {
            switch (rarity)
            {
                case ShopItemRarity.Rare: return "#38BDF8";
                case ShopItemRarity.Legendary: return "#F5B700";
                case ShopItemRarity.Service: return "#2DD4BF";
                default: return "#94A3B8";
            }
        }

        private static string GetRarityBorderHex(ShopItemRarity rarity)
        {
            switch (rarity)
            {
                case ShopItemRarity.Rare: return "#4D38BDF8";
                case ShopItemRarity.Legendary: return "#66F5B700";
                case ShopItemRarity.Service: return "#4D2DD4BF";
                default: return "#3D64748B";
            }
        }

        private string GetOfferTitle(string key)
        {
            switch (key)
            {
                case "FireRate": return Loc("Shop_Item_FireRate_Title", "Ускоритель затвора");
                case "HullPlating": return Loc("Shop_Item_HullPlating_Title", "Титановая плита");
                case "Thruster": return Loc("Shop_Item_Thruster_Title", "Форсажное сопло");
                case "ShieldCapacitor": return Loc("Shop_Item_ShieldCap_Title", "Конденсатор щита");
                case "WeaponDamage": return Loc("Shop_Item_Damage_Title", "Плазмо-ядро");
                case "ChainArc": return Loc("Shop_Item_ChainArc_Title", "Цепная дуга");
                case "MultiBarrel": return Loc("Shop_Item_MultiBarrel_Title", "Раздвоитель ствола");
                case "HullRepair": return Loc("Shop_Item_HullRepair_Title", "Ремонт корпуса");
                default: return key;
            }
        }

        private string GetOfferShortEffect(string key)
        {
            switch (key)
            {
                case "FireRate": return Loc("Shop_Item_FireRate_Short", "+12% к скорости стрельбы");
                case "HullPlating": return Loc("Shop_Item_HullPlating_Short", "+25 макс. корпус и починка");
                case "Thruster": return Loc("Shop_Item_Thruster_Short", "+10% к скорости манёвров");
                case "ShieldCapacitor": return Loc("Shop_Item_ShieldCap_Short", "+20 к запасу энергощита");
                case "WeaponDamage": return Loc("Shop_Item_Damage_Short", "+15% к урону плазмы");
                case "ChainArc": return Loc("Shop_Item_ChainArc_Short", "25% шанс дуги по 2 врагам");
                case "MultiBarrel": return Loc("Shop_Item_MultiBarrel_Short", "+1 снаряд к каждому залпу");
                case "HullRepair": return Loc("Shop_Item_HullRepair_Short", "+35% прочности корпуса");
                default: return string.Empty;
            }
        }

        private string GetOfferDescription(string key)
        {
            switch (key)
            {
                case "FireRate":
                    return Loc("Shop_Item_FireRate_Desc", "Ускоряет охлаждение стволов и повышает темп стрельбы на +12%.");
                case "HullPlating":
                    return Loc("Shop_Item_HullPlating_Desc", "Увеличивает максимальную прочность корпуса на +25 и сразу латает броню.");
                case "Thruster":
                    return Loc("Shop_Item_Thruster_Desc", "Повышает скорость маневров корабля на +10% и ускоряет отклик рулей.");
                case "ShieldCapacitor":
                    return Loc("Shop_Item_ShieldCap_Desc", "Добавляет +20 к запасу энергощита и сокращает паузу перед его зарядкой.");
                case "WeaponDamage":
                    return Loc("Shop_Item_Damage_Desc", "Повышает мощность каждого плазменного заряда на +15% до конца вылета.");
                case "ChainArc":
                    return Loc("Shop_Item_ChainArc_Desc", "С шансом 25% выстрел пускает электрическую дугу по двум соседним врагам.");
                case "MultiBarrel":
                    return Loc("Shop_Item_MultiBarrel_Desc", "Добавляет +1 дополнительный снаряд к каждому залпу твоего оружия.");
                case "HullRepair":
                    return Loc("Shop_Item_HullRepair_Desc", "Нано-роботы доков восстанавливают +35% прочности корпуса прямо на месте.");
                default:
                    return string.Empty;
            }
        }

        private string Loc(string key, string fallback)
        {
            string value = _localization?.GetString(key);
            return string.IsNullOrEmpty(value) ? fallback : value;
        }
    }
}
