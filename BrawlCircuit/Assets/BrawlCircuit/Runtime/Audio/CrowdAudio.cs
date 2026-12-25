// =============================================================================
// CrowdAudio.cs - the arena audience (StreamingAssets/sounds/crowd: the Brawl Circuit SFX pack). Its ambience loops
// while a match is on and fades out when it isn't (a pause, the results, the menus). Reactions are drawn from small
// pools so the same one doesn't repeat back to back:
//   big launches (a gasp, a roar for the biggest), close calls (a launch at high damage that they survive),
//   KOs (a cheer, a roar for an elimination), self-destructs (an aww), tension (someone past 120%, once each),
//   and the winner (a cheer, then their own chant).
// One reaction at a time, a cooldown per kind and a global one, and quieter under the announcer.
// Driven by Sfx (OnEvents / OnPhase / Tick); never touches the simulation. Its volume is the effects volume.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.Audio
{
    public class CrowdAudio
    {
        const float AmbienceVol = 0.28f, ReactVol = 0.32f, GlobalGap = 1.6f, AmbienceFade = 1.2f;
        readonly Sfx sfx;
        readonly AudioSource ambience, react;
        readonly System.Random rng = new System.Random(7);
        readonly Dictionary<string, float> lastKind = new Dictionary<string, float>();
        readonly Dictionary<string, string> lastClip = new Dictionary<string, string>();
        readonly HashSet<int> tense = new HashSet<int>();
        float lastAny = -99, matchSeen = -99, ambienceK;
        SimWorld seenWorld;
        readonly AudioSource bed; // the stage's own air (sounds.json's beds): the jungle, the harbour, the wind
        SoundSheet.Bed bedNow;

        public CrowdAudio(GameObject host, Sfx sfx)
        {
            this.sfx = sfx;
            ambience = host.AddComponent<AudioSource>();
            ambience.playOnAwake = false;
            ambience.loop = true;
            ambience.spatialBlend = 0;
            bed = host.AddComponent<AudioSource>();
            bed.playOnAwake = false;
            bed.loop = true;
            bed.spatialBlend = 0;
            react = host.AddComponent<AudioSource>();
            react.playOnAwake = false;
            react.spatialBlend = 0;
        }

        // Each sim tick of a match: the ambience stays up while it's being played.
        public void OnPhase(SimWorld w)
        {
            if (w != seenWorld) { seenWorld = w; tense.Clear(); SoundSheet.Current.beds.TryGetValue(w.stageId ?? "", out bedNow); }
            if (w.phase == "countdown" || w.phase == "playing") matchSeen = Time.unscaledTime;
        }

        // Every frame: the ambience fading in while a match runs, out a moment after it stops; ducked under the announcer.
        public void Tick(float dt)
        {
            bool on = Time.unscaledTime - matchSeen < 0.4f;
            ambienceK = Mathf.MoveTowards(ambienceK, on ? 1 : 0, dt / AmbienceFade);
            var clip = sfx.Clip("crowd/arena_ambience_loop");
            if (ambienceK > 0 && clip != null)
            {
                if (ambience.clip != clip) ambience.clip = clip;
                if (!ambience.isPlaying) { ambience.time = (float)(rng.NextDouble() * clip.length * 0.9); ambience.Play(); }
            }
            else if (ambience.isPlaying) ambience.Stop();
            float duck = sfx.AnnouncerLeft > 0 ? 0.6f : 1f; // (about -4.5 dB under a line)
            ambience.volume = AmbienceVol * ambienceK * duck * sfx.volume * (bedNow != null ? bedNow.crowd : 1); // (far fewer of them out in the jungle)
            var air = bedNow?.sound != null ? sfx.Clip(bedNow.sound) : null;
            if (ambienceK > 0 && air != null)
            {
                if (bed.clip != air) { bed.Stop(); bed.clip = air; }
                if (!bed.isPlaying) { bed.time = (float)(rng.NextDouble() * air.length * 0.9); bed.Play(); }
                bed.volume = bedNow.volume * ambienceK * duck * sfx.volume;
            }
            else if (bed.isPlaying) bed.Stop();
            if (react.isPlaying) react.volume = Mathf.MoveTowards(react.volume, ReactVol * duck * sfx.volume, dt * 2);
        }

        public void OnEvents(SimWorld w)
        {
            foreach (var e in w.events)
            {
                if (e.type == "ko" && e.port >= 0 && e.port < w.fighters.Count)
                {
                    var f = w.fighters[e.port];
                    bool self = e.by < 0 || e.by == e.port;
                    if (f.outAt == w.frame) React("elim", 4f, "knockout_crowd_roar", "clear_ko_cheer");
                    else if (self) React("aww", 6f, "missed_recovery_aww", "clear_disappointed_aww");
                    else React("ko", 3f, "clear_ko_cheer", "ko_applause", "knockout_crowd_roar");
                }
                else if (e.type == "hit" && e.tumble && e.port >= 0 && e.port < w.fighters.Count)
                {
                    double pct = w.fighters[e.port].percent;
                    if (e.dmg >= 20) React("roar", 7f, "big_hit_crowd_roar");
                    else if (pct >= 110 && e.dmg >= 10) React("close", 6f, "close_call_crowd_gasp", "near_elimination_gasp", "reworked_shock_gasp");
                    else if (e.dmg >= 12) React("launch", 4f, "clear_launch_gasp", "launch_gasp", "reworked_shock_gasp");
                }
            }
            // tension: a fighter past 120% for the first time this match
            for (int i = 0; i < w.fighters.Count; i++)
                if (w.phase == "playing" && w.fighters[i].percent >= 120 && tense.Add(i))
                    React("tension", 10f, "tension_crowd_swell", "reworked_anticipation_swell", "clear_excitement_swell");
        }

        // The winner shown: the cheer, then their chant (crowd/<fighter>_crowd_chant, else the generic one) under it.
        public void Victory(string winnerChar)
        {
            Play("reworked_victory_cheer", 0.7f);
            string chant = winnerChar == "duddud" ? "koko" : winnerChar;
            var c = sfx.Clip("crowd/" + chant + "_crowd_chant") ?? sfx.Clip("crowd/crowd_name_chant");
            if (c != null) sfx.PlayDelayed(c, 0.45f * ReactVol, 1.2f);
        }

        // one reaction from a pool (not the one it played last), if neither its kind nor the crowd reacted just now
        void React(string kind, float gap, params string[] pool)
        {
            float now = Time.unscaledTime;
            if (now - lastAny < GlobalGap || lastKind.TryGetValue(kind, out var t) && now - t < gap) return;
            var options = new List<string>();
            foreach (var p in pool) if (sfx.Clip("crowd/" + p) != null) options.Add(p);
            if (options.Count == 0) return;
            if (options.Count > 1 && lastClip.TryGetValue(kind, out var was)) options.Remove(was);
            var pick = options[rng.Next(options.Count)];
            lastClip[kind] = pick;
            lastKind[kind] = now;
            lastAny = now;
            Play(pick, 1f);
        }

        void Play(string id, float k)
        {
            var clip = sfx.Clip("crowd/" + id);
            if (clip == null) return;
            react.Stop();
            react.clip = clip;
            react.volume = ReactVol * k * (sfx.AnnouncerLeft > 0 ? 0.6f : 1f) * sfx.volume;
            react.Play();
        }
    }
}
