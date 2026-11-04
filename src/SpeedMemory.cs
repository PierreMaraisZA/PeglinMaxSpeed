using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PeglinMaxSpeed
{
    // Peglin means to start a run sped up if you were sped up when you left the last one: TimescaleManager keeps
    // _spedUpPrevRun and checks it when the PostMainMenu scene loads (new run or Continue). But loading the main menu
    // sets isSpedUp = false, and that setter also overwrites _spedUpPrevRun, so every run starts at 1x. These patches
    // remember the speedup state the player chose (ignoring the main menu's reset), keep it across game restarts, and
    // apply it when a run starts.

    internal static class SpeedMemory
    {
        // Saved alongside the game's own settings in PlayerPrefs.
        internal const string SpedUpKey = "PeglinMaxSpeed.SpedUp";

        // The game's scene for leaving the main menu into a run (PeglinSceneLoader.POST_MAIN_MENU_SCENE).
        internal const string RunStartScene = "PostMainMenu";

        /// <summary>True while TimescaleManager reacts to a scene load, so its forced reset isn't remembered.</summary>
        internal static bool HandlingSceneLoad;
    }

    [HarmonyPatch(typeof(TimescaleManager), nameof(TimescaleManager.isSpedUp), MethodType.Setter)]
    internal static class RememberSpeedupStatePatch
    {
        private static void Postfix(TimescaleManager __instance, bool value)
        {
            // Only the real manager: the game leaves destroyed duplicates hooked to scene loads (see below).
            // Recorded even while RememberSpeedup is off: otherwise turning it back on would restore a stale state from
            // whenever it was last enabled. Restoring is what the setting switches off, not remembering.
            if (!SpeedMemory.HandlingSceneLoad && __instance == TimescaleManager.Instance)
            {
                PlayerPrefs.SetInt(SpeedMemory.SpedUpKey, value ? 1 : 0);
                // Write it now, like the game's own SaveSettings does, so a crash doesn't lose it.
                PlayerPrefs.Save();
            }
        }
    }

    [HarmonyPatch(typeof(TimescaleManager), "HandleSceneLoaded")]
    internal static class RestoreSpeedupOnRunStartPatch
    {
        private static void Prefix()
        {
            SpeedMemory.HandlingSceneLoad = true;
        }

        private static void Postfix(TimescaleManager __instance, Scene scene)
        {
            // TimescaleManager destroys duplicates of itself, but its OnDisable re-subscribes to scene loads (+= instead
            // of -=), so this can run for leftover duplicates too. Only act for the real one.
            if (__instance != TimescaleManager.Instance || SettingsManager.Instance == null)
            {
                return;
            }
            bool restore = Core.RunStart.ShouldRestoreSpeedup(Plugin.RememberSpeedup.Value, scene.name == SpeedMemory.RunStartScene,
                __instance.isSpedUp, PlayerPrefs.GetInt(SpeedMemory.SpedUpKey, 0) == 1);
            if (!restore)
            {
                return;
            }
            // The same thing the game's own _spedUpPrevRun branch does.
            Time.timeScale = SettingsManager.Instance.SpeedupLevel;
            __instance.isSpedUp = true;
            ModLog.Info($"Starting the run at {Core.SpeedOptions.Format(SettingsManager.Instance.SpeedupLevel)}x, the speed you left at.");
        }

        // Runs even if the game's method throws, so the flag can never stay stuck on.
        private static void Finalizer()
        {
            SpeedMemory.HandlingSceneLoad = false;
        }
    }
}
