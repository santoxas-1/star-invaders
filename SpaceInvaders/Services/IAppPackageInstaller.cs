using System;
using System.IO;
using SpaceInvaders.Models;

namespace SpaceInvaders.Services
{
    // Платформенный сервис чтения установленной версии, кэша и запуска установки APK
    public interface IAppPackageInstaller
    {
        string GetCurrentVersionName();
        int GetCurrentVersionCode();
        string GetUpdateCacheDirectory();
        void CleanupOldApks();
        bool CanRequestPackageInstalls();
        void OpenUnknownSourcesSettings();
        bool LaunchApkInstaller(string apkFilePath);
    }

    // Запасная реализация для не-Android среды и модульных тестов
    public sealed class DefaultAppPackageInstaller : IAppPackageInstaller
    {
        public string GetCurrentVersionName() => GameConfig.AppVersion;

        public int GetCurrentVersionCode()
        {
            return AppReleaseVersion.TryParse(GameConfig.AppVersion, out var parsed)
                ? parsed.VersionCode
                : 0;
        }

        public string GetUpdateCacheDirectory() =>
            Path.Combine(Path.GetTempPath(), "StarInvadersUpdates");

        public void CleanupOldApks()
        {
            try
            {
                string dir = GetUpdateCacheDirectory();
                if (!Directory.Exists(dir)) return;

                foreach (string file in Directory.GetFiles(dir, "*.apk"))
                {
                    File.Delete(file);
                }
                foreach (string file in Directory.GetFiles(dir, "*.part"))
                {
                    File.Delete(file);
                }
            }
            catch
            {
                // Очистка кэша не должна мешать запуску игры
            }
        }

        public bool CanRequestPackageInstalls() => true;

        public void OpenUnknownSourcesSettings()
        {
        }

        public bool LaunchApkInstaller(string apkFilePath) => false;
    }
}
