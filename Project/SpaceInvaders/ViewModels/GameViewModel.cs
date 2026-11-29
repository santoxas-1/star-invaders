using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows.Input;
using SkiaSharp;
using SpaceInvaders.Models;
using SpaceInvaders.Rendering;
using SpaceInvaders.Services;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Модель представления игрового экрана с обработкой управления и привязкой к движку
    [QueryProperty(nameof(DifficultyQuery), "difficulty")]
    public class GameViewModel : BaseViewModel
    {
        private readonly GameEngine _engine;
        private readonly IKeyboardService _keyboard;
        private readonly IAudioService _audio;
        private readonly IDatabaseService _database;
        private readonly IScoreService _scoreService;

        // Флаги зажатых экранных кнопок или клавиш для непрерывного движения
        private bool _isMovingLeft;
        private bool _isMovingRight;

        public GameEngine Engine => _engine;

        // Отрисовщик SkiaSharp для 2D-графики
        public GameRenderer Renderer { get; } = new GameRenderer();

        // Событие запроса на перерисовку поверхности холста
        public event Action RequestInvalidateSurface;

        // Флаг и секундомер для цикла обновления кадра (~60 FPS)
        private bool _isTimerRunning;
        private readonly Stopwatch _stopwatch = new Stopwatch();

        private int score;
        public int Score
        {
            get => score;
            set => SetProperty(ref score, value);
        }

        private int lives = 3;
        public int Lives
        {
            get => lives;
            set => SetProperty(ref lives, value);
        }

        private int wave = 1;
        public int Wave
        {
            get => wave;
            set => SetProperty(ref wave, value);
        }

        private string statusText = "В БОЙ!";
        public string StatusText
        {
            get => statusText;
            set => SetProperty(ref statusText, value);
        }

        private bool isPlaying;
        public bool IsPlaying
        {
            get => isPlaying;
            set => SetProperty(ref isPlaying, value);
        }

        private bool isPaused;
        public bool IsPaused
        {
            get => isPaused;
            set => SetProperty(ref isPaused, value);
        }

        private bool isGameOver;
        public bool IsGameOver
        {
            get => isGameOver;
            set => SetProperty(ref isGameOver, value);
        }

        public Difficulty CurrentDifficulty { get; private set; } = Difficulty.Normal;

        // Чтение выбранной сложности из маршрута навигации
        public string DifficultyQuery
        {
            set
            {
                string raw = Uri.UnescapeDataString(value ?? "Normal");
                if (Enum.TryParse(raw, true, out Difficulty diff))
                {
                    CurrentDifficulty = diff;
                }
                else
                {
                    CurrentDifficulty = Difficulty.Normal;
                }
                StartNewGame();
            }
        }

        // Команды управления
        public ICommand FireCommand { get; }
        public ICommand MoveLeftDownCommand { get; }
        public ICommand MoveLeftUpCommand { get; }
        public ICommand MoveRightDownCommand { get; }
        public ICommand MoveRightUpCommand { get; }
        public ICommand PauseCommand { get; }
        public ICommand ResumeCommand { get; }
        public ICommand TogglePauseCommand { get; }
        public ICommand RestartCommand { get; }
        public ICommand FinishGameCommand { get; }
        public ICommand BackToMenuCommand { get; }

        // Конструктор по умолчанию (для XAML и обратной совместимости)
        public GameViewModel() : this(
            App.GetService<GameEngine>() ?? new GameEngine(),
            App.GetService<IKeyboardService>(),
            App.GetService<IAudioService>(),
            App.GetService<IDatabaseService>(),
            App.GetService<IScoreService>())
        {
        }

        // Основной конструктор с внедрением зависимостей
        public GameViewModel(GameEngine engine, IKeyboardService keyboard, IAudioService audio, IDatabaseService database = null, IScoreService scoreService = null)
        {
            Title = "Игра";
            _engine = engine ?? new GameEngine();
            _keyboard = keyboard;
            _audio = audio;
            _database = database ?? App.GetService<IDatabaseService>();
            _scoreService = scoreService ?? App.GetService<IScoreService>();

            // Инициализация команд
            FireCommand = new Command(Fire);
            MoveLeftDownCommand = new Command(StartMoveLeft);
            MoveLeftUpCommand = new Command(StopMoveLeft);
            MoveRightDownCommand = new Command(StartMoveRight);
            MoveRightUpCommand = new Command(StopMoveRight);

            PauseCommand = new Command(PauseGame);
            ResumeCommand = new Command(ResumeGame);
            TogglePauseCommand = new Command(TogglePause);
            RestartCommand = new Command(StartNewGame);

            // Переход на экран результатов (уровень 3) с передачей очков и волны
            FinishGameCommand = new Command(async () =>
            {
                await Shell.Current.GoToAsync($"results?score={Score}&wave={Wave}");
            });

            // Возврат в главное меню
            BackToMenuCommand = new Command(async () =>
            {
                await Shell.Current.GoToAsync("//menu");
            });

            // Подписка на звуковые события игрового движка
            SubscribeEngineEvents();

            // Подписка на клавиши физической клавиатуры
            SubscribeKeyboardEvents();

            // Старт игры по умолчанию
            StartNewGame();
        }

        // Запуск 60 FPS игрового цикла
        public void StartGameLoop()
        {
            if (_isTimerRunning)
            {
                return;
            }

            _isTimerRunning = true;
            _stopwatch.Restart();

            Device.StartTimer(TimeSpan.FromMilliseconds(16), () =>
            {
                if (!_isTimerRunning)
                {
                    return false;
                }

                double dt = _stopwatch.Elapsed.TotalSeconds;
                _stopwatch.Restart();

                if (dt > 0.1)
                {
                    dt = 0.1;
                }

                // Обновление звёзд фона
                Renderer.UpdateStars(dt);

                // Шаг игровой физики и логики
                Update(dt);

                // Запрос перерисовки холста
                RequestInvalidateSurface?.Invoke();

                return _isTimerRunning;
            });
        }

        // Остановка игрового цикла при уходе с экрана или сворачивании
        public void StopGameLoop()
        {
            _isTimerRunning = false;
            _stopwatch.Stop();
        }

        // Отрисовка текущего состояния на холсте SkiaSharp
        public void Draw(SKCanvas canvas, int width, int height)
        {
            Renderer.Draw(canvas, width, height, _engine.State);
        }

        // Старт новой партии с текущей сложностью
        public void StartNewGame()
        {
            _engine.StartGame(CurrentDifficulty);
            Score = _engine.State.Score;
            Lives = _engine.State.Lives;
            Wave = _engine.State.Wave;
            IsPlaying = true;
            IsPaused = false;
            IsGameOver = false;
            StatusText = "В БОЙ!";
            StartGameLoop();
        }

        // Пауза игры
        public void PauseGame()
        {
            _engine.Pause();
            IsPaused = true;
            IsPlaying = false;
            StatusText = "ПАУЗА";
        }

        // Снятие с паузы
        public void ResumeGame()
        {
            _engine.Resume();
            IsPaused = false;
            IsPlaying = true;
            StatusText = "В БОЙ!";
        }

        // Переключение паузы
        public void TogglePause()
        {
            if (IsGameOver)
            {
                return;
            }

            if (IsPaused)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }
        }

        // Непрерывное перемещение влево
        public void StartMoveLeft()
        {
            _isMovingLeft = true;
        }

        public void StopMoveLeft()
        {
            _isMovingLeft = false;
        }

        // Непрерывное перемещение вправо
        public void StartMoveRight()
        {
            _isMovingRight = true;
        }

        public void StopMoveRight()
        {
            _isMovingRight = false;
        }

        // Сенсорное управление: перемещение корабля пальцем по холсту SkiaSharp
        public void OnCanvasTouch(float touchX, float canvasPixelWidth, float canvasPixelHeight)
        {
            if (canvasPixelWidth <= 0 || canvasPixelHeight <= 0 || !IsPlaying)
            {
                return;
            }

            float scale = Math.Min(canvasPixelWidth / (float)GameConfig.VirtualWidth, canvasPixelHeight / (float)GameConfig.VirtualHeight);
            float offsetX = (canvasPixelWidth - (float)GameConfig.VirtualWidth * scale) / 2f;

            double virtualX = (touchX - offsetX) / scale - (GameConfig.PlayerWidth / 2.0);
            _engine.SetPlayerPosition(virtualX);
        }

        // Перемещение корабля пальцем (drag/pan)
        // touchX — координата касания на холсте в пикселях
        // canvasWidth — общая ширина холста
        public void OnPan(double touchX, double canvasWidth)
        {
            if (canvasWidth <= 0 || !IsPlaying)
            {
                return;
            }

            // Масштабирование экранных координат в виртуальное пространство 360x640
            double ratio = touchX / canvasWidth;
            double virtualX = ratio * GameConfig.VirtualWidth - (GameConfig.PlayerWidth / 2);
            _engine.SetPlayerPosition(virtualX);
        }

        // Выстрел орудием игрока
        public void Fire()
        {
            if (!IsPlaying)
            {
                return;
            }

            _engine.PlayerShoot();
        }

        // Шаг игрового цикла (вызывается таймером кадров ~60 FPS)
        public void Update(double dt)
        {
            if (!IsPlaying)
            {
                return;
            }

            // Движение корабля при зажатых экранных кнопках или клавишах
            if (_isMovingLeft && !_isMovingRight)
            {
                _engine.MovePlayer(-1, dt);
            }
            else if (_isMovingRight && !_isMovingLeft)
            {
                _engine.MovePlayer(1, dt);
            }

            // Обновление состояния в движке
            _engine.Update(dt);

            // Синхронизация свойств для привязки к интерфейсу
            Score = _engine.State.Score;
            Lives = _engine.State.Lives;
            Wave = _engine.State.Wave;
            IsPaused = _engine.State.IsPaused;
            IsGameOver = _engine.State.IsGameOver;

            if (IsGameOver)
            {
                IsPlaying = false;
                StatusText = "ИГРА ОКОНЧЕНА";
            }
        }

        // Подписка на события движка для воспроизведения звуков
        private void SubscribeEngineEvents()
        {
            _engine.OnPlayerShoot += () => _audio?.PlayLaser();
            _engine.OnEnemyShoot += () => _audio?.PlayEnemyShoot();
            _engine.OnEnemyHit += (enemy) => _audio?.PlayExplosion();
            _engine.OnPlayerHit += () => _audio?.PlayPlayerHit();
            _engine.OnWaveCompleted += () => _audio?.PlayWaveWin();
            _engine.OnGameOver += () =>
            {
                _audio?.PlayGameOver();
                StatusText = "ИГРА ОКОНЧЕНА";
                IsGameOver = true;
                IsPlaying = false;

                // Сохранение рекорда в БД SQLite и удаление завершённого черновика
                if (_scoreService != null)
                {
                    int finalScore = Score;
                    int finalWave = Wave;
                    var diff = CurrentDifficulty;
                    Task.Run(async () =>
                    {
                        await _scoreService.SaveGameScoreAsync(finalScore, finalWave, diff);
                        await ClearDraftAsync();
                    });
                }
            };
        }

        // Сохранение черновика партии при уходе с экрана или сворачивании
        public async Task SaveDraftAsync()
        {
            if (_database == null || _engine == null || _engine.State == null)
            {
                return;
            }

            if (!IsGameOver && (IsPlaying || IsPaused) && _engine.State.Enemies.Count > 0)
            {
                var draft = _engine.CreateDraft();
                await _database.SaveDraftAsync(draft);
            }
        }

        // Восстановление ранее сохранённого черновика
        public async Task<bool> TryRestoreDraftAsync()
        {
            if (_database == null || _engine == null)
            {
                return false;
            }

            var draft = await _database.GetDraftAsync();
            if (draft != null && draft.Lives > 0)
            {
                bool restored = _engine.RestoreFromDraft(draft);
                if (restored)
                {
                    Score = _engine.State.Score;
                    Lives = _engine.State.Lives;
                    Wave = _engine.State.Wave;
                    CurrentDifficulty = (Difficulty)draft.Difficulty;
                    IsPaused = true;
                    IsPlaying = false;
                    IsGameOver = false;
                    StatusText = "ПАУЗА (ВОССТАНОВЛЕНО)";
                    await _database.DeleteDraftAsync();
                    return true;
                }
            }
            return false;
        }

        // Очистка черновика
        public async Task ClearDraftAsync()
        {
            if (_database != null)
            {
                await _database.DeleteDraftAsync();
            }
        }

        // Подписка на аппаратные клавиши (стрелки, пробел, P)
        private void SubscribeKeyboardEvents()
        {
            if (_keyboard == null)
            {
                return;
            }

            _keyboard.OnLeftKeyDown += StartMoveLeft;
            _keyboard.OnLeftKeyUp += StopMoveLeft;
            _keyboard.OnRightKeyDown += StartMoveRight;
            _keyboard.OnRightKeyUp += StopMoveRight;
            _keyboard.OnFireKeyDown += Fire;
            _keyboard.OnPauseKeyDown += TogglePause;
        }
    }
}
