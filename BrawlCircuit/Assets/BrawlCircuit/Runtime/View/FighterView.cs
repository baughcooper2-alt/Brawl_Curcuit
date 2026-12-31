// =============================================================================
// FighterView.cs - draws one fighter from (read-only) sim state. Port of
// src/render/modelView.js: the CC0 model is restyled by the toon shader and
// its clips are SCRUBBED by the sim's state frame (frame-exact, freeze in
// hitlag), attack clips time-warped so their impact lands on the first active
// hitbox frame, with short cross-fades between clips. Falls back to a simple
// capsule body if the model can't be loaded. Every fighter view has a
// HitReactor: how the body takes hits (flinches, launches, tumbles, landings),
// layered on top of the clips.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class FighterView
    {
        // Darwin's rebuilt moves (docs/darwin-moveset.md): the old psychic effects (palm orb, barrier dome, charge sphere and
        // brain glow) are left off them.
        public static bool DarwinNewMove(string move) =>
            move == "fsmash" || move == "usmash" || move == "nspecial" || move == "sspecial" || move == "dspecial";

        public static readonly int[] PortColors = { 0xff4b4b, 0x3fa0ff, 0xffd23f, 0x4bd66b };
        public static readonly int[] TeamColors = { 0xff4b4b, 0x3fa0ff, 0x4bd66b, 0xffd23f }; // red, blue, green, yellow
        // The colour someone fights under: their team's in a team battle, else their player's (a duo's partner: its player's).
        public static Color SideColor(SimWorld w, int port)
        {
            var f = w != null && port >= 0 && port < w.fighters.Count ? w.fighters[port] : null;
            if (f != null && w.teams) return Mats.Hex(TeamColors[((f.team % 4) + 4) % 4]);
            return Mats.Hex(PortColors[Mathf.Max(0, f != null ? f.player : port) % 4]);
        }

        public static readonly string[] TeamNames = { "RED", "BLUE", "GREEN", "YELLOW" };

        // Team battle: the P1 / P2 tag over the fighter takes their team's colour instead of their port's.
        // Its arrow becomes the team's shape too, so colour isn't the only sign.
        static readonly string[] TeamMarks = { "●", "■", "▲", "◆" };
        public void SetTeam(int team)
        {
            team = ((team % 4) + 4) % 4;
            tag.color = Mats.Hex(TeamColors[team]);
            if (!soulShield) shieldColor = tag.color;
            tag.text = tag.text.Replace("▼", TeamMarks[team]);
        }

        // Procedural key poses (from src/render/poses.js): windup aFs,aBs,lFs,lBs,lean | strike aFs,aBs,lFs,lBs,lean | spin
        static readonly Dictionary<string, float[]> Poses = new Dictionary<string, float[]>
        {
            { "jab1", new[] { 0.40f, -0.15f, 0.12f, -0.12f, 0.05f, 1.55f, -0.40f, 0.12f, -0.12f, 0.20f, 0.00f } },
            { "jab2", new[] { 0.25f, 0.20f, 0.12f, -0.12f, 0.05f, -0.40f, 1.55f, 0.12f, -0.12f, 0.25f, 0.00f } },
            { "jab3", new[] { 0.25f, -0.15f, -0.40f, -0.12f, 0.10f, -0.30f, 0.50f, 1.50f, -0.12f, -0.25f, 0.00f } },
            { "ftilt", new[] { 0.25f, -0.15f, 0.30f, -0.12f, -0.10f, -0.40f, -0.15f, 1.45f, -0.20f, -0.30f, 0.00f } },
            { "utilt", new[] { -0.60f, -0.15f, 0.12f, -0.12f, 0.05f, 3.00f, -0.15f, 0.12f, -0.12f, -0.15f, 0.00f } },
            { "dtilt", new[] { 0.25f, -0.15f, 0.30f, -0.12f, 0.05f, 0.25f, -0.15f, 1.45f, -0.40f, 0.35f, 0.00f } },
            { "dashAttack", new[] { 0.25f, -0.15f, 0.12f, -0.12f, 0.40f, 0.60f, -0.80f, 1.60f, -0.50f, -0.30f, 0.00f } },
            { "fsmash", new[] { -1.00f, -0.15f, 0.12f, -0.12f, -0.30f, 1.60f, -1.00f, 0.50f, -0.60f, 0.50f, 0.00f } },
            { "usmash", new[] { 0.20f, 0.20f, 0.12f, -0.12f, 0.05f, 3.05f, 3.05f, 0.12f, -0.12f, -0.10f, 0.00f } },
            { "dsmash", new[] { 1.00f, 1.00f, 0.12f, -0.12f, 0.05f, 1.40f, -1.40f, 1.50f, -1.50f, 0.05f, 0.00f } },
            { "nair", new[] { 0.25f, -0.15f, 0.80f, 0.30f, 0.05f, 1.20f, -1.20f, 1.30f, -1.30f, 0.05f, 0.00f } },
            { "fair", new[] { 2.90f, -0.15f, 0.12f, -0.12f, -0.30f, 0.70f, -0.15f, 0.70f, -0.12f, 0.45f, 0.00f } },
            { "bair", new[] { 0.25f, -0.15f, 0.12f, 0.40f, -0.10f, 0.80f, -0.15f, 0.12f, -1.65f, 0.45f, 0.00f } },
            { "uair", new[] { 0.25f, -0.15f, 0.80f, -0.12f, 0.05f, 0.25f, -0.15f, 2.90f, 0.40f, 0.05f, -6.28f } },
            { "dair", new[] { 2.40f, 2.40f, 1.00f, 1.00f, 0.05f, 2.60f, 2.60f, -0.10f, 0.10f, 0.05f, 0.00f } },
            { "grab", new[] { 0.90f, 0.90f, 0.12f, -0.12f, 0.05f, 1.55f, 1.45f, 0.12f, -0.12f, 0.25f, 0.00f } },
            { "pummel", new[] { 1.20f, -0.15f, 0.12f, -0.12f, 0.05f, 1.40f, -0.15f, 0.12f, -0.12f, 0.20f, 0.00f } },
            { "fthrow", new[] { 0.80f, 0.80f, 0.12f, -0.12f, -0.30f, 1.70f, 1.70f, 0.12f, -0.12f, 0.50f, 0.00f } },
            { "bthrow", new[] { 1.40f, 1.40f, 0.12f, -0.12f, 0.05f, 1.60f, 1.60f, 0.12f, -0.12f, -0.40f, 0.00f } },
            { "uthrow", new[] { 1.20f, 1.20f, 0.12f, -0.12f, 0.05f, 3.00f, 3.00f, 0.12f, -0.12f, 0.05f, 0.00f } },
            { "dthrow", new[] { 1.50f, 1.50f, 0.12f, -0.12f, 0.05f, 0.70f, 0.70f, 0.12f, -0.12f, 0.60f, 0.00f } },
            { "nspecial", new[] { 0.30f, 0.30f, 0.12f, -0.12f, -0.10f, 1.57f, 1.45f, 0.12f, -0.12f, 0.15f, 0.00f } },
            { "sspecial", new[] { 0.25f, -0.15f, 0.12f, -0.12f, 0.20f, 1.60f, -1.20f, 0.12f, -1.00f, 0.85f, 0.00f } },
            { "uspecial", new[] { 0.40f, -0.15f, 0.12f, -0.12f, 0.05f, 3.10f, 0.20f, 0.80f, -0.12f, 0.05f, 6.28f } },
            { "counter", new[] { 1.10f, 1.10f, 0.12f, -0.12f, -0.10f, 1.20f, 1.20f, 0.12f, -0.12f, 0.05f, 0.00f } },
            { "counterHit", new[] { -0.80f, -0.15f, 0.12f, -0.12f, 0.05f, 1.65f, -1.10f, 0.12f, -0.12f, 0.55f, 0.00f } },
            { "aim", new[] { 0.60f, 0.60f, 1.40f, 1.20f, 0.05f, 3.00f, 2.90f, -0.10f, 0.10f, 0.05f, 0.00f } },
            { "quakeLand", new[] { 0.40f, 0.40f, 0.12f, -0.12f, 0.05f, 1.20f, -1.20f, 0.12f, -0.12f, 0.05f, 0.00f } },
            { "shoot", new[] { 1.00f, 1.20f, 0.12f, -0.12f, 0.05f, 1.60f, 1.50f, 0.12f, -0.12f, -0.10f, 0.00f } },
            { "throw", new[] { -1.20f, -0.15f, 0.12f, -0.12f, -0.30f, 2.20f, -0.15f, 0.12f, -0.12f, 0.35f, 0.00f } },
            { "cleave", new[] { 3.00f, 3.00f, 0.12f, -0.12f, -0.30f, 1.10f, 1.10f, 0.12f, -0.12f, 0.50f, 0.00f } },
            { "spin", new[] { 1.50f, -1.50f, 0.12f, -0.12f, 0.05f, 1.57f, -1.57f, 0.12f, -0.12f, 0.05f, 18.85f } },
            { "teleport", new[] { 2.60f, 2.60f, 0.12f, -0.12f, 0.05f, 3.10f, 3.10f, 0.20f, -0.20f, 0.05f, 0.00f } },
            { "getupAttack", new[] { 0.25f, -0.15f, 0.12f, -0.12f, 0.05f, 0.25f, -0.15f, 1.50f, -1.50f, 0.05f, 0.00f } },
            { "ledgeAttack", new[] { 2.20f, 2.20f, 0.12f, -0.12f, 0.05f, -0.40f, -0.15f, 1.50f, -0.12f, -0.20f, 0.00f } },
        };

        readonly CharacterDef def;
        public CharacterDef Def => def;
        readonly int port;
        public readonly GameObject root;
        readonly Transform pivot, holder;
        RigInfo rig; // (a 2D sprite fighter sets his own: FighterView.Sprite.cs)
        readonly GlbAsset animSource;
        readonly Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
        readonly Dictionary<string, (Transform t, Vector3 p, Quaternion r, Vector3 s)> rest = new Dictionary<string, (Transform, Vector3, Quaternion, Vector3)>();
        readonly Transform rootBone;
        readonly Vector3 rootBoneRest;
        readonly Vector3 rootUp = Vector3.up; // the root bone's up axis in its parent's space (see hipsUp)
        readonly Transform rootParent;        // the root bone's parent: shifted by the hips' across motion so props beside the hips go too
        readonly Vector3 rootParentRest;
        Vector3 rootShift;                    // the across shift last put on rootParent (its parent's space)
        readonly List<Material> mats = new List<Material>();
        readonly Dictionary<string, Transform> limbs = new Dictionary<string, Transform>();
        readonly Dictionary<string, Quaternion> limbRest = new Dictionary<string, Quaternion>();
        readonly GameObject shield, plat;
        readonly TextMesh tag;
        readonly Material shieldMat;
        Color shieldColor;
        readonly bool soulShield;
        readonly bool bubbleQuad; // the shield drawn by ShieldBubble.shader on a quad (else a plain see-through ball)
        readonly GameObject[] stars = new GameObject[3];
        readonly TrailRenderer[] starTrails = new TrailRenderer[3];
        readonly bool isModel;
        public bool IsModel => isModel;
        public string DefId => def.id; // the character this body is (Ben 10's aliens: GameLoop.SyncForms rebuilds it on a change)
        public readonly HitReactor react; // how this body takes hits (CombatFeel feeds it the hits; works for any model)
        int reactSerial;                  // the last hit it re-blended the hit clip for
        public Vector2 slide; // (online: they were drawn this far from where they turned out to be; it fades in a few frames)
        public bool puppet; // drawn for something that isn't a fighter (Naruto's shadow clones): no tag, shield
        // The results screen: this clip plays (looping, at showClipTime seconds) whatever state the fighter is in.
        public string showClip;
        public float showClipTime;
        // The victory screen (VictorySequence): showClip played once and held on its last frame instead of looping, and
        // the cross-fade into it (frames; below 0: the usual one).
        public bool showOnce;
        public float showFade = -1;
        public bool HasClip(string name) => animSource != null && animSource.Clip(name) != null;
        // ...a clip this fighter can show, its own or a shared one (FighterView.ClipOf)
        public bool CanShow(string name) => ClipOf(name) != null;
        public float ClipLength(string name) => isSprite ? SpriteClipTime(name) : ClipOf(name)?.duration ?? 0;
        // ...the clip one of their states plays (walk, run, idle...), and how far a cycle of it carries them (game units)
        public string StateClip(string key) => rig != null && rig.states.TryGetValue(key, out var c) ? c : null;
        float StrideScale(string key) => key.Contains("walk") ? Gait.walkStride : Gait.strideLength;
        public float StrideLength(string key) => (float)def.height * StrideScale(key) * (strides.TryGetValue(key, out var s) ? s : key == "walk" ? 1.6f : 3.2f);
        // ...a bone by name (the hand slots for props), and the model's holder (its scale: props set down beside them)
        public Transform Bone(string name) => name != null && bones.TryGetValue(Clean(name), out var t) ? t : null;
        public Transform Holder => holder;
        public Transform Model => body != null ? body.transform : holder; // (the model's root: Jake's board rides here)
        public bool hideAttached;       // always-held items (Cartman's wand) put away
        public bool forceHidden;        // not drawn at all (an actor waiting for its entrance)
        public string forceMorph;       // shown as this morph whatever they're doing (Beast Boy's mouse)
        public bool forceFists;         // hands shut whatever they're doing (a victory / cutscene "fists" event: Big Lez's raised fist)
        public bool forceHands;         // floating hands out whatever they're doing (a cutscene "hands" event: the crewmate dragging someone)
        public string forceMorphClip;   // ...playing this clip of its own (null: its usual one, looping), forceMorphAt seconds in
        public float forceMorphScale = 1, forceMorphAt;
        public Transform busySlot;      // a hand slot whose usual item (Rick's laser gun) is put away for a prop
        // The rim light, in the winner's colours on the victory screen.
        public void SetRim(Color c)
        {
            foreach (var m in mats) if (m != null) m.SetColor("_Rim", c * rimAmt);
        }
        readonly SwingTrail trail, trail2; // the swing trail of whatever an attack strikes with, and its inner arc on strong swings
        readonly SwingTrail trailB, trailB2; // ...the same down the other arm (or leg), for a blow struck with both (hitfx.json trailBoth)
        readonly SwingTrail[] accents = new SwingTrail[3]; // thin coloured streaks running along inside it (white, red, orange, blue)
        readonly ChargeGlints glints;      // glints round whatever a charging move is charging
        readonly Dictionary<GameObject, (bool blade, Vector3 grip, Vector3 tip)> bladeShape = new Dictionary<GameObject, (bool, Vector3, Vector3)>();
        readonly ClothProfile clothSpec;  // the Knight's cloak: its hem bones on springs
        readonly List<(Transform t, Quaternion rest)> clothBones = new List<(Transform, Quaternion)>();
        Transform spreadL, spreadR, spreadChest;              // the upper arms swung out (profile armSpread)
        HashSet<string> aimFists;                             // the profile's aimFists (null: none)
        Transform aimUpper;                                   // the upper arm UpdateFistAim turned this frame (put back before the clip poses it)
        Quaternion aimUpperWas;
        Quaternion spreadLWas, spreadRWas;
        float spreadDeg;
        bool spreadOn;
        Vector3[] clothTip, clothVel;
        bool clothLive;
        FState clothState;
        bool prideScaled;            // the Knight's Mark of Pride: his Nail drawn longer
        // The shield bubble's look (UpdateShield): frames since it went up (-1: down), the radius it's drawn at (a hit's shrink
        // eases in), the ring a hit leaves where its edge was (its radius, frames since), the static of a blow's freeze, its
        // lightning (two at a time at most) and the frames till the next streak.
        float shieldAge = -1, shieldShownR, chipR, chipAge = 99, staticK, nextBolt;
        class ShieldBolt { public Vector4 ends, prm = new Vector4(0, 99, 8, 0); public Color color; }
        readonly ShieldBolt[] shieldBolts = { new ShieldBolt(), new ShieldBolt() };
        float starAge = -1; // frames since the dizzy stars came out (-1: not out)

        float walkPhase, turnBlend = 1;
        int lastFacing;
        float faceBlend;    // 0..1: turned to face the camera (a move's viewFace)
        // Their ultimate's call-out, the match held still (GameLoop): how far through it, 0..1 (-1: none). They turn to the camera and
        // strike a pose of their own (BreakerSpec.pose), quick into it, then barely moving.
        public float Calling = -1;
        float callBlend;
        float moveYaw;      // degrees the body is turned further side-on in a move (eased)
        int djumpsSeen;     // jumps used, as last seen (a rise in the air: a double jump)
        bool wasAirborne;   // in AIR, off the ground, as last seen
        float djumpFlipT = -1; // frames into the double jump's flip (-1: none)
        float djumpFlipDeg;    // how far over the body is turned, degrees (0 to 360)
        bool djumpFlipSettle;  // the flip was cut short: easing to upright
        const float DjumpFlipFrames = 22f;
        const float MoveYaw = 14f, CallTurn = 0.62f;
        readonly bool runTurnInClip, turnInClip, fullLanding, crouchPlay, djumpFlip; // see ModelProfile
        readonly Dictionary<string, Vector3> crouchTuck;
        readonly List<string> crouchKeep;
        HashSet<string> fistStates = new HashSet<string>(); // ModelProfile.fists
        HashSet<string> fistsOpen = new HashSet<string>();  // ModelProfile.fistsOpen
        readonly List<List<ViewBone>> fistCurl = new List<List<ViewBone>>(); // ModelProfile.fistCurl: each hand's finger turns
        Renderer[] fistMesh, openHands;
        const float CrouchUpFrames = 10, ShieldOnFrames = 6;
        bool squatJump;     // left the ground out of a jump squat: the squat clip's push-off plays out over the first air frames
        const float TakeoffFrames = 7;
        bool crouchLow;     // crouchPlay: already down (back from a down tilt), so the squat doesn't replay
        float tuck;         // crouchTuck: 0 standing .. 1 folded up
        Dictionary<string, float> strides = new Dictionary<string, float>(); // this fighter's own walk / run clip strides
        bool holdingTurn;   // a run-turn clip is turning the body; the view keeps the old facing
        float turnFrom, yawShown; // the yaw a turn starts from (where the body is on screen), and the yaw shown last frame
        int heldFrame = -1; FState heldState; string heldMove; // the frame of the action subFrame was last drawn in
        float snapTurn;     // degrees the view just snapped round when that ended (Animate compensates)
        float landAt = -1;  // full landing clip: sim frames into it when the landing lag ended
        // Locomotion transitions (2026-10-19). The shared clips (assets/models/transition_anims.glb: run start, turn, the jump's
        // arc, an air jump) for models on our skeleton that don't carry them, copied onto this one's skinned bones as
        // bake_anims.py would (ClipOf); this fighter's own states (profile "states") always win. All of it is the view's only:
        // gameplay state picks the clip, and nothing here holds up an action or touches the simulation.
        // (and the victory screen's clips, assets/models/victory_anims.glb, the same way: VictorySequence)
        static GlbAsset[] SharedLibs = new GlbAsset[0];
        static bool transitionTried;
        SkinProfile skinPick;  // the skin with a model of its own it's drawn in (null: the profile's own model)
        bool retarget;         // ...on a body whose hips sit at another height than its clips' (foreignHips)
        Vector3 foreignHips;
        readonly Dictionary<string, GlbClip> retargeted = new Dictionary<string, GlbClip>();
        readonly Dictionary<string, GlbClip> sharedClips = new Dictionary<string, GlbClip>();
        readonly HashSet<string> skinBones = new HashSet<string>();
        readonly HashSet<string> ownStates = new HashSet<string>();
        readonly Dictionary<string, float> blends = new Dictionary<string, float>(); // profile "blends": cross-fades of its own
        bool sharedOk;
        Vector3 hipsRest;
        // which of the hips' local axes points up (its parent's up, snapped to an axis): y on most rigs, z on Koko's, whose
        // root node is turned so its local z is up. The root rule and the hips-height rescale both work along it.
        Vector3 hipsUp = Vector3.up;
        float landSettle = 10;  // frames the landing pose plays over at least (profile landSettle)
        HashSet<string> keepLunge = new HashSet<string>(); // rig move keys whose hips keep their forward lunge (profile keepLunge)
        Vector2 ledgeShift;     // the model's shift while it hangs on in its own ledge clips (profile ledgeShift)...
        float ledgeK;           // ...how much of it is on now: all of it hanging, easing off climbing / rolling / jumping away
        float settleAt = -1;    // sim frames into the landing pose as the landing lag ended (it carries on while they stand)
        float landSpan = 10;    // ...this landing's own length (its lag, or landSettle if that's longer)
        string landFrom;        // what they came down out of: an aerial's id, "fallSpecial" (helpless), else null
        string landKey = "land"; // the landing clip this landing plays: "land", "land:<aerial>" or "landFallSpecial"
        bool wasHeld;           // held (grabbed / being thrown) just before: a grab's release is theirs ("captureCut"), not the grabber's ("catchCut")
        // A turn clip that turns the body itself (turnInClip / runTurnInClip), a ledge catch and a skid play at their own length,
        // not squeezed into the sim's state (a standing turn's TURN_FRAMES, a run turn's RUN_TURN_FRAMES, LEDGE_CATCH_FRAMES,
        // SKID_FRAMES): each carries on after it while they go on the same way (standing / walking; sliding, skidding, running on;
        // hanging on; standing), anything else cuts it. turnKey: the clip carrying on ("turn",
        // "runTurn") or null; turnStart: when it started (the time Pick is given, seconds).
        string turnKey;
        float turnStart;
        bool turnCarry;         // a run-turn clip still carrying on: the view keeps the old facing till it's done (as in RUN_TURN)
        string lastLoco;        // the clip key shown last frame (a stop from a run brakes; a run from a run start keeps step)
        float lastSelValue;     // ...and how far into it (the same clip starting over blends instead of jumping back)
        float turnRate = 0.2f;  // the share of a turn the body makes a frame (on the spot, dash-dancing, in the air)
        GlbClip curClip;
        string curKey;
        public string ClipKey => curKey; // (what it plays now: the movement overlay and the foot slide report)
        float fadeLen = 6;
        readonly Dictionary<Transform, (Vector3, Quaternion, Vector3)> blendFrom = new Dictionary<Transform, (Vector3, Quaternion, Vector3)>();
        float curTime, fade = 1, subFrame, furAmt;
        Vector3 furVel;

        static string Clean(string n) => n == null ? null : n.Replace(".", "").Replace(":", "").Replace("/", "").Replace(" ", "_");

        // --- for the Move Lab (GameUI.MoveLab.cs) ---------------------------------------------------------------------------
        bool ownMoveMap; // the rig's move -> clip map copied for this view (edits never reach another fighter's)

        // A move's clip and impact point changed while playing: this view plays it from now on.
        public void SetMoveClip(string animKey, string clip, float impact)
        {
            if (rig == null) return;
            if (!ownMoveMap)
            {
                var own = new RigInfo { anims = rig.anims, rootBone = rig.rootBone, procedural = rig.procedural, moves = new Dictionary<string, (string, float)>(rig.moves), hold = rig.hold, limbs = rig.limbs };
                foreach (var kv in rig.states) own.states[kv.Key] = kv.Value;
                rig = own;
                ownMoveMap = true;
            }
            if (clip == null) rig.moves.Remove(animKey);
            else rig.moves[animKey] = (clip, impact);
        }

        // The clip and impact point this view plays for an anim key (null: none of its own).
        public (string clip, float impact)? MoveClip(string animKey) => rig != null && rig.moves.TryGetValue(animKey, out var e) ? e : ((string, float)?)null;

        // Every clip the model has, by name.
        public List<string> ClipNames()
        {
            var list = new List<string>();
            if (animSource != null) foreach (var c in animSource.clips) if (c != null && c.name != null && !list.Contains(c.name)) list.Add(c.name);
            list.Sort(System.StringComparer.OrdinalIgnoreCase);
            return list;
        }

        // The model's bones a pose offset can turn (not the rig's IK / control helpers, not the prop slots).
        public List<string> PoseBones()
        {
            var list = new List<string>();
            if (body == null) return list;
            foreach (var t in body.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                if (t.GetComponent<Renderer>() != null || n.IndexOf("IK", System.StringComparison.Ordinal) >= 0 || n.StartsWith("control", System.StringComparison.OrdinalIgnoreCase)
                    || n.StartsWith("handslot", System.StringComparison.OrdinalIgnoreCase) || n == "Rig" || t == body.transform || list.Contains(n)) continue;
                list.Add(n);
            }
            return list;
        }

        public FighterView(Transform parent, Fighter f, CharacterDef def, int altIndex)
        {
            this.def = def;
            port = f.port;
            lastFacing = f.facing;
            root = new GameObject("Fighter P" + (f.port + 1) + " " + def.name);
            root.transform.SetParent(parent, false);
            pivot = new GameObject("Pivot").transform;
            pivot.SetParent(root.transform, false);
            pivot.localPosition = new Vector3(0, (float)def.height * 0.5f, 0);
            holder = new GameObject("Holder").transform;
            holder.SetParent(pivot, false);
            holder.localPosition = new Vector3(0, -(float)def.height * 0.5f, 0);
            holder.localRotation = Quaternion.Euler(0, 90, 0); // model +Z front -> pivot +X front

            // (M&M's: the partner the duo adds is drawn as her own model, Yellow)
            string profileId = f.duoSecond && def.duo?.partnerProfile != null ? def.duo.partnerProfile : def.modelProfile;
            ModelLibrary.Profiles.TryGetValue(profileId ?? "", out var profile);
            breakerGlow = profile?.breakerGlow;
            // a skin with a model of its own (Master Chief's Noble Team, Brotato's Demon, the M&M's colours) drawn in place of
            // the profile's model; its clips still come from the profile's (the same skeleton: build_skin.py)
            skinPick = profile?.SkinAt(altIndex);
            // skins of some pieces only (Iron Man: a suit's armour, a Tony under it; one of each, altIndex's ones and hundreds),
            // put on the profile's own model in place of its pieces of that name
            var partSkins = new List<SkinProfile>();
            if (skinPick?.parts != null) { partSkins.Add(skinPick); skinPick = null; }
            if (profile?.skinProfile2 != null && ModelLibrary.Profiles.TryGetValue(profile.skinProfile2, out var prof2)
                && prof2.SkinAt(altIndex / 100) is SkinProfile s2 && s2.parts != null) partSkins.Add(s2);
            var asset = profile != null ? ModelLibrary.Get(skinPick?.file ?? profile.file) : null;
            if (skinPick?.file != null && asset == null) { skinPick = null; asset = profile != null ? ModelLibrary.Get(profile.file) : null; }
            if (profile?.sprite != null && BuildSprite(profile, def)) { } // a 2D pixel-art fighter (FighterView.Sprite.cs)
            else if (profile != null && asset != null)
            {
                isModel = true;
                rig = ModelLibrary.Rigs[profile.rig];
                runTurnInClip = profile.runTurnInClip;
                turnInClip = profile.turnInClip;
                djumpFlip = profile.djumpFlip;
                fullLanding = profile.fullLanding;
                crouchPlay = profile.crouchPlay;
                crouchTuck = profile.crouchTuck;
                fistStates = profile.fists;
                fistsOpen = profile.fistsOpen;
                foreach (var side in new[] { ".l", ".r" })
                {
                    var hand = new List<ViewBone>();
                    foreach (var kv in profile.fistCurl) hand.Add(new ViewBone { bone = kv.Key + side, axis = "x", turn = kv.Value });
                    if (hand.Count > 0) fistCurl.Add(hand);
                }
                crouchKeep = profile.crouchKeep;
                strides = profile.strides;
                stanceProfile = profile;
                if (profile.states.Count > 0 || profile.moves.Count > 0) // this fighter swaps in its own clips for some states / moves
                {
                    var own = new RigInfo { anims = rig.anims, rootBone = rig.rootBone, procedural = rig.procedural, moves = rig.moves, hold = rig.hold, limbs = rig.limbs };
                    foreach (var kv in rig.states) own.states[kv.Key] = kv.Value;
                    foreach (var kv in profile.states) own.states[kv.Key] = kv.Value;
                    if (profile.moves.Count > 0)
                    {
                        own.moves = new Dictionary<string, (string, float)>(rig.moves);
                        foreach (var kv in profile.moves) own.moves[kv.Key] = kv.Value;
                    }
                    rig = own;
                }
                var model = asset.Instantiate(holder);
                body = model;
                Mats.GlowParts(model, def?.briggs != null ? new Color(1f, 0.93f, 0.72f, 0.055f) : (Color?)null); // its "glow_" parts drawn as light (Kaiser's goggle lenses and the beam they throw in recon)
                foreach (var t in model.GetComponentsInChildren<Transform>(true))
                {
                    string key = Clean(t.name);
                    if (!bones.ContainsKey(key)) bones[key] = t;
                    if (!bones.ContainsKey(t.name)) bones[t.name] = t;
                }
                foreach (var ps in partSkins) PutOnPieces(model, ps);
                foreach (var (file, bone) in profile.attach)
                {
                    var w = ModelLibrary.Get(file);
                    if (w != null && bones.TryGetValue(Clean(bone), out var slot)) attached.Add((w.Instantiate(slot), slot));
                }
                if (profile.stow != null && attached.Count > 0) SetUpStow(profile.stow, model.transform);
                // Props: shown only while a move uses them (golf club, penguin) or an item is held (joint).
                foreach (var mv in def.moves.Values) AddMoveProps(mv, model.transform);
                // Darwin's gauntlets (CharacterDef.gauntlets), worn while they last: skinned round his own hands (tools/fighters/darwin/gauntlets.py)
                if (def.gauntlets != null) { AddWorn("gauntlet_worn_r", model.transform); AddWorn("gauntlet_worn_l", model.transform); }
                if (def.boots != null) { AddWorn("boot_worn_r", model.transform); AddWorn("boot_worn_l", model.transform); }
                // the crewmate can end up doing anyone's moves (his copy): everyone's props are ready on him
                if (def.copiesHits)
                    foreach (var other in GameData.Characters.Values)
                        if (other != def) foreach (var mv in other.moves.Values) AddMoveProps(mv, model.transform);
                // gear the Lego man builds (sword, hard hat): shown from its tier on
                if (def.studs != null) foreach (var g in def.studs.props) AddProp(g.prop, g.bone, model.transform);
                foreach (var g in def.buildProps) AddProp(g.prop, g.bone, model.transform); // Jonesy's blueprint
                if (def.grabProp != null) AddProp(def.grabProp, null, model.transform); // Crazy Dave's chomper, holding someone
                // anyone can end up on Perry's parachute (his up throw), or wearing Freddy's mask (his jumpscare)
                AddPropIfShipped("parachute", null, model.transform);
                AddPropIfShipped(WornMask, "head", model.transform);
                // Club Penguin: the Card-Jitsu element floating over his head, and his black belt's ninja hood
                if (def.enchant != null) foreach (var el in def.enchant.cycle) AddProp("cjsym_" + el, "head", model.transform);
                if (def.ninja != null) AddProp(NinjaMask, "head", model.transform);
                // Mr. Monopoly: the token he's holding, in his hand; and anyone can fly off in his jail cell (his
                // forward / back throw) or be locked up in it (his Go to Jail card)
                if (def.tokens != null && def.tokens.held != null) foreach (var k in def.tokens.kinds) AddProp(def.tokens.held + k, def.tokens.bone, model.transform);
                AddPropIfShipped(Cage, null, model.transform);
                bodyHeight = (float)(def.height * (skinPick != null && skinPick.fit > 0 ? skinPick.fit : profile.fit));
                FitToHeight(model.transform, bodyHeight);
                SizeWornMask(profile);
                animSource = rig.anims != null ? ModelLibrary.Get(rig.anims) : skinPick?.file != null ? ModelLibrary.Get(profile.file) : asset;
                if (animSource == null) animSource = asset;
                foreach (var kv in bones) rest[kv.Key] = (kv.Value, kv.Value.localPosition, kv.Value.localRotation, kv.Value.localScale);
                sharedOk = profile.rig == "sasquatch";
                foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    foreach (var b in smr.bones) if (b != null) skinBones.Add(b.name);
                if (bones.TryGetValue("hips", out var hipsBone)) { hipsRest = hipsBone.localPosition; hipsUp = UpAxis(hipsBone); }
                // a skin on another body's clips (an M&M of Yellow's build leading with Red's moves): the hips' height rescaled
                if (skinPick?.file != null && animSource != asset && animSource.template != null)
                    foreach (var t in animSource.template.GetComponentsInChildren<Transform>(true))
                        if (t.name == "hips") { foreignHips = t.localPosition; retarget = (t.localPosition - hipsRest).sqrMagnitude > 1e-8f; break; }
                foreach (var k in profile.states.Keys) ownStates.Add(k);
                foreach (var kv in profile.blends) blends[kv.Key] = kv.Value;
                if (profile.landSettle >= 0) landSettle = profile.landSettle;
                ledgeShift = profile.ledgeShift;
                keepLunge = profile.keepLunge;
                if (rig.rootBone != null && bones.TryGetValue(Clean(rig.rootBone), out rootBone)) { rootBoneRest = rootBone.localPosition; rootUp = UpAxis(rootBone); if ((rootParent = rootBone.parent) != null) rootParentRest = rootParent.localPosition; }
                foreach (var kv in rig.limbs)
                    if (bones.TryGetValue(Clean(kv.Value), out var lt)) { limbs[kv.Key] = lt; limbRest[kv.Key] = lt.localRotation; }
                Stylize(model, def, altIndex, profile.posterize, profile, f.duoSecond ? def.modelAccent : def.modelColor);
                if (profile.bulbBone != null && bones.TryGetValue(Clean(profile.bulbBone), out bulbBone)) bulbScale = bulbBone.localScale;
                if (profile.dome != null) BuildDome(model, profile.dome); // (Darwin's glass dome: FighterView.Dome.cs)
                // Morphs: a move turns the fighter into another model (the Petercopter).
                foreach (var kv in profile.morphs)
                {
                    var ma = ModelLibrary.Get(kv.Value);
                    if (ma == null) continue;
                    var mgo = ma.Instantiate(holder);
                    // a morph can be its own size (Beast Boy's mouse is tiny, his rhino long and low)
                    FitToHeight(mgo.transform, profile.morphHeights.TryGetValue(kv.Key, out float mh) ? mh : (float)def.height);
                    int firstMat = mats.Count;
                    Stylize(mgo, def, altIndex, profile.posterize);
                    if (profile.morphHue.TryGetValue(kv.Key, out float hue))
                        for (int i = firstMat; i < mats.Count; i++) mats[i].SetFloat("_Hue", mats[i].GetFloat("_Hue") + hue);
                    Transform rotor = null;
                    var mbones = new Dictionary<string, Transform>();
                    foreach (var t in mgo.GetComponentsInChildren<Transform>(true))
                    {
                        if (t.name == "rotor") rotor = t;
                        if (!mbones.ContainsKey(Clean(t.name))) mbones[Clean(t.name)] = t;
                        if (!mbones.ContainsKey(t.name)) mbones[t.name] = t;
                    }
                    mgo.SetActive(false);
                    // an animated morph (a running rhino) loops its own clip: the one named for the move, else its first
                    var mclip = profile.morphClips.TryGetValue(kv.Key, out var mcn) ? ma.Clip(mcn) : null;
                    if (mclip == null && ma.clips.Count > 0) mclip = ma.clips[0];
                    morphs[kv.Key] = (mgo, rotor, mbones, mclip);
                    morphAssets[kv.Key] = ma;
                    morphRest[kv.Key] = (mgo.transform.localPosition, mgo.transform.localRotation,
                                         profile.morphHeights.TryGetValue(kv.Key, out float mh2) ? mh2 : (float)def.height, mgo.transform.localScale);
                }
                furAmt = (float)def.height * 0.012f * profile.fur;
                foreach (var m in mats)
                {
                    m.SetFloat("_FurAmt", furAmt);
                    m.SetFloat("_FurUV", furAmt > 0 && m.name.StartsWith("fur") ? 1 : 0);
                }
            }
            else BuildCapsule(def);
            react = new HitReactor(root.transform, pivot, holder, (float)def.height, body != null ? body.transform : null, profile?.hitReact, () => Feel.CombatFeel.Reaction);
            trail = new SwingTrail(parent);
            trail2 = new SwingTrail(parent, additive: true);
            trailB = new SwingTrail(parent);
            trailB2 = new SwingTrail(parent, additive: true);
            for (int i = 0; i < accents.Length; i++) accents[i] = new SwingTrail(parent) { streak = true };
            glints = new ChargeGlints(parent);
            BuildPsychic(parent); // Darwin's purple motes and levitation glow (FighterView.Psychic.cs)
            if (isModel && profile.treads != null) BuildTreads(profile.treads);
            if (isModel && profile.aimFists.Count > 0) aimFists = profile.aimFists;
            if (isModel && profile.armSpread != 0)
            {
                spreadDeg = profile.armSpread;
                bones.TryGetValue("upperarml", out spreadL);
                bones.TryGetValue("upperarmr", out spreadR);
                bones.TryGetValue("chest", out spreadChest);
            }
            if (isModel && profile.cloth != null)
            {
                clothSpec = profile.cloth;
                foreach (var b in profile.cloth.bones)
                    if (bones.TryGetValue(Clean(b), out var ct)) clothBones.Add((ct, ct.localRotation));
                clothTip = new Vector3[clothBones.Count];
                clothVel = new Vector3[clothBones.Count];
            }

            // Ice block for the freeze ray, shown while FROZEN.
            ice = Mats.Primitive(PrimitiveType.Cube, root.transform, Mats.Unlit(new Color(0.75f, 0.94f, 1f, 0.5f)));
            ice.transform.localScale = new Vector3((float)def.ecbW * 2.8f, (float)def.height * 1.08f, (float)def.ecbW * 2.4f);
            ice.transform.localPosition = new Vector3(0, (float)def.height * 0.52f, 0);
            ice.SetActive(false);
            // A mound of dirt round someone buried in the floor (the Lego man's down throw).
            mound = Mats.Primitive(PrimitiveType.Sphere, root.transform, Mats.Toon(new Color(0.42f, 0.3f, 0.2f)));
            mound.transform.localScale = new Vector3((float)def.ecbW * 2.4f, (float)def.height * 0.16f, (float)def.ecbW * 2.0f);
            mound.SetActive(false);

            var portColor = Mats.Hex(PortColors[f.player % 4]); // (a duo's partner: its player's colour)
            // Shield bubble (Smash-style): see-through, the player's colour, bright rim.
            shieldColor = portColor;
            soulShield = profile?.shieldStyle == "soul";
            if (soulShield) shieldColor = new Color(0.9f, 0.95f, 1f); // the Knight: a shell of white SOUL
            var bubble = Shader.Find("BrawlCircuit/ShieldBubble");
            bubbleQuad = bubble != null;
            shieldMat = bubbleQuad ? new Material(bubble) : Mats.Unlit(new Color(portColor.r, portColor.g, portColor.b, 0.35f));
            shieldMat.SetColor("_Color", bubbleQuad ? shieldColor : new Color(shieldColor.r, shieldColor.g, shieldColor.b, 0.35f));
            shield = Mats.Primitive(bubbleQuad ? PrimitiveType.Quad : PrimitiveType.Sphere, parent, shieldMat);
            shield.name = "shield";
            // Dizzy stars (a broken shield's stun, Donny's crash): three yellow stars circling the head, orange streaks behind them.
            for (int i = 0; i < stars.Length; i++)
            {
                stars[i] = new GameObject("dizzy star");
                stars[i].transform.SetParent(parent, false);
                stars[i].AddComponent<MeshFilter>().sharedMesh = EffectsView.Star5Mesh();
                stars[i].AddComponent<MeshRenderer>().sharedMaterial = Mats.Unlit(new Color(1f, 0.9f, 0.3f));
                var tr = stars[i].AddComponent<TrailRenderer>();
                tr.sharedMaterial = Mats.Glow(Color.white);
                tr.time = 0.13f;
                tr.minVertexDistance = 0.3f;
                tr.startColor = new Color(1f, 0.62f, 0.12f, 0.9f);
                tr.endColor = new Color(1f, 0.35f, 0.05f, 0f);
                tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                tr.emitting = false;
                starTrails[i] = tr;
                stars[i].SetActive(false);
            }
            plat = Mats.Primitive(PrimitiveType.Cylinder, parent, Mats.Toon(new Color(0.87f, 0.91f, 1f)));
            plat.transform.localScale = new Vector3(14, 0.6f, 14);
            var tagGo = new GameObject("Tag P" + (f.player + 1));
            tagGo.transform.SetParent(parent, false);
            tag = tagGo.AddComponent<TextMesh>();
            tag.text = f.charId == HomeRun.Bag ? "" : "P" + (f.player + 1) + "\n▼";
            tag.color = portColor;
            tag.anchor = TextAnchor.LowerCenter;
            tag.alignment = TextAlignment.Center;
            tag.fontSize = 48;
            tag.characterSize = 0.875f;
            // A runtime TextMesh has no font until one is assigned.
            var font = WorldFont();
            if (font != null)
            {
                tag.font = font;
                tagGo.GetComponent<MeshRenderer>().sharedMaterial = font.material;
                TagOutline(tagGo, tag, font);
            }
        }

        // Where the tag goes: over their head. When two would lie on each other the later player's steps aside, next to the
        // earlier one's, and goes over it only when there's no room beside; it is kept under the match clock and on the screen
        // (over their own body, if need be). Eased, so it doesn't jump as they pass.
        public static bool NoTags; // (an ultimate's close-up: nobody's in the way of its name)
        static readonly Vector3[] tagAt = new Vector3[16]; // (x, y, the frame it was put there)
        const float TagWide = 7.5f, TagTall = 9.5f;
        float tagLift, tagShift;

        static bool TagFree(int me, float x, float y)
        {
            for (int i = 0; i < me; i++)
                if (Time.frameCount - tagAt[i].z <= 1 && Mathf.Abs(tagAt[i].x - x) < TagWide - 0.05f && Mathf.Abs(tagAt[i].y - y) < TagTall * 0.85f) return false;
            return true;
        }

        // How far down a tag at (x, y) has to come to be clear of the clock and the screen's top edge.
        static float TagDrop(float x, float y)
        {
            var cam = Camera.main;
            if (cam == null) return 0;
            Vector3 foot = cam.WorldToViewportPoint(new Vector3(x, y, 0)), top = cam.WorldToViewportPoint(new Vector3(x, y + TagTall, 0));
            float unit = (top.y - foot.y) / TagTall;
            if (top.z <= 0 || unit <= 0 || foot.y > 1.05f) return 0; // (well off the top: the edge bubble shows them)
            float sw = Screen.width, sh = Mathf.Max(1, Screen.height), k = Mathf.Min(sw / 1920f, sh / 1080f); // (the HUD's canvas)
            bool clock = Mathf.Abs(top.x - 0.5f) * sw < 145 * k + TagWide * 0.5f * unit * sh;
            float limit = clock ? 1 - ((sh - 1080 * k) / 2 + 100 * k) / sh : 0.985f;
            return Mathf.Clamp((top.y - limit) / unit, 0, 40);
        }

        Vector3 TagSpot(float x, float y, float dtFrames)
        {
            int me = port % tagAt.Length;
            float toX = x, toY = y - TagDrop(x, y);
            if (!TagFree(me, toX, toY))
            {
                float best = TagWide * 1.7f, bestX = float.NaN;
                for (int i = 0; i < me; i++)
                    if (Time.frameCount - tagAt[i].z <= 1)
                        for (int side = -1; side <= 1; side += 2)
                        {
                            float at = tagAt[i].x + side * TagWide, off = Mathf.Abs(at - x);
                            if (off < best && TagFree(me, at, toY)) { best = off; bestX = at; }
                        }
                if (!float.IsNaN(bestX)) toX = bestX;
                else for (int up = 0; up < 3 && !TagFree(me, toX, toY); up++) toY += TagTall;
            }
            float ease = 1 - Mathf.Pow(0.8f, dtFrames);
            tagLift = Mathf.Lerp(tagLift, toY - y, ease);
            tagShift = Mathf.Lerp(tagShift, toX - x, ease);
            tagAt[me] = new Vector3(toX, toY, tag.gameObject.activeSelf ? Time.frameCount : -9);
            return new Vector3(x + tagShift, y + tagLift, 0);
        }

        // A thick outline round the tag's lettering: black at half opacity (TextOutline.shader: copies of the text in a ring
        // behind it, each pixel drawn once, so the band is even).
        static Material outlineMat;
        const float OutlineWidth = 0.32f; // (world units: about a twelfth of the letters' height)

        static void TagOutline(GameObject tagGo, TextMesh tag, Font font)
        {
            if (outlineMat == null)
            {
                var sh = Shader.Find("BrawlCircuit/TextOutline");
                if (sh == null) return;
                outlineMat = new Material(sh) { mainTexture = font.material.mainTexture };
                outlineMat.SetColor("_Color", new Color(0, 0.02f, 0.06f, 0.8f));
                // (a dynamic font's atlas can be rebuilt bigger: the outline follows it)
                Font.textureRebuilt += rebuilt => { if (rebuilt == font && outlineMat != null) outlineMat.mainTexture = font.material.mainTexture; };
            }
            const int n = 12;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n;
                var go = new GameObject("outline");
                go.transform.SetParent(tagGo.transform, false);
                go.transform.localPosition = new Vector3(Mathf.Cos(a) * OutlineWidth, Mathf.Sin(a) * OutlineWidth, 0.05f);
                var copy = go.AddComponent<TextMesh>();
                copy.text = tag.text;
                copy.font = font;
                copy.anchor = tag.anchor;
                copy.alignment = tag.alignment;
                copy.fontSize = tag.fontSize;
                copy.characterSize = tag.characterSize;
                copy.fontStyle = tag.fontStyle;
                go.GetComponent<MeshRenderer>().sharedMaterial = outlineMat;
            }
        }

        // The game's own lettering, for words in the world itself (the menus': GameUI.Hub.cs); the built-in one if it's missing.
        static Font worldFont;
        internal static Font WorldFont() => worldFont != null ? worldFont : worldFont = Resources.Load<Font>("BrawlCircuit/Fonts/BarlowCondensed-ExtraBoldItalic") ?? BuiltinFont();

        static Font builtinFont;
        internal static Font BuiltinFont()
        {
            if (builtinFont != null) return builtinFont;
            foreach (var name in new[] { "LegacyRuntime.ttf", "Arial.ttf" })
            {
                try { builtinFont = Resources.GetBuiltinResource<Font>(name); } catch (System.Exception) { }
                if (builtinFont != null) break;
            }
            return builtinFont;
        }

// How far through its hit clip a stunned fighter is: into the worst of it at the clip's own speed, then the way back spread over
        // the stun that is left, so they never stand calmly while they still can't move. In the air there's no way back until they
        // land or can act: they hang in the worst of it.
        const float Worst = 0.3f;
        static float Reeling(Fighter f, float fr, float length)
        {
            float v = (fr + 2) / length;
            if (v <= Worst) return v;
            if (!f.grounded) return Worst;
            float peak = Worst * length - 2, end = Mathf.Max(length - 2, fr + (float)f.hitstun);
            return Mathf.Min(1, Worst + (1 - Worst) * (fr - peak) / Mathf.Max(1, end - peak));
        }

                void FitToHeight(Transform model, float height)
        {
            // Bounds of the body meshes (weapons in hand slots and hidden move props excluded:
            // a parachute over the head would otherwise shrink the whole fighter).
            var b = new Bounds();
            bool any = false;
            float feet = float.MaxValue; // his lowest point (a baked mesh's bounds reach a little past it, which left him standing on air)
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                if (r.transform.parent != null && r.transform.parent.name.ToLower().Contains("handslot")) continue;
                if (IsProp(r.transform)) continue;
                Bounds rb;
                if (r is SkinnedMeshRenderer smr && smr.sharedMesh != null)
                {
                    smr.BakeMesh(tmpMesh);
                    rb = TransformBounds(smr.transform, tmpMesh.bounds);
                    tmpMesh.GetVertices(tmpVerts);
                    foreach (var p in tmpVerts) feet = Mathf.Min(feet, holder.InverseTransformPoint(smr.transform.TransformPoint(p)).y);
                }
                else rb = r.bounds;
                if (!any) { b = rb; any = true; }
                else b.Encapsulate(rb);
            }
            if (!any) return;
            var local = holder.InverseTransformPoint(b.min);
            float h = Mathf.Max(0.001f, b.size.y / Mathf.Max(0.0001f, holder.lossyScale.y));
            float s = height / h;
            model.localScale *= s;
            model.localPosition = new Vector3(0, -(feet < float.MaxValue ? feet : local.y) * s, 0);
        }

        bool IsProp(Transform t)
        {
            foreach (var p in props.Values)
                if (p != null && t.IsChildOf(p.transform)) return true;
            return false;
        }

        static readonly Mesh tmpMesh = new Mesh();
        static readonly List<Vector3> tmpVerts = new List<Vector3>();

        static Bounds TransformBounds(Transform t, Bounds b)
        {
            var c = t.TransformPoint(b.center);
            var e = b.extents;
            var ext = new Vector3(
                Mathf.Abs(t.right.x * e.x * t.lossyScale.x) + Mathf.Abs(t.up.x * e.y * t.lossyScale.y) + Mathf.Abs(t.forward.x * e.z * t.lossyScale.z),
                Mathf.Abs(t.right.y * e.x * t.lossyScale.x) + Mathf.Abs(t.up.y * e.y * t.lossyScale.y) + Mathf.Abs(t.forward.y * e.z * t.lossyScale.z),
                Mathf.Abs(t.right.z * e.x * t.lossyScale.x) + Mathf.Abs(t.up.z * e.y * t.lossyScale.y) + Mathf.Abs(t.forward.z * e.z * t.lossyScale.z));
            return new Bounds(c, ext * 2);
        }

        // altIndex: which of its colours (0: its own); one with skins (the crewmate's) is recoloured, any other hue-shifted.
        // color: its rim light and tint (the character's colour; a duo's partner: the accent, Yellow's)
        void Stylize(GameObject model, CharacterDef def, int altIndex, float posterize, ModelProfile profile = null, int? color = null)
        {
            var sig = Mats.Hex(color ?? def.modelColor);
            bool skinned = profile != null && profile.skins.Count > 0;
            var skin = skinned ? profile.SkinAt(altIndex) : null;
            var table = SkinTable.Get(skin?.table);
            if (skin != null) foreach (var sc in skin.colors.Values) { sig = sc; break; } // its rim light and tint in the new colour too
            if (skin?.swatch != null) sig = skin.swatch.Value; // (a skin model: its own colour's rim light and tint)
            if (profile != null) { tint = sig; shade = profile.shade; rimAmt = profile.rimAmt; tintAmt = profile.tintAmt; }
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                if (profile != null)
                    foreach (var only in profile.skinOnly) // a part only some skins have (Luxo Plant's spots)
                        if (r.name.StartsWith(only) || System.Array.Exists(r.sharedMaterials, m => m != null && m.name.StartsWith(only)))
                            r.enabled = skin != null && skin.colors.ContainsKey(only);
                var inst = r.materials; // per-fighter instances (flashes, hue shift)
                foreach (var m in inst)
                {
                    m.SetColor("_Rim", sig * rimAmt);
                    m.SetColor("_Tint", def?.briggs != null && m.name.StartsWith("BrawlCircuit/Unlit") ? Color.white : sig); // (his headlamp's light keeps its own colour)
                    m.SetFloat("_TintAmt", tintAmt);
                    m.SetFloat("_Hue", !skinned && altIndex > 0 ? 0.33f * altIndex : 0);
                    if (skin != null)
                        foreach (var sc in skin.colors)
                            if (m.name.StartsWith(sc.Key)) m.SetColor("_Color", sc.Value);
                    bool painted = false; // (a painted skin: its own base colour on the same UVs)
                    if (skin != null)
                        foreach (var pt in skin.paint)
                            if (m.name.StartsWith(pt.Key) && SkinTexture(pt.Value) is Texture2D st) { m.SetTexture("_MainTex", st); painted = true; }
                    m.SetFloat("_Posterize", posterize);
                    // no ink outline around cut-out decals (it would trace the whole card)
                    m.SetFloat("_Outline", m.HasProperty("_Cutoff") && m.GetFloat("_Cutoff") > 0 ? 0 : 0.0035f);
                    BrawlCircuit.Render.Looks.Apply(m, profile?.look ?? "cartoon"); // how the light sits on it (Runtime/Render/Looks.cs)
                    if (profile != null && profile.seeThrough.Exists(r.name.StartsWith)) Mats.SeeThrough(m);
                    if (profile?.look == "painted") { m.SetFloat("_KeepColour", 1); m.SetFloat("_Sat", 1.14f); } // the lights keep its paint's colours (Toon.shader), a little richer
                    if (painted && skin.flow != null) FlowOn(m, skin, sig);
                    else if (table != null && !painted && m.HasProperty("_SkinOn"))
                    {
                        m.SetTexture("_Skin", table.texture);
                        m.SetFloat("_SkinOn", 1);
                        if (skin.gold) { m.SetFloat("_Spec", 0.9f); m.SetFloat("_Gloss", 60); m.SetFloat("_Metal", 1); m.SetFloat("_Sat", 1.1f); }
                    }
                    if (m.name.Contains("_Mouth")) StyleMouth(m, altIndex, skin != null && !skin.gold ? table : null); // (FighterView.Face.cs)
                    mats.Add(m);
                }
                r.materials = inst;
            }
        }

        // A painted skin's base-colour map (StreamingAssets/<file>), loaded once and shared (sRGB, as GlbLoader's colour maps).
        static readonly Dictionary<string, Texture2D> skinTextures = new Dictionary<string, Texture2D>();
        static Texture2D SkinTexture(string file)
        {
            if (skinTextures.TryGetValue(file, out var t)) return t;
            t = null;
            string path = System.IO.Path.Combine(Application.streamingAssetsPath, file);
            if (System.IO.File.Exists(path))
            {
                t = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = "skin " + file, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, anisoLevel = 4 };
                if (!t.LoadImage(System.IO.File.ReadAllBytes(path), true)) { Object.Destroy(t); t = null; }
            }
            else Debug.LogWarning("[BrawlCircuit] Skin texture missing: " + path);
            skinTextures[file] = t;
            return t;
        }

        void BuildCapsule(CharacterDef def)
        {
            var body = Mats.Toon(Mats.Hex(def.modelColor), null, 0.0035f);
            body.SetColor("_Rim", Mats.Hex(def.modelColor));
            mats.Add(body);
            float h = (float)def.height;
            var torso = Mats.Primitive(PrimitiveType.Capsule, holder, body);
            torso.transform.localScale = new Vector3(h * 0.35f, h * 0.38f, h * 0.35f);
            torso.transform.localPosition = new Vector3(0, h * 0.45f, 0);
            var head = Mats.Primitive(PrimitiveType.Sphere, holder, body);
            head.transform.localScale = Vector3.one * h * 0.32f;
            head.transform.localPosition = new Vector3(0, h * 0.85f, 0.05f * h);
        }

        readonly Dictionary<string, GameObject> props = new Dictionary<string, GameObject>();
        readonly Dictionary<string, GlbAsset> morphAssets = new Dictionary<string, GlbAsset>();
        readonly Dictionary<string, (Vector3 pos, Quaternion rot, float height, Vector3 scale)> morphRest = new Dictionary<string, (Vector3, Quaternion, float, Vector3)>();
        string shownMorph;                  // the morph drawn last frame (null: his own body): a change puffs (morphPuff)
        public System.Action<float, float, float, string> morphPuff; // (x, y, size, the morph changed into or back from) a transformation's puff, at the middle of what he turns into / back from
        readonly Dictionary<string, (GameObject go, Transform rotor, Dictionary<string, Transform> bones, GlbClip clip)> morphs =
            new Dictionary<string, (GameObject, Transform, Dictionary<string, Transform>, GlbClip)>();
        GameObject body; // the character model (hidden while morphed)
        readonly GameObject ice, mound;
        float sink; // buried: how far into the floor he's drawn
        bool loveShown;
        float rasenganTurn, rasenganTime;

        // Naruto's Rasengan (its "ball" node) spins, faster and faster the longer it's charged: a slow swirl to
        // start, about nine turns a second at a full charge, and it keeps that speed once it's thrust.
        void RasenganSpin(Transform prop, Fighter f, MoveDef mv, float time)
        {
            var ball = FindChild(prop, "ball");
            if (ball == null) return;
            float k = mv.HasCharge ? (float)mv.ChargeFraction(f.chargeFrames) : 0;
            float dt = Mathf.Clamp(time - rasenganTime, 0, 0.1f);
            rasenganTime = time;
            rasenganTurn = (rasenganTurn + dt * (360 + 2900 * k * k)) % 360;
            ball.localRotation = Quaternion.Euler(0, rasenganTurn, 0);
        }

        readonly List<(GameObject go, Transform slot)> attached = new List<(GameObject, Transform)>(); // always-held items (Rick's laser gun)

        // Props are keyed "name|bone": the same model can sit in both hands (Big Lez's pistols).
        static string PropKey(string name, string bone) => name + "|" + (bone ?? "");

        void AddMoveProps(MoveDef mv, Transform modelRoot)
        {
            if (mv.prop != null) AddProp(mv.prop, mv.propBone, modelRoot);
            if (mv.propChoice != null) foreach (var pc in mv.propChoice) AddProp(pc, mv.propBone, modelRoot);
            if (mv.prop2 != null) AddProp(mv.prop2, mv.propBone2, modelRoot);
            if (mv.swapIfItem != null) AddProp(mv.swapIfItem, "handslot.r", modelRoot);
            // held items a move hands out (Sassy's joint, then the lit joint)
            foreach (var e in mv.events) if (e.t == "item" && !string.IsNullOrEmpty(e.id)) AddProp(e.id, "handslot.r", modelRoot);
        }

        // The props anyone might need (another fighter's parachute, mask or cage), only when that fighter's prop is in the
        // build: with the prototype's roster gone these files aren't shipped, and asking for them logged an error a fighter.
        void AddPropIfShipped(string name, string bone, Transform modelRoot)
        {
            if (System.IO.File.Exists(System.IO.Path.Combine(Application.streamingAssetsPath, "models", "props", name + ".glb"))) AddProp(name, bone, modelRoot);
        }

        // A prop worn as clothes are: its mesh is skinned to this fighter's own bones, by name, so it bends with them.
        void AddWorn(string name, Transform modelRoot)
        {
            string key = PropKey(name, null);
            if (props.ContainsKey(key)) return;
            var asset = ModelLibrary.Get("assets/models/props/" + name + ".glb");
            if (asset == null) return;
            var from = asset.Instantiate(modelRoot);
            var go = new GameObject(name);
            go.transform.SetParent(modelRoot, false);
            foreach (var smr in from.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var own = smr.bones;
                for (int i = 0; i < own.Length; i++)
                    if (own[i] != null && bones.TryGetValue(Clean(own[i].name), out var b)) own[i] = b;
                smr.bones = own;
                if (smr.rootBone != null && bones.TryGetValue(Clean(smr.rootBone.name), out var rb)) smr.rootBone = rb;
                smr.transform.SetParent(go.transform, false);
            }
            from.transform.SetParent(null, false); // (its own bones go: nothing may find them by name)
            from.SetActive(false);
            Object.Destroy(from);
            go.SetActive(false);
            props[key] = go;
        }

        void AddProp(string name, string bone, Transform modelRoot)
        {
            string key = PropKey(name, bone);
            if (props.ContainsKey(key)) return;
            var asset = ModelLibrary.Get("assets/models/props/" + name + ".glb");
            if (asset == null) return;
            var parent = bone != null && bones.TryGetValue(Clean(bone), out var slot) ? slot : modelRoot;
            var go = asset.Instantiate(parent);
            Mats.GlowParts(go); // its "glow_" parts drawn as light (Bill's ghost hands)
            go.SetActive(false);
            props[key] = go;
            // a prop with clips of its own (Crazy Dave's chomper; his plants, kept in his hands): its nodes by name
            if (asset.clips.Count > 0)
            {
                var nodes = new Dictionary<string, Transform>();
                foreach (var t in go.GetComponentsInChildren<Transform>(true))
                    if (t != go.transform && !nodes.ContainsKey(t.name)) nodes[t.name] = t;
                propAnims[key] = (asset, nodes);
            }
        }

        readonly Dictionary<string, (GlbAsset asset, Dictionary<string, Transform> nodes)> propAnims = new Dictionary<string, (GlbAsset, Dictionary<string, Transform>)>();
        readonly Dictionary<string, Vector3> swollen = new Dictionary<string, Vector3>(); // props swollen by a charge: their own scale
        int stayInstance = -1;           // the move instance whose prop was left where it was (propStayFrom), there:
        Vector3 stayPos;
        Quaternion stayRot;

        // A shown prop's own clip: the move's propClip, else the one named like the fighter's clip right now, played at
        // the same point in it (the chomper biting as he points; the peashooter staying in his hands).
        void AnimateProp(string key, MoveDef mv, bool moveProp)
        {
            if (curClip == null || !propAnims.TryGetValue(key, out var pa)) return;
            var clip = pa.asset.Clip(moveProp && mv?.propClip != null ? mv.propClip : curClip.name);
            if (clip == null) return;
            clip.Apply(pa.nodes, curTime / Mathf.Max(0.0001f, curClip.duration) * clip.duration);
        }

        // Freddy's jumpscare mask, worn on the head bone (models.json maskScale / maskOffset: its size and place
        // on this head, covering the whole face; checked with the pose viewer's props=freddymaskworn@head*scale^x:y:z).
        const string WornMask = "freddymaskworn";
        const string Cage = "mmcage";
        const string NinjaMask = "cpninjamask";

        void SizeWornMask(ModelProfile profile)
        {
            if (!props.TryGetValue(PropKey(WornMask, "head"), out var go)) return;
            go.transform.localScale = Vector3.one * profile.maskScale;
            go.transform.localPosition = profile.maskOffset;
        }

        // Freddy: his face mask gone (the endoskeleton head shows instead), then the rest of his costume a
        // piece at a time (each costume_<part> mesh hidden, its endo_<part> shown), and his jaw drops open in
        // the jumpscare, chattering.
        Transform maskBone, endoBone, jawBone;
        List<(int stage, Renderer[] costume, Renderer[] endo)> endoParts;

        // A mesh node's renderers: GlbLoader makes one object per material, named <node>_p0, _p1..., and puts
        // skinned ones at the model root (not under the node), so they're found by name.
        Renderer[] Meshes(string name)
        {
            var list = new List<Renderer>();
            if (body != null)
                foreach (var r in body.GetComponentsInChildren<Renderer>(true))
                    if (IsPrimitiveOf(r.name, name)) list.Add(r);
            return list.ToArray();
        }

        // A mesh with any halves split off it (<name>_left / _right: tools/fighters/split_mesh_side.py).
        Renderer[] Halves(string name)
        {
            var list = new List<Renderer>(Meshes(name));
            list.AddRange(Meshes(name + "_left"));
            list.AddRange(Meshes(name + "_right"));
            return list.ToArray();
        }

        static bool IsPrimitiveOf(string objName, string node)
        {
            if (!objName.StartsWith(node + "_p") || objName.Length == node.Length + 2) return false;
            for (int i = node.Length + 2; i < objName.Length; i++) if (!char.IsDigit(objName[i])) return false;
            return true;
        }
        Vector3 maskScale, endoScale;
        Quaternion jawRest;

        // Luxo Jr.'s bulb (models.json "bulbBone"): gone while a new one grows after a Bulb Shot / down air (the move cooldown),
        // lit again for his down special and up smash, and broken off in his down smash's slam until its recovery.
        Transform bulbBone;
        Vector3 bulbScale;

        void UpdateBulb(Fighter f)
        {
            bool lit = f.cooldown <= 0 || f.move == "dspecial" || f.move == "usmash";
            if (f.move == "dsmash" && f.stateFrame >= 16 && f.stateFrame < 40) lit = false;
            bulbBone.localScale = lit ? bulbScale : bulbScale * 0.001f;
        }

        void UpdateEndo(Fighter f, float time)
        {
            var en = def.endo;
            if (en == null) return;
            if (maskBone == null && en.maskBone != null && bones.TryGetValue(Clean(en.maskBone), out maskBone)) maskScale = maskBone.localScale;
            if (endoBone == null && en.endoBone != null && bones.TryGetValue(Clean(en.endoBone), out endoBone)) endoScale = endoBone.localScale;
            if (jawBone == null && en.jawBone != null && bones.TryGetValue(Clean(en.jawBone), out jawBone)) jawRest = jawBone.localRotation;
            bool unmasked = f.endoStage > 0;
            if (maskBone != null) maskBone.localScale = unmasked ? Vector3.one * 0.001f : maskScale;
            if (endoBone != null) endoBone.localScale = unmasked ? endoScale : Vector3.one * 0.001f;
            if (endoParts == null)
            {
                endoParts = new List<(int, Renderer[], Renderer[])>();
                for (int i = 0; i < en.parts.Count; i++) // (a part split in halves: tools/fighters/split_mesh_side.py)
                    endoParts.Add((i + 1, Halves("costume_" + en.parts[i]), Halves("endo_" + en.parts[i])));
            }
            foreach (var (stage, costume, endo) in endoParts)
            {
                bool off = f.endoStage >= stage;
                foreach (var r in costume) if (r.enabled == off) r.enabled = !off;
                foreach (var r in endo) if (r.enabled != off) r.enabled = off;
            }
            if (jawBone != null)
            {
                bool open = f.move != null && f.state == FState.THROW && en.jawIn.Contains(f.move);
                float a = open ? 34 + 8 * Mathf.Sin(time * 50) : 0;
                jawBone.localRotation = jawRest * Quaternion.AngleAxis(-a, Vector3.right); // -x drops it (checked with the pose viewer's turn=jaw:x:-34)
            }
        }

        // A move's meshSwap (Iron Man's back throw: his left gauntlet hidden, Tony's own hand under it shown) over its frames,
        // on top of what the armour's state shows (UpdateEndo sets those back every frame).
        readonly Dictionary<string, Renderer[]> swapMeshes = new Dictionary<string, Renderer[]>();
        void UpdateMeshSwap(Fighter f)
        {
            var mv = f.move != null && (f.state == FState.ATTACK || f.state == FState.AIR_ATTACK || f.state == FState.SPECIAL || f.state == FState.THROW) ? def.Move(f.move) : null;
            if (mv == null || mv.meshFrom < 0 || f.stateFrame < mv.meshFrom || f.stateFrame > mv.meshTo) return;
            Renderer[] Get(string n) { if (!swapMeshes.TryGetValue(n, out var r)) swapMeshes[n] = r = Meshes(n); return r; }
            if (mv.meshOff != null) foreach (var n in mv.meshOff) foreach (var r in Get(n)) r.enabled = false;
            if (mv.meshOn != null) foreach (var n in mv.meshOn) foreach (var r in Get(n)) r.enabled = true;
        }

        // WALL-E's neck: during a move's viewNeck frames the head bone slides up out of the body (eased out
        // and back), along the direction it points at rest, by neckUp x his height.
        Transform neckBone;
        Vector3 neckRest;
        Quaternion neckRestRot;
        void UpdateNeck(Fighter f)
        {
            var mv = f.move != null && (f.state == FState.ATTACK || f.state == FState.AIR_ATTACK || f.state == FState.SPECIAL) ? def.Move(f.move) : null;
            bool on = mv != null && mv.neckFrom >= 0 && f.stateFrame >= mv.neckFrom && f.stateFrame <= mv.neckTo;
            if (neckBone == null)
            {
                if (!on || !rest.TryGetValue("head", out var hr) || hr.t.parent == null) return;
                neckBone = hr.t;
                neckRest = hr.p;
                neckRestRot = hr.r;
            }
            float k = 0;
            if (on)
            {
                float u = (f.stateFrame - mv.neckFrom + subFrame) / Mathf.Max(1, mv.neckTo - mv.neckFrom);
                k = Mathf.Min(1, Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI) * 1.6f); // out fast, held, back in
            }
            // along the way the head bone points at rest, neckUp x his height (sim units: the fighter root's own units)
            var parent = neckBone.parent;
            var dir = parent.TransformDirection(neckRestRot * Vector3.up).normalized;
            var offset = dir * (float)(def.height * (on ? mv.neckUp : 0)) * k * root.transform.lossyScale.y;
            neckBone.localPosition = neckRest + parent.InverseTransformVector(offset);
        }

        // A crouch that folds the body away (WALL-E boxing himself up): the profile's crouchTuck bones shrink toward
        // their joints as he crouches and grow back as he stands; crouchKeep bones (children of a shrunk one) are
        // scaled back up so what hangs off them keeps its size. The crouch clip squares those bones up first.
        void UpdateTuck(Fighter f, float dtFrames)
        {
            if (crouchTuck == null || crouchTuck.Count == 0) return;
            tuck = Mathf.MoveTowards(tuck, f.state == FState.CROUCH && f.grounded ? 1 : 0, dtFrames / 8f);
            float k = Mathf.SmoothStep(0, 1, tuck);
            foreach (var kv in crouchTuck)
                if (rest.TryGetValue(Clean(kv.Key), out var r))
                    r.t.localScale = Vector3.Scale(r.s, Vector3.Lerp(Vector3.one, kv.Value, k));
            foreach (var b in crouchKeep)
            {
                if (!rest.TryGetValue(Clean(b), out var r) || r.t.parent == null) continue;
                var shrink = Vector3.one;
                foreach (var kv in crouchTuck)
                    if (Clean(kv.Key) == Clean(r.t.parent.name)) shrink = Vector3.Lerp(Vector3.one, kv.Value, k);
                r.t.localScale = new Vector3(r.s.x / shrink.x, r.s.y / shrink.y, r.s.z / shrink.z);
            }
        }

        // Bones a move turns or stretches (the crewmate's lid opening, his tongue shooting out), easing in and out;
        // the character's hidden bones (the tongue) are shrunk away except while a move stretches them.
        readonly Dictionary<string, (Transform t, Quaternion rot, Vector3 scale)> viewBoneRest = new Dictionary<string, (Transform, Quaternion, Vector3)>();

        bool ViewBoneRest(string name, out (Transform t, Quaternion rot, Vector3 scale) r)
        {
            if (viewBoneRest.TryGetValue(name, out r)) return r.t != null;
            bones.TryGetValue(Clean(name), out var t);
            r = (t, t != null ? t.localRotation : Quaternion.identity, t != null ? t.localScale : Vector3.one);
            viewBoneRest[name] = r;
            return t != null;
        }

        HashSet<string> grown = new HashSet<string>(), grownLast = new HashSet<string>();
        readonly HashSet<string> turnBones = new HashSet<string>(); // bones some move has turned (only these get their turn put back)

        void UpdateViewBones(Fighter f)
        {
            // bones tucked away last frame back where they belong first (put away again at the end if they still are: Tuck)
            foreach (var kv in tuckedFrom) if (kv.Key != null) kv.Key.localPosition = kv.Value;
            tuckedFrom.Clear();
            bool inMove = f.state == FState.ATTACK || f.state == FState.AIR_ATTACK || f.state == FState.SPECIAL || f.state == FState.THROW;
            var mv = inMove && f.move != null ? def.Move(f.move) : null;
            var shown = new HashSet<string>();
            var turned = new HashSet<string>();
            var posed = new HashSet<string>(); // ...turned some way this frame
            float fr = f.stateFrame + subFrame;
            // grabbing and holding on (Cuphead's fists on their collar): the grab move's bones, held where they are at full
            bool holding = f.state == FState.GRAB_HOLD || f.state == FState.PUMMEL;
            if (f.state == FState.GRAB || holding)
            {
                mv = def.Move(f.move ?? "grab") ?? def.Move("grab");
                if (mv != null && mv.viewBones.Count == 0) mv = null;
                if (holding) fr = 30;
            }
            if (mv != null)
                foreach (var vb in mv.viewBones)
                {
                    if (!ViewBoneRest(vb.bone, out var r)) continue;
                    float ease = Mathf.Max(1, vb.ease);
                    float k = Mathf.Clamp01(Mathf.Min((fr - vb.from) / ease, (vb.to - fr) / ease));
                    if (vb.add) { AddTurn(r.t, vb, k); continue; } // a pose offset on top of the clip (the Move Lab's)
                    // (a bone turned in more than one window, Cuphead's fingers: one that's over doesn't undo one that's on)
                    if (vb.turn != 0 && !(k <= 0 && !vb.spin && turned.Contains(vb.bone)))
                    {
                        // a spin goes once round over the window (the Lego man's head flipping), a turn eases out and back
                        Turn(r, vb, vb.spin ? Mathf.SmoothStep(0, 1, Mathf.Clamp01((fr - vb.from) / Mathf.Max(1, vb.to - vb.from))) : k);
                        turned.Add(vb.bone);
                        turnBones.Add(vb.bone);
                        if (k > 0) posed.Add(vb.bone);
                    }
                    if (vb.move != null && vb.move.Length == 3 && vb.fist != null)
                    {
                        // fired off (Baymax's rocket fists): the forearm goes, a fist flies out along the move and back
                        if (fr > vb.from && fr < vb.to) { Fist(r, vb, k); fistsOut.Add(vb.bone); }
                    }
                    else if (vb.move != null && vb.move.Length == 3 && k > 0)
                    {
                        Slide(r.t, vb, k);
                        slid.Add(vb.bone);
                    }
                    if (vb.stretch != 0 && vb.keep) // always there: stretched from its own length (WALL-E's telescoping arm)
                    {
                        r.t.localScale = new Vector3(r.scale.x, r.scale.y * Mathf.Lerp(1, (float)vb.stretch, k), r.scale.z);
                        grown.Add(vb.bone);
                    }
                    else if (vb.stretch != 0)
                    {
                        if (k > 0.01f) shown.Add(vb.bone);
                        r.t.localScale = k > 0.01f ? new Vector3(r.scale.x, r.scale.y * (float)vb.stretch * k, r.scale.z) : r.scale * 0.001f;
                    }
                }
            // a copied move whose owner drops their jaw (Freddy's jumpscare): his own mouth opens wide through it
            if (mv != null && def.mouth != null && !turned.Contains(def.mouth.bone) && OwnerOpensJaw(f.move) && ViewBoneRest(def.mouth.bone, out var mr))
            {
                float ease = Mathf.Max(1, def.mouth.ease);
                Turn(mr, def.mouth, Mathf.Clamp01(Mathf.Min(fr / ease, (mv.total - fr) / ease)));
                turned.Add(def.mouth.bone);
                turnBones.Add(def.mouth.bone);
            }
            // fists back on: their forearms shown again (the rocket fist's arm stays hidden while that's out), the flying ones put away
            foreach (var b in fistsLast)
            {
                if (fistsOut.Contains(b)) continue;
                if (fists.TryGetValue(b, out var fgo)) fgo.SetActive(false);
                if (!(def.hatBone == b && f.hatOut) && ViewBoneRest(b, out var fr0)) fr0.t.localScale = fr0.scale;
            }
            (fistsLast, fistsOut) = (fistsOut, fistsLast);
            fistsOut.Clear();
            // slid-out bones back in place (and their springs away) once nothing moves them
            foreach (var b in slidLast)
                if (!slid.Contains(b) && bones.TryGetValue(Clean(b), out var st) && slideRest.TryGetValue(st, out var sp)) st.localPosition = sp;
            foreach (var kv in springs)
                if (!slid.Contains(kv.Key) && kv.Value.enabled) kv.Value.enabled = false;
            (slidLast, slid) = (slid, slidLast);
            slid.Clear();
            // stretched bones back to their own length once nothing stretches them
            foreach (var b in grownLast)
                if (!grown.Contains(b) && ViewBoneRest(b, out var gr)) gr.t.localScale = gr.scale;
            (grownLast, grown) = (grown, grownLast);
            grown.Clear();
            // fists in the states its profile makes them in: its fists mesh shown in place of its open hands, or its fingers
            // curled shut (Cuphead), each hand left to a move that poses its fingers itself (his finger gun)
            bool fist = FistState(f);
            // (a Move Lab animation with its own open / shut hands: those win; Sim/Data/CustomAnims.cs grip)
            if (CustomGrip("hands") is double handsShut) fist = handsShut > 0.5;
            else if (CustomGrip("hand.l") != null || CustomGrip("hand.r") != null) fist = false; // (its fingers curl the open hands instead)
            if (fistMesh == null) { fistMesh = Meshes("fists"); openHands = Meshes("hands"); }
            foreach (var r in fistMesh) if (r.enabled != fist) r.enabled = fist;
            foreach (var r in openHands) if (r.enabled == fist) r.enabled = !fist;
            foreach (var hand in fistCurl)
            {
                if (CustomGrip(fistCurl.IndexOf(hand) == 0 ? "hand.l" : "hand.r") != null)
                {
                    foreach (var c in hand) turned.Add(c.bone); // (baked into the custom clip: left as it posed them, not put back)
                    continue;
                }
                if (!fist || hand.Exists(c => posed.Contains(c.bone))) continue;
                foreach (var c in hand)
                    if (ViewBoneRest(c.bone, out var cr)) { Turn(cr, c, 1); turned.Add(c.bone); turnBones.Add(c.bone); }
            }
            // turns put back when no move is turning them (only bones a move turns: a stretched bone, like WALL-E's
            // arm, keeps whatever its animation does)
            foreach (var b in turnBones)
                if (!turned.Contains(b) && viewBoneRest.TryGetValue(b, out var tr) && tr.t != null) tr.t.localRotation = tr.rot;
            // the crewmate's floating hands only come out when he uses them: moves (not the ones that don't use them), grabs,
            // hanging on a ledge
            bool hands = forceHands || (inMove && !(f.move != null && def.handsHideIn.Contains(f.move))) || f.state == FState.GRAB || f.state == FState.GRAB_HOLD
                         || f.state == FState.PUMMEL || f.state == FState.LEDGE_CATCH || f.state == FState.LEDGE_HANG || f.state == FState.LEDGE_GETUP
                         || f.state == FState.LEDGE_ROLL;
            // ...as fists in some moves (his jab, his smashes): the fist bones shown in place of the open hands
            bool fistNow = hands && inMove && f.move != null && def.fistIn.Contains(f.move);
            foreach (var b in def.handBones)
                if (ViewBoneRest(b, out var hb2)) Tuck(hb2, !hands || fistNow);
            foreach (var hb in def.hiddenBones)
            {
                if (!ViewBoneRest(hb, out var hr)) continue;
                if (fistNow && def.fistBones.Contains(hb)) Tuck(hr, false);
                else if (!shown.Contains(hb)) Tuck(hr, true);
            }
            UpdateSolid();
        }

        // A bone shrunk away (the crewmate's hands, fists and tongue while they're put away): shrunk to nothing and tucked into
        // the middle of his body. Shrunk where it was, the toon outline (pushed out a fixed width on screen) still drew it as
        // a dark speck floating there. (Every frame starts with them all back in place: UpdateViewBones.)
        readonly Dictionary<Transform, Vector3> tuckedFrom = new Dictionary<Transform, Vector3>();
        void Tuck((Transform t, Quaternion rot, Vector3 scale) b, bool hide)
        {
            if (hide)
            {
                if (!tuckedFrom.ContainsKey(b.t)) tuckedFrom[b.t] = b.t.localPosition;
                b.t.localScale = b.scale * 0.001f;
                if (bones.TryGetValue("chest", out var chest)) b.t.position = chest.position;
                return;
            }
            b.t.localScale = b.scale;
        }

        // Does it make fists now (ModelProfile.fists)? "run" takes in the dash, run-turn and skid; "attack" its moves (not grabs or throws).
        bool FistState(Fighter f)
        {
            if (forceFists) return true;
            if (fistStates.Count == 0) return false;
            if (f.move != null && fistsOpen.Contains(f.move) && (f.state == FState.ATTACK || f.state == FState.AIR_ATTACK || f.state == FState.SPECIAL)) return false;
            if (fistStates.Contains("all")) return true;
            switch (f.state)
            {
                case FState.IDLE: return fistStates.Contains("idle");
                case FState.WALK: return fistStates.Contains("walk");
                case FState.DASH: case FState.RUN: case FState.RUN_TURN: case FState.SKID: return fistStates.Contains("run");
                case FState.ATTACK: case FState.AIR_ATTACK: case FState.SPECIAL: return fistStates.Contains("attack");
                default: return false;
            }
        }

        // One seamless shell while the lid is shut (the crewmate): the cut head, lid and mouth only while it's open.
        Renderer[] solidParts, openParts;

        void UpdateSolid()
        {
            if (def.solidMesh == null || !ViewBoneRest(def.openBone, out var lr)) return;
            if (solidParts == null) { solidParts = Meshes(def.solidMesh); openParts = Meshes(def.openMesh); }
            bool open = Quaternion.Angle(lr.t.localRotation, lr.rot) > 0.5f;
            foreach (var r in solidParts) if (r.enabled == open) r.enabled = !open;
            foreach (var r in openParts) if (r.enabled != open) r.enabled = open;
        }

        // A bone slid k of the way out along its move (the Lego man's head flying up, his arms out to the sides), in his
        // own axes (side = his left, up, forward) and heights; its children go with it. A spring can join it back on.
        readonly Dictionary<Transform, Vector3> slideRest = new Dictionary<Transform, Vector3>();
        readonly Dictionary<string, LineRenderer> springs = new Dictionary<string, LineRenderer>();
        HashSet<string> slid = new HashSet<string>(), slidLast = new HashSet<string>();

        void Slide(Transform t, ViewBone vb, float k)
        {
            if (!slideRest.TryGetValue(t, out var restPos)) slideRest[t] = restPos = t.localPosition;
            var parent = t.parent;
            // the model's own axes: GlbLoader mirrors x, so his left is the holder's -x
            var dir = holder.TransformDirection(new Vector3(-(float)vb.move[0], (float)vb.move[1], (float)vb.move[2]));
            var offset = dir * (float)def.height * k * root.transform.lossyScale.y;
            t.localPosition = restPos + parent.InverseTransformVector(offset);
            if (!vb.spring) return;
            if (!springs.TryGetValue(vb.bone, out var line))
            {
                var go = new GameObject("Spring " + vb.bone);
                go.transform.SetParent(root.transform, false);
                line = go.AddComponent<LineRenderer>();
                line.material = Mats.Unlit(new Color(0.72f, 0.74f, 0.78f));
                line.startWidth = line.endWidth = 0.45f;
                line.positionCount = 26;
                line.useWorldSpace = true;
                springs[vb.bone] = line;
            }
            line.enabled = true;
            Vector3 a = parent.TransformPoint(restPos), b = t.position, along = b - a;
            var side = Vector3.Cross(along.normalized, Camera.main != null ? Camera.main.transform.forward : Vector3.forward).normalized;
            float coil = (float)def.height * 0.06f * root.transform.lossyScale.y;
            for (int i = 0; i < line.positionCount; i++)
            {
                float u = i / (float)(line.positionCount - 1);
                float wob = i == 0 || i == line.positionCount - 1 ? 0 : (i % 2 == 0 ? 1 : -1);
                line.SetPosition(i, a + along * u + side * coil * wob);
            }
        }

        // A fired-off fist (ViewBone.fist): its bone hidden, the fist prop where the forearm was (pointing along it, from the
        // elbow), moved k of the way out along the move (in his own axes and heights, as Slide), a flame behind it.
        readonly Dictionary<string, GameObject> fists = new Dictionary<string, GameObject>();
        HashSet<string> fistsOut = new HashSet<string>(), fistsLast = new HashSet<string>();
        const float FistHalf = 0.36f; // the rocket fist prop: half its length, in model units (tools/props/build_baymax_props.py)

        void Fist((Transform t, Quaternion rot, Vector3 scale) r, ViewBone vb, float k)
        {
            if (!fists.TryGetValue(vb.bone, out var go))
            {
                var asset = ModelLibrary.Get("assets/models/props/" + vb.fist + ".glb");
                go = asset != null ? asset.Instantiate(body != null ? body.transform : root.transform) : new GameObject("fist");
                var flame = go.AddComponent<TrailRenderer>();
                flame.material = Mats.Unlit(new Color(1f, 0.6f, 0.2f, 0.8f), true);
                flame.time = 0.12f;
                flame.startWidth = (float)def.height * 0.09f;
                flame.endWidth = 0.3f;
                flame.minVertexDistance = 0.4f;
                flame.startColor = new Color(1f, 0.85f, 0.4f);
                flame.endColor = new Color(1f, 0.35f, 0.1f, 0);
                // and a thin white wisp of smoke trailing longer behind it
                var wispGo = new GameObject("wisp");
                wispGo.transform.SetParent(go.transform, false);
                var wisp = wispGo.AddComponent<TrailRenderer>();
                wisp.material = Mats.Unlit(new Color(1f, 1f, 1f, 0.35f));
                wisp.time = 0.3f;
                wisp.startWidth = (float)def.height * 0.05f;
                wisp.endWidth = 0;
                wisp.minVertexDistance = 0.4f;
                wisp.startColor = new Color(1f, 1f, 1f, 0.35f);
                wisp.endColor = new Color(0.9f, 0.92f, 0.95f, 0);
                fists[vb.bone] = go;
            }
            var dir = r.t.up; // the forearm, elbow to wrist (the bone's own y)
            float unit = body != null ? body.transform.lossyScale.y : 1;
            var move = holder.TransformDirection(new Vector3(-(float)vb.move[0], (float)vb.move[1], (float)vb.move[2])) * (float)def.height * k * root.transform.lossyScale.y;
            var at = r.t.position + dir * FistHalf * unit + move;
            if (!go.activeSelf)
            {
                go.transform.position = at;
                go.SetActive(true);
                foreach (var tr in go.GetComponentsInChildren<TrailRenderer>()) tr.Clear();
            }
            go.transform.position = at;
            go.transform.rotation = Quaternion.LookRotation(dir, Vector3.back);
            r.t.localScale = r.scale * 0.001f;
        }

        // A bone turned k of the way (0..1) through its turn about one of its own axes.
        // Pose offsets ("add" viewBones): each bone turned on top of the pose its clip gave it this frame; what it was before
        // is kept so ViewBonesRestore takes the offset off again before the next frame's clip (a bone no clip moves doesn't
        // keep turning further).
        readonly Dictionary<Transform, Quaternion> addBase = new Dictionary<Transform, Quaternion>();

        // A move's reach (MoveDef.reach): each limb's hand / foot moved by its offset (eased over its frames) and the limb bent
        // to get it there: the upper bone turned so the elbow / knee lands where the two lengths meet (bending the way it already
        // does), then the lower one aimed at the target. Taken off again before the next frame (addBase).
        void UpdateReach(Fighter f)
        {
            bool inMove = f.state == FState.ATTACK || f.state == FState.AIR_ATTACK || f.state == FState.SPECIAL || f.state == FState.THROW;
            var mv = inMove && f.move != null ? def.Move(f.move) : null;
            if (mv == null || mv.reach.Count == 0) return;
            float fr = f.stateFrame + subFrame;
            var space = root.transform.parent;
            foreach (var rc in mv.reach)
            {
                float ease = Mathf.Max(1, rc.ease);
                // (keyed: its own values, eased by the keys themselves)
                float k = rc.outKeys != null ? (fr > rc.from && fr < rc.to ? 1 : 0) : Mathf.Clamp01(Mathf.Min((fr - rc.from) / ease, (rc.to - fr) / ease));
                if (k <= 0) continue;
                ReachLimb(f, rc, k, space, fr);
            }
        }

        // One limb's hand / foot moved by rc's offset times k (0..1) and the limb bent to it (two-bone IK; see UpdateReach).
        void ReachLimb(Fighter f, ReachSpec rc, float k, Transform space, float fr = -1)
        {
            bool leg = rc.limb != null && rc.limb.StartsWith("leg");
            string side = rc.limb != null && rc.limb.EndsWith(".l") ? ".l" : ".r";
            if (!bones.TryGetValue(Clean((leg ? "upperleg" : "upperarm") + side), out var up)
                || !bones.TryGetValue(Clean((leg ? "lowerleg" : "lowerarm") + side), out var lo)
                || !(bones.TryGetValue(Clean((leg ? "foot" : "wrist") + side), out var end) || bones.TryGetValue(Clean("hand" + side), out end))) return;
            // game units; side: toward the camera; outward: out to the limb's own side (its right side faces the camera when
            // they face right: -z), whichever way they face
            float outZ = (side == ".r" ? -1 : 1) * f.facing * (float)(fr >= 0 ? rc.OutwardAt(fr) : rc.outward);
            var off = new Vector3(f.facing * (float)rc.ahead, (float)rc.up, -(float)rc.side + outZ) * k;
            var offW = space != null ? space.TransformVector(off) : off;
            Vector3 a = up.position, b = lo.position, c = end.position, target = c + offW;
            float l1 = (b - a).magnitude, l2 = (c - b).magnitude;
            if (l1 < 1e-4f || l2 < 1e-4f) return;
            var toT = target - a;
            float d = Mathf.Clamp(toT.magnitude, Mathf.Abs(l1 - l2) + 1e-3f, l1 + l2 - 1e-3f);
            var dir = toT.normalized;
            var bend = (b - a) - Vector3.Dot(b - a, dir) * dir; // the way the elbow / knee points now
            if (bend.sqrMagnitude < 1e-8f) bend = Vector3.Cross(dir, Vector3.forward);
            bend.Normalize();
            float ca = (l1 * l1 + d * d - l2 * l2) / (2 * l1 * d);
            var elbow = a + l1 * (ca * dir + Mathf.Sqrt(Mathf.Max(0, 1 - ca * ca)) * bend);
            if (!addBase.ContainsKey(up)) addBase[up] = up.localRotation;
            if (!addBase.ContainsKey(lo)) addBase[lo] = lo.localRotation;
            up.rotation = Quaternion.FromToRotation(b - a, elbow - a) * up.rotation;
            lo.rotation = Quaternion.FromToRotation(end.position - lo.position, (a + dir * d) - lo.position) * lo.rotation;
        }

        // The fighter's stance (models.json profile "stance", the Move Lab's STANCE mode): in every pose that isn't a move
        // ("*") and in each named one (idle, walk, run, air...), bones turned and hands / feet moved on top of the clip; each
        // eases in over its own frames as the pose starts and back out as it ends (no snap between poses).
        readonly Dictionary<string, float> stanceW = new Dictionary<string, float>();
        ModelProfile stanceProfile;

        void UpdateStance(Fighter f, float dtFrames)
        {
            var st = stanceProfile?.stance;
            if (st == null || st.Count == 0 || curKey == null) return;
            bool move = curKey.StartsWith("move:") || curKey.StartsWith("show:");
            var space = root.transform.parent;
            foreach (var kv in st)
            {
                float target = move ? 0 : kv.Key == "*" || kv.Key == curKey ? 1 : 0;
                stanceW.TryGetValue(kv.Key, out float w);
                w = Mathf.MoveTowards(w, target, dtFrames / Mathf.Max(1, kv.Value.ease));
                stanceW[kv.Key] = w;
                if (w <= 0) continue;
                float k = Mathf.SmoothStep(0, 1, w);
                foreach (var vb in kv.Value.turns) if (ViewBoneRest(vb.bone, out var r)) AddTurn(r.t, vb, k);
                foreach (var rc in kv.Value.reach) ReachLimb(f, rc, k, space);
            }
        }

        // A state's clip changed while playing (the Move Lab's STANCE mode): this view plays it from now on.
        public void SetStateClip(string state, string clip)
        {
            if (rig == null) return;
            SetMoveClip("\u0000", null, 0); // (makes this view's rig its own first)
            if (clip == null) rig.states.Remove(state);
            else rig.states[state] = clip;
        }

        void AddTurn(Transform t, ViewBone vb, float k)
        {
            if (k <= 0 || vb.rot == null || vb.rot.Length < 3) return;
            if (!addBase.ContainsKey(t)) addBase[t] = t.localRotation;
            // glTF axes -> Unity's (GlbLoader mirrors x): turns about y and z go the other way, as in Turn
            var q = Quaternion.AngleAxis((float)vb.rot[0] * k, Vector3.right) * Quaternion.AngleAxis(-(float)vb.rot[1] * k, Vector3.up)
                    * Quaternion.AngleAxis(-(float)vb.rot[2] * k, Vector3.forward);
            t.localRotation = t.localRotation * q;
        }

        static void Turn((Transform t, Quaternion rot, Vector3 scale) r, ViewBone vb, float k)
        {
            // glTF axes -> Unity's (GlbLoader mirrors x): turns about y and z go the other way
            var axis = vb.axis == "y" ? Vector3.up : vb.axis == "z" ? Vector3.forward : Vector3.right;
            float deg = (float)vb.turn * k * (vb.axis == "x" ? 1 : -1);
            r.t.localRotation = r.rot * Quaternion.AngleAxis(deg, axis);
        }

        bool OwnerOpensJaw(string move)
        {
            if (move == null || !move.StartsWith("@")) return false;
            var owner = def.MoveOwner(move);
            return owner.endo != null && owner.endo.jawIn.Contains(move.Substring(move.IndexOf(':') + 1));
        }

        // A move's "hide" bone (the Lego man's thrown arm) shrinks away, with everything hanging off it.
        Transform hiddenBone;
        float lean; // degrees, smoothed from the sim's swim lean
        float moveLean; // degrees (head toward +x when positive): leaning into a dash, back from a skid, with an air drift
        float ride; // raised to kneel on a pinned opponent

        void HideBone(Fighter f)
        {
            var mv = f.move != null && (f.state == FState.ATTACK || f.state == FState.AIR_ATTACK || f.state == FState.SPECIAL) ? def.Move(f.move) : null;
            Transform t = null;
            if (mv != null && mv.hideBone != null && f.stateFrame >= mv.hideFrom && (mv.hideUntil < 0 || f.stateFrame <= mv.hideUntil)) bones.TryGetValue(Clean(mv.hideBone), out t);
            // the Lego man's thrown arm stays gone until he picks it back up
            if (t == null && f.armOut && def.studs != null && def.studs.armBone != null) bones.TryGetValue(Clean(def.studs.armBone), out t);
            if (hiddenBone != null && hiddenBone != t && rest.TryGetValue(Clean(hiddenBone.name), out var r)) hiddenBone.localScale = r.s;
            hiddenBone = t;
            if (t != null) t.localScale = Vector3.one * 0.001f;
        }

        void UpdateProps(Fighter f, float time)
        {
            if (props.Count == 0) return;
            var mv = f.move != null ? def.Move(f.move) : null;
            bool inMove = f.state == FState.ATTACK || f.state == FState.AIR_ATTACK || f.state == FState.SPECIAL || f.state == FState.THROW
                || f.state == FState.GRAB || f.state == FState.PUMMEL;
            // holding someone (Crazy Dave's chomper has them in its mouth)
            string holding = f.state == FState.GRAB_HOLD && def.grabProp != null ? PropKey(def.grabProp, null) : null;
            // propUntil: a thrown prop (Peter's mug) leaves the hand on that frame
            bool showMove = inMove && mv != null && (mv.propUntil < 0 || f.stateFrame <= mv.propUntil) && f.stateFrame >= mv.propFrom;
            // a move that picks one of several props (the Lego man's brick, a random colour each time)
            // (Club Penguin's Card-Jitsu card: the one for the element he's just drawn)
            // (Mr. Monopoly's tokens: the one he's picked)
            int choice = def.enchant != null && f.element > 0 ? f.element - 1 : def.tokens != null && def.tokens.kinds.Count > 0 ? f.tokenSel : f.moveInstance;
            string prop = mv != null && mv.propChoice != null && mv.propChoice.Count > 0 ? mv.propChoice[choice % mv.propChoice.Count] : mv?.prop;
            string active = showMove && prop != null ? PropKey(prop, mv.propBone) : null;
            string active2 = inMove && mv != null && mv.prop2 != null && f.stateFrame >= mv.prop2From ? PropKey(mv.prop2, mv.propBone2) : null;
            string held = f.item != null ? PropKey(f.item, "handslot.r") : null;
            Transform busy = null; // a hand holding a move's prop puts its usual item away (Rick swaps to the portal gun)
            // Club Penguin's Card-Jitsu element, while his mallet is enchanted
            string element = def.enchant != null && f.element > 0 && f.element <= def.enchant.cycle.Count ? def.enchant.cycle[f.element - 1] : null;
            // the Lego man's gear: on from its tier, put away during the moves it lists and when a move's
            // prop needs that hand (his blaster, the grappling hook)
            HashSet<string> gear = null;
            if (def.studs != null)
                foreach (var g in def.studs.props)
                {
                    if (f.gearTier < g.tier) continue;
                    if (inMove && f.move != null && g.hideIn.Contains(f.move)) continue;
                    if (showMove && ((mv.prop != null && mv.propBone == g.bone) || (mv.prop2 != null && mv.propBone2 == g.bone))) continue;
                    (gear ??= new HashSet<string>()).Add(PropKey(g.prop, g.bone));
                }
            // Jonesy in build mode holds his blueprint (put away when a move needs that hand)
            if (f.buildMode)
                foreach (var g in def.buildProps)
                    if (!(showMove && ((mv.prop != null && mv.propBone == g.bone) || (mv.prop2 != null && mv.propBone2 == g.bone))))
                        (gear ??= new HashSet<string>()).Add(PropKey(g.prop, g.bone));
            // Mr. Monopoly holding a token ready to throw: in his hand (unless a move needs that hand)
            if (def.tokens != null && def.tokens.held != null && f.tokenHeld && def.tokens.kinds.Count > 0
                && !(showMove && ((prop != null && mv.propBone == def.tokens.bone) || (mv.prop2 != null && mv.propBone2 == def.tokens.bone))))
                (gear ??= new HashSet<string>()).Add(PropKey(def.tokens.held + def.tokens.kinds[f.tokenSel % def.tokens.kinds.Count], def.tokens.bone));
            if (def.gauntlets != null)
            {
                if (f.gauntletR > 0) (gear ??= new HashSet<string>()).Add(PropKey("gauntlet_worn_r", null));
                if (f.gauntletL > 0) (gear ??= new HashSet<string>()).Add(PropKey("gauntlet_worn_l", null));
                if (f.bootR) (gear ??= new HashSet<string>()).Add(PropKey("boot_worn_r", null));
                if (f.bootL) (gear ??= new HashSet<string>()).Add(PropKey("boot_worn_l", null));
            }
            foreach (var kv in props)
            {
                bool on = kv.Key == active || kv.Key == active2 || kv.Key == held || kv.Key == holding || (gear != null && gear.Contains(kv.Key))
                    || (f.state == FState.CHUTE && kv.Key == PropKey("parachute", null))
                    || (f.maskTimer > 0 && kv.Key == PropKey(WornMask, "head"))
                    || (f.ninjaTimer > 0 && kv.Key == PropKey(NinjaMask, "head"))
                    || (f.cageTimer > 0 && kv.Key == PropKey(Cage, null))
                    || (element != null && kv.Key == PropKey("cjsym_" + element, "head"));
                if (kv.Value.activeSelf != on) kv.Value.SetActive(on);
                if (on) AnimateProp(kv.Key, mv, kv.Key == active || kv.Key == active2);
                // Darwin's gauntlet build: the workpiece held between his hands (it keeps the building hand's turn), until
                // it goes on that hand
                if (on && kv.Key == active && mv.gauntlet != null && bones.TryGetValue(Clean("hand.l"), out var hl) && bones.TryGetValue(Clean("hand.r"), out var hr))
                {
                    var pt = kv.Value.transform;
                    pt.localPosition = Vector3.zero;
                    pt.position += (hl.position + hr.position) * 0.5f - (mv.gauntlet == "left" ? hl.position : hr.position);
                }
                // a prop left where it was from propStayFrom on (Jack's cannon stays put as it fires him up out of it)
                if (on && kv.Key == active && mv.propStayFrom >= 0)
                {
                    var pt = kv.Value.transform;
                    if (f.stateFrame < mv.propStayFrom) { pt.localPosition = Vector3.zero; pt.localRotation = Quaternion.identity; stayInstance = -1; }
                    else
                    {
                        if (stayInstance != f.moveInstance) { stayInstance = f.moveInstance; stayPos = pt.position; stayRot = pt.rotation; }
                        pt.SetPositionAndRotation(stayPos, stayRot);
                    }
                }
                // a prop that opens out (Aang's glider): its span (x) from folded to full over propUnfold frames from propFrom
                if (on && kv.Key == active && mv.propUnfold > 0)
                {
                    if (!unfoldBase.TryGetValue(kv.Key, out var ub)) unfoldBase[kv.Key] = ub = kv.Value.transform.localScale;
                    float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01((f.stateFrame + subFrame - mv.propFrom) / mv.propUnfold));
                    if (mv.propUnfoldLong) kv.Value.transform.localScale = new Vector3(ub.x, ub.y * Mathf.Lerp(0.42f, 1, k), ub.z); // (a baton: the handle, then out to its full length)
                    else kv.Value.transform.localScale = new Vector3(ub.x * Mathf.Lerp(0.08f, 1, k), ub.y * Mathf.Lerp(0.6f, 1, k), ub.z * Mathf.Lerp(0.7f, 1, k));
                }
                // a prop that swells as the move charges (Crazy Dave's cherry bomb)
                if (on && kv.Key == active && mv.propGrow > 0 && mv.HasCharge)
                {
                    if (!swollen.TryGetValue(kv.Key, out var s0)) swollen[kv.Key] = s0 = kv.Value.transform.localScale;
                    kv.Value.transform.localScale = s0 * (1 + (float)mv.propGrow * (float)mv.ChargeFraction(f.chargeFrames));
                }
                else if (swollen.TryGetValue(kv.Key, out var s1))
                {
                    kv.Value.transform.localScale = s1;
                    swollen.Remove(kv.Key);
                }
                // Freddy's balloons: the popped ones are gone; as the move starts they blow up one after another, rising from his
                // hand (each balloon's origin) to the end of their strings (propInflate), before he lifts off
                if (on && kv.Key.StartsWith("balloons|"))
                    for (int i = 1; i <= 3; i++)
                    {
                        var b = FindChild(kv.Value.transform, "balloon" + i);
                        if (b == null) continue;
                        if (b.gameObject.activeSelf != (i <= f.balloons)) b.gameObject.SetActive(i <= f.balloons);
                        float k = 1;
                        if (mv.propInflate > 0)
                        {
                            float span = Mathf.Max(1, mv.propInflate - 4);
                            float t = Mathf.Clamp01((f.stateFrame + subFrame - (i - 1) * 2) / span);
                            k = 1 - (1 - t) * (1 - t) * (1 - t); // shoots up fast, easing to taut at the end
                            k = Mathf.Lerp(0.04f, 1, k) * (1 + 0.06f * Mathf.Sin(t * Mathf.PI)); // (a little overshoot as the string pulls taut)
                        }
                        b.localScale = Vector3.one * k;
                    }
                // Donny's glove after his joint (the buff): glows hot until the glove attack that spends it is over
                if (on && kv.Key == active && mv.buff > 0)
                {
                    bool hot = f.gloveBuff || f.buffInstance == f.moveInstance;
                    var glow = hot ? new Color(0.9f, 0.35f, 0.05f) * (0.75f + 0.25f * Mathf.Sin(time * 14)) : Color.black;
                    foreach (var r in kv.Value.GetComponentsInChildren<Renderer>()) r.material.SetColor("_Emission", glow);
                }
                if (on && kv.Key.StartsWith("rasengan|") && mv != null) RasenganSpin(kv.Value.transform, f, mv, time);
                if (on && kv.Key == active && mv.HasCharge) ShowLayers(kv.Value.transform, (float)mv.ChargeFraction(f.chargeFrames));
                if (on) busy = kv.Value.transform.parent;
                if (on && kv.Key.StartsWith("cpmallet|")) ShowElement(kv.Value.transform, element);
                if (on && kv.Key.StartsWith("propeller")) kv.Value.transform.localRotation = Quaternion.Euler(0, time * 1440f, 0); // the propeller hat spins
                // a twirled prop (Jonesy's pickaxe jab): spins about its own long axis (the hand slot's x)
                if (kv.Key == active && mv != null && mv.propSpin != 0)
                {
                    if (!spinRest.TryGetValue(kv.Value.transform, out var sr)) spinRest[kv.Value.transform] = sr = kv.Value.transform.localRotation;
                    kv.Value.transform.localRotation = sr * Quaternion.Euler((f.stateFrame + subFrame) * (float)mv.propSpin, 0, 0);
                }
                else if (spinRest.TryGetValue(kv.Value.transform, out var unspun)) kv.Value.transform.localRotation = unspun;
            }
            SwingDome(f, inMove);
            // the cage: round their middle, turning slowly over and over while they fly (upright on the ground)
            if (f.cageTimer > 0 && props.TryGetValue(PropKey(Cage, null), out var cage))
            {
                cage.transform.localPosition = new Vector3(0, 1.0f, 0);
                cage.transform.localRotation = f.grounded ? Quaternion.identity : Quaternion.Euler(-(f.cageTimer + subFrame) * 6f * f.facing, 0, 0);
            }
            bool freeHands = inMove && mv != null && mv.freeHands; // (both hands busy: his cane put away)
            // Aang's staff: on his back for the moves that need both hands (and while he holds someone); gone while it's the
            // glider (propReplacesHeld: the same staff, opened out)
            bool stowed = false, replaced = false;
            if (stowSpec != null)
            {
                stowed = (inMove && mv != null && mv.stow != null && f.stateFrame >= mv.stow[0] && f.stateFrame <= mv.stow[1])
                         || (stowSpec.holding && (f.state == FState.GRAB_HOLD || f.state == FState.GRAB || f.state == FState.PUMMEL || f.state == FState.THROW));
                replaced = showMove && mv.propReplacesHeld && active != null;
                busy = null; // (it doesn't make way for a move's prop: it's on his back or in his hand)
            }
            foreach (var (go, slot) in attached)
            {
                bool on = slot != busy && slot != busySlot && !freeHands && !hideAttached && !replaced && !anchorGone && !BodyHidden(f);
                if (go.activeSelf != on) go.SetActive(on);
            }
            if (stowSpec != null) PlaceStowed(stowed, time);
        }

        // --- The always-held item put on the back (models.json "stow": Aang's staff) ---------------------------------------
        // One staff, always: in his right hand (its attach slot), or moved onto his back for the moves that need both hands
        // (MoveDef.stow frames), carried between the two over `blend` frames along the way the hand takes it (no jump), and
        // back in the hand as soon as the move's over or he's interrupted (hit, grabbed, KO'd: ResetStow).
        StowProfile stowSpec;
        Transform stowBone;
        Vector3 stowPos;      // its grip on the back, in the stow bone's space
        Quaternion stowRot;
        float stowK;          // 0 in the hand .. 1 on the back
        float stowTime = -1;
        readonly Dictionary<string, Vector3> unfoldBase = new Dictionary<string, Vector3>();

        void SetUpStow(StowProfile sp, Transform model)
        {
            if (!bones.TryGetValue(Clean(sp.bone), out var b)) return;
            bones.TryGetValue("footl", out var foot);
            bones.TryGetValue("toesl", out var toes);
            bones.TryGetValue("hips", out var hips);
            if (foot == null || toes == null || hips == null) return;
            // the body's own axes (in the model's space, its bind pose): up the spine, forward along the feet, and its right
            Vector3 L(Vector3 world) => model.InverseTransformPoint(world);
            var up = (L(b.position) - L(hips.position)).normalized;
            var fwd = L(toes.position) - L(foot.position);
            fwd = (fwd - up * Vector3.Dot(fwd, up)).normalized;
            var right = Vector3.Cross(up, fwd).normalized;
            if (bones.TryGetValue("handslotr", out var hr) && Vector3.Dot(L(hr.position) - L(hips.position), right) < 0) right = -right;
            float chestH = Vector3.Dot(L(b.position) - L(foot.position), up);
            // across the back: tilted toward the right shoulder, its middle behind the chest; the staff's own +Y is its shaft
            var axis = (Quaternion.AngleAxis(sp.tilt, fwd) * up).normalized;
            if (Vector3.Dot(axis, right) < 0) axis = (Quaternion.AngleAxis(-sp.tilt, fwd) * up).normalized;
            var mid = L(b.position) + up * (sp.up * chestH) - fwd * (sp.back * chestH);
            var go = attached[0].go.transform;
            float k = go.lossyScale.y / Mathf.Max(1e-6f, model.lossyScale.y);
            var shape = BladeShape(go.gameObject);
            float half = (shape.tip - shape.grip).magnitude * 0.5f * k;
            var grip = mid - axis * half;
            var rot = Quaternion.LookRotation(-fwd, axis);
            // into the bone's own space (it follows the chest as he moves)
            var boneInModel = Quaternion.Inverse(model.rotation) * b.rotation;
            stowPos = b.InverseTransformPoint(model.TransformPoint(grip));
            stowRot = Quaternion.Inverse(boneInModel) * rot;
            stowBone = b;
            stowSpec = sp;
        }

        void PlaceStowed(bool stowed, float time)
        {
            if (stowBone == null) return;
            float dt = stowTime < 0 ? 1 : Mathf.Clamp((time - stowTime) * 60f, 0, 4);
            stowTime = time;
            stowK = Mathf.MoveTowards(stowK, stowed ? 1 : 0, dt / Mathf.Max(1, stowSpec.blend));
            var t = attached[0].go.transform;
            if (stowK <= 0)
            {
                t.localPosition = Vector3.zero;
                t.localRotation = Quaternion.identity;
                return;
            }
            var slot = attached[0].slot;
            float e = Mathf.SmoothStep(0, 1, stowK);
            var backPos = stowBone.TransformPoint(stowPos);
            var backRot = stowBone.rotation * stowRot;
            // over the shoulder, not through him: the path bows out behind him on the way
            var pos = Vector3.Lerp(slot.position, backPos, e) + (backPos - stowBone.position) * (Mathf.Sin(e * Mathf.PI) * 0.6f);
            t.SetPositionAndRotation(pos, Quaternion.Slerp(slot.rotation, backRot, e));
        }

        void ResetStow()
        {
            stowK = 0;
            stowTime = -1;
            if (stowBone != null && attached.Count > 0)
            {
                attached[0].go.transform.localPosition = Vector3.zero;
                attached[0].go.transform.localRotation = Quaternion.identity;
            }
        }

        // Club Penguin's mallet: the symbol of the element on it (sym_fire / sym_water / sym_snow nodes), or none.
        readonly Dictionary<Transform, Dictionary<string, GameObject>> symbols = new Dictionary<Transform, Dictionary<string, GameObject>>();

        void ShowElement(Transform prop, string element)
        {
            if (!symbols.TryGetValue(prop, out var map))
            {
                map = new Dictionary<string, GameObject>();
                foreach (var c in prop.GetComponentsInChildren<Transform>(true))
                    if (c.name.StartsWith("sym_")) map[c.name.Substring(4)] = c.gameObject;
                symbols[prop] = map;
            }
            foreach (var kv in map)
            {
                bool on = kv.Key == element;
                if (kv.Value.activeSelf != on) kv.Value.SetActive(on);
            }
        }

        readonly Dictionary<Transform, Quaternion> spinRest = new Dictionary<Transform, Quaternion>();

        // A prop built up as a move charges (the Lego man's anvil): its layer1..layerN nodes, more of them the longer it's held.
        readonly Dictionary<Transform, List<Transform>> layers = new Dictionary<Transform, List<Transform>>();

        void ShowLayers(Transform prop, float charged)
        {
            if (!layers.TryGetValue(prop, out var list))
            {
                list = new List<Transform>();
                for (int i = 1; ; i++)
                {
                    var c = FindChild(prop, "layer" + i);
                    if (c == null) break;
                    list.Add(c);
                }
                layers[prop] = list;
            }
            int n = 1 + Mathf.FloorToInt(Mathf.Clamp01(charged) * (list.Count - 1) + 0.001f);
            for (int i = 0; i < list.Count; i++)
                if (list[i].gameObject.activeSelf != (i < n)) list[i].gameObject.SetActive(i < n);
        }

        static Transform FindChild(Transform t, string name)
        {
            foreach (var c in t.GetComponentsInChildren<Transform>(true)) if (c.name == name) return c;
            return null;
        }

        // A hat on its own bone (Perry's fedora) disappears while it's thrown or taken off.
        Transform hatBone;
        Vector3 hatScale;

        void HideHat(Fighter f)
        {
            if (def.hatBone == null) return;
            if (hatBone == null)
            {
                if (!bones.TryGetValue(Clean(def.hatBone), out hatBone)) return;
                hatScale = hatBone.localScale;
            }
            bool inMove = f.state == FState.SPECIAL || f.state == FState.ATTACK || f.state == FState.AIR_ATTACK;
            bool off = f.hatOut || (inMove && f.move != null && def.hatHideIn.Contains(f.move));
            if (!off && (hiddenBone == hatBone || def.kroakus != null || def.briggs != null)) return; // (his clips carry it themselves: Kroakus, Briggs. Or a move has it hidden: Cuphead's straw, out of his cup in his hand for his jab)
            hatBone.localScale = off ? Vector3.one * 0.001f : hatScale;
        }

        // A grappling hook's rope (the Lego man's, Perry's): from his left hand to what it hooked.
        LineRenderer rope;
        GameObject hookHead; // the hook on its end (a dark claw), flying out with it and biting where it caught

        void UpdateRope(Fighter f)
        {
            bool on = f.ropeOn && def.kroakus == null && def.anchor == null; // (Kroakus's and Scourge's are chains: FighterView.Kroakus.cs, ProjectilesView.Scourge.cs)
            if (!on)
            {
                if (rope != null && rope.enabled) rope.enabled = false;
                if (hookHead != null && hookHead.activeSelf) hookHead.SetActive(false);
                return;
            }
            if (rope == null)
            {
                var go = new GameObject("Rope");
                go.transform.SetParent(root.transform.parent, false);
                rope = go.AddComponent<LineRenderer>();
                rope.material = Mats.Unlit(new Color(0.22f, 0.2f, 0.18f));
                rope.positionCount = 2;
                rope.startWidth = rope.endWidth = 0.9f;
                rope.useWorldSpace = false;
            }
            rope.enabled = true;
            Vector3 from = root.transform.localPosition + Vector3.up * (float)def.height * 0.8f;
            if (bones.TryGetValue(Clean(def.ropeBone), out var hand))
                from = root.transform.parent.InverseTransformPoint(hand.position);
            rope.SetPosition(0, new Vector3(from.x, from.y, -1));
            rope.SetPosition(1, new Vector3((float)f.tetherX, (float)f.tetherY, -1));
            if (f.tetherLedge >= 0)
            {
                if (hookHead == null)
                {
                    hookHead = Mats.Primitive(PrimitiveType.Sphere, root.transform.parent, Mats.Unlit(new Color(0.3f, 0.3f, 0.34f)));
                    hookHead.transform.localScale = new Vector3(2.6f, 2.6f, 2.6f);
                }
                if (!hookHead.activeSelf) hookHead.SetActive(true);
                hookHead.transform.localPosition = new Vector3((float)f.tetherX, (float)f.tetherY, -1.2f);
            }
            else if (hookHead != null && hookHead.activeSelf) hookHead.SetActive(false);
        }

        // Rick's gravity ray (his down throw): a beam from his gun to whoever he's holding (holdBeam), and a bubble round
        // them while they're held in it (victimBubble).
        LineRenderer gravBeam;
        bool frosted; // tinted icy (Frozone's forward throw): put back once it's over
        Color? tint;  // the model's own tint (its signature colour, or its skin's)
        float shade = 1, rimAmt = 1, tintAmt = 0.14f; // how it's lit (its models.json profile's shade / rimAmt / tintAmt)
        GameObject gravBubble, gravCore;
        float bubbleSince;
        const int BeamPoints = 14;

        void UpdateGravityRay(Fighter f, Fighter partner, float time)
        {
            var mine = f.state == FState.THROW && f.move != null ? def.Move(f.move) : null;
            bool beam = mine != null && mine.holdBeam && partner != null;
            if (beam)
            {
                if (gravBeam == null)
                {
                    var go = new GameObject("Gravity beam");
                    go.transform.SetParent(root.transform.parent, false);
                    gravBeam = go.AddComponent<LineRenderer>();
                    gravBeam.material = Mats.Unlit(new Color(0.45f, 0.8f, 1f, 0.75f), true);
                    gravBeam.positionCount = BeamPoints;
                    gravBeam.useWorldSpace = false;
                }
                gravBeam.enabled = true;
                gravBeam.startWidth = 2.2f + Mathf.Sin(time * 30) * 0.5f;
                gravBeam.endWidth = 5f + Mathf.Sin(time * 23) * 1f;
                Vector3 from = root.transform.localPosition + Vector3.up * (float)def.height * 0.55f;
                if (bones.TryGetValue(Clean("handslot.r"), out var hand)) from = root.transform.parent.InverseTransformPoint(hand.position);
                var ph = GameData.Character(partner).height;
                var a = new Vector3(from.x, from.y, -1);
                var b = new Vector3((float)partner.x, (float)(partner.y + ph * 0.5), -1);
                // the beam writhes: a wave running down it toward them, pinned at both ends
                var side = Vector3.Cross(b - a, Vector3.forward).normalized;
                for (int i = 0; i < BeamPoints; i++)
                {
                    float s = i / (float)(BeamPoints - 1);
                    float wave = Mathf.Sin(s * 14 - time * 40) * Mathf.Sin(s * Mathf.PI) * 1.6f;
                    gravBeam.SetPosition(i, Vector3.Lerp(a, b, s) + side * wave);
                }
            }
            else if (gravBeam != null && gravBeam.enabled) gravBeam.enabled = false;

            var theirs = f.state == FState.THROWN && partner != null && partner.state == FState.THROW && partner.move != null
                ? GameData.Character(partner).Move(partner.move) : null;
            bool bubble = theirs != null && theirs.victimBubble;
            if (bubble && gravBubble == null)
            {
                // a plasma bubble (Plasma.shader: crawling bright veins, a hot rim), a glowing core inside it
                var sh = Shader.Find("BrawlCircuit/Plasma");
                var mat = sh != null ? new Material(sh) : Mats.Unlit(new Color(0.45f, 0.8f, 1f, 0.3f), true);
                mat.SetColor("_Color", new Color(0.3f, 0.75f, 1f, 0.3f));
                mat.SetColor("_Hot", new Color(0.75f, 1f, 0.95f, 1f));
                gravBubble = Mats.Primitive(PrimitiveType.Sphere, root.transform, mat);
                gravBubble.transform.localPosition = new Vector3(0, (float)def.height * 0.5f, 0);
                gravCore = Mats.Primitive(PrimitiveType.Sphere, gravBubble.transform, Mats.Unlit(new Color(0.4f, 0.85f, 1f, 0.35f), true));
                gravCore.transform.localScale = Vector3.one * 0.8f;
            }
            if (gravBubble != null)
            {
                if (gravBubble.activeSelf != bubble) { gravBubble.SetActive(bubble); if (bubble) bubbleSince = time; }
                if (bubble)
                {
                    // it swells up round them as they're caught, then throbs: a beat about three times a second
                    float grow = Mathf.Clamp01((time - bubbleSince) * 5);
                    float beat = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(time * 19), 3);
                    gravBubble.transform.localScale = Vector3.one * (float)def.height * (1.3f + beat * 0.08f) * (0.3f + 0.7f * grow);
                    var m = gravBubble.GetComponent<Renderer>().material;
                    m.SetFloat("_Pulse", beat);
                    m.SetFloat("_Speed", 1.4f);
                    gravCore.GetComponent<Renderer>().material.SetColor("_Color", new Color(0.4f, 0.85f, 1f, 0.12f + 0.25f * beat));
                }
            }
        }

        // Morph (the Petercopter): swap the body for another model for the move, rotor spinning. A move's morph windows (Beast
        // Boy's animals) each swap it in for their own frames only, its clip timed by the move, rolled or turning about its
        // middle; whatever ends the move (finished, hit, grabbed, KO'd) ends the morph with it: his own body comes back.
        void UpdateMorph(Fighter f, float time)
        {
            HideOwn(BodyHidden(f));
            if (morphs.Count == 0) return;
            var cur = f.move != null && (f.state == FState.SPECIAL || f.state == FState.ATTACK || f.state == FState.AIR_ATTACK || f.state == FState.THROW)
                ? def.Move(f.move) : null;
            var win = Actions.MorphAt(f);
            var mv = cur != null && cur.morph != null && (f.state == FState.SPECIAL || cur.morphSync) ? cur : null;
            string on = forceMorph ?? (win != null ? win.id : mv?.morph);
            bool morphed = on != null && morphs.ContainsKey(on);
            if (!morphed) on = null;
            if (on != shownMorph && forceMorph == null && morphPuff != null)
            {
                // the puff he changes in: the size of the bigger of the two bodies (as big as the window makes it)
                float hgt = Mathf.Max(on != null ? morphRest[on].height * (float)(win?.scale ?? 1) : (float)def.height,
                                      shownMorph != null ? morphRest[shownMorph].height * shownScale : (float)def.height);
                morphPuff((float)f.x, (float)f.y + hgt * 0.4f, hgt, on ?? shownMorph);
            }
            shownMorph = on;
            shownScale = on != null ? (float)(win?.scale ?? 1) : 1;
            if (body != null && body.activeSelf == morphed) body.SetActive(!morphed);
            foreach (var kv in morphs)
            {
                bool show = kv.Key == on;
                if (kv.Value.go.activeSelf != show) kv.Value.go.SetActive(show);
                if (!show) { kv.Value.go.transform.localScale = morphRest[kv.Key].scale; continue; } // (put away at its usual size)
                if (kv.Value.rotor != null) kv.Value.rotor.localRotation = Quaternion.Euler(0, time * 1500, 0);
                var rest = morphRest[kv.Key];
                var t = kv.Value.go.transform;
                if (win != null)
                {
                    var clip = win.clip != null ? morphAssets[kv.Key].Clip(win.clip) ?? kv.Value.clip : kv.Value.clip;
                    if (clip != null)
                    {
                        float at = (float)win.at + (win.hold ? 0 : (f.stateFrame - win.from + subFrame) / 60f * (float)win.speed);
                        clip.Apply(kv.Value.bones, win.loop ? Mathf.Repeat(at, Mathf.Max(0.01f, clip.duration)) : Mathf.Clamp(at, 0, clip.duration));
                    }
                    // rolled about its middle: over onto its back about the way it faces (roll), or turning over in the screen
                    // plane (spin, forward the way he faces)
                    var rot = Quaternion.identity;
                    if (win.roll != 0) rot = Quaternion.AngleAxis((float)win.roll, Vector3.forward);
                    if (win.spin != 0)
                    {
                        var screen = holder.InverseTransformDirection(root.transform.parent != null ? root.transform.parent.forward : Vector3.forward);
                        rot = Quaternion.AngleAxis(-(float)win.spin * (f.stateFrame - win.from + subFrame) * f.facing, screen) * rot;
                    }
                    // its size: always set from its usual size (so it never builds up), turned about its middle at that size
                    float sc = (float)win.scale;
                    t.localScale = rest.scale * sc;
                    var mid = new Vector3(0, rest.height * 0.5f * sc, 0);
                    float hop = 0;
                    if (win.hop != 0 && win.hopTo > win.from && f.stateFrame < win.hopTo)
                    {
                        float u = Mathf.Clamp01((f.stateFrame - win.from + subFrame) / (win.hopTo - win.from));
                        hop = (float)win.hop * (1 - u * u); // (it turns up at the top of his hop and drops)
                    }
                    var twitch = Vector3.zero;
                    if (win.twitch > 0)
                    {
                        // a small creature waiting: darts back a little and comes back, then sniffs about (little hops, its
                        // head turning this way and that)
                        float u = f.stateFrame - win.from + subFrame;
                        var back = -(rest.rot * Vector3.forward);
                        twitch = back * (float)win.twitch * 1.6f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(u / 14f))
                               + Vector3.up * (float)win.twitch * 0.35f * Mathf.Abs(Mathf.Sin(u * 0.55f)) * Mathf.Clamp01((u - 10) / 6f);
                        rot = Quaternion.AngleAxis(9f * Mathf.Sin(u * 0.37f) * Mathf.Clamp01((u - 8) / 8f), Vector3.up) * rot;
                    }
                    t.localRotation = rot * rest.rot;
                    t.localPosition = mid + rot * (rest.pos - mid) + Vector3.up * hop + twitch;
                }
                else
                {
                    t.localRotation = rest.rot;
                    t.localPosition = rest.pos;
                    t.localScale = rest.scale;
                    if (forceMorph != null)
                    {
                        // a cutscene's animal (Beast Boy's Final Smash): its own clip from when it appeared, at its size
                        t.localScale = rest.scale * forceMorphScale;
                        t.localPosition = rest.pos * forceMorphScale;
                        var fc = forceMorphClip != null && morphAssets.TryGetValue(kv.Key, out var ma) ? ma.Clip(forceMorphClip) : null;
                        if (fc != null) { fc.Apply(kv.Value.bones, Mathf.Clamp(forceMorphAt, 0, fc.duration)); continue; }
                    }
                    if (kv.Value.clip != null)
                        kv.Value.clip.Apply(kv.Value.bones, mv != null && mv.morphSync ? Mathf.Min((f.stateFrame + subFrame) / 60f, kv.Value.clip.duration)
                                                                           : Mathf.Repeat(time, Mathf.Max(0.01f, kv.Value.clip.duration)));
                }
            }
        }

        float shownScale = 1; // the size the shown morph is at (its window's scale)

        // His body's own meshes hidden, the move's props left showing (they hang off the model too).
        List<Renderer> ownRenderers;
        bool ownHidden;

        void HideOwn(bool hide)
        {
            if (hide == ownHidden || body == null) return;
            ownHidden = hide;
            if (ownRenderers == null)
            {
                ownRenderers = new List<Renderer>();
                foreach (var r in body.GetComponentsInChildren<Renderer>(true)) if (!IsProp(r.transform)) ownRenderers.Add(r);
            }
            foreach (var r in ownRenderers) r.enabled = !hide;
        }

        // A move that hides his body but not its props (Jack inside his cannon while its fuse burns).
        bool BodyHidden(Fighter f)
        {
            if ((f.state != FState.SPECIAL && f.state != FState.THROW) || f.move == null) return false;
            var m = def.Move(f.move);
            return m != null && m.bodyHidden != null && f.stateFrame >= m.bodyHidden[0] && f.stateFrame <= m.bodyHidden[1];
        }

        // --- Clip selection (port of pick() in modelView.js) --------------------------------
        struct Sel { public string key, clip; public bool loop, cycles; public float value; }

        // A clip by name: the model's own, else (a model on our skeleton) one of the shared locomotion transitions, copied onto
        // its skinned bones the way bake_anims.py bakes clips in: their rotations as they are, the hips' height rescaled to this
        // body's (once each).
        GlbClip ClipOf(string name)
        {
            if (name == null) return null;
            // "custom::<fighter>/<name>": an animation made in the Move Lab's studio, baked onto this skeleton (FighterView.Studio.cs)
            if (name.StartsWith("custom::", System.StringComparison.Ordinal))
            {
                if (!sharedClips.TryGetValue(name, out var cc)) sharedClips[name] = cc = BakeCustom(name);
                return cc;
            }
            // "<source>::<clip>": a clip from another fighter's model ("naruto::Naruto_Flip_Heel") or a shared library
            // ("lib:transition::..."), fitted to this body like the shared clips below (the Move Lab's animation library)
            int sep = name.IndexOf("::", System.StringComparison.Ordinal);
            if (sep > 0)
            {
                if (sharedClips.TryGetValue(name, out var fc)) return fc;
                var srcLib = sharedOk ? ClipLibrary.Source(name.Substring(0, sep)) : null;
                var srcClip = srcLib?.Clip(name.Substring(sep + 2));
                fc = srcClip != null ? FitShared(srcLib, srcClip, name) : null;
                sharedClips[name] = fc;
                return fc;
            }
            var c = animSource?.Clip(name);
            if (c != null && retarget) return Retarget(c);
            if (c != null || !sharedOk) return c;
            if (sharedClips.TryGetValue(name, out c)) return c;
            if (!transitionTried)
            {
                transitionTried = true;
                SharedLibs = new[] { ModelLibrary.Get("assets/models/transition_anims.glb"), ModelLibrary.Get("assets/models/victory_anims.glb") };
            }
            GlbAsset lib = null;
            GlbClip src = null;
            foreach (var l in SharedLibs)
            {
                src = l?.Clip(name);
                if (src != null) { lib = l; break; }
            }
            if (src != null) c = FitShared(lib, src, name);
            sharedClips[name] = c;
            return c;
        }

        // The root rule on the pose just applied: the hips' across motion (off the parent's up axis) comes off the hips' parent
        // when a clip set this pose (the parent was put at rest first), else off the hips themselves. A move listed in the
        // profile's keepLunge (a grab that reaches out and comes back) keeps the part that goes forward, so the hand gets to
        // the box; only travel backward comes off.
        void RootRule(bool clipPose, string key = null)
        {
            if (rootBone == null) return;
            var across = rootBone.localPosition - rootBoneRest;
            across -= rootUp * Vector3.Dot(across, rootUp);
            if (clipPose && rootParent != null && body != null && keepLunge.Count > 0 && key != null && key.StartsWith("move:")
                && keepLunge.Contains(key.Substring(5)))
            {
                var fwd = rootParent.InverseTransformDirection(body.transform.forward);
                fwd -= rootUp * Vector3.Dot(fwd, rootUp);
                if (fwd.sqrMagnitude > 1e-8f)
                {
                    fwd.Normalize();
                    across -= fwd * Mathf.Max(0, Vector3.Dot(across, fwd));
                }
            }
            rootShift = Vector3.zero;
            if (rootParent != null && clipPose)
            {
                rootShift = rootParent.localRotation * Vector3.Scale(rootParent.localScale, across);
                rootParent.localPosition -= rootShift;
            }
            else rootBone.localPosition -= across;
        }

        // The local axis of a bone's parent space that points up in the world, snapped to the nearest axis (scale-free).
        static Vector3 UpAxis(Transform bone)
        {
            if (bone.parent == null) return Vector3.up;
            var u = bone.parent.InverseTransformDirection(Vector3.up);
            float ax = Mathf.Abs(u.x), ay = Mathf.Abs(u.y), az = Mathf.Abs(u.z);
            return ay >= ax && ay >= az ? new Vector3(0, Mathf.Sign(u.y), 0) : az >= ax ? new Vector3(0, 0, Mathf.Sign(u.z)) : new Vector3(Mathf.Sign(u.x), 0, 0);
        }

        // A clip from another model on our skeleton, fitted to this one: its rotations as they are, the hips' travel rescaled
        // to this body's hips height.
        GlbClip FitShared(GlbAsset lib, GlbClip src, string name)
        {
            var srcHips = Vector3.zero;
            if (lib.template != null)
                foreach (var t in lib.template.GetComponentsInChildren<Transform>(true))
                    if (t.name == "hips") { srcHips = t.localPosition; break; }
            float srcH = Vector3.Dot(srcHips, hipsUp);
            float k = Mathf.Abs(srcH) > 1e-5f ? Vector3.Dot(hipsRest, hipsUp) / srcH : 1;
            var c = new GlbClip { name = name, duration = src.duration };
            foreach (var ch in src.channels)
            {
                bool rig = !ch.node.StartsWith("IK-") && !ch.node.StartsWith("control-") && !ch.node.Contains("IK");
                if (ch.path == 1 && rig && skinBones.Contains(ch.node)) c.channels.Add(ch);
                else if (ch.path == 0 && ch.node == "hips")
                {
                    var v = (float[])ch.values.Clone();
                    for (int i = 0; i + 2 < v.Length; i += 3)
                    {
                        v[i] = hipsRest.x + (v[i] - srcHips.x) * k;
                        v[i + 1] = hipsRest.y + (v[i + 1] - srcHips.y) * k;
                        v[i + 2] = hipsRest.z + (v[i + 2] - srcHips.z) * k;
                    }
                    c.channels.Add(new GlbChannel { node = ch.node, path = 0, times = ch.times, values = v, step = ch.step });
                }
            }
            return c;
        }

        // A part skin's pieces (its meshes named <parts>...: costume_helmet, endo_boots...) on this model in place of its own:
        // its skinned meshes bound to this model's bones (the same skeleton: build_skin.py --split).
        void PutOnPieces(GameObject model, SkinProfile sk)
        {
            var a = ModelLibrary.Get(sk.file);
            if (a == null) return;
            // its own pieces gone now (not at the frame's end: nothing may keep hold of them), out of the bone list too (every
            // transform of the model is in it: a piece left there would be posed every frame after it's gone)
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
                if (r.name.StartsWith(sk.parts))
                {
                    var go = r.gameObject;
                    foreach (var key in new List<string>(bones.Keys))
                        if (bones[key] == go.transform) bones.Remove(key);
                    Object.DestroyImmediate(go);
                }
            var tmp = a.Instantiate(model.transform);
            foreach (var smr in tmp.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var bs = smr.bones;
                for (int i = 0; i < bs.Length; i++)
                    if (bs[i] != null && bones.TryGetValue(bs[i].name, out var t)) bs[i] = t;
                smr.bones = bs;
                if (smr.rootBone != null && bones.TryGetValue(smr.rootBone.name, out var rb)) smr.rootBone = rb;
                smr.updateWhenOffscreen = true;
                smr.transform.SetParent(model.transform, true);
            }
            Object.DestroyImmediate(tmp);
        }

        // A clip of another body's (a skin's: its rotations as they are, the hips' height rescaled to this body's), once each.
        GlbClip Retarget(GlbClip src)
        {
            if (retargeted.TryGetValue(src.name, out var c)) return c;
            float foreignH = Vector3.Dot(foreignHips, hipsUp);
            float k = Mathf.Abs(foreignH) > 1e-5f ? Vector3.Dot(hipsRest, hipsUp) / foreignH : 1;
            c = new GlbClip { name = src.name, duration = src.duration };
            foreach (var ch in src.channels)
            {
                if (ch.path != 0 || ch.node != "hips") { c.channels.Add(ch); continue; }
                var v = (float[])ch.values.Clone();
                for (int i = 0; i + 2 < v.Length; i += 3)
                {
                    v[i] = hipsRest.x + (v[i] - foreignHips.x) * k;
                    v[i + 1] = hipsRest.y + (v[i + 1] - foreignHips.y) * k;
                    v[i + 2] = hipsRest.z + (v[i + 2] - foreignHips.z) * k;
                }
                c.channels.Add(new GlbChannel { node = ch.node, path = 0, times = ch.times, values = v, step = ch.step });
            }
            retargeted[src.name] = c;
            return c;
        }

        // This model has a clip for that state (its own or a shared one).
        bool HasState(string key) => rig.states.TryGetValue(key, out var c) && ClipOf(c) != null;
        static bool OutOfJumps(Fighter f) => f.jumpsUsed > 1 && f.jumpsUsed >= 1 + GameData.Character(f).doubleJumps;
        float DjumpLen(string key = "djump") => Mathf.Max(22, (rig.states.TryGetValue(key, out var c) ? ClipOf(c)?.duration ?? 0 : 0) * 60);

        // Through the jump's arc by vertical speed (Brawl_Air_Arc): 0 rising at a full jump's take-off speed, 0.5 the apex,
        // 1 falling as fast. A short hop reaches the apex sooner; walking off an edge starts at the apex, no take-off.
        float ArcValue(Fighter f) => Mathf.Clamp01(0.5f - (float)f.vy / (2f * Mathf.Max(1f, (float)def.fullHop)));

        Sel State(string key, bool loop, float value) => new Sel { key = key, clip = rig.states.TryGetValue(key, out var c) ? c : null, loop = loop, value = value };

        // How far the body leans (degrees, head toward +x) with how it's moving: forward into a dash's first burst,
        // back against a skid as it stops, a little toward an air drift. Nothing for anything else.
        static float MoveLeanTarget(Fighter f)
        {
            float vx = (float)f.vx;
            switch (f.state)
            {
                case FState.DASH: return f.stateFrame < 8 ? 6f * f.facing : 0;
                case FState.SKID: return Mathf.Abs(vx) > 0.3f ? -5f * Mathf.Sign(vx) : 0;
                case FState.AIR: return f.grounded ? 0 : 4f * Mathf.Clamp(vx / 1.6f, -1, 1);
                default: return 0;
            }
        }

        // Walk to run (and back): the new clip picks up on the same step the old one was on (each clip's own
        // left-foot-down point lined up), so the legs don't jump to another stride as the clips cross-fade.
        string cycleKey, cycleClip;
        float cycleValue, cycleOffset;
        readonly Dictionary<string, float> footPhase = new Dictionary<string, float>();

        // Where in its loop (0..1) a walk / run clip has the left foot lowest. 0 when it can't tell (no feet).
        float FootPhase(string clipName)
        {
            if (clipName == null) return 0;
            if (footPhase.TryGetValue(clipName, out float ph)) return ph;
            ph = 0;
            var clip = ClipOf(clipName);
            if (clip != null && bones.TryGetValue("foot.l", out var foot) && foot != null)
            {
                // sample the clip, then put every bone back as it was (this frame's pose is still to come)
                var saved = new List<(Transform, Vector3, Quaternion, Vector3)>();
                foreach (var t in bones.Values) saved.Add((t, t.localPosition, t.localRotation, t.localScale));
                const int n = 32;
                float low = float.MaxValue, d = Mathf.Max(0.0001f, clip.duration);
                for (int i = 0; i < n; i++)
                {
                    clip.Apply(bones, i / (float)n * d);
                    float h = foot.position.y - holder.position.y;
                    if (h < low) { low = h; ph = i / (float)n; }
                }
                foreach (var (t, lp, lr, ls) in saved) { t.localPosition = lp; t.localRotation = lr; t.localScale = ls; }
            }
            footPhase[clipName] = ph;
            return ph;
        }

        void SyncCycle(ref Sel sel)
        {
            if (!sel.cycles || sel.clip == null) { cycleKey = null; cycleOffset = 0; return; }
            if (sel.key != cycleKey)
            {
                // straight from another walk / run cycle: carry on from the step it was on; else start on the left foot's
                // contact (where a run start leaves off, and a clean first step from a stand or a landing, not a stride
                // picked up at random)
                // (out of a dash clip, which ends on the run's first pose: from the run's frame 0)
                cycleOffset = cycleKey == null ? (DashKey(lastLoco) ? 0 : FootPhase(sel.clip)) - Mathf.Repeat(sel.value, 1)
                    : Mathf.Repeat(cycleValue, 1) - FootPhase(cycleClip) + FootPhase(sel.clip) - Mathf.Repeat(sel.value, 1);
                cycleKey = sel.key;
            }
            cycleClip = sel.clip;
            sel.value += cycleOffset;
            cycleValue = sel.value;
        }

        // Walk / run cycles play by distance covered, so feet keep pace with the
        // ground at any fighter size (value = cycles). A fighter's own clips can set their stride.
        Sel Cycle(string key, float strideHeights) =>
            new Sel { key = key, clip = rig.states.TryGetValue(key, out var c) ? c : null, loop = true, cycles = true,
                value = walkPhase / ((float)def.height * StrideScale(key) * (strides.TryGetValue(key, out var s) ? s : strideHeights)) };

        static void Timeline(MoveDef m, out int start, out int end, out int total)
        {
            int s = int.MaxValue, e = 0;
            if (m.hitboxes.Count > 0)
            {
                foreach (var h in m.hitboxes) s = Mathf.Min(s, h.start);
                foreach (var h in m.hitboxes) if (h.start <= s + 3) e = Mathf.Max(e, h.end);
            }
            if (m.throwData != null) { s = m.throwData.frame - 3; e = m.throwData.frame + 2; }
            if (m.pummelFrame >= 0) { s = m.pummelFrame; e = m.pummelFrame + 2; }
            foreach (var ev in m.events)
                if (ev.t == "proj" || ev.t == "aim") { s = Mathf.Min(s, ev.f); e = Mathf.Max(e, ev.f + (ev.dur != 0 ? ev.dur : 6)); }
            if (m.counter != null) { s = Mathf.Min(s, m.counter.from); e = Mathf.Max(e, m.counter.to); }
            if (s == int.MaxValue) { s = (int)(m.total * 0.3f); e = (int)(m.total * 0.5f); }
            if (m.animAt >= 0) { s = m.animAt; e = Mathf.Max(e, s + 6); }
            start = s;
            end = Mathf.Max(e, s);
            total = m.total;
        }

        Sel Pick(Fighter f, float time)
        {
            // Frame counters only tick at 60 Hz; add the render interpolation so
            // clips advance smoothly on faster displays.
            float fr = f.stateFrame + subFrame;
            if (f.state == FState.JUMP_SQUAT) squatJump = true;
            else if (f.state != FState.AIR || f.stateFrame > TakeoffFrames || f.vy <= 0 || f.jumpsUsed > 1) squatJump = false;
            if (Calling >= 0 && def.breaker?.pose != null && def.Move(def.breaker.pose) is MoveDef cp)
            {
                float hit = Mathf.Clamp01(Calling / 0.42f);
                hit = 0.93f * (1 - (1 - hit) * (1 - hit)) + 0.07f * Calling;
                return MoveSel(def.breaker.pose, cp, f.facing, Mathf.Lerp((float)def.breaker.poseFrom, (float)def.breaker.poseTo, hit));
            }
            if (showClip != null)
            {
                if (!showOnce) return new Sel { key = "show:" + showClip, clip = showClip, loop = true, value = showClipTime };
                float len = Mathf.Max(0.0001f, ClipOf(showClip)?.duration ?? 1);
                return new Sel { key = "show:" + showClip, clip = showClip, loop = false, value = Mathf.Clamp01(showClipTime / len) };
            }
            // a down tilt is thrown from the crouch: coming back from it they're still down
            if (f.state != FState.CROUCH && !(f.state == FState.ATTACK && f.move == "dtilt")) crouchLow = false;
            // A full landing clip (Naruto's) plays at its own speed: through the landing lag
            // and on while the fighter stands still, until it ends or they do something else.
            if (fullLanding && rig.states.TryGetValue("land", out var landName))
            {
                var lc = ClipOf(landName);
                float len = lc != null ? lc.duration * 60 : 0;
                if (f.state == FState.LANDING) { landAt = fr; return State("land", false, fr / Mathf.Max(1, len)); }
                if (f.state == FState.IDLE && landAt >= 0 && landAt + fr < len) return State("land", false, (landAt + fr) / len);
                landAt = -1;
            }
            // Landing: the landing pose over this landing's own length, its lag or landSettle frames if that's longer (a
            // normal landing's 2 frames would snap through it), carried on past the lag while they stand still. Cosmetic:
            // anything they do (a step, an attack, a jump) cuts it off at once.
            else
            {
                if (f.state == FState.LANDING)
                {
                    // a landing of its own: the aerial's (a lagged one, not auto-cancelled), or out of a helpless fall
                    if (settleAt < 0 || fr < settleAt)
                        landKey = landFrom == "fallSpecial" && rig.states.ContainsKey("landFallSpecial") ? "landFallSpecial"
                            : landFrom != null && f.landLag > Mech.LANDING_LAG_NORMAL && rig.states.ContainsKey("land:" + landFrom) ? "land:" + landFrom
                            : "land";
                    landSpan = Mathf.Max(f.landLag, landSettle);
                    settleAt = fr;
                    return State(landKey, false, Mathf.Min(1, fr / landSpan));
                }
                if (f.state == FState.IDLE && settleAt >= 0 && settleAt + fr < landSpan) return State(landKey, false, (settleAt + fr) / landSpan);
                settleAt = -1;
            }
            landFrom = f.state == FState.AIR_ATTACK ? f.move : f.state == FState.FALL_SPECIAL ? "fallSpecial" : null;
            {
                // the state a clip of its own plays in, and the states it may carry on into: a turn standing / walking off, a run
                // turn sliding / running on, catching a ledge hanging on, a skid stopping
                string key = f.state == FState.TURN && turnInClip ? "turn" : f.state == FState.RUN_TURN && runTurnInClip ? "runTurn"
                    : f.state == FState.LEDGE_CATCH ? "ledgeCatch" : f.state == FState.SKID ? "skid" : null;
                if (key != null && HasState(key))
                {
                    turnKey = key;
                    turnStart = time - fr / 60f;
                    float len = Mathf.Max(1, (ClipOf(rig.states[turnKey])?.duration ?? 0.2f) * 60);
                    turnCarry = key == "runTurn" && fr < len;
                    return State(turnKey, false, Mathf.Min(1, fr / len));
                }
                bool sameWay = turnKey == "turn" ? f.state == FState.IDLE || f.state == FState.WALK
                    : turnKey == "runTurn" ? f.state == FState.RUN || f.state == FState.SKID || f.state == FState.DASH
                    : turnKey == "ledgeCatch" ? f.state == FState.LEDGE_HANG
                    : turnKey == "skid" && f.state == FState.IDLE;
                if (sameWay)
                {
                    float len = Mathf.Max(1, (ClipOf(rig.states[turnKey])?.duration ?? 0.2f) * 60);
                    float at = (time - turnStart) * 60;
                    if (at < len)
                    {
                        turnCarry = turnKey == "runTurn";
                        return State(turnKey, false, at / len);
                    }
                }
                turnKey = null;
                turnCarry = false;
            }
            if (f.state != FState.GRAB_RELEASE) wasHeld = f.state == FState.GRABBED || f.state == FState.THROWN;
            if (JackpotSel(f, time, out var gambler)) return gambler; // (standing with it, floating under it: FighterView.Jackpot.cs)
            if (MoranaSel(f, time, fr, out var wasp)) return wasp; // (spraying, on top of them, flying, her tank filling: FighterView.Morana.cs)
            switch (f.state)
            {
                // stopped out of a dash or run but still sliding: braked into the skid until they've slowed (cosmetic)
                // standing back up out of a crouch (its own clip: a push up past the stance, settling into it)
                case FState.IDLE when f.stateFrame < CrouchUpFrames && HasState("crouchUp")
                                      && (lastLoco == "crouch" || lastLoco == "crouchDown" || lastLoco == "crouchUp"):
                    return State("crouchUp", false, Mathf.Min(1, fr / CrouchUpFrames));
                case FState.IDLE when f.grounded && Mathf.Abs((float)f.vx) > 0.8f && (lastLoco == "dash" || lastLoco == "run" || lastLoco == "runStart" || lastLoco == "skid" || DashKey(lastLoco))
                                      && HasState("skid"):
                    return State("skid", false, 0.12f + 0.55f * (1 - Mathf.Clamp01(Mathf.Abs((float)f.vx) / Mathf.Max(0.1f, (float)def.runSpeed))));
                // turning round on the spot: a pivot (the body swings round with it, Update)
                case FState.TURN when HasState("turn"): return State("turn", false, Mathf.Min(1, fr / (turnInClip ? (float)Mech.TURN_FRAMES : 8f)));
                // standing still a while: now and then a fidget of their own (idleFidget), back to the stance between
                case FState.IDLE when HasState("idleFidget") && fr >= 300:
                {
                    float flen = Mathf.Max(1, (ClipOf(rig.states["idleFidget"])?.duration ?? 1) * 60);
                    float k = (fr - 300) % (flen + 480);
                    if (k < flen) return State("idleFidget", false, k / flen);
                    return State("idle", true, time);
                }
                // a parry and letting go of the shield, each its own where they have one (else the stance, as before)
                case FState.PARRY when HasState("parry"): return State("parry", false, Mathf.Min(1, fr / 20f));
                case FState.SHIELD_DROP when HasState("shieldOff"): return State("shieldOff", false, Mathf.Min(1, fr / (float)Mech.SHIELD_DROP_FRAMES));
                case FState.IDLE: case FState.TURN: case FState.PARRY: case FState.SHIELD_DROP: return State("idle", true, time);
                case FState.WALK: return WalkSel(); // (blended with a slow walk by speed, where they have one: FighterView.Loco.cs)
                // their own dash clip (FighterView.Loco.cs): out of a stand, or back the other way out of a dash (the turnaround)
                case FState.DASH when fr <= def.dashFrames && DashClipKey(f, fr) is string dk:
                    return State(dk, false, Mathf.Min(1, fr / Mathf.Max(4f, def.dashFrames)));
                // a dash from a stand (or a walk, a landing...): the run start over the dash, then the run picks up in step;
                // already running (a dash-dance back the other way from a run) it's the run straight on
                case FState.DASH when HasState("runStart") && lastLoco != "run" && lastLoco != "dash" && fr <= def.dashFrames:
                    return State("runStart", false, Mathf.Min(1, fr / Mathf.Max(4f, def.dashFrames)));
                case FState.DASH: return Cycle("dash", 3.2f);
                case FState.RUN: return Cycle("run", 3.2f);
                case FState.SKID: return rig.states.ContainsKey("skid") ? State("skid", false, Mathf.Min(1, fr / (float)Mech.SKID_FRAMES)) : State("land", false, 0.25f);
                case FState.RUN_TURN: return rig.states.ContainsKey("runTurn") ? State("runTurn", false, Mathf.Min(1, fr / (float)Actions.RunTurnFrames(def))) : State("land", false, 0.25f);
                case FState.CROUCH when crouchPlay && rig.states.ContainsKey("crouchDown"):
                {
                    // their own crouch in two parts: going down ("crouchDown", once over its own length), then their
                    // low stance ("crouch") looping for as long as they stay down (Naruto's ninja crouch)
                    var dc = ClipOf(rig.states["crouchDown"]);
                    float u = crouchLow ? 1 : Mathf.Min(1, fr / Mathf.Max(1, dc != null ? dc.duration * 60 : 1));
                    if (u >= 1) { crouchLow = true; return State("crouch", true, time); }
                    return State("crouchDown", false, u);
                }
                case FState.CROUCH when crouchPlay:
                {
                    // their own squat: played from the top over its own length, then held at the bottom
                    var cc = rig.states.TryGetValue("crouch", out var cn) ? ClipOf(cn) : null;
                    float u = crouchLow ? 1 : Mathf.Min(1, fr / Mathf.Max(1, cc != null ? cc.duration * 60 : 1));
                    if (u >= 1) crouchLow = true;
                    return State("crouch", false, u);
                }
                case FState.CROUCH when Mathf.Abs((float)f.vx) > 0.05f && HasState("crawl"): return State("crawl", true, time); // crawling (Darwin)
                case FState.CROUCH: return State("crouch", false, 0.3f);
                // the jump: down into the squat over its frames (knees bent, arms back), then up off the floor, the squat clip's
                // push-off (legs driving straight, arms thrown up) played out over the first air frames before the air pose
                case FState.JUMP_SQUAT: return State("jumpSquat", false, Mathf.Min(1, fr / Mathf.Max(1f, (float)Mech.JUMP_SQUAT)) * 0.42f);
                case FState.AIR when squatJump && HasState("jumpSquat"):
                    return State("jumpSquat", false, 0.42f + 0.58f * Mathf.Min(1, fr / TakeoffFrames));
                case FState.LANDING: return State("land", false, Mathf.Min(1, fr / (float)Mathf.Max(2, f.landLag)));
                case FState.AIR when f.hovering && rig.states.ContainsKey("hover"): return State("hover", true, time); // Bill hanging in the air
                case FState.AIR when f.gliding && rig.states.ContainsKey("glide"): return State("glide", true, time); // Maverick, wings spread
                // his last wing flap, slow and heavy, then the tired fall it leaves him in (Echo)
                case FState.AIR when OutOfJumps(f) && f.stateFrame < DjumpLen("djumpLast") && HasState("djumpLast"): return State("djumpLast", false, fr / DjumpLen("djumpLast"));
                case FState.AIR when OutOfJumps(f) && HasState("fallTired"): return State("fallTired", true, time);
                case FState.AIR when f.jumpsUsed > 1 && f.stateFrame < DjumpLen() && rig.states.ContainsKey("djump"): return State("djump", false, fr / DjumpLen()); // own double jump (a flipper flap), at its own length
                case FState.AIR when f.fastFalling && f.vy < 0 && HasState("fastFall"): return State("fastFall", true, time); // diving for the floor (Briggs)
                case FState.AIR when f.vy < 0 && rig.states.ContainsKey("fall"): return State("fall", true, time); // own falling clip
                // the jump's arc by vertical speed (unless the fighter has its own air clip): rising, apex, falling, never
                // restarting; out of an aerial or an air jump it picks up wherever they are in it
                case FState.AIR when !ownStates.Contains("air") && HasState("airArc"):
                case FState.FALL_SPECIAL when !ownStates.Contains("air") && HasState("airArc"):
                    return State("airArc", false, ArcValue(f));
                // helpless after an up special, and tumbling after a launch, each their own where they have one: the two
                // falls a player must tell apart from a plain one (helpless can't act; tumbling can)
                case FState.FALL_SPECIAL when rig.states.ContainsKey("fallSpecial"): return State("fallSpecial", true, time);
                case FState.LEDGE_TRUMPED when HasState("ledgeTrumped"): return State("ledgeTrumped", false, Mathf.Min(1, fr / (float)Mech.LEDGE_TRUMP_FRAMES));
                case FState.TUMBLE when rig.states.ContainsKey("tumble"): return State("tumble", true, time);
                case FState.AIR: case FState.TUMBLE: case FState.LEDGE_TRUMPED: case FState.FALL_SPECIAL: return State("air", true, time);
                // Dodges: rigs with their own roll / spot dodge / air dodge clips use them
                // (played over the move's real length); others fall back to the dodge hops.
                case FState.AIR_DODGE:
                    return rig.states.ContainsKey("airDodge") ? State("airDodge", false, Mathf.Min(1, fr / (float)Mech.AIRDODGE_NEUTRAL.total))
                        : State("dodge", false, Mathf.Min(1, fr / 30f));
                case FState.SPOT_DODGE:
                    return rig.states.ContainsKey("spotDodge") ? State("spotDodge", false, Mathf.Min(1, fr / (float)Mech.SPOTDODGE.total))
                        : State("dodgeBack", false, Mathf.Min(1, fr / 26f));
                case FState.TECH_ROLL when rig.states.ContainsKey("techRoll"): // a tech roll of its own, not the dodge roll
                {
                    int dir = f.subState * f.facing;
                    return State(dir >= 0 || !rig.states.ContainsKey("techRollBack") ? "techRoll" : "techRollBack", false,
                                 Mathf.Min(1, fr / (float)Mech.TECH_ROLL.total));
                }
                case FState.LEDGE_ROLL when HasState("ledgeRoll"): return State("ledgeRoll", false, Mathf.Min(1, fr / (float)Mech.LEDGE_ROLL.total));
                case FState.ROLL: case FState.TECH_ROLL: case FState.GETUP_ROLL: case FState.LEDGE_ROLL:
                {
                    int dir = f.state == FState.LEDGE_ROLL ? 1 : f.subState * f.facing;
                    if (f.state != FState.LEDGE_ROLL && rig.states.ContainsKey("roll"))
                    {
                        var spec = f.state == FState.TECH_ROLL ? Mech.TECH_ROLL : f.state == FState.GETUP_ROLL ? Mech.GETUP_ROLL
                            : dir >= 0 ? Mech.ROLL : Mech.ROLL_BACK;
                        return State(dir >= 0 ? "roll" : "rollBack", false, Mathf.Min(1, fr / (float)spec.total));
                    }
                    return State(dir >= 0 ? "dodge" : "dodgeBack", false, Mathf.Min(1, fr / 32f));
                }
                // the shield going up (its own clip: arms crossing, a quick hunch behind them), not after a block
                case FState.SHIELD when f.stateFrame < ShieldOnFrames && HasState("shieldOn") && lastLoco != "shieldHit" && lastLoco != "shield":
                    return State("shieldOn", false, Mathf.Min(1, fr / ShieldOnFrames));
                case FState.SHIELD: return State("shield", true, time);
                case FState.SHIELD_STUN: case FState.REBOUND: return State("shieldHit", false, Mathf.Min(1, fr / 14f));
                case FState.HITSTUN:
                {
                    // launched: the launch pose (a model's own "launch" clip, else hitHeavy held); flinching: a model's own
                    // stagger for a heavy hit on the ground ("hitStagger"), else its clip for where it came from (hitFront /
                    // hitBack / hitAbove / hitBelow / hitAir), else "hit", played out over longer for harder hits
                    // (HitReactor adds the directional reaction on top of any of them)
                    string hk = react.HitClip(f, rig.states, out bool held);
                    if (held) return State(hk, false, 0.3f);
                    if (hk == "launch") return State(hk, true, time);
                    return State(hk, false, Reeling(f, fr, 22f + 12f * react.Power));
                }
                // held: its own held stance (struggling), flinching while it's pummelled; a move's own held pose comes first
                case FState.GRABBED when onKnees && HasState("crouch"): return State("crouch", false, Mathf.Min(1, fr / 12f) * (crouchPlay ? 1 : 0.3f)); // (Cairn hauls them down: FighterView.Cairn.cs)
                case FState.GRABBED when !(f.heldPose != null && HasState(f.heldPose)) && HasState("captured"):
                    return f.hitlag > 0 && HasState("capturedHit") ? State("capturedHit", false, Mathf.Clamp01(1 - f.hitlag / 10f)) : State("captured", true, time);
                // thrown without a throw's own held pose: flung; a grab let go of: the held one breaks free, the grabber's hands let go
                case FState.THROWN when !(f.heldPose != null && HasState(f.heldPose)) && HasState("thrown"): return State("thrown", false, Mathf.Min(1, fr / 30f));
                case FState.GRAB_RELEASE when HasState(wasHeld ? "captureCut" : "catchCut"):
                    return State(wasHeld ? "captureCut" : "catchCut", false, Mathf.Min(1, fr / (float)Mech.GRAB_RELEASE_FRAMES));
                case FState.GRABBED: case FState.THROWN:
                    // the grabber's move can pin us in a pose (Big Lez's ground and pound: on our back)
                    // (only if this model has that clip: Beast Boy's animal forms can't dance)
                    if (f.heldPose != null && rig.states.TryGetValue(f.heldPose, out var poseClip) && ClipOf(poseClip) != null) return State(f.heldPose, true, time);
                    return State("hitHeavy", false, 0.3f);
                // a broken shield: their own dazed stagger (a model's "dizzy" clip) as they pop up, swaying on once dizzy
                case FState.SHIELD_BREAK when HasState("shieldBreak"): return State("shieldBreak", false, Mathf.Min(1, fr / 40f)); // the flip up off the break
                case FState.SHIELD_BREAK when rig.states.ContainsKey("dizzy"): return State("dizzy", false, Mathf.Min(0.45f, fr / 50f));
                case FState.GRAB_RELEASE: case FState.SHIELD_BREAK: return State("hitHeavy", false, 0.3f);
                case FState.DIZZY when f.passedOut && rig.states.ContainsKey("lie"): return State("lie", true, time); // Po asleep
                case FState.DIZZY when f.sunk > 0: return SunkSel(f, time, fr); // (Morana's needle: FighterView.Morana.cs)
                // Grudge's side special: slowly down onto their knees, held there, up at the end
                case FState.DIZZY when f.kneel && rig.states.ContainsKey("crouch"):
                    return fr < 16 ? State("hitHeavy", false, 0.2f + 0.01f * fr) : fr > f.subState - 10 ? State("hit", false, 0.7f) : State("crouch", false, Mathf.Min(1, (fr - 16) / 26f));
                case FState.DIZZY when rig.states.ContainsKey("dizzy"): return State("dizzy", false, 0.45f + Mathf.Sin(time * 2.2f) * 0.2f);
                case FState.DIZZY: return State("hit", false, 0.25f + Mathf.Sin(time * 3) * 0.1f);
                case FState.CHUTE: return rig.states.ContainsKey("chute") ? State("chute", true, time) : State("air", true, time);
                case FState.BURIED when f.pinned: return State("lie", true, time); // flat under Mr. Monopoly's iron
                case FState.BURIED: return rig.states.ContainsKey("stuck") ? State("stuck", true, time) : State("idle", true, time);
                case FState.KNOCKDOWN when (f.stateFrame < 1 ? f.vx * f.facing > 0.05 : f.downFaceDown) && HasState("lieDownFace"): return State("lieDownFace", false, Mathf.Min(1, fr / 26f)); // (flat on their front, not onto the back and over)
                case FState.KNOCKDOWN: return State("lieDown", false, Mathf.Min(1, fr / 26f));
                case FState.DOWN_WAIT when f.downFaceDown && HasState("lieFaceDown"): return State("lieFaceDown", true, time);
                case FState.DOWN_WAIT: return State("lie", true, time);
                case FState.TECH when rig.states.ContainsKey("tech"): return State("tech", false, Mathf.Min(1, fr / (float)Mech.TECH_INPLACE.total));
                // how he went down picks the get-up: tripped, on his front, else on his back (Darwin's three)
                case FState.GETUP when f.downTrip && HasState("getUpTrip"): return State("getUpTrip", false, Mathf.Min(1, fr / (float)Mech.GETUP.total));
                case FState.GETUP when f.downFaceDown && HasState("getUpDown"): return State("getUpDown", false, Mathf.Min(1, fr / (float)Mech.GETUP.total));
                case FState.GETUP: case FState.TECH: return State("getUp", false, Mathf.Min(1, fr / 26f));
                // the ledge: catching it, hanging on (a loop), jumping off, each its own where they have one, else the hang pose
                case FState.LEDGE_CATCH when HasState("ledgeCatch"): return State("ledgeCatch", false, Mathf.Min(1, fr / (float)Mech.LEDGE_CATCH_FRAMES));
                case FState.LEDGE_HANG when HasState("ledgeWait"): return State("ledgeWait", true, time);
                case FState.LEDGE_JUMP when HasState("ledgeJump"): return State("ledgeJump", false, Mathf.Min(1, fr / (float)Mech.LEDGE_JUMP.total));
                case FState.LEDGE_CATCH: case FState.LEDGE_HANG: return State("hang", false, 0.55f);
                case FState.LEDGE_JUMP: return State("jumpSquat", false, 0.5f);
                case FState.GRAB_HOLD: return State("grabHold", false, 0.45f);
                case FState.RESPAWN: return State("respawn", true, time);
            }
            var m = f.move != null ? def.Move(f.move) : null;
            // carrying someone overhead (the gorilla): once they're up (the move's own clip lifts them), his carry
            // walk while he moves, else the carry stance
            if (f.state == FState.THROW && m != null && m.carry != null && f.stateFrame >= m.carry.from && rig.states.ContainsKey("carry"))
                return !f.grounded && HasState("carryAir") ? State("carryAir", true, time) : f.grounded && Mathf.Abs((float)f.vx) > 0.3f && rig.states.ContainsKey("carryWalk") ? Cycle("carryWalk", 1.6f) : State("carry", true, time);
            if (m == null)
            {
                // up from the ledge: a model's own climb ("ledgeGetup": Master Chief's, Snake's) over the climb's length, else
                // the landing played backwards
                if (f.state == FState.LEDGE_GETUP && HasState("ledgeGetup")) return State("ledgeGetup", false, Mathf.Min(1, fr / (float)Mech.LEDGE_GETUP.total));
                if (f.state == FState.LEDGE_GETUP) return State("land", false, 1 - Mathf.Min(1, fr / 20f));
                return State("idle", true, time);
            }
            if (CairnSel(f, fr, out var his)) return his; // (his back turning in his Circuit Breaker, a knock on his shell: FighterView.Cairn.cs)
            return MoveSel(f.move, m, f.facing, fr);
        }

        // A move's clip at frame `fr` of it: time-warped so its impact lands on the first active hitbox frame.
        Sel MoveSel(string moveId, MoveDef m, int facing, float fr)
        {
            if (m.animThen != null && fr >= m.animThenFrom) return ThenSel(m, fr);
            string animKey = m.anim ?? moveId;
            // facing left, a move done with the arm nearer the camera has its other-armed clip (Cuphead's forward throw):
            // the model turns rather than mirrors, so his right arm is only the near one facing right
            if (facing < 0 && rig.moves.ContainsKey(animKey + "Left")) animKey += "Left";
            (string clip, float impact) entry;
            if (!OwnersClip(moveId, animKey, out entry) && !rig.moves.TryGetValue(animKey, out entry) && !rig.moves.TryGetValue(moveId, out entry)
                && !rig.moves.TryGetValue("default", out entry))
                return new Sel { key = "move:" + animKey, clip = null };
            Timeline(m, out int st, out int _, out int total);
            // a move that changes clip part-way (animThen: a rapid jab's loop, then its finisher): this clip ends where the next
            // begins, so its follow-through plays out by then instead of being spread over the whole move and cut off a third in
            if (m.animThen != null && m.animThenFrom > st) total = Mathf.Min(total, m.animThenFrom);
            // its feel (MoveDef.swing, the Move Lab's TIMING & FEEL): the wind-up's and follow-through's shapes, the hit held
            var sw = m.swing;
            int hold = sw != null ? Mathf.Max(0, sw.hold) : 0;
            float frac;
            if (fr <= st)
            {
                float u = Mathf.Clamp01(fr / Mathf.Max(1, st));
                if (sw != null && sw.windup > 0 && sw.windup != 1) u = Mathf.Pow(u, (float)sw.windup);
                frac = entry.impact * u;
            }
            else if (fr <= st + hold) frac = entry.impact;
            else
            {
                float v = Mathf.Min(1, (fr - st - hold) / Mathf.Max(1, total - st - hold));
                if (sw != null && sw.follow > 0 && sw.follow != 1) v = 1 - Mathf.Pow(1 - v, (float)sw.follow);
                // a clip whose last stretch is a still hold: its own motion is spread over the whole recovery instead, so
                // it never stands frozen (the hold's pose is still where it ends)
                float end = 1;
                var gc = ClipOf(entry.clip);
                if (gc != null && gc.Settle > entry.impact + 0.05f && gc.Settle < 0.9f) end = Mathf.Lerp(gc.Settle, 1, v * v * v);
                frac = entry.impact + (end - entry.impact) * v;
            }
            moveSwings["move:" + animKey] = sw;
            selSmooth = sw != null ? (float)sw.smooth : 0;
            return new Sel { key = "move:" + animKey, clip = entry.clip, loop = false, value = frac };
        }

        // The second clip of a move that changes clip part-way (MoveDef.animThen): from animThenFrom to the end, its impact on
        // the first hitbox to come out from then on (none: a third of the way in).
        Sel ThenSel(MoveDef m, float fr)
        {
            if (!rig.moves.TryGetValue(m.animThen, out var entry)) return new Sel { key = "move:" + m.animThen, clip = null };
            int from = m.animThenFrom, st = int.MaxValue;
            foreach (var h in m.hitboxes) if (h.start >= from) st = Mathf.Min(st, h.start);
            if (st == int.MaxValue) st = from + (m.total - from) / 3;
            float frac = fr <= st
                ? entry.impact * ((fr - from) / Mathf.Max(1, st - from))
                : entry.impact + (1 - entry.impact) * Mathf.Min(1, (fr - st) / Mathf.Max(1, m.total - st));
            return new Sel { key = "move:" + m.animThen, clip = entry.clip, loop = false, value = frac };
        }

        // Another fighter's move (the crewmate's copy) plays the clip its owner's model uses for it, when that's one of
        // their own (WALL-E's swings, the gorilla's punches; they're baked into his model too).
        bool OwnersClip(string move, string animKey, out (string clip, float impact) entry)
        {
            entry = default;
            if (move == null || !move.StartsWith("@")) return false;
            var owner = def.MoveOwner(move);
            return owner != def && ModelLibrary.Profiles.TryGetValue(owner.modelProfile ?? "", out var op)
                && op.moves.TryGetValue(animKey, out entry) && animSource.Clip(entry.clip) != null;
        }

        // Procedural pose (for spins, lean and limb-driven rigs).
        float PoseT(Fighter f, MoveDef m, out float[] p)
        {
            p = null;
            if (m == null || !Poses.TryGetValue(m.anim ?? f.move, out p)) return 0;
            Timeline(m, out int st, out int en, out int total);
            int fr = f.stateFrame;
            if (fr < st) return -Mathf.SmoothStep(0, 1, fr / (float)st); // windup: -1..0
            if (fr <= en) return 1 + Mathf.SmoothStep(0, 1, (fr - st) / (float)Mathf.Max(1, en - st)); // strike: 1..2
            return 2 + Mathf.SmoothStep(0, 1, (fr - en) / (float)Mathf.Max(1, total - en)); // recover: 2..3
        }

        static float Blend(float[] p, int limb, float t)
        {
            float neutral = limb == 0 ? 0.25f : limb == 1 ? -0.15f : limb == 2 ? 0.12f : limb == 3 ? -0.12f : 0.05f;
            if (t <= 0) return Mathf.Lerp(neutral, p[limb], -t);
            if (t <= 2) return Mathf.Lerp(p[limb], p[5 + limb], Mathf.Min(1, (t - 1) * 2.5f));
            return Mathf.Lerp(p[5 + limb], neutral, t - 2);
        }

        float Spin(Fighter f, float time)
        {
            switch (f.state)
            {
                // launched, spun head over heels (Naruto's full Rasengan) and tumbling: HitReactor turns the body
                case FState.SHIELD_BREAK: return -f.stateFrame * 0.2f;
                // the air jump's somersault: backward when they jumped back the way they came
                case FState.AIR when f.jumpsUsed > 1 && f.stateFrame < 22 && f.vy > 0.3 && !rig.states.ContainsKey("djump"): return (f.djumpBack ? -1 : 1) * f.stateFrame / 22f * Mathf.PI * 2;
            }
            var m = f.move != null ? def.Move(f.move) : null;
            if (f.state == FState.SPECIAL && m != null && m.anim == "aim" && f.stateFrame >= 9 && f.stateFrame <= 25) return f.stateFrame * 0.8f;
            // a move that turns the whole fighter in the screen plane (Perry's cartwheel, Rock Lee's Primary Lotus dive)
            if (m != null && m.spinTurns != 0 && m.spinTo > m.spinFrom && f.stateFrame >= m.spinFrom && f.stateFrame <= m.spinTo
                && (f.state == FState.ATTACK || f.state == FState.AIR_ATTACK || f.state == FState.SPECIAL || f.state == FState.THROW))
                return (float)(m.spinTurns * Mathf.PI * 2 * (f.stateFrame - m.spinFrom) / (m.spinTo - m.spinFrom));
            if (isModel && rig.procedural && m != null)
            {
                float t = PoseT(f, m, out var p);
                if (p != null && p[10] != 0 && t >= 1) return p[10] * Mathf.Clamp01(t - 1);
            }
            return 0;
        }

        // --- Per-frame update -------------------------------------------------------------------
        // partner: the fighter this one is grabbing or held by (null if none)
        float mateFrozenAt = -1;
        public void Update(Fighter f, float alpha, float time, float dtFrames, Fighter partner = null)
        {
            // frozen by Darwin's Checkmate: held on the pose it caught them in, nothing moving, until it launches them
            if (f.mateLock) { if (mateFrozenAt < 0) mateFrozenAt = time; time = mateFrozenAt; dtFrames = 0; alpha = 0; }
            else mateFrozenAt = -1;
            PickForm(f); // (Kaiser: his recon stance and movement clips, FighterView.Recon.cs)
            if (!puppet && port >= 0 && port < onStage.Length) onStage[port] = this;
            bool hidden = f.state == FState.KO || f.state == FState.ELIMINATED || (def.kraken != null && f.blackout > 0); // (Scourge under the sea: the Kraken's him)
            anchorGone = def.anchor != null && AnchorElsewhere(f);
            // moves can hide the fighter for a while (Rick inside a portal); the name tag stays
            var hm = (f.state == FState.SPECIAL || f.state == FState.THROW) && f.move != null ? def.Move(f.move) : null;
            bool inPortal = hm != null && hm.hidden != null && f.stateFrame >= hm.hidden[0] && f.stateFrame <= hm.hidden[1];
            // held inside WALL-E's compactor: not drawn while he crushes them
            if (f.state == FState.THROWN && partner != null && partner.state == FState.THROW && partner.move != null
                && GameData.Character(partner).Move(partner.move) is MoveDef pm && pm.victimHide
                && partner.stateFrame >= pm.victimHideFrom && partner.stateFrame <= pm.victimHideTo) inPortal = true; // (swallowed by Crazy Dave's chomper: part of the throw)
            if (TakenUnder(f, partner)) inPortal = true; // (down Briggs's hole with him)
            onKnees = HauledDown(f, partner);
            if (InHisMouth(f, partner)) inPortal = true; // (Finn has them: FighterView.Finn.cs)
            if (SimWorld.Vanished(f)) inPortal = true; // (Kroakus's smoke dodge: gone till he comes out of it)
            root.SetActive(!hidden && !inPortal && !forceHidden);
            tag.gameObject.SetActive(!hidden && !tagHidden && !NoTags && !Falling(f)); // (Falling: Kroakus at his hand signs, nothing over his face)
            if (hidden)
            {
                shield.SetActive(false);
                shieldAge = -1;
                plat.SetActive(false);
                react.Reset();
                trail.Clear();
                trail2.Clear();
                trailB.Clear();
                trailB2.Clear();
                foreach (var ac in accents) ac.Clear();
                glints.Clear();
                clothLive = false;
                HideKroGear();
                ResetStow();
                UpdatePsychic(f, true, dtFrames);
                return;
            }
            float x = Mathf.Lerp((float)f.prevX, (float)f.x, alpha) + slide.x;
            float y = Mathf.Lerp((float)f.prevY, (float)f.y, alpha) + slide.y;
            // held in a throw: tipped over about the feet (the pivot turns, below, about the middle of the body), nearer the camera or not
            float tipped = 0, nearer = 0;
            if (f.state == FState.THROWN && partner != null && partner.state == FState.THROW && partner.move != null)
            {
                float a = (float)f.heldTilt * Mathf.Deg2Rad;
                tipped = (float)f.heldTilt;
                nearer = (float)f.heldZ;
                x += f.facing * Mathf.Sin(a) * 0.5f * (float)def.height;
                y += (Mathf.Cos(a) * 0.5f + Mathf.Sin(a) * 0.12f - 0.5f) * (float)def.height;
                if (GameData.Character(partner).Move(partner.move) is MoveDef hm2 && hm2.victimChest && stanceProfile != null) tipped += stanceProfile.chest;
            }
            if (slide != Vector2.zero) slide = slide.sqrMagnitude < 0.01f ? Vector2.zero : slide * Mathf.Pow(0.78f, dtFrames);
            // the hit reaction: shaking in the hitstop, a knockdown's bounce
            react.Update(f, dtFrames, time);
            var shake = react.Offset(f, time);
            x += shake.x;
            y += shake.y;
            // charging a smash (or any charged move): trembling with the effort, harder the longer it's held, the whole hold
            if (f.charging && f.move != null && def.Move(f.move) is MoveDef cm && cm.HasCharge)
            {
                float k = (float)cm.ChargeFraction(f.chargeFrames), amp = (0.18f + 0.55f * k) * (float)def.height / 48f;
                x += Mathf.Sin(time * 97f) * amp;
                y += Mathf.Sin(time * 71f + 1.3f) * amp * 0.35f;
            }
            // Pinning someone on their back (Big Lez's ground and pound): kneel on top of them
            // rather than inside them. Round bodies (Cartman, WALL-E) lie much taller.
            var rideMove = f.state == FState.THROW && f.move != null ? def.Move(f.move) : null;
            float rideTo = 0;
            // (not someone held up off the floor: the gorilla carrying them over his head; only someone lying down: not a
            // victim dancing to Jonesy's boogie bomb, or one he stands beside, MoveDef.standBeside)
            if (rideMove != null && rideMove.victimPose != null && rideMove.victimPose.StartsWith("lie") && !rideMove.standBeside
                && partner != null && partner.y <= f.y + 10
                && ModelLibrary.Profiles.TryGetValue(partner.charId, out var pp))
                rideTo = Mathf.Max(0, pp.lieTop * (float)GameData.Character(partner).height - 0.12f * (float)def.height);
            ride = Mathf.Lerp(ride, rideTo, 1 - Mathf.Pow(0.7f, dtFrames));
            y += ride;
            // buried to the waist: drawn sunk into the floor, a mound of dirt round him
            bool buried = f.state == FState.BURIED && !f.pinned && f.seaHold == 0; // (pinned under an iron: lying on the floor instead)
            sink = Mathf.Lerp(sink, buried ? -(float)def.height * 0.45f : 0, 1 - Mathf.Pow(buried ? 0.6f : 0.4f, dtFrames));
            y += sink;
            if (mound.activeSelf != buried) mound.SetActive(buried);
            if (buried) mound.transform.localPosition = new Vector3(0, -sink, 0);
            // Movement lean: into a dash's first burst, back against a skid, a little along an air drift. Turned round
            // the feet (not the middle of the body) so they stay where they are. Only while moving about: it eases
            // away as soon as a move starts, so attacks keep their own poses.
            float hgt = (float)def.height;
            bool inMove = f.move != null || f.state == FState.ATTACK || f.state == FState.AIR_ATTACK || f.state == FState.SPECIAL;
            moveLean = Mathf.Lerp(moveLean, inMove ? 0 : MoveLeanTarget(f), 1 - Mathf.Pow(inMove ? 0.5f : 0.75f, dtFrames));
            if (Mathf.Abs(moveLean) < 0.02f) moveLean = 0;
            float mlr = moveLean * Mathf.Deg2Rad;
            x += hgt * 0.5f * Mathf.Sin(mlr);
            y -= hgt * 0.5f * (1 - Mathf.Cos(mlr));
            // its own ledge hang grips the ledge with the hand where the hang pose had it (profile ledgeShift); off the ledge
            // (a climb, roll, jump or ledge attack) it eases back over 12 frames, so the body doesn't jump
            if (ledgeShift != Vector2.zero)
            {
                bool onLedge = (f.state == FState.LEDGE_CATCH && HasState("ledgeCatch")) || (f.state == FState.LEDGE_HANG && HasState("ledgeWait"));
                bool leaving = f.state == FState.LEDGE_GETUP || f.state == FState.LEDGE_ROLL || f.state == FState.LEDGE_JUMP || f.move == "ledgeAttack";
                ledgeK = onLedge ? 1 : leaving ? Mathf.MoveTowards(ledgeK, 0, dtFrames / 12f) : 0;
                x += f.facing * ledgeShift.x * ledgeK;
                y += ledgeShift.y * ledgeK;
            }
            root.transform.localPosition = new Vector3(x, y + entranceDrop, -nearer) + entranceOffset + DiveOffset(f);
            if (root.transform.localScale.x != entranceScale) root.transform.localScale = Vector3.one * entranceScale;
            // A run-turn clip that turns the body itself (Naruto's) keeps the old facing
            // while it plays, then the facing swaps at once (Animate turns the pose it
            // blends from by the same angle, so nothing pops).
            bool heldTurn = isModel && runTurnInClip && (f.state == FState.RUN_TURN || turnCarry);
            if (f.facing != lastFacing && !heldTurn)
            {
                // how fast the body swings round: over the turn itself on the spot, a quick flick dash-dancing, a little slower
                // in the air (a B-reverse, a turned-round special)
                turnRate = f.state == FState.TURN ? 1f / Mathf.Max(2f, (float)Mech.TURN_FRAMES + 2)
                    : f.state == FState.DASH ? 0.34f : !f.grounded ? 0.17f : 0.2f;
                // a turn clip that swings the body round itself (turnInClip): the facing swaps at once, the clip starting turned back
                if (holdingTurn || (isModel && turnInClip && f.state == FState.TURN && HasState("turn")))
                {
                    snapTurn = (f.facing > 0 ? 25 : 155) - (lastFacing > 0 ? 25 : 155);
                    turnBlend = 1;
                }
                else
                {
                    // turned again before the last turn finished: carry on from where the body is, not from the far side
                    turnFrom = yawShown;
                    turnBlend = 0;
                }
                lastFacing = f.facing;
                if (isModel) StartPivot(f); // a run turn swings about the planted foot (FighterView.Loco.cs)
            }
            holdingTurn = heldTurn;
            turnBlend = Mathf.Min(1, turnBlend + turnRate * dtFrames);
            float to = lastFacing > 0 ? 25 : 155;
            // a move that turns him to face the camera (Freddy's down smash), easing in and back out
            var fm = f.move != null && (f.state == FState.ATTACK || f.state == FState.SPECIAL || f.state == FState.AIR_ATTACK) ? def.Move(f.move) : null;
            bool facing = fm != null && fm.faceFrom >= 0 && f.stateFrame >= fm.faceFrom && f.stateFrame <= fm.faceTo;
            faceBlend = Mathf.MoveTowards(faceBlend, facing ? 1 : 0, 0.15f * dtFrames);
            float yawDeg = Mathf.Lerp(turnFrom, to, Mathf.SmoothStep(0, 1, turnBlend));
            yawShown = yawDeg;
            // in a move the body turns further side-on (the clips twist the chest to the camera; this keeps the strike in
            // silhouette along the attack line), in over about 4 frames and back over about 8
            float wantYaw = inMove && !facing && f.IsActive ? -MoveYaw * lastFacing : 0;
            moveYaw = Mathf.Lerp(moveYaw, wantYaw, 1 - Mathf.Pow(wantYaw != 0 ? 0.55f : 0.75f, dtFrames));
            // (an ultimate's call-out: three quarters round to the camera)
            callBlend = Mathf.MoveTowards(callBlend, Calling >= 0 ? 1 : 0, (Calling >= 0 ? 0.2f : 0.14f) * dtFrames);
            float turned = Mathf.Max(Mathf.SmoothStep(0, 1, faceBlend), CallTurn * Mathf.SmoothStep(0, 1, callBlend));
            root.transform.localRotation = Quaternion.Euler(0, Mathf.Lerp(yawDeg + moveYaw, 90, turned), 0);
            if (!float.IsNaN(entranceYaw)) root.transform.localRotation = Quaternion.Euler(0, entranceYaw, 0) * Quaternion.Euler(0, 0, -entrancePitch);
            else if (isModel) root.transform.localRotation = Quaternion.AngleAxis(MotionLean(f, dtFrames), Vector3.forward) * root.transform.localRotation;
            if (isModel) ApplyPivot(turnBlend < 1, dtFrames);
            if (isModel) BootsTurn(f, dtFrames);
            if (f.state == FState.WALK || f.state == FState.DASH || f.state == FState.RUN || f.state == FState.THROW) walkPhase += StepPace(f) * dtFrames;
            if (isModel) UpdateWalkCycle(f, dtFrames);
            if (isModel) StepPush(f, dtFrames);

            float sf = f.hitlag > 0 ? 0 : Mathf.Clamp01(alpha);
            // A tick the fighter sat out (slowed, Po tired, Baymax's flat battery) leaves its frame where it was:
            // hold the in-between already drawn rather than let the pose run back to the start of the frame.
            if (f.stateFrame == heldFrame && f.state == heldState && f.move == heldMove && sf < subFrame) sf = subFrame;
            heldFrame = f.stateFrame; heldState = f.state; heldMove = f.move;
            subFrame = sf;
            if (isModel) DipRestore(); // (the knees' give: FighterView.Steps.cs)
            if (isModel) PostLayersRestore(); // last frame's springs off first (they went on last: FighterView.Layers.cs)
            if (isModel) FaceRestore(); // ...and its expression (FighterView.Face.cs)
            if (isModel) react.Restore(); // last frame's reaction off before the clip poses the bones
            if (isModel) SpreadRestore();
            if (aimUpper != null) { aimUpper.localRotation = aimUpperWas; aimUpper = null; }
            WardRestore();
            if (isModel) ViewBonesRestore();
            CrateRestore();
            if (isModel) Animate(f, time, dtFrames);
            if (isSprite) AnimateSprite(f, time);
            UpdateProps(f, time);
            if (isModel) HideBone(f);
            if (isModel) HideHat(f);
            if (isModel) UpdateEndo(f, time);
            if (bulbBone != null) UpdateBulb(f);
            if (isModel) UpdateMeshSwap(f);
            if (isModel) UpdateTuck(f, dtFrames); // first: a move's stretched bones (WALL-E's arms) go on top of it
            if (isModel) UpdateViewBones(f);
            if (isModel) UpdateReach(f);       // the Move Lab's "where the arm / leg goes" (two-bone IK)
            if (isModel) UpdateStance(f, dtFrames); // ...and its STANCE: every pose that isn't a move
            if (isModel) UpdateNeck(f);
            if (isModel) UpdateLook(f, dtFrames);  // the head toward the nearest rival (FighterView.Layers.cs)
            if (isModel) UpdatePlant(f, dtFrames); // feet that are down stay put
            if (AnchorDrag(f).HasValue) Feel.CombatFeel.Instance?.combatAudio?.Drag(def.id); // (FighterView.Scourge.cs)
            if (isModel) UpdateOffFloor(f); // ...and no hand or foot goes through the floor
            if (isModel) UpdateAirLegs(f, dtFrames); // knees up in the air (FighterView.Layers.cs)
            if (isModel) UpdateHoldBreath(f, time, dtFrames); // breathing while holding a grab
            if (isModel) UpdateArmSpread();
            if (isModel) UpdateFistAim(f, x, y);
            if (isModel) UpdateWard(time);
            if (isModel) UpdateSceneSit(time); // (FighterView.SceneSit.cs)
            if (isModel) UpdateSceneLook(); // (FighterView.SceneLook.cs)
            if (isModel) UpdateTreads(f, dtFrames);
            if (isModel) react.Apply(f, time); // the hit reaction on top of everything that posed the bones
            if (isModel) UpdateFace(f, time, dtFrames); // what their face shows (FighterView.Face.cs)
            if (isModel) UpdateSprings(f, dtFrames); // loose parts (a tail, backpack arms) swinging behind, over everything
            if (isModel) UpdateLooseCloth(f, time, dtFrames); // headbands, sashes, skirts, chains (FighterView.Cloth.cs)
            if (isModel) UpdateCloth(f, dtFrames);
            if (isModel) UpdateTrail(f, dtFrames);
            if (isModel) UpdateCharge(f, dtFrames);
            if (isModel) UpdateChargeRim(f, time); // the rim light pulsing while a smash charges (FighterView.Surge.cs)
            UpdateRope(f);
            KroakusGear(f, partner, time, dtFrames); // chain, tongue, fly (FighterView.Kroakus.cs)
            UpdateGravityRay(f, partner, time);
            UpdateMorph(f, time);
            if (ice.activeSelf != (f.state == FState.FROZEN)) ice.SetActive(f.state == FState.FROZEN);
            if (f.state == FState.FROZEN) ice.transform.localPosition = new Vector3(Mathf.Sin(time * 40 + port) * 0.4f, (float)def.height * 0.52f, 0);
            // Swimming: the body leans head-first along its path (the sim tilts its boxes the same
            // way). Turned in the screen plane, whichever way the fighter faces; smoothed so the
            // lean eases back upright when the move ends.
            lean = Mathf.LerpAngle(lean, (float)f.swimLean * Mathf.Rad2Deg, 1 - Mathf.Pow(0.6f, dtFrames));
            var mvRoll = (f.state == FState.SPECIAL || f.state == FState.ATTACK || f.state == FState.AIR_ATTACK) && f.move != null ? def.Move(f.move) : null;
            var yaw = root.transform.localRotation;
            var leanRot = Mathf.Abs(lean) < 0.05f ? Quaternion.identity : Quaternion.Inverse(yaw) * Quaternion.Euler(0, 0, -lean) * yaw;
            if (moveLean != 0) leanRot *= Quaternion.Inverse(yaw) * Quaternion.Euler(0, 0, -moveLean) * yaw;
            // the hit reaction turns the whole body in the screen plane (stagger, launch tilt, tumbling), and squashes it
            var rollRot = react.Roll == 0 ? Quaternion.identity : Quaternion.Inverse(yaw) * Quaternion.AngleAxis(react.Roll, Vector3.back) * yaw;
            pivot.localRotation = rollRot * leanRot * Quaternion.Euler(0, 0, -Spin(f, time) * Mathf.Rad2Deg);
            // a move that rolls the whole body about the way it faces (MoveDef viewRoll: Cuphead firing his Energy Beam)
            if (mvRoll != null && f.stateFrame >= mvRoll.rollFrom && f.stateFrame <= mvRoll.rollTo && mvRoll.rollTo > mvRoll.rollFrom)
            {
                float u = (f.stateFrame - mvRoll.rollFrom + Mathf.Clamp01(alpha)) / (float)(mvRoll.rollTo - mvRoll.rollFrom);
                pivot.localRotation *= Quaternion.AngleAxis((float)mvRoll.rollTurns * 360 * u, Vector3.right);
            }
            // a move that somersaults the whole body in the screen plane about its middle (MoveDef viewFlip: + backwards)
            if (mvRoll != null && mvRoll.flipTo > mvRoll.flipFrom && f.stateFrame >= mvRoll.flipFrom && f.stateFrame <= mvRoll.flipTo)
            {
                float u = Mathf.Clamp01((f.stateFrame - mvRoll.flipFrom + Mathf.Clamp01(alpha)) / (float)(mvRoll.flipTo - mvRoll.flipFrom));
                u = u * u * (3 - 2 * u);
                pivot.localRotation = Quaternion.Inverse(yaw) * Quaternion.AngleAxis(-(float)mvRoll.flipTurns * 360 * u * f.facing, Vector3.back) * yaw * pivot.localRotation;
            }
            // the double jump's front flip (a profile's djumpFlip): over its first 22 frames, fast in the middle, the knees
            // pulled in by the air-leg layer meanwhile
            if (djumpFlip)
            {
                // a jump used while already airborne (the frame before was AIR, not the squat): a double jump
                if (f.grounded || !f.IsActive) djumpsSeen = f.jumpsUsed;
                else if (f.jumpsUsed > djumpsSeen)
                {
                    djumpsSeen = f.jumpsUsed;
                    if (wasAirborne && f.state == FState.AIR && f.vy > 0.5) djumpFlipT = 0;
                }
                wasAirborne = f.state == FState.AIR && !f.grounded;
                if (djumpFlipT >= 0)
                {
                    djumpFlipT += dtFrames;
                    if (djumpFlipT >= DjumpFlipFrames) { djumpFlipT = -1; djumpFlipDeg = 0; djumpFlipSettle = false; }
                    else if (f.state != FState.AIR) { djumpFlipT = -1; djumpFlipSettle = djumpFlipDeg > 0.5f; } // cut short: ease upright
                    else
                    {
                        float u = djumpFlipT / DjumpFlipFrames;
                        djumpFlipDeg = 360f * u * u * (3 - 2 * u);
                    }
                }
                // an aerial, dodge or hit mid-flip: the body rolls on to upright (or back, if under halfway) over about
                // 5 frames, never in one
                if (djumpFlipSettle)
                {
                    float upright = djumpFlipDeg >= 180f ? 360f : 0f;
                    djumpFlipDeg = Mathf.Lerp(djumpFlipDeg, upright, 1 - Mathf.Pow(0.45f, dtFrames));
                    if (Mathf.Abs(djumpFlipDeg - upright) < 1.5f || f.grounded) { djumpFlipDeg = 0; djumpFlipSettle = false; }
                }
                if (djumpFlipT < 0 && !djumpFlipSettle) djumpFlipDeg = 0;
                if (djumpFlipDeg != 0)
                    pivot.localRotation = Quaternion.Inverse(yaw) * Quaternion.AngleAxis(djumpFlipDeg * f.facing, Vector3.back) * yaw * pivot.localRotation;
            }
            holder.localScale = react.Squash;
            // held upside down by the feet (Freddy's down throw)
            if ((f.state == FState.THROWN || f.state == FState.GRABBED) && f.heldPose == "upsideDown") pivot.localRotation *= Quaternion.Euler(0, 0, 180);
            // rolled round with whoever holds them (Cuphead's down and back throws): their head toward him, feet out
            if (f.state == FState.THROWN && f.heldPose == "orbit" && partner != null)
            {
                var pdef = GameData.Character(partner);
                float dx = (float)(f.x - partner.x), dy = (float)(f.y + def.height * 0.5 - (partner.y + pdef.height * 0.45));
                float ang = Mathf.Atan2(dx, -dy) * Mathf.Rad2Deg; // 0: straight below him (upright), 180: straight above (upside down)
                pivot.localRotation = Quaternion.Inverse(yaw) * Quaternion.Euler(0, 0, ang) * yaw;
            }
            if (tipped != 0) pivot.localRotation = Quaternion.Inverse(yaw) * Quaternion.Euler(0, 0, -tipped * f.facing) * yaw;
            // swung round by the arms (Baymax's back throw): lying out flat, head to whoever swings them, feet flying out
            if (f.state == FState.THROWN && f.heldPose == "swung" && partner != null)
            {
                float out_ = f.x >= partner.x ? 1 : -1;
                pivot.localRotation = Quaternion.Inverse(yaw) * Quaternion.Euler(0, 0, 90 * out_) * yaw;
            }
            if (isModel && !rig.states.ContainsKey("lie") && (f.state == FState.KNOCKDOWN || f.state == FState.DOWN_WAIT))
                pivot.localRotation = Quaternion.Euler(0, 0, 90);
            InTheCrate(f, partner, time); // head down on Briggs's back (FighterView.Briggs.cs)
            OutOfHisMouth(f, partner, alpha); // (spat out by Finn: FighterView.Finn.cs)

            // Flashes.
            Color emission = Color.black;
            bool blink = Mathf.FloorToInt(time * 20) % 2 == 0;
            struckFor = f.hitlag > 0 && f.pendingLaunch != null ? struckFor + dtFrames : 0;
            var mv = f.move != null ? def.Move(f.move) : null;
            if (Calling >= 0 || def.kroakus != null && f.state == FState.SPECIAL && f.move == def.kroakus.cutsMove) emission = Color.black; // (their moment: in their own colours)
            else if (f.mateLock) emission = new Color(0.35f, 0.2f, 0.6f) * (0.7f + 0.3f * Mathf.Sin(Time.unscaledTime * 5)); // Checkmate: a violet hold
            else if (f.invincible > 0 && blink) emission = new Color(0.5f, 0.5f, 0.5f);
            else if (f.intangible > 0 || f.iframe) emission = new Color(0.22f, 0.28f, 0.34f) * (def.cairn != null ? 0.3f : 1); // a cool tint: still reads as safe, but the pose shows through
            // charging: one short gold flash as the charge starts, then the rim light carries it (UpdateChargeRim), not a
            // whole-body blink that hides the pose
            else if (f.charging && f.chargeFrames < 5) emission = new Color(0.35f, 0.27f, 0.05f) * (1 - f.chargeFrames / 5f);
            else if (f.state == FState.SPECIAL && mv != null && mv.armorFrom.HasValue && f.stateFrame >= mv.armorFrom && f.stateFrame <= mv.armorTo) emission = def.cairn != null ? CairnShine * 0.6f : def.kurenai != null ? new Color(0.5f, 0.02f, 0.05f) : new Color(0.6f, 0.25f, 0.05f);
            else if (f.hitlag > 0 && f.pendingLaunch != null) emission = Color.white * Mathf.Lerp(0.3f, 0, (struckFor - 2) / 3f); // (two frames, then gone: the freeze shows their face, not a white shape)
            else if (f.kneel) emission = EffectsView.GrudgePink * (0.18f + 0.18f * Mathf.Sin(time * 16));
            else if (f.shrug > 0 && f.armorHits > 0) emission = EffectsView.GrudgePink * (0.28f + 0.14f * Mathf.Sin(time * (f.shrug < 60 ? 24 : 7))); // Grudge shrugging it off (quicker as it wears off)
            else if (f.honeySlow > 0) emission = new Color(0.34f, 0.17f, 0.01f); // covered in her honey
            else if (def.kurenai != null && f.spiritLeft > 0) emission = new Color(0.30f, 0.015f, 0.035f) * (0.75f + 0.25f * Mathf.Sin(time * (f.spiritLeft < 120 ? 24 : 5))); // Kurenai's spirit fire: a low red glow, flickering before it goes out
            else if (f.armorHits > 0) emission = new Color(0.3f, 0.2f, 0.5f) * (0.55f + 0.45f * Mathf.Sin(time * 6)); // Baymax's armour up: a purple glow until a hit uses it
            else if ((f.state == FState.SHIELD || f.state == FState.SHIELD_STUN) && f.shieldHP < Mech.SHIELD_MAX * 0.4)
            {
                // The fighter pulses red too as the shield nears breaking.
                float danger = 1 - (float)(f.shieldHP / (Mech.SHIELD_MAX * 0.4));
                emission = new Color(0.55f, 0.08f, 0.1f) * (0.35f + 0.65f * danger) * (0.6f + 0.4f * Mathf.Sin(time * (8 + danger * 10)));
            }
            else if (f.state == FState.SHIELD_STUN) emission = new Color(0.25f, 0.25f, 0.3f);
            // a blink (Blink): on for the first half of each beat, over everything else
            if (blinkLeft > 0)
            {
                float beat = blinkFrames / blinkTimes, into = blinkFrames - blinkLeft;
                if (into % beat < beat * 0.5f) emission = blinkColor;
                blinkLeft = Mathf.Max(0, blinkLeft - dtFrames);
            }
            // frosted over in Frozone's grip (his forward throw): icy blue, more and more, until the ice shatters
            float frost = 0;
            if (f.state == FState.THROWN && partner != null && partner.state == FState.THROW && partner.move != null)
            {
                var frostMv = GameData.Character(partner).Move(partner.move);
                if (frostMv != null && frostMv.frostTo > frostMv.frostFrom)
                    frost = Mathf.Clamp01((partner.stateFrame - frostMv.frostFrom) / (float)(frostMv.frostTo - frostMv.frostFrom));
            }
            if (frost > 0) emission += new Color(0.16f, 0.3f, 0.42f) * frost;
            float dim = f.state == FState.FALL_SPECIAL ? 0.5f : SimWorld.Tired(f, def) || SimWorld.Flat(f, def) ? 0.8f : 1; // Po tired, Baymax flat: a bit washed out
            // Fur follows a smoothed velocity, so it settles instead of snapping.
            var vel = new Vector3((float)(f.x - f.prevX), (float)(f.y - f.prevY), 0);
            furVel = Vector3.Lerp(furVel, vel, 1 - Mathf.Pow(0.85f, dtFrames));
            if (frost > 0 || frosted)
            {
                var sig = tint ?? Mats.Hex(def.modelColor);
                foreach (var m in mats)
                {
                    m.SetColor("_Tint", Color.Lerp(sig, new Color(0.62f, 0.86f, 1f), frost));
                    m.SetFloat("_TintAmt", Mathf.Lerp(tintAmt, 0.85f, frost));
                }
                frosted = frost > 0;
            }
            if (skinPick?.table == SkinTable.Static) // (a copy: it flickers, now and then almost out)
            {
                float n = Mathf.PerlinNoise(time * 11, port * 3.7f), cut = Mathf.PerlinNoise(time * 2.3f, port * 9.1f + 40);
                emission += new Color(0.36f, 0.16f, 0.62f) * (0.10f + 0.30f * n * n) + (cut > 0.74f ? new Color(0.30f, 0.55f, 0.75f) * (0.6f * Mathf.Repeat(time * 17, 1)) : Color.black);
            }
            UpdateFlow(); // a look that keeps changing colour, before the glows that borrow the rim light (FighterView.Flow.cs)
            UpdateFinnGlow(f, time, dtFrames); // Finn's gills and spots (FighterView.Finn.cs)
            emission += CairnGlow(f, time); // Full Plating (FighterView.Cairn.cs)
            emission += SurgeGlow(f, time); // a full Surge Meter: the colours (FighterView.Surge.cs)
            foreach (var m in mats)
            {
                m.SetColor("_Emission", emission);
                m.SetFloat("_Dim", dim * shade);
                if (furAmt > 0) m.SetVector("_FurVel", furVel);
            }

            tag.transform.localPosition = TagSpot(x, y + (float)def.height + 3, dtFrames);
            // Shield bubble: the size of the sim's shield (shrinking as it wears down), in the player's colour (UpdateShield).
            // (the art pack's hexagon bubble replaces it when it's there: EffectsView.Moves.cs, UpdateMoveLoops)
            bool shielding = f.state == FState.SHIELD || f.state == FState.SHIELD_STUN;
            shield.SetActive(shielding && !EffectsView.HasSheet("shield-bubble"));
            if (shielding) UpdateShield(f, x, y, time, dtFrames);
            else
            {
                shieldAge = -1;
                chipAge = 99;
                staticK = 0;
            }
            // Dizzy stars circling the head: from the moment a shield breaks (they burst up out of the head as the body
            // flips up into the air) to the end of the stun.
            bool dizzy = (f.state == FState.DIZZY && !f.passedOut) || f.state == FState.SHIELD_BREAK;
            UpdateSleep(f, x, y, time);
            UpdateBarrier(f, x, y, time);
            UpdateCharge(f, x, y, time);
            UpdatePsychic(f, false, dtFrames);
            if (dizzy && f.loveStun != loveShown) // stunned in love (Naruto's Sexy Jutsu): pink hearts instead of stars
            {
                loveShown = f.loveStun;
                for (int i = 0; i < stars.Length; i++)
                {
                    stars[i].GetComponent<MeshFilter>().sharedMesh = loveShown ? EffectsView.HeartMesh() : EffectsView.Star5Mesh();
                    stars[i].GetComponent<MeshRenderer>().sharedMaterial.SetColor("_Color", loveShown ? new Color(1f, 0.35f, 0.6f) : new Color(1f, 0.9f, 0.3f));
                    starTrails[i].startColor = loveShown ? new Color(1f, 0.45f, 0.75f, 0.8f) : new Color(1f, 0.62f, 0.12f, 0.9f);
                    starTrails[i].endColor = loveShown ? new Color(1f, 0.4f, 0.7f, 0f) : new Color(1f, 0.35f, 0.05f, 0f);
                }
            }
            starAge = dizzy ? (starAge < 0 ? 0 : starAge + dtFrames) : -1;
            // plain dizzy stars are the art pack's sheet (EffectsView.Moves.cs, UpdateMoveLoops); only the hearts stay 3D here
            if (!f.loveStun) dizzy = false;
            for (int i = 0; i < stars.Length; i++)
            {
                if (stars[i].activeSelf != dizzy)
                {
                    stars[i].SetActive(dizzy);
                    starTrails[i].Clear();
                }
                starTrails[i].emitting = dizzy && starAge > 1;
                if (!dizzy) continue;
                // bursting up out of the head over the first 12 frames, flipping over as they go, then circling
                float pop = Mathf.Clamp01(starAge / 12f), ease = 1 - (1 - pop) * (1 - pop) * (1 - pop);
                float a = time * 4 + i * Mathf.PI * 2 / stars.Length;
                float rr = (float)def.height * 0.24f * (0.15f + 0.85f * ease) * (1 + 0.15f * Mathf.Sin(pop * Mathf.PI));
                float hy = y + (float)def.height * Mathf.Lerp(0.75f, 1.05f, ease) + Mathf.Sin(a * 2) * 1.5f;
                stars[i].transform.localPosition = new Vector3(x + Mathf.Cos(a) * rr, hy, -Mathf.Sin(a) * rr);
                stars[i].transform.localRotation = Quaternion.Euler(0, (1 - ease) * 360, time * 200 + i * 40);
                stars[i].transform.localScale = Vector3.one * (float)def.height * 0.075f * (0.4f + 0.6f * ease);
                starTrails[i].startWidth = (float)def.height * 0.07f;
                starTrails[i].endWidth = 0;
            }
            // (the art pack's hovering pad replaces it when it's there: EffectsView.Moves.cs, UpdateMoveLoops)
            plat.SetActive(f.state == FState.RESPAWN && !EffectsView.HasSheet("respawn-pad"));
            if (f.state == FState.RESPAWN) plat.transform.localPosition = new Vector3(x, y - 0.6f, 0);
            if (puppet)
            {
                tag.gameObject.SetActive(false);
                shield.SetActive(false);
                plat.SetActive(false);
                foreach (var st in stars) st.SetActive(false);
            }
        }

        // Cross-fade length (frames) by kind of change: snappy into attacks and
        // hits, softer between movement states and when recovering from a move.
        // How many frames each change of clip cross-fades over: strikes, hits and take-offs almost at once; touching down,
        // starting to run, turning, braking a little longer; settling back into a stance longest. A fighter's profile
        // "blends" overrides any of them as "from>to" (a key, "move:*" for any move, "*" for anything).
        // --- Motion lean -------------------------------------------------------------------------------------
        // The body tips into its motion about the feet while it moves freely (never in a move, a hit or hitlag): forward
        // as it speeds up and runs, back as it brakes, with its drift in the air; sprung, so it settles with a little
        // give instead of snapping. Degrees about the camera's axis (positive tips the head to -x).
        float leanDeg, leanVel, lastVx;
        const float LeanMax = 9f, LeanRun = 3.2f, LeanAccel = 26f, LeanAir = 2.2f, LeanStiff = 0.05f, LeanDamp = 0.42f;

        float MotionLean(Fighter f, float dtFrames)
        {
            float vx = (float)(f.x - f.prevX);
            float ax = dtFrames > 0 ? vx - lastVx : 0;
            lastVx = vx;
            float want = 0;
            if (f.hitlag == 0 && CalmState(f.state) && f.state != FState.SHIELD && f.state != FState.CROUCH)
            {
                float tip = f.grounded ? vx * LeanRun + ax * LeanAccel : vx * LeanAir;
                want = -Mathf.Clamp(tip, -LeanMax, LeanMax) * Gait.lean;
            }
            // a damped spring toward it (stable at any frame rate: stepped in at most one-frame pieces)
            for (float left = dtFrames; left > 0; left -= 1)
            {
                float k = Mathf.Min(1, left);
                leanVel += ((want - leanDeg) * LeanStiff - leanVel * LeanDamp) * k;
                leanDeg += leanVel * k;
            }
            if (float.IsNaN(leanDeg)) { leanDeg = 0; leanVel = 0; }
            return leanDeg;
        }

        float TransitionFrames(string from, string to)
        {
            if (to == null) return 6;
            // a move's own ease in / out (MoveDef.swing.blendIn / blendOut)
            if (to.StartsWith("move:") && moveSwings.TryGetValue(to, out var si) && si != null && si.blendIn >= 0) return Mathf.Max(1, si.blendIn);
            if (from != null && from.StartsWith("move:") && moveSwings.TryGetValue(from, out var so) && so != null && so.blendOut >= 0) return Mathf.Max(1, so.blendOut);
            if (to.StartsWith("land")) to = "land"; // (an aerial's own landing, a helpless one: blended like any landing)
            if (from != null && from.StartsWith("land")) from = "land";
            string fr = from ?? "";
            string fk = fr.StartsWith("move:") ? "move:*" : fr, tk = to.StartsWith("move:") ? "move:*" : to;
            if (blends.Count > 0)
                foreach (var k in new[] { fk + ">" + tk, "*>" + tk, fk + ">*" })
                    if (blends.TryGetValue(k, out float v)) return Mathf.Max(1, v);
            if (to.StartsWith("move:")) return fr.StartsWith("move:") ? 3 : 2; // (short: a first box can be out on frame 2-3)
            if (to == "hitHeavy" || to == "launch") return 4;            // flinch -> launch pose
            if (to.StartsWith("hit")) return 4;                          // into the pain pose over the hitstop (Smash: about 4 frames)
            if (to == "shieldHit") return 2;
            if (fr == "hitHeavy" || fr == "launch") return 8;            // launch -> tumble / fall: eases over
            switch (to)
            {
                case "jumpSquat": return 2;                                // the take-off shows at once
                case "land": return fr.StartsWith("move:") ? 2 : 3;        // touching down (out of an aerial: its landing)
                case "airArc": case "air": case "fall":                    // off the ground (after the push-off), out of an air jump or an aerial
                    return fr == "jumpSquat" ? 6 : fr == "djump" ? 8 : fr.StartsWith("move:") ? 6 : 6;
                case "djump": return 2;
                case "runStart": return 4;
                case "initialDash": case "dashTurn": return 2;            // the dash shows at once
                case "shieldOn": case "crouchUp": return 2;
                case "shield": return fr == "shieldOn" ? 2 : 6;
                case "turn": return 3;
                case "skid": return 5;
                case "runTurn": return 4;
                case "walk": case "run": case "dash":                      // held movement flowing on out of a landing / turn / stop
                    return DashKey(fr) ? 3 : fr == "land" || fr == "runStart" || fr == "turn" ? 6 : fr == "skid" || fr == "runTurn" ? 7 : 8;
                case "idle": return fr == "skid" ? 11 : fr == "turn" ? 7 : fr == "land" ? 8 : fr.StartsWith("move:") ? 10 : 9;
            }
            if (fr.StartsWith("move:")) return 11;
            return 9;
        }

        // A move's feel (MoveDef.swing) by its clip key, for its ease in / out; this frame's smoothing.
        readonly Dictionary<string, SwingSpec> moveSwings = new Dictionary<string, SwingSpec>();
        float selSmooth;
        readonly Dictionary<Transform, (Vector3 p, Quaternion r)> smoothA = new Dictionary<Transform, (Vector3, Quaternion)>(), smoothB = new Dictionary<Transform, (Vector3, Quaternion)>();

        // The clip at time t; a move with smoothing averages it with its own moments either side (softening a jerky swing).
        GlbClip appliedClip; // the clip posed last and where in it (FighterView.Studio.cs CustomGrip)
        float appliedT;

        void ApplyClip(GlbClip c, float t)
        {
            appliedClip = c;
            appliedT = t;
            if (selSmooth <= 0.001f || curKey == null || !curKey.StartsWith("move:")) { c.Apply(bones, t); return; }
            float s = Mathf.Clamp01(selSmooth) * 0.07f;
            c.Apply(bones, Mathf.Max(0, t - s));
            smoothA.Clear();
            foreach (var b in bones.Values) if (b != null) smoothA[b] = (b.localPosition, b.localRotation);
            c.Apply(bones, Mathf.Min(c.duration, t + s));
            smoothB.Clear();
            foreach (var b in bones.Values) if (b != null) smoothB[b] = (b.localPosition, b.localRotation);
            c.Apply(bones, t);
            foreach (var kv in smoothA)
            {
                var b = kv.Key;
                if (!smoothB.TryGetValue(b, out var bb)) continue;
                b.localRotation = Quaternion.Slerp(b.localRotation, Quaternion.Slerp(kv.Value.r, bb.r, 0.5f), 0.5f);
                b.localPosition = Vector3.Lerp(b.localPosition, Vector3.Lerp(kv.Value.p, bb.p, 0.5f), 0.5f);
            }
        }

        // --- Dead blending: a change of clip keeps the old pose moving ---------------------------------------------------
        // Each frame, how fast every bone was turning and moving on screen (per sim frame). When the clip changes, the pose
        // it blends from is not frozen: it carries on the way it was going, slowing to a stop (over `blendTau` frames), while
        // the new clip fades in. So a swing, a stride or a fall flows into what comes next instead of stopping dead and
        // sliding over. (Smash's rule kept: attacks and hits still take over within a few frames: TransitionFrames.)
        readonly Dictionary<Transform, (Vector3 p, Quaternion r)> lastSeen = new Dictionary<Transform, (Vector3, Quaternion)>();
        readonly Dictionary<Transform, (Vector3 pv, Vector3 rv)> boneVel = new Dictionary<Transform, (Vector3, Vector3)>();
        readonly Dictionary<Transform, (Vector3 pv, Vector3 rv)> blendVel = new Dictionary<Transform, (Vector3, Vector3)>();
        float blendAge, blendTau = 3;
        bool blendLogPending;
        string blendFromKey;
        const float MaxCarryRad = 0.35f;  // the most a carried-on bone turns past where it was (about 20 degrees: the fur tears past more)
        readonly List<Transform> boneList = new List<Transform>(); // each bone once (`bones` holds most under two names)
        // The latest clip change of each port, for the debug overlay (the 2 key): from > to, fade, the biggest pose gap
        // it bridged and the fastest turn it carried on.
        public static readonly string[] MotionLog = new string[8];

        void TrackBoneVelocity(float dtFrames)
        {
            bool step = dtFrames > 0.01f;
            if (boneList.Count == 0)
            {
                var seen = new HashSet<Transform>();
                foreach (var b in bones.Values) if (b != null && seen.Add(b)) boneList.Add(b);
            }
            foreach (var t in boneList)
            {
                if (t == null) continue;
                var p = t.localPosition;
                var r = t.localRotation;
                if (step && lastSeen.TryGetValue(t, out var was))
                {
                    var dq = r * Quaternion.Inverse(was.r);
                    if (dq.w < 0) dq = new Quaternion(-dq.x, -dq.y, -dq.z, -dq.w);
                    dq.ToAngleAxis(out float deg, out var axis);
                    if (float.IsNaN(axis.x) || deg < 1e-4f) axis = Vector3.zero;
                    var rv = Vector3.ClampMagnitude(axis * (deg * Mathf.Deg2Rad / dtFrames), 0.6f);
                    var pv = Vector3.ClampMagnitude((p - was.p) / dtFrames, 0.05f);
                    boneVel[t] = (pv, rv);
                    TrackRawVelocity(t, was.r, r, dtFrames); // (the Frame Lab's motion log: FighterView.FrameLab.cs)
                }
                else if (step || !boneVel.ContainsKey(t)) boneVel[t] = (Vector3.zero, Vector3.zero);
                lastSeen[t] = (p, r);
            }
        }

        // The blended-from pose of bone t, carried on along its velocity for blendAge frames (slowing to a stop).
        (Vector3 p, Quaternion r) Carried(Transform t, (Vector3 p, Quaternion r, Vector3 s) from)
        {
            if (!blendVel.TryGetValue(t, out var v)) return (from.p, from.r);
            float k = blendTau * (1 - Mathf.Exp(-blendAge / Mathf.Max(0.5f, blendTau)));
            var turn = Vector3.ClampMagnitude(v.rv * k, MaxCarryRad);
            float ang = turn.magnitude;
            var r = ang > 1e-5f ? Quaternion.AngleAxis(ang * Mathf.Rad2Deg, turn / ang) * from.r : from.r;
            return (from.p + v.pv * k, r);
        }

        void Animate(Fighter f, float time, float dtFrames)
        {
            selSmooth = 0;
            TrackBoneVelocity(dtFrames);
            var sel = Pick(f, time);
            SyncCycle(ref sel);
            var clip = sel.clip != null ? ClipOf(sel.clip) : null;
            // hit again while flinching: the flinch starts over from the pose it's in (a quick blend, never a snap back)
            bool rehit = react.Serial != reactSerial && f.state == FState.HITSTUN && sel.key == curKey;
            reactSerial = react.Serial;
            // the same clip starting over (the same move again, a dash-dance's run start, a second landing, a new turn): a quick
            // blend from where it was, not a jump back to its first frame
            bool replay = sel.key == curKey && !sel.loop && !sel.cycles && sel.value < lastSelValue - 0.25f;
            if (clip != curClip || (sel.key != curKey && sel.key.StartsWith("move:")) || rehit || replay)
            {
                // Blend from whatever is on screen right now (even mid-blend), so
                // interrupted transitions never pop.
                blendFrom.Clear();
                foreach (var t in bones.Values) blendFrom[t] = (t.localPosition, t.localRotation, t.localScale);
                // the root bone's parent as the old clip had it: the hips keep their across motion in the pose we blend
                // from, and the rule below takes the blended across off again (else the fade would take it off twice)
                if (rootParent != null && blendFrom.TryGetValue(rootParent, out var rpf)) blendFrom[rootParent] = (rpf.Item1 + rootShift, rpf.Item2, rpf.Item3);
                // the view just snapped round after a run-turn clip: turn the pose we blend
                // from back by the same angle, so the body stays where it was on screen
                if (snapTurn != 0 && rootBone != null && blendFrom.TryGetValue(rootBone, out var rb))
                {
                    var up = rootBone.parent.InverseTransformDirection(Vector3.up);
                    blendFrom[rootBone] = (rb.Item1, Quaternion.AngleAxis(-snapTurn, up) * rb.Item2, rb.Item3);
                }
                fadeLen = rehit || replay ? 3 : showFade >= 0 && sel.key.StartsWith("show:") ? Mathf.Max(0.01f, showFade) : TransitionFrames(curKey, sel.key);
                fade = curClip != null ? 0 : 1;
                curClip = clip;
                // what the old pose carries on with: its motion as it was, but not into a fresh hit's pain pose (that snaps)
                blendVel.Clear();
                if (!rehit && !(sel.key.StartsWith("hit") && f.hitlag > 0))
                    foreach (var t in blendFrom.Keys) if (boneVel.TryGetValue(t, out var bv)) blendVel[t] = bv;
                if (rootParent != null) blendVel.Remove(rootParent); // (its on-screen motion is mostly the shift, which the hips' own carry repeats)
                blendAge = 0;
                blendTau = Mathf.Clamp(fadeLen * 0.45f, 1.2f, 5f);
                blendLogPending = true;
                blendFromKey = curKey;
            }
            curKey = sel.key;
            lastLoco = sel.key;
            lastSelValue = sel.value;
            snapTurn = 0;
            fade = Mathf.Min(1, fade + dtFrames / fadeLen);
            blendAge += dtFrames;
            if (curClip != null)
            {
                float d = Mathf.Max(0.0001f, curClip.duration);
                if (rig.hold.TryGetValue(sel.key, out float h)) curTime = h * d * 0.999f;
                else if (sel.cycles) curTime = Mathf.Repeat(sel.value, 1) * d;
                else if (sel.loop) curTime = Mathf.Repeat(sel.value, d);
                else curTime = Mathf.Clamp01(sel.value) * d * 0.999f;
            }

            // (a clip that doesn't key the root bone's parent finds it at rest, not at last frame's shift)
            if (rootParent != null && curClip != null) rootParent.localPosition = rootParentRest;
            if (curClip != null && fade < 1)
            {
                ApplyClip(curClip, curTime);
                WalkSlowBlend(sel.key, sel.value);
                MeasureBreak(dtFrames);
                if (blendLogPending) LogBlend(f, sel.key);
                float w = Mathf.SmoothStep(0, 1, fade);
                foreach (var kv in blendFrom)
                {
                    var t = kv.Key;
                    var c = Carried(t, kv.Value);
                    t.localPosition = Vector3.Lerp(c.p, t.localPosition, w);
                    t.localRotation = Quaternion.Slerp(c.r, t.localRotation, w);
                    t.localScale = Vector3.Lerp(kv.Value.Item3, t.localScale, w);
                }
            }
            else if (curClip != null) { ApplyClip(curClip, curTime); WalkSlowBlend(sel.key, sel.value); MeasureBreak(dtFrames); }
            else if (limbs.Count > 0)
            {
                // Kenney-style rigs: restore the rest pose, then drive limbs procedurally.
                foreach (var kv in limbRest) limbs[kv.Key].localRotation = kv.Value;
            }
            // the root bone keeps only the clip's rise and fall (along the parent's up axis); the sim moves the fighter across.
            // Its across motion comes off its parent, so the whole skeleton moves back together: bones beside the hips (Koko's
            // blasters and ammo clips hang off the rig root, not the body) stay where the body puts them.
            RootRule(curClip != null, curKey);
            LightClaws(f, time, dtFrames); // (Grudge's tiers: FighterView.Grudge.cs)
            WearGoggles(f, dtFrames); // (Kaiser in recon: FighterView.Recon.cs)
            ScourgeLook(f, time, dtFrames); // (his anchor's glow, his camouflage: FighterView.Scourge.cs)
            CairnLook(f, dtFrames); // (his crystals, as tall as his bar is full: FighterView.Cairn.cs)
            MaverickLook(f, dtFrames); // (the bombs left on his crate, his map: FighterView.Maverick.cs)
            KurenaiLook(f, dtFrames); // (her copies, the trail of her fire: FighterView.Kurenai.cs)
            JackpotLook(f, sel.clip, dtFrames); // (what the slot machine paid, in his hand: FighterView.Jackpot.cs)
            MoranaLook(f, dtFrames); // (her mask, on or off: FighterView.Morana.cs)

            if (limbs.Count > 0 && (curClip == null || sel.key.StartsWith("move")))
            {
                var m = f.move != null ? def.Move(f.move) : null;
                float t = PoseT(f, m, out var p);
                if (p != null)
                {
                    SetLimb("armF", Blend(p, 0, t));
                    SetLimb("armB", Blend(p, 1, t));
                    SetLimb("legF", Blend(p, 2, t));
                    SetLimb("legB", Blend(p, 3, t));
                }
            }
        }

        // The clip change just made, for the debug overlay: the biggest gap between the pose it left and the new clip's,
        // and the fastest turn it carries on (degrees per frame).
        void LogBlend(Fighter f, string to)
        {
            blendLogPending = false;
            float gap = 0, carry = 0;
            string gapBone = "";
            foreach (var kv in blendFrom)
            {
                if (kv.Key == null) continue;
                float g = Quaternion.Angle(kv.Value.Item2, kv.Key.localRotation);
                if (g > gap) { gap = g; gapBone = kv.Key.name; }
                if (blendVel.TryGetValue(kv.Key, out var v)) carry = Mathf.Max(carry, v.rv.magnitude * Mathf.Rad2Deg);
            }
            string line = $"{blendFromKey ?? "-"} > {to}  fade {fadeLen:0.#}f  gap {gap:0}\u00b0 ({gapBone})  carry {carry:0}\u00b0/f";
            MotionLog[port % MotionLog.Length] = $"P{port + 1} anim {line}";
            HistoryAdd(line); // (the Frame Lab's motion log, with its velocity break: FighterView.FrameLab.cs)
        }

        void SetLimb(string key, float angle)
        {
            if (limbs.TryGetValue(key, out var t)) t.localRotation = limbRest[key] * Quaternion.Euler(-angle * Mathf.Rad2Deg, 0, 0);
        }

        // Po passed out: a "Z z" floating up off his head.
        TextMesh zzz;
        void UpdateSleep(Fighter f, float x, float y, float time)
        {
            bool on = f.passedOut && f.state == FState.DIZZY && !puppet;
            if (!on) { if (zzz != null && zzz.gameObject.activeSelf) zzz.gameObject.SetActive(false); return; }
            if (zzz == null)
            {
                var go = new GameObject("Zzz P" + (port + 1));
                go.transform.SetParent(root.transform.parent, false);
                zzz = go.AddComponent<TextMesh>();
                zzz.text = "Z z";
                zzz.color = Color.white;
                zzz.anchor = TextAnchor.LowerCenter;
                zzz.fontSize = 48;
                zzz.characterSize = 0.4f;
                zzz.fontStyle = FontStyle.Bold;
                var font = BuiltinFont();
                if (font != null) { zzz.font = font; go.GetComponent<MeshRenderer>().sharedMaterial = font.material; }
            }
            zzz.gameObject.SetActive(true);
            float u = Mathf.Repeat(time * 0.6f, 1);
            zzz.transform.localPosition = new Vector3(x + 4 + u * 6, y + (float)def.height * 0.45f + u * 10, -2);
            zzz.color = new Color(1, 1, 1, 1 - u * 0.8f);
            zzz.transform.localScale = Vector3.one * (0.7f + u * 0.6f);
        }

        // Buzz's gadget shield: a see-through blue bubble round him, flickering as it runs out or wears thin.
        GameObject barrier;
        Material barrierMat;
        void UpdateBarrier(Fighter f, float x, float y, float time)
        {
            bool on = f.barrier > 0 && !puppet;
            if (!on) { if (barrier != null && barrier.activeSelf) barrier.SetActive(false); return; }
            if (barrier == null)
            {
                var bubble = Shader.Find("BrawlCircuit/Bubble");
                barrierMat = bubble != null ? new Material(bubble) : Mats.Unlit(new Color(0.4f, 0.85f, 1f, 0.3f));
                barrier = Mats.Primitive(PrimitiveType.Sphere, root.transform.parent, barrierMat);
            }
            barrier.SetActive(true);
            float r = (float)def.height * 0.62f;
            barrier.transform.localScale = Vector3.one * r * 2;
            barrier.transform.localPosition = new Vector3(x, y + (float)def.height * 0.5f, 0);
            bool fading = f.barrier < 60 || f.barrierHP < 6;
            float a = fading && Mathf.Sin(time * 30) > 0 ? 0.12f : 0.3f;
            barrierMat.SetColor("_Color", new Color(0.35f, 0.85f, 1f, a));
        }

        // Baymax recharging (his neutral special): a faint green cylinder of light round him, lightning bolt symbols
        // drifting up it, while the recharge runs (fading in and out at its ends).
        GameObject chargeField;
        Material chargeMat, boltMat;
        readonly List<Transform> bolts = new List<Transform>();
        static Mesh boltMesh;

        static Mesh BoltMesh()
        {
            if (boltMesh != null) return boltMesh;
            // a lightning bolt: two slanted wedges, overlapping at the middle (1 tall)
            var v = new[]
            {
                new Vector3(0.2f, 0.5f), new Vector3(-0.2f, -0.04f), new Vector3(0.06f, -0.04f),
                new Vector3(-0.06f, 0.04f), new Vector3(0.2f, 0.04f), new Vector3(-0.2f, -0.5f),
            };
            boltMesh = new Mesh { vertices = v, triangles = new[] { 0, 1, 2, 3, 4, 5 } };
            boltMesh.RecalculateBounds();
            return boltMesh;
        }

        void UpdateCharge(Fighter f, float x, float y, float time)
        {
            var mv = f.state == FState.SPECIAL && f.move != null ? def.Move(f.move) : null;
            float k = 0;
            if (mv != null && mv.rechargeFrom >= 0 && !puppet)
            {
                float fr = f.stateFrame + subFrame;
                k = Mathf.Clamp01(Mathf.Min((fr - mv.rechargeFrom + 4) / 6f, (mv.rechargeTo + 8 - fr) / 8f));
            }
            if (k <= 0) { if (chargeField != null && chargeField.activeSelf) chargeField.SetActive(false); return; }
            if (chargeField == null)
            {
                chargeField = new GameObject("Charge field");
                chargeField.transform.SetParent(root.transform.parent, false);
                chargeMat = Mats.Unlit(new Color(0.45f, 1f, 0.55f, 0.1f), true);
                var tube = Mats.Primitive(PrimitiveType.Cylinder, chargeField.transform, chargeMat);
                tube.name = "tube";
                boltMat = Mats.Unlit(new Color(0.55f, 1f, 0.6f, 0.5f), true);
                for (int i = 0; i < 7; i++)
                {
                    var b = new GameObject("bolt" + i);
                    b.transform.SetParent(chargeField.transform, false);
                    b.AddComponent<MeshFilter>().sharedMesh = BoltMesh();
                    b.AddComponent<MeshRenderer>().sharedMaterial = boltMat;
                    bolts.Add(b.transform);
                }
            }
            chargeField.SetActive(true);
            float h = (float)def.height * 1.15f, r = (float)def.height * 0.5f;
            chargeField.transform.localPosition = new Vector3(x, y, 0);
            var tubeT = chargeField.transform.GetChild(0);
            tubeT.localPosition = new Vector3(0, h * 0.5f, 0);
            tubeT.localScale = new Vector3(r * 2, h * 0.5f, r * 2);
            chargeMat.SetColor("_Color", new Color(0.45f, 1f, 0.55f, (0.07f + 0.03f * Mathf.Sin(time * 9)) * k));
            boltMat.SetColor("_Color", new Color(0.6f, 1f, 0.65f, 0.55f * k));
            for (int i = 0; i < bolts.Count; i++)
            {
                // each drifts up the cylinder's surface (round the front and back), shrinking away at the top
                float u = Mathf.Repeat(time * 0.55f + i / (float)bolts.Count, 1f);
                float a = i * 2.4f + time * 0.8f;
                bolts[i].localPosition = new Vector3(Mathf.Cos(a) * r, h * u, -Mathf.Sin(a) * r);
                bolts[i].localScale = Vector3.one * (float)def.height * 0.16f * Mathf.Sin(u * Mathf.PI);
            }
        }

        // A form Beast Boy isn't in right now: nothing of it shows.
        // Dropping in for the match's entrance (GameLoop): drawn this far above where the sim has them.
        public float entranceDrop;
        // A fighter's own entrance (EntranceScript: riding in on Gamabunta, sitting on a bench): drawn this far from where the
        // sim has them (x, y and depth: z > 0 is further from the camera), turned to entranceYaw (degrees, as the body's
        // facing: 25 faces right, 155 left, 90 the camera; NaN: their own facing), pitched forward entrancePitch degrees
        // (riding a leaning toad), and scaled entranceScale (an actor far off). All of it 0 / NaN / 1 outside an entrance.
        public Vector3 entranceOffset;
        public float entranceYaw = float.NaN, entrancePitch, entranceScale = 1;
        public bool tagHidden;          // the name tag not shown (an entrance in progress)
        public void ClearEntrance()
        {
            entranceOffset = Vector3.zero;
            entranceYaw = float.NaN;
            entrancePitch = 0;
            entranceScale = 1;
            entranceDrop = 0;
            tagHidden = false;
            forceHidden = false;
            showClip = null;
            showOnce = false;
            showFade = -1;
        }

        public void Hide()
        {
            if (root.activeSelf) root.SetActive(false);
            if (tag.gameObject.activeSelf) tag.gameObject.SetActive(false);
            shield.SetActive(false);
            plat.SetActive(false);
            foreach (var st in stars) if (st.activeSelf) st.SetActive(false);
            if (rope != null) rope.enabled = false;
            if (zzz != null) zzz.gameObject.SetActive(false);
            if (barrier != null) barrier.SetActive(false);
            if (chargeField != null) chargeField.SetActive(false);
            trail.Clear();
            trail2.Clear();
            trailB.Clear();
            trailB2.Clear();
            foreach (var ac in accents) ac.Clear();
            glints.Clear();
        }

        // The body flashing a colour `times` times over `frames` frames (GameLoop, from the sim's events): white twice as a
        // parry or a counter catches a blow, yellow twice as they're grabbed.
        float struckFor; // frames since the blow they're frozen by landed
        float blinkLeft, blinkFrames = 1, blinkTimes = 1;
        Color blinkColor;
        public void Blink(Color c, int times, float frames)
        {
            blinkColor = c;
            blinkTimes = Mathf.Max(1, times);
            blinkFrames = blinkLeft = Mathf.Max(1, frames);
        }
        public static readonly Color BlinkWhite = new Color(0.6f, 0.6f, 0.65f), BlinkYellow = new Color(0.7f, 0.6f, 0.05f);

        // A hit on the shield (GameLoop, from the sim's shieldHit event): the bubble shrinks to its new size, leaving a shiny
        // ring where its edge was (4 frames, then 3 fading away).
        public void ShieldHit(float x, float y, float power)
        {
            if (shieldAge < 0) return;
            chipR = Mathf.Max(shieldShownR, chipAge < 7 ? chipR : 0);
            chipAge = 0;
        }

        static readonly int IdQuad = Shader.PropertyToID("_Quad"), IdT = Shader.PropertyToID("_T"), IdIntro = Shader.PropertyToID("_Intro"),
            IdStatic = Shader.PropertyToID("_Static"), IdSeed = Shader.PropertyToID("_Seed"), IdChipR = Shader.PropertyToID("_ChipR"),
            IdChip = Shader.PropertyToID("_Chip"), IdShieldColor = Shader.PropertyToID("_Color");
        static readonly int[] IdBolt = { Shader.PropertyToID("_Bolt0"), Shader.PropertyToID("_Bolt1") },
            IdBoltP = { Shader.PropertyToID("_Bolt0P"), Shader.PropertyToID("_Bolt1P") },
            IdBoltC = { Shader.PropertyToID("_Bolt0C"), Shader.PropertyToID("_Bolt1C") };
        // the shield's lightning: white-blue, red-orange, green-yellow
        static readonly Color[] BoltColors = { new Color(0.62f, 0.85f, 1f), new Color(1f, 0.45f, 0.15f), new Color(0.6f, 1f, 0.25f) };

        // The shield bubble (ShieldBubble.shader, on a quad turned to the camera and set in front of the body so it covers
        // it, sized to look the size of the sim's shield from there). It goes up with a smaller bubble swelling out inside
        // it and a white pulse; the light on its rim travels round; lightning crackles over it every so often; a blow on it
        // fills it with static while the blow's freeze lasts, and the ring its old edge leaves after a hit shrinks it.
        void UpdateShield(Fighter f, float x, float y, float time, float dtFrames)
        {
            float target = (float)def.shieldR * (0.35f + 0.65f * (float)(f.shieldHP / Mech.SHIELD_MAX));
            if (shieldAge < 0)
            {
                shieldAge = 0;
                shieldShownR = target;
                nextBolt = 0; // (a streak as it goes up)
                foreach (var b in shieldBolts) b.prm.y = 99;
            }
            else shieldAge += dtFrames;
            var c = new Vector3(x, y + (float)def.shieldY, 0);
            if (!bubbleQuad)
            {
                shield.transform.localScale = Vector3.one * target * 2;
                shield.transform.localPosition = c;
                return;
            }
            // a hit's shrink eases in over a few frames (growing back is at once)
            shieldShownR = target >= shieldShownR ? target : Mathf.Lerp(shieldShownR, target, 1 - Mathf.Pow(0.5f, dtFrames));
            chipAge += dtFrames;
            float chip = chipAge < 4 ? 1 : Mathf.Clamp01(1 - (chipAge - 4) / 3);
            float chipRatio = chip > 0 ? Mathf.Max(1, chipR / Mathf.Max(0.01f, shieldShownR)) : 1;
            // static while a blow on it has them frozen, fading over 3 frames after
            staticK = f.state == FState.SHIELD_STUN && f.hitlag > 0 ? 1 : Mathf.Max(0, staticK - dtFrames / 3);
            // lightning: a streak from near the edge curving in over its face, every 14-40 frames
            nextBolt -= dtFrames;
            foreach (var b in shieldBolts) b.prm.y += dtFrames;
            if (nextBolt <= 0)
            {
                nextBolt = UnityEngine.Random.Range(14f, 40f);
                var b = shieldBolts[0].prm.y >= shieldBolts[0].prm.z ? shieldBolts[0] : shieldBolts[1];
                float a0 = UnityEngine.Random.value * Mathf.PI * 2, a1 = a0 + (UnityEngine.Random.value < 0.5f ? -1 : 1) * UnityEngine.Random.Range(0.6f, 1.6f);
                float r1 = UnityEngine.Random.Range(0.2f, 0.6f);
                b.ends = new Vector4(Mathf.Cos(a0) * 0.93f, Mathf.Sin(a0) * 0.93f, Mathf.Cos(a1) * r1, Mathf.Sin(a1) * r1);
                b.prm = new Vector4(UnityEngine.Random.value * 100, 0, UnityEngine.Random.Range(7f, 9f), UnityEngine.Random.Range(-0.18f, 0.18f));
                b.color = BoltColors[UnityEngine.Random.Range(0, BoltColors.Length)];
            }
            // on a quad turned to the camera, at the front of the bubble (the body behind it), scaled to look its size
            var tr = shield.transform;
            var pos = c + new Vector3(0, 0, -(float)def.shieldR);
            float k = 1;
            var cam = Camera.main;
            if (cam != null)
            {
                var camLocal = tr.parent != null ? tr.parent.InverseTransformPoint(cam.transform.position) : cam.transform.position;
                var toCam = camLocal - c;
                float dist = toCam.magnitude, zoff = (float)def.shieldR;
                if (dist > zoff * 2)
                {
                    pos = c + toCam * (zoff / dist);
                    k = 1 - zoff / dist;
                }
                tr.rotation = cam.transform.rotation;
            }
            float quad = Mathf.Max(1.6f, chipRatio + 0.25f); // (half its size, in radii: room for the glow and the chip ring)
            tr.localPosition = pos;
            tr.localScale = Vector3.one * (2 * quad * shieldShownR * k);
            shieldMat.SetColor(IdShieldColor, shieldColor);
            shieldMat.SetFloat(IdQuad, quad);
            shieldMat.SetFloat(IdT, time * 60);
            shieldMat.SetFloat(IdIntro, shieldAge);
            shieldMat.SetFloat(IdStatic, staticK);
            shieldMat.SetFloat(IdSeed, Mathf.Floor(time * 60));
            shieldMat.SetFloat(IdChipR, chipRatio);
            shieldMat.SetFloat(IdChip, chip);
            for (int i = 0; i < shieldBolts.Length; i++)
            {
                shieldMat.SetVector(IdBolt[i], shieldBolts[i].ends);
                shieldMat.SetVector(IdBoltP[i], shieldBolts[i].prm);
                shieldMat.SetColor(IdBoltC[i], shieldBolts[i].color);
            }
        }

        // A prop's shape: long and thin (a blade: a sword, a nail, a club; not a gun or a hat), and its two ends along its
        // longest axis in its own space (the grip near its origin, the tip at the far end).
        (bool blade, Vector3 grip, Vector3 tip) BladeShape(GameObject go)
        {
            if (bladeShape.TryGetValue(go, out var s)) return s;
            var w2l = go.transform.worldToLocalMatrix;
            Bounds b = default;
            bool any = false;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                var m = w2l * mf.transform.localToWorldMatrix;
                var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = m.MultiplyPoint3x4(c);
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
                    else b.Encapsulate(p);
                }
            }
            if (!any) return bladeShape[go] = (false, Vector3.zero, Vector3.zero);
            var size = b.size;
            int ax = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;
            float second = 0;
            for (int i = 0; i < 3; i++) if (i != ax) second = Mathf.Max(second, size[i]);
            bool blade = size[ax] > 3.2f * Mathf.Max(1e-4f, second);
            // the tip: the end of the long axis furthest from the grip (the prop's origin); the trail starts a little out from the hand
            var tip = b.center;
            tip[ax] = Mathf.Abs(b.max[ax]) >= Mathf.Abs(b.min[ax]) ? b.max[ax] : b.min[ax];
            var grip = b.center;
            grip[ax] = tip[ax] * 0.18f;
            return bladeShape[go] = (blade, grip, tip);
        }

        // --- What an attack strikes with ---------------------------------------------------------------------------------
        // A held weapon (its tip and grip) or a limb (a fist or a foot: its end, and the elbow / knee it swings from). Found
        // once per hitbox (or throw) by posing the model at that frame of the move's clip and taking whichever piece ends up
        // nearest where the hitbox is: a kick shows at the foot, a slash at the blade, a punch at the fist that throws it,
        // whatever the move is called. The swing trails and the charge glints follow it.
        struct Strike
        {
            public GameObject weapon;     // a held prop (or null: a limb)
            public bool blade;            // ...long and thin (a sword, the Nail, a club)
            public Vector3 grip, tip;     // ...its ends, in its own space
            public Transform end, from;   // a limb: its end bone and the joint it swings from
            public float reach;           // ...how far past the end bone the fist / foot reaches
            public bool kick;
        }

        readonly Dictionary<string, Strike> strikes = new Dictionary<string, Strike>();
        static readonly string[,] LimbBones = { { "hand.l", "lowerarm.l" }, { "hand.r", "lowerarm.r" }, { "toes.l", "lowerleg.l" }, { "toes.r", "lowerleg.r" } };
        // ...and what a move strikes with instead when hitfx.json names it (trailPart): Koko's metal arms, each from its wrist to
        // the end of what it holds, or the end of a tail.
        static readonly string[,] RigBones = { { "muzzle.l", "ServoWrist.L" }, { "muzzle.r", "ServoWrist.R" } }, TailBones = { { "tail.11", "tail.08" } },
            FoxTails = { { "tail.05", "tail.02" }, { "cloth_tail_mid_l.05", "cloth_tail_mid_l.02" }, { "cloth_tail_mid_r.05", "cloth_tail_mid_r.02" }, { "cloth_tail_up_l.05", "cloth_tail_up_l.02" }, { "cloth_tail_up_r.05", "cloth_tail_up_r.02" } }, // (Kurenai's)
            WingBones = { { "one3.l", "hand.l" }, { "one3.r", "hand.r" } }, BillBones = { { "pouch_tip", "head" } }; // (Maverick's: the feather that leads, the end of his beak)
        static string[,] StrikeBones(string part) => part == "rig" ? RigBones : part == "tail" ? TailBones : part == "foxtails" ? FoxTails : part == "wing" ? WingBones : part == "bill" ? BillBones
            : part == "needle" ? NeedleBones : part == "muzzle" ? MuzzleBones : part == "hose" ? HoseBones : LimbBones; // (the last three Morana's)

        // The bottom middle of the prop the current move shows (shown and drawn: a jetpack's nozzles), world space; null if none.
        public Vector3? MovePropBottom(Fighter f)
        {
            var mv = f.move != null ? def.Move(f.move) : null;
            if (mv == null || mv.prop == null || !props.TryGetValue(PropKey(mv.prop, mv.propBone), out var go) || go == null || !go.activeInHierarchy) return null;
            bool any = false;
            Bounds b = default;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled) continue;
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            if (!any) return null;
            return new Vector3(b.center.x, b.min.y, b.center.z);
        }

        // The held prop a move swings: its own prop, else his always-held item (unless the move puts it away), shown or not.
        GameObject WeaponFor(MoveDef mv, int frame = 0)
        {
            if (mv == null) return null;
            if (def.kurenai != null) return FoxBlade(); // (her sword is a bone of her own: FighterView.Kurenai.cs)
            if (mv.prop != null) return props.TryGetValue(PropKey(mv.prop, mv.propBone), out var pg) ? pg : null;
            if (mv.freeHands || attached.Count == 0 || anchorGone) return null;
            if (stowSpec != null && mv.stow != null && frame >= mv.stow[0] - 2 && frame <= mv.stow[1]) return null; // (on his back)
            return attached[0].go;
        }

        // The striking piece for a hit at (hx, hy) (fighter space, facing right) on `frame` of the move.
        Strike StrikeFor(Fighter f, MoveDef mv, string moveId, double hx, double hy, int frame)
        {
            string key = moveId + "@" + frame + "@" + Mathf.RoundToInt((float)hx) + "," + Mathf.RoundToInt((float)hy) + (f.facing < 0 ? "<" : ">") + (anchorGone ? "away" : "");
            if (strikes.TryGetValue(key, out var st)) return st;
            st = default;
            // (a prop worn on the fist, Donny's boxing gloves, strikes with the fist: hitfx.json trailLimb)
            var look = Feel.HitFx.Resolve(f.charId, moveId);
            var weapon = look?.trailLimb == true ? null : WeaponFor(mv, frame);
            bool armsOnly = look?.trailArms == true;
            // pose the model at that frame (every bone put back afterwards)
            var sel = MoveSel(moveId, mv, f.facing, frame);
            var clip = sel.clip != null && animSource != null ? ClipOf(sel.clip) : null;
            var saved = new List<(Transform t, Vector3 p, Quaternion r, Vector3 sc)>();
            var keptShift = rootShift;
            if (clip != null)
            {
                foreach (var kv in rest) saved.Add((kv.Value.t, kv.Value.t.localPosition, kv.Value.t.localRotation, kv.Value.t.localScale));
                float d = Mathf.Max(0.0001f, clip.duration);
                if (rootParent != null) rootParent.localPosition = rootParentRest;
                clip.Apply(bones, rig.hold.TryGetValue(sel.key, out float h) ? h * d * 0.999f : Mathf.Clamp01(sel.value) * d * 0.999f);
                RootRule(true, sel.key);
            }
            var at = new Vector2((float)hx * f.facing, (float)hy);
            var space = root.transform.parent;
            Vector2 Local(Vector3 world)
            {
                var lp = space.InverseTransformPoint(world) - root.transform.localPosition;
                return new Vector2(lp.x, lp.y);
            }
            float best = float.MaxValue;
            float hgt = (float)def.height;
            if (weapon != null)
            {
                var shape = BladeShape(weapon);
                // the move's own prop whatever it is; an always-held item only if it's a blade (Rick's gun doesn't turn his
                // punches into swings)
                if (shape.tip != shape.grip && (mv.prop != null || shape.blade || def.anchor != null))
                {
                    st.weapon = weapon;
                    st.blade = shape.blade;
                    st.grip = shape.grip;
                    st.tip = shape.tip;
                    // a held weapon wins unless a limb is clearly nearer (a kick with a sword in hand)
                    best = (Local(weapon.transform.TransformPoint(shape.tip)) - at).magnitude * 0.75f;
                }
            }
            var limbs = look?.trailPart != null ? StrikeBones(look.trailPart) : Limbs;
            for (int i = 0; i < limbs.GetLength(0); i++)
            {
                if (!bones.TryGetValue(Clean(limbs[i, 0]), out var end) || !bones.TryGetValue(Clean(limbs[i, 1]), out var from)) continue;
                bool kick = i == 2 || i == 3;
                if (kick && armsOnly) continue;
                float reach = hgt * (kick ? 0.02f : look?.trailPart == "needle" ? 0.1f : 0.045f);
                var dir = (end.position - from.position).normalized;
                float dist = (Local(end.position + dir * reach) - at).magnitude;
                if (dist >= best) continue;
                best = dist;
                st = new Strike { end = end, from = from, reach = reach, kick = kick };
            }
            foreach (var sv in saved) { sv.t.localPosition = sv.p; sv.t.localRotation = sv.r; sv.t.localScale = sv.sc; }
            rootShift = keptShift;
            return strikes[key] = st;
        }

        static bool Swinging(FState s) => s == FState.ATTACK || s == FState.AIR_ATTACK || s == FState.SPECIAL || s == FState.THROW;

        // How hard a move hits (0..1, for its trail's size and length): its strongest hitbox (or throw) at about 60%.
        readonly Dictionary<string, float> moveStrength = new Dictionary<string, float>();
        float Strength(string moveId, MoveDef mv)
        {
            if (moveStrength.TryGetValue(moveId, out var k)) return k;
            double best = 0;
            foreach (var hb in mv.hitboxes)
            {
                if (hb.isGrab) continue;
                double kb = Sim.Combat.ComputeKnockback(hb.fkb, hb.bkb, hb.kbg, 60, hb.dmg, 100);
                best = System.Math.Max(best, Feel.HitFx.Power(hb.dmg, kb, 0));
            }
            if (mv.throwData != null)
                best = System.Math.Max(best, Feel.HitFx.Power(mv.throwData.dmg, Sim.Combat.ComputeKnockback(0, mv.throwData.bkb, mv.throwData.kbg, 60, mv.throwData.dmg, 100), 0));
            if (mv.HasCharge) best = System.Math.Min(1, best + 0.12);
            return moveStrength[moveId] = (float)best;
        }

        // --- Swing trails -------------------------------------------------------------------------------------------
        // Every attack (and throw) draws the path of what strikes with it, from a couple of frames before each hitbox comes
        // out to just after it ends (round a throw's release): a weapon a sweep from grip to tip (a crescent), a fist or
        // foot a streak along its path. Sized and timed by the move: a jab a short, narrow, quick streak (and a tiny star
        // where it reaches furthest, brighter if it hit); heavier blows longer, wider trails that last longer, with a
        // glowing white arc inside (every blow but a jab). Every swing also runs two big white streaks and a thin white,
        // red, orange or blue one along its path (picked anew each swing). Coloured for the character: hitfx.json's "trail"
        // if it has one, else the attack's element, else pale blue for a blade, white for a blunt weapon, warm white for
        // fists and feet. hitfx.json can also make a move's trail wider and longer (trailScale: Donny's forward smash),
        // follow the fist under a prop worn on it (trailLimb: his boxing gloves), or run down both arms (trailBoth: his
        // down air).
        string trailKey;     // the move instance being drawn (a new one restarts the trails)
        bool trailStreak, trailHit;
        Vector3 trailTip;
        // The way what strikes has been moving this swing (fighter space: the sim's x / y, per frame), for a blade's hit mark
        // (SwingMotion): a blade's sweep near its tip, a fist's or foot's path. A frozen frame (the hitstop) keeps the last.
        Vector2 swingLast, swingVel;
        bool swingHas;
        float swingAge = 99; // frames since it last moved with a swing

        void NoteSwing(Vector3 world, float dtFrames)
        {
            var p = (Vector2)root.transform.parent.InverseTransformPoint(world);
            if (!swingHas) swingVel = Vector2.zero;
            else if (dtFrames > 0 && (p - swingLast).sqrMagnitude > 1e-6f) swingVel = Vector2.Lerp(swingVel, (p - swingLast) / dtFrames, 0.6f);
            swingLast = p;
            swingHas = true;
            swingAge = 0;
        }

        // How far the swing being drawn has gone across the picture: next to nothing for a thrust at the camera or a short poke.
        public float SwingSpan => trail != null ? trail.Span : 0;

        // The way the strike was moving over its last few frames (false: nothing swinging lately).
        public bool SwingMotion(out Vector2 dir)
        {
            dir = swingVel.sqrMagnitude > 1e-4f ? swingVel.normalized : Vector2.zero;
            return swingAge <= 4 && dir != Vector2.zero;
        }
        // each accent streak's look for this swing: its colour, where it runs (along the blade / across and along the
        // fist), how long it lasts (a share of the main trail's life)
        readonly (Color c, float along, float across, float life)[] accentLook = new (Color, float, float, float)[3];
        static readonly Color[] AccentColors = { Color.white, new Color(1f, 0.28f, 0.22f), new Color(1f, 0.6f, 0.18f), new Color(0.38f, 0.68f, 1f) };

        void UpdateTrail(Fighter f, float dtFrames)
        {
            var mv = f.move != null && Swinging(f.state) ? def.Move(f.move) : null;
            // the Knight's Mark of Pride: a longer Nail
            if (!prideScaled && attached.Count > 0 && def.Charm(f.charm) is CharmDef ch && ch.reach > 1)
            {
                attached[0].go.transform.localScale *= (float)ch.reach;
                prideScaled = true;
            }
            bool emit = false;
            float reach = 0; // the hitbox's own size
            Strike st = default;
            if (mv != null)
            {
                // the hitbox swinging now (or about to), else the throw's release
                foreach (var hb in mv.hitboxes)
                    if (!hb.isGrab && f.stateFrame >= hb.start - (EffectsView.Fx60On ? 3 : 2) && f.stateFrame <= hb.end + 1)
                    {
                        reach = (float)hb.r;
                        st = StrikeFor(f, mv, f.move, hb.x, hb.y, (hb.start + hb.end) / 2);
                        emit = true;
                        smearFrom = hb.start - 1;
                        break;
                    }
                if (!emit && mv.throwData != null && f.stateFrame >= mv.throwData.frame - 4 && f.stateFrame <= mv.throwData.frame + 1)
                {
                    var th = mv.throwData;
                    double rx = th.releaseX ?? (mv.hold.Count > 0 ? mv.hold[mv.hold.Count - 1].x : def.height * 0.4);
                    double ry = th.releaseY ?? (mv.hold.Count > 0 ? mv.hold[mv.hold.Count - 1].y : def.height * 0.5);
                    st = StrikeFor(f, mv, f.move, rx, ry, th.frame);
                    emit = true;
                    smearFrom = th.frame - 1;
                }
                // the piece being swung must be there to draw (a weapon put away, a limb the model doesn't have); a move whose
                // hitfx.json trail is "none" has none (Crazy Dave pulling out his fume-shroom)
                if (emit && st.weapon == null && st.end == null) emit = false;
                if (emit && Feel.HitFx.Resolve(f.charId, f.move)?.trail == "none") emit = false;
                if (emit && st.weapon != null && !st.weapon.activeInHierarchy) emit = false;
            }
            string key = mv != null ? f.move + "#" + f.moveInstance : null;
            if (key != trailKey)
            {
                // a new move: the last one's trail fades on by itself, the new one starts its own (with its own accents)
                if (trailStreak && trailKey != null) EndStreak();
                trailKey = key;
                trail.Break();
                trail2.Break();
                trailB.Break();
                trailB2.Break();
                foreach (var ac in accents) ac.Break();
                trailHit = false;
                swingHas = false;
                // two big white streaks, and one thin one in white, red, orange or blue
                for (int i = 0; i < accentLook.Length; i++)
                    accentLook[i] = (i < 2 ? Color.white : AccentColors[Random.Range(0, AccentColors.Length)], Random.Range(-0.5f, 0.5f), Random.Range(-0.45f, 0.45f), Random.Range(0.75f, 1.2f));
            }
            if (!emit)
            {
                swingAge += dtFrames;
                if (trailStreak) EndStreak();
                trail.Step(false, Vector3.zero, Vector3.zero, dtFrames);
                trail2.Step(false, Vector3.zero, Vector3.zero, dtFrames);
                trailB.Step(false, Vector3.zero, Vector3.zero, dtFrames);
                trailB2.Step(false, Vector3.zero, Vector3.zero, dtFrames);
                foreach (var ac in accents) ac.Step(false, Vector3.zero, Vector3.zero, dtFrames);
                return;
            }
            float k = Strength(f.move, mv), hgt = (float)def.height;
            bool jab = f.move.StartsWith("jab") && st.weapon == null;
            var fx = Feel.HitFx.Resolve(f.charId, f.move);
            if (f.hitlag > 0 && fx?.TrailSlim > 0) // (a hit's freeze: his arm only shakes on the spot, so what's drawn fades and nothing's added)
            {
                foreach (var t in new[] { trail, trail2, trailB, trailB2 }) t.Step(false, Vector3.zero, Vector3.zero, dtFrames);
                foreach (var ac in accents) ac.Step(false, Vector3.zero, Vector3.zero, dtFrames);
                return;
            }
            float big = (float)(fx?.TrailScale ?? 1); // (hitfx.json trailScale: a wider, longer trail)
            // its effect preset's trail (AttackEffectProfile: width, how long it lingers, opacity; its colour is in fx.trail)
            var preset = Feel.VfxPresets.Get(fx?.preset);
            float wideK = preset != null ? preset.trailWidth : 1, lingerK = preset != null ? preset.trailLength : 1, opaque = preset != null ? preset.trailOpacity : 1;
            var tcol = TrailColor(fx, st, k);
            trail.color = new Color(tcol.r, tcol.g, tcol.b, opaque);
            trail2.color = Color.Lerp(Color.white, k > 0.6f && !(st.weapon != null && st.blade) ? new Color(1f, 0.8f, 0.5f) : trail.color, 0.25f);
            bool own = fx?.trailOwn == true;
            trail.slim = trailB.slim = (float)(fx?.TrailSlim ?? 0);
            if (own) trail2.color = Color.Lerp(trail.color, Color.white, 0.3f);
            trail.hot = trailB.hot = trail2.hot = trailB2.hot = own ? 0.12f : 0.6f;
            trail2.color = new Color(trail2.color.r, trail2.color.g, trail2.color.b, own ? opaque * 0.5f : opaque);
            trailHit |= f.hitVictims.Count > 0;
            // its look (Smash Ultimate's: a blade's edge, a heavy weapon's ragged streaks, a burning tail...) and that look's
            // second colour; the busy looks draw their own detail, so no accent streaks over them
            var (tstyle, trim) = TrailLook(fx, st, k, tcol);
            trail.Style = trailB.Style = tstyle;
            trail.rim = trailB.rim = trim;
            if (own) for (int i = 0; i < accents.Length; i++) { accentLook[i].c = i == 1 ? trim : Color.Lerp(trail.color, Color.white, i == 0 ? 0.35f : 0); accents[i].hot = 0; }
            else foreach (var ac in accents) ac.hot = 0.6f;
            bool accented = tstyle != "electric" && tstyle != "wind" && tstyle != "flame" && tstyle != "beam";
            bool inner = !jab;
            // the clean white trail (FX ART: NEW): a swing shows where it goes and no more; its colour comes when it hits
            bool clean = EffectsView.Fx60On;
            if (clean)
            {
                trail.Style = trailB.Style = "clean";
                if (!own) // (his own colour from the start, hit or miss: Scourge's deep yellow, hitfx.json trailOwn)
                {
                    trail.color = Color.white;
                    trail.rim = trailB.rim = trailHit ? EffectsView.HitRim(f.charId) : new Color(0.5f, 0.6f, 0.8f);
                }
                accented = inner = false;
            }
            if (st.weapon != null)
            {
                trail.streak = trail2.streak = false;
                trail.life = Mathf.Lerp(7, 11, k) * (1 + 0.25f * (big - 1)) * lingerK;
                trail2.life = trail.life * 0.75f;
                var a = st.weapon.transform.TransformPoint(st.grip);
                var b = a + (st.weapon.transform.TransformPoint(st.tip) - a) * 1.25f; // (past the tip: a bigger sweep)
                if (wideK != 1) // a preset's wider (narrower) sweep: the band grows out from (shrinks toward) its middle
                {
                    var mid = Vector3.Lerp(a, b, 0.5f);
                    a = mid + (a - mid) * wideK;
                    b = mid + (b - mid) * wideK;
                }
                trail.Step(true, a, b, dtFrames);
                trail2.Step(inner, Vector3.Lerp(a, b, 0.5f), Vector3.Lerp(a, b, 0.88f), dtFrames);
                Smear(f, a, b, k, jab, dtFrames);
                NoteSwing(Vector3.Lerp(a, b, 0.8f), dtFrames);
                // the accents: thin streaks along the sweep at their own places on the blade
                float bladeLen = (b - a).magnitude;
                for (int i = 0; i < accents.Length; i++)
                {
                    if (!accented) { accents[i].Step(false, Vector3.zero, Vector3.zero, dtFrames); continue; }
                    var look = accentLook[i];
                    var pt = Vector3.Lerp(a, b, 0.78f + 0.3f * look.along) + Vector3.back * 0.4f;
                    accents[i].color = new Color(look.c.r, look.c.g, look.c.b, look.c.a * opaque);
                    accents[i].life = trail.life * look.life;
                    accents[i].StepStreak(true, pt, a, bladeLen * (i < 2 ? 0.085f : 0.04f), dtFrames);
                }
                trailStreak = false;
                trailB.Step(false, Vector3.zero, Vector3.zero, dtFrames);
                trailB2.Step(false, Vector3.zero, Vector3.zero, dtFrames);
            }
            else
            {
                trail.streak = trail2.streak = true;
                trail.life = (jab ? 4.8f : Mathf.Lerp(6, 9, k)) * (1 + 0.25f * (big - 1)) * lingerK;
                trail2.life = trail.life * 0.75f;
                var dir = (st.end.position - st.from.position).normalized;
                var tip = st.end.position + dir * st.reach;
                NoteSwing(tip, dtFrames);
                float w = hgt * (jab ? 0.07f : Mathf.Lerp(0.09f, 0.17f, k)) * big * wideK;
                if (clean) // as wide as what it hits with, near enough
                {
                    w = Mathf.Clamp(reach * (jab ? 0.95f : 1.3f), hgt * 0.12f, hgt * (jab ? 0.24f : fx?.trailPart != null && fx.trailPart != "wing" ? 0.26f : 0.42f)); // (a metal arm or a tail is thin)
                    trail.life = jab ? 7 : Mathf.Lerp(9, 12, k);
                }
                trail.StepStreak(true, tip, st.from.position, w, dtFrames);
                trail2.StepStreak(inner, tip, st.from.position, w * 0.38f, dtFrames);
                Smear(f, st.from.position, tip, k, jab, dtFrames);
                // a blow struck with both arms (or legs: hitfx.json trailBoth): the same streak down the other one
                if (fx?.trailBoth == true && OtherLimb(st, out var end2, out var from2))
                {
                    var tip2 = end2.position + (end2.position - from2.position).normalized * st.reach;
                    trailB.streak = trailB2.streak = true;
                    trailB.color = trail.color;
                    trailB2.color = trail2.color;
                    trailB.life = trail.life;
                    trailB2.life = trail2.life;
                    trailB.StepStreak(true, tip2, from2.position, w, dtFrames);
                    trailB2.StepStreak(inner, tip2, from2.position, w * 0.38f, dtFrames);
                }
                else
                {
                    trailB.Step(false, Vector3.zero, Vector3.zero, dtFrames);
                    trailB2.Step(false, Vector3.zero, Vector3.zero, dtFrames);
                }
                // the accents: thin streaks following the fist / foot, each a little off its middle
                var side = new Vector3(-dir.y, dir.x, 0);
                if (!ClawTrails(st, hgt * 0.05f, dtFrames)) // (Morana's: one for each claw)
                for (int i = 0; i < accents.Length; i++)
                {
                    if (!accented) { accents[i].Step(false, Vector3.zero, Vector3.zero, dtFrames); continue; }
                    var look = accentLook[i];
                    var pt = tip + dir * w * look.along + side * w * look.across + Vector3.back * 0.4f;
                    accents[i].color = new Color(look.c.r, look.c.g, look.c.b, look.c.a * opaque);
                    accents[i].life = trail.life * look.life;
                    accents[i].StepStreak(true, pt, st.from.position, w * (i < 2 ? 0.42f : 0.2f), dtFrames);
                }
                trailStreak = true;
                trailTip = tip;
            }
        }

        // --- Swing smears ------------------------------------------------------------------------------------------------
        // A strong blow (a smash, a heavy aerial) also flashes the movement pack's smear: a bright crescent round the joint
        // it swings from (shoulder or hip), at the moment the limb sweeps fastest as the hit comes out, then gone in a few
        // frames. Once a swing, the arc's centre a little behind the fist / foot and bent the way it's going. Darwin and
        // Koko each have their own (violet, orange); anyone else has none.
        // The sheet's crescent sits right of its pivot (its middle at 0 degrees, its ends at about +-78), drawn for a
        // clockwise swing (its head, the bright end, at the bottom); a counter-clockwise one is mirrored.
        string smearKey;
        bool smearDone, smearHasPrev;
        float smearPrevAng;
        int smearFrom;            // the frame the swing's hitbox is about to come out (smears wait for it)
        const float SmearMinK = 0.5f, SmearMinTurn = 7f, SmearLead = 55f;

        void Smear(Fighter f, Vector3 pivot, Vector3 tip, float k, bool jab, float dtFrames)
        {
            if (EffectsView.Fx60On) return; // (the clean white trail shows it)
            string key = f.move + "#" + f.moveInstance;
            if (key != smearKey) { smearKey = key; smearDone = smearHasPrev = false; }
            if (smearDone || jab || k < SmearMinK) return;
            string sheet = f.charId == "darwin" ? (EffectsView.DarwinPsyFx ? "smear-arc-darwin" : null) : f.charId == "duddud" ? "smear-arc-koko" : null;
            if (sheet == null) { smearDone = true; return; }
            var d = tip - pivot;
            float len = new Vector2(d.x, d.y).magnitude;
            if (len < 1e-4f) return;
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            if (smearHasPrev && dtFrames > 0.01f && f.hitlag == 0 && f.stateFrame >= smearFrom)
            {
                float turn = Mathf.DeltaAngle(smearPrevAng, ang) / dtFrames;
                if (Mathf.Abs(turn) >= SmearMinTurn)
                {
                    smearDone = true;
                    bool ccw = turn > 0;
                    float mid = ang + (ccw ? -SmearLead : SmearLead);
                    EffectsView.PlayAt(sheet, pivot, len * 2.5f, new Color(1, 1, 1, 0.9f), ccw ? mid - 180 : mid, ccw, 1.6f);
                }
            }
            smearPrevAng = ang;
            smearHasPrev = true;
        }

        // The limb on the other side from a strike's (the other hand, the other foot) and the joint it swings from.
        bool OtherLimb(Strike st, out Transform end, out Transform from)
        {
            end = from = null;
            if (st.end == null) return false;
            foreach (var limbs in new[] { Limbs, RigBones, WingBones })
            for (int i = 0; i < limbs.GetLength(0); i++)
                if (bones.TryGetValue(Clean(limbs[i, 0]), out var e) && e == st.end)
                    return bones.TryGetValue(Clean(limbs[i ^ 1, 0]), out end) && bones.TryGetValue(Clean(limbs[i ^ 1, 1]), out from);
            return false;
        }

        // A fist / foot's streak just ended: a tiny star where it reached furthest (a little brighter, bigger if it hit).
        void EndStreak()
        {
            trailStreak = false;
            if (EffectsView.Fx60On) return; // (no flash at the end of a clean trail: a miss is only the trail)
            float hgt = (float)def.height;
            trail.Flash(trailTip, hgt * (trailHit ? 0.06f : 0.04f), trailHit ? Color.white : Color.Lerp(trail.color, Color.white, 0.4f), trailHit ? 6 : 4);
        }

        // A trail's look (SwingTrail.Styles) and its second colour, the way Smash Ultimate dresses each weapon: hitfx.json's
        // "trailStyle" / "trailRim" for the move / character, else by its element and what strikes: a burning move's flame, an
        // electric one's crackle, a wind one's wisps, an energy blade's beam; a blade's standard band (a hard bright edge on a
        // strong swing); a blunt weapon's rough streaks (ragged and hot on a heavy blow); a fist / foot's plain streak (rough
        // streaks on a heavy one).
        static (string style, Color rim) TrailLook(Feel.HitFxEntry fx, Strike st, float k, Color col)
        {
            string style = SwingTrail.StyleIndex(fx?.trailStyle) >= 0 ? fx.trailStyle : null;
            bool weapon = st.weapon != null, blade = weapon && (st.blade && fx?.Layer == "mat_blade" || fx?.spark == "slash"); // (a cutting edge, as TrailColor)
            if (style == null)
                switch (fx?.spark)
                {
                    case "fire": style = "flame"; break;
                    case "electric": style = "electric"; break;
                    case "wind": style = "wind"; break;
                    case "energy": style = weapon ? "beam" : null; break;
                }
            if (style == null)
                style = blade ? (k >= 0.7f ? "edge" : "standard")
                      : weapon ? (k >= 0.6f ? "heavy" : "blunt")
                      : k >= 0.55f ? "blunt" : "plain";
            if (fx?.trailRim != null && ColorUtility.TryParseHtmlString(fx.trailRim, out var own)) return (style, own);
            switch (style)
            {
                case "heavy": return (style, new Color(1f, 0.45f, 0.1f));      // hot orange inside a yellow-white blow
                case "twotone": return (style, new Color(1f, 0.82f, 0.3f));    // gold
                case "flame": return (style, new Color(1f, 0.92f, 0.45f));     // yellow-white tips
                case "wind": return (style, new Color(1f, 0.5f, 0.85f));       // the other wisps pink
                case "blunt": return (style, Color.Lerp(col, Color.black, 0.25f));
                default: return (style, Color.white);
            }
        }

        // A trail's colour: hitfx.json's "trail" for the move / character, else its element's, else by what strikes:
        // pale blue for a blade, white for a blunt weapon, warm white for fists and feet (a little hotter, more orange, the
        // heavier the blow).
        static Color TrailColor(Feel.HitFxEntry fx, Strike st, float k)
        {
            if (fx?.trail != null && ColorUtility.TryParseHtmlString(fx.trail, out var own)) return new Color(own.r, own.g, own.b, 0.9f);
            switch (fx?.spark)
            {
                case "fire": return new Color(1f, 0.6f, 0.2f, 0.9f);
                case "ice": return new Color(0.7f, 0.92f, 1f, 0.9f);
                case "electric": return new Color(1f, 0.95f, 0.45f, 0.9f);
                case "magic": return new Color(0.85f, 0.6f, 1f, 0.9f);
                case "pink": return new Color(1f, 0.65f, 0.85f, 0.9f);
                case "energy": return new Color(0.55f, 0.9f, 1f, 0.9f);
                case "poison": return new Color(0.6f, 1f, 0.45f, 0.9f);
                case "water": return new Color(0.5f, 0.8f, 1f, 0.9f);
                case "wind": return new Color(0.85f, 1f, 0.95f, 0.9f);
                case "slash": return new Color(0.62f, 0.82f, 1f, 0.9f);
            }
            if (st.weapon != null && (st.blade && fx?.Layer == "mat_blade" || fx?.spark == "slash")) return new Color(0.62f, 0.82f, 1f, 0.9f);
            if (st.weapon != null) return Color.Lerp(new Color(1f, 0.98f, 0.93f, 0.9f), new Color(1f, 0.85f, 0.6f, 0.9f), Mathf.Clamp01((k - 0.5f) * 2));
            return Color.Lerp(new Color(1f, 0.96f, 0.78f, 0.85f), new Color(1f, 0.82f, 0.5f, 0.9f), Mathf.Clamp01((k - 0.5f) * 2));
        }

        // --- Charge glints ------------------------------------------------------------------------------------------
        // Charging a move (a smash, a charged special): glints flash round whatever will strike (ChargeGlints): a held
        // weapon's tip, else the fist or foot that swings (ChargeStrike). Coloured by what it is (GlintColor). Stops the
        // moment the charge ends; gone at once if they're interrupted.
        void UpdateCharge(Fighter f, float dtFrames)
        {
            var mv = f.move != null && Swinging(f.state) ? def.Move(f.move) : null;
            bool on = f.charging && mv != null && mv.HasCharge;
            if (!on && (mv == null || !mv.HasCharge))
            {
                glints.Clear();
                return;
            }
            Vector3 point = root.transform.position + Vector3.up * (float)def.height * 0.6f;
            Strike st = mv != null ? ChargeStrike(f, mv) : default;
            if (st.weapon != null && st.weapon.activeInHierarchy) point = st.weapon.transform.TransformPoint(st.tip); // (any weapon: its tip)
            else if (st.end != null) point = st.end.position + (st.end.position - st.from.position).normalized * st.reach;
            float k = mv != null ? (float)mv.ChargeFraction(f.chargeFrames) : 0;
            glints.Step(on, point, k, GlintColor(f, st), (float)def.height, dtFrames);
        }

        // What a charged move strikes with: the weapon or limb nearest its hitboxes over the frames they're out (each
        // hitbox's first, middle and last frame votes; the earliest vote breaks a tie), not just the first hitbox's middle
        // (a smash's first hitbox can sit between both hands, and the glints went to the wrong one). No hitbox: whatever
        // is nearest where it fires from.
        readonly Dictionary<string, Strike> chargeStrikes = new Dictionary<string, Strike>();
        Strike ChargeStrike(Fighter f, MoveDef mv)
        {
            string key = f.move + (f.facing < 0 ? "<" : ">");
            if (chargeStrikes.TryGetValue(key, out var best)) return best;
            var votes = new Dictionary<string, (int n, int first, Strike st)>();
            int order = 0;
            void Vote(Strike s)
            {
                string id = s.weapon != null ? "weapon" : s.end != null ? s.end.name : null;
                if (id == null) return;
                votes[id] = votes.TryGetValue(id, out var v) ? (v.n + 1, v.first, v.st) : (1, order, s);
                order++;
            }
            foreach (var hb in mv.hitboxes)
            {
                if (hb.isGrab) continue;
                foreach (int fr in new[] { hb.start, (hb.start + hb.end) / 2, hb.end }) Vote(StrikeFor(f, mv, f.move, hb.x, hb.y, fr));
            }
            if (votes.Count == 0)
                foreach (var ev in mv.events)
                    if (ev.t == "proj") { Vote(StrikeFor(f, mv, f.move, ev.x ?? def.height * 0.4, ev.y ?? def.height * 0.5, ev.f)); break; }
            int most = -1, earliest = int.MaxValue;
            foreach (var v in votes.Values)
                if (v.n > most || (v.n == most && v.first < earliest)) { most = v.n; earliest = v.first; best = v.st; }
            return chargeStrikes[key] = best;
        }

        // The glints' colour, by what's being charged: hitfx.json's "glint" for the move / character if it has one; else
        // its element (fire orange, ice pale blue, electric yellow, metal silver-white, rock amber...); else its own trail
        // colour; else by what strikes: a blade pale blue, a blunt weapon silver-white, a fist or foot gold.
        Color GlintColor(Fighter f, Strike st)
        {
            var fx = Feel.HitFx.Resolve(f.charId, f.move);
            if (fx?.glint != null && ColorUtility.TryParseHtmlString(fx.glint, out var own)) return own;
            switch (fx?.spark)
            {
                case "metal": return new Color(0.92f, 0.95f, 1f);
                case "rock": return new Color(1f, 0.72f, 0.32f);
                case "fire": case "ice": case "electric": case "magic": case "pink": case "energy": case "poison": case "water": case "wind": case "slash":
                {
                    var c = TrailColor(fx, st, 0);
                    return new Color(c.r, c.g, c.b, 1);
                }
            }
            if (fx?.trail != null && ColorUtility.TryParseHtmlString(fx.trail, out var tc)) return tc;
            if (st.weapon != null) return st.blade ? new Color(0.62f, 0.82f, 1f) : new Color(0.92f, 0.95f, 1f);
            return new Color(1f, 0.85f, 0.4f);
        }

        // --- Treads (WALL-E's) ---------------------------------------------------------------------------------------
        // Cleats on each tread, riding its bone, that run round the tread's outline as he moves over the ground: the bottom
        // ones stay put against the floor (the loop turns by the distance he's travelled), so the treads roll him along.
        TreadSpec treadSpec;
        readonly List<Transform> treadLinks = new List<Transform>();
        float[] treadAt;         // each link's place round the loop (model units from its start)
        Vector2[] treadPts;      // the loop, pushed out onto the tread's surface
        float[] treadLen;        // the arc length up to each of its points
        Matrix4x4 treadBind;     // model space -> the bone's space (its bind pose)
        float treadPhase;

        void BuildTreads(TreadSpec ts)
        {
            var smr = body != null ? body.GetComponentInChildren<SkinnedMeshRenderer>() : null;
            Transform bone = null;
            int bi = -1;
            if (smr != null)
                for (int i = 0; i < smr.bones.Length; i++)
                    if (smr.bones[i] != null && Clean(smr.bones[i].name) == Clean(ts.bone)) { bone = smr.bones[i]; bi = i; break; }
            if (bone == null || ts.loop.Count < 3) return;
            treadSpec = ts;
            treadBind = smr.sharedMesh.bindposes[bi];
            // the loop pushed out from its middle by half a cleat, so they sit on the tread rather than in it
            var c = Vector2.zero;
            foreach (var p in ts.loop) c += p;
            c /= ts.loop.Count;
            int n = ts.loop.Count;
            treadPts = new Vector2[n + 1];
            treadLen = new float[n + 1];
            for (int i = 0; i <= n; i++)
            {
                var p = ts.loop[i % n];
                treadPts[i] = p + (p - c).normalized * (ts.size.y * 0.5f + 0.01f);
                if (i > 0) treadLen[i] = treadLen[i - 1] + Vector2.Distance(treadPts[i - 1], treadPts[i]);
            }
            var mat = Mats.Toon(Mats.Hex(ts.color));
            float total = treadLen[n];
            treadAt = new float[ts.links * 2];
            for (int side = 0; side < 2; side++)
                for (int k = 0; k < ts.links; k++)
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Object.Destroy(go.GetComponent<Collider>());
                    go.name = "tread link";
                    go.GetComponent<Renderer>().sharedMaterial = mat;
                    go.transform.SetParent(bone, false);
                    treadLinks.Add(go.transform);
                    treadAt[side * ts.links + k] = total * k / ts.links;
                }
        }

        void UpdateTreads(Fighter f, float dtFrames)
        {
            if (treadSpec == null) return;
            var ts = treadSpec;
            // (game units -> model units: the model is 2 tall); forward travel turns the loop back along its bottom
            if (f.grounded) treadPhase += (float)(f.vx * f.facing) * dtFrames * 2f / (float)def.height;
            int n = treadPts.Length - 1;
            float total = treadLen[n], xm = (ts.x0 + ts.x1) / 2;
            var scale = treadBind.lossyScale;
            for (int i = 0; i < treadLinks.Count; i++)
            {
                float s = Mathf.Repeat(treadAt[i] - treadPhase, total);
                int j = 1;
                while (j < n && treadLen[j] < s) j++;
                float u = Mathf.InverseLerp(treadLen[j - 1], treadLen[j], s);
                var p = Vector2.Lerp(treadPts[j - 1], treadPts[j], u);
                var tan = (treadPts[j] - treadPts[j - 1]).normalized;
                float x = i < ts.links ? xm : -xm; // (the model space here is the game's, X mirrored: the two sides either way)
                var pos = new Vector3(x, p.y, p.x);
                var dir = new Vector3(0, tan.y, tan.x);
                var t = treadLinks[i];
                t.localPosition = treadBind.MultiplyPoint3x4(pos);
                t.localRotation = treadBind.rotation * Quaternion.LookRotation(dir, Vector3.right);
                t.localScale = new Vector3(ts.size.y * scale.y, ts.size.z * scale.x, ts.size.x * scale.z);
            }
        }

        // --- Cloth (the Knight's cloak) -----------------------------------------------------------------------------
        // Each hem bone's end hangs on a damped spring toward where the pose puts it: as the body moves it lags behind (streams
        // back running, lifts as he falls), a spin flings it out, and an attack starting or a landing kicks it outward.
        // A body far wider than the clips were made for (Wreck-It Ralph's): an arm the clip lets hang at the side would sink
        // into his belly, so each upper arm is swung out from the body round the chest's forward axis, all the way while it
        // hangs straight down, less as it rises, none once it's level or above.
        void UpdateArmSpread()
        {
            if (spreadL == null || spreadR == null || spreadChest == null) return;
            spreadLWas = spreadL.localRotation;
            spreadRWas = spreadR.localRotation;
            spreadOn = true;
            Vector3 across = spreadL.position - spreadR.position, up = spreadChest.up;
            Vector3 fwd = Vector3.Cross(across, up);
            if (fwd.sqrMagnitude < 1e-8f) return;
            fwd.Normalize();
            Vector3 mid = (spreadL.position + spreadR.position) * 0.5f;
            foreach (var t in new[] { spreadL, spreadR })
            {
                var c = t.childCount > 0 ? t.GetChild(0) : null;
                if (c == null) continue;
                Vector3 dir = (c.position - t.position).normalized;
                float down = Mathf.Clamp01(Vector3.Dot(dir, -up));
                if (down <= 0) continue;
                float ang = spreadDeg * down;
                Vector3 side = Vector3.ProjectOnPlane(t.position - mid, fwd).normalized;
                // the way round the forward axis that carries the elbow outward
                float sign = Vector3.Dot(Vector3.Cross(fwd, dir), side) > 0 ? 1 : -1;
                t.rotation = Quaternion.AngleAxis(ang * sign, fwd) * t.rotation;
            }
        }

        // Bones a move slid out, hid or stretched last frame (the Lego man coming apart, Baymax's fired fists) go back to rest
        // before the clip poses the body: the clips don't key their position or scale, so a blend into the next clip (a
        // move cut short by landing) would otherwise start from them displaced and leave them floating there. Whatever
        // still moves them puts them back out afterwards (UpdateViewBones, HideBone).
        void ViewBonesRestore()
        {
            foreach (var kv in addBase) if (kv.Key != null) kv.Key.localRotation = kv.Value; // pose offsets off
            addBase.Clear();
            foreach (var b in slidLast)
                if (bones.TryGetValue(Clean(b), out var st) && slideRest.TryGetValue(st, out var sp)) st.localPosition = sp;
            foreach (var b in fistsLast)
                if (ViewBoneRest(b, out var fr0)) fr0.t.localScale = fr0.scale;
            foreach (var b in grownLast)
                if (ViewBoneRest(b, out var gr)) gr.t.localScale = gr.scale;
            if (hiddenBone != null && rest.TryGetValue(Clean(hiddenBone.name), out var hr)) hiddenBone.localScale = hr.s;
        }

        // A move in the profile's aimFists (the crewmate's jabs: the shared clips punch too low for his bean of a body): the
        // punching arm (whichever hand is nearer) is turned at the shoulder to send its fist at the move's furthest box, easing
        // in over the wind-up, held while the box is out and a little after, easing back as the move finishes. The boxes sit
        // where the fist lands, so it reads as connecting.
        void UpdateFistAim(Fighter f, float x, float y)
        {
            if (aimFists == null || f.state != FState.ATTACK || f.move == null || !aimFists.Contains(f.move)) return;
            var mv = def.Move(f.move);
            if (mv == null || mv.hitboxes.Count == 0) return;
            HitboxDef far = mv.hitboxes[0];
            foreach (var h in mv.hitboxes) if (h.x > far.x) far = h;
            int fr = f.stateFrame;
            float w = fr < far.start ? Mathf.Clamp01((float)fr / Mathf.Max(1, far.start)) : fr <= far.end + 4 ? 1 : 1 - Mathf.Clamp01((fr - far.end - 4) / 6f);
            if (w <= 0) return;
            var parent = root.transform.parent;
            var target = new Vector3(x + (float)far.x * f.facing, y + (float)far.y, 0);
            if (parent != null) target = parent.TransformPoint(target);
            Transform best = null, bestHand = null;
            float bestD = float.MaxValue;
            foreach (var (u, hnd) in new[] { ("upperarml", "handslotl"), ("upperarmr", "handslotr") })
            {
                if (!bones.TryGetValue(u, out var ut) || !bones.TryGetValue(hnd, out var ht)) continue;
                float d = (ht.position - target).sqrMagnitude;
                if (d < bestD) { bestD = d; best = ut; bestHand = ht; }
            }
            if (best == null) return;
            var cur = bestHand.position - best.position;
            var want = target - best.position;
            if (cur.sqrMagnitude < 1e-6f || want.sqrMagnitude < 1e-6f) return;
            aimUpper = best;
            aimUpperWas = best.localRotation;
            best.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(cur, want), w) * best.rotation;
        }

        void SpreadRestore()
        {
            if (!spreadOn) return;
            spreadL.localRotation = spreadLWas;
            spreadR.localRotation = spreadRWas;
            spreadOn = false;
        }

        void UpdateCloth(Fighter f, float dtFrames)
        {
            if (clothSpec == null || clothBones.Count == 0) return;
            float L = (float)def.height * 0.3f;
            bool kick = f.state != clothState && (f.state == FState.ATTACK || f.state == FState.AIR_ATTACK || f.state == FState.SPECIAL
                || f.state == FState.LANDING || f.state == FState.JUMP_SQUAT || f.state == FState.HITSTUN || f.state == FState.AIR_DODGE);
            clothState = f.state;
            int n = Mathf.Max(1, Mathf.CeilToInt(dtFrames));
            float dt = dtFrames / n;
            for (int i = 0; i < clothBones.Count; i++)
            {
                var (t, restRot) = clothBones[i];
                t.localRotation = restRot;
                var dir = t.rotation * Vector3.up;
                var target = t.position + dir * L;
                if (!clothLive) { clothTip[i] = target; clothVel[i] = Vector3.zero; continue; }
                if (kick)
                {
                    var outward = new Vector3(dir.x, 0, dir.z);
                    if (outward.sqrMagnitude < 1e-4f) outward = t.position - root.transform.position;
                    outward.y = 0;
                    clothVel[i] += outward.normalized * L * clothSpec.flare / 100f;
                }
                for (int k = 0; k < n; k++)
                {
                    clothVel[i] = clothVel[i] * Mathf.Pow(clothSpec.damping, dt) + (target - clothTip[i]) * clothSpec.stiffness * dt
                        + Vector3.down * clothSpec.gravity * 0.02f * L * dt;
                    clothTip[i] += clothVel[i] * dt;
                }
                var to = clothTip[i] - t.position;
                if (to.sqrMagnitude < 1e-6f) continue;
                float ang = Vector3.Angle(dir, to);
                if (ang > clothSpec.max) to = Vector3.Slerp(dir, to.normalized, clothSpec.max / ang);
                clothTip[i] = t.position + to.normalized * L; // (kept at the hem's length)
                t.rotation = Quaternion.FromToRotation(dir, to) * t.rotation;
            }
            clothLive = true;
        }

        public void Destroy()
        {
            if (domeMat != null) Object.Destroy(domeMat);
            if (domeMesh != null) Object.Destroy(domeMesh);
            trail.Destroy();
            trail2.Destroy();
            trailB.Destroy();
            trailB2.Destroy();
            foreach (var ac in accents) ac.Destroy();
            glints.Destroy();
            if (zzz != null) Object.Destroy(zzz.gameObject);
            if (mavLoose != null) Object.Destroy(mavLoose);
            if (barrier != null) Object.Destroy(barrier);
            if (chargeField != null) Object.Destroy(chargeField);
            if (rope != null) Object.Destroy(rope.gameObject);
            if (hookHead != null) Object.Destroy(hookHead);
            if (gravBeam != null) Object.Destroy(gravBeam.gameObject);
            DestroyKroGear();
            DestroyGhosts(); // (FighterView.FrameLab.cs)
            DestroyFoxes(); // (FighterView.Kurenai.cs)
            DropMask(); // (FighterView.Morana.cs)
            Object.Destroy(root);
            if (psyHolder != null) { Object.Destroy(psyHolder.gameObject); PsyFeet.Remove(port); } // Darwin's motes (FighterView.Psychic.cs)
            ForgetHead();
            Object.Destroy(shield);
            Object.Destroy(plat);
            Object.Destroy(tag.gameObject);
            foreach (var st in stars) Object.Destroy(st);
        }
    }
}
