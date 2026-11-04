using PeglinMaxSpeed.Core;
using Xunit;

namespace PeglinMaxSpeed.Tests
{
    public class SpeedCeilingTests
    {
        // Time.maximumDeltaTime as Peglin sets it (the mod logs "max frame time 0,1s").
        private const float PeglinMaxFrameTime = 0.1f;

        [Theory]
        [InlineData(30f, 3f)]      // a 6x choice plays at 3x here
        [InlineData(50f, 5f)]
        [InlineData(60f, 6f)]      // the usual 60 Hz screen: nothing above 6x runs at full speed
        [InlineData(100f, 10f)]
        [InlineData(120f, 12f)]
        [InlineData(144f, 14.4f)]  // a 15x choice plays at about 14.4x here
        [InlineData(150f, 15f)]
        public void Cap_IsPointOneSecondsOfGameTimePerFrame(float fps, float expected)
        {
            Assert.Equal(expected, SpeedCeiling.Cap(PeglinMaxFrameTime, 1f / fps), 2);
        }

        [Theory]
        [InlineData(0f, 0.016f)]     // no maximum frame time reported: nothing to warn about
        [InlineData(0.1f, 0f)]       // no frames measured yet
        [InlineData(-0.1f, 0.016f)]  // nonsense in, no warning out
        [InlineData(0.1f, -1f)]
        public void Cap_IsNormalSpeedWhenThereIsNoUsableMeasurement(float maxFrameTime, float frameTime)
        {
            Assert.Equal(1f, SpeedCeiling.Cap(maxFrameTime, frameTime));
        }

        [Fact]
        public void Cap_NeverGoesBelowNormalSpeed()
        {
            // Under 10 fps a frame covers more than the maximum, so even 1x runs slow; report normal speed, not 0.1x
            Assert.Equal(1f, SpeedCeiling.Cap(PeglinMaxFrameTime, 1f));
        }

        [Theory]
        [InlineData(6f, 6f)]        // exactly enough
        [InlineData(6f, 5.71f)]     // framerate wobble, still effectively reached
        [InlineData(15f, 14.4f)]    // a 144 Hz screen asking for 15x: 4% short, within tolerance
        [InlineData(2f, 1.99f)]
        public void FallsShort_AllowsAFewPercentOfWobble(float requested, float cap)
        {
            Assert.False(SpeedCeiling.FallsShort(requested, cap));
        }

        [Theory]
        [InlineData(6f, 5.69f)]
        [InlineData(6f, 5f)]        // 50 fps: 6x plays at about 5x
        [InlineData(6f, 3f)]        // 30 fps
        [InlineData(10f, 6f)]       // 60 fps asking for 10x
        [InlineData(15f, 12f)]      // 120 fps asking for 15x
        [InlineData(15f, 1f)]       // no usable measurement
        public void FallsShort_IsTrueWhenTheFramerateCantDeliverTheSpeed(float requested, float cap)
        {
            Assert.True(SpeedCeiling.FallsShort(requested, cap));
        }

        [Fact]
        public void FallsShort_IsNeverTrueAtNormalSpeed()
        {
            // Speedup off is the game's own speed; a slow framerate is not the mod's business
            Assert.False(SpeedCeiling.FallsShort(1f, 0.5f));
        }

        [Fact]
        public void FallsShort_ExactToleranceIsStillReached()
        {
            // The boundary itself (6x at exactly 5.7x) counts as reached; one hair below does not.
            Assert.False(SpeedCeiling.FallsShort(6f, 6f * SpeedCeiling.ToleranceFraction));
            Assert.True(SpeedCeiling.FallsShort(6f, 6f * SpeedCeiling.ToleranceFraction - 0.001f));
        }

        [Theory]
        [InlineData(0.02f, 50f)]
        [InlineData(1f / 60f, 60f)]
        [InlineData(0f, 0f)]
        [InlineData(-1f, 0f)]
        public void Fps_IsTheInverseOfTheFrameTime(float frameTime, float expected)
        {
            Assert.Equal(expected, SpeedCeiling.Fps(frameTime), 2);
        }

        [Fact]
        public void Cap_MatchesWhatTheReadmeClaims()
        {
            // The README says 6x needs 60 fps, 10x needs 100 fps and 15x needs 150 fps, and that a speed plays a little
            // slower below that. A few percent of wobble is allowed, so the warning starts a little under each figure.
            Assert.False(Short(6f, 60f));
            Assert.True(Short(6f, 56f));

            Assert.False(Short(10f, 100f));
            Assert.True(Short(10f, 94f));

            Assert.False(Short(15f, 150f));
            Assert.True(Short(15f, 142f));
        }

        private static bool Short(float requested, float fps)
        {
            return SpeedCeiling.FallsShort(requested, SpeedCeiling.Cap(PeglinMaxFrameTime, 1f / fps));
        }
    }
}
