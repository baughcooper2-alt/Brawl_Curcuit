// =============================================================================
// EffectsView.Scourge.cs - Scourge's effects (Sim/Engine/Scourge.cs, Kraken.cs), drawn from the sim's events and state:
//   * deep yellow for whatever he strikes with: his hit mark (a hard gold star with an amber edge, its embers flung along the
//     blow), the anchor's landing, its call home, the smoky cannon shot that sends it off
//   * his ink: the flintlock's, the jet of his down throw, and its drips on whoever it's on till it wears off
//   * his anchor dragged along as he walks: slow grit, a dull ember now and then, and a scratch that fades behind it
//   * the sea in his boot, and what else was in there; the shine off his anchor; the wounds closing when he's been let alone
//   * the Kraken: its scene (KrakenScene.cs), and whoever's in the water
// Presentation only.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Feel;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        static readonly Color DeepYellow = new Color(1f, 0.74f, 0.05f), HotYellow = new Color(1f, 0.93f, 0.55f), Amber = new Color(0.95f, 0.42f, 0.02f),
            InkDark = new Color(0.07f, 0.05f, 0.12f), InkSheen = new Color(0.25f, 0.18f, 0.42f), Brine = new Color(0.22f, 0.56f, 0.72f), Foam = new Color(0.82f, 0.95f, 1f), Mend = new Color(0.45f, 0.95f, 0.72f);
        static readonly string[] BootJunk = { "scourge_fish", "scourge_bottle", "scourge_orange" };

        KrakenScene kraken;

        // The Kraken's camera, while it's up.
        public bool KrakenCamera(out Vector3 pose, out float weight)
        {
            pose = default;
            weight = 0;
            return kraken != null && kraken.Camera(out pose, out weight);
        }

        public void AnchorEmber(float x, float y, Vector2 v) => BurstSparks(x, y, Random.value < 0.4f ? HotYellow : DeepYellow, 1, 0.5f + v.magnitude, v.sqrMagnitude > 1e-4f ? v.normalized : Vector2.up, 0.4f, 15, 0.8f);

        bool ScourgeEvent(SimWorld w, SimEvent e)
        {
            float x = (float)e.x, y = (float)e.y, dx = (float)e.dx, dy = (float)e.dy, h = HeightOf(e.port), k = e.r > 0 ? (float)e.r : 1;
            float side = dx < 0 ? -1 : 1;
            switch (e.type)
            {
                case "scourgeScuff": // a boot or a tentacle across the floor
                    DirDust(x + dx * 0.6f, y + 0.4f, side, 6, 1.6f * k, 0.5f * k);
                    return true;
                case "scourgeSlap": // the flat of a tentacle coming down
                    SlapMark(x + dx, y + dy, k);
                    shakeRequest = Mathf.Max(shakeRequest, 2.2f * k);
                    return true;
                case "anchorScrape": // iron along the deck
                    BurstSparks(x + dx, y + dy + 0.6f, HotYellow, 9, 2.4f * k, new Vector2(side, 0.55f).normalized, 0.35f, 16, 1.1f);
                    BurstSparks(x + dx, y + dy + 0.6f, DeepYellow, 9, 1.8f * k, new Vector2(side, 0.9f).normalized, 0.5f, 20, 1.2f);
                    DirDust(x + dx, y + dy, side, 6, 1.8f * k, 0.5f * k);
                    return true;
                case "flintlock": // over his shoulder: a gout of ink, black smoke
                {
                    float mx = x + dx, my = y + dy;
                    Flash(mx, my, DeepYellow, 9, 7, 0.8f);
                    Droplets(mx, my, InkDark, 22, new Vector2(side, 0.08f), 0.24f, 4.6f, 1.7f, 22, 0.10f);
                    Droplets(mx, my, InkSheen, 5, new Vector2(side, 0.1f), 0.34f, 3.8f, 1.0f, 20, 0.10f);
                    VoidSmoke(mx + side * 2, my, 6, 4);
                    Streak(mx, my, new Vector2(side, 0), 17, 2.0f, InkDark, 8, false);
                    ShockRing(mx, my, 7, 9, DeepYellow, false);
                    shakeRequest = Mathf.Max(shakeRequest, 1.4f);
                    return true;
                }
                case "inkJet": // straight down out of him, all over whoever's under it, for r frames
                    for (int i = 0; i < Mathf.RoundToInt(k); i += 2)
                    {
                        int n = i;
                        Later(i, () =>
                        {
                            var me = FxFighter(e.port);
                            if (me == null || me.state != FState.THROW) return;
                            var from = bonePos?.Invoke(e.port, "curl_l_3") ?? new Vector3(x + dx, y + dy, -2);
                            float to = y + 2.5f;
                            Streak(from.x, from.y, new Vector2(x + dx - from.x, to - from.y), new Vector2(x + dx - from.x, to - from.y).magnitude, 2.6f + 0.6f * Mathf.Sin(n), InkDark, 5, false);
                            Droplets(x + dx, to, InkDark, 3, Vector2.up, 1.25f, 1.7f, 1.4f, 20, 0.16f);
                            if (n % 4 == 0) Droplets(x + dx, to, InkSheen, 1, Vector2.up, 1.0f, 1.9f, 0.9f, 18, 0.16f);
                        });
                    }
                    return true;
                case "anchorCannon": // the shot that sends it off, and the smoke
                {
                    float mx = x + dx, my = y + dy;
                    var d = new Vector2(side, 0);
                    Flash(mx, my, DeepYellow, 17 * k, 10);
                    Flash(mx, my, Color.white, 7 * k, 6);
                    ShockCones(mx, my, d, h * 0.85f * k, 0.75f, DeepYellow);
                    BurstSparks(mx, my, DeepYellow, Mathf.RoundToInt(18 * k), 4.2f, d, 0.55f, 18, 1.4f);
                    BurstSparks(mx, my, Amber, Mathf.RoundToInt(10 * k), 3f, d, 0.4f, 22, 1.5f);
                    for (int i = 0; i < 4; i++) Smoke(mx + side * (1 + i * 3.4f * k) + Random.Range(-1f, 1f), my + Random.Range(-2.5f, 2.5f), (6.5f - i * 0.9f) * k);
                    if (y < my) DirDust(x - side * 3, y, -side, 8, 2.4f * k, 0.7f * k);
                    shakeRequest = Mathf.Max(shakeRequest, 2.6f * k);
                    return true;
                }
                case "anchorSlam": GroundBlow(x + dx, y + dy, 1.15f * k); return true;
                case "anchorShine": // off a well polished fluke
                {
                    var at = bonePos?.Invoke(e.port, "handslot.r") ?? new Vector3(x + dx, y + dy, 0);
                    Sheet("crit-flash", at.x, at.y, 15, HotYellow, true, 0, false, 0.8f, -6);
                    Flash(at.x, at.y, HotYellow, 7, 14, 0.8f);
                    return true;
                }
                case "camouflage": return true;
                case "bootWater":
                    for (int i = 0; i < Mathf.RoundToInt(k); i++)
                    {
                        int n = i;
                        Later(i, () =>
                        {
                            var me = FxFighter(e.port);
                            if (me == null || me.move != "tauntDown") return;
                            float mx = x + dx + Random.Range(-0.5f, 0.5f), my = y + dy + 1.5f, fade = 1 - n / k;
                            Droplets(mx, my, Brine, fade > 0.4f ? 3 : 1, new Vector2(side * 0.12f, -1), 0.16f, 0.9f, 1.5f * Mathf.Max(0.5f, fade), 15, 0.14f);
                            if (n % 3 == 0 && n > 5) { Droplets(mx, y + 0.6f, Foam, 2, Vector2.up, 1.1f, 1.0f, 0.75f, 13, 0.16f); }
                            if (n % 12 == 6) ShockRing(mx, y + 0.3f, 5 + 3 * fade, 14, Brine, true);
                        });
                    }
                    return true;
                case "bootJunk": DropJunk(x + dx, y + dy + 1.5f, y, side); return true;

                case "anchorHome": // back in his fist
                    if (e.level == SimWorld.Taut) return true;
                    Flash(x, y, DeepYellow, 8, 8, 0.8f);
                    ShockRing(x, y, 9, 10, DeepYellow, false);
                    BurstSparks(x, y, HotYellow, 6, 1.6f, Vector2.up, 0.2f, 13, 0.9f);
                    return true;
                case "anchorLodge": // iron into the deck
                    if (dy > 0.5f) GroundBlow(x, y, 0.8f);
                    else
                    {
                        BurstSparks(x, y, DeepYellow, 12, 2.6f, new Vector2(dx, dy), 0.5f, 18, 1.2f);
                        Debris(x, y, 5, 1.2f, 1.2f);
                        Smoke(x + dx * 2, y + dy * 2, 5);
                        shakeRequest = Mathf.Max(shakeRequest, 1.8f);
                    }
                    return true;
                case "anchorLoose": // wrenched out again
                    Debris(x, y, 5, 1.0f, 1.4f);
                    Dust(x, y, 3, 4);
                    BurstSparks(x, y, DeepYellow, 6, 1.8f, Vector2.up, 0.4f, 14, 1);
                    return true;
                case "anchorCall":
                    Flash(x, y, DeepYellow, 12, 10);
                    ShockRing(x, y, 13, 12, DeepYellow, false);
                    return true;
                case "chainTaut": // it's run out of chain
                    BurstSparks(x, y, HotYellow, 5, 1.8f, Vector2.up, 0.1f, 10, 0.8f);
                    Ring(x, y, DeepYellow, 6, 8);
                    shakeRequest = Mathf.Max(shakeRequest, 0.8f);
                    return true;
                case "haulGo":
                    DirDust(x, y - h * 0.4f, -e.dir, 8, 2.6f, 0.7f);
                    Streak(x, y, new Vector2(-e.dir, 0), 14, 1.4f, DeepYellow, 9);
                    return true;
                case "haulEnd":
                    Flash(x, y, DeepYellow, 10, 9, 0.8f);
                    ShockRing(x, y, 11, 11, DeepYellow, false);
                    Dust(x, y, 3, 4);
                    return true;

                case "inked":
                    Droplets(x, y, InkDark, 26, Vector2.up, 1.5f, 2.6f, 1.9f, 26, 0.15f);
                    Droplets(x, y, InkSheen, 6, Vector2.up, 1.2f, 2.8f, 1.1f, 24, 0.15f);
                    return true;
                case "inkOff":
                    Droplets(x, y + h * 0.4f, InkDark, 8, Vector2.up, 1.6f, 1.3f, 1.1f, 20, 0.14f);
                    return true;
                case "regenOn":
                    ShockRing(x, y, h * 0.9f, 20, Mend, false);
                    Flash(x, y, Mend, h * 0.6f, 16, 0.45f);
                    return true;
                case "regen":
                    for (int i = 0; i < 3; i++) Sparks(x + Random.Range(-0.3f, 0.3f) * h, y + Random.Range(-0.4f, 0.1f) * h, Mend, 1, 0.35f, 26);
                    return true;

                case "kraken":
                    kraken?.Destroy();
                    kraken = new KrakenScene(this, root, w, e.port);
                    shakeRequest = Mathf.Max(shakeRequest, 5);
                    return true;
                case "krakenReach": case "krakenEnd": return true;
                case "krakenSlap": // the length of it, across the floor
                {
                    var (x1, x2, top) = w.SolidFloor();
                    for (int i = 0; i < 6; i++)
                    {
                        float px = (float)w.SlapX((i + 0.5) / 6, x1, x2);
                        Later(i * 0.6f, () =>
                        {
                            GroundBlow(px, (float)top, 1.3f);
                            Droplets(px, (float)top + 2, Foam, 7, Vector2.up, 0.9f, 4.2f, 2.0f, 30, 0.15f);
                        });
                    }
                    shakeRequest = Mathf.Max(shakeRequest, 7);
                    return true;
                }
                case "seaCaught": Splash(x, y, 1.5f); shakeRequest = Mathf.Max(shakeRequest, 1.5f); return true;
                case "seaStruggle": Splash(x + Random.Range(-3f, 3f), y, 0.55f); return true;
                case "seaFree": Splash(x, (float)w.SeaY() < -1e8 ? y : (float)w.SeaY(), 1.2f); return true;
            }
            return false;
        }

        // The anchor (or a tentacle the size of a mast) into the floor: a gold ring along it, a crack, chips and embers.
        void GroundBlow(float x, float y, float k)
        {
            ShockRing(x, y + 0.4f, 24 * k, 15, DeepYellow, true);
            Flash(x, y + 1.5f, DeepYellow, 14 * k, 9);
            BurstSparks(x, y + 0.8f, DeepYellow, Mathf.RoundToInt(16 * k), 3.2f * k, Vector2.up, 0.45f, 22, 1.4f);
            BurstSparks(x, y + 0.8f, Amber, Mathf.RoundToInt(8 * k), 2.2f * k, Vector2.up, 0.6f, 26, 1.5f);
            Debris(x, y, Mathf.RoundToInt(7 * k), 1.5f * k, 1.7f * k);
            FloorCrack(x, y, 6 * k);
            DirDust(x + 2, y, 1, 9, 2.8f * k, 0.8f * k);
            DirDust(x - 2, y, -1, 9, 2.8f * k, 0.8f * k);
            shakeRequest = Mathf.Max(shakeRequest, 3.2f * k);
        }

        void SlapMark(float x, float y, float k)
        {
            ShockRing(x, y + 0.3f, 17 * k, 12, DeepYellow, true);
            BurstSparks(x, y + 0.6f, DeepYellow, Mathf.RoundToInt(9 * k), 2.4f * k, Vector2.up, 0.4f, 16, 1.1f);
            DirDust(x + 1, y, 1, 7, 2.1f * k, 0.6f * k);
            DirDust(x - 1, y, -1, 7, 2.1f * k, 0.6f * k);
        }

        void Splash(float x, float y, float k)
        {
            Droplets(x, y, Brine, Mathf.RoundToInt(16 * k), Vector2.up, 0.7f, 3.4f * k, 1.9f * k, 28, 0.15f);
            Droplets(x, y, Foam, Mathf.RoundToInt(12 * k), Vector2.up, 0.9f, 2.7f * k, 1.4f * k, 24, 0.15f);
            ShockRing(x, y + 0.3f, 16 * k, 18, Foam, true);
        }

        // Out of the boot: a fish, a bottle, an orange. It drops, bounces, rolls to a stop and is gone.
        void DropJunk(float x, float y, float floor, float side)
        {
            int which = Random.Range(0, BootJunk.Length);
            var asset = ModelLibrary.Get("assets/models/props/" + BootJunk[which] + ".glb");
            if (asset == null) return;
            const float life = 130, scale = 24;
            var pos = new Vector3(x, y, -2.5f);
            var vel = new Vector2(0.28f * side, 0.1f);
            float turn = Random.Range(0f, 360f), spin = -9 * side, last = 0, rest = which == 0 ? 0.7f : 0.75f;
            Droplets(x, y, Brine, 6, Vector2.down, 0.7f, 1.0f, 1.0f, 16, 0.14f);
            var go = new GameObject("From his boot");
            go.transform.SetParent(root, false);
            asset.Instantiate(go.transform);
            go.transform.localScale = Vector3.one * scale;
            live.Add(new Fx
            {
                go = go, life = life, update = (fx, t) =>
                {
                    float at = t * life;
                    for (; last + 1 <= at; last++)
                    {
                        vel.y -= 0.075f;
                        pos += (Vector3)vel;
                        turn += spin;
                        if (pos.y > floor + rest) continue;
                        pos.y = floor + rest;
                        if (vel.y < -0.25f) Droplets(pos.x, floor + 0.4f, Foam, 4, Vector2.up, 1, 0.9f, 0.7f, 12, 0.16f);
                        vel = new Vector2(vel.x * 0.72f, vel.y < -0.2f ? -vel.y * 0.42f : 0);
                        spin *= which == 0 ? 0.35f : 0.7f;
                        if (which == 0) { turn = Mathf.LerpAngle(turn, 180, 0.25f); if (vel.y == 0 && last % 17 == 0 && last < 95) { vel.y = 0.42f; spin = 5 * side; } } // (the fish isn't dead)
                    }
                    go.transform.localPosition = pos;
                    go.transform.localRotation = Quaternion.Euler(0, 22, turn);
                    go.transform.localScale = Vector3.one * scale * Mathf.Clamp01((1 - t) * 10);
                },
            });
        }

        // His blows' mark, in place of the shared one: a gold star with an amber edge, thrown embers and a ring.
        bool ScourgeHit(SimEvent e, AttackInfo info, Vector2 at)
        {
            var by = FxFighter(e.attacker);
            if (by == null || GameData.Character(by)?.anchor == null) return false;
            float power = Mathf.Clamp01((float)info.power), size = (13 + 24 * power) * (info.multi ? 0.7f : 1), rot = e.dx < 0 ? 180 - (float)e.angle : (float)e.angle;
            var way = new Vector2(Mathf.Cos(rot * Mathf.Deg2Rad), Mathf.Sin(rot * Mathf.Deg2Rad));
            string spark = power < 0.3f ? "hit-spark-light" : power < 0.65f ? "hit-spark-medium" : "hit-spark-heavy";
            SheetFx(spark, at.x, at.y, size * 1.15f, Amber, true, rot, e.dx < 0, 0.9f, -3.66f, false)?.mat.SetFloat("_Mono", 1);
            SheetFx(spark, at.x, at.y, size, DeepYellow, true, rot, e.dx < 0, 1, -3.7f, false)?.mat.SetFloat("_Mono", 1);
            BurstSparks(at.x, at.y, DeepYellow, 5 + (int)(15 * power), 2 + 3 * power, way, 0.5f, 18, 1.2f);
            BurstSparks(at.x, at.y, Amber, 2 + (int)(8 * power), 1.6f + 2 * power, way, 0.35f, 22, 1.3f);
            if (!info.multi && power >= 0.25f) ShockRing(at.x, at.y, size * 0.95f, 11, DeepYellow, false);
            if (power >= 0.65f)
            {
                Flash(at.x, at.y, HotYellow, size * 0.5f, 7);
                for (int i = 0; i < 4; i++) Streak(at.x, at.y, Quaternion.Euler(0, 0, Random.Range(-32f, 32f)) * way, size * Random.Range(0.7f, 1.2f), 0.9f, i % 2 == 0 ? HotYellow : DeepYellow, 10);
            }
            if (info.meteor) Sheet("spike-burst", at.x, at.y, 18 + 16 * power, DeepYellow, true, 180, false, 1, -3.66f);
            return true;
        }

        // The anchor's point along the floor: heavy and slow. Low dust that hangs where it was raised and settles, grit rolling
        // to a stop, a dull ember now and then, and a pale scratch behind it that fades.
        const int ScratchEvery = 4;
        readonly Dictionary<int, Vector3> scratchFrom = new Dictionary<int, Vector3>();
        readonly Dictionary<int, float> dustDue = new Dictionary<int, float>();

        void AnchorScrape(SimWorld w, Fighter f)
        {
            if (!(anchorDrag?.Invoke(f.port) is Vector3 at)) { scratchFrom.Remove(f.port); return; }
            float way = Mathf.Sign((float)f.vx);
            if (w.frame % ScratchEvery == 0)
            {
                if (scratchFrom.TryGetValue(f.port, out var from) && Mathf.Abs(at.x - from.x) < 12) Scratch(from, at);
                scratchFrom[f.port] = at;
            }
            // (dust by how far it has gone, so it lies in one low bank and not in balls)
            dustDue.TryGetValue(f.port, out float due);
            due += Mathf.Abs((float)f.vx) + 0.12f;
            bool puff = due >= (lowFx ? 3.4f : 1.5f);
            dustDue[f.port] = puff ? 0 : due;
            if (puff)
                haze.Add(new PuffBatch.Puff
                {
                    pos = new Vector3(at.x - way * Random.Range(0f, 1.6f), at.y + Random.Range(0.2f, 0.5f), at.z + Random.Range(-0.6f, 0.6f)),
                    vel = new Vector3(way * 0.05f, 0.01f, 0), drag = 0.95f, rise = 0.012f, size = Random.Range(0.65f, 1.15f), grow = 1.2f,
                    life = Random.Range(28f, 44f), erodeFrom = 0.1f, opacity = 0.3f,
                    lit0 = LandDustLit, lit1 = LandDustLit, shade0 = LandDustShade, shade1 = LandDustShade, spin = Random.Range(-0.01f, 0.01f),
                });
            if (lowFx) return;
            if (w.frame % 9 == 0) Droplets(at.x, at.y + 0.3f, DustShade, 1, new Vector2(-way, 0.9f), 0.5f, 0.45f, 0.42f, 26, 0.035f);
            if (w.frame % 23 == 0) Droplets(at.x, at.y + 0.3f, Amber, 1, new Vector2(-way, 1.3f), 0.4f, 0.55f, 0.38f, 22, 0.035f);
        }

        void Scratch(Vector3 a, Vector3 b)
        {
            float bite = Random.Range(0.35f, 1f); // (it skips and digs in)
            Spawn(PrimitiveType.Cube, DustLit, false, 48, (fx, t) =>
            {
                fx.go.transform.localPosition = (a + b) * 0.5f + new Vector3(0, 0.06f, 0);
                fx.go.transform.localRotation = Quaternion.FromToRotation(Vector3.right, b - a);
                fx.go.transform.localScale = new Vector3((b - a).magnitude + 0.05f, 0.09f * bite, 0.3f * (1 - 0.5f * t));
                fx.mat.SetColor("_Color", new Color(DustLit.r, DustLit.g, DustLit.b, 0.32f * bite * (1 - t)));
            });
        }

        // What goes on for a while: his anchor along the floor, ink dripping off whoever's in it.
        void ScourgeLoops(SimWorld w)
        {
            foreach (var f in w.fighters) if (GameData.Character(f)?.anchor != null) AnchorScrape(w, f);
            foreach (var f in w.fighters)
                if (f.inkSlow > 0 && f.IsActive && w.frame % 4 == 0)
                {
                    float h = (float)GameData.Character(f).height;
                    Droplets((float)f.x + Random.Range(-0.24f, 0.24f) * h, (float)f.y + Random.Range(0.2f, 0.8f) * h, InkDark, 1, Vector2.down, 0.3f, 0.35f, 1.2f, 18, 0.12f);
                }
        }

        void ClearScourge()
        {
            kraken?.Destroy();
            kraken = null;
            scratchFrom.Clear();
            dustDue.Clear();
        }
    }
}
