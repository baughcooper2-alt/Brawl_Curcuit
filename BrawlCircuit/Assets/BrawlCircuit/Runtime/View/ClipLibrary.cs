// =============================================================================
// ClipLibrary.cs - every animation in the game, for the Move Lab's animation library (GameUI.MoveLab.cs, docs/MOVE_LAB.md):
// the clips in each fighter's model and in the shared libraries (transition_anims, victory_anims, kaykit_anims). Every
// fighter is on the same skeleton, so any of them can play on any fighter: FighterView.ClipOf takes "<source>::<clip>"
// ("naruto::Naruto_Flip_Heel", "lib:transition::Brawl_Turn") and fits it to the body (FitShared: rotations as they are, the
// hips' travel rescaled). The names are read off the files' headers (no model is loaded until a clip is played), once.
// =============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public static class ClipLibrary
    {
        public class Entry
        {
            public string name;                 // the clip's name
            public List<string> sources = new List<string>(); // where it is: profile ids ("naruto"), "lib:<name>" for the libraries
            public int kind;                    // Kinds index
        }

        // What a clip is, by its name: for the library's filter buttons.
        public static readonly string[] Kinds = { "ALL", "STANDING", "WALK / RUN", "JUMP / FALL", "ATTACKS", "GETTING HIT", "OTHER" };
        static readonly string[][] KindWords =
        {
            null,
            new[] { "idle", "stand", "wait", "breath", "guard_idle" },
            new[] { "walk", "run", "dash", "sprint", "jog", "skid", "turn", "strafe" },
            new[] { "jump", "fall", "air", "land", "djump", "hop", "glide", "float", "hover", "ledge" },
            new[] { "jab", "punch", "kick", "atk", "attack", "smash", "tilt", "slash", "strike", "swing", "stomp", "uppercut", "throw", "grab",
                    "nair", "fair", "bair", "uair", "dair", "special", "combo", "chop", "stab", "shoot", "fire", "cast", "slam", "hook", "spin" },
            new[] { "hit", "damage", "hurt", "launch", "tumble", "knock", "stagger", "dizzy", "lie", "getup", "get_up", "death", "die", "captured" },
        };

        static List<Entry> all;
        static readonly string[] Libs = { "transition", "victory", "kaykit" };

        public static List<Entry> All
        {
            get
            {
                if (all == null) Build();
                return all;
            }
        }

        // The model a source id names (a fighter's profile, or "lib:<name>" for assets/models/<name>_anims.glb).
        public static GlbAsset Source(string src)
        {
            string file = FileOf(src);
            return file != null ? ModelLibrary.Get(file) : null;
        }

        static string FileOf(string src)
        {
            if (src == null) return null;
            if (src.StartsWith("lib:")) return "assets/models/" + src.Substring(4) + "_anims.glb";
            return ModelLibrary.Profiles.TryGetValue(src, out var p) ? p.file : null;
        }

        // A friendly name for a source: the fighter's name, or "shared library".
        public static string SourceName(string src)
        {
            if (src == null) return "";
            if (src.StartsWith("lib:")) return src.Substring(4) + " library";
            if (src == "custom") return "my animations"; // (the Move Lab studio's own: Sim/Data/CustomAnims.cs)
            if (GameData.Characters.TryGetValue(src, out var c)) return c.name;
            return src;
        }

        static void Build()
        {
            all = new List<Entry>();
            var byName = new Dictionary<string, Entry>();
            var seenFiles = new HashSet<string>();
            var sources = new List<string>();
            // fighters in roster order first (their own names first), then any other model on our skeleton, then the libraries
            foreach (var id in GameData.CharacterOrder) if (ModelLibrary.Profiles.ContainsKey(id)) sources.Add(id);
            foreach (var kv in ModelLibrary.Profiles) if (!sources.Contains(kv.Key) && (kv.Value.rig == "sasquatch" || kv.Value.rig == "kaykit")) sources.Add(kv.Key);
            foreach (var l in Libs) sources.Add("lib:" + l);
            foreach (var src in sources)
            {
                string file = FileOf(src);
                if (file == null || !seenFiles.Add(file)) continue;
                if (!src.StartsWith("lib:") && ModelLibrary.Profiles.TryGetValue(src, out var p) && p.rig != "sasquatch" && p.rig != "kaykit") continue;
                foreach (var name in ClipNamesIn(ModelLibrary.FilePath(file)))
                {
                    if (!byName.TryGetValue(name, out var e))
                    {
                        e = byName[name] = new Entry { name = name, kind = KindOf(name) };
                        all.Add(e);
                    }
                    e.sources.Add(src);
                }
            }
            all.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));
        }

        static int KindOf(string name)
        {
            string n = name.ToLowerInvariant();
            for (int k = 1; k < KindWords.Length; k++)
                foreach (var w in KindWords[k])
                    if (n.Contains(w)) return k;
            return Kinds.Length - 1;
        }

        // The clip names in a .glb, from its JSON chunk alone.
        static List<string> ClipNamesIn(string path)
        {
            var names = new List<string>();
            try
            {
                using (var f = File.OpenRead(path))
                {
                    var head = new byte[20];
                    if (f.Read(head, 0, 20) < 20) return names;
                    int len = BitConverter.ToInt32(head, 12);
                    var js = new byte[len];
                    int got = 0;
                    while (got < len) { int r = f.Read(js, got, len - got); if (r <= 0) break; got += r; }
                    var g = Json.Parse(Encoding.UTF8.GetString(js, 0, got));
                    foreach (var a in Json.Arr(g, "animations") ?? new List<object>())
                        if (Json.Str(a, "name") is string n) names.Add(n);
                }
            }
            catch (Exception e) { Debug.LogWarning("[BrawlCircuit] ClipLibrary couldn't read " + path + ": " + e.Message); }
            return names;
        }

        // What to store for a clip played by this fighter: its plain name if his own model has it, else "<source>::<name>".
        public static string RefFor(Entry e, string profile)
        {
            if (e.sources.Contains(profile)) return e.name;
            return e.sources[0] + "::" + e.name;
        }

        // A stored clip ref back to its name and source ("" for the fighter's own).
        public static (string name, string source) Split(string clipRef)
        {
            if (clipRef == null) return (null, "");
            int i = clipRef.IndexOf("::", StringComparison.Ordinal);
            return i > 0 ? (clipRef.Substring(i + 2), clipRef.Substring(0, i)) : (clipRef, "");
        }
    }
}
