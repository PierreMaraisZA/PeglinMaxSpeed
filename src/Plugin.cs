using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using PeglinMaxSpeed.Core;
using UnityEngine;

namespace PeglinMaxSpeed
{
    [BepInPlugin(Guid, Name, Version)]
    public class Plugin : BaseUnityPlugin
    {
        // BepInEx names the config file after the GUID, so this gives BepInEx/config/PeglinMaxSpeed.cfg.
        public const string Guid = "PeglinMaxSpeed";
        public const string Name = "PeglinMaxSpeed";
        public const string Version = "1.2.0";

        /// <summary>The Peglin version this mod was built and tested against (Unity's Application.version).</summary>
        public const string SupportedGameVersion = "2.0.12";

        internal static ManualLogSource Log;

        internal static ConfigEntry<bool> FixPhysics;
        internal static ConfigEntry<string> SpeedsSetting;
        internal static ConfigEntry<bool> HideSpeedWarning;
        internal static ConfigEntry<bool> CycleSpeeds;
        internal static ConfigEntry<bool> RememberSpeedup;
        internal static ConfigEntry<bool> EnableLogging;

        /// <summary>The parsed Speeds setting, sorted. Empty means the game's own speeds.</summary>
        internal static List<float> Speeds = new List<float>();

        /// <summary>
        /// Warns (always, regardless of EnableLogging) when Peglin isn't the version this mod was built for. The mod
        /// patches the game's own code, so a game update that renames or changes it can make features quietly stop
        /// working; this makes that visible in the log instead of failing silently.
        /// </summary>
        private void CheckGameVersion()
        {
            string gameVersion = Application.version;
            if (gameVersion == SupportedGameVersion)
            {
                return;
            }
            Log.LogWarning($"{Name} {Version} was built for Peglin v{SupportedGameVersion}, but this is Peglin v{gameVersion}. " +
                "The fixes and extra speeds may not work correctly until the mod is updated for this game version.");
        }

        private void Awake()
        {
            Log = Logger;
            CheckGameVersion();

            FixPhysics = Config.Bind("General", "FixPhysics", true,
                "Fix the collision bugs the game warns about when sped up to 3x or faster. Has no visible effect at 1x.");
            SpeedsSetting = Config.Bind("General", "Speeds", SpeedOptions.DefaultSpeeds,
                $"Comma-separated speeds offered in Options > Speedup Amount and by the speedup key, in place of the game's own (1.5, 2, 3). " +
                $"1x (speedup off) is always available. Up to {SpeedOptions.Format(SpeedOptions.MaxSpeed)}x. " +
                "A speed runs at full speed only while your framerate allows it (about 0.1 x fps: 60 fps reaches 6x, 100 fps 10x, 150 fps 15x); " +
                "above that the game plays at the speed your framerate allows and logs it. Leave empty to keep the game's own speeds.");
            HideSpeedWarning = Config.Bind("General", "HideSpeedWarning", true,
                "Replace the game's \"3x speed may cause bugs with physics collisions\" warning, which the fix makes untrue, " +
                "with the line explaining that speed is limited by the framerate. Only while FixPhysics is on.");
            CycleSpeeds = Config.Bind("General", "CycleSpeeds", true,
                "Each press of the speedup key (or the speed button) moves to the next speed: 1x, then every speed in the options menu, " +
                "then back to 1x. Only when Speedup Controls is set to toggle; when it's set to hold, the key works as normal.");
            RememberSpeedup = Config.Bind("General", "RememberSpeedup", true,
                "Start each run (new or continued) sped up if you were sped up when you left, even after restarting the game. " +
                "Peglin means to do this but always starts at 1x.");
            EnableLogging = Config.Bind("General", "EnableLogging", true,
                "Write details (speed options, saved speed changes) to BepInEx/LogOutput.log. Warnings and errors are always logged.");

            var (chosen, cycle, unusable) = SpeedOptions.Resolve(SpeedsSetting.Value);
            Speeds = chosen;
            SpeedCycle.Speeds = cycle;
            if (unusable)
            {
                Log.LogWarning($"Speeds \"{SpeedsSetting.Value}\" has no usable speeds (each must be above 1 and at most " +
                    $"{SpeedOptions.Format(SpeedOptions.MaxSpeed)}); using the game's own speeds.");
            }

            var (applied, notApplied) = ApplyPatches();
            ModLog.Info($"Physics step {Time.fixedDeltaTime}s, max frame time {Time.maximumDeltaTime}s.");
            // On the plugin's own object, which BepInEx keeps across scenes. It only reports speeds the framerate can't
            // reach; the gameplay itself is untouched.
            gameObject.AddComponent<SpeedCeilingWatch>();
            Log.LogInfo(notApplied == 0
                ? $"{Name} {Version} loaded ({applied} patches applied)."
                : $"{Name} {Version} loaded, but {notApplied} of {applied + notApplied} patches weren't applied; see the warnings above.");
        }

        /// <summary>
        /// Applies each patch class on its own. Harmony's PatchAll stops at the first patch that fails, which after a
        /// game update could silently switch off unrelated fixes; this way a failure only turns off that one patch.
        /// A patch whose Prepare() returns false (something it needs is missing, already warned about) is skipped.
        /// </summary>
        private (int Applied, int NotApplied) ApplyPatches()
        {
            var harmony = new Harmony(Guid);
            int applied = 0;
            int notApplied = 0;
            foreach (System.Type type in AccessTools.GetTypesFromAssembly(typeof(Plugin).Assembly))
            {
                if (!type.IsDefined(typeof(HarmonyAttribute), true))
                {
                    continue;
                }
                try
                {
                    if (harmony.CreateClassProcessor(type).Patch().Count > 0)
                    {
                        applied++;
                    }
                    else
                    {
                        notApplied++;
                        Log.LogWarning($"Skipped {type.Name}, so that part of the mod is off.");
                    }
                }
                catch (System.Exception e)
                {
                    notApplied++;
                    Log.LogWarning($"Couldn't apply {type.Name}, so that part of the mod is off: {e.GetBaseException().Message}");
                }
            }
            return (applied, notApplied);
        }
    }
}
