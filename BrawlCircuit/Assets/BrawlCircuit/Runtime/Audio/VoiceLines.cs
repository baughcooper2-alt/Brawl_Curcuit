// =============================================================================
// VoiceLines.cs - the fighters' spoken lines (StreamingAssets/sounds/lines/<id>.wav), apart from the announcer and
// the fight's sound effects, on their own volume (Voices, x the Effects volume: GameLoop.ApplySound).
//
//  * In a match: a move's "voice" event (the sim only sends it for the fighter's own moves, never a copy the crewmate
//    plays), a counter that catches an attack (voices.json "counter"), a sim event of his (voices.json "events": the
//    Life gate opening, the battery going flat...), and losing his last stock (voices.json "elimination"). Each
//    fighter has one voice: a line that comes up while he's still talking is dropped (lines never pile up or overlap),
//    and a line he's said is held back for its cooldown (voices.json, in match time). A line cuts off his effort /
//    hurt sounds (CombatAudio, through onLine), and they stay quiet while he talks; a launch or a KO cry cuts the line
//    instead (Cut). A KO cuts him off (he can talk again once he's back); a new match, a restart or quitting stops
//    everyone; pausing pauses them. The sound effects keep playing under a line (their own sources).
//  * The entrance (GameLoop, before the countdown): each fighter's entry line (voices.json "entry") as they land.
//  * The results: the winner's line ("victory") after the announcer has called the name.
//  * A table entry can be one line or a list of them: a different one each time (never the same twice running).
// Driven by sim events after each tick (GameLoop.Tick); reads the sim, never changes it.
// =============================================================================
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.Audio
{
    public class VoiceLines
    {
        readonly Sfx sfx;
        readonly GameObject host;
        readonly Dictionary<int, AudioSource> fighters = new Dictionary<int, AudioSource>(); // one voice per port
        readonly AudioSource menu;
        readonly Dictionary<string, float> cooldowns = new Dictionary<string, float>();
        readonly Dictionary<string, List<string>> entry = new Dictionary<string, List<string>>(), victory = new Dictionary<string, List<string>>(),
            counter = new Dictionary<string, List<string>>(), elimination = new Dictionary<string, List<string>>();
        // "events": sim event type (or "<type>:<level>") -> character -> lines
        readonly Dictionary<string, Dictionary<string, List<string>>> onEvent = new Dictionary<string, Dictionary<string, List<string>>>();
        readonly Dictionary<(int port, string id), int> said = new Dictionary<(int, string), int>(); // world frame it was last said
        readonly Dictionary<string, string> lastPick = new Dictionary<string, string>();
        readonly System.Random rng = new System.Random(7);
        float baseVolume = 1f, defaultCooldown = 1.5f;
        string lastMenuLine;
        float lastMenuAt = -99;
        SimWorld world;
        public void Carry(SimWorld to) { if (world != null) world = to; } // (online: the same match, in another copy of it)
        bool paused;

        public float volume = 1; // the player's Effects x Voices volumes (GameLoop.ApplySound)
        public System.Action<int> onLine; // a fighter (port) started a line: CombatAudio cuts his grunts

        // The seconds a KO cry gets before a fighter's elimination line comes in.
        const float EliminationDelay = 0.6f;

        public VoiceLines(GameObject host, Sfx sfx)
        {
            this.sfx = sfx;
            this.host = new GameObject("Voice Lines");
            this.host.transform.SetParent(host.transform, false);
            menu = NewSource();
            try
            {
                var j = Json.Parse(File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "data", "voices.json")));
                baseVolume = (float)Json.Num(j, "volume", 1.0);
                defaultCooldown = (float)Json.Num(j, "defaultCooldown", 1.5);
                var cd = Json.Obj(j, "cooldowns");
                if (cd != null) foreach (var kv in cd) cooldowns[kv.Key] = (float)System.Convert.ToDouble(kv.Value);
                Table(Json.Obj(j, "entry"), entry);
                Table(Json.Obj(j, "victory"), victory);
                Table(Json.Obj(j, "counter"), counter);
                Table(Json.Obj(j, "elimination"), elimination);
                var ev = Json.Obj(j, "events");
                if (ev != null)
                    foreach (var kv in ev)
                    {
                        var t = new Dictionary<string, List<string>>();
                        Table(kv.Value as Dictionary<string, object>, t);
                        onEvent[kv.Key] = t;
                    }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[BrawlCircuit] voices.json: " + e.Message + " (the fighters' entry / victory / counter lines are off)");
            }
        }

        // character -> one line ("id") or several (["a", "b"])
        static void Table(Dictionary<string, object> o, Dictionary<string, List<string>> into)
        {
            if (o == null) return;
            foreach (var kv in o)
            {
                var list = new List<string>();
                if (kv.Value is string s) list.Add(s);
                else if (kv.Value is List<object> l) foreach (var x in l) if (x is string xs) list.Add(xs);
                if (list.Count > 0) into[kv.Key] = list;
            }
        }

        // One of a character's lines: at random, never the one picked last time for the same table.
        string Pick(Dictionary<string, List<string>> table, string charId, string tableKey)
        {
            if (charId == null || !table.TryGetValue(charId, out var list) || list.Count == 0) return null;
            string key = tableKey + ":" + charId;
            lastPick.TryGetValue(key, out var last);
            string id = list[rng.Next(list.Count)];
            if (list.Count > 1 && id == last) id = list[(list.IndexOf(id) + 1 + rng.Next(list.Count - 1)) % list.Count];
            lastPick[key] = id;
            return id;
        }

        AudioSource NewSource()
        {
            var s = host.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0;
            s.priority = 64; // above the effects pool: a line isn't the sound that gets stolen
            return s;
        }

        AudioSource Fighter(int port)
        {
            if (!fighters.TryGetValue(port, out var s)) fighters[port] = s = NewSource();
            return s;
        }

        AudioClip Clip(string id) => string.IsNullOrEmpty(id) ? null : sfx.Clip("lines/" + id);

        // --- In a match -------------------------------------------------------------------------------------
        public void OnEvents(SimWorld w)
        {
            if (w != world) { StopAll(); world = w; }
            foreach (var e in w.events)
            {
                if (e.port < 0 || e.port >= w.fighters.Count) continue;
                var f = w.fighters[e.port];
                string who = f.baseChar ?? f.charId;
                switch (e.type)
                {
                    case "voice": Say(w, e.port, e.id); break;
                    case "counter": // his own counter caught it (a copied one isn't his: f.move "@<character>:...")
                        if (f.move != null && !f.move.StartsWith("@")) Say(w, e.port, Pick(counter, who, "counter"));
                        break;
                    case "ko": // gone: cut off mid-line; out of stocks, his parting line once his cry has had its moment
                        Cut(e.port);
                        if (f.stocks <= 0) Say(w, e.port, Pick(elimination, who, "elimination"), EliminationDelay);
                        break;
                    default:
                        if ((onEvent.TryGetValue(e.type + ":" + (int)e.level, out var t) || onEvent.TryGetValue(e.type, out t)) && t.ContainsKey(who))
                            Say(w, e.port, Pick(t, who, e.type));
                        break;
                }
            }
        }

        void Say(SimWorld w, int port, string id, float delay = 0)
        {
            var clip = Clip(id);
            if (clip == null) return;
            var src = Fighter(port);
            if (src.isPlaying) return; // still talking: one line at a time
            float cd = cooldowns.TryGetValue(id, out var c) ? c : defaultCooldown;
            if (said.TryGetValue((port, id), out int at) && w.frame - at < cd * 60) return;
            said[(port, id)] = w.frame;
            src.clip = clip;
            src.volume = Mathf.Clamp01(baseVolume * volume);
            if (delay > 0) src.PlayDelayed(delay);
            else src.Play();
            onLine?.Invoke(port);
        }

        // Is this fighter saying a line right now (CombatAudio keeps his ordinary grunts out of it)?
        public bool Talking(int port) => fighters.TryGetValue(port, out var s) && s.isPlaying;

        // Cut a fighter's line short (a KO, or a launch cry taking over).
        public void Cut(int port)
        {
            if (fighters.TryGetValue(port, out var s)) s.Stop();
        }

        // Paused: every fighter's line holds where it is, and carries on when the match does.
        public void SetPaused(bool on)
        {
            if (on == paused) return;
            paused = on;
            foreach (var s in fighters.Values)
                if (on) s.Pause();
                else s.UnPause();
        }

        // A new match, a restart, back to the menus: everyone stops talking (a victory line too) and the
        // cooldowns start over.
        public void StopAll()
        {
            foreach (var s in fighters.Values) s.Stop();
            menu.Stop();
            said.Clear();
            paused = false;
            world = null;
        }

        // --- The entrance ----------------------------------------------------------------------------------
        // A fighter landing in the match's entrance: their entry line, now. Returns how long it lasts (0: none).
        public float OnEntrance(SimWorld w, int port, string charId)
        {
            if (w != world) { StopAll(); world = w; }
            var clip = Clip(Pick(entry, charId, "entry"));
            if (clip == null) return 0;
            var src = Fighter(port);
            src.clip = clip;
            src.volume = Mathf.Clamp01(baseVolume * volume);
            src.Play();
            return clip.length;
        }

        // --- Results ----------------------------------------------------------------------------------------
        // The winner on the results screen: their line, after "<name> wins!".
        public void OnVictory(string charId, float after) => Menu(victory, charId, after, "victory");

        void Menu(Dictionary<string, List<string>> table, string charId, float after, string tableKey)
        {
            if (charId == null || !table.ContainsKey(charId)) { menu.Stop(); return; }
            // the same fighter picked again right away (a chip dropped back on them): no repeat
            if (tableKey + charId == lastMenuLine && Time.unscaledTime - lastMenuAt < 4f) return;
            var clip = Clip(Pick(table, charId, tableKey));
            if (clip == null) return;
            lastMenuLine = tableKey + charId;
            lastMenuAt = Time.unscaledTime;
            menu.Stop();
            menu.clip = clip;
            menu.volume = Mathf.Clamp01(baseVolume * volume);
            menu.PlayDelayed(Mathf.Max(0, after));
        }

        // The volume changed (the Sound screen / pause menu): lines already playing follow it.
        public void Refresh()
        {
            float v = Mathf.Clamp01(baseVolume * volume);
            menu.volume = v;
            foreach (var s in fighters.Values) s.volume = v;
        }
    }
}
