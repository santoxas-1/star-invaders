namespace SpaceInvaders.Services
{
    // Заглушка для платформ и тестов, где звуки нажатия не проигрываются
    public sealed class NullClickSoundPlayer : IClickSoundPlayer
    {
        public void Play(ClickSoundKind kind)
        {
        }
    }
}
