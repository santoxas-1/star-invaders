using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Input;
using SkiaSharp;
using SpaceInvaders.Models;
using SpaceInvaders.Rendering;
using SpaceInvaders.Services;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    public sealed class BuffOfferItem
    {
        public RunBuffType BuffType { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string LevelBadge { get; set; }
        public string AccentHex { get; set; }
        public ICommand SelectCommand { get; set; }
    }

    public sealed class OwnedBuffItem
    {
        public RunBuffType BuffType { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string StackText { get; set; }
        public string AccentHex { get; set; }
    }

    public sealed class MapLegendItem
    {
        public SectorType SectorType { get; set; }
        public string Name { get; set; }
        public string Reward { get; set; }
        public string ColorHex { get; set; }
    }

    public sealed class UnknownSignalOptionItem
    {
        public int OptionIndex { get; set; }
        public string Title { get; set; }
        public string Hint { get; set; }
        public string AccentHex { get; set; }
        public string BorderHex { get; set; }
        public string FillHex { get; set; }
        public double Opacity { get; set; }
        public bool IsEnabled { get; set; }
        public ICommand SelectCommand { get; set; }
    }

    // Модель представления игрового поля: координация боя, ввода, HUD, паузы, черновика и ресурсов рендера
    public class GameViewModel : BaseViewModel, IDisposable
    {
        private static double CountdownStepDuration => BalanceService.Current.Config.Timings.CountdownStepDurationSeconds;

        private readonly LocalizationResourceManager _loc = LocalizationResourceManager.Instance;
        private readonly IScoreService _scoreService;
        private readonly IOnlineLeaderboardService _onlineLeaderboard;
        private readonly IKeyboardService _keyboard;
        private readonly IDatabaseService _database;
        private readonly PlayerFlightController _flight = new PlayerFlightController();
        private readonly DialogController _dialog = new DialogController();
        private readonly GameInputCoordinator _input = new GameInputCoordinator();
        private readonly GameSessionPersistence _persistence = new GameSessionPersistence();
        private readonly ScoreHudAnimator _scoreHud = new ScoreHudAnimator();
        private readonly FrameLoop _loop;
        private readonly ShipProfileBalance _activeShipProfile;
        private readonly RunWallet _wallet;
        private readonly IShopPreviewService _shopService;

        public Player Player { get; }
        public GameRenderer Renderer { get; }
        public TutorialDirector Director { get; }
        public SectorMapController MapController { get; } = new SectorMapController();
        public bool IsTutorial { get; }

        public event Action RequestInvalidateSurface;
        public event Action RequestScorePulse;
        public event Action RequestOpenEpilogue;
        public event Action RequestRestartTutorialFromIntro;
        public event Action RequestGoToMainMenu;
        public event Action RequestOpenSettings;
        public event Action RequestOpenDebugMenu;
        public event Action RequestOpenStationShop;
        public event Action RequestResetBattleMusic;
        public event Action<int, int, bool> RequestOpenResults;

        private bool _isPaused;
        private bool _isRestartConfirmVisible;
        private bool _isCountingDown;
        private bool _isGameOver;
        private bool _isRunExtracted;
        private bool _isTutorialCompletedModal;
        private bool _pendingTutorialCompletedModal;
        private bool _isMapLegendVisible;
        private bool _isBuffListVisible;
        private bool _isStationShopVisible;
        private int _pendingStationShopNodeId;
        private double _pendingStationShopTimer;
        private bool _showMapFirstTimeHint;
        private double _mapFirstTimeHintTimer;
        private bool _showSectorToast;
        private bool _showToastOnMap;
        private string _sectorToastText = string.Empty;
        private double _sectorToastTimer;
        private bool _startedFromDebug;
        private bool _lastRunIsNewRecord;
        private bool _isDevModifiedRun;
        private bool _disposed;
        private double _countdownRemaining;
        private string _currentDialogKey;
        private int _lastOpenedMapLoop = -1;
        private int _battleMusicFrame;

        public int PendingBattleMusicFrame => _battleMusicFrame;
        private int _lastOpenedMapNodeId = -1;
        private bool _wasInMapPhase;
        private bool _lastIsMapScreenVisible;

        public bool IsArriving => _flight.IsArriving;
        public bool IsDeparting => _flight.IsDeparting;
        public int EngineUpgradeLevel => _flight.EngineUpgradeLevel;

        public bool UseOnScreenButtons => _input.UseOnScreenButtons;

        public bool ShowOnScreenButtons =>
            _input.UseOnScreenButtons && ShowPauseButton && !_flight.IsArriving && !_flight.IsDeparting &&
            !IsMapScreenVisible && !IsAnyExpeditionModalOpen;

        public bool IsPaused
        {
            get => _isPaused;
            private set
            {
                if (SetProperty(ref _isPaused, value))
                {
                    if (!value && _isRestartConfirmVisible)
                    {
                        IsRestartConfirmVisible = false;
                    }
                    NotifyTopHudProperties();
                    OnPropertyChanged(nameof(ShowDialogBar));
                }
            }
        }

        public bool IsRestartConfirmVisible
        {
            get => _isRestartConfirmVisible;
            private set => SetProperty(ref _isRestartConfirmVisible, value);
        }

        public bool IsCountingDown
        {
            get => _isCountingDown;
            private set
            {
                if (SetProperty(ref _isCountingDown, value))
                {
                    NotifyTopHudProperties();
                    OnPropertyChanged(nameof(ShowDialogBar));
                }
            }
        }

        public bool IsGameOver
        {
            get => _isGameOver;
            private set
            {
                if (SetProperty(ref _isGameOver, value))
                {
                    NotifyTopHudProperties();
                    OnPropertyChanged(nameof(ShowDialogBar));
                    OnPropertyChanged(nameof(ShowResultsButton));
                    OnPropertyChanged(nameof(ShowGameOverStats));
                    OnPropertyChanged(nameof(IsNewRecord));
                    OnPropertyChanged(nameof(GameOverScoreText));
                    OnPropertyChanged(nameof(GameOverWave));
                    OnPropertyChanged(nameof(GameOverBestScoreText));
                }
            }
        }

        public bool IsTutorialCompletedModal
        {
            get => _isTutorialCompletedModal;
            private set
            {
                if (SetProperty(ref _isTutorialCompletedModal, value))
                {
                    NotifyTopHudProperties();
                    OnPropertyChanged(nameof(ShowDialogBar));
                }
            }
        }

        public string DialogText => _dialog.VisibleText;
        public bool IsDialogVisible => _dialog.IsVisible;
        public SlideMood DialogMood => _dialog.Mood;

        public bool ShowPauseButton =>
            !_isPaused && !_isCountingDown && !_isGameOver && !_isTutorialCompletedModal &&
            !IsAnyExpeditionModalOpen &&
            !_flight.IsDeparting &&
            (!IsExpeditionActive || (Director.Expedition.Phase != ExpeditionPhase.DepartureWarp && Director.Expedition.Phase != ExpeditionPhase.WarpPulseToSector)) &&
            Director.Stage != TutorialStage.Hyperjump &&
            Director.Stage != TutorialStage.Completed;

        // Шестерёнка остаётся видимой (под единым затемнением и неактивной) на паузе, отсчёте и Game Over
        public bool IsPauseButtonVisible =>
            !_isTutorialCompletedModal &&
            Director.Stage != TutorialStage.Hyperjump &&
            Director.Stage != TutorialStage.Completed;

        public bool IsTopHudBlocked => !ShowPauseButton;
        public bool ShowScoreCounter => !IsTutorial && !IsMapScreenVisible;
        public double TopHudOpacity => ShowPauseButton ? 1.0 : 0.42;

        public string ScoreText => _scoreHud.ScoreText;
        public string TokensText => Director.Wallet.Tokens.ToString();
        public bool ShowMapTokensBadge => IsMapScreenVisible;
        public bool ShowGameOverTokensSummary => !IsTutorial && IsGameOver;
        public string GameOverTokensLabel => Loc("Results_TokensLabel", "Жетоны за забег");
        public string GameOverTokensSummaryText => string.Format(
            CurrentCulture,
            Loc("Results_TokensSummaryFormat", "Собрано {0} · Потрачено {1}"),
            Director.Wallet.TotalEarned,
            Director.Wallet.TotalSpent);

        public bool ShowDialogBar =>
            _dialog.IsVisible && !_isPaused && !_isCountingDown && !_isGameOver && !_isTutorialCompletedModal && !IsMapScreenVisible && !IsAnyExpeditionModalOpen;

        public bool IsExpeditionActive => !IsTutorial && Director.Expedition.IsActive;
        public bool IsMapScreenVisible =>
            IsExpeditionActive &&
            !_isGameOver &&
            (Director.Expedition.Phase == ExpeditionPhase.SectorMap || Director.Expedition.Phase == ExpeditionPhase.WarpPulseToSector);
        public bool IsMapInteractive =>
            IsExpeditionActive &&
            Director.Expedition.Phase == ExpeditionPhase.SectorMap &&
            !_isPaused && !_isCountingDown && !_isGameOver && !_isMapLegendVisible && !_isBuffListVisible && !_isStationShopVisible;
        public bool IsBuffChoiceVisible =>
            IsExpeditionActive && !_isGameOver && !_isPaused && Director.Expedition.Phase == ExpeditionPhase.BuffChoiceOverlay;
        public bool IsUnknownSignalVisible =>
            IsExpeditionActive && !_isGameOver && !_isPaused && Director.Expedition.Phase == ExpeditionPhase.UnknownSignalOverlay;
        public bool IsBossExtractVisible =>
            IsExpeditionActive && !_isGameOver && !_isPaused && Director.Expedition.Phase == ExpeditionPhase.BossExtractOverlay;
        public bool IsStationShopVisible
        {
            get => _isStationShopVisible;
            private set
            {
                if (SetProperty(ref _isStationShopVisible, value))
                {
                    NotifyTopHudProperties();
                    OnPropertyChanged(nameof(IsMapInteractive));
                    OnPropertyChanged(nameof(IsAnyExpeditionModalOpen));
                    OnPropertyChanged(nameof(ShowMapFirstTimeHint));
                    OnPropertyChanged(nameof(ShowReturnToShipButton));
                }
            }
        }
        public bool IsMapLegendVisible
        {
            get => _isMapLegendVisible;
            private set
            {
                if (SetProperty(ref _isMapLegendVisible, value))
                {
                    NotifyTopHudProperties();
                    OnPropertyChanged(nameof(IsAnyExpeditionModalOpen));
                    OnPropertyChanged(nameof(ShowMapFirstTimeHint));
                    OnPropertyChanged(nameof(ShowReturnToShipButton));
                }
            }
        }
        public bool IsBuffListVisible
        {
            get => _isBuffListVisible;
            private set
            {
                if (SetProperty(ref _isBuffListVisible, value))
                {
                    if (value)
                    {
                        OnPropertyChanged(nameof(OwnedBuffs));
                        OnPropertyChanged(nameof(HasOwnedBuffs));
                        OnPropertyChanged(nameof(NoOwnedBuffs));
                    }
                    NotifyTopHudProperties();
                    OnPropertyChanged(nameof(IsAnyExpeditionModalOpen));
                    OnPropertyChanged(nameof(ShowMapFirstTimeHint));
                    OnPropertyChanged(nameof(ShowReturnToShipButton));
                    OnPropertyChanged(nameof(ShowDevHudBadge));
                }
            }
        }
        public bool IsAnyExpeditionModalOpen =>
            IsBuffChoiceVisible || IsUnknownSignalVisible || IsBossExtractVisible || IsMapLegendVisible || IsBuffListVisible || IsStationShopVisible;
        public bool ShowPauseBuffsButton => IsExpeditionActive && !_isGameOver;

        public bool ShowSectorToast =>
            _showSectorToast && !IsPaused && !IsGameOver && (!IsMapScreenVisible || _showToastOnMap) && !IsAnyExpeditionModalOpen;
        public string SectorToastText => _sectorToastText;

        public bool ShowMapFirstTimeHint =>
            IsMapScreenVisible && _showMapFirstTimeHint && !HasSelectedSectorNode && !_isPaused && !_isMapLegendVisible && !_isBuffListVisible;
        public bool ShowReturnToShipButton =>
            IsMapScreenVisible && !_isPaused && !_isMapLegendVisible && !_isBuffListVisible &&
            MapController.IsShipOffComfortZone(Director.Expedition.Map, Director.Expedition.CurrentNodeId, (float)GameConfig.VirtualHeight);

        public string MapHullPercentText => string.Format(
            Loc("Map_HullShortFormat", "К {0}%"),
            (int)Math.Round(Player.MaxHp > 0 ? Math.Max(0.0, Player.Hp / Player.MaxHp * 100.0) : 0.0));
        public string MapShieldPercentText => string.Format(
            Loc("Map_ShieldShortFormat", "Щ {0}%"),
            (int)Math.Round(Player.MaxShield > 0 ? Math.Max(0.0, Player.Shield / Player.MaxShield * 100.0) : 0.0));
        public string MapDistanceText
        {
            get
            {
                int layer = Director.Expedition.CurrentLayer;
                int bossLayer = SectorMapController.GetZoneBossLayer(layer);
                int stepsToBoss = Math.Max(0, bossLayer - layer);
                string dist = string.Format(
                    Loc("Map_ShortDistanceFormat", "{0}/{1}"),
                    layer,
                    SectorMapGraph.DefaultLayersCount);
                return stepsToBoss > 0
                    ? $"{dist} • {string.Format(Loc("Map_ShortStepsToBossFormat", "Б:{0}"), stepsToBoss)}"
                    : $"{dist} • {Loc("Map_AtBossLabel", "БОСС")}";
            }
        }
        public string MapLoopText => string.Format(
            Loc("Map_ShortLoopFormat", "К{0}"),
            Director.Expedition.LoopIndex + 1);
        public bool ShowMapLoopBadge => Director.Expedition.LoopIndex > 0;
        public string MapBuffsButtonText => string.Format(
            Loc("Map_BuffsBtnFormat", "УСИЛ. ({0})"),
            Director.Expedition.Buffs.TotalStacks);
        public string MapFirstTimeHintText => Loc("Map_FirstTimeHint", "Листайте вверх для разведки • Нажмите на пульсирующий сектор");
        public string MapReturnToShipText => Loc("Map_ReturnToShip", "К кораблю");
        public string MapJumpButtonText => Loc("Map_JumpBtn", "ГИПЕРПРЫЖОК");

        private SectorNode SelectedMapNode =>
            MapController.SelectedNodeId.HasValue ? Director.Expedition.Map?.GetNode(MapController.SelectedNodeId.Value) : null;
        private bool IsSelectedNodeRevealed =>
            SelectedMapNode != null && MapController.IsNodeRevealed(Director.Expedition, SelectedMapNode);
        public bool HasSelectedSectorNode => IsMapScreenVisible && SelectedMapNode != null && !MapController.IsWarpPulsing;
        public string SelectedSectorTitle
        {
            get
            {
                var node = SelectedMapNode;
                if (node == null) return string.Empty;
                if (!IsSelectedNodeRevealed) return Loc("Map_FoggedTitle", "Сектор в тумане войны");
                if (node.Type == SectorType.Boss) return GetBossNodeTitle(node.Layer);
                return GetSectorTypeTitle(node.Type);
            }
        }
        public string SelectedSectorAccentHex => SelectedMapNode != null
            ? (IsSelectedNodeRevealed ? GetSectorAccentHex(SelectedMapNode.Type) : "#64748B")
            : "#38BDF8";
        public string SelectedSectorZoneText
        {
            get
            {
                var node = SelectedMapNode;
                if (node == null) return string.Empty;
                int dist = Director.Expedition.LoopIndex * SectorMapGraph.DefaultLayersCount + node.Layer;
                return $"{GetZoneTitle(SectorNode.GetZoneForLayer(node.Layer))} • {string.Format(Loc("Map_DistanceFormat", "ДИСТ. {0}/{1}"), dist, (Director.Expedition.LoopIndex + 1) * SectorMapGraph.DefaultLayersCount)}";
            }
        }
        public string SelectedSectorDescription
        {
            get
            {
                var node = SelectedMapNode;
                if (node == null) return string.Empty;
                if (!IsSelectedNodeRevealed)
                {
                    return Loc("Map_FoggedDesc", "Сектор за пределами радиуса сканера (2 шага). Подлетите ближе, чтобы распознать угрозу и награду.");
                }
                if (node.Type == SectorType.Boss) return GetBossNodeDescription(node.Layer);
                return GetSectorTypeDescription(node.Type);
            }
        }
        public string SelectedSectorRewardText
        {
            get
            {
                var node = SelectedMapNode;
                if (node == null || !IsSelectedNodeRevealed) return string.Empty;
                return GetSectorTypeReward(node.Type);
            }
        }
        public string SelectedSectorWavesText
        {
            get
            {
                var node = SelectedMapNode;
                if (node == null) return string.Empty;
                if (!IsSelectedNodeRevealed) return "???";
                if (node.Type == SectorType.UnknownSignal) return Loc("Map_EventLabel", "Событие");
                int waves = node.GetBaseWaveCount();
                return waves <= 0
                    ? Loc("Map_NoCombatWaves", "Без боя")
                    : string.Format(Loc("Map_WavesCountFormat", "Волн: {0}"), waves);
            }
        }
        public string SelectedSectorScoreMultText
        {
            get
            {
                var node = SelectedMapNode;
                if (node == null) return string.Empty;
                if (!IsSelectedNodeRevealed) return "???";
                return string.Format(CurrentCulture, Loc("Map_ScoreMultFormat", "Очки ×{0:0.##}"), node.GetBaseScoreMultiplier());
            }
        }
        public bool HasSelectedSectorModifier =>
            SelectedMapNode != null && IsSelectedNodeRevealed && SelectedMapNode.Modifier != SectorEnvironmentModifier.None;
        public string SelectedSectorModifierName => SelectedMapNode != null ? GetModifierTitle(SelectedMapNode.Modifier) : string.Empty;
        public string SelectedSectorModifierDesc => SelectedMapNode != null ? GetModifierDescription(SelectedMapNode.Modifier) : string.Empty;
        public bool CanJumpToSelectedSector =>
            HasSelectedSectorNode && Director.Expedition.CanJumpToNode(SelectedMapNode.Id);
        public bool CannotJumpSelectedSector => HasSelectedSectorNode && !CanJumpToSelectedSector && !CanTeleportToSelectedSector;

        // Свободный телепорт доступен только при включённом режиме разработчика и чите
        public bool IsFreeMapTeleportActive => DebugSettings.Enabled && DebugSettings.FreeMapTeleport;
        public bool CanTeleportToSelectedSector =>
            HasSelectedSectorNode && IsFreeMapTeleportActive && !Director.Expedition.CanJumpToNode(SelectedMapNode.Id);
        public string DevTeleportButtonText => Loc("Dev_TeleportButton", "DEV: ТЕЛЕПОРТ В СЕКТОР");

        // Забег с правками корабля или читами не попадает в таблицу рекордов
        public bool IsDevModifiedRun => _isDevModifiedRun;
        public bool IsDevRunBadgeVisible => _isDevModifiedRun;
        public bool ShowDevHudBadge => _isDevModifiedRun && !IsMapScreenVisible;
        public string DevRunBadgeText => Loc("Dev_Badge", "DEV");
        public string PauseDevBadgeText => Loc("Dev_PauseBadge", "РЕЖИМ РАЗРАБОТЧИКА: РЕКОРД НЕ ЗАПИСЫВАЕТСЯ");
        public string SelectedSectorScoutStatusText
        {
            get
            {
                var node = SelectedMapNode;
                if (node == null) return string.Empty;
                if (!IsSelectedNodeRevealed)
                {
                    return Loc("Map_ScoutFogged", "Сектор скрыт туманом войны (дальность сканера: 2 шага)");
                }
                if (node.Id == Director.Expedition.CurrentNodeId)
                {
                    return Loc("Map_ScoutCurrent", "Текущая позиция корабля");
                }
                if (Director.Expedition.VisitedNodeIds.Contains(node.Id))
                {
                    return Loc("Map_ScoutVisited", "Пройденный сектор");
                }
                var future = Director.Expedition.Map?.GetReachableFutureSet(Director.Expedition.CurrentNodeId);
                if (future != null && future.Contains(node.Id))
                {
                    int dist = Director.Expedition.LoopIndex * SectorMapGraph.DefaultLayersCount + node.Layer;
                    return string.Format(Loc("Map_ScoutFutureFormat", "Будущий сектор • Дист. {0}"), dist);
                }
                return Loc("Map_ScoutUnreachable", "Ветка недоступна с текущего маршрута");
            }
        }

        public IList<BuffOfferItem> BuffOffers
        {
            get
            {
                var offers = Director.Expedition.PendingBuffOffers;
                var list = new List<BuffOfferItem>(offers.Count);
                for (int i = 0; i < offers.Count; i++)
                {
                    var bt = offers[i];
                    int cur = Director.Expedition.Buffs.GetStacks(bt);
                    string badge = cur <= 0
                        ? Loc("Buff_NewBadge", "НОВОЕ")
                        : string.Format(Loc("Buff_StackFormat", "Ур. {0}/{1}"), cur + 1, RunBuffInventory.MaxStacksPerBuff);
                    list.Add(new BuffOfferItem
                    {
                        BuffType = bt,
                        Name = GetBuffName(bt),
                        Description = GetBuffDescription(bt),
                        LevelBadge = badge,
                        AccentHex = GetBuffAccentHex(bt),
                        SelectCommand = SelectBuffOfferCommand
                    });
                }
                return list;
            }
        }

        public IList<OwnedBuffItem> OwnedBuffs
        {
            get
            {
                var list = new List<OwnedBuffItem>();
                for (int i = 0; i < RunBuffInventory.BuffTypeCount; i++)
                {
                    var bt = (RunBuffType)i;
                    int stacks = Director.Expedition.Buffs.GetStacks(bt);
                    if (stacks <= 0) continue;
                    list.Add(new OwnedBuffItem
                    {
                        BuffType = bt,
                        Name = GetBuffName(bt),
                        Description = GetBuffDescription(bt),
                        StackText = string.Format(Loc("Buff_StackFormat", "Ур. {0}/{1}"), stacks, RunBuffInventory.MaxStacksPerBuff),
                        AccentHex = GetBuffAccentHex(bt)
                    });
                }
                return list;
            }
        }

        public bool HasOwnedBuffs => Director.Expedition.Buffs.TotalStacks > 0;
        public bool NoOwnedBuffs => !HasOwnedBuffs;

        public IList<MapLegendItem> MapLegendItems => new List<MapLegendItem>
        {
            new MapLegendItem { SectorType = SectorType.Patrol, Name = GetSectorTypeTitle(SectorType.Patrol), Reward = GetSectorTypeReward(SectorType.Patrol), ColorHex = GetSectorAccentHex(SectorType.Patrol) },
            new MapLegendItem { SectorType = SectorType.AsteroidBelt, Name = GetSectorTypeTitle(SectorType.AsteroidBelt), Reward = GetSectorTypeReward(SectorType.AsteroidBelt), ColorHex = GetSectorAccentHex(SectorType.AsteroidBelt) },
            new MapLegendItem { SectorType = SectorType.Convoy, Name = GetSectorTypeTitle(SectorType.Convoy), Reward = GetSectorTypeReward(SectorType.Convoy), ColorHex = GetSectorAccentHex(SectorType.Convoy) },
            new MapLegendItem { SectorType = SectorType.UnknownSignal, Name = GetSectorTypeTitle(SectorType.UnknownSignal), Reward = GetSectorTypeReward(SectorType.UnknownSignal), ColorHex = GetSectorAccentHex(SectorType.UnknownSignal) },
            new MapLegendItem { SectorType = SectorType.Shop, Name = GetSectorTypeTitle(SectorType.Shop), Reward = GetSectorTypeReward(SectorType.Shop), ColorHex = GetSectorAccentHex(SectorType.Shop) },
            new MapLegendItem { SectorType = SectorType.Elite, Name = GetSectorTypeTitle(SectorType.Elite), Reward = GetSectorTypeReward(SectorType.Elite), ColorHex = GetSectorAccentHex(SectorType.Elite) },
            new MapLegendItem { SectorType = SectorType.Boss, Name = GetSectorTypeTitle(SectorType.Boss), Reward = GetSectorTypeReward(SectorType.Boss), ColorHex = GetSectorAccentHex(SectorType.Boss) }
        };

        public string BuffChoiceTitle => Loc("BuffChoice_Title", "УСИЛЕНИЕ КОРАБЛЯ");
        public string BuffChoiceSubtitle => Loc("BuffChoice_Subtitle", "Выберите 1 модуль на текущий вылет");
        public string UnknownSignalTitle => GetUnknownSignalTitle(Director.Expedition.ActiveUnknownSignal);
        public string UnknownSignalSubtitle => GetUnknownSignalDescription(Director.Expedition.ActiveUnknownSignal);
        public string UnknownSignalStatusText => string.Format(
            Loc("Signal_HullTokensStatusFormat", "Корпус: {0}/{1} • Жетоны: {2}"),
            (int)Math.Ceiling(Player.Hp),
            (int)Math.Ceiling(Player.MaxHp),
            Director.Wallet.Tokens);
        public IList<UnknownSignalOptionItem> UnknownSignalOptions
        {
            get
            {
                var specs = Director.Expedition.GetUnknownSignalOptions();
                var list = new List<UnknownSignalOptionItem>(specs.Count);
                int tokens = Director.Wallet.Tokens;
                for (int i = 0; i < specs.Count; i++)
                {
                    var s = specs[i];
                    bool canAfford = s.RequiredTokens <= 0 || tokens >= s.RequiredTokens;
                    string accent = !canAfford
                        ? "#64748B"
                        : (s.IsRisky ? "#F59E0B" : "#C084FC");
                    string border = !canAfford
                        ? "#4464748B"
                        : (s.IsRisky ? "#77F59E0B" : "#77C084FC");
                    string fill = !canAfford
                        ? "#141B29"
                        : (s.IsRisky ? "#1D1810" : "#1A1328");
                    string hint = Loc(s.HintKey, s.HintFallback);
                    if (!canAfford)
                    {
                        hint = string.Format(Loc("Signal_NeedTokensFormat", "Нужно {0} жетонов (не хватает {1})"), s.RequiredTokens, s.RequiredTokens - tokens);
                    }
                    list.Add(new UnknownSignalOptionItem
                    {
                        OptionIndex = s.OptionIndex,
                        Title = Loc(s.TitleKey, s.TitleFallback),
                        Hint = hint,
                        AccentHex = accent,
                        BorderHex = border,
                        FillHex = fill,
                        Opacity = canAfford ? 1.0 : 0.58,
                        IsEnabled = canAfford,
                        SelectCommand = SelectUnknownSignalOptionCommand
                    });
                }
                return list;
            }
        }

        public string BossExtractTitleText => Director.Expedition.CurrentLayer >= SectorMapGraph.DefaultLayersCount
            ? Loc("BossExtract_LoopClearedTitle", "КРУГ ПРОЙДЕН!")
            : Loc("BossExtract_Title", "БОСС ПОВЕРЖЕН!");
        public string BossExtractSubtitleText => string.Format(
            CurrentCulture,
            Loc("BossExtract_SubtitleFormat", "Босс побеждён! Премия за эвакуацию сейчас: +{0} очков (+25%)."),
            Math.Max(100, (int)Math.Round(Director.Score * 0.25)).ToString("N0", CurrentCulture));
        public string BossExtractExtractText => Loc("BossExtract_ExtractBtn", "ЗАВЕРШИТЬ (+25% К ОЧКАМ)");
        public string BossExtractContinueText => Director.Expedition.CurrentLayer >= SectorMapGraph.DefaultLayersCount
            ? string.Format(Loc("BossExtract_NewLoopBtn", "НОВЫЙ КРУГ (ДИСТ. {0}+)"), Director.Expedition.CurrentDistance + 1)
            : Loc("BossExtract_ContinueBtn", "ЛЕТЕТЬ ДАЛЬШЕ");

        public string MapLegendTitle => Loc("MapLegend_Title", "ЛЕГЕНДА КАРТЫ");
        public string MapLegendLinesTitle => Loc("MapLegend_LinesTitle", "ТРАССЫ И ТУМАН ВОЙНЫ");
        public string MapLegendLinesDesc => Loc("MapLegend_LinesDesc", "Сплошная голубая — пройденный путь • Пунктир — доступно сейчас • При выборе узла подсвечивается маршрут вперёд • Туман скрывает сектора дальше 2 шагов (кроме Босса зоны)");
        public string BuffListTitle => Loc("BuffList_Title", "СБОРКА КОРАБЛЯ");
        public string BuffListEmptyText => Loc("BuffList_Empty", "Усилений пока нет.");
        public string CloseText => Loc("Common_Close", "ЗАКРЫТЬ");
        public string PauseBuffsText => Loc("Game_Pause_Buffs", "УСИЛЕНИЯ");

        public bool ShowResultsButton => !IsTutorial && IsGameOver;
        public bool ShowGameOverStats => !IsTutorial && IsGameOver;
        public bool IsNewRecord => !IsTutorial && IsGameOver && _lastRunIsNewRecord;
        public string GameOverScoreText => Director.Score.ToString("N0", CurrentCulture);
        public int GameOverWave => Math.Max(1, Director.ArcadeWaveNumber);
        public string GameOverBestScoreText => Math.Max(_scoreService?.SessionBestScore ?? 0, Director.Score).ToString("N0", CurrentCulture);
        public string NewRecordBadgeText => _loc["Results_NewRecord"];
        public string YourScoreLabel => _loc["Results_YourScore"];
        public string WavesClearedLabel => _loc["Results_WavesCleared"];
        public string SessionRecordLabel => _loc["Results_SessionRecord"];
        public string PauseButtonA11yName => _loc["A11y_Pause"];
        public bool HighlightPauseButton => ShowPauseButton && Director.HighlightPauseButton;
        public bool ShowDebugButton => DebugSettings.Enabled;

        public string SpeakerName => _loc["Story_Speaker_Ares"];
        public string PauseTitle => _loc["Game_Pause_Title"];
        public string ResumeText => _loc["Game_Pause_Resume"];
        public string RestartText => _loc["Game_Pause_Restart"];
        public string SettingsText => _loc["Game_Pause_Settings"];
        public string DebugMenuText => _loc["Menu_DebugMenu"];
        public string MainMenuText => _loc["Game_Pause_MainMenu"];
        public string GameOverTitle => _isRunExtracted
            ? Loc("Game_ExtractedTitle", "ЭКСПЕДИЦИЯ ЗАВЕРШЕНА")
            : _loc["Game_Over_Title"];
        public string GameOverTitleColorHex => _isRunExtracted ? "#F5B700" : "#F85149";
        public string GameOverSubtitle => _loc[IsTutorial ? "Game_Over_Subtitle" : "Game_Over_Arcade_Subtitle"];
        public string RetryText => _loc[IsTutorial ? "Game_Over_Retry" : "Game_Over_Arcade_Retry"];
        public string ResultsText => _loc["Game_Over_Results"];
        public string TutorialDoneTitle => _loc["Tutorial_Done_Title"];
        public string TutorialDoneSubtitle => _loc["Tutorial_Done_Subtitle"];
        public string TutorialDoneMainMenu => _loc["Tutorial_Done_MainMenu"];
        public string ConfirmRestartTitle => _loc["Game_ConfirmRestartTitle"];
        public string ConfirmRestartBody
        {
            get
            {
                if (IsTutorial)
                {
                    return _loc["Game_ConfirmRestartTutorialBody"];
                }
                if (Director.Expedition.IsActive)
                {
                    return string.Format(
                        Loc("Game_ConfirmRestartSectorFormat", "Сбросить текущий вылет (Сектор {0}, волна {1}/{2}, счёт: {3}) и начать заново с 1-го сектора?"),
                        Director.Expedition.CurrentDistance,
                        Math.Max(1, Director.Expedition.SectorWaveIndex),
                        Math.Max(1, Director.Expedition.SectorWaveCount),
                        Director.Score);
                }
                return string.Format(_loc["Game_ConfirmRestartEndlessBodyFormat"], Math.Max(1, Director.ArcadeWaveNumber), Director.Score);
            }
        }
        public string ConfirmRestartStartText => _loc["Menu_ConfirmNewGameStart"];
        public string ConfirmRestartCancelText => _loc["Menu_ConfirmCancel"];

        public ICommand PauseCommand { get; }
        public ICommand ResumeCommand { get; }
        public ICommand RestartFromPauseCommand { get; }
        public ICommand ConfirmRestartCommand { get; }
        public ICommand CancelRestartCommand { get; }
        public ICommand OpenSettingsCommand { get; }
        public ICommand OpenDebugMenuCommand { get; }
        public ICommand MainMenuCommand { get; }
        public ICommand RetryCommand { get; }
        public ICommand OpenResultsCommand { get; }
        public ICommand ReturnToShipCommand { get; }
        public ICommand JumpToSelectedSectorCommand { get; }
        public ICommand TeleportToSelectedSectorCommand { get; }
        public ICommand SelectBuffOfferCommand { get; }
        public ICommand SelectUnknownSignalOptionCommand { get; }
        public ICommand ExtractRunCommand { get; }
        public ICommand ContinueExpeditionCommand { get; }
        public ICommand OpenMapLegendCommand { get; }
        public ICommand CloseMapLegendCommand { get; }
        public ICommand OpenBuffListCommand { get; }
        public ICommand CloseBuffListCommand { get; }

        public GameViewModel() : this(true, false)
        {
        }

        public GameViewModel(bool isTutorial, bool showCompletionModal = false)
            : this(
                isTutorial,
                showCompletionModal,
                App.GetService<IScoreService>(),
                App.GetService<IKeyboardService>(),
                App.GetService<IDatabaseService>(),
                App.GetService<IOnlineLeaderboardService>(),
                App.GetService<RunWallet>(),
                App.GetService<IShopPreviewService>())
        {
        }

        public GameViewModel(
            bool isTutorial,
            bool showCompletionModal,
            IScoreService scoreService,
            IKeyboardService keyboardService,
            IDatabaseService databaseService = null,
            IOnlineLeaderboardService onlineLeaderboard = null,
            RunWallet wallet = null,
            IShopPreviewService shopService = null)
        {
            IsTutorial = isTutorial;
            _scoreService = scoreService;
            _keyboard = keyboardService;
            _database = databaseService;
            _onlineLeaderboard = onlineLeaderboard;
            _wallet = wallet ?? new RunWallet();
            _shopService = shopService;
            _loop = new FrameLoop(OnFrameTick);
            _loc.PropertyChanged += OnLocalizationChanged;
            Title = _loc["Menu_NewGame"];
            RefreshControlScheme();

            var ships = BalanceService.Current.Config.ShipsAndWeapons;
            var profile = (isTutorial || GameConfig.UseVanguardInEndlessForTests) ? ships.Vanguard : ships.Swift1;
            _activeShipProfile = profile;

            double startX = (GameConfig.VirtualWidth - GameConfig.PlayerWidth) / 2;
            double startY = GameConfig.PlayerStartY;
            Player = new Player(startX, startY, GameConfig.PlayerWidth, GameConfig.PlayerHeight, profile.BaseSpeed, profile.MaxHp, profile.MaxShield);
            _flight.InitializeAtStart(Player);
            _flight.SetEngineUpgradeLevel(Player, profile.EngineUpgradeLevel);

            Renderer = new GameRenderer(profile.Sprite);

            Director = new TutorialDirector(_wallet);
            Director.OnDialogChanged += HandleDialogChanged;
            Director.OnTutorialCompleted += HandleTutorialCompleted;
            Director.OnPlayerDestroyed += HandlePlayerDestroyed;
            Director.World.OnLootCollected += HandleLootCollected;
            Director.World.OnPlayerFired += HandlePlayerFired;
            Director.World.OnEnemyHit += HandleEnemyHit;
            Director.World.OnEnemyKilled += HandleEnemyKilled;
            _wallet.Changed += HandleWalletChanged;

            Director.Expedition.OnZoneThemeChanged += HandleZoneThemeChanged;
            Director.Expedition.OnRequestStartDeparture += HandleRequestStartDeparture;
            Director.Expedition.OnRequestWarpPulse += HandleRequestWarpPulse;
            Director.Expedition.OnRequestStartArrival += HandleRequestStartArrival;
            Director.Expedition.OnSectorCleared += HandleSectorCleared;
            Director.Expedition.OnRunExtracted += HandleRunExtracted;
            Director.Expedition.OnStateChanged += HandleExpeditionStateChanged;
            Director.Expedition.OnRequestOpenStationShop += HandleRequestOpenStationShop;
            Director.Expedition.OnUnknownSignalResolved += HandleUnknownSignalResolved;
            MapController.SelectionChanged += HandleMapSelectionChanged;
            MapController.ScrollChanged += HandleMapScrollChanged;

            if (!isTutorial)
            {
                _shopService?.AttachRunContext(Director.Expedition, Player, Director.World, _flight);
            }

            PauseCommand = new Command(OnPausePressed);
            ResumeCommand = new Command(OnResumePressed);
            RestartFromPauseCommand = new Command(OnRestartFromPausePressed);
            ConfirmRestartCommand = new Command(async () => await ConfirmRestartFromPauseAsync());
            CancelRestartCommand = new Command(() => IsRestartConfirmVisible = false);
            OpenSettingsCommand = new Command(() => RequestOpenSettings?.Invoke());
            OpenDebugMenuCommand = new Command(() => RequestOpenDebugMenu?.Invoke());
            MainMenuCommand = new Command(() =>
            {
                _loc.PropertyChanged -= OnLocalizationChanged;
                StopGameLoop();
                if (!IsTutorial)
                {
                    _shopService?.DetachRunContext();
                }
                RequestGoToMainMenu?.Invoke();
            });
            RetryCommand = new Command(OnRetryPressed);
            OpenResultsCommand = new Command(() =>
            {
                StopGameLoop();
                RequestOpenResults?.Invoke(Director.Score, Math.Max(1, Director.ArcadeWaveNumber), _lastRunIsNewRecord);
            });
            ReturnToShipCommand = new Command(() =>
            {
                if (!IsMapScreenVisible) return;
                float vh = GetSafeVirtualHeight();
                MapController.ScrollToShipSmooth(Director.Expedition.Map, Director.Expedition.CurrentNodeId, vh);
                UpdateReturnToShipVisibility();
            });
            JumpToSelectedSectorCommand = new Command(() =>
            {
                if (!CanJumpToSelectedSector || SelectedMapNode == null) return;
                Director.Expedition.TryStartJumpToNode(SelectedMapNode.Id, Director.World, Player);
            });
            TeleportToSelectedSectorCommand = new Command(() =>
            {
                if (!CanTeleportToSelectedSector || SelectedMapNode == null) return;
                if (Director.Expedition.TryDebugTeleportToNode(SelectedMapNode.Id, Director.World, Player))
                {
                    MarkDevModified();
                    MapController.ClearSelection();
                    OnPropertyChanged(nameof(HasSelectedSectorNode));
                    OnPropertyChanged(nameof(CanJumpToSelectedSector));
                    OnPropertyChanged(nameof(CannotJumpSelectedSector));
                    OnPropertyChanged(nameof(CanTeleportToSelectedSector));
                }
            });
            SelectBuffOfferCommand = new Command<BuffOfferItem>(item =>
            {
                if (item == null || !IsBuffChoiceVisible) return;
                if (Director.Expedition.SelectBuffOffer(item.BuffType, Director.World, Player))
                {
                    SyncScoreImmediate();
                }
            });
            SelectUnknownSignalOptionCommand = new Command<UnknownSignalOptionItem>(item =>
            {
                if (item == null || !IsUnknownSignalVisible || !item.IsEnabled) return;
                var outcome = Director.Expedition.ChooseUnknownSignalOption(
                    item.OptionIndex,
                    Director.World,
                    Director.ArcadeDirector,
                    Player);
                if (outcome != null && outcome.Succeeded)
                {
                    SyncScoreImmediate();
                }
            });
            ExtractRunCommand = new Command(() =>
            {
                if (!IsBossExtractVisible) return;
                Director.Expedition.ExtractWithBonus(Director.World);
            });
            ContinueExpeditionCommand = new Command(() =>
            {
                if (!IsBossExtractVisible) return;
                Director.Expedition.ContinueAfterBoss(Director.World, Player);
            });
            OpenMapLegendCommand = new Command(() =>
            {
                if (!IsMapScreenVisible) return;
                IsBuffListVisible = false;
                IsMapLegendVisible = true;
            });
            CloseMapLegendCommand = new Command(() => IsMapLegendVisible = false);
            OpenBuffListCommand = new Command(() =>
            {
                if (!IsExpeditionActive) return;
                IsMapLegendVisible = false;
                IsBuffListVisible = true;
            });
            CloseBuffListCommand = new Command(() => IsBuffListVisible = false);

            _pendingTutorialCompletedModal = !isTutorial && showCompletionModal;
            Director.Reset(Player, isTutorial, deferArcadeStart: _pendingTutorialCompletedModal);
            ApplyDevShipSettings(live: false);
            ApplyDevCheatsToRuntime();
            if (!isTutorial && Director.Expedition.IsActive)
            {
                Renderer.SetZoneTheme(Director.Expedition.CurrentZone, immediate: true);
            }
            SyncScoreImmediate();
            _lastIsMapScreenVisible = IsMapScreenVisible;
        }

        public void RefreshControlScheme()
        {
            if (_input.RefreshControlScheme())
            {
                OnPropertyChanged(nameof(UseOnScreenButtons));
                OnPropertyChanged(nameof(ShowOnScreenButtons));
            }
        }

        public void SetOnScreenControls(OnScreenControlState state)
        {
            bool allowInput = !_flight.IsArriving && !_flight.IsDeparting && !_isPaused && !_isCountingDown && !_isGameOver &&
                !IsMapScreenVisible && !IsAnyExpeditionModalOpen &&
                Director.Stage != TutorialStage.Hyperjump;
            if (_input.SetOnScreenControls(state, allowInput))
            {
                Director.NotifyTouchInput();
            }
        }

        public void ResetOnScreenControls() => _input.ResetOnScreenControls();

        public async Task<bool> TryRestoreDraftAsync()
        {
            var payload = await _persistence.TryLoadDraftAsync(_database, IsTutorial);
            if (payload == null) return false;

            _startedFromDebug = false;
            _isDevModifiedRun = payload.IsDevModifiedRun;
            _battleMusicFrame = Math.Max(0, payload.BattleMusicFrame);
            _isRunExtracted = false;
            _isMapLegendVisible = false;
            _isBuffListVisible = false;
            _isStationShopVisible = false;
            _pendingStationShopNodeId = 0;
            _pendingStationShopTimer = 0;
            _showSectorToast = false;
            _showMapFirstTimeHint = false;
            _wasInMapPhase = false;

            Director.RestoreDraftPayload(payload, Player);
            SyncScoreImmediate();
            _flight.InitializeAtStart(Player);

            if (!IsTutorial && Director.Expedition.IsActive)
            {
                Renderer.SetZoneTheme(Director.Expedition.CurrentZone, immediate: true);
                if (Director.Expedition.Phase == ExpeditionPhase.Combat)
                {
                    StartCountdown();
                }
                else
                {
                    IsCountingDown = false;
                    EnsureMapOpenedIfNeeded(force: true);
                }
            }
            else
            {
                StartCountdown();
            }

            if (string.IsNullOrEmpty(Director.CurrentDialogKey) || Director.DialogVisibleTimer <= 0)
            {
                _currentDialogKey = null;
                _dialog.Clear();
                NotifyDialogProperties();
            }

            Renderer.SetArrivalEffects(0f, Director.Expedition.Phase == ExpeditionPhase.SectorMap ? 0.55f : 1.0f, 0f);
            NotifyTopHudProperties();
            NotifyExpeditionProperties();
            OnPropertyChanged(nameof(ShowDialogBar));
            RequestInvalidateSurface?.Invoke();
            return true;
        }

        public Task SaveDraftAsync(int? battleMusicFrame = null)
        {
            if (_disposed ||
                _startedFromDebug ||
                _isGameOver ||
                _isRunExtracted ||
                _isTutorialCompletedModal ||
                _pendingTutorialCompletedModal ||
                !Player.IsAlive ||
                Director.Stage == TutorialStage.Hyperjump ||
                Director.Stage == TutorialStage.Completed)
            {
                return Task.CompletedTask;
            }

            if (battleMusicFrame.HasValue)
            {
                _battleMusicFrame = Math.Max(0, battleMusicFrame.Value);
            }

            int frameToSave = IsMapScreenVisible ? 0 : _battleMusicFrame;
            return _persistence.SaveDraftAsync(_database, Director, Player, _isDevModifiedRun, frameToSave);
        }

        public Task DeleteDraftAsync() => _persistence.DeleteDraftAsync(_database, IsTutorial);

        private void OnLocalizationChanged(object sender, PropertyChangedEventArgs e)
        {
            if (string.IsNullOrEmpty(e.PropertyName))
            {
                RefreshLocalizedTexts();
            }
        }

        private void RefreshLocalizedTexts()
        {
            if (_dialog.IsVisible && !string.IsNullOrEmpty(_currentDialogKey))
            {
                bool wasTyping = _dialog.IsTyping;
                _dialog.Start(_loc[_currentDialogKey], _dialog.Mood);
                if (!wasTyping)
                {
                    _dialog.Complete();
                }
                NotifyDialogProperties();
            }

            OnPropertyChanged(nameof(SpeakerName));
            OnPropertyChanged(nameof(PauseTitle));
            OnPropertyChanged(nameof(ResumeText));
            OnPropertyChanged(nameof(RestartText));
            OnPropertyChanged(nameof(SettingsText));
            OnPropertyChanged(nameof(DebugMenuText));
            OnPropertyChanged(nameof(MainMenuText));
            OnPropertyChanged(nameof(GameOverTitle));
            OnPropertyChanged(nameof(GameOverSubtitle));
            OnPropertyChanged(nameof(RetryText));
            OnPropertyChanged(nameof(ResultsText));
            OnPropertyChanged(nameof(GameOverScoreText));
            OnPropertyChanged(nameof(GameOverBestScoreText));
            OnPropertyChanged(nameof(NewRecordBadgeText));
            OnPropertyChanged(nameof(YourScoreLabel));
            OnPropertyChanged(nameof(WavesClearedLabel));
            OnPropertyChanged(nameof(SessionRecordLabel));
            OnPropertyChanged(nameof(PauseButtonA11yName));
            OnPropertyChanged(nameof(TutorialDoneTitle));
            OnPropertyChanged(nameof(TutorialDoneSubtitle));
            OnPropertyChanged(nameof(ConfirmRestartTitle));
            OnPropertyChanged(nameof(ConfirmRestartBody));
            OnPropertyChanged(nameof(ConfirmRestartStartText));
            OnPropertyChanged(nameof(ConfirmRestartCancelText));
            OnPropertyChanged(nameof(TutorialDoneMainMenu));
            NotifyExpeditionProperties();

            if (_scoreHud.RefreshLast(Director.Score, CurrentCulture))
            {
                OnPropertyChanged(nameof(ScoreText));
            }
        }

        private CultureInfo CurrentCulture => _loc.Service?.CurrentCulture ?? CultureInfo.CurrentCulture;

        private string Loc(string key, string fallback)
        {
            string val = _loc[key];
            return string.IsNullOrEmpty(val) || val == key ? fallback : val;
        }

        private void NotifyTopHudProperties()
        {
            OnPropertyChanged(nameof(ShowPauseButton));
            OnPropertyChanged(nameof(IsPauseButtonVisible));
            OnPropertyChanged(nameof(IsTopHudBlocked));
            OnPropertyChanged(nameof(TopHudOpacity));
            OnPropertyChanged(nameof(ShowScoreCounter));
            OnPropertyChanged(nameof(ShowOnScreenButtons));
            OnPropertyChanged(nameof(ShowPauseBuffsButton));
        }

        private bool _lastShowReturnToShip;

        private void UpdateReturnToShipVisibility()
        {
            bool show = ShowReturnToShipButton;
            if (show != _lastShowReturnToShip)
            {
                _lastShowReturnToShip = show;
                OnPropertyChanged(nameof(ShowReturnToShipButton));
            }
        }

        private void HandleMapScrollChanged()
        {
            UpdateReturnToShipVisibility();
            RequestInvalidateSurface?.Invoke();
        }

        private void HandleMapSelectionChanged()
        {
            NotifySelectedNodeProperties();
            RequestInvalidateSurface?.Invoke();
        }

        private void NotifySelectedNodeProperties()
        {
            OnPropertyChanged(nameof(HasSelectedSectorNode));
            OnPropertyChanged(nameof(SelectedSectorTitle));
            OnPropertyChanged(nameof(SelectedSectorAccentHex));
            OnPropertyChanged(nameof(SelectedSectorZoneText));
            OnPropertyChanged(nameof(SelectedSectorDescription));
            OnPropertyChanged(nameof(SelectedSectorRewardText));
            OnPropertyChanged(nameof(SelectedSectorWavesText));
            OnPropertyChanged(nameof(SelectedSectorScoreMultText));
            OnPropertyChanged(nameof(HasSelectedSectorModifier));
            OnPropertyChanged(nameof(SelectedSectorModifierName));
            OnPropertyChanged(nameof(SelectedSectorModifierDesc));
            OnPropertyChanged(nameof(CanJumpToSelectedSector));
            OnPropertyChanged(nameof(CanTeleportToSelectedSector));
            OnPropertyChanged(nameof(CannotJumpSelectedSector));
            OnPropertyChanged(nameof(SelectedSectorScoutStatusText));
            OnPropertyChanged(nameof(ShowMapFirstTimeHint));
        }

        private void NotifyExpeditionProperties()
        {
            OnPropertyChanged(nameof(IsExpeditionActive));
            bool mapVisible = IsMapScreenVisible;
            if (mapVisible != _lastIsMapScreenVisible)
            {
                _lastIsMapScreenVisible = mapVisible;
                OnPropertyChanged(nameof(IsMapScreenVisible));
                OnPropertyChanged(nameof(ShowDevHudBadge));
            }
            OnPropertyChanged(nameof(ShowDevHudBadge));
            OnPropertyChanged(nameof(IsMapInteractive));
            OnPropertyChanged(nameof(IsBuffChoiceVisible));
            OnPropertyChanged(nameof(IsUnknownSignalVisible));
            OnPropertyChanged(nameof(IsBossExtractVisible));
            OnPropertyChanged(nameof(IsAnyExpeditionModalOpen));
            OnPropertyChanged(nameof(ShowPauseBuffsButton));
            OnPropertyChanged(nameof(ShowSectorToast));
            OnPropertyChanged(nameof(SectorToastText));
            OnPropertyChanged(nameof(ShowMapFirstTimeHint));
            OnPropertyChanged(nameof(MapHullPercentText));
            OnPropertyChanged(nameof(MapShieldPercentText));
            OnPropertyChanged(nameof(MapDistanceText));
            OnPropertyChanged(nameof(MapLoopText));
            OnPropertyChanged(nameof(ShowMapLoopBadge));
            OnPropertyChanged(nameof(MapBuffsButtonText));
            OnPropertyChanged(nameof(MapFirstTimeHintText));
            OnPropertyChanged(nameof(MapReturnToShipText));
            OnPropertyChanged(nameof(MapJumpButtonText));
            OnPropertyChanged(nameof(BuffOffers));
            OnPropertyChanged(nameof(OwnedBuffs));
            OnPropertyChanged(nameof(HasOwnedBuffs));
            OnPropertyChanged(nameof(NoOwnedBuffs));
            OnPropertyChanged(nameof(MapLegendItems));
            OnPropertyChanged(nameof(BuffChoiceTitle));
            OnPropertyChanged(nameof(BuffChoiceSubtitle));
            OnPropertyChanged(nameof(UnknownSignalTitle));
            OnPropertyChanged(nameof(UnknownSignalSubtitle));
            OnPropertyChanged(nameof(UnknownSignalStatusText));
            OnPropertyChanged(nameof(UnknownSignalOptions));
            OnPropertyChanged(nameof(BossExtractTitleText));
            OnPropertyChanged(nameof(BossExtractSubtitleText));
            OnPropertyChanged(nameof(BossExtractExtractText));
            OnPropertyChanged(nameof(BossExtractContinueText));
            OnPropertyChanged(nameof(MapLegendTitle));
            OnPropertyChanged(nameof(MapLegendLinesTitle));
            OnPropertyChanged(nameof(MapLegendLinesDesc));
            OnPropertyChanged(nameof(BuffListTitle));
            OnPropertyChanged(nameof(BuffListEmptyText));
            OnPropertyChanged(nameof(CloseText));
            OnPropertyChanged(nameof(PauseBuffsText));
            OnPropertyChanged(nameof(GameOverTitle));
            OnPropertyChanged(nameof(GameOverTitleColorHex));
            OnPropertyChanged(nameof(TokensText));
            OnPropertyChanged(nameof(ShowMapTokensBadge));
            OnPropertyChanged(nameof(ShowGameOverTokensSummary));
            OnPropertyChanged(nameof(GameOverTokensLabel));
            OnPropertyChanged(nameof(GameOverTokensSummaryText));
            OnPropertyChanged(nameof(IsStationShopVisible));
            NotifyTopHudProperties();
            NotifySelectedNodeProperties();
            UpdateReturnToShipVisibility();
            OnPropertyChanged(nameof(ShowDialogBar));
        }

        private float GetSafeVirtualHeight() =>
            (float)(GameConfig.VirtualHeight > 0 ? GameConfig.VirtualHeight : 640.0);

        private void EnsureMapOpenedIfNeeded(bool force = false)
        {
            if (!IsExpeditionActive || Director.Expedition.Phase != ExpeditionPhase.SectorMap)
            {
                _wasInMapPhase = false;
                return;
            }

            bool nodeChanged = _lastOpenedMapLoop != Director.Expedition.LoopIndex ||
                               _lastOpenedMapNodeId != Director.Expedition.CurrentNodeId;
            if (!force && _wasInMapPhase && !nodeChanged)
            {
                return;
            }

            _wasInMapPhase = true;
            _lastOpenedMapLoop = Director.Expedition.LoopIndex;
            _lastOpenedMapNodeId = Director.Expedition.CurrentNodeId;

            bool playIntroPan = !Director.Expedition.HasSeenMapIntroPan;
            MapController.OpenForMap(Director.Expedition.Map, Director.Expedition.CurrentNodeId, GetSafeVirtualHeight(), playIntroPan);
            if (playIntroPan)
            {
                Director.Expedition.HasSeenMapIntroPan = true;
                _showMapFirstTimeHint = true;
                _mapFirstTimeHintTimer = 5.5;
            }
            Renderer.SetArrivalEffects(0f, 0.55f, 0f);
            NotifyExpeditionProperties();
            RequestInvalidateSurface?.Invoke();
        }

        private void HandleZoneThemeChanged(SectorZoneTheme theme)
        {
            Renderer.SetZoneTheme(theme, immediate: false);
        }

        private void HandleRequestStartDeparture()
        {
            _flight.StartDeparture(Player, Renderer);
            _input.ResetKeyboardInput();
            _input.ResetOnScreenControls();
            NotifyExpeditionProperties();
        }

        private void HandleRequestWarpPulse(int fromNodeId, int toNodeId)
        {
            MapController.StartWarpPulse(fromNodeId, toNodeId);
            NotifyExpeditionProperties();
        }

        private void HandleRequestStartArrival()
        {
            _wasInMapPhase = false;
            Renderer.SetZoneTheme(Director.Expedition.CurrentZone, immediate: true);
            _flight.StartArrival(Player, Renderer);
            NotifyExpeditionProperties();
        }

        private void HandleSectorCleared(SectorClearSummary summary)
        {
            SyncScoreImmediate();
            if (summary == null) return;

            var parts = new List<string>(3)
            {
                string.Format(Loc("Toast_SectorClearedFormat", "Сектор {0} зачищен!"), summary.Distance)
            };
            if (summary.BossBonusScore > 0)
            {
                parts.Add(string.Format(Loc("Toast_BossBonusFormat", "Награда за босса: +{0} очков"), summary.BossBonusScore));
            }
            else if (summary.CleanHullBonusScore > 0)
            {
                parts.Add(string.Format(Loc("Toast_CleanHullFormat", "Чистый корпус: +{0} очков"), summary.CleanHullBonusScore));
            }
            if (summary.TokensEarned > 0)
            {
                parts.Add(string.Format(Loc("Toast_TokensEarnedFormat", "+{0} жетонов"), summary.TokensEarned));
            }
            if (summary.HullHealPercent > 0)
            {
                parts.Add(string.Format(Loc("Toast_HullRepairFormat", "Ремонт корпуса: +{0}%"), summary.HullHealPercent));
            }
            if (summary.GrantsBuffChoice)
            {
                parts.Add(Loc("Toast_BuffEarned", "Награда: выбор усиления!"));
            }

            _sectorToastText = string.Join(" • ", parts);
            _showToastOnMap = false;
            _showSectorToast = true;
            _sectorToastTimer = 2.6;
            OnPropertyChanged(nameof(SectorToastText));
            OnPropertyChanged(nameof(ShowSectorToast));
        }

        private void HandleUnknownSignalResolved(UnknownSignalResolution resolution)
        {
            SyncScoreImmediate();
            if (resolution == null || string.IsNullOrEmpty(resolution.SummaryText)) return;

            _sectorToastText = resolution.SummaryText;
            _showToastOnMap = !resolution.TriggeredAmbush;
            _showSectorToast = true;
            _sectorToastTimer = 2.8;
            OnPropertyChanged(nameof(SectorToastText));
            OnPropertyChanged(nameof(ShowSectorToast));
        }

        private void HandleLootCollected(int amount)
        {
            Renderer.NotifyTokenPickup();
            ClickSounds.PlayLootToken();
            RequestInvalidateSurface?.Invoke();
        }

        private void HandlePlayerFired(int barrels)
        {
            ClickSounds.PlayPlayerShot(barrels);
        }

        private void HandleEnemyHit()
        {
            ClickSounds.PlayEnemyHit();
        }

        private void HandleEnemyKilled(bool isLargeTarget)
        {
            ClickSounds.PlayEnemyExplosion(isLargeTarget);
        }

        private void HandleWalletChanged()
        {
            OnPropertyChanged(nameof(TokensText));
            OnPropertyChanged(nameof(GameOverTokensSummaryText));
            RequestInvalidateSurface?.Invoke();
        }

        private void HandleRequestOpenStationShop(int nodeId)
        {
            _pendingStationShopNodeId = (Director.Expedition.LoopIndex * 1000) + Math.Max(1, nodeId);
            _pendingStationShopTimer = 0.22;
        }

        public void OpenStationShopImmediate(int stationVisitKey)
        {
            if (_disposed || IsTutorial || _isGameOver) return;
            _pendingStationShopNodeId = 0;
            _pendingStationShopTimer = 0;
            _shopService?.PrepareStationVisit(stationVisitKey, Director.Expedition.MapSeed);
            IsStationShopVisible = true;
            RequestOpenStationShop?.Invoke();
        }

        public void CloseStationShop()
        {
            if (!_isStationShopVisible) return;
            IsStationShopVisible = false;
            NotifyExpeditionProperties();
            RequestInvalidateSurface?.Invoke();
        }

        private void HandleExpeditionStateChanged()
        {
            if (Director.Expedition.Phase == ExpeditionPhase.SectorMap)
            {
                EnsureMapOpenedIfNeeded();
            }
            else if (Director.Expedition.Phase != ExpeditionPhase.WarpPulseToSector)
            {
                _wasInMapPhase = false;
            }
            NotifyExpeditionProperties();
            RequestInvalidateSurface?.Invoke();
        }

        private async void HandleRunExtracted()
        {
            _flight.ReleaseTouch();
            _input.ResetKeyboardInput();
            _input.ResetOnScreenControls();
            _isMapLegendVisible = false;
            _isBuffListVisible = false;
            _isStationShopVisible = false;
            _pendingStationShopNodeId = 0;
            _pendingStationShopTimer = 0;
            _showSectorToast = false;
            SyncScoreImmediate();
            _lastRunIsNewRecord = false;

            if (!IsTutorial && !_startedFromDebug && !_isDevModifiedRun && Director.Score > 0)
            {
                _lastRunIsNewRecord = await _persistence.RecordRunScoreAsync(
                    _scoreService,
                    _onlineLeaderboard,
                    Director.Score,
                    Director.ArcadeWaveNumber);
            }

            await DeleteDraftAsync();
            _isRunExtracted = true;
            OnPropertyChanged(nameof(GameOverTitle));
            OnPropertyChanged(nameof(GameOverTitleColorHex));
            IsGameOver = true;
            NotifyExpeditionProperties();
            NotifyDevProperties();
        }

        private void HandleDialogChanged(string key, SlideMood mood)
        {
            _currentDialogKey = key;
            _dialog.Start(_loc[key], mood);
            NotifyDialogProperties();
        }

        private void NotifyDialogProperties()
        {
            OnPropertyChanged(nameof(DialogText));
            OnPropertyChanged(nameof(DialogMood));
            OnPropertyChanged(nameof(IsDialogVisible));
            OnPropertyChanged(nameof(ShowDialogBar));
        }

        private async void HandleTutorialCompleted()
        {
            await DeleteDraftAsync();
            _loc.PropertyChanged -= OnLocalizationChanged;
            StopGameLoop();
            NotifyTopHudProperties();
            RequestOpenEpilogue?.Invoke();
        }

        private async void HandlePlayerDestroyed()
        {
            _flight.ReleaseTouch();
            _input.ResetKeyboardInput();
            _input.ResetOnScreenControls();
            _isRunExtracted = false;
            _isMapLegendVisible = false;
            _isBuffListVisible = false;
            _isStationShopVisible = false;
            _pendingStationShopNodeId = 0;
            _pendingStationShopTimer = 0;
            _showSectorToast = false;
            SyncScoreImmediate();
            _lastRunIsNewRecord = false;

            if (!IsTutorial && !_startedFromDebug && !_isDevModifiedRun && Director.Score > 0)
            {
                _lastRunIsNewRecord = await _persistence.RecordRunScoreAsync(
                    _scoreService,
                    _onlineLeaderboard,
                    Director.Score,
                    Director.ArcadeWaveNumber);
            }

            await DeleteDraftAsync();
            OnPropertyChanged(nameof(GameOverTitle));
            OnPropertyChanged(nameof(GameOverTitleColorHex));
            IsGameOver = true;
            NotifyExpeditionProperties();
            NotifyDevProperties();
        }

        private void OnPausePressed()
        {
            if (!ShowPauseButton) return;
            _flight.ReleaseTouch();
            _input.ResetKeyboardInput();
            _input.ResetOnScreenControls();
            SyncScoreImmediate();
            IsPaused = true;
        }

        private void OnResumePressed()
        {
            if (!IsPaused) return;
            RefreshControlScheme();
            IsPaused = false;
            if (!IsMapScreenVisible && !IsAnyExpeditionModalOpen)
            {
                StartCountdown();
            }
        }

        private void StartCountdown()
        {
            _countdownRemaining = CountdownStepDuration * 3.0;
            IsCountingDown = true;
        }

        private void OnRestartFromPausePressed()
        {
            if (!IsPaused) return;
            OnPropertyChanged(nameof(ConfirmRestartBody));
            IsRestartConfirmVisible = true;
        }

        private async Task ConfirmRestartFromPauseAsync()
        {
            IsRestartConfirmVisible = false;
            _startedFromDebug = false;
            await DeleteDraftAsync();
            if (IsTutorial)
            {
                _loc.PropertyChanged -= OnLocalizationChanged;
                StopGameLoop();
                RequestRestartTutorialFromIntro?.Invoke();
                return;
            }
            OnRetryPressed();
        }

        public void RetryFromResults() => OnRetryPressed();

        private async void OnRetryPressed()
        {
            _battleMusicFrame = 0;
            RequestResetBattleMusic?.Invoke();
            await DeleteDraftAsync();
            ResetUiStateForLaunch(startedFromDebug: false);

            Director.Reset(Player, IsTutorial);
            if (!IsTutorial)
            {
                _shopService?.AttachRunContext(Director.Expedition, Player, Director.World, _flight);
            }
            ApplyDevShipSettings(live: false);
            if (!IsTutorial && Director.Expedition.IsActive)
            {
                Renderer.SetZoneTheme(Director.Expedition.CurrentZone, immediate: true);
            }
            SyncScoreImmediate();
            NotifyTopHudProperties();
            NotifyExpeditionProperties();
            StartArrivalAnimation();
            StartGameLoop();
        }

        public void RefreshDebugState()
        {
            OnPropertyChanged(nameof(ShowDebugButton));
            RefreshControlScheme();
            RefreshLocalizedTexts();
        }

        public void JumpToMoment(DebugMoment moment)
        {
            ResetUiStateForLaunch(startedFromDebug: true);

            Director.DebugJumpTo(moment, Player);
            ApplyDevShipSettings(live: false);

            if (moment == DebugMoment.TutorialCompleted)
            {
                IsTutorialCompletedModal = true;
            }

            SyncScoreImmediate();
            NotifyTopHudProperties();
            NotifyExpeditionProperties();
            OnPropertyChanged(nameof(ShowDialogBar));
            OnPropertyChanged(nameof(HighlightPauseButton));

            Renderer.SetArrivalEffects(0f, 1.0f, 0f);
            RequestInvalidateSurface?.Invoke();
        }

        // Запуск произвольной волны, формации и seed бесконечного режима из меню разработчика
        public void StartDebugEndlessWave(int waveNumber, ulong seed, WaveFormationType? forcedFormation = null)
        {
            ResetUiStateForLaunch(startedFromDebug: true);

            Director.StartEndlessWaveForDebug(Player, waveNumber, seed, forcedFormation);
            ApplyDevShipSettings(live: false);
            SyncScoreImmediate();
            NotifyTopHudProperties();
            NotifyExpeditionProperties();
            OnPropertyChanged(nameof(ShowDialogBar));
            OnPropertyChanged(nameof(HighlightPauseButton));

            Renderer.SetArrivalEffects(0f, 1.0f, 0f);
            RequestInvalidateSurface?.Invoke();
        }

        // Запуск Галактической карты или конкретного босса из меню разработчика
        public void StartDebugSectorMap(EndlessDebugMode mode, int targetLayer, int loopIndex, ulong seed)
        {
            ResetUiStateForLaunch(startedFromDebug: true);

            if (mode == EndlessDebugMode.BossLayer)
            {
                Director.StartDebugSectorBoss(Player, targetLayer, loopIndex, seed);
                Renderer.SetArrivalEffects(0f, 1.0f, 0f);
            }
            else
            {
                Director.StartDebugSectorMapAtLayer(Player, targetLayer, loopIndex, seed);
                EnsureMapOpenedIfNeeded(force: true);
            }

            ApplyDevShipSettings(live: false);
            Renderer.SetZoneTheme(Director.Expedition.CurrentZone, immediate: true);
            SyncScoreImmediate();
            NotifyExpeditionProperties();
            OnPropertyChanged(nameof(ShowDialogBar));
            OnPropertyChanged(nameof(HighlightPauseButton));
            RequestInvalidateSurface?.Invoke();
        }

        private void ResetUiStateForLaunch(bool startedFromDebug)
        {
            _startedFromDebug = startedFromDebug;
            _lastRunIsNewRecord = false;
            _isDevModifiedRun = false;
            _isRunExtracted = false;
            _isMapLegendVisible = false;
            _isBuffListVisible = false;
            _isStationShopVisible = false;
            _pendingStationShopNodeId = 0;
            _pendingStationShopTimer = 0;
            _showSectorToast = false;
            _sectorToastTimer = 0;
            _showMapFirstTimeHint = false;
            _mapFirstTimeHintTimer = 0;
            _wasInMapPhase = false;
            _lastOpenedMapLoop = -1;
            _lastOpenedMapNodeId = -1;

            IsRestartConfirmVisible = false;
            IsPaused = false;
            IsCountingDown = false;
            IsGameOver = false;
            IsTutorialCompletedModal = false;
            _pendingTutorialCompletedModal = false;
            _countdownRemaining = 0;

            _input.ResetKeyboardInput();
            _input.ResetOnScreenControls();
            _flight.ResetForJump(Player);
            _currentDialogKey = null;
            _dialog.Clear();
            NotifyDialogProperties();
        }

        public void TriggerAutoPause()
        {
            if (_isGameOver || _isTutorialCompletedModal || Director.Stage == TutorialStage.Hyperjump || Director.Stage == TutorialStage.Completed)
            {
                return;
            }

            _flight.ReleaseTouch();
            _input.ResetKeyboardInput();
            _input.ResetOnScreenControls();
            SyncScoreImmediate();
            IsCountingDown = false;
            IsPaused = true;
        }

        public void SetEngineUpgradeLevel(int level) => _flight.SetEngineUpgradeLevel(Player, level);
        public void SetPlayerMaxSpeed(double speed) => _flight.SetMaxSpeed(Player, speed);

        // Настройки разработчика действуют только при включённом режиме и (в обучении) явном разрешении
        public bool IsDevSettingsActive =>
            DebugSettings.Enabled && (!IsTutorial || DebugSettings.ApplyDevSettingsInTutorial);

        public void MarkDevModified()
        {
            if (_isDevModifiedRun) return;
            _isDevModifiedRun = true;
            OnPropertyChanged(nameof(IsDevModifiedRun));
            OnPropertyChanged(nameof(IsDevRunBadgeVisible));
            OnPropertyChanged(nameof(ShowDevHudBadge));
            RequestInvalidateSurface?.Invoke();
        }

        // Применяет ручной корабль, усиления и спрайт: при старте забега и «на лету» из паузы
        public void ApplyDevShipSettings(bool live, bool markModified = true)
        {
            bool active = IsDevSettingsActive;
            bool custom = active && DevShipSettings.IsCustomShipEnabled;
            var profile = _activeShipProfile;
            double oldMaxHp = Math.Max(1, Player.MaxHp);
            double oldMaxShield = Math.Max(1, Player.MaxShield);
            double hpRatio = Math.Max(0, Math.Min(1, Player.Hp / oldMaxHp));
            double shieldRatio = Math.Max(0, Math.Min(1, Player.Shield / oldMaxShield));
            bool hpFull = Player.Hp >= oldMaxHp - 0.01;
            bool shieldFull = Player.Shield >= oldMaxShield - 0.01;

            double maxHp = custom ? Math.Max(50, DevShipSettings.MaxHp) : profile.MaxHp;
            double maxShield = custom ? Math.Max(0, DevShipSettings.MaxShield) : profile.MaxShield;
            double regenDelay = custom
                ? Math.Max(0, DevShipSettings.ShieldRegenDelay)
                : BalanceService.Current.Config.Timings.ShieldRegenDelaySeconds;
            double regenRate = custom ? Math.Max(1, DevShipSettings.ShieldRegenRate) : Player.ShieldRegenRate;
            double speed = custom ? Math.Max(20, DevShipSettings.Speed) : profile.BaseSpeed;
            int engineLevel = custom ? DevShipSettings.EngineLevel : profile.EngineUpgradeLevel;

            Player.MaxHp = maxHp;
            Player.MaxShield = maxShield;
            Player.ShieldRegenDelay = regenDelay > 0 ? regenDelay : 2.5;
            Player.ShieldRegenRate = regenRate;
            Player.Hp = live && !hpFull ? Math.Min(maxHp, Math.Max(1, maxHp * hpRatio)) : maxHp;
            Player.Shield = live && !shieldFull ? Math.Min(maxShield, maxShield * shieldRatio) : maxShield;

            _flight.SetEngineUpgradeLevel(Player, engineLevel);
            _flight.SetMaxSpeed(Player, speed);

            string sprite = custom
                ? DevShipSettings.GetShipSpriteResource(DevShipSettings.BaseShip)
                : profile.Sprite;
            Renderer.SetShipSprite(sprite);

            var world = Director.World;
            world.ResetPlayerWeaponOverrides();
            if (custom)
            {
                world.PlayerBarrels = DevShipSettings.Barrels;
                world.PlayerFireCooldownSeconds = DevShipSettings.FireCooldownSeconds;
                world.PlayerBaseBulletDamage = DevShipSettings.BulletDamage;
                world.PlayerBulletSpeed = -Math.Abs(DevShipSettings.BulletSpeed);
                world.PlayerBulletWidth = profile.BulletWidth;
                world.PlayerBulletHeight = profile.BulletHeight;
            }

            Director.Expedition.SetPlayerBaseline(maxHp, maxShield, speed, Player.ShieldRegenDelay, Player.ShieldRegenRate);
            int[] stacks = new int[RunBuffInventory.BuffTypeCount];
            if (active)
            {
                for (int i = 0; i < stacks.Length; i++) stacks[i] = DevShipSettings.GetBuffStacks(i);
            }
            Director.Expedition.ApplyCustomBuffStacks(stacks, Player, world);

            if (!live)
            {
                Player.Hp = Player.MaxHp;
                Player.Shield = Player.MaxShield;
            }

            ApplyDevCheatsToRuntime();
            if (active && markModified && (custom || HasAnyBuffStacks(stacks) || DebugSettings.GodMode || DebugSettings.OneShotMode))
            {
                MarkDevModified();
            }

            NotifyDevProperties();
            RequestInvalidateSurface?.Invoke();
        }

        private static bool HasAnyBuffStacks(int[] stacks)
        {
            if (stacks == null) return false;
            for (int i = 0; i < stacks.Length; i++)
            {
                if (stacks[i] > 0) return true;
            }
            return false;
        }

        // Бессмертие и ваншот-режим, а также снятие читов при выключении режима разработчика
        public void ApplyDevCheatsToRuntime()
        {
            bool active = IsDevSettingsActive;
            Player.IsGodMode = active && DebugSettings.GodMode;
            Director.World.PlayerCheatDamageMultiplier = active && DebugSettings.OneShotMode ? 10.0 : 1.0;
            MapController.RevealAllForDebug = active && DebugSettings.FreeMapTeleport;
            if (active && (DebugSettings.GodMode || DebugSettings.OneShotMode)) MarkDevModified();
            OnPropertyChanged(nameof(IsFreeMapTeleportActive));
            NotifySelectedNodeProperties();
            RequestInvalidateSurface?.Invoke();
        }

        public void NotifyDevProperties()
        {
            MapController.RevealAllForDebug = IsFreeMapTeleportActive;
            OnPropertyChanged(nameof(IsDevModifiedRun));
            OnPropertyChanged(nameof(IsDevRunBadgeVisible));
            OnPropertyChanged(nameof(ShowDevHudBadge));
            OnPropertyChanged(nameof(IsFreeMapTeleportActive));
            NotifySelectedNodeProperties();
        }

        // Мгновенные действия из паузы
        public void DebugRepairPlayer()
        {
            Player.Hp = Player.MaxHp;
            Player.Shield = Player.MaxShield;
            Player.ShieldsFried = false;
            Player.WeaponsFried = false;
            Player.TimeSinceLastHit = 999;
            ApplyDevCheatsToRuntime();
            MarkDevModified();
            NotifyDevProperties();
            RequestInvalidateSurface?.Invoke();
        }

        public bool DebugSkipWave()
        {
            if (!IsDevSettingsActive || !IsExpeditionActive || Director.Expedition.Phase != ExpeditionPhase.Combat) return false;
            Director.Expedition.DebugSkipCurrentWave(Director.World, Director.ArcadeDirector, Player);
            MarkDevModified();
            SyncScoreImmediate();
            NotifyExpeditionProperties();
            return true;
        }

        public bool DebugExitToSectorMap()
        {
            if (!IsDevSettingsActive || !IsExpeditionActive) return false;
            bool ok = Director.Expedition.DebugExitToSectorMap(Director.World);
            if (ok)
            {
                MarkDevModified();
                IsPaused = false;
                SyncScoreImmediate();
                NotifyExpeditionProperties();
            }
            return ok;
        }

        public bool DebugSummonBuffChoice()
        {
            if (!IsDevSettingsActive || !IsExpeditionActive || Director.Expedition.Phase != ExpeditionPhase.Combat) return false;
            bool ok = Director.Expedition.DebugGrantBuffChoice(Player, Director.World);
            if (ok)
            {
                MarkDevModified();
                IsPaused = false;
                NotifyExpeditionProperties();
            }
            return ok;
        }

        public void StartArrivalAnimation()
        {
            _flight.StartArrival(Player, Renderer);
            OnPropertyChanged(nameof(ShowOnScreenButtons));
        }

        public void StartGameLoop()
        {
            if (_disposed) return;
            _input.SubscribeKeyboard(_keyboard, OnKeyPauseDown);
            _loop.Start();
        }

        public void StopGameLoop()
        {
            _loop.Stop();
            _input.UnsubscribeKeyboard(_keyboard);
            _input.ResetKeyboardInput();
            _input.ResetOnScreenControls();
        }

        private void OnKeyPauseDown()
        {
            if (IsPaused)
            {
                OnResumePressed();
            }
            else if (ShowPauseButton)
            {
                OnPausePressed();
            }
        }

        public void StepSimulation(double dt) => StepFrame(dt);

        private void OnFrameTick(double dt)
        {
            StepFrame(dt);
            RequestInvalidateSurface?.Invoke();
        }

        private void StepFrame(double dt)
        {
            if (_disposed || IsPaused) return;

            if (IsCountingDown)
            {
                _countdownRemaining -= dt;
                if (_countdownRemaining <= 0)
                {
                    _countdownRemaining = 0;
                    IsCountingDown = false;
                }
                return;
            }

            if (IsGameOver || IsTutorialCompletedModal)
            {
                Renderer.Update(dt, null);
                return;
            }

            if (_showSectorToast)
            {
                _sectorToastTimer -= dt;
                if (_sectorToastTimer <= 0)
                {
                    _showSectorToast = false;
                    _showToastOnMap = false;
                    _sectorToastTimer = 0;
                    OnPropertyChanged(nameof(ShowSectorToast));
                }
            }

            if (!IsTutorial && Director.Expedition.IsActive)
            {
                var phase = Director.Expedition.Phase;
                if (phase == ExpeditionPhase.DepartureWarp)
                {
                    if (_flight.UpdateDeparture(dt, Player, Renderer))
                    {
                        Director.Expedition.CompleteDeparture();
                    }
                    Renderer.Update(dt, Player);
                    return;
                }

                if (phase == ExpeditionPhase.SectorMap || phase == ExpeditionPhase.WarpPulseToSector)
                {
                    if (_pendingStationShopNodeId > 0 && phase == ExpeditionPhase.SectorMap && !_isStationShopVisible)
                    {
                        _pendingStationShopTimer -= dt;
                        if (_pendingStationShopTimer <= 0)
                        {
                            OpenStationShopImmediate(_pendingStationShopNodeId);
                        }
                    }

                    if (_showMapFirstTimeHint && !IsPaused && !_isMapLegendVisible && !_isBuffListVisible && !_isStationShopVisible)
                    {
                        _mapFirstTimeHintTimer -= dt;
                        if (_mapFirstTimeHintTimer <= 0)
                        {
                            _showMapFirstTimeHint = false;
                            _mapFirstTimeHintTimer = 0;
                            OnPropertyChanged(nameof(ShowMapFirstTimeHint));
                        }
                    }

                    MapController.Update(dt, Director.Expedition.Map, GetSafeVirtualHeight(), out bool warpPulseFinished);
                    if (warpPulseFinished)
                    {
                        Director.Expedition.FinishJumpIntoSector(Director.World, Director.ArcadeDirector, Player);
                        SyncScoreImmediate();
                    }
                    Renderer.Update(dt, null);
                    return;
                }

                if (phase == ExpeditionPhase.BuffChoiceOverlay ||
                    phase == ExpeditionPhase.UnknownSignalOverlay ||
                    phase == ExpeditionPhase.BossExtractOverlay)
                {
                    Renderer.Update(dt, null);
                    return;
                }
            }

            int moveDir = _input.MoveDirection;
            bool fireHeld = _input.IsFireHeld;
            if (moveDir != 0 || fireHeld)
            {
                Director.NotifyTouchInput();
            }

            if (_flight.IsArriving)
            {
                if (_flight.UpdateArrival(dt, Player, Renderer))
                {
                    OnPropertyChanged(nameof(ShowOnScreenButtons));
                    if (_pendingTutorialCompletedModal)
                    {
                        _pendingTutorialCompletedModal = false;
                        _flight.ReleaseTouch();
                        IsTutorialCompletedModal = true;
                    }
                }
            }
            else if (Director.Stage == TutorialStage.Hyperjump)
            {
                float t = (float)Director.HyperjumpProgress;
                Renderer.SetArrivalEffects(1.8f, 1f + 11f * t, 1.8f * t);
            }
            else
            {
                _flight.UpdatePhysics(dt, Player, Renderer, moveDir);
            }

            if (_dialog.Update(dt, BalanceService.Current.Config.Timings.DialogCharsPerSecond))
            {
                OnPropertyChanged(nameof(DialogText));
            }

            bool touchingInControl = (_flight.IsTouching || fireHeld) && Director.Stage != TutorialStage.Hyperjump;
            bool wasHyperjumpOrCompleted = Director.Stage == TutorialStage.Hyperjump || Director.Stage == TutorialStage.Completed;
            if (!_pendingTutorialCompletedModal)
            {
                Director.Update(dt, Player, touchingInControl, _flight.IsArriving, _dialog.IsTyping);
            }
            bool isHyperjumpOrCompleted = Director.Stage == TutorialStage.Hyperjump || Director.Stage == TutorialStage.Completed;
            if (wasHyperjumpOrCompleted != isHyperjumpOrCompleted)
            {
                NotifyTopHudProperties();
            }

            if (!IsTutorial)
            {
                if (_scoreHud.Update(dt, Director.Score, CurrentCulture, out bool increased))
                {
                    OnPropertyChanged(nameof(ScoreText));
                }
                if (increased)
                {
                    RequestScorePulse?.Invoke();
                }
            }

            if (_dialog.IsVisible && !_dialog.IsTyping && Director.DialogVisibleTimer <= 0)
            {
                _dialog.Hide();
                NotifyDialogProperties();
            }

            Renderer.Update(dt, Player);
        }

        private void SyncScoreImmediate()
        {
            if (_scoreHud.SyncImmediate(Director.Score, CurrentCulture))
            {
                OnPropertyChanged(nameof(ScoreText));
            }
        }

        public void OnMapTouchPressed(float vx, float vy)
        {
            if (!IsMapInteractive) return;
            if (_showMapFirstTimeHint)
            {
                _showMapFirstTimeHint = false;
                _mapFirstTimeHintTimer = 0;
                OnPropertyChanged(nameof(ShowMapFirstTimeHint));
            }
            MapController.OnTouchPressed(vx, vy);
        }

        public void OnMapTouchMoved(float vx, float vy, float vh)
        {
            if (!IsMapInteractive) return;
            MapController.OnTouchMoved(vx, vy, Director.Expedition.Map, vh);
        }

        public void OnMapTouchReleased(float vx, float vy, float vw, float vh)
        {
            if (!IsMapInteractive) return;
            MapController.OnTouchReleased(vx, vy, Director.Expedition.Map, vw, vh);
            UpdateReturnToShipVisibility();
        }

        public void NotifyTouchPressed()
        {
            if (_flight.IsArriving || _flight.IsDeparting || _isPaused || _isCountingDown || _isGameOver ||
                IsMapScreenVisible || IsAnyExpeditionModalOpen ||
                Director.Stage == TutorialStage.Hyperjump)
            {
                return;
            }

            _flight.NotifyTouchPressed(Player);
            Director.NotifyTouchInput();
        }

        public void ResetMoveTarget() => _flight.ResetMoveTarget(Player);

        public void MovePlayerDelta(float dx, float dy, float canvasPixelWidth, float canvasPixelHeight)
        {
            if (_flight.IsArriving || _flight.IsDeparting || _isPaused || _isCountingDown || _isGameOver ||
                IsMapScreenVisible || IsAnyExpeditionModalOpen ||
                Director.Stage == TutorialStage.Hyperjump ||
                canvasPixelWidth <= 0 || canvasPixelHeight <= 0)
            {
                return;
            }

            _flight.ApplyTouchDelta(Player, dx, dy, canvasPixelWidth);
            Director.NotifyTouchInput();
        }

        public void Draw(SKCanvas canvas, int width, int height)
        {
            if (_disposed) return;

            int digit = 0;
            float progress = 0f;
            if (IsCountingDown && _countdownRemaining > 0)
            {
                digit = (int)Math.Ceiling(_countdownRemaining / CountdownStepDuration);
                if (digit > 3) digit = 3;
                if (digit < 1) digit = 1;

                double stepTop = digit * CountdownStepDuration;
                progress = (float)Math.Max(0, Math.Min(1, (stepTop - _countdownRemaining) / CountdownStepDuration));
            }

            Renderer.Draw(canvas, width, height, Player, Director, digit, progress, IsPaused, ShowOnScreenButtons, _input.OnScreenControls, MapController);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            StopGameLoop();
            _loc.PropertyChanged -= OnLocalizationChanged;
            Director.OnDialogChanged -= HandleDialogChanged;
            Director.OnTutorialCompleted -= HandleTutorialCompleted;
            Director.OnPlayerDestroyed -= HandlePlayerDestroyed;
            Director.World.OnLootCollected -= HandleLootCollected;
            Director.World.OnPlayerFired -= HandlePlayerFired;
            Director.World.OnEnemyHit -= HandleEnemyHit;
            Director.World.OnEnemyKilled -= HandleEnemyKilled;
            _wallet.Changed -= HandleWalletChanged;
            Director.Expedition.OnZoneThemeChanged -= HandleZoneThemeChanged;
            Director.Expedition.OnRequestStartDeparture -= HandleRequestStartDeparture;
            Director.Expedition.OnRequestWarpPulse -= HandleRequestWarpPulse;
            Director.Expedition.OnRequestStartArrival -= HandleRequestStartArrival;
            Director.Expedition.OnSectorCleared -= HandleSectorCleared;
            Director.Expedition.OnRunExtracted -= HandleRunExtracted;
            Director.Expedition.OnStateChanged -= HandleExpeditionStateChanged;
            Director.Expedition.OnRequestOpenStationShop -= HandleRequestOpenStationShop;
            Director.Expedition.OnUnknownSignalResolved -= HandleUnknownSignalResolved;
            MapController.SelectionChanged -= HandleMapSelectionChanged;
            MapController.ScrollChanged -= HandleMapScrollChanged;
            if (!IsTutorial)
            {
                _shopService?.DetachRunContext();
            }
            Renderer.Dispose();
        }

        private string GetSectorTypeTitle(SectorType type)
        {
            switch (type)
            {
                case SectorType.AsteroidBelt: return Loc("Sector_Type_AsteroidBelt", "Пояс астероидов");
                case SectorType.Elite: return Loc("Sector_Type_Elite", "Элитный сектор");
                case SectorType.Shop: return Loc("Sector_Type_Shop", "Магазин станции");
                case SectorType.Convoy: return Loc("Sector_Type_Convoy", "Охота за конвоем");
                case SectorType.UnknownSignal: return Loc("Sector_Type_UnknownSignal", "Неизвестный сигнал (?)");
                case SectorType.Boss: return Loc("Sector_Type_Boss", "Сектор-Босс");
                default: return Loc("Sector_Type_Patrol", "Патруль");
            }
        }

        private string GetSectorTypeDescription(SectorType type)
        {
            switch (type)
            {
                case SectorType.AsteroidBelt: return Loc("Sector_Type_AsteroidBelt_Desc", "Поток обломков с безопасным коридором и дозором.");
                case SectorType.Elite: return Loc("Sector_Type_Elite_Desc", "Командир строя с 1-й волны, плотные вылазки и усиленные враги.");
                case SectorType.Shop: return Loc("Sector_Type_Shop_Desc", "Орбитальный торговец: прокачка систем, редкие модули и ремонт корпуса за жетоны.");
                case SectorType.Convoy: return Loc("Sector_Type_Convoy_Desc", "Эскорт и бронированные грузовые корабли конвоя. Сбивайте грузовики до их ухода!");
                case SectorType.UnknownSignal: return Loc("Sector_Type_UnknownSignal_Desc", "Неопознанный сигнал в космосе: выбор из нескольких вариантов — награда, обмен или засада.");
                case SectorType.Boss: return Loc("Sector_Type_Boss_Desc", "Короткая разминка и 2-фазный Перехватчик Роя.");
                default: return Loc("Sector_Type_Patrol_Desc", "Передовой дозор Роя: Разведчики и Камикадзе.");
            }
        }

        private string GetSectorTypeReward(SectorType type)
        {
            switch (type)
            {
                case SectorType.AsteroidBelt: return Loc("Sector_Type_AsteroidBelt_Reward", "Очки ×1.2 • Ремонт корпуса +15%");
                case SectorType.Elite: return Loc("Sector_Type_Elite_Reward", "Очки ×1.5 • Выбор 1 из 3 усилений");
                case SectorType.Shop: return Loc("Sector_Type_Shop_Reward", "Торговля за жетоны • Заряд щита 100%");
                case SectorType.Convoy: return Loc("Sector_Type_Convoy_Reward", "Очки ×1.25 • Повышенный фарм жетонов");
                case SectorType.UnknownSignal: return Loc("Sector_Type_UnknownSignal_Reward", "Случайное событие (возможна засада)");
                case SectorType.Boss: return Loc("Sector_Type_Boss_Reward", "Крупный бонус • +250 жетонов • +30% корпуса • Усиление");
                default: return Loc("Sector_Type_Patrol_Reward", "Очки ×1.0 • +20% за чистый корпус");
            }
        }

        private static string GetSectorAccentHex(SectorType type)
        {
            switch (type)
            {
                case SectorType.AsteroidBelt: return "#F59E0B";
                case SectorType.Elite: return "#F85149";
                case SectorType.Shop: return "#2DD4BF";
                case SectorType.Convoy: return "#22C55E";
                case SectorType.UnknownSignal: return "#C084FC";
                case SectorType.Boss: return "#F5B700";
                default: return "#38BDF8";
            }
        }

        private string GetBossNodeTitle(int layer)
        {
            int layersPerZone = SectorMapGraph.LayersPerZone;
            if (layer <= layersPerZone) return Loc("Boss_NodeTitle_5", "Сектор-Босс • Страж рубежа");
            if (layer <= layersPerZone * 2) return Loc("Boss_NodeTitle_10", "Сектор-Босс • Разрушитель пояса");
            if (layer <= layersPerZone * 3) return Loc("Boss_NodeTitle_15", "Сектор-Босс • Штормовой флагман");
            return Loc("Boss_NodeTitle_20", "Сектор-Босс • Владыка Роя");
        }

        private string GetBossNodeDescription(int layer)
        {
            int layersPerZone = SectorMapGraph.LayersPerZone;
            if (layer <= layersPerZone) return Loc("Boss_NodeDesc_5", "1 разминочная волна, затем 2-фазный Перехватчик Роя: прицельные залпы и быстрая перегрузка.");
            if (layer <= layersPerZone * 2) return Loc("Boss_NodeDesc_10", "Усиленный флагман Пояса обломков с плотными веерными атаками и высокой прочностью.");
            if (layer <= layersPerZone * 3) return Loc("Boss_NodeDesc_15", "Штормовой перехватчик с ускоренными фазами огня и серией бортовых залпов.");
            return Loc("Boss_NodeDesc_20", "Главный флагман Цитадели Роя. Победа открывает эвакуацию или переход на Новый круг!");
        }

        private string GetUnknownSignalTitle(UnknownSignalKind kind)
        {
            switch (kind)
            {
                case UnknownSignalKind.DriftingCargo: return Loc("Signal_DriftingCargo_Title", "ДРЕЙФУЮЩИЙ КОНТЕЙНЕР");
                case UnknownSignalKind.DamagedRepairDrone: return Loc("Signal_RepairDrone_Title", "ПОВРЕЖДЁННЫЙ РЕМДРОН");
                case UnknownSignalKind.SmugglerBeacon: return Loc("Signal_Smuggler_Title", "МАЯК КОНТРАБАНДИСТА");
                case UnknownSignalKind.AncientResonator: return Loc("Signal_Resonator_Title", "ДРЕВНИЙ РЕЗОНАТОР");
                default: return Loc("Signal_Distress_Title", "СИГНАЛ БЕДСТВИЯ");
            }
        }

        private string GetUnknownSignalDescription(UnknownSignalKind kind)
        {
            switch (kind)
            {
                case UnknownSignalKind.DriftingCargo:
                    return Loc("Signal_DriftingCargo_Desc", "В обломках грузовой капсулы мерцают энергоячейки. Можно забрать наружный груз или рискнуть взломать силовой отсек.");
                case UnknownSignalKind.DamagedRepairDrone:
                    return Loc("Signal_RepairDrone_Desc", "Автономный ремонтный дрон Роя дрейфует с повреждённым ядром. Реактор ещё тёплый.");
                case UnknownSignalKind.SmugglerBeacon:
                    return Loc("Signal_Smuggler_Desc", "На зашифрованной частоте выходит теневой торговец — предлагает нелегальный модуль, но охраняет тайник.");
                case UnknownSignalKind.AncientResonator:
                    return Loc("Signal_Resonator_Desc", "Неизвестный кристаллический излучатель пульсирует в такт вашему щиту.");
                default:
                    return Loc("Signal_Distress_Desc", "Рация «Ареса-2» поймала прерывистый сигнал бедствия. Это может быть транспорт союзников или ловушка пиратов.");
            }
        }

        private string GetZoneTitle(SectorZoneTheme theme)
        {
            switch (theme)
            {
                case SectorZoneTheme.DebrisBelt: return Loc("Sector_Zone_DebrisBelt", "Пояс обломков");
                case SectorZoneTheme.IonStorm: return Loc("Sector_Zone_IonStorm", "Штормовая туманность");
                case SectorZoneTheme.SwarmCitadel: return Loc("Sector_Zone_SwarmCitadel", "Цитадель Роя");
                default: return Loc("Sector_Zone_Frontier", "Окраинный рубеж");
            }
        }

        private string GetModifierTitle(SectorEnvironmentModifier modifier)
        {
            switch (modifier)
            {
                case SectorEnvironmentModifier.DriftingDebris: return Loc("Sector_Mod_DriftingDebris_Name", "Дрейфующие обломки");
                case SectorEnvironmentModifier.IonHaze: return Loc("Sector_Mod_IonHaze_Name", "Ионная дымка");
                case SectorEnvironmentModifier.SolarStorm: return Loc("Sector_Mod_SolarStorm_Name", "Солнечный шторм");
                default: return string.Empty;
            }
        }

        private string GetModifierDescription(SectorEnvironmentModifier modifier)
        {
            switch (modifier)
            {
                case SectorEnvironmentModifier.DriftingDebris: return Loc("Sector_Mod_DriftingDebris_Desc", "Редкие астероиды пересекают бой (+15% к очкам)");
                case SectorEnvironmentModifier.IonHaze: return Loc("Sector_Mod_IonHaze_Desc", "Щит начинает заряжаться на 1 с позже (+25% к очкам)");
                case SectorEnvironmentModifier.SolarStorm: return Loc("Sector_Mod_SolarStorm_Desc", "Враги и ваши пушки на 15% быстрее (+20% к очкам)");
                default: return string.Empty;
            }
        }

        private string GetBuffName(RunBuffType type)
        {
            switch (type)
            {
                case RunBuffType.FireRate: return Loc("Buff_FireRate_Name", "Охлаждение стволов");
                case RunBuffType.WeaponDamage: return Loc("Buff_WeaponDamage_Name", "Усиление зарядов");
                case RunBuffType.ShieldCapacitor: return Loc("Buff_ShieldCapacitor_Name", "Конденсатор щита");
                case RunBuffType.ThrusterRegen: return Loc("Buff_ThrusterRegen_Name", "Форсажные сопла");
                case RunBuffType.HullPlating: return Loc("Buff_HullPlating_Name", "Титановая обшивка");
                default: return string.Empty;
            }
        }

        private string GetBuffDescription(RunBuffType type)
        {
            switch (type)
            {
                case RunBuffType.FireRate: return Loc("Buff_FireRate_Desc", "+12% к скорострельности на текущий вылет");
                case RunBuffType.WeaponDamage: return Loc("Buff_WeaponDamage_Desc", "+15% к урону каждого выстрела");
                case RunBuffType.ShieldCapacitor: return Loc("Buff_ShieldCapacitor_Desc", "+25 к макс. щиту и мгновенный заряд");
                case RunBuffType.ThrusterRegen: return Loc("Buff_ThrusterRegen_Desc", "+10% к скорости и быстрее регенерация щита");
                case RunBuffType.HullPlating: return Loc("Buff_HullPlating_Desc", "+25 к макс. корпусу и ремонт +25");
                default: return string.Empty;
            }
        }

        private static string GetBuffAccentHex(RunBuffType type)
        {
            switch (type)
            {
                case RunBuffType.FireRate: return "#38BDF8";
                case RunBuffType.WeaponDamage: return "#F85149";
                case RunBuffType.ShieldCapacitor: return "#60A5FA";
                case RunBuffType.ThrusterRegen: return "#F59E0B";
                case RunBuffType.HullPlating: return "#3FB950";
                default: return "#7DD3FC";
            }
        }
    }
}
