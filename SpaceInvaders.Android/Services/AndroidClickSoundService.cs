using System;
using System.Diagnostics;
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

        // Сколько ждём догрузки файла, чтобы доиграть нажатие, сделанное до готовности
        private const long PendingWindowMs = 2000;

        // Скачанный набор — один файл: вкладка выше и короче, заблокированная кнопка ниже и глуше
        private static readonly float[] PackRates = { 1f, 1.29f, 0.72f };
        private static readonly float[] PackVolumes = { 1f, 0.9f, 0.75f };

        private const int BuiltInCount = 6;
        private readonly object _sync = new object();
        private readonly SoundPool _pool;
        private readonly int[] _builtInIds = new int[BuiltInCount];
        private readonly bool[] _builtInReady = new bool[BuiltInCount];
        private readonly Random _random = new Random();

        private int _packSoundId;
        private bool _packReady;
        private int _pendingKind = -1;
        private bool _pendingIsPack;
        private long _pendingAtMs;
        private ClickSoundPack _activePack = ClickSoundPack.CreateClassic();
        private bool _disposed;

        public AndroidClickSoundService()
        {
            _pool = CreatePool();
            _pool.SetOnLoadCompleteListener(new LoadCompleteListener(this));

            // Загрузка идёт в фоне; нажатие до готовности доиграем после загрузки
            _builtInIds[(int)ClickSoundKind.Tap] = Load(Resource.Raw.ui_click_tap);
            _builtInIds[(int)ClickSoundKind.Select] = Load(Resource.Raw.ui_click_sel);
            _builtInIds[(int)ClickSoundKind.Blocked] = Load(Resource.Raw.ui_click_blocked);
            _builtInIds[(int)ClickSoundKind.ShopOpen] = Load(Resource.Raw.ui_shop_open);
            _builtInIds[(int)ClickSoundKind.ShopBuy] = Load(Resource.Raw.ui_shop_buy);
            _builtInIds[(int)ClickSoundKind.ShopDenied] = Load(Resource.Raw.ui_shop_denied);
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
                lock (_sync)
                {
                    UnloadPackLocked();
                    _activePack = target;
                }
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

            lock (_sync)
            {
                UnloadPackLocked();
                _packSoundId = loaded;
                _packReady = false;
                _activePack = target;
            }
            return true;
        }

        public void Play(ClickSoundKind kind)
        {
            if (_disposed)
            {
                return;
            }

            int index = (int)kind;
            if (index < 0 || index >= BuiltInCount || DevSoundSettings.IsClickSoundMuted(kind))
            {
                return;
            }

            lock (_sync)
            {
                bool isPack = _packSoundId > 0 && index < PackRates.Length;
                bool ready = isPack ? _packReady : _builtInReady[index];

                if (ready)
                {
                    PlayNowLocked(index, isPack);
                    return;
                }

                // Файл ещё грузится: запоминаем нажатие и доиграем его после загрузки
                _pendingKind = index;
                _pendingIsPack = isPack;
                _pendingAtMs = Stopwatch.GetTimestamp() / (Stopwatch.Frequency / 1000);
            }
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

        // Вызывается SoundPool из фонового потока после окончания загрузки файла
        private void OnSampleLoaded(int sampleId, int status)
        {
            lock (_sync)
            {
                if (_disposed)
                {
                    return;
                }

                bool isPack = _packSoundId > 0 && sampleId == _packSoundId;
                if (isPack)
                {
                    _packReady = status == 0;
                }
                else
                {
                    int index = IndexOfBuiltIn(sampleId);
                    if (index >= 0)
                    {
                        _builtInReady[index] = status == 0;
                    }
                }

                if (_pendingKind < 0)
                {
                    return;
                }

                bool pendingReady = _pendingIsPack
                    ? _packReady
                    : _builtInReady[_pendingKind];
                if (!pendingReady)
                {
                    return;
                }

                long nowMs = Stopwatch.GetTimestamp() / (Stopwatch.Frequency / 1000);
                if (nowMs - _pendingAtMs > PendingWindowMs)
                {
                    _pendingKind = -1;
                    return;
                }

                int kind = _pendingKind;
                bool usePack = _pendingIsPack;
                _pendingKind = -1;
                PlayNowLocked(kind, usePack);
            }
        }

        private void PlayNowLocked(int index, bool usePack)
        {
            ClickSoundKind kind = (ClickSoundKind)index;
            float packMultiplier = usePack ? PackVolumes[index] : 1f;
            float volume = DevSoundSettings.GetEffectiveClickVolume(kind, packMultiplier);
            if (volume <= 0f)
            {
                return;
            }

            float jitter = 1f + ((float)_random.NextDouble() * 2f - 1f) * RateJitter;

            if (usePack)
            {
                _pool.Play(_packSoundId, volume, volume, 1, 0, PackRates[index] * jitter);
                return;
            }

            int soundId = _builtInIds[index];
            if (soundId <= 0)
            {
                return;
            }

            _pool.Play(soundId, volume, volume, 1, 0, jitter);
        }

        private int IndexOfBuiltIn(int sampleId)
        {
            for (int i = 0; i < _builtInIds.Length; i++)
            {
                if (_builtInIds[i] == sampleId)
                {
                    return i;
                }
            }
            return -1;
        }

        private void UnloadPackLocked()
        {
            if (_packSoundId > 0)
            {
                _pool.Unload(_packSoundId);
                _packSoundId = 0;
            }
            _packReady = false;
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

        private sealed class LoadCompleteListener : Java.Lang.Object, SoundPool.IOnLoadCompleteListener
        {
            private readonly AndroidClickSoundService _owner;

            public LoadCompleteListener(AndroidClickSoundService owner)
            {
                _owner = owner;
            }

            public void OnLoadComplete(SoundPool soundPool, int sampleId, int status)
            {
                _owner.OnSampleLoaded(sampleId, status);
            }
        }
    }
}
