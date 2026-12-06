using System;
using System.Collections.Generic;
using System.Windows.Input;
using SpaceInvaders.Models;
using SpaceInvaders.Services;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Элемент горизонтальной таблетки предложения в прокручиваемом списке магазина
    public sealed class ShopOfferItemViewModel : BaseViewModel
    {
        public int SlotIndex { get; set; }
        public string Key { get; set; }
        public ShopIconKind IconKind { get; set; }
        public Color IconTintColor { get; set; }
        public string Description { get; set; }
        public string RarityLabel { get; set; }
        public string BadgeText { get; set; }
        public bool HasBadge => !string.IsNullOrEmpty(BadgeText);
        public string BasePriceText { get; set; }
        public string FinalPriceText { get; set; }
        public bool HasDiscount { get; set; }
        public string DiscountTagText { get; set; }
        public bool IsSold { get; set; }
        public bool IsNotSold => !IsSold;
        public bool IsSelected { get; set; }
        public bool IsAffordable { get; set; }
        public string SoldStampText { get; set; }
        public string AccentHex { get; set; }
        public string TileBackgroundHex { get; set; }
        public string TileBorderHex { get; set; }
        public string PriceColorHex { get; set; }
        public double TileOpacity { get; set; }
        public ICommand SelectCommand { get; set; }

        public void NotifyVisualChanged()
        {
            OnPropertyChanged(nameof(IconKind));
            OnPropertyChanged(nameof(IconTintColor));
            OnPropertyChanged(nameof(Title));
            OnPropertyChanged(nameof(Description));
            OnPropertyChanged(nameof(RarityLabel));
            OnPropertyChanged(nameof(BadgeText));
            OnPropertyChanged(nameof(HasBadge));
            OnPropertyChanged(nameof(BasePriceText));
            OnPropertyChanged(nameof(FinalPriceText));
            OnPropertyChanged(nameof(HasDiscount));
            OnPropertyChanged(nameof(DiscountTagText));
            OnPropertyChanged(nameof(IsSold));
            OnPropertyChanged(nameof(IsNotSold));
            OnPropertyChanged(nameof(IsSelected));
            OnPropertyChanged(nameof(IsAffordable));
            OnPropertyChanged(nameof(SoldStampText));
            OnPropertyChanged(nameof(AccentHex));
            OnPropertyChanged(nameof(TileBackgroundHex));
            OnPropertyChanged(nameof(TileBorderHex));
            OnPropertyChanged(nameof(PriceColorHex));
            OnPropertyChanged(nameof(TileOpacity));
        }
    }

    // ViewModel полноэкранного орбитального магазина с прокручиваемой лентой таблеток и окном осмотра
    public sealed class ShopViewModel : BaseViewModel
    {
        private readonly IShopPreviewService _shop;
        private readonly ILocalizationService _localization;
        private readonly List<ShopOfferItemViewModel> _items = new List<ShopOfferItemViewModel>(6);

        private IReadOnlyList<ShopOfferItemViewModel> _offers = Array.Empty<ShopOfferItemViewModel>();
        private ShopOfferItemViewModel _selectedItem;
        private bool _disposed;

        public event Action RequestClose;

        public ICommand SelectOfferCommand { get; }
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
        public string LeaveButtonText => Loc("Shop_LeaveButton", "ПОКИНУТЬ СТАНЦИЮ");

        public string MerchantQuote { get; private set; }
        public string BuyButtonText { get; private set; }
        public bool IsBuyButtonActive { get; private set; }
        public string BuyFillHex { get; private set; }
        public string BuyBorderHex { get; private set; }
        public string BuyTextHex { get; private set; }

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
            if (parameter is ShopOfferItemViewModel item)
            {
                _shop.SelectOffer(item.SlotIndex);
                return;
            }

            if (parameter is int index)
            {
                _shop.SelectOffer(index);
            }
        }

        private void OnBuySelected()
        {
            _shop.TryBuySelected();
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
                : (_items.Count > 0 ? _items[0] : null);

            UpdateInspectorState(offers);
            MerchantQuote = BuildMerchantQuote();

            OnPropertyChanged(nameof(SelectedItem));
            OnPropertyChanged(nameof(HasSelectedItem));
            OnPropertyChanged(nameof(StationTitle));
            OnPropertyChanged(nameof(StationSubtitle));
            OnPropertyChanged(nameof(TokensText));
            OnPropertyChanged(nameof(HullTitleText));
            OnPropertyChanged(nameof(HullValueText));
            OnPropertyChanged(nameof(HullProgress));
            OnPropertyChanged(nameof(ShieldLabelText));
            OnPropertyChanged(nameof(LeaveButtonText));
            OnPropertyChanged(nameof(MerchantQuote));
            OnPropertyChanged(nameof(BuyButtonText));
            OnPropertyChanged(nameof(IsBuyButtonActive));
            OnPropertyChanged(nameof(BuyFillHex));
            OnPropertyChanged(nameof(BuyBorderHex));
            OnPropertyChanged(nameof(BuyTextHex));
            OnPropertyChanged(nameof(IsSelectedUpgradePreview));
            OnPropertyChanged(nameof(IsSelectedStackOwned));
            OnPropertyChanged(nameof(SelectedStackPrefix));
            OnPropertyChanged(nameof(SelectedStackNext));
            OnPropertyChanged(nameof(SelectedStackDetail));
        }

        private void ApplyOfferToItem(ShopOfferItemViewModel vm, ShopOffer offer, bool isSelected)
        {
            bool isAffordable = _shop.Tokens >= offer.FinalPrice;
            string accent = GetRarityAccentHex(offer.Rarity);

            vm.SlotIndex = offer.SlotIndex;
            vm.Key = offer.Key;
            vm.IconKind = offer.IconKind;
            vm.IconTintColor = offer.IsSold ? Color.FromHex("#64748B") : Color.FromHex(accent);
            vm.Title = GetOfferTitle(offer.Key);
            vm.Description = GetOfferDescription(offer.Key);
            vm.RarityLabel = GetRarityLabel(offer.Rarity);
            vm.BadgeText = offer.IsService
                ? Loc("Shop_BadgeService", "УСЛУГА")
                : string.Format("{0}/{1}", offer.StackCurrent, offer.StackMax);
            vm.BasePriceText = offer.BasePrice.ToString();
            vm.FinalPriceText = offer.FinalPrice.ToString();
            vm.HasDiscount = offer.HasDiscount && !offer.IsSold;
            vm.DiscountTagText = offer.HasDiscount ? string.Format("-{0}%", offer.DiscountPercent) : string.Empty;
            vm.IsSold = offer.IsSold;
            vm.IsSelected = isSelected;
            vm.IsAffordable = isAffordable;
            vm.SoldStampText = Loc("Shop_SoldStamp", "ПРОДАНО");
            vm.AccentHex = accent;
            vm.TileBackgroundHex = isSelected
                ? "#242DD4BF"
                : (offer.IsSold ? "#B80A111D" : "#D60E1728");
            vm.TileBorderHex = isSelected
                ? "#5EEAD4"
                : (offer.IsSold ? "#33475569" : GetRarityBorderHex(offer.Rarity));
            vm.PriceColorHex = offer.IsSold
                ? "#64748B"
                : (isAffordable ? "#FDE047" : "#FCA5A5");
            vm.TileOpacity = offer.IsSold ? 0.58 : 1.0;
            vm.SelectCommand = SelectOfferCommand;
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
                BuyButtonText = Loc("Shop_SoldStamp", "ПРОДАНО");
                BuyFillHex = "#1E3FB950";
                BuyBorderHex = "#553FB950";
                BuyTextHex = "#86EFAC";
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

            if (offer.IsSold)
            {
                IsBuyButtonActive = false;
                BuyButtonText = Loc("Shop_SoldStamp", "ПРОДАНО");
                BuyFillHex = "#1C3FB950";
                BuyBorderHex = "#553FB950";
                BuyTextHex = "#86EFAC";
                return;
            }

            int missing = offer.FinalPrice - _shop.Tokens;
            if (missing > 0)
            {
                IsBuyButtonActive = false;
                BuyButtonText = string.Format(Loc("Shop_BuyNeedMoreFormat", "НЕ ХВАТАЕТ {0}"), missing);
                BuyFillHex = "#1FF85149";
                BuyBorderHex = "#66F85149";
                BuyTextHex = "#FCA5A5";
                return;
            }

            IsBuyButtonActive = true;
            BuyButtonText = string.Format(Loc("Shop_BuyForFormat", "КУПИТЬ ЗА {0}"), offer.FinalPrice);
            BuyFillHex = "#2E2DD4BF";
            BuyBorderHex = "#AA5EEAD4";
            BuyTextHex = "#ECFEFF";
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
                        Loc("Shop_Quote_NotEnoughFormat", "«Не хватает {0} энергожетонов. Сперва сбей пару патрулей!»"),
                        _shop.LastMissingTokens);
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
                case ShopItemRarity.Rare: return "#6638BDF8";
                case ShopItemRarity.Legendary: return "#88F5B700";
                case ShopItemRarity.Service: return "#662DD4BF";
                default: return "#5564748B";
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
