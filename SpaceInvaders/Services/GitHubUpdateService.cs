using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using SpaceInvaders.Models;

namespace SpaceInvaders.Services
{
    // Клиент проверки и загрузки обновлений APK через GitHub Releases API
    public sealed class GitHubUpdateService : IUpdateService
    {
        public const string DefaultReleasesEndpoint =
            "https://api.github.com/repos/santoxas-1/star-invaders/releases?per_page=30";

        private const string ReleasesCacheFileName = "releases_cache.json";
        private static readonly TimeSpan CheckTimeout = TimeSpan.FromSeconds(5);
        private static readonly TimeSpan DownloadTimeout = TimeSpan.FromMinutes(5);
        private static readonly TimeSpan DefaultCooldown = TimeSpan.FromSeconds(30);
        private static readonly Regex MarkdownHeadingRegex = new Regex(@"^\s{0,3}#{1,6}\s*", RegexOptions.Multiline | RegexOptions.Compiled);
        private static readonly Regex MarkdownBoldRegex = new Regex(@"\*\*(.*?)\*\*|`(.*?)`", RegexOptions.Compiled);

        private readonly IAppPackageInstaller _installer;
        private readonly HttpClient _httpClient;
        private readonly Func<UpdateChannel> _channelProvider;
        private readonly Func<int> _revisionProvider;
        private readonly Func<DateTime> _utcNowProvider;
        private readonly TimeSpan _cooldown;
        private readonly string _releasesEndpoint;

        private bool _autoCheckDoneInSession;
        private int _lastCheckedRevision = -1;
        private DateTime _lastSuccessUtc = DateTime.MinValue;
        private int _lastSuccessRevision = -1;
        private List<GitHubReleaseDto> _lastSuccessReleases;

        public string CurrentVersionName => _installer.GetCurrentVersionName();
        public int CurrentVersionCode => _installer.GetCurrentVersionCode();

        public GitHubUpdateService(IAppPackageInstaller installer)
            : this(installer, null, () => DebugSettings.EffectiveUpdateChannel, () => DebugSettings.ChannelRevision, DefaultReleasesEndpoint)
        {
        }

        public GitHubUpdateService(
            IAppPackageInstaller installer,
            HttpMessageHandler messageHandler,
            Func<UpdateChannel> channelProvider = null,
            Func<int> revisionProvider = null,
            string releasesEndpoint = DefaultReleasesEndpoint,
            Func<DateTime> utcNowProvider = null,
            TimeSpan? cooldown = null)
        {
            _installer = installer ?? new DefaultAppPackageInstaller();
            _httpClient = messageHandler != null ? new HttpClient(messageHandler) : new HttpClient();
            _httpClient.Timeout = DownloadTimeout;
            if (!_httpClient.DefaultRequestHeaders.UserAgent.Any())
            {
                _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd($"StarInvaders/{GameConfig.AppVersion}");
            }
            if (!_httpClient.DefaultRequestHeaders.Accept.Any())
            {
                _httpClient.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            }

            _channelProvider = channelProvider ?? (() => DebugSettings.EffectiveUpdateChannel);
            _revisionProvider = revisionProvider ?? (() => DebugSettings.ChannelRevision);
            _utcNowProvider = utcNowProvider ?? (() => DateTime.UtcNow);
            _cooldown = cooldown ?? DefaultCooldown;
            _releasesEndpoint = string.IsNullOrWhiteSpace(releasesEndpoint)
                ? DefaultReleasesEndpoint
                : releasesEndpoint;
        }

        public bool ShouldAutoCheckOnMenuAppear()
        {
            int rev = _revisionProvider();
            return !_autoCheckDoneInSession || _lastCheckedRevision != rev;
        }

        public void MarkAutoCheckAttempted()
        {
            _autoCheckDoneInSession = true;
            _lastCheckedRevision = _revisionProvider();
        }

        public void CleanupOldDownloads()
        {
            _installer.CleanupOldApks();
        }

        public async Task<UpdateCheckResult> CheckForUpdatesAsync(CancellationToken ct = default)
        {
            int revision = _revisionProvider();
            DateTime now = _utcNowProvider();

            if (_lastSuccessReleases != null &&
                _lastSuccessRevision == revision &&
                _cooldown > TimeSpan.Zero &&
                (now - _lastSuccessUtc) < _cooldown)
            {
                return BuildCheckResult(_lastSuccessReleases);
            }

            try
            {
                List<GitHubReleaseDto> cachedReleases = null;
                string cachedETag = null;
                TryLoadValidCache(out cachedETag, out cachedReleases);

                using (var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct))
                using (var request = new HttpRequestMessage(HttpMethod.Get, _releasesEndpoint))
                {
                    timeoutCts.CancelAfter(CheckTimeout);

                    if (!string.IsNullOrWhiteSpace(cachedETag) && cachedReleases != null)
                    {
                        request.Headers.TryAddWithoutValidation("If-None-Match", cachedETag);
                    }

                    using (var response = await _httpClient.SendAsync(request, timeoutCts.Token).ConfigureAwait(false))
                    {
                        if (response.StatusCode == HttpStatusCode.NotModified && cachedReleases != null)
                        {
                            RecordSuccess(cachedReleases, revision);
                            return BuildCheckResult(cachedReleases);
                        }

                        if (!response.IsSuccessStatusCode)
                        {
                            return UpdateCheckResult.Error($"HTTP {(int)response.StatusCode}");
                        }

                        string json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                        var releases = ParseReleasesJson(json);
                        string etag = ExtractETag(response);
                        if (!string.IsNullOrWhiteSpace(etag))
                        {
                            TrySaveDiskCache(etag, json);
                        }

                        RecordSuccess(releases, revision);
                        return BuildCheckResult(releases);
                    }
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return UpdateCheckResult.Error("Cancelled");
            }
            catch (Exception ex)
            {
                return UpdateCheckResult.Error(ex.Message);
            }
        }

        private void RecordSuccess(List<GitHubReleaseDto> releases, int revision)
        {
            _lastSuccessReleases = releases;
            _lastSuccessRevision = revision;
            _lastSuccessUtc = _utcNowProvider();
        }

        private UpdateCheckResult BuildCheckResult(IReadOnlyList<GitHubReleaseDto> releases)
        {
            var best = SelectBestRelease(releases, CurrentVersionCode, _channelProvider());
            return best != null
                ? UpdateCheckResult.Available(best)
                : UpdateCheckResult.UpToDate();
        }

        private string GetCacheFilePath() =>
            Path.Combine(_installer.GetUpdateCacheDirectory(), ReleasesCacheFileName);

        private void TryLoadValidCache(out string etag, out List<GitHubReleaseDto> releases)
        {
            etag = null;
            releases = null;

            try
            {
                string path = GetCacheFilePath();
                if (!File.Exists(path)) return;

                var serializer = new DataContractJsonSerializer(typeof(ReleasesCacheEntry));
                using (var stream = File.OpenRead(path))
                {
                    if (!(serializer.ReadObject(stream) is ReleasesCacheEntry entry)) return;
                    if (string.IsNullOrWhiteSpace(entry.ETag) || string.IsNullOrWhiteSpace(entry.ReleasesJson)) return;

                    var parsed = ParseReleasesJson(entry.ReleasesJson);
                    etag = entry.ETag;
                    releases = parsed;
                }
            }
            catch
            {
                etag = null;
                releases = null;
            }
        }

        private void TrySaveDiskCache(string etag, string releasesJson)
        {
            try
            {
                string dir = _installer.GetUpdateCacheDirectory();
                Directory.CreateDirectory(dir);
                string path = GetCacheFilePath();
                var entry = new ReleasesCacheEntry
                {
                    ETag = etag,
                    ReleasesJson = releasesJson
                };

                var serializer = new DataContractJsonSerializer(typeof(ReleasesCacheEntry));
                using (var stream = new MemoryStream())
                {
                    serializer.WriteObject(stream, entry);
                    File.WriteAllBytes(path, stream.ToArray());
                }
            }
            catch
            {
                // Ошибка записи кэша не должна мешать проверке обновлений
            }
        }

        private static string ExtractETag(HttpResponseMessage response)
        {
            if (response.Headers.ETag != null)
            {
                return response.Headers.ETag.ToString();
            }

            if (response.Headers.TryGetValues("ETag", out var values))
            {
                return values.FirstOrDefault();
            }

            return null;
        }

        public async Task<string> DownloadUpdateAsync(
            AppUpdateInfo update,
            IProgress<UpdateDownloadProgress> progress = null,
            CancellationToken ct = default)
        {
            if (update == null || string.IsNullOrWhiteSpace(update.DownloadUrl))
            {
                throw new InvalidOperationException("Ссылка на скачивание APK отсутствует.");
            }

            _installer.CleanupOldApks();

            string cacheDir = _installer.GetUpdateCacheDirectory();
            Directory.CreateDirectory(cacheDir);

            string safeName = SanitizeFileName(
                string.IsNullOrWhiteSpace(update.AssetFileName)
                    ? $"SpaceInvaders_{update.VersionName}.apk"
                    : update.AssetFileName);

            string finalPath = Path.Combine(cacheDir, safeName);
            string tempPath = finalPath + ".part";

            if (File.Exists(finalPath)) File.Delete(finalPath);
            if (File.Exists(tempPath)) File.Delete(tempPath);

            try
            {
                using (var response = await _httpClient.GetAsync(update.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false))
                {
                    response.EnsureSuccessStatusCode();

                    long totalBytes = response.Content.Headers.ContentLength ?? update.ExpectedSizeBytes;
                    if (totalBytes <= 0)
                    {
                        totalBytes = update.ExpectedSizeBytes;
                    }

                    long received = 0;
                    var buffer = new byte[16 * 1024];

                    using (var input = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                    using (var output = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None, buffer.Length, true))
                    {
                        progress?.Report(new UpdateDownloadProgress(0, totalBytes));

                        int read;
                        while ((read = await input.ReadAsync(buffer, 0, buffer.Length, ct).ConfigureAwait(false)) > 0)
                        {
                            await output.WriteAsync(buffer, 0, read, ct).ConfigureAwait(false);
                            received += read;
                            progress?.Report(new UpdateDownloadProgress(received, totalBytes));
                        }
                    }

                    if (received <= 0)
                    {
                        throw new IOException("Загруженный файл обновления пуст.");
                    }

                    if (update.ExpectedSizeBytes > 0 && received != update.ExpectedSizeBytes)
                    {
                        throw new IOException($"Размер загруженного файла ({received}) не совпадает с ожидаемым ({update.ExpectedSizeBytes}).");
                    }
                }

                File.Move(tempPath, finalPath);
                return finalPath;
            }
            catch
            {
                try
                {
                    if (File.Exists(tempPath)) File.Delete(tempPath);
                    if (File.Exists(finalPath)) File.Delete(finalPath);
                }
                catch
                {
                    // Игнорируем ошибки очистки временных файлов
                }
                throw;
            }
        }

        // Разбирает массив релизов GitHub API
        public static List<GitHubReleaseDto> ParseReleasesJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return new List<GitHubReleaseDto>();
            }

            var serializer = new DataContractJsonSerializer(typeof(List<GitHubReleaseDto>));
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                return serializer.ReadObject(stream) as List<GitHubReleaseDto> ?? new List<GitHubReleaseDto>();
            }
        }

        // Выбирает самый свежий подходящий релиз для канала и текущей версии
        public static AppUpdateInfo SelectBestRelease(
            IReadOnlyList<GitHubReleaseDto> releases,
            int currentVersionCode,
            UpdateChannel channel)
        {
            if (releases == null || releases.Count == 0)
            {
                return null;
            }

            AppUpdateInfo best = null;

            foreach (var release in releases)
            {
                if (release == null || release.Draft || release.Prerelease)
                {
                    continue;
                }

                if (!AppReleaseVersion.TryParse(release.TagName, out var parsed))
                {
                    continue;
                }

                if (channel == UpdateChannel.Stable && !parsed.IsMilestone)
                {
                    continue;
                }

                if (parsed.VersionCode <= currentVersionCode)
                {
                    continue;
                }

                var apkAsset = FindApkAsset(release.Assets);
                if (apkAsset == null)
                {
                    continue;
                }

                if (best == null || parsed.VersionCode > best.VersionCode)
                {
                    best = new AppUpdateInfo
                    {
                        TagName = release.TagName,
                        VersionName = parsed.VersionName,
                        VersionCode = parsed.VersionCode,
                        IsMilestone = parsed.IsMilestone,
                        ReleaseTitle = string.IsNullOrWhiteSpace(release.Name) ? release.TagName : release.Name.Trim(),
                        ReleaseNotes = CleanReleaseNotes(release.Body),
                        AssetFileName = apkAsset.Name,
                        DownloadUrl = apkAsset.BrowserDownloadUrl,
                        ExpectedSizeBytes = apkAsset.Size
                    };
                }
            }

            return best;
        }

        public static string CleanReleaseNotes(string body)
        {
            if (string.IsNullOrWhiteSpace(body))
            {
                return string.Empty;
            }

            string normalized = body.Replace("\r\n", "\n").Replace('\r', '\n');
            int separatorIndex = normalized.IndexOf("\n---", StringComparison.Ordinal);
            if (separatorIndex > 0)
            {
                normalized = normalized.Substring(0, separatorIndex);
            }

            normalized = MarkdownHeadingRegex.Replace(normalized, string.Empty);
            normalized = MarkdownBoldRegex.Replace(normalized, "$1$2");

            var lines = normalized
                .Split('\n')
                .Select(l => l.Trim())
                .Where(l => !string.IsNullOrEmpty(l));

            return string.Join("\n", lines);
        }

        private static GitHubAssetDto FindApkAsset(List<GitHubAssetDto> assets)
        {
            if (assets == null || assets.Count == 0)
            {
                return null;
            }

            return assets.FirstOrDefault(a =>
                       a != null &&
                       !string.IsNullOrWhiteSpace(a.Name) &&
                       a.Name.EndsWith(".apk", StringComparison.OrdinalIgnoreCase) &&
                       a.Name.StartsWith("SpaceInvaders_", StringComparison.OrdinalIgnoreCase) &&
                       !string.IsNullOrWhiteSpace(a.BrowserDownloadUrl))
                   ?? assets.FirstOrDefault(a =>
                       a != null &&
                       !string.IsNullOrWhiteSpace(a.Name) &&
                       a.Name.EndsWith(".apk", StringComparison.OrdinalIgnoreCase) &&
                       !string.IsNullOrWhiteSpace(a.BrowserDownloadUrl));
        }

        private static string SanitizeFileName(string name)
        {
            var invalid = Path.GetInvalidFileNameChars();
            var chars = name.Select(c => invalid.Contains(c) ? '_' : c).ToArray();
            return new string(chars);
        }

        [DataContract]
        public sealed class GitHubReleaseDto
        {
            [DataMember(Name = "tag_name")]
            public string TagName { get; set; }

            [DataMember(Name = "name")]
            public string Name { get; set; }

            [DataMember(Name = "body")]
            public string Body { get; set; }

            [DataMember(Name = "draft")]
            public bool Draft { get; set; }

            [DataMember(Name = "prerelease")]
            public bool Prerelease { get; set; }

            [DataMember(Name = "assets")]
            public List<GitHubAssetDto> Assets { get; set; }
        }

        [DataContract]
        public sealed class GitHubAssetDto
        {
            [DataMember(Name = "name")]
            public string Name { get; set; }

            [DataMember(Name = "browser_download_url")]
            public string BrowserDownloadUrl { get; set; }

            [DataMember(Name = "size")]
            public long Size { get; set; }
        }

        [DataContract]
        private sealed class ReleasesCacheEntry
        {
            [DataMember(Name = "etag")]
            public string ETag { get; set; }

            [DataMember(Name = "json")]
            public string ReleasesJson { get; set; }
        }
    }
}
