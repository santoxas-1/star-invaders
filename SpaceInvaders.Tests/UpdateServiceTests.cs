using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SpaceInvaders.Models;
using SpaceInvaders.Services;
using SpaceInvaders.ViewModels;

namespace SpaceInvaders.Tests
{
    [TestClass]
    public class UpdateServiceTests
    {
        private sealed class FakeHttpMessageHandler : HttpMessageHandler
        {
            private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

            public FakeHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
            {
                _responder = responder;
            }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return Task.FromResult(_responder(request));
            }
        }

        private sealed class FakePackageInstaller : IAppPackageInstaller
        {
            public string VersionName { get; set; } = "0.607";
            public int VersionCode { get; set; } = 60007;
            public string CacheDir { get; set; } = Path.Combine(Path.GetTempPath(), "StarInvadersUpdateTests_" + Guid.NewGuid().ToString("N"));
            public bool CanInstall { get; set; } = true;
            public string LastLaunchedApk { get; private set; }
            public int CleanupCalls { get; private set; }

            public string GetCurrentVersionName() => VersionName;
            public int GetCurrentVersionCode() => VersionCode;
            public string GetUpdateCacheDirectory() => CacheDir;
            public void CleanupOldApks()
            {
                CleanupCalls++;
                if (!Directory.Exists(CacheDir)) return;
                foreach (string f in Directory.GetFiles(CacheDir, "*.apk"))
                {
                    File.Delete(f);
                }
                foreach (string f in Directory.GetFiles(CacheDir, "*.part"))
                {
                    File.Delete(f);
                }
            }
            public bool CanRequestPackageInstalls() => CanInstall;
            public void OpenUnknownSourcesSettings() { }
            public bool LaunchApkInstaller(string apkFilePath)
            {
                LastLaunchedApk = apkFilePath;
                return true;
            }
        }

        private const string SampleReleasesJson = @"[
          {
            ""tag_name"": ""v0.608"",
            ""name"": ""Star Invaders v0.608"",
            ""body"": ""## Что изменилось\n\n- Добавлено автообновление\n\n---\n*Сборка 0.608 (arm64-v8a)*"",
            ""draft"": false,
            ""prerelease"": false,
            ""assets"": [
              { ""name"": ""SpaceInvaders_0.608.apk"", ""browser_download_url"": ""https://example.test/0.608.apk"", ""size"": 16 }
            ]
          },
          {
            ""tag_name"": ""v0.6012"",
            ""name"": ""Star Invaders v0.6012"",
            ""body"": ""- Исправление баланса"",
            ""draft"": false,
            ""prerelease"": false,
            ""assets"": [
              { ""name"": ""SpaceInvaders_0.6012.apk"", ""browser_download_url"": ""https://example.test/0.6012.apk"", ""size"": 16 }
            ]
          },
          {
            ""tag_name"": ""v0.6"",
            ""name"": ""Star Invaders v0.6"",
            ""body"": ""Обучение и босс"",
            ""draft"": false,
            ""prerelease"": false,
            ""assets"": [
              { ""name"": ""SpaceInvaders_0.601.apk"", ""browser_download_url"": ""https://example.test/0.6.apk"", ""size"": 16 }
            ]
          }
        ]";

        [TestMethod]
        public void AppReleaseVersion_ParsesMilestonesAndSubReleasesCorrectly()
        {
            Assert.IsTrue(AppReleaseVersion.TryParse("v0.607", out var v607));
            Assert.AreEqual(60007, v607.VersionCode);
            Assert.IsFalse(v607.IsMilestone);

            Assert.IsTrue(AppReleaseVersion.TryParse("v0.6012", out var v6012));
            Assert.AreEqual(60012, v6012.VersionCode);
            Assert.IsFalse(v6012.IsMilestone);
            Assert.IsTrue(v6012.VersionCode > v607.VersionCode);

            Assert.IsTrue(AppReleaseVersion.TryParse("v0.6", out var v06));
            Assert.AreEqual(60000, v06.VersionCode);
            Assert.IsTrue(v06.IsMilestone);

            Assert.IsTrue(AppReleaseVersion.TryParse("v0.7", out var v07));
            Assert.AreEqual(70000, v07.VersionCode);
            Assert.IsTrue(v07.IsMilestone);
            Assert.IsTrue(v07.VersionCode > v6012.VersionCode);

            Assert.IsTrue(AppReleaseVersion.TryParse("v0.10", out var v010));
            Assert.AreEqual(100000, v010.VersionCode);
            Assert.IsTrue(v010.IsMilestone);

            Assert.IsTrue(AppReleaseVersion.TryParse("v1.0", out var v10));
            Assert.AreEqual(1000000, v10.VersionCode);
            Assert.IsTrue(v10.IsMilestone);
        }

        [TestMethod]
        public async Task CheckForUpdates_StableChannel_IgnoresSubReleasesAndOlderMilestones()
        {
            var installer = new FakePackageInstaller { VersionName = "0.607", VersionCode = 60007 };
            var handler = new FakeHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(SampleReleasesJson, Encoding.UTF8, "application/json")
            });

            var service = new GitHubUpdateService(installer, handler, () => UpdateChannel.Stable, () => 0);
            var result = await service.CheckForUpdatesAsync();

            Assert.AreEqual(UpdateCheckStatus.UpToDate, result.Status);
            Assert.IsNull(result.UpdateInfo);
        }

        [TestMethod]
        public async Task CheckForUpdates_StableChannel_PicksMilestoneV07()
        {
            string jsonWithV07 = @"[
              {
                ""tag_name"": ""v0.608"",
                ""name"": ""Star Invaders v0.608"",
                ""body"": ""Subrelease"",
                ""draft"": false,
                ""prerelease"": false,
                ""assets"": [{ ""name"": ""SpaceInvaders_0.608.apk"", ""browser_download_url"": ""https://example.test/0.608.apk"", ""size"": 10 }]
              },
              {
                ""tag_name"": ""v0.7"",
                ""name"": ""Star Invaders v0.7 — Ангар"",
                ""body"": ""## Что нового\n\n- Ангар и прокачка"",
                ""draft"": false,
                ""prerelease"": false,
                ""assets"": [{ ""name"": ""SpaceInvaders_0.7.apk"", ""browser_download_url"": ""https://example.test/0.7.apk"", ""size"": 10 }]
              }
            ]";

            var installer = new FakePackageInstaller { VersionName = "0.607", VersionCode = 60007 };
            var handler = new FakeHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(jsonWithV07, Encoding.UTF8, "application/json")
            });

            var service = new GitHubUpdateService(installer, handler, () => UpdateChannel.Stable, () => 0);
            var result = await service.CheckForUpdatesAsync();

            Assert.AreEqual(UpdateCheckStatus.UpdateAvailable, result.Status);
            Assert.IsNotNull(result.UpdateInfo);
            Assert.AreEqual("0.7", result.UpdateInfo.VersionName);
            Assert.IsTrue(result.UpdateInfo.IsMilestone);
            Assert.IsTrue(result.UpdateInfo.ReleaseNotes.Contains("Ангар и прокачка"));
        }

        [TestMethod]
        public async Task CheckForUpdates_DeveloperChannel_PicksHighestSubRelease()
        {
            var installer = new FakePackageInstaller { VersionName = "0.607", VersionCode = 60007 };
            var handler = new FakeHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(SampleReleasesJson, Encoding.UTF8, "application/json")
            });

            var service = new GitHubUpdateService(installer, handler, () => UpdateChannel.Developer, () => 0);
            var result = await service.CheckForUpdatesAsync();

            Assert.AreEqual(UpdateCheckStatus.UpdateAvailable, result.Status);
            Assert.AreEqual("0.6012", result.UpdateInfo.VersionName);
            Assert.AreEqual(60012, result.UpdateInfo.VersionCode);
        }

        [TestMethod]
        public async Task CheckForUpdates_HttpError_ReturnsErrorResultWithoutThrowing()
        {
            var installer = new FakePackageInstaller();
            var handler = new FakeHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));

            var service = new GitHubUpdateService(installer, handler, () => UpdateChannel.Stable, () => 0);
            var result = await service.CheckForUpdatesAsync();

            Assert.AreEqual(UpdateCheckStatus.Error, result.Status);
            Assert.IsNull(result.UpdateInfo);
        }

        [TestMethod]
        public async Task DownloadUpdateAsync_DownloadsValidApkAndCleansTempFiles()
        {
            var installer = new FakePackageInstaller();
            byte[] payload = Encoding.UTF8.GetBytes("PK_TEST_APK_DATA");
            var handler = new FakeHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(payload)
            });

            try
            {
                var service = new GitHubUpdateService(installer, handler, () => UpdateChannel.Developer, () => 0);
                var update = new AppUpdateInfo
                {
                    TagName = "v0.608",
                    VersionName = "0.608",
                    VersionCode = 60008,
                    AssetFileName = "SpaceInvaders_0.608.apk",
                    DownloadUrl = "https://example.test/0.608.apk",
                    ExpectedSizeBytes = payload.Length
                };

                string path = await service.DownloadUpdateAsync(update);

                Assert.IsTrue(File.Exists(path));
                CollectionAssert.AreEqual(payload, File.ReadAllBytes(path));
                Assert.IsTrue(installer.CleanupCalls >= 1);
            }
            finally
            {
                if (Directory.Exists(installer.CacheDir))
                {
                    Directory.Delete(installer.CacheDir, true);
                }
            }
        }

        [TestMethod]
        public void DebugSettings_EffectiveChannel_AlwaysStableWhenDebugDisabled()
        {
            bool prevEnabled = DebugSettings.Enabled;
            var prevChannel = DebugSettings.UpdateChannel;
            try
            {
                DebugSettings.Enabled = false;
                DebugSettings.UpdateChannel = UpdateChannel.Developer;
                Assert.AreEqual(UpdateChannel.Stable, DebugSettings.EffectiveUpdateChannel);

                DebugSettings.Enabled = true;
                Assert.AreEqual(UpdateChannel.Developer, DebugSettings.EffectiveUpdateChannel);
            }
            finally
            {
                DebugSettings.UpdateChannel = prevChannel;
                DebugSettings.Enabled = prevEnabled;
            }
        }

        [TestMethod]
        public void GameDraftSerializer_OldSchemaVersion_ReturnsFalseSafely()
        {
            var legacyDraft = new GameDraft
            {
                Id = 1,
                SchemaVersion = GameDraft.CurrentSchemaVersion + 99,
                PayloadJson = "{invalid}"
            };

            bool ok = GameDraftSerializer.TryDeserialize(legacyDraft, out var payload);
            Assert.IsFalse(ok);
            Assert.IsNull(payload);
        }

        [TestMethod]
        public async Task CheckForUpdates_Cooldown_SkipsHttpWithin30sAndResetsOnChannelChange()
        {
            var installer = new FakePackageInstaller { VersionName = "0.607", VersionCode = 60007 };
            int httpCalls = 0;
            var channel = UpdateChannel.Developer;
            int revision = 1;
            DateTime now = new DateTime(2026, 12, 2, 10, 0, 0, DateTimeKind.Utc);

            var handler = new FakeHttpMessageHandler(_ =>
            {
                httpCalls++;
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(SampleReleasesJson, Encoding.UTF8, "application/json")
                };
            });

            try
            {
                var service = new GitHubUpdateService(
                    installer,
                    handler,
                    () => channel,
                    () => revision,
                    GitHubUpdateService.DefaultReleasesEndpoint,
                    () => now,
                    TimeSpan.FromSeconds(30));

                var first = await service.CheckForUpdatesAsync();
                Assert.AreEqual(UpdateCheckStatus.UpdateAvailable, first.Status);
                Assert.AreEqual(1, httpCalls);

                // Через 10 секунд повторный клик берёт результат из кэша без HTTP-запроса
                now = now.AddSeconds(10);
                var second = await service.CheckForUpdatesAsync();
                Assert.AreEqual(UpdateCheckStatus.UpdateAvailable, second.Status);
                Assert.AreEqual("0.6012", second.UpdateInfo.VersionName);
                Assert.AreEqual(1, httpCalls);

                // Смена канала сразу сбрасывает кулдаун
                channel = UpdateChannel.Stable;
                revision = 2;
                var third = await service.CheckForUpdatesAsync();
                Assert.AreEqual(UpdateCheckStatus.UpToDate, third.Status);
                Assert.AreEqual(2, httpCalls);

                // После истечения 30 секунд выполняется новый запрос
                now = now.AddSeconds(31);
                var fourth = await service.CheckForUpdatesAsync();
                Assert.AreEqual(UpdateCheckStatus.UpToDate, fourth.Status);
                Assert.AreEqual(3, httpCalls);
            }
            finally
            {
                if (Directory.Exists(installer.CacheDir)) Directory.Delete(installer.CacheDir, true);
            }
        }

        [TestMethod]
        public async Task CheckForUpdates_Error_IsNotCachedByCooldown()
        {
            var installer = new FakePackageInstaller();
            int httpCalls = 0;
            DateTime now = new DateTime(2026, 12, 2, 10, 0, 0, DateTimeKind.Utc);

            var handler = new FakeHttpMessageHandler(_ =>
            {
                httpCalls++;
                if (httpCalls == 1)
                {
                    return new HttpResponseMessage(HttpStatusCode.Forbidden);
                }

                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(SampleReleasesJson, Encoding.UTF8, "application/json")
                };
            });

            try
            {
                var service = new GitHubUpdateService(
                    installer,
                    handler,
                    () => UpdateChannel.Developer,
                    () => 0,
                    GitHubUpdateService.DefaultReleasesEndpoint,
                    () => now,
                    TimeSpan.FromSeconds(30));

                var err = await service.CheckForUpdatesAsync();
                Assert.AreEqual(UpdateCheckStatus.Error, err.Status);
                Assert.AreEqual(1, httpCalls);

                // Повтор сразу же (через 1 секунду) после ошибки должен идти в сеть, а не в кэш
                now = now.AddSeconds(1);
                var ok = await service.CheckForUpdatesAsync();
                Assert.AreEqual(UpdateCheckStatus.UpdateAvailable, ok.Status);
                Assert.AreEqual(2, httpCalls);
            }
            finally
            {
                if (Directory.Exists(installer.CacheDir)) Directory.Delete(installer.CacheDir, true);
            }
        }

        [TestMethod]
        public async Task CheckForUpdates_ETag304_PersistsAcrossRestartsAndPreservedOnApkCleanup()
        {
            var installer = new FakePackageInstaller { VersionName = "0.607", VersionCode = 60007 };
            string seenIfNoneMatch = null;
            int callIndex = 0;

            var handler = new FakeHttpMessageHandler(req =>
            {
                callIndex++;
                if (req.Headers.TryGetValues("If-None-Match", out var vals))
                {
                    seenIfNoneMatch = string.Join(",", vals);
                }

                if (callIndex == 1)
                {
                    var resp = new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent(SampleReleasesJson, Encoding.UTF8, "application/json")
                    };
                    resp.Headers.TryAddWithoutValidation("ETag", "W/\"etag-v06012\"");
                    return resp;
                }

                return new HttpResponseMessage(HttpStatusCode.NotModified);
            });

            try
            {
                // Первый запуск игры: получаем 200 OK и сохраняем ETag на диск
                var firstSession = new GitHubUpdateService(installer, handler, () => UpdateChannel.Developer, () => 0);
                var firstResult = await firstSession.CheckForUpdatesAsync();
                Assert.AreEqual(UpdateCheckStatus.UpdateAvailable, firstResult.Status);
                Assert.IsNull(seenIfNoneMatch);

                // Очистка старых APK при старте не должна удалять кэш ETag
                Directory.CreateDirectory(installer.CacheDir);
                File.WriteAllText(Path.Combine(installer.CacheDir, "old.apk"), "apk");
                firstSession.CleanupOldDownloads();
                Assert.IsFalse(File.Exists(Path.Combine(installer.CacheDir, "old.apk")));

                // Новый экземпляр (имитация перезапуска игры): отправляет If-None-Match и получает 304
                var restartedSession = new GitHubUpdateService(installer, handler, () => UpdateChannel.Developer, () => 0);
                var secondResult = await restartedSession.CheckForUpdatesAsync();
                Assert.AreEqual("W/\"etag-v06012\"", seenIfNoneMatch);
                Assert.AreEqual(UpdateCheckStatus.UpdateAvailable, secondResult.Status);
                Assert.AreEqual("0.6012", secondResult.UpdateInfo.VersionName);
            }
            finally
            {
                if (Directory.Exists(installer.CacheDir)) Directory.Delete(installer.CacheDir, true);
            }
        }

        [TestMethod]
        public async Task CheckForUpdates_CorruptedDiskCache_IgnoresCacheAndFetchesFresh()
        {
            var installer = new FakePackageInstaller { VersionName = "0.607", VersionCode = 60007 };
            Directory.CreateDirectory(installer.CacheDir);
            File.WriteAllText(Path.Combine(installer.CacheDir, "releases_cache.json"), "{broken-json");

            string seenIfNoneMatch = null;
            var handler = new FakeHttpMessageHandler(req =>
            {
                if (req.Headers.TryGetValues("If-None-Match", out var vals))
                {
                    seenIfNoneMatch = string.Join(",", vals);
                }

                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(SampleReleasesJson, Encoding.UTF8, "application/json")
                };
            });

            try
            {
                var service = new GitHubUpdateService(installer, handler, () => UpdateChannel.Developer, () => 0);
                var result = await service.CheckForUpdatesAsync();
                Assert.IsNull(seenIfNoneMatch);
                Assert.AreEqual(UpdateCheckStatus.UpdateAvailable, result.Status);
            }
            finally
            {
                if (Directory.Exists(installer.CacheDir)) Directory.Delete(installer.CacheDir, true);
            }
        }

        [TestMethod]
        public async Task UpdatePromptViewModel_InstallButton_DisabledUntilUnknownSourcesPermissionGranted()
        {
            var installer = new FakePackageInstaller { CanInstall = false };
            byte[] payload = Encoding.UTF8.GetBytes("PK_TEST_APK");
            var handler = new FakeHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(payload)
            });

            try
            {
                var updateService = new GitHubUpdateService(installer, handler, () => UpdateChannel.Developer, () => 0);
                var updateInfo = new AppUpdateInfo
                {
                    TagName = "v0.610",
                    VersionName = "0.610",
                    VersionCode = 60010,
                    AssetFileName = "SpaceInvaders_0.610.apk",
                    DownloadUrl = "https://example.test/0.610.apk",
                    ExpectedSizeBytes = payload.Length
                };

                var vm = new UpdatePromptViewModel(updateInfo, updateService, installer);
                await vm.StartDownloadAndInstallAsync();

                Assert.IsTrue(vm.IsPermissionNeededState);
                Assert.IsFalse(vm.CanInstallNow);
                Assert.IsFalse(vm.InstallNowCommand.CanExecute(null));
                Assert.IsNull(installer.LastLaunchedApk);

                // Пользователь поставил галочку в настройках телефона и вернулся в игру
                installer.CanInstall = true;
                vm.RefreshPermissionState();

                Assert.IsTrue(vm.IsPermissionNeededState);
                Assert.IsTrue(vm.CanInstallNow);
                Assert.IsTrue(vm.InstallNowCommand.CanExecute(null));

                await vm.TryLaunchInstallerAsync();
                Assert.IsFalse(string.IsNullOrEmpty(installer.LastLaunchedApk));
            }
            finally
            {
                if (Directory.Exists(installer.CacheDir)) Directory.Delete(installer.CacheDir, true);
            }
        }
    }
}
