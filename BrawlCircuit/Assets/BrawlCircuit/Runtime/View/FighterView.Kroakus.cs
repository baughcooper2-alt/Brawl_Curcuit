// =============================================================================
// FighterView.Kroakus.cs - what leaves Master Kroakus's hands and mouth, drawn from the sim's state (Sim/Engine/Kroakus.cs):
//   * the chain, link by link, from his fist to the kunai, whoever it caught or the ledge it bit (Fighter.ropeOn, tetherX / Y)
//   * the chain swung round (up tilt, down smash, Jade Execution with the crescent on its end): CharacterDef.kroakus.arcs
//   * his tongue: the dash grab's, round whoever it caught, and the one that gets the fly (left emote), and the fly
// The weapons he wears are bones his clips carry into his hands and hide once they're thrown (tools/fighters/kroakus/gear.py).
// Presentation only.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class FighterView
    {
        // The end of Thousand Cuts: he is up there at his signs (EffectsView.JadeFall.cs draws the rest).
        bool Falling(Fighter f) => def.kroakus != null && f.state == FState.SPECIAL && f.move == def.kroakus.cutsMove && f.stateFrame >= def.kroakus.fallAbove && f.stateFrame <= def.kroakus.fallBurst;

        class KroGear
        {
            public GameObject holder, kunai, crescent, fly;
            public Mesh chain, tongue;
            public MeshRenderer chainR, tongueR;
            public TrailRenderer sweep;
            public Material iron, pink, light;
            public Vector3[] ringP, ringN;                 // one link, long along x
            public int[] ringT;
            public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            public readonly List<int> t = new List<int>();
            public float outFor, licked;                    // frames the chain has been out; how far out the tongue is (0-1)
            public bool wasSwung;
            public string grab;                             // the grab he's holding them from
            public Transform kunaiBone, crescentBone, head, jaw, eyeL, eyeR;
        }

        KroGear kro;

        void KroakusGear(Fighter f, Fighter partner, float time, float dtFrames)
        {
            if (def.kroakus == null || !isModel) return;
            var g = kro ??= MakeKroGear();
            float t = f.stateFrame + subFrame, h = (float)def.height;
            bool acting = f.state == FState.ATTACK || f.state == FState.AIR_ATTACK || f.state == FState.SPECIAL;
            var arc = acting && f.move != null && def.kroakus.arcs.TryGetValue(f.move, out var a) && t >= a.from - 1 && t <= a.to ? a : null;
            var hand = bones.TryGetValue(Clean("handslot.r"), out var hb) ? ToStage(hb.position) : new Vector3((float)f.x, (float)f.y + h * 0.55f, 0);
            bool swung = arc != null, line = f.ropeOn && !swung;
            bool shown = root.activeSelf;

            // --- the chain and what's on its end ---
            Vector3 tip = hand, dir = Vector3.right * f.facing;
            if (swung)
            {
                float k = Mathf.Clamp01((t - (float)arc.from) / Mathf.Max(1, (float)(arc.to - arc.from))), ang = Mathf.Lerp((float)arc.a0, (float)arc.a1, k) * Mathf.Deg2Rad;
                float r = (float)arc.r * Mathf.SmoothStep(0.35f, 1, (t - (float)arc.from + 1) / Mathf.Max(1, (float)arc.grow));
                Vector3 Spoke(float q) => arc.flat ? new Vector3(Mathf.Cos(q) * f.facing, 0.10f * Mathf.Sin(q), Mathf.Sin(q) * 0.8f) : new Vector3(Mathf.Cos(q) * f.facing, Mathf.Sin(q), -0.12f);
                var c = arc.flat ? new Vector3(root.transform.localPosition.x, hand.y, 0) : hand;
                tip = c + Spoke(ang) * r;
                dir = (tip - hand).normalized;
                var fwd = (Spoke(ang + 0.05f) - Spoke(ang)).normalized; // (the way it's going round)
                if (arc.flat && arc.tip == "crescent") dir = fwd;
            }
            else if (line)
            {
                tip = new Vector3((float)f.tetherX, (float)f.tetherY, -1);
                dir = (tip - hand).sqrMagnitude > 0.5f ? (tip - hand).normalized : dir;
            }
            bool chained = shown && (swung || line);
            g.outFor = chained ? g.outFor + dtFrames : 0;
            g.chainR.enabled = chained;
            if (chained) Links(g, hand, tip, swung ? 0 : Mathf.Max(0, 1 - g.outFor / 9), time, swung);
            bool blade = swung && arc.tip == "crescent";
            Put(g.kunai, chained && !blade, tip, Quaternion.FromToRotation(Vector3.right, dir), h / 1.1f * 1.35f);
            Put(g.crescent, chained && blade, tip, Quaternion.Euler(78, 0, 0) * Quaternion.Euler(0, 0, -time * 900), h / 1.1f * 1.15f);
            // (what's on the chain isn't on him, whatever clip is fading out)
            if (chained && g.kunaiBone != null) g.kunaiBone.localScale = Vector3.one * 0.001f;
            if ((chained && blade || f.hatOut) && g.crescentBone != null) g.crescentBone.localScale = Vector3.one * 0.001f;
            // the swing's own light: a thin white sweep behind the point
            bool sweeping = shown && swung && t >= arc.from;
            if (sweeping && !g.wasSwung) { g.sweep.transform.localPosition = tip; g.sweep.Clear(); }
            g.wasSwung = sweeping;
            g.sweep.emitting = sweeping;
            if (sweeping) g.sweep.transform.localPosition = tip;
            g.sweep.widthMultiplier = (blade ? 3.4f : 2.2f) * (g.holder.transform.lossyScale.x);

            Tongue(g, f, partner, t, time, dtFrames, shown);
        }

        void Tongue(KroGear g, Fighter f, Fighter partner, float t, float time, float dtFrames, bool shown)
        {
            float h = (float)def.height;
            var mouth = Mouth(g, f);
            if (f.state == FState.GRAB) g.grab = f.move;
            else if (f.state != FState.GRAB_HOLD) g.grab = null;
            bool fly = f.move == "tauntLeft" && f.state == FState.ATTACK && t >= 4 && t < 66;
            var to = mouth;
            float want = 0;
            bool round = false;
            Vector3 bug = default;
            if (f.state == FState.GRAB && f.move == "dashGrab")
            {
                want = t < 8.5f ? 0 : t < 10 ? (t - 8.5f) / 1.5f : t < 14 ? 1 : Mathf.Clamp01(1 - (t - 14) / 4.5f);
                to = new Vector3(root.transform.localPosition.x + f.facing * h * 0.98f, root.transform.localPosition.y + h * 0.48f, mouth.z);
            }
            else if (f.state == FState.GRAB_HOLD && g.grab == "dashGrab" && partner != null && t < 16)
            {
                float ph = (float)GameData.Character(partner).height;
                want = Mathf.Clamp01((16 - t) / 5);
                to = new Vector3((float)partner.x, (float)partner.y + ph * 0.55f, mouth.z);
                round = want >= 1;
            }
            if (fly)
            {
                // in from in front of him, round his head twice, then it settles right in front of his nose
                float k = Mathf.Clamp01((t - 4) / 50), wander = 1 - Ease(0.75f, 1, k);
                bug = new Vector3(root.transform.localPosition.x, root.transform.localPosition.y, 0)
                    + new Vector3(f.facing * h * (0.78f + (1 - Ease(0, 0.3f, k)) * 1.6f - 0.62f * wander * (0.5f - 0.5f * Mathf.Cos(k * 9))), h * (0.72f + 0.26f * wander * Mathf.Sin(k * 14)), 0)
                    + new Vector3(Mathf.Sin(time * 31), Mathf.Cos(time * 37), 0) * 0.35f;
                bug.z = -4 * Mathf.Cos(k * 9) * wander - 1;
                if (t > 57)
                {
                    want = t < 60 ? (t - 57) / 3 : t < 61.5f ? 1 : Mathf.Clamp01(1 - (t - 61.5f) / 4);
                    to = bug;
                }
            }
            bool on = shown && want > 0.02f;
            g.tongueR.enabled = on;
            var end = Vector3.Lerp(mouth, to, want);
            if (on)
            {
                float thick = h * 0.019f, len = (end - mouth).magnitude;
                Vector3 At(float q) => Vector3.Lerp(mouth, end, q) + Vector3.up * (Mathf.Sin(q * Mathf.PI) * Mathf.Min(1.6f, len * 0.09f) * (0.6f + 0.4f * Mathf.Sin(time * 40)));
                // thick at the root, drawn thin along the way, and a round sticky ball on the end
                float ball = Mathf.Min(0.3f, thick * 2.1f / Mathf.Max(1, len));
                float R(float q)
                {
                    float neck = thick * Mathf.Lerp(1.25f, 0.62f, Ease(0, 0.55f, q)), e = (q - (1 - 2 * ball)) / (2 * ball);
                    return e <= 0 ? neck : Mathf.Max(e < 0.5f ? neck : 0.02f, thick * 2.1f * Mathf.Sqrt(Mathf.Max(0, 1 - (2 * e - 1) * (2 * e - 1))));
                }
                if (round)
                {
                    float pr = h * 0.17f;
                    Tube(g, 34, q => q < 0.4f ? At(q / 0.4f * 0.85f)
                        : new Vector3(end.x - f.facing * Mathf.Cos((q - 0.4f) * 21) * pr, end.y - h * 0.05f + (q - 0.4f) * h * 0.20f, end.z - Mathf.Sin((q - 0.4f) * 21) * pr), q => thick * 0.8f);
                }
                else Tube(g, 40, At, R);
            }
            var bugAt = t > 60 ? end : bug; // (stuck to it)
            Put(g.fly, shown && fly, bugAt, Quaternion.Euler(0, 90 - 90 * f.facing, 0) * Quaternion.Euler(0, Mathf.Sin(time * 5) * 40, Mathf.Sin(time * 9) * 20), 1.5f);
            if (fly && g.fly != null)
                foreach (Transform c in g.fly.transform) FlapWings(c, time);
        }

        // 0 before a, 1 after b, eased between (Mathf.SmoothStep takes its arguments the other way about).
        static float Ease(float a, float b, float x) => Mathf.SmoothStep(0, 1, (x - a) / (b - a));

        static void FlapWings(Transform t, float time)
        {
            if (t.name.StartsWith("wing")) t.localRotation = Quaternion.Euler((t.name.EndsWith("L") ? 1 : -1) * (20 + 45 * Mathf.Sin(time * 190)), 0, 0);
            foreach (Transform c in t) FlapWings(c, time);
        }

        // The middle of his lips: a fixed way from his jaw and eyes, whatever the clip does with his head.
        Vector3 Mouth(KroGear g, Fighter f)
        {
            if (g.jaw == null || g.eyeL == null || g.eyeR == null) return ToStage(g.head != null ? g.head.position : root.transform.position);
            Vector3 up = (g.eyeL.position + g.eyeR.position) / 2 - g.jaw.position, r = (g.eyeL.position - g.eyeR.position).normalized;
            float k = up.magnitude;
            up /= k;
            return ToStage(g.jaw.position + up * k * 0.90f + Vector3.Cross(up, r) * k * 1.12f);
        }

        Vector3 ToStage(Vector3 world) => root.transform.parent.InverseTransformPoint(world);

        static void Put(GameObject go, bool on, Vector3 at, Quaternion rot, float size)
        {
            if (go == null) return;
            if (go.activeSelf != on) go.SetActive(on);
            if (!on) return;
            go.transform.localPosition = at;
            go.transform.localRotation = rot;
            go.transform.localScale = Vector3.one * size;
        }

        // The links from a to b, each a quarter turn from the last. slack: still snaking out (1 just thrown, 0 taut).
        void Links(KroGear g, Vector3 a, Vector3 b, float slack, float time, bool swung)
        {
            float len = (b - a).magnitude;
            int n = Mathf.Clamp(Mathf.RoundToInt(len / 1.25f), 1, 90);
            float size = Mathf.Max(1.25f, len / n) * 1.42f, sag = swung ? 0 : Mathf.Min(2.5f, len * 0.03f) * (1 - slack);
            var side = Vector3.Cross((b - a).normalized, Vector3.forward);
            Vector3 P(float q) => Vector3.Lerp(a, b, q) + side * (Mathf.Sin(q * 13 - time * 60) * slack * Mathf.Min(5, len * 0.12f) * Mathf.Sin(q * Mathf.PI)) + Vector3.down * (Mathf.Sin(q * Mathf.PI) * sag);
            g.v.Clear(); g.n.Clear(); g.t.Clear();
            for (int i = 0; i < n; i++)
            {
                float q = (i + 0.5f) / n;
                var c = P(q);
                var x = (P(q + 0.5f / n) - P(q - 0.5f / n)).normalized;
                if (x == Vector3.zero) x = Vector3.right;
                var rot = Quaternion.FromToRotation(Vector3.right, x) * Quaternion.Euler(i % 2 * 90 + 20, 0, 0);
                int at = g.v.Count;
                for (int j = 0; j < g.ringP.Length; j++) { g.v.Add(c + rot * g.ringP[j] * size); g.n.Add(rot * g.ringN[j]); }
                foreach (int j in g.ringT) g.t.Add(at + j);
            }
            Fill(g.chain, g);
        }

        void Tube(KroGear g, int n, System.Func<float, Vector3> at, System.Func<float, float> r)
        {
            const int K = 12;
            g.v.Clear(); g.n.Clear(); g.t.Clear();
            for (int i = 0; i <= n; i++)
            {
                float q = i / (float)n, rad = r(q);
                var x = (at(Mathf.Min(1, q + 0.01f)) - at(Mathf.Max(0, q - 0.01f))).normalized;
                if (x == Vector3.zero) x = Vector3.right;
                var u = Vector3.Cross(x, Mathf.Abs(x.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
                var w = Vector3.Cross(x, u);
                var c = at(q);
                for (int j = 0; j < K; j++)
                {
                    float b = j * Mathf.PI * 2 / K;
                    var o = u * Mathf.Cos(b) + w * Mathf.Sin(b);
                    g.v.Add(c + o * rad); g.n.Add(o);
                    if (i == n) continue;
                    int p = i * K + j, s = i * K + (j + 1) % K;
                    g.t.Add(p); g.t.Add(s); g.t.Add(p + K); g.t.Add(s); g.t.Add(s + K); g.t.Add(p + K);
                }
            }
            for (int j = 1; j < K - 1; j++) { int e = n * K; g.t.Add(e); g.t.Add(e + j); g.t.Add(e + j + 1); }
            Fill(g.tongue, g);
        }

        static void Fill(Mesh m, KroGear g)
        {
            m.Clear();
            m.SetVertices(g.v);
            m.SetNormals(g.n);
            m.SetTriangles(g.t, 0);
        }

        KroGear MakeKroGear()
        {
            var g = new KroGear { holder = new GameObject("Kroakus gear P" + (port + 1)) };
            g.holder.transform.SetParent(root.transform.parent, false);
            g.holder.layer = root.layer;
            g.iron = Mats.Model(new Color(0.72f, 0.77f, 0.80f), null);
            g.iron.SetFloat("_Outline", 0.001f); // (thin links: a full outline would be all there was of them)
            g.pink = Mats.Model(new Color(0.93f, 0.44f, 0.44f), null);
            (g.chain, g.chainR) = Live("Chain", g.iron);
            (g.tongue, g.tongueR) = Live("Tongue", g.pink);
            (Mesh, MeshRenderer) Live(string name, Material m)
            {
                var go = new GameObject(name) { layer = root.layer };
                go.transform.SetParent(g.holder.transform, false);
                var mesh = new Mesh { name = name };
                mesh.MarkDynamic();
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = m;
                r.enabled = false;
                return (mesh, r);
            }
            GameObject Prop(string name)
            {
                var asset = ModelLibrary.Get("assets/models/props/" + name + ".glb");
                if (asset == null) return null;
                var go = new GameObject(name);
                go.transform.SetParent(g.holder.transform, false);
                asset.Instantiate(go.transform);
                foreach (var c in go.GetComponentsInChildren<Transform>(true)) c.gameObject.layer = root.layer;
                go.SetActive(false);
                return go;
            }
            g.kunai = Prop("kroakusKunai");
            g.crescent = Prop("kroakusCrescent");
            g.fly = Prop("kroakusFly");
            // one link: a rounded loop, 1 long
            const int N = 10, K = 5;
            g.ringP = new Vector3[N * K];
            g.ringN = new Vector3[N * K];
            var tr = new List<int>();
            for (int i = 0; i < N; i++)
                for (int j = 0; j < K; j++)
                {
                    float a = i * Mathf.PI * 2 / N, b = j * Mathf.PI * 2 / K;
                    var o = new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(a) * Mathf.Cos(b), Mathf.Sin(b));
                    g.ringP[i * K + j] = new Vector3(Mathf.Cos(a) * 0.38f, Mathf.Sin(a) * 0.22f, 0) + o * 0.12f;
                    g.ringN[i * K + j] = o;
                    int p = i * K + j, q = (i + 1) % N * K + j, r = i * K + (j + 1) % K, s = (i + 1) % N * K + (j + 1) % K;
                    tr.AddRange(new[] { p, q, r, q, s, r });
                }
            g.ringT = tr.ToArray();
            var sw = new GameObject("Chain sweep") { layer = root.layer };
            sw.transform.SetParent(g.holder.transform, false);
            g.sweep = sw.AddComponent<TrailRenderer>();
            g.light = Mats.Glow(Color.white);
            g.sweep.sharedMaterial = g.light;
            g.sweep.time = 0.13f;
            g.sweep.minVertexDistance = 0.05f;
            g.sweep.widthCurve = new AnimationCurve(new Keyframe(0, 0), new Keyframe(0.22f, 1), new Keyframe(1, 0)); // (pointed at both ends)
            g.sweep.startColor = new Color(1, 1, 1, 0.75f);
            g.sweep.endColor = new Color(0.75f, 1, 0.85f, 0);
            g.sweep.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            g.sweep.emitting = false;
            Transform B(string n) => bones.TryGetValue(Clean(n), out var b) ? b : null;
            g.kunaiBone = B("kunai");
            g.crescentBone = B("crescent");
            g.head = B("head");
            g.jaw = B("jaw");
            g.eyeL = B("ball.l");
            g.eyeR = B("ball.r");
            return g;
        }

        void HideKroGear() // (KO'd, or gone in smoke)
        {
            if (kro == null) return;
            kro.chainR.enabled = kro.tongueR.enabled = false;
            foreach (var go in new[] { kro.kunai, kro.crescent, kro.fly }) if (go != null) go.SetActive(false);
            kro.sweep.emitting = kro.wasSwung = false;
        }

        void DestroyKroGear()
        {
            if (kro == null) return;
            foreach (var o in new Object[] { kro.chain, kro.tongue, kro.iron, kro.pink, kro.light, kro.holder }) if (o != null) Object.Destroy(o);
            kro = null;
        }

        // His own faces, over the ones everybody has: how fast he gets there, or 0 for the usual one. An old master: he goes quiet and
        // narrow-eyed before he strikes, and a frog: his eyes sink as he swallows.
        float KroakusFace(Fighter f, MoveDef m, float time)
        {
            float t = f.stateFrame;
            switch (f.move)
            {
                case "dashGrab": // the tongue: a gape, held while it's out, snapped shut as it comes home
                    if (t < 6) { Focus(0.7f); return 0.4f; }
                    if (t < 18) { F(Jaw, 1.25f); F(BrowUp, 0.7f); F(LipUp, 0.3f); Lids(-0.1f); return 0.8f; }
                    F(BrowDown, 0.4f); Lids(0.3f);
                    return 0.4f;
                case "nspecial": // drawing a line on them: one eye shut along the blade
                    F(BrowDown, 0.9f); faceTo[LidL] = 0.9f; faceTo[LidR] = 0.12f; F(BrowCock, 0.5f);
                    return 0.3f;
                case "dspecial": // gone already
                    F(Smile, 0.3f); Lids(0.55f);
                    return 0.4f;
                case "breaker": case "thousandCuts":
                    if (t < 12) { Lids(0.75f); return 0.3f; } // eyes nearly closed, then wide open and cold
                    if (f.move == "thousandCuts" && t >= 90)
                    {
                        if (t < 176) { Lids(0.62f); F(BrowDown, 0.6f); return 0.4f; } // the signs: all in his hands
                        if (t < 220) { F(BrowDown, 0.7f); Lids(-0.15f); return 0.5f; } // up at what he has called
                        if (t < 246) { F(Jaw, 0.9f); F(BrowDown, 1.2f); F(LipUp, 0.4f); Lids(-0.1f); return 0.8f; } // down with it, a shout
                        F(BrowDown, 0.5f); Lids(t < 270 ? 0.7f : 0.2f);
                        return 0.4f;
                    }
                    if (f.hitVictims.Count == 0 && t < 48) { F(BrowDown, 1.1f); F(LipDown, 0.3f); Lids(0.1f); return 0.5f; }
                    return 0;
                case "tauntUp": // the crescent on one finger: he watches it, brow up, and is quite pleased
                    if (t < 26) { Focus(0.4f); return 0.2f; }
                    F(Smile, 0.9f); F(BrowCock, 1); F(Cheek, 0.4f); Lids(0.22f);
                    return 0.15f;
                case "tauntDown": // the bow: eyes closed all the way down, and a smile coming up
                    if (t > 24 && t < 82) { Lids(1); F(BrowUp, 0.25f); F(Smile, 0.15f); return 0.2f; }
                    F(Smile, 0.35f); Lids(0.15f);
                    return 0.15f;
                case "tauntSide": // knives rubbed together: a slow grin at whoever's next
                    F(BrowDown, 0.8f); F(Smile, Mathf.Clamp01(t / 50)); F(LipUp, t > 60 ? 0.6f : 0.2f); F(Cheek, 0.5f); Lids(0.35f);
                    return 0.15f;
                case "tauntLeft": // the fly
                    if (t < 50) { F(BrowUp, 0.5f); F(BrowCock, 0.7f); F(Narrow, 0.3f); Lids(0.02f); return 0.2f; } // now where has it...
                    if (t < 57) { F(BrowDown, 0.9f); F(Iris, 0.7f); return 0.5f; }
                    if (t < 66) { F(Jaw, 1.3f); F(BrowUp, 0.8f); Lids(-0.15f); return 0.9f; }
                    if (t < 86) { Lids(1); F(Cheek, 0.9f); F(BrowDown, 0.3f); F(Jaw, 0.10f + (PostFxCalm ? 0 : 0.10f * Mathf.Sin(time * 22))); return 0.5f; } // down it goes, eyes and all
                    F(Smile, 1); F(BrowUp, 0.4f); Lids(0.4f);
                    return 0.15f;
            }
            return 0;
        }
    }
}
