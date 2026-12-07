using System;

namespace SpaceInvaders.Services
{
    // Чистая математика кольцевого чтения PCM с поддержкой одноразового вступления:
    // первый проход идёт от 0 до конца буфера, затем позиция перескакивает в loopStart.
    public static class MusicLoopMath
    {
        public static int NextPosition(int position, int writtenFrames, int frames, int loopStart)
        {
            if (frames <= 0)
            {
                return 0;
            }

            int total = position + Math.Max(0, writtenFrames);
            if (loopStart <= 0 || loopStart >= frames)
            {
                return total % frames;
            }

            if (total < frames)
            {
                return total;
            }

            return loopStart + (total - frames) % (frames - loopStart);
        }

        public static int TakeCount(int position, int frames)
        {
            return Math.Max(0, frames - position);
        }

        public static int ClampBattlePosition(int framePosition, int frames, int loopStart)
        {
            if (frames <= 0 || framePosition <= 0)
            {
                return 0;
            }

            if (framePosition < frames)
            {
                return framePosition;
            }

            if (loopStart <= 0 || loopStart >= frames)
            {
                return framePosition % frames;
            }

            return loopStart + (framePosition - frames) % (frames - loopStart);
        }

        public static void CopyLoopChunk(
            short[] source,
            short[] destination,
            int channels,
            int frames,
            int startFrame,
            int loopStartFrame)
        {
            if (destination == null)
            {
                return;
            }

            Array.Clear(destination, 0, destination.Length);
            if (source == null || frames <= 0 || channels <= 0)
            {
                return;
            }

            int effectiveLoopStart = loopStartFrame > 0 && loopStartFrame < frames ? loopStartFrame : 0;
            int pos = startFrame >= 0 && startFrame < frames ? startFrame : 0;
            int writtenSamples = 0;

            while (writtenSamples < destination.Length)
            {
                int takeFrames = TakeCount(pos, frames);
                if (takeFrames <= 0)
                {
                    pos = effectiveLoopStart;
                    takeFrames = TakeCount(pos, frames);
                }

                int remainingFrames = (destination.Length - writtenSamples) / channels;
                if (remainingFrames <= 0)
                {
                    break;
                }

                int countFrames = Math.Min(remainingFrames, takeFrames);
                int countSamples = countFrames * channels;
                Buffer.BlockCopy(source, pos * channels * 2, destination, writtenSamples * 2, countSamples * 2);
                writtenSamples += countSamples;
                pos += countFrames;
                if (pos >= frames)
                {
                    pos = effectiveLoopStart;
                }
            }
        }

        // Усиливает PCM-буфер в реальном времени при положительном усилении в дБ выше потолка AudioTrack
        public static void ScalePcmInPlace(short[] buffer, float gain)
        {
            if (buffer == null || buffer.Length == 0 || gain <= 1.0001f)
            {
                return;
            }

            for (int i = 0; i < buffer.Length; i++)
            {
                int scaled = (int)Math.Round(buffer[i] * (double)gain);
                if (scaled > short.MaxValue)
                {
                    buffer[i] = short.MaxValue;
                }
                else if (scaled < short.MinValue)
                {
                    buffer[i] = short.MinValue;
                }
                else
                {
                    buffer[i] = (short)scaled;
                }
            }
        }
    }
}
