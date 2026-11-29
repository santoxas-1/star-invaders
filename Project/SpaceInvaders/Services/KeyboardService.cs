using System;

namespace SpaceInvaders.Services
{
    // Реализация сервиса клавиатуры
    public class KeyboardService : IKeyboardService
    {
        public event Action OnLeftKeyDown;
        public event Action OnLeftKeyUp;
        public event Action OnRightKeyDown;
        public event Action OnRightKeyUp;
        public event Action OnFireKeyDown;
        public event Action OnFireKeyUp;
        public event Action OnPauseKeyDown;

        // Коды клавиш Android (KeyEvent)
        private const int KeyDpadLeft = 21;
        private const int KeyDpadRight = 22;
        private const int KeyDpadCenter = 23;
        private const int KeyA = 29;
        private const int KeyD = 32;
        private const int KeyP = 44;
        private const int KeySpace = 62;
        private const int KeyButtonA = 96;
        private const int KeyEscape = 111;

        // Обработка нажатия клавиши
        public void HandleKeyDown(int keyCode)
        {
            switch (keyCode)
            {
                case KeyDpadLeft:
                case KeyA:
                    OnLeftKeyDown?.Invoke();
                    break;

                case KeyDpadRight:
                case KeyD:
                    OnRightKeyDown?.Invoke();
                    break;

                case KeySpace:
                case KeyDpadCenter:
                case KeyButtonA:
                    OnFireKeyDown?.Invoke();
                    break;

                case KeyP:
                case KeyEscape:
                    OnPauseKeyDown?.Invoke();
                    break;
            }
        }

        // Обработка отпускания клавиши
        public void HandleKeyUp(int keyCode)
        {
            switch (keyCode)
            {
                case KeyDpadLeft:
                case KeyA:
                    OnLeftKeyUp?.Invoke();
                    break;

                case KeyDpadRight:
                case KeyD:
                    OnRightKeyUp?.Invoke();
                    break;

                case KeySpace:
                case KeyDpadCenter:
                case KeyButtonA:
                    OnFireKeyUp?.Invoke();
                    break;
            }
        }
    }
}
