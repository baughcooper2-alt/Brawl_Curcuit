// A scenery stage (stage JSON "scenery": the Jade Palace, Doofenshmirtz Evil Inc., the Peach Tree of Heavenly Wisdom by
// day and by night): a modelled 3D set round the fighting platform, under a painted
// distance that moves. Everything is made by code, nothing hand-placed in a scene:
//
//   * The set: one .glb (models/stages/<model>.glb, built by tools/props/build_jade_palace.py): the fighting platform (its
//     top the sim's deck), the staircase behind it, the palace on its terrace, the summit. Drawn with SceneryLit.shader:
//     sun-shaded, fighters' shadows on it, hazing toward the mist with distance and sinking into it below "mistY".
//   * The distance: flat cards far back (SceneryCard.shader): the sky, mountain layers (tiled side to side, their feet
//     carried on down as mist), fog bands drifting across, and pines on the summit swaying about their roots.
//   * Birds now and then: a small flock flapping across the far sky, with quiet gaps between. Wind streaks now and then
//     ("wind"), behind the fighters. Cloud rows ("clouds") drift side to side, each at its own speed, tiled so they never
//     pop or reset.
//   * "building": the deck is the roof of a building whose walls carry on down (the sim's solid goes down past the blast
//     zone with it, so nobody passes under it). "toon": cartoon shading on the set (the Evil Inc. stage).
//   * Wind ("gusts"): a breeze that gusts now and then; the set's "sway_" parts (the peach tree's branches and blossom,
//     grass tufts) bend with it ("sway": how far, from what height), and blossom petals ("petals") fall from the tree's
//     crown and blow away, more in a gust.
//   * Night: "tint" colours the set's light, "glow_" parts (the peach tree's blossom) shine on their own ("glow"), "light"
//     dims the sun and ambient for the match (put back after), "stars" twinkle and now and then a star shoots across
//     ("shooting"); fog bands can be tinted ("color").
//   * "lights": the set's own lights worked by name: windows going off and on ("toggle"), neon tubes and a failing lamp
//     stuttering ("flicker"), a ring of bulbs chasing round ("chase", groups <prefix><k>). "beams": searchlights swinging
//     across the sky from behind the set (Pizza Planet).
//   * "movers": parts of the set (its nodes, by name) that move on their own: turning ("spin": degrees a second about
//     x / y / z), bobbing ("bob": how far along x / y / z, over "period" seconds) and swinging to and fro ("swing":
//     degrees about x / y / z, over "period"), all about their "pivot" (stage units); "phase" (0..1) offsets one from
//     the next. A Ferris wheel turning, a balloon bobbing, a fan spinning, a lamp swinging.
//   * "movers" also travel: "travel" (an offset it goes along over "travelPeriod" seconds, then starts again; "pingpong":
//     back the way it came, "face": turned round for it): a bus flying over, a cable car climbing, a crewmate walking by.
//     "scroll": materials (by name prefix) whose textures slide ("uv" widths a second): water, lava flowing. A floater's
//     "look" ([yaw, roll] degrees over "lookPeriod" s): a Cromulon's head looking round. "petals" with "rain": rain.
//     "lightning": a storm's bolts striking the set's water now and then, the patch they hit lighting up and a ripple
//     spreading from it (SceneryLightning: Loot Lake): "every" [min, max] s, "area" [x0, x1, z0, z1], "y", "top", "avoid".
//     "spriteCameos": flat 2D cameo characters in the set (SceneryCameos: Cartman's House's South Park kids), walking and standing.
//     "spriteBird": the owner's flying bird crossing on and off screen (SceneryBird: its frames backdrops/bgbird_*); with "perch" it
//     now and then lands on a point of the set (Brown Town's UFO), sits a moment and flies off.
//     "deckModel": the floor as a .glb of its own (the set's deck node hidden: tools/props/kfp_platforms.py).
//     "extraModels": more .glb models put in with the set (cameos added to an older set: tools/bg_models/cameos.py).
//     "artCards": painted cut-outs standing in for a model (Brown Town's hand-drawn UFO): each a picture "file" filling the
//     rect "x" (centre), "y" (bottom), "w", "h" as seen on the fighters' plane (z 0), drawn "depth" behind it and scaled
//     each frame so it lines up with the floor from wherever the camera is (behind the fighters, never over them). Cut out
//     and opaque, or "glow": see-through light ("pulse": [speed a second, dim, phase], blinking rim lights).
//     "actors": rigged models that play their own looping clip (the animatronics peeking in at Freddy Fazbear's, Jonesy building
//     at Tomato Town): each {"model": models/stages/<model>.glb, "clip" (default "act", else its first), "speed", "phase" (seconds)},
//     its whole act (walking on, the pause off screen) baked into the clip.
//     An extraModels / actors entry may also say where it goes: "at" [x, y, z], "yaw", "scale" (the arena's cheering
//     spectators, banners and spotlights from the 3D prop pack); a "model" with a folder in it is under models/.
//     "intro": the stage's opening before the entrances (GameLoop, like a living stage's): the set's nodes named by "nodes"
//     (name prefixes: Titans Tower's fighting island) rise "drop" units from below over "length" seconds, earth dust
//     puffing out along "dust" [x0, x1, y, z] and grit falling from under them, a thud at the top; "camera" [x, y, dist]
//     the shot it holds. Done before anyone appears, so the floor and the sim's floor never differ while anyone stands on it.
//     "hideDeck": the set's deck node kept for the checks but not drawn (an art card shows the floor instead).
//     "overBackdrop": only the effects (rain, petals, birds...), drawn over the stage's own painted backdrop.
//     A "bfdeck" node: the set's own platform for the stage's Battlefield form (shown only then, with any "bfdeck_..."
//     nodes holding it up; the "deck" node, its "deck_..." base and the walls "wall_l" / "wall_r" hidden in that form).
//   * A background set (the models from tools/bg_models: Cartman's House, Polus, Sugar Rush...): "keepDeck" keeps the
//     stage's own built floor (the set is only the scenery round it), "far" pushes the camera's far clip out so the
//     set's distant hills, skylines and clouds aren't cut off (put back when the stage goes), "shade" how much the
//     sun shapes the set (0 flat paint, as a cartoon's background, .. 1 fully lit). A walk-off in its Battlefield form
//     (the stage select's WALK-OFFS switch) keeps the stage's built platform too, the set's own deck node hidden.
// Presentation only: the sim's stage (solids, ledges, blast zones) is the same plain solid as any other stage, and nothing
// here collides with anything. The set and its cards sit behind the fighters' plane (z 0) except the platform itself.
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class SceneryStage
    {
        readonly Transform root;
        readonly object cfg;
        readonly List<Material> mats = new List<Material>();
        readonly List<Mesh> meshes = new List<Mesh>();
        SpriteBatch birds, streaks, petals, shooting; // (made among the cards, at their depth's place in the drawing order)
        readonly List<Material> swayMats = new List<Material>();
        readonly List<Material> setMats = new List<Material>();
        readonly float gusts, petalRate, shootZ;
        readonly Vector2 shootEvery;
        readonly Color petalCol;
        readonly float[] canopy; // x0 x1 y0 y1 z0 z1: where petals fall from
        float petalAcc, shootT = 3, windNow = 0.6f, windClock, scrollClock;
        readonly bool petalsRise; // embers (the Lava Room): they drift up and burn out instead of fluttering down
        readonly List<LightGroup> lightGroups = new List<LightGroup>();
        readonly List<Mover> movers = new List<Mover>();
        readonly List<(Transform t, float angle, float swing, float speed, float phase)> beams = new List<(Transform, float, float, float, float)>();
        Light sun;
        float sunWas;
        Color sunColWas, ambientWas, equatorWas, groundWas;
        bool lightSet;
        readonly Vector2 windZ, windEvery;
        float windT = 2;
        readonly float birdZ;
        public bool KeepDeck { get; private set; } // StageView builds the stage's own floor (a background set has none of its own)
        public readonly bool OwnPlatforms;  // "ownPlatforms": the set has its soft platforms modelled (StageView builds none)
        public readonly bool OverBackdrop;  // drawn over the stage's painted backdrop (effects only: rain, leaves, birds)
        readonly bool bfForm;           // a walk-off's / closed stage's Battlefield form: the set's floor and walls hidden,
                                        // its "bfdeck" node shown (else StageView builds a plain platform)
        readonly List<(Material m, Vector2 uv)> scrolls = new List<(Material, Vector2)>(); // water, lava flowing ("scroll")
        readonly bool rain;             // "petals" falling as rain
        SceneryBird spriteBird;          // the owner's flying bird ("spriteBird"), stepped in Update
        SceneryCameos spriteCameos;      // flat 2D cameo characters in the set ("spriteCameos": Cartman's House's kids)
        SceneryLightning lightning;      // lightning striking the water ("lightning"), stepped in Update
        readonly List<(GlbClip clip, Dictionary<string, Transform> bones, float speed, float phase)> actors =
            new List<(GlbClip, Dictionary<string, Transform>, float, float)>();
        readonly List<(Transform t, Vector3 at)> introNodes = new List<(Transform, Vector3)>();
        float introLen, introDrop, introT = -1, introShake, dustAcc;
        bool introLanded;
        Vector4 introDust;
        Vector3 introCam = new Vector3(0, -40, 520);
        SpriteBatch dust;
        readonly List<(Transform t, float depth, Material m, Vector3 pulse)> artCards = new List<(Transform, float, Material, Vector3)>();
        readonly float far;             // the camera's far clip while this stage is up (0: leave it)
        Camera farCam;
        float farWas;
        readonly Vector2 birdY, birdEvery;
        readonly Color mist;
        readonly Vector4 mistY;
        readonly float wind;
        float birdT = 4, lastTime = -1;
        readonly System.Random rng = new System.Random(11);

        static readonly Dictionary<string, GlbAsset> models = new Dictionary<string, GlbAsset>();
        static readonly HashSet<string> inUse = new HashSet<string>(); // (those of the stage being built)

        // The stages of long ago out of memory: each is about 300 MB of it, and after eight the graphics card (4 GB) was nearly
        // full. This one's stay for the rematch, and those of the Recent before it: reading one again takes seconds.
        const int Recent = 2;
        static readonly List<HashSet<string>> lately = new List<HashSet<string>>(); // (the last stages' models, the newest last)

        static void ReleaseOld()
        {
            lately.RemoveAll(s => s.SetEquals(inUse));
            lately.Add(new HashSet<string>(inUse));
            while (lately.Count > Recent + 1) lately.RemoveAt(0);
            var old = new List<string>();
            foreach (var k in models.Keys) if (!kept.Contains(k) && !lately.Exists(s => s.Contains(k))) old.Add(k);
            foreach (var k in old) { models[k]?.Release(); models.Remove(k); }
        }
        // The menus' arena ("keep"): in memory for good, and not one of the Recent (coming back from a match is at once).
        static readonly HashSet<string> kept = new HashSet<string>();
        bool Keep => Json.Bool(cfg, "keep");
        static bool Cached(string path, out GlbAsset asset) { inUse.Add(path); return models.TryGetValue(path, out asset); }

        readonly Render.StageLook backLook;
        readonly float crowdDim = 1;

        public SceneryStage(Transform parent, StageDef stage)
        {
            cfg = stage.scenery;
            laid = stage;
            root = new GameObject("Scenery").transform;
            root.SetParent(parent, false);
            mist = Hex(Json.Str(cfg, "mist"), new Color(0.94f, 0.78f, 0.6f));
            var my = Json.Arr(cfg, "mistY");
            mistY = my != null ? new Vector4((float)(double)my[0], (float)(double)my[1], 0, 0) : new Vector4(-110, -330, 0, 0);
            wind = Json.Obj(cfg, "wind") != null ? 0.6f : (float)Json.Num(cfg, "wind", 0.6);
            backLook = Render.StageLook.Parse(stage.look); // (its "back" block: the sky and the crowd quieter than the fighters)
            crowdDim = backLook?.backCrowd ?? 1;
            KeepDeck = Json.Bool(cfg, "keepDeck");
            OwnPlatforms = Json.Bool(cfg, "ownPlatforms") && !stage.battlefieldForm;
            OverBackdrop = Json.Bool(cfg, "overBackdrop");
            if (OverBackdrop) KeepDeck = true;
            bfForm = stage.battlefieldForm && !stage.bfOwnScenery; // (a Battlefield form with a set of its own: that set's deck is the floor)
            far = (float)Json.Num(cfg, "far", 0);
            gusts = (float)Json.Num(cfg, "gusts", 0);
            var pt = Json.Obj(cfg, "petals");
            if (pt != null)
            {
                petalsRise = Json.Bool(pt, "rise");
                rain = Json.Bool(pt, "rain");
                petalRate = (float)Json.Num(pt, "rate", 2);
                petalCol = Hex(Json.Str(pt, "color"), new Color(0.97f, 0.66f, 0.82f));
                var fr = Json.Arr(pt, "from");
                canopy = new float[6];
                for (int i = 0; i < 6; i++) canopy[i] = (float)(double)fr[i];
            }
            var sh = Json.Obj(cfg, "shooting");
            shootZ = sh != null ? (float)Json.Num(sh, "z", 1900) : 0;
            shootEvery = Pair(sh, "every", new Vector2(6, 14));
            BuildSet();
            if (Keep) kept.UnionWith(inUse); else ReleaseOld();
            // the crowd's cards (Crowd_*: painted rows of fans, material CrowdRow_a / _b / _c): each plays its row's cheering
            // loop (backdrops/crowd/crowd-row-<a|b|c>-cheering.png, a 4 x 4 sheet), out of step with the others (Update)
            // (a stage's own crowd art: scenery "crowd": {"sheet": "fans-{0}.png", "spec": "fans.json"} in backdrops/crowd)
            if (setGo != null) SetUpCrowd(Json.Obj(cfg, "crowd"));
            SetLight();
            SetUpSpots(Json.Arr(cfg, "spots"));
            // "cameos": four-frame flipbook cameos in the stage's world units (StageCameos: Quagmire, the Choomahs)
            StageCameos.Spawn(root, Json.Arr(cfg, "cameos"));
            // "spriteCameos": flat 2D characters standing and walking in the set (SceneryCameos, its own space: model units)
            if (Json.Arr(cfg, "spriteCameos") is List<object> spc && setGo != null)
                spriteCameos = new SceneryCameos(setGo.transform, spc, n => Tex(n, false), t =>
                {
                    var cm = NewCardMat(t, 2700);
                    cm.SetFloat("_MistFade", 0);
                    return cm;
                }, meshes);
            // "spriteBird": the owner's flying bird (SceneryBird: its own 8-frame flap) crossing the background now and
            // then, on and off screen, and with "perch" landing on the set a moment
            var sb = Json.Obj(cfg, "spriteBird");
            if (sb != null)
            {
                // drawn by the stage itself (SceneryBird): its 8 flap frames backdrops/bgbird_00..07
                var birdFrames = new List<Texture2D>();
                for (int bi = 0; bi < 8; bi++)
                {
                    var ft = Tex("bgbird_0" + bi, false);
                    if (ft != null) birdFrames.Add(ft);
                }
                if (birdFrames.Count == 8)
                {
                    var birdMat = NewCardMat(birdFrames[0], 3100);
                    birdMat.SetFloat("_MistFade", 0);
                    spriteBird = new SceneryBird(root, birdMat, birdFrames.ToArray(), sb);
                }
                else Debug.LogWarning("Scenery bird: backdrops/bgbird_00..07 missing");
            }
            foreach (var lc in Json.Arr(cfg, "lights") ?? new List<object>()) lightGroups.Add(new LightGroup(lc, setMats, rng));

            // the cards, furthest first (drawn back to front among themselves; the opaque set and fighters hide them)
            var cards = new List<(float z, System.Action<int> make)>();
            var sky = Json.Obj(cfg, "sky");
            if (sky != null && Json.Bool(sky, "cover"))
            {
                // a full-screen backdrop picture ("cover": the stage packs' far stadium / jungle valley): one card kept
                // centred on the camera and sized to cover the whole view (UpdateCover), however far it pulls back
                float z = (float)Json.Num(sky, "z", 2100);
                coverParallax = (float)Json.Num(sky, "parallax", 0.02);
                cards.Add((z, q =>
                {
                    var tex = Tex(Json.Str(sky, "file"), false);
                    if (tex == null) return;
                    coverAspect = tex.width / (float)tex.height;
                    coverZ = z;
                    var mesh = new Mesh { name = "Backdrop" };
                    mesh.SetVertices(new List<Vector3> { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(0.5f, 0.5f, 0), new Vector3(-0.5f, 0.5f, 0) });
                    mesh.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });
                    mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
                    mesh.RecalculateBounds();
                    mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100000); // (never culled: it moves with the camera)
                    var skyMat = NewCardMat(tex, q);
                    float sd = backLook?.backSky ?? 1;
                    skyMat.color = new Color(sd, sd, sd, 1);
                    cover = Show("Backdrop", mesh, skyMat).transform;
                }));
            }
            else if (sky != null)
            {
                var r = Json.Arr(sky, "rect");
                float z = (float)Json.Num(sky, "z", 2100);
                cards.Add((z, q => Card("Sky", Tex(Json.Str(sky, "file"), false), q, (float)(double)r[0], (float)(double)r[2], (float)(double)r[1], (float)(double)r[3], z,
                    new Vector4(0, 0, 1, 1))));
            }
            foreach (var l in Json.Arr(cfg, "layers") ?? new List<object>())
            {
                float z = (float)Json.Num(l, "z"), y = (float)Json.Num(l, "y"), h = (float)Json.Num(l, "h"), w = (float)Json.Num(l, "w", 6000), tile = (float)Json.Num(l, "tile", 2000);
                float below = (float)Json.Num(l, "below", 1500); // its foot (solid mist) carries on down past anything the camera sees
                float lx = (float)Json.Num(l, "x", 0), flow = (float)Json.Num(l, "flow", 0);
                string file = Json.Str(l, "file");
                cards.Add((z, q =>
                {
                    var tex = Tex(file, true);
                    if (tex != null && flow != 0) tex.wrapModeV = TextureWrapMode.Repeat;
                    var m = Card("Layer " + file, tex, q, lx - w / 2, lx + w / 2, y - below, y + h, z, new Vector4(-w / 2 / tile, -below / h, w / 2 / tile, 1));
                    if (m != null && flow != 0) m.SetFloat("_FlowV", flow);
                }));
            }
            var fogTex = Tex(Json.Str(cfg, "fogFile") ?? "jadepalace_fog", true);
            int fi = 0;
            var drifting = new List<(object f, bool fog)>();
            foreach (var f in Json.Arr(cfg, "fog") ?? new List<object>()) drifting.Add((f, true));
            foreach (var f in Json.Arr(cfg, "clouds") ?? new List<object>()) drifting.Add((f, false));
            foreach (var (f, isFog) in drifting)
            {
                float z = (float)Json.Num(f, "z"), y = (float)Json.Num(f, "y"), h = (float)Json.Num(f, "h"), w = (float)Json.Num(f, "w", 4000), tile = (float)Json.Num(f, "tile", 1200);
                float speed = (float)Json.Num(f, "speed", 4), alpha = (float)Json.Num(f, "alpha", 0.6);
                var tint = Hex(Json.Str(f, "color"), Color.white);
                string file = Json.Str(f, "file");
                var tex = file != null ? Tex(file, true) : fogTex;
                int n = fi++;
                cards.Add((z, q =>
                {
                    var m = Card((isFog ? "Fog " : "Clouds ") + n, tex, q, -w / 2, w / 2, y, y + h, z, new Vector4(0, 0, w / tile, 1));
                    if (m == null) return;
                    m.SetFloat("_Scroll", speed / tile);
                    m.SetFloat("_Breakup", isFog ? 1 : 0);
                    m.color = new Color(tint.r, tint.g, tint.b, alpha);
                }));
            }
            var stars = Json.Obj(cfg, "stars");
            if (stars != null)
            {
                var r = Json.Arr(stars, "rect");
                float z = (float)Json.Num(stars, "z", 2050), tile = (float)Json.Num(stars, "tile", 2200);
                float x0 = (float)(double)r[0], y0 = (float)(double)r[1], x1 = (float)(double)r[2], y1 = (float)(double)r[3];
                cards.Add((z, q =>
                {
                    var m = Card("Stars", Tex(Json.Str(stars, "file"), true), q, x0, x1, y0, y1, z, new Vector4(0, 0, (x1 - x0) / tile, 1));
                    if (m != null) m.SetFloat("_Twinkle", 1);
                }));
            }
            if (sh != null) cards.Add((shootZ, q => shooting = new SpriteBatch(root, q)));
            foreach (var ac in Json.Arr(cfg, "artCards") ?? new List<object>())
            {
                if (Json.Bool(ac, "glow")) cards.Add(((float)Json.Num(ac, "depth", 88), q => ArtCard(ac, q)));
                else ArtCard(ac, -1);
            }
            foreach (var bm in Json.Arr(cfg, "beams") ?? new List<object>())
            {
                float z = (float)Json.Num(bm, "z", 500);
                cards.Add((z, q => Beam(bm, q)));
            }
            if (canopy != null) cards.Add((canopy[4], q => petals = new SpriteBatch(root, q)));
            var pines = new Dictionary<string, List<object>>();
            foreach (var p in Json.Arr(cfg, "pines") ?? new List<object>())
            {
                string file = Json.Str(p, "file");
                if (!pines.TryGetValue(file, out var list)) pines[file] = list = new List<object>();
                list.Add(p);
            }
            foreach (var kv in pines)
            {
                float zMax = 0;
                foreach (var p in kv.Value) zMax = Mathf.Max(zMax, (float)Json.Num(p, "z"));
                cards.Add((zMax, q => Pines(kv.Key, kv.Value, q)));
            }
            // floaters (the Cromulons' heads, planets): cards that bob, one at a time in the drawing order (furthest first)
            foreach (var fl in Json.Arr(cfg, "floaters") ?? new List<object>())
            {
                var one = new List<object> { fl };
                cards.Add(((float)Json.Num(fl, "z"), q =>
                {
                    var go = Pines(Json.Str(fl, "file"), one, q, true);
                    // "look": [yaw, roll] degrees it turns its head to and fro over "lookPeriod" seconds (a Cromulon looking round)
                    var lk = Json.Arr(fl, "look");
                    if (go != null && lk != null)
                    {
                        float fh = (float)Json.Num(fl, "h", 140);
                        var fat = new Vector3((float)Json.Num(fl, "x"), (float)Json.Num(fl, "y") + fh / 2, (float)Json.Num(fl, "z"));
                        movers.Add(new Mover(go.transform, fat, new Vector3(0, (float)(double)lk[0], (float)(double)lk[1]),
                            (float)Json.Num(fl, "lookPeriod", 7), (float)Json.Num(fl, "phase", 0)));
                    }
                }));
            }
            var b = Json.Obj(cfg, "birds");
            birdZ = b != null ? (float)Json.Num(b, "z", 1300) : 0;
            birdY = Pair(b, "y", new Vector2(100, 320));
            birdEvery = Pair(b, "every", new Vector2(9, 20));
            if (b != null) cards.Add((birdZ, q => birds = new SpriteBatch(root, q)));
            var wl = Json.Obj(cfg, "wind");
            windZ = Pair(wl, "z", new Vector2(90, 300));
            windEvery = Pair(wl, "every", new Vector2(4, 10));
            if (wl != null) cards.Add((windZ.y, q => streaks = new SpriteBatch(root, q)));
            cards.Sort((x, y) => y.z.CompareTo(x.z));
            for (int i = 0; i < cards.Count; i++) cards[i].make(2600 + 10 * i);
        }

        // A set node's name starts with one of the prefixes in the scenery block's list `key`.
        bool Prefixed(string name, string key)
        {
            var list = Json.Arr(cfg, key);
            if (list == null) return false;
            foreach (var o in list) if (o is string pre && name.StartsWith(pre)) return true;
            return false;
        }

        // The modelled set, its materials all SceneryLit with the stage's mist and haze.
        void BuildSet()
        {
            string path = SetModelPath(Json.Str(cfg, "model") ?? ""); // (no model: effects over a painted backdrop)
            var shader = Shader.Find("BrawlCircuit/SceneryLit");
            if (!File.Exists(path) || shader == null) return;
            inUse.Clear();
            var asset = Asset(path, shader);
            var set = asset.Instantiate(root);
            set.name = "Set";
            setGo = set;
            // "lightning": a storm striking the set's water now and then (SceneryLightning: Loot Lake)
            if (Json.Obj(cfg, "lightning") is object lc) lightning = new SceneryLightning(set.transform, lc);
            // "extraModels": more models in the set (cameos and moving parts added to an older set: tools/bg_models/cameos.py)
            foreach (var extra in Json.Arr(cfg, "extraModels") ?? new List<object>())
            {
                string en = extra as string ?? Json.Str(extra, "model");
                string ep = en != null ? SetModelPath(en) : null;
                if (ep == null || !File.Exists(ep)) continue;
                if (!Cached(ep, out var ea))
                    models[ep] = ea = GlbLoader.Load(ep, (tex, col) => new Material(shader) { mainTexture = tex, color = col });
                var eg = ea.Instantiate(set.transform);
                eg.name = en;
                PlaceInSet(eg.transform, extra);
            }
            // "actors": rigged models playing their own looping clip (cameos)
            foreach (var ac in Json.Arr(cfg, "actors") ?? new List<object>())
            {
                string am = Json.Str(ac, "model");
                string ap = am != null ? SetModelPath(am) : null;
                if (am == null || !File.Exists(ap)) { Debug.LogWarning("Scenery actor missing: " + am); continue; }
                if (!Cached(ap, out var aa))
                    models[ap] = aa = GlbLoader.Load(ap, (tex, col) => new Material(shader) { mainTexture = tex, color = col });
                var inst = aa.Instantiate(set.transform);
                inst.name = am;
                PlaceInSet(inst.transform, ac);
                var clip = Json.Str(ac, "clip") != null ? aa.Clip(Json.Str(ac, "clip")) : (aa.Clip("act") ?? (aa.clips.Count > 0 ? aa.clips[0] : null));
                if (clip == null || clip.duration <= 0) { Debug.LogWarning("Scenery actor " + am + " has no clip"); continue; }
                var bones = new Dictionary<string, Transform>();
                foreach (var tr in inst.GetComponentsInChildren<Transform>(true)) bones[tr.name] = tr;
                actors.Add((clip, bones, (float)Json.Num(ac, "speed", 1), (float)Json.Num(ac, "phase", 0)));
            }
            // "deckModel": the floor as a model of its own (a scene-matched platform: the Jade Palace's, the Peach Tree's), in
            // place of the set's own deck node (hidden)
            string deckModel = Json.Str(cfg, "deckModel");
            if (deckModel != null)
            {
                string dp = Path.Combine(Application.streamingAssetsPath, "models", "stages", deckModel + ".glb");
                if (File.Exists(dp))
                {
                    string dn = Json.Str(cfg, "deck") ?? "platform";
                    foreach (var rr in set.GetComponentsInChildren<Renderer>())
                        if (rr.gameObject.name.StartsWith(dn)) rr.enabled = false;
                    if (!Cached(dp, out var da))
                        models[dp] = da = GlbLoader.Load(dp, (tex, col) => new Material(shader) { mainTexture = tex, color = col });
                    da.Instantiate(set.transform).name = "DeckModel";
                }
            }
            if (Json.Bool(cfg, "hideDeck"))
            {
                string hd = Json.Str(cfg, "deck") ?? "platform";
                foreach (var rr in set.GetComponentsInChildren<Renderer>())
                    if (rr.gameObject.name.StartsWith(hd)) rr.enabled = false;
            }
            Dress(set);
            FitLayout(set);
            foreach (var mc in Json.Arr(cfg, "movers") ?? new List<object>())
            {
                var node = Find(set.transform, Json.Str(mc, "node"));
                if (node != null) movers.Add(new Mover(node, mc));
            }
            // "intro": the nodes that rise into place before the entrances (Titans Tower's fighting island)
            var ic = Json.Obj(cfg, "intro");
            if (ic != null && !bfForm)
            {
                var pre = new List<string>();
                foreach (var n in Json.Arr(ic, "nodes") ?? new List<object>()) pre.Add((string)n);
                foreach (Transform c in set.transform)
                    foreach (var pf in pre)
                        if (c.name.StartsWith(pf)) { introNodes.Add((c, c.localPosition)); break; }
                introLen = (float)Json.Num(ic, "length", 3);
                introDrop = (float)Json.Num(ic, "drop", 260);
                var du = Json.Arr(ic, "dust");
                introDust = du != null ? new Vector4((float)(double)du[0], (float)(double)du[1], (float)(double)du[2], (float)(double)du[3]) : new Vector4(-260, 260, -120, 20);
                var ca = Json.Arr(ic, "camera");
                if (ca != null) introCam = new Vector3((float)(double)ca[0], (float)(double)ca[1], (float)(double)ca[2]);
                if (introNodes.Count > 0) dust = new SpriteBatch(root, 3050);
            }
            // the floor: its own set's "deck" node; a "bfdeck" node, the Battlefield form's platform, shown only in that form
            // (then the set's floor and walls are hidden; with no bfdeck StageView builds a plain platform)
            BatchStatic(set);
            var bfdeck = Find(set.transform, "bfdeck");
            if (bfForm)
            {
                string deckName = Json.Str(cfg, "deck") ?? "platform";
                foreach (var rr in set.GetComponentsInChildren<Renderer>())
                {
                    string rn = rr.gameObject.name;
                    if (rn.StartsWith(deckName) || rn.StartsWith("wall_l") || rn.StartsWith("wall_r")) rr.enabled = false;
                }
                KeepDeck = bfdeck == null;
            }
            else // (and whatever holds it up, "bfdeck_base"...)
                foreach (var t in set.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("bfdeck")) t.gameObject.SetActive(false);
        }

        // A set's model, read once ("compressTextures": its maps as DXT whatever the TEXTURE QUALITY setting: a PBR set's 2048
        // maps uncompressed cost Arena V2 ~2 ms a frame on a GTX 1650 at 1080p).
        GlbAsset Asset(string path, Shader shader)
        {
            if (Cached(path, out var asset)) return asset;
            bool was = GlbLoader.compressTextures;
            if (Json.Bool(cfg, "compressTextures")) GlbLoader.compressTextures = true;
            try { return models[path] = GlbLoader.Load(path, (tex, col) => new Material(shader) { mainTexture = tex, color = col }); }
            finally { GlbLoader.compressTextures = was; }
        }

        // A stage's models, for reading ahead (GameLoop.Loading.cs).
        public static void Files(StageDef stage, List<(string, bool, System.Action)> into)
        {
            var cfg = stage?.scenery;
            var shader = Shader.Find("BrawlCircuit/SceneryLit");
            if (cfg == null || shader == null) return;
            bool compress = Json.Bool(cfg, "compressTextures");
            void One(string model, bool squeeze)
            {
                string path = model != null ? SetModelPath(model) : null;
                if (path == null || models.ContainsKey(path)) return;
                into.Add((path, squeeze, () => models[path] = GlbLoader.Load(path, (tex, col) => new Material(shader) { mainTexture = tex, color = col })));
            }
            One(Json.Str(cfg, "model"), compress);
            foreach (var extra in Json.Arr(cfg, "extraModels") ?? new List<object>()) One(extra as string ?? Json.Str(extra, "model"), false);
            foreach (var ac in Json.Arr(cfg, "actors") ?? new List<object>()) One(Json.Str(ac, "model"), false);
            One(Json.Str(cfg, "deckModel"), false);
        }

        // Reads a model Add will be asked for, ahead of time and off the main thread. Call it once a frame until it's true:
        // the model is in memory (each call does one short piece of what has to be done on the main thread).
        public bool Ready(string model)
        {
            string path = SetModelPath(model);
            if (models.ContainsKey(path) || !File.Exists(path)) return true;
            var p = GlbLoader.Prepare(path, Json.Bool(cfg, "compressTextures"));
            if (!p.Read || p.Step()) return false;
            var shader = Shader.Find("BrawlCircuit/SceneryLit");
            if (shader != null) Asset(path, shader);
            return true;
        }

        // Reduced motion in the menus: the sliding textures stand still.
        public bool HoldScroll;

        // One more model standing with this set and lit as it is (the menus' podiums, hallway and rooms), under `parent`;
        // `still`: its parts never move against each other (drawn in batches). null if it's missing.
        public GameObject Add(string model, Transform parent, bool still)
        {
            string path = SetModelPath(model);
            var shader = Shader.Find("BrawlCircuit/SceneryLit");
            if (!File.Exists(path) || shader == null) return null;
            var go = Asset(path, shader).Instantiate(parent);
            if (Keep) kept.Add(path);
            go.name = model;
            Dress(go);
            if (still) BatchStatic(go);
            return go;
        }

        // A model's materials as the scenery block asks (its mist, haze, shade, glow_ / glass_ / hull_ / sway_ parts), its shadows.
        void Dress(GameObject set)
        {
            var h = Json.Arr(cfg, "haze");
            var haze = h != null ? new Vector4((float)(double)h[0], (float)(double)h[1], (float)(double)h[2], 0) : new Vector4(120, 1000, 0.4f, 0);
            var tint = Json.Arr(cfg, "tint");
            var floorTint = Json.Arr(cfg, "floorTint"); // the deck and platforms' own light (a cooler, darker floor: brown fighters stand out on wood)
            var oneSided = new HashSet<string>(); // materials whose backs are never seen: not drawn (Editor/OneSided.cs finds them; a quarter off the arena's drawing)
            foreach (var o in Json.Arr(cfg, "oneSided") ?? new List<object>()) oneSided.Add((string)o);
            var glow = Json.Arr(cfg, "glow");
            Color Rgb(List<object> a, Color fallback) => a != null ? new Color((float)(double)a[0], (float)(double)a[1], (float)(double)a[2], 1) : fallback;
            var sway = Json.Obj(cfg, "sway");
            var swayY = Pair(sway, "y", new Vector2(0, 100));
            var water = Shader.Find("BrawlCircuit/Water");
            // 0 keeps the legacy scenery look; opt in per map while remastering its assets and lighting.
            float materialDetail = Mathf.Clamp01((float)Json.Num(cfg, "materialDetail", 0));
            // water and lava flowing, a train window's snow: their textures sliding ("scroll": a material name prefix, "uv" texture widths a second)
            var slides = new List<(string prefix, Vector2 uv)>();
            foreach (var scr in Json.Arr(cfg, "scroll") ?? new List<object>())
            {
                var suv = Json.Arr(scr, "uv");
                slides.Add((Json.Str(scr, "prefix"), suv != null ? new Vector2((float)(double)suv[0], (float)(double)suv[1]) : new Vector2(0.02f, 0)));
            }
            foreach (var r in set.GetComponentsInChildren<Renderer>())
            {
                var ms = r.materials; // (copies: the template's stay as they are)
                foreach (var m in ms)
                {
                    // the set's water (Loot Lake's lake, the carnival's sea, Sugar Rush's lake, the bay): ripples, glints, the sky
                    // reflected, lightning lighting it (Water.shader; it keeps SceneryLit's mist and haze properties)
                    if (water != null && IsWater(m.name)) { m.shader = water; m.SetFloat("_Shade", 0.5f); }
                    m.SetFloat("_Toon", (float)Json.Num(cfg, "toon", 0));
                    if (Json.Num(cfg, "shade", -1) >= 0) m.SetFloat("_Shade", (float)Json.Num(cfg, "shade", 0.8)); // how much the sun shapes it
                    if (m.name.StartsWith("deck") || m.name.StartsWith("platform")) m.SetFloat("_Quiet", (float)Json.Num(cfg, "quietFloor", 0.45));
                    m.SetColor("_Mist", mist);
                    m.SetVector("_MistY", mistY);
                    m.SetVector("_Haze", haze);
                    string mn = m.name;
                    if (oneSided.Contains(mn.Replace(" (Instance)", ""))) m.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Back);
                    if (m.HasProperty("_SceneryMaterialDetail"))
                        m.SetFloat("_SceneryMaterialDetail", mn.StartsWith("hull_") ? 0 : materialDetail);
                    if (mn.StartsWith("hull_"))
                    {
                        // an outline shell: only its far side, flat (no light or cartoon shading on a line)
                        m.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Front);
                        m.SetFloat("_Shade", 0);
                        m.SetFloat("_Toon", 0);
                    }
                    else if (mn.StartsWith("glow_"))
                    {
                        m.SetFloat("_Shade", 0.35f); // (shines on its own, a little of its shape kept)
                        m.SetFloat("_Glow", 1);       // (and stays self-lit under a look profile: SceneryLit)
                        m.SetColor("_Warm", Rgb(glow, Color.white));
                    }
                    else if (mn.StartsWith("glass_"))
                    {
                        // tinted glass (Arena V2's broadcast booth window): blended over what's behind it, a sheen kept
                        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                        m.SetFloat("_ZWrite", 0);
                        m.SetFloat("_Alpha", (float)Json.Num(cfg, "glassAlpha", 0.38));
                        m.SetFloat("_Shade", 0.5f);
                        m.renderQueue = 3000;
                    }
                    else if (tint != null) m.SetColor("_Warm", Rgb(tint, Color.white));
                    // drawn after the floor and the fighters: what they hide of it is never worked out
                    if (m.renderQueue == 2000 && !mn.StartsWith("deck") && !mn.StartsWith("platform")) m.renderQueue = 2010;
                    if (floorTint != null && (mn.StartsWith("deck") || mn.StartsWith("platform"))) m.color *= Rgb(floorTint, Color.white);
                    if (sway != null && mn.Contains("sway_"))
                    {
                        bool grass = mn.Contains("grass");
                        m.SetFloat("_Sway", (float)Json.Num(sway, grass ? "grass" : "amp", grass ? 2 : 5));
                        m.SetFloat("_SwayUV", grass ? 1 : 0);
                        m.SetVector("_SwayY", new Vector4(swayY.x, swayY.y, 0, 0));
                        swayMats.Add(m);
                    }
                    mats.Add(m);
                }
                r.materials = ms;
                foreach (var m in ms)
                {
                    setMats.Add(m);
                    foreach (var (prefix, uv) in slides) if (m.name.StartsWith(prefix)) scrolls.Add((m, uv));
                }
                // the platform takes the fighters' shadows; the far set neither casts nor takes them (cheaper, and
                // no stray shadow of the palace across the deck)
                bool deck = r.gameObject.name.StartsWith(Json.Str(cfg, "deck") ?? "platform");
                // "receiveShadows" / "castShadows": more of the set by node-name prefix (Proving's deck, platforms and
                // pillars take the shadows; its floating platforms cast them on the deck)
                r.shadowCastingMode = Prefixed(r.gameObject.name, "castShadows") ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = deck || Prefixed(r.gameObject.name, "receiveShadows");
            }
        }

        GameObject setGo;
        // A node of the set by name (GlassWalls: the breakable panes), null if there's none.
        public Transform Node(string name) => setGo != null ? Find(setGo.transform, name) : null;

        static bool IsWater(string materialName)
        {
            string n = (materialName ?? "").ToLowerInvariant();
            return n.StartsWith("water") || n == "sea" || n.StartsWith("sea_") || n.StartsWith("lake");
        }

        // The set's parts that never move (everything but the movers, the intro's rising nodes and the bfdeck) are combined
        // into static batches: one draw call per material instead of one per part (a set has 30..70 parts). The parts keep
        // their nodes (the lights still find them by name to tint their materials). Movers and intro nodes stay their own.
        void BatchStatic(GameObject set)
        {
            var moving = new HashSet<Transform>();
            void Mark(Transform t) { if (t == null) return; moving.Add(t); foreach (Transform c in t) Mark(c); }
            foreach (var mc in Json.Arr(cfg, "movers") ?? new List<object>()) Mark(Find(set.transform, Json.Str(mc, "node")));
            var ic = Json.Obj(cfg, "intro");
            if (ic != null)
                foreach (var n in Json.Arr(ic, "nodes") ?? new List<object>())
                    foreach (var r in set.GetComponentsInChildren<Renderer>(true))
                        if (r.name.StartsWith((string)n)) Mark(r.transform);
            foreach (var p in pieces) Mark(p.at);
            foreach (Transform c in set.transform) if (c.name.StartsWith("bfdeck") || c.name.StartsWith("wall_")) Mark(c);
            var still = new List<GameObject>();
            foreach (var mr in set.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (moving.Contains(mr.transform) || !mr.enabled) continue;
                var mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                still.Add(mr.gameObject);
            }
            if (still.Count <= 1) return;
            StaticBatchingUtility.Combine(still.ToArray(), set);
            foreach (var go in still) // (the combined copies are this stage's to clear away: Release)
                if (go.GetComponent<MeshFilter>().sharedMesh is Mesh made && go.GetComponent<MeshRenderer>().isPartOfStaticBatch && !meshes.Contains(made)) meshes.Add(made);
        }

        static Transform Find(Transform t, string name)
        {
            if (name == null) return null;
            if (t.name == name) return t;
            foreach (Transform c in t)
            {
                var f = Find(c, name);
                if (f != null) return f;
            }
            return null;
        }

        // A part of the set that moves on its own ("movers"): hung from a pivot of its own at "pivot", it turns, bobs and
        // swings about it.
        class Mover
        {
            readonly Transform pivot, node;
            readonly Vector3 at, spin, bob, swing, travel;
            readonly float period, phase, travelPeriod;
            readonly bool pingpong, face;

            public Mover(Transform node, object c)
            {
                Vector3 V(string key)
                {
                    var a = Json.Arr(c, key);
                    return a != null ? new Vector3((float)(double)a[0], (float)(double)a[1], (float)(double)a[2]) : Vector3.zero;
                }
                at = V("pivot");
                spin = V("spin");
                bob = V("bob");
                swing = V("swing");
                period = Mathf.Max(0.1f, (float)Json.Num(c, "period", 4));
                phase = (float)Json.Num(c, "phase", 0);
                travel = V("travel");
                travelPeriod = Mathf.Max(0.1f, (float)Json.Num(c, "travelPeriod", 20));
                pingpong = Json.Bool(c, "pingpong");
                face = Json.Bool(c, "face");
                this.node = node;
                pivot = new GameObject(node.name + " pivot").transform;
                pivot.SetParent(node.parent, false);
                pivot.localPosition = at;
                node.SetParent(pivot, true);
            }

            // a card or node hung from its own pivot that only swings (a Cromulon's head looking round)
            public Mover(Transform node, Vector3 at, Vector3 swing, float period, float phase)
            {
                this.at = at; this.swing = swing; this.period = Mathf.Max(0.1f, period); this.phase = phase;
                travelPeriod = 1;
                this.node = node;
                pivot = new GameObject(node.name + " pivot").transform;
                pivot.SetParent(node.parent, false);
                pivot.localPosition = at;
                node.SetParent(pivot, true);
            }

            public void Step(float clock)
            {
                float w = Mathf.Sin((clock / period + phase) * Mathf.PI * 2);
                // "travel": along an offset over travelPeriod seconds, then back to the start (off screen) or, "pingpong",
                // back the way it came ("face": turned round to go back)
                float k = 0;
                bool back = false;
                if (travel != Vector3.zero)
                {
                    float f = Mathf.Repeat(clock / travelPeriod + phase, 1);
                    if (pingpong) { back = f > 0.5f; k = back ? 2 - 2 * f : 2 * f; k = k * k * (3 - 2 * k); }
                    else k = f;
                }
                pivot.localPosition = at + bob * w + travel * k;
                var rot = Quaternion.Euler(spin * clock + swing * w);
                if (face && back) rot = Quaternion.Euler(0, 180, 0) * rot;
                pivot.localRotation = rot;
            }
        }

        // A flat card facing the camera (-z) from x0..x1, y0..y1 at depth z, its texture's uv rect (u0, v0, u1, v1).
        Material Card(string name, Texture2D tex, int queue, float x0, float x1, float y0, float y1, float z, Vector4 uv)
        {
            if (tex == null) return null;
            var m = NewCardMat(tex, queue);
            var mesh = new Mesh { name = name };
            mesh.SetVertices(new List<Vector3> { new Vector3(x0, y0, z), new Vector3(x1, y0, z), new Vector3(x1, y1, z), new Vector3(x0, y1, z) });
            mesh.SetUVs(0, new List<Vector2> { new Vector2(uv.x, uv.y), new Vector2(uv.z, uv.y), new Vector2(uv.z, uv.w), new Vector2(uv.x, uv.w) });
            mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            mesh.RecalculateBounds();
            Show(name, mesh, m);
            return m;
        }

        // Every pine wearing one texture, in one mesh: each a card rooted at (x, y, z), h tall, bending about its root.
        GameObject Pines(string file, List<object> list, int queue, bool floaters = false)
        {
            var tex = Tex(file, false);
            if (tex == null) return null;
            var m = NewCardMat(tex, queue);
            m.SetFloat("_MistFade", floaters ? 0 : 1);
            int segs = floaters ? 1 : 8;
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var sway = new List<Vector2>();
            var tris = new List<int>();
            // furthest first, so nearer pines draw over further ones
            list.Sort((a, b) => Json.Num(b, "z").CompareTo(Json.Num(a, "z")));
            foreach (var p in list)
            {
                float x = (float)Json.Num(p, "x"), y = (float)Json.Num(p, "y"), z = (float)Json.Num(p, "z"), h = (float)Json.Num(p, "h", 140);
                float w = floaters ? h * (float)Json.Num(p, "aspect", 1) : h * 0.5f, phase = (float)Json.Num(p, "phase");
                float amp = floaters ? -(float)Json.Num(p, "bob", 12) : (float)Json.Num(p, "sway", 0.05) * h;
                bool flip = Json.Bool(p, "flip");
                int b0 = v.Count;
                for (int s = 0; s <= segs; s++)
                {
                    float k = s / (float)segs;
                    v.Add(new Vector3(x - w / 2, y + h * k, z)); uv.Add(new Vector2(flip ? 1 : 0, k));
                    v.Add(new Vector3(x + w / 2, y + h * k, z)); uv.Add(new Vector2(flip ? 0 : 1, k));
                    sway.Add(new Vector2(amp, phase)); sway.Add(new Vector2(amp, phase));
                }
                for (int s = 0; s < segs; s++)
                {
                    int i = b0 + s * 2;
                    tris.AddRange(new[] { i, i + 3, i + 1, i, i + 2, i + 3 });
                }
            }
            var mesh = new Mesh { name = "Pines " + file };
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, sway);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            mesh.bounds = new Bounds(mesh.bounds.center, mesh.bounds.size + new Vector3(60, 0, 0)); // (room for the sway)
            return Show("Pines " + file, mesh, m);
        }

        Material NewCardMat(Texture2D tex, int queue)
        {
            var m = new Material(Shader.Find("BrawlCircuit/SceneryCard")) { mainTexture = tex, renderQueue = queue };
            m.SetColor("_Mist", mist);
            m.SetVector("_MistY", mistY);
            m.SetFloat("_Wind", wind);
            mats.Add(m);
            return m;
        }

        GameObject Show(string name, Mesh mesh, Material m)
        {
            meshes.Add(mesh);
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        // --- Every frame: the birds (the fog and the pines move in their shaders) ----------------------------------------
        // --- the cheering crowd -----------------------------------------------------------------------------------------------
        readonly List<(Material mat, Vector2 scale, float phase)> crowd = new List<(Material, Vector2, float)>();
        static readonly Dictionary<string, Texture2D> crowdSheets = new Dictionary<string, Texture2D>();
        int crowdCols = 4, crowdRows = 4, crowdFrames = 16;
        float crowdFps = 12;
        Rect crowdContent = new Rect(0, 0, 1, 1); // the row art inside each cell (top-left, 0..1 of the cell)

        static Texture2D CrowdSheet(string pattern, string v)
        {
            string name = string.Format(pattern, v);
            if (crowdSheets.TryGetValue(name, out var t) && t != null) return t;
            string f = Path.Combine(Application.streamingAssetsPath, "backdrops", "crowd", name);
            t = null;
            if (File.Exists(f))
            {
                t = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = "crowd " + v, wrapMode = TextureWrapMode.Clamp, anisoLevel = 2 };
                if (!t.LoadImage(File.ReadAllBytes(f))) t = null;
            }
            crowdSheets[name] = t;
            return t;
        }

        void SetUpCrowd(object own)
        {
            string pattern = own != null ? Json.Str(own, "sheet", "crowd-row-{0}-cheering.png") : "crowd-row-{0}-cheering.png";
            string spec = Path.Combine(Application.streamingAssetsPath, "backdrops", "crowd", own != null ? Json.Str(own, "spec", "animation.json") : "animation.json");
            if (File.Exists(spec))
            {
                var j = Json.Parse(File.ReadAllText(spec));
                crowdCols = (int)Json.Num(j, "columns", 4);
                crowdRows = (int)Json.Num(j, "rows", 4);
                crowdFrames = (int)Json.Num(j, "frames", 16);
                crowdFps = (float)Json.Num(j, "fps", 12);
                if (Json.Arr(j, "content") is List<object> c && c.Count == 4)
                    crowdContent = new Rect((float)(double)c[0], (float)(double)c[1], (float)(double)c[2], (float)(double)c[3]);
            }
            int n = 0;
            foreach (var r in setGo.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.gameObject.name.StartsWith("Crowd_", System.StringComparison.Ordinal)) continue;
                var mat = r.material;
                string mn = mat.name.Replace(" (Instance)", "");
                string v = mn.Length > 0 ? mn.Substring(mn.Length - 1) : "a";
                var sheet = CrowdSheet(pattern, v);
                if (sheet == null) continue;
                mat.mainTexture = sheet;
                mat.SetFloat("_Crowd", crowdDim);
                var scale = new Vector2(crowdContent.width / crowdCols, crowdContent.height / crowdRows);
                crowd.Add((mat, scale, (n * 0.61f) % 1.3f));
                n++;
            }
        }

        // Each card on its frame: floor((time + its phase) * fps) mod frames, the cell's row art (its UVs keep the card's
        // own crop and mirror).
        void UpdateCrowd(float time)
        {
            foreach (var (mat, scale, ph) in crowd)
            {
                if (mat == null) continue;
                int f = ((Mathf.FloorToInt((time + ph) * crowdFps) % crowdFrames) + crowdFrames) % crowdFrames;
                int col = f % crowdCols, row = f / crowdCols;
                float left = (col + crowdContent.x) / crowdCols;
                float bottom = 1 - (row + crowdContent.y + crowdContent.height) / crowdRows;
                mat.mainTextureScale = scale;
                mat.mainTextureOffset = new Vector2(left, bottom);
            }
        }

        // the cover backdrop (sky "cover"): centred on the view at its depth, the picture's aspect kept, covering the view
        // with 10% over (a little drift with the camera, inside that margin)
        Transform cover;
        float coverAspect = 16 / 9f, coverZ, coverParallax;

        void UpdateCover(Camera cam)
        {
            if (cover == null || cam == null) return;
            var v = ViewAt(cam, coverZ);
            float h = Mathf.Max(v.height, v.width / coverAspect) * 1.1f, w = h * coverAspect;
            float drift = Mathf.Clamp(-cam.transform.position.x * coverParallax, -w * 0.04f, w * 0.04f);
            cover.position = new Vector3(v.center.x + drift, v.center.y, coverZ);
            cover.localScale = new Vector3(w, h, 1);
        }

        // --- the moving spotlights (scenery "spots", StageSpots) ---------------------------------------------------------
        // each: "from" the lamp, "aim" where it points, "sweep" how far the aim swings either way (x y z) at "speed"
        // (radians a second) from "phase", "angle" the cone's half-width (degrees), "color", "intensity", "beam" (the visible
        // beam's strength, 0 none), "shadow" (the fighters' shadow from it, 0 none)
        readonly List<(Vector3 from, Vector3 aim, Vector3 sweep, float speed, float phase, float tan, Transform beam)> spots = new List<(Vector3, Vector3, Vector3, float, float, float, Transform)>();
        static Mesh beamCone;

        static Vector3 Vec(object o, string key, Vector3 fallback) =>
            Json.Arr(o, key) is List<object> a && a.Count == 3 ? new Vector3((float)(double)a[0], (float)(double)a[1], (float)(double)a[2]) : fallback;

        void SetUpSpots(List<object> list)
        {
            StageSpots.Clear();
            if (list == null) return;
            foreach (var o in list)
            {
                int i = spots.Count;
                if (i >= StageSpots.Max) break;
                float ang = (float)Json.Num(o, "angle", 6) * Mathf.Deg2Rad;
                var colr = Hex(Json.Str(o, "color"), Color.white) * (float)Json.Num(o, "intensity", 0.6);
                StageSpots.col[i] = new Vector4(colr.r, colr.g, colr.b, Mathf.Cos(ang * 0.55f));
                StageSpots.dir[i].w = Mathf.Cos(ang);
                StageSpots.pos[i].w = (float)Json.Num(o, "reach", 5000);
                StageSpots.shadow[i] = (float)Json.Num(o, "shadow", 0);
                Transform beam = null;
                float ba = (float)Json.Num(o, "beam", 0);
                var sh = ba > 0 ? Shader.Find("BrawlCircuit/LightBeam") : null;
                if (sh != null)
                {
                    var m = new Material(sh) { color = new Color(colr.r, colr.g, colr.b, ba) };
                    mats.Add(m);
                    var go = new GameObject("Spot beam " + i);
                    go.transform.SetParent(root, false);
                    go.AddComponent<MeshFilter>().sharedMesh = BeamCone();
                    var r = go.AddComponent<MeshRenderer>();
                    r.sharedMaterial = m;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                    beam = go.transform;
                }
                spots.Add((Vec(o, "from", new Vector3(0, 600, -300)), Vec(o, "aim", Vector3.zero), Vec(o, "sweep", Vector3.zero),
                           (float)Json.Num(o, "speed", 0.5), (float)Json.Num(o, "phase", 0), Mathf.Tan(ang), beam));
                StageSpots.Count = spots.Count;
            }
            UpdateSpots(0);
        }

        void UpdateSpots(float time)
        {
            if (spots.Count == 0) return;
            for (int i = 0; i < spots.Count; i++)
            {
                var (from, aim, sweep, speed, phase, tan, beam) = spots[i];
                // a sweep with a slower drift on top: never quite the same pass twice
                float a = time * speed + phase;
                var target = aim + sweep * (0.8f * Mathf.Sin(a) + 0.2f * Mathf.Sin(a * 0.37f + 1.3f));
                var wFrom = root.TransformPoint(from);
                var wTo = root.TransformPoint(target);
                var d = wTo - wFrom;
                float len = d.magnitude;
                var u = d / Mathf.Max(len, 1e-3f);
                StageSpots.pos[i] = new Vector4(wFrom.x, wFrom.y, wFrom.z, StageSpots.pos[i].w);
                StageSpots.dir[i] = new Vector4(u.x, u.y, u.z, StageSpots.dir[i].w);
                if (beam != null)
                {
                    beam.position = wFrom;
                    beam.rotation = Quaternion.LookRotation(u);
                    beam.localScale = new Vector3(len * tan, len * tan, len); // (ends where it lands, faded out: none of it under the floor)
                }
            }
            StageSpots.Push();
        }

        // An open cone along +z, its tip at 0 and its rim (radius 1) at z 1; uv.y runs tip to rim, normals point outward.
        static Mesh BeamCone()
        {
            if (beamCone != null) return beamCone;
            const int N = 24;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int k = 0; k <= N; k++)
            {
                float a = k * Mathf.PI * 2 / N;
                var rim = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 1);
                var nor = new Vector3(Mathf.Cos(a), Mathf.Sin(a), -0.05f).normalized;
                v.Add(new Vector3(0, 0, 0)); n.Add(nor); uv.Add(new Vector2(k / (float)N, 0));
                v.Add(rim); n.Add(nor); uv.Add(new Vector2(k / (float)N, 1));
            }
            for (int k = 0; k < N; k++) { int b = k * 2; tri.AddRange(new[] { b, b + 1, b + 3, b, b + 3, b + 2 }); }
            beamCone = new Mesh { name = "Spot beam" };
            beamCone.SetVertices(v); beamCone.SetNormals(n); beamCone.SetUVs(0, uv); beamCone.SetTriangles(tri, 0);
            beamCone.RecalculateBounds();
            return beamCone;
        }

        // The set dressed for one still picture of it (StageReflection), before the match's first frame.
        public void Pose(Camera cam) { UpdateCrowd(0); UpdateCover(cam); }

        public void Update(float time, Camera cam, Sim.SimWorld world = null, float alpha = 1)
        {
            if (world != null) MoveLifts(world, alpha);
            UpdateCrowd(time);
            UpdateSpots(time);
            UpdateCover(cam);
            if (far > 0 && cam != null && cam.farClipPlane < far)
            {
                if (farCam == null) { farCam = cam; farWas = cam.farClipPlane; }
                cam.farClipPlane = far;
            }
            float dt = lastTime < 0 ? 0 : Mathf.Clamp(time - lastTime, 0, 0.1f);
            lastTime = time;
            // the breeze: steady, gusting now and then (the tree and grass bend harder, more petals let go)
            windClock += dt;
            if (!HoldScroll) scrollClock += dt;
            float gust = Mathf.Clamp01((Mathf.PerlinNoise(windClock * 0.21f, 0.37f) - 0.35f) * 2.2f);
            windNow = gusts * (0.55f + 0.75f * gust);
            foreach (var m in swayMats) m.SetFloat("_Wind", windNow);
            foreach (var g in lightGroups) g.Step(dt, windClock);
            foreach (var mv in movers) mv.Step(windClock);
            foreach (var (sm, suv) in scrolls) sm.mainTextureOffset = suv * scrollClock;
            if (cam != null)
                foreach (var (t, depth, am, pulse) in artCards)
                {
                    // seen from the camera, the card at its depth covers what it would on the fighters' plane
                    var cp = root.InverseTransformPoint(cam.transform.position);
                    float f = cp.z < -1 ? (depth - cp.z) / -cp.z : 1;
                    t.localPosition = cp * (1 - f);
                    t.localScale = new Vector3(f, f, 1);
                    if (pulse.x > 0)
                    {
                        float k = 0.5f + 0.5f * Mathf.Sin(windClock * pulse.x * Mathf.PI * 2 + pulse.z);
                        am.color = new Color(1, 1, 1, Mathf.Lerp(pulse.y, 1, k));
                    }
                }
            foreach (var b in beams) b.t.localRotation = Quaternion.Euler(0, 0, -(b.angle + b.swing * Mathf.Sin(windClock * b.speed * Mathf.PI * 2 + b.phase)));
            spriteBird?.Step(dt, cam);
            spriteCameos?.Step(windClock);
            lightning?.Step(dt);
            foreach (var (aclip, abones, aspeed, aphase) in actors)
            {
                float atime = (windClock * aspeed + aphase) % aclip.duration;
                aclip.Apply(abones, atime < 0 ? atime + aclip.duration : atime);
            }
            StepIntro(dt, cam);
            var windVel = new Vector3(14 + 60 * windNow, 0, 0);
            if (petals != null)
            {
                petalAcc += dt * petalRate * (0.6f + 2.6f * gust) * Render.Gfx.EnvDetail; // (ENVIRONMENT DETAIL low: half as many)
                while (petalAcc >= 1) { petalAcc -= 1; Petal(); }
                petals.Step(dt, windVel);
                if (cam != null) petals.Build(cam);
            }
            if (shooting != null)
            {
                shootT -= dt;
                if (shootT <= 0 && cam != null)
                {
                    shootT = R(shootEvery.x, shootEvery.y);
                    ShootingStar(cam);
                }
                shooting.Step(dt, Vector3.zero);
                if (cam != null) shooting.Build(cam);
            }
            if (streaks != null)
            {
                windT -= dt;
                if (windT <= 0 && cam != null)
                {
                    windT = R(windEvery.x, windEvery.y);
                    Streak(cam);
                }
                streaks.Step(dt, Vector3.zero);
                if (cam != null) streaks.Build(cam);
            }
            if (birds == null) return;
            birdT -= dt;
            if (birdT <= 0 && cam != null)
            {
                birdT = R(birdEvery.x, birdEvery.y);
                Flock(cam);
            }
            birds.Step(dt, Vector3.zero);
            if (cam != null) birds.Build(cam);
        }

        // A blossom petal letting go somewhere in the tree's crown: it flutters down and the wind takes it away.
        void Petal()
        {
            var pos = new Vector3(R(canopy[0], canopy[1]), R(canopy[2], canopy[3]), R(canopy[4], canopy[5]));
            if (rain)
            {
                // rain: a fast thin streak falling on a slant (the City of Tears)
                petals.Add(new SpriteBatch.P
                {
                    pos = pos, vel = new Vector3(R(-30, -10), R(-420, -340), 0), size = R(0.35f, 0.6f), stretch = 16, rot = -1.45f,
                    life = R(1.2f, 2f), cell = 0, col = new Color(petalCol.r, petalCol.g, petalCol.b, 0.55f), fade = 0.05f,
                });
                return;
            }
            if (petalsRise)
            {
                petals.Add(new SpriteBatch.P
                {
                    pos = pos, vel = new Vector3(R(-6, 6), R(18, 40), 0), size = R(0.6f, 1.4f), life = R(3, 6), cell = 0,
                    col = Color.Lerp(petalCol, new Color(1, 0.9f, 0.5f), R(0, 0.5f)), gravity = R(4, 10), drag = 0.3f, wobble = R(4, 10), fade = 0.2f,
                });
                return;
            }
            petals.Add(new SpriteBatch.P
            {
                pos = pos, vel = new Vector3(R(-6, 10), R(-14, -6), 0), size = R(1.4f, 2.4f), life = R(6, 10), cell = rng.NextDouble() < 0.5 ? 1 : 2,
                col = Color.Lerp(petalCol, Color.white, R(0, 0.35f)), spin = R(-3, 3), flutter = R(4, 8), windK = R(0.5f, 0.9f), gravity = -5,
                drag = 0.7f, wobble = R(5, 12), fade = 0.08f,
            });
        }

        // A shooting star: a bright head and its streak, fast across the top of the sky, gone in under a second.
        void ShootingStar(Camera cam)
        {
            var v = ViewAt(cam, shootZ);
            bool right = rng.NextDouble() < 0.5;
            var pos = new Vector3(R(v.xMin + v.width * 0.1f, v.xMax - v.width * 0.1f), R(v.yMin + v.height * 0.62f, v.yMax - v.height * 0.06f), shootZ);
            float ang = R(0.25f, 0.6f);
            var dir = new Vector3(right ? Mathf.Cos(ang) : -Mathf.Cos(ang), -Mathf.Sin(ang), 0);
            float speed = v.height * R(0.7f, 1.1f), life = R(0.6f, 0.95f), rot = Mathf.Atan2(dir.y, dir.x);
            shooting.Add(new SpriteBatch.P
            {
                pos = pos, vel = dir * speed, size = v.height * 0.0035f, stretch = 22, rot = rot, life = life, cell = 0,
                col = new Color(0.85f, 0.9f, 1, 0.85f), fade = 0.25f,
            });
            shooting.Add(new SpriteBatch.P
            {
                pos = pos + dir * v.height * 0.0035f * 18, vel = dir * speed, size = v.height * 0.006f, life = life, cell = 0,
                col = new Color(1, 1, 1, 1), fade = 0.25f,
            });
        }

        // A searchlight's beam: a card pivoting about its foot (x, y, z), leaning "angle" degrees to the right, swinging
        // "swing" either way "speed" times a second.
        // A painted cut-out lined up with the fighters' plane (see "artCards" above): its mesh sits on z 0, Update pushes it
        // back to its depth and scales it about the camera so it covers exactly what it would on z 0.
        void ArtCard(object c, int queue)
        {
            var tex = Tex(Json.Str(c, "file"), false);
            if (tex == null) return;
            bool glow = Json.Bool(c, "glow");
            Material m;
            if (glow) { m = NewCardMat(tex, queue); m.SetFloat("_MistFade", 0); }
            else
            {
                m = new Material(Shader.Find("BrawlCircuit/DeckArt")) { mainTexture = tex };
                m.SetFloat("_Cutoff", 0.5f);
                mats.Add(m);
            }
            float x = (float)Json.Num(c, "x"), y = (float)Json.Num(c, "y"), w = (float)Json.Num(c, "w", 420), h = (float)Json.Num(c, "h", 210);
            var mesh = new Mesh { name = "Art " + Json.Str(c, "file") };
            mesh.SetVertices(new List<Vector3> { new Vector3(x - w / 2, y, 0), new Vector3(x + w / 2, y, 0), new Vector3(x + w / 2, y + h, 0), new Vector3(x - w / 2, y + h, 0) });
            mesh.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });
            mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            mesh.RecalculateBounds();
            mesh.bounds = new Bounds(mesh.bounds.center, mesh.bounds.size * 4 + new Vector3(0, 0, 400)); // (it moves about)
            var go = Show("Art " + Json.Str(c, "file"), mesh, m);
            var pa = Json.Arr(c, "pulse");
            var pulse = pa != null ? new Vector3((float)(double)pa[0], (float)(double)pa[1], pa.Count > 2 ? (float)(double)pa[2] : 0) : Vector3.zero;
            artCards.Add((go.transform, (float)Json.Num(c, "depth", 88), m, pulse));
        }

        void Beam(object b, int queue)
        {
            var tex = Tex(Json.Str(b, "file"), false);
            if (tex == null) return;
            var m = NewCardMat(tex, queue);
            float w = (float)Json.Num(b, "w", 140), len = (float)Json.Num(b, "len", 900);
            var mesh = new Mesh { name = "Beam" };
            mesh.SetVertices(new List<Vector3> { new Vector3(-w / 2, 0, 0), new Vector3(w / 2, 0, 0), new Vector3(w / 2, len, 0), new Vector3(-w / 2, len, 0) });
            mesh.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });
            mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            mesh.RecalculateBounds();
            mesh.bounds = new Bounds(mesh.bounds.center, new Vector3(len * 2, len * 2, 10));
            meshes.Add(mesh);
            var go = new GameObject("Beam");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3((float)Json.Num(b, "x"), (float)Json.Num(b, "y"), (float)Json.Num(b, "z"));
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            beams.Add((go.transform, (float)Json.Num(b, "angle"), (float)Json.Num(b, "swing", 15), (float)Json.Num(b, "speed", 0.2), (float)Json.Num(b, "phase")));
        }

        // The set's lights worked by material name ("lights"): every material whose name starts with the prefix (each
        // name on its own: a group of windows goes dark together). Its tint is scaled, so a "glow_" light dims to dark.
        class LightGroup
        {
            readonly string mode;
            readonly Vector2 on, off, every;
            readonly float dim, speed;
            readonly System.Random rng;
            readonly List<(string name, List<Material> mats, List<Color> cols)> members = new List<(string, List<Material>, List<Color>)>();
            float[] timer, level, target;
            float burst = -1, burstT, nextBurst, stutter;

            public LightGroup(object c, List<Material> setMats, System.Random rng)
            {
                this.rng = rng;
                string prefix = Json.Str(c, "prefix") ?? "glow_";
                mode = Json.Str(c, "mode") ?? "toggle";
                on = Pair(c, "on", new Vector2(6, 18));
                off = Pair(c, "off", new Vector2(1.5f, 6));
                every = Pair(c, "every", new Vector2(4, 10));
                dim = (float)Json.Num(c, "dim", 0.15);
                speed = (float)Json.Num(c, "speed", 5);
                var byName = new SortedDictionary<string, (List<Material>, List<Color>)>(System.StringComparer.Ordinal);
                foreach (var m in setMats)
                {
                    string n = m.name.Replace(" (Instance)", "");
                    if (!n.StartsWith(prefix, System.StringComparison.Ordinal)) continue;
                    if (!byName.TryGetValue(n, out var e)) byName[n] = e = (new List<Material>(), new List<Color>());
                    e.Item1.Add(m);
                    e.Item2.Add(m.color);
                }
                foreach (var kv in byName) members.Add((kv.Key, kv.Value.Item1, kv.Value.Item2));
                int n2 = members.Count;
                timer = new float[n2]; level = new float[n2]; target = new float[n2];
                for (int i = 0; i < n2; i++) { level[i] = target[i] = 1; timer[i] = R(on.x, on.y) * (float)rng.NextDouble(); }
                nextBurst = R(every.x, every.y);
            }

            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

            public void Step(float dt, float clock)
            {
                for (int i = 0; i < members.Count; i++)
                {
                    if (mode == "toggle")
                    {
                        timer[i] -= dt;
                        if (timer[i] <= 0)
                        {
                            bool lit = target[i] > 0.5f;
                            target[i] = lit ? dim : 1;
                            timer[i] = lit ? R(off.x, off.y) : R(on.x, on.y);
                        }
                        level[i] = Mathf.MoveTowards(level[i], target[i], dt * 8);
                    }
                    else if (mode == "chase")
                        level[i] = ((int)(clock * speed) % members.Count) == i ? 1 : 0.35f;
                    else if (mode == "pulse") // a slow glow rising and falling (each its own phase)
                        level[i] = 1 - (1 - dim) * (0.5f + 0.5f * Mathf.Sin(clock * speed + i * 1.7f));
                }
                if (mode == "flicker")
                {
                    // steady, then now and then a stutter: off and on a few times in under a second
                    nextBurst -= dt;
                    if (burst < 0 && nextBurst <= 0) { burst = R(0.25f, 0.9f); burstT = 0; }
                    float lv = 1;
                    if (burst >= 0)
                    {
                        burstT += dt;
                        stutter -= dt;
                        if (stutter <= 0) stutter = R(0.03f, 0.09f);
                        lv = stutter > 0.045f ? dim : R(0.6f, 1f);
                        if (burstT >= burst) { burst = -1; nextBurst = R(every.x, every.y); }
                    }
                    for (int i = 0; i < members.Count; i++) level[i] = lv;
                }
                for (int i = 0; i < members.Count; i++)
                {
                    var (_, ms, cols) = members[i];
                    for (int k = 0; k < ms.Count; k++)
                    {
                        var c = cols[k];
                        ms[k].color = new Color(c.r * level[i], c.g * level[i], c.b * level[i], c.a);
                    }
                }
            }
        }

        // Night: the sun and the ambient light dimmed and coloured for the match ("light"), put back by Release.
        void SetLight()
        {
            var l = Json.Obj(cfg, "light");
            if (l == null) return;
            foreach (var li in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (li.type == LightType.Directional && li.enabled) { sun = li; break; }
            ambientWas = RenderSettings.ambientSkyColor;
            equatorWas = RenderSettings.ambientEquatorColor;
            groundWas = RenderSettings.ambientGroundColor;
            if (sun != null)
            {
                sunWas = sun.intensity;
                sunColWas = sun.color;
                sun.intensity = sunWas * (float)Json.Num(l, "sun", 1);
                sun.color = Hex(Json.Str(l, "color"), sunColWas);
            }
            // the ambient as a gradient (sky / level / ground: the fighters' undersides sit a little darker and warmer,
            // their tops take the sky): "ambient" sets the level, "ambientSky" / "ambientGround" the ends if given
            var amb = Hex(Json.Str(l, "ambient"), equatorWas);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientEquatorColor = amb;
            RenderSettings.ambientSkyColor = Hex(Json.Str(l, "ambientSky"), new Color(amb.r * 1.08f, amb.g * 1.12f, Mathf.Min(1, amb.b * 1.22f)));
            RenderSettings.ambientGroundColor = Hex(Json.Str(l, "ambientGround"), new Color(amb.r * 0.78f, amb.g * 0.7f, amb.b * 0.66f));
            lightSet = true;
        }

        // A faint wind streak or two (thin curves that draw themselves across and trail away), behind the fighters, high
        // in the view so they never cross the deck.
        void Streak(Camera cam)
        {
            int n = 1 + rng.Next(2);
            for (int i = 0; i < n; i++)
            {
                float z = R(windZ.x, windZ.y);
                var v = ViewAt(cam, z);
                streaks.AddLine(new SpriteBatch.Line
                {
                    start = new Vector3(R(v.xMin - 40, v.center.x), R(v.yMin + v.height * 0.55f, v.yMax - v.height * 0.08f), z),
                    length = R(0.3f, 0.55f) * v.width, amp = R(3, 8) * v.height / 160, waves = R(0.8f, 1.6f), phase = R(0, 6.28f),
                    width = R(0.4f, 0.7f) * v.height / 160, life = R(1.2f, 1.8f), curl = rng.NextDouble() < 0.4 ? R(5, 10) * v.height / 160 : 0,
                    alpha = R(0.22f, 0.38f),
                });
            }
        }

        // A few birds in a loose line, in from one side of the view and across it, wings beating.
        void Flock(Camera cam)
        {
            var view = ViewAt(cam, birdZ);
            int n = 3 + rng.Next(4);
            bool right = rng.NextDouble() < 0.6;
            float speed = R(70, 110) * (right ? 1 : -1);
            float x0 = right ? view.xMin - 60 : view.xMax + 60;
            float y = Mathf.Clamp(R(birdY.x, birdY.y), view.yMin + view.height * 0.45f, view.yMax - 40);
            float life = (view.width + 240) / Mathf.Abs(speed);
            for (int i = 0; i < n; i++)
                birds.Add(new SpriteBatch.P
                {
                    pos = new Vector3(x0 - Mathf.Sign(speed) * i * R(18, 28), y + (i % 2 == 0 ? 1 : -1) * i * R(4, 8), birdZ + R(-20, 20)),
                    vel = new Vector3(speed, R(-3, 4), 0), size = R(6, 8.5f), life = life, cell = 5, flap = R(5, 8),
                    col = new Color(0.22f, 0.15f, 0.16f, 0.85f), drag = 0, windK = 0, mirror = speed < 0, fade = 0.04f,
                });
        }

        // The part of the plane z = depth the camera sees.
        static Rect ViewAt(Camera cam, float depth)
        {
            var p = cam.transform.position;
            float d = depth - p.z, halfH = d * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), halfW = halfH * cam.aspect;
            var f = cam.transform.forward;
            float cy = p.y + f.y / Mathf.Max(f.z, 0.01f) * d, cx = p.x + f.x / Mathf.Max(f.z, 0.01f) * d;
            return new Rect(cx - halfW, cy - halfH, halfW * 2, halfH * 2);
        }

        // --- The opening (GameLoop drives its clock, like a living stage's) ------------------------------------------------
        public float IntroLength => introNodes.Count > 0 ? introLen : 0;
        public void BeginIntro() { if (introNodes.Count > 0) { introT = 0; introLanded = false; } }
        public void Intro(float t) { if (introNodes.Count > 0 && introT >= 0) introT = t; }
        public void SkipIntro() { if (introT >= 0) { introT = -1; PlaceIntro(0); } }
        public float TakeShake() { float s0 = introShake; introShake = 0; return s0; }

        public bool IntroCamera(out Vector3 pose, out float weight)
        {
            pose = introCam;
            weight = 0;
            if (introT < 0 || introT > introLen + 0.6f) return false;
            weight = introT < introLen * 0.85f ? 1 : 1 - Mathf.SmoothStep(0, 1, (introT - introLen * 0.85f) / (introLen * 0.15f + 0.6f));
            return true;
        }

        void PlaceIntro(float off)
        {
            foreach (var (t, at) in introNodes) if (t != null) t.localPosition = at + new Vector3(0, off, 0);
        }

        void StepIntro(float dt, Camera cam)
        {
            if (dust == null) return;
            if (introT >= 0)
            {
                float k = Mathf.Clamp01(introT / Mathf.Max(0.1f, introLen));
                float e = 1 - Mathf.Pow(1 - k, 3);   // (fast out of the ground, slowing into place)
                float off = -introDrop * (1 - e);
                PlaceIntro(off);
                if (k < 1)
                {
                    // earth dust rolling out along the ground as it pushes up, grit and clods falling off its underside
                    dustAcc += dt * 70;
                    while (dustAcc >= 1)
                    {
                        dustAcc -= 1;
                        float x = R(introDust.x, introDust.y);
                        dust.Add(new SpriteBatch.P
                        {
                            pos = new Vector3(x, introDust.z + R(-6, 10), introDust.w + R(-10, 30)), vel = new Vector3(Mathf.Sign(x) * R(10, 60), R(8, 40), R(-10, 10)),
                            size = R(10, 22), grow = R(1, 2.5f), life = R(1.4f, 2.6f), cell = rng.NextDouble() < 0.5 ? 0 : 8,
                            col = new Color(R(0.42f, 0.55f), R(0.36f, 0.45f), R(0.32f, 0.4f), R(0.35f, 0.6f)), drag = 0.8f, gravity = 6, fade = 0.3f,
                        });
                        if (rng.NextDouble() < 0.5)
                            dust.Add(new SpriteBatch.P
                            {
                                pos = new Vector3(R(introDust.x * 0.8f, introDust.y * 0.8f), off - R(30, 90), R(0, 40)), vel = new Vector3(R(-20, 20), R(-30, 0), 0),
                                size = R(1.2f, 3), life = R(0.8f, 1.6f), cell = 3, col = new Color(0.35f, 0.28f, 0.22f, 1), gravity = -260, fade = 0.1f,
                            });
                    }
                }
                else if (!introLanded)
                {
                    introLanded = true;
                    introShake = 2.2f;   // (the thud as it locks into place, a ring of dust off its sides)
                    for (int i = 0; i < 40; i++)
                    {
                        float x = R(introDust.x, introDust.y);
                        dust.Add(new SpriteBatch.P
                        {
                            pos = new Vector3(x, R(-30, -6), R(-10, 30)), vel = new Vector3(Mathf.Sign(x) * R(30, 110), R(10, 50), 0),
                            size = R(12, 24), grow = R(1, 2), life = R(1, 2), cell = 8, col = new Color(0.55f, 0.48f, 0.42f, 0.5f), drag = 1.2f, fade = 0.35f,
                        });
                    }
                }
                if (introT > introLen + 0.6f) { introT = -1; PlaceIntro(0); }
            }
            dust.Step(dt, Vector3.zero);
            if (cam != null) dust.Build(cam);
        }

        public void Release()
        {
            lightning?.Release();
            dust?.Destroy();
            birds?.Destroy();
            streaks?.Destroy();
            petals?.Destroy();
            shooting?.Destroy();
            if (lightSet)
            {
                if (sun != null) { sun.intensity = sunWas; sun.color = sunColWas; }
                RenderSettings.ambientSkyColor = ambientWas;
                RenderSettings.ambientEquatorColor = equatorWas;
                RenderSettings.ambientGroundColor = groundWas;
                lightSet = false;
            }
            if (farCam != null) { farCam.farClipPlane = farWas; farCam = null; }
            if (spots.Count > 0) { spots.Clear(); StageSpots.Clear(); }
            foreach (var m in meshes) Object.Destroy(m);
            foreach (var m in mats) Object.Destroy(m);
        }

        // --- Helpers ------------------------------------------------------------------------------------------------
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        // A backdrops/ picture; tiled side to side (the mountains, the fog) or clamped (the sky, the pines).
        static Texture2D Tex(string name, bool tileU)
        {
            var t = LivingStage.LoadTex(name, false, TextureWrapMode.Clamp);
            if (t == null) return null;
            t.wrapModeU = tileU ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            t.wrapModeV = TextureWrapMode.Clamp;
            return t;
        }

        static Vector2 Pair(object o, string key, Vector2 fallback)
        {
            var a = o != null ? Json.Arr(o, key) : null;
            return a != null && a.Count == 2 ? new Vector2((float)(double)a[0], (float)(double)a[1]) : fallback;
        }

        static Color Hex(string s, Color fallback) => !string.IsNullOrEmpty(s) && ColorUtility.TryParseHtmlString("#" + s.TrimStart('#'), out var c) ? c : fallback;

        // An extra model's / actor's file: "name" is models/stages/name.glb; a path with a folder in it is under models/
        // ("props/fx3d/crowd_fox": the 3D prop pack's spectators).
        static string SetModelPath(string name) =>
            Path.Combine(Application.streamingAssetsPath, "models", name.Contains("/") ? "" : "stages", name + ".glb");

        // An extraModels / actors entry's own placement in the set (the set's units, as the fighters' world): "at" [x, y, z],
        // "yaw" degrees about up (180: a model whose front is its glTF +z faces the camera), "scale". None: as modelled.
        static void PlaceInSet(Transform t, object entry)
        {
            if (!(entry is Dictionary<string, object>)) return;
            if (Json.Arr(entry, "at") is List<object> at && at.Count == 3)
                t.localPosition = new Vector3((float)(double)at[0], (float)(double)at[1], (float)(double)at[2]);
            t.localRotation = Quaternion.Euler(0, (float)Json.Num(entry, "yaw", 0), 0);
            t.localScale = Vector3.one * (float)Json.Num(entry, "scale", 1);
        }
    }
}
