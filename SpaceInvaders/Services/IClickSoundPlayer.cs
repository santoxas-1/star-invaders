namespace SpaceInvaders.Services
{
    // Плеер коротких звуков нажатия интерфейса: платформа даёт свою реализацию
    public interface IClickSoundPlayer
    {
        void Play(ClickSoundKind kind);
    }
}
