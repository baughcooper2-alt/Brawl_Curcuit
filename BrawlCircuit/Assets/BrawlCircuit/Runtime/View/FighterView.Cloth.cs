// =============================================================================
// FighterView.Cloth.cs - loose cloth, straps and chains that move by themselves. Presentation only.
// Any strip of bones named cloth_<strip>.00, .01 ... (root to tip; the last one only marks the tip) in ANY fighter's model
// is found by its name and swings: no clip keys and no profile entry are needed. The clip's pose is the shape it comes
// back to; on top of it the strip has weight, trails behind the body, flutters in the wind of a run and settles.
//   cloth_skirt_*  a panel of a skirt or coat: heavy and close to its pose, never pushed in to the legs
//   cloth_chain*   a chain: hangs, swings like a pendulum, doesn't flutter
//   cloth_tail*    a big furred tail: its root goes with the body at once, each joint after it later, so the tip sweeps
//                  after a turn, sails past and floats back; it drifts slowly standing still and strikes when its clip does
//   anything else  a ribbon (a headband's or a sash's tail): light, streams out behind, waves a little standing still
// A strip hung on the hips can't swing in through the body; one hung elsewhere keeps its distance from what it hangs on.
// How to build one: tools/fighters/README.md.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class FighterView
    {
        class ClothStrip
        {
            public Transform[] b;
            public Transform core;                          // what it hangs on
            public Vector3[] p, v, want, was;               // each joint: where it is, how fast it moves, where the clip has it now and had it
            public float[] len, keep;                       // each link's length; how near the core a joint may come (0: any)
            public float pull, drag, weight, flutter, most; // back to its pose, air, gravity, waving, degrees off its pose
            public bool onHips, live, tail;
            public float phase;
        }

        List<ClothStrip> strips;

        void FindCloth()
        {
            strips = new List<ClothStrip>();
            var roots = new List<Transform>();
            foreach (var t in bones.Values)
                if (t != null && !roots.Contains(t) && t.name.StartsWith("cloth_") && (t.parent == null || !t.parent.name.StartsWith("cloth_"))) roots.Add(t);
            foreach (var r in roots)
            {
                var line = new List<Transform> { r };
                for (var t = r; t != null;)
                {
                    Transform next = null;
                    foreach (Transform c in t) if (c.name.StartsWith("cloth_")) { next = c; break; }
                    if (next != null) line.Add(next);
                    t = next;
                }
                if (line.Count < 2) continue;
                int n = line.Count;
                var s = new ClothStrip { b = line.ToArray(), core = r.parent, p = new Vector3[n], v = new Vector3[n], want = new Vector3[n], was = new Vector3[n], len = new float[n], keep = new float[n], phase = strips.Count * 1.9f };
                s.onHips = r.parent != null && r.parent.name == "hips";
                if (r.name.StartsWith("cloth_skirt")) { s.pull = 0.16f; s.drag = 0.80f; s.weight = 0.0008f; s.flutter = 0.35f; s.most = 38; }
                else if (r.name.StartsWith("cloth_chain")) { s.pull = 0.02f; s.drag = 0.95f; s.weight = 0.0045f; s.flutter = 0; s.most = 80; }
                else if (r.name.StartsWith("cloth_tail")) { s.tail = true; s.pull = 0.20f; s.drag = 0.80f; s.weight = 0; s.flutter = 0.6f; s.most = 48; }
                else { s.pull = 0.055f; s.drag = 0.88f; s.weight = 0.0009f; s.flutter = 1; s.most = 105; }
                strips.Add(s);
            }
        }

        void UpdateLooseCloth(Fighter f, float time, float dtFrames)
        {
            if (strips == null) FindCloth();
            if (strips.Count == 0) return;
            float H = (float)def.height * holder.lossyScale.y;
            if (H < 1e-4f) return;
            if (f.hitlag > 0) dtFrames *= 0.15f;            // (a hit's freeze holds the cloth nearly still too)
            int steps = Mathf.Clamp(Mathf.CeilToInt(dtFrames), 0, 4);
            bool strikes = f.move != null && (f.state == FState.ATTACK || f.state == FState.AIR_ATTACK || f.state == FState.SPECIAL || f.state == FState.THROW) && f.stateFrame <= 0.6 * (def.Move(f.move)?.total ?? 0);
            float h = steps > 0 ? Mathf.Min(dtFrames / steps, 1.5f) : 0;
            foreach (var s in strips)
            {
                int n = s.b.Length;
                bool gone = false;
                for (int i = 0; i < n; i++) { if (s.b[i] == null) { gone = true; break; } s.want[i] = s.b[i].position; }
                if (gone || s.core == null) continue;
                var core = s.core.position;
                if (!s.live || (s.want[0] - s.was[0]).sqrMagnitude > 0.36f * H * H) // the first frame, or carried off somewhere else
                {
                    for (int i = 0; i < n; i++)
                    {
                        s.p[i] = s.was[i] = s.want[i];
                        s.v[i] = Vector3.zero;
                        s.len[i] = i > 0 ? (s.want[i] - s.want[i - 1]).magnitude : 0;
                        s.keep[i] = s.onHips ? 0 : 0.85f * (s.want[i] - core).magnitude;
                    }
                    s.live = true;
                }
                var up = s.core.up; // (only to tell in from out round the hips)
                var going = s.want[0] - s.was[0];
                float wind = dtFrames > 0.01f ? Mathf.Min(0.08f, (s.want[0] - s.was[0]).magnitude / dtFrames / H) : 0;
                float stream = (s.flutter >= 1 || s.tail) && going.sqrMagnitude > 1e-8f ? (s.tail ? strikes ? 0.12f : 0.42f : 0.9f) * Mathf.InverseLerp(0.015f, 0.06f, wind) : 0;
                var back = (-going.normalized + Vector3.up * 0.12f).normalized;
                for (int k = 1; k <= steps; k++)
                {
                    float u = k / (float)steps, now = time * 60 + u * dtFrames;
                    s.p[0] = Vector3.Lerp(s.was[0], s.want[0], u);
                    float reach = 0;
                    for (int i = 1; i < n; i++)
                    {
                        float tip = i / (n - 1f);
                        var aim = Vector3.Lerp(s.was[i], s.want[i], u);
                        reach += s.len[i];
                        if (stream > 0) aim = Vector3.Lerp(aim, s.p[0] + back * reach, stream); // (a ribbon lies along the wind)
                        // a wave that runs down the strip: slow and small standing about, quick and wide in the wind of a run
                        float a = s.flutter * tip * H;
                        float w1 = Mathf.Sin(now * 0.052f + s.phase - tip * 2.6f), w2 = Mathf.Sin(now * 0.41f + s.phase * 1.7f - tip * 3.4f);
                        var push = new Vector3(0, w1 * 0.00085f + w2 * wind * 0.055f, Mathf.Sin(now * 0.037f + s.phase * 2.3f - tip * 2) * 0.0007f + Mathf.Sin(now * 0.33f + s.phase) * wind * 0.045f) * a;
                        // (a tail: firm at its root, slack at its tip; while a move swings it, it does what the clip says)
                        float pull = s.tail ? Mathf.Lerp(0.42f, strikes ? 0.20f : 0.065f, tip) : s.pull * (1.25f - 0.5f * tip);
                        s.v[i] += ((aim - s.p[i]) * pull + Vector3.down * (s.weight * H) + push) * h;
                        s.v[i] *= Mathf.Pow(s.drag, h);
                        s.p[i] += s.v[i] * h;
                    }
                    for (int i = 1; i < n; i++)
                    {
                        var free = s.p[i];
                        var at = s.p[i];
                        if (s.onHips)
                        {
                            var aim = Vector3.Lerp(s.was[i], s.want[i], u);
                            var outward = Vector3.ProjectOnPlane(aim - core, up);
                            if (outward.sqrMagnitude > 1e-8f)
                            {
                                outward.Normalize();
                                float d = Vector3.Dot(at - aim, outward);
                                if (d < 0) at -= outward * d; // (not in through the body)
                            }
                        }
                        else if ((at - core).sqrMagnitude < s.keep[i] * s.keep[i]) at = core + (at - core).normalized * s.keep[i];
                        var dir = at - s.p[i - 1];
                        var rest = Vector3.Lerp(s.was[i] - s.was[i - 1], s.want[i] - s.want[i - 1], u);
                        if (dir.sqrMagnitude < 1e-10f) dir = rest;
                        float ang = Vector3.Angle(rest, dir);
                        if (ang > s.most) dir = Vector3.Slerp(rest.normalized, dir.normalized, s.most / ang);
                        s.p[i] = s.p[i - 1] + dir.normalized * s.len[i]; // (it never stretches)
                        if (h > 0) s.v[i] += (s.p[i] - free) / h * 0.9f;
                    }
                }
                if (steps == 0) { var by = s.want[0] - s.p[0]; for (int i = 0; i < n; i++) s.p[i] += by; }
                for (int i = 0; i < n; i++) s.was[i] = s.want[i];
                for (int i = 0; i + 1 < n; i++) // root to tip: each turned so the next sits where its joint is
                {
                    var t = s.b[i];
                    postTouched.Add((t, t.localRotation));
                    t.rotation = Quaternion.FromToRotation(s.b[i + 1].position - t.position, s.p[i + 1] - s.p[i]) * t.rotation;
                }
            }
        }
    }
}
