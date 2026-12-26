// =============================================================================
// VictoryData.cs - every fighter's victory sequence, as data (StreamingAssets/data/victories.json), played by VictorySequence.
//
// One entry per fighter (by character id), optionally with "variants" (Iron Man's armour, the M&M's survivors: Sim/Engine/
// Victory.cs picks one), each a full sequence. Times are seconds on the results screen's clock: 0-0.5 the wipe from the match,
// 0.5-1.5 the entrance, 1.5-4.5 the celebration, 4.5-6.0 the camera settling on the final pose ("end"), then the hold, looping
// until the players move on. Lengths and positions are in the fighter's heights (so one sequence suits any size); yaw is the
// body's turn in degrees (90: facing the camera, 0: facing screen right, 180: screen left, where the defeated are).
//
//   title        the sequence's name ("Too Easy"), under the "<NAME> WINS!" call
//   accent       the colour bloom behind the winner (the select screen's background, VictoryBackdrop)
//   light        the rim light on the winner's body
//   winsAt       the beat "<NAME> WINS!" (and the announcer) lands on: the strongest beat of the celebration
//   end          the final pose is reached (6.0); skipping jumps here
//   enterUntil   the entrance is over and they're on their spot (a teammate in a team battle starts from here)
//   actors       [0] the winner; more: {"char": an id (Naruto's clones, Beast Boy's gorilla) or "mate" (the M&M partner; in a
//                Circuit Breaker's cutscene "victim", the one it caught: BreakerScene.cs),
//                "on": [from, to]} (to -1: to the end)
//   clips        {t, actor, clip | state, loop, speed, from, fade}: what each actor plays from t (until the next of theirs).
//                "state": one of their own (walk / run / dash / idle...); walk, run and dash keep step with the path (by
//                distance, their measured stride: no sliding feet); "once": played through one time and held (a hit reaction). "clip": a clip by name (their own, or the shared victory
//                library, assets/models/victory_anims.glb, copied onto their bones). fade: the cross-fade into it (frames).
//   path         {t, actor, x, y, z, yaw, ease}: where each actor is; each value eased from key to key (ease: "smooth" (the
//                default), "linear", "in", "out")
//   camera       {t, dist, x, y, pitch, yaw, u}: the shot (dist: x the distance that fits them full length; x, y: the point
//                looked at; pitch: down, degrees; yaw: orbit; u: where they stand across the screen, 0-1). Held still with
//                Reduced Motion on (the last key's shot).
//   props        {id | shape, color, size, actor, scale, pop, phases: [{t, bone, pos, rot} | {t, floor: [x, y, z], rot, dur,
//                fall, arc, scale} | {t, hide}]}: a model from assets/models/props (or a shape: cube, cylinder, sphere, quad, and the
//                lights "spot" (a cone of light) and "glow" (a soft disc), in their colour, alpha the strength) held on a bone ("model":
//                the model's own root, under the feet) or set in the scene, moving between its phases (dur: getting there; fall:
//                dropped; arc: tossed, this high; scale: growing / shrinking to it)
//   events       {t, actor, ...}: one-shots as the clock passes them, skipped by a skip: "fx" (an effect: VictoryFx kinds), "sfx"
//                (a sound, sounds/<id>.wav), "shake" (only for heavy impacts; none with Reduced Motion), "banner" (a UI graphic:
//                Master Chief's OBJECTIVE COMPLETE). And states, which hold from t until changed (a skip lands on the latest):
//                "morph" (Beast Boy's mouse; "morphClip" the animal's own clip from then,
//                "morphScale" its size: his Final Smash), "endo" (Iron Man: +n more armour off), "rim" (the rim light's colour), "fists" (their hands shut: fingers curled, or
//                the model's fists; false: open again), "hands" (floating hands out: the crewmate's), "hatOut"
//                (a hat on its own bone off: Perry's fedora before it goes on)
//   hideHeld     their always-held item (Cartman's wand) put away; dim [from, to]: the screen dark, lit again by `to`;
//   mainOff      [[from, to]...]: the winner out of sight (Beast Boy while his gorilla celebrates)
//   path sx, sy  squash and stretch (Cuphead's rubber-hose bounces): the body scaled across / up
//   path tilt, bank  the body pitched forward about its feet (90: flat, head first: flying) / rolled about the way it faces
//   emitters     {from, to, fx, rate, actor, at | bone, ...}: an effect kept going (snow, drifting dust, an eye's glow)
//   status       for the checklist (docs/VICTORY_SCREENS.md): "done" / "substitute" / "placeholder" per part, and notes
// =============================================================================
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public class VictoryDef
    {
        public string id, title;
        public Color accent = new Color(0.2f, 0.75f, 1f), light = new Color(0.35f, 0.8f, 1f);
        public float winsAt = 3f, end = 6f, enterUntil = 1.5f;
        public bool grain;    // a film-grain pass over them (Cuphead)
        public bool hideHeld; // their always-held item (Cartman's wand) put away for the victory
        public float dim0 = -1, dim1 = -1;                                   // the screen dimmed (Freddy's dark stage), then lit
        public List<(float from, float to)> mainOff = new List<(float, float)>(); // the winner out of sight (Beast Boy as the gorilla)
        public List<VicActor> actors = new List<VicActor>();
        public List<VicClip> clips = new List<VicClip>();
        public List<VicKey> path = new List<VicKey>(), camera = new List<VicKey>();
        public List<VicProp> props = new List<VicProp>();
        public List<VicEvent> events = new List<VicEvent>();
        public List<VicEmitter> emitters = new List<VicEmitter>();
        public Dictionary<string, VictoryDef> variants = new Dictionary<string, VictoryDef>();
        public Dictionary<string, string> status = new Dictionary<string, string>();
    }

    public class VicActor { public string ch; public float on0 = 0, on1 = -1; }

    public class VicClip
    {
        public float t, speed = 1, from, fade = 8;
        public int actor;
        public string clip, state;
        public bool loop, once; // once: a state played through one time and held (a hit reaction), not round and round
    }

    // A path or camera key: any of its values may be missing (NaN), each eased between the keys that have it.
    public class VicKey
    {
        public float t;
        public int actor;
        public string ease = "smooth";
        public Dictionary<string, float> v = new Dictionary<string, float>();
    }

    public class VicPhase
    {
        public float t, dur, arc = -1;
        public string bone;
        public Vector3? floor;
        public Vector3 pos, rot;
        public bool hide, fall;
        public float spin, scale = 1; // (scale: grown / shrunk to this over dur: Buzz's wings folding away)
    }

    public class VicProp
    {
        public string id, shape;
        public Color color = Color.white;
        public Vector3 size = Vector3.one * 0.1f;
        public int actor;
        public float scale = 1, pop;
        public List<VicPhase> phases = new List<VicPhase>();
    }

    public class VicEvent
    {
        public float hit;          // a blow landing on them, 0..1 how hard: everything stops for a moment, they shake and cry out, the match's own hit mark; `dir`: which way it sends them (degrees)
        public float dir;
        public float t, vol = 0.8f, pitch = 1, size = 1, dur = 0.3f, amount;
        public int actor, count;
        public string fx, sfx, banner, morph, bone;
        public int endo;
        public bool shake, hasMorph, hasEndo, hasRim, hasHat, hatOut, hasFists, fists, hasHands, hands;
        public string morphClip;   // with a "morph": the clip the animal plays (by its own time from this event), and its size
        public float morphScale = 1;
        public Vector3 at;
        public Color color = Color.white, rim;
    }

    public class VicEmitter
    {
        public float from, to = -1, rate = 4, size = 1;
        public int actor;
        public string fx, bone;
        public Vector3 at;
        public Color color = Color.white;
    }

    public static class VictoryData
    {
        static Dictionary<string, VictoryDef> all;

        public static Dictionary<string, VictoryDef> All
        {
            get
            {
                if (all == null) Load();
                return all;
            }
        }

        // This fighter's sequence, in the variant the match called for (Victory.Variant) if they have one; null if they have
        // none (the old up-taunt celebration then).
        public static VictoryDef For(string charId, string variant)
        {
            if (charId == null || !All.TryGetValue(charId, out var d)) return null;
            if (variant != null && d.variants.TryGetValue(variant, out var v)) return v;
            return d;
        }

        public static void Load()
        {
            all = new Dictionary<string, VictoryDef>();
            string path = Path.Combine(Application.streamingAssetsPath, "data", "victories.json");
            if (!File.Exists(path)) return;
            var root = Json.Parse(File.ReadAllText(path));
            var fighters = Json.Obj(root, "fighters");
            if (fighters == null) return;
            foreach (var kv in fighters) all[kv.Key] = Parse(kv.Key, kv.Value, null);
        }

        // A sequence in the same form from somewhere else (a Circuit Breaker's cutscene, data/breakers.json: BreakerScene.cs).
        public static VictoryDef ParseSequence(string id, object o) => Parse(id, o, null);

        static VictoryDef Parse(string id, object o, VictoryDef parent)
        {
            var d = new VictoryDef { id = id };
            if (parent != null) { d.title = parent.title; d.accent = parent.accent; d.light = parent.light; }
            d.title = Json.Str(o, "title", d.title);
            d.accent = Col(Json.Str(o, "accent"), d.accent);
            d.light = Col(Json.Str(o, "light"), d.light);
            d.winsAt = (float)Json.Num(o, "winsAt", 3);
            d.end = (float)Json.Num(o, "end", 6);
            d.enterUntil = (float)Json.Num(o, "enterUntil", 1.5);
            d.grain = Json.Bool(o, "grain");
            d.hideHeld = Json.Bool(o, "hideHeld");
            var dim = Json.Arr(o, "dim");
            if (dim != null) { d.dim0 = (float)Num(dim, 0, -1); d.dim1 = (float)Num(dim, 1, -1); }
            foreach (var w in Json.Arr(o, "mainOff") ?? new List<object>())
                if (w is List<object> wl) d.mainOff.Add(((float)Num(wl, 0, 0), (float)Num(wl, 1, 0)));
            d.actors.Add(new VicActor());
            foreach (var a in Json.Arr(o, "actors") ?? new List<object>())
                d.actors.Add(new VicActor
                {
                    ch = Json.Str(a, "char"),
                    on0 = (float)Num(Json.Arr(a, "on"), 0, 0),
                    on1 = (float)Num(Json.Arr(a, "on"), 1, -1),
                });
            foreach (var c in Json.Arr(o, "clips") ?? new List<object>())
                d.clips.Add(new VicClip
                {
                    t = (float)Json.Num(c, "t"), actor = Json.Int(c, "actor"), clip = Json.Str(c, "clip"), state = Json.Str(c, "state"),
                    loop = Json.Bool(c, "loop"), once = Json.Bool(c, "once"), speed = (float)Json.Num(c, "speed", 1), from = (float)Json.Num(c, "from"),
                    fade = (float)Json.Num(c, "fade", 8),
                });
            d.path = Keys(Json.Arr(o, "path"));
            d.camera = Keys(Json.Arr(o, "camera"));
            foreach (var p in Json.Arr(o, "props") ?? new List<object>())
            {
                var vp = new VicProp
                {
                    id = Json.Str(p, "id"), shape = Json.Str(p, "shape"), color = Col(Json.Str(p, "color"), Color.white),
                    size = Vec(Json.Arr(p, "size"), Vector3.one * 0.1f), actor = Json.Int(p, "actor"),
                    scale = (float)Json.Num(p, "scale", 1), pop = (float)Json.Num(p, "pop"),
                };
                foreach (var ph in Json.Arr(p, "phases") ?? new List<object>())
                    vp.phases.Add(new VicPhase
                    {
                        t = (float)Json.Num(ph, "t"), dur = (float)Json.Num(ph, "dur"), arc = (float)Json.Num(ph, "arc", -1),
                        bone = Json.Str(ph, "bone"), floor = Json.Has(ph, "floor") ? Vec(Json.Arr(ph, "floor"), Vector3.zero) : (Vector3?)null,
                        pos = Vec(Json.Arr(ph, "pos"), Vector3.zero), rot = Vec(Json.Arr(ph, "rot"), Vector3.zero),
                        hide = Json.Bool(ph, "hide"), fall = Json.Bool(ph, "fall"), spin = (float)Json.Num(ph, "spin"),
                        scale = (float)Json.Num(ph, "scale", 1),
                    });
                vp.phases.Sort((a, b) => a.t.CompareTo(b.t));
                d.props.Add(vp);
            }
            foreach (var e in Json.Arr(o, "events") ?? new List<object>())
                d.events.Add(new VicEvent
                {
                    t = (float)Json.Num(e, "t"), hit = (float)Json.Num(e, "hit"), dir = (float)Json.Num(e, "dir"), actor = Json.Int(e, "actor"), fx = Json.Str(e, "fx"), sfx = Json.Str(e, "sfx"),
                    banner = Json.Str(e, "banner"), bone = Json.Str(e, "bone"), vol = (float)Json.Num(e, "vol", 0.8),
                    pitch = (float)Json.Num(e, "pitch", 1), size = (float)Json.Num(e, "size", 1), dur = (float)Json.Num(e, "dur", 0.3),
                    amount = (float)Json.Num(e, "shake"), shake = Json.Has(e, "shake"), count = Json.Int(e, "count"),
                    at = Vec(Json.Arr(e, "at"), Vector3.zero), color = Col(Json.Str(e, "color"), Color.white),
                    hasMorph = Json.Has(e, "morph"), morph = Json.Str(e, "morph"),
                    morphClip = Json.Str(e, "morphClip"), morphScale = (float)Json.Num(e, "morphScale", 1),
                    hasEndo = Json.Has(e, "endo"), endo = Json.Int(e, "endo"),
                    hasRim = Json.Has(e, "rim"), rim = Col(Json.Str(e, "rim"), Color.white),
                    hasHat = Json.Has(e, "hatOut"), hatOut = Json.Bool(e, "hatOut"),
                    hasFists = Json.Has(e, "fists"), fists = Json.Bool(e, "fists"),
                    hasHands = Json.Has(e, "hands"), hands = Json.Bool(e, "hands"),
                });
            d.events.Sort((a, b) => a.t.CompareTo(b.t));
            foreach (var e in Json.Arr(o, "emitters") ?? new List<object>())
                d.emitters.Add(new VicEmitter
                {
                    from = (float)Json.Num(e, "from"), to = (float)Json.Num(e, "to", -1), rate = (float)Json.Num(e, "rate", 4),
                    size = (float)Json.Num(e, "size", 1), actor = Json.Int(e, "actor"), fx = Json.Str(e, "fx"), bone = Json.Str(e, "bone"),
                    at = Vec(Json.Arr(e, "at"), Vector3.zero), color = Col(Json.Str(e, "color"), Color.white),
                });
            var st = Json.Obj(o, "status");
            if (st != null) foreach (var kv in st) d.status[kv.Key] = kv.Value as string;
            var vars = Json.Obj(o, "variants");
            if (vars != null) foreach (var kv in vars) d.variants[kv.Key] = Parse(id, kv.Value, d);
            return d;
        }

        static List<VicKey> Keys(List<object> arr)
        {
            var l = new List<VicKey>();
            if (arr == null) return l;
            foreach (var k in arr)
            {
                var key = new VicKey { t = (float)Json.Num(k, "t"), actor = Json.Int(k, "actor"), ease = Json.Str(k, "ease", "smooth") };
                if (k is Dictionary<string, object> m)
                    foreach (var kv in m)
                        if (kv.Key != "t" && kv.Key != "actor" && kv.Key != "ease" && kv.Value is double dv) key.v[kv.Key] = (float)dv;
                l.Add(key);
            }
            l.Sort((a, b) => a.t.CompareTo(b.t));
            return l;
        }

        static double Num(List<object> a, int i, double fallback) => a != null && i < a.Count && a[i] is double d ? d : fallback;

        static Vector3 Vec(List<object> a, Vector3 fallback) =>
            a == null ? fallback : new Vector3((float)Num(a, 0, 0), (float)Num(a, 1, 0), (float)Num(a, 2, 0));

        public static Color Col(string hex, Color fallback)
        {
            if (string.IsNullOrEmpty(hex)) return fallback;
            return ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#" + hex, out var c) ? c : fallback;
        }

        // A value of the keys at time t: eased from the last key at or before t that has it to the next one that does.
        public static float Eval(List<VicKey> keys, string name, float t, float fallback, int actor = -1)
        {
            VicKey a = null, b = null;
            foreach (var k in keys)
            {
                if ((actor >= 0 && k.actor != actor) || !k.v.ContainsKey(name)) continue;
                if (k.t <= t) a = k;
                else { b = k; break; }
            }
            if (a == null && b == null) return fallback;
            if (a == null) return b.v[name];
            if (b == null) return a.v[name];
            float u = Mathf.Clamp01((t - a.t) / Mathf.Max(0.0001f, b.t - a.t));
            switch (b.ease)
            {
                case "linear": break;
                case "in": u = u * u; break;
                case "out": u = 1 - (1 - u) * (1 - u); break;
                default: u = Mathf.SmoothStep(0, 1, u); break;
            }
            return Mathf.Lerp(a.v[name], b.v[name], u);
        }
    }
}
