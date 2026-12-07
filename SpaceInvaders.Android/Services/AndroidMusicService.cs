using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using Android.App;
using Android.Media;
using SpaceInvaders.Services;

namespace SpaceInvaders.Droid.Services
{
    // Фоновая музыка меню и магазина без разрыва на стыке петли:
    // PCM-буфер играет через AudioTrack и зацикливается по сэмплам.
    // Переключение между темами и уход в бой идут по S-кривой без щелчков.
    public sealed class AndroidMusicService : IMusicService
    {
        private const string LogTag = "SpaceInvadersMusic";
        private const int SampleRate = 48000;
        private const int Channels = 2;
        private const int ChunkFrames = 4096;

        // Декодированные треки общие на процесс: переживают переходы между экранами
        private static readonly object LoadGate = new object();
        private static short[] _menuPcm;
        private static int _menuLoopFrames;
        private static short[] _shopPcm;
        private static int _shopLoopFrames;

        private readonly object _gate = new object();
        private readonly MusicTrackState _state = new MusicTrackState();
        private AudioTrack _track;
        private Thread _feeder;
        private MusicTrackKind _bufferTrack = MusicTrackKind.None;
        private int _position;
        private int _menuPosition;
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

        public void PlayMenuLoop()
        {
            MusicTrackKind startTrack = MusicTrackKind.None;

            lock (_gate)
            {
                var action = _state.RequestMenu(_track != null, _envelope);
                startTrack = ApplyTransitionLocked(action, MusicTrackKind.Menu);
            }

            if (startTrack != MusicTrackKind.None)
            {
                QueueLoadAndStart(startTrack);
            }
        }

        public void PlayShopLoop()
        {
            MusicTrackKind startTrack = MusicTrackKind.None;
            MusicTrackKind preloadTrack = MusicTrackKind.None;

            lock (_gate)
            {
                var action = _state.RequestShop(_track != null, _envelope);
                startTrack = ApplyTransitionLocked(action, MusicTrackKind.Shop);
                if (action == MusicTransitionAction.FadeOutToSwitch && !IsPcmReady(MusicTrackKind.Shop))
                {
                    preloadTrack = MusicTrackKind.Shop;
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

                if (_track == null || _paused)
                {
                    return;
                }

                _paused = true;
                try
                {
                    _track.Pause();
                }
                catch (Exception ex)
                {
                    Android.Util.Log.Warn(LogTag, "pause failed: " + ex.Message);
                }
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

                if (_track == null)
                {
                    _starting = false;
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

                    if (!_state.IsWanted || _track != null)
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
                case MusicTrackKind.Shop: return Resource.Raw.shop_loop;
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
                case MusicTrackKind.Shop:
                    pcm = _shopPcm;
                    frames = _shopLoopFrames;
                    return;
                default:
                    pcm = null;
                    frames = 0;
                    return;
            }
        }

        // Звук лежит в Resources/raw уже декодированным PCM: старт мгновенный,
        // на стыке петли нет ни паузы декодера, ни щелчка.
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

            lock (LoadGate)
            {
                if (IsPcmReady(track))
                {
                    return true;
                }

                try
                {
                    using (var stream = Application.Context.Resources.OpenRawResource(resId))
                    using (var buffer = new MemoryStream())
                    {
                        stream.CopyTo(buffer);
                        byte[] bytes = buffer.ToArray();

                        if (bytes.Length < 4)
                        {
                            return false;
                        }

                        var samples = new short[bytes.Length / 2];
                        Buffer.BlockCopy(bytes, 0, samples, 0, samples.Length * 2);
                        int frames = samples.Length / Channels;

                        if (track == MusicTrackKind.Menu)
                        {
                            _menuPcm = samples;
                            _menuLoopFrames = frames;
                        }
                        else if (track == MusicTrackKind.Shop)
                        {
                            _shopPcm = samples;
                            _shopLoopFrames = frames;
                        }

                        Android.Util.Log.Info(LogTag, track + " loop ready: " + frames + " frames");
                        return frames > 0;
                    }
                }
                catch (Exception ex)
                {
                    Android.Util.Log.Error(LogTag, "loop load failed (" + track + "): " + ex);
                    return false;
                }
            }
        }

        private void SwitchBufferLocked(MusicTrackKind target)
        {
            if (_bufferTrack == MusicTrackKind.Menu)
            {
                _menuPosition = _position;
            }

            _bufferTrack = target;
            _position = target == MusicTrackKind.Menu ? _menuPosition : 0;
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
            _position = track == MusicTrackKind.Menu ? _menuPosition : 0;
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

        // Кольцевое чтение PCM: когда буфер доходит до конца, продолжение берётся
        // из начала — стык получается ровно на границе сэмплов.
        private void FeedLoop()
        {
            try
            {
                while (true)
                {
                    AudioTrack track;
                    MusicTrackKind chunkTrack;
                    short[] source;
                    int frames;
                    int startPos;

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
                    }

                    if (_paused)
                    {
                        Thread.Sleep(20);
                        continue;
                    }

                    int written = track.Write(BuildChunk(source, frames, startPos), 0, ChunkFrames * Channels);

                    if (written <= 0)
                    {
                        Thread.Sleep(10);
                        continue;
                    }

                    lock (_gate)
                    {
                        if (_running && _track != null && _bufferTrack == chunkTrack && frames > 0)
                        {
                            _position = (_position + written / Channels) % frames;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Android.Util.Log.Error(LogTag, "feeder stopped: " + ex);
            }
        }

        private static short[] BuildChunk(short[] source, int frames, int start)
        {
            var chunk = new short[ChunkFrames * Channels];

            if (source == null || frames <= 0)
            {
                return chunk;
            }

            int totalSamples = frames * Channels;
            int written = 0;

            while (written < chunk.Length)
            {
                int sourceIndex = (start * Channels + written) % totalSamples;
                int remaining = chunk.Length - written;
                int available = totalSamples - sourceIndex;
                int count = Math.Min(remaining, available);

                Buffer.BlockCopy(source, sourceIndex * 2, chunk, written * 2, count * 2);
                written += count;
            }

            return chunk;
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
            _fadeGeneration++;
            if (!keepPendingSwitch && _state.PendingTrack != MusicTrackKind.None)
            {
                _state.StopAll(_track != null);
            }
        }

        private void ApplyVolumeLocked()
        {
            if (_track == null)
            {
                return;
            }

            // Магазин звучит на 20 % громче меню (см. MusicSettings.ShopGainFromPercent)
            float gain = _bufferTrack == MusicTrackKind.Shop
                ? MusicSettings.ShopGainFromPercent(_volumePercent)
                : MusicSettings.GainFromPercent(_volumePercent);
            gain *= _envelope;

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
            if (_bufferTrack == MusicTrackKind.Menu)
            {
                _menuPosition = _position;
            }

            _running = false;
            _fadeActive = false;
            _releaseAfterFade = false;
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
