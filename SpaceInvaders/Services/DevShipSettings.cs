using System;
using Xamarin.Essentials;

namespace SpaceInvaders.Services
{
    // Базовый корабль, от которого считается ручная настройка в меню разработчика
    public enum DevShipBase
    {
        Swift1 = 0,
        Vanguard = 1
    }

    // Постоянные настройки корабля и читов: переживают перезапуск, но работают только при DebugSettings.Enabled
    public static class DevShipSettings
    {
        private const string CustomEnabledKey = "debug.ship.custom";
        private const string BaseShipKey = "debug.ship.base";
        private const string MaxHpKey = "debug.ship.max_hp";
        private const string MaxShieldKey = "debug.ship.max_shield";
        private const string RegenDelayKey = "debug.ship.regen_delay";
        private const string RegenRateKey = "debug.ship.regen_rate";
        private const string EngineLevelKey = "debug.ship.engine_level";
        private const string SpeedKey = "debug.ship.speed";
        private const string BarrelsKey = "debug.ship.barrels";
        private const string DamageKey = "debug.ship.damage";
        private const string FireCooldownKey = "debug.ship.fire_cooldown";
        private const string BulletSpeedKey = "debug.ship.bullet_speed";
        private const string BuffPrefix = "debug.ship.buff.";

        private static DevShipBase _fallbackBase = DevShipBase.Swift1;
        private static bool _fallbackCustom;
        private static double _fallbackMaxHp;
        private static double _fallbackMaxShield;
        private static double _fallbackRegenDelay;
        private static double _fallbackRegenRate;
        private static int _fallbackEngineLevel;
        private static double _fallbackSpeed;
        private static int _fallbackBarrels;
        private static double _fallbackDamage;
        private static double _fallbackFireCooldown;
        private static double _fallbackBulletSpeed;
        private static readonly int[] FallbackBuffs = new int[5];

        public const double DefaultMaxHp = 100;
        public const double DefaultMaxShield = 50;
        public const double DefaultRegenDelay = 2.5;
        public const double DefaultRegenRate = 30;
        public const int DefaultEngineLevel = 1;
        public const double DefaultSpeed = 195;
        public const int DefaultBarrels = 1;
        public const double DefaultDamage = 9.45;
        public const double DefaultFireCooldown = 0.3125;
        public const double DefaultBulletSpeed = 420;

        static DevShipSettings()
        {
            ResetFallback();
        }

        public static DevShipBase BaseShip
        {
            get => ReadEnum(BaseShipKey, _fallbackBase);
            set
            {
                _fallbackBase = value;
                Write(BaseShipKey, (int)value);
            }
        }

        public static bool IsCustomShipEnabled
        {
            get => ReadBool(CustomEnabledKey, _fallbackCustom);
            set
            {
                _fallbackCustom = value;
                Write(CustomEnabledKey, value);
            }
        }

        public static double MaxHp
        {
            get => ReadDouble(MaxHpKey, _fallbackMaxHp, DefaultMaxHp);
            set { _fallbackMaxHp = value; Write(MaxHpKey, value); }
        }

        public static double MaxShield
        {
            get
            {
                // Щит можно полностью убрать (0), поэтому не подменяем ноль значением по умолчанию
                try { return Preferences.Get(MaxShieldKey, _fallbackMaxShield); }
                catch { return _fallbackMaxShield; }
            }
            set { _fallbackMaxShield = Math.Max(0, value); Write(MaxShieldKey, Math.Max(0, value)); }
        }

        public static double ShieldRegenDelay
        {
            get => ReadDouble(RegenDelayKey, _fallbackRegenDelay, DefaultRegenDelay);
            set { _fallbackRegenDelay = value; Write(RegenDelayKey, value); }
        }

        public static double ShieldRegenRate
        {
            get => ReadDouble(RegenRateKey, _fallbackRegenRate, DefaultRegenRate);
            set { _fallbackRegenRate = value; Write(RegenRateKey, value); }
        }

        public static int EngineLevel
        {
            get => Math.Max(1, Math.Min(5, ReadInt(EngineLevelKey, _fallbackEngineLevel, DefaultEngineLevel)));
            set
            {
                int clamped = Math.Max(1, Math.Min(5, value));
                _fallbackEngineLevel = clamped;
                Write(EngineLevelKey, clamped);
            }
        }

        public static double Speed
        {
            get => ReadDouble(SpeedKey, _fallbackSpeed, DefaultSpeed);
            set { _fallbackSpeed = value; Write(SpeedKey, value); }
        }

        public static int Barrels
        {
            get => Math.Max(1, Math.Min(3, ReadInt(BarrelsKey, _fallbackBarrels, DefaultBarrels)));
            set
            {
                int clamped = Math.Max(1, Math.Min(3, value));
                _fallbackBarrels = clamped;
                Write(BarrelsKey, clamped);
            }
        }

        public static double BulletDamage
        {
            get => ReadDouble(DamageKey, _fallbackDamage, DefaultDamage);
            set { _fallbackDamage = value; Write(DamageKey, value); }
        }

        public static double FireCooldownSeconds
        {
            get => ReadDouble(FireCooldownKey, _fallbackFireCooldown, DefaultFireCooldown);
            set { _fallbackFireCooldown = value; Write(FireCooldownKey, value); }
        }

        public static double BulletSpeed
        {
            get => ReadDouble(BulletSpeedKey, _fallbackBulletSpeed, DefaultBulletSpeed);
            set { _fallbackBulletSpeed = value; Write(BulletSpeedKey, value); }
        }

        // Стеки пяти усилений экспедиции для ручной настройки
        public static int GetBuffStacks(int index)
        {
            if (index < 0 || index >= FallbackBuffs.Length) return 0;
            return Math.Max(0, Math.Min(3, ReadInt(BuffPrefix + index, FallbackBuffs[index], 0)));
        }

        public static void SetBuffStacks(int index, int stacks)
        {
            if (index < 0 || index >= FallbackBuffs.Length) return;
            int clamped = Math.Max(0, Math.Min(3, stacks));
            FallbackBuffs[index] = clamped;
            Write(BuffPrefix + index, clamped);
        }

        // Сбрасываем настройки корабля к стандартному «Стрижу-1», не трогая читы
        public static void ResetShip()
        {
            IsCustomShipEnabled = false;
            BaseShip = DevShipBase.Swift1;
            MaxHp = DefaultMaxHp;
            MaxShield = DefaultMaxShield;
            ShieldRegenDelay = DefaultRegenDelay;
            ShieldRegenRate = DefaultRegenRate;
            EngineLevel = DefaultEngineLevel;
            Speed = DefaultSpeed;
            Barrels = DefaultBarrels;
            BulletDamage = DefaultDamage;
            FireCooldownSeconds = DefaultFireCooldown;
            BulletSpeed = DefaultBulletSpeed;
            for (int i = 0; i < 5; i++) SetBuffStacks(i, 0);
        }

        // Полный сброс: корабль, усиления и все читы
        public static void ResetAll()
        {
            ResetShip();
            DebugSettings.ResetCheats();
        }

        public static void ResetFallback()
        {
            _fallbackBase = DevShipBase.Swift1;
            _fallbackCustom = false;
            _fallbackMaxHp = DefaultMaxHp;
            _fallbackMaxShield = DefaultMaxShield;
            _fallbackRegenDelay = DefaultRegenDelay;
            _fallbackRegenRate = DefaultRegenRate;
            _fallbackEngineLevel = DefaultEngineLevel;
            _fallbackSpeed = DefaultSpeed;
            _fallbackBarrels = DefaultBarrels;
            _fallbackDamage = DefaultDamage;
            _fallbackFireCooldown = DefaultFireCooldown;
            _fallbackBulletSpeed = DefaultBulletSpeed;
            for (int i = 0; i < FallbackBuffs.Length; i++) FallbackBuffs[i] = 0;
        }

        // Полное имя встроенного ресурса: сокращённое имя SpriteCache не находит и корабль исчезает
        public static string GetShipSpriteResource(DevShipBase baseShip)
        {
            var ships = BalanceService.Current.Config.ShipsAndWeapons;
            return baseShip == DevShipBase.Vanguard ? ships.Vanguard.Sprite : ships.Swift1.Sprite;
        }

        private static bool ReadBool(string key, bool fallback)
        {
            try { return Preferences.Get(key, fallback); }
            catch { return fallback; }
        }

        private static int ReadInt(string key, int fallback, int defaultValue)
        {
            try { return Preferences.Get(key, fallback == 0 ? defaultValue : fallback); }
            catch { return fallback == 0 ? defaultValue : fallback; }
        }

        private static double ReadDouble(string key, double fallback, double defaultValue)
        {
            double value = fallback <= 0 ? defaultValue : fallback;
            try { value = Preferences.Get(key, value); }
            catch { /* тестовое окружение без Preferences */ }
            return value <= 0 && defaultValue > 0 ? defaultValue : value;
        }

        private static DevShipBase ReadEnum(string key, DevShipBase fallback)
        {
            int raw = fallback == DevShipBase.Swift1 ? 0 : 1;
            try { raw = Preferences.Get(key, raw); }
            catch { /* тестовое окружение без Preferences */ }
            return raw == 1 ? DevShipBase.Vanguard : DevShipBase.Swift1;
        }

        private static void Write(string key, bool value)
        {
            try { Preferences.Set(key, value); }
            catch { /* тестовое окружение без Preferences */ }
        }

        private static void Write(string key, int value)
        {
            try { Preferences.Set(key, value); }
            catch { /* тестовое окружение без Preferences */ }
        }

        private static void Write(string key, double value)
        {
            try { Preferences.Set(key, value); }
            catch { /* тестовое окружение без Preferences */ }
        }
    }
}
