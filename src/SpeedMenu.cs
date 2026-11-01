using System.Linq;
using HarmonyLib;
using I2.Loc;
using PeglinMaxSpeed.Core;
using PeglinUI.SettingsMenu;
using PeglinUI.SettingsMenu.Options;

namespace PeglinMaxSpeed
{
    /// <summary>
    /// Sets the "Speedup Amount" option in the options menu to the configured speeds. Runs before the menu shows the
    /// current speed, so a saved 5x or 6x is found and displayed. The game saves and applies the chosen speed itself.
    /// </summary>
    [HarmonyPatch(typeof(OptionsMenu), "OnEnable")]
    internal static class SetSpeedOptionsPatch
    {
        private static void Prefix(OptionsMenu __instance)
        {
            CarouselOptionsFloat carousel = __instance.SpeedupAmountOption;
            if (carousel == null || carousel.FloatValues == null || carousel.textItems == null
                || carousel.FloatValues.Length == 0 || carousel.FloatValues.Length != carousel.textItems.Length)
            {
                Plugin.Log.LogWarning("The speed option in the options menu isn't laid out as expected; its speeds weren't changed.");
                return;
            }

            // New labels copy the style of the game's fastest one, e.g. "3x" gives "5x".
            int last = carousel.FloatValues.Length - 1;
            CarouselTextItem lastItem = carousel.textItems[last];
            string template = lastItem.isTranslatable ? LocalizationManager.GetTranslation(lastItem.item) : lastItem.item;
            float templateValue = carousel.FloatValues[last];

            float[] before = carousel.FloatValues;
            var (values, labels) = SpeedOptions.Choose(carousel.FloatValues, carousel.textItems, Plugin.Speeds,
                speed => new CarouselTextItem { item = SpeedOptions.Label(template, templateValue, speed), isTranslatable = false });
            carousel.FloatValues = values;
            carousel.textItems = labels;

            if (!values.SequenceEqual(before))
            {
                ModLog.Info("Speed options: " + string.Join(", ", values.Select(SpeedOptions.Format)) + ".");
            }
        }
    }

    /// <summary>
    /// A saved speed that isn't one of the options (the game's 1.5x with the default speeds, or 5x after the Speeds
    /// setting is emptied) can't be shown in the menu. Switch to the closest option when the game loads its settings.
    /// The plugin loads before the first scene, so this runs before SettingsManager.Awake.
    /// </summary>
    [HarmonyPatch(typeof(SettingsManager), "Awake")]
    internal static class SnapSavedSpeedPatch
    {
        private static void Postfix(SettingsManager __instance)
        {
            float saved = __instance.SpeedupLevel;
            // SpeedCycle.Speeds is the list actually offered: the chosen speeds, or the game's own when none are.
            float? snapped = SpeedOptions.SnapSaved(SpeedCycle.Speeds, saved);
            if (SettingsManager.Instance != __instance || snapped == null)
            {
                return;
            }
            __instance.SpeedupLevel = snapped.Value;
            ModLog.Info($"Saved speed {SpeedOptions.Format(saved)}x isn't an option; using {SpeedOptions.Format(snapped.Value)}x.");
        }
    }

    /// <summary>
    /// The game warns that 3x and faster can cause collision bugs. With the physics fixes on, hide that warning.
    /// It's shown when the menu opens and again whenever the speed is changed.
    /// </summary>
    internal static class SpeedWarning
    {
        internal static void Hide(OptionsMenu menu)
        {
            if (Plugin.FixPhysics.Value && Plugin.HideSpeedWarning.Value && menu.SpeedupWarning != null)
            {
                menu.SpeedupWarning.SetActive(false);
            }
        }
    }

    [HarmonyPatch(typeof(OptionsMenu), "OnEnable")]
    internal static class HideSpeedWarningOnOpenPatch
    {
        private static void Postfix(OptionsMenu __instance) => SpeedWarning.Hide(__instance);
    }

    [HarmonyPatch(typeof(OptionsMenu), nameof(OptionsMenu.ApplySpeedupAmount))]
    internal static class HideSpeedWarningOnChangePatch
    {
        private static void Postfix(OptionsMenu __instance) => SpeedWarning.Hide(__instance);
    }
}
