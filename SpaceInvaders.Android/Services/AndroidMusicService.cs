using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using Android.App;
using Android.Media;
using SpaceInvaders.Services;

namespace SpaceInvaders.Droid.Services
{
    // Фоновая музыка меню, боя и магазина без разрыва на стыке петли:
    // PCM-буфер играет через AudioTrack и зацикливается по сэмплам.
    // Переключение между темами и уход в паузу/карту идут по S-кривой без щелчков.
    public sealed class AndroidMusicService : IMusicService
    {
        private const string LogTag = "SpaceInvadersMusic";
        private const int SampleRate = MusicLoopLayout.SampleRate;
        private const int Channels = MusicLoopLayout.Channels;
        private const int ChunkFrames = 4096;

        // Декодированные треки общие на процесс: переживают переходы между экранами
        private static readonly object MenuLoadGate = new object();
        private static readonly object MapLoadGate = new object();
        private static readonly object ShopLoadGate = new object();
        private static readonly object BattleLoadGate = new object();
        private static int _prewarmStarted;
        private static short[] _menuPcm;
        private static int _menuLoopFrames;
        private static short[] _mapPcm;
        private static int _mapLoopFrames;
        private static short[] _shopPcm;
        private static int _shopLoopFrames;
        private static short[] _battlePcm;
        private static int _battleLoopFrames;

        private readonly object _gate = new object();
        private readonly MusicTrackState _state = new MusicTrackState();
        private AudioTrack _track;
        private Thread _feeder;
        private MusicTrackKind _bufferTrack = MusicTrackKind.None;
        private int _position;
        private int _menuPosition;
        private int _mapPosition;
        private int _battlePosition;
        private int _volumePercent = MusicSettings.DefaultVolumePercent;
        private bool _starting;
        private volatile bool _running;
        private volatile bool _paused;

        // Огибающая громкости: 0 — тишина, 1 — громкость из настроек
        private float _envelope;
        private float _fadeFrom;
        private float _fadeTo;
        private int _fadeDurationMs;
        private int _fadeElapsedMs;
        private bool _fadeActive;
        private bool _releaseAfterFade;
        private bool _pauseAfterFade;

        // Новый фейд отменяет старый: поток с устаревшим номером молча выходит
        private int _fadeGeneration;
        private Stopwatch _fadeClock;

        public bool IsPlaying
        {
            get
            {
                lock (_gate)
                {
                    return _track != null && _running && !_paused;
                }
            }
        }

        public int BattlePositionFrames
        {
            get
            {
                lock (_gate)
                {
                    return _bufferTrack == MusicTrackKind.Battle ? _position : _battlePosition;
                }
            }
        }

        public void SetBattlePosition(int framePosition)
        {
            lock (_gate)
            {
                int frames = _battleLoopFrames > 0 ? _battleLoopFrames : MusicLoopLayout.BattleTotalFrames;
                int clamped = MusicLoopMath.ClampBattlePosition(framePosition, frames, MusicLoopLayout.BattleLoopStartFrame);
                _battlePosition = clamped;
                if (_bufferTrack == MusicTrackKind.Battle)
                {
                    _position = clamped;
                }
            }
        }

        public void SetMapPosition(int framePosition)
        {
            lock (_gate)
            {
                int frames = _mapLoopFrames > 0 ? _mapLoopFrames : MusicLoopLayout.MapTotalFrames;
                int clamped = MusicLoopMath.ClampBattlePosition(framePosition, frames, MusicLoopLayout.MapLoopStartFrame);
                _mapPosition = clamped;
                if (_bufferTrack == MusicTrackKind.Map)
                {
                    _position = clamped;
                }
            }
        }

        public void PlayMenuLoop()
        {
            PlayTrack(MusicTrackKind.Menu, () => _state.RequestMenu(_track != null, _envelope));
        }

        public void PlayBattleLoop()
        {
            PlayTrack(MusicTrackKind.Battle, () => _state.RequestBattle(_track != null, _envelope));
        }

        public void PlayMapLoop()
        {
            PlayTrack(MusicTrackKind.Map, () => _state.RequestMap(_track != null, _envelope));
        }

        public void PlayShopLoop()
        {
            PlayTrack(MusicTrackKind.Shop, () => _state.RequestShop(_track != null, _envelope));
        }

        private void PlayTrack(MusicTrackKind target, Func<MusicTransitionAction> requestAction)
        {
            MusicTrackKind startTrack = MusicTrackKind.None;
            MusicTrackKind preloadTrack = MusicTrackKind.None;

            lock (_gate)
            {
                var action = requestAction();
                startTrack = ApplyTransitionLocked(action, target);
                if (action == MusicTransitionAction.FadeOutToSwitch && !IsPcmReady(target))
                {
                    preloadTrack = target;
                }
            }

            if (startTrack != MusicTrackKind.None)
            {
                QueueLoadAndStart(startTrack);
            }
            else if (preloadTrack != MusicTrackKind.None)
            {
                QueuePreload(preloadTrack);
            }
        }

        public void StopShopLoop()
        {
            MusicTrackKind startTrack = MusicTrackKind.None;
            MusicTrackKind preloadTrack = MusicTrackKind.None;

            lock (_gate)
            {
                var action = _state.ExitShop(_track != null, _envelope);
                MusicTrackKind target = _state.PendingTrack != MusicTrackKind.None
                    ? _state.PendingTrack
                    : _state.ActiveTrack;
                startTrack = ApplyTransitionLocked(action, target);
                if (action == MusicTransitionAction.FadeOutToSwitch &&
                    _state.PendingTrack != MusicTrackKind.None &&
                    !IsPcmReady(_state.PendingTrack))
                {
                    preloadTrack = _state.PendingTrack;
                }
            }

            if (startTrack != MusicTrackKind.None)
            {
                QueueLoadAndStart(startTrack);
            }
            else if (preloadTrack != MusicTrackKind.None)
            {
                QueuePreload(preloadTrack);
            }
        }

        public void Pause()
        {
            lock (_gate)
            {
                InvalidateFadeLocked(keepPendingSwitch: true);

                bool alreadyPaused = _paused;
                _paused = true;

                if (_track == null || alreadyPaused)
                {
                    return;
                }

                PauseTrackImmediateLocked();
            }
        }

        public void PauseWithFade()
        {
            lock (_gate)
            {
                if (_track == null)
                {
                    InvalidateFadeLocked(keepPendingSwitch: true);
                    _paused = true;
                    return;
                }

                if (_paused)
                {
                    return;
                }

                if (_envelope <= 0.001f)
                {
                    InvalidateFadeLocked(keepPendingSwitch: true);
                    PauseTrackImmediateLocked();
                    return;
                }

                _releaseAfterFade = false;
                _pauseAfterFade = true;
                StartFadeLocked(0f, MusicFade.ScaleDuration(MusicFade.FadeOutMs, _envelope), releaseAfterCompletion: false);
            }
        }

        public void Resume()
        {
            MusicTrackKind trackToStart = MusicTrackKind.None;

            lock (_gate)
            {
                if (!_state.IsWanted)
                {
                    return;
                }

                _pauseAfterFade = false;
                if (_track == null)
                {
                    _paused = false;
                    if (_starting)
                    {
                        return;
                    }

                    trackToStart = _state.ActiveTrack != MusicTrackKind.None
                        ? _state.ActiveTrack
                        : MusicTrackKind.Menu;
                    _starting = true;
                }
                else
                {
                    ResumeLocked();
                }
            }

            if (trackToStart != MusicTrackKind.None)
            {
                QueueLoadAndStart(trackToStart);
            }
        }

        public void Stop()
        {
            lock (_gate)
            {
                SaveCurrentPositionLocked();
                var action = _state.StopAll(_track != null);
                ApplyTransitionLocked(action, MusicTrackKind.None);
            }
        }

        public void ApplyVolume(int percent)
        {
            lock (_gate)
            {
                _volumePercent = MusicSettings.Clamp(percent);
                ApplyVolumeLocked();
            }
        }

        public void RestorePausedBattle(int framePosition)
        {
            lock (_gate)
            {
                int frames = _battleLoopFrames > 0 ? _battleLoopFrames : MusicLoopLayout.BattleTotalFrames;
                int clamped = MusicLoopMath.ClampBattlePosition(framePosition, frames, MusicLoopLayout.BattleLoopStartFrame);
                _battlePosition = clamped;
                RestorePausedTrackLocked(MusicTrackKind.Battle, clamped, () => _state.RequestBattle(_track != null, 0f));
            }
        }

        public void RestorePausedMap()
        {
            lock (_gate)
            {
                int frames = _mapLoopFrames > 0 ? _mapLoopFrames : MusicLoopLayout.MapTotalFrames;
                int clamped = MusicLoopMath.ClampBattlePosition(_mapPosition, frames, MusicLoopLayout.MapLoopStartFrame);
                _mapPosition = clamped;
                RestorePausedTrackLocked(MusicTrackKind.Map, clamped, () => _state.RequestMap(_track != null, 0f));
            }
        }

        private void RestorePausedTrackLocked(MusicTrackKind target, int clampedPosition, Action requestState)
        {
            InvalidateFadeLocked(keepPendingSwitch: false);
            requestState();

            if (_track == null)
            {
                _paused = true;
                return;
            }

            if (_bufferTrack != target && IsPcmReady(target))
            {
                SwitchBufferLocked(target);
            }

            _position = clampedPosition;
            _envelope = 0f;
            ApplyVolumeLocked();
            PauseTrackImmediateLocked();
        }

        public void Dispose()
        {
            lock (_gate)
            {
                _state.StopAll(_track != null);
                InvalidateFadeLocked(keepPendingSwitch: false);
                ReleaseTrackLocked();
            }
        }

        private MusicTrackKind ApplyTransitionLocked(MusicTransitionAction action, MusicTrackKind targetTrack)
        {
            _pauseAfterFade = false;

            switch (action)
            {
                case MusicTransitionAction.StartActive:
                    if (_track != null || _starting)
                    {
                        return MusicTrackKind.None;
                    }

                    _starting = true;
                    return targetTrack;

                case MusicTransitionAction.FadeInActive:
                    _releaseAfterFade = false;

                    if (_bufferTrack != targetTrack)
                    {
                        if (IsPcmReady(targetTrack))
                        {
                            SwitchBufferLocked(targetTrack);
                        }
                        else
                        {
                            // Буфер нового трека ещё не загружен: ставим в ожидание на нуле
                            _envelope = 0f;
                            ApplyVolumeLocked();
                            return MusicTrackKind.None;
                        }
                    }

                    if (_paused)
                    {
                        ResumeLocked();
                    }
                    else
                    {
                        StartFadeLocked(1f, MusicFade.ScaleDuration(MusicFade.FadeInMs, 1f - _envelope));
                    }

                    return MusicTrackKind.None;

                case MusicTransitionAction.FadeOutToSwitch:
                    _releaseAfterFade = false;
                    if (_paused)
                    {
                        // При сворачивании ждём ResumeLocked(), который переключит трек на нуле громкости
                        return MusicTrackKind.None;
                    }

                    StartFadeLocked(0f, MusicFade.ScaleDuration(MusicFade.FadeOutMs, _envelope));
                    return MusicTrackKind.None;

                case MusicTransitionAction.FadeOutAndRelease:
                    if (_releaseAfterFade)
                    {
                        return MusicTrackKind.None;
                    }

                    // На паузе или при нулевой громкости звук не идёт — освобождаем сразу
                    if (_paused || _envelope <= 0.001f)
                    {
                        ReleaseTrackLocked();
                        return MusicTrackKind.None;
                    }

                    _releaseAfterFade = true;
                    StartFadeLocked(0f, MusicFade.ScaleDuration(MusicFade.FadeOutMs, _envelope), releaseAfterCompletion: true);
                    return MusicTrackKind.None;

                default:
                    return MusicTrackKind.None;
            }
        }

        private void ResumeLocked()
        {
            if (!_paused || _track == null)
            {
                return;
            }

            if (_state.PendingTrack != MusicTrackKind.None && IsPcmReady(_state.PendingTrack))
            {
                if (_state.CompletePendingSwitch())
                {
                    SwitchBufferLocked(_state.ActiveTrack);
                }
            }
            else if (_state.ActiveTrack != _bufferTrack && IsPcmReady(_state.ActiveTrack))
            {
                SwitchBufferLocked(_state.ActiveTrack);
            }

            _paused = false;

            // Перед Play ставим тишину: иначе плеер может щёлкнуть на середине волны
            _envelope = 0f;
            ApplyVolumeLocked();

            try
            {
                _track.Play();
            }
            catch (Exception ex)
            {
                Android.Util.Log.Warn(LogTag, "resume failed: " + ex.Message);
            }

            StartFadeLocked(1f, MusicFade.ResumeMs);
        }

        private void QueueLoadAndStart(MusicTrackKind track)
        {
            ThreadPool.QueueUserWorkItem(_ => StartLoop(track));
        }

        private void QueuePreload(MusicTrackKind track)
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                if (!LoadPcm(track))
                {
                    return;
                }

                lock (_gate)
                {
                    // Если затухание уже дошло до нуля и ждало загрузки буфера — подхватываем сразу
                    if (_track != null &&
                        !_paused &&
                        _state.IsWanted &&
                        _state.PendingTrack == track &&
                        !_fadeActive &&
                        _envelope <= 0.001f)
                    {
                        if (_state.CompletePendingSwitch())
                        {
                            SwitchBufferLocked(_state.ActiveTrack);
                            _envelope = 0f;
                            ApplyVolumeLocked();
                            StartFadeLocked(1f, MusicFade.FadeInMs);
                        }
                    }
                }
            });
        }

        private void StartLoop(MusicTrackKind track)
        {
            try
            {
                if (!LoadPcm(track))
                {
                    lock (_gate)
                    {
                        _starting = false;
                        _state.MarkReleased();
                    }

                    return;
                }

                lock (_gate)
                {
                    _starting = false;

                    if (!_state.IsWanted || _track != null || _paused)
                    {
                        return;
                    }

                    MusicTrackKind target = _state.ActiveTrack != MusicTrackKind.None
                        ? _state.ActiveTrack
                        : track;

                    if (!IsPcmReady(target))
                    {
                        // На случай если во время загрузки меню переключились в магазин (или наоборот)
                        QueuePreloadAndStartFallback(target);
                        return;
                    }

                    BuildAndStartLocked(target);
                }
            }
            catch (Exception ex)
            {
                Android.Util.Log.Error(LogTag, "AudioTrack start failed: " + ex);

                lock (_gate)
                {
                    _starting = false;
                    ReleaseTrackLocked();
                }
            }
        }

        private void QueuePreloadAndStartFallback(MusicTrackKind target)
        {
            if (_starting)
            {
                return;
            }

            _starting = true;
            QueueLoadAndStart(target);
        }

        private static int GetRawResourceId(MusicTrackKind track)
        {
            switch (track)
            {
                case MusicTrackKind.Menu: return Resource.Raw.menu_loop;
                case MusicTrackKind.Map: return Resource.Raw.map_loop;
                case MusicTrackKind.Shop: return Resource.Raw.shop_loop;
                case MusicTrackKind.Battle: return Resource.Raw.battle_loop;
                default: return 0;
            }
        }

        private static int GetLoopStartFrame(MusicTrackKind track)
        {
            switch (track)
            {
                case MusicTrackKind.Battle: return MusicLoopLayout.BattleLoopStartFrame;
                case MusicTrackKind.Map: return MusicLoopLayout.MapLoopStartFrame;
                default: return 0;
            }
        }

        private static bool IsPcmReady(MusicTrackKind track)
        {
            GetTrackBuffer(track, out short[] pcm, out int frames);
            return pcm != null && frames > 0;
        }

        private static void GetTrackBuffer(MusicTrackKind track, out short[] pcm, out int frames)
        {
            switch (track)
            {
                case MusicTrackKind.Menu:
                    pcm = _menuPcm;
                    frames = _menuLoopFrames;
                    return;
                case MusicTrackKind.Map:
                    pcm = _mapPcm;
                    frames = _mapLoopFrames;
                    return;
                case MusicTrackKind.Shop:
                    pcm = _shopPcm;
                    frames = _shopLoopFrames;
                    return;
                case MusicTrackKind.Battle:
                    pcm = _battlePcm;
                    frames = _battleLoopFrames;
                    return;
                default:
                    pcm = null;
                    frames = 0;
                    return;
            }
        }

        private static string GetTrackKey(MusicTrackKind track)
        {
            switch (track)
            {
                case MusicTrackKind.Menu: return "menu_loop";
                case MusicTrackKind.Map: return "map_loop";
                case MusicTrackKind.Shop: return "shop_loop";
                case MusicTrackKind.Battle: return "battle_loop";
                default: return string.Empty;
            }
        }

        private static object GetLoadGate(MusicTrackKind track)
        {
            switch (track)
            {
                case MusicTrackKind.Menu: return MenuLoadGate;
                case MusicTrackKind.Map: return MapLoadGate;
                case MusicTrackKind.Shop: return ShopLoadGate;
                case MusicTrackKind.Battle: return BattleLoadGate;
                default: return MenuLoadGate;
            }
        }

        // Предпрогрев боя, карты и магазина в фоне после загрузки меню, чтобы при первом
        // запуске игры кэш успел подготовиться ещё до перехода на карту, в бой или магазин.
        private static void QueueBackgroundPrewarmOnce()
        {
            if (Interlocked.Exchange(ref _prewarmStarted, 1) != 0)
            {
                return;
            }

            var thread = new Thread(() =>
            {
                try
                {
                    LoadPcm(MusicTrackKind.Battle);
                    LoadPcm(MusicTrackKind.Map);
                    LoadPcm(MusicTrackKind.Shop);
                }
                catch (Exception ex)
                {
                    Android.Util.Log.Warn(LogTag, "background prewarm stopped: " + ex.Message);
                }
            })
            {
                IsBackground = true,
                Priority = System.Threading.ThreadPriority.BelowNormal,
                Name = "MusicPrewarm"
            };
            thread.Start();
        }

        // Треки лежат в Resources/raw сжатыми в OGG Vorbis: при первом обращении
        // декодируются в PCM (и сохраняются во внутренний кэш), поэтому на стыке петли
        // нет ни паузы декодера, ни щелчка.
        private static bool LoadPcm(MusicTrackKind track)
        {
            if (IsPcmReady(track))
            {
                return true;
            }

            int resId = GetRawResourceId(track);
            if (resId == 0)
            {
                return false;
            }

            lock (GetLoadGate(track))
            {
                if (IsPcmReady(track))
                {
                    return true;
                }

                try
                {
                    short[] samples = MusicResourceLoader.LoadPcmFromOgg(GetTrackKey(track), resId, SampleRate, Channels);
                    if (samples == null || samples.Length < Channels)
                    {
                        return false;
                    }

                    int frames = samples.Length / Channels;

                    if (track == MusicTrackKind.Menu)
                    {
                        _menuPcm = samples;
                        _menuLoopFrames = frames;
                    }
                    else if (track == MusicTrackKind.Map)
                    {
                        _mapPcm = samples;
                        _mapLoopFrames = frames;
                    }
                    else if (track == MusicTrackKind.Shop)
                    {
                        _shopPcm = samples;
                        _shopLoopFrames = frames;
                    }
                    else if (track == MusicTrackKind.Battle)
                    {
                        _battlePcm = samples;
                        _battleLoopFrames = frames;
                    }

                    Android.Util.Log.Info(LogTag, track + " loop ready: " + frames + " frames");

                    if (track == MusicTrackKind.Menu && frames > 0)
                    {
                        QueueBackgroundPrewarmOnce();
                    }

                    return frames > 0;
                }
                catch (Exception ex)
                {
                    Android.Util.Log.Error(LogTag, "loop load failed (" + track + "): " + ex);
                    return false;
                }
            }
        }

        private void SaveCurrentPositionLocked()
        {
            if (_bufferTrack == MusicTrackKind.Menu)
            {
                _menuPosition = _position;
            }
            else if (_bufferTrack == MusicTrackKind.Map)
            {
                _mapPosition = _position;
            }
            else if (_bufferTrack == MusicTrackKind.Battle)
            {
                _battlePosition = _position;
            }
        }

        private int GetSavedPositionLocked(MusicTrackKind target)
        {
            switch (target)
            {
                case MusicTrackKind.Menu: return _menuPosition;
                case MusicTrackKind.Map: return _mapPosition;
                case MusicTrackKind.Battle: return _battlePosition;
                default: return 0;
            }
        }

        private void SwitchBufferLocked(MusicTrackKind target)
        {
            SaveCurrentPositionLocked();
            _bufferTrack = target;
            _position = GetSavedPositionLocked(target);
        }

        private void BuildAndStartLocked(MusicTrackKind track)
        {
            int minBufferBytes = AudioTrack.GetMinBufferSize(SampleRate, ChannelOut.Stereo, Encoding.Pcm16bit);
            int bufferBytes = Math.Max(minBufferBytes * 2, SampleRate / 4 * Channels * 2);

            var attributes = new AudioAttributes.Builder()
                .SetUsage(AudioUsageKind.Media)
                .SetContentType(AudioContentType.Music)
                .Build();

            var format = new AudioFormat.Builder()
                .SetEncoding(Encoding.Pcm16bit)
                .SetSampleRate(SampleRate)
                .SetChannelMask(ChannelOut.Stereo)
                .Build();

            _track = new AudioTrack(attributes, format, bufferBytes, AudioTrackMode.Stream, AudioManager.AudioSessionIdGenerate);
            _bufferTrack = track;
            _position = GetSavedPositionLocked(track);
            _paused = false;
            _running = true;

            // Громкость берём из сохранённых настроек: после перезапуска приложения
            // ползунок в «Настройках» уже показывает значение пользователя,
            // и музыка обязана звучать ровно так же.
            _volumePercent = MusicSettings.VolumePercent;
            _envelope = 0f;
            ApplyVolumeLocked();

            _track.Play();
            StartFadeLocked(1f, MusicFade.FadeInMs);

            _feeder = new Thread(FeedLoop)
            {
                IsBackground = true,
                Name = "MenuMusicFeeder"
            };
            _feeder.Start();
        }

        // Кольцевое чтение PCM: при наличии вступления первый проход идёт с 0,
        // затем буфер зацикливается с loopStart — стык ровно на границе сэмплов.
        private void FeedLoop()
        {
            var chunk = new short[ChunkFrames * Channels];

            try
            {
                while (true)
                {
                    AudioTrack track;
                    MusicTrackKind chunkTrack;
                    short[] source;
                    int frames;
                    int startPos;
                    float pcmBoost;

                    lock (_gate)
                    {
                        if (!_running || _track == null)
                        {
                            return;
                        }

                        track = _track;
                        chunkTrack = _bufferTrack;
                        GetTrackBuffer(chunkTrack, out source, out frames);
                        startPos = _position;
                        pcmBoost = ComputeCurrentPcmBoostLocked();
                    }

                    if (_paused)
                    {
                        Thread.Sleep(20);
                        continue;
                    }

                    int loopStart = GetLoopStartFrame(chunkTrack);
                    MusicLoopMath.CopyLoopChunk(source, chunk, Channels, frames, startPos, loopStart);
                    if (pcmBoost > 1.0001f)
                    {
                        MusicLoopMath.ScalePcmInPlace(chunk, pcmBoost);
                    }
                    int written = track.Write(chunk, 0, chunk.Length);

                    if (written <= 0)
                    {
                        Thread.Sleep(10);
                        continue;
                    }

                    lock (_gate)
                    {
                        if (_running && _track != null && _bufferTrack == chunkTrack && frames > 0)
                        {
                            _position = MusicLoopMath.NextPosition(_position, written / Channels, frames, loopStart);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Android.Util.Log.Error(LogTag, "feeder stopped: " + ex);
            }
        }

        // Запускает новую огибающую от текущей громкости к цели. Отдельный поток
        // нужен потому, что громкость AudioTrack меняется мгновенно, а не по сэмплам:
        // шагать надо по реальному времени, иначе фейд «убежит» вперёд буфера.
        private void StartFadeLocked(float to, int durationMs, bool releaseAfterCompletion = false)
        {
            _fadeFrom = _envelope;
            _fadeTo = to;
            _fadeDurationMs = Math.Max(1, durationMs);
            _fadeElapsedMs = 0;
            _releaseAfterFade = releaseAfterCompletion;
            _fadeActive = true;
            _fadeClock = Stopwatch.StartNew();

            int generation = ++_fadeGeneration;

            var thread = new Thread(() => FadeLoop(generation))
            {
                IsBackground = true,
                Name = "MusicFade" + generation
            };
            thread.Start();
        }

        private void FadeLoop(int generation)
        {
            try
            {
                while (true)
                {
                    lock (_gate)
                    {
                        if (generation != _fadeGeneration || _track == null || !_fadeActive)
                        {
                            return;
                        }

                        if (UpdateFadeLocked())
                        {
                            return;
                        }
                    }

                    Thread.Sleep(MusicFade.TickMs);
                }
            }
            catch (Exception ex)
            {
                Android.Util.Log.Error(LogTag, "fade stopped: " + ex);
            }
        }

        // Возвращает true, когда этот поток фейда должен завершиться
        private bool UpdateFadeLocked()
        {
            _fadeElapsedMs = (int)_fadeClock.ElapsedMilliseconds;
            _envelope = MusicFade.Value(_fadeElapsedMs, _fadeDurationMs, _fadeFrom, _fadeTo);
            ApplyVolumeLocked();

            if (_fadeElapsedMs < _fadeDurationMs)
            {
                return false;
            }

            _fadeActive = false;
            _fadeClock.Stop();

            if (_pauseAfterFade)
            {
                PauseTrackImmediateLocked();
                return true;
            }

            if (_state.PendingTrack != MusicTrackKind.None && _state.IsWanted)
            {
                MusicTrackKind next = _state.PendingTrack;
                if (IsPcmReady(next) && _state.CompletePendingSwitch())
                {
                    SwitchBufferLocked(_state.ActiveTrack);
                    _envelope = 0f;
                    ApplyVolumeLocked();
                    StartFadeLocked(1f, MusicFade.FadeInMs);
                }

                // Старый поток фейда выходит в любом случае: либо стартовал новый, либо ждём предзагрузку
                return true;
            }

            if (!_releaseAfterFade)
            {
                return true;
            }

            _releaseAfterFade = false;
            ReleaseTrackLocked();
            return true;
        }

        private void InvalidateFadeLocked(bool keepPendingSwitch)
        {
            _fadeActive = false;
            _releaseAfterFade = false;
            _pauseAfterFade = false;
            _fadeGeneration++;
            if (!keepPendingSwitch && _state.PendingTrack != MusicTrackKind.None)
            {
                _state.StopAll(_track != null);
            }
        }

        private void PauseTrackImmediateLocked()
        {
            _pauseAfterFade = false;
            _paused = true;

            if (_track == null)
            {
                return;
            }

            try
            {
                _track.Pause();
            }
            catch (Exception ex)
            {
                Android.Util.Log.Warn(LogTag, "pause failed: " + ex.Message);
            }
        }

        private float ComputeCurrentPcmBoostLocked()
        {
            float totalGain = DevSoundSettings.GetEffectiveMusicTrackGain(_bufferTrack, _volumePercent);
            return totalGain > 1f ? totalGain : 1f;
        }

        private void ApplyVolumeLocked()
        {
            if (_track == null)
            {
                return;
            }

            float totalGain = DevSoundSettings.GetEffectiveMusicTrackGain(_bufferTrack, _volumePercent);
            float gain = (totalGain > 1f ? 1f : totalGain) * _envelope;

            try
            {
                _track.SetVolume(gain);
            }
            catch (Exception ex)
            {
                Android.Util.Log.Warn(LogTag, "volume failed: " + ex.Message);
            }
        }

        private void ReleaseTrackLocked()
        {
            SaveCurrentPositionLocked();

            _running = false;
            _fadeActive = false;
            _releaseAfterFade = false;
            _pauseAfterFade = false;
            _fadeGeneration++;
            _envelope = 0f;
            _bufferTrack = MusicTrackKind.None;
            _state.MarkReleased();

            if (_feeder != null)
            {
                try
                {
                    _feeder.Join(500);
                }
                catch (Exception)
                {
                    // Поток уже завершился
                }

                _feeder = null;
            }

            if (_track == null)
            {
                return;
            }

            try
            {
                _track.Pause();
                _track.Stop();
                _track.Release();
                _track.Dispose();
            }
            catch (Exception ex)
            {
                Android.Util.Log.Warn(LogTag, "release failed: " + ex.Message);
            }

            _track = null;
            _paused = false;
        }
    }
}
