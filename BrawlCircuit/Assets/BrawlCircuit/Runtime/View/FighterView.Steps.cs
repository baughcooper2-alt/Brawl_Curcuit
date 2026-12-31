// =============================================================================
// FighterView.Steps.cs - every foot is either planted or in the air (docs/locomotion-2026-12-27.md). Presentation only.
// The rules move the body; the clip says how the legs swing; this makes the two agree:
//   * Planted: a foot that comes down is held where it touched the floor (two-bone IK) and the body travels over it, until
//     the leg runs out behind or the clip swings it forward. It is never dragged along.
//   * In the air: a foot swinging through is lifted clear of the floor (LocomotionSettings: step height), so it never skims.
//   * Braking, turning and standing: the feet stay put while the body slows over them; a foot left too far behind takes a
//     quick step of its own back under him.
//   * Hands count too, where the clip puts them on the floor (Kaiser and Grudge running on all fours, Finn, Darwin's knuckles).
//   * A dash attack is a lunge on their own feet: quick low steps under the body, the last one braced. Its clip holds one pose
//     while the body flies along, so the steps are made here (Lunge). Moves that really slide, fly or roll keep their pose until
//     the blow is over, and step out of it after.
// Driven by where the body really went on screen (never by the stick), and stepped by the time since the last frame, so it
// holds at any frame rate. Other attacks, grabs and shields keep FighterView.Layers.cs's own planted feet.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class FighterView
    {
        public class StepLimb
        {
            public string name;
            public bool foot, left, planted;
            public Vector3 anchor;    // where it stands (world)
            public Vector3 shown;     // where it was drawn last
            public float slid, slidNow; // how far it has moved along the floor while on it: in all, and since it came down (the overlay)
            internal FloorLimb limb;
            internal Vector3 last, off;   // the clip's own place for it last frame; how far it's drawn from it now
            internal float rise, since, length;
            internal int touch = -1;      // the point of its skin that carries it: the foot rolls over it, heel to toe
            internal Vector3 touchAt;     // ...and where that is on the floor (world)
            internal bool seen, peel;     // (peel: it was standing when it last lifted)
            internal bool spent;          // the leg ran out before the clip swung it on: it trails there, and lands again only after a swing
            internal float trail;         // ...how far from the hip it was then
        }

        List<StepLimb> steps;
        public IReadOnlyList<StepLimb> Steps => steps;
        float stepX, stepVx;       // the body's place last frame and its real speed along the floor (a frame)
        float stepClock;           // frames shown so far
        bool stepSeen, stepping;
        public float ShownSpeed => stepVx;
        LocomotionSettings.Fighter gait;
        public LocomotionSettings.Fighter Gait => gait ??= LocomotionSettings.For(def.id);

        // moving along under their own feet / slowing, turning or standing on them
        static bool StrideState(FState s) => s == FState.WALK || s == FState.DASH || s == FState.RUN;
        static bool StandState(FState s) => s == FState.IDLE || s == FState.SKID || s == FState.RUN_TURN || s == FState.TURN || s == FState.LANDING || s == FState.JUMP_SQUAT;

        // How fast the legs go round for the speed they're really going: a stride for a stride's ground, kept within the fewest and
        // most frames a stride may take (LocomotionSettings.strideFrames).
        float StepPace(Fighter f)
        {
            float v = Mathf.Abs((float)f.vx);
            if (f.state == FState.THROW || v < 0.01f) return v;
            float stride = StrideLength(f.state == FState.WALK ? "walk" : "run");
            return Mathf.Clamp(v, stride / Mathf.Max(1, Gait.strideFrames.y), stride / Mathf.Max(1, Gait.strideFrames.x));
        }

        // How fast the walk / run clip plays against how it was made (the overlay).
        public float StepRate(Fighter f)
        {
            if (!StrideState(f.state)) return 1;
            string key = f.state == FState.WALK ? "walk" : "run", clip = StateClip(key);
            return clip == null ? 1 : ClipLength(clip) * 60 * StepPace(f) / Mathf.Max(0.01f, StrideLength(key));
        }

        // Dash attacks that carry them along some other way than on their feet: a slide, a belly flop, a jetpack, a roll.
        static readonly HashSet<string> Glides = new HashSet<string>
        {
            "darwin:dashAttack", "duddud:dashAttack", "duddud:dashAttackH", "echo:dashAttack", "echo:dashBump", "finn:dashAttack",
            "kroakus:dashAttack", "scourge:dashAttackAway", "cairn:dashAttack", "grudge:dashAttack",
        };

        // On their feet in a dash attack (a glide: once its last hitbox is gone).
        bool Lunge(Fighter f)
        {
            if (f.state != FState.ATTACK || !f.grounded || f.move == null || !f.move.StartsWith("dash")) return false;
            if (!Glides.Contains(f.charId + ":" + f.move)) return true;
            var m = def.Move(f.move);
            if (m == null) return false;
            int last = 0;
            foreach (var hb in m.hitboxes) last = Mathf.Max(last, hb.end);
            return f.stateFrame > last + 3;
        }

        void FindSteps()
        {
            steps = new List<StepLimb>();
            if (floorLimbs == null) FindFloorLimbs();
            foreach (var l in floorLimbs)
            {
                string n = l.name;
                steps.Add(new StepLimb { name = n, limb = l, foot = n.StartsWith("foot"), left = n.EndsWith("l"),
                    length = (l.lo.position - l.up.position).magnitude + (l.end.position - l.lo.position).magnitude });
            }
        }

        public static bool StepsOff; // (as it was before, to compare: the foot slide report's -nosteps)

        // True: it has the feet this frame (the planted feet of FighterView.Layers.cs stand aside).
        bool UpdateSteps(Fighter f, float dtFrames)
        {
            if (StepsOff) return false;
            bool lunge = sink == 0 && Lunge(f);
            bool mine = lunge || f.grounded && sink == 0 && f.hitlag == 0 && (StrideState(f.state) || StandState(f.state));
            float bodyX = root.transform.position.x;
            stepClock += dtFrames;
            if (dtFrames > 0.01f)
            {
                stepVx = stepSeen ? (bodyX - stepX) / dtFrames : 0;
                stepX = bodyX;
                stepSeen = true;
            }
            if (!f.grounded) fallVy = (float)f.vy;
            if (!mine && !stepping) return false;
            if (steps == null) FindSteps();
            if (steps.Count == 0) return false;
            float floor = holder.position.y, H = (float)def.height * holder.lossyScale.y;
            if (H <= 0) return false;
            var g = Gait;
            UpdateDip(f, g, H, mine, dtFrames);
            // put somewhere else (a respawn, a teleport): nothing stands where it did
            if (Mathf.Abs(stepVx) * dtFrames > 0.8f * H + 4f * dtFrames) { ForgetSteps(); stepVx = 0; return false; }
            float speed = Mathf.Abs(stepVx), way = speed > 0.02f ? Mathf.Sign(stepVx) : f.facing;
            // running back out of a turn: still sliding the old way while they push off the new
            bool against = StrideState(f.state) && f.vx * f.facing < -0.05;
            bool stride = StrideState(f.state) && !against;
            bool lunging = lunge && speed > 0.03f * H;
            float ahead = Mathf.Clamp(speed * 2.6f, 0.06f * H, 0.2f * H) * way; // (how far out in front of the clip's place it comes down)
            // the ground under them moves too (a platform that carries them): what the body went that its own speed doesn't account for
            float carried = f.grounded ? (float)(f.x - f.prevX - f.vx) : 0;
            if (Mathf.Abs(carried) > 0.06f * H || f.kbx != 0) carried = 0;
            float swingUp = H * g.stepHeight * Mathf.Lerp(0.55f, 1f, Mathf.InverseLerp(0.01f, 0.08f, speed / H));
            bool busy = false;
            foreach (var s in steps)
            {
                var end = s.limb.end;
                var at = end.position;
                float low = float.MaxValue;
                int lowest = 0;
                Vector3 lowAt = at;
                for (int i = 0; i < s.limb.skin.Count; i++)
                {
                    var p = s.limb.skin[i].bone.TransformPoint(s.limb.skin[i].at);
                    if (p.y < low) { low = p.y; lowest = i; lowAt = p; }
                }
                low -= floor;
                if (dtFrames > 0.01f)
                {
                    float rel = s.seen ? ((at.x - s.last.x) / dtFrames - stepVx) * way : 0; // the clip's swing about the body: + forward
                    s.since += dtFrames;
                    if (!mine) s.peel = false;
                    if (!mine && s.planted && s.foot && f.grounded && PlantState(f.state) && speed < 0.055f * H) HandOver(s);
                    if (!mine) { s.planted = false; if (!f.grounded) s.since = 9; } // (coming down: a foot takes hold as it touches)
                    else if (!s.foot && (lunge || !s.planted && low > 0.05f * H)) s.planted = false; // (a hand up in the air)
                    else if (s.planted)
                    {
                        s.touchAt.x += carried * dtFrames;
                        // it rolls over the point it stood on last frame: that stays where it is, the ankle goes with it
                        var pin = s.limb.skin[s.touch];
                        var rel0 = pin.bone.TransformPoint(pin.at) - at;
                        s.anchor = new Vector3(s.touchAt.x - rel0.x, 0, s.touchAt.z - rel0.z);
                        s.touch = lowest;
                        s.touchAt = s.anchor + (lowAt - at);
                        var pull = s.anchor - at; pull.y = 0;
                        float reach = new Vector3(s.anchor.x - s.limb.up.position.x, at.y - low - s.limb.up.position.y, s.anchor.z - s.limb.up.position.z).magnitude;
                        bool behind = (s.anchor.x - s.limb.up.position.x) * way < 0;
                        bool out_ = reach > 0.995f * s.length && (behind || pull.sqrMagnitude > 0.01f * H * H);
                        if (lunging)
                        {
                            // it has gone by: the other foot down, or this one at the end of its leg
                            bool gone = pull.x * way < -0.16f * H || pull.x * way < -0.06f * H && speed < 0.05f * H && s.since > 5;
                            if (low > 0.12f * H || pull.magnitude > 0.42f * H || (gone || out_) && (OthersDown(s) || pull.magnitude > 0.3f * H)) Lift(s);
                        }
                        else if (stride)
                        {
                            bool swung = rel > 0.12f * speed && s.since > 1.5f && behind;
                            if (swung || out_ || pull.magnitude > g.footLock * 0.34f * H || low > 0.1f * H)
                            {
                                Lift(s);
                                s.spent = g.trailFoot && !swung && behind && low <= 0.1f * H;
                                s.trail = s.anchor.x - s.limb.up.position.x;
                            }
                        }
                        else
                        {
                            float slack = (f.state == FState.RUN_TURN || f.state == FState.JUMP_SQUAT || against ? 0.34f : speed > 0.04f ? 0.2f : s.since > 12 ? 0.045f : 0.13f) * H;
                            // (a leg run out behind a body still moving lets go, the other down or not: it would only be dragged)
                            if (pull.magnitude > 0.5f * H || out_ && behind && speed > 0.04f * H || (pull.magnitude > slack || out_) && OthersDown(s)) Lift(s);
                        }
                    }
                    else
                    {
                        if (!stride || rel > 0.25f * speed) s.spent = false;
                        bool ready = lunging ? s.since > 3.2f && low < 0.12f * H : stride
                            ? !s.spent && s.since > 2f && low < 0.1f * H && rel < (g.trailFoot ? 0 : 0.25f * speed) && (at.x + s.off.x - s.limb.up.position.x) * way > -0.02f * H
                            : s.since > (speed > 0.04f ? s.foot && speed > 0.04f * H && NoneDown() ? 2.5f : 3.5f : 4.5f) && low < 0.13f * H
                                && (!s.peel || Mathf.Abs(s.off.x) < 0.04f * H || s.since > 7); // (one whole step, not a row of little ones)
                        if (ready)
                        {
                            s.planted = true; s.since = 0; s.slidNow = 0;
                            s.anchor = new Vector3(at.x + s.off.x, 0, at.z + s.off.z);
                            s.touch = lowest;
                            s.touchAt = s.anchor + (lowAt - at);
                            if (s.foot && (stride || lunging || speed > 0.25f)) FootDown(f, s, H, speed);
                            else if (!s.foot && stride && f.state != FState.WALK) HandDown(f, s, H, speed);
                        }
                    }
                    // where it's drawn: on its anchor, or easing back onto the clip as it swings
                    if (s.planted) s.off = new Vector3(s.anchor.x - at.x, 0, s.anchor.z - at.z);
                    else if (mine && !stride && !lunging && s.foot && s.peel && s.since < 1.5f) // braking: it peels off the floor where it stood, then steps
                        s.off = new Vector3(s.anchor.x - at.x, 0, s.anchor.z - at.z);
                    else if (lunging && s.foot && low < 0.12f * H) s.off = Vector3.Lerp(s.off, new Vector3(ahead, 0, 0), 1 - Mathf.Pow(0.5f, dtFrames));
                    else if (s.spent && (s.limb.up.position.x + s.trail - at.x) * way < 0) s.off = new Vector3(s.limb.up.position.x + s.trail - at.x, 0, s.off.z * Mathf.Pow(0.62f, dtFrames));
                    else s.off *= Mathf.Pow(stride ? 0.62f : s.peel ? 0.42f : 0.68f, dtFrames);
                    bool idleHand = !s.foot && !s.planted && low > 0.05f * H;
                    // up while it swings through, coming down as it reaches the front of its step
                    float air = stride ? Mathf.Clamp01(Mathf.Max(rel / Mathf.Max(0.01f, 0.6f * speed), s.since < 4 ? 1 : 0)) : 0.7f;
                    float want = !mine || idleHand ? 0
                        : s.planted ? -low
                        : lunging ? Mathf.Max(0, 0.075f * H - low)
                        : Mathf.Max(0, (stride ? Mathf.Max(0.03f * H, swingUp * air) : swingUp * air) - low);
                    s.rise = Mathf.Lerp(s.rise, want, 1 - Mathf.Pow(s.planted ? 0.12f : s.peel && !stride && s.since < 4 ? 0.3f : 0.5f, dtFrames));
                    if (s.planted) s.rise = Mathf.Max(s.rise, -low);
                    s.last = at;
                    s.seen = true;
                }
                var to = at + (s.off + Vector3.up * s.rise) * g.footIk;
                if ((to - at).sqrMagnitude > 1e-6f)
                {
                    busy = true;
                    var turn = end.rotation; // (the foot keeps the clip's own angle)
                    TwoBoneTo(s.limb.up, s.limb.lo, end, to);
                    SaveBase(end);
                    end.rotation = turn;
                }
                if (s.planted && s.since > 0) // (the point it stands on, not the ankle rolling over it)
                {
                    var on = s.limb.skin[s.touch].bone.TransformPoint(s.limb.skin[s.touch].at);
                    float d = Mathf.Abs(on.x - s.touchAt.x);
                    s.slid += Mathf.Max(0, d - s.slidNow);
                    s.slidNow = d;
                }
                s.shown = end.position;
            }
            stepping = mine || busy;
            return mine;
        }

        // Into an attack, a grab or a shield: the foot they stand on stays there (FighterView.Layers.cs holds it from now on).
        void HandOver(StepLimb s)
        {
            var fl = s.left ? plantL : plantR;
            if (fl == null) return;
            fl.locked = fl.seen = true;
            fl.anchor = s.shown;
            fl.last = s.last;
            fl.slack = 0.24f;
            fl.w = 1;
            s.off = Vector3.zero;
            s.rise = 0;
        }

        static void Lift(StepLimb s) { s.planted = false; s.peel = true; s.since = 0; }

        // (standing, one foot steps at a time: the other holds him up)
        bool OthersDown(StepLimb me)
        {
            foreach (var s in steps) if (s != me && s.foot && !s.planted) return false;
            return true;
        }

        bool NoneDown()
        {
            foreach (var s in steps) if (s.foot && s.planted) return false;
            return true;
        }

        void ForgetSteps()
        {
            stepping = false;
            if (steps == null) return;
            foreach (var s in steps) { s.planted = s.seen = s.peel = s.spent = false; s.touch = -1; s.off = Vector3.zero; s.rise = 0; s.since = 9; }
        }

        // --- The knees giving -----------------------------------------------------------------------------------------------
        // The hips sink on a sprung drop, the feet staying where they are (the legs bend under them): hard into a landing by how
        // fast they fell, a little onto every running step, gathering into a dash and digging in to brake.
        float dip, dipVel, fallVy;
        // The push that sinks the spring below (critically damped, w = 4 / settleFrames) by a wanted depth: its deepest is push / (w e).
        const float Drop = 4 * 2.71828f;
        bool wasGrounded = true;
        Vector3 dipWas;
        bool dipped;

        void DipRestore()
        {
            if (dipped && rootBone != null) rootBone.localPosition = dipWas;
            dipped = false;
        }

        void UpdateDip(Fighter f, LocomotionSettings.Fighter g, float H, bool mine, float dtFrames)
        {
            if (rootBone == null) return;
            if (f.grounded && !wasGrounded) dipVel -= g.landCompression * H * Mathf.Clamp01(-fallVy / 3.2f) * Drop / Mathf.Max(3, g.settleFrames);
            if (f.grounded && !wasGrounded && !puppet && g.landShake > 0) // a heavy body coming down shakes the ground a little
                GroundShake = Mathf.Max(GroundShake, g.landShake * Mathf.InverseLerp(1f, 3.2f, -fallVy));
            wasGrounded = f.grounded;
            float want = !mine ? 0
                : f.state == FState.DASH && f.stateFrame <= 3 ? -Mathf.Max(g.brakeCompression, g.runCrouch) * H
                : f.state == FState.DASH || f.state == FState.RUN ? -g.runCrouch * H
                : (f.state == FState.SKID || f.state == FState.IDLE || f.state == FState.RUN_TURN) ? -g.brakeCompression * H * Mathf.Clamp01(Mathf.Abs((float)f.vx) / 1.4f) : 0;
            if (mine && !puppet && g.runRumble > 0 && (f.state == FState.DASH || f.state == FState.RUN))
                RunRumble = Mathf.Max(RunRumble, g.runRumble * Mathf.Clamp01(Mathf.Abs((float)f.vx) / 1.4f));
            float w = 4f / Mathf.Max(3, g.settleFrames); // (a critically damped spring, stepped in pieces of a frame at most)
            for (float left = dtFrames; left > 0; left -= 1)
            {
                float k = Mathf.Min(1, left);
                dipVel += ((want - dip) * w * w - 2 * w * dipVel) * k;
                dip += dipVel * k;
            }
            if (!mine) dip *= Mathf.Pow(0.5f, dtFrames);
            dip = Mathf.Clamp(dip, -0.16f * H, 0.02f * H);
            if (Mathf.Abs(dip) < 0.001f * H) return;
            dipWas = rootBone.localPosition;
            dipped = true;
            rootBone.position += Vector3.up * dip;
        }

        // Shakes the ground under a heavy runner (read and cleared by the game loop).
        public static float GroundShake;
        // ...and the rumble that goes on for as long as the heaviest of them runs (LocomotionSettings.runRumble).
        public static float RunRumble;

        // A hand coming down in a run on all fours, for a fighter who has a sound for it (Darwin's knuckles): that, and a little dust.
        // His two land almost together: the second is quieter, so it's one gallop and not a drum roll.
        float handAt = -99;
        void HandDown(Fighter f, StepLimb s, float H, float speed)
        {
            if (Feel.CombatFeel.Instance?.combatAudio?.Hand(f.charId, stepClock - handAt < 4 ? 0.45f : 1) != true) return;
            handAt = stepClock;
            dipVel -= 0.4f * Gait.stepCompression * H * Drop / Mathf.Max(3, Gait.settleFrames) * Mathf.Clamp01(speed / 1.4f);
            if (Gait.stepDust > 0 && !(f.state == FState.DASH && f.stateFrame < 6))
                EffectsView.PlayAt("step-cloud", new Vector3(s.touchAt.x, holder.position.y, s.limb.end.position.z),
                    EffectsView.StepCloudSize(f.charId, H) * 0.3f, new Color(1, 1, 1, 0.75f), 0, f.vx < 0, 1.4f);
        }

        // A foot touching down under them: its sound, its dust.
        void FootDown(Fighter f, StepLimb s, float H, float speed)
        {
            bool run = f.state != FState.WALK;
            Feel.CombatFeel.Instance?.combatAudio?.Step(f.port, f.charId, s.left, run);
            var g = Gait;
            dipVel -= g.stepCompression * H * Drop / Mathf.Max(3, g.settleFrames) * (run ? Mathf.Clamp01(speed / 1.4f) : 0.4f);
            if (!run) return;
            if (g.stepDust > 0 && !(f.state == FState.DASH && f.stateFrame < 6)) // (a dash's first push has its own, bigger: EffectsView)
                EffectsView.PlayAt("step-cloud", new Vector3(s.touchAt.x, holder.position.y, s.limb.end.position.z),
                    EffectsView.StepCloudSize(f.charId, H) * 0.42f, new Color(1, 1, 1, 0.9f), 0, f.vx < 0, 1.3f);
            if (!puppet && g.stepShake > 0) GroundShake = Mathf.Max(GroundShake, g.stepShake * Mathf.Clamp01(speed / 1.4f));
        }
    }
}
