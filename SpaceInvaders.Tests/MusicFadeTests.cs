using Microsoft.VisualStudio.TestTools.UnitTesting;
using SpaceInvaders.Services;

namespace SpaceInvaders.Tests
{
    // Огибающая громкости музыки: плавный вход вместо резкого старта и затухание перед боем
    [TestClass]
    public class MusicFadeTests
    {
        [TestMethod]
        public void Durations_MatchAgreedValues()
        {
            Assert.AreEqual(1000, MusicFade.FadeInMs, "Вход в меню — около секунды");
            Assert.AreEqual(200, MusicFade.ResumeMs, "Возврат из фона — короткий подхват");
            Assert.AreEqual(400, MusicFade.FadeOutMs, "Уход в бой — короткое затухание");
            Assert.AreEqual(10, MusicFade.TickMs, "Шаг громкости не должен быть слышен как ступенька");
        }

        [DataTestMethod]
        [DataRow(-50, 1000, 0.0)]
        [DataRow(0, 1000, 0.0)]
        [DataRow(500, 1000, 0.5)]
        [DataRow(1000, 1000, 1.0)]
        [DataRow(1500, 1000, 1.0)]
        public void Progress_StaysInsideZeroOne(int elapsedMs, int durationMs, double expected)
        {
            Assert.AreEqual(expected, MusicFade.Progress(elapsedMs, durationMs), 0.0001);
        }

        [TestMethod]
        public void Progress_ZeroDurationCompletesImmediately()
        {
            Assert.AreEqual(1.0, MusicFade.Progress(0, 0), 0.0001);
            Assert.AreEqual(1.0, MusicFade.Progress(10, -5), 0.0001);
        }

        [TestMethod]
        public void Progress_IsSymmetricAroundMiddle()
        {
            // S-кривая: p(t) + p(1 − t) = 1, иначе фейд выглядит перекошенным
            for (int elapsed = 0; elapsed <= 1000; elapsed += 100)
            {
                double early = MusicFade.Progress(elapsed, 1000);
                double late = MusicFade.Progress(1000 - elapsed, 1000);

                Assert.AreEqual(1.0, early + late, 0.0001, "Сумма симметричных точек должна быть 1");
            }
        }

        [TestMethod]
        public void Progress_GrowsMonotonicallyWithoutSteps()
        {
            double previous = 0.0;

            for (int elapsed = 0; elapsed <= 1000; elapsed += MusicFade.TickMs)
            {
                double current = MusicFade.Progress(elapsed, 1000);

                Assert.IsTrue(current >= previous, "Громкость не должна идти назад на входе");
                Assert.IsTrue(current - previous <= 0.02, "Шаг за 10 мс не должен давать слышимую ступеньку");

                previous = current;
            }
        }

        [TestMethod]
        public void Value_InterpolatesBetweenEnds()
        {
            Assert.AreEqual(0.2, MusicFade.Value(0, 1000, 0.2f, 0.8f), 0.0001);
            Assert.AreEqual(0.8, MusicFade.Value(1000, 1000, 0.2f, 0.8f), 0.0001);
            Assert.AreEqual(0.5, MusicFade.Value(500, 1000, 0.2f, 0.8f), 0.0001);
        }

        [TestMethod]
        public void Value_ClampsIntoZeroOne()
        {
            Assert.AreEqual(0.0, MusicFade.Value(0, 1000, -0.5f, 2f), 0.0001);
            Assert.AreEqual(1.0, MusicFade.Value(1000, 1000, -0.5f, 2f), 0.0001);
        }

        [TestMethod]
        public void FullFadeIn_StartsFromSilenceAndReachesTop()
        {
            Assert.AreEqual(0.0, MusicFade.Value(0, MusicFade.FadeInMs, 0f, 1f), 0.0001);
            Assert.AreEqual(1.0, MusicFade.Value(MusicFade.FadeInMs, MusicFade.FadeInMs, 0f, 1f), 0.0001);
        }

        [DataTestMethod]
        [DataRow(1000, 1.0f, 1000)]
        [DataRow(1000, 0.5f, 500)]
        [DataRow(400, 1.0f, 400)]
        [DataRow(400, 0.25f, 100)]
        [DataRow(400, 0.0f, 0)]
        [DataRow(400, 2.0f, 400)]
        [DataRow(1000, 0.01f, 100)]
        public void ScaleDuration_KeepsTheSameSpeed(int durationMs, float part, int expected)
        {
            Assert.AreEqual(expected, MusicFade.ScaleDuration(durationMs, part));
        }

        [TestMethod]
        public void ScaleDuration_NeverExceedsFullDuration()
        {
            Assert.AreEqual(MusicFade.FadeInMs, MusicFade.ScaleDuration(MusicFade.FadeInMs, 1.5f));
            Assert.AreEqual(0, MusicFade.ScaleDuration(0, 0.5f));
            Assert.AreEqual(0, MusicFade.ScaleDuration(500, -0.2f));
        }
    }
}
