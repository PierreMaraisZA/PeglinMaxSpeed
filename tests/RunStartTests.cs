using PeglinMaxSpeed.Core;
using Xunit;

namespace PeglinMaxSpeed.Tests
{
    public class RunStartTests
    {
        [Fact]
        public void ShouldRestoreSpeedup_WhenThePlayerLeftSpedUp()
        {
            Assert.True(RunStart.ShouldRestoreSpeedup(rememberSetting: true, isRunStartScene: true, alreadySpedUp: false, leftSpedUp: true));
        }

        [Theory]
        [InlineData(false, true, false, true)]  // RememberSpeedup is off
        [InlineData(true, false, false, true)]  // any other scene, e.g. the main menu
        [InlineData(true, true, true, true)]    // the game already sped up (its demo mode)
        [InlineData(true, true, false, false)]  // the player left at 1x
        public void ShouldRestoreSpeedup_NotOtherwise(bool remember, bool runStartScene, bool alreadySpedUp, bool leftSpedUp)
        {
            Assert.False(RunStart.ShouldRestoreSpeedup(remember, runStartScene, alreadySpedUp, leftSpedUp));
        }
    }
}
