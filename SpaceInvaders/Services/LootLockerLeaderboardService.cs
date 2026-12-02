using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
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
    // REST-клиент онлайн-таблицы лидеров LootLocker поверх HttpClient (без сторонних SDK)
    public sealed class LootLockerLeaderboardService : IOnlineLeaderboardService
    {
        public const string DefaultGameKey = "dev_071aa0a4799a4a4ebbf762ab8cbe4099";
        public const string DefaultLeaderboardKey = "game_highscores";
        public const string DefaultBaseUrl = "https://api.lootlocker.io";

        private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(6);
        private static readonly Regex WaveMetadataRegex = new Regex(@"(?:""wave""\s*:\s*|wave\s*:\s*)(\d+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private readonly IPlayerProfileService _profile;
        private readonly HttpClient _httpClient;
        private readonly string _gameKey;
        private readonly string _leaderboardKey;
        private readonly string _baseUrl;
        private readonly SemaphoreSlim _authLock = new SemaphoreSlim(1, 1);

        private string _sessionToken;
        private long _playerId;
        private string _syncedServerName;

        public LootLockerLeaderboardService(IPlayerProfileService profile)
            : this(profile, null, DefaultGameKey, DefaultLeaderboardKey, DefaultBaseUrl)
        {
        }

        public LootLockerLeaderboardService(
            IPlayerProfileService profile,
            HttpMessageHandler messageHandler,
            string gameKey = DefaultGameKey,
            string leaderboardKey = DefaultLeaderboardKey,
            string baseUrl = DefaultBaseUrl)
        {
            _profile = profile ?? throw new ArgumentNullException(nameof(profile));
            _httpClient = messageHandler != null ? new HttpClient(messageHandler) : new HttpClient();
            _httpClient.Timeout = TimeSpan.FromSeconds(15);
            _gameKey = string.IsNullOrWhiteSpace(gameKey) ? DefaultGameKey : gameKey;
            _leaderboardKey = string.IsNullOrWhiteSpace(leaderboardKey) ? DefaultLeaderboardKey : leaderboardKey;
            _baseUrl = (string.IsNullOrWhiteSpace(baseUrl) ? DefaultBaseUrl : baseUrl).TrimEnd('/');
        }

        public async Task<bool> UpdatePlayerNameAsync(string callsign, CancellationToken ct = default)
        {
            string normalized = PlayerProfileService.NormalizeCallsign(callsign);
            if (string.IsNullOrEmpty(normalized))
            {
                return false;
            }

            if (!await EnsureSessionAsync(false, ct).ConfigureAwait(false))
            {
                return false;
            }

            bool ok = await PatchPlayerNameInternalAsync(normalized, ct).ConfigureAwait(false);
            if (!ok)
            {
                // При протухшей сессии пробуем переавторизоваться один раз
                if (await EnsureSessionAsync(true, ct).ConfigureAwait(false))
                {
                    ok = await PatchPlayerNameInternalAsync(normalized, ct).ConfigureAwait(false);
                }
            }

            return ok;
        }

        public async Task<bool> SubmitScoreAsync(int score, int wave, CancellationToken ct = default)
        {
            if (score <= 0)
            {
                return false;
            }

            int clampedWave = Math.Max(1, wave);
            _profile.QueueScoreForSync(score, clampedWave);

            if (!_profile.HasCallsign)
            {
                return false;
            }

            if (!await EnsureSessionAsync(false, ct).ConfigureAwait(false))
            {
                return false;
            }

            if (!string.Equals(_syncedServerName, _profile.PlayerCallsign, StringComparison.Ordinal))
            {
                await PatchPlayerNameInternalAsync(_profile.PlayerCallsign, ct).ConfigureAwait(false);
            }

            bool submitted = await PostScoreInternalAsync(score, clampedWave, ct).ConfigureAwait(false);
            if (!submitted && await EnsureSessionAsync(true, ct).ConfigureAwait(false))
            {
                if (!string.Equals(_syncedServerName, _profile.PlayerCallsign, StringComparison.Ordinal))
                {
                    await PatchPlayerNameInternalAsync(_profile.PlayerCallsign, ct).ConfigureAwait(false);
                }
                submitted = await PostScoreInternalAsync(score, clampedWave, ct).ConfigureAwait(false);
            }

            if (submitted)
            {
                _profile.MarkScoreSynced(score);
            }

            return submitted;
        }

        public async Task<bool> FlushPendingScoreAsync(CancellationToken ct = default)
        {
            if (_profile.PendingSyncScore <= 0 || !_profile.HasCallsign)
            {
                return false;
            }

            return await SubmitScoreAsync(_profile.PendingSyncScore, _profile.PendingSyncWave, ct).ConfigureAwait(false);
        }

        public async Task<OnlineLeaderboardSnapshot> GetLeaderboardAsync(int count = 50, CancellationToken ct = default)
        {
            try
            {
                if (!await EnsureSessionAsync(false, ct).ConfigureAwait(false))
                {
                    return new OnlineLeaderboardSnapshot
                    {
                        IsOnline = false,
                        ErrorMessage = "Session unavailable"
                    };
                }

                // Перед чтением топа доотправляем накопленный офлайн-рекорд, если игрок уже задал позывной
                if (_profile.PendingSyncScore > 0 && _profile.HasCallsign)
                {
                    await FlushPendingScoreAsync(ct).ConfigureAwait(false);
                }

                int clampedCount = Math.Max(1, Math.Min(100, count));
                string listUrl = $"{_baseUrl}/game/leaderboards/{Uri.EscapeDataString(_leaderboardKey)}/list?count={clampedCount}";

                using (var response = await SendAuthorizedAsync(HttpMethod.Get, listUrl, null, ct).ConfigureAwait(false))
                {
                    if (!response.IsSuccessStatusCode)
                    {
                        return new OnlineLeaderboardSnapshot
                        {
                            IsOnline = false,
                            ErrorMessage = $"HTTP {(int)response.StatusCode}"
                        };
                    }

                    string json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    var dto = DeserializeJson<LeaderboardListResponseDto>(json);
                    var entries = new List<OnlineLeaderboardEntry>();
                    OnlineLeaderboardEntry currentPlayerEntry = null;

                    if (dto?.Items != null)
                    {
                        foreach (var item in dto.Items)
                        {
                            var entry = MapEntry(item, _playerId);
                            if (entry == null) continue;
                            entries.Add(entry);
                            if (entry.IsCurrentPlayer)
                            {
                                currentPlayerEntry = entry;
                            }
                        }
                    }

                    // Если игрок за пределами топ-N, отдельно запрашиваем его точное место
                    if (currentPlayerEntry == null && _playerId > 0)
                    {
                        currentPlayerEntry = await FetchSingleMemberEntryAsync(_playerId, ct).ConfigureAwait(false);
                    }

                    return new OnlineLeaderboardSnapshot
                    {
                        IsOnline = true,
                        TopEntries = entries,
                        CurrentPlayerEntry = currentPlayerEntry
                    };
                }
            }
            catch (Exception ex)
            {
                return new OnlineLeaderboardSnapshot
                {
                    IsOnline = false,
                    ErrorMessage = ex.Message
                };
            }
        }

        public static int ParseWaveFromMetadata(string metadata)
        {
            if (string.IsNullOrWhiteSpace(metadata))
            {
                return 1;
            }

            if (int.TryParse(metadata.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int directWave) &&
                directWave > 0)
            {
                return directWave;
            }

            var match = WaveMetadataRegex.Match(metadata);
            if (match.Success &&
                int.TryParse(match.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed) &&
                parsed > 0)
            {
                return parsed;
            }

            return 1;
        }

        private async Task<OnlineLeaderboardEntry> FetchSingleMemberEntryAsync(long playerId, CancellationToken ct)
        {
            try
            {
                string memberUrl = $"{_baseUrl}/game/leaderboards/{Uri.EscapeDataString(_leaderboardKey)}/member/{playerId}";
                using (var response = await SendAuthorizedAsync(HttpMethod.Get, memberUrl, null, ct).ConfigureAwait(false))
                {
                    if (!response.IsSuccessStatusCode)
                    {
                        return null;
                    }

                    string json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    var dto = DeserializeJson<LeaderboardItemDto>(json);
                    if (dto == null || dto.Rank <= 0)
                    {
                        return null;
                    }

                    return MapEntry(dto, playerId);
                }
            }
            catch
            {
                return null;
            }
        }

        private async Task<bool> EnsureSessionAsync(bool forceRefresh, CancellationToken ct)
        {
            if (!forceRefresh && !string.IsNullOrEmpty(_sessionToken) && _playerId > 0)
            {
                return true;
            }

            await _authLock.WaitAsync(ct).ConfigureAwait(false);
            try
            {
                if (!forceRefresh && !string.IsNullOrEmpty(_sessionToken) && _playerId > 0)
                {
                    return true;
                }

                string url = $"{_baseUrl}/game/v2/session/guest";
                var payload = new GuestSessionRequestDto
                {
                    GameKey = _gameKey,
                    GameVersion = GameConfig.AppVersion,
                    PlayerIdentifier = _profile.PlayerIdentifier
                };

                using (var cts = CancellationTokenSource.CreateLinkedTokenSource(ct))
                using (var request = new HttpRequestMessage(HttpMethod.Post, url))
                {
                    cts.CancelAfter(RequestTimeout);
                    request.Content = new StringContent(SerializeJson(payload), Encoding.UTF8, "application/json");

                    using (var response = await _httpClient.SendAsync(request, cts.Token).ConfigureAwait(false))
                    {
                        if (!response.IsSuccessStatusCode)
                        {
                            return false;
                        }

                        string json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                        var session = DeserializeJson<GuestSessionResponseDto>(json);
                        if (session == null || !session.Success || string.IsNullOrEmpty(session.SessionToken))
                        {
                            return false;
                        }

                        _sessionToken = session.SessionToken;
                        _playerId = session.PlayerId;
                        _syncedServerName = session.PlayerName ?? string.Empty;
                    }
                }

                if (_profile.HasCallsign &&
                    !string.Equals(_syncedServerName, _profile.PlayerCallsign, StringComparison.Ordinal))
                {
                    await PatchPlayerNameInternalAsync(_profile.PlayerCallsign, ct).ConfigureAwait(false);
                }

                return true;
            }
            catch
            {
                return false;
            }
            finally
            {
                _authLock.Release();
            }
        }

        private async Task<bool> PatchPlayerNameInternalAsync(string callsign, CancellationToken ct)
        {
            try
            {
                string url = $"{_baseUrl}/game/player/name";
                string body = SerializeJson(new PlayerNameRequestDto { Name = callsign });
                using (var response = await SendAuthorizedAsync(new HttpMethod("PATCH"), url, body, ct).ConfigureAwait(false))
                {
                    if (response.IsSuccessStatusCode)
                    {
                        _syncedServerName = callsign;
                        return true;
                    }
                    return false;
                }
            }
            catch
            {
                return false;
            }
        }

        private async Task<bool> PostScoreInternalAsync(int score, int wave, CancellationToken ct)
        {
            try
            {
                string url = $"{_baseUrl}/game/leaderboards/{Uri.EscapeDataString(_leaderboardKey)}/submit";
                var payload = new SubmitScoreRequestDto
                {
                    Score = score,
                    Metadata = $"wave:{wave}"
                };

                using (var response = await SendAuthorizedAsync(HttpMethod.Post, url, SerializeJson(payload), ct).ConfigureAwait(false))
                {
                    return response.IsSuccessStatusCode;
                }
            }
            catch
            {
                return false;
            }
        }

        private async Task<HttpResponseMessage> SendAuthorizedAsync(HttpMethod method, string url, string jsonBody, CancellationToken ct)
        {
            using (var cts = CancellationTokenSource.CreateLinkedTokenSource(ct))
            using (var request = new HttpRequestMessage(method, url))
            {
                cts.CancelAfter(RequestTimeout);
                request.Headers.TryAddWithoutValidation("x-session-token", _sessionToken);
                if (jsonBody != null)
                {
                    request.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
                }

                var response = await _httpClient.SendAsync(request, cts.Token).ConfigureAwait(false);
                if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    _sessionToken = null;
                }
                return response;
            }
        }

        private static OnlineLeaderboardEntry MapEntry(LeaderboardItemDto item, long currentPlayerId)
        {
            if (item == null) return null;

            long itemPlayerId = item.Player?.Id ?? 0;
            if (itemPlayerId == 0 && long.TryParse(item.MemberId, NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsedMemberId))
            {
                itemPlayerId = parsedMemberId;
            }

            string name = item.Player?.Name;
            if (string.IsNullOrWhiteSpace(name))
            {
                name = !string.IsNullOrWhiteSpace(item.Player?.PublicUid)
                    ? $"Пилот-{item.Player.PublicUid}"
                    : "Пилот";
            }

            return new OnlineLeaderboardEntry
            {
                Rank = item.Rank,
                Score = item.Score,
                Wave = ParseWaveFromMetadata(item.Metadata),
                PlayerName = name.Trim(),
                PlayerId = itemPlayerId,
                IsCurrentPlayer = currentPlayerId > 0 && itemPlayerId == currentPlayerId
            };
        }

        private static string SerializeJson<T>(T value)
        {
            var serializer = new DataContractJsonSerializer(typeof(T));
            using (var ms = new MemoryStream())
            {
                serializer.WriteObject(ms, value);
                return Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        private static T DeserializeJson<T>(string json) where T : class
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            var serializer = new DataContractJsonSerializer(typeof(T));
            using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                return serializer.ReadObject(ms) as T;
            }
        }

        [DataContract]
        private sealed class GuestSessionRequestDto
        {
            [DataMember(Name = "game_key")] public string GameKey { get; set; }
            [DataMember(Name = "game_version")] public string GameVersion { get; set; }
            [DataMember(Name = "player_identifier")] public string PlayerIdentifier { get; set; }
        }

        [DataContract]
        private sealed class GuestSessionResponseDto
        {
            [DataMember(Name = "success")] public bool Success { get; set; }
            [DataMember(Name = "session_token")] public string SessionToken { get; set; }
            [DataMember(Name = "player_id")] public long PlayerId { get; set; }
            [DataMember(Name = "player_name")] public string PlayerName { get; set; }
        }

        [DataContract]
        private sealed class PlayerNameRequestDto
        {
            [DataMember(Name = "name")] public string Name { get; set; }
        }

        [DataContract]
        private sealed class SubmitScoreRequestDto
        {
            [DataMember(Name = "score")] public int Score { get; set; }
            [DataMember(Name = "metadata")] public string Metadata { get; set; }
        }

        [DataContract]
        private sealed class LeaderboardListResponseDto
        {
            [DataMember(Name = "items")] public List<LeaderboardItemDto> Items { get; set; }
        }

        [DataContract]
        private sealed class LeaderboardItemDto
        {
            [DataMember(Name = "member_id")] public string MemberId { get; set; }
            [DataMember(Name = "rank")] public int Rank { get; set; }
            [DataMember(Name = "score")] public int Score { get; set; }
            [DataMember(Name = "metadata")] public string Metadata { get; set; }
            [DataMember(Name = "player")] public LeaderboardPlayerDto Player { get; set; }
        }

        [DataContract]
        private sealed class LeaderboardPlayerDto
        {
            [DataMember(Name = "id")] public long Id { get; set; }
            [DataMember(Name = "public_uid")] public string PublicUid { get; set; }
            [DataMember(Name = "name")] public string Name { get; set; }
        }
    }
}
