using System;
using System.IO;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using AndroidX.Core.Content;
using SpaceInvaders.Models;
using SpaceInvaders.Services;

namespace SpaceInvaders.Droid.Services
{
    // Android-реализация проверки версии, очистки кэша и запуска установщика APK через FileProvider
    public sealed class AndroidAppPackageInstaller : IAppPackageInstaller
    {
        public string GetCurrentVersionName()
        {
            try
            {
                var info = GetCurrentPackageInfo();
                if (!string.IsNullOrWhiteSpace(info?.VersionName))
                {
                    return info.VersionName;
                }
            }
            catch
            {
                // Возвращаемся к константе GameConfig
            }

            return GameConfig.AppVersion;
        }

        public int GetCurrentVersionCode()
        {
            try
            {
                var info = GetCurrentPackageInfo();
                if (info != null)
                {
                    if (Build.VERSION.SdkInt >= BuildVersionCodes.P)
                    {
                        return (int)info.LongVersionCode;
                    }
#pragma warning disable CS0618
                    return info.VersionCode;
#pragma warning restore CS0618
                }
            }
            catch
            {
                // Возвращаемся к разбору GameConfig.AppVersion
            }

            return AppReleaseVersion.TryParse(GameConfig.AppVersion, out var parsed)
                ? parsed.VersionCode
                : 0;
        }

        private static PackageInfo GetCurrentPackageInfo()
        {
            var context = Application.Context;
            if (Build.VERSION.SdkInt >= BuildVersionCodes.Tiramisu)
            {
                return context.PackageManager.GetPackageInfo(
                    context.PackageName,
                    PackageManager.PackageInfoFlags.Of(0));
            }

#pragma warning disable CS0618
            return context.PackageManager.GetPackageInfo(context.PackageName, 0);
#pragma warning restore CS0618
        }

        public string GetUpdateCacheDirectory()
        {
            string cacheRoot = Application.Context.CacheDir?.AbsolutePath ?? Path.GetTempPath();
            return Path.Combine(cacheRoot, "updates");
        }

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
                // Очистка кэша не должна мешать работе приложения
            }
        }

        public bool CanRequestPackageInstalls()
        {
            if (Build.VERSION.SdkInt < BuildVersionCodes.O)
            {
                return true;
            }

            try
            {
                return Application.Context.PackageManager.CanRequestPackageInstalls();
            }
            catch
            {
                return false;
            }
        }

        public void OpenUnknownSourcesSettings()
        {
            var context = Application.Context;
            var packageUri = Android.Net.Uri.Parse($"package:{context.PackageName}");

            try
            {
                if (Build.VERSION.SdkInt >= BuildVersionCodes.O)
                {
                    var intent = new Intent(Android.Provider.Settings.ActionManageUnknownAppSources, packageUri);
                    intent.AddFlags(ActivityFlags.NewTask);
                    context.StartActivity(intent);
                    return;
                }
            }
            catch
            {
                // На некоторых прошивках переходим к общим настройкам приложения
            }

            try
            {
                var fallback = new Intent(Android.Provider.Settings.ActionApplicationDetailsSettings, packageUri);
                fallback.AddFlags(ActivityFlags.NewTask);
                context.StartActivity(fallback);
            }
            catch
            {
                // Игнорируем, если системный экран настроек недоступен
            }
        }

        public bool LaunchApkInstaller(string apkFilePath)
        {
            if (string.IsNullOrWhiteSpace(apkFilePath) || !File.Exists(apkFilePath))
            {
                return false;
            }

            try
            {
                var context = Application.Context;
                var file = new Java.IO.File(apkFilePath);
                var uri = FileProvider.GetUriForFile(context, $"{context.PackageName}.fileprovider", file);

                var intent = new Intent(Intent.ActionView);
                intent.SetDataAndType(uri, "application/vnd.android.package-archive");
                intent.AddFlags(ActivityFlags.NewTask | ActivityFlags.GrantReadUriPermission);
                context.StartActivity(intent);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
