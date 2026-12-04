using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using Android.App;
using Android.Content;
using Android.Media;
using SpaceInvaders.Services;

namespace SpaceInvaders.Droid.Services
{
    // Музыка меню без разрыва на стыке петли: PCM-буфер играет через AudioTrack
    // и зацикливается по сэмплам, декодер MediaPlayer на стыке не слышен.
    // Громкость входит и уходит по S-кривой: старт не бьёт по ушам, а вход в бой
    // не обрывает трек посреди ноты.
    public sealed class AndroidMusicService : IMusicService
    {
        private const string LogTag = "SpaceInvadersMusic";
        private const int SampleRate = 48000;
        private const int Channels = 2;
        private const int ChunkFrames = 4096;

        // Декодированный трек общий на процесс: переживает повторные заходы в меню
        private static short[] _pcm;
        private static int _loopFrames;

        private readonly object _gate = new object();
        private AudioTrack _track;
        private Thread _feeder;
        private int _position;
        private int _volumePercent = MusicSettings.DefaultVolumePercent;
        private bool _starting;
        private volatile bool _wanted;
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
            bool shouldStart = false;

            lock (_gate)
            {
                _wanted = true;

                if (_track != null)
                {
                    if (_paused)
                    {
                        ResumeLocked();
                    }
                    else if (_releaseAfterFade)
                    {
                        // Музыка уже уходила в тишину, но игрок вернулся в меню:
                        // не начинаем заново, а плавно возвращаем тот же трек
                        StartFadeLocked(1f, MusicFade.ScaleDuration(MusicFade.FadeInMs, 1f - _envelope));
                    }

                    return;
                }

                if (_starting)
                {
                    return;
                }

                _starting = true;
                shouldStart = true;
            }

            if (shouldStart)
            {
                ThreadPool.QueueUserWorkItem(state => StartLoop());
            }
        }

        public void Pause()
        {
            lock (_gate)
            {
                InvalidateFadeLocked();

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
            bool shouldStart = false;

            lock (_gate)
            {
                _wanted = true;

                if (_track == null)
                {
                    _starting = false;
                    shouldStart = true;
                }
                else
                {
                    ResumeLocked();
                }
            }

            if (shouldStart)
            {
                PlayMenuLoop();
            }
        }

        public void Stop()
        {
            lock (_gate)
            {
                _wanted = false;

                if (_track == null || _releaseAfterFade)
                {
                    return;
                }

                // На паузе звук не идёт: плавно погасить нечего, освобождаем сразу
                if (_paused || _envelope <= 0.001f)
                {
                    ReleaseTrackLocked();
                    return;
                }

                _releaseAfterFade = true;
                StartFadeLocked(0f, MusicFade.ScaleDuration(MusicFade.FadeOutMs, _envelope), releaseAfterCompletion: true);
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
                _wanted = false;
                InvalidateFadeLocked();
                ReleaseTrackLocked();
            }
        }

        private void ResumeLocked()
        {
            if (!_paused || _track == null)
            {
                return;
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

        private void StartLoop()
        {
            try
            {
                if (!LoadPcm())
                {
                    lock (_gate)
                    {
                        _starting = false;
                    }

                    return;
                }

                lock (_gate)
                {
                    _starting = false;

                    if (!_wanted || _track != null)
                    {
                        return;
                    }

                    BuildAndStartLocked();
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

        // Звук лежит в Resources/raw уже декодированным PCM: старт мгновенный,
        // на стыке петли нет ни паузы декодера, ни щелчка.
        private bool LoadPcm()
        {
            if (_pcm != null && _loopFrames > 0)
            {
                return true;
            }

            try
            {
                using (var stream = Application.Context.Resources.OpenRawResource(Resource.Raw.menu_loop))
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

                    _loopFrames = samples.Length / Channels;
                    _pcm = samples;
                }

                Android.Util.Log.Info(LogTag, "menu loop ready: " + _loopFrames + " frames");
                return _loopFrames > 0;
            }
            catch (Exception ex)
            {
                Android.Util.Log.Error(LogTag, "loop load failed: " + ex);
                return false;
            }
        }

        private void BuildAndStartLocked()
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
            _position = 0;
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

                    lock (_gate)
                    {
                        if (!_running || _track == null)
                        {
                            return;
                        }

                        track = _track;
                    }

                    if (_paused)
                    {
                        Thread.Sleep(20);
                        continue;
                    }

                    int written = track.Write(BuildChunk(), 0, ChunkFrames * Channels);

                    if (written <= 0)
                    {
                        Thread.Sleep(10);
                        continue;
                    }

                    lock (_gate)
                    {
                        _position = (_position + written / Channels) % Math.Max(1, _loopFrames);
                    }
                }
            }
            catch (Exception ex)
            {
                Android.Util.Log.Error(LogTag, "feeder stopped: " + ex);
            }
        }

        private short[] BuildChunk()
        {
            var chunk = new short[ChunkFrames * Channels];
            short[] source = _pcm;
            int frames = _loopFrames;

            if (source == null || frames <= 0)
            {
                return chunk;
            }

            int start = _position;
            int written = 0;

            while (written < chunk.Length)
            {
                int sourceIndex = (start * Channels + written) % (frames * Channels);
                int remaining = chunk.Length - written;
                int available = frames * Channels - sourceIndex;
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

        // Возвращает true, когда затухание дошло до нуля и плеер пора освободить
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

            if (!_releaseAfterFade)
            {
                return false;
            }

            _releaseAfterFade = false;
            ReleaseTrackLocked();
            return true;
        }

        private void InvalidateFadeLocked()
        {
            _fadeActive = false;
            _releaseAfterFade = false;
            _fadeGeneration++;
        }

        private void ApplyVolumeLocked()
        {
            if (_track == null)
            {
                return;
            }

            float gain = MusicSettings.GainFromPercent(_volumePercent) * _envelope;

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
            _running = false;
            _fadeActive = false;
            _releaseAfterFade = false;
            _fadeGeneration++;
            _envelope = 0f;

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
