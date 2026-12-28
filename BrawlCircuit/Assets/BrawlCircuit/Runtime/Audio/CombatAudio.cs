// =============================================================================
// CombatAudio.cs - the fight's impact, swing, shield, launch and landing sounds,
// for every fighter (player or CPU) alike: nothing in it knows any character.
//
//  * Sounds: StreamingAssets/sounds/combat/<category>_<n>.wav, every variation
//    of a category loaded at startup (Sfx loads all the game's WAVs). Add more
//    variations, or new categories a hitfx.json profile can name, by dropping
//    files in. A core category with no files falls back to Sfx's synthesized
//    hit sounds, so a missing file never means silence.
//  * Impacts play on the tick the sim confirms the hit (the "hit" event: the
//    same tick the hitstop starts and the spark appears), never on a miss. One
//    sound per attack per tick, however many hitboxes or victims it touched;
//    at most maxImpactsPerTick (the strongest) when hits pile up.
//    ImpactPlan picks the layers from the hit's measured strength (HitFx).
//  * Swings play hit or miss, a couple of frames before each strike of a move
//    (its hitboxes' first frames, a projectile's release), timed by the move's
//    own frames so they line up with its animation.
//  * Launch whooshes start when the knockback does (the "launch" event, as the
//    hitstop ends); thuds and dust come with knockdowns, bounces, wall hits.
//  * Variation: a different file each time (never the same one twice in a
//    row), random pitch / volume within a small range, and pitch creeping up
//    with each hit of a combo.
//  * The fighters' own voices (voice/<character>_<what>_<n>.wav): an effort sound as a move strikes
//    (grunt; gruntHeavy for a smash, a charged move or a big hit), a cry when hit (damage: the first hit
//    of a combo only; damageHeavy for a heavy hit, else damage), a bigger one when launched (launch, else
//    damageHeavy, else damage), one going out (ko). Which bank and how loud: VoicePolicy (a duo's partner has its own
//    bank, and is ducked under its leader's voice). A fighter's
//    voice sounds never overlap each other (a new one cuts his last), stay quiet while he says a line
//    (VoiceLines), and a launch or KO cry cuts his line short instead. No bank, no sound: a fighter
//    without one (or in a form without one, or playing a copied move) stays silent, never borrowing
//    another fighter's voice.
//  * Playback: a fixed pool of AudioSources (no creating / destroying during
//    play), a cap per category, priority stealing when the pool is full, and
//    sounds scheduled on the audio clock by sim tick, so their spacing doesn't
//    depend on the frame rate. The listener's MixLimiter catches peaks.
// Reads the sim; never changes it.
// =============================================================================
using System.Collections.Generic;
using System.Linq;
using BrawlCircuit.Feel;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.Audio
{
    public partial class CombatAudio
    {
        class Voice
        {
            public AudioSource src;
            public string category;
            public int priority;
            public double start, end;
            public int port = -1; // a fighter's own voice sound: whose (-1: anything else)
        }

        // Every sound as it starts (clip, loudness, pitch, its time on the audio clock): the speed test's sounds=<file> list.
        public static System.Action<string, float, float, double> heard;

        readonly Voice[] voices;
        readonly Dictionary<string, List<AudioClip>> bank = new Dictionary<string, List<AudioClip>>();
        readonly Dictionary<string, int> lastPick = new Dictionary<string, int>();
        readonly Sfx sfx;
        readonly System.Func<AudioTuning> tuning;
        readonly System.Random rng = new System.Random(11);
        readonly List<SoundLayer> layers = new List<SoundLayer>();
        public float volume = 1; // the player's Effects x Hit Sounds volumes (GameLoop.ApplySound)
        public VoiceLines lines; // the fighters' spoken lines: their grunts give way to them

        public CombatAudio(GameObject host, Sfx sfx, System.Func<AudioTuning> tuning)
        {
            this.sfx = sfx;
            this.tuning = tuning;
            var go = new GameObject("Combat Audio");
            go.transform.SetParent(host.transform, false);
            voices = new Voice[Mathf.Clamp(tuning().voices, 8, 64)];
            for (int i = 0; i < voices.Length; i++)
            {
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0;
                voices[i] = new Voice { src = src };
            }
            // combat/<category>_<n>.wav, and the fighters' own voices: voice/<character>_<what>_<n>.wav
            // (naruto_grunt_1, naruto_jump_1...)
            foreach (var (id, clip) in sfx.Loaded("combat/").Concat(sfx.Loaded("voice/")))
            {
                string name = id.Substring(id.IndexOf('/') + 1);
                int us = name.LastIndexOf('_');
                string cat = us > 0 && int.TryParse(name.Substring(us + 1), out _) ? name.Substring(0, us) : name;
                if (!bank.TryGetValue(cat, out var list)) bank[cat] = list = new List<AudioClip>();
                list.Add(clip);
            }
            // every fighter's own gear and powers, and moving about: by folder and name (move/jump, darwin/pulse: CombatAudio.Moves.cs)
            foreach (var (id, clip) in sfx.Loaded(""))
            {
                if (id.StartsWith("combat/") || id.StartsWith("voice/") || id.IndexOf('/') < 0) continue;
                int us = id.LastIndexOf('_');
                string cat = us > 0 && int.TryParse(id.Substring(us + 1), out _) ? id.Substring(0, us) : id;
                if (!bank.TryGetValue(cat, out var list)) bank[cat] = list = new List<AudioClip>();
                list.Add(clip);
            }
            foreach (var list in bank.Values) list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        }

        public bool Has(string category) => bank.ContainsKey(category) || sfx.Fallback(category) != null;
        public int Variations(string category) => bank.TryGetValue(category, out var l) ? l.Count : 0;
        public IEnumerable<string> Categories => bank.Keys;

        // --- Playback ---------------------------------------------------------------------------------
        AudioClip Pick(string category)
        {
            if (!bank.TryGetValue(category, out var list) || list.Count == 0) return sfx.Fallback(category);
            if (list.Count == 1) return list[0];
            lastPick.TryGetValue(category, out int last);
            int i = rng.Next(list.Count - 1);
            if (i >= last) i++; // never the one that played last
            lastPick[category] = i;
            return list[i];
        }

        SoundCategoryTuning CategoryTuning(string category)
        {
            var list = tuning().categories;
            if (list == null) return null;
            for (int i = 0; i < list.Count; i++) if (list[i] != null && list[i].category == category) return list[i];
            return null;
        }

        Voice Acquire(string category, int priority, double now)
        {
            var t = tuning();
            // one category can't take the whole pool: past its cap, its oldest copy makes way
            Voice oldestSame = null;
            int same = 0;
            foreach (var v in voices)
                if (v.end > now && v.category == category)
                {
                    same++;
                    if (oldestSame == null || v.start < oldestSame.start) oldestSame = v;
                }
            if (same >= t.maxVoicesPerSound && oldestSame != null) return oldestSame;
            foreach (var v in voices) if (v.end <= now && !v.src.isPlaying) return v;
            // full: cut the least important, oldest sound (never a more important one than this)
            Voice steal = null;
            foreach (var v in voices)
                if (v.priority <= priority && (steal == null || v.priority < steal.priority || (v.priority == steal.priority && v.start < steal.start))) steal = v;
            return steal;
        }

        // A sound on the audio clock: tickInFrame (0, 1, 2...: which of this frame's sim ticks it belongs to) keeps sounds
        // from ticks run together in one frame as far apart as the ticks were, whatever the frame rate.
        public void Play(string category, float vol, float pitch, int priority, int tickInFrame, bool jitter = true, float delay = 0, int port = -1)
        {
            var clip = Pick(category);
            if (clip == null) return;
            var t = tuning();
            var ct = CategoryTuning(category);
            if (ct != null) { vol *= ct.volume; pitch *= ct.pitch; }
            if (jitter)
            {
                vol *= 1 + ((float)rng.NextDouble() * 2 - 1) * t.volumeJitter;
                bool one = bank.TryGetValue(category, out var takes) && takes.Count == 1; // (only one recording of it: varied twice as much)
                pitch *= 1 + ((float)rng.NextDouble() * 2 - 1) * t.pitchJitter * (one ? 2 : 1);
            }
            vol = Mathf.Clamp01(vol * t.master * volume);
            if (vol < 0.005f) return;
            double now = AudioSettings.dspTime;
            var v = Acquire(category, priority, now);
            if (v == null) return;
            double when = now + 0.004 + tickInFrame / 60.0 + delay;
            v.src.Stop();
            v.src.clip = clip;
            v.src.volume = vol;
            v.src.pitch = Mathf.Clamp(pitch, 0.4f, 2.5f);
            v.src.PlayScheduled(when);
            heard?.Invoke(clip.name, vol, v.src.pitch, when);
            v.category = category;
            v.priority = priority;
            v.port = port;
            v.start = when;
            v.end = when + clip.length / v.src.pitch;
        }

        void PlayLayers(List<SoundLayer> list, int tickInFrame, float extraVol = 1, float extraPitch = 1)
        {
            foreach (var l in list) Play(l.category, l.volume * extraVol, l.pitch * extraPitch, l.priority, tickInFrame, true, l.delay);
        }

        public void StopAll()
        {
            foreach (var v in voices) { v.src.Stop(); v.end = 0; v.category = null; v.port = -1; }
        }

        // Stop a fighter's own voice sounds (a grunt, a cry): his next one, or a line of his, takes over.
        public void CutVoice(int port)
        {
            if (port < 0) return;
            foreach (var v in voices)
                if (v.port == port) { v.src.Stop(); v.end = 0; v.port = -1; }
        }

        // A fighter's own voice sound (OwnSound's category). Ordinary ones (efforts, cries) give way to a line he's
        // saying; a big one (a launch, a KO) cuts the line instead. Either way it replaces his last voice sound.
        // A duo's partner (Yellow) under its leader: quieter while the leader's voice sound has just started
        // (VoicePolicy.DuoScale), so the two never shout over each other at full volume.
        void PlayOwn(int port, string category, float vol, int priority, int tickInFrame, bool big, float delay = 0)
        {
            if (category == null) return;
            if (!big && lines != null && lines.Talking(port)) return;
            if (big) lines?.Cut(port);
            CutVoice(port);
            double now = AudioSettings.dspTime;
            var f = world != null && port >= 0 && port < world.fighters.Count ? world.fighters[port] : null;
            if (f != null && f.duoSecond && f.duoMate >= 0)
                vol *= VoicePolicy.DuoScale(true, ownStarted.TryGetValue(f.duoMate, out double at) ? now - at : double.NaN);
            ownStarted[port] = now;
            Play(category, vol, 1, priority, tickInFrame, true, delay, port);
        }

        SimWorld world; // (this tick's)
        readonly Dictionary<int, double> ownStarted = new Dictionary<int, double>(); // port -> when its last voice sound started

        // --- Per tick -------------------------------------------------------------------------------------
        readonly Dictionary<int, (int frame, int count)> combos = new Dictionary<int, (int, int)>();

        int Combo(int victim, int frame)
        {
            combos.TryGetValue(victim, out var c);
            int n = c.frame > 0 && frame - c.frame <= tuning().comboWindowFrames ? c.count + 1 : 0;
            combos[victim] = (frame, n);
            return n;
        }

        readonly List<HitRecord> group = new List<HitRecord>();

        // hits: this tick's landed hits, measured (CombatFeel.Measure)
        // The VFX arena's previews: a hit's impact layers as a fight would play them for it (a single victim, no combo), a
        // hit on a shield.
        public void PreviewImpact(AttackInfo info, string victimBody = null)
        {
            ImpactPlan.Build(info, victimBody, 0, 1, tuning(), layers);
            PlayLayers(layers, 0);
        }

        public void PreviewShield(double dmg, HitFxEntry fx)
        {
            ImpactPlan.Shield(dmg, fx, tuning(), layers);
            PlayLayers(layers, 0);
        }

        public void OnTick(SimWorld w, List<HitRecord> hits, int tickInFrame)
        {
            world = w;
            var t = tuning();
            // Impacts: one per attack (attacker + move) per tick, its strongest hit, fuller for every extra victim
            HitFx.GroupImpacts(hits, t.maxImpactsPerTick, group);
            for (int i = 0; i < group.Count; i++)
            {
                var h = group[i];
                var victim = h.e.port >= 0 && h.e.port < w.fighters.Count ? w.fighters[h.e.port] : null;
                int combo = Combo(h.e.port, w.frame);
                ImpactPlan.Build(h.info, HitFx.Body(victim?.charId), combo, h.victims, t, layers, StrikeOf(w, h.e, h.info));
                bool armor = h.e.type == "armor"; // taken without flinching: the same hit, a little muffled
                PlayLayers(layers, tickInFrame, armor ? 0.8f : 1, armor ? 0.9f : 1);
            }

            foreach (var h in hits)
            {
                var e = h.e;
                // the hit cries out (voice/<character>_damage, a different one each time): the first hit of a combo only;
                // sent flying, a bigger cry (_launch, else _damage) that can take over from the ordinary one
                if (e.type == "hit" && e.port >= 0 && e.port < w.fighters.Count)
                {
                    bool hurtOk = !lastHurt.TryGetValue(e.port, out int was) || w.frame - was >= HurtGap; // (never cried yet: fine)
                    bool firstOfCombo = !combos.TryGetValue(e.port, out var cc) || cc.count == 0 || cc.frame != w.frame;
                    if (h.info.launched)
                    {
                        bool launchOk = !lastLaunch.TryGetValue(e.port, out int wasLaunch) || w.frame - wasLaunch >= LaunchGap;
                        string c = OwnSound(w, e.port, VoicePolicy.HurtCategories(true, h.info.power));
                        if (c != null && launchOk)
                        {
                            lastHurt[e.port] = lastLaunch[e.port] = w.frame;
                            PlayOwn(e.port, c, tuning().swings * 0.95f, 3, tickInFrame, true, 0.02f);
                        }
                    }
                    else if (firstOfCombo && hurtOk)
                    {
                        // light / medium: _damage; a heavy hit: _damageHeavy (else _damage)
                        string c = OwnSound(w, e.port, VoicePolicy.HurtCategories(false, h.info.power));
                        if (c != null)
                        {
                            lastHurt[e.port] = w.frame;
                            PlayOwn(e.port, c, tuning().swings * (0.8f + 0.2f * (float)h.info.power), 2, tickInFrame, false, 0.02f);
                        }
                    }
                }
                // a finishing blow: a deep boom under the impact
                if (Feel.CombatFeel.IsFinisher(e, h.info) && Has("hit_finish")) Play("hit_finish", t.launches, 1, 3, tickInFrame);
                // it connected (a body, armour or a shield): that swing wasn't a miss
                if (e.attacker >= 0 && e.attacker < w.fighters.Count && swing.TryGetValue(e.attacker, out var ss))
                    ss.connected = w.fighters[e.attacker].moveInstance;
                switch (e.type)
                {
                    case "shieldHit":
                        ImpactPlan.Shield(e.dmg, h.info.fx, t, layers);
                        PlayLayers(layers, tickInFrame);
                        break;
                    case "barrierHit": // Buzz's gadget shield: the same hollow hit, higher and brighter
                        ImpactPlan.Shield(e.dmg, h.info.fx, t, layers);
                        PlayLayers(layers, tickInFrame, 0.9f, 1.2f);
                        break;
                }
            }

            foreach (var e in w.events)
            {
                switch (e.type)
                {
                    case "launch" when e.tumble:
                    {
                        // sent flying: the whoosh starts with the flight (as the hitstop ends). The blow-away sound by how far
                        // the launch will carry them, as Smash does it (by the launch, not their percent): a short tumble just
                        // whooshes, then small, medium, and large for a launch that's taking them out
                        double reach = Feel.HitFx.LaunchReach(e, w);
                        float k = Mathf.Clamp01((float)reach);
                        string blow = BlowawayFor(reach, Feel.HitFx.Lethal(e, w));
                        if (blow != null) Play(blow, t.launches * (0.7f + 0.25f * k), 1, 2, tickInFrame);
                        else Play("launch_whoosh", t.launches * (0.3f + 0.55f * k), 1.12f - 0.25f * k, 2, tickInFrame);
                        break;
                    }
                    case "knockdown": Play("land_thud", t.landings * 0.7f, 1, 2, tickInFrame); break;
                    case "shieldBreak": if (Has("shield_break")) Play("shield_break", t.launches, 1, 3, tickInFrame); break; // the shield shatters
                    case "bounce" when Ricochet(e.id): break; // (Koko's bullets skipping off the floor: no thud)
                    case "bounce":
                        Play("land_thud", t.landings * 0.75f, 1.12f, 2, tickInFrame);
                        Play("hit_thump", t.landings * 0.25f, 1.2f, 1, tickInFrame);
                        break;
                    case "wallBounce":
                    case "ceilingBounce":
                    {
                        float k = Mathf.Clamp01(((float)e.kb - 1) / 4f);
                        Play("land_thud", t.landings * (0.6f + 0.3f * k), 1.05f, 2, tickInFrame);
                        Play("hit_crack", t.landings * 0.3f * k, 0.9f, 1, tickInFrame);
                        break;
                    }
                    case "tech": Play("tech", t.landings * 0.6f, 1, 1, tickInFrame); break;
                    case "land": // a fighter's own landing (voice/<character>_land, a hard one: _landHeavy)
                    {
                        string c = (e.heavy ? OwnSound(w, e.port, "landHeavy") : null) ?? OwnSound(w, e.port, "land");
                        if (c != null) Play(c, t.landings * (e.heavy ? 0.7f : 0.5f), 1, 1, tickInFrame);
                        break;
                    }
                    case "airdodge": // ...its own dodge (voice/<character>_dodge)
                    {
                        string c = OwnSound(w, e.port, "dodge");
                        if (c != null) Play(c, t.swings * 0.7f, 1, 1, tickInFrame);
                        break;
                    }
                    case "ko": // ...and its own cry going out (voice/<character>_ko), over anything else he was saying
                    {
                        string c = OwnSound(w, e.port, "ko");
                        if (c != null) PlayOwn(e.port, c, t.launches * 0.9f, 3, tickInFrame, true);
                        else CutVoice(e.port);
                        break;
                    }
                    case "jump":
                    case "shorthop": // a fighter's own jump sound (voice/<character>_jump; in the air, its _djump if it has one)
                    {
                        bool air = e.port >= 0 && e.port < w.fighters.Count && w.fighters[e.port].jumpsUsed > 1;
                        string c = (air ? OwnSound(w, e.port, "djump") : null) ?? OwnSound(w, e.port, "jump");
                        if (c != null) Play(c, t.swings * (e.type == "jump" ? 0.85f : 0.7f), 1, 1, tickInFrame);
                        break;
                    }
                    case "cjHit": // a hit that spent an element (Club Penguin's Card-Jitsu mallet): that element bursts out of it
                    {
                        string el = e.id == "snow" ? "mat_ice" : "mat_" + e.id;
                        if (Has(el)) Play(el, t.layers * 0.7f, 1, 2, tickInFrame);
                        break;
                    }
                }
            }

            Swings(w, tickInFrame);
            Moves(w, tickInFrame);
            Clones(w, hits, tickInFrame);
            Squats(w, tickInFrame);
        }

        // A footstep (FighterView, as a foot comes down walking / running): the fighter's own step sound for that foot.
        public void Step(int port, string charId, bool left, bool running)
        {
            string c = charId + (left ? "_step_left" : "_step_right");
            if (bank.ContainsKey(c)) Play(c, tuning().landings * (running ? 0.55f : 0.4f), 1, 0, 0);
            else SharedStep(port, charId, running);
        }

        // A hand coming down in a run on all fours (step/<fighter>_hand). False: this fighter has no sound for it.
        public bool Hand(string charId, float vol)
        {
            string c = "step/" + charId + "_hand";
            if (!bank.ContainsKey(c)) return false;
            Play(c, MoveVolume * 0.8f * vol, 1, 0, 0);
            return true;
        }

        // A fighter's own voice / sound category for this (voice/<character>_<what>_<n>), null if it has none.
        // (Its bank's key: VoicePolicy.Key, a duo partner's own: Yellow never borrows Red's voice.)
        string OwnSound(SimWorld w, int port, string what)
        {
            if (port < 0 || port >= w.fighters.Count) return null;
            string c = VoicePolicy.Key(w.fighters[port]) + "_" + what;
            return bank.ContainsKey(c) ? c : null;
        }

        // The first of these categories the fighter's bank has.
        string OwnSound(SimWorld w, int port, string[] whats)
        {
            foreach (var what in whats)
                if (OwnSound(w, port, what) is string c) return c;
            return null;
        }

        // Crouching down (not coming back from a down tilt): the fighter's own squat sound (voice/<character>_squat).
        readonly Dictionary<int, FState> lastState = new Dictionary<int, FState>();

        void Squats(SimWorld w, int tickInFrame)
        {
            foreach (var f in w.fighters)
            {
                lastState.TryGetValue(f.port, out var was);
                lastState[f.port] = f.state;
                // a roll / spot dodge starting: the fighter's own (voice/<character>_roll, _dodge)
                if (f.state != was && (f.state == FState.ROLL || f.state == FState.TECH_ROLL || f.state == FState.GETUP_ROLL || f.state == FState.SPOT_DODGE))
                {
                    string d = (f.state == FState.SPOT_DODGE ? null : OwnSound(w, f.port, "roll")) ?? OwnSound(w, f.port, "dodge");
                    if (d != null) Play(d, tuning().swings * 0.7f, 1, 1, tickInFrame);
                }
                if (f.state != FState.CROUCH || was == FState.CROUCH || was == FState.ATTACK) continue; // (back from a down tilt: already down)
                string c = OwnSound(w, f.port, "squat");
                if (c != null) Play(c, tuning().landings * 0.6f, 1, 1, tickInFrame);
            }
        }

        // --- Shadow clones (projectiles drawn as their maker: Naruto's) -----------------------------------
        // An attacking clone that's gone without touching anyone missed: the strike whoosh, small.
        readonly Dictionary<int, (string charId, string id, int owner, double x, double y, bool hit)> clones = new Dictionary<int, (string, string, int, double, double, bool)>();
        readonly HashSet<int> alive = new HashSet<int>();

        static ProjectileDef ProjDef(string charId, string id)
        {
            try { return charId != null && id != null && GameData.Character(charId).projectiles.TryGetValue(id, out var d) ? d : null; }
            catch (System.Exception) { return null; }
        }

        static bool AttackingClone(ProjectileDef d) => d != null && d.visual == "clone" && !d.inert && d.hitbox != null && d.hitbox.dmg > 0;

        void Clones(SimWorld w, List<HitRecord> hits, int tickInFrame)
        {
            // whose hits came from a clone: the nearest clone of that maker and kind gets it
            foreach (var h in hits)
            {
                var e = h.e;
                if (!e.projectile || e.move == null || !e.move.StartsWith("proj:")) continue;
                string id = e.move.Substring(5);
                int best = -1;
                double bd = double.MaxValue;
                foreach (var kv in clones)
                {
                    if (kv.Value.owner != e.attacker || kv.Value.id != id) continue;
                    double d = (kv.Value.x - e.x) * (kv.Value.x - e.x) + (kv.Value.y - e.y) * (kv.Value.y - e.y);
                    if (d < bd) { bd = d; best = kv.Key; }
                }
                foreach (var p in w.projectiles) // just fired and hit at once
                    if (best < 0 && p.owner == e.attacker && p.id == id && !clones.ContainsKey(p.uid) && AttackingClone(ProjDef(p.charId, p.id)))
                        clones[best = p.uid] = (p.charId, p.id, p.owner, p.x, p.y, false);
                if (best >= 0) { var c = clones[best]; c.hit = true; clones[best] = c; }
            }
            alive.Clear();
            foreach (var p in w.projectiles)
            {
                if (p.dead) continue;
                if (clones.TryGetValue(p.uid, out var c)) { clones[p.uid] = (c.charId, c.id, c.owner, p.x, p.y, c.hit); alive.Add(p.uid); }
                else if (AttackingClone(ProjDef(p.charId, p.id))) { clones[p.uid] = (p.charId, p.id, p.owner, p.x, p.y, false); alive.Add(p.uid); }
            }
            gone.Clear();
            foreach (var kv in clones) if (!alive.Contains(kv.Key)) gone.Add(kv.Key);
            foreach (int uid in gone)
            {
                if (!clones[uid].hit) Play("swing_strike", tuning().swings * 0.4f, 1.12f, 1, tickInFrame);
                clones.Remove(uid);
            }
        }

        readonly List<int> gone = new List<int>();

        // --- Swings ---------------------------------------------------------------------------------------
        class SwingState
        {
            public int instance = -1, lastFrame, lastSwingFrame = -99;
            public int connected = -1, lastMissFrame = -99; // the move instance that last hit something
            public int gruntAt = -1, lastGrunt = -999;       // this move's grunt frame (-1: none / done), the world frame of the last one
            public string move;
            public bool charging;
        }

        readonly Dictionary<int, SwingState> swing = new Dictionary<int, SwingState>();

        void Swings(SimWorld w, int tickInFrame)
        {
            var t = tuning();
            foreach (var f in w.fighters)
            {
                if (!swing.TryGetValue(f.port, out var s)) swing[f.port] = s = new SwingState();
                bool inMove = f.state == FState.ATTACK || f.state == FState.AIR_ATTACK || f.state == FState.SPECIAL || f.state == FState.THROW;
                var m = inMove && f.IsActive ? Actions.MoveOf(f) : null;
                if (m == null)
                {
                    s.instance = -1;
                    s.charging = false;
                    continue;
                }
                if (f.moveInstance != s.instance || f.move != s.move)
                {
                    s.instance = f.moveInstance;
                    s.move = f.move;
                    s.lastFrame = 0;
                    s.charging = false;
                    s.gruntAt = GruntFrame(m);
                }
                if (f.hitlag > 0) continue; // frozen: nothing new starts
                var fx = HitFx.Resolve(f.charId, f.move);
                // a smash (or any held move) starting to charge
                if (f.charging && !s.charging && fx.charge != "none") Play(fx.charge ?? "charge", t.swings * 0.55f, 1, 1, tickInFrame);
                s.charging = f.charging;
                int from = s.lastFrame, to = f.stateFrame;
                s.lastFrame = to;
                // a fighter's own grunts (voice/<character>_grunt_<n>): one per move as it strikes, a different one each
                // time, never two right on top of each other (a jab string)
                if (!f.charging && s.gruntAt >= 0 && to >= s.gruntAt && to > from)
                {
                    s.gruntAt = -1;
                    // a smash, a charged move or a big hit strains harder (_gruntHeavy, else the ordinary _grunt)
                    // (Iron Man with his armour all broken off: his bare-handed ones, _gruntBare, if he has them)
                    var ed = GameData.Character(f).endo;
                    bool bare = ed != null && ed.parts.Count > 0 && f.endoStage >= ed.parts.Count;
                    string g = (bare ? OwnSound(w, f.port, "gruntBare") : null)
                               ?? (HeavyMove(m, f.move) ? OwnSound(w, f.port, "gruntHeavy") : null) ?? OwnSound(w, f.port, "grunt");
                    if (g != null && w.frame - s.lastGrunt >= GruntGap)
                    {
                        s.lastGrunt = w.frame;
                        PlayOwn(f.port, g, t.swings * 0.9f, 2, tickInFrame, false);
                    }
                }
                if (f.charging || to <= from || fx.swing == "none") continue;
                bool ownSound = false; // the move plays its character's own sound (Rick's laser): that's its swing
                foreach (var ev in m.events) if (ev.t == "sfx") { ownSound = true; break; }

                int lead = t.swingLeadFrames;
                foreach (var hb in m.hitboxes)
                {
                    if (hb.isGrab) continue;
                    int at = Mathf.Max(1, hb.start - lead);
                    bool first = at > from && at <= to;
                    // a rapid multi-hit (rehit) keeps whooshing through its window, lightly
                    bool flurry = hb.rehit > 0 && to > hb.start && to <= hb.end && (to - hb.start) % Mathf.Max(4, hb.rehit * 2) == 0;
                    if (!first && !flurry) continue;
                    if (ownSound && first) continue;
                    if (to - s.lastSwingFrame < 4 && !flurry) continue; // overlapping boxes of one strike: one whoosh
                    s.lastSwingFrame = to;
                    string cat = flurry || hb.rehit > 0 ? "swing_rapid" : fx.swing ?? SwingFor(m, hb, f.move);
                    float k = Mathf.Clamp01((float)hb.dmg / 16f);
                    if (cat == "swing_strike") continue; // a punch / kick: whooshes only if it misses (below)
                    Play(cat, t.swings * (flurry ? 0.4f : 0.55f + 0.45f * k), 1.08f - 0.15f * k, 1, tickInFrame);
                }
                // a punch or kick that's been out a few frames without touching anyone: the miss whoosh
                if (!ownSound && fx.swing == null && s.connected != f.moveInstance)
                    foreach (var hb in m.hitboxes)
                    {
                        if (hb.isGrab || hb.rehit > 0) continue;
                        int at = hb.start + MissFrames;
                        if (at <= from || at > to || to - s.lastMissFrame < 4) continue;
                        if (SwingFor(m, hb, f.move) != "swing_strike") continue;
                        s.lastMissFrame = to;
                        float k = Mathf.Clamp01((float)hb.dmg / 16f);
                        Play("swing_strike", t.swings * (0.55f + 0.35f * k), 1.08f - 0.16f * k, 1, tickInFrame);
                    }
                if (ownSound) continue;
                foreach (var ev in m.events)
                {
                    if (ev.t != "proj" || string.IsNullOrEmpty(ev.id)) continue;
                    int at = Mathf.Max(1, ev.f - 1);
                    if (at <= from || at > to || to - s.lastSwingFrame < 3 || OwnShot(f.charId, f.move, ev.id)) continue;
                    s.lastSwingFrame = to;
                    var pfx = HitFx.Resolve(f.charId, "proj:" + ev.id);
                    string cat = pfx.swing ?? fx.swing ?? (IsEnergy(pfx.Layer) ? "swing_energy" : "swing_light");
                    Play(cat, t.swings * 0.6f, 1.05f, 1, tickInFrame);
                }
            }
        }

        static bool IsEnergy(string layer) => layer == "mat_laser" || layer == "mat_electric" || layer == "mat_magic" || layer == "mat_spin" || layer == "mat_fire" || layer == "mat_wind";

        // A swing's sound from the move itself: a bare-handed punch or kick has the strike whoosh (played on a miss);
        // anything with a weapon / prop: heavy strikes rush, light ones flick.
        static string SwingFor(MoveDef m, HitboxDef hb, string move)
        {
            if (Unarmed(m)) return "swing_strike";
            HitFx.Split(null, move, out _, out var id);
            bool smash = id != null && id.IndexOf("smash", System.StringComparison.OrdinalIgnoreCase) >= 0;
            return smash || m.HasCharge || hb.dmg >= 11 ? "swing_heavy" : "swing_light";
        }

        // A move that takes a real effort: a smash or anything charged, or a hit of 12% or more.
        static bool HeavyMove(MoveDef m, string move)
        {
            if (m.HasCharge) return true;
            HitFx.Split(null, move, out _, out var id);
            if (id != null && id.IndexOf("smash", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            foreach (var hb in m.hitboxes) if (!hb.isGrab && hb.dmg >= 12) return true;
            return false;
        }

        // a move's grunt: a couple of frames before it first strikes (or throws), or as it starts
        static int GruntFrame(MoveDef m)
        {
            int at = int.MaxValue;
            foreach (var hb in m.hitboxes) if (!hb.isGrab) at = Mathf.Min(at, hb.start);
            foreach (var ev in m.events) if (ev.t == "proj") at = Mathf.Min(at, ev.f);
            return at == int.MaxValue ? 1 : Mathf.Max(1, at - 2);
        }

        // world frames between two damage cries of one fighter, and between two launch cries (a launch cry can follow
        // an ordinary one straight away)
        const int HurtGap = 24, LaunchGap = 90;
        readonly Dictionary<int, int> lastHurt = new Dictionary<int, int>(), lastLaunch = new Dictionary<int, int>();

        // world frames between two grunts of one fighter
        const int GruntGap = 14;

        // frames a punch / kick's hitbox is out before an untouched swing counts as a miss
        const int MissFrames = 2;
        // the blow-away sound for a launch, by how far it carries them (HitFx.LaunchReach: a share of the way from the
        // stage's middle to its side blast zone): under 0.2 null (the plain launch whoosh), small to 0.45, medium to 0.8,
        // large beyond that or whenever the launch looks like a KO
        public const double BlowawaySmall = 0.2, BlowawayMedium = 0.45, BlowawayLarge = 0.8;
        public static string BlowawayFor(double reach, bool lethal) =>
            lethal || reach >= BlowawayLarge ? "launch_blowaway_l" : reach >= BlowawayMedium ? "launch_blowaway_m"
            : reach >= BlowawaySmall ? "launch_blowaway_s" : null;

        static readonly string[] KickWords = { "kick", "stomp", "knee", "split", "flip", "sweep", "leg", "heel", "roundhouse", "dropkick", "crescent", "hurricane", "cyclone", "butterfly" };
        static readonly string[] Weapons = { "mat_blade", "mat_metal", "mat_laser", "mat_jet", "mat_robot" }; // claws, blades, metal bodies, beams, jets

        static bool HasKickWord(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            foreach (var word in HitFx.Words(text))
                foreach (var k in KickWords) if (word.StartsWith(k)) return true;
            return false;
        }

        static bool IsKick(MoveDef m, string move)
        {
            foreach (var word in HitFx.Words(m.anim ?? move))
                foreach (var k in KickWords) if (word.StartsWith(k)) return true;
            foreach (var word in HitFx.Words(move))
                foreach (var k in KickWords) if (word.StartsWith(k)) return true;
            return false;
        }

        // Nothing in hand: no prop shown for the move and no weapon / gadget sound of its own.
        static bool Unarmed(MoveDef m) => m != null && string.IsNullOrEmpty(m.prop) && string.IsNullOrEmpty(m.prop2) && (m.propChoice == null || m.propChoice.Count == 0);

        // "punch" / "kick" for a landed bare-handed / bare-footed strike, else null (weapons, props, projectiles, throws,
        // energy blasts keep the signature hit and their own layers).
        static string StrikeOf(SimWorld w, SimEvent e, AttackInfo info)
        {
            if (string.IsNullOrEmpty(e.move) || e.throwing) return null;
            if (e.projectile)
            {
                // a shadow clone's punch / kick lands like its maker's
                var pd = e.move.StartsWith("proj:") ? ProjDef(e.moveChar, e.move.Substring(5)) : null;
                if (!AttackingClone(pd)) return null;
                return HasKickWord(pd.cloneMove) || HasKickWord(pd.id) ? "kick" : "punch";
            }
            if (info.kind == AttackKind.Projectile || info.kind == AttackKind.Throw) return null;
            string layer = info.fx?.Layer;
            if (layer != null) foreach (var wpn in Weapons) if (layer == wpn) return null;
            string ch = !string.IsNullOrEmpty(e.moveChar) ? e.moveChar : e.attacker >= 0 && e.attacker < w.fighters.Count ? w.fighters[e.attacker].charId : null;
            HitFx.Split(ch, e.move, out var owner, out var id); // a copied move ("@<character>:<move>"): that character's
            if (owner == null || id == null) return null;
            MoveDef m;
            try { m = GameData.Character(owner).Move(id); }
            catch (System.Exception) { return null; }
            if (!Unarmed(m)) return null;
            if (info.kind == AttackKind.Pummel) return "punch";
            return IsKick(m, id) ? "kick" : "punch";
        }

        public void Reset()
        {
            combos.Clear();
            swing.Clear();
            clones.Clear();
            lastState.Clear();
            lastHurt.Clear();
            lastLaunch.Clear();
            ForgetMoves();
            StopAll();
        }

        static bool Ricochet(string id) => id != null && (id.StartsWith("trickShot") || id.StartsWith("pinball"));
    }
}
