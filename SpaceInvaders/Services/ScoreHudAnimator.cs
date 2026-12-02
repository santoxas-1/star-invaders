using System;
using System.Globalization;

namespace SpaceInvaders.Services
{
    // Аниматор плавного счётчика очков боевого HUD
    internal sealed class ScoreHudAnimator
    {
        private int _targetScore;
        private double _displayedScoreValue;
        private int _lastFormattedScore = -1;

        public string ScoreText { get; private set; } = "0";

        public bool Update(double dt, int rawScore, CultureInfo culture, out bool scoreIncreased)
        {
            scoreIncreased = false;
            int actualScore = Math.Max(0, rawScore);
            if (actualScore > _targetScore)
            {
                _targetScore = actualScore;
                scoreIncreased = true;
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
            return RefreshFormatted(rounded, culture, force: false);
        }

        public bool SyncImmediate(int rawScore, CultureInfo culture)
        {
            int actualScore = Math.Max(0, rawScore);
            _targetScore = actualScore;
            _displayedScoreValue = actualScore;
            _lastFormattedScore = -1;
            return RefreshFormatted(actualScore, culture, force: true);
        }

        public bool RefreshLast(int fallbackScore, CultureInfo culture)
        {
            int value = _lastFormattedScore < 0 ? Math.Max(0, fallbackScore) : _lastFormattedScore;
            return RefreshFormatted(value, culture, force: true);
        }

        private bool RefreshFormatted(int displayScore, CultureInfo culture, bool force)
        {
            if (!force && displayScore == _lastFormattedScore)
            {
                return false;
            }

            _lastFormattedScore = displayScore;
            ScoreText = displayScore.ToString("N0", culture ?? CultureInfo.CurrentCulture);
            return true;
        }
    }
}
