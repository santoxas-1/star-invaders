using System;
using System.Threading;
using System.Threading.Tasks;
using SpaceInvaders.Models;

namespace SpaceInvaders.Services
{
    // Сервис проверки и загрузки обновлений игры из GitHub Releases
    public interface IUpdateService
    {
        string CurrentVersionName { get; }
        int CurrentVersionCode { get; }

        bool ShouldAutoCheckOnMenuAppear();
        void MarkAutoCheckAttempted();
        void CleanupOldDownloads();

        Task<UpdateCheckResult> CheckForUpdatesAsync(CancellationToken ct = default);

        Task<string> DownloadUpdateAsync(
            AppUpdateInfo update,
            IProgress<UpdateDownloadProgress> progress = null,
            CancellationToken ct = default);
    }
}
