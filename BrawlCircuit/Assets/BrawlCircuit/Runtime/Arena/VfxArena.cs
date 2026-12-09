// =============================================================================
// VfxArena.cs - the Combat VFX Test Arena (scene CombatVFX_TestArena, see
// docs/VFX_ARENA.md): a dev match on Final Line, you against a training dummy,
// where any combat effect can be shown on its own and looked at frame by frame.
//
//  * The match is a real one (GameLoop's dev mode, endless, no countdown): you
//    play your fighter with your own controls, the dummy is a CPU that stands /
//    walks / jumps / shields / attacks / fights (CpuController's behaviours).
//    Your saved setup (bc.setup) is never touched: the arena keeps its own two
//    fighters (bc.arena.fighter / bc.arena.dummy).
//  * PREVIEW (isolated): an effect from the list drawn at the marker or on the
//    dummy, by the same code a fight uses (EffectsView, CombatAudio, the camera
//    shake), measured as a hit of the strength picked, with an effect preset on
//    top if one is picked. Nothing happens in the sim: no damage, no knockback,
//    no hitstop. Its randomness is seeded, so REPLAY draws exactly the same one.
//  * Playback: pause, step a frame, slow down. It's the game's own clock
//    (GameLoop's frame step and dev speed): the sim, the fighters, the effects
//    and the camera all stop / step / slow together. No Time.timeScale.
//  * Tuning: a preset picked here is edited on a working copy (VfxPresets.Use:
//    previews and fights in the arena use it at once); the asset only changes on
//    SAVE, which the Unity editor does (Editor/VfxPresetSaving.cs: it asks first,
//    and Undo puts it back). Each preset keeps its own copy until Play stops, so
//    trying one doesn't touch another.
// =============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.Feel;
using BrawlCircuit.Sim;
using BrawlCircuit.View;
using UnityEngine;

namespace BrawlCircuit.Arena
{
    // Hit: a hit mark; Rapid: a rapid run of small hits and a finisher; Finish: the finishing blow's cinematic; Event: other
    // sim events' effects (shields, dust...).
    public enum PreviewKind { Hit, Rapid, Finish, Event }

    // One effect the arena can show on its own.
    public class PreviewEffect
    {
        public string group, name, note;
        public PreviewKind kind;
        public string style;                    // a hit's spark style (EffectsView.HitSpark)
        public AttackKind attack = AttackKind.Tilt;
        public bool explosive, crit, lethal, full;
        public bool onDummy;                    // always on the dummy (it needs a body: shields, dust, the finishing blow)
        public bool strength = true;            // the STRENGTH buttons change it
        public string[] events;                 // Event: the sim events it plays (in this order, the same frame)
    }

    public partial class VfxArena
    {
        public const int You = 0, Dummy = 1; // ports
        const string Stage = "finalline";    // one wide flat deck, no platforms

        public static readonly (string name, double dmg, double kb)[] Strengths =
            { ("LIGHT", 3, 30), ("MEDIUM", 8, 65), ("HEAVY", 14, 120), ("SMASH", 20, 170) };
        public static readonly float[] Speeds = { 1, 0.5f, 0.25f, 0.1f };

        static PreviewEffect Hit(string group, string name, string style, string note) =>
            new PreviewEffect { group = group, name = name, kind = PreviewKind.Hit, style = style, note = note };
        static PreviewEffect Ev(string group, string name, string note, bool strength, params string[] events) =>
            new PreviewEffect { group = group, name = name, kind = PreviewKind.Event, events = events, onDummy = true, strength = strength, note = note };

        // Everything the game can draw today. (Stab, aura, darkness, afterimages, sprint and skid dust come with their own
        // effects: they aren't listed until they exist.)
        public static readonly PreviewEffect[] Effects =
        {
            Hit("PHYSICAL", "Normal", "default", "A blunt blow: a red star turning 90 degrees in a red glow, a yellow-orange burst blasting apart into three and breaking into smaller pieces, a red ring, blue streaks, a white spinning ring, a white gust and twinkles."),
            Hit("PHYSICAL", "Slash", "slash", "Blades and claws: a yellow burst edged in lime green exploding out along the swing and breaking into jagged pieces, orange streaks the way it sends them, a long green line. On the dummy without a real swing it follows the blow."),
            new PreviewEffect { group = "PHYSICAL", name = "Rapid", kind = PreviewKind.Rapid, style = "default",
                                note = "A rapid jab: six quick small marks, 4 frames apart, then a finisher of the strength picked." },
            Hit("PHYSICAL", "Rock", "rock", "Grit and dust (rock and wooden attacks)."),
            Hit("PHYSICAL", "Metal", "metal", "White-hot sparks (shovels, wrenches, metal bodies)."),
            Hit("ELEMENTAL", "Fire", "fire", "Orange petals and a red-orange star, flames bursting out; the one hit is left burning."),
            Hit("ELEMENTAL", "Electric", "electric", "Jagged bolts, then arcs jumping across the one hit's body through the hitstop (on the dummy)."),
            Hit("ELEMENTAL", "Ice", "ice", "Pale blue petals, ice shards and a warm orange star at the heart; the one hit is left frosted."),
            Hit("ELEMENTAL", "Water", "water", "Blue droplets splashing up."),
            Hit("ELEMENTAL", "Wind", "wind", "Pale rings sweeping out."),
            Hit("ELEMENTAL", "Poison", "poison", "Green, a puff of smoke."),
            Hit("ENERGY", "Energy", "energy", "Lasers and energy blasts: cyan and violet petals, a cyan-edged star."),
            Hit("ENERGY", "Magic", "magic", "Purple and pink sparkles and a ring."),
            new PreviewEffect { group = "ENERGY", name = "Explosion", kind = PreviewKind.Hit, style = "fire", explosive = true,
                                note = "An explosion's hit (rockets, grenades, mines): an orange-edged star, yellow-orange petals; the one hit is left burning." },
            Hit("ENERGY", "Pink", "pink", "Cuphead's parry slap: a soft pink glow, pink sparks."),
            new PreviewEffect { group = "SPECIAL", name = "Smash attack", kind = PreviewKind.Hit, style = "default", attack = AttackKind.Smash,
                                note = "A smash attack (half charged): the full mark, a red stage wash on a strong one." },
            new PreviewEffect { group = "SPECIAL", name = "Charged smash", kind = PreviewKind.Hit, style = "default", attack = AttackKind.Smash, full = true, strength = false,
                                note = "A fully charged smash's finisher: the smash look plus a critical hit's variant." },
            new PreviewEffect { group = "SPECIAL", name = "Critical hit", kind = PreviewKind.Hit, style = "default", crit = true,
                                note = "A sweetspot: a critical hit's variant on top (lightning for energy styles, an explosive pop for the rest)." },
            new PreviewEffect { group = "SPECIAL", name = "KO hit", kind = PreviewKind.Hit, style = "default", lethal = true, strength = false,
                                note = "A launch that will KO but not end the match: dark red petals and wash, dark red and black lightning." },
            new PreviewEffect { group = "SPECIAL", name = "Finishing blow", kind = PreviewKind.Finish, style = "default", lethal = true, onDummy = true, strength = false,
                                note = "The match-ending cinematic on the dummy: the freeze, the zoom, red and black streaks. Only the effect: the dummy isn't hit." },
            Ev("DEFENSIVE", "Shield hit", "A hit on the dummy's shield: a swirling white circle where it struck, smoke shoved out from its feet (the static, the shrink and the ring it leaves need a real shield: SHIELD TESTS). STRENGTH sets how hard.", true, "shieldHit"),
            Ev("DEFENSIVE", "Shield break", "The dummy's shield bursting: white, then a mint-green star, purple lightning, rays and a lime-edged shockwave, 13.5 frames.", false, "shieldBreak"),
            Ev("DEFENSIVE", "Parry", "The blue parry star, the blow landing as if on a shield, the body flashing white.", false, "parry"),
            Ev("DEFENSIVE", "Counter ready", "A counter move the moment it's pressed: the blue star.", false, "counterReady"),
            Ev("DEFENSIVE", "Counter", "A counter catching a blow: it lands as if on a shield, the body flashing white.", false, "counter"),
            new PreviewEffect { group = "DEFENSIVE", name = "Clank", kind = PreviewKind.Event, events = new[] { "clank" }, strength = false,
                                note = "Two attacks meeting: white sparks and a ring (at the marker or on the dummy)." },
            Ev("MOVEMENT", "Landing", "Dust out from under the dummy's feet. HEAVY or SMASH: a hard landing.", true, "land"),
            Ev("MOVEMENT", "Floor slam", "Falling hard on the floor (a missed tech after a strong launch, a broken shield's landing, a down throw): a pink and yellow burst out of the floor squashing into a wide cyan blast, white smoke both ways. STRENGTH sets how hard they came down.", true, "floorSlam"),
            Ev("MOVEMENT", "Light landing", "Falling flat after a short launch: sharp white points bursting up out of the floor and opening out flat, a quick shockwave at the base, big smoke puffs pushed out both ways. STRENGTH sets how hard they came down.", true, "softLanding"),
            Ev("MOVEMENT", "Jump", "A little dust out from under the feet.", false, "jump"),
            Ev("MOVEMENT", "Dash", "Dust kicked back off the feet.", false, "dash"),
            Ev("MOVEMENT", "Air dodge", "A pale ring.", false, "airdodge"),
            Ev("MOVEMENT", "Knockdown", "Dust and a ring as they hit the floor.", false, "knockdown"),
            Ev("MOVEMENT", "Tech", "A flash and a ring as they tech.", false, "tech"),
        };

        readonly GameLoop game;
        readonly VfxArenaScene scene;
        public string fighter, dummy;
        public string dummyDoes = "stand";

        // what PREVIEW shows
        public PreviewEffect effect = Effects[0];
        public string preset = "";          // an effect preset on top ("": none): SelectPreset
        public int strength = 1;            // Strengths
        public bool onDummy;                // on the dummy (else at the marker)
        public Vector2 marker = new Vector2(0, 26);
        public bool showMarker = true, placingMarker;
        public string status = "";          // a line about the last thing done

        struct Shot { public PreviewEffect effect; public string preset; public int strength; public bool onDummy; public Vector2 marker; public int seed; }
        Shot last;
        bool hasLast;
        public bool CanReplay => hasLast;
        readonly List<(int frame, Action fire)> queue = new List<(int, Action)>(); // a rapid run's later hits, by sim frame
        GameObject markerGo;
        float fps = 60;
        // The part of the screen the arena's 3D view gets, between its panels (normalized, from the bottom left: GameUI sets
        // it as it lays them out); the rest is cleared by a camera of its own that draws nothing.
        public Rect viewport = new Rect(0, 0, 1, 1);
        public readonly MoveStudio studio = new MoveStudio(); // the Move Lab's STUDIO (open while its page shows)
        Camera backdrop;

        public VfxArena(GameLoop game, VfxArenaScene scene)
        {
            this.game = game;
            this.scene = scene;
            VfxPresets.AssetsChanged += RecheckUnsaved;
        }

        // Closed (the Move Lab opened from QUICK PLAY going back to it): what it made in the scene goes, the camera fills the
        // screen again.
        public void End()
        {
            VfxPresets.AssetsChanged -= RecheckUnsaved;
            if (studio.Open) studio.Close();
            if (markerGo != null) UnityEngine.Object.Destroy(markerGo);
            if (backdrop != null) UnityEngine.Object.Destroy(backdrop.gameObject);
            markerGo = null;
            backdrop = null;
            var cam = Camera.main;
            if (cam != null) cam.rect = new Rect(0, 0, 1, 1);
        }

        static string Known(string id, string fallback)
        {
            var ids = GameData.WithForms(); // (the roster and the forms: Ben 10's aliens)
            return ids.Contains(id) ? id : ids.Contains(fallback) ? fallback : ids[0];
        }

        public void Begin()
        {
            fighter = Known(PlayerPrefs.GetString("bc.arena.fighter", scene.fighter), scene.fighter);
            dummy = Known(PlayerPrefs.GetString("bc.arena.dummy", scene.dummy), scene.dummy);
            assignChar = abilitiesChar = fighter;
            // quiet, so the hits can be heard (for this run: the saved music setting stays as it was)
            game.musicOn = false;
            game.ApplySound(false);
            Restart();
        }

        // A new match with the two fighters (you keep the controls you play with; the dummy keeps what it was doing).
        void Restart()
        {
            string control = game.players.Find(p => p.control != "cpu")?.control ?? "kbA";
            game.players.Clear();
            game.players.Add(new PlayerSetup { charId = fighter, control = control, team = 0 });
            game.players.Add(new PlayerSetup { charId = dummy, control = "cpu", cpuLevel = 5, team = 1 });
            game.stageId = GameData.StageOrder.Contains(Stage) ? Stage : GameData.StageOrder[0];
            game.platforms = false;
            game.stageBf = false; // (its stage as it is, not its Battlefield form)
            game.devMode = true;
            game.training = false;
            game.teamBattle = false;
            queue.Clear();
            for (int i = 0; i < scripts.Length; i++) scripts[i] = null;
            KeepMovesValid();
            game.StartMatch();
            game.DevSetCpu(Dummy, 5, dummyDoes);
            EnsureMarker();
            ApplyTry();
        }

        // --- The fighters ------------------------------------------------------------------------------------------------
        // slot 0: yours, 1: the dummy.
        public string FighterIn(int slot) => slot == 0 ? fighter : dummy;

        public void SetFighter(int slot, string id)
        {
            if (!GameData.WithForms().Contains(id)) return;
            if (slot == 0) { fighter = assignChar = abilitiesChar = id; assignMove = ""; }
            else dummy = id;
            PlayerPrefs.SetString(slot == 0 ? "bc.arena.fighter" : "bc.arena.dummy", id);
            PlayerPrefs.Save();
            Restart();
            status = (slot == 0 ? "You: " : "Dummy: ") + GameData.Character(id).name;
        }

        public void CycleFighter(int slot, int dir)
        {
            var ids = GameData.WithForms();
            int i = ids.IndexOf(FighterIn(slot));
            SetFighter(slot, ids[((i + dir) % ids.Count + ids.Count) % ids.Count]);
        }

        public void CycleDummyDoes(int dir)
        {
            var bs = CpuController.Behaviors;
            int i = Array.IndexOf(bs, dummyDoes);
            dummyDoes = bs[((i + dir) % bs.Length + bs.Length) % bs.Length];
            game.DevSetCpu(Dummy, 5, dummyDoes);
        }

        public void ResetPositions()
        {
            game.DevResetPositions();
            status = "Positions and damage reset";
        }

        // --- Playback (the game's own clock: GameLoop's frame step and dev speed) ---------------------------------------
        public bool Paused => game.stepMode;
        public float Speed => game.devSpeed;

        public void TogglePlay() => game.SetFrameStep(!game.stepMode);

        public void Step()
        {
            if (!game.stepMode) game.SetFrameStep(true);
            game.StepFrame();
        }

        public void SetSpeed(float s) => game.devSpeed = s;

        // --- The camera: framing the fight (as in a match), or free (moved by hand: GameUI's mouse controls) ------------
        public bool FreeCamera => game.Rig != null && game.Rig.Free;
        public void ToggleFreeCamera()
        {
            if (game.Rig == null) return;
            game.Rig.SetFree(!game.Rig.Free);
            status = game.Rig.Free ? "Free camera: scroll to zoom, right-drag to move, Alt + drag to turn round" : "Camera follows the fight";
        }
        public void ResetView()
        {
            if (game.Rig == null) return;
            game.Rig.FreeReset();
            status = "View reset to the fight's framing (still free)";
        }
        public void CameraZoom(float factor, Vector2 screenPx) => game.Rig?.FreeZoom(factor, screenPx);
        public void CameraPan(Vector2 px, float viewHeightPx) => game.Rig?.FreePan(px, viewHeightPx);
        public void CameraOrbit(Vector2 px) => game.Rig?.FreeOrbit(px);

        public bool MusicOn => game.musicOn;

        public void ToggleMusic()
        {
            game.musicOn = !game.musicOn;
            game.ApplySound(false);
        }

        // --- Previews ----------------------------------------------------------------------------------------------------
        public void Preview() => Fire(new Shot { effect = effect, preset = preset, strength = strength, onDummy = onDummy, marker = marker,
                                                 seed = UnityEngine.Random.Range(1, int.MaxValue) });

        public void Replay()
        {
            if (hasLast) Fire(last);
        }

        void Fire(Shot s)
        {
            var w = game.world;
            if (w == null || w.fighters.Count <= Dummy) return;
            last = s;
            hasLast = true;
            queue.Clear();
            switch (s.effect.kind)
            {
                case PreviewKind.Hit:
                {
                    var (e, info, at) = HitFor(s, Measure(s.effect, s.strength, s.preset));
                    game.PreviewHit(e, info, at, s.seed);
                    break;
                }
                case PreviewKind.Rapid:
                {
                    // six quick light hits (a rapid jab's loop), then its finisher
                    var tick = Measure(s.effect, s.strength, s.preset, rapidTick: true);
                    for (int i = 0; i < 7; i++)
                    {
                        int n = i;
                        var m = i < 6 ? tick : Measure(s.effect, s.strength, s.preset, rapidEnd: true);
                        queue.Add((w.frame + i * 4, () =>
                        {
                            var (e, info, at) = HitFor(s, m);
                            game.PreviewHit(e, info, at, s.seed + n);
                        }));
                    }
                    break;
                }
                case PreviewKind.Finish:
                {
                    var (e, info, at) = HitFor(s, Measure(s.effect, s.strength, s.preset));
                    if (!game.PreviewFinish(e, s.seed + 1))
                    {
                        status = "The finishing blow is still cooling down: try again in a moment";
                        return;
                    }
                    game.PreviewHit(e, info, at, s.seed);
                    break;
                }
                case PreviewKind.Event:
                    foreach (var type in s.effect.events) game.PreviewEvent(EventFor(s, type), s.seed);
                    break;
            }
            status = "Shown: " + s.effect.name + (s.effect.strength ? " · " + Strengths[s.strength].name : "")
                     + (s.preset.Length > 0 && s.effect.kind != PreviewKind.Event ? " · preset " + s.preset : "") + (s.onDummy || s.effect.onDummy ? " · on the dummy" : " · at the marker");
        }

        // A hit preview's numbers: its damage and knockback (the strength picked) and the game's measure of it
        // (HitFx: power, tier...), its look (the effect's style; a preset's style wins over it).
        public struct Measured { public double dmg, kb, charge; public AttackInfo info; }

        public Measured Measure(PreviewEffect fx, int strength, string presetName, bool rapidTick = false, bool rapidEnd = false)
        {
            var (_, dmg, kb) = Strengths[fx.strength ? strength : Strengths.Length - 1];
            if (fx.lethal) kb = Math.Max(kb, 210);
            if (rapidTick) { dmg = 1.5; kb = 10; }
            var kind = fx.kind == PreviewKind.Rapid ? AttackKind.Jab : fx.attack;
            double charge = fx.full ? 1 : kind == AttackKind.Smash ? 0.5 : 0;
            var entry = HitFx.WithPreset(new HitFxEntry { preset = string.IsNullOrEmpty(presetName) ? null : presetName }).Over(new HitFxEntry { spark = fx.style });
            var info = new AttackInfo
            {
                kind = kind, charge = charge, power = HitFx.Power(dmg, kb, charge), multi = rapidTick, comboEnd = rapidEnd,
                explosive = fx.explosive, lethal = fx.lethal, final = fx.kind == PreviewKind.Finish, fx = entry,
                launched = kb >= Mech.TUMBLE_THRESHOLD,
            };
            info.tier = HitFx.TierFor(kind, info.power, charge);
            info.crit = fx.crit || fx.full || fx.lethal;
            if (info.crit) info.tier = Math.Max(info.tier, 2);
            return new Measured { dmg = dmg, kb = kb, charge = charge, info = info };
        }

        // Where it lands: on the dummy (the front of its chest, the side you're on; it pushes them away from you), else at the
        // marker (pushed right). The launch angle is 40 degrees.
        (SimEvent e, AttackInfo info, Vector2 at) HitFor(Shot s, Measured m)
        {
            var w = game.world;
            bool body = s.onDummy || s.effect.onDummy;
            var you = w.fighters[You];
            var target = w.fighters[Dummy];
            int dir = body ? (you.x <= target.x ? 1 : -1) : 1;
            Vector2 at = s.marker;
            if (body)
            {
                float h = (float)GameData.Character(target.charId).height;
                at = new Vector2((float)target.x - dir * h * 0.18f, (float)target.y + h * 0.55f);
            }
            var e = new SimEvent
            {
                type = "hit", port = body ? Dummy : -1, attacker = body ? You : -1, x = at.x, y = at.y, dmg = m.dmg, kb = m.kb,
                angle = dir > 0 ? 40 : 140, dir = dir, hitlag = Combat.HitlagFrames(m.dmg, 1), charge = m.charge, full = s.effect.full,
                grounded = true, move = "arena", moveChar = null,
            };
            return (e, m.info, at);
        }

        SimEvent EventFor(Shot s, string type)
        {
            var w = game.world;
            var you = w.fighters[You];
            var t = w.fighters[Dummy];
            var def = GameData.Character(t.charId);
            float h = (float)def.height, x = (float)t.x, y = (float)t.y;
            int dir = you.x <= t.x ? 1 : -1;
            var (_, dmg, _) = Strengths[s.strength];
            var e = new SimEvent { type = type, port = Dummy, attacker = You, x = x, y = y, dmg = s.effect.strength ? dmg : 10, dir = dir };
            switch (type)
            {
                case "shieldHit":
                case "parry": // where the blow meets their shield
                    e.x = x - dir * (float)def.shieldR * 0.8f;
                    e.y = y + (float)def.shieldY;
                    break;
                case "counter": // (its catch is drawn at x + dx, y + dy)
                    e.dx = -dir * h * 0.35f;
                    e.dy = h * 0.55f;
                    break;
                case "clank":
                    if (!s.onDummy) { e.x = s.marker.x; e.y = s.marker.y; e.port = -1; }
                    else { e.x = x - dir * h * 0.4f; e.y = y + h * 0.55f; }
                    break;
                case "land": e.heavy = s.strength >= 2; break;
                case "floorSlam": e.kb = 0.8 + s.strength * 1.1; e.dir = 0; break; // (it has an attacker: the hard slam, as a down throw's)
                case "softLanding": e.type = "floorSlam"; e.attacker = -1; e.kb = 0.5 + s.strength * 0.25; e.dir = 0; break; // (no attacker, no launch: a light landing)
            }
            return e;
        }

        // --- The marker --------------------------------------------------------------------------------------------------
        // Where an isolated preview lands: a yellow ring and cross in the fighters' plane. Click the arena to move it there
        // (PlaceMarkerAt: a point on the screen, in pixels from the bottom left).
        public void PlaceMarkerAt(Vector2 screenPx)
        {
            var cam = Camera.main;
            if (cam == null) return;
            var ray = cam.ScreenPointToRay(new Vector3(screenPx.x, screenPx.y, 0));
            if (Mathf.Abs(ray.direction.z) < 1e-4f) return;
            var p = ray.origin + ray.direction * (-ray.origin.z / ray.direction.z);
            marker = new Vector2(Mathf.Round(p.x * 2) / 2, Mathf.Round(p.y * 2) / 2);
            placingMarker = false;
            status = $"Marker moved to ({marker.x:0.#}, {marker.y:0.#})";
        }

        public void MarkerToDummy()
        {
            var w = game.world;
            if (w == null || w.fighters.Count <= Dummy) return;
            var t = w.fighters[Dummy];
            marker = new Vector2((float)t.x, (float)t.y + (float)GameData.Character(t.charId).height * 0.55f);
            status = "Marker moved to the dummy";
        }

        void EnsureMarker()
        {
            if (markerGo != null) return;
            markerGo = new GameObject("VFX arena marker");
            markerGo.transform.SetParent(game.transform, false);
            var mat = Mats.Unlit(new Color(1f, 0.84f, 0.25f, 0.9f));
            var ring = new Vector3[32];
            for (int i = 0; i < ring.Length; i++)
            {
                float a = i * Mathf.PI * 2 / ring.Length;
                ring[i] = new Vector3(Mathf.Cos(a) * 3.5f, Mathf.Sin(a) * 3.5f, 0);
            }
            Line(mat, true, ring);
            Line(mat, false, new Vector3(-6, 0, 0), new Vector3(-1.5f, 0, 0));
            Line(mat, false, new Vector3(1.5f, 0, 0), new Vector3(6, 0, 0));
            Line(mat, false, new Vector3(0, -6, 0), new Vector3(0, -1.5f, 0));
            Line(mat, false, new Vector3(0, 1.5f, 0), new Vector3(0, 6, 0));
        }

        void Line(Material mat, bool loop, params Vector3[] pts)
        {
            var go = new GameObject("line");
            go.transform.SetParent(markerGo.transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.sharedMaterial = mat;
            lr.widthMultiplier = 0.35f;
            lr.loop = loop;
            lr.positionCount = pts.Length;
            lr.SetPositions(pts);
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
        }

        // --- Tuning presets: working copies --------------------------------------------------------------------------------
        class Working
        {
            public AttackEffectProfile copy;  // what's edited, standing in for the preset (VfxPresets.Use)
            public AttackEffectProfile asset; // what it was loaded from (null: a new preset, never saved)
            public bool dirty;                // differs from the asset (a new one: always)
        }

        readonly Dictionary<string, Working> working = new Dictionary<string, Working>();
        enum SaveAsk { None, Save, Duplicate }
        SaveAsk saveAsk; // (done in Update: the editor's dialogs don't belong in the middle of drawing the GUI)

        // The preset being tuned (the working copy of the one picked), null with none picked.
        public AttackEffectProfile Tuning => preset.Length > 0 && working.TryGetValue(preset, out var wk) ? wk.copy : null;
        public bool TuningDirty => preset.Length > 0 && working.TryGetValue(preset, out var wk) && wk.dirty;
        public bool TuningIsNew => preset.Length > 0 && working.TryGetValue(preset, out var wk) && wk.asset == null;
        public bool Unsaved(string name) => working.TryGetValue(name, out var wk) && wk.dirty;

        public void SelectPreset(string name)
        {
            if (name.Length > 0 && !working.ContainsKey(name))
            {
                var asset = VfxPresets.Asset(name);
                if (asset == null) return;
                var copy = UnityEngine.Object.Instantiate(asset);
                copy.name = name;
                VfxPresets.Use(copy);
                working[name] = new Working { copy = copy, asset = asset };
            }
            preset = name;
            ApplyTry();
        }

        // A setting of the preset being tuned was changed (the panel sets it): the game picks it up, and whether it now
        // differs from what's saved.
        public void Edited()
        {
            if (preset.Length == 0 || !working.TryGetValue(preset, out var wk)) return;
            wk.dirty = wk.asset == null || JsonUtility.ToJson(wk.copy) != JsonUtility.ToJson(wk.asset);
            VfxPresets.Changed(wk.copy);
        }

        // A preset asset changed under its copy (Undo after a SAVE, an edit in the Inspector): which copies differ now.
        void RecheckUnsaved()
        {
            foreach (var wk in working.Values) wk.dirty = wk.asset == null || JsonUtility.ToJson(wk.copy) != JsonUtility.ToJson(wk.asset);
        }

        // A new preset from the defaults (every value as with no preset), not saved yet.
        public void NewPreset()
        {
            string name = "New_Preset";
            for (int i = 2; VfxPresets.Get(name) != null; i++) name = "New_Preset_" + i;
            var copy = ScriptableObject.CreateInstance<AttackEffectProfile>();
            copy.name = name;
            VfxPresets.Use(copy);
            working[name] = new Working { copy = copy, dirty = true };
            preset = name;
            ApplyTry();
            status = "New preset " + name + " (not saved yet)";
        }

        // Back to what's saved (a new preset: to the defaults).
        public void ResetToSaved()
        {
            if (Tuning == null) return;
            var wk = working[preset];
            if (wk.asset == null) { ResetToDefaults(); return; }
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(wk.asset), wk.copy);
            Edited();
            status = preset + ": back to what's saved";
        }

        // Every value to its default (as with no preset). Not saved until SAVE.
        public void ResetToDefaults()
        {
            if (Tuning == null) return;
            var fresh = ScriptableObject.CreateInstance<AttackEffectProfile>();
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(fresh), working[preset].copy);
            UnityEngine.Object.Destroy(fresh);
            Edited();
            status = preset + ": every value at its default (not saved)";
        }

        public bool CanSave => VfxPresets.CanSave;
        public bool CanDelete => VfxPresets.CanDelete;
        public bool IsNew(string name) => working.TryGetValue(name, out var wk) && wk.asset == null;

        // Deleting a preset: a saved one's asset goes to the trash (the editor asks first); a new one never saved is just
        // dropped. (Done in Update, like saving.)
        string deleteAsk;
        public void Delete(string name)
        {
            if (!string.IsNullOrEmpty(name)) deleteAsk = name;
        }

        void DoDelete(string name)
        {
            if (IsNew(name))
            {
                working.Remove(name);
                VfxPresets.Forget(name);
                status = "Dropped " + name + " (it was never saved)";
            }
            else if (VfxPresets.Delete(name))
            {
                working.Remove(name);
                status = "Deleted " + name + " (it's in the trash)";
            }
            else
            {
                status = name + " not deleted";
                return;
            }
            if (preset == name) preset = "";
            ApplyTry();
        }

        // TRY ON MY ATTACKS: the preset being tuned on every attack of your fighter's, over their own look and sound (HitFx),
        // so the real hits show it; off, or with no preset, they're as hitfx.json has them.
        public bool tryOnMine;

        public void ToggleTry()
        {
            tryOnMine = !tryOnMine;
            ApplyTry();
        }

        void ApplyTry() => HitFx.ForcePreset(fighter, tryOnMine ? preset : null);

        // --- ASSIGN TO A MOVE: the preset picked given to a character's move in hitfx.json (the Unity editor writes it) -------
        public string assignChar;
        public string assignMove = ""; // "": all their attacks ("attack")
        public bool CanAssign => VfxPresets.CanAssign;
        bool assignAsk, unassignAsk;

        // The moves of the character picked: the standard ones first, then their others, then their shots ("proj:<id>").
        public List<string> AssignMoves() => MovesOf(assignChar, true);

        // A character's moves: the standard ones first, then their others, then their shots ("proj:<id>"); all: with "" (all
        // their attacks) first.
        public static List<string> MovesOf(string charId, bool all)
        {
            var def = GameData.Character(charId);
            var list = new List<string> { "" };
            foreach (var id in MoveInputs.Moves) if (def.moves.ContainsKey(id)) list.Add(id);
            var rest = new List<string>();
            foreach (var id in def.moves.Keys) if (!list.Contains(id)) rest.Add(id);
            rest.Sort(StringComparer.Ordinal);
            list.AddRange(rest);
            var shots = new List<string>();
            foreach (var id in def.projectiles.Keys) shots.Add("proj:" + id);
            shots.Sort(StringComparer.Ordinal);
            list.AddRange(shots);
            if (!all) list.RemoveAt(0);
            return list;
        }

        // --- ABILITIES: every move of a character's, and the preset it has -------------------------------------------------
        public string abilitiesChar;
        // A search or rename box has the keyboard (GameUI sets it): the keyboard doesn't play your fighter or press hotkeys.
        public bool typing;

        // One move's effect: its preset (null: its own look), where that comes from ("": its own entry; "all attacks", "a
        // group" (a prefix* entry)), and its spark style.
        public struct Ability { public string move, preset, from, style; }

        public List<Ability> Abilities()
        {
            var list = new List<Ability>();
            string all = HitFx.PresetOf(abilitiesChar, null);
            foreach (var mv in MovesOf(abilitiesChar, false))
            {
                var fx = HitFx.ResolveOwn(abilitiesChar, mv);
                string from = fx.preset == null || HitFx.PresetOf(abilitiesChar, mv) != null ? "" : fx.preset == all ? "all attacks" : "a group";
                list.Add(new Ability { move = mv, preset = fx.preset, from = from, style = fx.spark ?? "default" });
            }
            return list;
        }

        public void CycleAbilitiesChar(int dir)
        {
            var ids = GameData.CharacterOrder;
            int i = ids.IndexOf(abilitiesChar);
            abilitiesChar = ids[((i + dir) % ids.Count + ids.Count) % ids.Count];
        }

        // An ability picked in the list: ASSIGN points at it, and its preset (if it has one) is picked to tune.
        public void PickAbility(Ability a)
        {
            assignChar = abilitiesChar;
            assignMove = a.move;
            if (a.preset != null && VfxPresets.Get(a.preset) != null) SelectPreset(a.preset);
            status = GameData.Character(abilitiesChar).name + " " + a.move + ": " + (a.preset ?? "its own look") + " (ASSIGN in TUNE points at it)";
        }

        // --- RENAME: the preset picked, and every move hitfx.json gives it (VfxPresets.Rename) ------------------------------
        string renameAsk;
        public bool CanRename => preset.Length > 0 && VfxPresets.CanRename(preset);
        public void Rename(string to) => renameAsk = to;

        void DoRename(string to)
        {
            string from = preset;
            if (from.Length == 0) return;
            if (!VfxPresets.Rename(from, to, out var why)) { if (why != null) status = "Not renamed: " + why; return; }
            to = to.Trim();
            if (working.TryGetValue(from, out var wk)) { working.Remove(from); working[to] = wk; }
            preset = to;
            ApplyTry();
            status = $"Renamed {from} to {to} (the moves using it keep it)";
        }

        public void CycleAssignChar(int dir)
        {
            var ids = GameData.CharacterOrder;
            int i = ids.IndexOf(assignChar);
            assignChar = ids[((i + dir) % ids.Count + ids.Count) % ids.Count];
            assignMove = "";
        }

        public void CycleAssignMove(int dir)
        {
            var list = AssignMoves();
            int i = Math.Max(0, list.IndexOf(assignMove));
            assignMove = list[((i + dir) % list.Count + list.Count) % list.Count];
        }

        // The preset hitfx.json gives the move picked now (null: none).
        public string AssignedNow => HitFx.PresetOf(assignChar, assignMove.Length == 0 ? null : assignMove);
        public string AssignWho => GameData.Character(assignChar).name + " " + (assignMove.Length == 0 ? "(all attacks)" : assignMove);

        public void Assign() => assignAsk = true;
        public void Unassign() => unassignAsk = true;

        void DoAssign(bool remove)
        {
            if (!VfxPresets.CanAssign) return;
            if (!remove && (preset.Length == 0 || TuningIsNew)) { status = preset.Length == 0 ? "Pick a preset to assign" : "SAVE the new preset first: hitfx.json can only name a saved one"; return; }
            string path = Path.Combine(Application.streamingAssetsPath, "data", "hitfx.json");
            string text, edited, was;
            try
            {
                text = File.ReadAllText(path);
                edited = HitFxFile.SetPreset(text, assignChar, assignMove.Length == 0 ? null : assignMove, remove ? null : preset, out was);
            }
            catch (Exception e) { status = "hitfx.json couldn't be changed: " + e.Message; return; }
            if (edited == text) { status = remove ? AssignWho + " has no preset" : AssignWho + " has " + preset + " already"; return; }
            string question = remove ? $"Take the preset \"{was}\" off {AssignWho}? It goes back to its own look."
                            : was != null ? $"{AssignWho} has the preset \"{was}\". Give it \"{preset}\" instead?" : null;
            if (!VfxPresets.WriteHitFx(edited, question)) { status = "hitfx.json not changed"; return; }
            CombatFeel.LoadProfiles(); // (the fights here use it at once)
            ApplyTry();
            status = remove ? $"{AssignWho}: back to its own look (hitfx.json)" : $"{AssignWho} now uses {preset} (hitfx.json)" + (TuningDirty ? ": SAVE to keep the changes you've made to it" : "");
        }
        public void Save() { if (Tuning != null) saveAsk = SaveAsk.Save; }
        public void Duplicate() { if (Tuning != null) saveAsk = SaveAsk.Duplicate; }

        void DoSave(SaveAsk ask)
        {
            if (Tuning == null || !VfxPresets.CanSave) return;
            var wk = working[preset];
            if (ask == SaveAsk.Save && wk.asset != null)
            {
                if (VfxPresets.SaveOver(wk.copy, wk.asset)) { wk.dirty = false; status = "Saved " + preset; }
                else status = preset + " not saved";
                return;
            }
            // a new preset's first save, or a duplicate: a new asset (the editor asks for its name)
            string from = preset;
            var made = VfxPresets.SaveNew(wk.copy, ask == SaveAsk.Duplicate ? from + "_Copy" : from);
            if (made == null) { status = "Not saved"; return; }
            if (ask == SaveAsk.Save) // (the unsaved one has become the asset)
            {
                working.Remove(from);
                VfxPresets.Forget(from);
            }
            // tune the new asset from here on, on a copy of its own (one already being tried under that name is refreshed)
            if (working.TryGetValue(made.name, out var old))
            {
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(made), old.copy);
                old.asset = made;
                old.dirty = false;
                VfxPresets.Use(old.copy);
            }
            preset = "";
            SelectPreset(made.name);
            status = (ask == SaveAsk.Duplicate ? "Duplicated " + from + " as " : "Saved as ") + made.name;
        }

        // --- Each frame (GameLoop.Update, after the views) ---------------------------------------------------------------
        public float Fps => fps;

        public void Update()
        {
            fps = Mathf.Lerp(fps, 1f / Mathf.Max(1e-4f, Time.unscaledDeltaTime), 0.08f);
            if (saveAsk != SaveAsk.None)
            {
                var ask = saveAsk;
                saveAsk = SaveAsk.None;
                DoSave(ask);
                ApplyTry();
            }
            if (renameAsk != null)
            {
                var to = renameAsk;
                renameAsk = null;
                DoRename(to);
            }
            if (assignAsk || unassignAsk)
            {
                bool remove = unassignAsk;
                assignAsk = unassignAsk = false;
                DoAssign(remove);
            }
            if (deleteAsk != null)
            {
                var name = deleteAsk;
                deleteAsk = null;
                DoDelete(name);
            }
            RepeatTick();
            if (studio.Open) studio.Update(Time.unscaledDeltaTime);
            var w = game.world;
            if (w != null)
                for (int i = 0; i < queue.Count; i++)
                    if (queue[i].frame <= w.frame)
                    {
                        var fire = queue[i].fire;
                        queue.RemoveAt(i--);
                        fire();
                    }
            var cam = Camera.main;
            if (cam != null && game.mode == GameLoop.Mode.Match)
            {
                if (cam.rect != viewport) cam.rect = viewport;
                if (backdrop == null)
                {
                    backdrop = new GameObject("VFX arena backdrop camera").AddComponent<Camera>();
                    backdrop.transform.SetParent(game.transform, false);
                    backdrop.cullingMask = 0;
                    backdrop.clearFlags = CameraClearFlags.SolidColor;
                    backdrop.backgroundColor = new Color(0.02f, 0.03f, 0.06f);
                }
                backdrop.depth = cam.depth - 1;
            }
            if (markerGo == null) return;
            bool shown = showMarker && !onDummy && game.mode == GameLoop.Mode.Match;
            if (markerGo.activeSelf != shown) markerGo.SetActive(shown);
            // (it pulses while waiting for a click to move it)
            float pulse = placingMarker ? 1 + 0.25f * Mathf.Sin(Time.unscaledTime * 10) : 1;
            markerGo.transform.localPosition = new Vector3(marker.x, marker.y, -1);
            markerGo.transform.localScale = Vector3.one * pulse;
        }

        // What a hit preview of the current choice lands with (the readout).
        public string Describe()
        {
            if (effect.kind == PreviewKind.Event)
                return effect.name.ToUpper() + (effect.strength ? " · " + Strengths[strength].name + $" ({Strengths[strength].dmg:0}%)" : "")
                       + (effect.onDummy || onDummy ? " · on the dummy" : " · at the marker") + " · not a hit: presets don't apply";
            var m = Measure(effect, strength, preset);
            var i = m.info;
            string style = i.fx?.spark ?? "default";
            return $"{effect.name.ToUpper()} · {(effect.strength ? Strengths[strength].name : "fixed")} {m.dmg:0}% {m.kb:0} kb · power {i.power:0.00} tier {i.tier}"
                   + $"{(i.launched ? " launch" : "")}{(i.crit ? " crit" : "")} · style {style}" + (preset.Length > 0 ? " · preset " + preset : "")
                   + $" · hitstop in a fight {Combat.HitlagFrames(m.dmg, 1)} f (not in a preview)";
        }
    }
}
