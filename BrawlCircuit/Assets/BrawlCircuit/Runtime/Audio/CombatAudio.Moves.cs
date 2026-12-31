// =============================================================================
// CombatAudio.Moves.cs - the sounds of everything that isn't a hit: moving about
// (steps, jumps, landings, dashes, skids, rolls, dodges, ledges, the shield,
// grabs, coming back in) for every fighter alike, and each fighter's own gear
// and powers (data/sounds.json: by the frame of a move, by a shot let go, by an
// event of theirs).
//  * A heavy fighter's feet are lower and louder than a light one's; what is
//    under them depends on the stage (sounds.json's floors).
//  * A fighter with recorded sounds of its own for one of these
//    (voice/<character>_jump, _land, _dodge...) plays those instead.
// Reads the sim; never changes it.
// =============================================================================
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.Audio
{
    // One entry of sounds.json: "<file> <volume> [<pitch>]" (an empty one: silent on purpose).
    public struct Cue
    {
        public int frame;
        public string sound;
        public float volume, pitch;

        public static Cue Read(string text, bool framed)
        {
            var c = new Cue { volume = 1, pitch = 1 };
            var p = (text ?? "").Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            int i = 0;
            if (framed && p.Length > 0) int.TryParse(p[i++], out c.frame);
            if (i < p.Length) c.sound = p[i++];
            if (i < p.Length) c.volume = Num(p[i++]);
            if (i < p.Length) c.pitch = Num(p[i]);
            return c;
        }

        static float Num(string s) => float.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v) ? v : 1;
    }

    public class SoundSheet
    {
        public class Bed { public string sound; public float volume, crowd = 1; }

        public class Own
        {
            public readonly Dictionary<string, List<Cue>> moves = new Dictionary<string, List<Cue>>();
            public readonly List<(string id, bool open, Cue cue)> shots = new List<(string, bool, Cue)>();
            public readonly Dictionary<string, Cue> events = new Dictionary<string, Cue>();
            public readonly List<(string id, bool open, Cue cue)> loops = new List<(string, bool, Cue)>(); // (for as long as it lasts)

            // A shot's own sound (false: it has none here, and keeps the ordinary release).
            public bool Shot(string id, out Cue cue)
            {
                foreach (var s in shots)
                    if (s.open ? id.StartsWith(s.id, System.StringComparison.Ordinal) : id == s.id) { cue = s.cue; return true; }
                cue = default;
                return false;
            }
        }

        public readonly Dictionary<string, string> floors = new Dictionary<string, string>();
        public readonly Dictionary<string, Bed> beds = new Dictionary<string, Bed>();
        public readonly Dictionary<string, Own> fighters = new Dictionary<string, Own>();

        static SoundSheet current;
        public static SoundSheet Current => current ?? (current = Load(Path.Combine(Application.streamingAssetsPath, "data", "sounds.json")));

        // Missing or broken: everyone moves with the shared sounds, and nobody has any of their own.
        static SoundSheet Load(string path)
        {
            var s = new SoundSheet();
            try
            {
                var o = Json.Parse(File.ReadAllText(path));
                foreach (var kv in Json.Obj(o, "floors") ?? new Dictionary<string, object>()) s.floors[kv.Key] = kv.Value as string;
                foreach (var kv in Json.Obj(o, "beds") ?? new Dictionary<string, object>())
                    s.beds[kv.Key] = new Bed { sound = Json.Str(kv.Value, "sound"), volume = (float)Json.Num(kv.Value, "volume", 0.25), crowd = (float)Json.Num(kv.Value, "crowd", 1) };
                foreach (var kv in Json.Obj(o, "fighters") ?? new Dictionary<string, object>())
                {
                    var own = s.fighters[kv.Key] = new Own();
                    foreach (var m in Json.Obj(kv.Value, "moves") ?? new Dictionary<string, object>())
                    {
                        var list = own.moves[m.Key] = new List<Cue>();
                        if (m.Value is List<object> cues) foreach (var c in cues) list.Add(Cue.Read(c as string, true));
                    }
                    foreach (var m in Json.Obj(kv.Value, "shots") ?? new Dictionary<string, object>())
                        own.shots.Add((m.Key.TrimEnd('*'), m.Key.EndsWith("*"), Cue.Read(m.Value as string, false)));
                    foreach (var m in Json.Obj(kv.Value, "events") ?? new Dictionary<string, object>())
                        own.events[m.Key] = Cue.Read(m.Value as string, false);
                    foreach (var m in Json.Obj(kv.Value, "loops") ?? new Dictionary<string, object>())
                        own.loops.Add((m.Key.TrimEnd('*'), m.Key.EndsWith("*"), Cue.Read(m.Value as string, false)));
                }
            }
            catch (System.Exception e) { Debug.LogWarning("[BrawlCircuit] sounds.json: " + e.Message); }
            return s;
        }

        public Own Of(string charId) => charId != null && fighters.TryGetValue(charId, out var o) ? o : null;
    }

    public partial class CombatAudio
    {
        const float MoveVolume = 0.62f; // (all of these, beside the hits' 0.6 to 0.9)
        readonly Dictionary<int, bool> wasFast = new Dictionary<int, bool>();
        readonly Dictionary<int, bool> caught = new Dictionary<int, bool>();
        readonly Dictionary<int, FState> movedFrom = new Dictionary<int, FState>();
        readonly Dictionary<int, (int instance, string move, int frame)> cueAt = new Dictionary<int, (int, string, int)>();

        // How heavy a fighter sounds: 0 the lightest of the roster, 1 the heaviest.
        static float Heft(string charId)
        {
            try { return Mathf.InverseLerp(76, 130, (float)GameData.Character(charId).weight); }
            catch (System.Exception) { return 0.5f; }
        }

        void Moved(Fighter f, string sound, float vol, int tickInFrame, float pitch = 1, int priority = 0)
        {
            float h = Heft(f.charId);
            Play("move/" + sound, MoveVolume * vol * (0.8f + 0.35f * h), pitch * (1.13f - 0.24f * h), priority, tickInFrame);
        }

        // One of a fighter's own steps (sounds/step/<fighter>_<walk|run|turn>), if they have them.
        void OwnStep(Fighter f, string what, float vol, int tickInFrame, float pitch = 1)
        {
            string own = "step/" + f.charId + what;
            if (bank.ContainsKey(own)) Play(own, MoveVolume * vol, pitch, 0, tickInFrame);
        }

        string Floor => world?.stageId != null && SoundSheet.Current.floors.TryGetValue(world.stageId, out var s) && bank.ContainsKey("move/step_" + s) ? s : "stone";

        // A cue of a fighter's own (sounds.json).
        void PlayCue(Cue c, int tickInFrame, int priority = 1)
        {
            if (string.IsNullOrEmpty(c.sound) || !bank.ContainsKey(c.sound)) return;
            Play(c.sound, c.volume * tuning().swings, c.pitch, priority, tickInFrame);
        }

        // This tick's events: moving about, and the fighters' own.
        void Moves(SimWorld w, int tickInFrame)
        {
            var sheet = SoundSheet.Current;
            foreach (var e in w.events)
            {
                if (e.type.StartsWith("hazard")) { Hazard(e, tickInFrame); continue; }
                if (e.type.StartsWith("item") && Item(e, tickInFrame)) continue;
                if (e.port < 0 || e.port >= w.fighters.Count) continue;
                var f = w.fighters[e.port];
                if (sheet.Of(f.charId)?.events.TryGetValue(e.type, out var own) == true) PlayCue(own, tickInFrame);
                switch (e.type)
                {
                    case "jump":
                    case "shorthop":
                        if (f.jumpsUsed <= 1 && OwnSound(w, e.port, "jump") == null) Moved(f, "jump", e.type == "jump" ? 0.9f : 0.65f, tickInFrame);
                        break;
                    case "djump":
                        if (OwnSound(w, e.port, "djump") == null && OwnSound(w, e.port, "jump") == null) Moved(f, "djump", 0.9f, tickInFrame);
                        break;
                    case "land":
                        if (OwnSound(w, e.port, "land") != null) break;
                        Moved(f, "land", e.heavy ? 1.15f : 0.7f, tickInFrame, e.heavy ? 0.92f : 1.05f);
                        Moved(f, "step_" + Floor, e.heavy ? 0.9f : 0.6f, tickInFrame);
                        OwnStep(f, "_run", e.heavy ? 1.3f : 0.75f, tickInFrame, e.heavy ? 0.82f : 0.95f); // (their weight coming down)
                        break;
                    case "wallLeap": Moved(f, "walljump", 1, tickInFrame); break;
                    case "dash": Moved(f, "dash", 0.7f, tickInFrame); break;
                    case "airdodge": if (OwnSound(w, e.port, "dodge") == null) Moved(f, "airdodge", 0.85f, tickInFrame); break;
                    case "ledge": Moved(f, "ledge", 0.95f, tickInFrame, 1, 1); break;
                    case "grab": Moved(f, "grab_catch", 1.25f, tickInFrame, 1, 2); if (e.attacker >= 0) caught[e.attacker] = true; break;
                    case "grabRelease": Moved(f, "release", 0.9f, tickInFrame, 1, 1); break;
                    case "respawn": Play("move/respawn", 0.5f, 1, 2, tickInFrame, false); break;
                    case "slip": case "trip": Play("move/slip", MoveVolume * 0.8f, 1, 1, tickInFrame); break;
                    case "respawnLeave": Moved(f, "respawn_go", 0.8f, tickInFrame); break;
                }
            }
            foreach (var f in w.fighters)
            {
                movedFrom.TryGetValue(f.port, out var was);
                movedFrom[f.port] = f.state;
                wasFast.TryGetValue(f.port, out bool fast);
                wasFast[f.port] = f.fastFalling;
                if (f.fastFalling && !fast) Moved(f, "fastfall", 0.8f, tickInFrame);
                if (f.state != was) Changed(w, f, was, tickInFrame);
                Cues(sheet, f, tickInFrame);
                loadWas.TryGetValue(f.port, out int load);
                loadWas[f.port] = f.cannonLoad;
                if (f.cannonLoad > load && bank.ContainsKey("koko/load")) // Koko's cannon filling: a step higher with every shot that lands
                    Play("koko/load", 0.45f * tuning().swings, 0.85f + 0.05f * f.cannonLoad, 0, tickInFrame, false);
            }
            Loops(sheet, w);
        }

        // --- Sounds that last: bees in the air, a cart on its rails, a wave rolling in ----------------------------------------
        class Lasting { public AudioSource src; public float level, target, pitch = 1; }
        readonly Dictionary<string, Lasting> lasting = new Dictionary<string, Lasting>();
        readonly Dictionary<int, int> loadWas = new Dictionary<int, int>();
        float sinceTick; // (the game stopped, paused or over: they fade out)

        // This tick's: what is out there now, and how loud it should be. LastingTick does the fading.
        void Loops(SoundSheet sheet, SimWorld w)
        {
            sinceTick = 0;
            foreach (var l in lasting.Values) l.target = 0;
            if (w.phase != "playing") return;
            foreach (var p in w.projectiles)
            {
                if (p.life <= 0) continue;
                var own = sheet.Of(p.charId);
                if (own == null || own.loops.Count == 0) continue;
                foreach (var l in own.loops)
                    if (l.open ? p.id.StartsWith(l.id, System.StringComparison.Ordinal) : p.id == l.id) { Last(l.cue); break; }
            }
            foreach (var f in w.fighters)
            {
                if (!f.IsActive) continue;
                var own = sheet.Of(f.charId);
                if (own == null) continue;
                foreach (var l in own.loops)
                    if (l.id == "drone" ? f.droneLeft > 0 : f.state == FState.SPECIAL && f.move != null && l.id.Length == f.move.Length + 5 && l.id.StartsWith("move:", System.StringComparison.Ordinal) && l.id.EndsWith(f.move, System.StringComparison.Ordinal))
                        Last(l.cue);
            }
        }

        // Something of theirs dragged along the floor, for as long as FighterView says so each picture (Scourge's anchor).
        public void Drag(string charId)
        {
            var own = SoundSheet.Current.Of(charId);
            if (own == null || sinceTick > 0.2f) return;
            foreach (var l in own.loops) if (l.id == "drag") Last(l.cue);
        }

        void Last(Cue c)
        {
            if (string.IsNullOrEmpty(c.sound)) return;
            if (!lasting.TryGetValue(c.sound, out var l))
            {
                var clip = sfx.Clip(c.sound);
                l = lasting[c.sound] = new Lasting();
                if (clip != null)
                {
                    l.src = voices[0].src.gameObject.AddComponent<AudioSource>();
                    l.src.playOnAwake = false;
                    l.src.spatialBlend = 0;
                    l.src.loop = true;
                    l.src.clip = clip;
                }
            }
            if (c.volume <= l.target) return; // (two of them: the louder one)
            l.target = c.volume;
            l.pitch = c.pitch;
        }

        // Every picture (GameLoop.Update).
        public void LastingTick(float dt)
        {
            dt = Mathf.Min(dt, 0.05f);
            sinceTick += dt;
            foreach (var l in lasting.Values)
            {
                if (l.src == null) continue;
                float to = sinceTick > 0.2f ? 0 : l.target;
                l.level = Mathf.MoveTowards(l.level, to, dt * (to > l.level ? 8 : 5));
                if (l.level <= 0) { if (l.src.isPlaying) l.src.Stop(); continue; }
                l.src.volume = Mathf.Clamp01(l.level * tuning().swings * tuning().master * volume);
                l.src.pitch = l.pitch;
                if (!l.src.isPlaying) { l.src.Play(); heard?.Invoke(l.src.clip.name, l.src.volume, l.pitch, AudioSettings.dspTime); }
            }
        }

        void StopLasting()
        {
            foreach (var l in lasting.Values) { l.target = l.level = 0; if (l.src != null) l.src.Stop(); }
        }

        // What drops in to pick up (Sim/Engine/StageItems.cs). False: some other event whose name begins so.
        bool Item(SimEvent e, int tickInFrame)
        {
            bool One(string sound, float vol, float spread = 0)
            {
                if (bank.ContainsKey(sound)) Play(sound, vol, 1 + UnityEngine.Random.Range(-spread, spread), 2, tickInFrame, false);
                return true;
            }
            switch (e.type)
            {
                case "itemFall": return One("item/fall", 0.6f);
                case "itemDown": return One("item/down", 0.6f, 0.06f);
                case "itemLand": return One(e.id == "chair" ? "item/chair_land" : "item/boom_land", 0.7f, 0.05f);
                case "itemFade": return true;
                case "itemGet": return One("item/" + e.id, 0.85f);
                case "itemTake": return One("item/take", 0.8f, 0.05f);
                case "itemThrown": return One("item/throw", 0.8f, 0.06f);
                case "itemHit":
                    One(e.id == "boom" ? "combat/hit_boom" : "item/chair_hit", 0.9f, 0.05f);
                    return One("combat/hit_whack", Mathf.Clamp01((float)e.kb / 160f));
                case "itemBits": return One("item/chair_bits", 0.8f);
                case "itemBoom": return One("item/boom_go", 1);
            }
            return false;
        }

        // The stage's own danger: announced, striking, landing, and whoever it catches.
        void Hazard(SimEvent e, int tickInFrame)
        {
            void One(string sound, float vol, float pitch = 1) { if (bank.ContainsKey(sound)) Play(sound, vol, pitch, 2, tickInFrame, false); }
            switch (e.type)
            {
                case "hazardWarn": One("hazard/warn", 0.45f); One("hazard/" + e.id + "_warn", e.id == "firework" ? 0.9f : 0.7f); break;
                case "hazardGo": One("hazard/" + e.id + "_go", 0.8f); break;
                case "hazardLand": One("hazard/" + e.id + "_land", 0.95f); break;
                case "hazardHit": One("combat/hit_whack", 0.9f); One("combat/hit_boom", Mathf.Clamp01((float)e.kb / 160f)); break;
                case "hazardBlock": One("combat/shield_hit", 0.8f); break;
            }
        }

        void Changed(SimWorld w, Fighter f, FState was, int tickInFrame)
        {
            switch (f.state)
            {
                case FState.SKID: case FState.RUN_TURN: Moved(f, "skid", 0.75f, tickInFrame); OwnStep(f, "_turn", 1, tickInFrame); break;
                case FState.TURN: OwnStep(f, "_turn", 0.45f, tickInFrame, 1.12f); break;
                case FState.ROLL: case FState.TECH_ROLL: case FState.GETUP_ROLL: case FState.LEDGE_ROLL:
                    if (OwnSound(w, f.port, "roll") == null && OwnSound(w, f.port, "dodge") == null) Moved(f, "roll", 0.85f, tickInFrame);
                    break;
                case FState.SPOT_DODGE: if (OwnSound(w, f.port, "dodge") == null) Moved(f, "dodge", 0.85f, tickInFrame); break;
                case FState.LEDGE_JUMP: Moved(f, "jump", 0.8f, tickInFrame); break;
                case FState.SHIELD: if (was != FState.SHIELD_STUN && was != FState.GRABBED) Moved(f, "shield_up", 0.75f, tickInFrame); break;
                case FState.SHIELD_DROP: Moved(f, "shield_down", 0.7f, tickInFrame); break;
                case FState.GRAB: caught[f.port] = false; break;
                case FState.THROW: Moved(f, "throw", 0.95f, tickInFrame, 1, 1); break;
            }
            // reached for them and closed on nothing
            if (was == FState.GRAB && f.state != FState.GRAB_HOLD && (!caught.TryGetValue(f.port, out bool got) || !got) &&
                (f.state == FState.IDLE || f.state == FState.WALK || f.state == FState.CROUCH || f.state == FState.SHIELD || f.state == FState.JUMP_SQUAT || f.state == FState.DASH))
                Moved(f, "grab_miss", 0.8f, tickInFrame);
        }

        // A move's own sounds, on their frames.
        void Cues(SoundSheet sheet, Fighter f, int tickInFrame)
        {
            bool inMove = f.move != null && (f.state == FState.ATTACK || f.state == FState.AIR_ATTACK || f.state == FState.SPECIAL || f.state == FState.THROW ||
                                             f.state == FState.GRAB || f.state == FState.PUMMEL);
            if (!inMove || f.IsActive == false) { cueAt.Remove(f.port); return; }
            Feel.HitFx.Split(f.charId, f.move, out var owner, out var id); // (a copied move sounds like its owner's)
            var own = sheet.Of(owner);
            cueAt.TryGetValue(f.port, out var s);
            if (s.instance != f.moveInstance || s.move != f.move || f.stateFrame < s.frame) s = (f.moveInstance, f.move, 0);
            int from = s.frame, to = f.stateFrame;
            if (f.hitlag > 0 || f.charging) to = from; // (held: the rest waits)
            cueAt[f.port] = (f.moveInstance, f.move, Mathf.Max(from, to));
            if (own == null || id == null || to <= from) return;
            if (own.moves.TryGetValue(id, out var cues) || MoveDef.Plain(id) != id && own.moves.TryGetValue(MoveDef.Plain(id), out cues))
                foreach (var c in cues)
                    if (c.frame > from && c.frame <= to) PlayCue(c, tickInFrame);
            if (own.shots.Count == 0) return;
            var m = Actions.MoveOf(f);
            if (m == null) return;
            string last = null;
            foreach (var ev in m.events)
            {
                if (ev.t != "proj" || ev.id == null || ev.f <= from || ev.f > to || !own.Shot(ev.id, out var c) || c.sound == null || c.sound == last) continue;
                last = c.sound; // (two barrels at once: one shot)
                PlayCue(c, tickInFrame, 2);
            }
        }

        // A foot of theirs coming down: their own step (sounds/step, tools/sounds/make_step_sounds.py), with the floor under it
        // quietly on top. A fighter without steps of their own: the shared ones.
        void SharedStep(int port, string charId, bool running)
        {
            float h = Heft(charId);
            string body = "step/" + charId + (running ? "_run" : "_walk");
            if (bank.ContainsKey(body))
            {
                Play(body, MoveVolume * 0.95f, 1, 0, 0);
                float big = running ? 0 : Mathf.InverseLerp(0.3f, 0.75f, h); // (a big body walking: the floor sounds lower and softer too)
                Play("move/step_" + Floor, MoveVolume * (running ? 0.4f : 0.3f - 0.07f * big), (1.15f - 0.3f * h) * (1 - 0.24f * big), 0, 0);
                return;
            }
            string own = charId + "/step"; // (Briggs's boots)
            if (bank.ContainsKey(own)) { Play(own, MoveVolume * (running ? 0.9f : 0.6f), 1, 0, 0); return; }
            Play("move/step_" + Floor, MoveVolume * (running ? 0.85f : 0.55f) * (0.75f + 0.45f * h), 1.15f - 0.3f * h, 0, 0);
        }

        // Does this fighter's sheet say what this shot sounds like? (Then the ordinary release stays out of it.)
        static bool OwnShot(string charId, string move, string id)
        {
            Feel.HitFx.Split(charId, move, out var owner, out _);
            return SoundSheet.Current.Of(owner)?.Shot(id, out _) == true;
        }

        void ForgetMoves()
        {
            wasFast.Clear();
            caught.Clear();
            movedFrom.Clear();
            cueAt.Clear();
            loadWas.Clear();
            StopLasting();
        }
    }
}
