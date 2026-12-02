using System;
using System.Text.RegularExpressions;

namespace SpaceInvaders.Models
{
    // Канал получения обновлений из GitHub Releases
    public enum UpdateChannel
    {
        Stable = 0,
        Developer = 1
    }

    public enum UpdateCheckStatus
    {
        UpToDate = 0,
        UpdateAvailable = 1,
        Error = 2
    }

    // Разобранная версия релиза с целочисленным кодом для точного сравнения
    public sealed class AppReleaseVersion
    {
        private static readonly Regex SubReleaseRegex = new Regex(@"^v?0\.([1-9]\d*)0(\d+)$", RegexOptions.Compiled);
        private static readonly Regex MinorMilestoneRegex = new Regex(@"^v?0\.([1-9]\d*)$", RegexOptions.Compiled);
        private static readonly Regex MajorVersionRegex = new Regex(@"^v?([1-9]\d*)\.(\d+)(?:\.(\d+))?$", RegexOptions.Compiled);

        public string RawTag { get; }
        public string VersionName { get; }
        public int VersionCode { get; }
        public bool IsMilestone { get; }

        private AppReleaseVersion(string rawTag, string versionName, int versionCode, bool isMilestone)
        {
            RawTag = rawTag;
            VersionName = versionName;
            VersionCode = versionCode;
            IsMilestone = isMilestone;
        }

        // Разбирает теги вида v0.607, v0.6012, v0.7, v1.0 в единую шкалу VersionCode
        public static bool TryParse(string versionOrTag, out AppReleaseVersion result)
        {
            result = null;
            if (string.IsNullOrWhiteSpace(versionOrTag))
            {
                return false;
            }

            string trimmed = versionOrTag.Trim();
            string cleanName = trimmed.StartsWith("v", StringComparison.OrdinalIgnoreCase)
                ? trimmed.Substring(1)
                : trimmed;

            var subMatch = SubReleaseRegex.Match(trimmed);
            if (subMatch.Success &&
                int.TryParse(subMatch.Groups[1].Value, out int chat) &&
                int.TryParse(subMatch.Groups[2].Value, out int build))
            {
                result = new AppReleaseVersion(trimmed, cleanName, chat * 10000 + build, false);
                return true;
            }

            var milestoneMatch = MinorMilestoneRegex.Match(trimmed);
            if (milestoneMatch.Success &&
                int.TryParse(milestoneMatch.Groups[1].Value, out int milestoneChat))
            {
                result = new AppReleaseVersion(trimmed, cleanName, milestoneChat * 10000, true);
                return true;
            }

            var majorMatch = MajorVersionRegex.Match(trimmed);
            if (majorMatch.Success &&
                int.TryParse(majorMatch.Groups[1].Value, out int major) &&
                int.TryParse(majorMatch.Groups[2].Value, out int minor))
            {
                int patch = 0;
                if (majorMatch.Groups[3].Success && !int.TryParse(majorMatch.Groups[3].Value, out patch))
                {
                    return false;
                }

                int code = major * 1000000 + minor * 10000 + patch;
                result = new AppReleaseVersion(trimmed, cleanName, code, patch == 0);
                return true;
            }

            return false;
        }
    }

    // Информация о доступной для установки новой версии игры
    public sealed class AppUpdateInfo
    {
        public string TagName { get; set; }
        public string VersionName { get; set; }
        public int VersionCode { get; set; }
        public bool IsMilestone { get; set; }
        public string ReleaseTitle { get; set; }
        public string ReleaseNotes { get; set; }
        public string AssetFileName { get; set; }
        public string DownloadUrl { get; set; }
        public long ExpectedSizeBytes { get; set; }
    }

    // Итог проверки наличия обновлений
    public sealed class UpdateCheckResult
    {
        public UpdateCheckStatus Status { get; }
        public AppUpdateInfo UpdateInfo { get; }
        public string ErrorMessage { get; }

        private UpdateCheckResult(UpdateCheckStatus status, AppUpdateInfo updateInfo, string errorMessage)
        {
            Status = status;
            UpdateInfo = updateInfo;
            ErrorMessage = errorMessage;
        }

        public static UpdateCheckResult UpToDate() =>
            new UpdateCheckResult(UpdateCheckStatus.UpToDate, null, null);

        public static UpdateCheckResult Available(AppUpdateInfo info) =>
            new UpdateCheckResult(UpdateCheckStatus.UpdateAvailable, info, null);

        public static UpdateCheckResult Error(string message) =>
            new UpdateCheckResult(UpdateCheckStatus.Error, null, message);
    }

    // Прогресс скачивания APK-файла
    public readonly struct UpdateDownloadProgress
    {
        public long BytesReceived { get; }
        public long TotalBytes { get; }

        public double Fraction => TotalBytes > 0
            ? Math.Max(0.0, Math.Min(1.0, (double)BytesReceived / TotalBytes))
            : 0.0;

        public UpdateDownloadProgress(long bytesReceived, long totalBytes)
        {
            BytesReceived = bytesReceived;
            TotalBytes = totalBytes;
        }
    }
}
