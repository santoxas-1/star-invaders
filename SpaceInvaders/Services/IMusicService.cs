namespace SpaceInvaders.Services
{
    // Контракт фоновой музыки меню: общий код не знает, чем именно её играют
    public interface IMusicService
    {
        bool IsPlaying { get; }

        // Запускает зацикленную музыку меню (повторный вызов ничего не ломает)
        void PlayMenuLoop();

        // Ставит на паузу, когда приложение уходит в фон
        void Pause();

        // Продолжает с того же места, если была пауза
        void Resume();

        // Останавливает и освобождает плеер (например, при входе в бой)
        void Stop();

        // Меняет громкость музыки в процентах (0–100) на лету
        void ApplyVolume(int percent);
    }
}
