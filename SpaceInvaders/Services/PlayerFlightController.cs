using System;
using SpaceInvaders.Models;
using SpaceInvaders.Rendering;

namespace SpaceInvaders.Services
{
    // Контроллер полёта игрока: прилёт в бой, сенсорное наведение, инерция и уровень двигателей
    public class PlayerFlightController
    {
        private static double ArrivalDuration => BalanceService.Current.Config.Timings.ArrivalDurationSeconds;
        private static double OvershootOffsetY => BalanceService.Current.Config.Timings.ArrivalOvershootOffsetY;

        private double _targetX;
        private double _targetY;
        private double _vx;
        private double _vy;
        private double _acceleration = GameConfig.PlayerBaseAcceleration;
        private double _arrivalElapsed;

        public bool IsArriving { get; private set; }
        public bool IsTouching { get; private set; }
        public int EngineUpgradeLevel { get; private set; } = 3;

        public void InitializeAtStart(Player player)
        {
            _targetX = player.X;
            _targetY = player.Y;
            _vx = 0;
            _vy = 0;
            IsTouching = false;
            IsArriving = false;
        }

        public void ResetForJump(Player player)
        {
            IsArriving = false;
            IsTouching = false;
            _vx = 0;
            _vy = 0;

            double centerX = (GameConfig.VirtualWidth - player.Width) / 2;
            player.SetPosition(centerX, GameConfig.PlayerStartY, 0, GameConfig.VirtualWidth,
                GameConfig.PlayerMinY, GameConfig.VirtualHeight);
            _targetX = centerX;
            _targetY = GameConfig.PlayerStartY;
        }

        public void SetEngineUpgradeLevel(Player player, int level)
        {
            if (level < 1) level = 1;
            else if (level > 5) level = 5;

            EngineUpgradeLevel = level;
            double mult = GameConfig.GetEngineUpgradeMultiplier(level);
            player.Speed = GameConfig.PlayerBaseSpeed * mult;
            _acceleration = GameConfig.PlayerBaseAcceleration * mult;
        }

        public void SetMaxSpeed(Player player, double speed)
        {
            if (speed > 20)
            {
                player.Speed = speed;
                double ratio = speed / GameConfig.PlayerBaseSpeed;
                _acceleration = GameConfig.PlayerBaseAcceleration * ratio;
            }
        }

        public void StartArrival(Player player, GameRenderer renderer)
        {
            IsArriving = true;
            _arrivalElapsed = 0;
            _vx = 0;
            _vy = 0;
            IsTouching = false;

            double centerX = (GameConfig.VirtualWidth - player.Width) / 2;
            double offscreenY = Math.Max(780, GameConfig.VirtualHeight + 90);
            player.SetPosition(centerX, offscreenY, 0, GameConfig.VirtualWidth, 0, offscreenY + 120);
            _targetX = centerX;
            _targetY = GameConfig.PlayerStartY;

            renderer.SetArrivalEffects(1.6f, 4.2f, 1.0f);
        }

        public void ReleaseTouch()
        {
            IsTouching = false;
        }

        public void NotifyTouchPressed(Player player)
        {
            IsTouching = true;
            _targetX = player.X;
            _targetY = player.Y;
        }

        public void ResetMoveTarget(Player player)
        {
            if (IsArriving) return;
            IsTouching = false;
            _targetX = player.X;
            _targetY = player.Y;
        }

        public void ApplyTouchDelta(Player player, float dx, float dy, float canvasPixelWidth)
        {
            IsTouching = true;

            float scale = canvasPixelWidth / (float)GameConfig.VirtualWidth;
            if (scale <= 0) scale = 1f;

            const double sensitivity = 1.25;
            double virtualDx = ClampStep((dx / scale) * sensitivity, 100);
            double virtualDy = ClampStep((dy / scale) * sensitivity, 100);

            _targetX = (virtualDx * (_targetX - player.X) < -0.5) ? player.X + virtualDx : _targetX + virtualDx;
            _targetY = (virtualDy * (_targetY - player.Y) < -0.5) ? player.Y + virtualDy : _targetY + virtualDy;

            ClampTargetToBounds(player);
            ClampTargetLead(player);
        }

        public bool UpdateArrival(double dt, Player player, GameRenderer renderer)
        {
            _arrivalElapsed += dt;
            double t = _arrivalElapsed / ArrivalDuration;

            double centerX = (GameConfig.VirtualWidth - player.Width) / 2;
            double targetY = GameConfig.PlayerStartY;
            double startY = Math.Max(780, GameConfig.VirtualHeight + 90);
            double overshootY = targetY - OvershootOffsetY;

            if (t >= 1.0)
            {
                IsArriving = false;
                player.SetPosition(centerX, targetY, 0, GameConfig.VirtualWidth, GameConfig.PlayerMinY, GameConfig.VirtualHeight);
                _targetX = player.X;
                _targetY = player.Y;
                _vx = 0;
                _vy = 0;
                renderer.SetArrivalEffects(0f, 1.0f, 0f);
                return true;
            }

            const double peakT = 0.64;
            double curY;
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

            player.SetPosition(centerX, curY, 0, GameConfig.VirtualWidth, 0, startY + 120);

            double bgT = Math.Min(1.0, t / 0.90);
            float bgSpeed = (float)(1.0 + 3.2 * Math.Pow(1.0 - bgT, 2.2));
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

            renderer.SetArrivalEffects(thrustBoost, bgSpeed, warpStrength);
            return false;
        }

        public void UpdatePhysics(double dt, Player player, GameRenderer renderer, int keyboardHorizontalDir = 0)
        {
            ClampTargetToBounds(player);

            double maxX = GameConfig.VirtualWidth - player.Width;
            double minY = GameConfig.PlayerMinY;
            double maxY = GameConfig.VirtualHeight - player.Height;

            if (IsTouching)
            {
                double dx = _targetX - player.X;
                double dy = _targetY - player.Y;
                double dist = Math.Sqrt(dx * dx + dy * dy);

                double desiredVx = 0;
                double desiredVy = 0;
                if (dist > 0.05)
                {
                    const double arriveRadius = 18.0;
                    double desiredSpeed = dist < arriveRadius ? player.Speed * (dist / arriveRadius) : player.Speed;
                    desiredVx = (dx / dist) * desiredSpeed;
                    desiredVy = (dy / dist) * desiredSpeed;
                }

                double accelX = (desiredVx * _vx < -10) ? _acceleration * 1.7 : _acceleration;
                double accelY = (desiredVy * _vy < -10) ? _acceleration * 1.7 : _acceleration;

                _vx = StepToward(_vx, desiredVx, accelX * dt);
                _vy = StepToward(_vy, desiredVy, accelY * dt);

                double speed = Math.Sqrt(_vx * _vx + _vy * _vy);
                if (speed > player.Speed)
                {
                    double k = player.Speed / speed;
                    _vx *= k;
                    _vy *= k;
                }
            }
            else if (keyboardHorizontalDir != 0)
            {
                double desiredVx = Math.Sign(keyboardHorizontalDir) * player.Speed;
                double accelX = (desiredVx * _vx < -10) ? _acceleration * 1.7 : _acceleration;
                _vx = StepToward(_vx, desiredVx, accelX * dt);
                _vy *= Math.Exp(-dt * 8.5);
                if (Math.Abs(_vy) <= 6.0) _vy = 0;

                _targetX = player.X;
                _targetY = player.Y;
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

                _targetX = player.X;
                _targetY = player.Y;
            }

            if (Math.Abs(_vx) > 0.01 || Math.Abs(_vy) > 0.01)
            {
                double prevX = player.X;
                double prevY = player.Y;
                player.MoveDelta(_vx * dt, _vy * dt, 0, GameConfig.VirtualWidth, minY, GameConfig.VirtualHeight);

                if (Math.Abs(player.X - prevX) < 0.001 && ((_vx < 0 && prevX <= 0.01) || (_vx > 0 && prevX >= maxX - 0.01)))
                {
                    _vx = 0;
                }
                if (Math.Abs(player.Y - prevY) < 0.001 && ((_vy < 0 && prevY <= minY + 0.01) || (_vy > 0 && prevY >= maxY - 0.01)))
                {
                    _vy = 0;
                }
            }

            bool isCoasting = !IsTouching && keyboardHorizontalDir == 0 && (Math.Abs(_vx) > 12.0 || Math.Abs(_vy) > 12.0);
            renderer.NotifyPlayerPhysics((float)_vx, (float)_vy, (float)player.Speed, isCoasting);
        }

        private void ClampTargetToBounds(Player player)
        {
            double maxX = GameConfig.VirtualWidth - player.Width;
            double minY = GameConfig.PlayerMinY;
            double maxY = GameConfig.VirtualHeight - player.Height;

            if (_targetX < 0) _targetX = 0;
            else if (_targetX > maxX) _targetX = maxX;

            if (_targetY < minY) _targetY = minY;
            else if (_targetY > maxY) _targetY = maxY;
        }

        private void ClampTargetLead(Player player)
        {
            const double maxLead = 85;
            double leadX = _targetX - player.X;
            double leadY = _targetY - player.Y;
            double leadDist = Math.Sqrt(leadX * leadX + leadY * leadY);
            if (leadDist > maxLead)
            {
                double k = maxLead / leadDist;
                _targetX = player.X + leadX * k;
                _targetY = player.Y + leadY * k;
            }
        }

        private static double ClampStep(double value, double maxAbs)
        {
            if (value > maxAbs) return maxAbs;
            if (value < -maxAbs) return -maxAbs;
            return value;
        }

        private static double StepToward(double current, double target, double maxDelta)
        {
            double diff = target - current;
            if (Math.Abs(diff) <= maxDelta) return target;
            return current + Math.Sign(diff) * maxDelta;
        }
    }
}
