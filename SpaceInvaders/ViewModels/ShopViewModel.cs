using System;
using System.Collections.Generic;
using System.Windows.Input;
using SpaceInvaders.Models;
using SpaceInvaders.Services;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Строка предложения в витрине орбитального магазина: тап по карточке выбирает товар, тап по кнопке цены покупает напрямую
    public sealed class ShopOfferItemViewModel : BaseViewModel
    {
        public event Action ShakePriceRequested;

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
        public string PriceButtonFillHex { get; set; }
        public string PriceButtonBorderHex { get; set; }
        public double TileOpacity { get; set; }
        public string AccessibilitySummary { get; set; }
        public ICommand SelectCommand { get; set; }
        public ICommand BuyCommand { get; set; }

        public void RequestPriceShake() => ShakePriceRequested?.Invoke();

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
            OnPropertyChanged(nameof(PriceButtonFillHex));
            OnPropertyChanged(nameof(PriceButtonBorderHex));
            OnPropertyChanged(nameof(TileOpacity));
            OnPropertyChanged(nameof(AccessibilitySummary));
        }
    }

    // ViewModel орбитального магазина с прямой покупкой по крупной кнопке цены и живыми репликами торговца
    public sealed class ShopViewModel : BaseViewModel
    {
        private readonly IShopPreviewService _shop;
        private readonly ILocalizationService _localization;
        private readonly List<ShopOfferItemViewModel> _items = new List<ShopOfferItemViewModel>(9);

        private IReadOnlyList<ShopOfferItemViewModel> _offers = Array.Empty<ShopOfferItemViewModel>();
        private ShopOfferItemViewModel _selectedItem;
        private bool _disposed;

        public event Action RequestClose;
        public event Action OfferSelected;
        public event Action SoldTileTapped;
        public event Action<string> PurchaseSucceeded;
        public event Action<ShopPurchaseOutcome> PurchaseDenied;

        public ICommand SelectOfferCommand { get; }
        public ICommand BuyOfferCommand { get; }
        public ICommand BuySelectedCommand { get; }
        public ICommand LeaveCommand { get; }

        public IReadOnlyList<ShopOfferItemViewModel> Offers => _offers;

        public ShopOfferItemViewModel SelectedItem => _selectedItem;
        public bool HasSelectedItem => _selectedItem != null;

        public string StationTitle => Loc("Shop_StationTitle", "ОРБИТАЛЬНЫЙ ТОРГОВЕЦ");
        public string StationSubtitle => Loc("Shop_StationSubtitle", "ТОРГОВЫЙ ПОСТ «ОРИОН-7»");
        public string TokensText => _shop.Tokens.ToString();
        public string HullTitleText => Loc("Shop_HullLabel", "Корпус");
        public string HullValueText => string.Format("{0} / {1}", _shop.Hull, _shop.MaxHull);
        public double HullProgress => _shop.MaxHull > 0 ? Math.Max(0.0, Math.Min(1.0, (double)_shop.Hull / _shop.MaxHull)) : 0.0;
        public string ShieldLabelText => string.Format(Loc("Shop_ShieldValueFormat", "Щит: {0}"), _shop.MaxShield);
        public string LeaveButtonText => Loc("Shop_LeaveButton", "ПРОДОЛЖИТЬ");
        public string TokensA11yText => string.Format(Loc("Shop_TokensA11yFormat", "Баланс: {0} жетонов"), _shop.Tokens);
        public string HullA11yText => string.Format(Loc("Shop_HullA11yFormat", "Корпус: {0} из {1}"), _shop.Hull, _shop.MaxHull);
        public string ShieldA11yText => string.Format(Loc("Shop_ShieldA11yFormat", "Энергощит: {0}"), _shop.MaxShield);

        public double HullPreviewProgress { get; private set; }
        public string HullGainPreviewText { get; private set; }
        public bool HasHullGainPreview => !string.IsNullOrEmpty(HullGainPreviewText);
        public string ShieldGainPreviewText { get; private set; }
        public bool HasShieldGainPreview => !string.IsNullOrEmpty(ShieldGainPreviewText);

        public string MerchantQuote { get; private set; }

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
            BuyOfferCommand = new Command<object>(OnBuyOffer);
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

        private void OnShopStateChanged() => RebuildFromState();
        private void OnLanguageChanged(string _) => RebuildFromState();

        private void OnSelectOffer(object parameter)
        {
            int slotIndex = ExtractSlotIndex(parameter);
            if (slotIndex < 0 || slotIndex >= _shop.Offers.Count) return;

            bool isSold = _shop.Offers[slotIndex].IsSold;
            _shop.SelectOffer(slotIndex);

            if (isSold)
            {
                SoldTileTapped?.Invoke();
            }
            else
            {
                OfferSelected?.Invoke();
            }
        }

        private void OnBuyOffer(object parameter)
        {
            int slotIndex = ExtractSlotIndex(parameter);
            if (slotIndex < 0 || slotIndex >= _shop.Offers.Count) return;

            ExecuteBuy(slotIndex);
        }

        private void OnBuySelected()
        {
            ExecuteBuy(_shop.SelectedSlotIndex);
        }

        private void ExecuteBuy(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _shop.Offers.Count) return;

            string key = _shop.Offers[slotIndex].Key;
            var outcome = _shop.TryBuyOffer(slotIndex);

            if (outcome == ShopPurchaseOutcome.Success)
            {
                PurchaseSucceeded?.Invoke(key);
            }
            else if (outcome == ShopPurchaseOutcome.NotEnoughTokens || outcome == ShopPurchaseOutcome.HullFull)
            {
                if (slotIndex < _items.Count)
                {
                    _items[slotIndex].RequestPriceShake();
                }
                PurchaseDenied?.Invoke(outcome);
            }
            else if (outcome == ShopPurchaseOutcome.AlreadySold)
            {
                SoldTileTapped?.Invoke();
            }
        }

        private static int ExtractSlotIndex(object parameter)
        {
            if (parameter is ShopOfferItemViewModel item)
            {
                return item.SlotIndex;
            }

            if (parameter is int index)
            {
                return index;
            }

            return -1;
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

            UpdateStatPreviews();
            MerchantQuote = BuildMerchantQuote();
            NotifyHeaderProperties();
        }

        private void NotifyHeaderProperties()
        {
            OnPropertyChanged(nameof(SelectedItem));
            OnPropertyChanged(nameof(HasSelectedItem));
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
            OnPropertyChanged(nameof(TokensA11yText));
            OnPropertyChanged(nameof(HullA11yText));
            OnPropertyChanged(nameof(ShieldA11yText));
            OnPropertyChanged(nameof(MerchantQuote));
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
                ? "#222DD4BF"
                : (offer.IsSold ? "#990A111D" : "#CC0E1728");
            vm.TileBorderHex = isSelected
                ? "#5EEAD4"
                : (offer.IsSold ? "#28475569" : GetRarityBorderHex(offer.Rarity));
            vm.PriceColorHex = offer.IsSold
                ? "#64748B"
                : (isAffordable ? "#FEF08A" : "#FCA5A5");
            vm.PriceButtonFillHex = isAffordable ? "#2CF5B700" : "#20F85149";
            vm.PriceButtonBorderHex = isAffordable ? "#99F5B700" : "#77F85149";
            vm.TileOpacity = offer.IsSold ? 0.56 : (isHullFullDisabled ? 0.78 : 1.0);
            vm.AccessibilitySummary = BuildOfferAccessibilitySummary(
                title, metaLine, shortEffect, offer.FinalPrice, offer.IsSold, isHullFullDisabled, isAffordable);
            vm.SelectCommand = SelectOfferCommand;
            vm.BuyCommand = BuyOfferCommand;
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
                Loc("Shop_OfferA11yPriceFormat", "{0}, {1}, {2}, цена {3} жетонов"),
                title, metaLine, shortEffect, finalPrice);

            return isAffordable
                ? baseText
                : baseText + Loc("Shop_OfferA11yLockedSuffix", ", недостаточно жетонов");
        }

        private void UpdateStatPreviews()
        {
            double currentProgress = HullProgress;
            HullPreviewProgress = currentProgress;
            HullGainPreviewText = string.Empty;
            ShieldGainPreviewText = string.Empty;

            if (_selectedItem == null)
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
                int gain = _shop.NextHullGain > 0 ? _shop.NextHullGain : 20;
                int nextMax = _shop.MaxHull + gain;
                int nextHull = Math.Min(nextMax, _shop.Hull + gain);
                HullPreviewProgress = nextMax > 0 ? Math.Min(1.0, (double)nextHull / nextMax) : currentProgress;
                HullGainPreviewText = string.Format("+{0}", gain);
            }
            else if (string.Equals(offer.Key, "ShieldCapacitor", StringComparison.Ordinal))
            {
                int gain = _shop.NextShieldGain > 0 ? _shop.NextShieldGain : 15;
                ShieldGainPreviewText = string.Format("+{0}", gain);
            }
        }

        private string BuildMerchantQuote()
        {
            switch (_shop.LastMood)
            {
                case ShopMerchantMood.AllSold:
                    return Loc("Shop_Quote_AllSold", "«Полки пусты — удачного перелёта, пилот. Заглядывай ещё!»");
                case ShopMerchantMood.Purchased:
                    return Loc("Shop_Quote_Purchased", "«Сделка честная. Уже монтирую на твой Стриж!»");
                case ShopMerchantMood.NotEnoughTokens:
                    return string.Format(
                        Loc("Shop_Quote_NotEnoughFormat", "«Не хватает {0} жетонов. Сперва сбей пару патрулей!»"),
                        _shop.LastMissingTokens);
                case ShopMerchantMood.HullFull:
                    return Loc("Shop_Quote_HullFull", "«Корпус и так блестит — не трать жетоны зря, пилот!»");
                case ShopMerchantMood.AlreadySold:
                    return Loc("Shop_Quote_AlreadySold", "«Этот слот уже выкуплен. Посмотри другие товары на витрине»");
                case ShopMerchantMood.Inspecting:
                    return GetInspectQuote(_shop.LastQuoteItemKey);
                default:
                    return Loc("Shop_Quote_Greeting", "«Стыковка прошла чисто. Выбирай модули и латай броню без спешки»");
            }
        }

        private string GetInspectQuote(string key)
        {
            switch (key)
            {
                case "FireRate":
                    return Loc("Shop_Quote_Inspect_FireRate", "«Стволы плавятся, зато стреляешь как пулемёт. Пальцы не обожги!»");
                case "HullPlating":
                    return Loc("Shop_Quote_Inspect_HullPlating", "«Толще броня — дольше живёшь, даже если летаешь носом в астероиды.»");
                case "Thruster":
                    return Loc("Shop_Quote_Inspect_Thruster", "«С этим соплом твой Стриж увернётся даже от собственной тени… ну, почти.»");
                case "ShieldCapacitor":
                    return Loc("Shop_Quote_Inspect_ShieldCap", "«Лови +20 к щиту! Теперь можно чуть смелее подставлять борт под лазеры.»");
                case "WeaponDamage":
                    return Loc("Shop_Quote_Inspect_Damage", "«Жжёт так, что у врагов отваливается краска. Главное — не зевай сам!»");
                case "TokenMagnet":
                    return Loc("Shop_Quote_Inspect_Magnet", "«Включишь эту катушку — жетоны сами полетят к корпусу, не придётся нырять под пули.»");
                case "ChainArc":
                    return Loc("Shop_Quote_Inspect_ChainArc", "«Один выстрел — сразу двое искрят. Экономия заряда для самых хитрых!»");
                case "MultiBarrel":
                    return Loc("Shop_Quote_Inspect_MultiBarrel", "«Редчайший ствол с окраин — два заряда вместо одного, чтобы уж точно не промазать!»");
                case "HullRepair":
                    return Loc("Shop_Quote_Inspect_HullRepair", "«Залатаем корпус за секунду — а то он выглядит так, будто ты парковался об метеорит.»");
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
                case "WeaponDamage": return Loc("Shop_Item_Damage_Title", "Урон оружия");
                case "TokenMagnet": return Loc("Shop_Item_Magnet_Title", "Магнит жетонов");
                case "ChainArc": return Loc("Shop_Item_ChainArc_Title", "Цепная молния");
                case "MultiBarrel": return Loc("Shop_Item_MultiBarrel_Title", "Доп. ствол");
                case "HullRepair": return Loc("Shop_Item_HullRepair_Title", "Ремонт корпуса");
                default: return key;
            }
        }

        private string GetOfferShortEffect(string key)
        {
            switch (key)
            {
                case "FireRate": return Loc("Shop_Item_FireRate_Short", "Ускоряет темп стрельбы");
                case "HullPlating": return Loc("Shop_Item_HullPlating_Short", "+макс. корпус и починка");
                case "Thruster": return Loc("Shop_Item_Thruster_Short", "Повышает скорость манёвров");
                case "ShieldCapacitor": return Loc("Shop_Item_ShieldCap_Short", "+щит и скорость зарядки");
                case "WeaponDamage": return Loc("Shop_Item_Damage_Short", "Усиливает урон плазмы");
                case "TokenMagnet": return Loc("Shop_Item_Magnet_Short", "Притягивает жетоны: 60–260 px");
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
                    return Loc("Shop_Item_FireRate_Desc", "Ускоряет охлаждение стволов и сокращает паузу между выстрелами.");
                case "HullPlating":
                    return Loc("Shop_Item_HullPlating_Desc", "Увеличивает максимальную прочность корпуса и сразу латает броню.");
                case "Thruster":
                    return Loc("Shop_Item_Thruster_Desc", "Повышает скорость маневров корабля и ускоряет отклик рулей.");
                case "ShieldCapacitor":
                    return Loc("Shop_Item_ShieldCap_Desc", "Повышает ёмкость энергощита и ускоряет его восстановление.");
                case "WeaponDamage":
                    return Loc("Shop_Item_Damage_Desc", "Повышает мощность каждого плазменного заряда до конца вылета.");
                case "TokenMagnet":
                    return Loc("Shop_Item_Magnet_Desc", "Притягивает выпадающие с врагов жетоны на дистанции до 260 px.");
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
