// =============================================================================
// CombatFeel.cs - the hub of how hits feel: hit reactions, impact sounds, hit
// sparks and screen shake, for every fighter in the match (players and CPUs
// alike: it only ever sees sim events, never who is controlling whom).
//
// GameLoop adds it to the "Brawl Circuit" object and registers every fighter
// view it creates for a match (each has its own HitReactor), so a new
// character joins in with nothing to set up. Each sim tick it measures the
// tick's landed hits once (HitFx.Classify: kind, power, tier, critical...) and
// hands the same measurement to:
//   * the hit fighter's reactor (flinch / stagger / launch pose), its launch,
//     knockdown, bounce and tech events too;
//   * CombatAudio (impact layers, swings, shield hits, whooshes, thuds);
//   * EffectsView (sparks at the point of contact in the attack's style, and
//     the camera shake for strong hits: ShakeFor).
// The hitstop itself is the sim's (each fighter's hitlag: the attacker and the
// one hit freeze, nobody else), so it can never break movement or knockback.
//
// Inspector (select "Brawl Circuit" while playing): the two settings assets,
// editable live, and a readout of the last hit. The assets live in
// Resources/BrawlCircuit (HitReactionSettings, CombatAudioSettings); without
// them the built-in defaults are used.
// =============================================================================
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.Sim;
using BrawlCircuit.View;
using UnityEngine;

namespace BrawlCircuit.Feel
{
    public class CombatFeel : MonoBehaviour
    {
        public static CombatFeel Instance { get; private set; }
        static readonly ReactionTuning DefaultReaction = new ReactionTuning();
        static readonly AudioTuning DefaultAudio = new AudioTuning();
        public static ReactionTuning Reaction => Instance != null && Instance.reactionSettings != null ? Instance.reactionSettings.tuning : DefaultReaction;
        public static AudioTuning AudioTuning => Instance != null && Instance.audioSettings != null ? Instance.audioSettings.tuning : DefaultAudio;

        [Tooltip("Hit reactions for every fighter (Resources/BrawlCircuit/HitReactionSettings). Edit live while playing.")]
        public HitReactionSettings reactionSettings;
        [Tooltip("Impact / swing / shield sounds for every fighter (Resources/BrawlCircuit/CombatAudioSettings). Edit live while playing.")]
        public CombatAudioSettings audioSettings;

        [Header("Readout (play mode)")]
        [SerializeField] string lastHit = "";
        [SerializeField] int registeredFighters;
        [SerializeField] float limiterGain = 1;

        [System.NonSerialized] public Audio.CombatAudio combatAudio;
        [System.NonSerialized] public Audio.MixLimiter limiter;

        readonly Dictionary<int, List<FighterView>> views = new Dictionary<int, List<FighterView>>();
        readonly List<HitRecord> hits = new List<HitRecord>();
        readonly Dictionary<SimEvent, AttackInfo> current = new Dictionary<SimEvent, AttackInfo>();

        void Awake()
        {
            Instance = this;
            if (reactionSettings == null) reactionSettings = Resources.Load<HitReactionSettings>("BrawlCircuit/HitReactionSettings");
            if (reactionSettings == null) reactionSettings = ScriptableObject.CreateInstance<HitReactionSettings>();
            if (audioSettings == null) audioSettings = Resources.Load<CombatAudioSettings>("BrawlCircuit/CombatAudioSettings");
            if (audioSettings == null) audioSettings = ScriptableObject.CreateInstance<CombatAudioSettings>();
            LoadProfiles();
            VfxPresets.Load(); // the effect presets hitfx.json names (Resources/BrawlCircuit/VfxPresets)
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // StreamingAssets/data/hitfx.json: the characters' / attacks' own sounds and sparks (optional).
        public static void LoadProfiles()
        {
            string path = Path.Combine(Application.streamingAssetsPath, "data", "hitfx.json");
            try { HitFx.Load(File.Exists(path) ? File.ReadAllText(path) : null); }
            catch (System.Exception e)
            {
                Debug.LogWarning("[BrawlCircuit] hitfx.json didn't load (using the automatic sounds and sparks): " + e.Message);
                HitFx.Load(null);
            }
        }

        // --- Fighters ---------------------------------------------------------------------------------------
        // Every view drawn for a fighter of the match (Beast Boy's forms too: whichever is shown reacts).
        public void Register(int port, FighterView view)
        {
            if (view == null) return;
            if (!views.TryGetValue(port, out var list)) views[port] = list = new List<FighterView>();
            if (!list.Contains(view)) list.Add(view);
            registeredFighters = 0;
            foreach (var l in views.Values) registeredFighters += l.Count;
        }

        // A fighter's views dropped (dev mode: they've become another character; the new views register again).
        public void Unregister(int port)
        {
            views.Remove(port);
            registeredFighters = 0;
            foreach (var l in views.Values) registeredFighters += l.Count;
        }

        public void Clear()
        {
            views.Clear();
            hits.Clear();
            current.Clear();
            registeredFighters = 0;
            combatAudio?.Reset();
        }

        // --- Per tick (after SimWorld.Step) -------------------------------------------------------------------
        public void OnTick(SimWorld w, int tickInFrame)
        {
            var rt = Reaction;
            var at = AudioTuning;
            HitFx.KnockbackFull = Mathf.Max(20, rt.knockbackFull);
            HitFx.DamageFull = Mathf.Max(2, rt.damageFull);
            HitFx.SmackFrom = at.smackFrom;
            HitFx.WhackFrom = Mathf.Max(at.smackFrom, at.whackFrom);
            HitFx.KraackFrom = Mathf.Max(at.whackFrom, at.kraackFrom);
            if (limiter != null)
            {
                limiter.active = at.limiter;
                limiter.threshold = at.limiterThreshold;
                limiter.level = at.mixLevel;
                limiterGain = limiter.GainReduction;
            }

            hits.Clear();
            current.Clear();
            foreach (var e in w.events)
            {
                if (e.type != "hit" && e.type != "armor" && e.type != "shieldHit" && e.type != "barrierHit") continue;
                var info = HitFx.Classify(e, w);
                if (!at.lethalIsCritical && info.lethal && !(info.fx.crit == true || e.full)) info.crit = false;
                hits.Add(new HitRecord { e = e, info = info, victims = 1 });
                current[e] = info;
                if (e.type == "hit")
                    lastHit = $"P{e.attacker + 1} {e.move} -> P{e.port + 1}: {info.kind} tier {info.tier} power {info.power:0.00}"
                              + (info.crit ? " CRIT" : "") + (info.launched ? " launched" : "") + (info.meteor ? " meteor" : "")
                              + (info.fx.layer != null ? " +" + info.fx.layer : "");
            }

            // the bodies
            foreach (var e in w.events)
            {
                if (e.port < 0 || e.port >= w.fighters.Count || !views.TryGetValue(e.port, out var list)) continue;
                var f = w.fighters[e.port];
                switch (e.type)
                {
                    case "hit":
                        foreach (var v in list) v.react.OnHit(e, current[e], f);
                        break;
                    case "armor": // taken on armour (no flinch in the sim): just a jolt of the body, so the hit still reads
                    {
                        var jolt = current[e];
                        jolt.power *= 0.35;
                        foreach (var v in list) v.react.OnHit(e, jolt, f);
                        break;
                    }
                    case "itemHit":
                    case "hazardHit": // (the stage's: nobody's attack, so it has no profile of its own)
                    {
                        var blow = new AttackInfo { power = Mathf.Clamp01((float)e.kb / 140f), tier = 2, launched = e.kb >= Mech.TUMBLE_THRESHOLD, fx = HitFx.Empty };
                        foreach (var v in list) v.react.OnHit(e, blow, f);
                        break;
                    }
                    case "kroCut": // Thousand Cuts: every one of them thrown the other way by it, and it hurts
                    {
                        int way = (int)e.level % 2 == 0 ? 1 : -1;
                        var cut = new SimEvent { type = "hit", port = e.port, attacker = e.attacker, x = e.x, y = f.y + (e.y - f.y) * ((int)e.level % 3 == 1 ? 0.7 : 1.4), kb = 60, angle = way > 0 ? 25 : 155, dir = way, hitlag = 2, grounded = true };
                        var blow = new AttackInfo { power = 0.85, tier = 2, fx = HitFx.Empty };
                        foreach (var v in list) { v.react.OnHit(cut, blow, f); v.Ouch(1); v.Blink(new Color(0.75f, 0.16f, 0.10f), 1, 4); }
                        break;
                    }
                    case "kroStrike": // the giant kunai comes down on them: squashed into the floor by it
                    {
                        var down = new SimEvent { type = "hit", port = e.port, attacker = e.attacker, x = e.x, y = f.y + 20, kb = 90, angle = 270, dir = 1, hitlag = 6, grounded = true };
                        var blow = new AttackInfo { power = 1, tier = 2, fx = HitFx.Empty };
                        foreach (var v in list) { v.react.OnHit(down, blow, f); v.Ouch(1); v.Blink(new Color(0.20f, 0.75f, 0.42f), 2, 4); }
                        break;
                    }
                    case "launch":
                        foreach (var v in list) v.react.OnLaunch(e, f);
                        break;
                    case "bounce" when e.id != null: break; // (a projectile's bounce, not its thrower's)
                    case "knockdown":
                    case "bounce":
                    case "wallBounce":
                    case "ceilingBounce":
                    case "tech":
                        foreach (var v in list) v.react.OnImpact(e, f);
                        break;
                }
            }

            combatAudio?.OnTick(w, hits, tickInFrame);
        }

        // This tick's measurement of a hit event (EffectsView asks while handling the same tick's events).
        // A finishing blow (Smash's KO zoom): a hard launch that will carry them out and end the match (their last stock,
        // the last rival standing). GameLoop plays the cinematic for it (a freeze, a zoom, the screen darkening, red-and-
        // black lightning and streaks across the whole screen), CombatAudio its deep boom. A KO that doesn't end the match
        // gets its own hit mark instead (EffectsView.HitSpark: dark red and black lightning, red sparks).
        public static bool IsFinisher(SimEvent e, AttackInfo info) => e.type == "hit" && !e.pummel && info.final && info.launched && info.power >= 0.4;

        public static bool Info(SimEvent e, out AttackInfo info)
        {
            info = default;
            return Instance != null && Instance.current.TryGetValue(e, out info);
        }

        // The way a fighter's strike was moving as it landed (FighterView.SwingMotion: a blade's sweep, a fist's path), for a
        // blade's hit mark (EffectsView.BladeMark). false: nothing swinging lately.
        public static bool SwingDir(int port, out Vector2 dir)
        {
            dir = default;
            if (Instance == null || !Instance.views.TryGetValue(port, out var list)) return false;
            foreach (var v in list)
                if (v != null && v.root != null && v.root.activeInHierarchy && v.SwingMotion(out dir)) return true;
            return false;
        }

        // How far a fighter's swing has gone across the picture so far (FighterView.SwingSpan).
        public static float SwingSpan(int port)
        {
            if (Instance == null || !Instance.views.TryGetValue(port, out var list)) return 0;
            foreach (var v in list)
                if (v != null && v.root != null && v.root.activeInHierarchy) return v.SwingSpan;
            return 0;
        }

        // How hard the camera shakes for a hit (it leans the way the hit sends them: EffectsView.ShakeToward): nothing for
        // light ones, but a faint one for the last hit of a jab combo; from shakeFrom a subtle one, growing with the attack's
        // weight to the full shake at full power; most for a critical hit.
        public static float ShakeFor(AttackInfo info)
        {
            var t = Reaction;
            float p = (float)info.power;
            if (info.crit) p = Mathf.Max(p, 0.95f);
            if (p < t.shakeFrom && !info.comboEnd) return 0;
            float k = Mathf.Clamp01((p - t.shakeFrom) / Mathf.Max(0.05f, 1 - t.shakeFrom));
            return Mathf.Lerp(t.shakeFaint, t.cameraShakeMax, Mathf.Pow(k, 1.35f));
        }

        // How hard a hit lands for its effects (0..1): its final knockback (after percent, weight and rage) or its power
        // (damage, knockback and charge), whichever is bigger, so a smash still reads heavy at 0%.
        public static float Strength(SimEvent e, AttackInfo info) => Mathf.Max((float)info.power, Mathf.Clamp01(((float)e.kb - 30f) / 190f));

        // The quick zoom-in for a hit (a share of the camera's distance): only hits from punchFrom that launch, and not the
        // finishing blow (it has its own close-up).
        public static float PunchFor(SimEvent e, AttackInfo info)
        {
            var t = Reaction;
            float k = Strength(e, info);
            if (!info.launched || k < t.punchFrom || IsFinisher(e, info)) return 0;
            return t.punchZoom * Mathf.Lerp(0.5f, 1, Mathf.InverseLerp(t.punchFrom, 1, k));
        }

        // Where a hit actually struck: the point of the hit fighter's body (its hurtboxes) nearest the hitbox, so sparks
        // burst on the body rather than inside the fist that threw it. Throws and pummels: where the sim put the event.
        public static Vector2 ContactPoint(SimWorld w, SimEvent e)
        {
            var at = new Vector2((float)e.x, (float)e.y);
            if (e.throwing || e.pummel || e.port < 0 || e.port >= w.fighters.Count) return at;
            var v = w.fighters[e.port];
            List<Capsule> boxes;
            try { boxes = Sim.Combat.GetHurtboxes(v, GameData.Character(v)); }
            catch (System.Exception) { return at; }
            Vector2 best = at;
            float bestD = float.MaxValue;
            foreach (var c in boxes)
            {
                Vector2 a = new Vector2((float)c.ax, (float)c.ay), b = new Vector2((float)c.bx, (float)c.by);
                var ab = b - a;
                float u = ab.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector2.Dot(at - a, ab) / ab.sqrMagnitude) : 0;
                var q = a + ab * u;
                var off = at - q;
                float d = off.magnitude;
                if (d - (float)c.r >= bestD) continue;
                bestD = d - (float)c.r;
                best = d <= (float)c.r ? at : q + off / d * (float)c.r; // on its surface, facing the hit (inside it: where it is)
            }
            return best;
        }
    }
}
