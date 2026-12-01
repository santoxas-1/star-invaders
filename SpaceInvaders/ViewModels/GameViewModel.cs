using System;
using System.Windows.Input;
using SkiaSharp;
using SpaceInvaders.Models;
using SpaceInvaders.Rendering;
using SpaceInvaders.Services;
using Xamarin.Essentials;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Модель представления игрового поля: цикл кадров, состояния паузы/боя и координация контроллеров
    public class GameViewModel : BaseViewModel
    {
        private static double CountdownStepDuration => BalanceService.Current.Config.Timings.CountdownStepDurationSeconds;

        private readonly LocalizationResourceManager _loc = LocalizationResourceManager.Instance;
        private readonly IScoreService _scoreService;
        private readonly PlayerFlightController _flight = new PlayerFlightController();
        private readonly DialogController _dialog = new DialogController();

        public Player Player { get; }
        public GameRenderer Renderer { get; }
        public TutorialDirector Director { get; }
        public bool IsTutorial { get; }

        public event Action RequestInvalidateSurface;
        public event Action RequestOpenEpilogue;
        public event Action RequestGoToMainMenu;
        public event Action RequestOpenSettings;
        public event Action RequestOpenDebugMenu;

        private bool _isPlaying;
        private DateTime _lastFrameTime;
        private bool _isPaused;
        private bool _isCountingDown;
        private bool _isGameOver;
        private bool _isTutorialCompletedModal;
        private bool _pendingTutorialCompletedModal;
        private double _countdownRemaining;

        public bool IsArriving => _flight.IsArriving;
        public int EngineUpgradeLevel => _flight.EngineUpgradeLevel;

        public bool IsPaused
        {
            get => _isPaused;
            private set
            {
                if (SetProperty(ref _isPaused, value))
                {
                    OnPropertyChanged(nameof(ShowPauseButton));
                    OnPropertyChanged(nameof(ShowDialogBar));
                }
            }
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
                    OnPropertyChanged(nameof(ShowDialogBar));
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

        public bool ShowDialogBar =>
            _dialog.IsVisible && !_isPaused && !_isCountingDown && !_isGameOver && !_isTutorialCompletedModal;

        public bool HighlightPauseButton => ShowPauseButton && Director.HighlightPauseButton;
        public bool ShowDebugButton => DebugSettings.Enabled;

        public string SpeakerName => _loc["Story_Speaker_Ares"];
        public string PauseTitle => _loc["Game_Pause_Title"];
        public string ResumeText => _loc["Game_Pause_Resume"];
        public string SettingsText => _loc["Game_Pause_Settings"];
        public string DebugMenuText => _loc["Menu_DebugMenu"];
        public string MainMenuText => _loc["Game_Pause_MainMenu"];
        public string GameOverTitle => _loc["Game_Over_Title"];
        public string GameOverSubtitle => _loc[IsTutorial ? "Game_Over_Subtitle" : "Game_Over_Arcade_Subtitle"];
        public string RetryText => _loc[IsTutorial ? "Game_Over_Retry" : "Game_Over_Arcade_Retry"];
        public string TutorialDoneTitle => _loc["Tutorial_Done_Title"];
        public string TutorialDoneSubtitle => _loc["Tutorial_Done_Subtitle"];
        public string TutorialDoneContinue => _loc["Tutorial_Done_Continue"];
        public string TutorialDoneMainMenu => _loc["Tutorial_Done_MainMenu"];

        public ICommand PauseCommand { get; }
        public ICommand ResumeCommand { get; }
        public ICommand OpenSettingsCommand { get; }
        public ICommand OpenDebugMenuCommand { get; }
        public ICommand MainMenuCommand { get; }
        public ICommand RetryCommand { get; }
        public ICommand ContinueCommand { get; }

        public GameViewModel() : this(true, false)
        {
        }

        public GameViewModel(bool isTutorial, bool showCompletionModal = false)
        {
            IsTutorial = isTutorial;
            _scoreService = App.GetService<IScoreService>();
            Title = "Игра";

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
            OpenSettingsCommand = new Command(() => RequestOpenSettings?.Invoke());
            OpenDebugMenuCommand = new Command(() => RequestOpenDebugMenu?.Invoke());
            MainMenuCommand = new Command(() => RequestGoToMainMenu?.Invoke());
            RetryCommand = new Command(OnRetryPressed);
            ContinueCommand = new Command(OnContinuePressed);

            _pendingTutorialCompletedModal = !isTutorial && showCompletionModal;
            Director.Reset(Player, isTutorial, deferArcadeStart: _pendingTutorialCompletedModal);
        }

        private void HandleDialogChanged(string key, SlideMood mood)
        {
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

        private void HandleTutorialCompleted()
        {
            Preferences.Set(GameConfig.TutorialCompletedKey, true);
            StopGameLoop();
            OnPropertyChanged(nameof(ShowPauseButton));
            RequestOpenEpilogue?.Invoke();
        }

        private async void HandlePlayerDestroyed()
        {
            _flight.ReleaseTouch();
            IsGameOver = true;

            if (!IsTutorial && _scoreService != null && Director.Score > 0)
            {
                string diffStr = Preferences.Get("difficulty", "Normal");
                var diff = diffStr == "Easy" ? Difficulty.Easy : (diffStr == "Hard" ? Difficulty.Hard : Difficulty.Normal);
                await _scoreService.SaveGameScoreAsync(Director.Score, Math.Max(1, Director.ArcadeWaveNumber), diff);
            }
        }

        private void OnPausePressed()
        {
            if (!ShowPauseButton) return;
            _flight.ReleaseTouch();
            IsPaused = true;
        }

        private void OnResumePressed()
        {
            if (!IsPaused) return;
            IsPaused = false;
            _countdownRemaining = CountdownStepDuration * 3.0;
            IsCountingDown = true;
        }

        private void OnRetryPressed()
        {
            IsGameOver = false;
            IsPaused = false;
            IsCountingDown = false;
            _dialog.Clear();
            NotifyDialogProperties();

            Director.Reset(Player, IsTutorial);
            StartArrivalAnimation();
            StartGameLoop();
        }

        private void OnContinuePressed()
        {
            if (!IsTutorialCompletedModal) return;
            _flight.ReleaseTouch();
            IsTutorialCompletedModal = false;
            Director.Reset(Player, false, deferArcadeStart: false);
        }

        public void RefreshDebugState() => OnPropertyChanged(nameof(ShowDebugButton));

        public void JumpToMoment(DebugMoment moment)
        {
            IsPaused = false;
            IsCountingDown = false;
            IsGameOver = false;
            IsTutorialCompletedModal = false;
            _pendingTutorialCompletedModal = false;
            _countdownRemaining = 0;

            _flight.ResetForJump(Player);
            _dialog.Clear();
            NotifyDialogProperties();

            Director.DebugJumpTo(moment, Player);

            if (moment == DebugMoment.TutorialCompleted)
            {
                Preferences.Set(GameConfig.TutorialCompletedKey, true);
                IsTutorialCompletedModal = true;
            }

            OnPropertyChanged(nameof(ShowPauseButton));
            OnPropertyChanged(nameof(ShowDialogBar));
            OnPropertyChanged(nameof(HighlightPauseButton));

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
            IsCountingDown = false;
            IsPaused = true;
        }

        public void SetEngineUpgradeLevel(int level) => _flight.SetEngineUpgradeLevel(Player, level);
        public void SetPlayerMaxSpeed(double speed) => _flight.SetMaxSpeed(Player, speed);
        public void StartArrivalAnimation() => _flight.StartArrival(Player, Renderer);

        public void StartGameLoop()
        {
            if (_isPlaying) return;
            _isPlaying = true;
            _lastFrameTime = DateTime.UtcNow;

            Device.StartTimer(TimeSpan.FromMilliseconds(16), () =>
            {
                if (!_isPlaying) return false;

                var now = DateTime.UtcNow;
                double dt = (now - _lastFrameTime).TotalSeconds;
                _lastFrameTime = now;

                if (dt > 0.1) dt = 0.1;
                if (dt <= 0) dt = 0.016;

                StepFrame(dt);
                RequestInvalidateSurface?.Invoke();
                return true;
            });
        }

        public void StopGameLoop() => _isPlaying = false;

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

            if (_flight.IsArriving)
            {
                if (_flight.UpdateArrival(dt, Player, Renderer) && _pendingTutorialCompletedModal)
                {
                    _pendingTutorialCompletedModal = false;
                    _flight.ReleaseTouch();
                    IsTutorialCompletedModal = true;
                }
            }
            else if (Director.Stage == TutorialStage.Hyperjump)
            {
                float t = (float)Director.HyperjumpProgress;
                Renderer.SetArrivalEffects(1.8f, 1f + 11f * t, 1.8f * t);
            }
            else
            {
                _flight.UpdatePhysics(dt, Player, Renderer);
            }

            if (_dialog.Update(dt, BalanceService.Current.Config.Timings.DialogCharsPerSecond))
            {
                OnPropertyChanged(nameof(DialogText));
            }

            bool touchingInControl = _flight.IsTouching && Director.Stage != TutorialStage.Hyperjump;
            if (!_pendingTutorialCompletedModal)
            {
                Director.Update(dt, Player, touchingInControl, _flight.IsArriving, _dialog.IsTyping);
            }

            if (_dialog.IsVisible && !_dialog.IsTyping && Director.DialogVisibleTimer <= 0)
            {
                _dialog.Hide();
                NotifyDialogProperties();
            }

            Renderer.Update(dt, Player);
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

            Renderer.Draw(canvas, width, height, Player, Director, digit, progress, IsPaused);
        }
    }
}
