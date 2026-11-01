namespace PeglinMaxSpeed.Core
{
    /// <summary>Whether a run starts sped up. Pure C# (no Unity/BepInEx) so it can be unit tested.</summary>
    public static class RunStart
    {
        /// <summary>
        /// True when a run that's starting should be sped up: the RememberSpeedup setting is on, the scene is the one
        /// that starts a run, the game hasn't already sped up (its demo mode does), and the player left sped up.
        /// </summary>
        public static bool ShouldRestoreSpeedup(bool rememberSetting, bool isRunStartScene, bool alreadySpedUp, bool leftSpedUp)
        {
            return rememberSetting && isRunStartScene && !alreadySpedUp && leftSpedUp;
        }
    }
}
