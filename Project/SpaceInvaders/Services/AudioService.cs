using System;
using Xamarin.Essentials;

namespace SpaceInvaders.Services
{
    // Базовая реализация звукового сервиса (управляет флагом звука из Preferences)
    public class AudioService : IAudioService
    {
        private const string SoundKey = "sound.enabled";

        public bool IsSoundEnabled
        {
            get => Preferences.Get(SoundKey, true);
            set => Preferences.Set(SoundKey, value);
        }

        // Платформо-зависимые действия (заглушки для общего проекта, переопределяются в Android)
        public virtual void PlayLaser()
        {
        }

        public virtual void PlayEnemyShoot()
        {
        }

        public virtual void PlayExplosion()
        {
        }

        public virtual void PlayPlayerHit()
        {
        }

        public virtual void PlayGameOver()
        {
        }

        public virtual void PlayWaveWin()
        {
        }
    }
}
