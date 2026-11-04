using PeglinMaxSpeed.Core;
using Xunit;

namespace PeglinMaxSpeed.Tests
{
    public class SpeedHintTests
    {
        [Fact]
        public void Line_NamesTheFramerateAsTheLimit()
        {
            Assert.Contains("framerate", SpeedHint.Line);
        }

        [Fact]
        public void Line_GivesTheFramerateEachTopSpeedNeeds()
        {
            // The three speeds people actually pick a machine for
            Assert.Contains("6x needs 60 fps", SpeedHint.Line);
            Assert.Contains("10x needs 100 fps", SpeedHint.Line);
            Assert.Contains("15x needs 150 fps", SpeedHint.Line);
        }

        [Fact]
        public void Line_SaysHigherSpeedsCanSlowTheGameDown()
        {
            Assert.Contains("Higher speeds can cause game slowdowns", SpeedHint.Line);
        }

        [Fact]
        public void Line_GivesTheConcreteExample()
        {
            // What actually happens when the machine can't keep up
            Assert.Contains("For example, 10x will run at 6x", SpeedHint.Line);
            Assert.Contains("cannot handle the speed up amount", SpeedHint.Line);
        }

        [Fact]
        public void Line_IsShortEnoughForTheWarningArea()
        {
            // It replaces the game's own warning line. The area is only so wide, so the text has to stay a few wrapped
            // lines rather than a paragraph that pushes the options below it out of place.
            Assert.True(SpeedHint.Line.Length <= 220, $"The hint is {SpeedHint.Line.Length} characters long.");
        }

        [Fact]
        public void Line_IsPlainAscii()
        {
            // These strings are ours, so keep them free of characters that could render as a missing-glyph box.
            foreach (char c in SpeedHint.Line)
            {
                Assert.True(c < 128, $"'{c}' is not plain ASCII.");
            }
        }
    }
}
