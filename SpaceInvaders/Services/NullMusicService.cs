namespace SpaceInvaders.Services
{
    // Заглушка музыки для платформ и тестов, где реального звука нет
    public sealed class NullMusicService : IMusicService
    {
        public bool IsPlaying => false;
        public int BattlePositionFrames => 0;

        public void PlayMenuLoop()
        {
        }

        public void PlayBattleLoop()
        {
        }

        public void PlayMapLoop()
        {
        }

        public void SetMapPosition(int framePosition)
        {
        }

        public void SetBattlePosition(int framePosition)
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

        public void PauseWithFade()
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

        public void RestorePausedBattle(int framePosition)
        {
        }

        public void RestorePausedMap()
        {
        }
    }
}
