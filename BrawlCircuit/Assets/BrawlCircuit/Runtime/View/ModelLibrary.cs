// =============================================================================
// ModelLibrary.cs - model profiles + rig animation maps (exported from
// src/data/models.js as StreamingAssets/data/models.json) and a cache of
// loaded GLB assets from StreamingAssets/models/.
// =============================================================================
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public class RigInfo
    {
        public string anims, rootBone;
        public bool procedural;
        public Dictionary<string, string> states = new Dictionary<string, string>();
        public Dictionary<string, (string clip, float impact)> moves = new Dictionary<string, (string, float)>();
        public Dictionary<string, float> hold = new Dictionary<string, float>();
        public Dictionary<string, string> limbs = new Dictionary<string, string>();
    }

    public class ModelProfile
    {
        public string id, file, rig;
        public float fit = 1;
        public float posterize = 7; // toon colour steps; higher keeps dark/earthy colours intact
        public float fur;           // >0: pelt sways and ripples as the fighter moves (Toon shader)
        // How it's lit (a pale model that washes out: Rick's): its brightness (Toon _Dim), how much its signature-colour rim
        // light shows, and how far its colours are tinted toward that colour (0.14 by default).
        public float shade = 1, rimAmt = 1, tintAmt = 0.14f;
        public string look = "cartoon"; // how the Toon shader finishes it: cartoon (soft, colourful), anime (crisp cel, a second shade tone, tinted
                                        // lines), metal (smooth shading, armour sheen, speculars), fantasy (soft cel, a glossy touch), pixel (flat, nothing
                                        // added: Terraria Guy). FighterView.Stylize sets the shader's v2 properties from it; Looks.cs has the numbers.
        public Color? breakerGlow;  // during their own Circuit Breaker they glow this colour (Aang's Avatar State: FighterView.Surge.cs)
        public float chest;         // held up for a blow to the chest (MoveDef.victimChest): degrees tipped forward for the front of their body to face it (Finn, a shark, holds his head and belly up)
        public float lieTop;        // lying on their back: body height at the hips, as a share of standing height
                                    // (someone pinning them kneels on top: Big Lez's ground and pound)
        public float maskScale;     // Freddy's jumpscare mask on this fighter's head bone: its size (bigger cartoon heads need more)
        public Vector3 maskOffset;  // ...and where it sits from the head bone (x, y up, z forward; model units): over the whole face
        public List<(string file, string bone)> attach = new List<(string, string)>();
        public Dictionary<string, string> morphs = new Dictionary<string, string>(); // models that replace the fighter during a move (the Petercopter)
        public Dictionary<string, float> morphHeights = new Dictionary<string, float>(); // ...drawn this tall (default: the fighter's height)
        public Dictionary<string, string> morphClips = new Dictionary<string, string>();  // ...looping this clip of their own (default: their first)
        public Dictionary<string, float> morphHue = new Dictionary<string, float>();      // ...their colours turned this far round the hue wheel (the crewmate's red eagle)
        public Dictionary<string, string> states = new Dictionary<string, string>(); // this fighter's own clips for some states (Naruto's run)
        public Dictionary<string, (string clip, float impact)> moves = new Dictionary<string, (string, float)>(); // ...and for some moves' anims (Beast Boy's animal forms)
        public bool runTurnInClip; // the runTurn clip turns the body around itself (the view doesn't spin it)
        public bool turnInClip;    // ...and the turn clip too (Smash Ultimate's: it starts turned back and swings round into the new facing)
        public bool djumpFlip;     // the double jump adds a front flip (the view turns the whole body over, about its middle)
        public bool fullLanding;   // the land clip plays at its own speed, on past the landing lag while standing still
        public bool crouchPlay;    // the crouch clip plays from the top as they crouch, then holds its last frame (their own squat)
        public Dictionary<string, Vector3> crouchTuck = new Dictionary<string, Vector3>(); // bones shrunk toward their joints while crouched (WALL-E's cube)
        public List<string> crouchKeep = new List<string>(); // ...and bones scaled back up so what hangs off them keeps its size
        public Dictionary<string, float> strides = new Dictionary<string, float>(); // body heights covered per loop of its own walk / run clips
        // Cross-fade lengths (frames) for its own transitions, over FighterView's defaults: "from>to" state / clip keys ("land>run",
        // "*>air", "move:*>idle": * is any), e.g. a heavy body settling slower. landSettle: frames its landing pose takes to play
        // out (cosmetic: it carries on past a short landing lag while they stand still; any action cuts it off). -1: the default.
        public Dictionary<string, float> blends = new Dictionary<string, float>();
        public float landSettle = -1;
        public int goodSide;        // a face with a side to show (Grudge's grin and plaster): the menus and results turn them as if facing right (1)
                                    // or left (-1), whichever way their spot faces. 0: either will do
        public Vector2 ledgeShift;  // where the model moves while it hangs on a ledge in its ledgeWait / ledgeCatch clips (game units, x toward
                                    // the ledge): the clip's grip hand onto the ledge (Ultimate's hang grips it elsewhere than its hang pose)
        public HashSet<string> keepLunge = new HashSet<string>(); // rig move keys whose clips keep the hips' forward lunge (FighterView.RootRule)
        public ClothProfile cloth;  // swinging cloth bones (the Knight's cloak): FighterView springs them about as he moves
        public StowProfile stow;    // where the always-held item goes when a move needs both hands (Aang's staff, on his back)
        public bool voidForm;       // dissolves into void smoke (the Knight): his KO is a burst of void and his mask's silhouette
        public string shieldStyle;  // "soul": a white SOUL shell instead of the player's colour (the Knight)
        public TreadSpec treads;    // tread links that run round the treads as he rolls (WALL-E): FighterView.UpdateTreads
        public string bulbBone;     // a bone hidden while the fighter's bulb regrows (Luxo Jr.'s: FighterView.UpdateBulb)
        // A glass dome over the part of the body on one bone (Darwin's brain: "dome": {"bone": "brain_dome", ...}), built
        // when the model loads and carried by that bone alone, so it can't slide or tear (FighterView.Dome.cs)
        public DomeSpec dome;
        public bool speedTrail;     // a streak behind him whenever he's moving fast (XLR8: GameLoop -> EffectsView.SpeedTrail)
        public List<string> seeThrough = new List<string>(); // parts that let what's behind them through, by their picture's alpha (Morana's wings, her lenses)
        public List<string> skinOnly = new List<string>(); // parts drawn only by a skin whose colours name them (Luxo's lampshade spots: Luxo Plant's)
        public string sprite;       // a 2D pixel-art fighter (Terraria Guy): his sprite folder under StreamingAssets/sprites (FighterView.Sprite.cs)
        public float spritePx;      // ...his body's height in pixels (his frames scaled so it's the character's height)
        public Dictionary<string, string> items = new Dictionary<string, string>(); // ...what he holds in a state / move anim ("{sword}": his tier's)
        public Dictionary<string, StanceSpec> stance = new Dictionary<string, StanceSpec>(); // the Move Lab's STANCE: pose by state ("*": every non-move pose)
        // Fire that always burns on the body (Heatblast's hands and head): flame tongues and embers off these bones (EffectsView.BodyFire.cs)
        public List<BodyFireSpot> bodyFire = new List<BodyFireSpot>();
        public float armSpread;     // degrees the upper arms are swung out from the body when they hang down (a body much wider than the clips' own: Wreck-It Ralph)
        // A flat body (Bill Cipher, "flat"): stood turned flatYaw degrees from side-on, so his whole front shows, mirrored when he
        // faces left (his front-side arm stays the one ahead), turning round by flipping edge-on like a sheet of paper; the
        // flatShoulders bones are kept in the body's plane (his hidden upper arms: whatever clip plays, they stay inside it)
        public float flatYaw;
        public List<string> flatShoulders = new List<string>();
        public List<string> flatSide = new List<string>(); // a side-on flat body (Terraria Guy): bones that only turn in his picture's plane (FighterView.Terraria.cs)
        // Moves whose punching arm is turned to put the fist on the move's furthest box while it's out (FighterView.UpdateFistAim):
        // a body the shared clips punch too low for (the crewmate's jabs)
        public HashSet<string> aimFists = new HashSet<string>();
        // The states it makes fists in ("all", or any of "idle", "walk", "run", "attack"): its model's "fists" mesh shown in place of
        // its open "hands" (tools/fighters/add_fists.py), or, with fistCurl, its finger bones (both hands) turned that many
        // degrees about their x (Cuphead's: a move that poses a hand's fingers itself has that hand, his finger gun)
        public HashSet<string> fists = new HashSet<string>();
        public Dictionary<string, float> fistCurl = new Dictionary<string, float>();
        public HashSet<string> fistsOpen = new HashSet<string>(); // ...but open hands in these moves (Brotato's slaps)
        public HitReactProfile hitReact; // how its body takes hits (HitReactor): its bones' names, how much each part moves (null: found by name, as tuned)
        // Other colours it comes in (the crewmate's): picked on the select screen, and a second player on the same fighter gets
        // the next one free. Each recolours the materials whose names start with one of its keys (the rest, his visor, stay).
        // A fighter without any is told apart from a twin by a hue shift instead. skinDefault: the model's own colour's name.
        // A skin can be a model of its own instead (Master Chief's Noble Team, Brotato's Demon...: SkinProfile.file).
        // skinDefaultCall: the announcer's line for the model's own look, when the swatch comes back round to it.
        public List<SkinProfile> skins = new List<SkinProfile>();
        public string skinDefault = "Default", skinDefaultCall;
        // The Move Lab studio's parts for this body, in order, with its own names ("torso": "BEND AT THE BASE"); null: the usual
        // ones (hands, elbows, feet, knees, torso, upper body, head, lower body, whole body). Luxo's lamp.
        public List<(string part, string name)> studioParts;
        // a second set of skins the fighter picks one of as well, on a second swatch (Iron Man: the suit his own skins, Tony
        // Stark this profile's): their part skins both put on his model
        public string skinProfile2;

        // A copy made of static (Story): any fighter, in no palette of theirs; never on the select screen.
        public const int CopySkin = 98;
        static readonly SkinProfile Copy = new SkinProfile { name = "Static", table = SkinTable.Static, swatch = new Color(0.62f, 0.30f, 1f) };

        // Which skin altIndex picks (null: its own look).
        // (altIndex's hundreds: the pick from skinProfile2's skins, Iron Man's Tony)
        public SkinProfile SkinAt(int altIndex) => altIndex == CopySkin ? Copy : altIndex % 100 > 0 && skins.Count > 0 ? skins[(altIndex % 100 - 1) % skins.Count] : null;
        public string SkinName(int altIndex) => SkinAt(altIndex)?.name ?? skinDefault;
    }

    // A glass dome (ModelProfile.dome): over the vertices mostly on `bone`, `pad` times their size, its rim `seat` of their
    // height up from their bottom (inside the band they sit in), see-through in `color` with a bright edge (Bubble shader).
    public class DomeSpec
    {
        public string bone;
        public float pad = 1.06f, seat = 0.12f, rim = 2.4f, under = 0f;
        public Color color = new Color(0.82f, 0.94f, 1f, 0.1f);
    }

    public class SkinProfile
    {
        public string name;
        public Dictionary<string, Color> colors = new Dictionary<string, Color>(); // material name start -> base colour (as the glTF's factor)
        // A skin with a model of its own (tools/fighters/build_skin.py: the fighter's skeleton, so its clips drive it): file,
        // its size (fit: 0 = the profile's), its select-screen swatch / rim colour, the announcer's line when it's picked
        // (call: sounds/announcer/<call>.wav). Its clips are still the fighter's own (the profile's model's, or rig anims).
        public string file, call;
        public string parts; // a skin of some pieces only (Iron Man's suits "costume_", his Tonys "endo_"): its meshes replace those
        public float fit;
        public Color? swatch;
        // A painted skin: the same model with other base-colour maps on the same UVs (Scourge's: tools/fighters/scourge/skins.py),
        // the start of a material's name -> its picture under StreamingAssets ("models/skins/scourge-albino.jpg")
        public Dictionary<string, string> paint = new Dictionary<string, string>();
        // ...or one with a table that repaints its own colours (SkinTable: "models/palettes/darwin-frostbite.png"); gold: shining like metal
        // (a painted skin has one as well: for pictures of the fighter, and for whatever it brings no paint for)
        public string table;
        public bool gold;
        // A skin that keeps changing colour: tables laid over its own colours, which it fades to one after the other, and back the
        // same way; flowSeconds: all the way there and back (Scourge's AURORA: purple, blue, green)
        public string[] flow;
        public float flowSeconds;
    }

    // A model's "stow": its always-held item (attach) put on its back for the moves that say so (MoveDef.stow). On `bone` (the
    // chest), its middle `back` behind and `up` above that bone (shares of the bone's height over the feet), tilted `tilt`
    // degrees off upright (top over the right shoulder); moved between hand and back over `blend` frames; holding: kept there
    // while holding someone in a grab too.
    // Treads (models.json "treads"): `links` cleats round the loop (the tread's side outline, z / y in the model's own
    // coordinates, its front +z), across x0..x1 on both sides, riding `bone`; `size` [along, thick, across]; `color` hex.
    public class TreadSpec
    {
        public string bone = "hips";
        public float x0, x1;
        public List<Vector2> loop = new List<Vector2>();
        public int links = 30;
        public Vector3 size = new Vector3(0.05f, 0.03f, 0.34f);
        public int color = 0x2b2723;
    }
    public class StowProfile { public string bone = "chest"; public float back = 0.2f, up, tilt = 30, blend = 5; public bool holding; }

    // Cloth bones a model's profile names ("cloth": the Knight's cloak hem): each one's end hangs on a damped spring, so it
    // lags behind as the body moves (streams back running, lifts falling), swings out on a spin and flares outward when an
    // attack starts or he lands. stiffness / damping a frame, gravity, max: the most it swings from rest (degrees), flare: how
    // hard it kicks out.
    public class ClothProfile
    {
        public List<string> bones = new List<string>();
        public float stiffness = 0.16f, damping = 0.82f, gravity = 0.35f, max = 75, flare = 22;
    }

    // A fighter's stance in one state (models.json profile "stance": {"*" | state: {"turns": [{"bone", "rot": [x, y, z]}],
    // "reach": [{"limb", "ahead", "up", "side"}], "ease": frames}}): FighterView.UpdateStance.
    public class StanceSpec
    {
        public List<ViewBone> turns = new List<ViewBone>();
        public List<ReachSpec> reach = new List<ReachSpec>();
        public float ease = 6;
    }

    // One spot of a fighter's always-burning fire (models.json profile "bodyFire"): at a bone, lifted `lift` x his height (a
    // head's flames sit over the hair), tongues `size` x his height scattered `spread` x his height, one every `every` ticks.
    public class BodyFireSpot
    {
        public string bone;
        public float size, lift, spread;
        public int every = 2;
    }

    public static class ModelLibrary
    {
        // A profile's stance read from its JSON (null: none). Also used live by the Move Lab after each edit.
        public static void ParseStance(ModelProfile p, object o)
        {
            p.stance.Clear();
            if (!(o is Dictionary<string, object> d)) return;
            foreach (var kv in d)
            {
                var s = new StanceSpec { ease = (float)Json.Num(kv.Value, "ease", 6) };
                foreach (var t in Json.Arr(kv.Value, "turns") ?? new List<object>())
                    s.turns.Add(new ViewBone { bone = Json.Str(t, "bone"), add = true, rot = Json.Arr(t, "rot")?.ConvertAll(x => (double)x).ToArray() });
                foreach (var r in Json.Arr(kv.Value, "reach") ?? new List<object>())
                    s.reach.Add(new ReachSpec { limb = Json.Str(r, "limb") ?? "arm.r", ahead = Json.Num(r, "ahead"), up = Json.Num(r, "up"), side = Json.Num(r, "side") });
                p.stance[kv.Key] = s;
            }
        }

        public static readonly Dictionary<string, ModelProfile> Profiles = new Dictionary<string, ModelProfile>();

        static int GoodSide(CharacterDef def) => Profiles.TryGetValue(def?.modelProfile ?? "", out var p) ? p.goodSide : 0;
        // The way a fighter faces on a menu spot that asks for `facing`.
        public static int ShowFacing(CharacterDef def, int facing) { int g = GoodSide(def); return g != 0 ? g : facing; }
        // ...how much further round to the camera they stand there, degrees...
        public static float ShowMore(CharacterDef def) => GoodSide(def) != 0 ? 18 : 0;
        // ...and a yaw on the results (90 the camera, less: turned right): at least a little toward their good side.
        public static float ShowYaw(CharacterDef def, float yaw) { int g = GoodSide(def); return g != 0 ? 90 - g * Mathf.Max(25, Mathf.Abs(90 - yaw)) : yaw; }
        public static readonly Dictionary<string, RigInfo> Rigs = new Dictionary<string, RigInfo>();
        static readonly Dictionary<string, GlbAsset> cache = new Dictionary<string, GlbAsset>();
        static string root;

        public static void Load(string streamingAssets)
        {
            root = streamingAssets;
            Profiles.Clear();
            Rigs.Clear();
            var j = Json.Parse(File.ReadAllText(Path.Combine(streamingAssets, "data", "models.json")));
            foreach (var kv in Json.Obj(j, "profiles"))
            {
                var p = new ModelProfile { id = kv.Key, file = Json.Str(kv.Value, "file"), rig = Json.Str(kv.Value, "rig"), fit = (float)Json.Num(kv.Value, "fit", 1), posterize = (float)Json.Num(kv.Value, "posterize", 7), fur = (float)Json.Num(kv.Value, "fur", 0), lieTop = (float)Json.Num(kv.Value, "lieTop", 0.25), chest = (float)Json.Num(kv.Value, "chest", 0), maskScale = (float)Json.Num(kv.Value, "maskScale", 1.25),
                    shade = (float)Json.Num(kv.Value, "shade", 1), rimAmt = (float)Json.Num(kv.Value, "rimAmt", 1), tintAmt = (float)Json.Num(kv.Value, "tintAmt", 0.14),
                    look = Json.Str(kv.Value, "look") ?? "cartoon" };
                if (Json.Str(kv.Value, "breakerGlow") is string bg && ColorUtility.TryParseHtmlString(bg, out var bgc)) p.breakerGlow = bgc;
                var att = Json.Arr(kv.Value, "attach");
                if (att != null) foreach (var a in att) p.attach.Add((Json.Str(a, "file"), Json.Str(a, "bone")));
                var mo = Json.Obj(kv.Value, "morphs");
                if (mo != null) foreach (var m in mo) p.morphs[m.Key] = (string)m.Value;
                var mh = Json.Obj(kv.Value, "morphHeights");
                if (mh != null) foreach (var m in mh) p.morphHeights[m.Key] = (float)(double)m.Value;
                var mc = Json.Obj(kv.Value, "morphClips");
                if (mc != null) foreach (var m in mc) p.morphClips[m.Key] = (string)m.Value;
                var mhue = Json.Obj(kv.Value, "morphHue");
                if (mhue != null) foreach (var m in mhue) p.morphHue[m.Key] = (float)(double)m.Value;
                var pst = Json.Obj(kv.Value, "states");
                if (pst != null) foreach (var s in pst) p.states[s.Key] = (string)s.Value;
                var pmv = Json.Obj(kv.Value, "moves");
                if (pmv != null)
                    foreach (var m in pmv)
                    {
                        var arr = (List<object>)m.Value;
                        p.moves[m.Key] = ((string)arr[0], (float)(double)arr[1]);
                    }
                var mo2 = Json.Arr(kv.Value, "maskOffset");
                if (mo2 != null && mo2.Count == 3) p.maskOffset = new Vector3((float)(double)mo2[0], (float)(double)mo2[1], (float)(double)mo2[2]);
                p.runTurnInClip = Json.Bool(kv.Value, "runTurnInClip");
                p.turnInClip = Json.Bool(kv.Value, "turnInClip");
                p.djumpFlip = Json.Bool(kv.Value, "djumpFlip");
                p.fullLanding = Json.Bool(kv.Value, "fullLanding");
                p.crouchPlay = Json.Bool(kv.Value, "crouchPlay");
                var tk = Json.Obj(kv.Value, "crouchTuck");
                if (tk != null)
                    foreach (var t in tk)
                    {
                        var a = (List<object>)t.Value;
                        p.crouchTuck[t.Key] = new Vector3((float)(double)a[0], (float)(double)a[1], (float)(double)a[2]);
                    }
                var kp = Json.Arr(kv.Value, "crouchKeep");
                if (kp != null) foreach (var b in kp) p.crouchKeep.Add((string)b);
                var str = Json.Obj(kv.Value, "strides");
                if (str != null) foreach (var s in str) p.strides[s.Key] = (float)(double)s.Value;
                var bl = Json.Obj(kv.Value, "blends");
                if (bl != null) foreach (var s in bl) p.blends[s.Key] = (float)(double)s.Value;
                p.landSettle = (float)Json.Num(kv.Value, "landSettle", -1);
                p.goodSide = (int)Json.Num(kv.Value, "goodSide", 0);
                var lsh = Json.Arr(kv.Value, "ledgeShift");
                if (lsh != null && lsh.Count == 2) p.ledgeShift = new Vector2((float)(double)lsh[0], (float)(double)lsh[1]);
                var kl = Json.Arr(kv.Value, "keepLunge");
                if (kl != null) foreach (var k in kl) p.keepLunge.Add((string)k);
                var cl = Json.Obj(kv.Value, "cloth");
                if (cl != null)
                {
                    p.cloth = new ClothProfile
                    {
                        stiffness = (float)Json.Num(cl, "stiffness", 0.16), damping = (float)Json.Num(cl, "damping", 0.82), gravity = (float)Json.Num(cl, "gravity", 0.35),
                        max = (float)Json.Num(cl, "max", 75), flare = (float)Json.Num(cl, "flare", 22),
                    };
                    foreach (var b in Json.Arr(cl, "bones") ?? new List<object>()) p.cloth.bones.Add((string)b);
                }
                var sto = Json.Obj(kv.Value, "stow");
                if (sto != null)
                    p.stow = new StowProfile
                    {
                        bone = Json.Str(sto, "bone", "chest"), back = (float)Json.Num(sto, "back", 0.2), up = (float)Json.Num(sto, "up", 0),
                        tilt = (float)Json.Num(sto, "tilt", 30), blend = (float)Json.Num(sto, "blend", 5), holding = Json.Bool(sto, "holding"),
                    };
                p.voidForm = Json.Bool(kv.Value, "voidForm");
                p.shieldStyle = Json.Str(kv.Value, "shieldStyle");
                p.armSpread = (float)Json.Num(kv.Value, "armSpread", 0);
                ParseStance(p, Json.Obj(kv.Value, "stance"));
                foreach (var bf in Json.Arr(kv.Value, "bodyFire") ?? new List<object>())
                    p.bodyFire.Add(new BodyFireSpot { bone = Json.Str(bf, "bone"), size = (float)Json.Num(bf, "size", 0.08), lift = (float)Json.Num(bf, "lift", 0), spread = (float)Json.Num(bf, "spread", 0.04), every = Json.Int(bf, "every", 2) });
                var fl = Json.Obj(kv.Value, "flat");
                if (fl != null)
                {
                    p.flatYaw = (float)Json.Num(fl, "yaw", 50);
                    foreach (var s in Json.Arr(fl, "shoulders") ?? new List<object>()) p.flatShoulders.Add((string)s);
                    foreach (var s in Json.Arr(fl, "side") ?? new List<object>()) p.flatSide.Add((string)s);
                }
                var af = Json.Arr(kv.Value, "aimFists");
                if (af != null) foreach (var a in af) p.aimFists.Add((string)a);
                var tr = Json.Obj(kv.Value, "treads");
                if (tr != null)
                {
                    var xs = Json.Arr(tr, "x");
                    p.treads = new TreadSpec { bone = Json.Str(tr, "bone", "hips"), x0 = (float)(double)xs[0], x1 = (float)(double)xs[1], links = Json.Int(tr, "links", 30) };
                    foreach (var q in Json.Arr(tr, "loop")) { var a = (List<object>)q; p.treads.loop.Add(new Vector2((float)(double)a[0], (float)(double)a[1])); }
                    var sz = Json.Arr(tr, "size");
                    if (sz != null) p.treads.size = new Vector3((float)(double)sz[0], (float)(double)sz[1], (float)(double)sz[2]);
                    if (Json.Str(tr, "color") is string col) p.treads.color = System.Convert.ToInt32(col.TrimStart('#'), 16);
                }
                foreach (var s in Json.Arr(kv.Value, "fists") ?? new List<object>()) p.fists.Add((string)s);
                foreach (var s in Json.Arr(kv.Value, "fistsOpen") ?? new List<object>()) p.fistsOpen.Add((string)s);
                var fc = Json.Obj(kv.Value, "fistCurl");
                if (fc != null) foreach (var c in fc) p.fistCurl[c.Key] = (float)(double)c.Value;
                foreach (var sk in Json.Arr(kv.Value, "skins") ?? new List<object>())
                {
                    var skin = new SkinProfile { name = Json.Str(sk, "name"), file = Json.Str(sk, "file"), call = Json.Str(sk, "call"), parts = Json.Str(sk, "parts"), fit = (float)Json.Num(sk, "fit", 0),
                                              table = Json.Str(sk, "table"), gold = Json.Bool(sk, "gold") };
                    foreach (var c in Json.Obj(sk, "paint") ?? new Dictionary<string, object>()) skin.paint[c.Key] = (string)c.Value;
                    if (Json.Obj(sk, "flow") is Dictionary<string, object> flow)
                    {
                        skin.flow = Json.Arr(flow, "tables").ConvertAll(o => (string)o).ToArray();
                        skin.flowSeconds = Mathf.Max(1, (float)Json.Num(flow, "seconds", 15));
                    }
                    var sw = Json.Arr(sk, "swatch");
                    if (sw != null) skin.swatch = new Color((float)(double)sw[0], (float)(double)sw[1], (float)(double)sw[2], 1);
                    foreach (var c in Json.Obj(sk, "colors") ?? new Dictionary<string, object>())
                    {
                        var a = (List<object>)c.Value;
                        skin.colors[c.Key] = new Color((float)(double)a[0], (float)(double)a[1], (float)(double)a[2], 1);
                    }
                    p.skins.Add(skin);
                }
                p.skinDefault = Json.Str(kv.Value, "skinDefault") ?? "Default";
                if (Json.Obj(kv.Value, "studioParts") is Dictionary<string, object> sp)
                {
                    p.studioParts = new List<(string, string)>();
                    foreach (var e in sp) p.studioParts.Add((e.Key, e.Value as string ?? e.Key));
                }
                foreach (var s in Json.Arr(kv.Value, "skinOnly") ?? new List<object>()) p.skinOnly.Add((string)s);
                foreach (var s in Json.Arr(kv.Value, "seeThrough") ?? new List<object>()) p.seeThrough.Add((string)s);
                p.bulbBone = Json.Str(kv.Value, "bulbBone");
                if (Json.Obj(kv.Value, "dome") is Dictionary<string, object> dm)
                {
                    p.dome = new DomeSpec { bone = Json.Str(dm, "bone"), pad = (float)Json.Num(dm, "pad", 1.06), seat = (float)Json.Num(dm, "seat", 0.12), under = (float)Json.Num(dm, "under", 0) };
                    if (Json.Arr(dm, "color") is List<object> dc && dc.Count == 4)
                        p.dome.color = new Color(System.Convert.ToSingle(dc[0]), System.Convert.ToSingle(dc[1]), System.Convert.ToSingle(dc[2]), System.Convert.ToSingle(dc[3]));
                    if (Json.Num(dm, "rim", 0) > 0) p.dome.rim = (float)Json.Num(dm, "rim", 2.4);
                }
                p.speedTrail = Json.Bool(kv.Value, "speedTrail");
                p.sprite = Json.Str(kv.Value, "sprite");
                p.spritePx = (float)Json.Num(kv.Value, "spritePx", 42);
                foreach (var it in Json.Obj(kv.Value, "items") ?? new Dictionary<string, object>()) p.items[it.Key] = (string)it.Value;
                p.skinDefaultCall = Json.Str(kv.Value, "skinDefaultCall");
                p.skinProfile2 = Json.Str(kv.Value, "skinProfile2");
                var hr = Json.Obj(kv.Value, "hitReact");
                if (hr != null)
                {
                    p.hitReact = new HitReactProfile
                    {
                        amount = (float)Json.Num(hr, "amount", 1), torso = (float)Json.Num(hr, "torso", 1), head = (float)Json.Num(hr, "head", 1),
                        arms = (float)Json.Num(hr, "arms", 1), legs = (float)Json.Num(hr, "legs", 1), body = (float)Json.Num(hr, "body", 1),
                        squash = (float)Json.Num(hr, "squash", 1),
                    };
                    var hb = Json.Obj(hr, "bones");
                    if (hb != null) foreach (var b in hb) p.hitReact.bones[b.Key] = (string)b.Value;
                }
                Profiles[kv.Key] = p;
            }
            foreach (var kv in Json.Obj(j, "rigs"))
            {
                var r = new RigInfo { anims = Json.Str(kv.Value, "anims"), rootBone = Json.Str(kv.Value, "rootBone"), procedural = Json.Bool(kv.Value, "procedural") };
                var st = Json.Obj(kv.Value, "states");
                if (st != null) foreach (var s in st) r.states[s.Key] = (string)s.Value;
                var mv = Json.Obj(kv.Value, "moves");
                if (mv != null)
                    foreach (var m in mv)
                    {
                        var arr = (List<object>)m.Value;
                        r.moves[m.Key] = ((string)arr[0], (float)(double)arr[1]);
                    }
                var hold = Json.Obj(kv.Value, "hold");
                if (hold != null) foreach (var h in hold) r.hold[h.Key] = (float)(double)h.Value;
                var limbs = Json.Obj(kv.Value, "limbs");
                if (limbs != null) foreach (var l in limbs) r.limbs[l.Key] = (string)l.Value;
                Rigs[kv.Key] = r;
            }
        }

        // Paths in models.json are web paths ("assets/models/x.glb").
        static string Resolve(string webPath) => Path.Combine(root, "models", webPath.Replace("assets/models/", ""));
        public static string FilePath(string webPath) => webPath == null ? null : Resolve(webPath); // (ClipLibrary reads clip names off the files)

        // Character `id`'s model read ahead, off the main thread, if it isn't in memory yet (GlbLoader.Prepare).
        public static void Ahead(string id)
        {
            if (!Sim.GameData.Characters.TryGetValue(id, out var def) || !Profiles.TryGetValue(def.modelProfile ?? "", out var p) || p.file == null) return;
            if (!cache.ContainsKey(p.file) && File.Exists(Resolve(p.file))) GlbLoader.Prepare(Resolve(p.file));
        }

        // The models character `id` is made of, for reading ahead (GameLoop.Loading.cs): itself, its clips' model, what it wears.
        public static void Files(string id, List<(string, bool, System.Action)> into)
        {
            if (!Sim.GameData.Characters.TryGetValue(id ?? "", out var def) || !Profiles.TryGetValue(def.modelProfile ?? "", out var p)) return;
            File_(p.file, into);
            if (p.rig != null && Rigs.TryGetValue(p.rig, out var rig)) File_(rig.anims, into);
            foreach (var (file, _) in p.attach) File_(file, into);
            foreach (var m in p.morphs.Values) File_(m, into);
        }

        // ...and the props its moves put in its hands (FighterView.AddMoveProps).
        public static void Props(string id, List<(string, bool, System.Action)> into)
        {
            if (!Sim.GameData.Characters.TryGetValue(id ?? "", out var def)) return;
            void Prop(string name) { if (!string.IsNullOrEmpty(name)) File_("assets/models/props/" + name + ".glb", into); }
            foreach (var mv in def.moves.Values)
            {
                Prop(mv.prop);
                Prop(mv.prop2);
                Prop(mv.swapIfItem);
                if (mv.propChoice != null) foreach (var pc in mv.propChoice) Prop(pc);
            }
            if (def.gauntlets != null) { Prop("gauntlet_worn_r"); Prop("gauntlet_worn_l"); }
            if (def.boots != null) { Prop("boot_worn_r"); Prop("boot_worn_l"); }
            if (def.ward != null) Prop("dar_projector");
        }

        public static void File_(string webPath, List<(string, bool, System.Action)> into)
        {
            if (webPath != null && !cache.ContainsKey(webPath)) into.Add((Resolve(webPath), false, () => Get(webPath)));
        }

        public static GlbAsset Get(string webPath)
        {
            if (webPath == null) return null;
            if (cache.TryGetValue(webPath, out var a)) return a;
            try
            {
                a = GlbLoader.Load(Resolve(webPath), (tex, color) => Mats.Model(color, tex));
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[BrawlCircuit] Model failed to load: " + webPath + " - " + e.Message);
                a = null;
            }
            cache[webPath] = a;
            return a;
        }
    }
}
