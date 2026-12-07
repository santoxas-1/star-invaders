using SpaceInvaders.Models;

namespace SpaceInvaders.Services
{
    // Плеер коротких звуков нажатия интерфейса: платформа даёт свою реализацию
    public interface IClickSoundPlayer
    {
        void Play(ClickSoundKind kind);

        // Звук выстрела игрока с учётом количества стволов (1..3)
        void PlayPlayerShot(int barrels = 1);

        // Попадание по врагу, пережившему удар
        void PlayEnemyHit();

        // Взрыв уничтоженного врага (isLargeTarget — босс или крупный астероид)
        void PlayEnemyExplosion(bool isLargeTarget = false);

        // Подбор золотого жетона в бою (с восходящей лесенкой тона при серии)
        void PlayLootToken();

        // Переключает набор звуков; filePath == null — встроенный набор из APK.
        // false означает, что скачанный файл не удалось загрузить и звук не сменился.
        bool ApplyPack(ClickSoundPack pack, string filePath);
    }
}
