// =============================================================================
// EffectsView.Darwin.cs - Darwin's banana shield and his anti-gravity boots, drawn from the sim (Sim/Engine/Darwin.cs):
//   * the projector tumbling out of his hand, then the wall of light standing on it: a tall panel of banana-yellow hexagons, turned a
//     little to the camera, that ripples where it's hit, goes from yellow to red as it wears and bursts into shards
//   * cyan rings and sparks under his soles while the boots are on, a ring where they take hold
// Presentation only.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        static readonly Color BnYellow = new Color(1f, 0.83f, 0.16f), BnRed = new Color(1f, 0.25f, 0.12f), BtCyan = new Color(0.25f, 0.85f, 1f);
        class WardShow { public GameObject go; public Transform model, panel; public Material face, edge; public float hit; }
        readonly Dictionary<int, WardShow> wards = new Dictionary<int, WardShow>();
        static Mesh wardFace, wardEdge;
        const float WardWide = 13; // (how deep it is, toward the camera)

        static Mesh Lines(string name, List<(Vector2 a, Vector2 b)> lines, float w)
        {
            var v = new List<Vector3>();
            var t = new List<int>();
            foreach (var (a, b) in lines)
            {
                Vector2 n = new Vector2(a.y - b.y, b.x - a.x).normalized * w * 0.5f;
                int i = v.Count;
                v.Add(a + n); v.Add(b + n); v.Add(b - n); v.Add(a - n);
                t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3, i, i + 2, i + 1, i, i + 3, i + 2 }); // (seen from both sides)
            }
            var m = new Mesh { name = name };
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        static void WardMeshes(float h)
        {
            if (wardFace != null) return;
            float w = WardWide * 0.5f;
            wardFace = new Mesh { name = "banana shield", vertices = new[] { new Vector3(-w, 0, 0), new Vector3(-w, h, 0), new Vector3(w, h, 0), new Vector3(w, 0, 0) }, triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 } };
            wardFace.RecalculateBounds();
            var l = new List<(Vector2, Vector2)>();
            const float R = 2.1f;
            float dx = R * 1.5f, dy = R * Mathf.Sqrt(3);
            for (int c = -3; c <= 3; c++)
                for (float y = dy * 0.5f + (c & 1) * dy * 0.5f; y < h; y += dy)
                {
                    Vector2 P(int k) { float a = k * 60 * Mathf.Deg2Rad; return new Vector2(Mathf.Clamp(c * dx + Mathf.Cos(a) * R, -w, w), Mathf.Clamp(y + Mathf.Sin(a) * R, 0, h)); }
                    for (int k = 0; k < 3; k++) { var a = P(k); var b = P(k + 1); if ((a - b).sqrMagnitude > 0.04f) l.Add((a, b)); }
                }
            for (int k = 0; k < 3; k++) // the frame, thick
            {
                float o = k * 0.22f;
                l.Add((new Vector2(-w + o, o), new Vector2(-w + o, h - o))); l.Add((new Vector2(w - o, o), new Vector2(w - o, h - o)));
                l.Add((new Vector2(-w + o, h - o), new Vector2(w - o, h - o))); l.Add((new Vector2(-w + o, o), new Vector2(w - o, o)));
            }
            wardEdge = Lines("banana shield lines", l, 0.24f);
        }

        void ClearDarwin()
        {
            foreach (var d in wards.Values) if (d.go != null) Object.Destroy(d.go);
            wards.Clear();
        }

        void DarwinLoops(SimWorld w)
        {
            foreach (var kv in wards) // (nobody's any more: he's been swapped for someone else)
                if (kv.Value.go != null && kv.Value.go.activeSelf && (FxFighter(kv.Key) is not Fighter own || GameData.Character(own)?.ward == null)) kv.Value.go.SetActive(false);
            foreach (var f in w.fighters)
            {
                var def = GameData.Character(f);
                if (def?.ward != null) ShowWard(w, f, def.ward);
                if (def?.boots == null || !f.bootsOn || f.hitlag > 0) continue;
                bool last = f.bootsLeft < 90 && w.frame / 5 % 2 == 0; // (they gutter before they give out)
                if (last) continue;
                foreach (var b in new[] { "foot.l", "foot.r" })
                    if (bonePos?.Invoke(f.port, b) is Vector3 at)
                    {
                        KeepFancy("boot:" + f.port + b, VGlow, Vector4.zero, new Color(BtCyan.r, BtCyan.g, BtCyan.b, 0.55f), new Vector3(at.x, at.y, -2.4f), 0, Vector2.one * 7);
                        if (f.move == def.boots.fly && w.frame % 7 == (b == "foot.l" ? 0 : 3)) EchoRing(at.x, at.y, 1.5f, 5.5f, BtCyan, 14, true);
                    }
                if (w.frame % 3 == 0) Sparks((float)f.x + Random.Range(-3f, 3f), (float)(f.y + def.ecbH * (f.move == def.boots.fly || f.move == def.boots.roof ? 0.95 : 0.5)), BtCyan, 1, 0.6f, 14);
            }
        }

        void ShowWard(SimWorld w, Fighter f, WardSpec s)
        {
            wards.TryGetValue(f.port, out var d);
            if (f.wardOn == 0) { if (d?.go != null && d.go.activeSelf) d.go.SetActive(false); return; }
            if (d?.go == null)
            {
                WardMeshes((float)s.h);
                d = new WardShow { go = new GameObject("banana shield") };
                d.go.transform.SetParent(root, false);
                var asset = ModelLibrary.Get("assets/models/props/dar_projector.glb");
                if (asset != null)
                {
                    d.model = asset.Instantiate(d.go.transform).transform;
                    d.model.localScale = Vector3.one * 22;
                }
                d.panel = new GameObject("panel").transform;
                d.panel.SetParent(d.go.transform, false);
                Material Part(Mesh m, Color c)
                {
                    var g = new GameObject(m.name);
                    g.transform.SetParent(d.panel, false);
                    g.AddComponent<MeshFilter>().sharedMesh = m;
                    var r = g.AddComponent<MeshRenderer>();
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    return r.sharedMaterial = Mats.Unlit(c, m == wardEdge);
                }
                d.face = Part(wardFace, BnYellow);
                d.edge = Part(wardEdge, BnYellow);
                wards[f.port] = d;
            }
            if (!d.go.activeSelf) { d.go.SetActive(true); d.hit = 0; }
            float up = f.wardOn == 2 ? Mathf.Clamp01(f.wardAge / (float)s.rise) : 0, worn = 1 - Mathf.Clamp01((float)(f.wardHp / s.hp));
            d.go.transform.localPosition = new Vector3((float)f.wardX, (float)f.wardY, 0);
            if (d.model != null)
            {
                d.model.localRotation = f.wardOn == 1 ? Quaternion.Euler(0, 0, -f.wardFace * f.wardAge * 19f) : Quaternion.identity;
                d.model.localPosition = f.wardOn == 1 ? Vector3.up * 1.5f : Vector3.zero;
            }
            d.panel.gameObject.SetActive(up > 0);
            if (up <= 0) return;
            d.hit = Mathf.Max(0, d.hit - 0.08f);
            float pop = up < 1 ? up * (2 - up) : 1;
            d.panel.localRotation = Quaternion.Euler(0, 62 * f.wardFace, 0);
            d.panel.localPosition = new Vector3(d.hit > 0 ? Mathf.Sin(w.frame * 2.1f) * d.hit * 0.8f : 0, 2.2f, 0);
            d.panel.localScale = new Vector3(0.25f + 0.75f * pop, pop * 0.92f, 1);
            var c = Color.Lerp(BnYellow, BnRed, worn);
            float flick = worn > 0.6f && w.frame / 4 % 3 == 0 ? 0.55f : 1;
            d.face.SetColor("_Color", new Color(c.r, c.g, c.b, (0.20f + 0.5f * d.hit) * flick));
            d.edge.SetColor("_Color", new Color(c.r, c.g, c.b, (0.75f + 0.25f * Mathf.Sin(w.frame * 0.12f)) * flick));
            if (w.frame % 14 == 0) Sparks((float)f.wardX, (float)f.wardY + Random.Range(4f, (float)s.h), c, 1, 0.4f, 16);
        }

        bool DarwinEvent(SimWorld w, SimEvent e)
        {
            float x = (float)e.x, y = (float)e.y;
            switch (e.type)
            {
                case "wardUp":
                    Dust(x, y, 6, 4);
                    EchoRing(x, y + 0.4f, 2, 12, BnYellow, 14, true);
                    Flash(x, y + 12, BnYellow, 22, 9, 0.5f);
                    return true;
                case "wardHit":
                    if (wards.TryGetValue(e.port, out var d)) d.hit = 1;
                    EchoRing(x, y, 1, 9, BnYellow, 12);
                    Sparks(x, y, BnYellow, 7, 1.4f, 16);
                    return true;
                case "wardBreak":
                    Flash(x, y, Color.white, 30, 7, 0.8f);
                    EchoRing(x, y, 4, 24, BnRed, 16);
                    for (int i = 0; i < 6; i++) Sparks(x, y + (i - 2.5f) * 4.4f, i % 2 == 0 ? BnYellow : BnRed, 7, 2.2f, 26);
                    for (int i = 0; i < (lowFx ? 6 : 16); i++) WardShard(x, y + Random.Range(-11f, 11f));
                    return true;
                case "wardReady":
                    KitBurst("ring", x, y, 8, 1, true);
                    return true;
                case "bootsOn":
                case "bootsGrip":
                    EchoRing(x, y, 2, e.type == "bootsOn" ? 16 : 11, BtCyan, 14, e.id == "roof");
                    Sparks(x, y, BtCyan, 10, 1.5f, 18);
                    return true;
                case "bootsStep": EchoRing(x, y, 0.8f, 4.5f, BtCyan, 10, true); return true;
                case "bootsOff": Sparks(x, y, BtCyan, e.level > 0 ? 5 : 12, 1.1f, 18); return true;
                case "wardToss": case "wardLost": return true;
            }
            return false;
        }

        // One pane of the broken wall, thrown off spinning.
        static Mesh wardShard;
        void WardShard(float x, float y)
        {
            if (wardShard == null)
            {
                wardShard = new Mesh { name = "shield shard", vertices = new[] { new Vector3(-0.5f, -0.3f, 0), new Vector3(0.1f, 0.6f, 0), new Vector3(0.55f, -0.1f, 0) }, triangles = new[] { 0, 1, 2, 0, 2, 1 } };
                wardShard.RecalculateNormals();
                wardShard.RecalculateBounds();
            }
            var v = new Vector3(Random.Range(-1.3f, 1.3f), Random.Range(-0.2f, 1.6f), Random.Range(-0.4f, 0.1f));
            var turn = Quaternion.Euler(Random.Range(0f, 360f), Random.Range(0f, 360f), 0);
            var spin = new Vector3(Random.Range(-14f, 14f), Random.Range(-14f, 14f), Random.Range(-9f, 9f));
            float size = Random.Range(1.6f, 3.6f);
            MeshFx(wardShard, new Color(BnYellow.r, BnYellow.g, BnYellow.b, 0.85f), false, 38, (fx, t) =>
            {
                float f = t * 38;
                fx.go.transform.localPosition = new Vector3(x, y, -2) + v * f + Vector3.down * 0.045f * f * f;
                fx.go.transform.localRotation = turn * Quaternion.Euler(spin * f);
                fx.go.transform.localScale = Vector3.one * size * (1 - t * t);
            });
        }
    }
}
