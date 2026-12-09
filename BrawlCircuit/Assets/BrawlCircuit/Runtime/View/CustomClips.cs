// =============================================================================
// CustomClips.cs - plays the Move Lab studio's own animations (Sim/Data/CustomAnims.cs) on a fighter's skeleton:
//   * Pose: one frame (fractional) of an animation: its base clip sampled, the body shifted, the lower body tilted (hips),
//     the torso bent (spine), the upper body (chest) and the head turned, each hand / foot reached to its offset by two-bone IK, each elbow / knee swung toward its own (offsets in body heights in the model's own axes: x toward the camera when facing right,
//     y up, z ahead; so it's right whichever way the fighter faces);
//   * Bake: every frame posed and written down as an ordinary clip (rotations of every bone the base clip turns and of
//     the limbs; the hips' position), so a match plays it like any other (FighterView.ClipOf "custom::<fighter>/<name>");
//   * PartPos: where a hit point's part is (a fist just past the hand, the knee, the head's middle...).
// Bones are looked up by a function (FighterView.Bone): the skeleton's names ("upperarm.r", "hand.r"...).
// =============================================================================
using System;
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public static class CustomClips
    {
        // A limb's three bones (upper, lower, end), or false.
        public static bool Limb(Func<string, Transform> bone, string part, out Transform up, out Transform lo, out Transform end)
        {
            bool leg = part.StartsWith("leg");
            string side = part.EndsWith(".l") ? ".l" : ".r";
            up = bone((leg ? "upperleg" : "upperarm") + side);
            lo = bone((leg ? "lowerleg" : "lowerarm") + side);
            end = leg ? bone("foot" + side) : bone("wrist" + side) ?? bone("hand" + side);
            return up != null && lo != null && end != null;
        }

        // Where a part's dot sits (world): a hand / foot, an elbow / knee, the top of the torso (the head's base), the lower
        // body's (between the hips and the knees), the hips for "body".
        public static Vector3? HandlePos(Func<string, Transform> bone, string part)
        {
            string side = part.EndsWith(".l") ? ".l" : ".r";
            switch (part.Split('.')[0])
            {
                case "body": return bone("hips")?.position;
                case "elbow": return bone("lowerarm" + side)?.position;
                case "knee": return bone("lowerleg" + side)?.position;
                case "torso": return (bone("chest") ?? bone("head"))?.position;
                case "chest": return (bone("head") ?? bone("neck"))?.position;
                case "head":
                {
                    var head = bone("head");
                    var below = bone("chest") ?? bone("spine");
                    if (head == null) return null;
                    var up = below != null ? head.position - below.position : Vector3.up;
                    return head.position + up.normalized * Mathf.Max(0.05f, up.magnitude) * 0.6f; // (a little past the head, along the neck)
                }
                case "lower":
                {
                    var hips = bone("hips");
                    var kl = bone("lowerleg.l");
                    var kr = bone("lowerleg.r");
                    if (hips == null || kl == null || kr == null) return hips?.position;
                    return Vector3.Lerp(hips.position, (kl.position + kr.position) / 2, 0.5f);
                }
            }
            return Limb(bone, part, out _, out _, out var end) ? end.position : (Vector3?)null;
        }

        // An elbow / knee moved toward target: the upper bone turned so the joint goes there (its length kept), the lower one
        // turned back toward where the hand / foot was (so it stays as near as it can).
        public static void Swing(Transform up, Transform lo, Transform end, Vector3 target)
        {
            Vector3 a = up.position, b = lo.position, c = end.position;
            float l1 = (b - a).magnitude;
            var to = target - a;
            if (l1 < 1e-5f || to.sqrMagnitude < 1e-10f) return;
            up.rotation = Quaternion.FromToRotation(b - a, to.normalized * l1) * up.rotation;
            var now = end.position - lo.position;
            var want = c - lo.position;
            if (now.sqrMagnitude > 1e-10f && want.sqrMagnitude > 1e-10f) lo.rotation = Quaternion.FromToRotation(now, want) * lo.rotation;
        }

        // A bone turned (about its own position) so `point` moves toward point + offset: the torso bending, the hips tilting.
        static Quaternion TurnToward(Transform pivotBone, Vector3 point, Vector3 offset)
        {
            var from = point - pivotBone.position;
            var to = from + offset;
            if (from.sqrMagnitude < 1e-10f || to.sqrMagnitude < 1e-10f) return Quaternion.identity;
            var q = Quaternion.FromToRotation(from, to);
            pivotBone.rotation = q * pivotBone.rotation;
            return q;
        }

        // Two-bone IK: the limb bent (the elbow / knee keeping the way it points now) so its end reaches target.
        public static void Reach(Transform up, Transform lo, Transform end, Vector3 target)
        {
            Vector3 a = up.position, b = lo.position, c = end.position;
            float l1 = (b - a).magnitude, l2 = (c - b).magnitude;
            if (l1 < 1e-5f || l2 < 1e-5f) return;
            var toT = target - a;
            float d = Mathf.Clamp(toT.magnitude, Mathf.Abs(l1 - l2) + 1e-4f, l1 + l2 - 1e-4f);
            var dir = toT.sqrMagnitude > 1e-10f ? toT.normalized : (c - a).normalized;
            var bend = (b - a) - Vector3.Dot(b - a, dir) * dir;
            if (bend.sqrMagnitude < 1e-10f) bend = Vector3.Cross(dir, Vector3.forward);
            bend.Normalize();
            float ca = Mathf.Clamp((l1 * l1 + d * d - l2 * l2) / (2 * l1 * d), -1, 1);
            var elbow = a + l1 * (ca * dir + Mathf.Sqrt(Mathf.Max(0, 1 - ca * ca)) * bend);
            up.rotation = Quaternion.FromToRotation(b - a, elbow - a) * up.rotation;
            lo.rotation = Quaternion.FromToRotation(end.position - lo.position, (a + dir * d) - lo.position) * lo.rotation;
        }

        static Vector3 Local(double ahead, double up, double side, float localH) => new Vector3((float)side, (float)up, (float)ahead) * localH;

        // Frame t of animation a on the bones. ends (optional): each part's handle position after posing.
        public static void Pose(CustomAnim a, GlbClip baseClip, Dictionary<string, Transform> bones, Func<string, Transform> bone,
                                Transform model, float localH, double t, Dictionary<string, Vector3> ends = null,
                                Action<string, float> curl = null)
        {
            if (baseClip != null) baseClip.Apply(bones, (float)(a.BaseAt(t) * baseClip.duration));
            var hips = bone("hips");
            a.Offset("body", t, out double ba, out double bu, out double bs);
            if (hips != null && (ba != 0 || bu != 0 || bs != 0))
            {
                var w = model.TransformVector(Local(ba, bu, bs, localH));
                hips.localPosition += hips.parent != null ? hips.parent.InverseTransformVector(w) : w;
            }
            // the lower body tilted (the hips turned, the torso turned back so it stays as it was)
            a.Offset("lower", t, out double la, out double lu, out double ls);
            if (hips != null && (la != 0 || lu != 0 || ls != 0) && HandlePos(bone, "lower") is Vector3 lp)
            {
                var spine = bone("spine") ?? bone("chest");
                var keep = spine != null ? spine.rotation : Quaternion.identity;
                TurnToward(hips, lp, model.TransformVector(Local(la, lu, ls, localH)));
                if (spine != null) spine.rotation = keep;
            }
            // the torso bent (from the bottom of the spine)
            a.Offset("torso", t, out double ta, out double tu, out double ts);
            var spineBone = bone("spine") ?? bone("chest");
            if (spineBone != null && (ta != 0 || tu != 0 || ts != 0) && HandlePos(bone, "torso") is Vector3 tp)
                TurnToward(spineBone, tp, model.TransformVector(Local(ta, tu, ts, localH)));
            // the upper body bent from the chest (Luxo's elbow), then the head tilted (his lampshade)
            foreach (var (part, bn) in new[] { ("chest", "chest"), ("head", "head") })
            {
                a.Offset(part, t, out double ca, out double cu, out double cs);
                var cb = bone(bn);
                if (cb != null && (ca != 0 || cu != 0 || cs != 0) && HandlePos(bone, part) is Vector3 cp)
                    TurnToward(cb, cp, model.TransformVector(Local(ca, cu, cs, localH)));
            }
            // hands and feet reached
            foreach (var part in new[] { "arm.r", "arm.l", "leg.r", "leg.l" })
            {
                a.Offset(part, t, out double ah, out double u, out double s);
                if ((ah != 0 || u != 0 || s != 0) && Limb(bone, part, out var up, out var lo, out var end))
                    Reach(up, lo, end, end.position + model.TransformVector(Local(ah, u, s, localH)));
            }
            // elbows and knees swung
            foreach (var part in new[] { "elbow.r", "elbow.l", "knee.r", "knee.l" })
            {
                a.Offset(part, t, out double ah, out double u, out double s);
                string limb = (part.StartsWith("elbow") ? "arm" : "leg") + part.Substring(part.IndexOf('.'));
                if ((ah != 0 || u != 0 || s != 0) && Limb(bone, limb, out var up, out var lo, out var end))
                    Swing(up, lo, end, lo.position + model.TransformVector(Local(ah, u, s, localH)));
            }
            // fingers curled (a model with finger bones: curl(".r" / ".l", 0 open .. 1 shut), FighterView.CurlHand)
            if (curl != null)
                foreach (var side in new[] { ".r", ".l" })
                    if (a.Grip("hand" + side, t) is double g) curl(side, (float)g);
            if (ends == null) return;
            foreach (var part in CustomAnim.Parts)
                if (HandlePos(bone, part) is Vector3 h) ends[part] = h;
        }

        // Where a hit point's part is now (world). worldH: the body's height in world units.
        public static Vector3 PartPos(Func<string, Transform> bone, string part, float worldH)
        {
            string side = part.EndsWith(".l") ? ".l" : ".r";
            Transform t;
            switch (part.Split('.')[0])
            {
                case "fist":
                {
                    var hand = bone("hand" + side) ?? bone("wrist" + side);
                    var fore = bone("lowerarm" + side);
                    if (hand == null) break;
                    var dir = fore != null ? (hand.position - fore.position).normalized : Vector3.zero;
                    return hand.position + dir * worldH * 0.03f;
                }
                case "foot":
                {
                    var foot = bone("foot" + side);
                    var toes = bone("toes" + side);
                    if (foot == null) break;
                    return toes != null ? Vector3.Lerp(foot.position, toes.position, 0.6f) : foot.position;
                }
                case "knee": t = bone("lowerleg" + side); if (t != null) return t.position; break;
                case "elbow": t = bone("lowerarm" + side); if (t != null) return t.position; break;
                case "head": t = bone("head"); if (t != null) return t.position + Vector3.up * worldH * 0.06f; break;
                case "body": t = bone("chest") ?? bone("spine") ?? bone("hips"); if (t != null) return t.position; break;
            }
            var hips = bone("hips");
            return hips != null ? hips.position : Vector3.zero;
        }

        // Every frame of a written down as a clip of its own (the bones left as they were).
        public static GlbClip Bake(CustomAnim a, GlbClip baseClip, Dictionary<string, Transform> bones, Func<string, Transform> bone,
                                   Transform model, float localH, string name, Action<string, float> curl = null,
                                   IEnumerable<Transform> fingers = null)
        {
            // what's there now, put back after
            var saved = new Dictionary<Transform, (Vector3 p, Quaternion r)>();
            foreach (var t in bones.Values) if (t != null && !saved.ContainsKey(t)) saved[t] = (t.localPosition, t.localRotation);
            // the bones written: those the base clip turns and the limbs' (by the node names a clip binds to)
            var rec = new List<(string node, Transform t)>();
            var seen = new HashSet<Transform>();
            if (baseClip != null)
                foreach (var ch in baseClip.channels)
                    if (ch.path == 1 && bones.TryGetValue(ch.node, out var t) && t != null && seen.Add(t)) rec.Add((ch.node, t));
            foreach (var part in new[] { "arm.r", "arm.l", "leg.r", "leg.l" })
            {
                if (!Limb(bone, part, out var up, out var lo, out var end)) continue;
                foreach (var t in new[] { up, lo, end }) if (seen.Add(t)) rec.Add((t.name, t));
            }
            var hips = bone("hips");
            foreach (var t in new[] { hips, bone("spine"), bone("chest"), bone("head") }) if (t != null && seen.Add(t)) rec.Add((t.name, t));
            if (fingers != null && curl != null && (a.HasGrip("hand.r") || a.HasGrip("hand.l")))
                foreach (var t in fingers) if (t != null && seen.Add(t)) rec.Add((t.name, t));
            int n = Mathf.Max(2, a.frames);
            var times = new float[n];
            var rot = new float[rec.Count][];
            for (int j = 0; j < rec.Count; j++) rot[j] = new float[n * 4];
            var hipsPos = new float[n * 3];
            for (int i = 0; i < n; i++)
            {
                times[i] = i / 60f;
                foreach (var kv in saved) { kv.Key.localPosition = kv.Value.p; kv.Key.localRotation = kv.Value.r; } // (each frame from the same start)
                Pose(a, baseClip, bones, bone, model, localH, i, null, curl);
                for (int j = 0; j < rec.Count; j++)
                {
                    var q = rec[j].t.localRotation;
                    // (consecutive keys on the same side, so the slerp between them takes the short way)
                    if (i > 0)
                    {
                        var r = rot[j];
                        float dot = r[(i - 1) * 4] * q.x + r[(i - 1) * 4 + 1] * q.y + r[(i - 1) * 4 + 2] * q.z + r[(i - 1) * 4 + 3] * q.w;
                        if (dot < 0) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                    }
                    rot[j][i * 4] = q.x; rot[j][i * 4 + 1] = q.y; rot[j][i * 4 + 2] = q.z; rot[j][i * 4 + 3] = q.w;
                }
                if (hips != null) { var p = hips.localPosition; hipsPos[i * 3] = p.x; hipsPos[i * 3 + 1] = p.y; hipsPos[i * 3 + 2] = p.z; }
            }
            foreach (var kv in saved) { kv.Key.localPosition = kv.Value.p; kv.Key.localRotation = kv.Value.r; }
            var clip = new GlbClip { name = name, duration = (n - 1) / 60f };
            for (int j = 0; j < rec.Count; j++) clip.channels.Add(new GlbChannel { node = rec[j].node, path = 1, times = times, values = rot[j] });
            if (hips != null) clip.channels.Add(new GlbChannel { node = hips.name, path = 0, times = times, values = hipsPos });
            return clip;
        }
    }
}
