using System;
using SkiaSharp;
using SpaceInvaders.Models;
using SpaceInvaders.Rendering;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Модель представления для управления звездолётом и базовой анимации прилёта в бой
    public class GameViewModel : BaseViewModel
    {
        public Player Player { get; }
        public GameRenderer Renderer { get; }

        public event Action RequestInvalidateSurface;

        private bool _isPlaying = false;
        private DateTime _lastFrameTime;

        // Целевая позиция пальца, к которой корабль летит в пределах своей максимальной скорости
        private double _targetX;
        private double _targetY;
        private double _moveBudget;

        // Базовая анимация прилёта снизу с инерцией и торможением форсажа (1.3 сек)
        private bool _isArriving = false;
        private double _arrivalElapsed = 0;
        private const double ArrivalDuration = 1.30;
        private const double OvershootOffsetY = 58.0;

        public bool IsArriving => _isArriving;

        public GameViewModel()
        {
            Title = "Игра";

            double startX = (GameConfig.VirtualWidth - GameConfig.PlayerWidth) / 2;
            double startY = GameConfig.PlayerStartY;
            Player = new Player(startX, startY, GameConfig.PlayerWidth, GameConfig.PlayerHeight, GameConfig.PlayerBaseSpeed);
            _targetX = startX;
            _targetY = startY;

            Renderer = new GameRenderer();
        }

        // Запуск базовой анимации входа корабля в бой: влёт снизу, перелёт и посадка на позицию
        public void StartArrivalAnimation()
        {
            _isArriving = true;
            _arrivalElapsed = 0;
            _moveBudget = 0;

            double centerX = (GameConfig.VirtualWidth - Player.Width) / 2;
            double offscreenY = Math.Max(780, GameConfig.VirtualHeight + 90);
            Player.SetPosition(centerX, offscreenY, 0, GameConfig.VirtualWidth, 0, offscreenY + 120);
            _targetX = centerX;
            _targetY = GameConfig.PlayerStartY;

            Renderer.SetArrivalEffects(1.6f, 4.2f, 1.0f);
        }

        // Изменение максимальной скорости корабля (для будущих улучшений)
        public void SetPlayerMaxSpeed(double speed)
        {
            if (speed > 20)
            {
                Player.Speed = speed;
            }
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
                    // Пополняем запас хода на кадр в пределах максимальной скорости
                    _moveBudget = Math.Min(_moveBudget + Player.Speed * dt, Player.Speed * 0.032);
                    UpdatePlayerFlight();
                }

                Renderer.Update(dt, Player);
                RequestInvalidateSurface?.Invoke();

                return true;
            });
        }

        // Пошаговый расчёт траектории прилёта: разгон снизу → перелёт до Y-38 → мягкая посадка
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
                _moveBudget = 0;
                Renderer.SetArrivalEffects(0f, 1.0f, 0f);
                return;
            }

            // 1. Вертикальная траектория корабля: влёт снизу -> перелёт до Y-58 -> мягкая посадка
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

            // 2. Плавное торможение звёздного фона от 4.2x до 1.0x и угасание звёздных штрихов
            double bgT = Math.Min(1.0, t / 0.90);
            double bgDecel = Math.Pow(1.0 - bgT, 2.2);
            float bgSpeed = (float)(1.0 + 3.2 * bgDecel);
            float warpStrength = (float)Math.Max(0.0, 1.0 - t / 0.72);

            // 3. Сброс форсажа двигателей: сначала мощный выхлоп, затем лёгкий сброс при торможении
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

        // Движение корабля к цели в рамках доступного запаса скорости
        private void UpdatePlayerFlight()
        {
            if (_moveBudget <= 0.01)
            {
                return;
            }

            double maxX = GameConfig.VirtualWidth - Player.Width;
            double maxY = GameConfig.VirtualHeight - Player.Height;

            if (_targetX < 0) _targetX = 0;
            else if (_targetX > maxX) _targetX = maxX;

            if (_targetY < 0) _targetY = 0;
            else if (_targetY > maxY) _targetY = maxY;

            double dx = _targetX - Player.X;
            double dy = _targetY - Player.Y;
            double dist = Math.Sqrt(dx * dx + dy * dy);

            if (dist < 0.05)
            {
                return;
            }

            double step = Math.Min(dist, _moveBudget);
            double k = step / dist;
            double stepX = dx * k;
            double stepY = dy * k;

            _moveBudget -= step;
            Player.MoveDelta(stepX, stepY, 0, GameConfig.VirtualWidth, 0, GameConfig.VirtualHeight);
            Renderer.NotifyPlayerMove((float)stepX, (float)stepY);
        }

        // Остановка цикла анимации
        public void StopGameLoop()
        {
            _isPlaying = false;
        }

        // Сброс цели при отпускании пальца, чтобы корабль останавливался сразу
        public void ResetMoveTarget()
        {
            if (_isArriving) return;
            _targetX = Player.X;
            _targetY = Player.Y;
        }

        // Сенсорное смещение цели с чувствительностью 1.6 (заблокировано на время прилёта)
        public void MovePlayerDelta(float dx, float dy, float canvasPixelWidth, float canvasPixelHeight)
        {
            if (_isArriving || canvasPixelWidth <= 0 || canvasPixelHeight <= 0) return;

            float scale = canvasPixelWidth / (float)GameConfig.VirtualWidth;
            if (scale <= 0) scale = 1f;

            // Чувствительность отклика 1.6
            const double sensitivity = 1.6;
            double virtualDx = (dx / scale) * sensitivity;
            double virtualDy = (dy / scale) * sensitivity;

            // Защита от аномальных скачков за одно событие
            const double maxEventStep = 90;
            if (virtualDx > maxEventStep) virtualDx = maxEventStep;
            else if (virtualDx < -maxEventStep) virtualDx = -maxEventStep;

            if (virtualDy > maxEventStep) virtualDy = maxEventStep;
            else if (virtualDy < -maxEventStep) virtualDy = -maxEventStep;

            _targetX += virtualDx;
            _targetY += virtualDy;

            double maxX = GameConfig.VirtualWidth - Player.Width;
            double maxY = GameConfig.VirtualHeight - Player.Height;
            if (_targetX < 0) _targetX = 0;
            else if (_targetX > maxX) _targetX = maxX;
            if (_targetY < 0) _targetY = 0;
            else if (_targetY > maxY) _targetY = maxY;

            // Ограничение максимального поводка, чтобы цель не уходила слишком далеко при резком свайпе
            const double maxLead = 75;
            double leadX = _targetX - Player.X;
            double leadY = _targetY - Player.Y;
            double leadDist = Math.Sqrt(leadX * leadX + leadY * leadY);
            if (leadDist > maxLead)
            {
                double k = maxLead / leadDist;
                _targetX = Player.X + leadX * k;
                _targetY = Player.Y + leadY * k;
            }

            // Мгновенно тратим накопленный запас хода без ожидания следующего тика таймера
            UpdatePlayerFlight();
        }

        // Отрисовка кадра
        public void Draw(SKCanvas canvas, int width, int height)
        {
            Renderer.Draw(canvas, width, height, Player);
        }
    }
}
