// =============================================================================
// FighterView.Loco.cs - locomotion detail (the motion plan's Phase 1.5). Presentation only: the sim's dash, dash-dance,
// walk speed and run turn are unchanged.
//   * Dash: a fighter with its own dash clip ("initialDash") plays it over the dash's frames, from a stand. The clip ends
//     on the run loop's first pose, so the run that follows starts on its frame 0 (SyncCycle) and nothing jumps.
//   * Dash-dance turnaround: a dash started back the other way out of a dash plays "dashTurn" instead (the body still
//     swings round in Update; the clip is the twist and the push-off). It starts on the run's pose, so a dash out of
//     anything already running (a run, a run turn) plays it too, rather than dropping back to the stance first.
//   * Walk speed: a fighter with a slow walk ("walkSlow") blends it with the walk by how fast it's going (the stick's
//     tilt sets that in the sim), both at the same point in their step. The loop advances by a stride between the two,
//     so the feet keep to the floor at any speed.
//   * Run-turn pivot: turning round in a run turn, the body swings about the foot that's planted, not its middle: the
//     model is offset so that foot stays put, and the offset eases back to nothing after the swing. Fighters that float
//     (Darwin) have no planted foot and turn about their middle as before.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class FighterView
    {
        // --- Dash and its turnaround -----------------------------------------------------------------------------------
        float dashLastFr = float.MaxValue; // the dash frame shown last (a lower one: a new dash has begun)
        int dashFacing;                    // the way the last dash went
        bool dashTurned;                   // this dash went back the other way out of a dash

        static bool DashKey(string key) => key == "initialDash" || key == "dashTurn";

        // This dash's own clip, or null (none: the old run start / run cycle).
        string DashClipKey(Fighter f, float fr)
        {
            if (!HasState("initialDash")) return null;
            if (fr < dashLastFr)
            {
                dashTurned = (DashKey(lastLoco) && f.facing != dashFacing)
                    || lastLoco == "run" || lastLoco == "dash" || lastLoco == "runStart" || lastLoco == "runTurn";
                dashFacing = f.facing;
            }
            dashLastFr = fr;
            return dashTurned && HasState("dashTurn") ? "dashTurn" : "initialDash";
        }

        // --- Walk speed ---------------------------------------------------------------------------------------------------
        float walkCyc;       // the walk loop's position (loops): advanced by the stride between slow and full
        float walkFastW = 1; // 1: the full walk; 0: the slow walk (eased toward the speed's share)
        bool walkWas;        // walking last frame (a new walk starts at its speed's share, not the last walk's)
        readonly Dictionary<Transform, (Vector3 p, Quaternion r)> walkSave = new Dictionary<Transform, (Vector3, Quaternion)>();

        bool HasWalkSlow => HasState("walkSlow") && HasState("walk");

        void UpdateWalkCycle(Fighter f, float dtFrames)
        {
            bool walking = f.state == FState.WALK && HasWalkSlow;
            bool fresh = walking && !walkWas;
            walkWas = walking;
            if (!walking) return;
            // (by the speed the stick asks for, not the one reached yet: a walk from a stand would otherwise open slow)
            float share = Mathf.Clamp01((float)Actions.WalkFraction(System.Math.Abs(f.input.lx)));
            float target = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.45f, 0.65f, share)); // (a narrow change: halfway between two steps neither foot keeps its place)
            walkFastW = fresh ? target : Mathf.MoveTowards(walkFastW, target, dtFrames / 6f);
            float stride = Mathf.Max(0.01f, Mathf.Lerp(StrideLength("walkSlow"), StrideLength("walk"), walkFastW));
            walkCyc += Mathf.Abs((float)f.vx) * dtFrames / stride;
        }

        // the walk's selection: by its own loop counter when it blends with a slow walk, else as any cycle
        Sel WalkSel() => HasWalkSlow
            ? new Sel { key = "walk", clip = rig.states["walk"], loop = true, cycles = true, value = walkCyc }
            : Cycle("walk", 1.6f);

        // After the walk clip is posed: the slow walk at the same point in its step (lined up on each one's left-foot
        // contact), mixed in by how slow they're going.
        void WalkSlowBlend(string key, float value)
        {
            if (key != "walk" || walkFastW >= 0.999f || !HasWalkSlow) return;
            string slowName = rig.states["walkSlow"];
            var slow = ClipOf(slowName);
            if (slow == null) return;
            float ph = Mathf.Repeat(value - FootPhase(rig.states["walk"]) + FootPhase(slowName), 1);
            walkSave.Clear();
            foreach (var b in bones.Values) if (b != null) walkSave[b] = (b.localPosition, b.localRotation);
            slow.Apply(bones, ph * slow.duration);
            float w = walkFastW;
            foreach (var kv in walkSave)
            {
                var t = kv.Key;
                t.localPosition = Vector3.Lerp(t.localPosition, kv.Value.p, w);
                t.localRotation = Quaternion.Slerp(t.localRotation, kv.Value.r, w);
            }
        }

        // --- Each step carries them ----------------------------------------------------------------------------------------
        float pushW;

        // A run goes on by its steps: the body gains on the ground as a foot pushes off and loses a little as the next one lands
        // (two steps in a cycle, one bound for a galloper), round the spot the rules have it on. Drawing only.
        void StepPush(Fighter f, float dtFrames)
        {
            bool on = f.state == FState.RUN && f.grounded && f.hitlag <= 0 && Gait.stepPush > 0;
            pushW = Mathf.MoveTowards(pushW, on ? 1 : 0, dtFrames / 8f);
            if (pushW <= 0 || !rig.states.TryGetValue("run", out var clip)) return;
            float stride = StrideLength("run"), turns = Gait.gallop ? 1 : 2;
            float at = (walkPhase / stride - FootPhase(clip) - Gait.pushAt) * turns * 2 * Mathf.PI;
            root.transform.position += Vector3.right * (lastFacing * pushW * Gait.stepPush * stride / (turns * 2 * Mathf.PI) * Mathf.Sin(at) * holder.lossyScale.y);
        }

        // --- Run-turn pivot ------------------------------------------------------------------------------------------------
        Vector3 pivotLocal;        // the planted foot, in the body's own frame as the swing began
        Quaternion pivotFrom;      // the body's turn as the swing began
        Vector3 pivotOff;          // the offset that keeps the foot put (world, flat)
        bool pivoting;

        // The facing just flipped in a run turn: pick the foot to swing about (the one down on the floor), if any.
        void StartPivot(Fighter f)
        {
            pivoting = false;
            if (f.state != FState.RUN_TURN || !f.grounded) return;
            if (!bones.TryGetValue("foot.l", out var fl) || !bones.TryGetValue("foot.r", out var fr) || fl == null || fr == null) return;
            float floor = holder.position.y, H = (float)def.height * holder.lossyScale.y;
            if (H <= 0 || float.IsNaN(ankleRest) || ankleRest > 0.08f * H) return; // a floating body: no foot down
            var foot = fl.position.y <= fr.position.y ? fl : fr;
            if (foot.position.y - floor > ankleRest + 0.03f * H) return;           // both feet off the floor
            pivotFrom = root.transform.rotation;
            pivotLocal = Quaternion.Inverse(pivotFrom) * (foot.position - root.transform.position);
            pivoting = true;
        }

        // Each frame, after the body's turn is set: hold the planted foot where it was while the body swings, then let the
        // model ease back onto the sim's position.
        void ApplyPivot(bool swinging, float dtFrames)
        {
            if (pivoting && swinging)
            {
                var off = pivotFrom * pivotLocal - root.transform.rotation * pivotLocal;
                pivotOff = new Vector3(off.x, 0, off.z);
            }
            else
            {
                pivoting = false;
                pivotOff *= Mathf.Pow(0.72f, dtFrames);
                if (pivotOff.sqrMagnitude < 1e-8f) pivotOff = Vector3.zero;
            }
            if (pivotOff != Vector3.zero) root.transform.position += pivotOff;
        }
    }
}
