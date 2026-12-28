// =============================================================================
// EffectsView.Briggs.cs - the mess Briggs makes, drawn from the sim's state and events (Sim/Engine/Briggs.cs):
//   * dirt and rubble: tearing things out of the floor, scraping it, diving into it and coming up through it
//   * the ridge of earth that runs along over him while he's under it, and the pit he digs with his down smash
//   * the ball of rock packed round whoever he bowls (forward throw)
//   * the cart's sparks and smoke, the burning fuse, a boulder or a cart breaking up
//   * how heavy he is: his run shakes the arena a little, and he lands in a scatter of small stones
// Presentation only.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Render;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        public static readonly Color BriGold = new Color(1f, 0.76f, 0.22f);
        static readonly Color BriEarthLit = new Color(0.62f, 0.49f, 0.37f), BriEarthShade = new Color(0.36f, 0.27f, 0.22f), BriSpark = new Color(1f, 0.72f, 0.30f);

        class BriRock { public GameObject go; public Transform model; public float size, turn, x; }
        class BriSeen { public FState state; public float stepped, x; public int ballLeft, ballPort = -1; public BriRock ball, ridge; }
        readonly Dictionary<int, BriSeen> briSeen = new Dictionary<int, BriSeen>();

        // One-shots; true if the event is fully handled here.
        bool BriggsEvent(SimWorld w, SimEvent e)
        {
            float x = (float)e.x, y = (float)e.y, fx = x + (float)e.dx, fy = y + (float)e.dy, v = Mathf.Max(0.4f, (float)e.r);
            switch (e.type)
            {
                case "briScrape":
                    Clods(fx, fy, 6, 5 * v, new Vector2(Mathf.Sign((float)e.dx), 0));
                    Debris(fx, fy, 5, 0.8f * v, 1.0f * v);
                    return true;
                case "briRip": // something big comes up out of the floor
                    FloorCrack(fx, fy, 8 * v);
                    Clods(fx, fy, 9, 7 * v, Vector2.zero);
                    Debris(fx, fy, 9, 1.0f * v, 1.3f * v);
                    shakeRequest = Mathf.Max(shakeRequest, 2.2f * v);
                    return true;
                case "briDive":
                    ShockRing(fx, fy, 15 * v, 13, new Color(1, 0.94f, 0.84f), true);
                    Clods(fx, fy, 10, 8 * v, Vector2.zero);
                    Debris(fx, fy, 9, 0.9f * v, 1.5f * v);
                    shakeRequest = Mathf.Max(shakeRequest, 2.4f * v);
                    return true;
                case "briRumble":
                    Clods(fx, fy, 3, 4, Vector2.zero);
                    Debris(fx, fy, 2, 0.7f, 0.9f);
                    shakeRequest = Mathf.Max(shakeRequest, 0.9f);
                    return true;
                case "briPit": Pit(fx, fy, HeightOf(e.port) * 0.62f, 17); return true;
                case "briErupt":
                    ShockRing(fx, fy, 26 * v, 16, Color.white, true);
                    FloorCrack(fx, fy, 14 * v);
                    Clods(fx, fy, 16, 11 * v, Vector2.zero);
                    Debris(fx, fy, lowFx ? 8 : 18, 1.4f * v, 2.0f * v);
                    for (int i = 0; i < 5; i++) Streak(fx + (i - 2) * 3.2f * v, fy, Turn(Vector2.up, (2 - i) * 13), (22 - 3 * Mathf.Abs(i - 2)) * v, 1.5f, new Color(1, 0.9f, 0.72f), 10);
                    shakeRequest = Mathf.Max(shakeRequest, 4.2f * v);
                    return true;
                case "briStomp":
                    ShockRing(fx, fy, 22 * v, 14, Color.white, true);
                    FloorCrack(fx, fy, 9 * v);
                    Clods(fx, fy, 8, 7 * v, Vector2.zero);
                    Debris(fx, fy, 8, 0.9f * v, 1.2f * v);
                    shakeRequest = Mathf.Max(shakeRequest, 3.4f * v);
                    return true;
                case "briPack": // the ball itself: BriggsLoops
                    Debris(fx, fy, 10, 1.1f, 0.9f);
                    Clods(fx, fy, 6, 7, Vector2.zero);
                    return true;
                case "briBoom": Explosion(fx, fy, 14 * v); return true;
                case "briShower": StoneRain(fx, (float)e.y, 46); return true;
                case "briCrash": Wreck(fx, fy, v); return true;
                case "cartWreck": Wreck(x, y, 1); return true;
                case "cartTurn":
                    WheelSparks(x, y, -e.dir, 9);
                    Dust(x, y, 5, 7);
                    return true;
                case "cartJump": Dust(x, y, 5, 5); return true;
                case "boulderOff":
                    Clods(x - e.dir * 4, y, 7, 5 + 4 * (float)e.level, new Vector2(-e.dir, 0));
                    ShockRing(x, y, 13 + 12 * (float)e.level, 12, Color.white, true);
                    shakeRequest = Mathf.Max(shakeRequest, 1.5f + 2 * (float)e.level);
                    return true;
                case "cargoOut":
                    Smoke(x, y + 4, 8);
                    Debris(x, y + 2, 6, 0.8f, 1.2f);
                    return true;
                case "burst" when e.id == "boulder" || e.id == "mineCart" || (e.id != null && e.id.StartsWith("slide")): return true; // (it breaks up where it was last drawn: RockBreak, Wreck)
            }
            return false;
        }

        // Lumps of earth thrown up in round brown puffs: `size` across, away along `dir` (zero: all round).
        void Clods(float x, float y, int n, float size, Vector2 dir)
        {
            if (lowFx) n = (n + 1) / 2;
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.PI * (0.12f + 0.76f * (i + Random.value) / n), sp = size * Random.Range(0.05f, 0.11f);
                puffs.Add(new PuffBatch.Puff
                {
                    pos = new Vector3(x + Random.Range(-0.35f, 0.35f) * size, y + Random.value, -3 + Random.Range(-3f, 2f)),
                    vel = new Vector3(Mathf.Cos(a) * sp + dir.x * sp * 1.2f, Mathf.Sin(a) * sp, 0), drag = 0.88f, rise = -size * 0.0015f,
                    size = size * Random.Range(0.16f, 0.30f), grow = 0.9f, life = Random.Range(18f, 30f), erodeFrom = 0.3f,
                    lit0 = BriEarthLit, lit1 = Color.Lerp(BriEarthLit, DustLit, 0.5f), shade0 = BriEarthShade, shade1 = Color.Lerp(BriEarthShade, DustShade, 0.5f), spin = Random.Range(-0.05f, 0.05f),
                });
            }
        }

        // The floor going from under everyone: a dark mouth opening round him, dirt sliding in, shut again as he bursts out of it.
        void Pit(float x, float y, float r, float life)
        {
            for (int k = 0; k < 2; k++)
            {
                var c = k == 0 ? BriEarthShade : new Color(0.07f, 0.045f, 0.04f);
                float size = r * (k == 0 ? 1.16f : 1), lift = 0.12f + 0.06f * k;
                MeshFx(DiscMesh(), c, false, life, (fx, t) =>
                {
                    float open = Mathf.SmoothStep(0, 1, t * 2.2f);
                    fx.go.transform.localPosition = new Vector3(x, y + lift, 0);
                    fx.go.transform.localRotation = Quaternion.Euler(90, 0, 0);
                    fx.go.transform.localScale = new Vector3(size, size * 0.8f, 1) * open;
                    fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, t < 0.85f ? 0.95f : 0.95f * (1 - t) / 0.15f));
                });
            }
            for (int i = 0; i < 4; i++) Later(2 + i * 3.5f, () => Clods(x, y, 4, 6, Vector2.zero));
            shakeRequest = Mathf.Max(shakeRequest, 1.8f);
        }

        static void Rubble3(float r, out int n, out float size, out float speed) { n = Mathf.Clamp(8 + (int)(r * 1.2f), 8, 20); size = 0.5f + r * 0.16f; speed = 0.9f + r * 0.06f; }

        // A boulder (r across its middle to its edge) going to pieces.
        public void RockBreak(float x, float y, float r)
        {
            Rubble3(r, out int n, out float size, out float speed);
            Debris(x, y, lowFx ? n / 2 : n, size, speed);
            BrickChunks(x, y, 6, size * 0.8f, speed * 0.8f);
            Clods(x, y, 6, r * 1.6f, Vector2.zero);
            shakeRequest = Mathf.Max(shakeRequest, 1 + r * 0.2f);
        }

        // His cart, in bits: boards and iron, sparks, a puff off the engine.
        public void Wreck(float x, float y, float v)
        {
            Flash(x, y, new Color(1, 0.86f, 0.6f), 13 * v, 8, 0.8f);
            Debris(x, y, 12, 1.5f * v, 1.7f * v);
            BrickChunks(x, y, 8, 1.4f * v, 1.2f * v);
            BurstSparks(x, y, BriSpark, 16, 3.2f, Vector2.up, 0.35f, 18, 1.2f);
            Smoke(x, y, 11 * v);
            shakeRequest = Mathf.Max(shakeRequest, 3.5f * v);
        }

        void WheelSparks(float x, float y, float dir, int n) => BurstSparks(x, y + 0.6f, BriSpark, n, 2.2f, new Vector2(dir, 0.35f).normalized, 0.8f, 11, 0.8f);

        // Bits of the mine coming down all round for a second after the ultimate's blast.
        void StoneRain(float x, float floor, float wide)
        {
            int n = lowFx ? 10 : 24;
            for (int i = 0; i < n; i++)
            {
                float px = x + Random.Range(-wide, wide), z = Random.Range(-6f, 4f), size = Random.Range(0.9f, 2.6f), top = Random.Range(75f, 105f), life = Random.Range(34f, 46f);
                var spin = Random.onUnitSphere * Random.Range(6f, 14f);
                var c = Rubble[i % Rubble.Length];
                Later(4 + i * 2.2f, () => Spawn(PrimitiveType.Cube, c, false, life, (fx, t) =>
                {
                    float drop = Mathf.Min(1, t * 1.35f), y = floor + top * (1 - drop * drop), hop = t > 0.74f ? Mathf.Sin((t - 0.74f) / 0.26f * Mathf.PI) * 3 : 0;
                    fx.go.transform.localPosition = new Vector3(px, Mathf.Max(floor + size * 0.4f, y) + hop, z);
                    fx.go.transform.localRotation = Quaternion.Euler(spin * t * life);
                    fx.go.transform.localScale = Vector3.one * size * (t < 0.88f ? 1 : (1 - t) / 0.12f);
                }));
                if (i % 3 == 0) Later(4 + i * 2.2f + life * 0.74f, () => Dust(px, floor, 2, 4));
            }
        }

        BriRock MakeRock(string name)
        {
            var r = new BriRock { go = new GameObject(name) { layer = root.gameObject.layer } };
            r.go.transform.SetParent(root, false);
            var a = ModelLibrary.Get("assets/models/props/briggs_boulder.glb");
            r.model = a != null ? a.Instantiate(r.go.transform).transform : new GameObject("model").transform;
            if (a == null) r.model.SetParent(r.go.transform, false);
            return r;
        }

        // How heavy he is (Cairn too): each foot of his run, and coming down.
        void Weight(Fighter f, BriSeen s, float h)
        {
            float x = (float)f.x, y = (float)f.y, went = Mathf.Abs(x - s.x);
            s.x = x;
            bool up = f.IsActive && f.hitlag == 0;
            if (up && f.state == FState.RUN && f.grounded)
            {
                s.stepped += went;
                if (s.stepped > h * 0.55f)
                {
                    s.stepped = 0;
                    shakeRequest = Mathf.Max(shakeRequest, 0.8f);
                    Dust(x, y, 2, 3);
                    if (Random.value < 0.6f) Debris(x, y, 2, 0.45f, 0.6f);
                }
            }
            else s.stepped = h * 0.4f;
            if (up && f.state == FState.LANDING && s.state != FState.LANDING)
            {
                bool hard = f.landLag >= 8;
                Debris(x, y, hard ? 7 : 4, hard ? 0.8f : 0.55f, hard ? 1.1f : 0.75f);
                Dust(x, y, hard ? 6 : 3, 6);
                shakeRequest = Mathf.Max(shakeRequest, hard ? 2 : 1);
            }
            s.state = f.state;
        }

        void BriggsLoops(SimWorld w)
        {
            foreach (var f in w.fighters)
            {
                var def = GameData.Character(f);
                var b = def?.briggs;
                if (b == null) continue;
                if (!briSeen.TryGetValue(f.port, out var s)) briSeen[f.port] = s = new BriSeen { x = (float)f.x };
                float x = (float)f.x, y = (float)f.y, h = (float)def.height, went = Mathf.Abs(x - s.x);
                bool up = f.IsActive && f.hitlag == 0;
                Weight(f, s, h);

                // --- under the floor: the earth humped up over him ---
                bool under = f.IsActive && SimWorld.Underground(f, def);
                if (under)
                {
                    s.ridge ??= MakeRock("Briggs ridge P" + (f.port + 1));
                    s.ridge.turn += went * 9;
                    s.ridge.size = Mathf.MoveTowards(s.ridge.size, 1, 0.16f);
                    float jig = PostFx.reducedMotion ? 0 : Mathf.Sin(w.frame * 0.9f) * 0.35f;
                    s.ridge.go.transform.localPosition = new Vector3(x, y - 0.6f + jig * 0.5f, 0);
                    s.ridge.go.transform.localRotation = Quaternion.Euler(0, s.ridge.turn, jig * 5);
                    s.ridge.go.transform.localScale = new Vector3(h * 0.34f, h * 0.15f, h * 0.28f) * s.ridge.size;
                    if (went > 0.3f && w.frame % 3 == 0) Clods(x - f.facing * 3, y, 2, 5, new Vector2(-f.facing, 0));
                }
                else if (s.ridge != null) s.ridge.size = 0;
                if (s.ridge != null && s.ridge.go.activeSelf != under) s.ridge.go.SetActive(under);

                Ball(w, f, def, s, h);
                if (!up) continue;
                bool acting = f.state == FState.SPECIAL || f.state == FState.AIR_ATTACK;
                // --- in his cart ---
                if (acting && f.move == b.cart.move)
                {
                    if (f.grounded && w.frame % 3 == 0 && Mathf.Abs((float)f.vx) > 1) WheelSparks(x - f.facing * h * 0.4f, y, -f.facing, 3);
                    if (w.frame % 6 == 0) Smoke(x - f.facing * h * 0.72f, y + h * 0.30f, 3.4f);
                }
                // --- his claws going round like a drill ---
                if (acting && w.frame % 3 == 0 && ((f.move == "uspecial" && f.stateFrame >= 11 && f.stateFrame < 45) || (f.move == "dair" && f.stateFrame >= 14 && f.stateFrame < 45)))
                {
                    float at = f.move == "dair" ? y + h * 0.05f : y + h * 0.95f;
                    ShockRing(x, at, h * 0.42f, 9, w.frame % 6 == 0 ? Color.white : BriGold, true);
                    Streak(x + Random.Range(-4f, 4f), at, new Vector2(0, f.move == "dair" ? 1 : -1), h * 0.8f, 0.7f, Color.white, 8);
                }
                // --- gold, and a gem ---
                if (f.state == FState.ATTACK && ((f.move == "tauntLeft" && f.stateFrame >= 66 && f.stateFrame < 132) || (f.move == "tauntSide" && f.stateFrame >= 22 && f.stateFrame < 104)) && w.frame % 11 == 0)
                {
                    float gx = x + f.facing * h * 0.18f + Random.Range(-3f, 3f), gy = y + h * 1.02f + Random.Range(-3f, 3f);
                    StarBurst(gx, gy, f.move == "tauntLeft" ? BriGold : new Color(0.6f, 0.95f, 1f), 3.2f, 11);
                }
            }
            foreach (var p in w.projectiles)
            {
                if (p.dead || p.id == null || p.owner < 0 || p.owner >= w.fighters.Count || GameData.Character(p)?.briggs == null) continue;
                float x = (float)p.x, y = (float)p.y, dir = Mathf.Sign((float)p.vx);
                bool moving = Mathf.Abs((float)p.vx) > 0.3f || Mathf.Abs((float)(p.x - p.prevX)) > 0.3f;
                switch (p.id)
                {
                    case "tntToss": Sparks(x + 1.6f, y + 1.8f, BriSpark, 2, 0.9f, 9); break;
                    case "mineCart":
                        if (w.frame % 3 == 0 && moving) WheelSparks(x - dir * 8, y, -dir, 3);
                        if (w.frame % 7 == 0) Smoke(x - dir * 14, y + 6, 3.2f);
                        break;
                    case "runawayCart":
                        if (moving) WheelSparks(x - dir * 11, y, -dir, 3);
                        if (w.frame % 2 == 0) Sparks(x, y + 21, BriSpark, 2, 1.1f, 10);
                        if (w.frame % 5 == 0) Smoke(x - dir * 17, y + 8, 5);
                        shakeRequest = Mathf.Max(shakeRequest, 0.8f);
                        break;
                    case "boulder": case "slideRock": case "slideRock2": case "slideBig":
                        if (moving && w.frame % 5 == 0) { Clods(x - dir * 2, y, 2, 3 + 2 * (float)p.big, new Vector2(-dir, 0)); Debris(x, y, 1, 0.5f * (float)p.big, 0.6f); }
                        break;
                }
            }
        }

        // The rock packed round whoever he's bowling: it closes on them, rolls off with them, and bursts.
        void Ball(SimWorld w, Fighter f, CharacterDef def, BriSeen s, float h)
        {
            var b = def.briggs;
            bool holds = b.ballMove != null && f.IsActive && f.state == FState.THROW && f.move == b.ballMove && f.stateFrame >= b.ballFrom && f.grabPartner >= 0 && f.grabPartner < w.fighters.Count;
            if (holds) { s.ballPort = f.grabPartner; s.ballLeft = 20; }
            else if (s.ballLeft > 0) s.ballLeft--;
            var v = s.ballPort >= 0 && s.ballPort < w.fighters.Count ? w.fighters[s.ballPort] : null;
            bool on = s.ballLeft > 0 && v != null && v.IsActive;
            if (!on && s.ball == null) return;
            s.ball ??= MakeRock("Briggs ball P" + (f.port + 1));
            if (!on)
            {
                if (s.ball.go.activeSelf)
                {
                    var at = s.ball.go.transform.localPosition;
                    RockBreak(at.x, at.y, h * 0.4f);
                    s.ball.go.SetActive(false);
                }
                s.ballPort = -1;
                s.ballLeft = 0;
                return;
            }
            float vh = (float)GameData.Character(v).height, r = Mathf.Min(vh, h * 1.4f) * 0.52f, x = (float)v.x, y = (float)v.y + vh * 0.47f;
            if (FighterView.MiddleOf(v.port, out var mid)) { var c = s.ball.go.transform.parent != null ? s.ball.go.transform.parent.InverseTransformPoint(mid) : mid; x = c.x; y = c.y; } // (round where they're drawn)
            if (!s.ball.go.activeSelf) { s.ball.go.SetActive(true); s.ball.size = 0.15f; s.ball.x = x; }
            s.ball.size = Mathf.Min(1, s.ball.size + 0.16f);
            s.ball.turn -= (x - s.ball.x) / r * Mathf.Rad2Deg;
            s.ball.x = x;
            s.ball.go.transform.localPosition = new Vector3(x, y, 0);
            s.ball.go.transform.localRotation = Quaternion.Euler(0, 0, s.ball.turn);
            s.ball.go.transform.localScale = Vector3.one * r * Mathf.SmoothStep(0, 1, s.ball.size);
            if (!holds && w.frame % 3 == 0) Clods(x, (float)v.y, 2, 5, Vector2.zero);
        }

        void ClearBriggs()
        {
            foreach (var s in briSeen.Values) foreach (var r in new[] { s.ball, s.ridge }) if (r?.go != null) Object.Destroy(r.go);
            briSeen.Clear();
        }
    }
}
