// =============================================================================
// AttackEffectProfile.cs - an effect preset: how an attack's hit mark, swing
// trail, charge glints, camera feedback and impact sound look and sound, as
// numbers a designer can change without touching code.
//
// Presets are assets in Resources/BrawlCircuit/VfxPresets (VfxPresets loads
// them all by name). A move uses one through hitfx.json: "preset": "<name>" on
// the move's entry (or on a character's "attack" for all their attacks). The
// preset only dresses the effects the game already draws (EffectsView.HitSpark,
// FighterView's trails, ChargeGlints, CameraRig, CombatAudio): every value at
// its default leaves them exactly as they are without a preset.
//
// Nothing here is gameplay: hitstop is the sim's (each hitbox's "hitlag" in the
// character data), damage, knockback and statuses too. A preset can only change
// how a hit looks and sounds.
//
// Edit one in the Inspector (its changes show at once while playing), or with
// Assets > Create > Brawl Circuit > Attack Effect Profile for a new one.
// =============================================================================
using UnityEngine;

namespace BrawlCircuit.Feel
{
    [CreateAssetMenu(menuName = "Brawl Circuit/Attack Effect Profile", fileName = "AttackEffectProfile")]
    public class AttackEffectProfile : ScriptableObject
    {
        // The hit spark styles EffectsView draws ("" = the attack's own, from hitfx.json "spark" or its data).
        public static readonly string[] Styles = { "", "default", "energy", "fire", "ice", "electric", "slash", "wind", "water", "rock", "metal", "magic", "poison", "pink" };

        [Header("Impact")]
        [Tooltip("Hit spark style: default (hot yellow-white), energy, fire, ice, electric, slash, wind, water, rock, metal, magic, poison, pink. Empty: the attack's own.")]
        public string style = "";
        [Tooltip("Draw the hit as if it landed this hard, whatever its damage and knockback (off: as hard as it really landed).")]
        public bool fixedStrength;
        [Tooltip("0 a light tap .. 1 the strongest hits (with Fixed Strength on).")]
        [Range(0, 1)] public float strength = 0.5f;
        [Tooltip("The whole hit mark's size.")]
        [Range(0.25f, 3)] public float scale = 1;

        [Header("Colours")]
        [Tooltip("Use the colours below for the hit mark instead of its style's palette. A KO's dark red look still wins.")]
        public bool tint;
        [Tooltip("The star's and the crescents' edge and glow (Smash's red).")]
        public Color rimColor = new Color(1f, 0.16f, 0.2f);
        [Tooltip("The burst's body (its heart is this toward white).")]
        public Color burstColor = new Color(1f, 0.86f, 0.22f);
        [Tooltip("The burst's tips.")]
        public Color tipColor = new Color(1f, 0.48f, 0.08f);
        [Tooltip("The dark edge round the burst: the dark behind the bright that keeps it readable on a light stage.")]
        public Color inkColor = new Color(0.34f, 0.04f, 0.03f);
        [Tooltip("The thin lines of light (best a colour against the burst's: cyan against yellow).")]
        public Color lineColor = new Color(0.35f, 0.86f, 1f);
        [Tooltip("The stage wash behind a strong hit.")]
        public Color washColor = new Color(0.55f, 0.02f, 0.05f);
        [Tooltip("Below 1 darker, above 1 toward white.")]
        [Range(0, 2)] public float brightness = 1;
        [Tooltip("The whole mark's opacity.")]
        [Range(0, 1)] public float opacity = 1;

        [Header("Star (the four-pointed sparkle)")]
        [Tooltip("The star's size (0: none).")]
        [Range(0, 3)] public float star = 1;
        [Tooltip("How long its two short points are, against the long ones.")]
        [Range(0.2f, 1)] public float starShortPoints = 0.65f;
        [Tooltip("How far it turns as it goes (times its usual turn; 0: it doesn't).")]
        [Range(0, 3)] public float starSpin = 1;
        [Tooltip("The soft glow of its edge colour round it (0: none).")]
        [Range(0, 2)] public float starGlow = 1;
        [Tooltip("How many small stars pop round a strong hit's (times as many; 0: none).")]
        [Range(0, 3)] public float extraStars = 1;

        [Header("Burst (the flame-shaped petals behind the fighters)")]
        [Tooltip("How big the burst is (0: none).")]
        [Range(0, 3)] public float burst = 1;
        [Tooltip("How many petals (times as many).")]
        [Range(0.25f, 3)] public float petals = 1;
        [Tooltip("How wide each petal is.")]
        [Range(0.25f, 3)] public float petalWidth = 1;
        [Tooltip("How wide the fan of petals opens round the way they're sent (1: about 150 degrees; 3: all round).")]
        [Range(0.25f, 3)] public float petalFan = 1;
        [Tooltip("How many shorter petals point back the other way (times as many).")]
        [Range(0, 3)] public float backPetals = 1;
        [Tooltip("How ragged the petals' edges are (flame teeth; 0: smooth).")]
        [Range(0, 3)] public float jagged = 1;
        [Tooltip("How far the petals fly out once they break away from the middle.")]
        [Range(0, 3)] public float petalFly = 1;
        [Tooltip("How fast the petals get thinner as they fly.")]
        [Range(0, 3)] public float petalThin = 1;
        [Tooltip("The solid heart in the middle of the burst (0: none). It shrinks away first.")]
        [Range(0, 3)] public float core = 1;
        [Tooltip("How thick the dark edge round the petals is (0: none).")]
        [Range(0, 3)] public float ink = 1;

        [Header("Crescents (medium and strong hits)")]
        [Tooltip("The two crescents opening round the point (their size; 0: none).")]
        [Range(0, 3)] public float crescents = 1;
        [Tooltip("How far they turn as they open.")]
        [Range(0, 3)] public float crescentSpin = 1;

        [Header("Lines and dots")]
        [Tooltip("How many thin lines of light shoot through the point (times as many; 0: none).")]
        [Range(0, 3)] public float lines = 1;
        [Tooltip("How long the lines are.")]
        [Range(0.25f, 3)] public float lineLength = 1;
        [Tooltip("How many small white dots fly off (times as many; 0: none).")]
        [Range(0, 3)] public float dots = 1;
        [Tooltip("How fast the dots fly.")]
        [Range(0.25f, 3)] public float dotSpeed = 1;

        [Header("Stage wash (strong hits)")]
        [Tooltip("How strong the wash on the stage behind the fighters is (0: none).")]
        [Range(0, 2)] public float wash = 1;
        [Tooltip("How big it is round the hit.")]
        [Range(0.25f, 3)] public float washSize = 1;

        [Header("Launch")]
        [Tooltip("The rings squashed across a strong launch, sweeping out the way they fly (0: none).")]
        [Range(0, 3)] public float shockRings = 1;
        [Tooltip("The white jagged spray thrown the way they fly as the hitstop ends (its size; 0: none).")]
        [Range(0, 3)] public float spray = 1;

        [Header("Element (the style's own part)")]
        [Tooltip("How much of the style's own effect there is: lightning bolts and arcs for electric, flames for fire, cuts for a slash, rings for wind, droplets for water, grit, ice, magic sparkles, poison smoke... (0: none).")]
        [Range(0, 3)] public float element = 1;
        [Tooltip("How big each piece of the style's own effect is (a bolt's length, a cut's, a flame's, a ring's...).")]
        [Range(0.25f, 3)] public float elementSize = 1;
        [Tooltip("What a critical hit adds on top: lightning for energy styles, an explosive pop for the rest (0: none).")]
        [Range(0, 3)] public float exceptional = 1;
        [Tooltip("How many sparks the style's own effect throws (times as many).")]
        [Range(0, 3)] public float count = 1;
        [Range(0.25f, 3)] public float size = 1;
        [Tooltip("How long each spark lasts.")]
        [Range(0.25f, 3)] public float lifetime = 1;
        [Range(0, 3)] public float speed = 1;
        [Tooltip("Pulls the sparks down (or up, below 0) as they fly: units a frame per frame.")]
        [Range(-0.3f, 0.3f)] public float gravity = 0;

        [Header("Timing (frames at 60 fps)")]
        [Tooltip("Frames after the hit before the mark appears.")]
        [Range(0, 30)] public float delay = 0;
        [Tooltip("The whole mark plays this many times as long (slower).")]
        [Range(0.25f, 3)] public float duration = 1;
        [Tooltip("How long the pieces hold together at the point (through the hitstop) before they break apart (times as long).")]
        [Range(0.25f, 3)] public float hold = 1;
        [Tooltip("How long the pieces keep going once they break apart (times as long).")]
        [Range(0.25f, 3)] public float linger = 1;
        [Tooltip("How differently the pieces time their going: 0 all together, 1 as drawn, more: some go much sooner, some much later.")]
        [Range(0, 3)] public float stagger = 1;
        [Tooltip("Frames each piece takes to fade in (0: there at once).")]
        [Range(0, 10)] public float fadeIn = 0;
        [Tooltip("Each piece fades out over its last this many frames (0: as it's drawn).")]
        [Range(0, 20)] public float fadeOut = 0;

        [Header("Camera")]
        [Tooltip("Times the camera shake the hit gets for its strength (CombatFeel.ShakeFor).")]
        [Range(0, 3)] public float shake = 1;
        [Tooltip("Times the quick zoom-in a hard launch gets (CombatFeel.PunchFor).")]
        [Range(0, 3)] public float zoom = 1;
        [Tooltip("A flash of the whole screen (its opacity, capped at 0.5; at most one every 12 frames).")]
        [Range(0, 0.5f)] public float screenFlash = 0;
        public Color flashColor = Color.white;

        [Header("Sound")]
        [Tooltip("A sound category layered on the impact (sounds/combat/<category>_<n>.wav: mat_blade, mat_electric...). Empty: the attack's own.")]
        public string impactLayer = "";
        [Tooltip("Its swing sound (swing_light, swing_heavy, swing_kick, swing_blade, swing_rapid, swing_energy). Empty: the attack's own.")]
        public string swingSound = "";
        [Tooltip("Impact volume (1: the attack's own).")]
        [Range(0, 2)] public float volume = 1;
        [Tooltip("Impact pitch (1: the attack's own).")]
        [Range(0.5f, 2)] public float pitch = 1;

        [Header("Swing trail")]
        [Tooltip("Use Trail Color for the swing trail instead of its element's / what strikes.")]
        public bool trailTint;
        public Color trailColor = new Color(0.8f, 0.9f, 1f);
        [Range(0.25f, 3)] public float trailWidth = 1;
        [Tooltip("How long the trail lingers behind the swing.")]
        [Range(0.25f, 3)] public float trailLength = 1;
        [Range(0, 1)] public float trailOpacity = 1;
        [Tooltip("The trail's look: standard (white along the edge), edge (a hard bright rim), heavy (ragged hot streaks), blunt (rough streaks), twotone (edge and grip in the second colour), electric (crackling lines), wind (broken wisps), flame (a burning tail), beam (a light that doesn't fade), plain. Empty: the attack's own.")]
        public string trailStyle = "";
        [Tooltip("Use Trail Rim for the style's second colour (a two-tone edge, a heavy blade's hot inside, a flame's tips, the wind's other colour).")]
        public bool trailRimTint;
        public Color trailRim = new Color(1f, 0.8f, 0.3f);

        [Header("Charge")]
        [Tooltip("Use Glint Color for the glints round what a charging move charges.")]
        public bool glintTint;
        public Color glintColor = new Color(1f, 0.92f, 0.6f);

        // The parts hitfx.json also has (style, sounds, trail / glint colour), as an entry: HitFx folds it into the moves that
        // name this preset, under whatever the move's own entry sets. (1 / empty: not set.)
        public HitFxEntry ToEntry() => new HitFxEntry
        {
            spark = string.IsNullOrEmpty(style) ? null : style,
            layer = string.IsNullOrEmpty(impactLayer) ? null : impactLayer,
            swing = string.IsNullOrEmpty(swingSound) ? null : swingSound,
            volume = volume != 1 ? volume : double.NaN,
            pitch = pitch != 1 ? pitch : double.NaN,
            trail = trailTint ? "#" + ColorUtility.ToHtmlStringRGB(trailColor) : null,
            glint = glintTint ? "#" + ColorUtility.ToHtmlStringRGB(glintColor) : null,
            trailStyle = string.IsNullOrEmpty(trailStyle) ? null : trailStyle,
            trailRim = trailRimTint ? "#" + ColorUtility.ToHtmlStringRGB(trailRim) : null,
        };

        // Edited in the Inspector while playing: the game picks the change up at once.
        void OnValidate()
        {
            if (Application.isPlaying) VfxPresets.Changed(this);
        }
    }
}
