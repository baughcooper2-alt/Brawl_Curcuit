// =============================================================================
// ProjectilesView.Scourge.cs - Scourge's anchor while it's out of his hand, and the chain it's on (Sim/Engine/Scourge.cs).
//   * The anchor is head-heavy: flying, its head leads and its eye trails; reeled in, the chain has it by the eye and the head
//     swings behind. It turns on a spring, so it swings through and settles. Stuck, its point is in the floor (or wall), it
//     shudders, and it leans the way the chain is pulled.
//   * The chain is a rope of points from his fist to the eye, under gravity: it pays out as the anchor goes, sags when it's
//     slack, lies along the floor, snaps straight at its end. Its links are one mesh.
//   * Run over the side with somebody on it (his keelhaul), it's across their back.
// Presentation only.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class ProjectilesView
    {
        const string AnchorVisual = "scourge_anchor";
        const float AnchorHead = 0.33f, AnchorTip = 0.466f, AnchorEye = 0.080f; // along its shank from where he holds it (model metres)
        static readonly Color AnchorYellow = new Color(1f, 0.76f, 0.07f, 0.9f), AnchorAmber = new Color(0.95f, 0.45f, 0.02f);

        class AnchorRig
        {
            public GameObject go;
            public Transform model;
            public readonly List<Material> glow = new List<Material>();
            public Chain chain;
            public SwingTrail trail;
            public float scale, angle, spin, roll;   // angle: where its eye points (radians, 0: up, + toward -x), and how fast that's changing
            public bool shown;
            public int mode = -1;
            public Vector3 at;
        }

        readonly Dictionary<int, AnchorRig> anchors = new Dictionary<int, AnchorRig>();

        void UpdateAnchors(SimWorld w, float alpha, float dtFrames)
        {
            foreach (var f in w.fighters)
            {
                var def = GameData.Character(f.charId);
                if (def?.anchor == null) continue;
                anchors.TryGetValue(f.port, out var rig);
                var p = w.AnchorOf(f);
                var v = f.state == FState.THROW && f.move == "keelhaul" && f.grabPartner >= 0 ? w.fighters[f.grabPartner] : null;
                bool on = (p != null || v != null) && f.IsActive;
                if (!on)
                {
                    if (rig == null) continue;
                    if (rig.shown) { rig.shown = false; rig.mode = -1; rig.go.SetActive(false); rig.chain.Hide(); }
                    rig.trail.Step(false, Vector3.zero, Vector3.zero, dtFrames);
                    continue;
                }
                if (rig == null) anchors[f.port] = rig = MakeAnchor((float)def.height);
                float fx = Mathf.Lerp((float)f.prevX, (float)f.x, alpha), fy = Mathf.Lerp((float)f.prevY, (float)f.y, alpha), h = (float)def.height;
                Vector3 hand = effects.bonePos?.Invoke(f.port, "handslot.r") ?? new Vector3(fx + f.facing * h * 0.2f, fy + h * 0.55f, -1);
                Vector3 at;
                Vector2 vel = Vector2.zero, normal = Vector2.zero;
                int mode;
                if (p != null)
                {
                    at = new Vector3(Mathf.Lerp((float)p.prevX, (float)p.x, alpha), Mathf.Lerp((float)p.prevY, (float)p.y, alpha), -1.5f);
                    vel = new Vector2((float)p.vx, (float)p.vy);
                    normal = new Vector2((float)p.nx, (float)p.ny);
                    mode = p.anchorMode;
                }
                else
                {
                    at = new Vector3(Mathf.Lerp((float)v.prevX, (float)v.x, alpha), Mathf.Lerp((float)v.prevY, (float)v.y, alpha) + (float)GameData.Character(v.charId).height * 0.5f, -3.5f);
                    if (rig.shown && dtFrames > 0) vel = (Vector2)(at - rig.at) / dtFrames;
                    mode = SimWorld.Heave;
                }
                DrawAnchor(rig, w.Stage, hand, at, vel, normal, mode, f.hitlag > 0 ? 0 : dtFrames);
            }
        }

        AnchorRig MakeAnchor(float height)
        {
            var r = new AnchorRig { go = new GameObject("Anchor"), scale = height / 1.184f };
            r.go.transform.SetParent(root, false);
            var asset = ModelLibrary.Get("assets/models/props/" + AnchorVisual + ".glb");
            if (asset != null)
            {
                r.model = asset.Instantiate(r.go.transform).transform;
                foreach (Transform t in r.model) { t.localPosition = Vector3.zero; t.localRotation = Quaternion.identity; } // (the file has it placed for his hand)
                foreach (var m in r.model.GetComponentsInChildren<Renderer>(true))
                    foreach (var mat in m.materials) { BrawlCircuit.Render.Looks.Apply(mat, "painted"); r.glow.Add(mat); }
            }
            else r.model = new GameObject("anchor").transform;
            r.model.localScale = Vector3.one * r.scale;
            r.chain = new Chain(root);
            r.trail = new SwingTrail(root) { color = AnchorYellow, rim = AnchorAmber, streak = true, Style = "twotone" };
            return r;
        }

        void DrawAnchor(AnchorRig r, StageDef stage, Vector3 hand, Vector3 at, Vector2 vel, Vector2 normal, int mode, float dtFrames)
        {
            Vector2 toHand = hand - at;
            float far = toHand.magnitude;
            bool stuck = mode == SimWorld.Lodged;
            float Of(Vector2 d) => Mathf.Atan2(-d.x, d.y);
            float want;
            if (stuck) // its point in, leaning toward the pull
                want = Of((normal + (far > 1 ? toHand / far : Vector2.zero) * Mathf.Clamp01((far - 20) / 90f) * 0.55f).normalized);
            else if (mode == SimWorld.Out && vel.sqrMagnitude > 0.3f) want = Of(-vel.normalized * 1.0f + (far > 1 ? toHand / far : Vector2.zero) * 0.35f);
            else want = Of(far > 1 ? toHand : Vector2.up);

            if (!r.shown)
            {
                r.shown = true;
                r.go.SetActive(true);
                r.angle = far > 3 ? Of(toHand) : want;
                r.spin = 0;
                r.roll = 0;
                r.at = at;
                r.trail.Clear();
                r.chain.Start(hand, at);
            }
            if (mode != r.mode)
            {
                if (stuck) r.spin += (vel.x >= 0 ? -1 : 1) * 0.30f;                             // (it bites, and shudders)
                else if (r.mode == SimWorld.Lodged) r.spin += toHand.x >= 0 ? -0.18f : 0.18f; // (wrenched out)
                r.mode = mode;
            }
            float freq = stuck ? 0.55f : mode == SimWorld.Out ? 0.20f : 0.26f, damp = stuck ? 0.16f : 0.30f;
            for (float left = dtFrames; left > 0; left -= 1)
            {
                float dt = Mathf.Min(1, left);
                r.spin += (Mathf.DeltaAngle(r.angle * Mathf.Rad2Deg, want * Mathf.Rad2Deg) * Mathf.Deg2Rad * freq * freq - 2 * damp * freq * r.spin) * dt;
                r.angle += r.spin * dt;
            }
            r.roll = stuck ? Mathf.LerpAngle(r.roll, 24, 0.2f) : r.roll + dtFrames * (mode == SimWorld.Out ? 5.5f : 9f) * (vel.x >= 0 ? 1 : -1);
            var eye = new Vector2(-Mathf.Sin(r.angle), Mathf.Cos(r.angle));
            float show = stuck ? AnchorTip - 0.075f : AnchorHead;                               // (which part of it is at `at`: the hitbox is round its head)
            r.model.localPosition = at + (Vector3)eye * show * r.scale;
            r.model.localRotation = Quaternion.Euler(0, 0, r.angle * Mathf.Rad2Deg) * Quaternion.Euler(0, 180 + r.roll, 0);
            r.at = at;

            float speed = vel.magnitude;
            float glow = stuck ? 1.3f + 0.5f * Mathf.Sin(Time.time * 3f) : 3.2f;
            foreach (var m in r.glow) m.SetFloat("_GlowAmt", Mathf.Lerp(m.GetFloat("_GlowAmt"), glow, 0.25f));
            r.trail.life = 9;
            bool streak = !stuck && speed > 1.4f && dtFrames > 0;
            var tail = root.TransformPoint(at - (Vector3)eye * 0.08f * r.scale);
            r.trail.StepStreak(streak, tail, root.TransformPoint(at + (Vector3)eye * 4), 5.2f, dtFrames);
            if (streak && Random.value < 0.35f * dtFrames) effects.AnchorEmber(at.x, at.y, -vel * 0.12f);

            var ring = r.model.localPosition + (Vector3)eye * AnchorEye * r.scale;
            r.chain.Update(stage, hand, ring, stuck, dtFrames);
        }

        void DestroyAnchors()
        {
            foreach (var r in anchors.Values) { Object.Destroy(r.go); r.chain.Destroy(); }
            anchors.Clear();
        }

        // --- a chain ----------------------------------------------------------------------------------------------------------------
        class Chain
        {
            const int N = 30, Passes = 14, MaxLinks = 96, Along = 10, Round = 5;
            const float Pitch = 1.32f, Long = 0.98f, Wide = 0.56f, Wire = 0.25f, Gravity = 0.11f, Drag = 0.965f, Slack = 16f;

            readonly GameObject go;
            readonly Mesh mesh = new Mesh { name = "chain" };
            readonly Vector3[] p = new Vector3[N], was = new Vector3[N];
            readonly Vector3[] linkV = new Vector3[Along * Round], linkN = new Vector3[Along * Round];
            readonly Vector3[] v = new Vector3[MaxLinks * Along * Round], n = new Vector3[MaxLinks * Along * Round];
            float paid, owed;

            public Chain(Transform parent)
            {
                go = new GameObject("Chain");
                go.transform.SetParent(parent, false);
                mesh.MarkDynamic();
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mat = Mats.Toon(new Color(0.30f, 0.29f, 0.33f), null, 0.0022f);
                mat.SetFloat("_TrueColour", 1);
                mat.SetFloat("_Spec", 0.55f);
                mat.SetFloat("_Gloss", 30);
                mat.SetFloat("_ShadeSoft", 0.12f);
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                // one link: a wire bent round a stadium, long way up
                for (int i = 0; i < Along; i++)
                {
                    float a = i * Mathf.PI * 2 / Along, s = Mathf.Sin(a), c = Mathf.Cos(a);
                    var mid = new Vector3(c * Wide, s * Wide + Mathf.Sign(s) * (Mathf.Abs(s) > 0.01f ? Long - Wide : 0), 0);
                    var outward = new Vector3(c, s, 0);
                    for (int j = 0; j < Round; j++)
                    {
                        float b = j * Mathf.PI * 2 / Round;
                        var nn = outward * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b);
                        linkN[i * Round + j] = nn;
                        linkV[i * Round + j] = mid + nn * Wire;
                    }
                }
                var tri = new int[MaxLinks * Along * Round * 6];
                int k = 0;
                for (int l = 0; l < MaxLinks; l++)
                    for (int i = 0; i < Along; i++)
                        for (int j = 0; j < Round; j++)
                        {
                            int o = l * Along * Round, i2 = (i + 1) % Along, j2 = (j + 1) % Round;
                            int q0 = o + i * Round + j, q1 = o + i2 * Round + j, q2 = o + i2 * Round + j2, q3 = o + i * Round + j2;
                            tri[k++] = q0; tri[k++] = q1; tri[k++] = q2;
                            tri[k++] = q0; tri[k++] = q2; tri[k++] = q3;
                        }
                mesh.vertices = v;
                mesh.normals = n;
                mesh.triangles = tri;
                go.SetActive(false);
            }

            public void Hide() { go.SetActive(false); }
            public void Destroy() { Object.Destroy(go); Object.Destroy(mesh); }

            public void Start(Vector3 from, Vector3 to)
            {
                for (int i = 0; i < N; i++) p[i] = was[i] = Vector3.Lerp(from, to, i / (N - 1f));
                paid = (to - from).magnitude;
                owed = 0;
                go.SetActive(true);
            }

            public void Update(StageDef stage, Vector3 from, Vector3 to, bool stuck, float dtFrames)
            {
                float far = (to - from).magnitude;
                // it pays out as the anchor goes and stays paid out while that's stuck (he gathers in all but so much of the slack)
                paid = stuck ? Mathf.Clamp(paid, far * 1.01f, far + Slack) : Mathf.MoveTowards(paid, far * 1.05f, dtFrames * (paid > far ? 9 : 99));
                paid = Mathf.Max(paid, far * 1.004f);
                float seg = paid / (N - 1);
                owed = Mathf.Min(owed + dtFrames, 4);
                while (owed >= 1)
                {
                    owed -= 1;
                    for (int i = 1; i < N - 1; i++)
                    {
                        var now = p[i];
                        p[i] += (p[i] - was[i]) * Drag + Vector3.down * Gravity;
                        was[i] = now;
                    }
                }
                p[0] = from;
                p[N - 1] = to;
                for (int pass = 0; pass < Passes; pass++)
                {
                    for (int i = 0; i < N - 1; i++)
                    {
                        var d = p[i + 1] - p[i];
                        float len = d.magnitude;
                        if (len <= seg || len < 1e-5f) continue; // (it can bunch up, not stretch)
                        float wa = i == 0 ? 0 : 1, wb = i + 1 == N - 1 ? 0 : 1, sum = wa + wb;
                        if (sum == 0) continue;
                        d *= (len - seg) / len / sum;
                        p[i] += d * wa;
                        p[i + 1] -= d * wb;
                    }
                }
                for (int i = 1; i < N - 1; i++) // it lies on the floor
                    foreach (var s in stage.surfaces)
                        if (p[i].x >= s.x1 && p[i].x <= s.x2)
                        {
                            float y = (float)s.YAt(p[i].x) + Wire;
                            if (p[i].y >= y || p[i].y < y - 7 || Mathf.Min(from.y, to.y) < y - 6) continue;
                            p[i].y = y;
                            was[i] = Vector3.Lerp(was[i], p[i], 0.5f); // (and drags on it)
                        }
                Links();
            }

            void Links()
            {
                float total = 0;
                for (int i = 0; i < N - 1; i++) total += (p[i + 1] - p[i]).magnitude;
                int count = Mathf.Clamp(Mathf.RoundToInt(total / Pitch), 1, MaxLinks), at = 0;
                float step = total / count, gone = 0, size = Along * Round;
                for (int l = 0; l < MaxLinks; l++)
                {
                    int o = (int)(l * size);
                    if (l >= count)
                    {
                        for (int i = 0; i < size; i++) v[o + i] = p[N - 1];
                        continue;
                    }
                    float s = (l + 0.5f) * step;
                    while (at < N - 2 && gone + (p[at + 1] - p[at]).magnitude < s) gone += (p[at + 1] - p[at++]).magnitude;
                    float len = Mathf.Max(1e-4f, (p[at + 1] - p[at]).magnitude);
                    var mid = Vector3.Lerp(p[at], p[at + 1], (s - gone) / len);
                    var ahead = p[Mathf.Min(N - 1, at + 2)] - p[Mathf.Max(0, at - 1)];
                    if (ahead.sqrMagnitude < 1e-6f) ahead = Vector3.up;
                    var turn = Quaternion.FromToRotation(Vector3.up, ahead.normalized) * Quaternion.Euler(0, (l & 1) == 0 ? 20 : 110, 0); // (every other one a quarter turn)
                    for (int i = 0; i < size; i++)
                    {
                        v[o + i] = mid + turn * linkV[i];
                        n[o + i] = turn * linkN[i];
                    }
                }
                mesh.vertices = v;
                mesh.normals = n;
                mesh.RecalculateBounds();
            }
        }
    }
}
