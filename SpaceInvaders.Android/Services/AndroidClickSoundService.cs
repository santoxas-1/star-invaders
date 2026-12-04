using System;
using System.IO;
using Android.App;
using Android.Media;
using SpaceInvaders.Models;
using SpaceInvaders.Services;

namespace SpaceInvaders.Droid.Services
{
    // Звуки нажатия через SoundPool: встроенный набор из трёх WAV или скачанный
    // с GitHub один файл, из которого высота берётся сдвигом проигрывания.
    public sealed class AndroidClickSoundService : IClickSoundPlayer, IDisposable
    {
        private const int MaxStreams = 4;

        // Чуть тише полной шкалы: клик слышен, но не перекрывает музыку меню
        private const float BaseVolume = 0.6f;

        // Лёгкий разброс высоты, чтобы серия нажатий не звучала механически
        private const float RateJitter = 0.03f;

        // Скачанный набор — один файл: вкладка выше и короче, заблокированная кнопка ниже и глуше
        private static readonly float[] PackRates = { 1f, 1.29f, 0.72f };
        private static readonly float[] PackVolumes = { 1f, 0.9f, 0.75f };

        private readonly SoundPool _pool;
        private readonly int[] _builtInIds = new int[3];
        private readonly Random _random = new Random();
        private int _packSoundId;
        private ClickSoundPack _activePack = ClickSoundPack.CreateClassic();
        private bool _disposed;

        public AndroidClickSoundService()
        {
            _pool = CreatePool();
            _builtInIds[(int)ClickSoundKind.Tap] = Load(Resource.Raw.ui_click_tap);
            _builtInIds[(int)ClickSoundKind.Select] = Load(Resource.Raw.ui_click_sel);
            _builtInIds[(int)ClickSoundKind.Blocked] = Load(Resource.Raw.ui_click_blocked);
        }

        public bool ApplyPack(ClickSoundPack pack, string filePath)
        {
            if (_disposed)
            {
                return false;
            }

            ClickSoundPack target = pack ?? ClickSoundPack.CreateClassic();
            if (target.IsBuiltIn)
            {
                UnloadPackLocked();
                _activePack = target;
                return true;
            }

            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            {
                return false;
            }

            int loaded = _pool.Load(filePath, 1);
            if (loaded <= 0)
            {
                return false;
            }

            UnloadPackLocked();
            _packSoundId = loaded;
            _activePack = target;
            return true;
        }

        public void Play(ClickSoundKind kind)
        {
            if (_disposed)
            {
                return;
            }

            int index = (int)kind;
            if (index < 0 || index > 2)
            {
                return;
            }

            float jitter = 1f + ((float)_random.NextDouble() * 2f - 1f) * RateJitter;

            if (_packSoundId > 0)
            {
                _pool.Play(_packSoundId, BaseVolume * PackVolumes[index], BaseVolume * PackVolumes[index], 1, 0, PackRates[index] * jitter);
                return;
            }

            int soundId = _builtInIds[index];
            if (soundId <= 0)
            {
                // SoundPool ещё не успел загрузить файл — пропуск лучше, чем задержка нажатия
                return;
            }

            _pool.Play(soundId, BaseVolume, BaseVolume, 1, 0, jitter);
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

        private void UnloadPackLocked()
        {
            if (_packSoundId > 0)
            {
                _pool.Unload(_packSoundId);
                _packSoundId = 0;
            }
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
