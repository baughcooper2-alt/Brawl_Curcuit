// =============================================================================
// BreakerScene.cs - a Circuit Breaker's cutscene (Sim/Engine/Breaker.cs: the match holds still while it plays), drawn
// over the whole screen by a camera of its own, far below the stage where the match camera never looks.
//
// Its data is data/breakers.json, "scenes": one per cutscene id (CharacterDef.breaker.scene), in the victory sequences' form
// (VictoryData.cs: actors, clips, path, props, events, emitters; times in seconds, lengths in the attacker's heights), played
// by VictorySequence on puppets of the attacker (actor 0) and the one caught (an actor {"char": "victim"}). On top of it:
//   camera   keys {t, x, y, z (where it is), tx, ty, tz (what it looks at), fov, roll (degrees), ease}: any shot at all (from
//            straight above, from the floor looking up); a cut is two keys a hair apart
//   set      the set: [{model (assets/models/props) | box | cyl | sphere (a colour) | image (a quad of backdrops/<image>, uv
//            [u0, v0, u1, v1] of it), size [x, y, z] (heights; a model: scale; its "hull_" parts drawn as its outline,
//            "glow_" ones as light), plain (a model without the ink line: clouds), flash (left out with Reduce Flashes), lit (an image lit like the set, not drawn as
//            painted light), on [from, to], keys [{t, x, y, z, yaw, pitch, roll, sx, sy, sz, ease}]}]: still, or moving along
//            its keys (Mr. Monopoly's board and the giant boot hopping over it, Perry's rooftop and Danville behind it); a
//            model's own animation: clip (its name in the .glb), clipAt (the scene time it starts), clipSpeed (Iron Man's
//            Hulkbuster suiting up and throwing its uppercut)
//            cam: it rides on the camera, its keys in the camera's own space (x right, y up, z ahead): what the one filming holds
//            in front of them (Kaiser's handler's pistol, his boot at the door). The number is how loosely it's carried: 0 fixed
//            to the shot, 1 bobbing with each footfall and trailing the camera's turns
//            or spirit (backdrops/<spirit>): a picture made of light, black is nothing, wavering like a flame, key "a" how bright; "": a sheet of
//            its colour laid over everything behind it, key "a" how much (Kurenai's fox, the lights going out: SpiritPicture.shader)
//            or shadow (a colour): a round patch of dark lying on the floor, soft at its edge, its key "a" how dark (0..1; Maverick's bomb)
//            or water: "funnel" (a whirl, 1 high), "spout" (a jet along x, 1 long), "geyser" (the same, falling back over itself) or "top" (the surface, seen from below)
//            or bolt (a colour): lightning from its keys' place to `to` [x, y, z], or along `bones` of the one caught, thrown afresh many times a
//            second; size [how thick, how jagged]
//   bg       the colour behind everything; static [from, to]: TV static over the screen (GameUI); hud [from, to]: the one caught's
//            damage card shown over it (the crewmate's: their % climbing out in space); silent [from, to]: the music off; then
//   bodyCam  a caption ("K9 UNIT 07"): the shot is footage off somebody's chest (GameUI.Breaker draws its recording overlay, the
//            banners as captions, and cuts out on static instead of a white flash). The camera keys can then have "hand" (how
//            unsteadily it's carried: sway and jitter) and "step" (the jolt of each running footfall), 0 up
//   cinema   true: a film's wide black bars, its white flashes drawn, and at its end the picture cut in two by a sword, the halves flying
//            apart off the match as the last blow lands there (GameUI.Slice.cs; Kurenai's)
//   light    {sun, power, pitch, yaw, sky, mid, ground, rim, rimAmt}: its own light in place of the stage's, so it looks the same on
//            every stage (SceneLight.cs)
//   dim      [[t, light, rim]...]: how much of that light, and of its rim, there is, from one to the next (Finn's: all of it going out but
//            the spots on him; the background goes with it)
//   glow     {color, reach (heights), power}: the attacker's own light on what is near them, as bright as the path's "lamp" says, in the dark
//   wash     true: water over the whole screen into it and out of it, in place of the cuts (GameUI.Wash.cs); with "white" flashes too, it goes out in those and not in water
//   white    [[t, seconds]...]: the screen washed out white, clearing over that long (a flashbang through a lens)
// The clock is the sim's (breakerFrame), so the cutscene holds with the pause and plays the same every time. Everything it made
// goes when it's over (Destroy).
// =============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public class SetPieceDef
    {
        public string model, shape, image, water, spirit; // (water: "funnel", "spout", "geyser" or "top", drawn by SeaWater.shader: EffectsView.Finn.cs)
        public Color color = Color.white;
        public Vector3 size = Vector3.one;
        public Vector4 uv = new Vector4(0, 0, 1, 1);
        public bool lit, plain, flash;   // (flash: a burst of colour, left out with Reduce Flashes)
                                                  // (plain: a model with no ink line round it: clouds)
        public float cam = -1; // (0 up: held in front of the camera, this loosely)
        public float on0, on1 = -1;
        public string clip;              // the model's own animation, played from clipAt (scene seconds), clipSpeed x
        public float clipAt, clipSpeed = 1;
        public List<VicKey> keys = new List<VicKey>();
        public Vector3 to;               // a bolt's far end
        public List<string> bones;       // ...or the bones of the one caught that it runs along
    }

    public class BreakerSceneDef
    {
        public string id;
        public VictoryDef seq;
        public List<SetPieceDef> set = new List<SetPieceDef>();
        public Color bg = Color.black;
        public string bodyCam;
        public bool cinema;
        public object light;
        public bool wash;
        public Color glow;
        public float glowReach, glowPower;
        public List<VicKey> dim = new List<VicKey>();
        public List<(float t, float dur)> white = new List<(float, float)>();
        public float static0 = -1, static1 = -1;
        public float hud0 = -1, hud1 = -1, silent0 = -1, silent1 = -1;
    }

    public static class BreakerScenes
    {
        static Dictionary<string, BreakerSceneDef> all;

        // The set models of these fighters' cutscenes read off the disk now (as the match loads), not on the frame the
        // Circuit Breaker lands.
        public static void Preload(IEnumerable<string> charIds)
        {
            foreach (var m in Models(charIds)) ModelLibrary.Get(m);
        }

        // The same, for reading ahead (GameLoop.Loading.cs).
        public static void Files(IEnumerable<string> charIds, List<(string, bool, System.Action)> into)
        {
            foreach (var m in Models(charIds)) ModelLibrary.File_(m, into);
        }

        static IEnumerable<string> Models(IEnumerable<string> charIds)
        {
            foreach (var id in charIds)
            {
                var def = For(GameData.Character(id)?.breaker?.scene);
                if (def == null) continue;
                foreach (var sp in def.set)
                    if (sp.model != null) yield return (sp.model.StartsWith("models/") ? "assets/" : "assets/models/props/") + sp.model + ".glb";
            }
        }

        public static BreakerSceneDef For(string id)
        {
            if (all == null) Load();
            return id != null && all.TryGetValue(id, out var d) ? d : null;
        }

        public static void Load()
        {
            all = new Dictionary<string, BreakerSceneDef>();
            string path = Path.Combine(Application.streamingAssetsPath, "data", "breakers.json");
            if (!File.Exists(path)) return;
            var scenes = Json.Obj(Json.Parse(File.ReadAllText(path)), "scenes");
            if (scenes == null) return;
            foreach (var kv in scenes)
            {
                var o = kv.Value;
                var d = new BreakerSceneDef { id = kv.Key, seq = VictoryData.ParseSequence(kv.Key, o), bg = VictoryData.Col(Json.Str(o, "bg"), Color.black) };
                var st = Json.Arr(o, "static");
                if (st != null && st.Count >= 2) { d.static0 = (float)(double)st[0]; d.static1 = (float)(double)st[1]; }
                d.bodyCam = Json.Str(o, "bodyCam");
                d.cinema = Json.Bool(o, "cinema");
                d.light = Json.Obj(o, "light");
                d.wash = Json.Bool(o, "wash");
                if (Json.Obj(o, "glow") is object gw) { d.glow = VictoryData.Col(Json.Str(gw, "color"), Color.white); d.glowReach = (float)Json.Num(gw, "reach", 3); d.glowPower = (float)Json.Num(gw, "power", 1); }
                foreach (var dm in Json.Arr(o, "dim") ?? new List<object>())
                    if (dm is List<object> dl) { var dk = new VicKey { t = N(dl, 0, 0), ease = "smooth" }; dk.v["k"] = N(dl, 1, 1); dk.v["r"] = N(dl, 2, 1); d.dim.Add(dk); }
                foreach (var wh in Json.Arr(o, "white") ?? new List<object>())
                    if (wh is List<object> wl) d.white.Add((N(wl, 0, 0), N(wl, 1, 0.5f)));
                var hud = Json.Arr(o, "hud");
                if (hud != null && hud.Count >= 2) { d.hud0 = (float)(double)hud[0]; d.hud1 = (float)(double)hud[1]; }
                var sil = Json.Arr(o, "silent");
                if (sil != null && sil.Count >= 2) { d.silent0 = (float)(double)sil[0]; d.silent1 = (float)(double)sil[1]; }
                foreach (var p in Json.Arr(o, "set") ?? new List<object>())
                {
                    var sp = new SetPieceDef
                    {
                        model = Json.Str(p, "model"), image = Json.Str(p, "image"), water = Json.Str(p, "water"), spirit = Json.Str(p, "spirit"), lit = Json.Bool(p, "lit"), plain = Json.Bool(p, "plain"), flash = Json.Bool(p, "flash"), cam = (float)Json.Num(p, "cam", -1),
                        clip = Json.Str(p, "clip"), clipAt = (float)Json.Num(p, "clipAt"), clipSpeed = (float)Json.Num(p, "clipSpeed", 1),
                        shape = Json.Has(p, "box") ? "box" : Json.Has(p, "cyl") ? "cyl" : Json.Has(p, "sphere") ? "sphere" : Json.Has(p, "shadow") ? "shadow" : Json.Has(p, "bolt") ? "bolt" : null,
                    };
                    sp.color = VictoryData.Col(Json.Str(p, "box") ?? Json.Str(p, "cyl") ?? Json.Str(p, "sphere") ?? Json.Str(p, "shadow") ?? Json.Str(p, "bolt") ?? Json.Str(p, "color"), Color.white);
                    var sz = Json.Arr(p, "size");
                    if (sz != null) sp.size = new Vector3(N(sz, 0, 1), N(sz, 1, 1), N(sz, 2, 1));
                    var to = Json.Arr(p, "to");
                    if (to != null) sp.to = new Vector3(N(to, 0, 0), N(to, 1, 0), N(to, 2, 0));
                    foreach (var bn in Json.Arr(p, "bones") ?? new List<object>()) (sp.bones ??= new List<string>()).Add(bn as string);
                    var uv = Json.Arr(p, "uv");
                    if (uv != null) sp.uv = new Vector4(N(uv, 0, 0), N(uv, 1, 0), N(uv, 2, 1), N(uv, 3, 1));
                    var on = Json.Arr(p, "on");
                    if (on != null) { sp.on0 = N(on, 0, 0); sp.on1 = N(on, 1, -1); }
                    foreach (var k in Json.Arr(p, "keys") ?? new List<object>())
                    {
                        var key = new VicKey { t = (float)Json.Num(k, "t"), ease = Json.Str(k, "ease", "smooth") };
                        if (k is Dictionary<string, object> m)
                            foreach (var e in m)
                                if (e.Key != "t" && e.Key != "ease" && e.Value is double dv) key.v[e.Key] = (float)dv;
                        sp.keys.Add(key);
                    }
                    sp.keys.Sort((a, b) => a.t.CompareTo(b.t));
                    d.set.Add(sp);
                }
                all[kv.Key] = d;
            }
        }

        static float N(List<object> a, int i, float fallback) => i < a.Count && a[i] is double d ? (float)d : fallback;
    }

    public class BreakerScene
    {
        public readonly string id;
        public readonly BreakerSceneDef def;
        readonly GameObject root;
        readonly Camera cam;
        readonly EffectsView fx;
        readonly AudioSource audio;
        readonly VictorySequence seq;
        public VictorySequence Seq => seq; // (its banners: GameUI.Breaker draws them)
        readonly FighterView aView, vView;
        readonly float H;
        readonly List<(SetPieceDef spec, Transform t)> set = new List<(SetPieceDef, Transform)>();
        readonly Dictionary<Transform, (GlbClip clip, Dictionary<string, Transform> bones)> setClips =
            new Dictionary<Transform, (GlbClip, Dictionary<string, Transform>)>();
        readonly List<UnityEngine.Object> made = new List<UnityEngine.Object>();
        readonly bool reducedMotion;
        readonly SceneLight light;
        float lastT = -1;

        public BreakerScene(Transform parent, SimWorld w, Camera main, int[] alts, Func<string, AudioClip> clip, float volume, bool lowFx, bool reducedMotion)
        {
            id = w.breakerScene;
            def = BreakerScenes.For(id);
            this.reducedMotion = reducedMotion;
            root = new GameObject("Circuit Breaker cutscene " + id);
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(0, -50000, 0); // (clear of the menus' arena, MenuWorld, off to the side)
            fx = new EffectsView(root.transform) { lowFx = lowFx };
            audio = root.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0;
            var a = w.fighters[w.breakerBy];
            var v = w.fighters[Mathf.Clamp(w.breakerVictim, 0, w.fighters.Count - 1)];
            var aDef = GameData.Character(a.baseChar ?? a.charId);
            var vDef = GameData.Character(v.baseChar ?? v.charId);
            H = (float)aDef.height;
            Fighter aFake = Puppet(a, aDef), vFake = Puppet(v, vDef);
            aView = new FighterView(root.transform, aFake, aDef, AltOf(a, alts)) { puppet = true };
            vView = new FighterView(root.transform, vFake, vDef, AltOf(v, alts)) { puppet = true, forceHidden = true };
            if (def != null)
                seq = new VictorySequence(def.seq, root.transform, fx, aView, aFake, aDef, vView, vFake, vDef, AltOf(a, alts), 0, false, audio, clip)
                    { reducedMotion = reducedMotion, lowFx = lowFx, volume = volume };
            if (def == null || !def.seq.actors.Exists(x => x.ch == "victim")) vView.Hide(); // (a cutscene without them in it)
            var go = new GameObject("Circuit Breaker camera");
            go.transform.SetParent(root.transform, false);
            cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = def?.bg ?? Color.black;
            cam.depth = main.depth + 2;
            cam.nearClipPlane = Mathf.Max(0.3f, H * 0.02f);
            cam.farClipPlane = H * 400;
            if (def != null && def.glowReach > 0) { var bleed = go.AddComponent<BrawlCircuit.Render.PostFx>(); bleed.grade = false; } // (his light spilling over: the match's bloom)
            cam.fieldOfView = 40;
            if (def?.light != null) { light = go.AddComponent<SceneLight>(); light.Set(def.light); }
            if (def != null) foreach (var sp in def.set) set.Add((sp, Build(sp)));
        }

        static Fighter Puppet(Fighter src, CharacterDef def) =>
            new Fighter(src.port, def, new SpawnPoint { x = 0, y = 0, facing = 1 }, 1, false)
            {
                grounded = true, duoSecond = src.duoSecond, player = src.player,
                recon = src.recon, // (Kaiser's goggles as he had them)
                endoStage = def.id == src.charId ? src.endoStage : 0, // (Freddy's mask, Iron Man's armour as the match has them)
            };

        static int AltOf(Fighter f, int[] alts) =>
            alts != null && f.port < alts.Length && GameData.Character(f.baseChar ?? f.charId).id == f.charId ? alts[f.port] : 0;

        // A set piece, under a holder of its own (the holder is what its keys move).
        Transform Build(SetPieceDef sp)
        {
            var holder = new GameObject("Set " + (sp.model ?? sp.image ?? sp.spirit ?? sp.water ?? sp.shape)).transform;
            holder.SetParent(sp.cam >= 0 ? cam.transform : root.transform, false);
            if (sp.water != null) { seas.Add(EffectsView.SeaPiece(holder, sp.water)); made.Add(seas[seas.Count - 1]); if (sp.color != Color.white) EffectsView.TintSea(seas[seas.Count - 1], sp.color); return holder; }
            if (sp.model != null)
            {
                // a prop (assets/models/props), or "models/<name>": a whole model (Iron Man's suits flying in, his own model)
                var asset = ModelLibrary.Get((sp.model.StartsWith("models/") ? "assets/" : "assets/models/props/") + sp.model + ".glb");
                if (asset != null)
                {
                    var m = asset.Instantiate(holder);
                    Mats.GlowParts(m);
                    if (sp.plain) foreach (var r in m.GetComponentsInChildren<Renderer>(true)) foreach (var mat in r.materials) { mat.SetFloat("_Outline", 0); made.Add(mat); }
                    made.AddRange(Mats.HullParts(m)); // (outlined models: Brown Town's street, the giant Choomah)
                    var clip = sp.clip != null ? asset.Clip(sp.clip) : null;
                    if (clip != null)
                    {
                        var bones = new Dictionary<string, Transform>();
                        foreach (var tr in m.GetComponentsInChildren<Transform>(true)) bones[tr.name] = tr;
                        setClips[holder] = (clip, bones);
                    }
                    else if (sp.clip != null) Debug.LogWarning("Circuit Breaker set piece " + sp.model + " has no clip " + sp.clip);
                }
                else Debug.LogWarning("Circuit Breaker set piece missing: " + sp.model);
            }
            else if (sp.image != null)
            {
                var tex = LivingStage.LoadTex(sp.image, false, TextureWrapMode.Clamp);
                Material mat;
                if (sp.lit) mat = Mats.Toon(Color.white, tex);
                else
                {
                    var bd = Shader.Find("BrawlCircuit/Backdrop");
                    mat = bd != null ? new Material(bd) { mainTexture = tex } : Mats.Unlit(Color.white);
                    mat.SetColor("_Color", sp.color);
                }
                mat.mainTextureOffset = new Vector2(sp.uv.x, sp.uv.y);
                mat.mainTextureScale = new Vector2(sp.uv.z - sp.uv.x, sp.uv.w - sp.uv.y);
                made.Add(mat);
                Mats.Primitive(PrimitiveType.Quad, holder, mat);
            }
            else if (sp.spirit != null)
            {
                var sh = Resources.Load<Shader>("BrawlCircuit/SpiritPicture");
                if (sh == null) return holder;
                var mat = new Material(sh) { mainTexture = sp.spirit != "" ? LivingStage.LoadTex(sp.spirit, false, TextureWrapMode.Clamp) : null };
                mat.SetFloat("_Cover", sp.spirit == "" ? 1 : 0);
                mat.renderQueue = 3100 + set.Count; // (over the match's own effects, in the order the scene lists them)
                made.Add(mat);
                shades[holder] = mat;
                seas.Add(mat);
                Mats.Primitive(PrimitiveType.Quad, holder, mat);
            }
            else if (sp.shape == "bolt")
            {
                LineRenderer Line(Color c, float w)
                {
                    var g = new GameObject("bolt");
                    g.transform.SetParent(holder, false);
                    var l = g.AddComponent<LineRenderer>();
                    var mat = Mats.Unlit(c, true);
                    made.Add(mat);
                    l.sharedMaterial = mat;
                    l.useWorldSpace = true;
                    l.widthMultiplier = w * H;
                    l.numCornerVertices = 1;
                    l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    return l;
                }
                float wd = 0.03f * sp.size.x;
                bolts[holder] = new[] { Line(new Color(sp.color.r, sp.color.g, sp.color.b, 0.35f), wd * 3.2f), Line(Color.Lerp(sp.color, Color.white, 0.75f), wd) };
            }
            else if (sp.shape == "shadow")
            {
                var mat = Mats.Glow(sp.color, false);
                made.Add(mat);
                shades[holder] = mat;
                var g = new GameObject("shadow");
                g.transform.SetParent(holder, false);
                g.transform.localRotation = Quaternion.Euler(90, 0, 0);
                g.AddComponent<MeshFilter>().sharedMesh = ShadowMesh();
                g.AddComponent<MeshRenderer>().sharedMaterial = mat;
            }
            else if (sp.shape != null)
            {
                var type = sp.shape == "cyl" ? PrimitiveType.Cylinder : sp.shape == "sphere" ? PrimitiveType.Sphere : PrimitiveType.Cube;
                var mat = Mats.Toon(sp.color, null, 0.0035f);
                made.Add(mat);
                var p = Mats.Primitive(type, holder, mat);
                // (a cylinder primitive is 2 tall: halved so its size is its size)
                if (type == PrimitiveType.Cylinder) p.transform.localScale = new Vector3(1, 0.5f, 1);
            }
            return holder;
        }

        readonly Dictionary<Transform, LineRenderer[]> bolts = new Dictionary<Transform, LineRenderer[]>(); // its lightning
        readonly List<Vector3> boltAt = new List<Vector3>();

        // Lightning between two places, or along a body: the same crooked line for a few frames, then another.
        void PlaceBolt(SetPieceDef sp, LineRenderer[] lines, float s)
        {
            boltAt.Clear();
            var ends = new List<Vector3>();
            if (sp.bones != null) { foreach (var b in sp.bones) if (vView.Bone(b) is Transform t && t != null) ends.Add(t.position + (cam.transform.position - t.position).normalized * H * 0.26f); }
            else { ends.Add(root.transform.TransformPoint(new Vector3(VictoryData.Eval(sp.keys, "x", s, 0), VictoryData.Eval(sp.keys, "y", s, 0), VictoryData.Eval(sp.keys, "z", s, 0)) * H)); ends.Add(root.transform.TransformPoint(sp.to * H)); }
            float beat = Mathf.Floor(s * 24) + set.FindIndex(x => x.spec == sp) * 17;
            float N(float k) => Mathf.Repeat(Mathf.Sin((beat * 7.13f + k) * 12.9898f) * 43758.5453f, 1) - 0.5f;
            int n = sp.bones != null ? 3 : 11, q = 0;
            for (int i = 0; i + 1 < ends.Count; i++)
                for (int j = 0; j < n; j++, q += 3)
                {
                    float u = j / (float)n, off = (j == 0 && i == 0 ? 0 : 1) * (sp.bones != null ? 0.09f : 0.26f * Mathf.Sin(u * Mathf.PI) + 0.05f) * sp.size.y * H;
                    boltAt.Add(Vector3.Lerp(ends[i], ends[i + 1], u) + new Vector3(N(q), N(q + 1), N(q + 2)) * off);
                }
            if (ends.Count > 0) boltAt.Add(ends[ends.Count - 1]);
            foreach (var l in lines) { l.positionCount = boltAt.Count; for (int i = 0; i < boltAt.Count; i++) l.SetPosition(i, boltAt[i]); }
        }

        readonly List<Material> seas = new List<Material>(); // the set's moving water
        readonly Dictionary<Transform, Material> shades = new Dictionary<Transform, Material>(); // its shadows

        // A round shadow, radius 1: as dark as it gets out to half way, gone at the rim.
        static Mesh shadowMesh;
        static Mesh ShadowMesh()
        {
            if (shadowMesh != null) return shadowMesh;
            const int n = 40;
            var v = new List<Vector3> { Vector3.zero };
            var c = new List<Color> { Color.white };
            var t = new List<int>();
            foreach (var (r, a) in new[] { (0.55f, 1f), (0.8f, 0.72f), (1f, 0f) })
                for (int i = 0; i < n; i++)
                {
                    float q = i * Mathf.PI * 2 / n;
                    v.Add(new Vector3(Mathf.Cos(q) * r, Mathf.Sin(q) * r, 0));
                    c.Add(new Color(1, 1, 1, a));
                }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                t.AddRange(new[] { 0, 1 + j, 1 + i });
                for (int k = 0; k < 2; k++) t.AddRange(new[] { 1 + k * n + i, 1 + k * n + j, 1 + (k + 1) * n + i, 1 + k * n + j, 1 + (k + 1) * n + j, 1 + (k + 1) * n + i });
            }
            shadowMesh = new Mesh { name = "round shadow" };
            shadowMesh.SetVertices(v);
            shadowMesh.SetColors(c);
            shadowMesh.SetTriangles(t, 0);
            return shadowMesh;
        }

        void PlaceSet(float s)
        {
            foreach (var m in seas) m.SetFloat("_T", s);
            if (light != null && def.dim.Count > 0)
            {
                light.lit = VictoryData.Eval(def.dim, "k", s, 1);
                light.edge = VictoryData.Eval(def.dim, "r", s, 1);
                var bg = def.bg * light.lit;
                bg.a = 1;
                cam.backgroundColor = bg;
                float lamp = Mathf.Max(0, VictoryData.Eval(def.seq.path, "lamp", s, 0, 0));
                if (def.glowReach > 0 && lamp > 0)
                {
                    var at = aView.root.transform.TransformPoint(new Vector3(0, H * 0.4f, 0));
                    light.glowAt = new Vector4(at.x, at.y, at.z, def.glowReach * H * Mathf.Clamp(lamp / 4, 1, 2.4f));
                    light.glow = def.glow * (def.glowPower * (lamp < 5 ? Mathf.Min(lamp, 4) : lamp < 7 ? Mathf.Lerp(4, 0.45f, (lamp - 5) / 2) : Mathf.Lerp(0.45f, 1.5f, (lamp - 7) / 10))); // (past that he shows it himself)
                }
                else light.glowAt = Vector4.zero;
            }
            foreach (var (sp, t) in set)
            {
                bool on = s >= sp.on0 && (sp.on1 < 0 || s < sp.on1) && !(sp.flash && BrawlCircuit.Render.PostFx.reducedFlashes);
                if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on);
                if (!on) continue;
                if (bolts.TryGetValue(t, out var bl)) { PlaceBolt(sp, bl, s); continue; }
                float K(string k, float fb) => VictoryData.Eval(sp.keys, k, s, fb);
                t.localPosition = new Vector3(K("x", 0), K("y", 0), K("z", 0)) * H;
                t.localRotation = Quaternion.Euler(K("pitch", 0), K("yaw", 0), K("roll", 0));
                t.localScale = Vector3.Scale(sp.size, new Vector3(K("sx", 1), K("sy", 1), K("sz", 1))) * H;
                if (shades.TryGetValue(t, out var sh)) sh.SetColor("_Color", new Color(sp.color.r, sp.color.g, sp.color.b, K("a", 1)));
                if (setClips.TryGetValue(t, out var c))
                    c.clip.Apply(c.bones, Mathf.Clamp((s - sp.clipAt) * sp.clipSpeed, 0, c.clip.duration));
            }
        }

        // The shot at s seconds in, with the sequence's camera bumps on top.
        void PlaceCamera(float s, float time)
        {
            var keys = def?.seq.camera ?? new List<VicKey>();
            float C(string k, float fb) => VictoryData.Eval(keys, k, s, fb);
            var pos = new Vector3(C("x", 0), C("y", 0.6f), C("z", -3)) * H;
            var at = new Vector3(C("tx", 0), C("ty", 0.5f), C("tz", 0)) * H;
            float shake = seq != null ? seq.Shake(seq.Real) : 0;
            if (shake > 0)
                pos += new Vector3(Mathf.PerlinNoise(time * 30, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, time * 30) - 0.5f, 0) * 2 * shake * H * 0.04f;
            float hand = C("hand", 0) * (reducedMotion ? 0.2f : 1), step = C("step", 0) * (reducedMotion ? 0.2f : 1);
            var tilt = Vector3.zero;
            if (hand > 0 || step > 0) // carried on somebody's chest: breathing sway, a nervous jitter, and each footfall
            {
                float Nz(float rate, float seed) => Mathf.PerlinNoise(s * rate + seed, seed * 3.7f) - 0.5f;
                float foot = Mathf.Repeat(s * 3.1f, 1), thud = Mathf.Exp(-foot * 5) * Mathf.Sin(foot * 18);
                float side = Mathf.Sin(s * 3.1f * Mathf.PI);
                pos += new Vector3(Nz(1.3f, 1) * 0.16f * hand + side * 0.035f * step, Nz(1.7f, 2) * 0.12f * hand - thud * 0.075f * step, 0) * H;
                tilt = new Vector3((Nz(1.9f, 3) * 5 + Nz(9, 4) * 1.6f) * hand + thud * 5.5f * step, (Nz(1.6f, 5) * 6 + Nz(8, 6) * 1.6f) * hand + side * 2.2f * step,
                                   (Nz(1.1f, 7) * 7 + Nz(7, 8) * 1.5f) * hand + side * 2.6f * step);
            }
            var wp = root.transform.TransformPoint(pos);
            var dir = root.transform.TransformPoint(at) - wp;
            if (dir.sqrMagnitude < 1e-6f) dir = Vector3.forward;
            // straight down (or up): "up" on the screen is the scene's far side
            var up = Mathf.Abs(Vector3.Dot(dir.normalized, Vector3.up)) > 0.98f ? Vector3.forward : Vector3.up;
            var rot = Quaternion.LookRotation(dir, up) * Quaternion.Euler(tilt.x, tilt.y, C("roll", 0) + tilt.z);
            cam.transform.SetPositionAndRotation(wp, rot);
            Carry(s, hand, step, shake, tilt);
            cam.fieldOfView = C("fov", 40);
        }

        // What the one filming holds in front of the camera (set pieces with "cam"), on top of where its keys have it: it drops a
        // beat after each footfall, swings with the stride, trails the camera's turns, trembles, and jolts back with a bump.
        void Carry(float s, float hand, float step, float shake, Vector3 tilt)
        {
            float Nz(float rate, float seed) => Mathf.PerlinNoise(s * rate + seed, seed * 2.9f) - 0.5f;
            float foot = Mathf.Repeat((s - 0.045f) * 3.1f, 1), thud = Mathf.Exp(-foot * 4) * Mathf.Sin(foot * 15), side = Mathf.Sin((s - 0.06f) * 3.1f * Mathf.PI);
            foreach (var (sp, t) in set)
            {
                if (sp.cam <= 0 || !t.gameObject.activeSelf) continue;
                t.localPosition += new Vector3(side * 0.013f * step + Nz(1.5f, 11) * 0.020f * hand, -thud * 0.026f * step + Nz(1.9f, 12) * 0.016f * hand,
                                               -Mathf.Abs(side) * 0.008f * step - shake * 0.018f) * sp.cam * H;
                t.localRotation = Quaternion.Euler(-tilt.x * 0.35f - thud * 5f * step + Nz(11, 13) * 1.6f * hand - shake * 4f, -tilt.y * 0.45f + side * 2.4f * step + Nz(9, 14) * 1.4f * hand,
                                                   -tilt.z * 0.3f + side * 3.5f * step + Nz(2.2f, 15) * 3f * hand) * t.localRotation;
            }
        }

        // Every blow stops the picture for a moment (longer the harder it is), and it catches up right after.
        float Held(float s)
        {
            if (def == null) return s;
            foreach (var e in def.seq.events)
            {
                if (e.hit <= 0 || s < e.t) continue;
                float hold = 0.04f + 0.09f * e.hit, after = s - e.t - hold;
                if (after <= 0) return e.t;
                const float Catch = 0.16f;
                if (after < Catch) return e.t + after * (Catch + hold) / Catch;
            }
            return s;
        }

        // s: seconds into the cutscene (the sim's clock); time, dt: the view's.
        public void Update(float s, float time, float dt)
        {
            float dtFrames = Mathf.Min(4, Mathf.Max(0, s - Mathf.Max(0, lastT)) * 60);
            lastT = s;
            if (seq != null) seq.Real = s;
            s = Held(s);
            seq?.Update(s, time, dt);
            PlaceSet(s);
            PlaceCamera(s, time);
            fx.Update(dtFrames);
        }

        // TV static over the screen now (0-1; GameUI draws it): the scene's static window.
        public float Static(float s) => def != null && def.static0 >= 0 && s >= def.static0 && s < def.static1 ? 1 : 0;
        // The screen washed out white (0-1): its "white" flashes, full for a moment and then clearing.
        public float White(float s)
        {
            float a = 0;
            if (def != null) foreach (var (t, dur) in def.white) if (s >= t && s < t + dur) a = Mathf.Max(a, Mathf.Min(1, 1.35f * (1 - (s - t) / dur)));
            return reducedMotion ? a * 0.5f : a;
        }
        // the one caught's damage card over the scene (GameUI.Breaker), the music silenced (GameLoop): its "hud" / "silent" windows
        public bool HudOn(float s) => def != null && def.hud0 >= 0 && s >= def.hud0 && s < def.hud1;
        public bool Silent(float s) => def != null && def.silent0 >= 0 && s >= def.silent0 && s < def.silent1;

        // Its last picture, kept (the caller's to release).
        public RenderTexture Still()
        {
            var rt = new RenderTexture(Screen.width, Screen.height, 24) { antiAliasing = 4, name = "cutscene's last picture" };
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;
            return rt;
        }

        public void Destroy()
        {
            seq?.Destroy();
            aView.Destroy();
            vView.Destroy();
            fx.Clear();
            if (audio != null) audio.Stop();
            foreach (var o in made) if (o != null) UnityEngine.Object.Destroy(o);
            UnityEngine.Object.Destroy(root);
        }
    }
}
