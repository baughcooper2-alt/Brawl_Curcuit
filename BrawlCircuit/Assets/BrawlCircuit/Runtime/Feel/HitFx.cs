// =============================================================================
// HitFx.cs - what each attack looks and sounds like when it lands, and how hard
// it is. Shared by the impact sounds (CombatAudio), the hit sparks (EffectsView)
// and the hit reactions (HitReactor), so all three agree on every hit.
//
//  * Profiles (StreamingAssets/data/hitfx.json): per character, optional
//    defaults for all their attacks ("attack"), their body ("body": "metal"
//    clanks when hit) and per-move / per-projectile entries ("moves": keys are
//    move ids, "proj:<id>" for projectiles, a trailing * matches a prefix).
//    An entry can set a sound layer (the attack's own flavour on top of the
//    universal impact), its swing sound, hit spark style, a forced impact
//    tier, volume / pitch, and critical hits. "preset" names an effect preset
//    (AttackEffectProfile, VfxPresets): its style, sounds and colours fill in
//    whatever the entry itself doesn't set, and the effects read its other
//    numbers (sizes, counts, shake...) when they draw.
//  * Nothing is required: every field falls back to what the game data
//    suggests (a "beam" projectile sounds like a laser, a sword swings like a
//    blade, a fire move bursts into flame, a metal body clanks), then to the
//    universal sounds. So a new fighter needs no entry at all.
//  * Classify(): the attack's kind (jab / tilt / smash / aerial / special /
//    projectile / throw / pummel), its power 0..1 (damage, knockback and
//    charge), its tier and flags (launched, meteor, critical, lethal).
//
// Plain C# (no UnityEngine): it only reads sim events and data.
// =============================================================================
using System;
using System.Collections.Generic;
using BrawlCircuit.Sim;

namespace BrawlCircuit.Feel
{
    // One attack's sound and look. Null / NaN fields aren't set (they fall through to the next source).
    public class HitFxEntry
    {
        public string layer;         // a sound category layered on its impacts ("mat_spin", "mat_laser"...: sounds/combat/<category>_<n>.wav); "none": no layer
        public double layerVolume = double.NaN;
        public string layer2;        // a second one (a jetpack strike: mechanical + propulsion)
        public double layer2Volume = double.NaN;
        public string swing;         // its swing / whoosh category ("swing_blade"...), "none" for no swing sound
        public string charge;        // played when it starts charging ("charge"), "none" for none
        public string spark;         // hit spark style (EffectsView.HitSpark): default energy fire ice electric slash wind water rock metal magic poison
        public string impact;        // force the base impact: "tap" "smack" "whack" "kraack" "meteor" "crit"
        public string trail;         // its swing trail's colour ("#rrggbb"; FighterView: else by its element / what strikes)
        public string glint;         // the glints round what it charges ("#rrggbb"; FighterView: else its trail's colour)
        public string trailStyle;    // its swing trail's look (SwingTrail.Styles: standard edge heavy blunt twotone electric wind flame beam, plain)
        public string trailRim;      // that look's second colour ("#rrggbb": a two-tone edge, a heavy blade's hot inside, a flame's tips)
        public double trailScale = double.NaN; // its swing trail this many times as wide, and a little longer (FighterView)
        public double trailSlim = double.NaN; // its fist / foot trail is never wider than this share of its own length (Cairn: a short, slow blow is a dash, not a blob)
        public bool? trailOwn;       // its trail's streaks and inner arc in the trail's own two colours, not white (Scourge's deep yellow)
        public bool? trailLimb;      // its trail follows the fist / foot even with a prop on it (Donny's boxing gloves)
        public bool? trailBoth;      // a second trail on the other arm (or leg): a blow struck with both (Donny's down air)
        public bool? trailArms;      // its trail is on the arms, never the legs, however near a foot is (Freddy's down smash slam)
        public string trailPart;     // its trail follows a part of its own instead of a fist or foot: "rig" (Koko's metal arms), "tail", "foxtails" (Kurenai), "wing" or "bill" (Maverick), "needle", "muzzle" or "hose" (Morana)
        public double volume = double.NaN, pitch = double.NaN; // multipliers on its impact sounds
        public bool? crit;           // every hit of it is a critical hit
        public List<int> critHitboxes; // ...or only hits from these hitbox ids (a sweetspot)
        public string preset;        // its effect preset (AttackEffectProfile's name, VfxPresets)
        public bool? noFire;         // never fire: no fire spark, flame trail or fire sound, and an explosion doesn't leave them burning (Master Chief's)

        // This entry with any field it doesn't set taken from `under`.
        public HitFxEntry Over(HitFxEntry under)
        {
            if (under == null) return this;
            return new HitFxEntry
            {
                // a layer named here plays at this entry's volume (1 unless it says), not at the volume of the one it replaces
                layer = layer ?? under.layer,
                layerVolume = !double.IsNaN(layerVolume) || layer != null ? layerVolume : under.layerVolume,
                layer2 = layer2 ?? under.layer2,
                layer2Volume = !double.IsNaN(layer2Volume) || layer2 != null ? layer2Volume : under.layer2Volume,
                swing = swing ?? under.swing,
                charge = charge ?? under.charge,
                spark = spark ?? under.spark,
                impact = impact ?? under.impact,
                trail = trail ?? under.trail,
                glint = glint ?? under.glint,
                trailStyle = trailStyle ?? under.trailStyle,
                trailRim = trailRim ?? under.trailRim,
                trailScale = double.IsNaN(trailScale) ? under.trailScale : trailScale,
                trailSlim = double.IsNaN(trailSlim) ? under.trailSlim : trailSlim,
                trailOwn = trailOwn ?? under.trailOwn,
                trailLimb = trailLimb ?? under.trailLimb,
                trailBoth = trailBoth ?? under.trailBoth,
                trailArms = trailArms ?? under.trailArms,
                trailPart = trailPart ?? under.trailPart,
                volume = double.IsNaN(volume) ? under.volume : volume,
                pitch = double.IsNaN(pitch) ? under.pitch : pitch,
                crit = crit ?? under.crit,
                critHitboxes = critHitboxes ?? under.critHitboxes,
                preset = preset ?? under.preset,
                noFire = noFire ?? under.noFire,
            };
        }

        public double Volume => double.IsNaN(volume) ? 1 : volume;
        public double Pitch => double.IsNaN(pitch) ? 1 : pitch;
        public double LayerVolume => double.IsNaN(layerVolume) ? 1 : layerVolume;
        public double Layer2Volume => double.IsNaN(layer2Volume) ? 1 : layer2Volume;
        public double TrailSlim => double.IsNaN(trailSlim) ? 0 : trailSlim;
        public double TrailScale => double.IsNaN(trailScale) ? 1 : trailScale;
        public string Layer => layer == "none" ? null : layer;
        public string Layer2 => layer2 == "none" ? null : layer2;

        static HitFxEntry From(object o)
        {
            if (!(o is Dictionary<string, object>)) return null;
            var e = new HitFxEntry
            {
                layer = Json.Str(o, "layer"),
                layer2 = Json.Str(o, "layer2"),
                swing = Json.Str(o, "swing"),
                charge = Json.Str(o, "charge"),
                spark = Json.Str(o, "spark"),
                impact = Json.Str(o, "impact"),
                trail = Json.Str(o, "trail"),
                glint = Json.Str(o, "glint"),
                trailStyle = Json.Str(o, "trailStyle"),
                trailRim = Json.Str(o, "trailRim"),
                preset = Json.Str(o, "preset"),
            };
            var d = (Dictionary<string, object>)o;
            if (d.ContainsKey("layerVolume")) e.layerVolume = Json.Num(o, "layerVolume", 1);
            if (d.ContainsKey("layer2Volume")) e.layer2Volume = Json.Num(o, "layer2Volume", 1);
            if (d.ContainsKey("volume")) e.volume = Json.Num(o, "volume", 1);
            if (d.ContainsKey("pitch")) e.pitch = Json.Num(o, "pitch", 1);
            if (d.ContainsKey("crit")) e.crit = Json.Bool(o, "crit");
            if (d.ContainsKey("trailScale")) e.trailScale = Json.Num(o, "trailScale", 1);
            if (d.ContainsKey("trailSlim")) e.trailSlim = Json.Num(o, "trailSlim", 0);
            if (d.ContainsKey("trailOwn")) e.trailOwn = Json.Bool(o, "trailOwn");
            if (d.ContainsKey("trailLimb")) e.trailLimb = Json.Bool(o, "trailLimb");
            if (d.ContainsKey("trailBoth")) e.trailBoth = Json.Bool(o, "trailBoth");
            if (d.ContainsKey("trailArms")) e.trailArms = Json.Bool(o, "trailArms");
            if (d.ContainsKey("trailPart")) e.trailPart = Json.Str(o, "trailPart");
            if (d.ContainsKey("noFire")) e.noFire = Json.Bool(o, "noFire");
            var ch = Json.Arr(o, "critHitboxes");
            if (ch != null)
            {
                e.critHitboxes = new List<int>();
                foreach (var v in ch) e.critHitboxes.Add((int)(double)v);
            }
            return e;
        }

        internal static HitFxEntry Parse(object o) => From(o);
    }

    public class HitFxProfile
    {
        public HitFxEntry attack;    // all their attacks
        public string body;          // what they're made of, for hits they take ("metal")
        public readonly Dictionary<string, HitFxEntry> moves = new Dictionary<string, HitFxEntry>();
        public readonly List<(string prefix, HitFxEntry entry)> wild = new List<(string, HitFxEntry)>();
    }

    public enum AttackKind { Jab, Tilt, Smash, Aerial, Special, Projectile, Throw, Pummel, Other }

    // A landed hit, measured: what kind of attack, how hard, and what it does to them.
    public struct AttackInfo
    {
        public AttackKind kind;
        public double power;      // 0 (a tap) .. 1 (as hard as hits get): damage, knockback and charge together
        public double charge;     // a charged move's charge (0..1)
        public int tier;          // 0 tap, 1 smack, 2 whack, 3 kraack
        public bool launched;     // knocked into tumble (kb at or over the tumble threshold)
        public bool meteor;       // sent down at an airborne target
        public bool crit;         // a critical hit (a sweetspot, a full-charge finisher, or a launch that will KO)
        public bool lethal;       // the launch looks like it carries them past the blast zone
        public bool final;        // ...and that KO would end the match (SimWorld.KoWouldEndMatch): the finishing blow
        public bool comboEnd;     // the last hit of a jab combo (a jab that leads on to nothing, or a rapid jab's finisher)
        public bool multi;        // one of a rapid run of hits (a hitbox that hits again and again, a rapid jab's loop): its marks are quick
        public bool explosive;    // an explosion's hit (a blast, a rocket or grenade that bursts into one, a mine, a move that goes off with a bang)
        public HitFxEntry fx;     // its look and sound (resolved profile)
    }

    // A landed hit (hit, armor, shieldHit, barrierHit events), measured once per tick (CombatFeel).
    public struct HitRecord
    {
        public SimEvent e;
        public AttackInfo info;
        public int victims; // how many this attack hit in the same tick (CombatAudio plays one impact for all of them)
    }

    public static class HitFx
    {
        // One impact per attack per tick: hits by the same attacker with the same move (every hitbox, every victim it
        // touched) become one record, its strongest hit, counting the victims; the strongest attacks first, at most max.
        public static void GroupImpacts(List<HitRecord> hits, int max, List<HitRecord> into)
        {
            into.Clear();
            foreach (var h in hits)
            {
                if (h.e.type != "hit" && h.e.type != "armor") continue;
                int same = into.FindIndex(g => g.e.attacker == h.e.attacker && g.e.move == h.e.move && g.e.projectile == h.e.projectile);
                if (same < 0) { into.Add(h); continue; }
                var g = into[same];
                int n = g.victims + 1;
                if (h.info.power > g.info.power) g = h; // the strongest of its hits speaks for it
                g.victims = n;
                into[same] = g;
            }
            into.Sort((a, b) => b.info.power.CompareTo(a.info.power));
            if (into.Count > max) into.RemoveRange(max, into.Count - max);
        }

        public static readonly Dictionary<string, HitFxProfile> Profiles = new Dictionary<string, HitFxProfile>();
        static readonly Dictionary<string, HitFxEntry> cache = new Dictionary<string, HitFxEntry>();
        // The effect presets' hitfx parts (AttackEffectProfile.ToEntry), by name (VfxPresets sets them).
        static Dictionary<string, HitFxEntry> presets = new Dictionary<string, HitFxEntry>();

        public static void SetPresets(Dictionary<string, HitFxEntry> byName)
        {
            presets = byName ?? new Dictionary<string, HitFxEntry>();
            cache.Clear();
            forcedCache.Clear();
        }

        // Trying a preset on one character's attacks (the VFX arena): every attack of theirs takes it, over its own look and
        // sound, until it's set back to null.
        static string forcedChar, forcedPreset;
        static readonly Dictionary<string, HitFxEntry> forcedCache = new Dictionary<string, HitFxEntry>();

        public static void ForcePreset(string charId, string preset)
        {
            if (charId == forcedChar && preset == forcedPreset) return;
            forcedChar = string.IsNullOrEmpty(preset) ? null : charId;
            forcedPreset = string.IsNullOrEmpty(preset) ? null : preset;
            forcedCache.Clear();
        }

        // The preset hitfx.json gives a character's move (move null: their "attack"), null if none.
        public static string PresetOf(string charId, string move)
        {
            if (charId == null || !Profiles.TryGetValue(charId, out var p)) return null;
            if (move == null) return p.attack?.preset;
            return p.moves.TryGetValue(move, out var e) ? e.preset : null;
        }

        // Every preset hitfx.json names: (who names it, the preset).
        public static IEnumerable<(string who, string preset)> PresetRefs()
        {
            foreach (var kv in Profiles)
            {
                if (kv.Value.attack?.preset != null) yield return (kv.Key + " attack", kv.Value.attack.preset);
                foreach (var m in kv.Value.moves) if (m.Value.preset != null) yield return (kv.Key + " " + m.Key, m.Value.preset);
                foreach (var (prefix, e) in kv.Value.wild) if (e.preset != null) yield return (kv.Key + " " + prefix + "*", e.preset);
            }
        }

        // An entry with the preset it names filled in under it (what it sets itself wins).
        public static HitFxEntry WithPreset(HitFxEntry e) => e?.preset != null && presets.TryGetValue(e.preset, out var p) ? e.Over(p) : e;
        public static readonly HitFxEntry Empty = new HitFxEntry();

        // hitfx.json (see the file's "_about"). Missing or broken: everything uses the automatic defaults.
        public static void Load(string json)
        {
            Profiles.Clear();
            cache.Clear();
            forcedCache.Clear();
            if (string.IsNullOrEmpty(json)) return;
            var root = Json.Obj(Json.Parse(json), "characters");
            if (root == null) return;
            foreach (var kv in root)
            {
                var p = new HitFxProfile { attack = HitFxEntry.Parse(Json.Obj(kv.Value, "attack")), body = Json.Str(kv.Value, "body") };
                var moves = Json.Obj(kv.Value, "moves");
                if (moves != null)
                    foreach (var m in moves)
                    {
                        var e = HitFxEntry.Parse(m.Value);
                        if (e == null) continue;
                        if (m.Key.EndsWith("*")) p.wild.Add((m.Key.Substring(0, m.Key.Length - 1), e));
                        else p.moves[m.Key] = e;
                    }
                p.wild.Sort((a, b) => b.prefix.Length.CompareTo(a.prefix.Length)); // the most specific prefix first
                Profiles[kv.Key] = p;
            }
        }

        // A move id as its character's data names it: "@walle:fsmash" -> ("walle", "fsmash").
        public static void Split(string charId, string move, out string owner, out string id)
        {
            owner = charId;
            id = move;
            if (move != null && move.Length > 1 && move[0] == '@')
            {
                int c = move.IndexOf(':');
                if (c > 1)
                {
                    owner = move.Substring(1, c - 1);
                    id = move.Substring(c + 1);
                }
            }
        }

        // The look and sound of `move` ("fsmash", "@perry:sspecial", "proj:laser") done by `charId`'s data.
        public static HitFxEntry Resolve(string charId, string move)
        {
            if (charId == null) return Empty;
            Split(charId, move, out var owner, out var id);
            string key = owner + "|" + id;
            if (forcedChar != null && owner == forcedChar && presets.TryGetValue(forcedPreset, out var tried))
            {
                if (forcedCache.TryGetValue(key, out var fr)) return fr;
                fr = tried.Over(Resolved(owner, id, key));
                fr.preset = forcedPreset;
                return forcedCache[key] = fr;
            }
            return Resolved(owner, id, key);
        }

        // A move's look and sound as hitfx.json and the data give it (never a preset being tried on it: ForcePreset).
        public static HitFxEntry ResolveOwn(string charId, string move)
        {
            if (charId == null) return Empty;
            Split(charId, move, out var owner, out var id);
            return Resolved(owner, id, owner + "|" + id);
        }

        static HitFxEntry Resolved(string owner, string id, string key)
        {
            if (cache.TryGetValue(key, out var hit)) return hit;
            Profiles.TryGetValue(owner, out var prof);
            HitFxEntry explicitMove = null;
            if (prof != null && id != null)
            {
                if (!prof.moves.TryGetValue(id, out explicitMove))
                    foreach (var (prefix, e) in prof.wild)
                        if (id.StartsWith(prefix, StringComparison.Ordinal)) { explicitMove = e; break; }
            }
            GameData.Characters.TryGetValue(owner, out var def);
            // explicit move (then its preset) > what the move's data suggests > the character's own defaults (then their
            // preset) > what the character suggests
            var r = WithPreset(explicitMove ?? Empty).Over(AutoMove(def, id)).Over(WithPreset(prof?.attack)).Over(AutoCharacter(def, id));
            if (r.noFire == true) // (what the data suggested was fire: a plain hit instead)
            {
                r = r.Over(new HitFxEntry()); // (its own copy: never change an entry it may have handed back as it is)
                if (r.spark == "fire") r.spark = null;
                if (r.layer == "mat_fire" || r.layer == "mat_jet") r.layer = null;
                if (r.layer2 == "mat_fire" || r.layer2 == "mat_jet") r.layer2 = null;
                if (r.trailStyle == "flame") r.trailStyle = null;
            }
            cache[key] = r;
            return r;
        }

        // What they're made of (hits they take): the profile's "body", else metal for a metal body in the data.
        public static string Body(string charId)
        {
            if (charId == null) return null;
            if (Profiles.TryGetValue(charId, out var p) && p.body != null) return p.body == "none" ? null : p.body;
            return GameData.Characters.TryGetValue(charId, out var def) && def.metal ? "metal" : null;
        }

        // --- Automatic defaults ----------------------------------------------------------------------------
        // Words that say what an attack is made of, matched against the words of its ids, anim, prop and effects
        // ("shotFreeze" -> shot, freeze): a word starting with the key ("freez": freeze, freezing), a long key (5+
        // letters) anywhere in a word ("mallet" in "cpmallet"), "=key": exactly that word, "air+blast": two in a row.
        static readonly (string layer, string spark, string[] words)[] Elements =
        {
            ("mat_fire", "fire", new[] { "fire", "flame", "burn", "blaze", "lava", "magma", "explo", "=blast", "=boom", "=bomb", "grenade" }),
            ("mat_ice", "ice", new[] { "ice", "frost", "freez", "snow", "icicle", "frozen", "chill", "bong", "bottle", "glass", "=mug" }),
            ("mat_laser", "energy", new[] { "laser", "beam", "blaster", "plasma", "raygun" }),
            ("mat_electric", "electric", new[] { "electric", "shock", "zap", "lightning", "thunder", "volt" }),
            ("mat_water", "water", new[] { "water", "splash", "bubble", "geyser", "aqua", "spray" }),
            ("mat_jet", "fire", new[] { "jet", "rocket", "thrust" }), // (before rock: "rocket" starts with "rock")
            ("mat_rock", "rock", new[] { "rock", "stone", "earth", "boulder", "quake" }),
            ("mat_wind", "wind", new[] { "gust", "tornado", "wind", "whirlwind", "airball", "air+blast", "air+puff", "air+ball", "air+push", "air+pull" }),
            ("mat_blade", "slash", new[] { "sword", "blade", "slash", "katana", "knife", "kunai", "cleave", "saber", "sabre" }),
            ("mat_magic", "magic", new[] { "magic", "spell", "wand", "curse", "hex" }),
            ("mat_goo", "poison", new[] { "goo", "slime", "acid", "vial", "flask", "poison" }),
            ("mat_spin", "energy", new[] { "rasengan", "vortex" }),
            ("mat_metal", "metal", new[] { "shovel", "pickaxe", "=pot", "=pan", "saucepan", "wrench", "hammer", "anvil", "mower", "gauntlet", "chain", "jackhammer" }),
            ("mat_wood", "rock", new[] { "club", "staff", "board", "mallet", "stick", "plank", "wooden", "=bat" }),
        };

        // "aangSideKick_2" -> aang, side, kick
        public static List<string> Words(string text)
        {
            var words = new List<string>();
            if (string.IsNullOrEmpty(text)) return words;
            var cur = new System.Text.StringBuilder();
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                bool split = !char.IsLetter(c) || (char.IsUpper(c) && i > 0 && char.IsLower(text[i - 1]));
                if (split && cur.Length > 0) { words.Add(cur.ToString()); cur.Clear(); }
                if (char.IsLetter(c)) cur.Append(char.ToLowerInvariant(c));
            }
            if (cur.Length > 0) words.Add(cur.ToString());
            return words;
        }

        static (string layer, string spark) Element(string text)
        {
            var words = Words(text);
            if (words.Count == 0) return (null, null);
            for (int pass = 0; pass < 2; pass++) // two-word keys first ("air+blast" is wind, though "blast" alone is fire)
            foreach (var (layer, spark, keys) in Elements)
                foreach (var k in keys)
                {
                    int plus = k.IndexOf('+');
                    if ((pass == 0) != (plus >= 0)) continue;
                    for (int i = 0; i < words.Count; i++)
                    {
                        string wd = words[i];
                        bool hit = plus >= 0 ? wd == k.Substring(0, plus) && i + 1 < words.Count && words[i + 1].StartsWith(k.Substring(plus + 1), StringComparison.Ordinal)
                            : k[0] == '=' ? wd == k.Substring(1)
                            : wd.StartsWith(k, StringComparison.Ordinal) || (k.Length >= 5 && wd.Contains(k));
                        if (hit) return (layer, spark);
                    }
                }
            return (null, null);
        }

        static HitFxEntry AutoMove(CharacterDef def, string id)
        {
            if (def == null || id == null) return null;
            var e = new HitFxEntry();
            if (id.StartsWith("proj:"))
            {
                def.projectiles.TryGetValue(id.Substring(5), out var pd);
                var (layer, spark) = pd?.visual == "beam" ? ("mat_laser", "energy") : Element(id.Substring(5)); // a beam is a laser whatever it's called
                if (layer == null && pd != null) (layer, spark) = Element(pd.visual);
                e.layer = layer;
                e.spark = spark;
                if (layer != null) e.layerVolume = 0.9;
                return e;
            }
            var m = def.Move(id);
            if (m == null) return null;
            var found = Element(id);
            if (found.layer == null) found = Element(m.anim);
            if (found.layer == null) found = Element(m.prop);
            if (found.layer == null && m.propChoice != null && m.propChoice.Count > 0) found = Element(m.propChoice[0]);
            if (found.layer == null) // a move that throws out an element (Aang's fire kick), by what it shows
                foreach (var ev in m.events)
                    if ((ev.t == "fx" || ev.t == "proj") && (found = Element(ev.id)).layer != null) break;
            e.layer = found.layer;
            e.spark = found.spark;
            if (found.layer != null) e.layerVolume = 0.75;
            if (found.layer == "mat_blade") e.swing = "swing_blade";
            else if (found.layer == "mat_spin" || ((found.layer == "mat_laser" || found.layer == "mat_electric" || found.layer == "mat_magic") && m.kind == "special"))
                e.swing = "swing_energy";
            return e;
        }

        static HitFxEntry AutoCharacter(CharacterDef def, string id)
        {
            if (def == null) return null;
            bool melee = id == null || !id.StartsWith("proj:");
            return def.metal && melee ? new HitFxEntry { layer = "mat_metal", layerVolume = 0.55, spark = "metal" } : null;
        }

        // --- Classification -------------------------------------------------------------------------------
        public static AttackKind KindOf(SimEvent e, MoveDef m, string id)
        {
            if (e.pummel) return AttackKind.Pummel;
            if (e.projectile) return AttackKind.Projectile;
            if (e.throwing) return AttackKind.Throw;
            if (m == null) return AttackKind.Other;
            switch (m.kind)
            {
                case "air": return AttackKind.Aerial;
                case "special": return AttackKind.Special;
                case "throw": return AttackKind.Throw;
                case "pummel": return AttackKind.Pummel;
                case "ground":
                    if (id.StartsWith("jab", StringComparison.Ordinal)) return AttackKind.Jab;
                    if (id.IndexOf("smash", StringComparison.OrdinalIgnoreCase) >= 0 || m.HasCharge) return AttackKind.Smash;
                    return AttackKind.Tilt;
            }
            return AttackKind.Other;
        }

        // Knockback / damage at which an attack counts as full power (CombatFeel's settings set them).
        public static double KnockbackFull = 170, DamageFull = 20;

        public static double Power(double dmg, double kb, double charge)
        {
            double kbN = Math.Max(0, Math.Min(1, (kb - 15) / (KnockbackFull - 15)));
            double dmgN = Math.Max(0, Math.Min(1, (dmg - 1.5) / (DamageFull - 1.5)));
            return Math.Max(0, Math.Min(1, 0.55 * kbN + 0.45 * dmgN + 0.12 * charge));
        }

        // Tier boundaries on power (tap < smack < whack < kraack).
        public static double SmackFrom = 0.16, WhackFrom = 0.4, KraackFrom = 0.66;

        public static AttackInfo Classify(SimEvent e, SimWorld w)
        {
            var info = new AttackInfo();
            Split(e.moveChar, e.move, out var owner, out var id);
            id ??= "";
            CharacterDef odef = null;
            if (owner != null) GameData.Characters.TryGetValue(owner, out odef);
            var m = odef != null && !e.projectile && !id.StartsWith("proj:") ? odef.Move(id) : null;
            info.kind = KindOf(e, m, id);
            info.comboEnd = info.kind == AttackKind.Jab && m != null && m.next == null && m.holdTo <= 0;
            if (m != null)
            {
                if (m.holdTo > 0) info.multi = true;
                foreach (var hb in m.hitboxes) if (hb.id == e.hitbox && hb.rehit > 0) info.multi = true;
            }
            info.explosive = Explosive(e, odef, m, id);
            info.charge = Math.Max(0, Math.Min(1, e.charge));
            info.fx = Resolve(e.moveChar, e.move);
            double kb = e.kb;
            info.power = e.pummel ? 0.05 : Power(e.dmg, kb, info.charge);
            info.launched = kb >= Mech.TUMBLE_THRESHOLD && e.type == "hit";
            double sin = Math.Sin(e.angle * Math.PI / 180);
            info.meteor = info.launched && !e.grounded && sin < -0.6;

            int tier = TierFor(info.kind, info.power, info.charge);
            switch (info.fx.impact)
            {
                case "tap": tier = 0; break;
                case "smack": tier = 1; break;
                case "whack": tier = 2; break;
                case "kraack": tier = 3; break;
                case "meteor": info.meteor = true; break;
            }
            info.tier = tier;

            info.lethal = info.launched && w != null && Lethal(e, w);
            info.final = info.lethal && w.KoWouldEndMatch(e.port);
            info.crit = info.fx.impact == "crit" || info.fx.crit == true || e.full || info.lethal
                        || (info.fx.critHitboxes != null && info.fx.critHitboxes.Contains(e.hitbox));
            if (info.crit) info.tier = Math.Max(info.tier, 2);
            return info;
        }

        // An attack's tier: by power, nudged by what kind of attack it is (a jab stays light, a smash is never small).
        public static int TierFor(AttackKind kind, double power, double charge)
        {
            int tier = power < SmackFrom ? 0 : power < WhackFrom ? 1 : power < KraackFrom ? 2 : 3;
            switch (kind)
            {
                case AttackKind.Jab: tier = Math.Min(tier, 1); break;
                case AttackKind.Pummel: tier = 0; break;
                case AttackKind.Smash: // a smash is never small, but a multi-hit smash's grinding hits stay lighter than its finisher
                    tier = power >= WhackFrom || (charge > 0.5 && power >= SmackFrom) ? 3 : power >= SmackFrom ? Math.Max(tier, 2) : Math.Max(tier, 1);
                    break;
                case AttackKind.Projectile: tier = Math.Min(tier, power >= KraackFrom ? 3 : 2); break;
            }
            return tier;
        }

        // Is this an explosion's hit? A projectile that explodes (a blast, a rocket) or bursts into one (a grenade, a mine), or
        // a move that goes off with an explosion (its "explode" fx: Buzz's up smash) hitting from that frame on (a throw's).
        static bool Explosive(SimEvent e, CharacterDef owner, MoveDef m, string id)
        {
            if (owner == null) return false;
            if (id.StartsWith("proj:", StringComparison.Ordinal))
            {
                if (!owner.projectiles.TryGetValue(id.Substring(5), out var pd)) return false;
                if (pd.explode > 0 || pd.mine) return true;
                if (pd.burst != null)
                    foreach (var b in pd.burst.Split(','))
                        if (owner.projectiles.TryGetValue(b, out var bd) && bd.explode > 0) return true;
                return false;
            }
            if (m == null) return false;
            foreach (var ev in m.events)
            {
                if (ev.t != "fx" || ev.id != "explode") continue;
                if (e.throwing) return true;
                foreach (var hb in m.hitboxes) if (hb.id == e.hitbox && hb.start >= ev.f - 2) return true;
            }
            return false;
        }

        // Does this launch look like a KO? Where the knockback alone (it decays by LAUNCH_DECAY a frame) would carry
        // them, against the stage's blast zones (Smash Ultimate's "this one's deadly" moment).
        public static double LethalMargin = 0.85;

        // How far a launch will carry them (the knockback alone, as Lethal reckons it), as a share of the stage's size: its
        // middle to the side blast zone. 1 is about a launch from the middle to the blast zone. (Smash picks its blow-away
        // sound by how hard the launch is, not by the percent: the same hit sounds the same at any damage.)
        public static double LaunchReach(SimEvent e, SimWorld w)
        {
            if (Mech.LAUNCH_DECAY <= 0 || w == null) return 0;
            double speed = e.kb * Mech.LAUNCH_SPEED_MULT;
            double dist = speed * speed / (2 * Mech.LAUNCH_DECAY);
            var b = w.Stage.blast;
            double half = Math.Max(1, (b.right - b.left) * 0.5);
            return dist / half;
        }

        public static bool Lethal(SimEvent e, SimWorld w)
        {
            if (e.port < 0 || e.port >= w.fighters.Count || Mech.LAUNCH_DECAY <= 0) return false;
            var v = w.fighters[e.port];
            double speed = e.kb * Mech.LAUNCH_SPEED_MULT;
            double dist = speed * speed / (2 * Mech.LAUNCH_DECAY) * LethalMargin;
            double a = e.angle * Math.PI / 180;
            double x = v.x + Math.Cos(a) * dist, y = v.y + Math.Sin(a) * dist * 0.8; // (gravity takes some height off)
            var b = w.Stage.blast;
            return x < b.left || x > b.right || y > b.top || y < b.bottom;
        }
    }
}
