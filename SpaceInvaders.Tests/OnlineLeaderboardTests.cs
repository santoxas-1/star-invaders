using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SpaceInvaders.Models;
using SpaceInvaders.Services;
using SpaceInvaders.ViewModels;
using Xamarin.Forms;

namespace SpaceInvaders.Tests
{
    [TestClass]
    public class OnlineLeaderboardTests
    {
        private sealed class FakeHttpMessageHandler : HttpMessageHandler
        {
            private readonly Func<HttpRequestMessage, string, HttpResponseMessage> _responder;

            public FakeHttpMessageHandler(Func<HttpRequestMessage, string, HttpResponseMessage> responder)
            {
                _responder = responder;
            }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                string body = request.Content != null ? await request.Content.ReadAsStringAsync().ConfigureAwait(false) : null;
                return _responder(request, body);
            }
        }

        private sealed class FakePlayerProfile : IPlayerProfileService
        {
            public string PlayerIdentifier { get; set; } = "device-uuid-123";
            public string PlayerCallsign { get; private set; } = string.Empty;
            public bool HasCallsign => !string.IsNullOrWhiteSpace(PlayerCallsign);
            public int CallsignChangesCount { get; private set; }
            public bool CanChangeCallsign => !HasCallsign || CallsignChangesCount < PlayerProfileService.MaxCallsignChanges;
            public int LastSyncedBestScore { get; private set; }
            public int PendingSyncScore { get; private set; }
            public int PendingSyncWave { get; private set; } = 1;

            public void SetCallsign(string callsign)
            {
                string normalized = PlayerProfileService.NormalizeCallsign(callsign);
                if (string.IsNullOrEmpty(normalized)) return;

                if (HasCallsign && !string.Equals(PlayerCallsign, normalized, StringComparison.OrdinalIgnoreCase))
                {
                    if (!CanChangeCallsign) return;
                    CallsignChangesCount++;
                }

                PlayerCallsign = normalized;
            }

            public void ForceSetCallsign(string callsign)
            {
                string normalized = PlayerProfileService.NormalizeCallsign(callsign);
                if (!string.IsNullOrEmpty(normalized)) PlayerCallsign = normalized;
            }

            public void ResetCallsignChanges()
            {
                CallsignChangesCount = 0;
            }

            public void QueueScoreForSync(int score, int wave)
            {
                if (score > LastSyncedBestScore && score >= PendingSyncScore)
                {
                    PendingSyncScore = score;
                    PendingSyncWave = Math.Max(1, wave);
                }
            }

            public void MarkScoreSynced(int score)
            {
                if (score > LastSyncedBestScore) LastSyncedBestScore = score;
                if (score >= PendingSyncScore)
                {
                    PendingSyncScore = 0;
                    PendingSyncWave = 1;
                }
            }
        }

        private sealed class FakeScoreService : IScoreService
        {
            public List<ScoreRecord> Records { get; } = new List<ScoreRecord>();
            public int SessionBestScore { get; private set; }

            public void UpdateSessionScore(int score)
            {
                if (score > SessionBestScore) SessionBestScore = score;
            }

            public Task<ScoreRecord> SaveGameScoreAsync(int score, int wave)
            {
                var r = new ScoreRecord { Score = score, Wave = wave, DateUtc = DateTime.UtcNow.ToString("o") };
                Records.Add(r);
                return Task.FromResult(r);
            }

            public Task<List<ScoreRecord>> GetTopScoresAsync(int limit = 10) =>
                Task.FromResult(Records);
        }

        private sealed class FakeOnlineService : IOnlineLeaderboardService
        {
            public OnlineLeaderboardSnapshot NextSnapshot { get; set; }
            public string LastUpdatedName { get; private set; }
            public int LastSubmittedScore { get; private set; }
            public int LastSubmittedWave { get; private set; }
            public bool SubmitResult { get; set; } = true;

            public Task<bool> UpdatePlayerNameAsync(string callsign, CancellationToken ct = default)
            {
                LastUpdatedName = callsign;
                return Task.FromResult(true);
            }

            public Task<bool> SubmitScoreAsync(int score, int wave, CancellationToken ct = default)
            {
                LastSubmittedScore = score;
                LastSubmittedWave = wave;
                return Task.FromResult(SubmitResult);
            }

            public Task<bool> FlushPendingScoreAsync(CancellationToken ct = default) => Task.FromResult(true);

            public Task<OnlineLeaderboardSnapshot> GetLeaderboardAsync(int count = 50, CancellationToken ct = default) =>
                Task.FromResult(NextSnapshot);
        }

        private sealed class FakeLoc : ILocalizationService
        {
            public event Action<string> LanguageChanged;
            public string CurrentLanguage => "ru";
            public CultureInfo CurrentCulture => new CultureInfo("ru-RU");
            public void SetLanguage(string languageCode) => LanguageChanged?.Invoke(languageCode);
            public string GetString(string key) => key == "Scores_WaveFormat" ? "Волна {0}" : null;
            public ImageSource GetBannerImage() => null;
        }

        [TestMethod]
        public void ParseWaveFromMetadata_ParsesFormatsSafely()
        {
            Assert.AreEqual(12, LootLockerLeaderboardService.ParseWaveFromMetadata("wave:12"));
            Assert.AreEqual(7, LootLockerLeaderboardService.ParseWaveFromMetadata("{\"wave\":7}"));
            Assert.AreEqual(5, LootLockerLeaderboardService.ParseWaveFromMetadata("5"));
            Assert.AreEqual(1, LootLockerLeaderboardService.ParseWaveFromMetadata(""));
            Assert.AreEqual(1, LootLockerLeaderboardService.ParseWaveFromMetadata("unknown"));
        }

        [TestMethod]
        public async Task LootLockerService_SubmitsScoreAndFetchesRankOutsideTopList()
        {
            var profile = new FakePlayerProfile();
            profile.SetCallsign("Авангард-1");

            var requests = new List<string>();
            var handler = new FakeHttpMessageHandler((req, body) =>
            {
                string path = req.RequestUri.AbsolutePath;
                requests.Add($"{req.Method.Method} {path}");

                if (path.EndsWith("/session/guest"))
                {
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent("{\"success\":true,\"session_token\":\"tok-1\",\"player_id\":777,\"player_name\":\"\"}", Encoding.UTF8, "application/json")
                    };
                }

                if (path.EndsWith("/player/name"))
                {
                    Assert.IsTrue(body.Contains("Авангард-1"));
                    return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"name\":\"Авангард-1\"}", Encoding.UTF8, "application/json") };
                }

                if (path.EndsWith("/submit"))
                {
                    Assert.IsTrue(body.Contains("\"score\":2400"));
                    Assert.IsTrue(body.Contains("wave:9"));
                    return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"rank\":78,\"score\":2400}", Encoding.UTF8, "application/json") };
                }

                if (path.EndsWith("/list"))
                {
                    string listJson = "{\"items\":[{\"member_id\":\"101\",\"rank\":1,\"score\":9900,\"metadata\":\"wave:18\",\"player\":{\"id\":101,\"name\":\"Лидер\"}}]}";
                    return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(listJson, Encoding.UTF8, "application/json") };
                }

                if (path.EndsWith("/member/777"))
                {
                    string memberJson = "{\"member_id\":\"777\",\"rank\":78,\"score\":2400,\"metadata\":\"wave:9\",\"player\":{\"id\":777,\"name\":\"Авангард-1\"}}";
                    return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(memberJson, Encoding.UTF8, "application/json") };
                }

                return new HttpResponseMessage(HttpStatusCode.NotFound);
            });

            var service = new LootLockerLeaderboardService(profile, handler);
            bool submitted = await service.SubmitScoreAsync(2400, 9);
            Assert.IsTrue(submitted);
            Assert.AreEqual(2400, profile.LastSyncedBestScore);
            Assert.AreEqual(0, profile.PendingSyncScore);

            var snapshot = await service.GetLeaderboardAsync(50);
            Assert.IsTrue(snapshot.IsOnline);
            Assert.AreEqual(1, snapshot.TopEntries.Count);
            Assert.AreEqual(18, snapshot.TopEntries[0].Wave);
            Assert.IsNotNull(snapshot.CurrentPlayerEntry);
            Assert.AreEqual(78, snapshot.CurrentPlayerEntry.Rank);
            Assert.AreEqual(9, snapshot.CurrentPlayerEntry.Wave);
        }

        [TestMethod]
        public async Task LootLockerService_OfflineSubmit_QueuesScoreAndFlushesLater()
        {
            var profile = new FakePlayerProfile();
            profile.SetCallsign("Пилот-Z");
            bool online = false;

            var handler = new FakeHttpMessageHandler((req, _) =>
            {
                if (!online) throw new HttpRequestException("No internet");

                string path = req.RequestUri.AbsolutePath;
                if (path.EndsWith("/session/guest"))
                {
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent("{\"success\":true,\"session_token\":\"tok-2\",\"player_id\":555,\"player_name\":\"Пилот-Z\"}", Encoding.UTF8, "application/json")
                    };
                }
                if (path.EndsWith("/submit"))
                {
                    return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"rank\":3,\"score\":4500}", Encoding.UTF8, "application/json") };
                }
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"items\":[]}", Encoding.UTF8, "application/json") };
            });

            var service = new LootLockerLeaderboardService(profile, handler);

            // Офлайн: отправка не проходит, но рекорд встаёт в очередь
            bool okOffline = await service.SubmitScoreAsync(4500, 11);
            Assert.IsFalse(okOffline);
            Assert.AreEqual(4500, profile.PendingSyncScore);
            Assert.AreEqual(11, profile.PendingSyncWave);

            // Сеть появилась: при открытии таблицы отложенный рекорд доотправляется
            online = true;
            var snapshot = await service.GetLeaderboardAsync(50);
            Assert.IsTrue(snapshot.IsOnline);
            Assert.AreEqual(4500, profile.LastSyncedBestScore);
            Assert.AreEqual(0, profile.PendingSyncScore);
        }

        [TestMethod]
        public async Task ScoresViewModel_PromptsCallsignFirstTimeAndShowsPinnedRankWhenOutsideTop()
        {
            var profile = new FakePlayerProfile();
            var localScores = new FakeScoreService();
            localScores.Records.Add(new ScoreRecord { Score = 3100, Wave = 7, DateUtc = DateTime.UtcNow.ToString("o") });

            var online = new FakeOnlineService
            {
                NextSnapshot = new OnlineLeaderboardSnapshot
                {
                    IsOnline = true,
                    TopEntries = new List<OnlineLeaderboardEntry>
                    {
                        new OnlineLeaderboardEntry { Rank = 1, Score = 9000, Wave = 15, PlayerName = "Топ-1", PlayerId = 1, IsCurrentPlayer = false }
                    },
                    CurrentPlayerEntry = new OnlineLeaderboardEntry
                    {
                        Rank = 64,
                        Score = 3100,
                        Wave = 7,
                        PlayerName = "Сокол",
                        PlayerId = 2,
                        IsCurrentPlayer = true
                    }
                }
            };

            var vm = new ScoresViewModel(localScores, null, new FakeLoc(), online, profile);
            await vm.LoadScoresAsync();

            Assert.IsTrue(vm.IsCallsignPromptVisible);
            Assert.IsTrue(vm.IsOnlineMode);
            Assert.AreEqual("#64", vm.MyRankText);
            Assert.IsTrue(vm.HasPinnedMyEntry);
            Assert.AreEqual("#64", vm.PinnedMyEntry.RankText);

            vm.CallsignDraft = "  Сокол  ";
            await vm.SaveCallsignAndReloadAsync();

            Assert.IsFalse(vm.IsCallsignPromptVisible);
            Assert.AreEqual("Сокол", profile.PlayerCallsign);
            Assert.AreEqual("Сокол", online.LastUpdatedName);
            Assert.AreEqual(3100, profile.PendingSyncScore);
        }

        [TestMethod]
        public async Task ScoresViewModel_Offline_DoesNotShowLocalScoresInWorldTop()
        {
            var profile = new FakePlayerProfile();
            var localScores = new FakeScoreService();
            localScores.Records.Add(new ScoreRecord { Score = 1800, Wave = 4, DateUtc = DateTime.UtcNow.ToString("o") });

            var online = new FakeOnlineService
            {
                NextSnapshot = new OnlineLeaderboardSnapshot { IsOnline = false, ErrorMessage = "Timeout" }
            };

            var vm = new ScoresViewModel(localScores, null, new FakeLoc(), online, profile);
            await vm.LoadScoresAsync();

            Assert.IsFalse(vm.IsOnlineMode);
            Assert.IsTrue(vm.IsOnlineTabSelected);
            Assert.IsFalse(vm.IsCallsignPromptVisible);
            Assert.AreEqual("—", vm.MyRankText);
            Assert.AreEqual("—", vm.BestScoreText);
            Assert.AreEqual("—", vm.TotalRunsText);
            Assert.AreEqual(0, vm.Scores.Count);
            Assert.IsTrue(vm.ShowOfflineEmptyState);
            Assert.IsFalse(vm.ShowRegularEmptyState);
            Assert.IsFalse(vm.HasPinnedMyEntry);

            vm.OpenLocalTabCommand.Execute(null);
            await Task.Delay(50);
            Assert.IsFalse(vm.IsOnlineTabSelected);
            Assert.IsFalse(vm.ShowOfflineEmptyState);
            Assert.AreEqual(1, vm.Scores.Count);
            Assert.AreEqual("Волна 4", vm.Scores[0].WaveText);
        }

        [TestMethod]
        public async Task ScoresViewModel_CallsignPrompt_ValidatesMinAndMaxLength()
        {
            var profile = new FakePlayerProfile();
            var online = new FakeOnlineService
            {
                NextSnapshot = new OnlineLeaderboardSnapshot { IsOnline = true }
            };
            var vm = new ScoresViewModel(new FakeScoreService(), null, new FakeLoc(), online, profile);

            vm.CallsignDraft = "A";
            await vm.SaveCallsignAndReloadAsync();
            Assert.IsFalse(profile.HasCallsign);
            Assert.IsTrue(vm.HasCallsignError);

            vm.CallsignDraft = "  ОченьДлинныйПозывной12345  ";
            await vm.SaveCallsignAndReloadAsync();
            Assert.AreEqual(PlayerProfileService.MaxCallsignLength, profile.PlayerCallsign.Length);
            Assert.AreEqual(profile.PlayerCallsign, online.LastUpdatedName);
            Assert.IsFalse(vm.HasCallsignError);
        }

        [TestMethod]
        public void PlayerProfileService_AllowsOnlyOneCallsignRename_CaseInsensitive()
        {
            var profile = new PlayerProfileService();

            // Первая установка не тратит попытку смены
            profile.SetCallsign("Pilot");
            Assert.AreEqual("Pilot", profile.PlayerCallsign);
            Assert.AreEqual(0, profile.CallsignChangesCount);
            Assert.IsTrue(profile.CanChangeCallsign);

            // Изменение только регистра не тратит попытку смены
            profile.SetCallsign("pilot");
            Assert.AreEqual("pilot", profile.PlayerCallsign);
            Assert.AreEqual(0, profile.CallsignChangesCount);
            Assert.IsTrue(profile.CanChangeCallsign);

            // Единственная смена на другой позывной
            profile.SetCallsign("Ace");
            Assert.AreEqual("Ace", profile.PlayerCallsign);
            Assert.AreEqual(1, profile.CallsignChangesCount);
            Assert.IsFalse(profile.CanChangeCallsign);

            // Повторная смена блокируется
            profile.SetCallsign("Nova");
            Assert.AreEqual("Ace", profile.PlayerCallsign);
            Assert.AreEqual(1, profile.CallsignChangesCount);
            Assert.IsFalse(profile.CanChangeCallsign);
        }

        [TestMethod]
        public async Task ScoresViewModel_CallsignLimit_BlocksSecondRenameAndShowsStatus()
        {
            var profile = new FakePlayerProfile();
            var online = new FakeOnlineService
            {
                NextSnapshot = new OnlineLeaderboardSnapshot { IsOnline = true }
            };
            var vm = new ScoresViewModel(new FakeScoreService(), null, new FakeLoc(), online, profile);

            // 1. Первая установка
            vm.CallsignDraft = "Pilot";
            await vm.SaveCallsignAndReloadAsync();
            Assert.IsTrue(vm.CanChangeCallsign);
            Assert.IsTrue(vm.ShowCallsignLimitWarning);

            // 2. Открытие окна для смены показывает предупреждение
            vm.OpenCallsignPromptCommand.Execute(null);
            Assert.IsTrue(vm.IsCallsignPromptVisible);
            Assert.IsTrue(vm.ShowCallsignLimitWarning);

            // 3. Смена только регистра не тратит попытку
            vm.CallsignDraft = "pilot";
            await vm.SaveCallsignAndReloadAsync();
            Assert.AreEqual("pilot", profile.PlayerCallsign);
            Assert.IsTrue(vm.CanChangeCallsign);

            // 4. Единственная смена на другой позывной
            vm.CallsignDraft = "Ace";
            await vm.SaveCallsignAndReloadAsync();
            Assert.AreEqual("Ace", profile.PlayerCallsign);
            Assert.IsFalse(vm.CanChangeCallsign);
            Assert.IsFalse(vm.ShowCallsignLimitWarning);

            // 5. Повторное нажатие кнопки не открывает окно и выставляет StatusText
            vm.OpenCallsignPromptCommand.Execute(null);
            Assert.IsFalse(vm.IsCallsignPromptVisible);
            Assert.IsFalse(string.IsNullOrWhiteSpace(vm.StatusText));
        }

        [TestMethod]
        public async Task DebugMenuViewModel_CanForceChangeCallsignAndResetLimit()
        {
            var profile = new FakePlayerProfile();
            profile.SetCallsign("Pilot");
            profile.SetCallsign("Ace");
            Assert.IsFalse(profile.CanChangeCallsign);

            var online = new FakeOnlineService();
            var vm = new DebugMenuViewModel(new FakeLoc(), null, profile, online);

            vm.CallsignDraft = "  DevTester  ";
            await vm.ApplyCallsignAsync();

            Assert.AreEqual("DevTester", profile.PlayerCallsign);
            Assert.AreEqual("DevTester", online.LastUpdatedName);
            Assert.IsTrue(vm.HasCallsignStatus);
            Assert.IsFalse(profile.CanChangeCallsign);

            vm.ResetCallsignLimit();
            Assert.IsTrue(profile.CanChangeCallsign);
            Assert.AreEqual(0, profile.CallsignChangesCount);
        }
    }
}
