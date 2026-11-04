using System.Linq;
using HarmonyLib;
using I2.Loc;
using PeglinMaxSpeed.Core;
using PeglinUI.SettingsMenu;
using PeglinUI.SettingsMenu.Options;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PeglinMaxSpeed
{
    /// <summary>
    /// Sets the "Speedup Amount" option in the options menu to the configured speeds. Runs before the menu shows the
    /// current speed, so a saved speed from the list is found and displayed. The game saves and applies the chosen
    /// speed itself.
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
    /// A saved speed that isn't one of the options (the game's 1.5x with the default speeds, or a speed dropped from
    /// the Speeds setting) can't be shown in the menu. Switch to the closest option when the game loads its settings.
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
            ModLog.Info($"Saved speed {SpeedOptions.Format(saved)}x isn't an option; using {SpeedOptions.Format(snapped.Value)}x. " +
                "The game saves that as the new Speedup Amount.");
        }
    }

    /// <summary>
    /// Puts "Speedup Controls" directly below the speed row, under the explainer line, so the toggle/hold setting sits
    /// with the speed it belongs to. The rows are the game's own; only their order in the list changes. The rows use
    /// Unity's vertical navigation, which follows the list order, so nothing else has to be rewired.
    /// </summary>
    internal static class SpeedOptionsLayout
    {
        internal static void MoveControlsBelowAmount(OptionsMenu menu)
        {
            CarouselOptionsFloat amount = menu.SpeedupAmountOption;
            CarouselOptionsBoolean controls = menu.SpeedupControlsOption;
            if (amount == null || controls == null)
            {
                Plugin.Log.LogWarning("Options menu has no Speedup Amount or Speedup Controls option; their order is unchanged.");
                return;
            }

            Transform parent = CommonParent(amount.transform, controls.transform);
            Transform amountRow = parent != null ? ChildOf(parent, amount.transform) : null;
            Transform controlsRow = parent != null ? ChildOf(parent, controls.transform) : null;
            if (amountRow == null || controlsRow == null || amountRow == controlsRow)
            {
                Plugin.Log.LogWarning("The speedup options aren't in the same list as expected; their order is unchanged.");
                return;
            }
            // Only move whole rows. If these are groups of rows instead (the two settings in different sections), moving
            // them would rearrange far more of the menu than intended.
            if (amountRow.GetComponent<Selectable>() == null || controlsRow.GetComponent<Selectable>() == null)
            {
                Plugin.Log.LogWarning("Speedup Amount and Speedup Controls aren't single rows in one list; their order is unchanged.");
                return;
            }

            // The game's option order is Amount, the explainer line (its old 3x warning), then Speedup Controls further
            // down. The controls row belongs after the explainer, so the line stays directly under the speed.
            int amountIndex = amountRow.GetSiblingIndex();
            bool explanationFollows = IsDirectlyAfter(parent, menu.SpeedupWarning, amountIndex);
            int target = amountIndex + (explanationFollows ? 2 : 1);
            // Removing the row from above the target shifts everything above it down by one.
            if (controlsRow.GetSiblingIndex() < amountIndex)
            {
                target--;
            }

            if (controlsRow.GetSiblingIndex() != target)
            {
                controlsRow.SetSiblingIndex(target);
                ModLog.Info("Speedup Controls moved below Speedup Amount.");
            }
        }

        private static bool IsDirectlyAfter(Transform parent, GameObject row, int index)
        {
            return row != null && row.transform.parent == parent && row.transform.GetSiblingIndex() == index + 1;
        }

        /// <summary>The lowest object that contains both, so the two rows can be compared in one list.</summary>
        private static Transform CommonParent(Transform a, Transform b)
        {
            var ancestors = new System.Collections.Generic.HashSet<Transform>();
            for (Transform t = a; t != null; t = t.parent)
            {
                ancestors.Add(t);
            }
            for (Transform t = b; t != null; t = t.parent)
            {
                if (ancestors.Contains(t))
                {
                    return t;
                }
            }
            return null;
        }

        /// <summary>The child of <paramref name="parent"/> that <paramref name="child"/> sits under, or null.</summary>
        private static Transform ChildOf(Transform parent, Transform child)
        {
            Transform current = child;
            while (current != null && current.parent != parent)
            {
                current = current.parent;
            }
            return current != null && current.parent == parent ? current : null;
        }
    }

    /// <summary>
    /// The game's "3x speed may cause bugs with physics collisions" warning sits directly under the Speedup Amount row.
    /// With the physics fix on that warning is no longer true, so the same line is reused to explain what really limits
    /// a speed, in the game's own styling and place in the list.
    /// </summary>
    internal static class SpeedWarning
    {
        internal static void Show(OptionsMenu menu)
        {
            GameObject line = menu.SpeedupWarning;
            if (line == null)
            {
                return;
            }
            if (!Plugin.FixPhysics.Value || !Plugin.HideSpeedWarning.Value)
            {
                // The fix is off, so the game's own warning applies: leave it exactly as the game set it up.
                return;
            }

            TMP_Text text = line.GetComponentInChildren<TMP_Text>(true);
            if (text == null)
            {
                Plugin.Log.LogWarning("The speedup warning has no text to reuse; it was hidden instead.");
                line.SetActive(false);
                return;
            }

            // The translation lives on the text or above it; either way the translated warning would come back.
            Localize localize = text.GetComponentInParent<Localize>();
            if (localize != null)
            {
                localize.enabled = false;
            }
            text.text = SpeedHint.Line;
            // Longer than the game's own warning, so let it run onto as many lines as it needs.
            text.enableWordWrapping = true;
            if (!line.activeSelf)
            {
                line.SetActive(true);
            }
        }
    }

    [HarmonyPatch(typeof(OptionsMenu), "OnEnable")]
    internal static class ShowSpeedHintOnOpenPatch
    {
        private static void Postfix(OptionsMenu __instance)
        {
            SpeedWarning.Show(__instance);
            // Kept out of the speed-list patch, so an unexpected carousel layout can't stop the rows being ordered.
            SpeedOptionsLayout.MoveControlsBelowAmount(__instance);
        }
    }

    [HarmonyPatch(typeof(OptionsMenu), nameof(OptionsMenu.ApplySpeedupAmount))]
    internal static class ShowSpeedHintOnChangePatch
    {
        private static void Postfix(OptionsMenu __instance) => SpeedWarning.Show(__instance);
    }
}
