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
- [x] DudDud's attacks redone to the owner's move list (2026-12-09): monkey-fist jabs and punches (the claws take the
      pistols first), a burst of shots into a dropkick, a jumping dropkick, a thrown magazine, an overhead claw clap, a
      claw spin, the claws flinging him into a kick, a claw slam front and back, a spinning shoot-out, a claw spike and
      shots behind. His pistol rounds and the magazine are projectiles in `duddud.json`.
- [x] DudDud's specials, grabs, pummel, throws, get-up and ledge attacks (2026-12-09): a pistol burst (neutral), a
      flying claw punch (side), recoil shots straight down that carry him up (up), monkey-hand grabs and a claw dash grab,
      a claw pummel, claw throws forward, back and down (the opponent rides the claws: the moves' `hold` paths) and an
      upward heave with his arms; clips for lying, getting up, holding and hanging by his claws. His idle, walk, run,
      jump squat, air and landing redone as an original hunched, bouncy monkey.
- [x] DudDud's down special (2026-12-09): a counter, the claws crossed as a guard, then thrown open to stab with both
- [x] DudDud's Circuit Breaker, Monkey Business (2026-12-09, `tools/anim/duddud_breaker.py`): the claws grab and fling the
      rival up; cutscene: they drop into a jungle clearing, DudDud calls with his claws raised, monkeys pile on, then he
      walks through the crowd and ends it with one cartoon pistol shot (a flash and stars, no blood). Launches upward after.
- [x] Movement feel (2026-12-09): walk and run clips locked to the ground they cover (`"travel"`), so the feet no longer
      skate; slower walks and runs; lower jumps (full hop about 1.5 body heights for Darwin, 1.7 for DudDud, about 42
      frames in the air on the default FAST preset). DudDud is shown as Koko (his id stays `duddud`).
- [x] Darwin's attacks redone to the owner's move list (2026-12-09): palm, backhand and two-finger psychic jab chain;
      sliding sweep; side kick, crescent kick, shin-tap trip; 1-Inch Psychic Knuckle, Telekinetic Pillar, Seismic
      Meditation Stomp; psychic barrier, axe kick (spikes), back elbow, palms-up ripple, meditating stall-and-drop. The
      psychic hits use the violet magic spark.
- [x] Darwin's specials, grabs, throws, get-ups and ledge attack (2026-12-09): a telekinetic grab that reels them in and
      holds them floating; psychic flick, aikido spin, lift-and-palm and floor-pin throws; Telekinetic Gravity Slam
      (neutral: a psychic grip; the stick picks one of its own four slams), Psychic Wave Pulse (side: a pushing ripple,
      reflecting shots while he pushes), Mind-Over-Matter Levitation (up: a burst along the stick), Neural Counter (down:
      steps behind the attacker and a palm leaves them dazed). Engine: gearMoves tag `grip:<move>`, move event `stickVel`.
- [x] Darwin's Circuit Breaker, Checkmate (2026-12-09): hands to his temples, a pulse over the whole stage freezes every
      rival where they stand, glowing violet, each showing the line they'll fly along; slow motion; he darts to them for a
      palm, a kick and a chop, then back where he started for a two-handed shockwave that launches them all along their
      lines (a KO for anyone on 60% or more when it caught them). Engine: BreakerSpec "mate" (Breaker.cs).
- [ ] A real monkey model for the cutscene crowd (now small copies of DudDud); its sounds
- [ ] Tune the attacks' damage and knockback in the Move Lab (both fighters' attacks are exaggerated now, their reach and
      hitboxes larger with them)
- [x] Both fighters' state clips (2026-12-09, `tools/anim/states_more.py`): shield, dodges, rolls, parry, hit, tumble,
      tech, crouch, turn, skid, double jump, the ledge, respawn, an idle fidget, and an up taunt (their victory pose)
- [ ] Darwin's back air and get-up attacks stay at their keyed size: exaggerated, his fur shoulders tear
- [x] Rig cleanup (2026-12-09, `tools/rigfix`): bones renamed to the runtime's names (hips, upperarm.l, lowerleg.r...)
      so Move Lab reach, strikes, props and hit reactions find them; toes and handslot bones added; the stray
      icosphere and the baked test clip removed. Darwin re-skinned from a closed stand-in body, so the arms hold
      their shape when raised or out (the fur used to stretch from the chest). DudDud's pistols now follow his hands.
      Darwin 96,191 to 49,319 triangles (with his undercoat), DudDud 101,228 to 45,552: the bodies are kept at half,
      their texture seams welded first (lower, the loose fur clumps cracked apart).
- [ ] Rig follow-ups: light specks in Darwin's fur after decimation; no finger bones. (DudDud's claws now take his pistols in the attacks that need them.)
- [ ] One or two original stages
- [x] Controller-first menus from the owner's mockups: main menu, PLAY, ONLINE, CUSTOMIZE, SETTINGS, STATS, TRAINING and the
      4 x 3 character select with 3D idle fighters on the pedestals; synthesised menu sounds (tools/ui/hub_assets.py)
- [x] The owner's full UI kit in the menus (stadium background, logo, buttons, cards, tiles, icons, Barlow Condensed)
- [x] Broadcast match HUD (BCSN / CAGE / WAC / plain) from the broadcast UI pack, solo and 2v2 duos frames
- [ ] Broadcast HUD: a ROUND counter (the pack shows ROUND 1; the game has no rounds yet, so the top right shows the rule)
- [ ] STORY, ONLINE play, CUSTOMIZE options (appearance, outfits, colours) and HOME-RUN: the menus show them as coming soon.
      HOME-RUN's sandbag-and-distance idea is close to another fighting series' mode: decide before building it.
- [ ] Old screens still reached from the new menus (MORE OPTIONS graphics, BUTTON MAPPING) keep their old look and pointer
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
