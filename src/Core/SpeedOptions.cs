using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace PeglinMaxSpeed.Core
{
    /// <summary>
    /// Builds the list of game speeds shown in the options menu and cycled by the speedup key. Pure C# (no Unity/BepInEx) so it can be unit tested.
    /// </summary>
    public static class SpeedOptions
    {
        /// <summary>
        /// Highest speed the config may offer. There is no hard game limit here: what a speed really runs at is set by
        /// the framerate (see <see cref="SpeedCeiling"/>), so 15x plays at 15x only while frames keep up. This caps the
        /// menu at a speed a demanding machine can still reach, rather than offering numbers nothing can deliver.
        /// </summary>
        public const float MaxSpeed = 15f;

        /// <summary>
        /// Parses a comma-separated speed list such as "2,3,5,6". Invalid entries, speeds of 1x or less and speeds
        /// above <see cref="MaxSpeed"/> are skipped. The result is sorted with no duplicates.
        /// </summary>
        public static List<float> Parse(string csv)
        {
            var speeds = new List<float>();
            if (string.IsNullOrWhiteSpace(csv))
            {
                return speeds;
            }
            foreach (string part in csv.Split(','))
            {
                if (float.TryParse(part.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float speed)
                    && speed > 1f && speed <= MaxSpeed && !speeds.Contains(speed))
                {
                    speeds.Add(speed);
                }
            }
            speeds.Sort();
            return speeds;
        }

        /// <summary>
        /// Replaces the game's speed options with the chosen speeds (already sorted, from <see cref="Parse"/>), keeping
        /// the game's own label for any speed it already has and making labels for the rest. With no speeds chosen the
        /// game's options are kept. Generic over the label type so it can be tested without the game's CarouselTextItem.
        /// </summary>
        public static (float[] Values, T[] Labels) Choose<T>(float[] values, T[] labels, IReadOnlyList<float> chosen, Func<float, T> makeLabel)
        {
            if (values.Length != labels.Length)
            {
                throw new ArgumentException("Every speed needs exactly one label.");
            }
            if (chosen.Count == 0)
            {
                return (values, labels);
            }
            T[] chosenLabels = chosen.Select(speed =>
            {
                int existing = Array.IndexOf(values, speed);
                return existing >= 0 ? labels[existing] : makeLabel(speed);
            }).ToArray();
            return (chosen.ToArray(), chosenLabels);
        }

        /// <summary>
        /// Reads the Speeds setting. Chosen: the speeds to show in the menu (empty keeps the game's own). Cycle: the
        /// speeds the speedup key steps through (the game's own when none are chosen). Unusable: the setting had text
        /// but no valid speeds, which is worth a warning; an empty setting is a deliberate choice and isn't.
        /// </summary>
        public static (List<float> Chosen, float[] Cycle, bool Unusable) Resolve(string csv)
        {
            List<float> chosen = Parse(csv);
            float[] cycle = chosen.Count > 0 ? chosen.ToArray() : GameSpeeds.ToArray();
            bool unusable = chosen.Count == 0 && !string.IsNullOrWhiteSpace(csv);
            return (chosen, cycle, unusable);
        }

        /// <summary>
        /// The speed to switch a saved Speedup Amount to when it isn't one of the offered speeds (e.g. the game's 1.5x
        /// with the default speeds), or null to leave it as it is.
        /// </summary>
        public static float? SnapSaved(IReadOnlyList<float> offered, float saved)
        {
            if (offered.Count == 0 || offered.Contains(saved))
            {
                return null;
            }
            return Nearest(offered, saved);
        }

        /// <summary>The option closest to <paramref name="speed"/>; the slower one when two are equally close.</summary>
        public static float Nearest(IReadOnlyList<float> speeds, float speed)
        {
            if (speeds.Count == 0)
            {
                return speed;
            }
            return speeds.OrderBy(option => Math.Abs(option - speed)).ThenBy(option => option).First();
        }

        /// <summary>
        /// Writes the label for a new speed in the same style as one of the game's labels, e.g. "3x" gives "5x" and
        /// "x3" gives "x5", by swapping the number. Falls back to "5x" if the game's label doesn't contain its number.
        /// </summary>
        public static string Label(string template, float templateValue, float value)
        {
            string newNumber = Format(value);
            if (!string.IsNullOrEmpty(template))
            {
                // Match the whole number only, so the "3" in "13x" or "3.5x" is never replaced on its own.
                var number = new Regex(@"(?<![\d.,])" + Regex.Escape(Format(templateValue)) + @"(?![\d.,])");
                if (number.IsMatch(template))
                {
                    return number.Replace(template, newNumber, 1);
                }
            }
            return newNumber + "x";
        }

        /// <summary>The speeds offered by default: the game's own 2x and 3x (1.5x dropped), then 5x, 6x, 10x and 15x.</summary>
        public const string DefaultSpeeds = "2,3,5,6,10,15";

        /// <summary>Peglin v2.0.12's own speed options, used when the config chooses no speeds.</summary>
        public static readonly float[] GameSpeeds = { 1.5f, 2f, 3f };

        /// <summary>Normal speed, which the cycle returns to after the fastest option.</summary>
        public const float NormalSpeed = 1f;

        /// <summary>
        /// The speed after one press of the speedup key: normal speed, then each option from slowest to fastest, then
        /// back to normal speed. Returns <see cref="NormalSpeed"/> to turn speedup off.
        /// </summary>
        public static float NextInCycle(IReadOnlyList<float> speeds, bool spedUp, float currentSpeed)
        {
            if (speeds.Count == 0)
            {
                return NormalSpeed;
            }
            if (!spedUp)
            {
                return speeds[0];
            }
            foreach (float speed in speeds)
            {
                if (speed > currentSpeed)
                {
                    return speed;
                }
            }
            return NormalSpeed;
        }

        public static string Format(float value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }
    }
}
