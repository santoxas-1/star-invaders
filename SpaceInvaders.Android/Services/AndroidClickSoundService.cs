using System;
using System.Diagnostics;
using System.IO;
using Android.App;
using Android.Media;
using Android.OS;
using SpaceInvaders.Models;
using SpaceInvaders.Services;

namespace SpaceInvaders.Droid.Services
{
    // Звуки нажатия и выстрела игрока через SoundPool: встроенные WAV из APK.
    public sealed class AndroidClickSoundService : IClickSoundPlayer, IDisposable
    {
        private const int MaxStreams = 14;

        // Лёгкий разброс высоты, чтобы серия нажатий или выстрелов не звучала механически
        private const float RateJitter = 0.03f;
        private const float ShotRateJitter = 0.04f;
        private const float ExplosionRateJitter = 0.05f;
        private const long ShotStaggerMs = 15;
        private const long HitCooldownMs = 50;
        private const long ExplosionCooldownMs = 45;
        private const long LootMinGapMs = 25;
        private const long LootChainResetMs = 650;
        private const int LootMaxChainSteps = 8;
        private const float LootChainStepRate = 0.045f;

        // Сколько ждём догрузки файла, чтобы доиграть нажатие, сделанное до готовности
        private const long PendingWindowMs = 2000;

        // Скачанный набор — один файл: вкладка выше и короче, заблокированная кнопка ниже и глуше
        private static readonly float[] PackRates = { 1f, 1.29f, 0.72f };
        private static readonly float[] PackVolumes = { 1f, 0.9f, 0.75f };

        private const int BuiltInCount = 6;
        private const int CombatShot = 0;
        private const int CombatHit = 1;
        private const int CombatExplosion = 2;
        private const int CombatLoot = 3;
        private const int CombatCount = 4;

        private readonly object _sync = new object();
        private readonly SoundPool _pool;
        private readonly Handler _mainHandler;
        private readonly int[] _builtInIds = new int[BuiltInCount];
        private readonly bool[] _builtInReady = new bool[BuiltInCount];
        private readonly int[] _combatIds = new int[CombatCount];
        private readonly bool[] _combatReady = new bool[CombatCount];
        private readonly long[] _combatLastMs = new long[CombatCount];
        private readonly Random _random = new Random();

        private int _pendingShotBarrels;
        private long _pendingShotAtMs;
        private int _lootChainStep;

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
            _mainHandler = new Handler(Looper.MainLooper);
            _pool.SetOnLoadCompleteListener(new LoadCompleteListener(this));

            // Загрузка идёт в фоне; нажатие до готовности доиграем после загрузки
            _builtInIds[(int)ClickSoundKind.Tap] = Load(Resource.Raw.ui_click_tap);
            _builtInIds[(int)ClickSoundKind.Select] = Load(Resource.Raw.ui_click_sel);
            _builtInIds[(int)ClickSoundKind.Blocked] = Load(Resource.Raw.ui_click_blocked);
            _builtInIds[(int)ClickSoundKind.ShopOpen] = Load(Resource.Raw.ui_shop_open);
            _builtInIds[(int)ClickSoundKind.ShopBuy] = Load(Resource.Raw.ui_shop_buy);
            _builtInIds[(int)ClickSoundKind.ShopDenied] = Load(Resource.Raw.ui_shop_denied);
            _combatIds[CombatShot] = Load(Resource.Raw.sfx_shot_blaster);
            _combatIds[CombatHit] = Load(Resource.Raw.sfx_enemy_hit);
            _combatIds[CombatExplosion] = Load(Resource.Raw.sfx_explosion_small);
            _combatIds[CombatLoot] = Load(Resource.Raw.sfx_loot_token);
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

        public void PlayPlayerShot(int barrels = 1)
        {
            if (_disposed || DevSoundSettings.IsSoundMuted(GameSoundId.PlayerShot))
            {
                return;
            }

            int clampedBarrels = barrels < 1 ? 1 : (barrels > 3 ? 3 : barrels);
            float baseVolume = DevSoundSettings.GetEffectiveSfxVolume(GameSoundId.PlayerShot);
            if (baseVolume <= 0f)
            {
                return;
            }

            lock (_sync)
            {
                if (!_combatReady[CombatShot] || _combatIds[CombatShot] <= 0)
                {
                    _pendingShotBarrels = clampedBarrels;
                    _pendingShotAtMs = NowMs();
                    return;
                }
            }

            TriggerPlayerShotBurst(clampedBarrels, baseVolume);
        }

        public void PlayEnemyHit()
        {
            if (_disposed || DevSoundSettings.IsSoundMuted(GameSoundId.EnemyHit))
            {
                return;
            }

            float volume = DevSoundSettings.GetEffectiveSfxVolume(GameSoundId.EnemyHit);
            if (volume <= 0f)
            {
                return;
            }

            PlayCombatSample(CombatHit, volume, 1f, ShotRateJitter, HitCooldownMs);
        }

        public void PlayEnemyExplosion(bool isLargeTarget = false)
        {
            if (_disposed || DevSoundSettings.IsSoundMuted(GameSoundId.EnemyExplosion))
            {
                return;
            }

            float volume = DevSoundSettings.GetEffectiveSfxVolume(
                GameSoundId.EnemyExplosion,
                isLargeTarget ? 1.15f : 1f);
            if (volume <= 0f)
            {
                return;
            }

            float baseRate = isLargeTarget ? 0.80f : 1f;
            long cooldownMs = isLargeTarget ? 0 : ExplosionCooldownMs;
            PlayCombatSample(CombatExplosion, volume, baseRate, ExplosionRateJitter, cooldownMs);
        }

        public void PlayLootToken()
        {
            if (_disposed || DevSoundSettings.IsSoundMuted(GameSoundId.LootToken))
            {
                return;
            }

            float volume = DevSoundSettings.GetEffectiveSfxVolume(GameSoundId.LootToken);
            if (volume <= 0f)
            {
                return;
            }

            int soundId;
            float rate;
            lock (_sync)
            {
                if (_disposed || !_combatReady[CombatLoot] || _combatIds[CombatLoot] <= 0)
                {
                    return;
                }

                long now = NowMs();
                long last = _combatLastMs[CombatLoot];
                if (last > 0 && now - last < LootMinGapMs)
                {
                    return;
                }

                _lootChainStep = last > 0 && now - last <= LootChainResetMs
                    ? Math.Min(LootMaxChainSteps, _lootChainStep + 1)
                    : 0;
                _combatLastMs[CombatLoot] = now;
                soundId = _combatIds[CombatLoot];
                rate = 1f + _lootChainStep * LootChainStepRate;
            }

            _pool.Play(soundId, volume, volume, 1, 0, rate);
        }

        public void Dispose()
        {
            lock (_sync)
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;
            }

            _mainHandler?.RemoveCallbacksAndMessages(null);
            _mainHandler?.Dispose();
            _pool.Release();
            _pool.Dispose();
        }

        // Вызывается SoundPool из фонового потока после окончания загрузки файла
        private void OnSampleLoaded(int sampleId, int status)
        {
            int pendingBarrelsToPlay = 0;

            lock (_sync)
            {
                if (_disposed)
                {
                    return;
                }

                int combatIndex = IndexOfSample(_combatIds, sampleId);
                if (combatIndex >= 0)
                {
                    _combatReady[combatIndex] = status == 0;
                    if (combatIndex == CombatShot && _combatReady[CombatShot] && _pendingShotBarrels > 0)
                    {
                        if (NowMs() - _pendingShotAtMs <= PendingWindowMs)
                        {
                            pendingBarrelsToPlay = _pendingShotBarrels;
                        }
                        _pendingShotBarrels = 0;
                    }
                }
                else
                {
                    bool isPack = _packSoundId > 0 && sampleId == _packSoundId;
                    if (isPack)
                    {
                        _packReady = status == 0;
                    }
                    else
                    {
                        int index = IndexOfSample(_builtInIds, sampleId);
                        if (index >= 0)
                        {
                            _builtInReady[index] = status == 0;
                        }
                    }

                    if (_pendingKind >= 0)
                    {
                        bool pendingReady = _pendingIsPack
                            ? _packReady
                            : _builtInReady[_pendingKind];
                        if (pendingReady)
                        {
                            if (NowMs() - _pendingAtMs > PendingWindowMs)
                            {
                                _pendingKind = -1;
                            }
                            else
                            {
                                int kind = _pendingKind;
                                bool usePack = _pendingIsPack;
                                _pendingKind = -1;
                                PlayNowLocked(kind, usePack);
                            }
                        }
                    }
                }
            }

            if (pendingBarrelsToPlay > 0 && !DevSoundSettings.IsSoundMuted(GameSoundId.PlayerShot))
            {
                float baseVol = DevSoundSettings.GetEffectiveSfxVolume(GameSoundId.PlayerShot);
                if (baseVol > 0f)
                {
                    TriggerPlayerShotBurst(pendingBarrelsToPlay, baseVol);
                }
            }
        }

        private void TriggerPlayerShotBurst(int barrels, float baseVolume)
        {
            // При 2 и 3 стволах слегка снижаем уровень каждого импульса и разносим по 15 мс,
            // чтобы быстрая очередь звучала объёмно без наложения и перегруза
            float perShotScale = barrels == 1 ? 1f : (barrels == 2 ? 0.85f : 0.72f);
            float shotVolume = Math.Min(1f, baseVolume * perShotScale);

            PlayCombatSample(CombatShot, shotVolume, 1f, ShotRateJitter, 0);
            for (int i = 1; i < barrels; i++)
            {
                long delayMs = i * ShotStaggerMs;
                _mainHandler?.PostDelayed(() => PlayCombatSample(CombatShot, shotVolume, 1f, ShotRateJitter, 0), delayMs);
            }
        }

        private void PlayCombatSample(int combatIndex, float volume, float baseRate, float jitterRange, long cooldownMs)
        {
            int soundId;
            float rate;
            lock (_sync)
            {
                if (_disposed || !_combatReady[combatIndex] || _combatIds[combatIndex] <= 0)
                {
                    return;
                }

                long now = NowMs();
                if (cooldownMs > 0 && _combatLastMs[combatIndex] > 0 && now - _combatLastMs[combatIndex] < cooldownMs)
                {
                    return;
                }

                _combatLastMs[combatIndex] = now;
                soundId = _combatIds[combatIndex];
                float jitter = 1f + ((float)_random.NextDouble() * 2f - 1f) * jitterRange;
                rate = baseRate * jitter;
            }

            _pool.Play(soundId, volume, volume, 1, 0, rate);
        }

        private static long NowMs() => Stopwatch.GetTimestamp() / (Stopwatch.Frequency / 1000);

        private static int IndexOfSample(int[] ids, int sampleId)
        {
            for (int i = 0; i < ids.Length; i++)
            {
                if (ids[i] == sampleId)
                {
                    return i;
                }
            }
            return -1;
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
