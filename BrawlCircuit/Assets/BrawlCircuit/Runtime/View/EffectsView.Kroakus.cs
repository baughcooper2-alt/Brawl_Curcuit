// =============================================================================
// EffectsView.Kroakus.cs - Master Kroakus's effects, drawn from the sim's state and events (Sim/Engine/Kroakus.cs):
//   * smoke: his bombs, the dodge he goes into and comes out of, and the faint curl of it that shows where he'll come out
//   * the aim of his launch (how far it will take him) and of his chain (how far it reaches)
//   * jade: the launch, the crescent called home, the cuts of Thousand Cuts
// (The chain, his tongue and the thrown blades themselves: FighterView.Kroakus.cs, ProjectilesView.cs.) Presentation only.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Render;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        public static readonly Color Jade = new Color(0.36f, 0.95f, 0.56f);
        static readonly Color JadePale = new Color(0.82f, 1f, 0.88f), KroOrange = new Color(1f, 0.46f, 0.16f),
            KroSmokeLit = new Color(0.90f, 0.93f, 0.91f), KroSmokeShade = new Color(0.60f, 0.70f, 0.67f);

        class KroAim { public LineRenderer glow, core, head; }
        readonly Dictionary<int, KroAim> kroAims = new Dictionary<int, KroAim>();

        // One-shots; true if the event is fully handled here.
        bool KroakusEvent(SimWorld w, SimEvent e)
        {
            float x = (float)e.x, y = (float)e.y, dx = (float)e.dx, dy = (float)e.dy, h = HeightOf(e.port);
            if (JadeEvent(e, x, y, h)) return true; // (EffectsView.JadeFall.cs)
            switch (e.type)
            {
                case "kroSmoke": Bomb(x + dx, y + dy, h * 0.95f * Mathf.Max(0.5f, (float)e.r)); return true;
                case "smokeIn": Bomb(x, y, h * 1.05f); return true;
                case "smokeOut":
                    Bomb(x, y, h * 0.95f);
                    Flash(x, y, JadePale, h * 0.5f, 9, 0.6f);
                    return true;
                case "bladeSnap": // gone from where it was in a puff
                    Smoke(x, y, 9);
                    Sparks(x, y, JadePale, 5, 1.1f, 12);
                    return true;
                case "bladeRecall":
                    Ring(x, y, Jade, 9, 12);
                    for (int i = 0; i < 3; i++) Streak(x, y, Turn(Vector2.right, 60 * i + 20), 13, 0.7f, JadePale, 8);
                    return true;
                case "bladeLaunch":
                {
                    var d = new Vector2(dx, dy).normalized;
                    ShockCones(x, y, d, h, 0.8f, Jade);
                    float far = Mathf.Clamp((float)e.level * 0.5f, 14, 60);
                    Streak(x, y, d, far, 2.0f, Jade, 11);
                    Streak(x, y, d, far, 0.8f, Color.white, 9);
                    shakeRequest = Mathf.Max(shakeRequest, 1.5f);
                    return true;
                }
                case "kroLaunch": Dust(x, y - dy, 3, 5); return true;
                case "kroDust": Dust(x + dx, y + dy, 6, 6); Debris(x + dx, y + dy, 4, 0.7f, 0.9f); return true;
                case "kroCrash": // down his own chain into the floor
                    ShockRing(x + dx, y + dy, h * 1.5f, 16, Color.white, true);
                    FloorCrack(x + dx, y + dy, 9);
                    Dust(x + dx, y + dy, 10, 9);
                    Debris(x + dx, y + dy, 8, 1, 1.3f);
                    shakeRequest = Mathf.Max(shakeRequest, 4);
                    return true;
                case "kroCatch": // the crescent home into his hand
                    Flash(x + dx, y + dy, JadePale, h * 0.6f, 10);
                    Ring(x + dx, y + dy, Jade, h * 0.5f, 12);
                    Streak(x + dx, y + dy, new Vector2(1, 0.25f).normalized, h * 1.4f, 1.1f, Color.white, 8);
                    return true;
                case "counterReady" when FxFighter(e.port) is Fighter q && GameData.Character(q)?.kroakus != null: return true; // (no star: the smoke is all he gives away)
                case "wallCling": Dust(x, y, 3, 2.5f); return true;
                case "wallLeap": Dust(x, y, 5, 3); Debris(x, y, 3, 0.6f, 0.8f); return true;
                case "kroCut": Cut(x, y, h, e.level); return true;
                case "hook" when e.port >= 0 && FxFighter(e.port) is Fighter k && GameData.Character(k)?.kroakus != null:
                    Flash(x, y, Color.white, 6, 7, 0.8f);
                    Sparks(x, y, new Color(1, 0.92f, 0.7f), 7, 1.5f, 12);
                    return true;
            }
            return false;
        }

        // A smoke bomb: a quick ball of it, `size` across, thick enough to hide him for a moment.
        void Bomb(float x, float y, float size)
        {
            size = Mathf.Min(size, 21);
            int n = lowFx ? 8 : 20;
            for (int i = 0; i < n; i++)
            {
                // little puffs thrown out from the middle, stopping short and tearing apart at once: a cloud, not one round ball
                float a = (i + Random.value) / n * Mathf.PI * 2, far = Mathf.Sqrt(Random.value);
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.8f, 0);
                puffs.Add(new PuffBatch.Puff
                {
                    pos = new Vector3(x, y, -5 + Random.Range(-1.5f, 1.5f)) + d * size * 0.22f * far, vel = d * size * 0.045f * (0.3f + far), drag = 0.84f, rise = size * 0.003f,
                    size = size * Random.Range(0.09f, 0.17f), grow = 0.7f, life = Random.Range(16f, 30f), erodeFrom = Random.Range(0.10f, 0.35f),
                    lit0 = KroSmokeLit, lit1 = KroSmokeLit, shade0 = KroSmokeShade, shade1 = KroSmokeShade, spin = Random.Range(-0.03f, 0.03f),
                });
            }
            Sparks(x, y, KroOrange, 4, 1.4f, 10);
        }

        static Vector2 Turn(Vector2 v, float deg)
        {
            float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        // One of the thousand: a white line right through them, another way every time, thicker and longer towards the end.
        void Cut(float x, float y, float h, double n)
        {
            var d = Turn(Vector2.right, (float)n * 137.5f % 180 - 90);
            float k = 0.8f + (float)n * 0.045f;
            var off = new Vector2(-d.y, d.x) * h * 0.16f * Mathf.Sin((float)n * 2.4f);
            foreach (float way in new[] { 1f, -1f }) // (from the middle of them out both ways)
            {
                Streak(x + off.x, y + off.y, d * way, h * 1.15f * k, 2.2f * k, Jade, 11);
                Streak(x + off.x, y + off.y, d * way, h * 1.05f * k, 1.0f * k, Color.white, 9);
            }
            // the blade's own line, right across the picture, black at its heart; and the mark it leaves on them, there till the last one lands
            var mid = new Vector2(x + off.x, y + off.y);
            CutLine(mid, d, h * 5.2f, h * 0.20f, 12, Jade, false);
            CutLine(mid, d, h * 5.0f, h * 0.085f, 10, Color.white, false);
            var skin = new Vector2(x + h * 0.13f * Mathf.Sin((float)n * 5.1f), y + h * 0.26f * Mathf.Cos((float)n * 3.7f));
            if (n % 2 == 0) CutLine(skin, d, h * (0.38f + 0.05f * (float)(n % 3)), h * 0.026f, Mathf.Max(20, 104 - (int)n * 6), new Color(1f, 0.22f, 0.14f), true);
            Flash(mid.x, mid.y, JadePale, h * 0.9f, 5, 0.75f);
            BurstSparks(mid.x, mid.y, Color.white, 9, 3.6f, d, 0.12f, 14, 1.3f);
            BurstSparks(mid.x, mid.y, new Color(1f, 0.35f, 0.2f), 7, 2.8f, -d, 0.35f, 18, 1.2f);
            BurstSparks(x, y, JadePale, 4, 2.4f, d, 0.2f, 12, 1);
            if (n % 3 == 0) Smoke(x - d.x * h * 0.8f, y - d.y * h * 0.8f, 6);
            shakeRequest = Mathf.Max(shakeRequest, 2f);
        }

        // A cut: a line thin at both ends, there at once, then closing. (stay: a mark that holds and burns, and flares as it goes)
        static Mesh cutMesh;
        void CutLine(Vector2 at, Vector2 d, float length, float width, int life, Color c, bool stay)
        {
            if (cutMesh == null)
            {
                const int n = 12;
                var v = new Vector3[(n + 1) * 2];
                var t = new List<int>();
                for (int i = 0; i <= n; i++)
                {
                    float u = i / (float)n, half = 0.5f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(u * Mathf.PI)), 0.7f);
                    v[i * 2] = new Vector3(u - 0.5f, half, 0);
                    v[i * 2 + 1] = new Vector3(u - 0.5f, -half, 0);
                    if (i < n) t.AddRange(new[] { i * 2, i * 2 + 2, i * 2 + 1, i * 2 + 2, i * 2 + 3, i * 2 + 1, i * 2, i * 2 + 1, i * 2 + 2, i * 2 + 2, i * 2 + 1, i * 2 + 3 });
                }
                cutMesh = new Mesh { name = "cut", vertices = v, triangles = t.ToArray() };
                cutMesh.RecalculateNormals();
                cutMesh.RecalculateBounds();
            }
            float deg = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            MeshFx(cutMesh, c, true, life, (fx, t) =>
            {
                float open = stay ? (t > 0.88f ? 1 + (t - 0.88f) * 16 : 0.75f + 0.25f * Mathf.Sin(t * life * 0.5f)) : 1 - t * t;
                fx.go.transform.localPosition = new Vector3(at.x, at.y, stay ? -9 : -10);
                fx.go.transform.localRotation = Quaternion.Euler(0, 0, deg);
                fx.go.transform.localScale = new Vector3(length * (stay ? 1 : 0.55f + 0.45f * Mathf.Min(1, t * 5)), width * open, 1);
                fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, stay ? 1 - Mathf.Max(0, t - 0.94f) * 16 : 1 - t * t * t));
            });
        }

        // Thousand Cuts puts the lights out: the stage behind them goes dark, and comes back with the last blow.
        GameObject cutsNight; Material cutsNightMat; float cutsDark;
        void CutsNight(SimWorld w)
        {
            Fighter by = null;
            foreach (var f in w.fighters)
                if (f.IsActive && f.state == FState.SPECIAL && GameData.Character(f)?.kroakus is KroakusSpec k && f.stateFrame < k.fallBurst && f.move == k.cutsMove) by = f;
            cutsDark = Mathf.MoveTowards(cutsDark, by != null ? 0.86f : 0, by != null ? 0.09f : 0.07f);
            if (cutsDark <= 0) { if (cutsNight != null && cutsNight.activeSelf) cutsNight.SetActive(false); return; }
            if (cutsNight == null)
            {
                cutsNight = GameObject.CreatePrimitive(PrimitiveType.Quad);
                cutsNight.name = "cuts: the dark";
                Object.Destroy(cutsNight.GetComponent<Collider>());
                cutsNight.transform.SetParent(root, false);
                cutsNight.transform.localScale = new Vector3(1400, 900, 1);
                cutsNight.GetComponent<MeshRenderer>().sharedMaterial = cutsNightMat = Mats.Unlit(new Color(0.004f, 0.03f, 0.022f, 0), false);
                cutsNightMat.renderQueue = 2990;
            }
            cutsNight.SetActive(true);
            if (by != null) cutsNight.transform.localPosition = new Vector3((float)by.x, (float)by.y, 9);
            cutsNightMat.SetColor("_Color", new Color(0.004f, 0.03f, 0.022f, cutsDark));
        }

        void KroakusLoops(SimWorld w)
        {
            CutsNight(w);
            JadeFalls(w);
            foreach (var f in w.fighters)
            {
                var def = GameData.Character(f);
                var k = def?.kroakus;
                bool blade = k != null && f.IsActive && f.state == FState.SPECIAL && f.move == "nspecial" && f.loopFrames > 0;
                bool chain = k != null && f.IsActive && f.state == FState.SPECIAL && f.move == "uspecial" && f.stateFrame >= 3;
                if (!blade && !chain)
                {
                    if (kroAims.TryGetValue(f.port, out var off)) off.glow.enabled = off.core.enabled = off.head.enabled = false;
                    if (k == null || !f.IsActive) continue;
                }
                float h = (float)def.height;
                if (blade) Arrow(f, h, (float)SimWorld.BladeReach(k, f.loopFrames), Jade, f.loopFrames >= k.bladeHold ? 1 : Mathf.Clamp01(f.loopFrames / 60f), w.frame);
                else if (chain && def.projectiles.TryGetValue("kunai", out var pd)) Arrow(f, h, (float)(pd.speed * pd.life), KroOrange, 0.5f, w.frame);
                // blades first: the wind of it
                if (f.state == FState.SPECIAL && f.move == k.dash && f.hitlag == 0 && w.frame % 2 == 0)
                {
                    var d = new Vector2((float)f.aimX, (float)f.aimY);
                    var side = new Vector2(-d.y, d.x) * Random.Range(-0.35f, 0.35f) * h;
                    Streak((float)f.x + side.x - d.x * 6, (float)f.y + h * 0.45f + side.y - d.y * 6, d, Random.Range(10f, 18f), 0.6f, w.frame % 4 == 0 ? Jade : Color.white, 8);
                }
                if (f.smokeLeft > 0 && SimWorld.Vanished(f) && w.frame % 5 == 0) // where he'll come out: a wisp, no more
                {
                    float sx = (float)f.smokeX + Random.Range(-2.5f, 2.5f), sy = (float)f.smokeY + h * 0.4f;
                    Smoke(sx, sy, f.smokeLeft < 16 ? 7 : 4);
                }
            }
        }

        // From his chest along his aim, as far as it will go.
        void Arrow(Fighter f, float h, float reach, Color c, float strength, int frame)
        {
            if (!kroAims.TryGetValue(f.port, out var a) || a.glow == null)
                kroAims[f.port] = a = new KroAim { glow = SightLine("Kroakus aim P" + (f.port + 1), 4f), core = SightLine("Kroakus aim core P" + (f.port + 1), 1.1f), head = SightLine("Kroakus aim head P" + (f.port + 1), 9f) };
            var d = new Vector2((float)f.aimX, (float)f.aimY);
            d = d.sqrMagnitude < 0.01f ? new Vector2(f.facing, 0) : d.normalized;
            float sx = (float)f.x, sy = (float)f.y + h * 0.5f, near = h * 0.45f, far = Mathf.Max(near + 4, reach);
            Vector3 At(float q) => root.TransformPoint(new Vector3(sx + d.x * q, sy + d.y * q, -2.4f));
            float pulse = PostFx.reducedMotion ? 0 : 0.10f * Mathf.Sin(frame * 0.3f), al = 0.35f + 0.25f * strength + pulse;
            a.glow.enabled = a.core.enabled = a.head.enabled = true;
            a.glow.SetPosition(0, At(near)); a.glow.SetPosition(1, At(far - 7));
            a.core.SetPosition(0, At(near)); a.core.SetPosition(1, At(far - 7));
            a.head.SetPosition(0, At(far - 8)); a.head.SetPosition(1, At(far));
            float u = root.lossyScale.x;
            a.glow.startWidth = 1.2f * u; a.glow.endWidth = (3.2f + 2 * strength) * u;
            a.head.startWidth = (8 + 4 * strength) * u; a.head.endWidth = 0;
            a.head.numCapVertices = 0;
            a.glow.startColor = new Color(c.r, c.g, c.b, 0.05f); a.glow.endColor = new Color(c.r, c.g, c.b, al);
            a.core.startColor = new Color(1, 1, 1, 0.1f); a.core.endColor = new Color(1, 1, 1, 0.9f);
            a.head.startColor = a.head.endColor = Color.Lerp(c, Color.white, 0.35f);
        }

        const bool LowMotion = false;

        void ClearKroakus()
        {
            if (cutsNight != null) Object.Destroy(cutsNight);
            cutsNight = null; cutsDark = 0;
            ClearJadeFalls();
            foreach (var a in kroAims.Values) foreach (var l in new[] { a.glow, a.core, a.head }) if (l != null) Object.Destroy(l.gameObject);
            kroAims.Clear();
        }
    }
}
