using System;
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
                    ResumeLocked();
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
            lock (_gate)
            {
                _wanted = true;

                if (_track == null)
                {
                    _starting = false;
                }
                else
                {
                    ResumeLocked();
                }
            }

            if (_track == null)
            {
                PlayMenuLoop();
            }
        }

        public void Stop()
        {
            lock (_gate)
            {
                _wanted = false;
                ReleaseTrackLocked();
            }
        }

        public void ApplyVolume(int percent)
        {
            lock (_gate)
            {
                _volumePercent = MusicSettings.Clamp(percent);

                if (_track != null)
                {
                    try
                    {
                        _track.SetVolume(MusicSettings.GainFromPercent(_volumePercent));
                    }
                    catch (Exception ex)
                    {
                        Android.Util.Log.Warn(LogTag, "volume failed: " + ex.Message);
                    }
                }
            }
        }

        public void Dispose()
        {
            lock (_gate)
            {
                _wanted = false;
                ReleaseTrackLocked();
            }
        }

        private void ResumeLocked()
        {
            if (!_paused)
            {
                return;
            }

            _paused = false;
            try
            {
                _track.Play();
            }
            catch (Exception ex)
            {
                Android.Util.Log.Warn(LogTag, "resume failed: " + ex.Message);
            }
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
            _track.SetVolume(MusicSettings.GainFromPercent(_volumePercent));

            _track.Play();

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

        private void ReleaseTrackLocked()
        {
            _running = false;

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
