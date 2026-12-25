// =============================================================================
// CombatTuning.cs - the numbers behind the hit reactions and the impact sounds,
// shown in the Inspector (CombatFeel on the "Brawl Circuit" object while
// playing, and the HitReactionSettings / CombatAudioSettings assets in
// Resources/BrawlCircuit, whose values are used when the game starts).
// Plain serializable classes, so they can be edited live and saved in assets.
// =============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;

namespace BrawlCircuit.Feel
{
    [Serializable]
    public class ReactionTuning
    {
        [Header("Strength (all fighters)")]
        [Tooltip("Knockback at which a hit counts as full power (with damage and charge: HitFx.Power).")]
        public float knockbackFull = 170;
        [Tooltip("Damage at which a hit counts as full power.")]
        public float damageFull = 20;
        [Tooltip("Scales every hit reaction (1 = as tuned).")]
        [Range(0, 2)] public float amount = 1;

        [Header("Flinch pose (degrees, light hit .. full power)")]
        public Vector2 torsoBend = new Vector2(14, 38);   // the upper body bending with the hit (back, forward, sideways)
        public Vector2 headJerk = new Vector2(16, 36);    // the head snapping on top of it (whiplash)
        public Vector2 twist = new Vector2(12, 26);        // the shoulders twisting round (alternates side to side in a combo)
        public Vector2 armFling = new Vector2(26, 70);    // the arms flung by the hit
        public Vector2 squash = new Vector2(0.03f, 0.1f); // the body squashed by the impact (fraction of its height)
        [Tooltip("How far the whole body tips with a grounded hit (degrees): the stagger.")]
        public Vector2 bodyTip = new Vector2(5, 18);

        [Header("Timing (frames at 60 fps)")]
        [Tooltip("Frames to snap into the hit pose (no anticipation).")]
        [Range(1, 6)] public float snapFrames = 2;
        [Tooltip("Frames to recover from a light .. full power hit (after the hitstop).")]
        public Vector2 recoverFrames = new Vector2(11, 26);
        [Tooltip("Springiness of the recovery: < 1 overshoots a little (lively), 1 settles without overshoot.")]
        [Range(0.35f, 1)] public float damping = 0.62f;
        [Tooltip("A new hit weaker than the reaction still playing only adds this much of its own pose on top (stronger hits take over).")]
        [Range(0, 1)] public float weakerHitKick = 0.35f;

        [Header("Hitstop shake")]
        [Tooltip("Shake of the fighter being hit while frozen: units at full power.")]
        public float shakeAmount = 1.5f;
        [Tooltip("Shakes per second.")]
        public float shakeRate = 15;

        [Header("Launch & tumble")]
        [Tooltip("How far the body tips toward where it's flying (degrees), full speed.")]
        [Range(0, 90)] public float flyTilt = 58;
        [Tooltip("Knockback from which a launch sends them head over heels.")]
        public float rollFrom = 135;
        [Tooltip("Turns per second of the hardest launches (slows as the launch dies down).")]
        [Range(0, 4)] public float rollSpeed = 2.2f;
        [Tooltip("Turns per second of a slow tumble once the launch is spent.")]
        [Range(0, 2)] public float tumbleSpin = 0.35f;
        [Tooltip("Arms and legs flailing while launched (degrees).")]
        public float flail = 34;
        [Tooltip("Flails per second.")]
        public float flailRate = 3.2f;

        [Header("Landing")]
        [Tooltip("Squash when a launched body hits the ground (fraction of its height, hardest landings).")]
        [Range(0, 0.5f)] public float landSquash = 0.22f;
        [Tooltip("Height of the bounce a hard knockdown makes (fraction of its height).")]
        [Range(0, 0.5f)] public float knockdownBounce = 0.14f;
        [Tooltip("Frames for the body to settle back upright after a tumble ends (tech, air dodge, aerial out of it).")]
        [Range(1, 20)] public float uprightFrames = 7;

        [Header("Effects")]
        [Tooltip("Camera shake starts at this power (0..1): medium hits a subtle one, growing to its maximum at full power. Light hits don't shake, except a jab combo's last hit.")]
        [Range(0, 1)] public float shakeFrom = 0.3f;
        [Tooltip("The faintest shake (units): a jab combo's last hit, a hit just at shakeFrom. It leans the way the hit sends them.")]
        public float shakeFaint = 0.55f;
        [Tooltip("Strongest camera shake from a hit (units).")]
        public float cameraShakeMax = 4.5f;
        [Tooltip("A quick zoom-in on hits from this strength (0..1, knockback / power) that launch.")]
        [Range(0, 1)] public float punchFrom = 0.55f; // (smash-level hits punch in too, not only the biggest)
        [Tooltip("How far the camera punches in at full strength (share of its distance).")]
        [Range(0, 0.2f)] public float punchZoom = 0.07f;
        [Tooltip("Dust trail while sliding along the ground from a hit, from this speed (units a frame).")]
        public float slideDustSpeed = 0.9f;
    }

    [Serializable]
    public class SoundCategoryTuning
    {
        [Tooltip("A sound category (sounds/combat/<category>_<n>.wav), e.g. hit_tap, hit_smack, swing_blade, mat_metal.")]
        public string category = "hit_smack";
        [Range(0, 2)] public float volume = 1;
        [Range(0.5f, 2)] public float pitch = 1;
    }

    [Serializable]
    public class AudioTuning
    {
        [Header("Volume (x the player's Effects and Hit Sounds volumes)")]
        [Range(0, 1)] public float master = 0.75f;
        [Range(0, 2)] public float impacts = 1;
        [Tooltip("Character / attack layers (mat_*) on top of the universal impact.")]
        [Range(0, 2)] public float layers = 1;
        [Range(0, 2)] public float swings = 0.85f;
        [Range(0, 2)] public float shields = 0.9f;
        [Range(0, 2)] public float launches = 0.8f;
        [Range(0, 2)] public float landings = 0.8f;

        [Header("Strength tiers (power 0..1: tap < smack < whack < kraack)")]
        [Range(0, 1)] public float smackFrom = 0.16f;
        [Range(0, 1)] public float whackFrom = 0.4f;
        [Range(0, 1)] public float kraackFrom = 0.66f;
        [Tooltip("A fully charged smash is pitched down this much (deeper, heavier).")]
        [Range(0, 0.3f)] public float chargePitchDrop = 0.1f;
        [Tooltip("A hit whose launch looks like it will KO plays the critical-hit impact.")]
        public bool lethalIsCritical = true;

        [Header("Variation (so combos don't repeat one sound)")]
        [Range(0, 0.15f)] public float pitchJitter = 0.04f;
        [Range(0, 0.3f)] public float volumeJitter = 0.08f;
        [Tooltip("Each hit of a combo is pitched up this much more...")]
        [Range(0, 0.05f)] public float comboPitchStep = 0.012f;
        [Tooltip("...up to this much.")]
        [Range(0, 0.2f)] public float comboPitchMax = 0.07f;
        [Tooltip("Hits on the same fighter this close together (frames) count as one combo.")]
        public int comboWindowFrames = 50;

        [Header("Playback")]
        [Tooltip("Pooled audio voices for combat (no AudioSource is created or destroyed during play).")]
        [Range(8, 64)] public int voices = 32;
        [Tooltip("Impacts started in one tick at most (the strongest are kept).")]
        [Range(1, 8)] public int maxImpactsPerTick = 4;
        [Tooltip("Copies of one sound category playing at once at most (the oldest is cut).")]
        [Range(1, 12)] public int maxVoicesPerSound = 5;
        [Tooltip("Swings start this many frames before the move's first active frame (the whoosh leads into the strike).")]
        [Range(0, 6)] public int swingLeadFrames = 2;

        [Header("Mix limiter (on the listener: keeps chaotic fights from clipping)")]
        public bool limiter = true;
        [Range(0.5f, 1)] public float limiterThreshold = 0.8f;
        [Tooltip("How loud the whole mix is, before the limiter (0.38: a busy four-player match at about -20 LUFS).")]
        [Range(0.1f, 1)] public float mixLevel = 0.38f;

        [Header("Per sound category")]
        public List<SoundCategoryTuning> categories = new List<SoundCategoryTuning>();
    }
}
