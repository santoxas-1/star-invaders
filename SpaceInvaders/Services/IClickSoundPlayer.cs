using SpaceInvaders.Models;

namespace SpaceInvaders.Services
{
    // Плеер коротких звуков нажатия интерфейса: платформа даёт свою реализацию
    public interface IClickSoundPlayer
    {
        void Play(ClickSoundKind kind);

        // Переключает набор звуков; filePath == null — встроенный набор из APK.
        // false означает, что скачанный файл не удалось загрузить и звук не сменился.
        bool ApplyPack(ClickSoundPack pack, string filePath);
    }
}
