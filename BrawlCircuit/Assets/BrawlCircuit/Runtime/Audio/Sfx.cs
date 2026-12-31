// =============================================================================
// Sfx.cs - fight sound effects. The generic ones are synthesized at startup
// (a pitched-down body thump, a filtered noise "crack", a boom tail); they're
// the stand-ins for CombatAudio's hit / swing library (sounds/combat), which
// plays every impact, swing, shield hit, launch and knockdown.
// Character sounds (Rick's portal gun, laser) are WAV files in
// StreamingAssets/sounds/<id>.wav, played by "sfx" move events. The announcer
// (sounds/announcer/*.wav) calls fighter names on the select screen, the
// FIGHT! and GAME!. The fighters' own spoken lines are
// VoiceLines' (sounds/lines/), on their own volume. The crowd is CrowdAudio's
// (Sim/Crowd/CrowdBrain decides when; docs/CROWD.md).
// Driven by sim events after each tick; never touches the simulation.
// =============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.Audio
{
    public class Sfx
    {
        const int Rate = 44100;
        readonly AudioSource[] voices;
        readonly AudioSource announcer; // one line at a time: a new call cuts off the last
        int next;
        readonly AudioClip hitLight, hitMedium, hitHeavy, hitSmash, block, parry, clank, ko, whoosh, land, grab, shieldBreak;
        readonly System.Random rng = new System.Random(3);

        public readonly CrowdAudio crowd; // the arena audience (sounds/crowd)

        // Every frame (GameLoop.Update): the crowd's ambience fading with the match.
        public void Tick(float dt) => crowd.Tick(dt);

        // A clip on a free voice after `delay` seconds (the crowd's chant under its cheer).
        public void PlayDelayed(AudioClip clip, float vol, float delay)
        {
            if (clip == null) return;
            var v = voices[next];
            next = (next + 1) % voices.Length;
            v.pitch = 1;
            v.clip = clip;
            v.volume = vol * volume;
            v.PlayDelayed(delay);
        }

        public const float BaseVolume = 0.9f;
        public float volume = BaseVolume; // BaseVolume x the player's effects volume (GameLoop.ApplySound)

        public Sfx(GameObject host)
        {
            voices = new AudioSource[12];
            for (int i = 0; i < voices.Length; i++)
            {
                voices[i] = host.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
                voices[i].spatialBlend = 0;
            }
            announcer = host.AddComponent<AudioSource>();
            announcer.playOnAwake = false;
            announcer.spatialBlend = 0;
            crowd = new CrowdAudio(host, this);
            hitLight = Impact("hitLight", 0.16f, 190, 95, 0.07f, 0.55f, 0.035f, 0);
            hitMedium = Impact("hitMedium", 0.24f, 150, 62, 0.11f, 0.7f, 0.05f, 0.1f);
            hitHeavy = Impact("hitHeavy", 0.38f, 120, 45, 0.17f, 0.85f, 0.07f, 0.35f);
            hitSmash = Impact("hitSmash", 0.75f, 105, 34, 0.26f, 1f, 0.09f, 0.8f);
            block = Impact("block", 0.18f, 420, 300, 0.05f, 0.45f, 0.03f, 0, 0.35f);
            parry = Tone("parry", 0.35f, 1320, 1760, 0.25f);
            clank = Tone("clank", 0.25f, 900, 700, 0.18f, metallic: true);
            ko = Impact("ko", 1.3f, 80, 28, 0.6f, 1f, 0.2f, 1f);
            whoosh = Whoosh("whoosh", 0.16f);
            land = Impact("land", 0.12f, 90, 60, 0.06f, 0.25f, 0.02f, 0, 0.2f);
            grab = Impact("grab", 0.1f, 260, 200, 0.03f, 0.3f, 0.02f, 0, 0.25f);
            shieldBreak = Tone("shieldBreak", 0.9f, 1400, 300, 0.7f, metallic: true);
            // Load the character sounds now, so the first one doesn't hitch mid-match.
            string dir = Path.Combine(Application.streamingAssetsPath, "sounds");
            if (Directory.Exists(dir))
                foreach (var f in Directory.GetFiles(dir, "*.wav", SearchOption.AllDirectories))
                {
                    string rel = f.Substring(dir.Length + 1).Replace('\\', '/');
                    File(rel.Substring(0, rel.Length - 4)); // "announcer/rick", "rick_laser", ...
                }
        }

        // --- Synthesis ---------------------------------------------------------------------------------
        static float Env(float t, float attack, float decay) => t < attack ? t / attack : Mathf.Exp(-(t - attack) / decay);

        // thump: sine sweeping f0 -> f1; crack: low-passed noise burst; boom: long dark noise tail.
        AudioClip Impact(string name, float len, float f0, float f1, float bodyDecay, float crackAmt, float crackDecay, float boom, float gain = 1)
        {
            int n = (int)(len * Rate);
            var d = new float[n];
            double phase = 0;
            float lp = 0, lp2 = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float f = f1 + (f0 - f1) * Mathf.Exp(-t / (bodyDecay * 0.35f));
                phase += 2 * Math.PI * f / Rate;
                float body = (float)Math.Sin(phase) * Env(t, 0.002f, bodyDecay);
                float noise = (float)(rng.NextDouble() * 2 - 1);
                lp += (noise - lp) * 0.35f;                  // crack: bright-ish noise
                lp2 += (noise - lp2) * 0.04f;                // boom: dark noise
                float crack = lp * Env(t, 0.0008f, crackDecay) * crackAmt;
                float tail = lp2 * 4 * Env(t, 0.01f, len * 0.35f) * boom;
                float click = t < 0.0015f ? (1 - t / 0.0015f) * 0.6f : 0;
                float x = (body * 1.1f + crack + tail + click) * gain;
                d[i] = (float)Math.Tanh(x * 1.6f) * 0.9f;   // soft clip = punchy
            }
            return Make(name, d);
        }

        AudioClip Tone(string name, float len, float f0, float f1, float decay, bool metallic = false)
        {
            int n = (int)(len * Rate);
            var d = new float[n];
            double p1 = 0, p2 = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float f = Mathf.Lerp(f0, f1, t / len);
                p1 += 2 * Math.PI * f / Rate;
                p2 += 2 * Math.PI * f * (metallic ? 2.76 : 2) / Rate;
                d[i] = (float)(Math.Sin(p1) * 0.5 + Math.Sin(p2) * 0.25) * Env(t, 0.001f, decay) * 0.8f;
            }
            return Make(name, d);
        }

        AudioClip Whoosh(string name, float len)
        {
            int n = (int)(len * Rate);
            var d = new float[n];
            float lp = 0, bp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, u = t / len;
                float noise = (float)(rng.NextDouble() * 2 - 1);
                float k = 0.02f + 0.25f * Mathf.Sin(u * Mathf.PI); // filter opens then closes
                lp += (noise - lp) * k;
                bp += (lp - bp) * 0.5f;
                d[i] = (lp - bp) * 2.2f * Mathf.Sin(u * Mathf.PI);
            }
            return Make(name, d);
        }

        // --- Sound files ---------------------------------------------------------------------------------
        readonly Dictionary<string, AudioClip> files = new Dictionary<string, AudioClip>();

        // A sound or one of its variants: <id>.wav itself, or (with none) one of <id>_1.wav, <id>_2.wav... picked at random,
        // never the same one twice running (Beast Boy's animal kits: beastboy/animals/gorilla/roar).
        readonly Dictionary<string, List<string>> variants = new Dictionary<string, List<string>>();
        readonly Dictionary<string, int> lastVariant = new Dictionary<string, int>();
        readonly System.Random variantRng = new System.Random(5);

        public AudioClip Variant(string id)
        {
            if (!variants.TryGetValue(id, out var list))
            {
                list = new List<string>();
                string dir = Path.Combine(Application.streamingAssetsPath, "sounds");
                if (System.IO.File.Exists(Path.Combine(dir, id + ".wav"))) list.Add(id);
                else
                    for (int n = 1; n <= 16 && System.IO.File.Exists(Path.Combine(dir, id + "_" + n + ".wav")); n++) list.Add(id + "_" + n);
                variants[id] = list;
            }
            if (list.Count == 0) return File(id); // (warns once, plays nothing: a missing sound never breaks anything)
            int pick = variantRng.Next(list.Count);
            if (list.Count > 1 && lastVariant.TryGetValue(id, out int was) && pick == was) pick = (pick + 1) % list.Count;
            lastVariant[id] = pick;
            return File(list[pick]);
        }

        // ...or nothing at all, quietly, when there's no such sound (a voice that hasn't been recorded: the Meeseeks')
        AudioClip VariantIfAny(string id)
        {
            string dir = Path.Combine(Application.streamingAssetsPath, "sounds");
            bool any = System.IO.File.Exists(Path.Combine(dir, id + ".wav")) || System.IO.File.Exists(Path.Combine(dir, id + "_1.wav"));
            return any ? Variant(id) : null;
        }

        AudioClip File(string id)
        {
            if (files.TryGetValue(id, out var c)) return c;
            string path = Path.Combine(Application.streamingAssetsPath, "sounds", id + ".wav");
            try { c = LoadWav(id, System.IO.File.ReadAllBytes(path)); }
            catch (Exception e)
            {
                Debug.LogWarning("[BrawlCircuit] Sound failed to load: " + path + " - " + e.Message);
                c = null;
            }
            files[id] = c;
            return c;
        }

        // PCM WAV, 16 / 24 / 32-bit integer or 32-bit float (any rate / channel count).
        static AudioClip LoadWav(string name, byte[] b)
        {
            int channels = 0, rate = 0, bits = 0, format = 1, pos = 12;
            while (pos + 8 <= b.Length)
            {
                string chunk = System.Text.Encoding.ASCII.GetString(b, pos, 4);
                int size = BitConverter.ToInt32(b, pos + 4);
                if (chunk == "fmt ")
                {
                    format = BitConverter.ToInt16(b, pos + 8);
                    if (format == -2 && size >= 40) format = BitConverter.ToInt16(b, pos + 32); // (WAVE_FORMAT_EXTENSIBLE: its sub-format)
                    channels = BitConverter.ToInt16(b, pos + 10);
                    rate = BitConverter.ToInt32(b, pos + 12);
                    bits = BitConverter.ToInt16(b, pos + 22);
                }
                else if (chunk == "data")
                {
                    int bytes = bits / 8;
                    bool flt = format == 3 && bits == 32;
                    if (channels < 1 || (bits != 16 && bits != 24 && bits != 32) || (format != 1 && !flt)) throw new Exception("not 16 / 24 / 32-bit PCM or float");
                    int n = Math.Min(size, b.Length - pos - 8) / bytes, at = pos + 8;
                    var d = new float[n];
                    for (int i = 0; i < n; i++, at += bytes)
                        d[i] = bytes == 2 ? BitConverter.ToInt16(b, at) / 32768f
                             : bytes == 3 ? ((b[at] | (b[at + 1] << 8) | ((sbyte)b[at + 2] << 16))) / 8388608f
                             : flt ? BitConverter.ToSingle(b, at) : BitConverter.ToInt32(b, at) / 2147483648f;
                    var clip = AudioClip.Create(name, n / channels, channels, rate, false);
                    clip.SetData(d, 0);
                    return clip;
                }
                pos += 8 + size + (size & 1);
            }
            throw new Exception("no data chunk");
        }

        static AudioClip Make(string name, float[] data)
        {
            var c = AudioClip.Create(name, data.Length, 1, Rate, false);
            c.SetData(data, 0);
            return c;
        }

        // Every loaded sound whose id starts with `prefix` ("combat/": CombatAudio's library).
        public IEnumerable<(string id, AudioClip clip)> Loaded(string prefix)
        {
            foreach (var kv in files)
                if (kv.Value != null && kv.Key.StartsWith(prefix, StringComparison.Ordinal)) yield return (kv.Key, kv.Value);
        }

        // The synthesized stand-in for a combat sound category with no files (CombatAudio never goes silent).
        public AudioClip Fallback(string category)
        {
            switch (category)
            {
                case "hit_tap": return hitLight;
                case "hit_smack": return hitMedium;
                case "hit_whack": case "hit_meteor": return hitHeavy;
                case "hit_kraack": case "hit_crit": return hitSmash;
                case "shield_hit": case "shield_heavy": return block;
                case "land_thud": return land;
                case "launch_whoosh": case "tech": return whoosh;
            }
            return category.StartsWith("swing_", StringComparison.Ordinal) ? whoosh : null;
        }

        // --- Playback ------------------------------------------------------------------------------------
        readonly Dictionary<string, AudioSource> held = new Dictionary<string, AudioSource>();

        void Hold(string key, AudioClip clip)
        {
            if (clip == null) return;
            if (!held.TryGetValue(key, out var src))
            {
                src = voices[0].gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0;
                held[key] = src;
            }
            src.clip = clip;
            src.volume = 0.7f * volume;
            src.Play();
        }

        // A loaded sound by id ("lines/baymax_hello": VoiceLines; "crowd/cheer": CrowdAudio), null if there's no such file.
        public AudioClip Clip(string id) => File(id);

        // The end of a match (or a restart): anything still holding (Freddy's music box) stops.
        public void StopHeld()
        {
            foreach (var src in held.Values) src.Stop();
        }

        // A menu sound (StreamingAssets/sounds/<id>.wav: "ui/pick_ready"...).
        public void PlayUi(string id, float vol = 0.8f) => Play(File(id), vol);

        // A short piece of music (the results jingle: ui/results_jingle) at its own pitch; its length in seconds (0: none).
        public float PlayJingle(string id, float vol = 0.9f)
        {
            var clip = File(id);
            if (clip == null) return 0;
            var v = voices[next];
            next = (next + 1) % voices.Length;
            v.pitch = 1;
            v.PlayOneShot(clip, vol * volume);
            return clip.length;
        }

        // Cuphead's meter: a bell when a hit fills a card, a run of them when it fills the fifth (his Super's ready).
        void CardChime(SimWorld w, SimEvent e)
        {
            if (e.port < 0 || e.port >= w.fighters.Count) return;
            var soul = GameData.Character(w.fighters[e.port]).soul;
            if (soul == null || soul.cost <= 0) return;
            if ((int)(e.level / soul.cost + 1e-6) <= (int)((e.level - e.dmg) / soul.cost + 1e-6)) return; // (no new card)
            Play(File(e.level >= soul.max - 1e-6 ? "cuphead/card_full" : "cuphead/card"), 0.6f);
        }

        void Play(AudioClip clip, float vol, float pitch = 1)
        {
            if (clip == null) return;
            var v = voices[next];
            next = (next + 1) % voices.Length;
            v.pitch = pitch * (0.95f + (float)rng.NextDouble() * 0.1f);
            v.PlayOneShot(clip, vol * volume);
            CombatAudio.heard?.Invoke(clip.name, vol * volume, v.pitch, AudioSettings.dspTime);
        }

        // The Lego man's studs: a pickup chime as he earns them, at most one every StudGap frames however many hits
        // land (a multi-hit or a flurry: one chime, not a pile of them), brighter for a bigger haul.
        const int StudGap = 18;
        readonly Dictionary<int, int> studChimed = new Dictionary<int, int>();
        SimWorld studWorld;

        void StudChime(SimWorld w, SimEvent e)
        {
            if (w != studWorld) { studWorld = w; studChimed.Clear(); }
            if (studChimed.TryGetValue(e.port, out int at) && w.frame - at < StudGap && w.frame >= at) return;
            studChimed[e.port] = w.frame;
            Play(File("lego_stud"), 0.55f, 1 + Mathf.Min(0.12f, (float)e.dmg / 150f));
        }

        // --- Announcer -----------------------------------------------------------------------------------
        // Seconds until the announcer's current line is over (0: he's quiet): a fighter's line waits for it.
        public float AnnouncerLeft => announcer.isPlaying && announcer.clip != null ? Mathf.Max(0, announcer.clip.length - announcer.time) : 0;

        public void Announce(string line, string fallback = null)
        {
            var clip = File("announcer/" + line) ?? (fallback != null ? File("announcer/" + fallback) : null);
            if (clip == null) return;
            announcer.Stop();
            announcer.clip = clip;
            announcer.volume = volume;
            announcer.Play();
        }

        // FIGHT! as the match starts and GAME! at the end (TIME! when the clock ended it). The 3, 2, 1 is on screen only (no
        // call): it runs under the last fighter's entry line, so FIGHT! is the first thing he says. Sudden Death's own 3, 2, 1
        // gets FIGHT! again. With the announcer's "Ready... FIGHT!" (announcer/ready_fight) it starts near the countdown's end,
        // timed so its FIGHT! lands on the first frame of play (the animated READY / FIGHT!: GameUI.MatchIntro.cs).
        SimWorld calledWorld;
        string called;
        bool counted;
        const int ReadyFightLead = 61; // frames from the cue's start to its FIGHT! (1.02 s: tools/sounds/install_looks_audio.py)
        const int ReadyLead = 72;      // Announcer B: "Ready!" (1.04 s) said in the countdown's last 1.2 s, done before play
        int elimFrame = -1;            // the frame the announcer called ELIMINATED (the match's end then needs no second call)

        // Announcer B (the official announcer, sounds/announcer): "Ready!" near the countdown's end, "Let's Brawl!" (fight)
        // on the first frame of play, ELIMINATED / TIME'S UP at the end. (An older "Ready... FIGHT!" cue, ready_fight, is
        // still honoured if one is installed.)
        public void OnPhase(SimWorld w)
        {
            crowd.OnPhase(w);
            if (w != calledWorld) { calledWorld = w; called = null; counted = false; elimFrame = -1; }
            string line = null;
            int left = (int)(Mech.COUNTDOWN_FRAMES - w.phaseFrame);
            if (w.phase == "countdown")
            {
                counted = true;
                if (called != "ready_fight" && called != "ready") called = null; // (Sudden Death's countdown: its own call)
                if (called == null && left <= ReadyFightLead && File("announcer/ready_fight") != null) line = "ready_fight";
                else if (called == null && left <= ReadyLead && left > 20 && File("announcer/ready") != null) line = "ready";
            }
            else if (w.phase == "playing" && counted && called == "ready_fight") called = "fight"; // (said as part of it)
            else if (w.phase == "playing" && counted && (called == null || called == "ready")) line = "fight";
            else if (w.phase == "gameover")
            {
                if (w.timeUp && !w.suddenDeath) line = "time";
                else if (elimFrame < 0) line = "eliminated";
                else called = "eliminated"; // (already called on the last stock's fall)
            }
            if (line != null && line != called)
            {
                called = line;
                Announce(line, line == "time" || line == "eliminated" ? "game" : null);
            }
        }

        int spikeSound; // (the earth spikes alternate their two crunches)

        // Brotato's flamethrower: its roar held (looping) while flames keep coming, stopped a moment after the last
        readonly Dictionary<int, float> flameLast = new Dictionary<int, float>();

        void FlameRoar(int port, bool flame)
        {
            string key = port + ":brotato/flame_loop";
            if (flame)
            {
                if (!held.TryGetValue(key, out var src) || !src.isPlaying) { Hold(key, File("brotato/flame_loop")); if (held.TryGetValue(key, out src)) src.loop = true; }
                flameLast[port] = Time.time;
            }
            else if (flameLast.TryGetValue(port, out var t) && Time.time - t > 0.2f && held.TryGetValue(key, out var hs) && hs.isPlaying) hs.Stop();
        }

        public void OnEvents(SimWorld w)
        {
            // the clock's last 10 seconds, ticking away
            if (w.phase == "playing" && w.breakerBy < 0 && w.timeLeft > 0 && w.timeLeft <= 600 && w.timeLeft % 60 == 0)
            {
                Play(File("rules/tick"), 0.5f);
                if (w.timeLeft == 600) Announce("final_ten");                // Announcer B: "Final ten seconds!"
                else if (w.timeLeft <= 300) Announce("count_" + w.timeLeft / 60); // ...and counting the last ones down (those recorded: 3, 2, 1)
            }
            foreach (var port in new List<int>(flameLast.Keys)) FlameRoar(port, false);
            crowd.OnEvents(w);
            foreach (var e in w.events)
            {
                switch (e.type)
                {
                    // Brotato: the flamethrower's roar, the mini turret firing (its heal shot a chime) and breaking, his turrets back
                    case "projectile" when e.id == "brFlame": FlameRoar(e.port, true); break;
                    // Grudge: her tiers (the announcer calls each), claws, honey and bees
                    case "tierUp": Play(File("grudge/" + (e.level >= 2 ? "unhinged" : "riled")), 0.7f); Announce("grudge_" + (e.level >= 2 ? "unhinged" : "riled")); break;
                    case "attitudeOn": Play(File("grudge/roar"), 0.9f); break;
                    case "attitudeOff": case "shrugOff": Play(File("grudge/puff"), 0.6f); break;
                    case "barrageRoar": Play(File("grudge/roar"), 1f); break;
                    case "barrageGo": case "grudgeLaunch": Play(File("grudge/launch"), 0.8f); break;
                    case "kneel": Play(File("grudge/zap"), 0.8f); break;
                    case "shrugUp": Play(File("grudge/brace"), 0.6f); break;
                    case "grudgeDirt": Play(Variant("grudge/dig"), Mathf.Clamp(0.35f + 0.3f * (float)e.r, 0.3f, 0.9f)); break;
                    case "honeySwirl": Play(File("grudge/swirl"), 0.35f); break;
                    case "honeyFull": Play(File("grudge/jar_full"), 0.6f); break;
                    case "honeyOut": Play(File("grudge/pop"), 0.5f); break;
                    case "honeyEat": Play(File("grudge/lick"), 0.7f); break;
                    case "honeyBurst": Play(File("grudge/splat"), 0.9f); break;
                    case "hiveSmash": Play(File("grudge/hive"), 0.8f); Play(File("grudge/bees_out"), 0.8f); break;
                    case "clawGrip": case "clawOff": Play(Variant("grudge/claw"), 0.6f); break;
                    case "clawStep": Play(Variant("grudge/claw"), 0.25f, 1.2f); break;
                    case "stingerFlick": Play(File("grudge/flick"), 0.6f); break;
                    // Kroakus: his blades and chain, his smoke
                    case "smokeIn": case "smokeOut": case "kroSmoke": Play(Variant("kroakus/smoke"), e.type == "smokeOut" ? 0.7f : 0.55f); break;
                    case "bladeLaunch": Play(File("kroakus/launch"), 0.85f); break;
                    case "bladeRecall": Play(File("kroakus/crescent_back"), 0.35f, 0.8f); break;
                    case "bladeSnap": case "kroCatch": Play(File("kroakus/crescent_back"), 0.7f); break;
                    case "kroCut": Play(Variant("kroakus/cut"), 0.7f, 0.95f + 0.02f * (float)e.level); break;
                    case "kroSign": Play(File("kroakus/sign_" + (1 + (int)e.level % 3)), 0.75f, 0.9f + 0.05f * (float)e.level); break;
                    case "kroSummon": Play(File("kroakus/jade_rise"), 0.8f); break;
                    case "kroDrop": Play(File("kroakus/jade_fall"), 0.9f); break;
                    case "kroStrike": Play(File("kroakus/jade_strike"), 1); break;
                    case "kroBurst": Play(File("kroakus/jade_burst"), 1); break;
                    case "kroCrash": Play(File("kroakus/crash"), 0.9f); break;
                    case "wallCling": case "wallLeap": Play(File("kroakus/wall"), 0.6f, e.type == "wallLeap" ? 1.2f : 1); break;
                    case "hook" when e.port >= 0 && e.port < w.fighters.Count && w.fighters[e.port].charId == "kroakus": Play(File("kroakus/chain_bite"), 0.8f); break;
                    // Briggs: rock, iron and dynamite (his moves' own sounds are in briggs.json)
                    case "briRumble": Play(Variant("briggs/dig"), 0.18f + 0.22f * (float)e.level, 0.9f); break;
                    case "briBoom": Play(File("combat/hit_boom_1"), 0.9f); Play(File("briggs/rocks"), 0.5f); break;
                    case "briPack": Play(File("briggs/rocks"), 0.6f, 1.2f); break;
                    case "briPit": Play(File("briggs/rocks"), 0.7f, 0.85f); break;
                    case "briStomp": Play(File("briggs/slam"), 0.6f); break;
                    case "cartWreck": Play(File("briggs/crash"), 0.9f); break;
                    case "cartTurn": Play(File("briggs/brake"), 0.55f); break;
                    case "cartJump": Play(File("briggs/clang"), 0.45f, 1.25f); break;
                    case "boulderOff": Play(File("briggs/slam"), 0.45f + 0.4f * (float)e.level, 1.15f - 0.25f * (float)e.level); break;
                    case "cargoOut": Play(File("briggs/heave"), 0.7f); Play(File("briggs/clack"), 0.5f); break;
                    case "burst" when e.id == "mineCart": Play(File("briggs/crash"), 0.85f); break;
                    case "burst" when e.id == "boulder" || e.id != null && e.id.StartsWith("slide"): Play(File("briggs/shatter"), e.id == "boulder" || e.id == "slideBig" ? 0.85f : 0.4f); break;
                    // Finn: water (his moves' own sounds are in finn.json)
                    case "finWet": Play(Variant("finn/wet"), 0.4f); break;
                    case "finGulp": Play(File("finn/gulp"), 0.8f, 1.1f - 0.25f * (float)e.level); break;
                    case "finHop": Play(File("finn/jump"), 0.6f); Play(Variant("finn/wet"), 0.5f); break;
                    case "finBreak": Play(File("finn/pop"), 0.8f); break;
                    case "puddle" when e.id == SimWorld.Pool: Play(Variant("finn/wet"), 0.35f, 0.85f); break;
                    case "burst" when e.id != null && e.id.StartsWith("bubble"): Play(File("finn/burst"), 0.7f); break;
                    case "burst" when e.id == "wave" || e.id == "waveBreak" || e.id == "gulpShot": Play(File("finn/blast"), 0.55f, 1.1f); break;
                    // Kurenai: her copies, the second cut, her fire going out (her moves' own sounds are in kurenai.json)
                    case "kurPhantom": Play(File("kurenai/phantom"), 0.6f); break;
                    case "kurPetals": case "kurFox": Play(File("kurenai/dissolve"), 0.75f); break;
                    case "kurClone": Play(File("kurenai/dashCut"), 0.6f, 1.12f); break;
                    case "kurEcho": Play(File("kurenai/echo"), 0.5f); break;
                    case "kurMoonFull": Play(File("kurenai/moonFull"), 0.8f); break;
                    case "kurMoon": Play(File(e.level >= 1 ? "kurenai/moonWhole" : "kurenai/release"), e.level >= 1 ? 0.95f : 0.55f + 0.3f * (float)e.r, e.level >= 1 ? 1 : 1.18f - 0.22f * (float)e.r); break;
                    case "kurGhost": Play(File("kurenai/ghostOut"), 0.8f); break;
                    case "kurGhostOut": Play(File("kurenai/ghostIn"), 0.6f); break;
                    case "kurSwap": Play(File("kurenai/ghostSwap"), 0.75f); break;
                    case "kurNoGhost": Play(File("kurenai/ghostNone"), 0.5f); break;
                    case "kurGhostCut": Play(File(e.id != null && e.id.EndsWith("smash") ? "kurenai/ghostBig" : "kurenai/ghostCut"), 0.55f, 0.95f + 0.1f * UnityEngine.Random.value); break;
                    case "kurSpiritOut": Play(File("kurenai/out"), 0.6f); break;
                    // Morana: her mask, her tank, what her gas and resin do (her moves' own sounds are in morana.json)
                    case "morMask": Play(File("morana/maskOff"), 0.85f); break;
                    case "morHover": Play(File("morana/wings"), 0.4f, 1.1f); break;
                    case "morDry": Play(File("morana/dry"), 0.6f); break;
                    case "morResin": Play(File("morana/glob"), 0.65f, 1.1f - 0.08f * (float)e.level); break;
                    case "gasTick": Play(File("morana/sizzle"), 0.18f, 0.9f + 0.2f * UnityEngine.Random.value); break;
                    case "choke": Play(File("morana/choke"), 0.75f); break;
                    case "gasBlow": Play(File("morana/ignite"), 0.6f, 0.95f + 0.1f * UnityEngine.Random.value); break;
                    case "gasClear": Play(File("morana/clear"), 0.35f); break;
                    case "morBurst": Play(File("morana/burst"), 1); break;
                    case "explode" when e.id == "goo": Play(File("morana/goo"), 0.8f, 0.95f + 0.1f * UnityEngine.Random.value); break;
                    // Jackpot: his dice, his slot machine and what it pays (his moves' own sounds are in jackpot.json)
                    case "diceLand": Play(Variant("jackpot/dieLand"), 0.7f); Play(File(e.level <= 5 ? "jackpot/lose" : "jackpot/ding"), e.level <= 5 ? 0.4f : 0.5f, e.level >= 9 ? 1.25f : 1); break;
                    case "dicePop": Play(File("jackpot/dicePop"), 0.8f); break;
                    case "cardDealt": Play(File("jackpot/dealt"), 0.6f, e.shot >= 52 ? 0.75f : 1.15f - 0.02f * (e.shot % 13)); break;
                    case "jokerGrab": Play(File("jackpot/joker"), 0.9f); break;
                    case "jokerLetGo": Play(File("jackpot/dicePop"), 0.8f, 0.85f); break;
                    case "slotSpin": Play(File("jackpot/reels"), 0.6f); break;
                    case "slotPays": Play(File("announcer/jackpot"), 0.8f); break;
                    case "junkOn": Play(File("jackpot/take"), 0.6f); break;
                    case "junkWorn": Play(File("jackpot/worn"), 0.4f); break;
                    case "junkGone": Play(File("jackpot/broken"), 0.75f); break;
                    case "brollyUp": Play(File("jackpot/open"), 0.6f); break;
                    case "jackGust": case "jackGustUp": Play(File("jackpot/gust"), 0.7f); break;
                    // Cairn: his crystal (his moves' own sounds are in cairn.json)
                    case "crystalHit": Play(Variant("cairn/crunch"), 0.35f + 0.55f * (float)e.level, 1.15f - 0.25f * (float)e.level); break;
                    case "crystalLost": Play(File("cairn/lost"), 0.3f + 0.02f * (float)e.dmg); break;
                    case "crystalFull": Play(File("cairn/full"), 0.45f); break;
                    case "platingOff": Play(File("cairn/platingOff"), 0.6f); break;
                    case "barrage": Play(File("cairn/volley"), 0.7f, 0.95f + 0.1f * (float)Math.Abs(e.dx)); break;
                    case "bounce" when e.id == "shard": Play(File("cairn/bounce"), 0.75f); break;
                    // Maverick: his bombs (his moves' own sounds are in maverick.json)
                    case "explode" when e.id == "bombBurst" || e.id == "carpetBurst" || e.id == "diveBurst": Play(File("maverick/boom"), e.id == "carpetBurst" ? 0.8f : 0.65f, 0.94f + 0.12f * UnityEngine.Random.value); break;
                    case "explode" when e.id == "warheadBurst": Play(File("maverick/nuke"), 0.9f, 1.15f); break;
                    case "mavReload": Play(File("maverick/load"), 0.4f, 0.9f + 0.06f * (float)e.level); break;
                    case "mavGlide": Play(File("maverick/glide"), 0.4f); break;
                    case "landBurst" when e.id == "bomb" || e.id == "bombLob" || e.id == "carpetBomb": break;
                    case "crnChips": Play(Variant("cairn/chip"), 0.5f); break;
                    case "projectileHitWall" when e.port >= 0 && e.port < w.fighters.Count && w.fighters[e.port].charId == "cairn": Play(File("cairn/break"), 0.65f); break;
                    // Scourge: iron and chain, powder, ink, seawater, and the Kraken
                    case "scourgeScuff": Play(Variant("scourge/scuff"), 0.35f); break;
                    case "scourgeSlap": Play(Variant("scourge/slap"), 0.45f); break;
                    case "anchorScrape": Play(File("scourge/scrape"), 0.45f); break;
                    case "anchorSlam": Play(File("scourge/slam"), 0.9f); break;
                    case "anchorCannon": Play(File("scourge/cannon"), 0.85f); Play(File("scourge/chain_out"), 0.4f); break;
                    case "flintlock": Play(File("scourge/flintlock"), 0.8f); break;
                    case "anchorLodge": Play(File("scourge/lodge"), 0.75f); break;
                    case "anchorLoose": Play(File("scourge/loose"), 0.5f); break;
                    case "anchorCall": Play(File("scourge/chain_in"), 0.5f); break;
                    case "anchorHome": Play(File("scourge/home"), 0.5f); break;
                    case "chainTaut": Play(File("scourge/chain_taut"), 0.6f); break;
                    case "haulGo": Play(File("scourge/heave"), 0.6f); Play(File("scourge/chain_in"), 0.4f, 1.15f); break;
                    case "projectile" when e.id == "anchorLob" || e.id == "anchorFling" || e.id == "anchorUp" || e.id == "anchorSling": Play(File("scourge/chain_out"), 0.4f); break;
                    case "anchorShine": Play(File("scourge/shine"), 0.5f); break;
                    case "camouflage": Play(File("scourge/camouflage"), 0.5f); break;
                    case "bootWater": Play(File("scourge/pour"), 0.5f); break;
                    case "bootJunk": Play(File("scourge/plop"), 0.5f); break;
                    case "inkJet": case "inked": Play(File("scourge/ink"), e.type == "inked" ? 0.45f : 0.7f); break;
                    case "inkOff": Play(File("scourge/ink_off"), 0.35f); break;
                    case "regenOn": Play(File("scourge/regen"), 0.35f); break;
                    case "kraken": Play(File("scourge/kraken_rise"), 0.95f); Play(File("scourge/kraken_roar"), 0.7f, 0.9f); break;
                    case "krakenReach": Play(File("scourge/kraken_reach"), 0.6f); break;
                    case "krakenSlap": Play(File("scourge/kraken_slam"), 1f); break;
                    case "krakenEnd": Play(File("scourge/kraken_roar"), 0.6f, 0.8f); break;
                    case "seaCaught": Play(File("scourge/splash_big"), 0.8f); break;
                    case "seaStruggle": Play(Variant("scourge/splash"), 0.4f); break;
                    case "seaFree": Play(File("scourge/splash_big"), 0.6f, 1.2f); break;
                    // Kaiser: his bark, his goggles, the Marks, his gear and his drone
                    case "kaiserBark": case "kaiserBarkUp": Play(Variant("kaiser/bark"), 0.9f); break;
                    case "reconOn": Play(File("kaiser/nvg_on"), 0.6f); break;
                    case "reconOff": Play(File("kaiser/nvg_off"), 0.6f); break;
                    case "marked": Play(File("kaiser/mark"), 0.55f); break;
                    // Koko's blasters changing hands: a clack onto the grips, the catch going home
                    case "stanceHands": Play(File("kaiser/charge_stick"), 0.7f, 1.25f); Play(File("kaiser/baton"), 0.45f, 1.3f); break;
                    case "stanceArms": Play(File("kaiser/charge_stick"), 0.7f, 1.0f); break;
                    case "batonOut": Play(File("kaiser/baton"), 0.5f); break;
                    case "chargeStuck": Play(File("kaiser/charge_stick"), 0.7f); break;
                    case "droneOn": Play(File("kaiser/drone_up"), 0.5f); break;
                    case "droneShot": Play(File("kaiser/drone_shot"), 0.7f); break;
                    case "droneOff": Play(File("kaiser/drone_off"), 0.45f); break;
                    case "projectile" when e.id == "k9Flashbang": Play(File("kaiser/pin"), 0.5f); break;
                    case "explode" when e.id == "flashBurst": Play(File("kaiser/flashbang"), 0.7f); break;
                    case "turretShot": Play(File(e.id == "brShotHeal" ? "brotato/smg" : "brotato/pistol"), 0.45f, e.id == "brShotHeal" ? 1.3f : 1f); break;
                    case "fragileBreak": Play(File("combat/hit_boom_1"), e.id == "brPlank" ? 0.9f : 0.5f, e.id == "brPlank" ? 1f : 1.4f); break;
                    case "usesBack": if (w.fighters[e.port].charId == "brotato") Play(File("brotato/level_up"), 0.6f); break;
                    case "landBurst" when e.id == "brPlank": Play(File("combat/hit_boom_1"), 0.9f); break;
                    // hits, shield hits, swings, launches and knockdowns: CombatAudio
                    case "parry": Play(parry, 0.6f); break;
                    case "clank": Play(clank, 0.6f); break;
                    case "counter": Play(parry, 0.5f, 0.8f); break;
                    case "ko":
                        Play(ko, 1f);
                        Play(File("combat/shield_break_1"), 0.5f); // (the arena's edge breaking: EffectsView.Barrier.cs)
                        // Announcer B: KNOCKOUT! for a stock lost, ELIMINATED! for the last one (one call, never both)
                        if (e.port >= 0 && e.port < w.fighters.Count && w.fighters[e.port].outAt == w.frame) { elimFrame = w.frame; Announce("eliminated"); }
                        else Announce("knockout");
                        break;
                    // the GAME RULES (sounds/rules: tools/sounds/make_rules_sounds.py): the Surge Meter full / lost, a Circuit
                    // Breaker (its cinematic's sound; the announcer doesn't call it), time's up, Sudden Death
                    case "surgeReady": Play(File("rules/surge_ready"), 0.7f); break;
                    case "surgeLost": Play(File("rules/surge_lost"), 0.55f); break;
                    // the Surge Meter's bars (Meter.cs): one more filled, an amplified special, a 2-bar break
                    case "surgeBar": Play(File("rules/surge_ready"), 0.35f, 0.8f + 0.1f * (float)e.dx); break;
                    case "chase": Play(File("rules/surge_ready"), 0.3f, 1.35f); break; // (an off-stage hit: their jump is back)
                    case "amplify": Play(File("rules/breaker_call"), 0.55f, 1.3f); break;
                    case "meterBurst": Play(File("rules/breaker"), 0.6f, 1.4f); break;
                    // the placeholder's blast, or a fighter's own Circuit Breaker's call-out sting (its own sounds are its move's)
                    case "breaker": Play(File(e.id != null ? "rules/breaker_call" : "rules/breaker"), 1f); break;
                    case "slowmo": Play(File("rules/slowmo"), 0.9f); break;           // a cutscene's catch: the match slowing...
                    case "breakerScene": Play(File("rules/scene_cut"), 0.8f); break; // ...and the cut to its cutscene
                    case "timeUp": Play(File("rules/time_up"), 0.8f); break;
                    case "suddenDeath": Announce("sudden_death"); break;
                    case "duoBurst": Play(File("combat/hit_boom_1"), 0.95f); Play(File("po_belly"), 0.7f, 0.8f); break; // (Yellow bursting: a boom and a wet thump)
                    case "shieldBreak": if (File("combat/shield_break_1") == null) Play(shieldBreak, 0.8f); break; // (CombatAudio's shatter, when it's there)
                    case "grab": if (File("move/grab_catch_1") == null) Play(grab, 0.6f); break; // (CombatAudio's catch, when it's there)
                    // breakable glass (Titans Tower: Inside's windows): a slam cracks it, the last one smashes it
                    // Home-Run's bag, Arcade's champion
                    case "bagAway": Play(File("combat/shield_break_1"), 0.9f); Play(File("combat/hit_boom_2"), 0.8f); Play(File("combat/launch_blowaway_l_1"), 0.8f); Play(File("crowd/big_hit_crowd_roar"), 0.7f); break;
                    case "bagWall": Play(File("combat/shield_hit_1"), 0.6f, 1.15f); break;
                    case "bagBounce": Play(Variant("combat/land_thud"), Mathf.Clamp(0.35f + 0.012f * (float)e.kb, 0.35f, 0.9f), 0.9f); break;
                    case "bagTime": Play(File("ui/stamp"), 0.8f); break;
                    case "bossRage": Play(File("combat/hit_boom_1"), 0.8f, 0.8f); Play(File("combat/charge_1"), 0.7f, 0.7f); Play(File("crowd/clear_launch_gasp"), 0.7f); break;
                    case "bossDown": Play(File("combat/hit_boom_1"), 1f, 0.7f); Play(File("crowd/knockout_crowd_roar"), 0.8f); break;
                    case "glassCrack": Play(File("combat/hit_crack_" + (1 + (int)e.level % 3)), 0.9f); break;
                    case "glassShatter": Play(File("jack/jar_shatter"), 1f); Play(File("combat/shield_break_1"), 0.75f); break;
                    case "sugarCarWarning": Play(File("stage/car_horn"), 0.55f, 1.3f); break; // (a Sugar Rush kart coming: a higher, toy horn)
                    case "sugarCarHit": Play(File("stage/car_pass"), 0.8f, 1.2f); Play(File("combat/hit_boom_1"), 0.6f); break;
                    case "spCarHorn": Play(File("stage/car_horn"), 0.8f); break;   // (South Park Elementary's street car coming)
                    case "spCarHit": Play(File("stage/car_pass"), 0.9f); Play(File("combat/hit_boom_1"), 0.7f); break;
                    case "roofBreak": Play(File("stage/roof_break"), 1f); break; // (smashed through a closed box's roof)
                    case "perryImpactKO": Play(File("combat/hit_boom_1"), 1f); Play(File("stage/vent_in"), 0.8f); break; // (Perry's Lair: a KO slam into its wall / roof)
                    case "land": if (e.heavy && File("move/land_1") == null) Play(land, 0.5f); break; // (CombatAudio.Moves.cs)
                    case "quake": Play(hitHeavy, 0.8f, 0.7f); break;
                    case "sfx": if (e.id != null) Play(Variant(e.id), 0.9f); break;
                    // a Mr. Meeseeks popping out of Rick's box: one of their lines, if any are recorded (sounds/rick/meeseeks_<n>.wav;
                    // none: silent, their speech bubbles carry it: ProjectilesView.Rick.cs)
                    case "projectile" when e.id == "meeseeks": if (VariantIfAny("rick/meeseeks") is AudioClip mc) Play(mc, 0.75f); break;
                    case "projectile" when e.id == "billLaser": Play(File("breaker/bill_laser"), 0.6f); break; // (Bill's final form's eye)
                    // Cuphead's giant (Sim/Engine/Giant.cs): its lobbers, hits on it, its head off, its punches, beaten, him back
                    case "projectile" when e.id == "giantLobber": Play(File("breaker/cup_lob"), 0.55f); break;
                    case "giantHit": Play(File("breaker/cup_hit"), 0.7f); break;
                    case "giantHead": Play(File("breaker/cup_head"), 0.9f); break;
                    case "giantPunch": Play(File("breaker/cup_punch"), 1f); break;
                    case "giantBeaten": Play(File("breaker/cup_beaten"), 1f); break;
                    case "giantBack": Play(File("breaker/cup_blip"), 0.8f); break;
                    case "swarmCrash": Play(File("breaker/bm_crash"), 1f); break; // Baymax's microbot swarm crashing down (Swarm.cs)
                    case "projectile" when e.id == "billFire": if (UnityEngine.Random.value < 0.3f) Play(File("breaker/bill_fire"), 0.35f); break;
                    case "itemBreak": if (e.id == "wrkart") Play(File("wreckitralph/kart_crash"), 0.9f); break; // Ralph's loose kart smashed
                    case "studs": StudChime(w, e); break; // the Lego man earning studs
                    case "studsSpent": Play(File("lego_brick"), 0.7f); break; // ...paying for a brick he's building (nothing if he can't)
                    case "craft": Play(File("lego_build"), 0.85f); break;     // ...and a piece of gear built
                    case "copied": Play(File("crew_task_complete"), 0.6f); break; // the crewmate has a new ability to replay
                    case "burst": // Wreck-It Ralph's cola geyser going off; Jack's jar of dirt bursting into its dust cloud
                        if (e.id == "geyser") Play(File("wreckitralph/geyser"), 0.9f);
                        else if (e.id == "dustCloud") { Play(File("jack/jar_shatter"), 0.85f); Play(File("jack/dust"), 0.6f); }
                        else if (e.id == "rocketBlast") Play(File("masterchief/rocket_boom"), 1f); // Master Chief's rocket going off
                        else if (e.id == "plasmaStuck") Play(File("masterchief/plasma_stick"), 0.85f); // ...his plasma grenade stuck on someone
                        else if (e.id == "plasmaBlast") Play(File("masterchief/plasma_blast"), 1f);    // ...and going off
                        break;
                    // Jack Sparrow: the pistol reloaded, the jar breaking on the floor, the kraken, people slipping on his sand / peel /
                    // coconut, the curse
                    case "reload": Play(File("jack/reload"), 0.8f); break;
                    case "spill":
                        if (e.id == "sand") Play(File("jack/jar_shatter"), 0.85f);
                        else if (e.id == "water") Play(File("stage/splash"), 0.8f); // Club Penguin's water balloon
                        break;
                    // Club Penguin's elements on the people he hits: set on fire, soaked, a soaked landing splashing
                    case "burning": Play(File("combat/mat_fire_1"), 0.7f); break;
                    case "soaked": Play(File("stage/splash"), 0.6f); break;
                    case "wetSplash": Play(File("stage/splash"), 0.75f); break;
                    case "rareBurst": if (e.id == "kraken") Play(File("jack/kraken"), 0.95f); break;
                    // (a slip: CombatAudio.Moves.cs)
                    case "trip": Play(Variant("combat/hit_kick"), 0.8f); break;
                    case "cursed": Play(File("jack/curse"), 0.7f); break;
                    // Master Chief: his Overshield coming up (the four-beep recharge chime), a light hit rippling off it, it failing
                    // (a crackle and the alarm); the bubble shield going up and something breaking on it
                    case "overshieldOn": Play(File("masterchief/overshield_on"), 0.85f); break;
                    case "overshieldOff": Play(File("masterchief/overshield_off"), 0.8f); break;
                    case "armor": if (e.id == "overshield") Play(File("masterchief/overshield_hit"), 0.7f); break;
                    case "domeLand": Play(File("masterchief/bubble_up"), 0.85f); break;
                    case "domeBlock": Play(File("masterchief/dome_block"), 0.75f); break;
                    // Jake: his Super Sneakers wearing off (a power-down whirr)
                    case "sneakersOff": Play(File("jake/sneakers_off"), 0.7f); break;
                    // Aang's Water Parry (the ring rising, a catch, the push back), earth spikes cracking up, the air thrust, the
                    // fire kick's flame
                    case "parryOn": Play(File("combat/mat_water_1"), 0.55f, 1.1f); break;
                    case "waterBlob": Play(File("combat/mat_water_2"), 0.5f, 0.8f); break; // (Aang drawing the water up)
                    case "parryCatch": Play(File("combat/mat_water_2"), 0.7f); break;
                    case "parryRelease": Play(File("combat/mat_water_1"), 0.7f, 0.85f); break;
                    case "parryMiss": Play(File("stage/splash"), 0.7f, 1.1f); break; // (Aang's water splashing out of his hands)
                    case "parryFizzle": case "parryDrop": Play(File("combat/mat_water_2"), 0.4f, 1.25f); break;
                    case "spikeRise": Play(File("combat/mat_rock_" + (1 + (spikeSound++ & 1))), 0.6f); break;
                    case "airColumn": Play(File("combat/mat_wind_1"), 0.75f, 0.9f); break;
                    case "fireArc": Play(File("combat/mat_fire_1"), 0.6f, 1.1f); break;
                    case "cardGain": CardChime(w, e); break; // Cuphead winning a card (all five: a run of bells)
                    case "cardSpend": Play(File("cuphead/card_spend"), 0.7f); break;
                    // a sound that lasts as long as something does (Freddy's music box, until it opens)
                    case "sfxHold": if (e.id != null) Hold(e.port + ":" + e.id, File(e.id)); break;
                    case "sfxStop": if (e.id != null && held.TryGetValue(e.port + ":" + e.id, out var hs)) hs.Stop(); break;
                    case "pop": Play(File("freddy_pop"), 0.8f); break;
                    case "eat": Play(File("po_eat"), 0.8f); break;            // Po eating a dumpling
                    case "passOut": Play(File("po_snore"), 0.7f); break;      // ...and passing out
                    case "transform": Play(File("bb_morph"), 0.8f); break;
                    case "rawCode": Play(File("story/raw_code"), 0.85f); break; // story: a compacted fighter dissolving
                    // Terraria Guy's systems (Sim/Engine/Terraria.cs)
                    case "tgOre": Play(File(e.level > 0 ? "terraria/ore" : "terraria/mine"), 0.6f); break;
                    case "tgPlace": Play(File("terraria/place"), 0.6f); break;
                    case "tgBlockHit": Play(File("terraria/mine"), 0.4f, 0.8f); break;
                    case "tgBench": Play(File("terraria/place"), 0.6f, 0.8f); break;
                    case "tgBenchHit": Play(File("terraria/hatchet"), 0.4f, 0.8f); break;
                    case "tgBenchBreak": Play(File("terraria/bench_break"), 0.8f); break;
                    case "tgCraft": Play(File("terraria/craft"), 0.7f); break;
                    case "tgCraftNo": Play(File("terraria/place_bad"), 0.6f); break;
                    case "tgCrafted": Play(File("terraria/crafted"), 0.8f); break;
                    case "tgRepair": Play(File("terraria/repair"), 0.8f); break;
                    case "tgArmor": Play(File("terraria/armor"), 0.9f); break;
                    case "tgBreak": Play(File("terraria/tool_break"), 0.8f); break;
                    case "tgChestEarned": Play(File("terraria/reward"), 0.7f); break;
                    case "tgChestOpen": Play(File("terraria/reward"), 0.9f); break;
                    case "tgExhaust": if (e.port >= 0 && (int)(e.x * 7) % 3 == 0) Play(File("terraria/rocket_loop"), 0.25f); break;
                    case "tgRocketOff": Play(File("terraria/rocket_off"), 0.6f); break;
                    case "tgHeal": Play(File("terraria/heal"), 0.5f); break;
                    case "tgStick": case "tgPass": Play(File("terraria/grenade"), 0.6f, 1.2f); break;    // a dev character swap (Beast Boy's animals: GameLoop.MorphPuff)
                    case "barrierOn": Play(File("buzz_shield"), 0.7f); break; // Buzz's shield gadget
                    case "barrierBreak": Play(shieldBreak, 0.7f); break;
                    case "unmask": case "partOff": Play(clank, 0.6f, 0.8f); Play(hitMedium, 0.5f, 0.7f); break; // a piece of Freddy's costume clattering off
                    // Mr. Monopoly: his houses plop down (the hotel slams down on them), his tokens clink as they hop,
                    // a Chance card rings up, and the Reading Railroad comes through
                    case "houseDrop": Play(File("mm_plop"), 0.7f, 0.9f + 0.06f * (float)e.level); break;
                    case "hotelDrop": Play(File("mm_hotel"), 0.85f); break;
                    case "houseKick": Play(File("mm_plop"), 0.4f, 0.7f); break;
                    case "tokenHop": Play(File("mm_token"), 0.35f); break;
                    case "tokenPick": case "tokenReady": Play(File("mm_token"), 0.5f, 1.2f); break;
                    case "chanceCard":
                        Play(File("mm_kaching"), 0.8f);
                        if (e.id == "railroad") Play(File("mm_choochoo"), 0.8f);
                        break;
                }
            }
        }
    }
}
