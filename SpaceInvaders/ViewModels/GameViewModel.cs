using System;
using System.ComponentModel;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Input;
using SkiaSharp;
using SpaceInvaders.Models;
using SpaceInvaders.Rendering;
using SpaceInvaders.Services;
using Xamarin.Essentials;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Модель представления игрового поля: цикл кадров, пауза, автосохранение черновика и управление
    public class GameViewModel : BaseViewModel
    {
        private static double CountdownStepDuration => BalanceService.Current.Config.Timings.CountdownStepDurationSeconds;

        private readonly LocalizationResourceManager _loc = LocalizationResourceManager.Instance;
        private readonly IScoreService _scoreService;
        private readonly IOnlineLeaderboardService _onlineLeaderboard;
        private readonly IKeyboardService _keyboard;
        private readonly IDatabaseService _database;
        private readonly PlayerFlightController _flight = new PlayerFlightController();
        private readonly DialogController _dialog = new DialogController();
        private readonly FrameLoop _loop;

        public Player Player { get; }
        public GameRenderer Renderer { get; }
        public TutorialDirector Director { get; }
        public bool IsTutorial { get; }

        public event Action RequestInvalidateSurface;
        public event Action RequestScorePulse;
        public event Action RequestOpenEpilogue;
        public event Action RequestRestartTutorialFromIntro;
        public event Action RequestGoToMainMenu;
        public event Action RequestOpenSettings;
        public event Action RequestOpenDebugMenu;
        public event Action<int, int, bool> RequestOpenResults;

        private bool _isPaused;
        private bool _isRestartConfirmVisible;
        private bool _isCountingDown;
        private bool _isGameOver;
        private bool _isTutorialCompletedModal;
        private bool _pendingTutorialCompletedModal;
        private bool _startedFromDebug;
        private bool _lastRunIsNewRecord;
        private double _countdownRemaining;
        private string _currentDialogKey;
        private bool _keyboardSubscribed;
        private bool _keyLeftHeld;
        private bool _keyRightHeld;
        private bool _keyFireHeld;
        private bool _useOnScreenButtons;
        private OnScreenControlState _onScreenControls;
        private int _targetScore;
        private double _displayedScoreValue;
        private int _lastFormattedScore = -1;
        private string _scoreText = "0";

        public bool IsArriving => _flight.IsArriving;
        public int EngineUpgradeLevel => _flight.EngineUpgradeLevel;

        public bool UseOnScreenButtons
        {
            get => _useOnScreenButtons;
            private set
            {
                if (SetProperty(ref _useOnScreenButtons, value))
                {
                    OnPropertyChanged(nameof(ShowOnScreenButtons));
                }
            }
        }

        public bool ShowOnScreenButtons =>
            UseOnScreenButtons && ShowPauseButton && !_flight.IsArriving;

        public bool IsPaused
        {
            get => _isPaused;
            private set
            {
                if (SetProperty(ref _isPaused, value))
                {
                    if (!value && _isRestartConfirmVisible)
                    {
                        IsRestartConfirmVisible = false;
                    }
                    OnPropertyChanged(nameof(ShowPauseButton));
                    OnPropertyChanged(nameof(ShowDialogBar));
                    OnPropertyChanged(nameof(ShowOnScreenButtons));
                }
            }
        }

        public bool IsRestartConfirmVisible
        {
            get => _isRestartConfirmVisible;
            private set => SetProperty(ref _isRestartConfirmVisible, value);
        }

        public bool IsCountingDown
        {
            get => _isCountingDown;
            private set
            {
                if (SetProperty(ref _isCountingDown, value))
                {
                    OnPropertyChanged(nameof(ShowPauseButton));
                    OnPropertyChanged(nameof(ShowDialogBar));
                    OnPropertyChanged(nameof(ShowOnScreenButtons));
                    OnPropertyChanged(nameof(TopHudOpacity));
                }
            }
        }

        public bool IsGameOver
        {
            get => _isGameOver;
            private set
            {
                if (SetProperty(ref _isGameOver, value))
                {
                    OnPropertyChanged(nameof(ShowPauseButton));
                    OnPropertyChanged(nameof(ShowDialogBar));
                    OnPropertyChanged(nameof(ShowResultsButton));
                    OnPropertyChanged(nameof(ShowOnScreenButtons));
                }
            }
        }

        public bool IsTutorialCompletedModal
        {
            get => _isTutorialCompletedModal;
            private set
            {
                if (SetProperty(ref _isTutorialCompletedModal, value))
                {
                    OnPropertyChanged(nameof(ShowPauseButton));
                    OnPropertyChanged(nameof(IsPauseButtonVisible));
                    OnPropertyChanged(nameof(ShowDialogBar));
                    OnPropertyChanged(nameof(ShowOnScreenButtons));
                }
            }
        }

        public string DialogText => _dialog.VisibleText;
        public bool IsDialogVisible => _dialog.IsVisible;
        public SlideMood DialogMood => _dialog.Mood;

        public bool ShowPauseButton =>
            !_isPaused && !_isCountingDown && !_isGameOver && !_isTutorialCompletedModal &&
            Director.Stage != TutorialStage.Hyperjump &&
            Director.Stage != TutorialStage.Completed;

        // Шестерёнка остаётся видимой (под затемнением и неактивной) на паузе, отсчёте и Game Over
        public bool IsPauseButtonVisible =>
            !_isTutorialCompletedModal &&
            Director.Stage != TutorialStage.Hyperjump &&
            Director.Stage != TutorialStage.Completed;

        public bool ShowScoreCounter => !IsTutorial;

        public double TopHudOpacity => IsCountingDown ? 0.42 : 1.0;

        public string ScoreText
        {
            get => _scoreText;
            private set => SetProperty(ref _scoreText, value);
        }

        public bool ShowDialogBar =>
            _dialog.IsVisible && !_isPaused && !_isCountingDown && !_isGameOver && !_isTutorialCompletedModal;

        public bool ShowResultsButton => !IsTutorial && IsGameOver;
        public bool HighlightPauseButton => ShowPauseButton && Director.HighlightPauseButton;
        public bool ShowDebugButton => DebugSettings.Enabled;

        public string SpeakerName => _loc["Story_Speaker_Ares"];
        public string PauseTitle => _loc["Game_Pause_Title"];
        public string ResumeText => _loc["Game_Pause_Resume"];
        public string RestartText => _loc["Game_Pause_Restart"];
        public string SettingsText => _loc["Game_Pause_Settings"];
        public string DebugMenuText => _loc["Menu_DebugMenu"];
        public string MainMenuText => _loc["Game_Pause_MainMenu"];
        public string GameOverTitle => _loc["Game_Over_Title"];
        public string GameOverSubtitle => _loc[IsTutorial ? "Game_Over_Subtitle" : "Game_Over_Arcade_Subtitle"];
        public string RetryText => _loc[IsTutorial ? "Game_Over_Retry" : "Game_Over_Arcade_Retry"];
        public string ResultsText => _loc["Game_Over_Results"];
        public string TutorialDoneTitle => _loc["Tutorial_Done_Title"];
        public string TutorialDoneSubtitle => _loc["Tutorial_Done_Subtitle"];
        public string TutorialDoneMainMenu => _loc["Tutorial_Done_MainMenu"];
        public string ConfirmRestartTitle => _loc["Game_ConfirmRestartTitle"];
        public string ConfirmRestartBody => IsTutorial
            ? _loc["Game_ConfirmRestartTutorialBody"]
            : string.Format(_loc["Game_ConfirmRestartEndlessBodyFormat"], Math.Max(1, Director.ArcadeWaveNumber), Director.Score);
        public string ConfirmRestartStartText => _loc["Menu_ConfirmNewGameStart"];
        public string ConfirmRestartCancelText => _loc["Menu_ConfirmCancel"];

        public ICommand PauseCommand { get; }
        public ICommand ResumeCommand { get; }
        public ICommand RestartFromPauseCommand { get; }
        public ICommand ConfirmRestartCommand { get; }
        public ICommand CancelRestartCommand { get; }
        public ICommand OpenSettingsCommand { get; }
        public ICommand OpenDebugMenuCommand { get; }
        public ICommand MainMenuCommand { get; }
        public ICommand RetryCommand { get; }
        public ICommand OpenResultsCommand { get; }

        public GameViewModel() : this(true, false)
        {
        }

        public GameViewModel(bool isTutorial, bool showCompletionModal = false)
            : this(
                isTutorial,
                showCompletionModal,
                App.GetService<IScoreService>(),
                App.GetService<IKeyboardService>(),
                App.GetService<IDatabaseService>(),
                App.GetService<IOnlineLeaderboardService>())
        {
        }

        public GameViewModel(
            bool isTutorial,
            bool showCompletionModal,
            IScoreService scoreService,
            IKeyboardService keyboardService,
            IDatabaseService databaseService = null,
            IOnlineLeaderboardService onlineLeaderboard = null)
        {
            IsTutorial = isTutorial;
            _scoreService = scoreService;
            _keyboard = keyboardService;
            _database = databaseService;
            _onlineLeaderboard = onlineLeaderboard;
            _loop = new FrameLoop(OnFrameTick);
            _loc.PropertyChanged += OnLocalizationChanged;
            Title = _loc["Menu_NewGame"];
            RefreshControlScheme();

            var ships = BalanceService.Current.Config.ShipsAndWeapons;
            var profile = isTutorial ? ships.Vanguard : ships.Swift1;

            double startX = (GameConfig.VirtualWidth - GameConfig.PlayerWidth) / 2;
            double startY = GameConfig.PlayerStartY;
            Player = new Player(startX, startY, GameConfig.PlayerWidth, GameConfig.PlayerHeight, profile.BaseSpeed, profile.MaxHp, profile.MaxShield);
            _flight.InitializeAtStart(Player);
            _flight.SetEngineUpgradeLevel(Player, profile.EngineUpgradeLevel);

            Renderer = new GameRenderer(profile.Sprite);

            Director = new TutorialDirector();
            Director.OnDialogChanged += HandleDialogChanged;
            Director.OnTutorialCompleted += HandleTutorialCompleted;
            Director.OnPlayerDestroyed += HandlePlayerDestroyed;

            PauseCommand = new Command(OnPausePressed);
            ResumeCommand = new Command(OnResumePressed);
            RestartFromPauseCommand = new Command(OnRestartFromPausePressed);
            ConfirmRestartCommand = new Command(async () => await ConfirmRestartFromPauseAsync());
            CancelRestartCommand = new Command(() => IsRestartConfirmVisible = false);
            OpenSettingsCommand = new Command(() => RequestOpenSettings?.Invoke());
            OpenDebugMenuCommand = new Command(() => RequestOpenDebugMenu?.Invoke());
            MainMenuCommand = new Command(() =>
            {
                _loc.PropertyChanged -= OnLocalizationChanged;
                StopGameLoop();
                RequestGoToMainMenu?.Invoke();
            });
            RetryCommand = new Command(OnRetryPressed);
            OpenResultsCommand = new Command(() =>
            {
                StopGameLoop();
                RequestOpenResults?.Invoke(Director.Score, Math.Max(1, Director.ArcadeWaveNumber), _lastRunIsNewRecord);
            });

            _pendingTutorialCompletedModal = !isTutorial && showCompletionModal;
            Director.Reset(Player, isTutorial, deferArcadeStart: _pendingTutorialCompletedModal);
            SyncScoreImmediate();
        }

        public void RefreshControlScheme()
        {
            try
            {
                string scheme = Preferences.Get(GameConfig.ControlSchemeKey, GameConfig.ControlSchemeTouch);
                UseOnScreenButtons = scheme == GameConfig.ControlSchemeButtons;
            }
            catch
            {
                UseOnScreenButtons = false;
            }
        }

        public void SetOnScreenControls(OnScreenControlState state)
        {
            if (_flight.IsArriving || _isPaused || _isCountingDown || _isGameOver ||
                Director.Stage == TutorialStage.Hyperjump)
            {
                _onScreenControls = default;
                return;
            }

            _onScreenControls = state;
            if (state.LeftHeld || state.RightHeld || state.FireHeld)
            {
                Director.NotifyTouchInput();
            }
        }

        public void ResetOnScreenControls()
        {
            _onScreenControls = default;
        }

        public async Task<bool> TryRestoreDraftAsync()
        {
            if (_database == null) return false;

            try
            {
                var draft = await _database.GetDraftAsync(IsTutorial);
                if (!GameDraftSerializer.TryDeserialize(draft, out var payload))
                {
                    return false;
                }

                if (payload.IsTutorial != IsTutorial)
                {
                    return false;
                }

                _startedFromDebug = false;
                Director.RestoreDraftPayload(payload, Player);
                SyncScoreImmediate();
                _flight.InitializeAtStart(Player);
                StartCountdown();

                if (string.IsNullOrEmpty(Director.CurrentDialogKey) || Director.DialogVisibleTimer <= 0)
                {
                    _currentDialogKey = null;
                    _dialog.Clear();
                    NotifyDialogProperties();
                }

                Renderer.SetArrivalEffects(0f, 1.0f, 0f);
                OnPropertyChanged(nameof(ShowPauseButton));
                OnPropertyChanged(nameof(IsPauseButtonVisible));
                OnPropertyChanged(nameof(ShowDialogBar));
                OnPropertyChanged(nameof(ShowOnScreenButtons));
                OnPropertyChanged(nameof(TopHudOpacity));
                RequestInvalidateSurface?.Invoke();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task SaveDraftAsync()
        {
            if (_database == null ||
                _startedFromDebug ||
                _isGameOver ||
                _isTutorialCompletedModal ||
                _pendingTutorialCompletedModal ||
                !Player.IsAlive ||
                Director.Stage == TutorialStage.Hyperjump ||
                Director.Stage == TutorialStage.Completed)
            {
                return;
            }

            try
            {
                int diff = (int)GetConfiguredDifficulty();
                var payload = Director.ExportDraftPayload(Player, diff);
                var draft = GameDraftSerializer.Serialize(payload);
                if (draft != null)
                {
                    await _database.SaveDraftAsync(draft);
                }
            }
            catch
            {
            }
        }

        public async Task DeleteDraftAsync()
        {
            if (_database == null) return;
            try
            {
                await _database.DeleteDraftAsync(IsTutorial);
            }
            catch
            {
            }
        }

        private void OnLocalizationChanged(object sender, PropertyChangedEventArgs e)
        {
            if (string.IsNullOrEmpty(e.PropertyName))
            {
                RefreshLocalizedTexts();
            }
        }

        private void RefreshLocalizedTexts()
        {
            if (_dialog.IsVisible && !string.IsNullOrEmpty(_currentDialogKey))
            {
                bool wasTyping = _dialog.IsTyping;
                _dialog.Start(_loc[_currentDialogKey], _dialog.Mood);
                if (!wasTyping)
                {
                    _dialog.Complete();
                }
                NotifyDialogProperties();
            }

            OnPropertyChanged(nameof(SpeakerName));
            OnPropertyChanged(nameof(PauseTitle));
            OnPropertyChanged(nameof(ResumeText));
            OnPropertyChanged(nameof(RestartText));
            OnPropertyChanged(nameof(SettingsText));
            OnPropertyChanged(nameof(DebugMenuText));
            OnPropertyChanged(nameof(MainMenuText));
            OnPropertyChanged(nameof(GameOverTitle));
            OnPropertyChanged(nameof(GameOverSubtitle));
            OnPropertyChanged(nameof(RetryText));
            OnPropertyChanged(nameof(ResultsText));
            OnPropertyChanged(nameof(TutorialDoneTitle));
            OnPropertyChanged(nameof(TutorialDoneSubtitle));
            OnPropertyChanged(nameof(ConfirmRestartTitle));
            OnPropertyChanged(nameof(ConfirmRestartBody));
            OnPropertyChanged(nameof(ConfirmRestartStartText));
            OnPropertyChanged(nameof(ConfirmRestartCancelText));
            OnPropertyChanged(nameof(TutorialDoneMainMenu));
            RefreshScoreTextIfChanged(_lastFormattedScore < 0 ? Math.Max(0, Director.Score) : _lastFormattedScore, force: true);
        }

        private void HandleDialogChanged(string key, SlideMood mood)
        {
            _currentDialogKey = key;
            _dialog.Start(_loc[key], mood);
            NotifyDialogProperties();
        }

        private void NotifyDialogProperties()
        {
            OnPropertyChanged(nameof(DialogText));
            OnPropertyChanged(nameof(DialogMood));
            OnPropertyChanged(nameof(IsDialogVisible));
            OnPropertyChanged(nameof(ShowDialogBar));
        }

        private async void HandleTutorialCompleted()
        {
            await DeleteDraftAsync();
            _loc.PropertyChanged -= OnLocalizationChanged;
            StopGameLoop();
            OnPropertyChanged(nameof(ShowPauseButton));
            OnPropertyChanged(nameof(IsPauseButtonVisible));
            OnPropertyChanged(nameof(ShowOnScreenButtons));
            RequestOpenEpilogue?.Invoke();
        }

        private async void HandlePlayerDestroyed()
        {
            _flight.ReleaseTouch();
            ResetKeyboardInput();
            ResetOnScreenControls();
            SyncScoreImmediate();
            _lastRunIsNewRecord = false;

            if (!IsTutorial && !_startedFromDebug && _scoreService != null && Director.Score > 0)
            {
                int finalScore = Director.Score;
                int finalWave = Math.Max(1, Director.ArcadeWaveNumber);
                int prevBest = _scoreService.SessionBestScore;
                var top = await _scoreService.GetTopScoresAsync(1);
                if (top != null && top.Count > 0 && top[0].Score > prevBest)
                {
                    prevBest = top[0].Score;
                }

                _lastRunIsNewRecord = finalScore > prevBest;
                await _scoreService.SaveGameScoreAsync(finalScore, finalWave, GetConfiguredDifficulty());
                SubmitOnlineBestInBackground(finalScore, finalWave);
            }

            await DeleteDraftAsync();
            IsGameOver = true;
        }

        private async void SubmitOnlineBestInBackground(int score, int wave)
        {
            if (_onlineLeaderboard == null || score <= 0) return;

            try
            {
                await _onlineLeaderboard.SubmitScoreAsync(score, wave);
            }
            catch
            {
                // Не мешаем завершению боя при отсутствии сети; рекорд остался в очереди на синхронизацию
            }
        }

        private void OnPausePressed()
        {
            if (!ShowPauseButton) return;
            _flight.ReleaseTouch();
            ResetKeyboardInput();
            ResetOnScreenControls();
            SyncScoreImmediate();
            IsPaused = true;
        }

        private void OnResumePressed()
        {
            if (!IsPaused) return;
            RefreshControlScheme();
            IsPaused = false;
            StartCountdown();
        }

        private void StartCountdown()
        {
            _countdownRemaining = CountdownStepDuration * 3.0;
            IsCountingDown = true;
        }

        private void OnRestartFromPausePressed()
        {
            if (!IsPaused) return;
            OnPropertyChanged(nameof(ConfirmRestartBody));
            IsRestartConfirmVisible = true;
        }

        private async Task ConfirmRestartFromPauseAsync()
        {
            IsRestartConfirmVisible = false;
            _startedFromDebug = false;
            await DeleteDraftAsync();
            if (IsTutorial)
            {
                _loc.PropertyChanged -= OnLocalizationChanged;
                StopGameLoop();
                RequestRestartTutorialFromIntro?.Invoke();
                return;
            }
            OnRetryPressed();
        }

        public void RetryFromResults()
        {
            OnRetryPressed();
        }

        private async void OnRetryPressed()
        {
            _startedFromDebug = false;
            _lastRunIsNewRecord = false;
            await DeleteDraftAsync();

            IsGameOver = false;
            IsRestartConfirmVisible = false;
            IsPaused = false;
            IsCountingDown = false;
            ResetKeyboardInput();
            ResetOnScreenControls();
            _currentDialogKey = null;
            _dialog.Clear();
            NotifyDialogProperties();

            Director.Reset(Player, IsTutorial);
            SyncScoreImmediate();
            OnPropertyChanged(nameof(IsPauseButtonVisible));
            OnPropertyChanged(nameof(TopHudOpacity));
            StartArrivalAnimation();
            StartGameLoop();
        }

        public void RefreshDebugState()
        {
            OnPropertyChanged(nameof(ShowDebugButton));
            RefreshControlScheme();
            RefreshLocalizedTexts();
        }

        public void JumpToMoment(DebugMoment moment)
        {
            _startedFromDebug = true;
            IsRestartConfirmVisible = false;
            IsPaused = false;
            IsCountingDown = false;
            IsGameOver = false;
            IsTutorialCompletedModal = false;
            _pendingTutorialCompletedModal = false;
            _countdownRemaining = 0;

            ResetKeyboardInput();
            ResetOnScreenControls();
            _flight.ResetForJump(Player);
            _currentDialogKey = null;
            _dialog.Clear();
            NotifyDialogProperties();

            Director.DebugJumpTo(moment, Player);

            if (moment == DebugMoment.TutorialCompleted)
            {
                IsTutorialCompletedModal = true;
            }

            SyncScoreImmediate();
            OnPropertyChanged(nameof(ShowPauseButton));
            OnPropertyChanged(nameof(IsPauseButtonVisible));
            OnPropertyChanged(nameof(ShowDialogBar));
            OnPropertyChanged(nameof(HighlightPauseButton));
            OnPropertyChanged(nameof(ShowOnScreenButtons));
            OnPropertyChanged(nameof(TopHudOpacity));

            Renderer.SetArrivalEffects(0f, 1.0f, 0f);
            RequestInvalidateSurface?.Invoke();
        }

        public void TriggerAutoPause()
        {
            if (_isGameOver || _isTutorialCompletedModal || Director.Stage == TutorialStage.Hyperjump || Director.Stage == TutorialStage.Completed)
            {
                return;
            }

            _flight.ReleaseTouch();
            ResetKeyboardInput();
            ResetOnScreenControls();
            SyncScoreImmediate();
            IsCountingDown = false;
            IsPaused = true;
        }

        public void SetEngineUpgradeLevel(int level) => _flight.SetEngineUpgradeLevel(Player, level);
        public void SetPlayerMaxSpeed(double speed) => _flight.SetMaxSpeed(Player, speed);

        public void StartArrivalAnimation()
        {
            _flight.StartArrival(Player, Renderer);
            OnPropertyChanged(nameof(ShowOnScreenButtons));
        }

        public void StartGameLoop()
        {
            SubscribeKeyboard();
            _loop.Start();
        }

        public void StopGameLoop()
        {
            _loop.Stop();
            UnsubscribeKeyboard();
            ResetKeyboardInput();
            ResetOnScreenControls();
        }

        private void SubscribeKeyboard()
        {
            if (_keyboard == null || _keyboardSubscribed)
            {
                return;
            }

            _keyboardSubscribed = true;
            _keyboard.OnLeftKeyDown += OnKeyLeftDown;
            _keyboard.OnLeftKeyUp += OnKeyLeftUp;
            _keyboard.OnRightKeyDown += OnKeyRightDown;
            _keyboard.OnRightKeyUp += OnKeyRightUp;
            _keyboard.OnFireKeyDown += OnKeyFireDown;
            _keyboard.OnFireKeyUp += OnKeyFireUp;
            _keyboard.OnPauseKeyDown += OnKeyPauseDown;
        }

        private void UnsubscribeKeyboard()
        {
            if (_keyboard == null || !_keyboardSubscribed)
            {
                return;
            }

            _keyboardSubscribed = false;
            _keyboard.OnLeftKeyDown -= OnKeyLeftDown;
            _keyboard.OnLeftKeyUp -= OnKeyLeftUp;
            _keyboard.OnRightKeyDown -= OnKeyRightDown;
            _keyboard.OnRightKeyUp -= OnKeyRightUp;
            _keyboard.OnFireKeyDown -= OnKeyFireDown;
            _keyboard.OnFireKeyUp -= OnKeyFireUp;
            _keyboard.OnPauseKeyDown -= OnKeyPauseDown;
        }

        private void ResetKeyboardInput()
        {
            _keyLeftHeld = false;
            _keyRightHeld = false;
            _keyFireHeld = false;
        }

        private void OnKeyLeftDown() => _keyLeftHeld = true;
        private void OnKeyLeftUp() => _keyLeftHeld = false;
        private void OnKeyRightDown() => _keyRightHeld = true;
        private void OnKeyRightUp() => _keyRightHeld = false;
        private void OnKeyFireDown() => _keyFireHeld = true;
        private void OnKeyFireUp() => _keyFireHeld = false;

        private void OnKeyPauseDown()
        {
            if (IsPaused)
            {
                OnResumePressed();
            }
            else if (ShowPauseButton)
            {
                OnPausePressed();
            }
        }

        public void StepSimulation(double dt) => StepFrame(dt);

        private void OnFrameTick(double dt)
        {
            StepFrame(dt);
            RequestInvalidateSurface?.Invoke();
        }

        private void StepFrame(double dt)
        {
            if (IsPaused) return;

            if (IsCountingDown)
            {
                _countdownRemaining -= dt;
                if (_countdownRemaining <= 0)
                {
                    _countdownRemaining = 0;
                    IsCountingDown = false;
                }
                return;
            }

            if (IsGameOver || IsTutorialCompletedModal)
            {
                Renderer.Update(dt, null);
                return;
            }

            int moveDir = ((_keyRightHeld || _onScreenControls.RightHeld) ? 1 : 0)
                        - ((_keyLeftHeld || _onScreenControls.LeftHeld) ? 1 : 0);
            bool fireHeld = _keyFireHeld || _onScreenControls.FireHeld;

            if (moveDir != 0 || fireHeld)
            {
                Director.NotifyTouchInput();
            }

            if (_flight.IsArriving)
            {
                if (_flight.UpdateArrival(dt, Player, Renderer))
                {
                    OnPropertyChanged(nameof(ShowOnScreenButtons));
                    if (_pendingTutorialCompletedModal)
                    {
                        _pendingTutorialCompletedModal = false;
                        _flight.ReleaseTouch();
                        IsTutorialCompletedModal = true;
                    }
                }
            }
            else if (Director.Stage == TutorialStage.Hyperjump)
            {
                float t = (float)Director.HyperjumpProgress;
                Renderer.SetArrivalEffects(1.8f, 1f + 11f * t, 1.8f * t);
            }
            else
            {
                _flight.UpdatePhysics(dt, Player, Renderer, moveDir);
            }

            if (_dialog.Update(dt, BalanceService.Current.Config.Timings.DialogCharsPerSecond))
            {
                OnPropertyChanged(nameof(DialogText));
            }

            bool touchingInControl = (_flight.IsTouching || fireHeld) && Director.Stage != TutorialStage.Hyperjump;
            bool wasHyperjumpOrCompleted = Director.Stage == TutorialStage.Hyperjump || Director.Stage == TutorialStage.Completed;
            if (!_pendingTutorialCompletedModal)
            {
                Director.Update(dt, Player, touchingInControl, _flight.IsArriving, _dialog.IsTyping);
            }
            bool isHyperjumpOrCompleted = Director.Stage == TutorialStage.Hyperjump || Director.Stage == TutorialStage.Completed;
            if (wasHyperjumpOrCompleted != isHyperjumpOrCompleted)
            {
                OnPropertyChanged(nameof(ShowPauseButton));
                OnPropertyChanged(nameof(IsPauseButtonVisible));
                OnPropertyChanged(nameof(ShowOnScreenButtons));
            }

            UpdateScoreHud(dt);

            if (_dialog.IsVisible && !_dialog.IsTyping && Director.DialogVisibleTimer <= 0)
            {
                _dialog.Hide();
                NotifyDialogProperties();
            }

            Renderer.Update(dt, Player);
        }

        private void UpdateScoreHud(double dt)
        {
            if (IsTutorial) return;

            int actualScore = Math.Max(0, Director.Score);
            if (actualScore > _targetScore)
            {
                _targetScore = actualScore;
                RequestScorePulse?.Invoke();
            }
            else if (actualScore < _targetScore)
            {
                _targetScore = actualScore;
                _displayedScoreValue = actualScore;
            }

            if (_displayedScoreValue < _targetScore)
            {
                double delta = _targetScore - _displayedScoreValue;
                double step = Math.Max(60.0, delta * 9.0) * Math.Max(0.0, dt);
                _displayedScoreValue = Math.Min(_targetScore, _displayedScoreValue + step);
                if (_targetScore - _displayedScoreValue < 0.5)
                {
                    _displayedScoreValue = _targetScore;
                }
            }

            int rounded = Math.Min(_targetScore, (int)Math.Round(_displayedScoreValue));
            RefreshScoreTextIfChanged(rounded);
        }

        private void SyncScoreImmediate()
        {
            int actualScore = Math.Max(0, Director.Score);
            _targetScore = actualScore;
            _displayedScoreValue = actualScore;
            _lastFormattedScore = -1;
            RefreshScoreTextIfChanged(actualScore);
        }

        private void RefreshScoreTextIfChanged(int displayScore, bool force = false)
        {
            if (!force && displayScore == _lastFormattedScore)
            {
                return;
            }

            _lastFormattedScore = displayScore;
            var culture = _loc.Service?.CurrentCulture ?? CultureInfo.CurrentCulture;
            ScoreText = displayScore.ToString("N0", culture);
        }

        public void NotifyTouchPressed()
        {
            if (_flight.IsArriving || _isPaused || _isCountingDown || _isGameOver ||
                Director.Stage == TutorialStage.Hyperjump)
            {
                return;
            }

            _flight.NotifyTouchPressed(Player);
            Director.NotifyTouchInput();
        }

        public void ResetMoveTarget() => _flight.ResetMoveTarget(Player);

        public void MovePlayerDelta(float dx, float dy, float canvasPixelWidth, float canvasPixelHeight)
        {
            if (_flight.IsArriving || _isPaused || _isCountingDown || _isGameOver ||
                Director.Stage == TutorialStage.Hyperjump ||
                canvasPixelWidth <= 0 || canvasPixelHeight <= 0)
            {
                return;
            }

            _flight.ApplyTouchDelta(Player, dx, dy, canvasPixelWidth);
            Director.NotifyTouchInput();
        }

        public void Draw(SKCanvas canvas, int width, int height)
        {
            int digit = 0;
            float progress = 0f;
            if (IsCountingDown && _countdownRemaining > 0)
            {
                digit = (int)Math.Ceiling(_countdownRemaining / CountdownStepDuration);
                if (digit > 3) digit = 3;
                if (digit < 1) digit = 1;

                double stepTop = digit * CountdownStepDuration;
                progress = (float)Math.Max(0, Math.Min(1, (stepTop - _countdownRemaining) / CountdownStepDuration));
            }

            Renderer.Draw(canvas, width, height, Player, Director, digit, progress, IsPaused, ShowOnScreenButtons, _onScreenControls);
        }

        private static Difficulty GetConfiguredDifficulty() => Difficulty.Normal;
    }
}
