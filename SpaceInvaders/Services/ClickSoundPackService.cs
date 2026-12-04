using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading.Tasks;
using SpaceInvaders.Models;
using Xamarin.Essentials;

namespace SpaceInvaders.Services
{
    // Каталог наборов звука нажатия: встроенный всегда, остальные читаются с GitHub
    // и скачиваются в кеш приложения. Новый APK для смены звука не нужен.
    public sealed class ClickSoundPackService
    {
        public const string ManifestUrl =
            "https://raw.githubusercontent.com/santoxas-1/star-invaders/master/sound-packs/manifest.json";

        public const string BaseUrl =
            "https://raw.githubusercontent.com/santoxas-1/star-invaders/master/sound-packs/";

        public static ClickSoundPackService Shared { get; } = new ClickSoundPackService();

        private readonly HttpClient _http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        private List<ClickSoundPack> _catalog;

        // Список для выбора: классический всегда первым, дальше — манифест с GitHub
        public async Task<IReadOnlyList<ClickSoundPack>> GetCatalogAsync(bool forceRefresh = false)
        {
            if (_catalog != null && !forceRefresh)
            {
                return _catalog;
            }

            var catalog = new List<ClickSoundPack> { ClickSoundPack.CreateClassic() };
            try
            {
                string json = await _http.GetStringAsync(ManifestUrl).ConfigureAwait(false);
                catalog.AddRange(ParseManifest(json));
            }
            catch (Exception)
            {
                // Без сети остаётся только встроенный набор: список не разваливается
            }

            _catalog = catalog;
            return _catalog;
        }

        // Разбор манифеста отделён от сети: так его можно проверять тестами
        public static IReadOnlyList<ClickSoundPack> ParseManifest(string json)
        {
            var result = new List<ClickSoundPack>();
            if (string.IsNullOrWhiteSpace(json))
            {
                return result;
            }

            try
            {
                var serializer = new DataContractJsonSerializer(typeof(ClickSoundManifest));
                using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                {
                    if (!(serializer.ReadObject(stream) is ClickSoundManifest manifest) || manifest.Packs == null)
                    {
                        return result;
                    }

                    foreach (ClickSoundPack pack in manifest.Packs)
                    {
                        if (pack == null || string.IsNullOrWhiteSpace(pack.Id) || string.IsNullOrWhiteSpace(pack.FileName))
                        {
                            continue;
                        }

                        // Встроенный набор не дублируем
                        if (pack.IsBuiltIn)
                        {
                            continue;
                        }

                        result.Add(pack);
                    }
                }
            }
            catch (Exception)
            {
                // Битая ссылка или невалидный JSON — наборов нет, но приложение работает
            }

            return result;
        }

        public string ResolveUrl(ClickSoundPack pack)
        {
            return BaseUrl + (pack?.FileName ?? string.Empty);
        }

        // Скачивает набор один раз и возвращает путь в кеше; размер защищает от обрезанного файла
        public async Task<string> EnsureFileAsync(ClickSoundPack pack)
        {
            if (pack == null || pack.IsBuiltIn)
            {
                return null;
            }

            string directory = Path.Combine(FileSystem.CacheDirectory, "click-packs");
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, pack.Id + ".wav");

            var info = new FileInfo(path);
            if (info.Exists && (pack.Bytes <= 0 || info.Length == pack.Bytes))
            {
                return path;
            }

            byte[] bytes = await _http.GetByteArrayAsync(ResolveUrl(pack)).ConfigureAwait(false);
            if (bytes == null || bytes.Length == 0)
            {
                throw new InvalidOperationException("Пустой набор звука.");
            }

            File.WriteAllBytes(path, bytes);
            return path;
        }

        // Сброс кеша каталога: нужен тестам и принудительному обновлению списка
        public void ResetCache()
        {
            _catalog = null;
        }

        [DataContract]
        internal sealed class ClickSoundManifest
        {
            [DataMember(Name = "packs")]
            public List<ClickSoundPack> Packs { get; set; }
        }
    }
}
