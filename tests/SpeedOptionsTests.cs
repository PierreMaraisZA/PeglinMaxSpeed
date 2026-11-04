using PeglinMaxSpeed.Core;
using Xunit;

namespace PeglinMaxSpeed.Tests
{
    public class SpeedOptionsTests
    {
        [Fact]
        public void Parse_SortsAndRemovesDuplicates()
        {
            Assert.Equal(new[] { 2.5f, 4f, 5.5f }, SpeedOptions.Parse(" 5.5, 4 ,2.5,5.5"));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        [InlineData("fast,,x")]
        [InlineData("1,0.5,-3")]   // 1x or slower isn't a speedup
        [InlineData("16,20")]       // above the 15x cap
        public void Parse_SkipsUnusableEntries(string csv)
        {
            Assert.Empty(SpeedOptions.Parse(csv));
        }

        [Fact]
        public void Parse_KeepsTheGoodEntriesWhenSomeAreBad()
        {
            // "fast" isn't a number and 20 is above the cap; 2 and 5 must survive
            Assert.Equal(new[] { 2f, 5f }, SpeedOptions.Parse("2,fast,20,5"));
        }

        [Fact]
        public void Parse_AllowsTheCapItself()
        {
            Assert.Equal(new[] { 15f }, SpeedOptions.Parse("15"));
        }

        [Fact]
        public void Parse_AllowsTheSpeedsAboveTheGamesOwn()
        {
            // 10x and 15x are choices like any other: whether they play at full speed is up to the framerate
            Assert.Equal(new[] { 6f, 10f, 15f }, SpeedOptions.Parse("15,6,10"));
        }

        [Fact]
        public void Parse_AllowsTheGameItselfOnceUsedOneAndAHalf()
        {
            // 1.5x is only dropped by the default list; the config may still ask for it
            Assert.Equal(new[] { 1.5f }, SpeedOptions.Parse("1.5"));
        }

        [Fact]
        public void Parse_SkipsEmptyEntriesBetweenCommas()
        {
            Assert.Equal(new[] { 2f, 3f }, SpeedOptions.Parse("2,,3"));
        }

        [Fact]
        public void Resolve_KeepsTheValidSpeedsAndDoesNotWarnAboutTheRest()
        {
            var (chosen, cycle, unusable) = SpeedOptions.Resolve("2,fast");

            Assert.Equal(new[] { 2f }, chosen);
            Assert.Equal(new[] { 2f }, cycle);
            Assert.False(unusable);
        }

        [Theory]
        [InlineData("15.01", new float[0])]       // just over the cap
        [InlineData("1.01", new[] { 1.01f })]     // just over 1x is still a speedup
        public void Parse_EdgesOfTheAllowedRange(string csv, float[] expected)
        {
            Assert.Equal(expected, SpeedOptions.Parse(csv));
        }

        [Fact]
        public void Resolve_UsesTheChosenSpeedsForMenuAndCycle()
        {
            var (chosen, cycle, unusable) = SpeedOptions.Resolve("2,3,5,6,10,15");

            Assert.Equal(new[] { 2f, 3f, 5f, 6f, 10f, 15f }, chosen);
            Assert.Equal(new[] { 2f, 3f, 5f, 6f, 10f, 15f }, cycle);
            Assert.False(unusable);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]  // blank counts as empty: no warning
        [InlineData(null)]
        public void Resolve_EmptySettingKeepsTheGamesSpeedsWithoutAWarning(string csv)
        {
            var (chosen, cycle, unusable) = SpeedOptions.Resolve(csv);

            Assert.Empty(chosen);
            Assert.Equal(SpeedOptions.GameSpeeds, cycle);
            Assert.False(unusable);
        }

        [Fact]
        public void Resolve_SettingWithNoUsableSpeedsWarnsAndKeepsTheGamesSpeeds()
        {
            var (chosen, cycle, unusable) = SpeedOptions.Resolve("16,20");

            Assert.Empty(chosen);
            Assert.Equal(SpeedOptions.GameSpeeds, cycle);
            Assert.True(unusable);
        }

        [Fact]
        public void Resolve_CycleIsACopyOfTheGamesSpeeds()
        {
            // Changing the cycle list must never change the shared GameSpeeds
            var (_, cycle, _) = SpeedOptions.Resolve("");
            cycle[0] = 99f;

            Assert.Equal(1.5f, SpeedOptions.GameSpeeds[0]);
        }

        [Theory]
        [InlineData(1.5f, 2f)]   // the game's 1.5x
        [InlineData(10f, 6f)]    // above every option
        public void SnapSaved_MovesASpeedThatIsNotAnOption(float saved, float expected)
        {
            Assert.Equal(expected, SpeedOptions.SnapSaved(new[] { 2f, 3f, 5f, 6f }, saved));
        }

        [Fact]
        public void SnapSaved_LeavesAnOptionAlone()
        {
            Assert.Null(SpeedOptions.SnapSaved(new[] { 2f, 3f, 5f, 6f }, 5f));
        }

        [Theory]
        [InlineData(5f, 3f)]     // the Speeds setting was emptied after using the default 5x
        [InlineData(6f, 3f)]
        [InlineData(1.5f, null)] // already one of the game's speeds
        public void SnapSaved_WorksAgainstTheGamesOwnSpeeds(float saved, float? expected)
        {
            Assert.Equal(expected, SpeedOptions.SnapSaved(SpeedOptions.GameSpeeds, saved));
        }

        [Fact]
        public void SnapSaved_WithNoOptionsLeavesItAlone()
        {
            Assert.Null(SpeedOptions.SnapSaved(new float[0], 1.5f));
        }

        [Fact]
        public void Parse_SplitsOnCommasSoACommaIsNeverADecimal()
        {
            // "2,5" is two separate entries (2 and 5), never two and a half
            Assert.Equal(new[] { 2f, 5f }, SpeedOptions.Parse("2,5"));
        }

        [Fact]
        public void ParseAndLabel_UseADecimalPointWhateverTheSystemLanguage()
        {
            // German uses a decimal comma: "2.5" must still be two and a half, and labels must say "2.5x" not "2,5x"
            var original = System.Globalization.CultureInfo.CurrentCulture;
            try
            {
                System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("de-DE");

                Assert.Equal(new[] { 2.5f, 3f }, SpeedOptions.Parse("2.5,3"));
                Assert.Equal("2.5x", SpeedOptions.Label("1.5x", 1.5f, 2.5f));
            }
            finally
            {
                System.Globalization.CultureInfo.CurrentCulture = original;
            }
        }

        [Fact]
        public void Nearest_WithNoOptionsReturnsTheSpeedAsIs()
        {
            Assert.Equal(4f, SpeedOptions.Nearest(new float[0], 4f));
        }

        [Fact]
        public void Parse_ReadsTheDefaultSpeeds()
        {
            Assert.Equal(new[] { 2f, 3f, 5f, 6f, 10f, 15f }, SpeedOptions.Parse(SpeedOptions.DefaultSpeeds));
        }

        [Fact]
        public void Choose_ReplacesTheGamesSpeedsDroppingOnesNotChosen()
        {
            float[] values = { 1.5f, 2f, 3f };
            string[] labels = { "1.5x", "2x", "3x" };

            var (chosenValues, chosenLabels) = SpeedOptions.Choose(values, labels, new[] { 2f, 3f, 5f, 6f }, v => "new " + v);

            // 2x and 3x keep the game's labels; only 5x and 6x are made
            Assert.Equal(new[] { 2f, 3f, 5f, 6f }, chosenValues);
            Assert.Equal(new[] { "2x", "3x", "new 5", "new 6" }, chosenLabels);
        }

        [Fact]
        public void Choose_KeepsTheGamesOwnLabelForASpeedItAlreadyHas()
        {
            float[] values = { 2f, 3f };
            string[] labels = { "Double", "Triple" };

            var (_, chosenLabels) = SpeedOptions.Choose(values, labels, new[] { 2.5f, 3f }, v => "new");

            Assert.Equal(new[] { "new", "Triple" }, chosenLabels);
        }

        [Fact]
        public void Choose_IsUnchangedWhenRunTwice()
        {
            // The options menu is opened many times; choosing again must give the same list
            float[] values = { 1.5f, 2f, 3f };
            string[] labels = { "1.5x", "2x", "3x" };
            float[] chosen = { 2f, 5f };
            var once = SpeedOptions.Choose(values, labels, chosen, v => v + "x");

            var twice = SpeedOptions.Choose(once.Values, once.Labels, chosen, v => "regenerated");

            Assert.Equal(once.Values, twice.Values);
            Assert.Equal(once.Labels, twice.Labels);
        }

        [Fact]
        public void Choose_WithNothingChosenKeepsTheGamesSpeeds()
        {
            float[] values = { 1.5f, 2f, 3f };
            string[] labels = { "1.5x", "2x", "3x" };

            var (chosenValues, chosenLabels) = SpeedOptions.Choose(values, labels, new float[0], v => "new");

            Assert.Equal(values, chosenValues);
            Assert.Equal(labels, chosenLabels);
        }

        [Fact]
        public void Choose_RejectsMismatchedLists()
        {
            Assert.Throws<System.ArgumentException>(() =>
                SpeedOptions.Choose(new[] { 2f, 3f }, new[] { "2x" }, new[] { 5f }, v => "x"));
        }

        [Theory]
        [InlineData(1.5f, 2f)]   // the game's 1.5x, no longer offered
        [InlineData(4f, 3f)]     // halfway between 3x and 5x: the slower one
        [InlineData(4.5f, 5f)]
        [InlineData(10f, 6f)]
        [InlineData(3f, 3f)]
        public void Nearest_PicksTheClosestOption(float saved, float expected)
        {
            Assert.Equal(expected, SpeedOptions.Nearest(new[] { 2f, 3f, 5f, 6f }, saved));
        }

        // Every expected label differs from the fallback ("<n>x"), so these only pass if the number really was swapped.
        [Theory]
        [InlineData("3×", 3f, 5f, "5×")]
        [InlineData("x3", 3f, 6f, "x6")]
        [InlineData("3x Speed", 3f, 5f, "5x Speed")]
        [InlineData("1.5 x", 1.5f, 6f, "6 x")]
        public void Label_CopiesTheGamesStyle(string template, float templateValue, float value, string expected)
        {
            Assert.Equal(expected, SpeedOptions.Label(template, templateValue, value));
        }

        private static readonly float[] AllSpeeds = { 2f, 3f, 5f, 6f };

        [Fact]
        public void NextInCycle_GoesThroughEverySpeedThenBackToNormal()
        {
            bool spedUp = false;
            float current = 3f;   // the last speed chosen in the menu, kept while speedup is off
            var seen = new System.Collections.Generic.List<float>();

            for (int press = 0; press < 5; press++)
            {
                float next = SpeedOptions.NextInCycle(AllSpeeds, spedUp, current);
                seen.Add(next);
                spedUp = next != SpeedOptions.NormalSpeed;
                if (spedUp)
                {
                    current = next;
                }
            }

            Assert.Equal(new[] { 2f, 3f, 5f, 6f, 1f }, seen);
        }

        [Fact]
        public void NextInCycle_GoesThroughEveryDefaultSpeedThenBackToNormal()
        {
            // The default list, which is what the menu and the speedup key offer out of the box
            var speeds = SpeedOptions.Parse(SpeedOptions.DefaultSpeeds);
            bool spedUp = false;
            float current = speeds[speeds.Count - 1];
            var seen = new System.Collections.Generic.List<float>();

            for (int press = 0; press < speeds.Count + 1; press++)
            {
                float next = SpeedOptions.NextInCycle(speeds, spedUp, current);
                seen.Add(next);
                spedUp = next != SpeedOptions.NormalSpeed;
                if (spedUp)
                {
                    current = next;
                }
            }

            Assert.Equal(new[] { 2f, 3f, 5f, 6f, 10f, 15f, 1f }, seen);
        }

        [Fact]
        public void NextInCycle_StartsAtTheSlowestSpeedFromNormal()
        {
            Assert.Equal(2f, SpeedOptions.NextInCycle(AllSpeeds, spedUp: false, currentSpeed: 6f));
        }

        [Fact]
        public void NextInCycle_StartsAtTheSlowestSpeedFromNormal_WithTheDefaultSpeeds()
        {
            Assert.Equal(2f, SpeedOptions.NextInCycle(SpeedOptions.Parse(SpeedOptions.DefaultSpeeds), spedUp: false, currentSpeed: 15f));
        }

        [Fact]
        public void NextInCycle_MovesOnFromASpeedThatIsNotInTheList()
        {
            // e.g. a speed saved before the list changed
            Assert.Equal(5f, SpeedOptions.NextInCycle(AllSpeeds, spedUp: true, currentSpeed: 4f));
        }

        [Fact]
        public void NextInCycle_WithTheGamesOwnSpeeds()
        {
            // Used when the Speeds setting is empty or unusable
            Assert.Equal(1.5f, SpeedOptions.NextInCycle(SpeedOptions.GameSpeeds, spedUp: false, currentSpeed: 3f));
            Assert.Equal(2f, SpeedOptions.NextInCycle(SpeedOptions.GameSpeeds, spedUp: true, currentSpeed: 1.5f));
            Assert.Equal(1f, SpeedOptions.NextInCycle(SpeedOptions.GameSpeeds, spedUp: true, currentSpeed: 3f));
        }

        [Fact]
        public void NextInCycle_WithOneSpeedIsAPlainOnOffToggle()
        {
            float[] one = { 3f };

            Assert.Equal(3f, SpeedOptions.NextInCycle(one, spedUp: false, currentSpeed: 3f));
            Assert.Equal(1f, SpeedOptions.NextInCycle(one, spedUp: true, currentSpeed: 3f));
        }

        [Fact]
        public void NextInCycle_FromAboveTheFastestTurnsSpeedupOff()
        {
            Assert.Equal(1f, SpeedOptions.NextInCycle(AllSpeeds, spedUp: true, currentSpeed: 10f));
        }

        [Fact]
        public void NextInCycle_WithNoSpeedsStaysAtNormal()
        {
            Assert.Equal(1f, SpeedOptions.NextInCycle(new float[0], spedUp: false, currentSpeed: 2f));
        }

        [Fact]
        public void Label_DoesNotReplacePartOfALargerNumber()
        {
            // "3" appears inside "13" and "3.5" but neither is the label's own number, so fall back
            Assert.Equal("5x", SpeedOptions.Label("13 or 3.5", 3f, 5f));
        }

        [Fact]
        public void Label_SwapsTheWholeNumberNextToALargerOne()
        {
            Assert.Equal("13 or 5x", SpeedOptions.Label("13 or 3x", 3f, 5f));
        }

        [Theory]
        [InlineData("Fast", 3f, 5f)]
        [InlineData("", 3f, 5f)]
        [InlineData(null, 3f, 5f)]
        public void Label_FallsBackWhenTheTemplateHasNoNumber(string template, float templateValue, float value)
        {
            Assert.Equal("5x", SpeedOptions.Label(template, templateValue, value));
        }
    }
}
