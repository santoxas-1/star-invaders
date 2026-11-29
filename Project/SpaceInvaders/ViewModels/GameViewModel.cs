using System;
using SkiaSharp;
using SpaceInvaders.Models;
using SpaceInvaders.Rendering;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Модель представления для упругого управления звездолётом с инерцией и масштабированием под прокачку
    public class GameViewModel : BaseViewModel
    {
        public Player Player { get; }
        public GameRenderer Renderer { get; }

        public event Action RequestInvalidateSurface;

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

        public bool IsArriving => _isArriving;
        public int EngineUpgradeLevel { get; private set; } = 3;

        public GameViewModel()
        {
            Title = "Игра";

            double startX = (GameConfig.VirtualWidth - GameConfig.PlayerWidth) / 2;
            double startY = GameConfig.PlayerStartY;
            Player = new Player(startX, startY, GameConfig.PlayerWidth, GameConfig.PlayerHeight, GameConfig.PlayerBaseSpeed);
            _targetX = startX;
            _targetY = startY;

            // Прототип «Авангард» в2 сразу оснащён двигателями 3-го уровня скорости (120% -> 288 ед./сек)
            SetEngineUpgradeLevel(3);

            Renderer = new GameRenderer();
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

        // Изменение максимальной скорости корабля с пропорциональным ростом резкости разгона
        public void SetPlayerMaxSpeed(double speed)
        {
            if (speed > 20)
            {
                Player.Speed = speed;
                double ratio = speed / GameConfig.PlayerBaseSpeed;
                _acceleration = GameConfig.PlayerBaseAcceleration * ratio;
            }
        }

        // Запуск базовой анимации входа корабля в бой: влёт снизу, перелёт и посадка на позицию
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

                if (_isArriving)
                {
                    UpdateArrival(dt);
                }
                else
                {
                    UpdatePlayerPhysics(dt);
                }

                Renderer.Update(dt, Player);
                RequestInvalidateSurface?.Invoke();

                return true;
            });
        }

        // Пошаговый расчёт траектории прилёта: разгон снизу -> перелёт до Y-58 -> мягкая посадка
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
                Player.SetPosition(centerX, targetY, 0, GameConfig.VirtualWidth, 0, GameConfig.VirtualHeight);
                _targetX = Player.X;
                _targetY = Player.Y;
                _vx = 0;
                _vy = 0;
                Renderer.SetArrivalEffects(0f, 1.0f, 0f);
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

        // Упругая физика полёта: быстрый разгон к цели, резкий разворот и плавный инерционный выкат (~0.28 сек)
        private void UpdatePlayerPhysics(double dt)
        {
            double maxX = GameConfig.VirtualWidth - Player.Width;
            double maxY = GameConfig.VirtualHeight - Player.Height;

            if (_targetX < 0) _targetX = 0;
            else if (_targetX > maxX) _targetX = maxX;

            if (_targetY < 0) _targetY = 0;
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

                // При смене направления торможение встречной скорости в 1.7x быстрее для плавного, но чёткого разворота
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
                // Свободный инерционный выкат при отпускании пальца (~0.28 сек до остановки)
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
                Player.MoveDelta(_vx * dt, _vy * dt, 0, GameConfig.VirtualWidth, 0, GameConfig.VirtualHeight);

                // Если упёрлись в границу экрана — гасим скорость в эту стену
                if (Math.Abs(Player.X - prevX) < 0.001 && ((_vx < 0 && prevX <= 0.01) || (_vx > 0 && prevX >= maxX - 0.01)))
                {
                    _vx = 0;
                }
                if (Math.Abs(Player.Y - prevY) < 0.001 && ((_vy < 0 && prevY <= 0.01) || (_vy > 0 && prevY >= maxY - 0.01)))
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

        // Остановка цикла анимации
        public void StopGameLoop()
        {
            _isPlaying = false;
        }

        // Отпускание пальца: оставляем текущую скорость для плавного инерционного выката
        public void ResetMoveTarget()
        {
            if (_isArriving) return;
            _isTouching = false;
            _targetX = Player.X;
            _targetY = Player.Y;
        }

        // Сенсорное смещение цели с чувствительностью 1.4 и мгновенным срывом при смене направления
        public void MovePlayerDelta(float dx, float dy, float canvasPixelWidth, float canvasPixelHeight)
        {
            if (_isArriving || canvasPixelWidth <= 0 || canvasPixelHeight <= 0) return;

            _isTouching = true;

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

            // Если палец резко развернулся по оси — сразу сбрасываем старый выбег цели по этой оси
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
            double maxY = GameConfig.VirtualHeight - Player.Height;
            if (_targetX < 0) _targetX = 0;
            else if (_targetX > maxX) _targetX = maxX;
            if (_targetY < 0) _targetY = 0;
            else if (_targetY > maxY) _targetY = maxY;

            // Ограничение поводка, чтобы цель не уходила слишком далеко вперёд от корабля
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

        // Отрисовка кадра
        public void Draw(SKCanvas canvas, int width, int height)
        {
            Renderer.Draw(canvas, width, height, Player);
        }
    }
}
