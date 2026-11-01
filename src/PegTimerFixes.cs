using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Battle.PegBehaviour;
using DG.Tweening;
using HarmonyLib;
using PeglinSpeedFix.Core;
using UnityEngine;

namespace PeglinSpeedFix
{
    // Timed peg behaviours that change what an orb can hit. The game times them in frames (Update, WaitForSeconds,
    // "wait a frame"), so at 6x each can land up to five physics steps late, and the orb's path changes with speed.
    // These patches time them in physics steps instead, so they happen on the same step at every speed.

    /// <summary>Waits measured in physics steps, used in place of the game's frame-based waits.</summary>
    internal static class PhysicsSteps
    {
        /// <summary>
        /// Replaces "new WaitForSeconds(seconds)" with a wait of a fixed number of physics steps, so it ends on the same
        /// step at every speed. Peglin runs its physics step from a script's FixedUpdate (PredictionManager), so a wait
        /// started inside a collision gets its first step back straight away and ends one step early (0.24s for 0.25s).
        /// The game's own wait at 1x ends somewhere in that same range, so this matches it.
        /// </summary>
        public static object WaitSeconds(float seconds)
        {
            if (!Plugin.FixPhysics.Value)
            {
                return new WaitForSeconds(seconds);
            }
            return WaitSteps(PhysicsTiming.StepsFor(seconds, Time.fixedDeltaTime));
        }

        private static IEnumerator WaitSteps(int steps)
        {
            for (int i = 0; i < steps; i++)
            {
                yield return new WaitForFixedUpdate();
            }
        }

        /// <summary>
        /// Replaces "yield return null" (wait one frame): resumes after the next physics step. While paused no physics
        /// steps run, so it waits a frame like the game would.
        /// </summary>
        public static object NextStep()
        {
            return Plugin.FixPhysics.Value && Time.timeScale > 0f ? new WaitForFixedUpdate() : null;
        }
    }

    /// <summary>Calls a game method on every physics step, for logic the game only runs in Update.</summary>
    internal class FixedStepRunner : MonoBehaviour
    {
        private Component _owner;
        private Action _step;

        internal static void Attach(Component owner, Action step)
        {
            if (owner.GetComponents<FixedStepRunner>().Any(runner => runner._owner == owner))
            {
                return;
            }
            FixedStepRunner added = owner.gameObject.AddComponent<FixedStepRunner>();
            added._owner = owner;
            added._step = step;
        }

        private void FixedUpdate()
        {
            if (Plugin.FixPhysics.Value && _owner != null && ((Behaviour)_owner).enabled)
            {
                _step();
            }
        }
    }

    /// <summary>Swaps the game's frame-based waits inside its coroutines for the physics-step versions.</summary>
    internal static class WaitTranspiler
    {
        private static readonly ConstructorInfo WaitForSecondsCtor = AccessTools.Constructor(typeof(WaitForSeconds), new[] { typeof(float) });

        internal static IEnumerable<CodeInstruction> ReplaceWaitForSeconds(IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            int replaced = 0;
            foreach (CodeInstruction instruction in instructions)
            {
                if (instruction.Is(OpCodes.Newobj, WaitForSecondsCtor))
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = AccessTools.Method(typeof(PhysicsSteps), nameof(PhysicsSteps.WaitSeconds));
                    replaced++;
                }
                yield return instruction;
            }
            if (replaced == 0)
            {
                Plugin.Log.LogWarning($"No timed wait found in {original.DeclaringType?.Name}; that fix isn't applied on this game version.");
            }
        }

        /// <summary>Replaces the first "yield return null" in a coroutine.</summary>
        internal static IEnumerable<CodeInstruction> ReplaceFirstFrameWait(IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            List<CodeInstruction> code = instructions.ToList();
            for (int i = 0; i < code.Count - 1; i++)
            {
                if (code[i].opcode == OpCodes.Ldnull && code[i + 1].opcode == OpCodes.Stfld
                    && code[i + 1].operand is FieldInfo field && field.Name.Contains("current"))
                {
                    code[i] = new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(PhysicsSteps), nameof(PhysicsSteps.NextStep)))
                        .MoveLabelsFrom(code[i]);
                    return code;
                }
            }
            Plugin.Log.LogWarning($"No frame wait found in {original.DeclaringType?.Name}; that fix isn't applied on this game version.");
            return code;
        }
    }

    /// <summary>
    /// Long pegs vanish 0.5s after being hit, timed in LongPeg.Update. When sped up they stayed solid for several
    /// extra physics steps and orbs could bounce off them again. Run that timer on the physics step instead; inside
    /// FixedUpdate, the Time.deltaTime it adds up is the physics step length.
    /// </summary>
    [HarmonyPatch(typeof(LongPeg), "OnEnable")]
    internal static class LongPegTimerPatch
    {
        private static readonly Action<LongPeg> GameUpdate = GameAccess.Method<LongPeg>("Update");

        /// <summary>Long pegs whose timer runs on the physics step. Only these skip the game's per-frame timer.</summary>
        internal static readonly HashSet<LongPeg> OnPhysicsStep = new HashSet<LongPeg>();

        internal static bool Stepping;

        private static bool Prepare() => GameUpdate != null;

        private static void Postfix(LongPeg __instance)
        {
            // Pegs are destroyed between battles; drop them (Unity reports a destroyed object as null).
            OnPhysicsStep.RemoveWhere(peg => peg == null);
            OnPhysicsStep.Add(__instance);
            FixedStepRunner.Attach(__instance, () =>
            {
                Stepping = true;
                try
                {
                    GameUpdate(__instance);
                }
                finally
                {
                    Stepping = false;
                }
            });
        }
    }

    [HarmonyPatch(typeof(LongPeg), "Update")]
    internal static class LongPegSkipFrameTimerPatch
    {
        // LongPeg.Update only runs the vanish timer, so skip it per frame and let the physics step run it. Pegs the
        // patch above hasn't taken over (e.g. it failed to load) keep the game's own timer, so they still vanish.
        private static bool Prefix(LongPeg __instance) =>
            !Plugin.FixPhysics.Value || LongPegTimerPatch.Stepping || !LongPegTimerPatch.OnPhysicsStep.Contains(__instance);
    }

    /// <summary>Slime-only pegs turn their colliders back on 0.25s after popping; count that in physics steps.</summary>
    [HarmonyPatch]
    internal static class SlimeOnlyPegColliderWaitPatch
    {
        private static MethodBase TargetMethod() => AccessTools.EnumeratorMoveNext(AccessTools.Method(typeof(SlimeOnlyPeg), "WaitAndEnablePoppedColliders"));

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original) =>
            WaitTranspiler.ReplaceWaitForSeconds(instructions, original);
    }

    /// <summary>
    /// Flickering pegs fade in and out on a timer (a DOTween sequence) and become solid once mostly visible, checked
    /// in Update. Run the fade on physics steps (DOTween's Fixed update type) and check it every step, so pegs turn
    /// solid on the same step at every speed.
    /// </summary>
    [HarmonyPatch(typeof(FlickeringPeg), nameof(FlickeringPeg.StartFlickerSequence))]
    internal static class FlickeringPegFadePatch
    {
        private static readonly Action<FlickeringPeg> GameUpdate = GameAccess.Method<FlickeringPeg>("Update");

        private static bool Prepare() => GameUpdate != null;

        private static void Postfix(FlickeringPeg __instance, Sequence ____fadeSeq)
        {
            if (!Plugin.FixPhysics.Value)
            {
                return;
            }
            ____fadeSeq?.SetUpdate(UpdateType.Fixed);
            // Repeating the game's per-frame check is harmless: it only sets the layer from the current fade.
            FixedStepRunner.Attach(__instance, () => GameUpdate(__instance));
        }
    }

    /// <summary>Flickering pegs wait a random delay before they start flickering; count it in physics steps.</summary>
    [HarmonyPatch]
    internal static class FlickeringPegStartDelayPatch
    {
        private static MethodBase TargetMethod() => AccessTools.EnumeratorMoveNext(AccessTools.Method(typeof(FlickeringPeg), "DelayStartSeq"));

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original) =>
            WaitTranspiler.ReplaceWaitForSeconds(instructions, original);
    }

    /// <summary>
    /// A new bomb waits one frame before finishing its setup, including relic effects like rigged or one-hit bombs.
    /// When a peg turns into a bomb mid-shot, that frame was several physics steps when sped up. Wait one step instead.
    /// </summary>
    [HarmonyPatch]
    internal static class BombSetupWaitPatch
    {
        private static MethodBase TargetMethod() => AccessTools.EnumeratorMoveNext(AccessTools.Method(typeof(Bomb), "Start"));

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original) =>
            WaitTranspiler.ReplaceFirstFrameWait(instructions, original);
    }
}
