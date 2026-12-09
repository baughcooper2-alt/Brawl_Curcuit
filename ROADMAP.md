# Brawl Circuit (Steam): roadmap

The commercial, Steam-ready version of Brawl Circuit. It's built on the **Unity 6 port**
(`Smash-Like-Game/unity/BrawlCircuit`, Unity 6000.0.32f1). Only original or properly
licensed content goes in this repository.

## Decisions (2026-12-08)

| | |
|---|---|
| Engine | Unity 6, built-in render pipeline, Input System, Steamworks.NET |
| Launch roster | Two original fighters supplied by the owner (models being rigged now) |
| Launch modes | Local versus (up to 4), CPUs, training, Steam Remote Play Together |
| Later | Rollback online over Steam Networking Sockets (the sim is already deterministic and snapshot-ready) |

## Clean-IP rule (applies to every file copied in)

Nothing comes over from the prototype unless we know it may be sold.

**Never copy:**
- Fan or licensed characters and their code paths: Cartman, Po, Pops, Big Lez, Mike Nolan, Master Chief, Iron Man,
  Cuphead, Hollow Knight, Naruto, Aang, WALL-E, Rick, Peter, Ben 10, Baymax, Beast Boy, Crewmate, Frozone, Jack,
  Jake, Bill, Freddy, Buzz, Wreck-It Ralph, Terraria, Club Penguin, Monopoly, M&M's, LEGO, Brotato, Crazy Dave,
  Jonesy, Perry, Donny, Sassy, Luxo, and any other.
- Anything retargeted from Super Smash Bros. animation files (`.nuanmb`, `tools/fighters/src/smash/`).
- Ripped or "private use only" music, voices, sounds and props.
- Stages, backdrops and cameos built on other properties (Krusty Krab, Drunken Clam, Doofenshmirtz Lab, City of Tears,
  Earth Kingdom, Cantina, Valhalla, Pizzeria and others).
- Names, menus or UI that copy Smash's look ("Smash-style player cards", Smash logos, series-logo backdrops).

**Allowed if the license is confirmed and recorded in `CREDITS.md`:**
- Original code: the sim, physics, combat, AI, input, camera and the generic parts of the UI.
- CC0 packs: KayKit, Quaternius, Kenney.
- Unity Asset Store packs the owner has licensed (Kevin Iglesias, Rowlan, Brawler Animations): check each pack's EULA.
- Mixamo clips: Adobe allows commercial use in games, but only as part of a game, not as standalone files.
- Sounds synthesized by our own scripts.

## Phases

### 1. Clean extraction
- [x] Copy `Sim/` (Core, Engine, Ai, Net, the generic parts of Data) and `SimTests/`, minus character-specific branches
      (2026-12-08: Story, Crowd, Lessons and 16 character or stage mechanic files left out; aim, reflect and
      get-up helpers kept as `AimReflect.cs`; 56 of 56 checks pass on the 11 original fighters and 7 original stages)
- [x] Data trimmed to the original fighters and stages; "ULTIMATE" movement preset renamed "FAST"
- [ ] Prune the dead per-character mechanics still in the engine (gear tiers, batteries, dumplings, hypnosis and so on)
      and the about 770 comments that name other companies' characters. Comments don't ship in builds, so this is
      cleanup, not a legal blocker.
- [x] Copy the Runtime core (2026-12-08): GameLoop, input, camera, fighter and stage views, generic effects, HUD,
      menus, VFX arena and Move Lab, editor tools. Left out: about 90 character, entrance and stage files, Story,
      Lessons, Crowd, the old lockstep online code (`Net/`) and their menu pages. Generic effect helpers that lived in
      character files are in `EffectsView.Shared.cs`; the stage opening hooks are stubs in `LivingStage.Hooks.cs`.
      Runtime and editor code compile against the Unity 6000.6.4f1 assemblies with 0 errors.
- [x] Open the project in Unity 6000.0.32f1 (2026-12-09): it imports with 0 compile errors, Set Up Project made
      `Scenes/Main.unity`, and all 60 sim checks pass in the Test Runner (`Tests/Editor/AllChecks.cs`).
- [ ] Press Play in the editor: check the game boots, Darwin and DudDud load, and the Move Lab opens and saves.
- [ ] Bring over assets whose license is confirmed: the CC0 models named in `models.json`, LUTs, the background bird
      frames. Sounds, music, backdrops, portraits, sprites and UI art stay out until each file's source is known.
- [ ] Prune the dead IP-named branches left in the runtime (projectile visuals, effect cases, entrance ids) along with
      the engine comments above
- [ ] New `CREDITS.md` with the license of every asset

### 2. Original content
- [x] Import the owner's two original fighters (2026-12-08): Darwin and DudDud on the roster with their own rigs as
      delivered, bodies and movement stats (Darwin from Brik's, DudDud from Talon's with a third jump), no moves.
      The other 11 stay loaded as extras for the sim checks.
- [x] Their attacks (2026-12-09, `tools/anim`): jab 1-3, dash attack, tilts, smashes and aerials for both, as keyframed
      clips in their GLBs, every frame checked for torn or squashed mesh. Hitboxes sit on the striking bone at the
      impact frame. Darwin's fur has a dark undercoat so gaps between clumps do not show through.
- [x] Their idle, walk, run (and dash), jump squat, air, fall and landing clips (2026-12-09, `tools/anim/loco.py`),
      with walk and run strides set from their speeds. DudDud's claws now close on his pistols' grips to take them.
- [ ] Tune the attacks' damage and knockback in the Move Lab; still to make: grabs, throws, specials, shield, dodge,
      crouch, ledge and hit clips
- [x] Rig cleanup (2026-12-09, `tools/rigfix`): bones renamed to the runtime's names (hips, upperarm.l, lowerleg.r...)
      so Move Lab reach, strikes, props and hit reactions find them; toes and handslot bones added; the stray
      icosphere and the baked test clip removed. Darwin re-skinned from a closed stand-in body, so the arms hold
      their shape when raised or out (the fur used to stretch from the chest). DudDud's pistols now follow his hands.
      Darwin 96,191 to 28,856 triangles, DudDud 101,228 to 32,921.
- [ ] Rig follow-ups: light specks in Darwin's fur after decimation; no finger bones. (DudDud's claws now take his pistols in the attacks that need them.)
- [ ] One or two original stages
- [ ] Original UI identity: logo, menus and fighter select (no Smash look-alikes)
- [ ] Original music and SFX: commission, licensed library, or synthesized

### 3. Steam integration
- [ ] Steamworks.NET; `steam_appid.txt` for development (480 until we have our own App ID)
- [ ] Achievements and stats, Steam Cloud saves (settings, unlocks)
- [ ] Steam Input / controller glyphs; Remote Play Together tested
- [ ] Steam Deck: 1280x800 layout, Verified checklist

### 4. Ship
- [ ] Steamworks partner account ($100 app fee), store page, capsule art, trailer
- [ ] Windows build pipeline: IL2CPP, crash logging, version stamp
- [ ] Rating questionnaire (IARC), price, Coming Soon page at least 2 weeks before launch

### 5. Post-launch
- [ ] Rollback netcode over Steam Networking Sockets, with fixed-point `SimMath` for cross-machine determinism
- [ ] More original fighters and stages
