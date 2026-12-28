// =============================================================================
// EffectsView.Maverick.cs - what shows round Maverick (Sim/Engine/Maverick.cs). The owner's rule: whatever swipes leaves white and lands
// with white; whatever explodes looks like an explosion, yellow and orange inside, purple-grey smoke after (his model sheet).
//   * his bombs, the dynamite and the flak going up; the mushroom cloud his Circuit Breaker ends on
//   * wind off his wings: along the floor (down smash), straight down (up special, both meter moves), off their tips as he glides
//   * where the next bomb would land, where each one falling will, and every ring of Carpet Rollout
//   * the fuse burning in his hand, a feather let go of when there's no bomb to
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
        static readonly Color MavCore = new Color(1f, 0.93f, 0.55f), MavHot = new Color(1f, 0.70f, 0.10f), MavEdge = new Color(1f, 0.43f, 0.05f), MavSmoke = new Color(0.62f, 0.58f, 0.66f),
                              MavDark = new Color(0.36f, 0.33f, 0.41f), MavWind = new Color(0.93f, 0.96f, 1f), MavMark = new Color(1f, 0.36f, 0.12f);

        readonly List<(GameObject go, Material mat)> mavRings = new List<(GameObject, Material)>();
        int mavRingsUsed;

        // One-shots; true if the event is fully handled here.
        bool MaverickEvent(SimWorld w, SimEvent e)
        {
            float x = (float)e.x, y = (float)e.y, fx = x + (float)e.dx, fy = y + (float)e.dy, v = Mathf.Max(0.4f, (float)e.r);
            switch (e.type)
            {
                case "mavBlast": MavBlast(fx, fy, 9 * v); return true;
                case "mavFlak": MavBlast(fx, fy, 9 * v, v > 0.9f); return true;
                case "explode" when e.id == "bombBurst" || e.id == "carpetBurst" || e.id == "diveBurst": MavBlast(x, y, (float)e.r * 1.25f); return true;
                case "explode" when e.id == "warheadBurst":
                    ScreenFlash(MavCore, 0.5f, 14);
                    MavBlast(x, y, (float)e.r * 1.2f);
                    return true;
                case "burst" when e.id == "bomb" || e.id == "bombLob" || e.id == "carpetBomb": return true; // (its blast is its own event)
                case "landBurst" when e.id == "bomb" || e.id == "bombLob" || e.id == "carpetBomb": return true;

                case "mavGust": // out along the floor
                {
                    float s = Mathf.Sign((float)e.dx);
                    WindBlast(fx, fy + 3 * v, s > 0 ? 6 : 174, 20 * v, 13);
                    DirDust(fx, fy, s, 7, 2.6f * v, 0.8f * v);
                    WindStreaks(new Vector3(fx, fy + 3 * v, -1), new Vector2(s, 0.12f), 4 * v, 5);
                    shakeRequest = Mathf.Max(shakeRequest, 1.8f * v);
                    return true;
                }
                case "mavDowndraft": // straight down, and out from where it meets the floor
                {
                    ShockCones(fx, fy, Vector2.down, 13 * v, 0.8f, MavWind);
                    for (int i = -1; i <= 1; i++) WindBlast(fx + i * 8 * v, fy + 2, -90 + i * 7, 30 * v, 15);
                    WindStreaks(new Vector3(fx, fy, -1), Vector2.down, 11 * v, 9);
                    ShockRing(fx, fy + 2, 24 * v, 14, Color.white, true);
                    Feathers(new Vector3(fx, fy + 10, -1), 4, 1.6f);
                    float? floor = FloorUnder(fx, fy + 4, 26);
                    if (floor != null) { DirDust(fx + 2, floor.Value, 1, 8, 2.6f * v, 0.9f * v); DirDust(fx - 2, floor.Value, -1, 8, 2.6f * v, 0.9f * v); }
                    shakeRequest = Mathf.Max(shakeRequest, 2.2f * v);
                    return true;
                }
                case "mavDust":
                    Dust(fx, fy, 9, 7 * v);
                    ShockRing(fx, fy + 0.4f, 16 * v, 13, Color.white, true);
                    shakeRequest = Mathf.Max(shakeRequest, 1.6f * v);
                    return true;
                case "mavFeather": Feathers(new Vector3(fx, fy, -1), 1, 3f); return true; // all he had
                case "mavSpent": return true;
                case "mavReload": // one more on the crate
                {
                    var at = bonePos?.Invoke(e.port, "crate") ?? new Vector3(x, y, 0);
                    StarBurst(at.x, at.y + 4, Color.white, 5, 9);
                    return true;
                }
                case "mavGlide": // the wings catch the air
                    foreach (var s in new[] { ".l", ".r" }) if (bonePos?.Invoke(e.port, "handslot" + s) is Vector3 p) WindStreaks(p, Vector2.up, 2, 2);
                    Feathers(new Vector3(x, y, -1), 1, 1.4f);
                    return true;
            }
            return false;
        }

        // Fire, then smoke. full: with everything (a small one in the air goes without the floor's share and the long smoke).
        void MavBlast(float x, float y, float r, bool full = true)
        {
            float s = r / 10;
            float? floor = full ? FloorUnder(x, y, r * 0.7f) : null;
            if (floor != null) y = Mathf.Max(y, floor.Value + r * 0.35f);
            Flash(x, y, Color.white, r * 1.2f, 5);
            Flash(x, y, MavHot, r * 2.1f, 11, 0.55f);
            StarBurst(x, y, MavCore, r * 1.35f, 8);
            ShockRing(x, floor ?? y, r * 2.2f, 13, MavCore, floor != null);
            int rays = full ? 11 : 7;
            float a0 = Random.value * Mathf.PI * 2;
            for (int i = 0; i < rays; i++)
            {
                float a = a0 + (i + Random.Range(-0.25f, 0.25f)) * Mathf.PI * 2 / rays;
                Streak(x, y, new Vector2(Mathf.Cos(a), Mathf.Sin(a)), r * Random.Range(1.2f, 2.0f), 1.5f * s, i % 2 == 0 ? MavCore : MavEdge, 9);
            }
            // the fire: a yellow middle in an orange edge, gone grey by the end
            int n = Mathf.Clamp(6 + (int)(r * 0.3f), 6, 14);
            for (int i = 0; i < n; i++)
            {
                float a = (i + Random.Range(-0.3f, 0.3f)) * Mathf.PI * 2 / n, far = i % 3 == 0 ? 0.35f : 1;
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * far;
                puffs.Add(new PuffBatch.Puff
                {
                    pos = new Vector3(x, y, -1.5f + Random.Range(-0.5f, 0.5f)) + d * r * 0.18f, vel = d * r * 0.085f, drag = 0.86f, rise = r * 0.008f,
                    size = r * Random.Range(0.27f, 0.38f), grow = 0.9f, life = Random.Range(20f, 27f), erodeFrom = 0.5f, cool = 0.8f,
                    lit0 = far < 1 ? MavCore : MavHot, lit1 = MavEdge, shade0 = MavEdge, shade1 = MavDark, spin = Random.Range(-0.04f, 0.04f),
                });
            }
            // the smoke rolling out behind it
            n = full ? Mathf.Clamp(8 + (int)(r * 0.3f), 8, 18) : 6;
            Later(3, () =>
            {
                for (int i = 0; i < n; i++)
                {
                    float a = (i + Random.Range(-0.3f, 0.3f)) * Mathf.PI * 2 / n;
                    var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.85f + 0.15f, 0);
                    puffs.Add(new PuffBatch.Puff
                    {
                        pos = new Vector3(x, y, 1.5f + Random.Range(-1f, 1f)) + d * r * Random.Range(0.35f, 0.6f), vel = d * r * 0.05f, drag = 0.89f, rise = r * 0.014f,
                        size = r * Random.Range(0.28f, 0.40f), grow = 1.0f, life = Random.Range(30f, 44f) * (full ? 1 : 0.7f), erodeFrom = 0.4f,
                        lit0 = MavSmoke, lit1 = MavSmoke, shade0 = MavDark, shade1 = MavDark, spin = Random.Range(-0.03f, 0.03f),
                    });
                }
            });
            Sparks(x, y, MavHot, full ? 12 : 6, 2.6f * s, 20);
            shakeRequest = Mathf.Max(shakeRequest, Mathf.Min(5, (full ? 1.6f : 0.6f) + r / 9));
            if (floor == null) return;
            FloorCrack(x, floor.Value, r * 0.6f);
            DirDust(x + r * 0.3f, floor.Value, 1, 6, 0.24f * r, 0.09f * r);
            DirDust(x - r * 0.3f, floor.Value, -1, 6, 0.24f * r, 0.09f * r);
            Debris(x, floor.Value + 1, 5 + (int)(3 * s), 1.0f * s, 1.5f * s);
        }

        // Seen from space: out of the ground at `at` along `up`, everything growing together and slower and slower. u: how long a unit is.
        void Mushroom(Vector3 at, Vector3 up, float u, float frames)
        {
            up.Normalize();
            Vector3 a = Vector3.Cross(up, Vector3.forward).normalized, b = Vector3.Cross(up, a);
            float keep = Mathf.Exp(-1.25f / 60);
            void Lump(Vector3 to, float size, float heat, Color cold)
            {
                puffs.Add(new PuffBatch.Puff
                {
                    pos = at, vel = to * u * (1 - keep), drag = keep, size = size * u * 0.14f, grow = 6.1f, life = frames, erodeFrom = 0.97f, cool = 0.35f + 0.5f * heat,
                    lit0 = Color.Lerp(MavHot, MavCore, heat), lit1 = cold, shade0 = MavEdge, shade1 = Color.Lerp(cold, MavDark, 0.75f), spin = Random.Range(-0.004f, 0.004f),
                });
            }
            var ash = new Color(0.88f, 0.80f, 0.78f);
            for (int i = 0; i < 18; i++) // the stem
            {
                float h = i / 17f, wide = 0.20f + 0.21f * Mathf.Abs(h - 0.45f), t = i * 2.4f;
                Lump(up * 2.05f * h * 0.82f + (a * Mathf.Cos(t) + b * Mathf.Sin(t)) * wide * 0.45f, wide * 1.2f, 0.9f - 0.5f * h, ash);
            }
            foreach (var (n, far, high, size, heat) in new[] { (13, 0.80f, 0.86f, 0.38f, 0.5f), (9, 0.50f, 1.06f, 0.42f, 0.6f), (4, 0.18f, 1.17f, 0.42f, 0.7f), (11, 0.58f, 0.74f, 0.29f, 1f) }) // the cap
                for (int i = 0; i < n; i++)
                {
                    float t = Mathf.PI * 2 * i / n + far * 5, k = Random.Range(0.9f, 1.1f);
                    Lump(up * 2.05f * high * k + (a * Mathf.Cos(t) + b * Mathf.Sin(t)) * 0.98f * far * k, 0.98f * size * k, heat, ash);
                }
            for (int i = 0; i < 26; i++) // the dust going out round its foot
            {
                float t = Mathf.PI * 2 * i / 26, far = i % 2 == 0 ? 1.0f : 0.68f;
                Lump((a * Mathf.Cos(t) + b * Mathf.Sin(t)) * far - up * far * far * 0.09f, 0.20f, 0.25f, new Color(0.80f, 0.74f, 0.72f));
            }
            Flash(at.x, at.y, Color.white, 1.3f * u, 26);
            Flash(at.x, at.y, MavHot, 2.6f * u, 60, 0.45f);
        }

        // A thin ring on the floor, for this frame.
        void MavRing(float x, float y, float r, float alpha)
        {
            if (mavRingsUsed == mavRings.Count)
            {
                var mat = Mats.Unlit(MavMark, false);
                var go = new GameObject("Bomb ring");
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = RingMesh();
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                mavRings.Add((go, mat));
            }
            var (g, m) = mavRings[mavRingsUsed++];
            if (g == null) return;
            g.SetActive(true);
            g.transform.localPosition = new Vector3(x, y + 0.35f, -1);
            g.transform.localRotation = Quaternion.Euler(90, 0, 0);
            g.transform.localScale = Vector3.one * r;
            m.SetColor("_Color", new Color(MavMark.r, MavMark.g, MavMark.b, alpha));
        }

        void MaverickLoops(SimWorld w)
        {
            mavRingsUsed = 0;
            foreach (var p in w.projectiles)
                if (p.id == "bomb" || p.id == "bombLob" || p.id == "carpetBomb")
                {
                    if (GameData.Character(p).projectiles.TryGetValue(p.id, out var d) && w.BombLands(p.x, p.y, p.vx, p.vy, d.gravity, out double lx, out double ly)) MavRing((float)lx, (float)ly, 6, 0.85f);
                    if (w.frame % 2 == 0) BurstSparks((float)p.x, (float)p.y + 3, MavCore, 1, 0.7f, Vector2.up, 0.5f, 8, 0.6f); // (its fuse)
                }
            foreach (var f in w.fighters)
            {
                var def = GameData.Character(f);
                var s = def?.maverick;
                if (s == null || !f.IsActive) continue;
                if (f.state == FState.SPECIAL && f.move == s.carpet.move) // all eight, from the moment he's on his way up; each goes with its bomb
                    for (int i = 0; i < s.carpet.count && f.stateFrame >= s.carpet.up; i++)
                    {
                        if (f.stateFrame > s.carpet.drop + s.carpet.After(i)) continue;
                        w.CarpetRing(f, def, i, out double rx, out double ry);
                        float near = Mathf.Clamp01((f.stateFrame - s.carpet.up) / 14f);
                        MavRing((float)rx, (float)ry, 8 * (1.6f - 0.6f * near), 0.9f * near);
                    }
                else if (w.NextBomb(f, def, out double x, out double y)) MavRing((float)x, (float)y, 5, 0.38f);

                if (f.hitlag > 0) continue;
                if (FighterView.LooseBomb(f, out float ba, out float bu) && w.frame % 2 == 0) BurstSparks((float)f.x + f.facing * ba, (float)f.y + bu + 3, MavCore, 1, 0.7f, Vector2.up, 0.5f, 8, 0.6f); // (a throw's bomb: its fuse)
                string side = f.facing < 0 ? ".r" : ".l", other = f.facing < 0 ? ".l" : ".r";
                bool burns = f.state == FState.ATTACK && f.move == "fsmash" && f.stateFrame >= 4 && f.stateFrame < 19;
                bool his = f.state == FState.SPECIAL && f.move == "sspecial" && f.stateFrame >= 4 && f.stateFrame < 14;
                if ((burns || his) && bonePos?.Invoke(f.port, "stick_a" + (his ? other : side)) is Vector3 at)
                {
                    BurstSparks(at.x, at.y, MavCore, 2, 0.8f, Vector2.up, 0.4f, 9, 0.7f);
                    if (w.frame % 2 == 0) Flash(at.x, at.y, MavHot, 3.2f, 3, 0.7f);
                }
                if (w.frame % 3 != 0) continue;
                bool dives = f.state == FState.SPECIAL && !f.grounded && (f.move == "dspecial" || f.move == "dspecialAir") && f.vy < -1, swoops = f.state == FState.SPECIAL && f.move == s.swoopMove && f.stateFrame >= 6 && f.stateFrame <= 26;
                if (dives || swoops) WindStreaks(new Vector3((float)f.x, (float)f.y + (float)def.height * 0.5f, -1), new Vector2(-(float)f.vx, -(float)f.vy).normalized, 7, 2);
                else if (f.gliding && w.frame % 9 == 0 && bonePos?.Invoke(f.port, "handslot" + (w.frame % 18 == 0 ? ".l" : ".r")) is Vector3 tip) WindStreaks(tip, new Vector2(-f.facing, 0.25f), 1, 1);
            }
            for (int i = mavRingsUsed; i < mavRings.Count; i++) if (mavRings[i].go != null && mavRings[i].go.activeSelf) mavRings[i].go.SetActive(false);
        }

        void ClearMaverick()
        {
            foreach (var (go, mat) in mavRings) { if (go != null) Object.Destroy(go); if (mat != null) Object.Destroy(mat); }
            mavRings.Clear();
        }
    }
}
