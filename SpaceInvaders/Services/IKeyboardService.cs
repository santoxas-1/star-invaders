using System;

namespace SpaceInvaders.Services
{
    // Сервис аппаратной клавиатуры (для стрелок и пробела на эмуляторе)
    public interface IKeyboardService
    {
        // События нажатия и отпускания клавиш
        event Action OnLeftKeyDown;
        event Action OnLeftKeyUp;
        event Action OnRightKeyDown;
        event Action OnRightKeyUp;
        event Action OnFireKeyDown;
        event Action OnFireKeyUp;
        event Action OnPauseKeyDown;

        // Обработка кода клавиши от платформы
        void HandleKeyDown(int keyCode);
        void HandleKeyUp(int keyCode);
    }
}
