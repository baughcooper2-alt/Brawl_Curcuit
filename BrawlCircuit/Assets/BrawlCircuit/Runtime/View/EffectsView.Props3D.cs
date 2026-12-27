// =============================================================================
// EffectsView.Props3D.cs - the 3D effect prop pack (models/props/fx3d: image-to-3D meshes, reduced by
// tools/props/reduce_fx3d.py) drawn into Darwin's and Koko's moves, the way PsyFist draws the psychic fist: the mesh
// loaded once, each use an instance sized from its own bounds, see-through glow in one tint (additive) or the plain
// painted look (rocks), its motion done here (the pack's own clips are not played).
//
//  * Loops follow the sim's state every tick (Props3DLoops, from UpdateMoveLoops), so they come and go with what they
//    show: Darwin's barrier (dome on the ground, sphere in the air) through his neutral air's hits and his down special's
//    counter; the energy orb in his palm through his neutral special; the gripping hand riding his side special's wave;
//    the glow round his brain while he charges a smash; an energy round on each of Koko's shots in flight.
//  * One-shots come from sim events: Koko's muzzle cone as a shot leaves, rocks thrown up by Darwin's down smash and a
//    shockwave ring along the floor, a gold impact star on a hard hit, a smoke cluster after Koko's slug and flashbang.
// Reads the sim; never changes it.
// =============================================================================
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        static readonly Dictionary<string, GlbAsset> props3d = new Dictionary<string, GlbAsset>();
        readonly Dictionary<string, Fx> propLoops = new Dictionary<string, Fx>();
        readonly HashSet<string> propsWanted = new HashSet<string>();
        static readonly Color KokoRound = new Color(0.45f, 0.92f, 1f);
        static readonly Color MuzzleGold = new Color(1f, 0.78f, 0.35f);
        static readonly string[] RockNames = { "rock_01", "rock_02", "rock_03", "rock_04", "rock_05" };
        int propSeed = 1;

        // One of the pack's models, loaded once: glow (every part drawn in the effect's tint) or opaque (its own textures, painted).
        static GlbAsset Prop3D(string name, bool glow)
        {
            string key = name + (glow ? "#glow" : "#solid");
            if (props3d.TryGetValue(key, out var a)) return a;
            string path = Path.Combine(Application.streamingAssetsPath, "models", "props", "fx3d", name + ".glb");
            a = null;
            if (File.Exists(path))
            {
                a = glow ? GlbLoader.Load(path, (tex, col) => Mats.Unlit(Color.white, true)) : GlbLoader.Load(path, (tex, col) => Mats.Model(col, tex));
                if (a != null && !glow)
                    foreach (var r in a.template.GetComponentsInChildren<Renderer>(true))
                        foreach (var mm in r.sharedMaterials)
                            if (mm != null) { BrawlCircuit.Render.Looks.Apply(mm, "painted"); mm.SetFloat("_Outline", 0); }
            }
            props3d[key] = a;
            return a;
        }

        // The same models for reading ahead (GameLoop.Loading.cs): what PreloadModels then finds in memory.
        public static void Files(List<string> fighters, List<(string, bool, System.Action)> into)
        {
            void Prop(string name, bool glow)
            {
                if (!props3d.ContainsKey(name + (glow ? "#glow" : "#solid")))
                    into.Add((Path.Combine(Application.streamingAssetsPath, "models", "props", "fx3d", name + ".glb"), false, () => Prop3D(name, glow)));
            }
            Prop("shockwave_ring", true);
            Prop("smoke_puff_cluster", true);
            foreach (var n in RockNames) Prop(n, false);
            if (fighters.Contains("darwin")) foreach (var n in new[] { "psy_barrier_dome", "psy_barrier_sphere", "psy_energy_orb", "brain_glow_shell", "psy_hand_grip" }) Prop(n, true);
            if (fighters.Contains("duddud")) { Prop("energy_bullet", true); Prop("muzzle_flash_cone", true); }
        }

        // The models these fighters' effects show, read as the match is set up (each took 10..30 ms on the frame it first appeared).
        public static void PreloadModels(List<string> fighters)
        {
            Prop3D("shockwave_ring", true);
            Prop3D("smoke_puff_cluster", true);
            foreach (var n in RockNames) Prop3D(n, false);
            if (fighters.Contains("darwin"))
            {
                foreach (var n in new[] { "psy_barrier_dome", "psy_barrier_sphere", "psy_energy_orb", "brain_glow_shell", "psy_hand_grip" }) Prop3D(n, true);
                PsyFistModel();
            }
            if (fighters.Contains("duddud"))
            {
                Prop3D("energy_bullet", true);
                Prop3D("muzzle_flash_cone", true);
                CanisterModel();
            }
            if (fighters.Contains("kaiser")) foreach (var n in new[] { "kaiser_drone", "kaiser_drone_armed" }) ModelLibrary.Get("assets/models/props/" + n + ".glb");
            if (fighters.Contains("grudge")) ModelLibrary.Get("assets/models/props/grudge_bee.glb");
        }

        // An instance of a prop as a live effect, its largest side `size` stage units. Glow props get one tinted material of
        // their own (faded through fx.mat); opaque ones a copy of their first material, so the effect can own and free it.
        Fx PropFx(string name, bool glow, Color tint, float size, float life, out float scale, bool additive = true)
        {
            scale = 1;
            var asset = Prop3D(name, glow);
            if (asset == null || root == null) return null;
            var go = asset.Instantiate(root);
            go.name = "Prop " + name;
            Material mat = glow ? Mats.Unlit(tint, additive) : null;
            var b = new Bounds();
            bool any = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (glow) r.sharedMaterial = mat;
                else if (mat == null && r.sharedMaterial != null) mat = new Material(r.sharedMaterial);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (!glow && mat != null)
                foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = root.gameObject.layer;
            float ext = any ? Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)) : 1;
            scale = size / Mathf.Max(1e-4f, ext);
            go.transform.localScale = Vector3.one * scale;
            var fx = new Fx { go = go, mat = mat ?? Mats.Unlit(Color.clear), life = life };
            fx.update = (f, t) => { };
            live.Add(fx);
            return fx;
        }

        // A loop kept at pos this tick (made the first tick it's wanted): pulsing a little, fading in over its first frames.
        void KeepProp(string key, string name, Color tint, Vector3 pos, float size, Quaternion rot, float spin = 0)
        {
            propsWanted.Add(key);
            if (!propLoops.TryGetValue(key, out var fx) || fx == null || fx.go == null)
            {
                fx = PropFx(name, true, tint, size, float.MaxValue, out float k);
                if (fx == null) return;
                float phase = (propSeed++ % 7) * 0.9f;
                fx.update = (f, t) =>
                {
                    if (f.go == null) return;
                    float pulse = 1 + 0.05f * Mathf.Sin(f.age * 0.16f + phase);
                    f.go.transform.localScale = Vector3.one * k * pulse * Mathf.Lerp(0.7f, 1, Mathf.Clamp01(f.age / 5f));
                    var c = tint;
                    c.a *= Mathf.Clamp01(f.age / 4f) * (0.85f + 0.15f * Mathf.Sin(f.age * 0.23f + phase));
                    f.mat.SetColor("_Color", c);
                };
                propLoops[key] = fx;
            }
            fx.go.transform.localPosition = pos;
            fx.go.transform.localRotation = spin != 0 ? rot * Quaternion.Euler(0, fx.age * spin, 0) : rot;
        }

        // The loops for this tick (from UpdateMoveLoops); whatever isn't wanted now ends at once.
        void Props3DLoops(SimWorld w)
        {
            propsWanted.Clear();
            foreach (var f in w.fighters)
            {
                if (f.IsActive && f.charId == "darwin") PsyGrab(w, f, (float)GameData.Character(f).height, (float)f.x, (float)f.y);
                if (!f.IsActive || !DarwinPsyFx || f.charId != "darwin") continue;
                var def = GameData.Character(f);
                if (def == null) continue;
                float h = def.height > 0 ? (float)def.height : 16, x = (float)f.x, y = (float)f.y;
                MoveDef m = null;
                bool inMove = (f.state == FState.SPECIAL || f.state == FState.ATTACK || f.state == FState.AIR_ATTACK)
                    && f.move != null && def.moves.TryGetValue(f.move, out m);
                // the barrier: through his neutral air's hits
                bool barrier = false;
                if (inMove && f.move == "nair" && m.hitboxes.Count > 0)
                {
                    int from = int.MaxValue;
                    foreach (var hb in m.hitboxes) { from = Mathf.Min(from, hb.start); }
                    barrier = f.stateFrame >= from - 2 && f.stateFrame < 23; // (then it bursts: EffectsView.Gadgets.cs)
                }
                if (barrier)
                {
                    if (f.grounded) KeepProp("pdome:" + f.port, "psy_barrier_dome", new Color(0.7f, 0.4f, 1f, 0.32f), new Vector3(x, y, -1.5f), h * 1.9f, Quaternion.identity, 0.6f);
                    else KeepProp("psphere:" + f.port, "psy_barrier_sphere", new Color(0.7f, 0.4f, 1f, 0.3f), new Vector3(x, y + h * 0.45f, -1.5f), h * 1.8f, Quaternion.identity, 0.6f);
                }
                var hand = bonePos?.Invoke(f.port, "hand.r");
                // the energy orb in his palm, growing to the grab
                if (inMove && f.move == "nspecial" && f.stateFrame <= 17 && !FighterView.DarwinNewMove(f.move))
                {
                    var p = hand ?? new Vector3(x + f.facing * h * 0.4f, y + h * 0.6f, 0);
                    float grow = Mathf.Lerp(0.35f, 1, Mathf.Clamp01(f.stateFrame / 11f));
                    KeepProp("porb:" + f.port, "psy_energy_orb", new Color(0.78f, 0.45f, 1f, 0.75f), new Vector3(p.x, p.y, -3.6f), h * 0.42f * grow, Quaternion.identity, 3);
                }
                // the glow round his brain while a smash charges
                if (f.charging && inMove && !FighterView.DarwinNewMove(f.move))
                {
                    var brain = bonePos?.Invoke(f.port, "brain_dome") ?? bonePos?.Invoke(f.port, "head");
                    if (brain.HasValue)
                        KeepProp("pbrain:" + f.port, "brain_glow_shell", new Color(0.85f, 0.5f, 1f, 0.45f), new Vector3(brain.Value.x, brain.Value.y + h * 0.08f, brain.Value.z - 0.3f), h * 0.42f, Quaternion.identity, 2);
                }
            }
            foreach (var p in w.projectiles)
            {
                if (p.dead || p.id == null) continue;
                float px = (float)p.x, py = (float)p.y;
                // his side special's wave: the gripping hand riding it (the hand reaches along Unity -x)
                if (p.id == "psyWave")
                    KeepProp("pgrip:" + p.uid, "psy_hand_grip", new Color(0.75f, 0.42f, 1f, 0.7f), new Vector3(px, py, -3.5f), 13,
                             Quaternion.Euler(0, p.vx >= 0 ? 180 : 0, 0));
                // Koko's rounds: an energy round on each in flight, pointing along its path (the round faces +z)
                else if (!lowFx && p.charId == "duddud" && IsKokoRound(p.id) && ShotSheet(p.charId, p.id) == null) // (the pack's tracer, if it's there)
                {
                    var dir = new Vector3((float)p.vx, (float)p.vy, 0);
                    if (dir.sqrMagnitude < 1e-6f) dir = new Vector3(p.facing < 0 ? -1 : 1, 0, 0);
                    KeepProp("pround:" + p.uid, "energy_bullet", new Color(KokoRound.r, KokoRound.g, KokoRound.b, 0.9f), new Vector3(px, py, -3.4f), 4.2f,
                             Quaternion.LookRotation(dir.normalized, Vector3.back));
                }
            }
            List<string> gone = null;
            foreach (var kv in propLoops)
                if (!propsWanted.Contains(kv.Key)) (gone ??= new List<string>()).Add(kv.Key);
            if (gone != null)
                foreach (var k in gone)
                {
                    var fx = propLoops[k];
                    if (fx != null) fx.life = fx.age; // (Update removes it this frame)
                    propLoops.Remove(k);
                }
        }

        static bool IsKokoRound(string id) =>
            id == "bullet" || id == "bulletDown" || id.StartsWith("trickShot") || id.StartsWith("pinball") || id.StartsWith("ring");

        // Koko's muzzle: the three-point cone out of the barrel along the shot (the cone faces +z), a few frames.
        void PropMuzzle(float x, float y, float dirX, float size)
        {
            var fx = PropFx("muzzle_flash_cone", true, MuzzleGold, size, 6, out float k);
            if (fx == null) return;
            fx.go.transform.localPosition = new Vector3(x, y, -3.6f);
            fx.go.transform.localRotation = Quaternion.Euler(0, dirX < 0 ? -90 : 90, 0);
            fx.update = (f, t) =>
            {
                f.go.transform.localScale = new Vector3(1, 1, Mathf.Lerp(0.6f, 1.15f, t)) * k * Mathf.Lerp(1, 0.8f, t);
                var c = MuzzleGold;
                c.a = 1 - t * t;
                f.mat.SetColor("_Color", c);
            };
            fx.update(fx, 0);
        }

        // Darwin's down smash: rocks torn up out of the floor either side of him, thrown up, tumbling and falling back.
        void PropRocks(float x, float y, float reach)
        {
            if (lowFx) return;
            for (int i = 0; i < 4; i++)
            {
                int seed = propSeed++;
                float side = i % 2 == 0 ? -1 : 1;
                float k0 = 0.35f + 0.22f * (i / 2) + 0.08f * Mathf.Sin(seed * 1.7f);
                float size = 2.6f + 1.2f * Mathf.Abs(Mathf.Sin(seed * 2.3f));
                var fx = PropFx(RockNames[seed % RockNames.Length], false, Color.white, size, 34, out float k);
                if (fx == null) return;
                float x0 = x + side * reach * k0, vx = side * (0.25f + 0.1f * (i / 2)), vy = 1.5f + 0.35f * Mathf.Abs(Mathf.Cos(seed * 1.3f));
                float zDepth = -0.5f - 1.5f * Mathf.Abs(Mathf.Sin(seed * 0.9f));
                var spin = new Vector3(Mathf.Sin(seed) * 14, Mathf.Cos(seed) * 11, side * 9);
                fx.update = (f, t) =>
                {
                    float a = f.age;
                    f.go.transform.localPosition = new Vector3(x0 + vx * a, Mathf.Max(y - size * 0.4f, y + vy * a - 0.07f * a * a), zDepth);
                    f.go.transform.localRotation = Quaternion.Euler(spin * a);
                    f.go.transform.localScale = Vector3.one * k * (t < 0.12f ? Mathf.Lerp(0.4f, 1, t / 0.12f) : t > 0.8f ? Mathf.Lerp(1, 0.1f, (t - 0.8f) / 0.2f) : 1);
                };
                fx.update(fx, 0);
            }
        }

        // A ring along the floor, spreading out (the ring lies flat).
        void PropRing(float x, float y, Color tint, float reach, float life)
        {
            var fx = PropFx("shockwave_ring", true, tint, reach * 0.4f, life, out float k);
            if (fx == null) return;
            fx.go.transform.localPosition = new Vector3(x, y + 0.3f, -1f);
            fx.update = (f, t) =>
            {
                float u = 1 - (1 - t) * (1 - t);
                f.go.transform.localScale = new Vector3(1, 0.6f, 1) * k * Mathf.Lerp(0.4f, 2.6f, u);
                var c = tint;
                c.a *= 1 - t;
                f.mat.SetColor("_Color", c);
            };
            fx.update(fx, 0);
        }

        // A hard hit: the gold six-point star at the contact, popping out, turning and fading.
        void PropStar(float x, float y, float power)
        {
            if (lowFx) return;
            float size = 6 + 8 * power;
            var fx = PropFx("impact_star", true, new Color(1f, 0.85f, 0.4f, 0.95f), size, 12 + 6 * power, out float k);
            if (fx == null) return;
            fx.go.transform.localPosition = new Vector3(x, y, -3.8f);
            float turn = (propSeed++ % 2 == 0 ? 1 : -1) * 6;
            fx.update = (f, t) =>
            {
                float pop = t < 0.2f ? Mathf.Lerp(0.3f, 1.15f, t / 0.2f) : Mathf.Lerp(1.15f, 0.9f, (t - 0.2f) / 0.8f);
                f.go.transform.localScale = Vector3.one * k * pop;
                f.go.transform.localRotation = Quaternion.Euler(0, 0, f.age * turn);
                var c = new Color(1f, 0.85f, 0.4f, 0.95f * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.4f, 1, t))));
                f.mat.SetColor("_Color", c);
            };
            fx.update(fx, 0);
        }

        // Smoke rolling up after a blast: the chunky puff cluster, swelling, rising, thinning out.
        void PropSmoke(float x, float y, float size)
        {
            if (lowFx) return;
            var fx = PropFx("smoke_puff_cluster", true, new Color(0.55f, 0.52f, 0.5f, 0.5f), size, 40, out float k, false);
            if (fx == null) return;
            fx.update = (f, t) =>
            {
                f.go.transform.localPosition = new Vector3(x, y + size * 0.6f * t, -2.5f);
                f.go.transform.localScale = Vector3.one * k * Mathf.Lerp(0.5f, 1.3f, 1 - (1 - t) * (1 - t));
                f.mat.SetColor("_Color", new Color(0.55f, 0.52f, 0.5f, 0.5f * (1 - t)));
            };
            fx.update(fx, 0);
        }
    }
}
