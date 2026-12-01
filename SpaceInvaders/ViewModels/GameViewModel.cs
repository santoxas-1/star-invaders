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
    // Модель представления игрового поля: физика полёта, обучение, пауза с отсчётом 3-2-1 и HUD
    public class GameViewModel : BaseViewModel
    {
        private readonly LocalizationResourceManager _loc = LocalizationResourceManager.Instance;
        private readonly IScoreService _scoreService;

        public Player Player { get; }
        public GameRenderer Renderer { get; }
        public TutorialDirector Director { get; }
        public bool IsTutorial { get; }

        public event Action RequestInvalidateSurface;
        public event Action RequestOpenEpilogue;
        public event Action RequestGoToMainMenu;
        public event Action RequestOpenSettings;
        public event Action RequestOpenDebugMenu;

        private bool _isPlaying = false;
        private DateTime _lastFrameTime;

        // Целевая точка пальца и физическая скорость корабля (Vx, Vy)
        private double _targetX;
        private double _targetY;
        private double _vx;
        private double _vy;
        private bool _isTouching;
        private double _acceleration = GameConfig.PlayerBaseAcceleration;

        // Базовая анимация прилёта снизу с инерцией и торможением форсажа (1.3 сек)
        private bool _isArriving = false;
        private double _arrivalElapsed = 0;
        private const double ArrivalDuration = 1.30;
        private const double OvershootOffsetY = 58.0;

        // Состояния паузы, отсчёта 3-2-1 (~0.75 сек на цифру), завершения обучения и поражения
        private const double CountdownStepDuration = 0.75;
        private bool _isPaused;
        private bool _isCountingDown;
        private bool _isGameOver;
        private bool _isTutorialCompletedModal;
        private bool _pendingTutorialCompletedModal;
        private double _countdownRemaining;

        // Текущая реплика Ареса-2 на верхней плашке рации с эффектом постепенной печати
        private const double DialogCharsPerSecond = 38.0;
        private string _fullDialogText = string.Empty;
        private string _dialogText = string.Empty;
        private double _dialogTypeAccumulator;
        private bool _isDialogTyping;
        private bool _isDialogVisible;
        private SlideMood _dialogMood = SlideMood.Prototype;

        public bool IsArriving => _isArriving;
        public int EngineUpgradeLevel { get; private set; } = 3;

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

        public string DialogText
        {
            get => _dialogText;
            private set => SetProperty(ref _dialogText, value);
        }

        public bool IsDialogVisible
        {
            get => _isDialogVisible;
            private set
            {
                if (SetProperty(ref _isDialogVisible, value))
                {
                    OnPropertyChanged(nameof(ShowDialogBar));
                }
            }
        }

        public SlideMood DialogMood
        {
            get => _dialogMood;
            private set => SetProperty(ref _dialogMood, value);
        }

        public bool ShowPauseButton =>
            !_isPaused && !_isCountingDown && !_isGameOver && !_isTutorialCompletedModal &&
            Director.Stage != TutorialStage.Hyperjump &&
            Director.Stage != TutorialStage.Completed;

        public bool ShowDialogBar =>
            _isDialogVisible && !_isPaused && !_isCountingDown && !_isGameOver && !_isTutorialCompletedModal;

        public bool HighlightPauseButton =>
            ShowPauseButton && Director.HighlightPauseButton;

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

            double startX = (GameConfig.VirtualWidth - GameConfig.PlayerWidth) / 2;
            double startY = GameConfig.PlayerStartY;
            double maxShield = isTutorial ? 100 : 50;
            Player = new Player(startX, startY, GameConfig.PlayerWidth, GameConfig.PlayerHeight, GameConfig.PlayerBaseSpeed, 100, maxShield);
            _targetX = startX;
            _targetY = startY;

            // Прототип «Авангард» с двигателями 3-го уровня скорости; «Стриж-1» с базовыми 1-го уровня
            SetEngineUpgradeLevel(isTutorial ? 3 : 1);

            string shipSprite = isTutorial
                ? "SpaceInvaders.Resources.Images.player_ship_2.png"
                : "SpaceInvaders.Resources.Images.player_ship_1.png";
            Renderer = new GameRenderer(shipSprite);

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
            _fullDialogText = _loc[key] ?? string.Empty;
            _dialogTypeAccumulator = 0;
            _isDialogTyping = _fullDialogText.Length > 0;
            DialogText = string.Empty;
            DialogMood = mood;
            IsDialogVisible = !string.IsNullOrEmpty(_fullDialogText);
        }

        private void UpdateDialogTyping(double dt)
        {
            if (!_isDialogTyping)
            {
                return;
            }

            _dialogTypeAccumulator += dt * DialogCharsPerSecond;
            int targetCount = (int)_dialogTypeAccumulator;
            if (targetCount >= _fullDialogText.Length)
            {
                DialogText = _fullDialogText;
                _isDialogTyping = false;
                return;
            }

            if (targetCount > DialogText.Length)
            {
                DialogText = _fullDialogText.Substring(0, targetCount);
            }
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
            _isTouching = false;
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
            _isTouching = false;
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
            _fullDialogText = string.Empty;
            _dialogTypeAccumulator = 0;
            _isDialogTyping = false;
            DialogText = string.Empty;
            IsDialogVisible = false;
            Director.Reset(Player, IsTutorial);
            StartArrivalAnimation();
            StartGameLoop();
        }

        private void OnContinuePressed()
        {
            if (!IsTutorialCompletedModal) return;
            _isTouching = false;
            IsTutorialCompletedModal = false;
            Director.Reset(Player, false, deferArcadeStart: false);
        }

        // Обновляет видимость кнопки меню разработчика в паузе
        public void RefreshDebugState()
        {
            OnPropertyChanged(nameof(ShowDebugButton));
        }

        // Пересобирает текущий бой на выбранном моменте обучения
        public void JumpToMoment(DebugMoment moment)
        {
            IsPaused = false;
            IsCountingDown = false;
            IsGameOver = false;
            IsTutorialCompletedModal = false;
            _pendingTutorialCompletedModal = false;
            _isArriving = false;
            _isTouching = false;
            _countdownRemaining = 0;
            _vx = 0;
            _vy = 0;

            double centerX = (GameConfig.VirtualWidth - Player.Width) / 2;
            Player.SetPosition(centerX, GameConfig.PlayerStartY, 0, GameConfig.VirtualWidth,
                GameConfig.PlayerMinY, GameConfig.VirtualHeight);
            _targetX = centerX;
            _targetY = GameConfig.PlayerStartY;

            _fullDialogText = string.Empty;
            _dialogTypeAccumulator = 0;
            _isDialogTyping = false;
            DialogText = string.Empty;
            IsDialogVisible = false;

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

        // Автопауза при сворачивании приложения или нажатии системной кнопки «Назад»
        public void TriggerAutoPause()
        {
            if (_isGameOver || _isTutorialCompletedModal || Director.Stage == TutorialStage.Hyperjump || Director.Stage == TutorialStage.Completed)
            {
                return;
            }

            _isTouching = false;
            IsCountingDown = false;
            IsPaused = true;
        }

        // Применение уровня прокачки двигателей (1..5 -> 100%..145% скорости и ускорения)
        public void SetEngineUpgradeLevel(int level)
        {
            if (level < 1) level = 1;
            else if (level > 5) level = 5;

            EngineUpgradeLevel = level;
            double mult = GameConfig.GetEngineUpgradeMultiplier(level);
            Player.Speed = GameConfig.PlayerBaseSpeed * mult;
            _acceleration = GameConfig.PlayerBaseAcceleration * mult;
        }

        public void SetPlayerMaxSpeed(double speed)
        {
            if (speed > 20)
            {
                Player.Speed = speed;
                double ratio = speed / GameConfig.PlayerBaseSpeed;
                _acceleration = GameConfig.PlayerBaseAcceleration * ratio;
            }
        }

        // Запуск базовой анимации входа корабля в бой
        public void StartArrivalAnimation()
        {
            _isArriving = true;
            _arrivalElapsed = 0;
            _vx = 0;
            _vy = 0;
            _isTouching = false;

            double centerX = (GameConfig.VirtualWidth - Player.Width) / 2;
            double offscreenY = Math.Max(780, GameConfig.VirtualHeight + 90);
            Player.SetPosition(centerX, offscreenY, 0, GameConfig.VirtualWidth, 0, offscreenY + 120);
            _targetX = centerX;
            _targetY = GameConfig.PlayerStartY;

            Renderer.SetArrivalEffects(1.6f, 4.2f, 1.0f);
        }

        // Запуск игрового цикла с частотой ~60 FPS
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

        private void StepFrame(double dt)
        {
            if (IsPaused)
            {
                return;
            }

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

            if (_isArriving)
            {
                UpdateArrival(dt);
            }
            else if (Director.Stage == TutorialStage.Hyperjump)
            {
                float t = (float)Director.HyperjumpProgress;
                Renderer.SetArrivalEffects(1.8f, 1f + 11f * t, 1.8f * t);
            }
            else
            {
                UpdatePlayerPhysics(dt);
            }

            UpdateDialogTyping(dt);
            bool touchingInControl = _isTouching && Director.Stage != TutorialStage.Hyperjump;
            if (!_pendingTutorialCompletedModal)
            {
                Director.Update(dt, Player, touchingInControl, _isArriving, _isDialogTyping);
            }

            if (IsDialogVisible && !_isDialogTyping && Director.DialogVisibleTimer <= 0)
            {
                IsDialogVisible = false;
            }

            Renderer.Update(dt, Player);
        }

        private void UpdateArrival(double dt)
        {
            _arrivalElapsed += dt;
            double t = _arrivalElapsed / ArrivalDuration;

            double centerX = (GameConfig.VirtualWidth - Player.Width) / 2;
            double targetY = GameConfig.PlayerStartY;
            double startY = Math.Max(780, GameConfig.VirtualHeight + 90);
            double overshootY = targetY - OvershootOffsetY;

            if (t >= 1.0)
            {
                _isArriving = false;
                Player.SetPosition(centerX, targetY, 0, GameConfig.VirtualWidth, GameConfig.PlayerMinY, GameConfig.VirtualHeight);
                _targetX = Player.X;
                _targetY = Player.Y;
                _vx = 0;
                _vy = 0;
                Renderer.SetArrivalEffects(0f, 1.0f, 0f);
                if (_pendingTutorialCompletedModal)
                {
                    _pendingTutorialCompletedModal = false;
                    _isTouching = false;
                    IsTutorialCompletedModal = true;
                }
                return;
            }

            double curY;
            const double peakT = 0.64;
            if (t < peakT)
            {
                double u = t / peakT;
                double easeOut = 1.0 - Math.Pow(1.0 - u, 2.2);
                curY = startY + (overshootY - startY) * easeOut;
            }
            else
            {
                double u = (t - peakT) / (1.0 - peakT);
                double easeInOut = 0.5 * (1.0 - Math.Cos(Math.PI * u));
                curY = overshootY + (targetY - overshootY) * easeInOut;
            }

            Player.SetPosition(centerX, curY, 0, GameConfig.VirtualWidth, 0, startY + 120);

            double bgT = Math.Min(1.0, t / 0.90);
            double bgDecel = Math.Pow(1.0 - bgT, 2.2);
            float bgSpeed = (float)(1.0 + 3.2 * bgDecel);
            float warpStrength = (float)Math.Max(0.0, 1.0 - t / 0.72);

            float thrustBoost;
            if (t < peakT)
            {
                double u = t / peakT;
                thrustBoost = (float)(1.65 * (1.0 - u * 0.85));
            }
            else
            {
                double u = (t - peakT) / (1.0 - peakT);
                thrustBoost = (float)(0.25 * (1.0 - u));
            }

            Renderer.SetArrivalEffects(thrustBoost, bgSpeed, warpStrength);
        }

        // Упругая физика полёта с ограничением верхней зоны HUD
        private void UpdatePlayerPhysics(double dt)
        {
            double maxX = GameConfig.VirtualWidth - Player.Width;
            double minY = GameConfig.PlayerMinY;
            double maxY = GameConfig.VirtualHeight - Player.Height;

            if (_targetX < 0) _targetX = 0;
            else if (_targetX > maxX) _targetX = maxX;

            if (_targetY < minY) _targetY = minY;
            else if (_targetY > maxY) _targetY = maxY;

            if (_isTouching)
            {
                double dx = _targetX - Player.X;
                double dy = _targetY - Player.Y;
                double dist = Math.Sqrt(dx * dx + dy * dy);

                double desiredVx = 0;
                double desiredVy = 0;
                if (dist > 0.05)
                {
                    const double arriveRadius = 18.0;
                    double desiredSpeed = dist < arriveRadius
                        ? Player.Speed * (dist / arriveRadius)
                        : Player.Speed;
                    desiredVx = (dx / dist) * desiredSpeed;
                    desiredVy = (dy / dist) * desiredSpeed;
                }

                double accelX = (desiredVx * _vx < -10) ? _acceleration * 1.7 : _acceleration;
                double accelY = (desiredVy * _vy < -10) ? _acceleration * 1.7 : _acceleration;

                _vx = StepToward(_vx, desiredVx, accelX * dt);
                _vy = StepToward(_vy, desiredVy, accelY * dt);

                double speed = Math.Sqrt(_vx * _vx + _vy * _vy);
                if (speed > Player.Speed)
                {
                    double k = Player.Speed / speed;
                    _vx *= k;
                    _vy *= k;
                }
            }
            else
            {
                double damp = Math.Exp(-dt * 8.5);
                _vx *= damp;
                _vy *= damp;

                double speed = Math.Sqrt(_vx * _vx + _vy * _vy);
                if (speed <= 6.0)
                {
                    _vx = 0;
                    _vy = 0;
                }
                else
                {
                    double drop = Math.Max(0, speed - 55.0 * dt) / speed;
                    _vx *= drop;
                    _vy *= drop;
                }

                _targetX = Player.X;
                _targetY = Player.Y;
            }

            if (Math.Abs(_vx) > 0.01 || Math.Abs(_vy) > 0.01)
            {
                double prevX = Player.X;
                double prevY = Player.Y;
                Player.MoveDelta(_vx * dt, _vy * dt, 0, GameConfig.VirtualWidth, minY, GameConfig.VirtualHeight);

                if (Math.Abs(Player.X - prevX) < 0.001 && ((_vx < 0 && prevX <= 0.01) || (_vx > 0 && prevX >= maxX - 0.01)))
                {
                    _vx = 0;
                }
                if (Math.Abs(Player.Y - prevY) < 0.001 && ((_vy < 0 && prevY <= minY + 0.01) || (_vy > 0 && prevY >= maxY - 0.01)))
                {
                    _vy = 0;
                }
            }

            bool isCoasting = !_isTouching && (Math.Abs(_vx) > 12.0 || Math.Abs(_vy) > 12.0);
            Renderer.NotifyPlayerPhysics((float)_vx, (float)_vy, (float)Player.Speed, isCoasting);
        }

        private static double StepToward(double current, double target, double maxDelta)
        {
            double diff = target - current;
            if (Math.Abs(diff) <= maxDelta)
            {
                return target;
            }
            return current + Math.Sign(diff) * maxDelta;
        }

        public void StopGameLoop()
        {
            _isPlaying = false;
        }

        // Удержание пальца без сдвига: фиксирует текущую точку и позволяет миниганам вести огонь
        public void NotifyTouchPressed()
        {
            if (_isArriving || _isPaused || _isCountingDown || _isGameOver ||
                Director.Stage == TutorialStage.Hyperjump)
            {
                return;
            }

            _isTouching = true;
            _targetX = Player.X;
            _targetY = Player.Y;
            Director.NotifyTouchInput();
        }

        public void ResetMoveTarget()
        {
            if (_isArriving) return;
            _isTouching = false;
            _targetX = Player.X;
            _targetY = Player.Y;
        }

        public void MovePlayerDelta(float dx, float dy, float canvasPixelWidth, float canvasPixelHeight)
        {
            if (_isArriving || _isPaused || _isCountingDown || _isGameOver ||
                Director.Stage == TutorialStage.Hyperjump ||
                canvasPixelWidth <= 0 || canvasPixelHeight <= 0)
            {
                return;
            }

            _isTouching = true;
            Director.NotifyTouchInput();

            float scale = canvasPixelWidth / (float)GameConfig.VirtualWidth;
            if (scale <= 0) scale = 1f;

            const double sensitivity = 1.25;
            double virtualDx = (dx / scale) * sensitivity;
            double virtualDy = (dy / scale) * sensitivity;

            const double maxEventStep = 100;
            if (virtualDx > maxEventStep) virtualDx = maxEventStep;
            else if (virtualDx < -maxEventStep) virtualDx = -maxEventStep;

            if (virtualDy > maxEventStep) virtualDy = maxEventStep;
            else if (virtualDy < -maxEventStep) virtualDy = -maxEventStep;

            if (virtualDx * (_targetX - Player.X) < -0.5)
            {
                _targetX = Player.X + virtualDx;
            }
            else
            {
                _targetX += virtualDx;
            }

            if (virtualDy * (_targetY - Player.Y) < -0.5)
            {
                _targetY = Player.Y + virtualDy;
            }
            else
            {
                _targetY += virtualDy;
            }

            double maxX = GameConfig.VirtualWidth - Player.Width;
            double minY = GameConfig.PlayerMinY;
            double maxY = GameConfig.VirtualHeight - Player.Height;
            if (_targetX < 0) _targetX = 0;
            else if (_targetX > maxX) _targetX = maxX;
            if (_targetY < minY) _targetY = minY;
            else if (_targetY > maxY) _targetY = maxY;

            const double maxLead = 85;
            double leadX = _targetX - Player.X;
            double leadY = _targetY - Player.Y;
            double leadDist = Math.Sqrt(leadX * leadX + leadY * leadY);
            if (leadDist > maxLead)
            {
                double k = maxLead / leadDist;
                _targetX = Player.X + leadX * k;
                _targetY = Player.Y + leadY * k;
            }
        }

        // Отрисовка кадра с передачей состояния боя и обратного отсчёта
        public void Draw(SKCanvas canvas, int width, int height)
        {
            int digit = 0;
            float progress = 0f;
            if (IsCountingDown && _countdownRemaining > 0)
            {
                digit = (int)Math.Ceiling(_countdownRemaining / CountdownStepDuration);
                if (digit > 3) digit = 3;
                if (digit < 1) digit = 1;

                double inStep = (_countdownRemaining - (digit - 1) * CountdownStepDuration) / CountdownStepDuration;
                progress = (float)(1.0 - Math.Max(0.0, Math.Min(1.0, inStep)));
            }

            Renderer.Draw(canvas, width, height, Player, Director, digit, progress, IsPaused);
        }
    }
}
