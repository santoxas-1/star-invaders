namespace SpaceInvaders.Services
{
    // Сервис звуковых эффектов игры
    public interface IAudioService
    {
        // Включён ли звук в настройках
        bool IsSoundEnabled { get; set; }

        void PlayLaser();
        void PlayEnemyShoot();
        void PlayExplosion();
        void PlayPlayerHit();
        void PlayGameOver();
        void PlayWaveWin();
    }
}
