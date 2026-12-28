// =============================================================================
// FighterView.Layers.cs - procedural motion on top of the clips (the motion plan's Phase 1.4). Presentation only.
//   * Look: when calm (standing, moving, in the air, shielding; never in a move or a hit), the neck and head tilt up or
//     down toward the nearest rival in front, up to about 25 degrees, easing there and back.
//   * Planted feet: on the ground in still poses (standing, turning, landing, crouching, shielding, grounded attacks),
//     a foot that is down stays where it touched the floor instead of skating with the body (two-bone IK on the leg). If
//     the body pulls it further than a small slack, the anchor is dragged along, so it never pops. A lifted foot lets go,
//     and the leg eases back to the clip over a few frames.
//   * Air legs: in the air the knees come up (two-bone IK on each leg, the knee bending forward): most of the way on
//     the way up from a jump, less coming down, nearly straight in a fast fall, and into a ball on the double jump. Only
//     a leg that hangs straight down and isn't already bent is tucked, so a kick (a leg out in front or behind) or a
//     clip's own bent knee is left as it is. Lets go over a few frames on landing.
//   * Holding a grab: the chest heaves (a breath about every second) and the shoulders strain a little, so a long hold
//     isn't a frozen frame.
//   * Springs: chains of loose parts (Koko's tail, his backpack arms) lag behind the body and overshoot as it stops,
//     a damped spring per bone on the point its child sits at. The backpack arms let go during moves (their strikes are
//     the clips' own); the tail keeps half its swing in a move.
// Look and feet go on before the hit reaction and are taken off with the other pose offsets (addBase); the springs go
// on after it (so a hit whips the tail too) and are taken off first (PostLayersRestore).
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class FighterView
    {
        // every fighter's head (world) and team, for the look (one frame old for those drawn after this one)
        static readonly Dictionary<int, (Vector3 head, int team, int seen)> Heads = new Dictionary<int, (Vector3, int, int)>();

        readonly List<(Transform t, Quaternion r)> postTouched = new List<(Transform, Quaternion)>();

        void PostLayersRestore()
        {
            for (int i = postTouched.Count - 1; i >= 0; i--)
                if (postTouched[i].t != null) postTouched[i].t.localRotation = postTouched[i].r;
            postTouched.Clear();
        }

        void SaveBase(Transform t)
        {
            if (t != null && !addBase.ContainsKey(t)) addBase[t] = t.localRotation;
        }

        Vector3 ScreenPlaneAxis()
        {
            var space = root.transform.parent;
            return space != null ? space.TransformDirection(Vector3.forward) : Vector3.forward;
        }

        // --- Look ---------------------------------------------------------------------------------------------------
        Transform lookHead, lookNeck;
        bool lookFound;
        float lookDeg, showDeg; const float ShowFace = 17; // (degrees the head turns out to the camera while they stand or stroll: their face shows)

        static bool CalmState(FState s) => s == FState.IDLE || s == FState.WALK || s == FState.DASH || s == FState.RUN
            || s == FState.CROUCH || s == FState.SHIELD || s == FState.LANDING || s == FState.AIR || s == FState.JUMP_SQUAT
            || s == FState.TURN || s == FState.SKID || s == FState.RUN_TURN;

        void UpdateLook(Fighter f, float dtFrames)
        {
            if (!lookFound)
            {
                lookFound = true;
                bones.TryGetValue("head", out lookHead);
                bones.TryGetValue("neck", out lookNeck);
            }
            if (lookHead == null || (puppet && showClip != null && def.maverick != null)) return; // (Maverick in his own scene: his head is where the clip has it, over what he carries)
            Heads[port] = (lookHead.position, f.team, Time.frameCount);
            float target = 0;
            if (CalmState(f.state) && f.hitlag == 0 && faceBlend < 0.01f)
            {
                var space = root.transform.parent;
                float best = float.MaxValue;
                Vector3 to = Vector3.zero;
                foreach (var kv in Heads)
                {
                    if (kv.Key == port || kv.Value.team == f.team || Time.frameCount - kv.Value.seen > 2) continue; // (gone: KO'd, hidden)
                    var d = kv.Value.head - lookHead.position;
                    if (space != null) d = space.InverseTransformVector(d);
                    if (d.x * f.facing <= 0.5f) continue; // (behind: no look)
                    if (d.sqrMagnitude < best) { best = d.sqrMagnitude; to = d; }
                }
                if (best < float.MaxValue) target = Mathf.Clamp(Mathf.Atan2(to.y, Mathf.Abs(to.x)) * Mathf.Rad2Deg * 0.8f, -18f, 25f);
            }
            lookDeg = Mathf.Lerp(lookDeg, target, 1 - Mathf.Pow(0.86f, dtFrames));
            bool resting = isModel && f.hitlag == 0 && turnBlend >= 1 && (f.state == FState.IDLE || f.state == FState.WALK || f.state == FState.CROUCH || f.state == FState.SHIELD);
            showDeg = Mathf.Lerp(showDeg, resting ? ShowFace * (1 - faceBlend) * (1 - callBlend) : 0, 1 - Mathf.Pow(resting ? 0.9f : 0.75f, dtFrames));
            if (showDeg > 0.05f)
            {
                var up = root.transform.parent != null ? root.transform.parent.up : Vector3.up;
                if (lookNeck != null) { SaveBase(lookNeck); lookNeck.rotation = Quaternion.AngleAxis(showDeg * 0.4f * f.facing, up) * lookNeck.rotation; }
                SaveBase(lookHead);
                lookHead.rotation = Quaternion.AngleAxis(showDeg * (lookNeck != null ? 0.6f : 1) * f.facing, up) * lookHead.rotation;
            }
            if (Mathf.Abs(lookDeg) < 0.05f) return;
            var axis = ScreenPlaneAxis();
            float a = lookDeg * f.facing; // (turning about the screen's axis lifts the face of one facing right; mirrored facing left)
            if (lookNeck != null)
            {
                SaveBase(lookNeck);
                lookNeck.rotation = Quaternion.AngleAxis(a * 0.4f, axis) * lookNeck.rotation;
            }
            SaveBase(lookHead);
            lookHead.rotation = Quaternion.AngleAxis(a * (lookNeck != null ? 0.6f : 1f), axis) * lookHead.rotation;
        }

        void ForgetHead() => Heads.Remove(port);

        // --- Planted feet -------------------------------------------------------------------------------------------
        class FootLock { public Transform up, lo, end; public bool locked, seen; public Vector3 anchor, last; public float w, slack = 0.12f, step; }
        FootLock plantL, plantR;
        bool plantFound;
        float ankleRest = float.NaN; // the ankle's height over the floor standing (world)

        static bool PlantState(FState s) => s == FState.IDLE || s == FState.TURN || s == FState.LANDING || s == FState.CROUCH
            || s == FState.SHIELD || s == FState.SHIELD_STUN || s == FState.SHIELD_DROP || s == FState.JUMP_SQUAT
            || s == FState.ATTACK || s == FState.SPECIAL || s == FState.GRAB || s == FState.GRAB_HOLD || s == FState.PUMMEL
            || s == FState.THROW || s == FState.SPOT_DODGE;

        FootLock FindFoot(string side)
        {
            if (!bones.TryGetValue(Clean("upperleg" + side), out var up) || !bones.TryGetValue(Clean("lowerleg" + side), out var lo)
                || !bones.TryGetValue(Clean("foot" + side), out var end)) return null;
            return new FootLock { up = up, lo = lo, end = end };
        }

        void UpdatePlant(Fighter f, float dtFrames)
        {
            if (!plantFound)
            {
                plantFound = true;
                plantL = FindFoot(".l");
                plantR = FindFoot(".r");
            }
            if (plantL == null || plantR == null) return;
            float floor = holder.position.y, H = (float)def.height * holder.lossyScale.y;
            if (H <= 0) return;
            bool plant = !UpdateSteps(f, dtFrames) && f.grounded && PlantState(f.state) && sink == 0; // (moving about, braking and standing: FighterView.Steps.cs)
            // the standing ankle height: the lower foot standing still
            if (f.state == FState.IDLE && f.grounded)
            {
                float low = Mathf.Min(plantL.end.position.y, plantR.end.position.y) - floor;
                ankleRest = float.IsNaN(ankleRest) ? low : Mathf.Min(low, ankleRest + 0.002f * H * dtFrames);
            }
            if (float.IsNaN(ankleRest)) return;
            Foot(plantL, plant, f.hitlag > 0, floor, H, dtFrames);
            Foot(plantR, plant, f.hitlag > 0, floor, H, dtFrames);
        }

        // One foot: locked while it's down and barely moving (a sweeping kick, a lunge or a slide moves it too fast to
        // lock), let go fast when it lifts or speeds up; held as it is through hitstop.
        void Foot(FootLock fl, bool plant, bool frozen, float floor, float H, float dtFrames)
        {
            var at = fl.end.position;
            if (!frozen && dtFrames > 0.01f)
            {
                float speed = fl.seen ? new Vector2(at.x - fl.last.x, at.z - fl.last.z).magnitude / dtFrames : 0;
                // coasting to a stop out of a walk or run: a foot the clip holds still under them is one they stand on, though the
                // body still moves (a real slide, a lunge or a dash attack goes too fast for that, and carries its feet along)
                bool coast = !StepsOff && fl.seen && Mathf.Abs(stepVx) > 0.002f * H && Mathf.Abs(stepVx) < 0.055f * H;
                if (coast) speed = Mathf.Min(speed, new Vector2((at.x - fl.last.x) / dtFrames - stepVx, (at.z - fl.last.z) / dtFrames).magnitude);
                bool down = at.y - floor < ankleRest + 0.035f * H;
                if (plant && down && (fl.locked ? speed < 0.025f * H : speed < 0.01f * H))
                {
                    if (!fl.locked) { fl.locked = true; fl.anchor = at; }
                    // slack: past it, the anchor comes along (the foot slides rather than the leg stretching)
                    var flat = new Vector3(at.x - fl.anchor.x, 0, at.z - fl.anchor.z);
                    fl.slack = Mathf.MoveTowards(fl.slack, coast ? 0.24f : 0.12f, 0.02f * dtFrames);
                    float slack = fl.slack * H;
                    if (flat.magnitude > slack) fl.anchor += flat - flat.normalized * slack;
                }
                else fl.locked = false;
                // a foot the clip moves along the floor in an attack takes a low step instead of being dragged there
                float lift = !StepsOff && plant && !fl.locked && speed > 0.02f * H
                    ? Mathf.Clamp(0.04f * H * Mathf.InverseLerp(0.02f, 0.06f, speed / H) - Mathf.Max(0, at.y - floor - ankleRest), 0, 0.04f * H) : 0;
                fl.step = Mathf.Lerp(fl.step, lift, 1 - Mathf.Pow(0.45f, dtFrames));
                fl.w = Mathf.MoveTowards(fl.w, fl.locked ? 1 : 0, dtFrames / (fl.locked ? 4f : 1.5f));
            }
            fl.last = at;
            fl.seen = true;
            if (fl.w <= 0.001f && fl.step < 0.001f * H) return;
            float k = Mathf.SmoothStep(0, 1, fl.w);
            var target = new Vector3(Mathf.Lerp(at.x, fl.anchor.x, k), at.y + fl.step, Mathf.Lerp(at.z, fl.anchor.z, k));
            if ((target - at).sqrMagnitude < 1e-8f) return;
            var footRot = fl.end.rotation; // (the foot keeps its own angle: flat on the floor, not tipped with the shin)
            TwoBoneTo(fl.up, fl.lo, fl.end, target);
            SaveBase(fl.end);
            fl.end.rotation = footRot;
        }

        // --- Off the floor ------------------------------------------------------------------------------------------
        // Moving about on the ground, a hand, claw or foot that would go through the floor is lifted to rest on it (the
        // forward tip of a run pushes the front paws of a body on all fours down). Never in a move, where the clip says
        // where a fist goes.
        internal class FloorLimb { public string name; public Transform up, lo, end; public readonly List<(Transform bone, Vector3 at)> skin = new List<(Transform, Vector3)>(); }
        List<FloorLimb> floorLimbs;

        static bool FloorState(FState s) => s == FState.IDLE || s == FState.WALK || s == FState.DASH || s == FState.RUN
            || s == FState.RUN_TURN || s == FState.TURN || s == FState.CROUCH;

        // Each limb's end and the outermost points of its skin, bone by bone (once: the skin never changes).
        void FindFloorLimbs()
        {
            floorLimbs = new List<FloorLimb>();
            foreach (var (u, l, e) in new[] { ("upperarm.l", "lowerarm.l", "hand.l"), ("upperarm.r", "lowerarm.r", "hand.r"),
                ("upperleg.l", "lowerleg.l", "foot.l"), ("upperleg.r", "lowerleg.r", "foot.r") })
            {
                if (!bones.TryGetValue(Clean(u), out var up) || !bones.TryGetValue(Clean(l), out var lo) || !bones.TryGetValue(Clean(e), out var end)
                    || up == null || lo == null || end == null) continue;
                var limb = new FloorLimb { name = e, up = up, lo = lo, end = end };
                foreach (var smr in holder.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    var mesh = smr.sharedMesh;
                    if (mesh == null || !mesh.isReadable) continue;
                    var bs = smr.bones;
                    var binds = mesh.bindposes;
                    var mine = new bool[bs.Length];
                    bool any = false;
                    for (int i = 0; i < bs.Length; i++) any |= mine[i] = bs[i] != null && bs[i].IsChildOf(end);
                    if (!any) continue;
                    var far = new Dictionary<int, (float[] d, Vector3[] p)>();
                    var vs = mesh.vertices;
                    var ws = mesh.boneWeights;
                    for (int i = 0; i < ws.Length; i++)
                    {
                        int b = ws[i].boneIndex0;
                        if (ws[i].weight0 < 0.5f || !mine[b]) continue;
                        if (!far.TryGetValue(b, out var best))
                        {
                            best = (new float[FloorWays.Length], new Vector3[FloorWays.Length]);
                            for (int k = 0; k < FloorWays.Length; k++) best.d[k] = float.MinValue;
                            far[b] = best;
                        }
                        var at = binds[b].MultiplyPoint3x4(vs[i]);
                        for (int k = 0; k < FloorWays.Length; k++)
                        {
                            float d = Vector3.Dot(at, FloorWays[k]);
                            if (d > best.d[k]) { best.d[k] = d; best.p[k] = at; }
                        }
                    }
                    foreach (var kv in far) foreach (var at in new HashSet<Vector3>(kv.Value.p)) limb.skin.Add((bs[kv.Key], at));
                }
                if (limb.skin.Count > 0) floorLimbs.Add(limb);
            }
        }

        static readonly Vector3[] FloorWays = MakeFloorWays();
        static Vector3[] MakeFloorWays()
        {
            var l = new List<Vector3>();
            for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++)
                if (x != 0 || y != 0 || z != 0) l.Add(new Vector3(x, y, z).normalized);
            return l.ToArray();
        }

        void UpdateOffFloor(Fighter f)
        {
            if (!f.grounded || sink != 0 || !FloorState(f.state)) return;
            if (floorLimbs == null) FindFloorLimbs();
            float floor = holder.position.y;
            foreach (var limb in floorLimbs)
            {
                float low = float.MaxValue;
                foreach (var (bone, at) in limb.skin) low = Mathf.Min(low, bone.TransformPoint(at).y);
                if (low >= floor) continue;
                var turn = limb.end.rotation;
                TwoBoneTo(limb.up, limb.lo, limb.end, limb.end.position + Vector3.up * (floor - low));
                SaveBase(limb.end);
                limb.end.rotation = turn;
            }
        }

        // The limb up > lo > end bent so `end` reaches target, its knee / elbow on the side it bends to now.
        void TwoBoneTo(Transform up, Transform lo, Transform end, Vector3 target)
        {
            Vector3 a = up.position, b = lo.position, c = end.position;
            float l1 = (b - a).magnitude, l2 = (c - b).magnitude;
            if (l1 < 1e-4f || l2 < 1e-4f) return;
            var toT = target - a;
            float d = Mathf.Clamp(toT.magnitude, Mathf.Abs(l1 - l2) + 1e-3f, l1 + l2 - 1e-3f);
            var dir = toT.normalized;
            var bend = (b - a) - Vector3.Dot(b - a, dir) * dir;
            if (bend.sqrMagnitude < 1e-8f) return;
            bend.Normalize();
            float ca = Mathf.Clamp((l1 * l1 + d * d - l2 * l2) / (2 * l1 * d), -1, 1);
            var knee = a + l1 * (ca * dir + Mathf.Sqrt(Mathf.Max(0, 1 - ca * ca)) * bend);
            SaveBase(up);
            SaveBase(lo);
            up.rotation = Quaternion.FromToRotation(b - a, knee - a) * up.rotation;
            lo.rotation = Quaternion.FromToRotation(end.position - lo.position, (a + dir * d) - lo.position) * lo.rotation;
        }

        // --- Air legs -----------------------------------------------------------------------------------------------
        float airTuck; // how far the knees are drawn up now (0..1, eased)

        float AirTuckTarget(Fighter f)
        {
            if (f.grounded || f.hitlag > 0 && f.state == FState.HITSTUN) return 0;
            switch (f.state)
            {
                case FState.AIR:
                    if (curKey == "djump") return 1f;                             // the double jump: a ball
                    if (f.fastFalling) return 0.15f;
                    if (f.vy > 0) return Mathf.Lerp(0.45f, 0.8f, Mathf.Clamp01((float)f.vy / 2.5f)); // rising: knees up
                    return 0.4f;
                case FState.AIR_ATTACK: return 0.55f;
                case FState.SPECIAL: return 0.45f;
                case FState.AIR_DODGE: return 0.6f;
                case FState.FALL_SPECIAL: return 0.3f;
                case FState.LEDGE_JUMP: return 0.7f;
                default: return 0;
            }
        }

        void UpdateAirLegs(Fighter f, float dtFrames)
        {
            if (!plantFound || plantL == null || plantR == null || def.finn != null) return; // (four legs: his clips tuck all of them)
            float target = AirTuckTarget(f);
            // in fast (a few frames) and out over about five, out faster on landing so the feet meet the floor
            float rate = target > airTuck ? 1 / 4f : f.grounded ? 1 / 2.5f : 1 / 6f;
            airTuck = Mathf.MoveTowards(airTuck, target, dtFrames * rate);
            if (airTuck <= 0.01f) return;
            var space = root.transform.parent;
            Vector3 up = space != null ? space.up : Vector3.up;
            Vector3 fwd = (space != null ? space.right : Vector3.right) * f.facing;
            AirLeg(plantL, airTuck * 0.85f, up, fwd);
            AirLeg(plantR, airTuck, up, fwd);
        }

        void AirLeg(FootLock fl, float w, Vector3 up, Vector3 fwd)
        {
            Vector3 a = fl.up.position, b = fl.lo.position, c = fl.end.position;
            var leg = c - a;
            float L = leg.magnitude;
            if (L < 1e-4f) return;
            // only a leg hanging down, and only as much as the clip hasn't bent it already
            float hang = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.35f, 0.8f, Vector3.Dot(leg / L, -up)));
            float bent = Vector3.Angle(b - a, c - b);
            float eff = w * hang * (1 - Mathf.Clamp01(bent / 110f));
            if (eff <= 0.01f) return;
            var target = c + up * (0.45f * L * eff) + fwd * (0.16f * L * eff);
            TwoBoneToPole(fl.up, fl.lo, fl.end, target, fwd);
        }

        // As TwoBoneTo, but the knee goes toward `pole` (a straight leg has no bend of its own to follow).
        void TwoBoneToPole(Transform up, Transform lo, Transform end, Vector3 target, Vector3 pole)
        {
            Vector3 a = up.position, b = lo.position, c = end.position;
            float l1 = (b - a).magnitude, l2 = (c - b).magnitude;
            if (l1 < 1e-4f || l2 < 1e-4f) return;
            var toT = target - a;
            float d = Mathf.Clamp(toT.magnitude, Mathf.Abs(l1 - l2) + 1e-3f, l1 + l2 - 1e-3f);
            var dir = toT.normalized;
            var bend = pole - Vector3.Dot(pole, dir) * dir;
            if (bend.sqrMagnitude < 1e-8f) return;
            bend.Normalize();
            float ca = Mathf.Clamp((l1 * l1 + d * d - l2 * l2) / (2 * l1 * d), -1, 1);
            var knee = a + l1 * (ca * dir + Mathf.Sqrt(Mathf.Max(0, 1 - ca * ca)) * bend);
            SaveBase(up);
            SaveBase(lo);
            up.rotation = Quaternion.FromToRotation(b - a, knee - a) * up.rotation;
            lo.rotation = Quaternion.FromToRotation(end.position - lo.position, (a + dir * d) - lo.position) * lo.rotation;
        }

        // --- Grab hold ----------------------------------------------------------------------------------------------
        Transform breathChest, breathSpine;
        bool breathFound;
        float breathW;

        void UpdateHoldBreath(Fighter f, float time, float dtFrames)
        {
            bool on = f.state == FState.GRAB_HOLD && f.hitlag == 0;
            breathW = Mathf.MoveTowards(breathW, on ? 1 : 0, dtFrames / 8f);
            if (breathW <= 0.001f) return;
            if (!breathFound)
            {
                breathFound = true;
                bones.TryGetValue("chest", out breathChest);
                bones.TryGetValue("spine", out breathSpine);
            }
            var axis = ScreenPlaneAxis();
            float breath = Mathf.Sin(time * 5.5f), strain = Mathf.Sin(time * 13f + 0.7f) * Mathf.Sin(time * 2.3f);
            float a = (3.5f * breath + 1.2f * strain) * breathW * f.facing;
            if (breathSpine != null)
            {
                SaveBase(breathSpine);
                breathSpine.rotation = Quaternion.AngleAxis(a * 0.4f, axis) * breathSpine.rotation;
            }
            if (breathChest != null)
            {
                SaveBase(breathChest);
                breathChest.rotation = Quaternion.AngleAxis(a * 0.6f, axis) * breathChest.rotation;
            }
        }

        // --- Springs ------------------------------------------------------------------------------------------------
        class SpringBone { public Transform b, c; public Vector3 p, v; public bool live; public float omega, zeta, maxDeg; public bool gear; }
        readonly List<SpringBone> looseBones = new List<SpringBone>();
        bool looseFound;
        float gearW = 1;
        Vector3 holderLast;
        bool holderSeen;
        const float Carry = 0.85f; // the share of the body's own travel the loose parts move with (the rest: their lag)

        void FindSprings()
        {
            looseFound = true;
            // the tail: tail.00 .. tail.NN, each turned by where the next sits
            var tail = new List<Transform>();
            for (int i = 0; i < 16; i++)
            {
                if (!bones.TryGetValue(Clean("tail." + i.ToString("00")), out var t)) break;
                tail.Add(t);
            }
            for (int i = 0; i + 1 < tail.Count; i++)
                looseBones.Add(new SpringBone { b = tail[i], c = tail[i + 1], omega = 0.32f + 0.02f * i, zeta = 0.45f, maxDeg = 18 });
            // backpack arms: upper > forearm > claw
            foreach (var side in new[] { ".l", ".r" })
            {
                bool hu = bones.TryGetValue(Clean("mech_upper" + side), out var u);
                bool hf = bones.TryGetValue(Clean("mech_forearm" + side), out var fa);
                bool hc = bones.TryGetValue(Clean("mech_claw" + side), out var cl);
                if (hu && hf) looseBones.Add(new SpringBone { b = u, c = fa, omega = 0.4f, zeta = 0.55f, maxDeg = 14, gear = true });
                if (hf && hc) looseBones.Add(new SpringBone { b = fa, c = cl, omega = 0.36f, zeta = 0.5f, maxDeg = 18, gear = true });
            }
        }

        void UpdateSprings(Fighter f, float dtFrames)
        {
            if (!looseFound) FindSprings();
            if (looseBones.Count == 0) return;
            bool inMove = curKey != null && (curKey.StartsWith("move:") || curKey.StartsWith("show:"));
            gearW = Mathf.MoveTowards(gearW, inMove || f.state == FState.HITSTUN && f.hitlag > 0 ? 0 : 1, dtFrames / 6f);
            float tailW = inMove ? 0.5f : 1;
            float H = (float)def.height * holder.lossyScale.y;
            // the body's travel this frame: the loose parts go most of the way with it (so a run doesn't hold the tail
            // curled back), lagging by the rest
            var moved = holderSeen ? holder.position - holderLast : Vector3.zero;
            holderLast = holder.position;
            holderSeen = true;
            int steps = Mathf.Clamp(Mathf.CeilToInt(dtFrames), 0, 4);
            float h = steps > 0 ? dtFrames / steps : 0;
            foreach (var s in looseBones) // (root to tip: each reads its parent's turned pose)
            {
                if (s.b == null || s.c == null) continue;
                float w = s.gear ? gearW : tailW;
                Vector3 bp = s.b.position, tip = s.c.position;
                float len = (tip - bp).magnitude;
                if (len < 1e-5f) continue;
                if (!s.live || (s.p - tip).sqrMagnitude > (0.6f * H) * (0.6f * H)) { s.p = tip; s.v = Vector3.zero; s.live = true; }
                s.p += moved * Carry;
                for (int i = 0; i < steps; i++)
                {
                    var acc = s.omega * s.omega * (tip - s.p) - 2 * s.zeta * s.omega * s.v;
                    s.v += acc * h;
                    s.p += s.v * h;
                }
                var dp = s.p - bp;
                if (dp.sqrMagnitude < 1e-10f) continue;
                s.p = bp + dp.normalized * len; // (it hangs on the bone: the spring only turns it)
                if (w <= 0.001f) continue;
                var rot = Quaternion.FromToRotation(tip - bp, s.p - bp);
                rot.ToAngleAxis(out float ang, out _);
                if (ang > 180) ang = 360 - ang;
                float k = w * (ang > s.maxDeg ? s.maxDeg / ang : 1);
                if (k < 1) rot = Quaternion.Slerp(Quaternion.identity, rot, k);
                postTouched.Add((s.b, s.b.localRotation));
                s.b.rotation = rot * s.b.rotation;
            }
        }
    }
}
