using SpaceInvaders.Models;

namespace SpaceInvaders.Services
{
    // Контроллер печати реплик Ареса-2 с посимвольным появлением текста
    public class DialogController
    {
        private const double DefaultCharsPerSecond = 38.0;

        private string _fullText = string.Empty;
        private double _typeAccumulator;

        public string VisibleText { get; private set; } = string.Empty;
        public SlideMood Mood { get; private set; } = SlideMood.Prototype;
        public bool IsTyping { get; private set; }
        public bool IsVisible { get; private set; }

        public void Start(string fullText, SlideMood mood)
        {
            _fullText = fullText ?? string.Empty;
            _typeAccumulator = 0;
            VisibleText = string.Empty;
            Mood = mood;
            IsTyping = _fullText.Length > 0;
            IsVisible = !string.IsNullOrEmpty(_fullText);
        }

        public void Clear()
        {
            _fullText = string.Empty;
            _typeAccumulator = 0;
            VisibleText = string.Empty;
            IsTyping = false;
            IsVisible = false;
        }

        public void Hide()
        {
            IsVisible = false;
        }

        public bool Complete()
        {
            if (!IsTyping)
            {
                return false;
            }

            VisibleText = _fullText;
            IsTyping = false;
            return true;
        }

        public bool Update(double dt, double charsPerSecond = DefaultCharsPerSecond)
        {
            if (!IsTyping)
            {
                return false;
            }

            _typeAccumulator += dt * charsPerSecond;
            int targetCount = (int)_typeAccumulator;
            if (targetCount >= _fullText.Length)
            {
                VisibleText = _fullText;
                IsTyping = false;
                return true;
            }

            if (targetCount > VisibleText.Length)
            {
                VisibleText = _fullText.Substring(0, targetCount);
                return true;
            }

            return false;
        }
    }
}
