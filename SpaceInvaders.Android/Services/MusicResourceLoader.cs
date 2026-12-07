using System;
using System.Diagnostics;
using System.IO;
using Android.App;
using Android.Content.Res;
using Android.Media;

namespace SpaceInvaders.Droid.Services
{
    // Загружает сжатый OGG-трек из Resources/raw через системный декодер Android
    // и кэширует декодированный 16-бит PCM во внутреннем кэше приложения,
    // чтобы повторные запуски стартовали мгновенно без повторного декодирования.
    internal static class MusicResourceLoader
    {
        private const string LogTag = "SpaceInvadersMusic";
        private const string CacheFolderName = "music_pcm_cache";
        private const int CacheFormatVersion = 1;
        private const long CodecTimeoutUs = 2000;
        private const int MaxStallTicks = 1500;

        public static short[] LoadPcmFromOgg(string trackKey, int rawResId, int targetSampleRate, int targetChannels)
        {
            if (rawResId == 0 || string.IsNullOrEmpty(trackKey))
            {
                return null;
            }

            using (AssetFileDescriptor afd = Application.Context.Resources.OpenRawResourceFd(rawResId))
            {
                if (afd == null)
                {
                    return null;
                }

                string cacheDir = GetCacheDirectory();
                string cachePath = BuildCacheFilePath(cacheDir, trackKey, afd.Length);

                short[] cached = TryReadCachedPcm(cachePath, targetChannels);
                if (cached != null)
                {
                    Android.Util.Log.Info(LogTag, trackKey + " loaded from PCM cache (" + (cached.Length / targetChannels) + " frames)");
                    return cached;
                }

                Stopwatch sw = Stopwatch.StartNew();
                short[] decoded = DecodeOggResource(afd, targetSampleRate, targetChannels);
                sw.Stop();
                if (decoded == null || decoded.Length == 0)
                {
                    return null;
                }

                Android.Util.Log.Info(LogTag, trackKey + " decoded from OGG in " + sw.ElapsedMilliseconds + " ms");
                SaveCachedPcmAtomic(cacheDir, cachePath, trackKey, decoded);
                return decoded;
            }
        }

        private static string GetCacheDirectory()
        {
            try
            {
                Java.IO.File dir = Application.Context.CacheDir;
                if (dir == null || string.IsNullOrEmpty(dir.AbsolutePath))
                {
                    return null;
                }

                return Path.Combine(dir.AbsolutePath, CacheFolderName);
            }
            catch (Exception)
            {
                return null;
            }
        }

        // Длина ресурса в ключе автоматически сбрасывает устаревший кэш после обновления трека в APK.
        private static string BuildCacheFilePath(string cacheDir, string trackKey, long resourceLength)
        {
            if (string.IsNullOrEmpty(cacheDir))
            {
                return null;
            }

            string fileName = string.Format("{0}_v{1}_{2}.pcm", trackKey, CacheFormatVersion, resourceLength);
            return Path.Combine(cacheDir, fileName);
        }

        private static short[] TryReadCachedPcm(string cachePath, int targetChannels)
        {
            if (string.IsNullOrEmpty(cachePath) || !File.Exists(cachePath))
            {
                return null;
            }

            try
            {
                byte[] bytes = File.ReadAllBytes(cachePath);
                int frameBytes = Math.Max(1, targetChannels) * 2;
                if (bytes.Length < frameBytes || bytes.Length % frameBytes != 0)
                {
                    return null;
                }

                var samples = new short[bytes.Length / 2];
                Buffer.BlockCopy(bytes, 0, samples, 0, samples.Length * 2);
                return samples;
            }
            catch (Exception ex)
            {
                Android.Util.Log.Warn(LogTag, "PCM cache read failed: " + ex.Message);
                return null;
            }
        }

        private static void SaveCachedPcmAtomic(string cacheDir, string cachePath, string trackKey, short[] samples)
        {
            if (string.IsNullOrEmpty(cacheDir) || string.IsNullOrEmpty(cachePath))
            {
                return;
            }

            string tempPath = cachePath + ".tmp";
            try
            {
                Directory.CreateDirectory(cacheDir);

                var bytes = new byte[samples.Length * 2];
                Buffer.BlockCopy(samples, 0, bytes, 0, bytes.Length);
                File.WriteAllBytes(tempPath, bytes);

                DeleteStaleTrackCaches(cacheDir, trackKey, cachePath);

                if (File.Exists(cachePath))
                {
                    File.Delete(cachePath);
                }

                File.Move(tempPath, cachePath);
            }
            catch (Exception ex)
            {
                Android.Util.Log.Warn(LogTag, "PCM cache write failed: " + ex.Message);
                try
                {
                    if (File.Exists(tempPath))
                    {
                        File.Delete(tempPath);
                    }
                }
                catch (Exception)
                {
                    // Не критично: игра продолжит с буфером в RAM
                }
            }
        }

        private static void DeleteStaleTrackCaches(string cacheDir, string trackKey, string keepPath)
        {
            try
            {
                string prefix = trackKey + "_";
                string[] existing = Directory.GetFiles(cacheDir, prefix + "*.pcm");
                for (int i = 0; i < existing.Length; i++)
                {
                    if (!string.Equals(existing[i], keepPath, StringComparison.OrdinalIgnoreCase))
                    {
                        File.Delete(existing[i]);
                    }
                }
            }
            catch (Exception)
            {
                // Не мешаем воспроизведению из-за старого файла кэша
            }
        }

        private static short[] DecodeOggResource(AssetFileDescriptor afd, int targetSampleRate, int targetChannels)
        {
            MediaExtractor extractor = null;
            MediaCodec codec = null;

            try
            {
                extractor = new MediaExtractor();
                extractor.SetDataSource(afd.FileDescriptor, afd.StartOffset, afd.Length);

                int audioTrackIndex = FindAudioTrackIndex(extractor);
                if (audioTrackIndex < 0)
                {
                    Android.Util.Log.Error(LogTag, "No audio track in OGG resource");
                    return null;
                }

                extractor.SelectTrack(audioTrackIndex);
                MediaFormat inputFormat = extractor.GetTrackFormat(audioTrackIndex);
                string mime = inputFormat.GetString(MediaFormat.KeyMime);
                int sourceSampleRate = ReadIntOrDefault(inputFormat, MediaFormat.KeySampleRate, targetSampleRate);
                int sourceChannels = ReadIntOrDefault(inputFormat, MediaFormat.KeyChannelCount, targetChannels);
                long durationUs = ReadLongOrDefault(inputFormat, MediaFormat.KeyDuration, 0L);
                int initialCapacity = EstimatePcmBytes(durationUs, sourceSampleRate, sourceChannels);

                codec = MediaCodec.CreateDecoderByType(mime);
                codec.Configure(inputFormat, null, null, 0);
                codec.Start();

                byte[] pcmBytes = DrainDecoderToPcmBytes(extractor, codec, initialCapacity, ref sourceSampleRate, ref sourceChannels);
                return NormalizePcm(pcmBytes, sourceSampleRate, sourceChannels, targetSampleRate, targetChannels);
            }
            finally
            {
                if (codec != null)
                {
                    try
                    {
                        codec.Stop();
                    }
                    catch (Exception)
                    {
                    }

                    try
                    {
                        codec.Release();
                    }
                    catch (Exception)
                    {
                    }
                }

                if (extractor != null)
                {
                    try
                    {
                        extractor.Release();
                    }
                    catch (Exception)
                    {
                    }
                }
            }
        }

        private static int FindAudioTrackIndex(MediaExtractor extractor)
        {
            int count = extractor.TrackCount;
            for (int i = 0; i < count; i++)
            {
                MediaFormat format = extractor.GetTrackFormat(i);
                string mime = format.GetString(MediaFormat.KeyMime);
                if (!string.IsNullOrEmpty(mime) && mime.StartsWith("audio/", StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return -1;
        }

        private static int ReadIntOrDefault(MediaFormat format, string key, int fallback)
        {
            try
            {
                return format.ContainsKey(key) ? format.GetInteger(key) : fallback;
            }
            catch (Exception)
            {
                return fallback;
            }
        }

        private static long ReadLongOrDefault(MediaFormat format, string key, long fallback)
        {
            try
            {
                return format.ContainsKey(key) ? format.GetLong(key) : fallback;
            }
            catch (Exception)
            {
                return fallback;
            }
        }

        private static int EstimatePcmBytes(long durationUs, int sampleRate, int channels)
        {
            const int fallback = 1024 * 1024;
            if (durationUs <= 0 || sampleRate <= 0 || channels <= 0)
            {
                return fallback;
            }

            long bytes = durationUs * sampleRate * channels * 2L / 1000000L + 8192L;
            if (bytes < fallback)
            {
                return fallback;
            }

            return bytes > 64L * 1024L * 1024L ? 64 * 1024 * 1024 : (int)bytes;
        }

        private static byte[] DrainDecoderToPcmBytes(
            MediaExtractor extractor,
            MediaCodec codec,
            int initialCapacity,
            ref int sampleRate,
            ref int channels)
        {
            var info = new MediaCodec.BufferInfo();
            var scratch = new byte[16384];
            bool inputDone = false;
            bool outputDone = false;
            int stallTicks = 0;

            using (var pcmStream = new MemoryStream(initialCapacity))
            {
                while (!outputDone)
                {
                    bool progressed = false;

                    // Подаём все свободные входные буферы без ожидания, чтобы не тормозить вывод
                    while (!inputDone)
                    {
                        int inputIndex = codec.DequeueInputBuffer(0);
                        if (inputIndex < 0)
                        {
                            break;
                        }

                        progressed = true;
                        Java.Nio.ByteBuffer inputBuffer = codec.GetInputBuffer(inputIndex);
                        int sampleSize = extractor.ReadSampleData(inputBuffer, 0);
                        if (sampleSize < 0)
                        {
                            codec.QueueInputBuffer(inputIndex, 0, 0, 0, MediaCodecBufferFlags.EndOfStream);
                            inputDone = true;
                        }
                        else
                        {
                            long pts = extractor.SampleTime;
                            codec.QueueInputBuffer(inputIndex, 0, sampleSize, pts, 0);
                            extractor.Advance();
                        }
                    }

                    // Забираем все готовые выходные буферы; блокируемся на 2 мс только если нет прогресса
                    while (!outputDone)
                    {
                        long waitUs = progressed ? 0 : CodecTimeoutUs;
                        int outputIndex = codec.DequeueOutputBuffer(info, waitUs);
                        if (outputIndex >= 0)
                        {
                            progressed = true;
                            if (info.Size > 0)
                            {
                                Java.Nio.ByteBuffer outputBuffer = codec.GetOutputBuffer(outputIndex);
                                outputBuffer.Position(info.Offset);
                                outputBuffer.Limit(info.Offset + info.Size);

                                if (scratch.Length < info.Size)
                                {
                                    scratch = new byte[info.Size];
                                }

                                outputBuffer.Get(scratch, 0, info.Size);
                                pcmStream.Write(scratch, 0, info.Size);
                            }

                            codec.ReleaseOutputBuffer(outputIndex, false);
                            if ((info.Flags & MediaCodecBufferFlags.EndOfStream) != 0)
                            {
                                outputDone = true;
                            }
                        }
                        else if (outputIndex == (int)MediaCodecInfoState.OutputFormatChanged)
                        {
                            progressed = true;
                            MediaFormat outFormat = codec.OutputFormat;
                            sampleRate = ReadIntOrDefault(outFormat, MediaFormat.KeySampleRate, sampleRate);
                            channels = ReadIntOrDefault(outFormat, MediaFormat.KeyChannelCount, channels);
                        }
                        else
                        {
                            break;
                        }
                    }

                    if (progressed)
                    {
                        stallTicks = 0;
                    }
                    else if (++stallTicks > MaxStallTicks)
                    {
                        Android.Util.Log.Warn(LogTag, "OGG decoder stalled before EOS, stopping drain");
                        break;
                    }
                }

                return pcmStream.ToArray();
            }
        }

        private static short[] NormalizePcm(
            byte[] pcmBytes,
            int sourceSampleRate,
            int sourceChannels,
            int targetSampleRate,
            int targetChannels)
        {
            if (pcmBytes == null || pcmBytes.Length < 2)
            {
                return null;
            }

            var rawSamples = new short[pcmBytes.Length / 2];
            Buffer.BlockCopy(pcmBytes, 0, rawSamples, 0, rawSamples.Length * 2);

            short[] channelAligned = AlignChannels(rawSamples, sourceChannels, targetChannels);
            if (sourceSampleRate == targetSampleRate || sourceSampleRate <= 0 || targetSampleRate <= 0)
            {
                return channelAligned;
            }

            return ResampleLinear(channelAligned, targetChannels, sourceSampleRate, targetSampleRate);
        }

        private static short[] AlignChannels(short[] input, int sourceChannels, int targetChannels)
        {
            if (sourceChannels == targetChannels)
            {
                return input;
            }

            if (sourceChannels == 1 && targetChannels == 2)
            {
                var stereo = new short[input.Length * 2];
                for (int i = 0; i < input.Length; i++)
                {
                    short s = input[i];
                    stereo[i * 2] = s;
                    stereo[i * 2 + 1] = s;
                }

                return stereo;
            }

            if (sourceChannels > targetChannels && sourceChannels > 0)
            {
                int frames = input.Length / sourceChannels;
                var output = new short[frames * targetChannels];
                for (int f = 0; f < frames; f++)
                {
                    for (int ch = 0; ch < targetChannels; ch++)
                    {
                        output[f * targetChannels + ch] = input[f * sourceChannels + ch];
                    }
                }

                return output;
            }

            return input;
        }

        private static short[] ResampleLinear(short[] input, int channels, int sourceRate, int targetRate)
        {
            int sourceFrames = input.Length / channels;
            if (sourceFrames < 2)
            {
                return input;
            }

            int targetFrames = (int)Math.Round((double)sourceFrames * targetRate / sourceRate);
            if (targetFrames <= 0)
            {
                return input;
            }

            var output = new short[targetFrames * channels];
            double ratio = (double)(sourceFrames - 1) / Math.Max(1, targetFrames - 1);

            for (int f = 0; f < targetFrames; f++)
            {
                double srcPos = f * ratio;
                int idx0 = (int)srcPos;
                int idx1 = Math.Min(sourceFrames - 1, idx0 + 1);
                double frac = srcPos - idx0;

                for (int ch = 0; ch < channels; ch++)
                {
                    short s0 = input[idx0 * channels + ch];
                    short s1 = input[idx1 * channels + ch];
                    double val = s0 + (s1 - s0) * frac;
                    output[f * channels + ch] = (short)Math.Max(short.MinValue, Math.Min(short.MaxValue, Math.Round(val)));
                }
            }

            return output;
        }
    }
}
