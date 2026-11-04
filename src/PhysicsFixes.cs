using System.Collections;
using HarmonyLib;
using UnityEngine;

namespace PeglinMaxSpeed
{
    // Why the game warns about collision bugs at 3x speed:
    //
    // Speeding up only raises Time.timeScale. Unity keeps the physics step the same length in game time, so at 3x it
    // runs about three physics steps for every frame drawn (six at 6x). The physics itself is unchanged, but a few of
    // Peglin's collision rules run once per frame (in Update or at the end of a frame) instead of once per physics
    // step. At 1x that's about the same thing; when sped up, those rules fall several physics steps behind the ball.
    // Each patch below moves one of them onto the physics step. At 1x they match the game's own code to within one
    // physics step. PegTimerFixes.cs does the same for the timed peg behaviours.

    /// <summary>
    /// The game caps orb speed at 50 in PachinkoBall.Update. When sped up, the orb can go several physics steps over
    /// the cap between frames, which is when fast orbs clip through pegs and walls. Apply the same cap every step.
    /// </summary>
    [HarmonyPatch(typeof(PachinkoBall), "FixedUpdate")]
    internal static class CapOrbSpeedEachStep
    {
        // Same value as the game's own cap in PachinkoBall.Update.
        private const float MaxOrbSpeed = 50f;

        private static void Postfix(PachinkoBall __instance, Rigidbody2D ____rigid)
        {
            // Leave the aiming prediction's dummy orb alone: it runs its own simulation.
            if (!Plugin.FixPhysics.Value || __instance.IsDummy || ____rigid == null
                || __instance.CurrentState != PachinkoBall.FireballState.FIRING)
            {
                return;
            }
            if (____rigid.velocity.magnitude > MaxOrbSpeed)
            {
                ____rigid.velocity = ____rigid.velocity.normalized * MaxOrbSpeed;
            }
        }
    }

    /// <summary>
    /// Ghost-style orbs switch between passing through pegs and bouncing off them as they go up and down. The game
    /// checks this every frame, but its aiming prediction checks it every physics step. When sped up, the orb switched
    /// several steps late: it passed through pegs it should hit (or the reverse) and didn't follow the predicted path.
    /// Adding a per-step check alongside the game's per-frame one fixes that; repeating the check is harmless.
    /// </summary>
    [HarmonyPatch(typeof(GhostOrbPachinko), "OnEnable")]
    internal static class GhostOrbStepPatch
    {
        private static bool Prepare() => GhostOrbStepper.IsDummy != null;

        private static void Postfix(GhostOrbPachinko __instance)
        {
            if (__instance.GetComponent<GhostOrbStepper>() == null)
            {
                __instance.gameObject.AddComponent<GhostOrbStepper>();
            }
        }
    }

    internal class GhostOrbStepper : MonoBehaviour
    {
        internal static readonly AccessTools.FieldRef<GhostOrbPachinko, bool> IsDummy = GameAccess.Field<GhostOrbPachinko, bool>("_isDummy");

        private GhostOrbPachinko _ghostOrb;
        private PachinkoBall _orb;

        private void Awake()
        {
            _ghostOrb = GetComponent<GhostOrbPachinko>();
            _orb = GetComponent<PachinkoBall>();
        }

        private void FixedUpdate()
        {
            if (!Plugin.FixPhysics.Value || _ghostOrb == null || !_ghostOrb.enabled)
            {
                return;
            }
            // Skip the aiming prediction's test orb: the prediction updates it itself. The game only marks that orb
            // through PachinkoBall.IsDummy, not the ghost component's own flag, so check both.
            bool isDummy = IsDummy(_ghostOrb) || (_orb != null && _orb.IsDummy);
            if (!isDummy)
            {
                _ghostOrb.DoUpdate(Physics2D.defaultPhysicsScene);
            }
        }
    }

    /// <summary>
    /// Dull pegs ignore an orb that just hit them, using the orb's "last peg hit". The game records it at the end of
    /// the frame, so when sped up an orb could bounce between pegs for several physics steps with it out of date.
    /// Record it after the physics step instead.
    /// </summary>
    [HarmonyPatch(typeof(PachinkoBall), "WaitAndTrackLastPegHit")]
    internal static class TrackLastPegHitEachStep
    {
        private static bool Prefix(PachinkoBall __instance, GameObject hitPeg, ref IEnumerator __result)
        {
            if (!Plugin.FixPhysics.Value)
            {
                return true;
            }
            __result = TrackAfterPhysicsStep(__instance, hitPeg);
            return false;
        }

        private static IEnumerator TrackAfterPhysicsStep(PachinkoBall orb, GameObject hitPeg)
        {
            yield return new WaitForFixedUpdate();
            orb.lastHitPeg = hitPeg;
        }
    }
}
