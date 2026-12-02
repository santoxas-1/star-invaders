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
                foreach (string f in Directory.GetFiles(CacheDir, "*"))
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
    }
}
