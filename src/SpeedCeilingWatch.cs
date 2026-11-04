using PeglinMaxSpeed.Core;
using UnityEngine;

namespace PeglinMaxSpeed
{
    /// <summary>
    /// Watches the real frame time while sped up and logs, once per chosen speed, when the framerate is too low for
    /// that speed to play at full speed (Peglin caps a frame at Time.maximumDeltaTime of game time, so the fastest
    /// speed is about 0.1 x fps). Nothing is changed: the game simply plays a little slower, as it always has below
    /// 60 fps. The message exists so a speed that looks broken turns out to be the framerate instead.
    /// </summary>
    internal class SpeedCeilingWatch : MonoBehaviour
    {
        // Averaged over this much real time, so one slow frame or a scene load can't produce a misleading message.
        private const double SampleSeconds = 2.0;

        private double _sampledSeconds;
        private int _sampledFrames;

        // The speed the last message was about, so it's written once per choice rather than every sample.
        private float _reportedFor = -1f;

        private void Update()
        {
            float requested = Time.timeScale;
            if (requested <= SpeedOptions.NormalSpeed || Time.maximumDeltaTime <= 0f)
            {
                Reset();
                return;
            }

            _sampledSeconds += Time.unscaledDeltaTime;
            _sampledFrames++;
            if (_sampledSeconds < SampleSeconds)
            {
                return;
            }

            float frameTime = (float)(_sampledSeconds / _sampledFrames);
            _sampledSeconds = 0;
            _sampledFrames = 0;

            float cap = SpeedCeiling.Cap(Time.maximumDeltaTime, frameTime);
            if (!SpeedCeiling.FallsShort(requested, cap) || requested == _reportedFor)
            {
                return;
            }
            _reportedFor = requested;

            // Always written, not through ModLog: the README promises the speed actually reached, and this is the one
            // message that tells a player why 15x looks like 6x.
            Plugin.Log.LogInfo($"At about {Mathf.RoundToInt(SpeedCeiling.Fps(frameTime))} fps, {SpeedOptions.Format(requested)}x runs at about " +
                $"{SpeedOptions.Format(RoundDown(cap))}x: Peglin lets one frame cover at most " +
                $"{SpeedOptions.Format(Time.maximumDeltaTime)}s of game time. A lower speed plays just as fast here, and smoother.");
        }

        private void Reset()
        {
            _sampledSeconds = 0;
            _sampledFrames = 0;
            _reportedFor = -1f;
        }

        /// <summary>One decimal place, rounded down, so the figure never claims more speed than was measured.</summary>
        private static float RoundDown(float value) => Mathf.Floor(value * 10f) / 10f;
    }
}
