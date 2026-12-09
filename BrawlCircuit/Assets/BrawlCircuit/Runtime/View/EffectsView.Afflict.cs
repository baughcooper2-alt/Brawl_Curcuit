// What an elemental hit leaves on the one it hit (EffectsView's part), the way Smash Ultimate's flame, shock and freeze hits
// keep going on the body after the hit mark: a fire hit (or an explosion) sets them burning (tongues of flame licking up off
// the body, embers, wisps of dark smoke), an electric one crackles over them (arcs jumping across the body, sparks), an ice
// one leaves frost (flecks shedding off, glints), a magic one dark flames, a water one drips. It starts on the hit
// (DrawHitSpark: Afflict), runs while they're out of the action (hitstun, a launch, a knockdown) for a time set by how hard
// it was, thinning as it goes, and stops the moment they're back to acting, KO'd or respawning. Presentation only.
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;
using Random = UnityEngine.Random;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        struct Affliction { public string kind; public float left, total, power; }
        readonly Dictionary<int, Affliction> afflicted = new Dictionary<int, Affliction>();

        static readonly Color ShockPurple = new Color(0.78f, 0.35f, 1f), ShockPale = new Color(0.95f, 0.85f, 1f);
        static readonly Color DarkFlame = new Color(0.55f, 0.18f, 0.85f), DarkFlameCore = new Color(0.95f, 0.75f, 1f);

        // Start (or renew) what a hit in `style` (hitfx.json spark) leaves on the one at `port`; k: how hard it landed (0..1).
        // An explosion sets them burning whatever its style. Nothing for the other styles, or a rapid multi-hit's small hits.
        void Afflict(int port, string style, bool explosive, float k, bool multi)
        {
            if (lowFx || port < 0) return;
            string kind = explosive ? "fire" : style;
            float frames;
            switch (kind)
            {
                case "fire": frames = 22 + 48 * k; break;
                case "electric": frames = 16 + 30 * k; break;
                case "ice": frames = 18 + 30 * k; break;
                case "magic": frames = 16 + 26 * k; break;
                case "water": frames = 14 + 20 * k; break;
                default: return;
            }
            if (multi) frames *= 0.45f;
            // a weaker hit doesn't cut a stronger one short
            if (afflicted.TryGetValue(port, out var was) && was.kind == kind && was.left > frames) return;
            afflicted[port] = new Affliction { kind = kind, left = frames, total = frames, power = k };
        }

        // Every tick (OnFighters): each afflicted fighter's flames, crackle, frost or drips, thinning as it runs out.
        void UpdateAfflictions(SimWorld w)
        {
            if (afflicted.Count == 0) return;
            List<int> done = null;
            foreach (var port in new List<int>(afflicted.Keys))
            {
                var a = afflicted[port];
                var f = port < w.fighters.Count ? w.fighters[port] : null;
                bool down = f != null && f.IsActive && (f.hitlag > 0 || f.state == FState.HITSTUN || f.state == FState.TUMBLE
                            || f.state == FState.KNOCKDOWN || f.state == FState.DOWN_WAIT || f.state == FState.THROWN);
                a.left -= 1;
                if (!down || a.left <= 0)
                {
                    (done ??= new List<int>()).Add(port);
                    continue;
                }
                afflicted[port] = a;
                float body = (float)GameData.Character(f.charId).height, fade = a.left / a.total, u = body / 50f;
                Vector2 OnBody(float lo = 0.1f, float hi = 0.95f) =>
                    new Vector2((float)f.x + Random.Range(-0.25f, 0.25f) * body, (float)f.y + Random.Range(lo, hi) * body);
                int tick = w.frame + port;
                switch (a.kind)
                {
                    case "fire":
                        // tongues of flame licking up off them (bigger and more of them early), embers, dark smoke
                        if (tick % 2 == 0)
                        {
                            var p = OnBody(0.15f, 0.85f);
                            float s = body * (0.07f + 0.08f * a.power) * (0.55f + 0.6f * fade) * Random.Range(0.8f, 1.2f);
                            var c = Color.Lerp(FlameRed, FlameGold, Random.Range(0.2f, 1f));
                            FlameTongue(p.x, p.y, Mathf.PI / 2 + Random.Range(-0.4f, 0.4f), s, c, Random.Range(9f, 14f), new Vector2(Random.Range(-0.1f, 0.1f), 0.35f * u), -3.05f);
                            if (fade > 0.5f && Random.value < 0.5f)
                            {
                                var q = OnBody(0.2f, 0.8f);
                                FlameTongue(q.x, q.y, Mathf.PI / 2 + Random.Range(-0.5f, 0.5f), s * 0.7f, FlameGold, Random.Range(7f, 10f), new Vector2(0, 0.3f * u), -3.1f);
                            }
                        }
                        if (tick % 5 == 0) { var p = OnBody(0.3f, 0.9f); Embers(p.x, p.y, new Vector2(Random.Range(-0.2f, 0.2f), 0.4f) * u, 1, body * 0.03f); }
                        if (tick % 7 == 0)
                        {
                            var p = OnBody(0.6f, 1f);
                            float r = body * 0.09f;
                            puffs.Add(new PuffBatch.Puff
                            {
                                pos = new Vector3(p.x, p.y, 1),
                                vel = new Vector3(Random.Range(-0.1f, 0.1f), 0.2f * u, 0), drag = 0.92f, rise = r * 0.025f,
                                size = r * Random.Range(0.6f, 0.9f), grow = 1.1f, life = Random.Range(16f, 24f), erodeFrom = 0.3f,
                                lit0 = SootLit, lit1 = SootLit, shade0 = SootShade, shade1 = SootShade,
                            });
                        }
                        break;
                    case "electric":
                        // arcs jumping across the body, white-cored purple (Smash's shock), and sparks spitting off
                        if (tick % (fade > 0.5f ? 3 : 5) == 0) BodyArc(port, body, Color.Lerp(ShockPale, new Color(1f, 0.95f, 0.45f), Random.value), ShockPurple, u * (0.6f + 0.4f * fade));
                        if (tick % 4 == 1) { var p = OnBody(); BurstSparks(p.x, p.y, Random.value < 0.5f ? ShockPale : new Color(1f, 0.95f, 0.5f), 2, 1.8f * u, Random.insideUnitCircle.normalized, 0, 6, 0.6f * u); }
                        break;
                    case "ice":
                        // frost flecks shed off them and drift down, a glint now and then
                        if (tick % 3 == 0) { var p = OnBody(); IceFleck(p.x, p.y, new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(-0.35f, 0.05f)) * u, body * 0.035f, Random.Range(14f, 22f)); }
                        if (tick % 9 == 0) { var p = OnBody(0.3f, 0.95f); IceGlint(p.x, p.y, body * 0.08f * (0.6f + 0.4f * fade)); }
                        if (tick % 8 == 4) { var p = OnBody(0.2f, 0.8f); FrostPuff(p.x, p.y, new Vector3(0, -0.05f, 0), body * 0.07f, 18, 0.45f * fade); }
                        break;
                    case "magic":
                        // dark flames: purple tongues with pale hearts licking up off them
                        if (tick % 3 == 0)
                        {
                            var p = OnBody(0.15f, 0.85f);
                            float s = body * (0.06f + 0.06f * a.power) * (0.55f + 0.6f * fade);
                            FlameTongue(p.x, p.y, Mathf.PI / 2 + Random.Range(-0.5f, 0.5f), s, DarkFlame, Random.Range(10f, 15f), new Vector2(0, 0.3f * u), -3.05f);
                            if (Random.value < 0.4f) FlameTongue(p.x, p.y, Mathf.PI / 2, s * 0.5f, DarkFlameCore, 8, new Vector2(0, 0.3f * u), -3.1f);
                        }
                        break;
                    case "water":
                        // dripping
                        if (tick % 4 == 0) { var p = OnBody(0.2f, 0.9f); Droplets(p.x, p.y, new Color(0.45f, 0.75f, 1f), 1, Vector2.down, 0.4f, 0.4f * u, body * 0.025f, 18); }
                        break;
                }
            }
            if (done != null) foreach (var p in done) afflicted.Remove(p);
        }
    }
}
