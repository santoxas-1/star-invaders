using Microsoft.VisualStudio.TestTools.UnitTesting;
using SpaceInvaders.Services;

namespace SpaceInvaders.Tests
{
    [TestClass]
    public sealed class DeterministicRngTests
    {
        [TestMethod]
        public void Next_WithSameSeed_ProducesIdenticalSequence()
        {
            // Arrange
            var rngA = new DeterministicRng(123456UL);
            var rngB = new DeterministicRng(123456UL);

            // Act & Assert
            for (int i = 0; i < 20; i++)
            {
                Assert.AreEqual(rngA.Next(1000), rngB.Next(1000), $"Mismatch at integer step {i}.");
                Assert.AreEqual(rngA.NextDouble(), rngB.NextDouble(), 1e-12, $"Mismatch at double step {i}.");
            }
        }

        [TestMethod]
        public void RestoreState_ResumesExactRemainingSequence()
        {
            // Arrange
            var original = new DeterministicRng(777UL);
            for (int i = 0; i < 7; i++)
            {
                original.NextUInt64();
            }

            ulong savedSeed = original.Seed;
            ulong savedState = original.State;

            var restored = new DeterministicRng(1UL);
            restored.RestoreState(savedSeed, savedState);

            // Act & Assert
            Assert.AreEqual(savedSeed, restored.Seed);
            for (int i = 0; i < 10; i++)
            {
                Assert.AreEqual(original.NextUInt64(), restored.NextUInt64(), $"Restored RNG diverged at step {i}.");
            }
        }
    }
}
