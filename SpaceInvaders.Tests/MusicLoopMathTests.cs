using Microsoft.VisualStudio.TestTools.UnitTesting;
using SpaceInvaders.Services;

namespace SpaceInvaders.Tests
{
    [TestClass]
    public class MusicLoopMathTests
    {
        [TestMethod]
        public void NextPosition_WithoutIntro_WrapsToZeroLikeModulo()
        {
            Assert.AreEqual(200, MusicLoopMath.NextPosition(900, 300, frames: 1000, loopStart: 0));
            Assert.AreEqual(200, MusicLoopMath.NextPosition(900, 300, frames: 1000, loopStart: -10));
            Assert.AreEqual(200, MusicLoopMath.NextPosition(900, 300, frames: 1000, loopStart: 1000));
        }

        [TestMethod]
        public void NextPosition_WithIntro_PlaysIntroOnceThenLoopsFromLoopStart()
        {
            int frames = 1000;
            int loopStart = 200;

            // Первый проход по вступлению и началу тела идёт линейно от 0
            Assert.AreEqual(150, MusicLoopMath.NextPosition(0, 150, frames, loopStart));
            Assert.AreEqual(950, MusicLoopMath.NextPosition(800, 150, frames, loopStart));

            // Дошли до конца тела (1000): перескочили в loopStart = 200 + остаток 50
            Assert.AreEqual(250, MusicLoopMath.NextPosition(950, 100, frames, loopStart));

            // Дальнейшие круги никогда не заходят в диапазон [0..loopStart)
            int pos = 0;
            for (int step = 0; step < 80; step++)
            {
                pos = MusicLoopMath.NextPosition(pos, 137, frames, loopStart);
                if (step >= 8)
                {
                    Assert.IsTrue(pos >= loopStart && pos < frames, $"Unexpected intro reentry at step {step}: {pos}");
                }
            }
        }

        [TestMethod]
        public void TakeCount_ReturnsRemainingFramesClampedAtZero()
        {
            Assert.AreEqual(250, MusicLoopMath.TakeCount(750, 1000));
            Assert.AreEqual(0, MusicLoopMath.TakeCount(1000, 1000));
            Assert.AreEqual(0, MusicLoopMath.TakeCount(1200, 1000));
        }

        [TestMethod]
        public void CopyLoopChunk_AcrossEndBoundary_SkipsIntroOnWrap()
        {
            // 6 стерео-кадров: вступление [0, 1], тело [2, 3, 4, 5]
            short[] source =
            {
                10, 11,
                20, 21,
                30, 31,
                40, 41,
                50, 51,
                60, 61
            };
            var dest = new short[10]; // 5 стерео-кадров

            MusicLoopMath.CopyLoopChunk(source, dest, channels: 2, frames: 6, startFrame: 4, loopStartFrame: 2);

            // Должны прочитать кадры 4, 5, а затем 2, 3, 4 (минуя вступление 0, 1)
            short[] expected = { 50, 51, 60, 61, 30, 31, 40, 41, 50, 51 };
            CollectionAssert.AreEqual(expected, dest);
        }

        [TestMethod]
        public void BattleLayoutConstants_MatchLastKnownTrajectoryGrid()
        {
            Assert.AreEqual(48000, MusicLoopLayout.SampleRate);
            Assert.AreEqual(2, MusicLoopLayout.Channels);
            Assert.AreEqual(120, MusicLoopLayout.BattleBpm);
            Assert.AreEqual(8, MusicLoopLayout.BattleIntroBars);
            Assert.AreEqual(32, MusicLoopLayout.BattleBodyBars);
            Assert.AreEqual(768000, MusicLoopLayout.BattleLoopStartFrame);
            Assert.AreEqual(3072000, MusicLoopLayout.BattleBodyFrames);
            Assert.AreEqual(3840000, MusicLoopLayout.BattleTotalFrames);
        }

        [TestMethod]
        public void ClampBattlePosition_HandlesZeroNegativeAndOverflowPositions()
        {
            int frames = 3840000;
            int loopStart = 768000;

            Assert.AreEqual(0, MusicLoopMath.ClampBattlePosition(0, frames, loopStart));
            Assert.AreEqual(0, MusicLoopMath.ClampBattlePosition(-500, frames, loopStart));
            Assert.AreEqual(1234567, MusicLoopMath.ClampBattlePosition(1234567, frames, loopStart));
            Assert.AreEqual(loopStart + 100, MusicLoopMath.ClampBattlePosition(frames + 100, frames, loopStart));
        }

        [TestMethod]
        public void ScalePcmInPlace_AmplifiesAndClampsWithoutOverflow()
        {
            short[] buffer = { 1000, -1000, 25000, -25000, 0 };

            MusicLoopMath.ScalePcmInPlace(buffer, 2.0f);

            short[] expected = { 2000, -2000, short.MaxValue, short.MinValue, 0 };
            CollectionAssert.AreEqual(expected, buffer);
        }
    }
}
