using System;
using SkiaSharp;
using SpaceInvaders.Models;
using SpaceInvaders.Rendering;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Модель представления для управления звездолётом с ограничением максимальной скорости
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

        public GameViewModel()
        {
            Title = "Игра";

            double startX = (GameConfig.VirtualWidth - GameConfig.PlayerWidth) / 2;
            double startY = 480;
            Player = new Player(startX, startY, GameConfig.PlayerWidth, GameConfig.PlayerHeight, GameConfig.PlayerBaseSpeed);
            _targetX = startX;
            _targetY = startY;

            Renderer = new GameRenderer();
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

                // Пополняем запас хода на кадр в пределах максимальной скорости
                _moveBudget = Math.Min(_moveBudget + Player.Speed * dt, Player.Speed * 0.032);

                UpdatePlayerFlight();
                Renderer.Update(dt, Player);
                RequestInvalidateSurface?.Invoke();

                return true;
            });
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
            _targetX = Player.X;
            _targetY = Player.Y;
        }

        // Сенсорное смещение цели с чувствительностью 1.6 и мгновенным откликом в пределах скорости
        public void MovePlayerDelta(float dx, float dy, float canvasPixelWidth, float canvasPixelHeight)
        {
            if (canvasPixelWidth <= 0 || canvasPixelHeight <= 0) return;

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
