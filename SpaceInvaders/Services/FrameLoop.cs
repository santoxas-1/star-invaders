using System;
using Xamarin.Forms;

namespace SpaceInvaders.Services
{
    // Общий 60fps цикл кадров с вычислением и ограничением delta-time
    public class FrameLoop
    {
        private readonly Func<double, bool> _onTick;
        private readonly double _maxDelta;
        private bool _isRunning;
        private DateTime _lastTick;

        public bool IsRunning => _isRunning;

        public FrameLoop(Action<double> onTick, double maxDelta = 0.1)
            : this(dt =>
            {
                onTick(dt);
                return true;
            }, maxDelta)
        {
        }

        public FrameLoop(Func<double, bool> onTick, double maxDelta = 0.1)
        {
            _onTick = onTick ?? throw new ArgumentNullException(nameof(onTick));
            _maxDelta = maxDelta > 0 ? maxDelta : 0.1;
        }

        public void Start()
        {
            if (_isRunning)
            {
                return;
            }

            _isRunning = true;
            _lastTick = DateTime.UtcNow;

            Device.StartTimer(TimeSpan.FromMilliseconds(16), () =>
            {
                if (!_isRunning)
                {
                    return false;
                }

                var now = DateTime.UtcNow;
                double dt = (now - _lastTick).TotalSeconds;
                _lastTick = now;

                if (dt > _maxDelta) dt = _maxDelta;
                if (dt <= 0) dt = 0.016;

                if (!_onTick(dt))
                {
                    _isRunning = false;
                }
                return _isRunning;
            });
        }

        public void Stop()
        {
            _isRunning = false;
        }
    }
}
