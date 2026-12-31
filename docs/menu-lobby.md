# Menu lobby redesign (2026-12-19)

This redesign follows the owner's lobby brief (Claude_Implementation_Brief.md, Menu_Motion_Spec.json,
Character_Animation_Directions.md). It restyles the existing IMGUI hub. It does not rebuild it:
- the screens, focus navigation, input, player join, match route and save data are unchanged;
- no packages were added;
- no gameplay, rig or animation files were changed.

## Changed files
- `Runtime/UI/GameUI.Lobby.cs` (new): palette, motion timings, slanted plates and glints, the top nav, title, home,
  customize, and the stadium framing per screen.
- `Runtime/UI/GameUI.Hub.cs`:
  - the old title and main menu are removed;
  - the header is the lobby nav (SELECT FIGHTER header on the character select);
  - the stadium is drawn through `LBgRect`;
  - slide timing follows the spec (0.30 s, 32 px);
  - pedestals also live on the title and home screens;
  - leaving CUSTOMIZE drops an unapplied colour.
- `Runtime/UI/GameUI.HubSelect.cs`:
  - solo layout: grid on the left, P1 large on the right, CPU small, a READY plate, a name banner;
  - versus keeps two equal pedestals;
  - staggered tile entrance;
  - the ready pose plays on READY;
  - seats start from the applied colour.
- `Runtime/UI/GameUI.HubPages.cs`: the old CUSTOMIZE page is removed.
- `Runtime/UI/GameUI.HubVs.cs`: the banner reads READY TO BRAWL!
- `Runtime/View/PedestalStage.cs`:
  - `Play(slot, move)` plays a fighter's own move once;
  - `SetYaw` turns the fighter;
  - Darwin bobs gently;
  - cameras of pedestals no longer drawn are switched off.

## Flows
- Title: the stadium, then Darwin (left) and Koko (right) in 3D, then the logo scaling 0.85 to 1 with a glint. The
  4 s opening is skippable with the first press. The next press goes to HOME, with the logo flying to the corner.
- Home:
  - PLAY goes to the existing mode page; LOCAL MATCH to the character select; ONLINE MATCH to the existing online
    page, which says it is coming soon.
  - The nav tabs open the existing pages.
  - The active fighter's name plate: LEFT / RIGHT changes the fighter (saved as `bc.homeFighter`); A opens CUSTOMIZE.
  - A fidget plays every 8-15 s.
  - The P2 pedestal shows whether a second player can join (joining still happens on the character select).
- Customize:
  - SKINS shows the one real look.
  - COLORS lists models.json palette skins. Darwin and Koko have none now, so it is greyed.
  - EMOTES previews the fighter's own taunts.
  - INTRO is greyed (coming soon).
  - LB / RB, the right stick, Q / E or a mouse drag rotates the fighter.
  - APPLY saves `bc.cos.<id>.alt`. Back restores the applied colour.
- Reduced motion turns off the opening, glints, drift, camera blends and enter slides.

## Placeholders and open items
- No Meshy menu props (platform, arch, workbench...) are in yet. The 3D pedestals and the kit's stadium art stand in.
- There are no dedicated menu clips. Idle, fidget, ready and emote use each fighter's combat idle and their own taunts
  (`Cfg` in GameUI.Lobby.cs). Swap these when Darwin_Menu* / Koko_Menu* clips arrive.
- The stadium is a 2D backdrop. The "camera" is a pan and zoom of it, not a 3D rig.
- Nothing has been checked in Unity Play Mode. Layout at 720p, 1440p and ultrawide, and controller and mouse paths,
  all need a play-test.

## The menus' arena, remade in the game's own art (2026-12-24)

The arena, its podiums, the passage and the fighters' rooms are now sculpted and painted in code like the maps
(`tools/stages/menu`, see its README). The imported Meshy models described in the sections below are no longer used.

- **Same light as a match.** The arena is drawn by the stage code (`SceneryStage`, `StageLighting`, `PostFx`) from
  `data/menu_arena.json`: crowd, lamps, spotlights, the scrolling ribbon, haze, bloom and colour grade.
- **Nothing leaks into a match.** `MenuWorld.Destroy` puts the light, the shadows and the match camera back.
  `GameLoop.Teardown` calls it before a stage is built.
- **Six rooms on CUSTOMIZE**, one for each fighter: Darwin's lab, Koko's workshop, Kaiser's yard, Grudge's den, Echo's belfry
  and Kroakus's dojo.
- **One room at a time.** The room being shown stands at the passage's end. The next one stands beside it while the camera
  glides across, then takes its place. Rooms load in the background while the menus are up.
- Camera framings, podium positions and the way through the passage are as before, except that the passage is now modelled and
  runs from 12.6 m to 26 m out.

## 3D menu arena (added 2026-12-19, with the owner's Meshy props; replaced 2026-12-24)

The menus now stand in one persistent 3D arena (`Runtime/View/MenuWorld.cs`) instead of the stadium picture:
- The owner's props come from Brawl-Circuit-Unity-Menu-Props.zip. The runtime loads the GLB copies from
  `StreamingAssets/models/menu`. The FBX originals and the pack README are in `Assets/BrawlCircuit/Menu`.
- The set:
  - five fighter platforms: title left and right, home, the side/CPU spot, the workshop;
  - a ring of 11 seating wedges, the back one left open for a tunnel of three entrance arches;
  - an arch and the customization workstation at the workshop;
  - a navy floor with glowing rings.
- Lights: cyan and amber parts glow and pulse. Platform LEDs show the player colour once a fighter is picked, and
  green when ready.
- Camera: the arena's own camera blends (0.65 s, easeInOutCubic) between framings, always from where it currently is:
  - title;
  - home;
  - solo select;
  - versus select;
  - customize;
  - a wide shot for training, stats and settings.

  The framings were solved so each fighter stands where that screen's interface leaves room.
- Fighters: they stand on the platforms in 3D (PedestalStage's world mode). Each turns toward the camera, steps in
  with a quick rise, and has its feet grounded on the deck; Darwin hovers. Fighters not on the current screen are hidden.
- Fallback: if the arena can't be built, the menus fall back to the stadium picture and the pedestal textures.

Open items for the arena, none checked in Unity yet:
- prop facing, mainly the workstation's front;
- light brightness;
- the turn direction toward the camera;
- how Koko's smaller size sits in framings tuned for Darwin.

## FighterSelect pack and per-fighter environments (added 2026-12-19)

**New models.** The owner's FighterSelect pack (BC_SelectionArena, BC_FighterPodium) now forms the arena:
- The FBX files were converted to GLB with Blender 5.2 and placed in `StreamingAssets/models/menu`.
- The FBX originals, textures and `Unity-Import.txt` are in `Assets/BrawlCircuit/Menu/Models/FighterSelect`.
- The arena's bowl and floor replace the earlier seating ring, floor rings and back tunnel. The older set is still
  built if the arena model is missing.
- Every fighter spot uses a podium, with the feet at the 0.246 m deck. The fallbacks are BC_Menu_FighterPlatform,
  then a plain disc.
- The podium top ring shows the player colour while picking, green when ready, and the environment's gold otherwise.
- The workshop arch and workstation from the earlier props pack stay.

**Per-fighter environments (data-driven).** `StreamingAssets/data/menu_environments.json`, read by
`Runtime/View/MenuEnvironments.cs`, holds two lists:
- `environments`: named looks, each with:
  - colours for the arena's cyan, gold and floodlight slots;
  - the fighters' rim-light colour;
  - a particle set, with kind (rise / fall / orbit / sparks / none), colour, count, size, speed, spread and life.
- `fighters`: per fighter id, the environment they bring and their menu moves:
  - entrance: played when they step onto a podium;
  - fidget;
  - ready;
  - emote: the customize preview.

Fighters not listed use `default`. To add a fighter or an environment, edit the JSON; no code change is needed.

**Which environment shows.** The featured fighter sets the arena's environment:
- home: the home fighter;
- customize: the fighter being customized;
- solo select: P1's pick;
- everywhere else: the default environment.

The light colours blend over 0.6 s, and particles float around that fighter. Reduced motion stops the blends, pulses,
particles and entrance moves.

Shipped examples (placeholders for the owner to retune):
- circuit (default): cyan and gold, rising motes;
- neon_lab (Darwin): teal and lime, orbiting motes;
- ember_glow (Koko): orange and gold, sparks.

**Handoff v2/v3 zips: not installed.** These hold a separate UI Toolkit menu (BrawlCircuitMenu.cs). They were not
installed because:
- they would replace the current IMGUI hub and its game wiring;
- their palette is purple, mint and magenta, against the cyan, gold and navy brand spec.

They remain available as a design reference.

**Untested in Unity.** Nothing here has been run in Unity. Check:
- the arena's material brightness;
- that the podiums sit on the arena floor;
- that cameras stay inside the bowl;
- that the GLB textures came through.

## 2D asset pack (Brawl_Circuit_2D_Asset_Pack, added 2026-12-20)

**Install and loading**
- All 260 sprites, checked against `asset_manifest.json` (every path present, every SHA256 matching), are in
  `StreamingAssets/ui/kit/bc/`. They keep the pack's own folders, and its JSON files are copied in too.
- They load like the rest of the UI kit: `GameUI.Pack.cs` provides `Bc()`, the sheet player `BcSheet()` and the
  one-shot `BcBurst()`.
- They are not imported as Unity Sprites under `Assets/BrawlCircuit/UI` with uGUI or TextMeshPro prefabs. The menus
  are IMGUI. A second canvas would duplicate the working menu and its game wiring.
- If any sprite is missing, the earlier drawn look is used instead.

**What uses the pack**
- **Buttons** (`LButton`):
  - plates: `play_gold_*` for primary buttons, `secondary_navy_*` for the rest;
  - states: default, focused, pressed, disabled;
  - on focus: the gold side marker, the cyan corner brackets and a soft glow;
  - a shine sweep over PLAY every 4.8 s and when it takes focus;
  - a press burst on confirm.

  Focus grows the button to 1.04 over 0.12 s. A press goes to 0.95 over 0.08 s and back over 0.13 s; this timing
  applies to every hub button.
- **Tabs** (`LNavPack`):
  - the navigation strip and six tab plates, each with its own icon and a live label;
  - focused and active are separate states. An active tab that has focus shows the active plate plus the brackets.
  - the gold underline slides between tabs in 0.2 s;
  - the player chip and the compact logo.
- **Fighter select:**
  - hexagon tiles in rows of four, with every other row shifted half a tile. PickFlow navigation is unchanged.
  - tiles hold the portrait only, never a name;
  - frames: confirmed, P1 gold, P2 cyan, both players at once, mouse hover, and locked with a lock icon for empty
    slots;
  - the cyan pulse plays on the focused tile, and player badges sit above it side by side;
  - a ring pulse plays on READY;
  - solo nameplates under the podiums (P1, and the CPU's) slide and fade in when the shown fighter changes;
  - the READY stamp, the READY TO BRAWL plate with a light streak, and the VS splash.
- **Customize:** the sub-tab plates and the skin, emote and intro card plates.
- **Settings:** row plates, the slider track, fill and thumb, the toggle, and the arrows.
- **Prompts:** the pack's gamepad glyphs for Xbox-style pads and its keyboard keys. PlayStation and Nintendo keep
  their own glyphs.
- **Title:** `logo_full` with the logo shine overlay every 6 s; `logo_compact` appears in the corner.
- **Match start:** the loading ring, and the angled wipe running with the existing start fade. The wipe covers the
  screen while the match loads and clears once it is shown; loading itself is unchanged.
- **3D arena particles** use the pack's particle sheets, set per environment by the `sprite` field in
  `menu_environments.json`:
  - each particle has its own tint and spin and plays the sheet over its life;
  - they are drawn with `Resources/BrawlCircuit/MenuParticle.shader`.

**Not done or missing**
- Master Croakus is not in the game: no character data and no rig. His portraits are installed but unused.
- No dedicated menu clips exist: Darwin's purple telekinetic idle, Koko's mechanical-arm idle, and confirmation or
  reveal clips. The menu falls back to the existing idle and the taunts set in `menu_environments.json`.
- Versus select still uses the older player panels, with no nameplates under the podiums.
- Pause, results, stats, training and online panels are not reskinned yet.
- Not added: vignette, scanlines, lens flare. The fighter gradient backgrounds are not used, because the 3D arena sits
  behind the menus.
- None of this has been tested in Unity Play Mode.

## Shared swirl, sprint cadence, profile banner (2026-12-20)

**Shared particle swirl**
- Every fighter now uses the same particle effect: a swirl of motes that starts at the fighter's feet and spirals up
  and inward as it fades.
- It is set in the top-level `particles` block of `menu_environments.json`.
- An environment can still set its own `particles` to override it.
- When the shown fighter changes, the swirl carries on instead of restarting.

**Sprint cadence**
- The run and dash strides in `models.json` were lengthened so the feet keep pace with the ground:
  - Darwin: from 0.4 to 1.8 body heights;
  - Koko: from 0.9 to 3.0 body heights.
- At top run speed, Darwin's sprint cycle now plays about 1.8 times a second and Koko's about 2.2 times, down from
  roughly 8 and 7.
- Movement speed is unchanged.
- If the feet slide, adjust the `run` and `dash` stride values. Higher values make the animation slower.

**Profile banner**
- The player chip at the top right of every hub screen is now the player's profile card. It shows:
  - the banner picture or gradient;
  - the profile icon in a hexagon;
  - the player name;
  - a title.
- Players choose the banner, icon and title on **SOCIAL**, opened by pressing that card (until 2026-12-30: CUSTOMIZE > PROFILE):
  - LEFT/RIGHT or A changes each row;
  - APPLY saves the choices;
  - leaving the screen drops any changes that were not applied.
- The choices are stored in PlayerPrefs under `bc.profile.banner`, `bc.profile.icon` and `bc.profile.title`.
- The items are defined in `StreamingAssets/data/profile_cosmetics.json`: 10 banners, 10 icons and 7 titles. To add
  more, add entries to that file; no code change is needed.
- Each item has an `unlock` field, kept for later unlock rules. Nothing reads it yet, so every item is available now.

## Fighter rooms: the Genetics Lab (2026-12-20; replaced 2026-12-24)

**What it is**
- An environment can have a room of its own. Set it with the `room` field in `menu_environments.json`:
  - `model`: a GLB in `models/menu`;
  - `front`: the part the fighter stands on;
  - `back`: a part behind the fighter.
- Darwin's environment ("Genetics Lab", id `neon_lab`) uses `BC_GeneticsLab.glb`. It was converted from the Meshy
  FBX with its textures embedded.

**Where it shows**
- In CUSTOMIZE only. Every other screen, home included, stays in the main arena.
- Solo select and versus stay in the arena, because the other fighter stands on an arena podium.

**How it works** (`MenuWorld.UseRoom`, `Frame`, `CurrentCam`, `BuildHall`)
- Rooms stand backstage, above ground and 26 m behind the arena on the camera side, side by side along a row. The
  `room.at` value (in metres) is each room's place on the row; rooms are about 9 m wide, so space them 11 m apart.
- The bowl sector on the camera side is left out, which leaves a gap in the stands. No screen's camera looks that way.
- A placeholder hallway runs from that gap back toward the rooms:
  - navy walls, floor and ceiling, from 8.6 m to 19.5 m out, 5.2 m wide;
  - cyan light strips along it;
  - gold frames every 2.5 m.
- Moving between the arena and a room is one camera move of about 2.1 s:
  - the camera turns to face down the hallway in the first 38% of the move;
  - it travels along a curve through the hallway's two ends;
  - it turns onto the room's framing.
- The featured fighter steps across 30% of the way in, once the camera has turned its back on them.
- Moving between two rooms is a glide along the row of about 1 s.
- Moving between home and CUSTOMIZE inside a room is the normal 0.65 s glide.

**Rooms installed** (`models/menu`; the `room.front` values are in `menu_environments.json`)

| Environment | Room | Row position | Fighter |
|---|---|---|---|
| `neon_lab` | Genetics Lab | 0 | Darwin |
| `ember_glow` | Robotics Garage | 11 | Koko |
| `backstage` | Main Arena Backstage | -11 | none yet |
| `stealth_dojo` | Stealth Dojo | 22 | none yet |
| `thermal_chamber` | Thermal Chamber | -22 | none yet |
| `aquatic_bay` | Aquatic Pressure Bay | 33 | none yet |
| `casino_lounge` | VIP Casino Lounge | -33 | none yet |
| `biodome` | Bioluminescent Biodome | 44 | none yet |
| `speed_tunnel` | Speed Training Tunnel | -44 | none yet |

To give a fighter a room, set their `environment` in `menu_environments.json`.

**Room decorations** (the Darwin and Koko prop packs, added 2026-12-21)
- 10 props per room, in `models/menu/props`, each named `BC_Darwin_Prop_*` or `BC_Koko_Prop_*`.
  - The pack's FBXs were converted to GLB.
  - Their atlas was cut to 512 px JPEG and the normal maps were dropped: about 100 KB per prop instead of 1.1 MB.
- Placement comes from the pack's own placement files. It lives in `menu_environments.json`, in the room's `props` list:
  - `model` is the path under `models/menu`;
  - `pos` is in metres, in the room's own space (Y up, the root at the bottom of the plinth);
  - `rotY` is in degrees; `scale` is a multiplier.
- Props load with their room, the first time it is shown.
- Material slots named `Accent_Purple` and `Accent_Ember` glow in fixed colours: Darwin's violet and Koko's ember. The
  pack's other glow and glass slots follow the room's colours as before.
- The named moving parts (the floating brain, crates and dumbbell, the hoist arm, the drawers) are not animated yet.

**Not built yet**
- The tunnel walk-out at match start.
- A modelled hallway to replace the placeholder.

**Materials**
- Emission slots (`BC_Lab_Emission_*`) glow in the environment's cyan and gold.
- `BC_Lab_Glass_Cyan` is drawn as a faint additive cyan sheen, so the chamber's inside shows through.
- The other surfaces use the menu's painted look.
- The lockers, drawers and doors are separate meshes, but nothing animates them yet.

## Audio pack (Brawl Circuit SFX pack, added 2026-12-20)

Announcer B is the official announcer. Its lines replace the old announcer's in `sounds/announcer`; the old files are
backed up outside the project. The crowd lives in `sounds/crowd` and the menu sounds in `sounds/ui`.

**Format**
- The MP3s were converted to 16-bit WAV, because the game's loader reads WAV only.
- The UI clips were cut to single hits. The pack's `ui_move` held several clicks, so only its first click is kept.
- The pack's "Reference Only" files were not imported.

**Announcer** (`Sfx.OnPhase` / `OnEvents`)

| When | Line |
|---|---|
| The title screen opens (once) | title |
| A fighter is picked on fighter select | that fighter's name |
| The VS screen | Enter the Circuit |
| Near the end of the countdown | Ready |
| The first frame of play | Let's Brawl |
| A stock is lost | Knockout |
| A last stock is lost | Eliminated (never called twice for the same fall) |
| The clock reaches 10 s | Final ten seconds |
| The clock's last 3, 2, 1 | the countdown numbers |
| Time runs out | Time's up |
| Sudden Death starts | Sudden Death |
| A Circuit Breaker | Circuit Breaker |
| The results screen | the winner's line (`darwin_wins`, `duddud_wins`) |

**Crowd** (`Audio/CrowdAudio.cs`)
- The arena ambience loops while a match is on and fades out over 1.2 s when it pauses or ends.
- Reactions come from small pools, never the same clip twice in a row:
  - launches: gasps, or a roar for a hit of 20% or more;
  - close calls: a launch at 110% or more that the fighter survives;
  - KOs: a cheer or applause;
  - eliminations: a roar;
  - self-destructs: an "aww";
  - tension: once per fighter, the first time they pass 120%;
  - victory: a cheer, then the winner's chant.
- Every kind of reaction has its own cooldown, and the crowd as a whole waits at least 1.6 s between reactions.
- The crowd ducks to 60% under the announcer.

**UI**
- `menu_move` and `pick_move` use ui_move.
- `menu_select` uses ui_confirm.
- `menu_back` and `pick_back` use ui_back.
- `pick_select` uses ui_character_pick.
- `pick_ready` and the results jingle are unchanged.

**Unused**
- Player one to four, CPU, Croakus and his win line, Circuit Complete, Champion, Last Chance, Comeback, Close Match,
  Overtime.
- The Croakus chant.

The game has no Croakus, no run or champion mode, and no overtime, so nothing triggers these.

**Not done from the pack's instructions**
- No AudioMixer groups and no separate Announcer, Crowd or UI volume sliders: everything follows the effects volume.
- No ScriptableObject audio bank: the game loads its sounds from StreamingAssets as before.

**Testing**
- Every wired sound file was checked to exist, have a meta file and load as 16-bit PCM.
- Nothing has been heard in Play Mode.
