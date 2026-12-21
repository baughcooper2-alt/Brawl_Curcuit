// =============================================================================
// HitReactor.cs - how a fighter's body takes a hit (Smash Ultimate style), for
// every fighter and every model: FighterView makes one for each fighter it
// draws, so a new character has it with nothing to set up.
//
// It works on top of whatever clip is playing, in world space, so it fits any
// rig: it finds the hips, spine, chest, neck, head, upper arms and upper legs
// by name (a model can name them itself: models.json "hitReact"), and a model
// with none of them (a capsule, a bean) still reacts with its whole body.
//
//  * Light hits: an instant (anticipation-free) snap into a flinch: the head
//    jerks, the upper body bends with the hit (back from the front, forward
//    from behind, folding over a hit to the gut, crumpling from above, arching
//    from below), the shoulders twist (alternating sides through a combo), the
//    arms fling. Held through the hitstop (shaking along the hit), then a quick
//    springy recovery. Consecutive hits pile up from the pose they're in; a
//    weaker hit only adds a little to a stronger reaction still playing.
//  * Heavy hits: the same, much bigger, with the whole body tipping (stagger)
//    and squashing; the strength of everything scales with the hit's power.
//  * Launched: the body tips toward where it's flying, arches back, arms and
//    legs flailing; hard launches send it head over heels, the spin slowing as
//    the launch dies down; spent, it tumbles slowly until it lands, recovers,
//    or acts (then it rights itself smoothly).
//  * Landing: a squash on the floor, a little bounce from a hard knockdown,
//    sharper kicks for ground / wall / ceiling bounces; techs snap upright.
// Driven by sim events (CombatFeel routes them) and the fighter's state; it
// never changes the sim. Values: ReactionTuning (CombatFeel / Inspector).
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Feel;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    // A model's own take on hit reactions (models.json profile "hitReact"): bone names, and how much each part moves.
    public class HitReactProfile
    {
        public Dictionary<string, string> bones = new Dictionary<string, string>(); // hips spine chest neck head armL armR legL legR
        public float amount = 1, torso = 1, head = 1, arms = 1, legs = 1, body = 1, squash = 1;
    }

    public class HitReactor
    {
        // A damped spring that snaps to a pose, holds it through the hitstop, then springs back to 0.
        struct Channel
        {
            public float x, v, from, to, snap;

            public void Kick(float peak, bool takeOver, float weakerKick)
            {
                from = x;
                to = takeOver ? peak : Mathf.Clamp(x + peak * weakerKick, -Mathf.Max(Mathf.Abs(x), Mathf.Abs(peak)), Mathf.Max(Mathf.Abs(x), Mathf.Abs(peak)));
                snap = 0;
                v = 0;
            }

            public void Step(float dt, bool holding, float snapFrames, float omega, float zeta)
            {
                if (snap < 1)
                {
                    snap = Mathf.Min(1, snap + dt / Mathf.Max(0.5f, snapFrames));
                    float u = 1 - (1 - snap) * (1 - snap); // ease out: hits instantly, settles into the pose
                    x = Mathf.Lerp(from, to, u);
                    return;
                }
                if (holding) { v = 0; return; } // hitstop: frozen in the hit pose
                // semi-implicit Euler in steps of at most a frame (stable at any frame rate)
                while (dt > 0)
                {
                    float h = Mathf.Min(1, dt);
                    v += (-omega * omega * x - 2 * zeta * omega * v) * h;
                    x += v * h;
                    dt -= h;
                }
                if (Mathf.Abs(x) < 0.01f && Mathf.Abs(v) < 0.01f) x = v = 0;
            }
        }

        readonly Transform root, pivot, holder;
        readonly float height;
        readonly HitReactProfile prof;
        readonly System.Func<ReactionTuning> tuning;
        Transform hips, spine, chest, neck, head, armL, armR, legL, legR;
        readonly List<(Transform t, Quaternion rot)> touched = new List<(Transform, Quaternion)>();
        public bool HasBones => spine != null || chest != null || head != null;

        Channel lean, twist, side, headJerk, arms, squash, tip;
        // The body's own landings and take-offs (not hits): a slower, softer spring than a hit's squash, so a landing
        // reads as the legs taking the weight over about ten frames rather than a one-frame blink.
        Channel land;
        int jumpsWas;
        float activePower, recover = 12;
        int side01 = 1;
        // the latest hit
        public int Serial { get; private set; } // counts hits taken (FighterView re-blends its hit clip on each)
        public float Power { get; private set; }
        public string Direction { get; private set; } = "front"; // front back above below air (FighterView's own hit clips)
        Vector2 hitDir = Vector2.right;
        float hitlagTotal = 1;
        // launch / tumble
        float roll, rollVel, launchSpeed0 = 1, launchKb;
        bool rolling;
        int spinSign = 1;
        float flailPhase;
        // landing
        float bounceT = -1, bounceH, prevVy;
        bool wasGrounded = true, wasHit;

        // model: the fighter's model (null for the capsule body: it reacts with its whole body only)
        public HitReactor(Transform root, Transform pivot, Transform holder, float height, Transform model, HitReactProfile profile, System.Func<ReactionTuning> tuning)
        {
            this.root = root;
            this.pivot = pivot;
            this.holder = holder;
            this.height = height;
            this.tuning = tuning;
            prof = profile ?? new HitReactProfile();
            if (model != null) FindBones(model);
        }

        // --- Bones ----------------------------------------------------------------------------------------
        static string Norm(string n) => n.ToLowerInvariant().Replace("mixamorig", "").Replace(".", "").Replace("_", "").Replace("-", "").Replace(" ", "").Replace(":", "");

        // Which side a bone is on from its name: "upperarm.l", "UpperArm.L", "LeftArm", "l_upperarm" -> -1 (left), +1 (right), 0.
        static int Side(string raw)
        {
            string n = raw.ToLowerInvariant();
            if (n.Contains("left")) return -1;
            if (n.Contains("right")) return 1;
            if (n.EndsWith(".l") || n.EndsWith("_l") || n.EndsWith("-l") || n.EndsWith(" l") || n.StartsWith("l_") || n.StartsWith("l.")) return -1;
            if (n.EndsWith(".r") || n.EndsWith("_r") || n.EndsWith("-r") || n.EndsWith(" r") || n.StartsWith("r_") || n.StartsWith("r.")) return 1;
            return 0;
        }

        void FindBones(Transform model)
        {
            // the skeleton's own bones (a mesh can share a bone's name: the robot's "Torso"); a model without a skin: any node
            var all = new List<Transform>();
            foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (smr.bones != null) foreach (var bt in smr.bones) if (bt != null && !all.Contains(bt)) all.Add(bt);
            if (all.Count == 0) all.AddRange(model.GetComponentsInChildren<Transform>(true));
            Transform Named(string key)
            {
                if (prof.bones.TryGetValue(key, out var name) && name != null)
                    foreach (var t in all) if (t.name == name || Norm(t.name) == Norm(name)) return t;
                return null;
            }
            // a bone's base word and side: "upperarm.l" / "UpperArm.L" / "upperarml" / "LeftArm" / "l_thigh" -> (upperarm, -1)...
            (string core, int side) Parse(string raw, string w)
            {
                string n = Norm(raw);
                if (n.Contains("left")) return (n.Replace("left", ""), -1);
                if (n.Contains("right")) return (n.Replace("right", ""), 1);
                int s = Side(raw);
                if (s != 0 && n.Length > 1) return (n.EndsWith(s < 0 ? "l" : "r") ? n.Substring(0, n.Length - 1) : n.Substring(1), s);
                if (n == w + "l" || n == "l" + w) return (w, -1); // no separator left in the name
                if (n == w + "r" || n == "r" + w) return (w, 1);
                return (n, 0);
            }
            Transform Find(string key, int side, params string[] words)
            {
                var own = Named(key);
                if (own != null) return own;
                foreach (var w in words) // in order of preference
                    foreach (var t in all)
                    {
                        var (core, s) = Parse(t.name, w);
                        if (s == side && core == w) return t;
                    }
                return null;
            }
            hips = Find("hips", 0, "hips", "pelvis", "hip");
            spine = Find("spine", 0, "spine", "spine1", "spine01", "abdomen", "lowerspine");
            chest = Find("chest", 0, "chest", "spine2", "spine02", "upperchest", "torso", "spine3");
            neck = Find("neck", 0, "neck", "neck1", "neck01");
            head = Find("head", 0, "head");
            armL = Find("armL", -1, "upperarm", "arm", "shoulder");
            armR = Find("armR", 1, "upperarm", "arm", "shoulder");
            legL = Find("legL", -1, "upperleg", "thigh", "upleg", "leg");
            legR = Find("legR", 1, "upperleg", "thigh", "upleg", "leg");
            if (chest == spine) chest = null;
        }

        // --- Events ---------------------------------------------------------------------------------------
        public void OnHit(SimEvent e, AttackInfo info, Fighter f)
        {
            var t = tuning();
            float p = (float)info.power;
            Serial++;
            Power = p;
            hitlagTotal = Mathf.Max(1, e.hitlag);
            // which way it pushes them (the launch angle; a stun or a flinch-only hit: the attack's side)
            hitDir = e.kb > 0 ? new Vector2(Mathf.Cos((float)e.angle * Mathf.Deg2Rad), Mathf.Sin((float)e.angle * Mathf.Deg2Rad)) : new Vector2(e.dir != 0 ? e.dir : -f.facing, 0);
            float push = Mathf.Abs(hitDir.x) > 0.05f ? Mathf.Sign(hitDir.x) : (e.dir != 0 ? e.dir : -f.facing);
            bool fromFront = push * f.facing < 0;  // pushed backward: it came from in front
            float h = Mathf.Clamp01(((float)e.y - (float)f.y) / Mathf.Max(1, height)); // where it struck (0 feet .. 1 top of the head)
            bool above = hitDir.y < -0.5f, below = hitDir.y > 0.55f;
            Direction = !e.grounded ? "air" : above ? "above" : below ? "below" : fromFront ? "front" : "back";

            float k = t.amount * prof.amount;
            float A(Vector2 range) => Mathf.Lerp(range.x, range.y, p) * k;
            bool takeOver = p >= activePower * 0.85f;
            side01 = -side01; // alternate shoulders through a combo: left, right, left...
            float sideSign = side01 * (fromFront ? 1 : -1);

            float bend = A(t.torsoBend) * prof.torso, jerk = A(t.headJerk) * prof.head;
            float leanPeak, headPeak;
            if (above) { leanPeak = f.facing * bend * 0.8f; headPeak = f.facing * jerk * 0.7f; }          // crumpled from above: folds forward
            else if (below) { leanPeak = -f.facing * bend; headPeak = -f.facing * jerk * 1.1f; }          // from below: arches back, head snapping up
            else if (h < 0.5f) { leanPeak = -push * bend * 0.75f; headPeak = -push * jerk * 0.6f; }      // to the gut / legs: folds over the hit
            else { leanPeak = push * bend; headPeak = push * jerk; }                                      // chest / head: bends away, head whips further
            if (!HasBones) leanPeak = headPeak = 0; // no torso to bend: the whole body does it (tip, below)
            lean.Kick(leanPeak, takeOver, t.weakerHitKick);
            headJerk.Kick(headPeak, takeOver, t.weakerHitKick);
            twist.Kick(sideSign * A(t.twist) * prof.torso, takeOver, t.weakerHitKick);
            side.Kick(side01 * A(t.torsoBend) * 0.3f * prof.torso, takeOver, t.weakerHitKick);
            arms.Kick(push * A(t.armFling) * prof.arms * (below ? 1.3f : 1), takeOver, t.weakerHitKick);
            float sq = A(t.squash) * prof.squash * (above ? 1.6f : below ? -0.8f : 1);
            squash.Kick(sq, takeOver, t.weakerHitKick);
            float tipPeak = push * A(t.bodyTip) * prof.body * (e.grounded ? 1 : 1.5f) + (HasBones ? 0 : push * bend * 0.6f * prof.body);
            tip.Kick(tipPeak, takeOver, t.weakerHitKick);

            activePower = Mathf.Max(activePower, p);
            recover = Mathf.Lerp(t.recoverFrames.x, t.recoverFrames.y, Mathf.Max(p, activePower * 0.7f));
            launchKb = (float)e.kb;
            if (info.launched) spinSign = Mathf.Abs(hitDir.x) > 0.2f ? (int)Mathf.Sign(hitDir.x) : -f.facing;
            wasHit = true;
        }

        public void OnLaunch(SimEvent e, Fighter f)
        {
            launchKb = (float)e.kb;
            launchSpeed0 = Mathf.Max(0.1f, Mathf.Sqrt((float)(f.kbx * f.kbx + f.kby * f.kby))); // (what it left with: a hard launch is sped up)
            var t = tuning();
            rolling = e.tumble && (e.kb >= t.rollFrom || f.spinHit > 0);
            var d = new Vector2(Mathf.Cos((float)e.angle * Mathf.Deg2Rad), Mathf.Sin((float)e.angle * Mathf.Deg2Rad));
            spinSign = Mathf.Abs(d.x) > 0.2f ? (int)Mathf.Sign(d.x) : -f.facing;
        }

        // Knockdowns, bounces, wall / ceiling hits, techs.
        public void OnImpact(SimEvent e, Fighter f)
        {
            var t = tuning();
            float speed = Mathf.Clamp01(Mathf.Abs(prevVy) / 3.5f);
            switch (e.type)
            {
                case "knockdown":
                    squash.Kick(t.landSquash * (0.35f + 0.65f * speed) * prof.squash, true, 1);
                    if (speed > 0.25f) { bounceT = 0; bounceH = t.knockdownBounce * speed * height; }
                    rolling = false;
                    break;
                case "bounce" when e.id != null: break; // (a projectile's bounce, not its thrower's)
                case "bounce":
                    squash.Kick(t.landSquash * prof.squash, true, 1);
                    rollVel += spinSign * 9;
                    break;
                case "wallBounce":
                case "ceilingBounce":
                {
                    float k = Mathf.Clamp01(((float)e.kb - 0.8f) / 3f);
                    squash.Kick(-t.landSquash * 0.6f * k * prof.squash, true, 1); // flattened against it
                    rollVel -= spinSign * 10 * k;
                    spinSign = -spinSign;
                    lean.Kick(-lean.x - e.dir * 20 * k, true, 1);
                    break;
                }
                case "tech":
                    rolling = false;
                    rollVel = 0;
                    break;
            }
        }

        // --- Per frame ------------------------------------------------------------------------------------
        static bool Launched(Fighter f) => (f.state == FState.HITSTUN && f.tumble && !f.grounded) || (f.state == FState.HITSTUN && f.spinHit > 0 && !f.grounded);

        public void Update(Fighter f, float dt, float time)
        {
            var t = tuning();
            bool hold = f.hitlag > 0;
            float zeta = t.damping, omega = 4f / (Mathf.Max(0.3f, zeta) * Mathf.Max(3, recover));
            lean.Step(dt, hold, t.snapFrames, omega, zeta);
            headJerk.Step(dt, hold, t.snapFrames, omega * 1.25f, zeta * 0.85f); // the head settles last, with a little wobble
            twist.Step(dt, hold, t.snapFrames, omega, zeta);
            side.Step(dt, hold, t.snapFrames, omega, zeta);
            arms.Step(dt, hold, t.snapFrames, omega * 0.9f, zeta * 0.8f);
            squash.Step(dt, hold, t.snapFrames, omega * 1.6f, 0.45f); // squash bounces back like rubber
            tip.Step(dt, hold, t.snapFrames, omega * 0.8f, zeta);
            land.Step(dt, false, 2, 0.36f, 0.42f);
            if (!hold) activePower = Mathf.Max(0, activePower - dt / Mathf.Max(4, recover));

            // Whole-body roll: launched it tips toward where it's flying (and spins, from a hard enough launch),
            // tumbling it keeps slowly turning over, otherwise it comes back upright.
            float speed = Mathf.Sqrt((float)(f.kbx * f.kbx + f.kby * f.kby));
            float sN = Mathf.Clamp01(speed / Mathf.Max(0.5f, launchSpeed0));
            bool launched = Launched(f) && !hold;
            if (hold) { } // frozen in the hitstop: the body stays as it was hit
            else if (launched && (rolling || f.spinHit > 0))
            {
                float rate = f.spinHit > 0 ? 3.2f : t.rollSpeed * Mathf.Clamp(0.45f + (launchKb - t.rollFrom) / 160f, 0.45f, 1);
                float target = spinSign * rate * 6f * Mathf.Max(f.spinHit > 0 ? 1 : 0, sN); // turns/s -> degrees per frame
                if (sN < 0.15f && f.spinHit <= 0) rolling = false; // the launch is spent: into the slow tumble
                rollVel = Mathf.Lerp(rollVel, target, 1 - Mathf.Pow(0.75f, dt));
                roll += rollVel * dt;
            }
            else if (launched || f.state == FState.TUMBLE)
            {
                // flying: tip toward the way it's going (head first along the flight), else a slow tumble
                var vel = new Vector2((float)(f.kbx + f.vx), (float)(f.kby + f.vy));
                float spin = f.state == FState.TUMBLE ? spinSign * t.tumbleSpin * 6f : 0;
                if (spin != 0)
                {
                    rollVel = Mathf.Lerp(rollVel, spin, 1 - Mathf.Pow(0.9f, dt));
                    roll += rollVel * dt;
                }
                else
                {
                    float tilt = t.flyTilt * sN * Mathf.Clamp(vel.x / Mathf.Max(0.3f, vel.magnitude) * 1.3f, -1, 1);
                    float cur = Mathf.DeltaAngle(0, roll);
                    roll = cur + Mathf.DeltaAngle(cur, tilt) * (1 - Mathf.Pow(0.82f, dt)); // the short way round
                    rollVel = 0;
                }
            }
            else
            {
                // anything else: right itself, the short way round (fast once on the ground)
                rolling = false;
                roll = Mathf.DeltaAngle(0, roll);
                float frames = f.grounded ? Mathf.Min(4, t.uprightFrames) : t.uprightFrames;
                roll = Mathf.Lerp(roll, 0, 1 - Mathf.Pow(0.5f, dt * 3 / Mathf.Max(1, frames)));
                rollVel = 0;
                if (Mathf.Abs(roll) < 0.05f) roll = 0;
            }

            // A launched body's arms and legs flail (less, and lazier, as it tumbles)
            float flailAmt = launched ? t.flail * (0.45f + 0.55f * sN) : f.state == FState.TUMBLE ? t.flail * 0.45f : 0;
            flailPhase += dt / 60f * (launched ? t.flailRate * (0.7f + 0.6f * sN) : t.flailRate * 0.55f) * Mathf.PI * 2;
            flail = Mathf.Lerp(flail, flailAmt, 1 - Mathf.Pow(0.8f, dt));
            flyArch = Mathf.Lerp(flyArch, launched ? 1 : 0, 1 - Mathf.Pow(0.8f, dt));
            flyDir = launched ? new Vector2((float)(f.kbx + f.vx), (float)(f.kby + f.vy)) : flyDir;

            // Landing from a hit that didn't knock them down: legs and body give a little
            if (f.grounded && !wasGrounded && wasHit && f.state == FState.HITSTUN)
                squash.Kick(t.landSquash * 0.4f * Mathf.Clamp01(Mathf.Abs(prevVy) / 3f) * prof.squash, true, 1);
            // An ordinary landing from a fast fall (a jump coming down, a fast fall): a light squash, more the harder they
            // came down. Only the body's scale: the landing pose and its timing are the move's own.
            else if (f.grounded && !wasGrounded && !wasHit && f.hitlag == 0 && f.state != FState.KNOCKDOWN && prevVy < -0.6f)
                land.Kick(t.landSquash * (0.3f + 0.5f * Mathf.Clamp01((-prevVy - 0.6f) / 2f)) * prof.squash, true, 1);
            // Pushing off the floor into a jump: a quick stretch up (the take-off), springing back
            else if (!f.grounded && wasGrounded && !wasHit && f.hitlag == 0 && f.vy > 1.2)
                land.Kick(-t.landSquash * 0.3f * prof.squash, true, 1);
            // A jump in the air: a smaller stretch with it
            else if (!f.grounded && f.jumpsUsed > jumpsWas && !wasHit && f.hitlag == 0 && f.vy > 0.5)
                land.Kick(-t.landSquash * 0.22f * prof.squash, true, 1);
            jumpsWas = f.jumpsUsed;
            if (f.state != FState.HITSTUN && f.state != FState.TUMBLE && f.hitlag == 0) wasHit = false;
            wasGrounded = f.grounded;
            prevVy = (float)(f.vy + f.kby);
            if (bounceT >= 0)
            {
                bounceT += dt;
                if (bounceT > 14) bounceT = -1;
            }
        }

        float flail, flyArch;
        Vector2 flyDir;

        // Shaking in the hitstop, along the hit (decays as it runs out); and the knockdown's little bounce.
        // The hitstop shake (Smash's rules): the model shakes, never the boxes. It starts big and dies away to nothing by
        // the end of the hitstop. On the ground it is side to side only, so the feet never sink into the floor; in the air
        // it follows the hit. The attacker shakes too, about a third as hard. Further out, the camera sees it smaller, so
        // it grows with the camera's distance to read the same on screen.
        int attackerLagStart = -1;
        float attackerLagTotal = 1;

        public Vector3 Offset(Fighter f, float time)
        {
            var off = Vector3.zero;
            float zoom = Mathf.Clamp(CameraRig.Distance / 320f, 1f, 1.6f); // (close and mid framings as tuned; only far out grows)
            if (f.hitlag > 0 && wasHit)
            {
                var t = tuning();
                float left = Mathf.Sqrt(Mathf.Clamp01(f.hitlag / hitlagTotal));
                float amp = t.shakeAmount * (0.3f + 0.7f * Power) * left * zoom;
                float ph = time * t.shakeRate * Mathf.PI * 2;
                var d = hitDir.sqrMagnitude > 0.01f ? hitDir.normalized : Vector2.right;
                if (f.grounded) d = new Vector2(d.x >= 0 ? 1 : -1, 0);
                var perp = f.grounded ? Vector2.zero : new Vector2(-d.y, d.x);
                var o = d * (Mathf.Sin(ph) * amp) + perp * (Mathf.Cos(ph * 1.37f) * amp * 0.35f);
                off += new Vector3(o.x, o.y, 0);
                attackerLagStart = -1;
            }
            else if (f.hitlag > 0 && !wasHit)
            {
                // the attacker's hitstop (it landed the hit): a smaller shake along its facing
                if (attackerLagStart < 0 || f.hitlag > attackerLagStart) { attackerLagStart = f.hitlag; attackerLagTotal = Mathf.Max(1, f.hitlag); }
                var t = tuning();
                float left = Mathf.Sqrt(Mathf.Clamp01(f.hitlag / attackerLagTotal));
                float amp = t.shakeAmount * 0.33f * left * zoom;
                float ph = time * t.shakeRate * Mathf.PI * 2 + 1.1f;
                off.x += Mathf.Sin(ph) * amp;
                if (!f.grounded) off.y += Mathf.Cos(ph * 1.37f) * amp * 0.35f;
            }
            else attackerLagStart = -1;
            if (bounceT >= 0) off.y += bounceH * Mathf.Sin(Mathf.Clamp01(bounceT / 14f) * Mathf.PI) * (1 - bounceT / 28f);
            return off;
        }

        // The reaction right now (read-only: tuning readouts and checks): degrees of upper-body bend / head jerk / arm fling,
        // squash (fraction of the height), how fast the body is turning over (degrees a frame).
        public float Lean => lean.x;
        public float Head => headJerk.x;
        public float Arms => arms.x;
        public float SquashAmount => squash.x;
        public float Spin => rollVel;

        // Degrees the whole body is turned in the screen plane (head toward +x when positive), and its squash.
        public float Roll => roll + tip.x;
        public Vector3 Squash
        {
            get
            {
                float s = Mathf.Clamp(squash.x + land.x, -0.35f, 0.45f);
                return new Vector3(1 + s * 0.5f, 1 - s, 1 + s * 0.5f);
            }
        }

        // The clip HITSTUN plays: a model's own stagger / directional / launch clips when it has them (models.json
        // states hitStagger hitFront hitBack hitAbove hitBelow hitAir launch), else the standard hit / hitHeavy.
        public string HitClip(Fighter f, Dictionary<string, string> states, out bool held)
        {
            held = false;
            if (Launched(f))
            {
                if (states.ContainsKey("launch")) return "launch";
                held = true;
                return "hitHeavy";
            }
            if (Power >= 0.55f && f.grounded && states.ContainsKey("hitStagger")) return "hitStagger"; // knocked staggering
            string own = "hit" + char.ToUpperInvariant(Direction[0]) + Direction.Substring(1);
            if (states.ContainsKey(own)) return own;
            return "hit";
        }

        // --- Applying the pose (after the clip, every frame) --------------------------------------------------------
        // Put back what was changed last frame (bones the clip doesn't animate would otherwise keep it).
        public void Restore()
        {
            foreach (var (tr, rot) in touched) if (tr != null) tr.localRotation = rot;
            touched.Clear();
        }

        void Turn(Transform tr, Quaternion world)
        {
            if (tr == null) return;
            touched.Add((tr, tr.localRotation));
            tr.rotation = world * tr.rotation;
        }

        static readonly Vector3 Screen = -Vector3.forward; // about this, +degrees tip the top toward +x (the screen plane)

        public bool Idle => Mathf.Abs(lean.x) < 0.05f && Mathf.Abs(headJerk.x) < 0.05f && Mathf.Abs(twist.x) < 0.05f && Mathf.Abs(side.x) < 0.05f
                            && Mathf.Abs(arms.x) < 0.05f && flail < 0.05f && flyArch < 0.01f;

        public void Apply(Fighter f, float time)
        {
            if (!HasBones && armL == null && armR == null) return;
            if (Idle) return; // nothing to add (most of the time): no bone touched
            float L = Mathf.Clamp(lean.x, -70, 70), Hd = Mathf.Clamp(headJerk.x, -70, 70);
            // launched: arched back (the chest bowed toward where it's flying), arms and legs flung out, flailing
            float arch = flyArch * 22 * prof.torso;
            int fl = flyDir.x >= 0 ? 1 : -1;
            L += arch * fl;
            var facingAxis = new Vector3(f.facing, 0, 0);

            // spine / chest / neck / head (parents first: each turn carries what hangs off it)
            var torso = chest != null && spine != null ? new[] { (spine, 0.4f), (chest, 0.45f) } : new[] { (spine ?? chest, 0.85f) };
            foreach (var (bone, share) in torso)
                Turn(bone, Quaternion.AngleAxis(L * share, Screen) * Quaternion.AngleAxis(twist.x * share, Vector3.up) * Quaternion.AngleAxis(side.x * share, facingAxis));
            if (neck != null) Turn(neck, Quaternion.AngleAxis(L * 0.08f + Hd * 0.35f, Screen));
            Turn(head, Quaternion.AngleAxis((neck != null ? 0.07f : 0.15f) * L + Hd * (neck != null ? 0.65f : 1f) + flyArch * 12 * fl * prof.head, Screen)
                       * Quaternion.AngleAxis(twist.x * 0.4f, Vector3.up));

            // arms: flung by the hit (lagging behind the body, spreading out), flailing in the air
            float Ar = Mathf.Clamp(arms.x, -95, 95);
            Arm(armL, f, Ar, -1, time);
            Arm(armR, f, Ar, 1, time);
            // legs: only in the air (on the ground the feet stay planted): trailing and kicking
            if (!f.grounded)
            {
                float trail = -L * 0.35f * prof.legs;
                Leg(legL, trail + Mathf.Sin(flailPhase * 1.3f + 1.1f) * flail * 0.6f * prof.legs);
                Leg(legR, trail + Mathf.Sin(flailPhase * 1.3f + 2.9f) * flail * 0.6f * prof.legs);
            }
        }

        void Arm(Transform arm, Fighter f, float swing, int which, float time)
        {
            if (arm == null) return;
            // where it points (shoulder to elbow), and which way is out from the body
            var child = arm.childCount > 0 ? arm.GetChild(0) : null;
            var dir = child != null ? (child.position - arm.position) : -Vector3.up;
            if (dir.sqrMagnitude < 1e-8f) dir = -Vector3.up;
            dir.Normalize();
            var from = (chest ?? spine ?? hips ?? pivot).position;
            var outward = arm.position - from;
            outward.y = 0;
            if (outward.sqrMagnitude < 1e-8f) outward = new Vector3(0, 0, which);
            outward.Normalize();
            var spreadAxis = Vector3.Cross(dir, outward);
            if (spreadAxis.sqrMagnitude < 1e-6f) spreadAxis = new Vector3(f.facing, 0, 0);
            spreadAxis.Normalize();
            float phase = which < 0 ? 0 : 2.2f;
            float spread = Mathf.Abs(swing) * 0.55f + flail * (0.7f + 0.3f * Mathf.Sin(flailPhase + phase)) + flyArch * 25 * prof.arms;
            float sw = swing + Mathf.Sin(flailPhase * 1.1f + phase + 0.7f) * flail;
            Turn(arm, Quaternion.AngleAxis(Mathf.Clamp(sw, -110, 110), Screen) * Quaternion.AngleAxis(Mathf.Clamp(spread, 0, 120), spreadAxis));
        }

        void Leg(Transform leg, float deg)
        {
            if (leg == null) return;
            Turn(leg, Quaternion.AngleAxis(Mathf.Clamp(deg, -60, 60), Screen));
        }

        public void Reset()
        {
            Restore();
            lean = twist = side = headJerk = arms = squash = tip = default;
            activePower = 0;
            roll = rollVel = 0;
            rolling = false;
            flail = flyArch = 0;
            bounceT = -1;
            wasHit = false;
        }
    }
}
