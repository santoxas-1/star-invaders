using System;
using Android.App;
using Android.Media;
using Android.Util;
using SpaceInvaders.Services;

namespace SpaceInvaders.Droid.Services
{
    // Android-реализация музыки меню: MediaPlayer играет зацикленный OGG из Assets
    public sealed class AndroidMusicService : IMusicService
    {
        private const string LogTag = "SpaceInvadersMusic";

        private readonly object _gate = new object();
        private MediaPlayer _player;
        private bool _paused;

        public bool IsPlaying
        {
            get
            {
                lock (_gate)
                {
                    return _player != null && !_paused;
                }
            }
        }

        public void PlayMenuLoop()
        {
            lock (_gate)
            {
                if (!EnsurePlayer())
                {
                    return;
                }

                try
                {
                    if (!_player.IsPlaying)
                    {
                        _player.Start();
                    }

                    _paused = false;
                }
                catch (Exception ex)
                {
                    Log.Warn(LogTag, "Не удалось запустить музыку меню: " + ex.Message);
                }
            }
        }

        public void Pause()
        {
            lock (_gate)
            {
                if (_player == null)
                {
                    return;
                }

                try
                {
                    if (_player.IsPlaying)
                    {
                        _player.Pause();
                    }
                }
                catch (Exception ex)
                {
                    Log.Warn(LogTag, "Не удалось поставить музыку на паузу: " + ex.Message);
                }

                _paused = true;
            }
        }

        public void Resume()
        {
            lock (_gate)
            {
                if (_player == null || !_paused)
                {
                    return;
                }

                try
                {
                    if (!_player.IsPlaying)
                    {
                        _player.Start();
                    }

                    _paused = false;
                }
                catch (Exception ex)
                {
                    Log.Warn(LogTag, "Не удалось продолжить музыку: " + ex.Message);
                }
            }
        }

        public void Stop()
        {
            MediaPlayer player;
            lock (_gate)
            {
                _paused = false;
                player = _player;
                _player = null;
            }

            if (player == null)
            {
                return;
            }

            try
            {
                player.Stop();
            }
            catch (Exception ex)
            {
                Log.Warn(LogTag, "Не удалось остановить музыку: " + ex.Message);
            }

            ReleasePlayer(player);
        }

        public void ApplyVolume(int percent)
        {
            lock (_gate)
            {
                SetVolumeInternal(MusicSettings.Clamp(percent) / 100f);
            }
        }

        private bool EnsurePlayer()
        {
            if (_player != null)
            {
                return true;
            }

            try
            {
                var player = new MediaPlayer();
                using (var asset = Application.Context.Resources.OpenRawResourceFd(Resource.Raw.menu_loop))
                {
                    player.SetAudioAttributes(new AudioAttributes.Builder()
                        .SetUsage(AudioUsageKind.Media)
                        .SetContentType(AudioContentType.Music)
                        .Build());
                    player.SetDataSource(asset.FileDescriptor, asset.StartOffset, asset.Length);
                    player.Looping = true;
                    float volume = MusicSettings.VolumePercent / 100f;
                    player.SetVolume(volume, volume);
                    player.Prepare();
                }

                _player = player;
                return true;
            }
            catch (Exception ex)
            {
                Log.Warn(LogTag, "Не удалось открыть ресурс R.raw.menu_loop: " + ex.Message);
                return false;
            }
        }

        private void SetVolumeInternal(float volume)
        {
            if (_player == null)
            {
                return;
            }

            try
            {
                _player.SetVolume(volume, volume);
            }
            catch (Exception ex)
            {
                Log.Warn(LogTag, "Не удалось изменить громкость: " + ex.Message);
            }
        }

        private static void ReleasePlayer(MediaPlayer player)
        {
            try
            {
                player.Release();
            }
            catch (Exception ex)
            {
                Log.Warn(LogTag, "Не удалось освободить плеер: " + ex.Message);
            }
            finally
            {
                player.Dispose();
            }
        }
    }
}
