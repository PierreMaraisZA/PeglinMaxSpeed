using PeglinSpeedFix.Core;
using Xunit;

namespace PeglinSpeedFix.Tests
{
    public class PhysicsTimingTests
    {
        [Theory]
        [InlineData(0.5f, 0.02f, 25)]   // long peg disappearing
        [InlineData(0.25f, 0.02f, 13)]  // slime-only peg colliders: 12 steps is only 0.24s
        [InlineData(0.04f, 0.02f, 2)]   // exact multiple
        [InlineData(0.3f, 0.02f, 15)]   // 0.3f / 0.02f is 15.000001 in floats: without the tolerance this is 16
        [InlineData(0.18f, 0.02f, 9)]   // likewise 9.000001
        [InlineData(0.001f, 0.02f, 1)]  // any wait at all takes at least one step
        [InlineData(20.54f, 0.02f, 1027)] // long waits: a fixed 1e-4 tolerance gave 1028 here
        [InlineData(20.55f, 0.02f, 1028)] // not an exact number of steps: rounds up
        public void StepsFor_IsTheFirstStepAtOrAfterTheWait(float seconds, float step, int expected)
        {
            Assert.Equal(expected, PhysicsTiming.StepsFor(seconds, step));
        }

        [Theory]
        [InlineData(0f)]
        [InlineData(-1f)]
        public void StepsFor_NoWaitIsNoSteps(float seconds)
        {
            Assert.Equal(0, PhysicsTiming.StepsFor(seconds, 0.02f));
        }

        [Fact]
        public void StepsFor_ZeroStepLengthIsNoSteps()
        {
            Assert.Equal(0, PhysicsTiming.StepsFor(1f, 0f));
        }
    }
}
