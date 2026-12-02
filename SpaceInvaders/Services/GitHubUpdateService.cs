using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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

        private static readonly TimeSpan CheckTimeout = TimeSpan.FromSeconds(5);
        private static readonly TimeSpan DownloadTimeout = TimeSpan.FromMinutes(5);
        private static readonly Regex MarkdownHeadingRegex = new Regex(@"^\s{0,3}#{1,6}\s*", RegexOptions.Multiline | RegexOptions.Compiled);
        private static readonly Regex MarkdownBoldRegex = new Regex(@"\*\*(.*?)\*\*|`(.*?)`", RegexOptions.Compiled);

        private readonly IAppPackageInstaller _installer;
        private readonly HttpClient _httpClient;
        private readonly Func<UpdateChannel> _channelProvider;
        private readonly Func<int> _revisionProvider;
        private readonly string _releasesEndpoint;

        private bool _autoCheckDoneInSession;
        private int _lastCheckedRevision = -1;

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
            string releasesEndpoint = DefaultReleasesEndpoint)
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
            try
            {
                using (var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct))
                {
                    timeoutCts.CancelAfter(CheckTimeout);

                    using (var response = await _httpClient.GetAsync(_releasesEndpoint, timeoutCts.Token).ConfigureAwait(false))
                    {
                        if (!response.IsSuccessStatusCode)
                        {
                            return UpdateCheckResult.Error($"HTTP {(int)response.StatusCode}");
                        }

                        string json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                        var releases = ParseReleasesJson(json);
                        var channel = _channelProvider();
                        var best = SelectBestRelease(releases, CurrentVersionCode, channel);

                        return best != null
                            ? UpdateCheckResult.Available(best)
                            : UpdateCheckResult.UpToDate();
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
    }
}
