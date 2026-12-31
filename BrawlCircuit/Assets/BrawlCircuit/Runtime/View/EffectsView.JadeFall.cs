// =============================================================================
// EffectsView.JadeFall.cs - the end of Thousand Cuts (rules: Sim/Engine/Kroakus.cs, ThousandCuts; model: props/kroakusJadeKunai.glb,
// tools/fighters/kroakus/props.py): the seal behind him that fills up sign by sign, the circle the giant kunai of jade comes out of, its fall,
// the strike, the cracks of light, and the burst. Drawn from the sim's state; the one-shots are events. Presentation only.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Render;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        const float KunaiLong = 60, KunaiWait = 40; // its length; how far over their feet its point waits
        class JadeFall { public GameObject go; public Transform kunai, seal, circle; public Material sealMat, circleMat, shellMat; public readonly List<Material> marks = new List<Material>(); }
        readonly Dictionary<int, JadeFall> jadeFalls = new Dictionary<int, JadeFall>();
        static Mesh sealRing, sealCircle, jadeShard;
        static Mesh[] sealMarks;

        static void RoundLine(List<(Vector2, Vector2)> l, float r, int n)
        {
            for (int i = 0; i < n; i++) l.Add((Turn(Vector2.up, 360f * i / n) * r, Turn(Vector2.up, 360f * (i + 1) / n) * r));
        }

        static void StarLine(List<(Vector2, Vector2)> l, float r, int n, int skip, float turn = 0)
        {
            for (int i = 0; i < n; i++) l.Add((Turn(Vector2.up, turn + 360f * i / n) * r, Turn(Vector2.up, turn + 360f * (i + skip) / n) * r));
        }

        // All a unit across from the middle. The marks: our own, one a sign (a leaf, waves, a gate, an eye, a peak, a blade), read from nothing.
        static void SealMeshes()
        {
            if (sealRing != null) return;
            var l = new List<(Vector2, Vector2)>();
            RoundLine(l, 1, 48); RoundLine(l, 0.90f, 48); RoundLine(l, 0.52f, 36);
            sealRing = Lines("jade seal", l, 0.022f);
            l.Clear();
            RoundLine(l, 1, 56); RoundLine(l, 0.92f, 56); RoundLine(l, 0.45f, 36); StarLine(l, 0.92f, 6, 2); StarLine(l, 0.45f, 3, 1, 60);
            for (int i = 0; i < 24; i++) l.Add((Turn(Vector2.up, 15 * i) * 0.92f, Turn(Vector2.up, 15 * i) * 1));
            sealCircle = Lines("jade circle", l, 0.026f);
            var m = new[]
            {
                new[] { 0f, 1, .6f, 0, .6f, 0, 0, -1, 0, -1, -.6f, 0, -.6f, 0, 0, 1, 0, 1, 0, -1 },
                new[] { -1f, .5f, -.3f, .9f, -.3f, .9f, .3f, .4f, .3f, .4f, 1, .8f, -1, -.3f, -.3f, .1f, -.3f, .1f, .3f, -.4f, .3f, -.4f, 1, 0 },
                new[] { -1f, .8f, 1, .8f, -.8f, .3f, .8f, .3f, -.6f, .8f, -.6f, -1, .6f, .8f, .6f, -1 },
                new[] { -1f, 0, 0, .7f, 0, .7f, 1, 0, 1, 0, 0, -.7f, 0, -.7f, -1, 0, 0, .3f, 0, -.3f },
                new[] { -1f, -.7f, 0, 1, 0, 1, 1, -.7f, 1, -.7f, -1, -.7f, -.4f, -.7f, 0, .1f, 0, .1f, .4f, -.7f },
                new[] { 0f, -1, .45f, .3f, .45f, .3f, -.45f, .3f, -.45f, .3f, 0, -1, 0, .3f, 0, 1, -.3f, .75f, .3f, .75f },
            };
            sealMarks = new Mesh[m.Length];
            for (int k = 0; k < m.Length; k++)
            {
                l.Clear();
                for (int i = 0; i + 3 < m[k].Length; i += 4) l.Add((new Vector2(m[k][i], m[k][i + 1]), new Vector2(m[k][i + 2], m[k][i + 3])));
                sealMarks[k] = Lines("jade mark " + k, l, 0.24f);
            }
            jadeShard = new Mesh { name = "jade shard", vertices = new[] { new Vector3(0, 1, 0), new Vector3(0.42f, 0.1f, 0), new Vector3(0.1f, -0.9f, 0), new Vector3(-0.34f, -0.1f, 0) }, triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 } };
            jadeShard.RecalculateNormals();
            jadeShard.RecalculateBounds();
        }

        static Material SealPart(Transform on, Mesh m, out Transform t)
        {
            var g = new GameObject(m.name);
            t = g.transform;
            t.SetParent(on, false);
            g.AddComponent<MeshFilter>().sharedMesh = m;
            var r = g.AddComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return r.sharedMaterial = Mats.Unlit(Jade, true);
        }

        JadeFall MakeJadeFall()
        {
            SealMeshes();
            var j = new JadeFall { go = new GameObject("jade fall") };
            j.go.transform.SetParent(root, false);
            j.sealMat = SealPart(j.go.transform, sealRing, out j.seal);
            j.circleMat = SealPart(j.go.transform, sealCircle, out j.circle);
            for (int i = 0; i < sealMarks.Length; i++)
            {
                j.marks.Add(SealPart(j.seal, sealMarks[i], out var t));
                var at = Turn(Vector2.up, -60 * i) * 0.71f;
                t.localPosition = new Vector3(at.x, at.y, 0);
                t.localScale = Vector3.one * 0.125f;
            }
            j.kunai = new GameObject("jade kunai").transform;
            j.kunai.SetParent(j.go.transform, false);
            var asset = ModelLibrary.Get("assets/models/props/kroakusJadeKunai.glb");
            if (asset != null)
            {
                Mats.GlowParts(asset.Instantiate(j.kunai));
                var shell = asset.Instantiate(j.kunai); // (once more, a little bigger, as light: it glows from inside)
                shell.transform.localScale = new Vector3(1.16f, 1.02f, 1.5f);
                shell.transform.localPosition = new Vector3(0, -0.01f, 0);
                j.shellMat = Mats.Unlit(new Color(Jade.r, Jade.g, Jade.b, 0.3f), true);
                foreach (var r in shell.GetComponentsInChildren<Renderer>(true))
                {
                    var ms = r.sharedMaterials;
                    for (int i = 0; i < ms.Length; i++) ms[i] = j.shellMat;
                    r.sharedMaterials = ms;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            return j;
        }

        void JadeFalls(SimWorld w)
        {
            foreach (var kv in jadeFalls) // (off unless someone is at it this tick)
                if (kv.Value.go != null && kv.Value.go.activeSelf && !(FxFighter(kv.Key) is Fighter o && Falling(o, out _))) kv.Value.go.SetActive(false);
            foreach (var f in w.fighters)
            {
                if (!Falling(f, out var k)) continue;
                if (!jadeFalls.TryGetValue(f.port, out var j) || j.go == null) jadeFalls[f.port] = j = MakeJadeFall();
                if (!j.go.activeSelf) j.go.SetActive(true);
                int t = f.stateFrame;
                float h = (float)GameData.Character(f).height, x = (float)f.aimX, land = (float)f.aimY, still = PostFx.reducedMotion ? 0 : 1;
                // the seal behind him: a mark lights with every sign, all of them burn at the last
                float open = Mathf.Clamp01((t - k.fallSigns[0] + 8) / 10f), shut = Mathf.Clamp01((t - k.fallDrop) / 8f);
                j.seal.gameObject.SetActive(open > 0 && shut < 1);
                j.seal.localPosition = new Vector3((float)f.x, (float)f.y + h * 0.55f, 7);
                j.seal.localRotation = Quaternion.Euler(0, 0, still * t * 0.5f);
                j.seal.localScale = Vector3.one * h * 0.95f * (open * (2 - open)) * (1 + shut * 0.5f);
                j.sealMat.SetColor("_Color", new Color(Jade.r, Jade.g, Jade.b, 0.75f * (1 - shut)));
                for (int i = 0; i < j.marks.Count; i++)
                {
                    float since = i < k.fallSigns.Length ? t - k.fallSigns[i] : -1;
                    var c = Color.Lerp(Color.white, Jade, since / 14f);
                    j.marks[i].SetColor("_Color", since < 0 ? new Color(Jade.r, Jade.g, Jade.b, 0.12f * open) : new Color(c.r, c.g, c.b, 1 - shut));
                }
                // the circle it comes out of, lying flat over their head
                float up = Mathf.Clamp01((t - k.fallSummon) / 14f), gone = Mathf.Clamp01((t - k.fallDrop) / 12f), top = land + KunaiWait + KunaiLong + 3;
                j.circle.gameObject.SetActive(up > 0 && gone < 1);
                j.circle.localPosition = new Vector3(x, top, 4);
                j.circle.localRotation = Quaternion.Euler(72, 0, 0) * Quaternion.Euler(0, 0, still * t * 2.2f);
                j.circle.localScale = Vector3.one * 22 * (up * (2 - up)) * (1 + gone * 0.6f);
                j.circleMat.SetColor("_Color", new Color(JadePale.r, JadePale.g, JadePale.b, 0.9f * (1 - gone)));
                // the kunai: drawn down out of the circle, waiting, then on them
                float born = Mathf.Clamp01((t - k.fallSummon - 6) / 24f), fall = Mathf.Clamp01((t - k.fallDrop) / (float)Mathf.Max(1, k.fallStrike - k.fallDrop));
                bool here = born > 0 && t < k.fallBurst;
                j.kunai.gameObject.SetActive(here);
                if (!here) continue;
                born = born * born * (3 - 2 * born);
                bool stuck = t >= k.fallStrike;
                float back = 4 * Mathf.Clamp01((t - k.fallDrop + 14) / 10f) * (1 - fall); // (drawn up a little before it goes)
                float tip = Mathf.Lerp(land + KunaiWait + back, land - 7, fall * fall) + (1 - born) * KunaiLong;
                float worn = stuck ? (t - k.fallStrike) / (float)(k.fallBurst - k.fallStrike) : 0;
                float rock = still * (stuck ? Mathf.Sin(t * 2.3f) * (4f * Mathf.Exp(-(t - k.fallStrike) * 0.18f) + worn * worn * 1.2f) : 0);
                j.kunai.localPosition = new Vector3(x, tip, 5);
                j.kunai.localRotation = Quaternion.Euler(0, still * (stuck || fall > 0 ? 0 : (1 - born) * 540), rock);
                j.kunai.localScale = new Vector3(KunaiLong, KunaiLong * Mathf.Max(0.02f, born), KunaiLong);
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * (0.22f + worn * 0.9f));
                j.shellMat?.SetColor("_Color", Color.Lerp(new Color(Jade.r, Jade.g, Jade.b, 0.22f + 0.16f * pulse), new Color(1, 1, 1, 0.85f), Mathf.Max(worn * worn, 1 - born)));
                KeepFancy("jade:" + f.port, VGlow, Vector4.zero, new Color(Jade.r, Jade.g, Jade.b, 0.30f + 0.12f * pulse + 0.3f * worn), new Vector3(x, tip + KunaiLong * 0.42f, 6), 0, new Vector2(44, 78) * (0.6f + 0.4f * born + 0.3f * worn));
                if (fall > 0 && !stuck)
                    for (int i = -1; i <= 1; i++) Streak(x + i * 6, tip + KunaiLong * 0.8f, Vector2.up, 34, i == 0 ? 2.4f : 1.2f, i == 0 ? Color.white : Jade, 9);
                else if (w.frame % (stuck ? 2 : 3) == 0)
                {
                    float a = Random.value * Mathf.PI * 2, r = stuck ? 5 : 17; // (light drawn in to it; then leaking out of it)
                    Sparks(x + Mathf.Cos(a) * r, tip + KunaiLong * Random.Range(0.1f, 0.8f), stuck ? JadePale : Jade, 1, stuck ? 1.8f : 0.5f, 18);
                }
                if (stuck && t % 8 == 0) FloorCrack(x, land, 6 + worn * 9);
            }
        }

        static bool Falling(Fighter f, out KroakusSpec k)
        {
            k = GameData.Character(f)?.kroakus;
            return k != null && f.IsActive && f.state == FState.SPECIAL && f.move == k.cutsMove && f.stateFrame >= k.fallAbove && f.stateFrame <= k.fallBurst + 8 && k.fallSigns.Length > 0;
        }

        bool JadeEvent(SimEvent e, float x, float y, float h)
        {
            switch (e.type)
            {
                case "kroAbove": return true;
                case "kroSign":
                    Flash(x, y, JadePale, h * 0.42f, 7, 0.7f);
                    Ring(x, y, JadePale, h * 0.5f, 9);
                    Sparks(x, y, Jade, 6, 1.6f, 14);
                    return true;
                case "kroSummon":
                    Flash(x, y + KunaiWait + KunaiLong, JadePale, 34, 12, 0.8f);
                    shakeRequest = Mathf.Max(shakeRequest, 1.5f);
                    return true;
                case "kroDrop":
                    ShockRing(x, y + KunaiWait + KunaiLong, 26, 12, Jade, true);
                    return true;
                case "kroStrike":
                    Flash(x, y + 6, Color.white, h * 1.5f, 7, 0.9f);
                    ShockRing(x, y + 0.5f, h * 2.2f, 18, Color.white, true);
                    ShockRing(x, y + 0.5f, h * 1.5f, 24, Jade, true);
                    FloorCrack(x, y, 15);
                    Dust(x, y, 14, 14);
                    Debris(x, y, 14, 1.2f, 1.7f);
                    BurstSparks(x, y + 3, JadePale, 18, 4.2f, Vector2.up, 0.5f, 22, 1.5f);
                    shakeRequest = Mathf.Max(shakeRequest, 7);
                    return true;
                case "kroBurst":
                    Flash(x, y + 16, Color.white, h * 2.6f, 9, 0.95f);
                    Flash(x, y + 16, Jade, h * 4.2f, 20, 0.6f);
                    ShockRing(x, y + 0.5f, h * 3.4f, 22, Jade, true);
                    Ring(x, y + 16, JadePale, h * 2.4f, 18);
                    Ring(x, y + 16, Jade, h * 3.2f, 26);
                    FloorCrack(x, y, 20);
                    Dust(x, y, 16, 18);
                    for (int i = 0; i < 9; i++) Streak(x, y + 12, Turn(Vector2.up, -100 + 25 * i), h * Random.Range(1.6f, 2.6f), 2.2f, i % 2 == 0 ? Color.white : Jade, 12);
                    BurstSparks(x, y + 14, JadePale, 26, 5, Vector2.up, 0.15f, 30, 1.7f);
                    SealMeshes();
                    for (int i = 0; i < (lowFx ? 14 : 34); i++)
                    {
                        var from = new Vector3(x + Random.Range(-4f, 4f), y + Random.Range(2f, KunaiLong * 0.85f), -4 + Random.Range(-3f, 3f));
                        var v = new Vector3((from.x - x) * 0.34f + Random.Range(-1.5f, 1.5f), Random.Range(0.6f, 3.0f), 0);
                        float size = Random.Range(1.2f, 4.2f), spin = Random.Range(-16f, 16f), turn = Random.value * 360;
                        int life = Random.Range(34, 62);
                        var c = i % 3 == 0 ? JadePale : i % 3 == 1 ? Jade : new Color(0.12f, 0.62f, 0.36f);
                        MeshFx(jadeShard, c, false, life, (fx, t) =>
                        {
                            float n = t * life;
                            fx.go.transform.localPosition = from + v * n * (1 - 0.35f * t) + Vector3.down * 0.055f * n * n;
                            fx.go.transform.localRotation = Quaternion.Euler(n * spin * 0.7f, n * spin, turn + n * spin * 0.5f);
                            fx.go.transform.localScale = Vector3.one * size * (1 - t * t * t);
                            fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 1 - t * t * t));
                        });
                    }
                    shakeRequest = Mathf.Max(shakeRequest, 10);
                    return true;
            }
            return false;
        }

        void ClearJadeFalls()
        {
            foreach (var j in jadeFalls.Values) if (j.go != null) Object.Destroy(j.go);
            jadeFalls.Clear();
        }
    }
}
