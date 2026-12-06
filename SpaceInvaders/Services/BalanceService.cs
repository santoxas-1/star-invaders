using System;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.Serialization.Json;
using SpaceInvaders.Models;

namespace SpaceInvaders.Services
{
    public interface IBalanceService
    {
        GameBalanceConfig Config { get; }
        void Reload();
    }

    // Загрузчик единого игрового баланса из EmbeddedResource (Resources/Balance/*.json)
    public class BalanceService : IBalanceService
    {
        private static readonly Lazy<BalanceService> LazyInstance = new Lazy<BalanceService>(() => new BalanceService());
        public static BalanceService Current => LazyInstance.Value;

        private readonly Assembly _assembly = typeof(BalanceService).GetTypeInfo().Assembly;

        public GameBalanceConfig Config { get; private set; }

        public BalanceService()
        {
            Reload();
        }

        public void Reload()
        {
            Config = new GameBalanceConfig
            {
                Timings = LoadJson<TimingsBalance>("SpaceInvaders.Resources.Balance.timings.json") ?? new TimingsBalance(),
                ShipsAndWeapons = LoadJson<ShipsAndWeaponsBalance>("SpaceInvaders.Resources.Balance.ships_and_weapons.json") ?? new ShipsAndWeaponsBalance(),
                Enemies = LoadJson<EnemiesAndBossesBalance>("SpaceInvaders.Resources.Balance.enemies_and_bosses.json") ?? new EnemiesAndBossesBalance(),
                Waves = LoadJson<WavesAndDropsBalance>("SpaceInvaders.Resources.Balance.waves_and_drops.json") ?? new WavesAndDropsBalance(),
                Economy = LoadJson<EconomyBalance>("SpaceInvaders.Resources.Balance.economy_and_upgrades.json") ?? new EconomyBalance()
            };
        }

        private T LoadJson<T>(string resourceName) where T : class
        {
            try
            {
                using (var stream = _assembly.GetManifestResourceStream(resourceName))
                {
                    if (stream == null) return null;
                    var serializer = new DataContractJsonSerializer(typeof(T));
                    return serializer.ReadObject(stream) as T;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка чтения баланса {resourceName}: {ex.Message}");
                return null;
            }
        }
    }
}
