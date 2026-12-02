using System;
using SpaceInvaders.Models;
using Xamarin.Essentials;

namespace SpaceInvaders.Services
{
    // Координатор ввода игрока: клавиатура, экранные кнопки ◀ ▶ Огонь и настройка схемы управления
    internal sealed class GameInputCoordinator
    {
        private bool _keyboardSubscribed;
        private bool _keyLeftHeld;
        private bool _keyRightHeld;
        private bool _keyFireHeld;
        private Action _onPauseRequested;

        public bool UseOnScreenButtons { get; private set; }
        public OnScreenControlState OnScreenControls { get; private set; }

        public int MoveDirection =>
            ((_keyRightHeld || OnScreenControls.RightHeld) ? 1 : 0)
            - ((_keyLeftHeld || OnScreenControls.LeftHeld) ? 1 : 0);

        public bool IsFireHeld => _keyFireHeld || OnScreenControls.FireHeld;

        public bool RefreshControlScheme()
        {
            bool next;
            try
            {
                string scheme = Preferences.Get(GameConfig.ControlSchemeKey, GameConfig.ControlSchemeTouch);
                next = scheme == GameConfig.ControlSchemeButtons;
            }
            catch
            {
                next = false;
            }

            if (next == UseOnScreenButtons)
            {
                return false;
            }

            UseOnScreenButtons = next;
            return true;
        }

        public bool SetOnScreenControls(OnScreenControlState state, bool allowInput)
        {
            if (!allowInput)
            {
                OnScreenControls = default;
                return false;
            }

            OnScreenControls = state;
            return state.LeftHeld || state.RightHeld || state.FireHeld;
        }

        public void ResetOnScreenControls()
        {
            OnScreenControls = default;
        }

        public void ResetKeyboardInput()
        {
            _keyLeftHeld = false;
            _keyRightHeld = false;
            _keyFireHeld = false;
        }

        public void SubscribeKeyboard(IKeyboardService keyboard, Action onPauseRequested)
        {
            if (keyboard == null || _keyboardSubscribed)
            {
                return;
            }

            _onPauseRequested = onPauseRequested;
            _keyboardSubscribed = true;
            keyboard.OnLeftKeyDown += OnKeyLeftDown;
            keyboard.OnLeftKeyUp += OnKeyLeftUp;
            keyboard.OnRightKeyDown += OnKeyRightDown;
            keyboard.OnRightKeyUp += OnKeyRightUp;
            keyboard.OnFireKeyDown += OnKeyFireDown;
            keyboard.OnFireKeyUp += OnKeyFireUp;
            keyboard.OnPauseKeyDown += OnKeyPauseDown;
        }

        public void UnsubscribeKeyboard(IKeyboardService keyboard)
        {
            if (keyboard == null || !_keyboardSubscribed)
            {
                return;
            }

            _keyboardSubscribed = false;
            keyboard.OnLeftKeyDown -= OnKeyLeftDown;
            keyboard.OnLeftKeyUp -= OnKeyLeftUp;
            keyboard.OnRightKeyDown -= OnKeyRightDown;
            keyboard.OnRightKeyUp -= OnKeyRightUp;
            keyboard.OnFireKeyDown -= OnKeyFireDown;
            keyboard.OnFireKeyUp -= OnKeyFireUp;
            keyboard.OnPauseKeyDown -= OnKeyPauseDown;
            _onPauseRequested = null;
        }

        private void OnKeyLeftDown() => _keyLeftHeld = true;
        private void OnKeyLeftUp() => _keyLeftHeld = false;
        private void OnKeyRightDown() => _keyRightHeld = true;
        private void OnKeyRightUp() => _keyRightHeld = false;
        private void OnKeyFireDown() => _keyFireHeld = true;
        private void OnKeyFireUp() => _keyFireHeld = false;
        private void OnKeyPauseDown() => _onPauseRequested?.Invoke();
    }
}
