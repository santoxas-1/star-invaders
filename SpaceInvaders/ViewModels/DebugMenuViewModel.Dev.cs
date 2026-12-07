using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Input;
using SpaceInvaders.Models;
using SpaceInvaders.Services;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Вкладки «Корабль» и «Читы»: постоянные настройки, живое применение и быстрые действия из паузы
    public partial class DebugMenuViewModel
    {
        private bool _loadingDevSettings;
        private bool _applyScheduled;
        private string _quickActionStatus = string.Empty;
        private GameViewModel _game;

        public IList<DebugNumericRow> ShipNumericRows { get; private set; } = new List<DebugNumericRow>();

        public GameViewModel Game => _game;

        public bool IsCustomShipEnabled => DevShipSettings.IsCustomShipEnabled;

        public string ShipModeText => IsCustomShipEnabled
            ? Loc("Debug_ShipModeCustom", "Ручная настройка включена")
            : Loc("Debug_ShipModeStock", "Стандартный корабль");

        public string ShipBaseText => DevShipSettings.BaseShip == DevShipBase.Vanguard
            ? Loc("Debug_ShipVanguard", "Авангард")
            : Loc("Debug_ShipSwift", "Стриж-1");

        public bool IsSwiftBase => DevShipSettings.BaseShip == DevShipBase.Swift1;
        public bool IsVanguardBase => DevShipSettings.BaseShip == DevShipBase.Vanguard;

        public SettingsViewModel.PillVisual SwiftBasePill =>
            SettingsViewModel.PillVisual.Build(IsSwiftBase, _themeService);

        public SettingsViewModel.PillVisual VanguardBasePill =>
            SettingsViewModel.PillVisual.Build(IsVanguardBase, _themeService);

        public string FireCooldownText => string.Format(
            CultureInfo.InvariantCulture,
            Loc("Debug_ShipCooldownFormat", "Пауза между выстрелами: {0:0.00} с"),
            DevShipSettings.FireCooldownSeconds);

        public bool GodModeToggle
        {
            get => DebugSettings.GodMode;
            set
            {
                if (!DebugSettings.Enabled || DebugSettings.GodMode == value) return;
                DebugSettings.GodMode = value;
                OnPropertyChanged();
                ApplyRuntimeCheats();
            }
        }

        public bool OneShotModeToggle
        {
            get => DebugSettings.OneShotMode;
            set
            {
                if (!DebugSettings.Enabled || DebugSettings.OneShotMode == value) return;
                DebugSettings.OneShotMode = value;
                OnPropertyChanged();
                ApplyRuntimeCheats();
            }
        }

        public bool FreeMapTeleportToggle
        {
            get => DebugSettings.FreeMapTeleport;
            set
            {
                if (!DebugSettings.Enabled || DebugSettings.FreeMapTeleport == value) return;
                DebugSettings.FreeMapTeleport = value;
                OnPropertyChanged();
                ApplyRuntimeCheats();
                _game?.NotifyDevProperties();
            }
        }

        public bool ApplyTutorialToggle
        {
            get => DebugSettings.ApplyDevSettingsInTutorial;
            set
            {
                if (!DebugSettings.Enabled || DebugSettings.ApplyDevSettingsInTutorial == value) return;
                DebugSettings.ApplyDevSettingsInTutorial = value;
                OnPropertyChanged();
                _game?.ApplyDevShipSettings(live: true);
            }
        }

        public bool IsQuickActionsAvailable => _game != null;

        public string QuickActionsHint => _game == null
            ? Loc("Debug_QuickActionsMainMenu", "Быстрые действия доступны только из паузы в бою.")
            : Loc("Debug_QuickActionsPause", "Действия применяются сразу, без перезапуска боя.");

        public string QuickActionStatus
        {
            get => _quickActionStatus;
            private set
            {
                if (SetProperty(ref _quickActionStatus, value))
                {
                    OnPropertyChanged(nameof(HasQuickActionStatus));
                }
            }
        }

        public bool HasQuickActionStatus => !string.IsNullOrWhiteSpace(QuickActionStatus);

        public ICommand SelectBaseShipCommand { get; private set; }
        public ICommand ApplyShipPresetCommand { get; private set; }
        public ICommand SelectBarrelsCommand { get; private set; }
        public ICommand ResetShipCommand { get; private set; }
        public ICommand ResetAllDevCommand { get; private set; }
        public ICommand QuickRepairCommand { get; private set; }
        public ICommand QuickSkipWaveCommand { get; private set; }
        public ICommand QuickExitToMapCommand { get; private set; }
        public ICommand QuickBuffChoiceCommand { get; private set; }
        public ICommand OpenShopCommand { get; private set; }
        public ICommand AddShopTokensCommand { get; private set; }
        public ICommand ResetShopTestCommand { get; private set; }

        private string _shopStatusMessage = string.Empty;

        public string ShopPreviewTokensText => string.Format(
            Loc("Debug_ShopTokensFormat", "Кошелёк забега: {0} жетонов"),
            _shopPreview?.Tokens ?? 0);

        public string ShopPreviewHullShieldText => string.Format(
            Loc("Debug_ShopShipStatusFormat", "Состояние корабля: Корпус {0}/{1} • Щит {2}"),
            _shopPreview?.Hull ?? 0,
            _shopPreview?.MaxHull ?? 0,
            _shopPreview?.MaxShield ?? 0);

        public string ShopPreviewSoldText => string.Format(
            Loc("Debug_ShopSoldFormat", "Куплено на витрине: {0} / {1}"),
            _shopPreview?.SoldCount ?? 0,
            _shopPreview?.Offers?.Count ?? 5);

        public string ShopStatusMessage
        {
            get => _shopStatusMessage;
            private set
            {
                if (SetProperty(ref _shopStatusMessage, value))
                {
                    OnPropertyChanged(nameof(HasShopStatusMessage));
                }
            }
        }

        public bool HasShopStatusMessage => !string.IsNullOrWhiteSpace(ShopStatusMessage);

        // Панель закрывается после действия; true — возобновить бой с отсчётом
        public event Action<bool> RequestCloseDevPanel;

        private void InitializeDevSettings()
        {
            _loadingDevSettings = true;
            RebuildShipNumericRows();
            _loadingDevSettings = false;
            RefreshCheatProperties();
            CreateDevCommands();
        }

        private void CreateDevCommands()
        {
            SelectBaseShipCommand = new Command<string>(SelectBaseShip);
            ApplyShipPresetCommand = new Command<string>(ApplyShipPreset);
            SelectBarrelsCommand = new Command<string>(SelectBarrels);
            ResetShipCommand = new Command(ResetShip);
            ResetAllDevCommand = new Command(ResetAllDev);
            QuickRepairCommand = new Command(QuickRepair);
            QuickSkipWaveCommand = new Command(QuickSkipWave);
            QuickExitToMapCommand = new Command(QuickExitToMap);
            QuickBuffChoiceCommand = new Command(QuickBuffChoice);
            OpenShopCommand = new Command(OpenShopPreview);
            AddShopTokensCommand = new Command(AddShopTokens);
            ResetShopTestCommand = new Command(ResetShopTest);
        }

        // Вызывается из GamePage при открытии панели в бою
        public void AttachGameContext(GameViewModel game)
        {
            _game = game;
            if (game != null && game.Director.Expedition.IsActive)
            {
                var buffs = game.Director.Expedition.Buffs;
                for (int i = 0; i < RunBuffInventory.BuffTypeCount; i++)
                {
                    DevShipSettings.SetBuffStacks(i, buffs.GetStacks((RunBuffType)i));
                }
            }

            _loadingDevSettings = true;
            RefreshShipRowValues();
            _loadingDevSettings = false;
            OnPropertyChanged(nameof(IsQuickActionsAvailable));
            OnPropertyChanged(nameof(QuickActionsHint));
            QuickActionStatus = string.Empty;
        }

        public void DetachGameContext()
        {
            _game = null;
            OnPropertyChanged(nameof(IsQuickActionsAvailable));
            OnPropertyChanged(nameof(QuickActionsHint));
        }

        // Основная загрузка значений при открытии вкладки
        public void RefreshDevSettings()
        {
            _loadingDevSettings = true;
            RefreshShipRowValues();
            _loadingDevSettings = false;
            RefreshCheatProperties();
            NotifyShipVisuals();
            OnPropertyChanged(nameof(FireCooldownText));
        }

        private void RefreshCheatProperties()
        {
            OnPropertyChanged(nameof(GodModeToggle));
            OnPropertyChanged(nameof(OneShotModeToggle));
            OnPropertyChanged(nameof(FreeMapTeleportToggle));
            OnPropertyChanged(nameof(ApplyTutorialToggle));
            OnPropertyChanged(nameof(IsQuickActionsAvailable));
            OnPropertyChanged(nameof(QuickActionsHint));
        }

        private void RebuildShipNumericRows()
        {
            var rows = new List<DebugNumericRow>
            {
                Row("hp", Loc("Debug_ShipMaxHp", "Прочность корпуса"), DevShipSettings.MaxHp, 50, 1000, 10, "0", "HP"),
                Row("shield", Loc("Debug_ShipMaxShield", "Прочность щита"), DevShipSettings.MaxShield, 0, 1000, 5, "0", "HP"),
                Row("regen_delay", Loc("Debug_ShipRegenDelay", "Задержка регенерации щита"), DevShipSettings.ShieldRegenDelay, 0, 5, 0.25, "0.00", "с"),
                Row("regen_rate", Loc("Debug_ShipRegenRate", "Скорость регенерации щита"), DevShipSettings.ShieldRegenRate, 10, 200, 5, "0", "HP/с"),
                Row("engine", Loc("Debug_ShipEngine", "Уровень двигателей"), DevShipSettings.EngineLevel, 1, 5, 1, "0", null),
                Row("speed", Loc("Debug_ShipSpeed", "Скорость полёта"), DevShipSettings.Speed, 100, 500, 10, "0", null),
                Row("damage", Loc("Debug_ShipDamage", "Урон пули"), DevShipSettings.BulletDamage, 1, 200, 1, "0.##", null),
                Row("shots", Loc("Debug_ShipShotsPerSecond", "Скорострельность"), 1.0 / Math.Max(0.05, DevShipSettings.FireCooldownSeconds), 0.5, 20, 0.5, "0.#", "выстр/с"),
                Row("cooldown", Loc("Debug_ShipCooldown", "Пауза между выстрелами"), DevShipSettings.FireCooldownSeconds, 0.05, 2, 0.05, "0.00", "с"),
                Row("bullet_speed", Loc("Debug_ShipBulletSpeed", "Скорость пули"), DevShipSettings.BulletSpeed, 200, 1200, 20, "0", null)
            };

            string[] buffTitles =
            {
                Loc("Debug_BuffFireRate", "Усиление: скорострельность"),
                Loc("Debug_BuffDamage", "Усиление: урон"),
                Loc("Debug_BuffShield", "Усиление: щит"),
                Loc("Debug_BuffSpeed", "Усиление: двигатель"),
                Loc("Debug_BuffHull", "Усиление: корпус")
            };

            for (int i = 0; i < buffTitles.Length; i++)
            {
                int index = i;
                rows.Add(new DebugNumericRow(
                    "buff" + i,
                    buffTitles[i],
                    DevShipSettings.GetBuffStacks(i),
                    0,
                    3,
                    1,
                    value => OnShipNumericChanged("buff" + index, value),
                    "0",
                    Loc("Debug_BuffStacks", "ур.")));
            }

            ShipNumericRows = rows;
            OnPropertyChanged(nameof(ShipNumericRows));
        }

        private DebugNumericRow Row(string key, string title, double value, double min, double max, double step, string format, string unit)
        {
            return new DebugNumericRow(key, title, value, min, max, step, v => OnShipNumericChanged(key, v), format, unit);
        }

        private void OnShipNumericChanged(string key, double value)
        {
            if (_loadingDevSettings || !DebugSettings.Enabled) return;

            switch (key)
            {
                case "hp":
                    DevShipSettings.MaxHp = value;
                    break;
                case "shield":
                    DevShipSettings.MaxShield = value;
                    break;
                case "regen_delay":
                    DevShipSettings.ShieldRegenDelay = value;
                    break;
                case "regen_rate":
                    DevShipSettings.ShieldRegenRate = value;
                    break;
                case "engine":
                    DevShipSettings.EngineLevel = (int)Math.Round(value);
                    DevShipSettings.Speed = GameConfig.PlayerBaseSpeed * EngineMultiplier(DevShipSettings.EngineLevel);
                    break;
                case "speed":
                    DevShipSettings.Speed = value;
                    break;
                case "damage":
                    DevShipSettings.BulletDamage = value;
                    break;
                case "shots":
                    double cooldown = 1.0 / Math.Max(0.5, value);
                    DevShipSettings.FireCooldownSeconds = Math.Max(0.05, Math.Min(2, cooldown));
                    break;
                case "cooldown":
                    DevShipSettings.FireCooldownSeconds = Math.Max(0.05, Math.Min(2, value));
                    break;
                case "bullet_speed":
                    DevShipSettings.BulletSpeed = value;
                    break;
                default:
                    if (key.StartsWith("buff", StringComparison.Ordinal) &&
                        int.TryParse(key.Substring(4), out int buffIndex))
                    {
                        DevShipSettings.SetBuffStacks(buffIndex, (int)Math.Round(value));
                    }
                    break;
            }

            DevShipSettings.IsCustomShipEnabled = true;
            _loadingDevSettings = true;
            RefreshShipRowValues(key);
            _loadingDevSettings = false;
            OnPropertyChanged(nameof(IsCustomShipEnabled));
            OnPropertyChanged(nameof(ShipModeText));
            OnPropertyChanged(nameof(FireCooldownText));
            ScheduleLiveApply();
        }

        private void RefreshShipRowValues(string exceptKey = null)
        {
            if (ShipNumericRows == null) return;
            double shots = 1.0 / Math.Max(0.05, DevShipSettings.FireCooldownSeconds);
            foreach (var row in ShipNumericRows)
            {
                if (string.Equals(row.Key, exceptKey, StringComparison.Ordinal)) continue;
                double value;
                switch (row.Key)
                {
                    case "hp": value = DevShipSettings.MaxHp; break;
                    case "shield": value = DevShipSettings.MaxShield; break;
                    case "regen_delay": value = DevShipSettings.ShieldRegenDelay; break;
                    case "regen_rate": value = DevShipSettings.ShieldRegenRate; break;
                    case "engine": value = DevShipSettings.EngineLevel; break;
                    case "speed": value = DevShipSettings.Speed; break;
                    case "damage": value = DevShipSettings.BulletDamage; break;
                    case "shots": value = shots; break;
                    case "cooldown": value = DevShipSettings.FireCooldownSeconds; break;
                    case "bullet_speed": value = DevShipSettings.BulletSpeed; break;
                    default:
                        if (row.Key.StartsWith("buff", StringComparison.Ordinal) &&
                            int.TryParse(row.Key.Substring(4), out int buffIndex))
                        {
                            value = DevShipSettings.GetBuffStacks(buffIndex);
                        }
                        else
                        {
                            continue;
                        }
                        break;
                }
                row.SetValueSilent(value);
            }
        }

        // Применение «на лету» с коротким объединением событий ползунка
        private void ScheduleLiveApply()
        {
            if (_game == null || _applyScheduled) return;
            _applyScheduled = true;
            Device.StartTimer(TimeSpan.FromMilliseconds(60), () =>
            {
                _applyScheduled = false;
                _game?.ApplyDevShipSettings(live: true);
                return false;
            });
        }

        private void SelectBaseShip(string key)
        {
            if (!DebugSettings.Enabled) return;
            ApplyShipPreset(string.Equals(key, "vanguard", StringComparison.OrdinalIgnoreCase) ? "vanguard" : "swift");
        }

        private void SelectBarrels(string text)
        {
            if (!DebugSettings.Enabled || !int.TryParse(text, out int barrels)) return;
            DevShipSettings.Barrels = Math.Max(1, Math.Min(3, barrels));
            DevShipSettings.IsCustomShipEnabled = true;
            OnPropertyChanged(nameof(IsCustomShipEnabled));
            OnPropertyChanged(nameof(ShipModeText));
            ScheduleLiveApply();
        }

        // Пресеты быстро задают типовые сборки; «reset» возвращает стандартный «Стриж-1»
        private void ApplyShipPreset(string key)
        {
            if (!DebugSettings.Enabled) return;
            if (string.Equals(key, "reset", StringComparison.OrdinalIgnoreCase))
            {
                ResetShip();
                return;
            }

            _loadingDevSettings = true;
            switch ((key ?? string.Empty).ToLowerInvariant())
            {
                case "vanguard":
                    SetPreset(DevShipBase.Vanguard, 100, 100, 2.5, 30, 3, GameConfig.PlayerBaseSpeed, 2, 9.45, 0.1719, 460, 0);
                    break;
                case "max":
                    SetPreset(DevShipBase.Vanguard, 200, 125, 2.0, 60, 5, GameConfig.PlayerBaseSpeed * 1.45, 3, 20, 0.12, 700, 3);
                    break;
                default:
                    SetPreset(DevShipBase.Swift1, 100, 50, 2.5, 30, 1, GameConfig.PlayerBaseSpeed, 1, 9.45, 0.3125, 420, 0);
                    break;
            }
            _loadingDevSettings = false;
            RefreshShipRowValues();
            NotifyShipVisuals();
            ApplyLiveNow();
        }

        private void SetPreset(DevShipBase baseShip, double hp, double shield, double delay, double rate,
            int engine, double speed, int barrels, double damage, double cooldown, double bulletSpeed, int buffs)
        {
            DevShipSettings.BaseShip = baseShip;
            DevShipSettings.MaxHp = hp;
            DevShipSettings.MaxShield = shield;
            DevShipSettings.ShieldRegenDelay = delay;
            DevShipSettings.ShieldRegenRate = rate;
            DevShipSettings.EngineLevel = engine;
            DevShipSettings.Speed = speed;
            DevShipSettings.Barrels = barrels;
            DevShipSettings.BulletDamage = damage;
            DevShipSettings.FireCooldownSeconds = cooldown;
            DevShipSettings.BulletSpeed = bulletSpeed;
            for (int i = 0; i < RunBuffInventory.BuffTypeCount; i++) DevShipSettings.SetBuffStacks(i, buffs);
            DevShipSettings.IsCustomShipEnabled = true;
        }

        private void ResetShip()
        {
            if (!DebugSettings.Enabled) return;
            DevShipSettings.ResetShip();
            RefreshShipRowValues();
            RefreshCheatProperties();
            NotifyShipVisuals();
            ApplyLiveNow();
        }

        private void ResetAllDev()
        {
            if (!DebugSettings.Enabled) return;
            DevShipSettings.ResetAll();
            RefreshShipRowValues();
            RefreshCheatProperties();
            NotifyShipVisuals();
            _game?.ApplyDevCheatsToRuntime();
            ApplyLiveNow();
            QuickActionStatus = Loc("Debug_ResetDone", "Все настройки разработчика сброшены.");
        }

        private void ApplyLiveNow()
        {
            _game?.ApplyDevShipSettings(live: true);
        }

        private void ApplyRuntimeCheats()
        {
            _game?.ApplyDevCheatsToRuntime();
            _game?.NotifyDevProperties();
        }

        private void NotifyShipVisuals()
        {
            OnPropertyChanged(nameof(IsCustomShipEnabled));
            OnPropertyChanged(nameof(ShipModeText));
            OnPropertyChanged(nameof(ShipBaseText));
            OnPropertyChanged(nameof(IsSwiftBase));
            OnPropertyChanged(nameof(IsVanguardBase));
            OnPropertyChanged(nameof(SwiftBasePill));
            OnPropertyChanged(nameof(VanguardBasePill));
            OnPropertyChanged(nameof(FireCooldownText));
        }

        private void RefreshDevLocalization()
        {
            _loadingDevSettings = true;
            RebuildShipNumericRows();
            _loadingDevSettings = false;
            NotifyShipVisuals();
            RefreshCheatProperties();
        }

        private void QuickRepair()
        {
            if (_game == null || !DebugSettings.Enabled) return;
            _game.DebugRepairPlayer();
            QuickActionStatus = Loc("Debug_QuickRepaired", "Корпус и щит восстановлены на 100%.");
        }

        private void QuickSkipWave()
        {
            if (_game == null || !DebugSettings.Enabled) return;
            if (!_game.DebugSkipWave())
            {
                QuickActionStatus = Loc("Debug_QuickUnavailable", "Действие сейчас недоступно.");
                return;
            }
            RequestCloseDevPanel?.Invoke(true);
        }

        private void QuickExitToMap()
        {
            if (_game == null || !DebugSettings.Enabled) return;
            if (!_game.DebugExitToSectorMap())
            {
                QuickActionStatus = Loc("Debug_QuickUnavailable", "Действие сейчас недоступно.");
                return;
            }
            RequestCloseDevPanel?.Invoke(false);
        }

        private void QuickBuffChoice()
        {
            if (_game == null || !DebugSettings.Enabled) return;
            if (!_game.DebugSummonBuffChoice())
            {
                QuickActionStatus = Loc("Debug_QuickBuffFull", "Все усиления уже на максимуме.");
                return;
            }
            RequestCloseDevPanel?.Invoke(false);
        }

        private void OpenShopPreview()
        {
            if (!DebugSettings.Enabled) return;
            RestoreMusicAfterPreview();
            ShopStatusMessage = string.Empty;
            RequestOpenShop?.Invoke();
        }

        private void AddShopTokens()
        {
            if (!DebugSettings.Enabled || _shopPreview == null) return;
            _shopPreview.AddTokens(500);
            ShopStatusMessage = Loc("Debug_ShopTokensAdded", "+500 жетонов добавлено в кошелёк забега.");
        }

        private void ResetShopTest()
        {
            if (!DebugSettings.Enabled || _shopPreview == null) return;
            _shopPreview.ResetTestStand();
            ShopStatusMessage = Loc("Debug_ShopResetDone", "Витрина, баланс и стенд корабля сброшены.");
        }

        private void NotifyShopPreviewChanged()
        {
            OnPropertyChanged(nameof(ShopPreviewTokensText));
            OnPropertyChanged(nameof(ShopPreviewHullShieldText));
            OnPropertyChanged(nameof(ShopPreviewSoldText));
        }

        private static double EngineMultiplier(int level)
        {
            switch (level)
            {
                case 2: return 1.10;
                case 3: return 1.20;
                case 4: return 1.30;
                case 5: return 1.45;
                default: return 1.00;
            }
        }

    }
}
