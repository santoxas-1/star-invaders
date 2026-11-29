using System;
using Android.Media;
using SpaceInvaders.Services;
using Xamarin.Forms;

[assembly: Dependency(typeof(SpaceInvaders.Droid.Services.AndroidAudioService))]
namespace SpaceInvaders.Droid.Services
{
    // Реализация воспроизведения звуковых эффектов для Android через ToneGenerator
    public class AndroidAudioService : AudioService
    {
        private ToneGenerator _toneGenerator;

        public AndroidAudioService()
        {
            try
            {
                _toneGenerator = new ToneGenerator(Stream.Music, 85);
            }
            catch
            {
                // Игнорируем ошибку инициализации аудиопотока
            }
        }

        // Звук выстрела лазера игрока (короткий высокий писк)
        public override void PlayLaser()
        {
            if (!IsSoundEnabled || _toneGenerator == null) return;
            try { _toneGenerator.StartTone(Tone.PropBeep2, 60); } catch { }
        }

        // Звук выстрела пришельца
        public override void PlayEnemyShoot()
        {
            if (!IsSoundEnabled || _toneGenerator == null) return;
            try { _toneGenerator.StartTone(Tone.PropBeep, 45); } catch { }
        }

        // Звук взрыва пришельца
        public override void PlayExplosion()
        {
            if (!IsSoundEnabled || _toneGenerator == null) return;
            try { _toneGenerator.StartTone(Tone.PropNack, 140); } catch { }
        }

        // Звук попадания во врага или игрока
        public override void PlayPlayerHit()
        {
            if (!IsSoundEnabled || _toneGenerator == null) return;
            try { _toneGenerator.StartTone(Tone.PropPrompt, 180); } catch { }
        }

        // Звук окончания игры (Game Over)
        public override void PlayGameOver()
        {
            if (!IsSoundEnabled || _toneGenerator == null) return;
            try { _toneGenerator.StartTone(Tone.PropNack, 450); } catch { }
        }

        // Звук победы в волне
        public override void PlayWaveWin()
        {
            if (!IsSoundEnabled || _toneGenerator == null) return;
            try { _toneGenerator.StartTone(Tone.PropAck, 350); } catch { }
        }
    }
}