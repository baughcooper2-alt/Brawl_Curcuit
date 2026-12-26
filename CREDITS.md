# Credits and asset licenses

Every file in this repository must be either our own work or under a license that allows selling it inside a
commercial game. Add a row here **before** committing any asset that is not our own. If the license is unclear, the
asset does not go in.

## Code

| What | Author | License |
|---|---|---|
| Simulation, physics, combat, CPU, netcode and tests (`BrawlCircuit/Assets/BrawlCircuit/Sim`, `Tests`, `SimTests`) | Brawl Circuit team (ported from the team's own prototype) | Proprietary |

## Data

| What | Author | License |
|---|---|---|
| Fighter data for Darwin and DudDud (bodies and movement; no moves yet) and frame data for Vanta, Brik, Zeph, Sable, Talon, Marrow, Vesper, Rattle, Pip, Rivet and Nib (`StreamingAssets/data/characters`) | Brawl Circuit team | Proprietary |
| Stages: Circuit Arena, Final Line, Twin Spire and their full-size versions, Test Floor (`StreamingAssets/data/stages`) | Brawl Circuit team | Proprietary |

## Fonts

| Font | File | Author | License |
|---|---|---|---|
| Passion One Bold | `Resources/BrawlCircuit/Fonts/PassionOne-Bold.ttf` | Fontstage | SIL Open Font License 1.1 (`PassionOne-OFL.txt` alongside) |
| Barlow Condensed ExtraBold Italic, SemiBold | `Resources/BrawlCircuit/Fonts/BarlowCondensed-*.ttf` | The Barlow Project Authors (Jeremy Tribby), via the owner's UI kit | SIL Open Font License 1.1 (`BarlowCondensed-OFL.txt` alongside) |

## Fighter models

| Fighter | File | Author | License | Notes |
|---|---|---|---|---|
| Darwin | `StreamingAssets/models/darwin.glb` | Brawl Circuit team (owner's original design; sculpted, painted and rigged in code to the owner's picture by `tools/fighters/darwin`; animations written in code, `tools/anim/darwin_moveset.py`, 2026-12-23) | Proprietary | Modelled from a design picture the owner supplied: if an image generator made it, declare that in Steam's content survey |
| Koko (DudDud in the files) | `StreamingAssets/models/duddud.glb` | Brawl Circuit team (owner's original design; sculpted, painted and rigged in code to the owner's picture by `tools/fighters/koko`; animations written in code, `tools/anim/koko_moveset.py`, 2026-12-23) | Proprietary | Modelled from a design picture the owner supplied: if an image generator made it, declare that in Steam's content survey |
| Character-select pedestals | `StreamingAssets/models/props/platform-p*.glb` | Brawl Circuit team (owner's design; meshes generated with Runway image-to-3D) | Proprietary | AI-generated mesh: declare in Steam's content survey |
| Stages: Brawl Circuit Arena, Canopy Outpost | `StreamingAssets/models/stages/*.glb`, `backdrops/` | Brawl Circuit team (owner's design; meshes generated with Runway image-to-3D, assembled in Blender) | Proprietary | AI-generated mesh: declare in Steam's content survey |
| Victory set and trophy | `StreamingAssets/models/stages/victory.glb`, `models/props/trophy.glb` | Brawl Circuit team (owner's design; meshes generated with Runway image-to-3D, normalized in Blender) | Proprietary | AI-generated mesh: declare in Steam's content survey |
| Arena crowd | `StreamingAssets/models/stages/arena.glb` (Crowd_* cards) | Brawl Circuit team (fan rows generated with an image generator, cards placed in Blender) | Proprietary | AI-generated art: declare in Steam's content survey |
| Arena crowd cheering loops | `StreamingAssets/backdrops/crowd/` | Brawl Circuit team (the fan rows animated as 2D puppet loops) | Proprietary | AI-generated art: declare in Steam's content survey |
| Brawl Circuit Arena, 2026-12 rebuild: stage, stands, animated fans, signs, sky | `StreamingAssets/models/stages/arena_v2.glb`, `backdrops/arena_v2_sky.png`, `backdrops/crowd/fans-*.png` | Brawl Circuit team (built in code in Blender with Claude: `tools/stages/arena`) | Proprietary | AI-assisted: declare in Steam's content survey |
| Canopy, Nightshift, Redrock, Moonreed, Aurora, Tidebreak, 2026-12 rebuild: sets, seated crowds, signs, skies, menu pictures (replaces their earlier models and backdrops) | `StreamingAssets/models/stages/{canopy,nightshift,redrock,moonreed,aurora,tidebreak}.glb`, `backdrops/<same names>_backdrop.png`, `backdrops/crowd/<same names>-*.png`, `backdrops/thumbs/`, `backdrops/previews/` | Brawl Circuit team (built in code in Blender with Claude: `tools/stages/places`) | Proprietary | AI-assisted: declare in Steam's content survey |
| Broadcast scoreboards (design version 4, red / blue horizontal) | `StreamingAssets/ui/kit/broadcast/` | Brawl Circuit team (materials generated with an image generator, assembled as UI) | Proprietary | AI-generated art: declare in Steam's content survey |
| Combat effects (hits, KO blast, psychic ring, muzzle flash, dust, landing ring, shield bubble) | `StreamingAssets/ui/kit/fx/` | Brawl Circuit team (3D effects reconstructed with Runway from generated concepts, animated and rendered in Blender) | Proprietary | AI-generated art: declare in Steam's content survey |
| Combat and rule sounds (hits, swings, shield, launches, material layers; Surge ready / lost, Circuit Breaker, clock tick, time up) | `StreamingAssets/sounds/combat/`, `sounds/rules/` | Brawl Circuit team (synthesised from scratch by `tools/sounds/make_combat_sounds.py`, `make_rules_sounds.py` and `make_breaker_sounds.py`, brought over from the team's prototype; the prototype's supplied punch / kick / swing / guard / blow-away recordings are not used, they are synthesised here too) | Proprietary | No recordings or samples |
| Stage colour grades (warm sunset, cool night, painted film) | `StreamingAssets/luts/` | Brawl Circuit team (computed by `tools/render/make_luts.py`, brought over from the team's prototype) | Proprietary | No source images |
| Polished combat effect sheets (hit sparks, hit ring, slash, crit flash, spike burst, launch smoke / fire trails, KO blast column, KO twinkle, dust puffs, jump rings, skid dust, shield shards, parry flash, charge glint / swirl, Surge aura, speed lines, Darwin's psychic fist impact / sphere / barrier / slash, Koko's muzzle flashes, energy bolt, barrel smoke, overheat steam, cartoon boom) | `StreamingAssets/ui/kit/fx/` (the 32 sheets named in its `animation.json` with source "polished image-generated FX pack") | Brawl Circuit team (original, made with an AI image generator from the team's own prompts, halved to 256 px cells; prompts in the pack's `generation-prompts.json`) | Proprietary | AI-generated images: declare in Steam's content survey |
| Effect props (psychic fist, psychic hand, rocks, singularity, banana mine, banana, Koko's finale cannons) | `StreamingAssets/models/props/psy_fist.glb`, `psy_hand.glb`, `rocks.glb`, `singularity.glb`, `banana_mine.glb`, `banana.glb`, `cannon.l.glb`, `cannon.r.glb` | Brawl Circuit team (original low-poly meshes authored in Blender; sources in `tools/props/pack/`) | Proprietary | Not image-to-3D |
| Darwin's emote props (light bulb, science book) | `StreamingAssets/models/props/darwin_bulb.glb`, `darwin_book.glb` | Brawl Circuit team (built by `tools/props/darwin_emote_props.py`, 2026-12-22) | Proprietary |
| Darwin's, Koko's and Echo's portraits, VS / victory / defeat art, head icons in every colour (3D renders) | `StreamingAssets/ui/kit/{portraits,characters,icons}/*{darwin,koko,echo}*.png`, `ui/kit/bc/Portraits/{Darwin,Koko,Echo}/` | Brawl Circuit team (rendered from the game models by `tools/props/portraits_dk.sh` + `portraits_dk.py`, 2026-12-23) | Proprietary |
| Generated sound effects (punches, kicks, slashes, critical hit, launch whooshes, shield break, cartoon explosion, psychic blast, pistol shot and whack, mech-arm whirr) | `StreamingAssets/sounds/combat/` (`hit_smack_5`, `hit_whack_5`, `hit_kraack_4`, `hit_kick_3`-`5`, `mat_blade_3`-`5`, `hit_crit_3`, `launch_whoosh_4`-`6`, `shield_break_3`, `mat_cartoon_3`, `mat_magic_3`, `mat_laser_4`, `mat_metal_4`, `mat_robot_3`); not yet used: `tools/sounds/pack/` | Brawl Circuit team (made with Runway) | Proprietary | AI-generated audio: declare in Steam's content survey; keep the Runway plan's commercial-use terms on file |
| Music: Jungle Combat, Shinobi Overdrive, Neon Grid, Gold Rush, Glorious | `StreamingAssets/music/` | Brawl Circuit team (made with Runway) | Proprietary | AI-generated music: declare in Steam's content survey; keep the Runway plan's commercial-use terms on file |
| Fighter victory / defeat / VS poses, title, loading and results backgrounds | `StreamingAssets/ui/kit/characters`, `ui/kit/backgrounds`, `ui/kit/results/background.png`, `store/steam` | Brawl Circuit team (generated with an image generator, composed by the owner) | Proprietary | AI-generated art: declare in Steam's content survey |
| Results, pause, callouts, glyphs, effects | `StreamingAssets/ui/kit/{results,pause,callouts,prompts,fx}` | Brawl Circuit team (native SVG, rasterized) | Proprietary | Callout lettering set in Barlow Condensed (SIL OFL 1.1) |
| Stages: Tidebreak, Aurora, Moonreed, Redrock, Nightshift | `StreamingAssets/models/stages/{tidebreak,aurora,moonreed,redrock,nightshift}.glb`, `data/stages/` (same names) | Brawl Circuit team (owner's design; meshes from 16 Runway image-to-3D reconstructions, assembled, decimated and normalized in Blender; scaled to the game by `tools/stages/build_stage.py`) | Proprietary | AI-generated meshes: declare in Steam's content survey |
| Stage backdrops, map-select thumbs and previews for those five stages | `StreamingAssets/backdrops/{tidebreak,aurora,moonreed,redrock,nightshift}_backdrop.png`, `backdrops/thumbs/`, `backdrops/previews/` (same names) | Brawl Circuit team (sky paintings made with an image generator, from the stage pack; thumbs and previews rendered from them) | Proprietary | AI-generated images: declare in Steam's content survey |
| 3D effect props (psychic barrier dome / sphere, energy orb, grip / open hand, brain glow shells, rocks, energy bullet, muzzle cone, smoke puffs, shockwave ring, impact star) and arena props (cheering fox / rabbit / raccoon spectators, waving banner, sweeping spotlight) | `StreamingAssets/models/props/fx3d/` | Brawl Circuit team (original concepts from an image generator, Runway Tripo image-to-3D, rigged and animated in Blender; reduced by `tools/props/reduce_fx3d.py`) | Proprietary | AI-generated meshes: declare in Steam's content survey |
| READY and FIGHT! match-intro word art and animation sheets | `StreamingAssets/ui/kit/callouts/{ready,fight}-{sheet,word}.png` | Brawl Circuit team (word art made with an image generator, animated in Blender) | Proprietary | AI-generated images: declare in Steam's content survey |
| Logo, title screen | `StreamingAssets/ui/kit/logos/brawl-circuit-logo.png`, `ui/kit/backgrounds/title-screen.png` | Brawl Circuit team (made with an image generator from the team's prompts; Looks-and-Feel pack, `source/VISUAL-PROMPTS.md`) | Proprietary | AI-generated images: declare in Steam's content survey |
| Alternate colours (cobalt, jade, royal, arctic) for Darwin and DudDud | `StreamingAssets/textures/{darwin,duddud}/*.jpg` | Brawl Circuit team (no longer used: they fit the models before 2026-12-23; recoloured in Blender from the fighters' own Tripo AI base-colour maps; same UVs) | Proprietary | Derived from AI-generated textures: declare in Steam's content survey |
| Announcer (Ready... Fight, Game, fighter names, Circuit Breaker, Sudden Surge, five to one, Victory) and Darwin / DudDud voices (attacks, hurts, KOs, taunts, laugh, spawn, victory) | `StreamingAssets/sounds/announcer/`, `sounds/voice/{darwin,duddud}_*`, `sounds/lines/{darwin,duddud}_*` | Brawl Circuit team (original scripts voiced with AI text-to-speech library voices; Looks-and-Feel pack, `source/voice-scripts.json`) | Proprietary | AI-generated voices: declare in Steam's content survey; keep the voice service's commercial-use terms on file |
| Echo: fighter model, animations and character-select background | `StreamingAssets/models/echo.glb`, `ui/kit/bc/Fighter_Select/Backgrounds/echo_background.png` | Brawl Circuit team (owner's original design; sculpted, painted and rigged in code to the owner's picture by `tools/fighters/echo`; animations written in code, `tools/anim/echo.py`, 2026-12-23) | Proprietary | Modelled from a design picture the owner supplied: if an image generator made it, declare that in Steam's content survey |
| Music: Circuit Theme, Arena Lights, Canopy Drums; results jingle; menu move / select / back and pick sounds | `StreamingAssets/music/{circuit_theme,arena_lights,canopy_drums}.ogg`, `sounds/ui/` | Brawl Circuit team (music made with Lyria 3 Pro, the results jingle with Eleven Music, UI sounds generated; Looks-and-Feel pack, `source/generation-plan.json`) | Proprietary | AI-generated audio: declare in Steam's content survey; keep the services' commercial-use terms on file |

Check Tripo's terms for the plan the meshes were made on: commercial use depends on it.

## Models referenced by the data (not committed yet)

`models.json` names these files. They will be copied in when the Unity runtime is brought over.

| Profile | Model | Author | License | Source |
|---|---|---|---|---|
| knight, barbarian, rogue, mage, rogue_hooded | KayKit Character Pack: Adventurers | Kay Lousberg (KayKit) | CC0 1.0 | https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Adventures-1.0 |
| skeleton_warrior, skeleton_mage, skeleton_rogue, skeleton_minion | KayKit Character Pack: Skeletons | Kay Lousberg (KayKit) | CC0 1.0 | https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Skeletons-1.0 |
| robot | RobotExpressive | Tomás Laulhé (Quaternius), modified by Don McCurdy | CC0 1.0 | https://github.com/mrdoob/three.js/tree/dev/examples/models/gltf/RobotExpressive |
| kenney_character | Starter Kit 3D Platformer character | Kenney | CC0 1.0 | https://github.com/KenneyNL/Starter-Kit-3D-Platformer |

## Not allowed

These must never be added: other companies' characters, names, logos, music or sound; animation derived from any other
game's files; downloads marked "private use only" or with an unknown source. See `ROADMAP.md`, "Clean-IP rule".
