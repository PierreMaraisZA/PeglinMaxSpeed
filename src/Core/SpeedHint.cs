namespace PeglinMaxSpeed.Core
{
    /// <summary>
    /// The line under Options > Speedup Amount. The whole explanation goes there, because the options menu has no
    /// hover tooltip to put it behind. Pure C# so the wording can be checked by the tests.
    /// </summary>
    public static class SpeedHint
    {
        /// <summary>
        /// Names the limit, what each of the top speeds needs, and what happens when the machine can't deliver it.
        /// It sits where the game's own "3x speed may cause bugs" warning goes, in the same text object, so it is
        /// written as one sentence run that the text wraps into lines.
        /// </summary>
        public const string Line =
            "Speed is limited by your framerate: 6x needs 60 fps, 10x needs 100 fps, 15x needs 150 fps. " +
            "Higher speeds can cause game slowdowns. For example, 10x will run at 6x if your device cannot handle the speed up amount.";
    }
}
