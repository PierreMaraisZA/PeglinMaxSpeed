using HarmonyLib;
using PeglinMaxSpeed.Core;
using PeglinUI;
using Rewired;
using UnityEngine;

namespace PeglinMaxSpeed
{
    /// <summary>
    /// Makes the speedup key (and the speed button on screen) step through every speed instead of switching between
    /// normal speed and the one chosen in the options menu: 1x, then every speed offered, then back to 1x.
    /// Only in the game's "toggle" speedup mode; in "hold" mode the key still works as the game intends.
    /// </summary>
    internal static class SpeedCycle
    {
        // The game's Rewired action for the speedup key, as read in TimescaleManager.Update.
        internal const int SpeedupAction = 24;

        /// <summary>Every speedup option in menu order, set from the config when the mod loads.</summary>
        internal static float[] Speeds = SpeedOptions.GameSpeeds;

        // The game's PlayerPrefs key for the Speedup Amount setting (SettingsManager.KEY_SPEEDUP_LEVEL).
        private const string SpeedupLevelKey = "SpeedupLevel";

        // The last applied speed, which Options > Cancel restores (SettingsManager.RevertSettings).
        private static readonly AccessTools.FieldRef<SettingsManager, float> LastSpeedupLevel =
            GameAccess.Field<SettingsManager, float>("_lastSpeedupLevel");

        internal static bool Active => Plugin.CycleSpeeds.Value && SettingsManager.Instance != null && SettingsManager.Instance.SpeedupToggle;

        internal static void Step(TimescaleManager manager)
        {
            SettingsManager settings = SettingsManager.Instance;
            float next = SpeedOptions.NextInCycle(Speeds, manager.isSpedUp, settings.SpeedupLevel);
            if (next == SpeedOptions.NormalSpeed)
            {
                Time.timeScale = SpeedOptions.NormalSpeed;
                manager.isSpedUp = false;
                return;
            }
            // SpeedupLevel is what the game uses for speedup everywhere (pause, slow-motion attacks, the next run), so
            // the chosen speed stays in effect. Save it like picking it in Options > Speedup Amount and applying:
            // otherwise Options > Cancel would put back the old speed while the game stays sped up, and a restart
            // would forget it. The settings event updates the "x3" label next to the speed button.
            settings.SpeedupLevel = next;
            if (LastSpeedupLevel != null)
            {
                LastSpeedupLevel(settings) = next;
            }
            PlayerPrefs.SetFloat(SpeedupLevelKey, next);
            PlayerPrefs.Save();
            SettingsManager.OnSettingsChangedEvent?.Invoke();
            Time.timeScale = next;
            manager.isSpedUp = true;
        }
    }

    /// <summary>In toggle mode, TimescaleManager.Update only reacts to a press of the speedup key; cycle instead.</summary>
    [HarmonyPatch(typeof(TimescaleManager), "Update")]
    internal static class CycleOnSpeedupKeyPatch
    {
        private static bool Prefix(TimescaleManager __instance, Player ____player, bool ____speedupToggleBlocked)
        {
            if (!SpeedCycle.Active)
            {
                return true;
            }
            if (!____speedupToggleBlocked && !PauseMenu.Paused && ____player != null && ____player.GetButtonDown(SpeedCycle.SpeedupAction))
            {
                SpeedCycle.Step(__instance);
            }
            return false;
        }
    }

    /// <summary>
    /// Clicking the speed button on screen cycles too. Patch the button itself, not the TimescaleManager.ManualSpeedupToggle
    /// it calls: the Act 4 boss also calls ManualSpeedupToggle to turn speedup off for its phase 2 cutscene and back on
    /// afterwards, and that has to stay a plain on/off toggle.
    /// </summary>
    [HarmonyPatch(typeof(SpeedupIndicator), nameof(SpeedupIndicator.ToggleSpeedup))]
    internal static class CycleOnSpeedButtonPatch
    {
        private static readonly AccessTools.FieldRef<TimescaleManager, bool> ToggleBlocked =
            GameAccess.Field<TimescaleManager, bool>("_speedupToggleBlocked");

        private static bool Prepare() => ToggleBlocked != null;

        private static bool Prefix()
        {
            TimescaleManager manager = TimescaleManager.Instance;
            if (!SpeedCycle.Active || manager == null)
            {
                return true;
            }
            // Same conditions as the game's ManualSpeedupToggle.
            if (!ToggleBlocked(manager) && !PauseMenu.Paused)
            {
                SpeedCycle.Step(manager);
            }
            return false;
        }
    }
}
