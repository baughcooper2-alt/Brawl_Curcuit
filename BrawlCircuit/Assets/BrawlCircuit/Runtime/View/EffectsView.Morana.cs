// =============================================================================
// EffectsView.Morana.cs - what shows round Morana, drawn from the sim's events and state (Sim/Engine/Morana.cs). The owner's rule: whatever
// swipes leaves yellow and lands in yellow, and her gas and what is in the barrel are yellow too (tools/fighters/morana/effects.py).
//   * her gas: every puff the rules have (SimWorld.gas), solid behind the fighters and thin in front, so whoever is in it is still seen
//   * the blasts out of the gun and the needle, what the needle leaves in them, choking, a blow on someone who has breathed enough of it
//   * a cell of her comb opening round every hit she lands; the resin's splash
//   * the Final Smash: the cloud as wide as the rules say it is, its edge marked, then the tank going up
// Presentation only.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Feel;
using BrawlCircuit.Render;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        public static readonly Color MorCore = new Color(1f, 0.99f, 0.70f), MorGold = new Color(1f, 0.88f, 0.10f), MorAmber = new Color(0.98f, 0.76f, 0.04f), MorResin = new Color(1f, 0.80f, 0.06f);
        static readonly Color MorLit = new Color(1f, 0.93f, 0.36f), MorShade = new Color(0.88f, 0.70f, 0.08f), MorDeep = new Color(0.36f, 0.25f, 0.01f);

        int morFrame = -1;
        readonly Dictionary<(int, int), int> morCells = new Dictionary<(int, int), int>();
        GameObject morDome, morEdge;
        Material morDomeMat, morEdgeMat;

        // One puff of it. seen: how much it covers (0: a solid one, behind the fighters: a puff is as deep as its nearest side, so the bigger it gets the further back it goes).
        void MorPuff(float x, float y, Vector3 vel, float size, float life, float seen = 0, float grow = 0.9f, float drag = 0.92f, float whole = 0.35f)
        {
            float u = Random.value;
            size *= Random.Range(0.8f, 1.15f);
            var p = new PuffBatch.Puff
            {
                pos = new Vector3(x, y, seen > 0 ? -2.5f + Random.Range(-1f, 1f) : 5.5f + size * (1 + grow) * 0.9f), vel = vel, drag = drag, rise = 0.02f, size = size, grow = grow,
                life = life * Random.Range(0.85f, 1.15f), erodeFrom = whole, spin = Random.Range(-0.02f, 0.02f), opacity = seen,
                lit0 = Color.Lerp(MorLit, MorCore, 0.5f * u), lit1 = MorLit, shade0 = Color.Lerp(MorShade, MorAmber, u), shade1 = MorShade,
            };
            (seen > 0 ? haze : puffs).Add(p);
        }

        // Gas let out all at once, from (x, y) along dir: a hot flash at the mouth of it, a cone of it rolling out, thin gas after.
        void MorBlast(float x, float y, Vector2 dir, float v, float reach = 11)
        {
            float a0 = Mathf.Atan2(dir.y, dir.x);
            Flash(x, y, MorCore, 9 * v, 6);
            StarBurst(x, y, MorGold, 9 * v, 7);
            int n = lowFx ? 5 : 11;
            for (int i = 0; i < n; i++)
            {
                float u = i / (n - 1f), a = a0 + Random.Range(-0.34f, 0.34f), sp = reach * v * (0.05f + 0.15f * u);
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                puffs.Add(new PuffBatch.Puff
                {
                    pos = new Vector3(x, y, -1.5f + Random.Range(-1f, 1f)) + d * 2 * u, vel = d * sp, drag = 0.86f, rise = 0.03f, size = (1.5f + 1.7f * u) * v, grow = 1.3f, life = 18 + 14 * u, erodeFrom = 0.3f, cool = 0.5f,
                    lit0 = MorCore, lit1 = MorLit, shade0 = MorGold, shade1 = MorShade, spin = Random.Range(-0.05f, 0.05f),
                });
                if (i % 2 == 0) MorPuff(x, y, d * sp * 0.8f, 3.2f * v, 46, 0.32f, 1.6f, 0.88f);
            }
            BurstSparks(x, y, MorGold, lowFx ? 5 : 11, 2.3f * v, dir, 0.85f, 15, 0.9f);
        }

        // A cell of her comb: six sides, opening.
        void MorComb(float x, float y, float size, float life, float turn)
        {
            MeshFx(HexMesh(), MorGold, false, life, (fx, t) =>
            {
                float e = 1 - (1 - t) * (1 - t);
                fx.go.transform.localPosition = new Vector3(x, y, -3.1f);
                fx.go.transform.localRotation = Quaternion.Euler(0, 0, turn + 14 * e);
                fx.go.transform.localScale = Vector3.one * size * (0.35f + 0.65f * e);
                fx.mat.SetColor("_Color", new Color(MorGold.r, MorGold.g, MorGold.b, 0.85f * (1 - t * t)));
            });
        }

        // One-shots; true if the event is fully handled here.
        bool MoranaEvent(SimWorld w, SimEvent e)
        {
            float x = (float)e.x, y = (float)e.y, fx = x + (float)e.dx, fy = y + (float)e.dy, v = Mathf.Max(0.4f, (float)e.r);
            switch (e.type)
            {
                case "hit" when MorOf(e.attacker) != null: // (with what everyone's hits have)
                {
                    float power = CombatFeel.Info(e, out var info) ? (float)info.power : 0.3f;
                    var at = CombatFeel.ContactPoint(w, e);
                    float turn = Random.Range(0f, 60f), size = 4.5f + 11 * power;
                    MorComb(at.x, at.y, size, 10 + 5 * power, turn);
                    int bits = lowFx ? 1 : 2 + (int)(4 * power);
                    for (int i = 0; i < bits; i++) { float a = Random.Range(0f, 6.28f); MorComb(at.x + Mathf.Cos(a) * size * 0.9f, at.y + Mathf.Sin(a) * size * 0.9f, size * Random.Range(0.12f, 0.24f), 13, turn + 30); }
                    return false;
                }
                case "morBlast": case "morFlume":
                {
                    bool up = e.type == "morFlume";
                    var from = bonePos?.Invoke(e.port, "muzzle") ?? new Vector3(fx, fy, 0);
                    MorBlast(from.x, from.y, up ? Vector2.up : new Vector2(Mathf.Sign((float)e.dx), 0.04f), v, up ? 10 : 12);
                    if (FloorUnder(x, y, 3) is float floor) DirDust(x, floor, -Mathf.Sign((float)e.dx), 5, 1.8f, 0.7f);
                    shakeRequest = Mathf.Max(shakeRequest, 1.6f * v);
                    return true;
                }
                case "morVent": MorBlast(fx, fy, Vector2.up, 0.62f * v, 10); return true;
                case "morLow":
                    MorBlast(fx, fy, new Vector2(Mathf.Sign((float)e.dx), 0.06f), 0.6f * v, 11);
                    DirDust(fx, y + 0.4f, Mathf.Sign((float)e.dx), 5, 2.0f, 0.7f);
                    return true;
                case "morPuff":
                    for (int i = 0; i < 5; i++) MorPuff(fx, fy, new Vector3(Mathf.Sign((float)e.dx) * Random.Range(0.1f, 0.4f), Random.Range(0f, 0.25f), 0), 2.2f, 40, i < 2 ? 0 : 0.4f, 1.4f);
                    return true;
                case "morMask":
                    Flash(x, y, MorCore, 9, 8);
                    StarBurst(x, y, Color.white, 10, 8);
                    BurstSparks(x, y, MorGold, 10, 1.8f, new Vector2((float)e.dir, 1).normalized, 0.6f, 16, 0.8f);
                    for (int i = 0; i < 5; i++) MorPuff(x, y, new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0.1f, 0.5f), 0), 1.8f, 30, i < 2 ? 0 : 0.45f, 1.5f);
                    shakeRequest = Mathf.Max(shakeRequest, 1.5f);
                    return true;
                case "morHover": WindStreaks(new Vector3(x, y - 6, -1), Vector2.down, 6, 4); return true;
                case "morDry": // nothing left in it but a cough
                {
                    var from = bonePos?.Invoke(e.port, "muzzle") ?? new Vector3(x, y, 0);
                    for (int i = 0; i < 3; i++) MorPuff(from.x, from.y, new Vector3(Random.Range(-0.1f, 0.1f), 0.12f, 0), 1.1f, 24, 0.5f, 1.2f);
                    return true;
                }
                case "morResin": Droplets(x, y, MorResin, 5, new Vector2((FxFighter(e.port)?.facing ?? 1) * 0.8f, 0.6f), 0.6f, 1.1f, 0.6f, 18); return true;
                case "gasTick": MorPuff(x, y + 3, new Vector3(Random.Range(-0.1f, 0.1f), 0.2f, 0), 1.7f, 22, 0.5f, 1.1f); return true;
                case "gasClear": // blown apart
                    for (int i = 0; i < 4; i++) { float a = i * 1.57f + Random.value; MorPuff(x, y, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * 0.7f, (float)e.r * 0.4f, 16, 0.4f, 1.4f); }
                    WindStreaks(new Vector3(x, y, -1), Vector2.up, (float)e.r * 0.7f, 2);
                    return true;
                case "choke": // three coughs
                {
                    int port = e.port;
                    for (int i = 0; i < 3; i++)
                        Later(i * 10, () =>
                        {
                            var f = FxFighter(port);
                            if (f == null || !f.choking) return;
                            float hx = (float)f.x + f.facing * 3, hy = (float)(f.y + GameData.Character(f).height * 0.82);
                            for (int k = 0; k < 3; k++) MorPuff(hx, hy, new Vector3(f.facing * Random.Range(0.25f, 0.6f), Random.Range(-0.05f, 0.2f), 0), 1.6f, 22, k == 0 ? 0 : 0.55f, 1.4f);
                            BurstSparks(hx, hy, MorGold, 3, 1.1f, new Vector2(f.facing, 0.2f), 0.9f, 12, 0.6f);
                        });
                    MorComb(x, y, 9, 14, 0);
                    return true;
                }
                case "gasBlow": // what they had breathed goes with it
                    Flash(x, y, MorGold, 20, 9, 0.8f);
                    MorComb(x, y, 19, 14, 30);
                    MorComb(x, y, 12, 11, 0);
                    for (int i = 0; i < (lowFx ? 4 : 9); i++) { float a = i * 0.7f; MorPuff(x, y, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * 1.1f, 2.6f, 26, i % 3 == 0 ? 0 : 0.45f, 1.3f, 0.86f); }
                    shakeRequest = Mathf.Max(shakeRequest, 2.4f);
                    return true;
                case "poisoned" when MorOf(e.attacker) != null:
                    Flash(x, y, MorAmber, 12, 10, 0.7f);
                    MorComb(x, y, 11, 13, 0);
                    SoulMotes(x, y, 10, 9, MorGold, false, 20);
                    Droplets(x, y, MorAmber, 7, Vector2.up, 1.2f, 1.2f, 0.6f, 20);
                    return true;
                case "poisonTick" when FxFighter(e.port) is Fighter hurt && MorOf(hurt.poisonBy) != null:
                    BurstSparks(x, y, MorAmber, 3, 0.8f, Vector2.up, 0.7f, 14, 0.7f);
                    return true;
                case "sink": Dust(x, y, 4, 4); return true;
                case "explode" when e.id == "goo":
                    MorSplash(x, y, (float)e.r);
                    return true;
                case "burst" when e.id == "resin" || e.id == "resinOn": return true; // (the splash is its own event)
                case "landBurst" when e.id == "resin" || e.id == "resinOn": Droplets(x, y, MorResin, 6, Vector2.up, 1.1f, 1.0f, 0.6f, 16); return true;
                case "morBurst": MorBurst(x, y, (float)e.r, e.port); return true;
            }
            return false;
        }

        MoranaSpec MorOf(int port) => FxFighter(port) is Fighter f ? GameData.Character(f).morana : null;

        // A glob going up: thrown out in ropes and drops, a comb of light in the middle.
        void MorSplash(float x, float y, float r)
        {
            Flash(x, y, MorCore, r * 0.9f, 6);
            Flash(x, y, MorResin, r * 1.7f, 11, 0.6f);
            MorComb(x, y, r * 1.1f, 13, Random.Range(0f, 60f));
            ShockRing(x, y, r * 1.5f, 11, MorGold, false);
            Droplets(x, y, MorResin, lowFx ? 6 : 16, Vector2.up, Mathf.PI, 2.6f, r * 0.13f, 30);
            Droplets(x, y, MorGold, lowFx ? 3 : 8, Vector2.up, Mathf.PI, 3.2f, r * 0.08f, 22);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.05f + Random.value;
                puffs.Add(new PuffBatch.Puff
                {
                    pos = new Vector3(x, y, -1), vel = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * r * 0.10f, drag = 0.84f, size = r * 0.28f, grow = 0.8f, life = Random.Range(16f, 22f), erodeFrom = 0.25f, cool = 0.6f,
                    lit0 = MorCore, lit1 = MorResin, shade0 = MorAmber, shade1 = new Color(0.74f, 0.53f, 0.03f), spin = Random.Range(-0.05f, 0.05f),
                });
            }
            if (FloorUnder(x, y, r) is float floor) ShockRing(x, floor + 0.4f, r * 1.7f, 12, MorAmber, true);
            shakeRequest = Mathf.Max(shakeRequest, 2.2f);
        }

        // The tank: everything round her goes up with it, out to the edge of the cloud.
        void MorBurst(float x, float y, float r, int port)
        {
            ScreenFlash(MorCore, 0.55f, 16);
            var from = bonePos?.Invoke(port, "tank") ?? new Vector3(x, y, 0);
            StarBurst(from.x, from.y, Color.white, r * 0.7f, 12);
            Flash(x, y, MorGold, r * 1.1f, 22, 0.8f);
            for (int i = 0; i < 3; i++) { int k = i; Later(k * 3, () => { ShockRing(x, y, r * (1.5f + 0.3f * k), 20, k == 1 ? Color.white : MorGold, false); MorComb(x, y, r * (0.5f + 0.32f * k), 20, 30 * k); }); }
            int n = lowFx ? 22 : 60;
            for (int i = 0; i < n; i++)
            {
                float a = i * 2.39996f, d = Mathf.Sqrt((i + 0.5f) / n);
                var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                bool front = i % 5 == 0; // (a few small ones in front; the big ones behind whoever it hits)
                float size = front ? 4 : Mathf.Min(r * Random.Range(0.10f, 0.17f), 16);
                puffs.Add(new PuffBatch.Puff
                {
                    pos = new Vector3(x, y, front ? -1.5f : 5 + size * 1.8f) + dir * r * d * 0.8f, vel = dir * r * (0.018f + 0.03f * d), drag = 0.90f, rise = 0.05f, size = size, grow = 0.9f, life = Random.Range(26f, 52f), erodeFrom = 0.3f,
                    cool = 0.5f, lit0 = MorCore, lit1 = MorLit, shade0 = MorGold, shade1 = MorShade, spin = Random.Range(-0.04f, 0.04f),
                });
            }
            BurstSparks(from.x, from.y, MorCore, lowFx ? 12 : 34, 5.5f, Vector2.up, 0, 26, 1.4f);
            if (FloorUnder(x, y, r) is float floor) { ShockRing(x, floor + 0.5f, r * 1.4f, 22, MorGold, true); FloorCrack(x, floor, 14); DirDust(x + 6, floor, 1, 10, 4, 1.4f); DirDust(x - 6, floor, -1, 10, 4, 1.4f); }
            shakeRequest = Mathf.Max(shakeRequest, 6);
        }

        void MoranaLoops(SimWorld w)
        {
            bool tick = w.frame != morFrame; // (once a frame of the match, however fast the screen is)
            morFrame = w.frame;
            if (tick && w.gas.Count > 0) DrawGas(w);
            float cloud = 0;
            foreach (var f in w.fighters)
            {
                if (!f.IsActive) continue;
                var def = GameData.Character(f);
                var s = def.morana;
                if (tick && f.fume >= (MorOf(f.fumeBy)?.mark ?? 101) && w.frame % 16 == f.port * 4 % 16) // breathed enough of it for her next blow: a thin curl off the shoulders
                    MorPuff((float)f.x + Random.Range(-3f, 3f), (float)(f.y + def.height * 0.75), new Vector3(0, 0.16f, 0), 1.3f, 30, 0.42f, 1.2f);
                if (s == null) continue;
                if (def.breaker != null && f.state == FState.SPECIAL && f.move == def.breaker.move)
                {
                    float r = (float)w.CloudR(f, def, f.stateFrame);
                    if (r > 0) { cloud = r; Cloud(w, f, def, s, r, tick); }
                    else if (tick && f.stateFrame > 8 && f.stateFrame <= s.final.from && bonePos?.Invoke(f.port, "tank") is Vector3 tank) SoulMotes(tank.x, tank.y, 3, 16, MorGold, true, 12);
                }
                if (!tick || f.hitlag > 0 || f.state != FState.SPECIAL) continue;
                if (f.move == s.fume && f.gas > 0 && bonePos?.Invoke(f.port, "muzzle") is Vector3 m) // the jet
                {
                    var g = bonePos(f.port, "gun") ?? m - new Vector3(f.facing, 0, 0);
                    var d = m - g;
                    d.z = 0;
                    d = d.sqrMagnitude > 0.01f ? d.normalized : new Vector3(f.facing, 0, 0);
                    puffs.Add(new PuffBatch.Puff
                    {
                        pos = new Vector3(m.x, m.y, -1.5f + Random.Range(-0.4f, 0.4f)), vel = (d + (Vector3)Random.insideUnitCircle * 0.12f) * 1.25f, drag = 0.88f, rise = 0.01f, size = 0.95f, grow = 3.2f, life = Random.Range(15f, 21f), erodeFrom = 0.3f,
                        lit0 = MorCore, lit1 = MorLit, shade0 = MorGold, shade1 = MorShade, spin = Random.Range(-0.06f, 0.06f),
                    });
                    if (w.frame % 5 == 0) BurstSparks(m.x, m.y, MorCore, 1, 1.4f, d, 1, 10, 0.6f);
                }
                else if (f.move == "uspecial" && f.stateFrame >= 9 && f.stateFrame < 82 && w.frame % 2 == 0) // flying: crumbs of light off her wings
                    BurstSparks((float)f.x + Random.Range(-3f, 3f), (float)(f.y + def.height * 0.6), Random.value < 0.4f ? MorCore : MorGold, 1, 0.5f, new Vector2(-(float)f.vx, -(float)f.vy - 0.3f).normalized, 0.9f, 22, 0.7f);
            }
            if (morDome != null && cloud <= 0 && morDome.activeSelf) { morDome.SetActive(false); morEdge.SetActive(false); }
        }

        // Her neutral special's cloud, one frame's share of it. However many puffs hang in one place, no more is drawn there than it takes to fill it.
        void DrawGas(SimWorld w)
        {
            morCells.Clear();
            int every = lowFx ? 18 : 8;
            foreach (var g in w.gas)
            {
                var cell = (Mathf.RoundToInt((float)g.x / 5), Mathf.RoundToInt((float)g.y / 5));
                morCells.TryGetValue(cell, out int n);
                morCells[cell] = n + 1;
                if (n >= 2) continue;
                int turn = g.age + g.uid * 3;
                float left = Mathf.Clamp01(g.life / 50f), r = (float)g.r;
                var off = Random.insideUnitCircle * r * 0.45f;
                if (turn % every == 0) MorPuff((float)g.x + off.x, (float)g.y + off.y, new Vector3(Random.Range(-0.05f, 0.05f), Random.Range(-0.01f, 0.05f), 0), r * 0.62f, 42, 0.36f * (0.35f + 0.65f * left), 0.7f, 0.97f);
                if (turn % (every * 2) == 3 && left > 0.5f) MorPuff((float)g.x + off.x, (float)g.y + off.y, new Vector3(Random.Range(-0.04f, 0.04f), 0.02f, 0), r * 0.55f, 36, 0, 0.6f, 0.97f);
            }
        }

        // The Final Smash's: a tint over all of it and a line round it (where it hurts and where it doesn't), and gas rolling inside.
        void Cloud(SimWorld w, Fighter f, CharacterDef def, MoranaSpec s, float r, bool tick)
        {
            float x = (float)f.x, y = (float)SimWorld.CloudY(f, def), near = Mathf.InverseLerp(s.final.grown, s.final.burst, f.stateFrame);
            if (morDome == null)
            {
                (GameObject, Material) Flat(string name, Mesh mesh)
                {
                    var mat = Mats.Unlit(MorGold, false);
                    var go = new GameObject(name);
                    go.transform.SetParent(root, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                    return (go, mat);
                }
                (morDome, morDomeMat) = Flat("Morana's cloud", DiscMesh());
                (morEdge, morEdgeMat) = Flat("Morana's cloud, its edge", MorRim());
            }
            morDome.SetActive(true);
            morEdge.SetActive(true);
            morDome.transform.localPosition = new Vector3(x, y, 9);
            morEdge.transform.localPosition = new Vector3(x, y, -2);
            morDome.transform.localScale = morEdge.transform.localScale = Vector3.one * r;
            float beat = 0.5f + 0.5f * Mathf.Sin(f.stateFrame * (0.12f + 0.4f * near * near)); // (quicker as it's about to go)
            morDomeMat.SetColor("_Color", new Color(MorGold.r, MorGold.g, MorGold.b, 0.50f + 0.12f * near * beat));
            var line = Color.Lerp(MorGold, Color.white, near * beat);
            morEdgeMat.SetColor("_Color", new Color(line.r, line.g, line.b, 0.60f + 0.35f * near * beat));
            if (!tick) return;
            // Few and long-lived, each in a place of its own (a sequence that fills a square evenly, bent into the disc) and none under the floor: a puff is dear to draw and
            // these are the size of a fighter. Thrown about at random it took five times as many to fill it.
            float floor = FloorUnder(x, y, r) ?? y - r;
            Vector2 Above(Vector2 at) => new Vector2(at.x, y + at.y < floor + 2 ? Mathf.Abs(floor + 2 - y - at.y) + floor + 2 - y : at.y);
            for (int i = 0; i < (w.frame % 2 == 0 ? lowFx ? 1 : 2 : lowFx ? 0 : 1); i++)
            {
                int k = w.frame % 4096 * 2 + i;
                float a = k * 0.7548777f % 1 * 6.28319f, d = Mathf.Sqrt(k * 0.5698403f % 1) * 0.88f * r;
                var at = Above(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d);
                MorPuff(x + at.x, y + at.y, new Vector3(-at.y, at.x, 0) / Mathf.Max(1, r) * 0.12f + new Vector3(at.x, at.y, 0) * 0.002f, Mathf.Min(r * 0.13f + 2, 22), 80, 0, 0.8f, 0.98f, 0.6f);
            }
            if (w.frame % (lowFx ? 24 : 12) == 0) // (thin in front: whoever is in it is still seen)
            {
                var at = Above(Random.insideUnitCircle * r * 0.8f);
                MorPuff(x + at.x, y + at.y, new Vector3(0.1f, 0.02f, 0), Mathf.Min(r * 0.13f + 2, 22), 70, 0.13f, 0.8f, 0.98f, 0.6f);
            }
            if (w.frame % (lowFx ? 4 : 2) == 0) // the edge of it, rolling
            {
                float a = Random.Range(0f, 6.283f);
                var at = Above(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * 0.95f);
                MorPuff(x + at.x, y + at.y, new Vector3(-at.y, at.x, 0) / Mathf.Max(1, r) * 0.4f, r * 0.04f + 1.6f, 30, 0, 0.6f, 0.96f);
            }
            if (w.frame % 2 == 0 && bonePos?.Invoke(f.port, "sting") is Vector3 st) MorPuff(st.x, st.y, new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(-1.2f, 1.2f), 0), 1.6f, 20, 0, 1.8f, 0.9f);
            if (near > 0.4f && w.frame % 7 == 0 && bonePos?.Invoke(f.port, "tank") is Vector3 tk) { BurstSparks(tk.x, tk.y, MorCore, 4, 2.4f, Vector2.up, 0.3f, 13, 0.8f); shakeRequest = Mathf.Max(shakeRequest, 0.8f * near); }
        }

        // A thinner ring than the others: it goes as far as her cloud did.
        static Mesh morRim;
        static Mesh MorRim()
        {
            if (morRim != null) return morRim;
            const int n = 96;
            var outer = Circle(n, 1);
            var inner = Circle(n, 0.978f);
            var v = new Vector3[n * 2];
            var tris = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                v[i] = outer[i];
                v[n + i] = inner[i];
                tris[i * 6] = i; tris[i * 6 + 1] = j; tris[i * 6 + 2] = n + i;
                tris[i * 6 + 3] = j; tris[i * 6 + 4] = n + j; tris[i * 6 + 5] = n + i;
            }
            return morRim = MakeMesh(v, tris);
        }

        void ClearMorana()
        {
            foreach (var o in new Object[] { morDome, morEdge, morDomeMat, morEdgeMat }) if (o != null) Object.Destroy(o);
            morDome = morEdge = null;
            morFrame = -1;
        }
    }
}
