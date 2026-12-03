using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using SpaceInvaders.Controls;
using SpaceInvaders.Models;
using SpaceInvaders.Services;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Модель карточки строки таблицы рекордов (онлайн или локально)
    public class ScoreItem
    {
        public int Rank { get; set; }
        public int Score { get; set; }
        public int Wave { get; set; }
        public string PlayerName { get; set; }
        public bool IsCurrentPlayer { get; set; }
        public string RankText { get; set; }
        public string ScoreText { get; set; }
        public string WaveText { get; set; }
        public string DateText { get; set; }
        public string PrimaryLabel { get; set; }
        public string SecondaryLabel { get; set; }
        public Color RankColor { get; set; }
        public Color RankTextColor { get; set; } = Color.White;
        public bool ShowCurrentHighlight => IsCurrentPlayer;
    }

    // Модель представления таблицы рекордов: единый экран (онлайн LootLocker с переходом на локальный SQLite офлайн)
    public class ScoresViewModel : BaseViewModel
    {
        private readonly IScoreService _scoreService;
        private readonly INavigationService _navigation;
        private readonly ILocalizationService _localization;
        private readonly IOnlineLeaderboardService _onlineService;
        private readonly IPlayerProfileService _profile;

        private bool _callsignPromptSkipped;
        private bool _isClosing;
        private bool _isLoading;
        private bool _isOnlineMode;
        private bool _isOfflineOnlineTab;
        private bool _hasScores;
        private bool _hasPinnedMyEntry;
        private bool _isCallsignPromptVisible;
        private string _selectedTabKey = "online";
        private string _bestScoreText = "0";
        private string _totalRunsText = "0";
        private string _myRankText = "—";
        private string _statusText = string.Empty;
        private string _callsignDraft = string.Empty;
        private string _callsignError = string.Empty;
        private ScoreItem _pinnedMyEntry;
        private int _loadSequence;

        public ObservableCollection<ScoreItem> Scores { get; } = new ObservableCollection<ScoreItem>();

        public event Action RequestCallsignErrorShake;

        public Action BackToMenuCommandOverride { get; set; }

        public IList<SegmentedTabItem> ModeTabs { get; private set; }

        public string SelectedTabKey
        {
            get => _selectedTabKey;
            set
            {
                if (string.IsNullOrWhiteSpace(value) || string.Equals(_selectedTabKey, value, StringComparison.Ordinal))
                {
                    return;
                }

                _selectedTabKey = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsOnlineTabSelected));
                OnPropertyChanged(nameof(ShowOnlineToolbar));
                OnPropertyChanged(nameof(EmptyMessage));
                _ = LoadScoresAsync();
            }
        }

        public bool IsOnlineTabSelected => string.Equals(_selectedTabKey, "online", StringComparison.Ordinal);

        public bool IsLoading
        {
            get => _isLoading;
            private set
            {
                if (SetProperty(ref _isLoading, value))
                {
                    OnPropertyChanged(nameof(ShowEmptyState));
                    OnPropertyChanged(nameof(ShowOfflineEmptyState));
                    OnPropertyChanged(nameof(ShowRegularEmptyState));
                }
            }
        }

        public bool IsOnlineMode
        {
            get => _isOnlineMode;
            private set
            {
                if (SetProperty(ref _isOnlineMode, value))
                {
                    OnPropertyChanged(nameof(ModeBadgeText));
                }
            }
        }

        public bool HasScores
        {
            get => _hasScores;
            set
            {
                if (SetProperty(ref _hasScores, value))
                {
                    OnPropertyChanged(nameof(ShowEmptyState));
                    OnPropertyChanged(nameof(ShowOfflineEmptyState));
                    OnPropertyChanged(nameof(ShowRegularEmptyState));
                }
            }
        }

        public bool ShowEmptyState => !IsLoading && !HasScores;

        public bool IsOfflineOnlineTab
        {
            get => _isOfflineOnlineTab;
            private set
            {
                if (SetProperty(ref _isOfflineOnlineTab, value))
                {
                    OnPropertyChanged(nameof(ShowOfflineEmptyState));
                    OnPropertyChanged(nameof(ShowRegularEmptyState));
                }
            }
        }

        public bool ShowOfflineEmptyState => ShowEmptyState && IsOfflineOnlineTab;

        public bool ShowRegularEmptyState => ShowEmptyState && !IsOfflineOnlineTab;

        public string EmptyMessage => IsOnlineTabSelected
            ? Loc("Scores_Empty", "Пока нет рекордов.\nСыграйте в бесконечный режим!")
            : Loc("Scores_EmptyLocal", "Локальных рекордов пока нет.\nСыграйте в бесконечный режим!");

        public string ModeBadgeText => IsOnlineMode
            ? Loc("Scores_BadgeOnline", "ОНЛАЙН")
            : Loc("Scores_BadgeOffline", "ОФФЛАЙН");

        public string RefreshA11yName => Loc("A11y_Refresh", "Обновить таблицу");

        public string CallsignA11yName
        {
            get
            {
                string current = _profile?.PlayerCallsign;
                if (string.IsNullOrWhiteSpace(current))
                {
                    return Loc("Scores_CallsignUnsetA11y", "Позывной не задан. Задать позывной");
                }
                if (!CanChangeCallsign)
                {
                    return string.Format(Loc("Scores_CallsignLockedA11yFormat", "Позывной: {0}. Лимит смены исчерпан"), current);
                }
                return string.Format(Loc("Scores_CallsignA11yFormat", "Позывной: {0}. Изменить позывной"), current);
            }
        }

        public bool HasPinnedMyEntry
        {
            get => _hasPinnedMyEntry;
            private set => SetProperty(ref _hasPinnedMyEntry, value);
        }

        public ScoreItem PinnedMyEntry
        {
            get => _pinnedMyEntry;
            private set => SetProperty(ref _pinnedMyEntry, value);
        }

        public bool IsCallsignPromptVisible
        {
            get => _isCallsignPromptVisible;
            private set => SetProperty(ref _isCallsignPromptVisible, value);
        }

        public string BestScoreText
        {
            get => _bestScoreText;
            private set => SetProperty(ref _bestScoreText, value);
        }

        public string TotalRunsText
        {
            get => _totalRunsText;
            private set => SetProperty(ref _totalRunsText, value);
        }

        public string MyRankText
        {
            get => _myRankText;
            private set => SetProperty(ref _myRankText, value);
        }

        public string StatusText
        {
            get => _statusText;
            private set
            {
                if (SetProperty(ref _statusText, value))
                {
                    OnPropertyChanged(nameof(HasStatusText));
                }
            }
        }

        public bool HasStatusText => !string.IsNullOrWhiteSpace(StatusText);

        public bool ShowModeTabs => _onlineService != null;

        public bool ShowOnlineToolbar => _onlineService != null && IsOnlineTabSelected;

        public string CallsignDraft
        {
            get => _callsignDraft;
            set
            {
                if (SetProperty(ref _callsignDraft, value))
                {
                    CallsignError = string.Empty;
                }
            }
        }

        public string CallsignError
        {
            get => _callsignError;
            private set
            {
                if (SetProperty(ref _callsignError, value))
                {
                    OnPropertyChanged(nameof(HasCallsignError));
                }
            }
        }

        public bool HasCallsignError => !string.IsNullOrWhiteSpace(CallsignError);

        public bool CanChangeCallsign => _profile?.CanChangeCallsign ?? true;

        public bool ShowCallsignLimitWarning => (_profile?.HasCallsign ?? false) && CanChangeCallsign;

        public ICommand BackToMenuCommand { get; }
        public ICommand ClearScoresCommand { get; }
        public ICommand RefreshCommand { get; }
        public ICommand OpenCallsignPromptCommand { get; }
        public ICommand SaveCallsignCommand { get; }
        public ICommand SkipCallsignCommand { get; }
        public ICommand OpenLocalTabCommand { get; }

        public ScoresViewModel() : this(
            App.GetService<IScoreService>(),
            App.GetService<INavigationService>(),
            App.GetService<ILocalizationService>(),
            App.GetService<IOnlineLeaderboardService>(),
            App.GetService<IPlayerProfileService>())
        {
        }

        public ScoresViewModel(
            IScoreService scoreService,
            INavigationService navigation,
            ILocalizationService localization = null,
            IOnlineLeaderboardService onlineService = null,
            IPlayerProfileService profile = null)
        {
            _scoreService = scoreService;
            _navigation = navigation;
            _localization = localization;
            _onlineService = onlineService;
            _profile = profile;
            _selectedTabKey = _onlineService != null ? "online" : "local";
            Title = _localization?.GetString("Scores_PageTitle") ?? "Таблица рекордов";
            RebuildModeTabs();

            BackToMenuCommand = new Command(async () =>
            {
                if (_isClosing) return;
                _isClosing = true;
                if (BackToMenuCommandOverride != null)
                {
                    BackToMenuCommandOverride.Invoke();
                    return;
                }
                if (_navigation != null)
                {
                    await _navigation.PopModalAsync(true);
                }
            });

            ClearScoresCommand = new Command(() =>
            {
                Scores.Clear();
                HasScores = false;
                HasPinnedMyEntry = false;
                PinnedMyEntry = null;
                BestScoreText = "0";
                TotalRunsText = "0";
                MyRankText = "—";
            });

            RefreshCommand = new Command(async () => await LoadScoresAsync());

            OpenCallsignPromptCommand = new Command(() =>
            {
                if (!CanChangeCallsign)
                {
                    StatusText = Loc("Scores_CallsignLimitReached", "Лимит смены позывного исчерпан");
                    return;
                }

                CallsignDraft = _profile?.PlayerCallsign ?? string.Empty;
                CallsignError = string.Empty;
                OnPropertyChanged(nameof(ShowCallsignLimitWarning));
                IsCallsignPromptVisible = true;
            });

            SaveCallsignCommand = new Command(async () => await SaveCallsignAndReloadAsync());

            SkipCallsignCommand = new Command(() =>
            {
                _callsignPromptSkipped = true;
                IsCallsignPromptVisible = false;
            });

            OpenLocalTabCommand = new Command(() => SelectedTabKey = "local");
        }

        public void ResetCloseGuard()
        {
            _isClosing = false;
            RebuildModeTabs();
            OnPropertyChanged(nameof(CallsignA11yName));
        }

        private void RebuildModeTabs()
        {
            ModeTabs = new List<SegmentedTabItem>
            {
                new SegmentedTabItem("online", Loc("Scores_TabOnline", "Мировой топ")),
                new SegmentedTabItem("local", Loc("Scores_TabLocal", "Мои рекорды"))
            };
            OnPropertyChanged(nameof(ModeTabs));
            OnPropertyChanged(nameof(EmptyMessage));
            OnPropertyChanged(nameof(ModeBadgeText));
            OnPropertyChanged(nameof(RefreshA11yName));
            OnPropertyChanged(nameof(CallsignA11yName));
        }

        // Загружает онлайн-таблицу во вкладке «Мировой топ» (без подмены локальными при офлайне) либо локальные рекорды во вкладке «Мои рекорды»
        public async Task LoadScoresAsync()
        {
            int seq = ++_loadSequence;
            IsLoading = true;

            try
            {
                var culture = _localization?.CurrentCulture ?? CultureInfo.CurrentCulture;

                if (_onlineService != null && IsOnlineTabSelected)
                {
                    await QueueBestLocalScoreIfNeededAsync();
                    if (seq != _loadSequence || !IsOnlineTabSelected) return;

                    var snapshot = await _onlineService.GetLeaderboardAsync(50);
                    if (seq != _loadSequence || !IsOnlineTabSelected) return;

                    if (snapshot != null && snapshot.IsOnline)
                    {
                        IsOfflineOnlineTab = false;
                        ApplyOnlineSnapshot(snapshot, culture);
                        if (_profile != null && !_profile.HasCallsign && !_callsignPromptSkipped)
                        {
                            CallsignDraft = string.Empty;
                            CallsignError = string.Empty;
                            IsCallsignPromptVisible = true;
                        }
                        return;
                    }

                    ApplyOfflineOnlineTabState();
                    return;
                }

                IsOnlineMode = false;
                IsOfflineOnlineTab = false;
                StatusText = string.Empty;
                await LoadLocalScoresInternalAsync(culture, seq);
            }
            finally
            {
                if (seq == _loadSequence)
                {
                    IsLoading = false;
                }
            }
        }

        private void ApplyOfflineOnlineTabState()
        {
            Scores.Clear();
            HasScores = false;
            HasPinnedMyEntry = false;
            PinnedMyEntry = null;
            MyRankText = "—";
            BestScoreText = "—";
            TotalRunsText = "—";
            IsOnlineMode = false;
            IsOfflineOnlineTab = true;
            StatusText = Loc("Scores_OfflineStatus", "Нет сети — мировой топ недоступен");
        }

        public async Task SaveCallsignAndReloadAsync()
        {
            string normalized = PlayerProfileService.NormalizeCallsign(CallsignDraft);
            if (normalized.Length < 2)
            {
                CallsignError = Loc("Settings_CallsignTooShort", "Минимум 2 символа");
                RequestCallsignErrorShake?.Invoke();
                return;
            }

            string current = _profile?.PlayerCallsign ?? string.Empty;
            if (string.Equals(current, normalized, StringComparison.Ordinal))
            {
                IsCallsignPromptVisible = false;
                return;
            }

            if (_profile != null &&
                _profile.HasCallsign &&
                !string.Equals(current, normalized, StringComparison.OrdinalIgnoreCase) &&
                !_profile.CanChangeCallsign)
            {
                CallsignError = Loc("Scores_CallsignLimitReached", "Лимит смены позывного исчерпан");
                RequestCallsignErrorShake?.Invoke();
                return;
            }

            _profile?.SetCallsign(normalized);
            OnPropertyChanged(nameof(CanChangeCallsign));
            OnPropertyChanged(nameof(ShowCallsignLimitWarning));
            OnPropertyChanged(nameof(CallsignA11yName));
            IsCallsignPromptVisible = false;

            if (_onlineService != null)
            {
                await _onlineService.UpdatePlayerNameAsync(normalized);
                await LoadScoresAsync();
            }
        }

        public void AddScore(int score, int wave)
        {
            var culture = _localization?.CurrentCulture ?? CultureInfo.CurrentCulture;
            Scores.Add(CreateLocalItem(Scores.Count + 1, score, Math.Max(1, wave), FormatDate(DateTime.UtcNow.ToString("o"), culture), culture));
            HasScores = Scores.Count > 0;
            TotalRunsText = Scores.Count.ToString("N0", culture);
        }

        private async Task QueueBestLocalScoreIfNeededAsync()
        {
            if (_profile == null || _scoreService == null || !_profile.HasCallsign)
            {
                return;
            }

            if (_profile.LastSyncedBestScore > 0 || _profile.PendingSyncScore > 0)
            {
                return;
            }

            try
            {
                var topLocal = await _scoreService.GetTopScoresAsync(1);
                if (topLocal != null && topLocal.Count > 0 && topLocal[0].Score > 0)
                {
                    _profile.QueueScoreForSync(topLocal[0].Score, Math.Max(1, topLocal[0].Wave));
                }
            }
            catch
            {
                // Игнорируем ошибку чтения локального рекорда
            }
        }

        private void ApplyOnlineSnapshot(OnlineLeaderboardSnapshot snapshot, CultureInfo culture)
        {
            IsOnlineMode = true;
            Scores.Clear();

            if (snapshot.TopEntries != null)
            {
                foreach (var entry in snapshot.TopEntries)
                {
                    Scores.Add(CreateOnlineItem(entry, culture));
                }
            }

            int bestScore = snapshot.CurrentPlayerEntry?.Score ?? 0;
            if (bestScore == 0 && _profile != null)
            {
                bestScore = Math.Max(_profile.LastSyncedBestScore, _profile.PendingSyncScore);
            }

            MyRankText = snapshot.CurrentPlayerEntry != null && snapshot.CurrentPlayerEntry.Rank > 0
                ? $"#{snapshot.CurrentPlayerEntry.Rank}"
                : "—";
            BestScoreText = bestScore.ToString("N0", culture);
            TotalRunsText = Scores.Count.ToString("N0", culture);
            HasScores = Scores.Count > 0;

            bool currentInTop = snapshot.TopEntries != null && snapshot.TopEntries.Any(e => e.IsCurrentPlayer);
            if (!currentInTop && snapshot.CurrentPlayerEntry != null && snapshot.CurrentPlayerEntry.Rank > 0)
            {
                PinnedMyEntry = CreateOnlineItem(snapshot.CurrentPlayerEntry, culture);
                HasPinnedMyEntry = true;
            }
            else
            {
                PinnedMyEntry = null;
                HasPinnedMyEntry = false;
            }

            string callsign = _profile != null && _profile.HasCallsign
                ? _profile.PlayerCallsign
                : Loc("Scores_CallsignNotSet", "не задан");
            StatusText = string.Format(culture, Loc("Scores_OnlineStatusFormat", "Мировой топ • Позывной: {0}"), callsign);
        }

        private async Task LoadLocalScoresInternalAsync(CultureInfo culture, int seq)
        {
            List<ScoreRecord> records = null;
            if (_scoreService != null)
            {
                records = await _scoreService.GetTopScoresAsync(20);
            }

            if (seq != _loadSequence || IsOnlineTabSelected)
            {
                return;
            }

            Scores.Clear();
            HasPinnedMyEntry = false;
            PinnedMyEntry = null;
            MyRankText = "—";
            int bestScore = 0;

            if (records != null && records.Count > 0)
            {
                int rank = 1;
                foreach (var r in records)
                {
                    if (r.Score > bestScore)
                    {
                        bestScore = r.Score;
                    }

                    Scores.Add(CreateLocalItem(rank, r.Score, Math.Max(1, r.Wave), FormatDate(r.DateUtc, culture), culture));
                    rank++;
                }
            }

            BestScoreText = bestScore.ToString("N0", culture);
            TotalRunsText = Scores.Count.ToString("N0", culture);
            HasScores = Scores.Count > 0;
        }

        private ScoreItem CreateOnlineItem(OnlineLeaderboardEntry entry, CultureInfo culture)
        {
            string waveFormat = _localization?.GetString("Scores_WaveFormat") ?? "Волна {0}";
            string waveText = string.Format(culture, waveFormat, Math.Max(1, entry.Wave));
            string youSuffix = entry.IsCurrentPlayer ? $" ({Loc("Scores_YouBadge", "Вы")})" : string.Empty;
            string name = string.IsNullOrWhiteSpace(entry.PlayerName) ? Loc("Scores_DefaultPilot", "Пилот") : entry.PlayerName;
            string scoreStr = entry.Score.ToString("N0", culture);

            return new ScoreItem
            {
                Rank = entry.Rank,
                Score = entry.Score,
                Wave = Math.Max(1, entry.Wave),
                PlayerName = name,
                IsCurrentPlayer = entry.IsCurrentPlayer,
                RankText = $"#{entry.Rank}",
                ScoreText = scoreStr,
                WaveText = waveText,
                DateText = scoreStr,
                PrimaryLabel = $"{name}{youSuffix}",
                SecondaryLabel = waveText,
                RankColor = GetRankColor(entry.Rank),
                RankTextColor = GetRankTextColor(entry.Rank)
            };
        }

        private ScoreItem CreateLocalItem(int rank, int score, int wave, string dateText, CultureInfo culture)
        {
            string waveFormat = _localization?.GetString("Scores_WaveFormat") ?? "Волна {0}";
            string scoreStr = score.ToString("N0", culture);
            string waveText = string.Format(culture, waveFormat, wave);

            return new ScoreItem
            {
                Rank = rank,
                Score = score,
                Wave = wave,
                RankText = $"#{rank}",
                ScoreText = scoreStr,
                WaveText = waveText,
                DateText = dateText,
                PrimaryLabel = scoreStr,
                SecondaryLabel = waveText,
                RankColor = GetRankColor(rank),
                RankTextColor = GetRankTextColor(rank)
            };
        }

        private string FormatDate(string dateUtc, CultureInfo culture)
        {
            if (DateTime.TryParse(dateUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime dt))
            {
                return dt.ToLocalTime().ToString("d", culture);
            }
            return string.Empty;
        }

        private static Color GetRankColor(int rank)
        {
            if (rank == 1) return Color.FromHex("#F5B700");
            if (rank == 2) return Color.FromHex("#9FB0C4");
            if (rank == 3) return Color.FromHex("#CD7F32");
            return Color.FromHex("#1F6FEB");
        }

        private static Color GetRankTextColor(int rank) =>
            rank >= 1 && rank <= 3 ? Color.FromHex("#16202A") : Color.White;

        private string Loc(string key, string fallback)
        {
            string value = _localization?.GetString(key);
            return string.IsNullOrEmpty(value) ? fallback : value;
        }
    }
}
