// =============================================================================
// GameLoop.cs - entry point of the Unity build (port of src/main.js).
//
// A fixed 60 Hz accumulator drives SimWorld.Step (inputs polled once per
// tick); rendering happens every Unity frame and interpolates between ticks.
// Views only READ the world. The game bootstraps itself in any scene (even an
// empty one), so there is no scene or prefab to wire up: press Play.
// =============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.Arena;
using BrawlCircuit.Audio;
using BrawlCircuit.Feel;
using BrawlCircuit.GameInput;
using BrawlCircuit.Render;
using BrawlCircuit.Sim;
using BrawlCircuit.View;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BrawlCircuit
{
    public class PlayerSetup
    {
        public string charId = "vanta";
        public string control = "cpu"; // kbA | kbB | cpu | pad:<deviceId> | joycons:<left id>:<right id> (a Joy-Con pair)
        public int cpuLevel = 5;
        public bool tapJump;
        public bool random; // RANDOM square: a fighter is rolled each match (charId is kept as the fallback)
        public string preset = ""; // named control preset (ControlPresets), "" = the controller's own mapping
        public int team;           // team battle: 0 red, 1 blue, 2 green, 3 yellow (the team icon on their panel)
        public string charm = "";  // the Knight's charm (CharacterDef.charms id; "" = none), picked on their panel
        public int skin;           // the colour picked for a fighter that comes in several (ModelProfile.skins; 0: its own)
        public string tag = "";    // the player's name tag (NameTags; "" none): shown instead of "P1" on the HUD and results
        public int skin2;          // ...and for a duo's partner (the M&M's: which M&M follows; its partnerProfile's skins)
        public const int SkinRandom = 99; // skin / skin2: a random one each match (the swatch's RANDOM)
    }

    public partial class GameLoop : MonoBehaviour
    {
        const double TickDt = 1.0 / 60.0;
        const int MaxTicksPerFrame = 5;
        static bool booted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (booted) return;
            booted = true;
            var go = new GameObject("Brawl Circuit");
            DontDestroyOnLoad(go);
            go.AddComponent<GameLoop>();
        }

        public enum Mode { Menu, Match, Error }

        public Mode mode = Mode.Menu;
        public string error;
        public string stageId = "circuit"; // or "random": a stage is rolled each match
        public string matchStageId;       // the stage actually being played
        public MatchRules Rules => RulePresets.Current; // the GAME RULES in use (stocks, time, the Surge Meter...: RulePresets.cs)
        public bool platforms;            // the stage select's PLATFORMS switch: standard platforms on every stage
        public string stageLayout = "";   // the stage select's LAYOUT (StageLayouts); "": each stage's own
        // Every form of every stage is a choice of its own on the stage select: each stage as it is, and each walk-off or
        // closed stage again in its Battlefield form (StageDef.AsBattlefield). stageId is the stage, stageBf its form.
        public bool stageBf;              // the picked stage in its Battlefield form
        public bool matchBf;              // ...and the stage being played (RANDOM rolls a form too)
        public int stageFilter = -1;      // the stage select's SHOW button: -1 every stage, else only one kind (StageKind)
        public static readonly int[] StageFilters = { -1, 0, 1, 3, 2 }; // (ALL, BATTLEFIELD, WALK-OFF, CLOSED, OPEN: the order it cycles)
        public static bool HasForms(string id) => id != null && id != "random" && GameData.Stage(id) is StageDef st && (st.WalkOff || st.Closed) && !st.fixedForm;
        // A stage's kind as played (its emblem): 0 Battlefield (and any Battlefield form), 1 Walk-Off, 2 Open (closed, open at
        // the top), 3 Closed (a closed box: walled and roofed)
        public static int StageKind(string id, bool bf)
        {
            var st = GameData.Stage(id);
            if (st == null || (bf && (st.WalkOff || st.Closed))) return 0;
            return st.WalkOff ? 1 : st.Boxed ? 3 : st.Closed ? 2 : 0;
        }
        // The stage select's tiles (a Battlefield form's key is "<id>@bf"), only the kind the filter shows (-1: all), in the
        // stage order with each one's Battlefield form right after it; RANDOM is added by the grid.
        public static List<string> StageEntries(int filter, bool training = false)
        {
            var l = new List<string>();
            foreach (var id in GameData.StageOrder)
            {
                if (filter < 0 || StageKind(id, false) == filter) l.Add(id);
                if (HasForms(id) && (filter < 0 || filter == 0)) l.Add(id + BfSuffix);
            }
            if (training) // (training's own stages last: the Frame Lab)
                foreach (var id in GameData.TrainingStageOrder)
                    if (filter < 0 || StageKind(id, false) == filter) l.Add(id);
            return l;
        }
        public const string BfSuffix = "@bf";
        public static (string id, bool bf) SplitEntry(string key) =>
            key != null && key.EndsWith(BfSuffix) ? (key.Substring(0, key.Length - BfSuffix.Length), true) : (key, false);
        public string StageEntry => stageId == "random" || !stageBf ? stageId : stageId + BfSuffix;
        public readonly HashSet<string> randomOff = new HashSet<string>(); // fighters RANDOM never rolls (middle-click a square on the select)
        public bool teamBattle;           // the game mode (top left of the select screen): solo battle, or team battle
        public bool training;             // ...or TRAINING (from the title menu): endless stocks, CPUs as training dummies
        public HomeRun HomeRunNow => run as HomeRun ?? (run as ArcadeRun)?.bonus; // (Home-Run, or Arcade's bonus stop)
        public ModeRun run;               // ...or a game mode of its own on top (the first lesson, Arcade...: Sim/Modes), null in a plain match
        readonly TrainingLab ownLab = new TrainingLab();
        public TrainingLab lab => run is FirstLesson l ? l.lab : ownLab; // TRAINING's dummy settings, reset spot and combo counter (kept all session)
        public bool devMode;              // ...or DEV: an endless match; pausing opens the dev menu (percents, characters, CPUs)
        public float devSpeed = 1;        // dev mode and TRAINING: game speed (1, 0.5, 0.25; TRAINING: any 5% step from 0.05)
        public ResultsStage resultsStage; // the results screen's fighters (3D, each panel's own camera)
        public BreakerScene breakerScene; // a Circuit Breaker's cutscene playing (its own camera over the whole screen)
        public readonly List<PlayerSetup> players = new List<PlayerSetup>();
        public SimWorld world;
        public bool paused, stepMode, slowmo, showDebug, resultsShown;
        bool pauseHeard; // (the pause sound last played: it opening or closing)
        public bool ghosts, motionLog;    // the Frame Lab (training / dev mode): onion-skin ghosts, the motion log (FighterView.FrameLab.cs)
        public bool FrameLab => training || devMode;
        public MotionRun motionScript;    // the Frame Lab recorder's run being played (MotionRecorder.cs): its inputs replace you and the dummy's
        int stepRequests;
        double acc;
        // The finishing blow (the launch that ends the match, Smash's KO zoom): FinishTime seconds from the hit to their launch
        // (finishShow counts it down), the stage hidden behind the burst all the while and the camera close in on them for the
        // first FinishZoom of it. The action stands still for finishFreeze of it: all but their own hitlag, which runs out
        // after it (the launch comes as it ends). finishCool keeps it from repeating.
        float finishFreeze, finishShow, finishCool;
        const float FinishTime = 1.3f, FinishZoom = 0.85f, FinishCooldown = 2.5f;
        float goTimer;

        // Per-player input sources.
        readonly List<CpuController> cpus = new List<CpuController>();
        readonly List<InputDevice> devices = new List<InputDevice>();
        readonly List<ControlPreset> presets = new List<ControlPreset>(); // per port: the player's named control preset, or null
        readonly List<string> controlKinds = new List<string>();

        // Views.
        Transform viewRoot;
        StageView stageView;
        HomeRunView homeRunView;
        readonly List<FighterView> fighterViews = new List<FighterView>();
        View.ContactShadows contactShadows; // (the soft discs under the fighters: View/ContactShadows.cs)
        public FighterView ViewOf(int port) => port >= 0 && port < fighterViews.Count ? fighterViews[port] : null; // (the Move Lab)
        FloorReflection floorReflection;
        EffectsView effects;
        public LaunchDebug launchDebug; // the debug readout's launch paths and measurements (GameUI shows its lines)
        public LocomotionDebug moveDebug; // ...and how they move: speeds, feet, slide (the 9 key: View/LocomotionDebug.cs)
        public bool showMovement;
        public CombatDebug combatDebug; // ...and the combat boxes: hitboxes, hurtboxes, bodies, jostle, contacts (View/CombatDebug.cs)
        ProjectilesView projectilesView; // shots, shadow clones and built bricks
        CameraRig cameraRig;
        public CameraRig Rig => cameraRig; // (the VFX arena's free camera)
        public OffscreenBubbles bubbles; // fighters out of view: their bubbles at the screen edge (GameUI draws them)
        Sfx sfx;
        VoiceLines voiceLines; // the fighters' spoken lines (taunts, specials, the select screen, the results)
        CombatAudio combatAudio; // every hit, swing, shield hit, launch and knockdown sound (CombatFeel drives it)
        CombatFeel feel;         // hit reactions, impact sounds, sparks and shake for every fighter (its tuning shows in the Inspector)
        public Music music; // background songs (GameUI shows what's playing)
        public int[] fighterAlts = new int[0]; // each fighter's colour this match (FighterView altIndex; the results screen shows them in it)

        // Sound settings (Sound screen, pause menu); saved between runs.
        public bool musicOn = true;
        public bool shuffle; // the songs in a random order (Music.Shuffle)
        // A fighter turning into something and back (Beast Boy's animals: EffectsView's puff of green smoke; Cuphead's plane,
        // "chplane", whoever flies it: white smoke, and no animal sound).
        void MorphPuff(float x, float y, float size, string morph)
        {
            bool white = morph == "chplane";
            effects?.MorphPuff(x, y, size, white);
            if (!white) sfx?.PlayUi("bb_morph", 0.55f);
        }

        // The bottom of the prop a fighter's move shows now (Perry's jetpack), in the view root's space: EffectsView's propBottom.
        Vector3? PropBottomAt(int port)
        {
            if (world == null || port < 0 || port >= fighterViews.Count || port >= world.fighters.Count) return null;
            var p = fighterViews[port].MovePropBottom(world.fighters[port]);
            return p.HasValue ? viewRoot.InverseTransformPoint(p.Value) : (Vector3?)null;
        }

        // Where a fighter's anchor scrapes along the floor now, in the view root's space: EffectsView's anchorDrag.
        Vector3? AnchorDragAt(int port)
        {
            if (world == null || port < 0 || port >= fighterViews.Count || port >= world.fighters.Count) return null;
            var p = fighterViews[port].AnchorDrag(world.fighters[port]);
            return p.HasValue ? viewRoot.InverseTransformPoint(p.Value) : (Vector3?)null;
        }

        // Where a bone of a fighter's model is now, in the view root's space: EffectsView's bonePos.
        Vector3? BoneAt(int port, string bone)
        {
            if (world == null || port < 0 || port >= fighterViews.Count) return null;
            var t = fighterViews[port].Bone(bone);
            return t != null ? viewRoot.InverseTransformPoint(t.position) : (Vector3?)null;
        }

        public float musicVolume = 1, sfxVolume = 1, hitVolume = 1; // hitVolume: the combat sounds (hits, swings...), on top of the effects volume
        public float voiceVolume = 1; // the fighters' voice lines, on top of the effects volume (the announcer is effects only)
        public float crowdVolume = 1; // the crowd, on top of the effects volume

        // Performance (SETTINGS > PERFORMANCE): High has everything; Medium and Low trade looks for speed: the fighter select's
        // and the victory screen's moving backgrounds become still pictures, the finishing blow's burst a lower fidelity one
        // (EffectsView liteFinish); Low also draws the fighters' abilities as plain
        // glowing balls and blocks (EffectsView / ProjectilesView lowFx), hits with a small simple mark, and the victory
        // screen's effects at half. Saved between runs.
        public const int PerformanceLow = 0, PerformanceMedium = 1, PerformanceHigh = 2;
        public int performance = PerformanceHigh;

        // Reduced Motion (SETTINGS): the victory screen holds its shot still (no pushes, no bumps), its background still, and
        // its effects lighter. Saved between runs.
        public bool reducedMotion;

        // SETTINGS > GRAPHICS > SELECT BACKGROUND: STILL shows the fighter select's background as a still picture (as on
        // Medium / Low particles) whatever the performance level. Saved between runs.
        public bool selectBgStill;

        public void SetSelectBgStill(bool on)
        {
            selectBgStill = on;
            PlayerPrefs.SetInt("bc.selectBgStill", on ? 1 : 0);
            PlayerPrefs.Save();
        }

        // OPTIONS > FX ART: the new 60 fps effect pack (StreamingAssets/fx60), or the old effects (EffectsView.Fx60.cs)
        public void SetFx60(bool on)
        {
            View.EffectsView.Fx60On = on;
            PlayerPrefs.SetInt("bc.fx60", on ? 1 : 0);
            PlayerPrefs.Save();
        }

        public void SetReducedMotion(bool on)
        {
            reducedMotion = on;
            PlayerPrefs.SetInt("bc.reducedMotion", on ? 1 : 0);
            PlayerPrefs.Save();
        }

        // Reduce Flashes (SETTINGS): the full-screen flashes are gone, and a cut that went to white goes to dark. Saved between runs.
        public bool reducedFlashes;

        public void SetReducedFlashes(bool on)
        {
            reducedFlashes = PostFx.reducedFlashes = on;
            PlayerPrefs.SetInt("bc.reducedFlashes", on ? 1 : 0);
            PlayerPrefs.Save();
        }

        public void SetPerformance(int level)
        {
            performance = Mathf.Clamp(level, PerformanceLow, PerformanceHigh);
            if (Gfx.Current.particles != performance) { Gfx.Current.particles = performance; Gfx.Set(Gfx.Current); }
            else { PlayerPrefs.SetInt("bc.performance", performance); PlayerPrefs.Save(); }
        }

        public void ApplySound(bool save = true)
        {
            musicVolume = Mathf.Clamp01(musicVolume);
            sfxVolume = Mathf.Clamp01(sfxVolume);
            hitVolume = Mathf.Clamp01(hitVolume);
            voiceVolume = Mathf.Clamp01(voiceVolume);
            crowdVolume = Mathf.Clamp01(crowdVolume);
            music.on = musicOn;
            music.Shuffle = shuffle;
            music.userVolume = musicVolume;
            sfx.volume = Sfx.BaseVolume * sfxVolume;
            if (combatAudio != null) combatAudio.volume = sfxVolume * hitVolume;
            if (voiceLines != null) { voiceLines.volume = sfxVolume * voiceVolume; voiceLines.Refresh(); }
            if (!save) return;
            PlayerPrefs.SetInt("bc.musicOn", musicOn ? 1 : 0);
            PlayerPrefs.SetInt("bc.shuffle", shuffle ? 1 : 0);
            PlayerPrefs.SetFloat("bc.musicVolume", musicVolume);
            PlayerPrefs.SetFloat("bc.sfxVolume", sfxVolume);
            PlayerPrefs.SetFloat("bc.hitVolume", hitVolume);
            PlayerPrefs.SetFloat("bc.voiceVolume", voiceVolume);
            PlayerPrefs.SetFloat("bc.crowdVolume", crowdVolume);
            PlayerPrefs.SetString("bc.musicOff", music.OffList); // songs left out of the cycle
            PlayerPrefs.Save();
        }
        GameUI ui;
        float viewTime;
        public float ViewTime => viewTime; // (the HUD's clock: a clip being saved runs on it too)
        // The fighters', shots' and effects' own clock: it runs at the game's pace (slow motion slows it, a frame step steps
        // it a tick at a time, a stopped frame step stops it), where viewTime runs on (the stage, the menus).
        float gameTime;
        // The Combat VFX Test Arena (Runtime/Arena: its scene, CombatVFX_TestArena, is open): the game starts straight into
        // it, never shows the menus and never saves the setup. null: the game as usual.
        public VfxArena arena;
        public string toast;
        public float toastUntil;

        void Awake()
        {
            // The graphics settings (SETTINGS > GRAPHICS: Runtime/Render/GfxSettings.cs): vsync, the frame cap, shadows, AA,
            // the post stack... Applied once the camera and the sun exist (SetupScene).
            Gfx.Load();
            Gfx.Changed += () => performance = Gfx.Current.particles; // (the PARTICLES row is the old PERFORMANCE level)
            // every shader of ours loaded and compiled now, not the first time its effect shows in the middle of a match
            try { Mats.WarmUp(); }
            catch (Exception e) { Debug.LogWarning("Brawl Circuit: shader warm-up skipped: " + e.Message); }
            try
            {
                string sa = Application.streamingAssetsPath;
                GameData.LoadFromDirectory(Path.Combine(sa, "data"));
                ModelLibrary.Load(sa);
            }
            catch (Exception e)
            {
                mode = Mode.Error;
                error = "Could not load game data from StreamingAssets.\nRun `node tools/export-data.mjs && node tools/sync-unity.mjs` in the repo.\n\n" + e.Message;
                Debug.LogError(error);
            }
            SetupScene();
            LoadSetup();
            Gfx.Apply();
            ui = new GameUI(this);
            CodeWarmup.Begin(); // (every method compiled now, not the first time a move needs it)
            Benchmark.FromCommandLine(this); // (-bcbench: the reproducible performance tests, docs/GRAPHICS.md)
            if (VfxArenaScene.Current != null && mode != Mode.Error)
            {
                arena = new VfxArena(this, VfxArenaScene.Current);
                arena.Begin();
            }
        }

        // --- The Move Lab from QUICK PLAY (GameUI.QuickPlay.cs) -------------------------------------------------------------
        // The VFX arena opened in this scene (as the CombatVFX_TestArena scene would at boot), and closed again.
        public bool labFromMenu;
        GameObject labMarker;

        public void OpenMoveLab()
        {
            if (arena != null || mode == Mode.Error) return;
            labMarker = new GameObject("Move Lab");
            labMarker.transform.SetParent(transform, false);
            var scene = labMarker.AddComponent<VfxArenaScene>(); // (its fighter and dummy: Darwin and DudDud)
            arena = new VfxArena(this, scene);
            labFromMenu = true;
            arena.Begin();
        }

        public void CloseMoveLab()
        {
            if (arena == null) return;
            arena.End();
            arena = null;
            if (labMarker != null) Destroy(labMarker);
            labMarker = null;
            labFromMenu = false;
            QuitToMenu();
            SetFrameStep(false);
            devSpeed = 1;
            musicOn = PlayerPrefs.GetInt("bc.musicOn", 1) == 1; // (the arena turns the music off for its run)
            ApplySound(false);
        }

        void SetupScene()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.1f, 0.18f);
            cameraRig = new CameraRig(cam);
            var listener = FindAnyObjectByType<AudioListener>();
            if (listener == null) listener = cam.gameObject.AddComponent<AudioListener>();
            sfx = new Sfx(gameObject);
            voiceLines = new VoiceLines(gameObject, sfx);
            music = new Music(gameObject);
            feel = gameObject.AddComponent<CombatFeel>();
            combatAudio = new CombatAudio(gameObject, sfx, () => CombatFeel.AudioTuning);
            feel.combatAudio = combatAudio;
            combatAudio.lines = voiceLines;          // a fighter's grunts give way to his lines...
            voiceLines.onLine = combatAudio.CutVoice; // ...and a line cuts the grunt he was making
            if (!listener.TryGetComponent(out feel.limiter)) feel.limiter = listener.gameObject.AddComponent<MixLimiter>(); // keeps the final mix from clipping

            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) l.enabled = false;
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50, -30, 0);
            sun.transform.SetParent(transform, false);
            // the ambient as a gradient: the sky over the fighters' tops, a cooler level light, a darker warmer ground under
            // them (their undersides read as shaded instead of flat); a stage's "light" block recolours it (SceneryStage)
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.50f, 0.55f, 0.72f);
            RenderSettings.ambientEquatorColor = new Color(0.45f, 0.48f, 0.6f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.33f, 0.36f);
            Gfx.sun = sun;
            Gfx.cam = cam;
            Gfx.post = cam.GetComponent<PostFx>() ?? cam.gameObject.AddComponent<PostFx>(); // bloom, grading, FXAA, AO (Runtime/Render/PostFx.cs)
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 900;
            RenderSettings.fogEndDistance = 2000;

            viewRoot = new GameObject("Views").transform;
            viewRoot.SetParent(transform, false);
        }

        // --- Setup persistence ------------------------------------------------------------
        void LoadSetup()
        {
            musicOn = PlayerPrefs.GetInt("bc.musicOn", 1) == 1;
            shuffle = PlayerPrefs.GetInt("bc.shuffle", 0) == 1;
            musicVolume = PlayerPrefs.GetFloat("bc.musicVolume", 1);
            sfxVolume = PlayerPrefs.GetFloat("bc.sfxVolume", 1);
            hitVolume = PlayerPrefs.GetFloat("bc.hitVolume", 1);
            voiceVolume = PlayerPrefs.GetFloat("bc.voiceVolume", 1);
            crowdVolume = PlayerPrefs.GetFloat("bc.crowdVolume", 1);
            music.OffList = PlayerPrefs.GetString("bc.musicOff", "");
            platforms = PlayerPrefs.GetInt("bc.platforms", 0) == 1;
            stageLayout = StageLayouts.Clean(PlayerPrefs.GetString("bc.stageLayout", ""));
            stageBf = PlayerPrefs.GetInt("bc.stageBf", 0) == 1 && HasForms(stageId);
            stageFilter = PlayerPrefs.GetInt("bc.stageFilter", -1);
            if (Array.IndexOf(StageFilters, stageFilter) < 0) stageFilter = -1;
            performance = Gfx.Current.particles; // (SETTINGS > GRAPHICS > PARTICLES; the old "bc.performance" key carried over)
            reducedMotion = PlayerPrefs.GetInt("bc.reducedMotion", 0) == 1;
            reducedFlashes = PostFx.reducedFlashes = PlayerPrefs.GetInt("bc.reducedFlashes", 0) == 1;
            View.EffectsView.Fx60On = PlayerPrefs.GetInt("bc.fx60", 1) == 1;
            selectBgStill = PlayerPrefs.GetInt("bc.selectBgStill", 0) == 1;
            randomOff.Clear();
            foreach (var id in PlayerPrefs.GetString("bc.randomOff", "").Split(',')) if (id.Length > 0) randomOff.Add(id);
            string modeName = PlayerPrefs.GetString("bc.mode", "solo");
            teamBattle = modeName == "team";
            devMode = modeName == "dev";
            ApplySound(false);
            players.Clear();
            string s = PlayerPrefs.GetString("bc.setup", "");
            int oldStocks = 3; // (a save from before the rule sets: their stocks go to STANDARD)
            if (s.Length > 0)
            {
                try
                {
                    var parts = s.Split('|');
                    stageId = parts[0];
                    oldStocks = int.Parse(parts[1]);
                    for (int i = 2; i < parts.Length; i++)
                    {
                        var p = parts[i].Split(',');
                        var ps = new PlayerSetup { charId = p[0], control = p[1], cpuLevel = int.Parse(p[2]), tapJump = p[3] == "1", random = p.Length > 4 && p[4] == "1", preset = p.Length > 5 ? p[5] : "",
                            team = p.Length > 6 && int.TryParse(p[6], out int tm) ? Mathf.Clamp(tm, 0, 3) : (i - 2) % 2, // (an older save: red, blue, red, blue)
                            charm = p.Length > 7 ? p[7] : "", skin = p.Length > 8 && int.TryParse(p[8], out int sk) ? Mathf.Max(0, sk) : 0,
                            skin2 = p.Length > 9 && int.TryParse(p[9], out int sk2) ? Mathf.Max(0, sk2) : 0 };
                        if (ControlPresets.Find(ps.preset) == null) ps.preset = "";
                        if (!GameData.CharacterOrder.Contains(ps.charId)) ps.charId = GameData.CharacterOrder[i % GameData.CharacterOrder.Count];
                        if (ps.control.StartsWith("pad:") || Controllers.IsJoyConPair(ps.control)) ps.control = "pad:-1"; // device ids change between sessions: wait for a controller
                        players.Add(ps);
                    }
                }
                catch (Exception)
                {
                    players.Clear();
                }
            }
            RulePresets.Load(oldStocks);
            if (stageId != "random" && GameData.Stages.TryGetValue(stageId, out var picked)) stageId = picked.id; // (a map since remade: its new one)
            if (stageId != "random" && !GameData.StageOrder.Contains(stageId) && !GameData.TrainingStageOrder.Contains(stageId)) stageId = GameData.StageOrder.Count > 0 ? GameData.StageOrder[0] : "circuit";
            if (players.Count < 2)
            {
                players.Clear();
                players.Add(new PlayerSetup { charId = "sassy", control = "kbA", team = 0 });
                players.Add(new PlayerSetup { charId = "donny", control = "cpu", cpuLevel = 5, team = 1 });
                // Connected controllers take the first slots: P1, then P2 instead of the CPU.
                var pads = Controllers.Pads();
                if (pads.Count > 0) players[0].control = "pad:" + pads[0].deviceId;
                if (pads.Count > 1) players[1].control = "pad:" + pads[1].deviceId;
            }
            AssignPads();
        }

        // A player slot set to a controller that isn't connected (a saved setup, or one
        // unplugged) is waiting for one.
        public static bool PadMissing(string control)
        {
            if (control.StartsWith("pad:")) return DeviceById(int.Parse(control.Substring(4))) == null;
            if (!Controllers.IsJoyConPair(control)) return false;
            var (l, r) = Controllers.JoyConsOf(control);
            return l == null || r == null;
        }

        // Hand connected controllers that no player has to the slots waiting for one, in order.
        public void AssignPads()
        {
            var free = new List<InputDevice>();
            foreach (var d in Controllers.Pads())
            {
                bool owned = players.Exists(p => Controllers.Uses(p.control, d));
                if (!owned) free.Add(d);
            }
            foreach (var p in players)
                if (free.Count > 0 && PadMissing(p.control))
                {
                    p.control = "pad:" + free[0].deviceId;
                    free.RemoveAt(0);
                }
        }

        public void SaveSetup()
        {
            if (arena != null) return; // (the VFX arena's fighters are its own: your saved setup stays as it was)
            var parts = new List<string> { stageId, Rules.stocks.ToString() }; // (the stocks: for an older build reading it)
            foreach (var p in players) parts.Add(string.Join(",", p.charId, p.control, p.cpuLevel.ToString(), p.tapJump ? "1" : "0", p.random ? "1" : "0", p.preset ?? "", p.team.ToString(), p.charm ?? "", p.skin.ToString(), p.skin2.ToString()));
            PlayerPrefs.SetString("bc.setup", string.Join("|", parts));
            PlayerPrefs.SetString("bc.mode", devMode ? "dev" : teamBattle ? "team" : "solo");
            PlayerPrefs.SetInt("bc.platforms", platforms ? 1 : 0);
            PlayerPrefs.SetString("bc.stageLayout", stageLayout);
            PlayerPrefs.SetInt("bc.stageBf", stageBf ? 1 : 0);
            PlayerPrefs.SetInt("bc.stageFilter", stageFilter);
            PlayerPrefs.SetString("bc.randomOff", string.Join(",", randomOff));
            PlayerPrefs.Save();
        }

        public static InputDevice DeviceById(int id)
        {
            foreach (var d in InputSystem.devices) if (d.deviceId == id) return d;
            return null;
        }

        // --- Match lifecycle -------------------------------------------------------------------
        public void StartMatch()
        {
            if (mode == Mode.Error) return;
            foreach (var h in FighterView.MotionHistory) h.Clear(); // (the motion log starts over with the match)
            recording = null;
            if (watching != null) { LaunchReplay(); return; } // (GameLoop.Replay.cs)
            if (online != null) { LaunchOnline(); return; } // (GameLoop.Online.cs)
            // a team battle needs two teams at least
            if (teamBattle && !devMode && players.TrueForAll(p => p.team == players[0].team))
            {
                Toast("Everyone's on the same team: pick another team for someone");
                return;
            }
            AssignPads();
            if (run == null) SaveSetup(); // (a mode's own line-up isn't the player's)
            Teardown();
            if (!training && GameData.TrainingStageOrder.Contains(stageId) && GameData.StageOrder.Count > 0) stageId = GameData.StageOrder[0]; // (a training stage outside training)
            var roll = rolled != null && rolled.chars.Count == players.Count ? rolled : Roll(); // (rolled as the match was read ahead: GameLoop.Loading.cs)
            rolled = null;
            reading = null;
            (matchStageId, matchBf) = (roll.stage, roll.bf);
            var rules = arena != null || run != null ? new MatchRules() : Rules; // (the VFX arena and the modes: plain rules)
            var cfg = new WorldConfig { stageId = matchStageId, seed = (uint)Environment.TickCount, stocks = rules.stocks, platforms = platforms, battlefield = matchBf, layout = stageLayout, endless = devMode || training,
                                        skipCountdown = arena != null, timeBattle = rules.timed, timeLimit = rules.TimeLimitSeconds, surge = rules.surge,
                                        surgeRate = rules.SurgeRate, launchRate = rules.LaunchRate, movement = MatchRules.Movement, supers = rules.Supers, hazards = rules.hazards, items = rules.items };
            presets.Clear();
            foreach (var p in players)
            {
                // A named control preset brings its own tap jump and right stick settings (and mapping, see Poll).
                var pre = p.control != "cpu" ? ControlPresets.Find(p.preset) : null;
                presets.Add(pre);
                string who = roll.chars[cfg.players.Count];
                cfg.players.Add(new PlayerConfig { charId = who, tapJump = pre != null ? pre.tapJump : p.tapJump, ko = p.control == "cpu" ? KoStyles.Own : GameUI.CustomKo(who), // (the computer's fighters show off their own)
                    cStickTilt = pre != null && pre.CStickTilt, team = teamBattle && !devMode ? p.team : -1, charm = null }); // (the Knight's charms are out for now: no picker on the select, none in the match)
            }
            run?.Setup(cfg);
            Launch(cfg);
            run?.Begin(world);
            BeginRecording(cfg);
        }

        // Into a mode's match, by the same fade as any other. `line`: who plays it, the player first.
        public void StartRun(ModeRun mode, string stage, bool asTraining, params PlayerSetup[] line)
        {
            if (startFadeAt >= 0 || this.mode != Mode.Menu) return;
            players.Clear();
            players.AddRange(line);
            stageId = stage;
            stageBf = false;
            stageLayout = null;
            teamBattle = mode.Teams;
            devMode = showDebug = false;
            training = asTraining;
            rolled = null;
            run = mode;
            RequestStart();
        }

        // The match itself, from its config: the world, the controls of `players` (the versus setup, or a story fight's
        // lineup), the stage and the fighters' views. `presets` is filled in by the caller, one per player.
        void Launch(WorldConfig cfg)
        {
            var clock = new LoadClock("match");
            world = SimWorld.Create(cfg);
            koPicks = cfg.players.ConvertAll(p => p.ko ?? "");
            clock.Lap("rules");

            cpus.Clear();
            devices.Clear();
            controlKinds.Clear();
            bool kbBUsed = players.Exists(p => p.control == "kbB");
            for (int i = 0; i < players.Count; i++)
            {
                var p = players[i];
                cpus.Add(p.control == "cpu" ? new CpuController(i, training ? 0 : p.cpuLevel, cfg.seed + 17u * (uint)(i + 1)) : null);
                if (training) lab.Apply(cpus[i]); // (what this dummy does: the training menu)
                devices.Add(p.control.StartsWith("pad:") ? DeviceById(int.Parse(p.control.Substring(4))) : null);
                controlKinds.Add(p.control == "kbA" && !kbBUsed ? "kbA+c" : p.control);
            }

            var stage = world.BaseStage; // with the standard platforms, if they're on (a walk-off in its Battlefield form, if that is)
            cameraRig.cam.backgroundColor = Mats.Hex(stage.sky);
            RenderSettings.fogColor = Mats.Hex(stage.fog);
            stageView = new StageView(viewRoot, stage, cameraRig.cam.aspect);
            if (Gfx.post != null) Gfx.post.stage = StageGrade.For(stage, stageView.lighting); // the stage's colour grade (PostFx: its "look" profile, else its "grade"), its air and tone
            if (stageView.living != null) // (its gusts, its waterfall, Gaara's sand)
            {
                stageView.living.play = (id, v) => PlayUi(id, v);
                stageView.living.clip = id => sfx?.Clip(id);
                stageView.living.volume = sfxVolume * Sfx.BaseVolume;
            }
            clock.Lap("stage");
            var counts = new Dictionary<string, int>();
            var taken = new Dictionary<string, HashSet<int>>();
            var alts = fighterAlts = new int[world.fighters.Count];
            foreach (var f in world.fighters)
            {
                counts.TryGetValue(f.charId, out int alt);
                // (an M&M's partner is her leader's colours, not a second fighter's hue-shifted alt: Yellow stays yellow)
                if (f.duoSecond && f.duoMate < alts.Length) alt = alts[f.duoMate];
                else counts[f.charId] = alt + 1;
                // a fighter that comes in several colours / skins: the one picked, or the next one nobody else on him has (a duo's
                // partner: its own pick from its own profile's, never the same one as its leader: two different M&M's)
                var cdef = GameData.Character(f);
                string profId = f.duoSecond && cdef.duo?.partnerProfile != null ? cdef.duo.partnerProfile : cdef.modelProfile;
                if (ModelLibrary.Profiles.TryGetValue(profId ?? "", out var prof) && prof.skins.Count > 0)
                {
                    int owner = f.duoSecond ? f.duoMate : f.port;
                    int pick = owner >= 0 && owner < players.Count ? (f.duoSecond ? players[owner].skin2 : players[owner].skin) : 0;
                    string leadName = f.duoSecond && f.duoMate >= 0 && f.duoMate < alts.Length ? SkinNameOf(world.fighters[f.duoMate], alts[f.duoMate]) : null;
                    int kinds = prof.skins.Count + 1;
                    string key = f.charId + (f.duoSecond ? "#2" : "");
                    if (!taken.TryGetValue(key, out var used)) taken[key] = used = new HashSet<int>();
                    if (pick == ModelProfile.CopySkin) { alts[f.port] = alt = pick; kinds = 0; } // (Story's copies: all in the one look)
                    int want = kinds > 0 ? pick % kinds : pick;
                    if (pick == PlayerSetup.SkinRandom) // RANDOM: any one nobody else on him has (nor, a partner, its leader's)
                    {
                        var free = new List<int>();
                        for (int c = 0; c < kinds; c++)
                            if (!used.Contains(c) && (leadName == null || prof.SkinName(c) != leadName)) free.Add(c);
                        want = free.Count > 0 ? free[UnityEngine.Random.Range(0, free.Count)] : UnityEngine.Random.Range(0, kinds);
                    }
                    alt = want;
                    for (int k = 0; k < kinds; k++)
                    {
                        int c = (want + k) % kinds;
                        if (used.Contains(c) || (leadName != null && prof.SkinName(c) == leadName)) continue;
                        alt = c;
                        break;
                    }
                    used.Add(alt);
                    // a second pick of its own (Iron Man's Tony, under whichever suit): in altIndex's hundreds
                    if (prof.skinProfile2 != null && ModelLibrary.Profiles.TryGetValue(prof.skinProfile2, out var prof2) && prof2.skins.Count > 0)
                    {
                        int pick2 = f.port < players.Count ? players[f.port].skin2 : 0, kinds2 = prof2.skins.Count + 1;
                        int alt2 = pick2 == PlayerSetup.SkinRandom ? UnityEngine.Random.Range(0, kinds2) : pick2 % kinds2;
                        alt += 100 * alt2;
                    }
                }
                alts[f.port] = alt;
                var fdef = GameData.Character(f);
                fighterViews.Add(new FighterView(viewRoot, f, fdef, alt) { morphPuff = MorphPuff });
                fighterViews[fighterViews.Count - 1].ReadySurge();
                // team battle: the ring under them in their team's colour
                if (world.teams) fighterViews[fighterViews.Count - 1].SetTeam(f.team);
                // every fighter (player or CPU, any character) gets hit reactions: their views join CombatFeel
                feel.Register(f.port, fighterViews[fighterViews.Count - 1]);
            }
            Bench();
            clock.Lap("fighters");
            effects = new EffectsView(viewRoot) { viewRect = cameraRig.ViewRect, cam = cameraRig.cam, lowFx = performance == PerformanceLow,
                                              liteFinish = performance < PerformanceHigh, bonePos = BoneAt, propBottom = PropBottomAt, anchorDrag = AnchorDragAt, koStyle = KoOf };
            effects.WarmKo(world);
            effects.WarmFinish(); // (the finishing blow's burst ready before it's needed)
            clock.Lap("effects");
            launchDebug = new LaunchDebug(viewRoot);
            combatDebug = new CombatDebug(viewRoot);
            moveDebug?.Destroy();
            moveDebug = new LocomotionDebug(viewRoot);
            bubbles = new OffscreenBubbles(viewRoot, world.fighters.Count);
            if (HomeRunNow != null) homeRunView = new HomeRunView(viewRoot, stageView, (float)HomeRunNow.best);
            projectilesView = new ProjectilesView(viewRoot, effects, alts) { lowFx = performance == PerformanceLow };
            FighterView.FloorColour = Mats.Hex(world.Stage.deck); // (what his camouflage matches)
            // every prop model these fighters could put on the stage, loaded now rather than mid-fight
            var matchChars = new List<string>();
            foreach (var view in fighterViews) matchChars.Add(view.Def.id);
            foreach (var f in world.fighters) if (f.squad != null) foreach (var id in f.squad) if (!matchChars.Contains(id)) matchChars.Add(id);
            ProjectilesView.Preload(matchChars);
            clock.Lap("projectiles");
            EffectsView.PreloadSheets(matchChars);
            clock.Lap("sheets");
            EffectsView.PreloadModels(matchChars);
            clock.Lap("props");
            ui.WarmHud();
            clock.Lap("hud");
            BreakerScenes.Preload(matchChars); // (and their Circuit Breaker cutscenes' sets)
            clock.Lap("cutscenes");
            cameraRig.Snap();
            floorReflection = FloorReflection.Create(cameraRig.cam, viewRoot, world.Stage); // (a glossy floor: the fighters mirrored in it)
            BeginEntrance();
            clock.Lap("entrance");
            clock.Log();
            mode = Mode.Match;
            if (training)
            {
                lab.Begin(world, players.ConvertAll(p => p.control == "cpu").ToArray());
                bool placed = lab.spot == "centre" || lab.Reset(world); // (the reset spot picked in the training menu)
                if (run == null) Toast(placed ? "Training: pause for the training menu, 0 resets" : "Training: no ledge on this stage, so everyone starts on their spawns", 3);
            }
            paused = pauseHeard = false;
            resultsShown = false;
            ui.ResultsReset();
            goTimer = 0;
            acc = 0;
        }

        // The mode's match is over (or left): back to its own screen.
        public void LeaveRun()
        {
            var was = run;
            was?.GiveUp(); // (nothing, if the fight was played out)
            QuitToMenu();
            ui.RunOver(was);
        }

        // HOME-RUN's end: again at once, or back. True: this match is gone.
        bool HomeRunOver()
        {
            var kb = Keyboard.current;
            bool again = kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame), leave = kb != null && kb.escapeKey.wasPressedThisFrame;
            foreach (var d in Controllers.Pads())
            {
                var mi = Controllers.PollMenu(d);
                again |= mi.confirm;
                leave |= mi.back;
            }
            if (again) { PlayUi("ui/menu_select", 0.9f); StartMatch(); }
            else if (leave) { PlayUi("ui/menu_back", 0.6f); LeaveRun(); }
            return again || leave;
        }

        public void QuitToMenu()
        {
            bool early = world != null && world.phase != "gameover";
            Teardown();
            world = null;
            run = null;
            watching = recording = null;
            mode = Mode.Menu;
            paused = pauseHeard = false;
        }

        void Teardown()
        {
            ui?.HubLeave(); // (the menus' arena puts its light back before a stage sets its own)
            if (Gfx.post != null) Gfx.post.stage = StageGrade.Default;
            FinishEntrances();
            entranceT = -1;
            resultsStage?.Destroy();
            resultsStage = null;
            EndBreakerScene();
            stageView?.Destroy();
            stageView = null;
            floorReflection?.Destroy();
            floorReflection = null;
            homeRunView?.Destroy();
            homeRunView = null;
            foreach (var v in fighterViews) v.Destroy();
            fighterViews.Clear();
            foreach (var b in bench.Values) { b.view.Destroy(); Destroy(b.home); }
            bench.Clear();
            contactShadows?.Destroy();
            contactShadows = null;
            projectilesView?.Destroy();
            projectilesView = null;
            bubbles?.Destroy();
            bubbles = null;
            effects?.Clear();
            feel?.Clear();
            voiceLines?.StopAll();
            sfx?.StopHeld();
            Controllers.StopAllRumble();
        }

        InputFrame Poll(int port, bool firstTick)
        {
            string kind = controlKinds[port];
            if (arena != null && arena.Scripted(port, out var scripted)) return scripted; // (the VFX arena's real tests)
            if (arena != null && arena.typing && kind.StartsWith("kb")) return InputFrame.Neutral; // (typing in one of its boxes)
            if (cpus[port] != null) return cpus[port].Think(world);
            bool ghost = world != null && world.fighters.Exists(f => f.player == port && f.ghostOn);
            if (kind == "kbA+c") return Controllers.PollKeyboard(Controllers.LayoutA, true, firstTick, ghost);
            if (kind == "kbA") return Controllers.PollKeyboard(Controllers.LayoutA, false, firstTick, ghost);
            if (kind == "kbB") return Controllers.PollKeyboard(Controllers.LayoutB, false, firstTick, ghost);
            if (Controllers.IsJoyConPair(kind))
            {
                var (l, r) = Controllers.JoyConsOf(kind);
                return Controllers.PollJoyConPair(l, r, firstTick, presets[port] != null && presets[port].CStick, ghost);
            }
            return Controllers.PollPad(devices[port], firstTick, presets[port], ghost);
        }

        // Rumble a player's controller (unless their preset turned rumble off).
        // (port: a fighter's; an M&M's partner rumbles its player's controller only while the player is driving it)
        void RumblePort(int port, float strength, float seconds)
        {
            if (world != null && port >= 0 && port < world.fighters.Count)
            {
                var f = world.fighters[port];
                if (f.duoMate >= 0 && !f.duoLead) return;
                port = f.player;
            }
            if (port < 0 || port >= devices.Count) return;
            if (presets[port] != null && !presets[port].rumble) return;
            Controllers.Rumble(devices[port], strength, seconds);
        }

        // tickInFrame: which of this frame's ticks it is (0, 1...): sounds keep the ticks' spacing whatever the frame rate
        void Tick(bool firstTick, int tickInFrame = 0)
        {
            if (watching != null) { if (ReplayTick() is InputFrame[] kept) RunTick(kept, tickInFrame); return; }
            if (online != null) { NetTick(firstTick, tickInFrame); return; }
            var inputs = new InputFrame[world.PlayerCount]; // (one a player: an M&M's partner plays itself, Sim/Engine/Duo.cs)
            for (int i = 0; i < inputs.Length; i++) inputs[i] = Poll(i, firstTick);
            motionScript?.Inputs(world, inputs); // (once a tick: the recorder's scripted run, Sim/Ai/MotionRuns.cs)
            run?.Inputs(world, inputs);
            if (recording != null)
            {
                for (int i = 0; i < inputs.Length; i++) inputs[i] = Replay.Rounded(inputs[i]); // (played exactly as it's kept)
                recording.Add(inputs);
            }
            RunTick(inputs, tickInFrame);
            recording?.After(world);
            motionScript?.After(world);
        }

        // A tick played with these inputs.
        void RunTick(InputFrame[] inputs, int tickInFrame)
        {
            world.Step(inputs);
            ShowTick(tickInFrame);
        }

        // ...and shown: its events drawn, heard and felt. (An online match's ticks are played by Rollback: NetTick, GameLoop.Online.cs.)
        void ShowTick(int tickInFrame)
        {
            if (training) lab.OnTick(world); // the combo counter, locked damage put back (Sim/Engine/TrainingLab.cs)
            run?.OnTick(world);
            foreach (var e in world.events) if (e.type == "breaker") CloseUp(e);
            PostFx.reducedMotion = reducedMotion;
            feel.OnTick(world, tickInFrame); // measures the tick's hits: reactions and impact sounds (before the sparks, which use it)
            arena?.OnTick(world);
            launchDebug?.OnTick(world);
            combatDebug?.OnTick(world, showDebug);
            using (HitFxMark.Auto()) effects.OnEvents(world);
            stageView?.OnEvents(world); // (the stage's own: cracks in Titans Tower: Inside's glass)
            foreach (var e in world.events)
            {
                // a Circuit Breaker's catch: the camera closes in on it for its slow motion (game time: SLOWMO_RATE of it)
                if (e.type == "breakerEnd" && e.port >= 0 && e.port < world.fighters.Count && BreakerScenes.For(e.id)?.cinema == true) // (its last blow lands here: close on the two of them)
                {
                    var a = world.fighters[e.port];
                    var v = a.grabPartner >= 0 ? world.fighters[a.grabPartner] : a;
                    cameraRig.Focus(new Vector2((float)(a.x + v.x) / 2, (float)a.y + (float)GameData.Character(a).height * 0.6f), 1.1f, 74);
                }
                if (e.type == "slowmo" && e.port >= 0 && e.port < world.fighters.Count && (world.fighters[e.port].grabPartner >= 0 || BreakerScenes.For(GameData.Character(world.fighters[e.port]).breaker?.scene)?.cinema != true)) // (not her second, after the scene: already framed)
                {
                    var a = world.fighters[e.port];
                    var v = a.grabPartner >= 0 ? world.fighters[a.grabPartner] : a;
                    float h = (float)GameData.Character(v).height;
                    cameraRig.Focus(new Vector2((float)(a.x + v.x) / 2, (float)(a.y + v.y) / 2 + h * 0.5f), (float)e.level / 60f);
                }
                if (e.type == "kroCut" && e.port >= 0 && e.port < world.fighters.Count) // Thousand Cuts: close on the one being cut, closer with every one
                {
                    var v = world.fighters[e.port];
                    float h = (float)GameData.Character(v).height;
                    cameraRig.Focus(new Vector2((float)v.x, (float)v.y + h * 0.5f), 0.75f, Mathf.Max(h * 2.3f, h * 3.6f - (float)e.level * h * 0.1f));
                }
                // ...and its end, the Jade Fall: up to his hands for the signs, back for the kunai over them, down with it, and wide for the burst
                if (e.port >= 0 && e.port < world.fighters.Count)
                {
                    float x = (float)e.x, y = (float)e.y;
                    if (e.type == "kroAbove" || e.type == "kroSign") cameraRig.Focus(new Vector2(x, y), 0.6f, 48);
                    else if (e.type == "kroSummon") cameraRig.Focus(new Vector2(x - world.fighters[e.port].facing * 5, y + 50), 0.95f, 162);
                    else if (e.type == "kroStrike") cameraRig.Focus(new Vector2(x, y + 22), 0.6f, 98);
                    else if (e.type == "kroBurst") cameraRig.Focus(new Vector2(x, y + 26), 0.45f, 135);
                }
                // a shield hit ripples over the bubble from where it struck
                if (e.type == "shieldHit" && e.port >= 0 && e.port < fighterViews.Count) fighterViews[e.port].ShieldHit((float)e.x, (float)e.y, Mathf.Clamp01((float)e.dmg / 14f));
                // a parry or a counter catching a blow flashes that body white twice; a grab flashes whoever's caught yellow twice
                if ((e.type == "parry" || e.type == "counter" || e.type == "grab") && e.port >= 0 && e.port < fighterViews.Count)
                {
                    bool grab = e.type == "grab";
                    var bc = grab ? FighterView.BlinkYellow : FighterView.BlinkWhite;
                    fighterViews[e.port].Blink(bc, 2, grab ? 4 : 5);
                }
                // the finishing blow: freeze, zoom in, the burst over the screen (EffectsView.FinishBlast)
                if (finishCool <= 0 && Feel.CombatFeel.Info(e, out var fin) && Feel.CombatFeel.IsFinisher(e, fin) && e.port >= 0 && e.port < world.fighters.Count)
                    StartFinish(e);
            }
            ui.OnEvents(world); // KO call-outs
            using (HitFxMark.Auto()) effects.OnFighters(world);
            using (SoundMark.Auto())
            {
                sfx.OnEvents(world);
                voiceLines.OnEvents(world);
                sfx.OnPhase(world);
            }
            RumbleForEvents();
        }

        // An ultimate set off: the picture glitches, and while the match holds still for its call-out the camera is right in on them.
        void CloseUp(SimEvent e)
        {
            PostFx.Glitch();
            if (world.breakerScene != "call" || e.port < 0 || e.port >= world.fighters.Count) return;
            var f = world.fighters[e.port];
            float tall = (float)GameData.Character(f).height;
            // (a little under their middle: the fighters' panels cover the bottom of the picture; room over them for a raised arm)
            cameraRig.Focus(new Vector2((float)f.x, (float)f.y + tall * 0.55f), world.breakerFrames / 60f, Mathf.Clamp(tall * 2.6f, 38, 70));
        }

        // A Circuit Breaker's cutscene (Sim Breaker.cs: the match held while it plays): built as it begins, played on the sim's
        // clock (breakerFrame, so it holds with the pause), gone when it's over. Its camera has the screen meanwhile.
        void UpdateBreakerScene(float alpha, float dt)
        {
            string id = world.breakerBy >= 0 && world.breakerScene != null && world.breakerScene != "call" ? world.breakerScene : null;
            if (breakerScene != null && breakerScene.id != id) EndBreakerScene();
            if (id != null && breakerScene == null && BreakerScenes.For(id) != null)
            {
                breakerScene = new BreakerScene(transform, world, cameraRig.cam, fighterAlts, c => sfx?.Clip(c), sfxVolume * Sfx.BaseVolume,
                                                performance == PerformanceLow, reducedMotion);
                cameraRig.cam.enabled = false;
            }
            breakerScene?.Update((world.breakerFrame + (paused ? 0 : alpha)) / 60f, viewTime, dt);
            // a cutscene's silence (the crewmate's: out in space): the music fades out for it and back after
            float duck = breakerScene != null && breakerScene.Silent(world.breakerFrame / 60f) ? 0 : 1;
            if (music != null) music.duck = Mathf.MoveTowards(music.duck, duck, Time.unscaledDeltaTime * 3);
        }

        void EndBreakerScene()
        {
            if (breakerScene?.def != null && breakerScene.def.cinema && !reducedMotion && world != null && world.breakerBy < 0) ui.StartSlice(breakerScene.Still());
            breakerScene?.Destroy();
            breakerScene = null;
            if (cameraRig != null) cameraRig.cam.enabled = true;
        }

        // The finishing blow's cinematic for the hit e: the action stops, the camera zooms in on the one hit and swings back
        // out, the stage gives way to the burst (EffectsView.FinishBlast); FinishTime after the hit they launch. seed: drawn
        // seeded (the VFX arena's replays: nobody really launches).
        void StartFinish(SimEvent e, int? seed = null)
        {
            var v = world.fighters[e.port];
            finishFreeze = Mathf.Max(0, FinishTime - v.hitlag / 60f);
            finishShow = FinishTime;
            finishCool = FinishCooldown;
            cameraRig.Focus(new Vector2((float)v.x, (float)v.y + (float)GameData.Character(v).height * 0.5f), FinishZoom);
            if (seed.HasValue) effects.Seeded(seed.Value, () => effects.FinishBlast(world, e, FinishTime * 60, true));
            else effects.FinishBlast(world, e, FinishTime * 60);
        }

        // --- The VFX arena's previews (Runtime/Arena/VfxArena.cs): one effect on its own, drawn and heard by the same code as
        // in a fight, its randomness seeded (the same seed: the same effect) ------------------------------------------------
        public void PreviewHit(SimEvent e, AttackInfo info, Vector2 at, int seed)
        {
            if (world == null || effects == null) return;
            effects.PreviewHit(world, e, info, at, seed);
            var body = e.port >= 0 && e.port < world.fighters.Count ? HitFx.Body(world.fighters[e.port].charId) : null;
            combatAudio?.PreviewImpact(info, body);
        }

        public void PreviewEvent(SimEvent e, int seed)
        {
            if (world == null || effects == null) return;
            effects.PreviewEvent(world, e, seed);
            bool fighter = e.port >= 0 && e.port < fighterViews.Count;
            switch (e.type)
            {
                case "shieldHit": combatAudio?.PreviewShield(e.dmg, HitFx.Empty); break;
                case "shieldBreak": combatAudio?.Play("shield_break", CombatFeel.AudioTuning.launches, 1, 3, 0); break;
                case "parry":
                case "counter": // (as in Tick: their body flashes white twice)
                    if (fighter) fighterViews[e.port].Blink(FighterView.BlinkWhite, 2, 5);
                    break;
            }
        }

        // The finishing blow's cinematic on the hit e (not while one is still cooling down: false).
        public bool PreviewFinish(SimEvent e, int seed)
        {
            if (world == null || effects == null || finishCool > 0 || e.port < 0 || e.port >= world.fighters.Count) return false;
            StartFinish(e, seed);
            combatAudio?.Play("hit_finish", CombatFeel.AudioTuning.launches, 1, 3, 0);
            return true;
        }

        // The arena's readout: effect pieces alive now.
        public int EffectPieces => effects?.Pieces ?? 0;

        void RumbleForEvents()
        {
            foreach (var e in world.events)
            {
                if (e.type == "hit" && !e.pummel)
                {
                    float k = Mathf.Min(1, 0.25f + (float)e.kb / 160f);
                    RumblePort(e.port, k, 0.06f + Mathf.Min(0.2f, (float)e.kb / 1000f));
                    if (e.attacker != e.port) RumblePort(e.attacker, k * 0.5f, 0.05f);
                }
                else if (e.type == "hazardHit" || e.type == "itemHit") RumblePort(e.port, Mathf.Min(1, 0.4f + (float)e.kb / 160f), 0.2f);
                else if (e.type == "ko" || e.type == "shieldBreak")
                    RumblePort(e.port, 1, e.type == "ko" ? 0.4f : 0.3f);
            }
        }

        // --- Dev mode (from the dev menu, between ticks) ----------------------------------------------------------
        public void DevSetPercent(int port, double pct) => world?.SetPercent(port, pct);

        // A fighter turned into the next (dir 1) / previous character on the roster, where they stand.
        public void DevCycleCharacter(int port, int dir)
        {
            if (world == null || port < 0 || port >= world.fighters.Count) return;
            var ids = GameData.CharacterOrder;
            int i = ids.IndexOf(world.fighters[port].baseChar ?? world.fighters[port].charId);
            string id = ids[((i + dir) % ids.Count + ids.Count) % ids.Count];
            world.SwapFighter(port, id);
            players[port].charId = id;
            players[port].random = false;
            SaveSetup();
            NewBody(port, 0); // a new body for them
        }

        // A fighter's body rebuilt for the character they are now (a dev swap; Ben 10 turning into an alien and back).
        void NewBody(int port, int alt)
        {
            fighterViews[port].Destroy();
            feel.Unregister(port);
            var f = world.fighters[port];
            if (f.squad != null && bench.TryGetValue((port, f.squadAt), out var ready)) // (built with the match)
            {
                bench.Remove((port, f.squadAt));
                ready.home.SetActive(true);
                fighterViews[port] = ready.view;
            }
            else fighterViews[port] = new FighterView(viewRoot, f, GameData.Character(f), alt) { morphPuff = MorphPuff };
            if (world.teams) fighterViews[port].SetTeam(f.team);
            feel.Register(port, fighterViews[port]);
        }

        // SQUADS: the bodies of those still to come, built with the match and kept out of sight: building one takes several
        // frames' time, which would show when they come in.
        readonly Dictionary<(int port, int at), (GameObject home, FighterView view)> bench = new Dictionary<(int, int), (GameObject, FighterView)>();

        void Bench()
        {
            foreach (var f in world.fighters)
                for (int k = f.squadAt + 1; f.squad != null && k < f.squad.Length; k++)
                {
                    if (!GameData.Characters.TryGetValue(f.squad[k], out var def)) continue;
                    var home = new GameObject("Bench P" + (f.port + 1) + " " + (k + 1));
                    home.transform.SetParent(viewRoot, false);
                    home.SetActive(false);
                    bench[(f.port, k)] = (home, new FighterView(home.transform, f, def, SquadSkin(f.port, k)) { morphPuff = MorphPuff });
                }
        }

        // Ben 10's Omnitrix (Sim/Engine/Omnitrix.cs): the sim changed who he is (an alien, or himself again after a KO), so
        // his body follows; the alien's own look (no skins), his own skin back as himself.
        void SyncForms()
        {
            for (int i = 0; i < fighterViews.Count && i < world.fighters.Count; i++)
            {
                var f = world.fighters[i];
                if (fighterViews[i].DefId == f.charId) continue;
                if (f.squad != null) { NewBody(i, SquadSkin(i, f.squadAt)); if (fighterAlts != null && i < fighterAlts.Length) fighterAlts[i] = SquadSkin(i, f.squadAt); continue; } // (SQUADS: the next one in)
                NewBody(i, f.charId == (f.baseChar ?? f.charId) && fighterAlts != null && i < fighterAlts.Length ? fighterAlts[i] : 0);
            }
        }

        List<string> koPicks = new List<string>(); // each player's KO effect (PlayerConfig.ko)

        // The KO effect the fighter on this port plays: in a squad, the one picked for whoever is in.
        KoStyle KoOf(int port)
        {
            var f = world.fighters[port];
            var picks = (f.player < koPicks.Count ? koPicks[f.player] : "").Split(',');
            string who = f.baseChar ?? f.charId;
            int at = f.squad != null ? System.Array.IndexOf(f.squad, who) : 0;
            return KoStyles.Of(picks[Mathf.Clamp(at, 0, picks.Length - 1)], who);
        }

        public CpuController Cpu(int port) => port >= 0 && port < cpus.Count ? cpus[port] : null;

        public void DevSetCpu(int port, int level, string behavior)
        {
            var c = Cpu(port);
            if (c == null) return;
            c.level = Mathf.Clamp(level, 1, 9);
            c.behavior = behavior;
            players[port].cpuLevel = c.level;
            SaveSetup();
        }

        // You take over this fighter: your controls swap with theirs (the one you were playing becomes a CPU, at their level).
        public void DevPlayAs(int port)
        {
            if (world == null || port < 0 || port >= players.Count || players[port].control != "cpu") return;
            int me = players.FindIndex(p => p.control != "cpu");
            if (me < 0) return;
            var a = players[me];
            var b = players[port];
            (a.control, b.control) = (b.control, a.control);
            (a.preset, b.preset) = (b.preset, a.preset);
            (a.tapJump, b.tapJump) = (b.tapJump, a.tapJump);
            b.cpuLevel = a.cpuLevel = Mathf.Max(1, cpus[port]?.level ?? a.cpuLevel);
            foreach (int i in new[] { me, port })
            {
                var p = players[i];
                cpus[i] = p.control == "cpu" ? new CpuController(i, p.cpuLevel, (uint)Environment.TickCount + 17u * (uint)(i + 1)) : null;
                devices[i] = p.control.StartsWith("pad:") ? DeviceById(int.Parse(p.control.Substring(4))) : null;
                presets[i] = p.control != "cpu" ? ControlPresets.Find(p.preset) : null;
                controlKinds[i] = p.control;
            }
            bool kbBUsed = players.Exists(p => p.control == "kbB");
            for (int i = 0; i < players.Count; i++) controlKinds[i] = players[i].control == "kbA" && !kbBUsed ? "kbA+c" : players[i].control;
            SaveSetup();
        }

        public void DevResetPositions() => world?.ResetTraining();

        // --- TRAINING (from the training menu, between ticks) ---------------------------------------------------
        // RESET: everyone on the lab's spot (spawns, the ledge, offstage); a stage with no ledge for it: their spawns.
        public void TrainingReset()
        {
            if (world == null) return;
            if (lab.Reset(world)) Toast("Positions & damage reset");
            else Toast("No ledge on this stage: everyone's back on their spawns", 2.4f);
        }

        // Another fighter for `player` (you or a dummy), from the training menu: right where they stand, with their damage and
        // their meter; the stage, the dummies' settings and the lab stay as they are.
        public void TrainingFighter(int player, string id)
        {
            if (world == null || !GameData.Characters.ContainsKey(id) || player < 0 || player >= players.Count) return;
            var f = world.fighters.Find(x => x.player == player && !x.duoSecond);
            if (f == null || (f.baseChar ?? f.charId) == id) return;
            int port = f.port;
            world.SwapFighter(port, id);
            if (world.fighters[port] == f) return; // (not one that can be swapped)
            players[player].charId = id;
            players[player].random = false;
            players[player].skin = players[player].skin2 = 0;
            if (players[player].control != "cpu") koPicks[player] = GameUI.CustomKo(id);
            SaveSetup();
            // (two of the same fighter: the next colours nobody else on them has, as on the fighter select)
            int alt = 0;
            while (world.fighters.Exists(x => x.port != port && x.charId == id && fighterAlts[x.port] == alt)) alt++;
            fighterAlts[port] = alt;
            NewBody(port, alt);
            var chars = new List<string> { id };
            ProjectilesView.Preload(chars);
            EffectsView.PreloadSheets(chars);
            EffectsView.PreloadModels(chars);
            BreakerScenes.Preload(chars);
            ui.WarmHud();
        }

        // A dummy's settings changed in the training menu: on to its CPU.
        public void TrainingApply(int port) => lab.Apply(Cpu(port));

        bool AnyPausePressed()
        {
            var kb = Keyboard.current;
            if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame)) return true;
            foreach (var d in Controllers.Pads()) if (Controllers.PausePressed(d)) return true;
            foreach (var p in players)
                if (Controllers.IsJoyConPair(p.control))
                {
                    var (l, r) = Controllers.JoyConsOf(p.control);
                    if (Controllers.PairPausePressed(l, r)) return true;
                }
            return false;
        }

        // --- The entrances: before the countdown, like Smash, each fighter appears in turn (port order) and says their
        // entry line (voices.json "entry") just after they land. One at a time, each line heard on its own: the next
        // fighter only drops in once the last one has finished speaking (a short beat if they have no line). The
        // 3, 2, 1 starts as soon as the last one starts speaking and runs under their line, timed so it never ends
        // before they're done: FIGHT! never talks over them. The sim doesn't run meanwhile. The same generic entrance
        // for everyone for now (a flash, a drop, dust). Not in dev mode.
        // (the beats at normal speed; all of them, and the fighters' own entrances, play at entrances.json "speed")
        static float EntranceLead => 0.45f / EntranceData.Speed; // the fade in, then the first one drops in
        static float LineDelay => 0.12f / EntranceData.Speed;    // landing -> their line (after the thud)
        static float LineGap => 0.35f / EntranceData.Speed;      // their line done -> the next one drops in
        static float SilentGap => 0.55f / EntranceData.Speed;    // no line: landing -> the next one drops in
        const float FightGap = 0.15f;                            // the last one's line done -> FIGHT! at the soonest
        static float SilentTail => 0.2f / EntranceData.Speed;    // the last one has no line: landing -> 3, 2, 1
        static float DropTime => 0.32f / EntranceData.Speed;     // seconds from appearing to landing
        const float CrowdLine = 1.1f;      // (with three or more fighters: how much of a line the next one waits for)
        const float EntranceMax = 30f;     // (a safety net: never hold the match longer than this)
        float entranceT = -1, entranceEnd;
        float[] enterAt = new float[0], lineAt = new float[0];
        bool[] entered = new bool[0], landed = new bool[0], spoke = new bool[0];
        // A fighter's own entrance (data/entrances.json: Naruto's Gamabunta, the Knight's bench, Aang's Appa) in place of the
        // drop-in: it plays through, their line starts once they're ready, the next fighter waits for the rest of it (the
        // actor leaving, the camera coming back), so only one ever has the camera.
        EntranceScript[] scripts = new EntranceScript[0];
        public bool InEntrance => entranceT >= 0;
        // the line someone's entrance has them say with no recording of it (Beast Boy's "Thanks Mama."), null: none now
        public string EntranceSubtitle
        {
            get
            {
                if (!InEntrance) return null;
                foreach (var s in scripts) if (s?.Subtitle != null) return s.Subtitle;
                return null;
            }
        }

        void BeginEntrance()
        {
            int n = world.fighters.Count;
            enterAt = new float[n];
            lineAt = new float[n];
            entered = new bool[n];
            landed = new bool[n];
            spoke = new bool[n];
            FinishEntrances();
            scripts = new EntranceScript[n];
            for (int i = 0; i < n; i++) enterAt[i] = lineAt[i] = float.MaxValue; // (each scheduled by the one before)
            entranceEnd = float.MaxValue;
            entranceT = devMode || n == 0 || run != null && run.Quick ? -1 : 0;
            // a stage with an opening of its own (the Hidden Leaf: Gaara raises the mesa) plays it first
            float intro = entranceT >= 0 ? stageView?.IntroLength ?? 0 : 0;
            if (n > 0) enterAt[0] = EntranceLead + intro;
            if (intro > 0) stageView.BeginIntro();
            // the entrances' own models, loaded now rather than as they start
            if (entranceT >= 0)
                foreach (var f in world.fighters)
                    if (EntranceData.For(f.baseChar ?? f.charId) is EntranceDef ed && ed.S("actor") is string actor) ModelLibrary.Get("assets/models/props/" + actor + ".glb");
        }

        // Every running entrance cleaned away (skipped, the match restarted or left): their actors, set pieces, effects'
        // loops gone, the fighters back on their spots.
        void FinishEntrances()
        {
            for (int i = 0; i < scripts.Length; i++)
            {
                scripts[i]?.Finish();
                scripts[i] = null;
            }
        }

        // Skipping the entrances (A / Start on a pad, Enter / Space): at any point, all of them at once. Whatever's playing is
        // cleaned up, everyone is shown on their spot, lines stop, the stage's opening jumps to its end, and the countdown
        // starts (the sim's controls come on once, after it, as always).
        internal void SkipEntrances()
        {
            FinishEntrances();
            for (int i = 0; i < entered.Length; i++) entered[i] = landed[i] = spoke[i] = true;
            foreach (var v in fighterViews) v.ClearEntrance();
            voiceLines?.StopAll();
            stageView?.SkipIntro();
            entranceT = -1;
        }

        bool EntranceSkipPressed()
        {
            var kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) return true;
            foreach (var d in Controllers.Pads())
            {
                var mi = Controllers.PollMenu(d);
                if (mi.confirm || mi.start) return true;
            }
            return false;
        }

        // How far above the floor a fighter is drawn, t seconds after appearing: falling in, easing onto the spot.
        static float EntranceDrop(float t, float height) => t >= DropTime ? 0 : (1 - t / DropTime) * (1 - t / DropTime) * height * 2.2f;

        // After fighter i (who just started a line `len` seconds long, 0: none): the next one drops in once they're
        // done; after the last, the countdown starts right away, or later if their line runs longer than the countdown.
        void EntranceNext(int i, float len)
        {
            // (one of their own: the rest of it plays out first: its actor leaving, the camera coming back)
            float rest = i < scripts.Length && scripts[i] != null ? (scripts[i].Length - scripts[i].T) / EntranceData.Speed + 0.1f : 0;
            // (three or more: the next one lands as this line ends, or over the end of a long one, so nobody waits ten seconds)
            float wait = world.PlayerCount > 2 ? Mathf.Max(0.2f, Mathf.Min(len, CrowdLine) - DropTime) : len + LineGap;
            if (i + 1 < world.PlayerCount)
                enterAt[i + 1] = Mathf.Max(entranceT + rest, len > 0 ? entranceT + wait : entranceT - LineDelay + SilentGap); // (an M&M's partner comes in with its leader)
            else
            {
                float countdown = (float)(Mech.COUNTDOWN_FRAMES / 60.0);
                entranceEnd = Mathf.Max(entranceT + rest, len > 0 ? entranceT + Mathf.Max(0, len + FightGap - countdown) : entranceT - LineDelay + SilentTail);
            }
        }

        void TickEntrance(float dt)
        {
            if (!InEntrance || world == null) return;
            entranceT += dt;
            stageView?.Intro(entranceT);
            for (int i = 0; i < enterAt.Length && i < world.fighters.Count; i++)
            {
                var f = world.fighters[i];
                var col = FighterView.SideColor(world, i);
                float h = (float)GameData.Character(f).height;
                if (!entered[i] && entranceT >= enterAt[i])
                {
                    entered[i] = true;
                    if (f.duoMate >= 0 && !f.duoSecond && f.duoMate < enterAt.Length) enterAt[f.duoMate] = entranceT + 0.12f / EntranceData.Speed; // Yellow just behind Red
                    scripts[i] = StartOwnEntrance(i);
                    if (scripts[i] == null)
                    {
                        effects.EntranceAppear((float)f.x, (float)f.y + h * EntranceDropFrac, h, col);
                        PlayUi("combat/launch_whoosh_1", 0.35f);
                    }
                }
                if (scripts[i] != null)
                {
                    var sc = scripts[i];
                    sc.Tick(dt * EntranceData.Speed); // (its own seconds: entrances.json's times, played at its speed)
                    if (!landed[i] && sc.IsReady)
                    {
                        landed[i] = true;
                        lineAt[i] = entranceT + LineDelay;
                    }
                    if (sc.Done)
                    {
                        sc.Finish();
                        scripts[i] = null;
                    }
                }
                else if (entered[i] && !landed[i] && entranceT >= enterAt[i] + DropTime)
                {
                    landed[i] = true;
                    effects.EntranceLand((float)f.x, (float)f.y, col);
                    PlayUi("combat/land_thud_1", 0.5f);
                    lineAt[i] = entranceT + LineDelay;
                }
                if (landed[i] && !spoke[i] && entranceT >= lineAt[i])
                {
                    spoke[i] = true;
                    // their entry line (a duo's partner says her own: VoicePolicy.Key); the next fighter waits for it to finish
                    float len = voiceLines.OnEntrance(world, i, VoicePolicy.Key(f));
                    EntranceNext(i, len);
                }
            }
            if (entranceT >= entranceEnd || entranceT >= EntranceMax) { FinishEntrances(); entranceT = -1; } // on to 3, 2, 1
        }

        // Fighter i's own entrance, if they have one (and a model to play it with).
        EntranceScript StartOwnEntrance(int i)
        {
            var f = world.fighters[i];
            var ed = EntranceData.For(f.baseChar ?? f.charId);
            if (ed == null || i >= fighterViews.Count || !fighterViews[i].IsModel) return null;
            var ctx = new EntranceContext
            {
                view = fighterViews[i], fighter = f, def = GameData.Character(f), stage = viewRoot, fx = effects, cam = cameraRig.cam,
                clip = id => sfx?.Clip(id), volume = sfxVolume * Sfx.BaseVolume,
            };
            for (int j = 0; j < world.fighters.Count; j++) if (j != i) ctx.others.Add((float)world.fighters[j].x);
            // the ends of the floor they stand on: its ledges either side (Peter kicks the chicken off over the nearer one)
            foreach (var lg in world.Stage.ledges)
            {
                if (Mathf.Abs((float)(lg.y - f.y)) > 4) continue;
                if (lg.x <= f.x && (float.IsNaN(ctx.ledgeL) || lg.x > ctx.ledgeL)) ctx.ledgeL = (float)lg.x;
                if (lg.x >= f.x && (float.IsNaN(ctx.ledgeR) || lg.x < ctx.ledgeR)) ctx.ledgeR = (float)lg.x;
            }
            return EntranceScript.Create(ed, ctx);
        }

        const float EntranceDropFrac = 1.6f; // (the flash: about where they appear, above their spot)

        public void Announce(string line, string fallback = null) => sfx?.Announce(line, fallback);
        public void CrowdVictory(string winnerChar) => sfx?.crowd.Victory(winnerChar);

        // The results' jingle (sounds/ui/results_jingle: the looks-and-feel pack's), once, the playlist ducked under it.
        float jingleUntil = -1;
        public void ResultsJingle()
        {
            float len = sfx != null ? sfx.PlayJingle("ui/results_jingle", 0.9f) : 0;
            if (len > 0) jingleUntil = Time.unscaledTime + len;
        }

        // The name of the look a fighter is in (its skin's, or its own colour's): a duo's partner by its partnerProfile.
        public static string SkinNameOf(Fighter f, int alt)
        {
            var cdef = GameData.Character(f);
            string profId = f.duoSecond && cdef.duo?.partnerProfile != null ? cdef.duo.partnerProfile : cdef.modelProfile;
            return ModelLibrary.Profiles.TryGetValue(profId ?? "", out var prof) && prof.skins.Count > 0 ? prof.SkinName(alt) : null;
        }
        // The winner's line on the results, once the announcer is done calling them.
        public void VictoryLine(string charId) => voiceLines?.OnVictory(charId, (sfx?.AnnouncerLeft ?? 0) + 0.25f);
        public void PlayUi(string id, float vol = 0.8f) => sfx?.PlayUi(id, vol);

        // --- Starting from the menu: the confirm sound, the screen fades to black, the match starts, it fades back in ---
        // (the fighter select's READY TO FIGHT! banner swipes out and a blue streak bursts in first: GameUI.Ready.cs)
        const float StartFadeOut = 0.7f, StartFadeIn = 0.35f, LoadingHold = 0.35f;
        float startFadeAt = -1, fadeInAt = -1;
        // From the VS screen: the fade goes to a loading card (GameUI.DrawLoadingCard) that holds a moment while the match
        // is built, and fades out with the fade in. Set by GameUI.TickVs.
        public bool loadingCard;
        float loadingCardAt = -1;
        public float LoadingCardIn => loadingCardAt < 0 || reducedMotion ? 1 : Mathf.Clamp01((Time.unscaledTime - loadingCardAt) / 0.2f);
        float StartFadeTotal => StartFadeOut + (loadingCard ? LoadingHold : 0);

        // Seconds since the start was pressed (the fade out running), -1 if it wasn't.
        public float StartingFor => startFadeAt < 0 ? -1 : Time.unscaledTime - startFadeAt;

        void RequestStart()
        {
            if (startFadeAt >= 0 || mode != Mode.Menu) return;
            if (teamBattle && !devMode && players.TrueForAll(p => p.team == players[0].team))
            {
                Toast("Everyone's on the same team: pick another team for someone");
                return;
            }
            PlayUi("ui/menu_select", 0.9f);
            startFadeAt = Time.unscaledTime;
            ReadAhead();
        }

        void TickStartFade()
        {
            TickReading();
            if (startFadeAt < 0 || Time.unscaledTime - startFadeAt < StartFadeTotal) return;
            if (reading != null)
            {
                if (!loadingCard) { loadingCard = true; loadingCardAt = Time.unscaledTime; } // (no VS screen before it: the card comes up over the black)
                return;
            }
            startFadeAt = -1;
            StartMatch();
            fadeInAt = Time.unscaledTime;
        }

        static Texture2D black;

        void DrawFade()
        {
            float a = 0;
            if (startFadeAt >= 0) a = Mathf.Clamp01(((Time.unscaledTime - startFadeAt) / StartFadeOut - 0.65f) / 0.35f); // (after the banner's swipe)
            else if (fadeInAt >= 0)
            {
                a = 1 - Mathf.Clamp01((Time.unscaledTime - fadeInAt) / StartFadeIn);
                if (a <= 0) { fadeInAt = -1; loadingCard = false; loadingCardAt = -1; }
            }
            if (a <= 0 || Event.current.type != EventType.Repaint) return;
            if (loadingCard) { ui.DrawLoadingCard(a * a * (3 - 2 * a)); return; }
            GUI.matrix = Matrix4x4.identity; // (whatever scaling the menus drew with)
            if (black == null) { black = new Texture2D(1, 1); black.SetPixel(0, 0, Color.black); black.Apply(); }
            GUI.color = new Color(1, 1, 1, a * a * (3 - 2 * a));
            GUI.DrawTexture(new Rect(0, 0, UnityEngine.Screen.width, UnityEngine.Screen.height), black);
            GUI.color = Color.white;
        }

        public void Toast(string msg, float seconds = 1.6f)
        {
            toast = msg;
            toastUntil = Time.unscaledTime + seconds;
        }

        void HandleHotkeys()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (mode != Mode.Match) return; // (on the fighter select Enter is a confirm: GameUI.Select.cs)
            if (arena != null && arena.typing) return; // (typing in one of the VFX arena's boxes)
            if (Online) { if (paused && !ui.PausePageOpen && kb.qKey.wasPressedThisFrame) LeaveOnline(); return; } // (nothing that would touch the match the others are in)
            if (paused && !ui.PausePageOpen && kb.rKey.wasPressedThisFrame && !(run is ArcadeRun || run is StoryRun)) StartMatch();
            else if (paused && !ui.PausePageOpen && kb.qKey.wasPressedThisFrame) { if (run != null) LeaveRun(); else QuitToMenu(); }
            else if (kb.digit2Key.wasPressedThisFrame) showDebug = !showDebug;
            else if (kb.digit3Key.wasPressedThisFrame) { slowmo = !slowmo; Toast("Slow motion " + (slowmo ? "ON" : "OFF")); }
            else if (kb.digit4Key.wasPressedThisFrame) { SetFrameStep(!stepMode); Toast(stepMode ? "Frame step: press 5 to advance" : "Frame step OFF"); }
            else if (kb.digit5Key.wasPressedThisFrame) StepFrame();
            else if (kb.digit7Key.wasPressedThisFrame && FrameLab) { ghosts = !ghosts; Toast("Ghosts (last 3 poses) " + (ghosts ? "ON" : "OFF")); }
            else if (kb.digit9Key.wasPressedThisFrame && (FrameLab || Application.isEditor)) { showMovement = !showMovement; Toast("Movement debug " + (showMovement ? "ON" : "OFF")); }
            else if (kb.digit8Key.wasPressedThisFrame && FrameLab) { motionLog = !motionLog; Toast("Motion log " + (motionLog ? "ON" : "OFF")); }
            else if (kb.f7Key.wasPressedThisFrame && training && world != null && !MotionRecorder.Running) gameObject.AddComponent<MotionRecorder>().survey = kb.shiftKey.isPressed;
            else if (kb.digit6Key.wasPressedThisFrame && world != null && world.surge && world.fighters.Count > 0)
            {
                world.fighters[0].surge = 99.999; // (full on the next tick: its surgeReady glow, then neutral special unleashes it)
                Toast("P1's surge meter full: neutral special for the Circuit Breaker");
            }
            else if (kb.digit0Key.wasPressedThisFrame && world != null)
            {
                if (training) TrainingReset();
                else { world.ResetTraining(); Toast("Positions & damage reset"); }
            }
            else if (kb.f9Key.wasPressedThisFrame) Benchmark.Toggle(this); // a 20 s performance sample of this match (docs/GRAPHICS.md)
            else if (kb.f8Key.wasPressedThisFrame) { PostFx.mono = !PostFx.mono; Toast("Value check (black and white) " + (PostFx.mono ? "ON" : "OFF")); } // (Sakurai's check: does it read without colour?)
        }

        // Frame step (the 4 / 5 keys; the VFX arena's pause and step): the action stops, and each StepFrame runs one tick (the
        // fighters, effects and camera move that one frame with it).
        public void SetFrameStep(bool on)
        {
            stepMode = on;
            stepRequests = 0;
        }

        public void StepFrame()
        {
            if (stepMode) stepRequests++;
        }

        bool reloadWarned;

        // Vsync snapping: a frame that took within a millisecond of a whole number of ticks (a 60 Hz screen's 1/60 s,
        // give or take the timer's jitter) counts as exactly that. Otherwise the jitter lands some frames on 0 ticks
        // and the next on 2, and a steady 60 fps judders. Screens that aren't a multiple of 60 Hz are left alone.
        static double SnapToTicks(double dt)
        {
            double n = System.Math.Round(dt / TickDt);
            return n >= 1 && System.Math.Abs(dt - n * TickDt) < 0.001 ? n * TickDt : dt;
        }

        // (named slices of the frame, for the Profiler and Benchmark's development-build report)
        static readonly Unity.Profiling.ProfilerMarker SimMark = new Unity.Profiling.ProfilerMarker("BC.Sim"), FighterMark = new Unity.Profiling.ProfilerMarker("BC.Fighters"),
            ShotMark = new Unity.Profiling.ProfilerMarker("BC.Shots"), StageMark = new Unity.Profiling.ProfilerMarker("BC.Stage"), EffectMark = new Unity.Profiling.ProfilerMarker("BC.Effects"),
            HitFxMark = new Unity.Profiling.ProfilerMarker("BC.EffectEvents"), SoundMark = new Unity.Profiling.ProfilerMarker("BC.Sound"), HudMark = new Unity.Profiling.ProfilerMarker("BC.Hud");

        void Update()
        {
            // Scripts recompiled while playing (the editor reloads code mid-Play): the plain C# objects
            // (sound, music, the match, the loaded game data) are gone. Nothing works until Play is restarted.
            if (music == null || sfx == null)
            {
                if (!reloadWarned) Debug.LogWarning("Brawl Circuit: scripts were recompiled during Play mode. Stop and press Play again.");
                reloadWarned = true;
                return;
            }
            Controllers.BeginFrame();
            Controllers.UpdateRumble();
            combatAudio?.LastingTick(Time.unscaledDeltaTime);
            sfx.Tick(Time.unscaledDeltaTime); // (the crowd's ambience fading with the match)
            HandleHotkeys();
            Gfx.UpdateShadowDistance(cameraRig?.cam); // the sun's shadows reach just past the fighters, wherever the camera is
            useGUILayout = mode == Mode.Error; // (the only screen laid out by GUILayout: every other was gone through twice a frame for it)
            float dt = ClipDone >= 0 ? 1f / Rate : Mathf.Min(Time.unscaledDeltaTime, 0.25f); // (a clip being saved: a tick a picture)
            float dtFrames = Mathf.Min(4, dt * 60);
            viewTime += dt;
            music.jingleDuck = Mathf.MoveTowards(music.jingleDuck, Time.unscaledTime < jingleUntil ? 0.2f : 1, dt * (Time.unscaledTime < jingleUntil ? 4 : 1));
            music.Update();

            if (mode == Mode.Menu && ui.StartPressedOnPad()) RequestStart();
            if (mode == Mode.Menu) ui.RenderBackdrop(); // (the fighter select's background, into its texture)
            TickOnline(); // (GameLoop.Online.cs)
            TickStartFade();
            if (mode != Mode.Match || world == null) return;
            if (!paused) CpuAwake.Beat();
            if (watching != null && TickReplay()) return;
            bool pauseToggled = watching == null && AnyPausePressed() && world.phase != "gameover" && !(arena != null && arena.typing);
            if (pauseToggled && arena != null) { arena.TogglePlay(); pauseToggled = false; } // (the arena has no pause menu: it stops the action)
            // (Esc on one of the pause menu's pages goes back to the menu, as the back button does; START and P resume)
            if (pauseToggled && paused && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && (ui.CloseTrainingFighters() || ui.ClosePausePage())) return;
            if (pauseToggled) { paused = !paused; ui.ClosePauseSongs(); ui.CloseTrainingFighters(); ui.ClosePausePage(); }
            // The results screen: each player moves their own panel on (A) and back (B); once everyone's through, back
            // to the fighter select.
            if (resultsShown)
            {
                if (resultsStage == null)
                    resultsStage = new ResultsStage(transform, world, cameraRig.cam, fighterAlts, id => sfx?.Clip(id), sfxVolume * Sfx.BaseVolume,
                                                    performance < PerformanceHigh, reducedMotion, performance == PerformanceLow);
                resultsStage.Update(viewTime, dt);
                if (ui.ResultsTick()) { if (run != null) LeaveRun(); else if (Online) OnlineBack(); else QuitToMenu(); return; }
            }
            else if (!pauseToggled && paused && ui.PausePageOpen) ui.PausePageTick();
            // Controller buttons for the pause menu (jump restarts, back resumes); skipped on the frame pause toggles.
            else if (!pauseToggled && paused)
            {
                foreach (var d in Controllers.Pads())
                {
                    var mi = Controllers.PollMenu(d);
                    if (paused && mi.add && !Online && !(run is ArcadeRun || run is StoryRun)) { if (run is FirstLesson) { ui.SkipLesson(); break; } StartMatch(); return; }
                    if (mi.back && paused && (ui.ClosePauseSongs() || ui.CloseTrainingFighters())) break; // B leaves the song list (training: the fighters) first
                    if (mi.back) { paused = false; break; }
                }
                ui.MatchMenuTick(); // the stick / d-pad moves between the buttons, A presses
            }

            if (paused != pauseHeard) { pauseHeard = paused; PlayUi(paused ? "ui/pause" : "ui/resume", 0.7f); }
            voiceLines.SetPaused(paused && !Online); // the fighters' lines hold while the match is paused
            if (!paused && InEntrance && !pauseToggled && EntranceSkipPressed()) SkipEntrances();
            if (!paused) TickEntrance(dt);
            if (mode != Mode.Match || world == null) return;
            float alpha = 1;
            // how far the fighters, shots, effects and camera move on this frame (frames at 60 fps): the game's own pace, so
            // slow motion slows them too and a frame step moves them exactly the ticks it ran. (The finishing blow's freeze
            // leaves them be: its burst plays on while the action stands still.)
            float viewFrames = dtFrames;
            if ((!paused || Online) && !InEntrance) // (the sim waits for the entrances: the countdown starts after them)
            {
                if (stepMode && !Online)
                {
                    bool first = true;
                    int stepped = 0;
                    while (stepRequests > 0)
                    {
                        Tick(first, 0);
                        first = false;
                        stepRequests--;
                        stepped++;
                    }
                    viewFrames = stepped;
                }
                else
                {
                    // the finishing blow: stopped dead (at the game's pace too: in slow motion it all plays slower, its
                    // effects with it)
                    double rate = watching != null ? replayHold ? 0 : replaySpeed : Online ? NetPace : (slowmo ? 0.25 : 1.0) * (devMode || training ? devSpeed : 1);
                    if (world.slowTicks > 0) rate *= Mech.SLOWMO_RATE; // a Circuit Breaker's catch, before its cutscene (Sim Breaker.cs)
                    float pace = (float)rate;
                    viewFrames = dtFrames * pace;
                    finishCool -= dt * pace;
                    finishShow -= dt * pace;
                    if (finishFreeze > 0) { finishFreeze -= dt * pace; rate = 0; }
                    acc += SnapToTicks(dt) * rate;
                    int n = 0;
                    while (acc >= TickDt && n < MaxTicksPerFrame)
                    {
                        if (Online && !NetCan) { acc = TickDt; break; } // (the others are too far behind: hold here)
                        using (SimMark.Auto()) Tick(n == 0, n);
                        acc -= TickDt;
                        n++;
                    }
                    if (n == MaxTicksPerFrame) acc = 0;
                    alpha = Mathf.Min(1, (float)(acc / TickDt));
                }
                if (world.phase == "gameover" && watching == null && (!Online || onlineOver))
                {
                    goTimer += dt;
                    if (run is HomeRun) { if (goTimer > 0.4f && HomeRunOver()) return; goTimer = Mathf.Min(goTimer, 1); }
                    else if (goTimer > (run != null && run.Quick ? 1.2f : 2.0f) && !resultsShown && run != null)
                    {
                        run.Ended(world);
                        if (run.OwnEnd) { if (!run.Quick) ui.RecordMatch(world); LeaveRun(); return; } // (the climb goes on; its last fight ends on the podium)
                    }
                    if (goTimer > 2.0f && !resultsShown)
                    {
                        resultsShown = true; // (the GAME! call, then the wipe into the results)
                        ui.RecordMatch(world); // (player 1's result into the menus' STATS)
                        KeepRecording();
                    }
                }
            }
            gameTime += viewFrames / 60f;

            SyncForms();
            FighterView.LogFrame = world.frame;
            FighterView.MotionLogOn = motionLog && FrameLab;
            for (int i = 0; i < fighterViews.Count; i++)
            {
                var f = world.fighters[i];
                var partner = f.grabPartner >= 0 && f.grabPartner < world.fighters.Count ? world.fighters[f.grabPartner] : null;
                var view = fighterViews[i];
                // the entrance: not there until their turn, then dropping in
                if (InEntrance && !entered[i]) { view.Hide(); continue; }
                view.entranceDrop = InEntrance && (i >= scripts.Length || scripts[i] == null) ? EntranceDrop(entranceT - enterAt[i], (float)GameData.Character(f).height) : 0;
                FighterView.NoTags = world.breakerScene == "call" || finishShow > 0;
                view.Calling = world.breakerBy == i && world.breakerScene == "call" ? Mathf.Clamp01((world.breakerFrame + alpha) / Mathf.Max(1, world.breakerFrames)) : -1;
                using (FighterMark.Auto()) view.Update(f, alpha, gameTime, viewFrames, partner);
                view.UpdateGhosts(world.frame, ghosts && FrameLab);
                // XLR8: a blue streak behind him whenever he's moving fast
                if (effects != null && f.IsActive && Math.Abs(f.vx) > 2.6 && (int)(gameTime * 60) % 3 == 0
                    && ModelLibrary.Profiles.TryGetValue(GameData.Character(f).modelProfile ?? f.charId, out var sp) && sp.speedTrail)
                    effects.SpeedTrail((float)f.x, (float)f.y, (float)f.vx, (float)GameData.Character(f).height);
            }
            if (homeRunView != null && HomeRunNow != null)
            {
                homeRunView.Update(HomeRunNow, world, fighterViews[1], alpha, viewFrames);
                cameraRig.follow = HomeRunNow.broke ? 1 : -1;
            }
            if (contactShadows == null) contactShadows = new View.ContactShadows(viewRoot);
            contactShadows.Update(world, fighterViews);
            using (ShotMark.Auto()) { projectilesView?.Update(world, alpha, gameTime, viewFrames); effects?.UpdateHazards(world, alpha, viewFrames); effects?.UpdateItems(world, fighterViews, alpha, viewFrames); }
            bool lightsOut = false;
            // the finishing blow: the stage gives way to its burst (EffectsView.FinishBackdrop) until they launch
            bool finishing = finishShow > 0, stageOff = finishing || lightsOut;
            if (stageView.root.activeSelf == stageOff)
            {
                stageView.root.SetActive(!stageOff);
                cameraRig.cam.backgroundColor = stageOff ? Color.black : Mats.Hex(world.Stage.sky);
            }
            UpdateBreakerScene(alpha, dt);
            using (StageMark.Auto()) stageView.Update(viewTime, cameraRig.cam, world, alpha);
            if (effects.shakeRequest > 0)
            {
                cameraRig.shake = Mathf.Max(cameraRig.shake, effects.shakeRequest);
                effects.shakeRequest = 0;
            }
            // a hit's shake leans the way it sends them; a hard launch punches the camera in for a moment
            if (effects.shakeToward > 0)
            {
                cameraRig.Shake(effects.shakeToward, effects.shakeDir);
                effects.shakeToward = 0;
            }
            if (effects.punchRequest > 0)
            {
                cameraRig.Punch(effects.punchRequest);
                effects.punchRequest = 0;
            }
            using (EffectMark.Auto()) effects.Update(viewFrames);
            launchDebug?.Draw(showDebug);
            combatDebug?.Draw(world, showDebug);
            moveDebug?.Draw(world, fighterViews, showMovement && (FrameLab || Application.isEditor));
            // the stage's opening takes the camera while it plays; its mesa landing shakes it
            {
                if (InEntrance && stageView.IntroCamera(out var introPose, out float introWeight)) cameraRig.Hold(introPose, introWeight);
                if (FighterView.GroundShake > 0 && !reducedMotion) cameraRig.Shake(FighterView.GroundShake, Vector2.up); // (a heavy runner's steps)
                FighterView.GroundShake = 0;
                cameraRig.rumble = reducedMotion ? 0 : FighterView.RunRumble; // (and the ground trembling as long as they run)
                FighterView.RunRumble = 0;
                float landShake = stageView.TakeShake();
                if (landShake > 0) cameraRig.Shake(landShake, Vector2.up);
            }
            // a fighter's own entrance takes the camera while it plays (one at a time), and shakes it on its big moment
            if (InEntrance)
                foreach (var sc in scripts)
                {
                    if (sc == null) continue;
                    if (sc.Camera(out var entPose, out float entWeight)) cameraRig.Hold(entPose, entWeight);
                    float entShake = sc.TakeShake();
                    if (entShake > 0) cameraRig.Shake(entShake, Vector2.up);
                }
            cameraRig.hudCover = ui != null && !Benchmark.hideHud ? ui.HudCover(world) : 0;
            if (effects.KrakenCamera(out var seaPose, out float seaWeight)) cameraRig.Hold(seaPose, seaWeight); // (Scourge's Final Smash)
            cameraRig.Update(world, viewFrames, alpha);
            floorReflection?.Update(fighterViews);
            bubbles?.Update(world, viewRoot, cameraRig.cam);
            arena?.Update();
        }

        void OnGUI()
        {
            using (HudMark.Auto()) if (!Benchmark.hideHud && (watching == null || replayHud || ClipDone < 0 && replayHold)) ui?.Draw(); // (a replay's HUD can be put away)
            DrawFade(); // over everything
        }

        void OnDestroy()
        {
            OnlineQuit();
            Controllers.StopAllRumble();
        }
    }
}
