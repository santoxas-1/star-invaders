using SpaceInvaders.Models;

namespace SpaceInvaders.Services
{
    // Заглушка для платформ и тестов, где звуки нажатия не проигрываются
    public sealed class NullClickSoundPlayer : IClickSoundPlayer
    {
        public void Play(ClickSoundKind kind)
        {
        }

        public void PlayPlayerShot(int barrels = 1)
        {
        }

        public bool ApplyPack(ClickSoundPack pack, string filePath)
        {
            return true;
        }
    }
}
