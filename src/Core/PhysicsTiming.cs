using System;

namespace PeglinSpeedFix.Core
{
    /// <summary>Converts game-time waits into physics steps. Pure C# (no Unity/BepInEx) so it can be unit tested.</summary>
    public static class PhysicsTiming
    {
        /// <summary>
        /// How many physics steps of length <paramref name="step"/> it takes for <paramref name="seconds"/> of game time
        /// to pass: the first step at or after that time, like WaitForSeconds. The small tolerance stops float error
        /// from adding a step to waits that are an exact number of steps (0.3f / 0.02f is 15.000001, not 15). Float
        /// error grows with the number of steps, so the tolerance does too (checked exact for 1ms to 10 minutes).
        /// </summary>
        public static int StepsFor(float seconds, float step)
        {
            if (seconds <= 0f || step <= 0f)
            {
                return 0;
            }
            double steps = seconds / step;
            return (int)Math.Ceiling(steps - Math.Max(1e-4, steps * 1e-6));
        }
    }
}
