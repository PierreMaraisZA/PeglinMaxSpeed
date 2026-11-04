namespace PeglinMaxSpeed.Core
{
    /// <summary>
    /// How fast the game can really run. Peglin sets Unity's Time.maximumDeltaTime to 0.1 seconds, which caps how much
    /// game time a single frame may cover; speeding up only raises Time.timeScale, so past that cap Unity drops the
    /// rest. The fastest speed that still plays at full speed is therefore maxFrameTime / frameTime, which is the same
    /// as 0.1 x your framerate: 6x at 60 fps, 10x at 100 fps, 14.4x at 144 fps, 3x at 30 fps. Below the cap the chosen
    /// speed plays as chosen; above it the game just plays slower than chosen. Pure C# so it can be unit tested.
    /// </summary>
    public static class SpeedCeiling
    {
        /// <summary>
        /// How far below the chosen speed still counts as reaching it. Frame times vary by a few percent, so a 6x
        /// choice measured at 5.9x is the framerate wobbling, not a speed that can't be reached.
        /// </summary>
        public const float ToleranceFraction = 0.95f;

        /// <summary>
        /// The fastest speed that runs at full speed with a frame of <paramref name="frameTime"/> seconds, when one
        /// frame may cover at most <paramref name="maxFrameTime"/> seconds of game time. Returns 1x (no usable
        /// measurement) for non-positive input.
        /// </summary>
        public static float Cap(float maxFrameTime, float frameTime)
        {
            if (maxFrameTime <= 0f || frameTime <= 0f)
            {
                return 1f;
            }
            double cap = maxFrameTime / frameTime;
            return cap > 1.0 ? (float)cap : 1f;
        }

        /// <summary>True when <paramref name="cap"/> is too low for <paramref name="requested"/> to play at full speed.</summary>
        public static bool FallsShort(float requested, float cap)
        {
            return requested > 1f && cap < requested * ToleranceFraction;
        }

        /// <summary>Frames per second for a frame time, or 0 when there isn't one.</summary>
        public static float Fps(float frameTime)
        {
            return frameTime > 0f ? 1f / frameTime : 0f;
        }
    }
}
