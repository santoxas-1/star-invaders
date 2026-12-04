using System;
using Android.App;
using Android.Media;
using Android.OS;
using SpaceInvaders.Services;

namespace SpaceInvaders.Droid.Services
{
    // Три коротких WAV через SoundPool: кнопка, вкладка и отказ заблокированной кнопки
    public sealed class AndroidClickSoundService : IClickSoundPlayer, IDisposable
    {
        private const int MaxStreams = 4;

        // Чуть тише полной шкалы: клик слышен, но не перекрывает музыку меню
        private const float Volume = 0.6f;

        // Лёгкий разброс высоты, чтобы серия нажатий не звучала механически
        private const float RateJitter = 0.03f;

        private readonly SoundPool _pool;
        private readonly int[] _soundIds = new int[3];
        private readonly Random _random = new Random();
        private bool _disposed;

        public AndroidClickSoundService()
        {
            _pool = CreatePool();
            _soundIds[(int)ClickSoundKind.Tap] = Load(Resource.Raw.ui_click_tap);
            _soundIds[(int)ClickSoundKind.Select] = Load(Resource.Raw.ui_click_sel);
            _soundIds[(int)ClickSoundKind.Blocked] = Load(Resource.Raw.ui_click_blocked);
        }

        public void Play(ClickSoundKind kind)
        {
            if (_disposed)
            {
                return;
            }

            int index = (int)kind;
            if (index < 0 || index >= _soundIds.Length)
            {
                return;
            }

            int soundId = _soundIds[index];
            if (soundId <= 0)
            {
                // SoundPool ещё не успел загрузить файл — пропуск лучше, чем задержка нажатия
                return;
            }

            float rate = 1f + ((float)_random.NextDouble() * 2f - 1f) * RateJitter;
            _pool.Play(soundId, Volume, Volume, 1, 0, rate);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _pool.Release();
            _pool.Dispose();
        }

        private int Load(int resourceId)
        {
            return _pool.Load(Application.Context, resourceId, 1);
        }

        private static SoundPool CreatePool()
        {
            AudioAttributes attributes = new AudioAttributes.Builder()
                .SetUsage(AudioUsageKind.Game)
                .SetContentType(AudioContentType.Sonification)
                .Build();

            return new SoundPool.Builder()
                .SetMaxStreams(MaxStreams)
                .SetAudioAttributes(attributes)
                .Build();
        }
    }
}
