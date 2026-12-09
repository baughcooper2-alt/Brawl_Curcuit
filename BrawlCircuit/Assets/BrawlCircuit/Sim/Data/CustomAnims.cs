// =============================================================================
// CustomAnims.cs - animations made in the Move Lab's STUDIO (GameUI.MoveStudio.cs, docs/MOVE_LAB.md): a preset clip with a
// fighter's hands / feet / body dragged somewhere else over chosen frames, kept as data in
// StreamingAssets/data/custom_anims/<fighter>.json:
//   { "anims": { "<name>": { "base": <clip ref>, "baseFrom": 0..1, "baseTo": 0..1, "frames": N, "type": "punch",
//       "keys": { "arm.r": [ { "f": 6, "at": [ahead, up, side] } ], ... },      (body heights; side: toward the camera)
//       (parts: arm.r / .l, leg.r / .l the hands and feet; elbow.r / .l, knee.r / .l; torso (bends from the spine); lower
//        (the hips tilting, the torso kept); chest (the upper body bending from the chest); head (tilted / turned);
//        body (the whole body moved))
//       "hits": [ { "f": 12, "part": "fist.r", "len": 3, "r": 7 } ], "dmg": 8, "angle": 45, "power": 1,
//       "grip": { "hand.r": [ { "f": 4, "v": 1 } ] } } } }   (hands open 0 / shut 1: "hand.r" / "hand.l" for finger bones,
//                                                        "hands" for a model's fists shape; held from key to key)
//   * Frame i of N plays the base clip at baseFrom + (baseTo - baseFrom) * i / (N - 1) of its length; each part's offset
//     eases (smoothstep) from key to key, from nothing on the first frame and back to nothing on the last unless a key is
//     put there (so a move starts and ends in the clip's own pose).
//   * A move plays one as the clip "custom::<fighter>/<name>" (models.json profile "moves"), baked onto the fighter's own
//     skeleton by the view (Runtime/View/CustomClips.cs): its parts moved by two-bone IK, frame by frame.
//   * SaveToMove puts one into a move: the clip and its impact point (the first hit's frame), optionally the move's length
//     and its hit zones (or a throw's release) from the hit points.
// No Unity in here (SimTests checks it: MoveChecks.CustomAnimsWork).
// =============================================================================
using System;
using System.Collections.Generic;
using System.IO;

namespace BrawlCircuit.Sim
{
    public class CustomKey
    {
        public int f;
        public double ahead, up, side; // body heights
    }

    // A hand open or shut on a frame (0 open .. 1 shut).
    public class CustomGrip
    {
        public int f;
        public double v;
    }

    public class CustomHit
    {
        public int f, len = 3;
        public string part = "fist.r";
        public double r = 7;
    }

    public class CustomAnim
    {
        public string name, baseClip, type = "punch";
        public int frames = 30;
        public double baseFrom, baseTo = 1, dmg = 8, angle = 45, power = 1;
        public Dictionary<string, List<CustomKey>> keys = new Dictionary<string, List<CustomKey>>();
        public List<CustomHit> hits = new List<CustomHit>();
        // hands open / shut: "hand.r" / "hand.l" (a model with finger bones: each hand, any amount) or "hands" (a model with a
        // fists shape: both at once, open or shut); no keys: the hands do what they always do
        public Dictionary<string, List<CustomGrip>> grip = new Dictionary<string, List<CustomGrip>>();
        public static readonly string[] GripParts = { "hand.r", "hand.l", "hands" };

        public static readonly string[] Parts = { "arm.r", "arm.l", "leg.r", "leg.l", "elbow.r", "elbow.l", "knee.r", "knee.l", "torso", "chest", "head", "lower", "body" };

        public CustomAnim Copy()
        {
            var c = (CustomAnim)MemberwiseClone();
            c.keys = new Dictionary<string, List<CustomKey>>();
            foreach (var kv in keys)
            {
                var l = new List<CustomKey>();
                foreach (var k in kv.Value) l.Add(new CustomKey { f = k.f, ahead = k.ahead, up = k.up, side = k.side });
                c.keys[kv.Key] = l;
            }
            c.grip = new Dictionary<string, List<CustomGrip>>();
            foreach (var kv in grip)
            {
                var l = new List<CustomGrip>();
                foreach (var g in kv.Value) l.Add(new CustomGrip { f = g.f, v = g.v });
                c.grip[kv.Key] = l;
            }
            c.hits = new List<CustomHit>();
            foreach (var h in hits) c.hits.Add(new CustomHit { f = h.f, len = h.len, part = h.part, r = h.r });
            return c;
        }

        // The base clip's share (0..1 of its length) frame i plays.
        public double BaseAt(double i) => frames <= 1 ? baseFrom : baseFrom + (baseTo - baseFrom) * Math.Max(0, Math.Min(1, i / (frames - 1)));

        public List<CustomKey> KeysOf(string part)
        {
            if (!keys.TryGetValue(part, out var l)) keys[part] = l = new List<CustomKey>();
            return l;
        }

        public CustomKey KeyAt(string part, int f) => keys.TryGetValue(part, out var l) ? l.Find(k => k.f == f) : null;

        // Sets (adds or moves) a part's key on frame f.
        public CustomKey SetKey(string part, int f, double ahead, double up, double side)
        {
            var l = KeysOf(part);
            var k = l.Find(x => x.f == f);
            if (k == null) { k = new CustomKey { f = f }; l.Add(k); l.Sort((a, b) => a.f.CompareTo(b.f)); }
            k.ahead = ahead;
            k.up = up;
            k.side = side;
            return k;
        }

        public void RemoveKey(string part, int f)
        {
            if (keys.TryGetValue(part, out var l)) l.RemoveAll(k => k.f == f);
        }

        // A part's offset on frame t (fractional): smoothstep from key to key, zero at the ends unless keyed there.
        public void Offset(string part, double t, out double ahead, out double up, out double side)
        {
            ahead = up = side = 0;
            if (!keys.TryGetValue(part, out var l) || l.Count == 0) return;
            int last = Math.Max(1, frames - 1);
            CustomKey a = null, b = null;
            foreach (var k in l)
            {
                if (k.f <= t && (a == null || k.f >= a.f)) a = k;
                if (k.f >= t && (b == null || k.f < b.f)) b = k;
            }
            a = a ?? new CustomKey { f = 0 };
            b = b ?? new CustomKey { f = last };
            if (a.f > last) a = new CustomKey { f = last }; // (a key past a shortened end)
            if (b.f == a.f) { ahead = a.ahead; up = a.up; side = a.side; return; }
            double u = Math.Max(0, Math.Min(1, (t - a.f) / (b.f - a.f)));
            u = u * u * (3 - 2 * u);
            ahead = a.ahead + (b.ahead - a.ahead) * u;
            up = a.up + (b.up - a.up) * u;
            side = a.side + (b.side - a.side) * u;
        }

        // --- hands open / shut ---------------------------------------------------------------------------------------------
        public bool HasGrip(string part) => grip.TryGetValue(part, out var l) && l.Count > 0;

        public CustomGrip GripAt(string part, int f) => grip.TryGetValue(part, out var l) ? l.Find(g => g.f == f) : null;

        public void SetGrip(string part, int f, double v)
        {
            if (!grip.TryGetValue(part, out var l)) grip[part] = l = new List<CustomGrip>();
            var g = l.Find(x => x.f == f);
            if (g == null) { g = new CustomGrip { f = f }; l.Add(g); l.Sort((a, b) => a.f.CompareTo(b.f)); }
            g.v = Math.Max(0, Math.Min(1, v));
        }

        public void RemoveGrip(string part, int f)
        {
            if (grip.TryGetValue(part, out var l)) l.RemoveAll(g => g.f == f);
        }

        // How shut a hand is on frame t (0 open .. 1 shut): held from key to key (eased between), the first key's before it and
        // the last's after it; null with no keys (the hand left as it is).
        public double? Grip(string part, double t)
        {
            if (!grip.TryGetValue(part, out var l) || l.Count == 0) return null;
            CustomGrip a = null, b = null;
            foreach (var g in l)
            {
                if (g.f <= t && (a == null || g.f >= a.f)) a = g;
                if (g.f >= t && (b == null || g.f < b.f)) b = g;
            }
            if (a == null) return b.v;
            if (b == null || b.f == a.f) return a.v;
            double u = Math.Max(0, Math.Min(1, (t - a.f) / (b.f - a.f)));
            u = u * u * (3 - 2 * u);
            return a.v + (b.v - a.v) * u;
        }

        // The frame the strike lands on (the first hit point's; else 40% of the way in).
        public int ImpactFrame()
        {
            int f = -1;
            foreach (var h in hits) if (f < 0 || h.f < f) f = h.f;
            return f >= 0 ? Math.Min(f, Math.Max(0, frames - 1)) : (int)Math.Round((frames - 1) * 0.4);
        }

        public double Impact() => frames <= 1 ? 0 : Math.Round((double)ImpactFrame() / (frames - 1), 4);

        // --- JSON ---------------------------------------------------------------------------------------------------------
        public static CustomAnim From(string name, object raw)
        {
            var o = raw as Dictionary<string, object>;
            if (o == null) return null;
            var a = new CustomAnim
            {
                name = name,
                baseClip = o.TryGetValue("base", out var b) ? b as string : null,
                type = o.TryGetValue("type", out var ty) && ty is string ts ? ts : "punch",
                frames = (int)D(o, "frames", 30),
                baseFrom = D(o, "baseFrom", 0),
                baseTo = D(o, "baseTo", 1),
                dmg = D(o, "dmg", 8),
                angle = D(o, "angle", 45),
                power = D(o, "power", 1),
            };
            a.frames = Math.Max(2, a.frames);
            if (o.TryGetValue("keys", out var ks) && ks is Dictionary<string, object> kd)
                foreach (var kv in kd)
                {
                    var l = new List<CustomKey>();
                    if (kv.Value is List<object> kl)
                        foreach (var ko in kl)
                            if (ko is Dictionary<string, object> k)
                            {
                                var at = k.TryGetValue("at", out var av) ? av as List<object> : null;
                                l.Add(new CustomKey
                                {
                                    f = (int)D(k, "f", 0),
                                    ahead = at != null && at.Count > 0 && at[0] is double x ? x : 0,
                                    up = at != null && at.Count > 1 && at[1] is double y ? y : 0,
                                    side = at != null && at.Count > 2 && at[2] is double z ? z : 0,
                                });
                            }
                    l.Sort((p, q) => p.f.CompareTo(q.f));
                    a.keys[kv.Key] = l;
                }
            if (o.TryGetValue("grip", out var gs) && gs is Dictionary<string, object> gd)
                foreach (var kv in gd)
                {
                    var l = new List<CustomGrip>();
                    if (kv.Value is List<object> gl)
                        foreach (var go in gl)
                            if (go is Dictionary<string, object> g) l.Add(new CustomGrip { f = (int)D(g, "f", 0), v = Math.Max(0, Math.Min(1, D(g, "v", 0))) });
                    l.Sort((p, q) => p.f.CompareTo(q.f));
                    a.grip[kv.Key] = l;
                }
            if (o.TryGetValue("hits", out var hs) && hs is List<object> hl)
                foreach (var ho in hl)
                    if (ho is Dictionary<string, object> h)
                        a.hits.Add(new CustomHit
                        {
                            f = (int)D(h, "f", 0),
                            len = Math.Max(1, (int)D(h, "len", 3)),
                            part = h.TryGetValue("part", out var p) && p is string ps ? ps : "fist.r",
                            r = D(h, "r", 7),
                        });
            return a;
        }

        static double D(Dictionary<string, object> o, string k, double d) => o.TryGetValue(k, out var v) && v is double dv ? dv : d;

        static double R(double v) => Math.Round(v, 4);

        public Dictionary<string, object> ToJson()
        {
            var o = new Dictionary<string, object>
            {
                ["base"] = baseClip,
                ["baseFrom"] = R(baseFrom),
                ["baseTo"] = R(baseTo),
                ["frames"] = (double)frames,
                ["type"] = type,
                ["dmg"] = R(dmg),
                ["angle"] = R(angle),
                ["power"] = R(power),
            };
            var kd = new Dictionary<string, object>();
            foreach (var kv in keys)
            {
                if (kv.Value.Count == 0) continue;
                var l = new List<object>();
                foreach (var k in kv.Value)
                    l.Add(new Dictionary<string, object> { ["f"] = (double)k.f, ["at"] = new List<object> { R(k.ahead), R(k.up), R(k.side) } });
                kd[kv.Key] = l;
            }
            o["keys"] = kd;
            var gd = new Dictionary<string, object>();
            foreach (var kv in grip)
            {
                if (kv.Value.Count == 0) continue;
                var l = new List<object>();
                foreach (var g in kv.Value) l.Add(new Dictionary<string, object> { ["f"] = (double)g.f, ["v"] = R(g.v) });
                gd[kv.Key] = l;
            }
            if (gd.Count > 0) o["grip"] = gd;
            var hl = new List<object>();
            foreach (var h in hits)
                hl.Add(new Dictionary<string, object> { ["f"] = (double)h.f, ["part"] = h.part, ["len"] = (double)h.len, ["r"] = R(h.r) });
            o["hits"] = hl;
            return o;
        }
    }

    // What a kind of move hits like, as a starting point (the studio's MOVE TYPE buttons).
    public class MoveType
    {
        public string id, name, part, tip;
        public double dmg, angle, bkb, kbg, r;
        public int len;
    }

    public static class CustomAnims
    {
        public static readonly MoveType[] Types =
        {
            new MoveType { id = "punch", name = "PUNCH", part = "fist.r", dmg = 7, angle = 45, bkb = 30, kbg = 90, r = 6, len = 3, tip = "A quick hit with a fist." },
            new MoveType { id = "kick", name = "KICK", part = "foot.r", dmg = 9, angle = 45, bkb = 40, kbg = 95, r = 7, len = 4, tip = "A hit with a foot: a bit stronger and slower than a punch." },
            new MoveType { id = "weapon", name = "WEAPON SWING", part = "fist.r", dmg = 11, angle = 40, bkb = 45, kbg = 100, r = 9, len = 4, tip = "A swing with something held (sword, hammer, staff): reaches further." },
            new MoveType { id = "body", name = "BODY / HEADBUTT", part = "body", dmg = 10, angle = 60, bkb = 50, kbg = 90, r = 10, len = 4, tip = "A hit with the head or the whole body." },
            new MoveType { id = "throw", name = "THROW", part = "fist.r", dmg = 9, angle = 45, bkb = 60, kbg = 80, r = 6, len = 1, tip = "Throwing someone you've grabbed: the hit point is where they're let go." },
            new MoveType { id = "special", name = "SPECIAL", part = "fist.r", dmg = 12, angle = 50, bkb = 50, kbg = 100, r = 10, len = 5, tip = "A big special move." },
        };

        public static MoveType Type(string id) => Array.Find(Types, t => t.id == id) ?? Types[0];

        // The parts a hit point can be on (studio names): the bone that's there is the view's (CustomClips.PartBone).
        public static readonly (string id, string name)[] HitParts =
        {
            ("fist.r", "RIGHT FIST"), ("fist.l", "LEFT FIST"), ("foot.r", "RIGHT FOOT"), ("foot.l", "LEFT FOOT"),
            ("knee.r", "RIGHT KNEE"), ("knee.l", "LEFT KNEE"), ("elbow.r", "RIGHT ELBOW"), ("elbow.l", "LEFT ELBOW"),
            ("head", "HEAD"), ("body", "BODY"),
        };

        public static string PartName(string id)
        {
            foreach (var p in HitParts) if (p.id == id) return p.name;
            return id;
        }

        public static string Ref(string fighter, string name) => "custom::" + fighter + "/" + name;

        // "custom::<fighter>/<name>" -> (fighter, name); false for any other clip.
        public static bool IsRef(string clipRef, out string fighter, out string name)
        {
            fighter = name = null;
            if (clipRef == null || !clipRef.StartsWith("custom::")) return false;
            var rest = clipRef.Substring(8);
            int s = rest.IndexOf('/');
            if (s <= 0) return false;
            fighter = rest.Substring(0, s);
            name = rest.Substring(s + 1);
            return name.Length > 0;
        }

        // A name safe as a key (letters, digits, _), not empty.
        public static string CleanName(string s)
        {
            var b = new System.Text.StringBuilder();
            foreach (char c in s ?? "")
                if (char.IsLetterOrDigit(c)) b.Append(char.ToLowerInvariant(c));
                else if ((c == ' ' || c == '_' || c == '-') && b.Length > 0 && b[b.Length - 1] != '_') b.Append('_');
            var n = b.ToString().Trim('_');
            return n.Length == 0 ? "my_move" : n;
        }

        // --- the files ------------------------------------------------------------------------------------------------------
        static readonly Dictionary<string, Dictionary<string, CustomAnim>> cache = new Dictionary<string, Dictionary<string, CustomAnim>>();

        public static string PathOf(string dataDir, string fighter) => Path.Combine(dataDir, "custom_anims", fighter + ".json");

        // A fighter's animations (read once; the studio's edits live here until saved).
        public static Dictionary<string, CustomAnim> Of(string dataDir, string fighter)
        {
            string key = (dataDir ?? "") + "|" + fighter;
            if (cache.TryGetValue(key, out var d)) return d;
            d = new Dictionary<string, CustomAnim>();
            try
            {
                string p = dataDir != null ? PathOf(dataDir, fighter) : null;
                if (p != null && File.Exists(p) && Json.Parse(File.ReadAllText(p)) is Dictionary<string, object> root
                    && root.TryGetValue("anims", out var an) && an is Dictionary<string, object> anims)
                    foreach (var kv in anims)
                        if (CustomAnim.From(kv.Key, kv.Value) is CustomAnim a) d[kv.Key] = a;
            }
            catch (Exception) { }
            cache[key] = d;
            return d;
        }

        public static CustomAnim Get(string dataDir, string fighter, string name) => Of(dataDir, fighter).TryGetValue(name ?? "", out var a) ? a : null;

        public static void Put(string dataDir, string fighter, CustomAnim a) => Of(dataDir, fighter)[a.name] = a;

        public static void Remove(string dataDir, string fighter, string name) => Of(dataDir, fighter).Remove(name);

        public static void Forget() => cache.Clear();

        public static string Text(Dictionary<string, CustomAnim> anims)
        {
            var names = new List<string>(anims.Keys);
            names.Sort(StringComparer.Ordinal);
            var o = new Dictionary<string, object>();
            foreach (var n in names) o[n] = anims[n].ToJson();
            return JsonText.Write(new Dictionary<string, object> { ["anims"] = o }, "", null) + "\n";
        }

        public static void Save(string dataDir, string fighter)
        {
            string p = PathOf(dataDir, fighter);
            Directory.CreateDirectory(Path.GetDirectoryName(p));
            File.WriteAllText(p, Text(Of(dataDir, fighter)));
        }

        // --- into a move ----------------------------------------------------------------------------------------------------
        // Puts animation a into the fighter's move: its clip (its own anim key, "custom_<name>", so moves sharing the old
        // one keep theirs) and impact point; with matchLength the move lasts as long as the animation and strikes on its
        // first hit's frame; with useHits its hit zones become the hit points (hitPos[i]: hit i's place, game units ahead /
        // up from the feet facing right), or a throw's release. Returns what it did, in words.
        public static string SaveToMove(MoveLabDoc doc, string move, CustomAnim a, IList<(double x, double y)> hitPos, bool matchLength, bool useHits)
        {
            if (doc == null || a == null || !doc.HasMove(move)) return "Pick a move first.";
            string key = "custom_" + a.name;
            int impactF = a.ImpactFrame();
            doc.Set(move, key, "anim");
            doc.SetClip(key, Ref(doc.fighter, a.name), a.Impact());
            var said = new List<string> { "animation" };
            if (matchLength)
            {
                doc.Set(move, (double)a.frames, "total");
                doc.Set(move, (double)impactF, "animAt");
                said.Add("length " + a.frames + " frames");
            }
            var t = Type(a.type);
            bool isThrow = doc.Get(move, "throw") is Dictionary<string, object> || (doc.Get(move, "kind") as string) == "throw";
            if (useHits && a.hits.Count > 0 && hitPos != null && hitPos.Count >= a.hits.Count)
            {
                if (isThrow)
                {
                    doc.Set(move, (double)a.hits[0].f, "throw", "frame");
                    doc.Set(move, R1(hitPos[0].x), "throw", "releaseX");
                    doc.Set(move, R1(hitPos[0].y), "throw", "releaseY");
                    doc.Set(move, R1(a.dmg), "throw", "dmg");
                    doc.Set(move, R1(a.angle), "throw", "angle");
                    doc.Set(move, R1(t.bkb), "throw", "bkb");
                    doc.Set(move, R1(t.kbg * a.power), "throw", "kbg");
                    said.Add("throw release");
                }
                else
                {
                    var boxes = new List<object>();
                    for (int i = 0; i < a.hits.Count; i++)
                    {
                        var h = a.hits[i];
                        boxes.Add(new Dictionary<string, object>
                        {
                            ["id"] = (double)i, ["start"] = (double)h.f, ["end"] = (double)(h.f + Math.Max(1, h.len) - 1),
                            ["x"] = R1(hitPos[i].x), ["y"] = R1(hitPos[i].y), ["r"] = R1(h.r),
                            ["dmg"] = R1(a.dmg), ["angle"] = R1(a.angle), ["bkb"] = R1(t.bkb), ["kbg"] = R1(t.kbg * a.power),
                            ["fkb"] = 0.0, ["hitlag"] = 1.0, ["sdi"] = 1.0, ["shieldDmg"] = 0.0, ["group"] = 0.0, ["rehit"] = 0.0, ["type"] = "hit",
                        });
                    }
                    doc.Set(move, boxes, "hitboxes");
                    said.Add(a.hits.Count + (a.hits.Count == 1 ? " hit zone" : " hit zones"));
                }
            }
            return "Put into " + move + ": " + string.Join(", ", said) + ".";
        }

        static double R1(double v) => Math.Round(v, 1);
    }
}
