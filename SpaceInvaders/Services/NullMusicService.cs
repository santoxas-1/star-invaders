namespace SpaceInvaders.Services
{
    // Заглушка музыки для платформ и тестов, где реального звука нет
    public sealed class NullMusicService : IMusicService
    {
        public bool IsPlaying => false;

        public void PlayMenuLoop()
        {
        }

        public void PlayBattleLoop()
        {
        }

        public void PlayShopLoop()
        {
        }

        public void StopShopLoop()
        {
        }

        public void Pause()
        {
        }

        public void Resume()
        {
        }

        public void Stop()
        {
        }

        public void ApplyVolume(int percent)
        {
        }
    }
}
