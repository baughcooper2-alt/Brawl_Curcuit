// =============================================================================
// EffectsView.Grudge.cs - Grudge's effects, drawn from the sim's state and events (Sim/Engine/Grudge.cs):
//   * pink: her tiers going up, Bad Attitude's embers, the lightning round whoever her side special has on their knees, her
//     armour, the claw marks of Claw Climb and Dash Barrage's bar
//   * the dirt she digs up, the honey (stirred, eaten, burst, dripping off whoever it hit), the beehive and its swarm
// (Her swings' trails and hit marks: hitfx.json, the Claw_ presets.) Presentation only.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Feel;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        public static readonly Color GrudgePink = new Color(1f, 0.25f, 0.62f);
        static readonly Color GrudgePale = new Color(1f, 0.72f, 0.88f), Honey = new Color(1f, 0.68f, 0.10f), HoneyDark = new Color(0.80f, 0.42f, 0.04f),
            Soil = new Color(0.36f, 0.24f, 0.15f);
        const int Bees = 11;

        class SwarmFx { public GameObject go; public Transform[] bees; public Vector2 lag; public bool seen; }

        readonly Dictionary<int, SwarmFx> swarms = new Dictionary<int, SwarmFx>();
        readonly Dictionary<int, LineRenderer> bars = new Dictionary<int, LineRenderer>(), barCores = new Dictionary<int, LineRenderer>();

        // One-shots; true if the event is fully handled here.
        bool GrudgeEvent(SimWorld w, SimEvent e)
        {
            float x = (float)e.x, y = (float)e.y, dx = (float)e.dx, dy = (float)e.dy, h = HeightOf(e.port);
            switch (e.type)
            {
                case "tierUp": // Riled, then Unhinged
                    PinkBurst(x, y, h, e.level >= 2 ? 1.35f : 0.9f);
                    CheatCode(x, y + h * 0.75f, e.level >= 2 ? "UNHINGED" : "RILED", e.level >= 2 ? GrudgePink : GrudgePale, 55, e.level >= 2 ? 1.25f : 1);
                    return true;
                case "tierDown": return true;
                case "attitudeOn":
                    PinkBurst(x, y, h, 1.6f);
                    ScreenFlash(GrudgePink, 0.16f, 10);
                    shakeRequest = Mathf.Max(shakeRequest, 2.5f);
                    return true;
                case "attitudeOff":
                    Smoke(x, y + h * 0.4f, 6);
                    return true;
                case "kneel": // the side special: pink lightning, up and down them
                    Flash(x, y - HeightOf(e.port) * 0.5f, GrudgePink, h * 0.9f, 12);
                    ShockRing(x, y - h * 0.5f, h * 1.1f, 14, GrudgePink, false);
                    for (int i = 0; i < 5; i++) Zap(x, y - h * 0.5f, 72 * i + Random.Range(-20f, 20f), h * Random.Range(0.5f, 0.8f), GrudgePink, 8);
                    shakeRequest = Mathf.Max(shakeRequest, 2);
                    return true;
                case "shrugUp":
                    ShockRing(x, y, h * 1.05f, 14, GrudgePink, false);
                    Flash(x, y, GrudgePink, h * 0.7f, 10, 0.6f);
                    return true;
                case "shrugOff":
                    Smoke(x, y + h * 0.35f, 4);
                    return true;
                case "grudgeDirt": Dirt(x + dx, y + dy, e.dx < 0 ? -1 : 1, (float)e.r); return true;
                case "grudgeLaunch": // out of the ground and away
                    ShockCones(x + dx, y + dy, new Vector2(e.dx < 0 ? -1 : 1, 0.1f), h * 0.8f, 0.7f, GrudgePink);
                    for (int i = 0; i < 4; i++) Streak(x, y + h * (0.15f + 0.2f * i), new Vector2(e.dx < 0 ? 1 : -1, 0), Random.Range(10f, 18f), 0.7f, i % 2 == 0 ? GrudgePink : Color.white, 9);
                    return true;
                case "honeySwirl": Drops(x + 2, y + 2, 2, 0.7f, Vector2.up); return true;
                case "honeyFull": Flash(x, y, Honey, 9, 12, 0.8f); Ring(x, y, Honey, 8, 14); return true;
                case "honeyOut": Drops(x + dx, y + dy, 5, 1, Vector2.up); return true;
                case "honeyEat":
                    Sparks(x, y, new Color(0.55f, 1f, 0.55f), 10, 1.3f, 20);
                    Flash(x, y, Honey, h * 0.5f, 12, 0.7f);
                    return true;
                case "honeyBurst": // all over them
                {
                    var to = e.attacker >= 0 ? FxFighter(e.attacker) : null;
                    var dir = to != null ? new Vector2((float)to.x - x, 4).normalized : Vector2.up;
                    Drops(x, y, 26, 2.4f, dir);
                    Flash(x, y, Honey, h * 0.9f, 12);
                    ShockRing(x, y, h * 1.1f, 13, Honey, false);
                    shakeRequest = Mathf.Max(shakeRequest, 2);
                    return true;
                }
                case "honeyOff": return true;
                case "hiveSmash":
                    Dirt(x + dx, y + dy - 5, e.dx < 0 ? -1 : 1, 0.8f);
                    Drops(x + dx, y + dy, 18, 1.9f, Vector2.up);
                    Flash(x + dx, y + dy, Honey, 16, 12);
                    shakeRequest = Mathf.Max(shakeRequest, 3);
                    return true;
                case "barrageRoar":
                    PinkBurst(x, y + dy * 0.6f, h, 1.8f);
                    ScreenFlash(GrudgePink, 0.22f, 12);
                    shakeRequest = Mathf.Max(shakeRequest, 4);
                    return true;
                case "barrageGo":
                {
                    var d = new Vector2(dx, dy);
                    ShockCones(x, y, d, h, 1, GrudgePink);
                    Streak(x + d.x * 30, y + d.y * 30, d, 60, 2.4f, GrudgePink, 12);
                    Streak(x + d.x * 30, y + d.y * 30, d, 60, 0.9f, Color.white, 10);
                    shakeRequest = Mathf.Max(shakeRequest, 3);
                    return true;
                }
                case "stingerFlick": // off at the camera
                    Streak(x + dx, y + dy, new Vector2(e.dx < 0 ? -0.5f : 0.5f, 0.3f), 5, 0.5f, Color.white, 6);
                    Flash(x + dx, y + dy, Color.white, 4, 8);
                    return true;
                case "clawGrip": case "clawStep": case "clawOff":
                {
                    bool big = e.type != "clawStep";
                    Sparks(x, y, GrudgePink, big ? 8 : 2, big ? 1.4f : 0.7f, 12);
                    Debris(x, y, big ? 4 : 1, big ? 0.8f : 0.5f, 0.7f);
                    if (e.type == "clawGrip") Flash(x, y, GrudgePink, 7, 8, 0.7f);
                    return true;
                }
            }
            return false;
        }

        // Her hit's mark, over the pink burst: three claw cuts side by side across the point of contact, along her swing (a blunt
        // blow of hers: a pink ring and sparks). Not on a KO, which looks like everyone's (a throw straight up only looks like
        // one: they come down again).
        bool ClawHit(SimEvent e, AttackInfo info, Vector2 at)
        {
            var by = FxFighter(e.attacker);
            if (by == null || e.projectile || (info.lethal && !e.throwing) || GameData.Character(by.charId)?.grudge == null) return false;
            float power = Mathf.Clamp01((float)info.power), len = (9 + 17 * power) * (info.multi ? 0.7f : 1);
            bool blunt = info.fx?.trailStyle == "heavy";
            if (!info.multi) ShockRing(at.x, at.y, len * 0.65f, 10, GrudgePink, false);
            BurstSparks(at.x, at.y, GrudgePink, 4 + (int)(12 * power), 2 + 2.5f * power, Vector2.right * (e.dir != 0 ? e.dir : by.facing), 0.35f, 14, 1.1f);
            if (blunt) return true;
            var along = CombatFeel.SwingDir(e.attacker, out var sd) && sd.sqrMagnitude > 1e-4f ? sd.normalized : new Vector2(by.facing, -0.8f).normalized;
            if (Mathf.Abs(along.y) < 0.35f) along = new Vector2(along.x, along.y - 0.5f).normalized; // (never dead level: they read as claws raked down)
            var side = new Vector2(-along.y, along.x);
            for (int i = -1; i <= 1; i++)
            {
                var p = at + side * i * len * 0.17f + along * (i == 0 ? len * 0.08f : 0);
                float l = len * (i == 0 ? 1.15f : 0.9f), wide = 0.9f + 1.3f * power;
                Later(i + 1, () =>
                {
                    Streak(p.x, p.y, along, l, wide * 1.9f, GrudgePink, 12, false);
                    Streak(p.x, p.y, along, l * 0.9f, wide * 0.75f, Color.white, 10);
                });
            }
            return true;
        }

        void PinkBurst(float x, float y, float h, float k)
        {
            Flash(x, y, GrudgePink, h * k, 14);
            ShockRing(x, y, h * 1.2f * k, 16, GrudgePink, false);
            BurstSparks(x, y, GrudgePink, Mathf.RoundToInt(16 * k), 3f * k, Vector2.up, 0.25f, 18, 1.3f);
            for (int i = 0; i < Mathf.RoundToInt(5 * k); i++) Zap(x, y, Random.Range(0f, 360f), h * Random.Range(0.5f, 0.85f) * k, i % 2 == 0 ? GrudgePink : GrudgePale, 9);
        }

        // Dirt dug up: clods and dust thrown up and behind the way she digs (side), size k.
        void Dirt(float x, float y, float side, float k)
        {
            Debris(x, y, Mathf.RoundToInt(5 + 7 * k), 0.9f + 0.7f * k, 1.1f + 0.7f * k);
            BurstSparks(x, y + 1, Soil, Mathf.RoundToInt(8 * k) + 3, 1.6f + k, new Vector2(side * 0.5f, 1).normalized, 0.6f, 20, 1.6f);
            Dust(x, y, Mathf.RoundToInt(2 + 3 * k), 3 + 4 * k);
            if (k >= 1) { FloorCrack(x, y, 5 * k); shakeRequest = Mathf.Max(shakeRequest, 1.5f * k); }
        }

        void Drops(float x, float y, int n, float speed, Vector2 dir)
        {
            BurstSparks(x, y, Honey, n, speed, dir, 0.45f, 24, 1.9f);
            if (n > 6) BurstSparks(x, y, HoneyDark, n / 2, speed * 0.7f, dir, 0.4f, 26, 2.3f);
        }

        void ClearGrudge()
        {
            foreach (var s in swarms.Values) Object.Destroy(s.go);
            foreach (var l in bars.Values) if (l != null) Object.Destroy(l.gameObject);
            foreach (var l in barCores.Values) if (l != null) Object.Destroy(l.gameObject);
            swarms.Clear();
            bars.Clear();
            barCores.Clear();
        }

        void GrudgeLoops(SimWorld w)
        {
            foreach (var f in w.fighters)
            {
                var def = GameData.Character(f.charId);
                if (def == null || !f.IsActive) { HideBar(f.port); continue; }
                float x = (float)f.x, y = (float)f.y, h = (float)def.height;
                int beat = w.frame + f.port * 5;
                if (f.kneel && beat % 4 == 0) BodyArc(f.port, h, GrudgePale, GrudgePink, 1.3f);
                if (f.kneel && beat % 22 == 0) { Flash(x, y + h * 0.4f, GrudgePink, h * 0.75f, 14, 0.45f); ShockRing(x, y + h * 0.4f, h * 0.7f, 14, GrudgePink, false); }
                if (f.honeySlow > 0 && beat % 7 == 0) Drops(x + Random.Range(-0.2f, 0.2f) * h, y + Random.Range(0.35f, 0.85f) * h, 1, 0.25f, Vector2.down); // dripping with it
                if (def.grudge == null) continue;
                if (f.shrug > 0 && f.armorHits > 0 && beat % (f.shrug < 60 ? 24 : 11) == 0) BodyArc(f.port, h, GrudgePale, GrudgePink, 1);
                // Unhinged: embers off her claws; Bad Attitude, a whole aura of it
                int tier = SimWorld.Tier(f, def);
                if (tier == 2 && beat % 5 == 0)
                    foreach (var b in new[] { "handslot.l", "handslot.r" })
                        if (bonePos?.Invoke(f.port, b) is Vector3 p) Streak(p.x + Random.Range(-1f, 1f), p.y + Random.Range(-1f, 1f), Vector2.up, Random.Range(1.5f, 3f), 0.45f, GrudgePink, 9);
                if (f.attitude > 0 && beat % 3 == 0)
                {
                    float ox = Random.Range(-0.35f, 0.35f) * h;
                    Streak(x + ox, y + Random.Range(0.1f, 0.8f) * h, Vector2.up, Random.Range(3f, 7f), 0.6f, beat % 2 == 0 ? GrudgePink : GrudgePale, 11);
                    if (beat % 12 == 0) BodyArc(f.port, h, GrudgePale, GrudgePink, 1.1f);
                }
                // dirt off her front claws as she crawls and runs on all fours
                if (f.grounded && f.hitlag == 0 && System.Math.Abs(f.vx) > 0.1 && ((f.state == FState.CROUCH && beat % 16 == 0) || (f.state == FState.RUN && beat % 14 == 0) || (f.move == "sspecialRun" && beat % 4 == 0)))
                    BurstSparks(x + f.facing * h * 0.3f, y + 0.8f, Soil, 4, 1.3f, new Vector2(-f.facing, 0.9f).normalized, 0.3f, 16, 1.4f);
                Bar(w, f, def, h);
            }
            foreach (var s in swarms.Values) s.seen = false;
            foreach (var p in w.projectiles) if (p.id == "beeSwarm" && !p.dead) Swarm(w, p);
            List<int> gone = null;
            foreach (var kv in swarms) if (!kv.Value.seen) (gone ??= new List<int>()).Add(kv.Key);
            if (gone != null) foreach (int id in gone) { Object.Destroy(swarms[id].go); swarms.Remove(id); }
        }

        void HideBar(int port)
        {
            if (bars.TryGetValue(port, out var l) && l != null) l.enabled = false;
            if (barCores.TryGetValue(port, out l) && l != null) l.enabled = false;
        }

        // Dash Barrage: the way she'll go, and where it gets her.
        void Bar(SimWorld w, Fighter f, CharacterDef def, float h)
        {
            if (def.barrage == null || f.state != FState.SPECIAL || f.move != def.barrage.hold) { HideBar(f.port); return; }
            if (!bars.TryGetValue(f.port, out var glow) || glow == null) bars[f.port] = glow = SightLine("Barrage bar P" + (f.port + 1), 5f);
            if (!barCores.TryGetValue(f.port, out var core) || core == null) barCores[f.port] = core = SightLine("Barrage bar core P" + (f.port + 1), 1.5f);
            var (bx, by) = SimWorld.BarDir(f);
            float len = (float)w.BarReach(f, def, f.x, f.y), sx = (float)f.x, sy = (float)f.y + h * 0.35f;
            var dir = new Vector2((float)bx, (float)by);
            Vector3 from = root.TransformPoint(new Vector3(sx + dir.x * 7, sy + dir.y * 7, -2.4f)), to = root.TransformPoint(new Vector3(sx + dir.x * len, (float)f.y + dir.y * len + h * 0.12f, -2.4f));
            bool late = f.barLeft < 90 && f.barLeft / 6 % 2 == 0; // (about to go by itself)
            float a = 0.45f + 0.15f * Mathf.Sin(w.frame * 0.25f);
            foreach (var l in new[] { glow, core })
            {
                l.enabled = true;
                l.SetPosition(0, from);
                l.SetPosition(1, to);
            }
            glow.startColor = glow.endColor = new Color(GrudgePink.r, GrudgePink.g, GrudgePink.b, a);
            core.startColor = core.endColor = late ? new Color(GrudgePink.r, GrudgePink.g, GrudgePink.b, 0.9f) : new Color(1, 1, 1, 0.85f);
            if (w.frame % 6 == 0) Flash(sx + dir.x * len, (float)f.y + dir.y * len + h * 0.12f, GrudgePink, 9, 8, 0.7f);
            // light running down it
            if (w.frame % 5 == 0) { float at = Random.Range(0.1f, 0.8f) * len; Streak(sx + dir.x * at, sy + dir.y * at, dir, 14, 0.8f, Color.white, 6); }
        }

        // The swarm: bees round and round its middle, each on a path of its own, trailing behind as it flies.
        void Swarm(SimWorld w, Projectile p)
        {
            var at = new Vector2((float)p.x, (float)p.y);
            if (!swarms.TryGetValue(p.uid, out var s))
            {
                var asset = ModelLibrary.Get("assets/models/props/grudge_bee.glb");
                if (asset == null || root == null) return;
                s = new SwarmFx { go = new GameObject("Bee swarm"), bees = new Transform[Bees], lag = at };
                s.go.transform.SetParent(root, false);
                for (int i = 0; i < Bees; i++)
                {
                    var b = asset.Instantiate(s.go.transform);
                    Mats.GlowParts(b);
                    b.transform.localScale = Vector3.one * (24 + 5 * (i % 3));
                    s.bees[i] = b.transform;
                }
                foreach (var t in s.go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = root.gameObject.layer;
                swarms[p.uid] = s;
            }
            s.seen = true;
            s.lag = Vector2.Lerp(s.lag, at, 0.25f);
            float r = 6.5f, t60 = w.frame, grow = Mathf.Clamp01(p.age / 14f), leave = Mathf.Clamp01(p.life / 40f);
            for (int i = 0; i < Bees; i++)
            {
                float ph = i * 2.399f, sp = 0.13f + 0.021f * (i % 5);
                var o = new Vector3(Mathf.Sin(t60 * sp + ph) * r * (0.5f + 0.5f * Mathf.Sin(ph * 3)), Mathf.Sin(t60 * sp * 1.31f + ph * 2) * r * 0.75f, -3 + 3 * Mathf.Cos(t60 * sp + ph)) * grow;
                var c = Vector2.Lerp(at, s.lag, (i % 4) / 3f);
                o.y += (1 - leave) * 40; // (its time up: off into the sky)
                var b = s.bees[i];
                var was = b.localPosition;
                b.localPosition = new Vector3(c.x + o.x, c.y + o.y, o.z);
                float vx = b.localPosition.x - was.x;
                b.localRotation = Quaternion.Euler(0, vx < 0 ? 180 : 0, Mathf.Sin(t60 * 0.6f + ph) * 14);
            }
            if (w.frame % 9 == 0) Sparks(at.x, at.y, Honey, 1, 0.5f, 12);
        }
    }
}
