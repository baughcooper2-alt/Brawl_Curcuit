// =============================================================================
// EffectsView.Genius.cs - what Darwin's supers look like (Sim/Engine/Genius.cs), and Koko's Swap Blast.
//
//   * BRAINSTORM: sums fly off his brain as the storm goes up; the cloud crackles, glows before each strike (a mark on the floor under it),
//     then a bolt.
//   * MIND SLAM: a ring closing on each marked rival; a thread of thought from his brain to whoever he's caught; the floor bursting.
//   * Swap Blast: a round burst with four jets, one off each barrel and claw.
// =============================================================================
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        static readonly string[] Sums = { "π", "Σ", "√x", "e²", "∞", "x²+y²", "Δv", "λ" };

        // A few sums drifting off his brain.
        void ThinkHard(float x, float y, float h, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("sum");
                go.transform.SetParent(root, false);
                var tm = go.AddComponent<TextMesh>();
                tm.text = Sums[UnityEngine.Random.Range(0, Sums.Length)];
                tm.anchor = TextAnchor.MiddleCenter;
                tm.fontSize = 64;
                tm.characterSize = h * 0.022f;
                tm.fontStyle = FontStyle.Bold;
                var c = i % 2 == 0 ? DkYellow : DkLilac;
                var mat = new Material(tm.font != null ? tm.font.material : Font.CreateDynamicFontFromOSFont("Arial", 64).material); // (Unity's own font: the game's has no Greek)
                go.GetComponent<MeshRenderer>().sharedMaterial = mat;
                float a = Mathf.PI * (0.15f + 0.7f * (i + UnityEngine.Random.value) / count);
                var from = new Vector3(x + Mathf.Cos(a) * h * 0.25f, y + Mathf.Sin(a) * h * 0.2f, -4.2f);
                var way = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.9f + 0.25f, 0) * h * 0.55f;
                live.Add(new Fx
                {
                    go = go, mat = mat, life = UnityEngine.Random.Range(28, 42), update = (fx, t) =>
                    {
                        go.transform.localPosition = from + way * (1 - (1 - t) * (1 - t));
                        go.transform.localScale = Vector3.one * Mathf.Min(1, 0.4f + t * 5);
                        tm.color = new Color(c.r, c.g, c.b, 1 - t * t * t);
                    }
                });
            }
        }

        Vector3 BrainOf(Fighter f, float h) => bonePos?.Invoke(f.port, "brain_dome") ?? new Vector3((float)f.x, (float)f.y + h * 0.9f, 0);

        bool GeniusFx(SimEvent e, Fighter f, float x, float y)
        {
            if (f == null) return false;
            float h = HeightOf(e.port);
            switch (e.type)
            {
                case "brainstorm":
                {
                    var b = BrainOf(f, h);
                    KitBurst("brainBurst", b.x, b.y, h * 0.8f, f.facing, true);
                    KitArcs(b.x, b.y, h * 0.3f, 8);
                    ThinkHard(b.x, b.y, h, 7);
                    return true;
                }
                case "stormWarn": // where it's about to land
                    Flash(x, y, DkLilac, 9, 12, 0.8f);
                    KitArcs(x, y - 3, 7, 5);
                    EchoRing(x, y - (float)SimWorld.StormUp, 11, 4, DkYellow, 12, true);
                    return true;
                case "stormStrike":
                {
                    bool last = e.level >= SimWorld.StormStrikes;
                    float ground = y - (float)SimWorld.StormUp, r = last ? 13 : 9;
                    for (int i = 0; i < (last ? 3 : 2); i++) Crackle(x + UnityEngine.Random.Range(-1.5f, 1.5f), y - 3, 270 + UnityEngine.Random.Range(-4f, 4f), (float)SimWorld.StormUp, i == 0 ? Color.white : i == 1 ? DkYellow : DkLilac, last ? 12 : 9, last ? 0.09f : 0.06f, i);
                    Flash(x, ground + 2, DkYellow, r, 8, 0.9f);
                    EchoRing(x, ground, 3, r * 1.3f, DkLilac, last ? 18 : 13, true);
                    KitArcs(x, ground + 2, r * 0.7f, last ? 8 : 5);
                    Sparks(x, ground + 2, DkYellow, last ? 14 : 8, 1.6f, 18);
                    if (last) Blast(x, ground + 3, r, DkPurple, 18);
                    return true;
                }
                case "mindMark":
                {
                    var b = BrainOf(f, h);
                    KitBurst("brain", b.x, b.y, h * 0.55f, f.facing, true);
                    ThinkHard(b.x, b.y, h, 4);
                    return true;
                }
                case "mindSlam":
                    KitBurst("quake", x, y, h * (e.level > 0 ? 1.1f : 0.65f), f.facing, true);
                    if (e.level > 0) { Blast(x, y + 3, h * 0.65f, DkPurple, 20); EchoRing(x, y, 5, h * 1.1f, DkYellow, 18, true); KitArcs(x, y + 3, h * 0.5f, 9); }
                    return true;
                case "swapBlast":
                    Blast(x, y, h * 0.75f, DkOrange, 14);
                    EchoRing(x, y, h * 0.2f, h * 0.85f, DkYellow, 13);
                    for (int i = 0; i < 4; i++) Jet(x, y, 45 + 90 * i, h * 0.8f, 0.2f, i % 2 == 0 ? DkOrange : DkYellow, 10);
                    Spray(x, y, 90, 360, 12, h * 0.09f, DkYellow, 16, h * 0.02f);
                    return true;
            }
            return false;
        }

        // The storm cloud and the mind's rings while they last.
        void GeniusShot(SimWorld w, Projectile p, float x, float y)
        {
            if (p.id == "stormCloud")
            {
                float swell = 0.5f + 0.5f * Mathf.Sin(w.frame * 0.35f);
                KeepFancy("storm:" + p.uid, VGlow, Vector4.zero, new Color(DkPurple.r, DkPurple.g, DkPurple.b, 0.55f), new Vector3(x, y, 3), 0, Vector2.one * (26 + 4 * swell));
                if (w.frame % 9 == 0) KitArcs(x + UnityEngine.Random.Range(-6f, 6f), y - 1, 5, 2);
                return;
            }
            float left = Mathf.Clamp01(1 - p.age / 14f);
            if (p.age % 3 == 0) EchoRing(x, y, 9 + 12 * left, 7 + 9 * left, p.age % 2 == 0 ? DkLilac : DkYellow, 6);
        }

        // Whoever his mind has hold of: a thread of it, from his brain to them.
        void GeniusTick(SimWorld w)
        {
            foreach (var p in w.projectiles) if (!p.dead && (p.id == "stormCloud" || p.id == "mindMark")) GeniusShot(w, p, (float)p.x, (float)p.y);
            foreach (var v in w.fighters)
            {
                if (v.psyHold <= 0 || v.psyHoldBy < 0 || HeldByJoker(v) || w.frame % 3 != 0) continue;
                var f = FxFighter(v.psyHoldBy);
                if (f == null || f.charId != D || f.move != "super2" || f.state != FState.SPECIAL) continue;
                var b = BrainOf(f, HeightOf(f.port));
                float vx = (float)v.x, vy = (float)v.y + HeightOf(v.port) * 0.5f, dx = vx - b.x, dy = vy - b.y;
                Crackle(b.x, b.y, Mathf.Atan2(dy, dx) * Mathf.Rad2Deg, Mathf.Sqrt(dx * dx + dy * dy), w.frame % 2 == 0 ? DkLilac : DkYellow, 5, 0.05f);
            }
        }
    }
}
