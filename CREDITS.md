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
| Darwin | `StreamingAssets/models/darwin.glb` | Brawl Circuit team (owner's original design; mesh generated with Tripo AI, rigged 2026-12) | Proprietary | AI-generated mesh: declare in Steam's content survey |
| DudDud | `StreamingAssets/models/duddud.glb` | Brawl Circuit team (owner's original design; mesh generated with Tripo AI, rigged 2026-12) | Proprietary | AI-generated mesh: declare in Steam's content survey |
| Character-select pedestals | `StreamingAssets/models/props/platform-p*.glb` | Brawl Circuit team (owner's design; meshes generated with Runway image-to-3D) | Proprietary | AI-generated mesh: declare in Steam's content survey |
| Stages: Brawl Circuit Arena, Canopy Outpost | `StreamingAssets/models/stages/*.glb`, `backdrops/` | Brawl Circuit team (owner's design; meshes generated with Runway image-to-3D, assembled in Blender) | Proprietary | AI-generated mesh: declare in Steam's content survey |
| Victory set and trophy | `StreamingAssets/models/stages/victory.glb`, `models/props/trophy.glb` | Brawl Circuit team (owner's design; meshes generated with Runway image-to-3D, normalized in Blender) | Proprietary | AI-generated mesh: declare in Steam's content survey |
| Arena crowd | `StreamingAssets/models/stages/arena.glb` (Crowd_* cards) | Brawl Circuit team (fan rows generated with an image generator, cards placed in Blender) | Proprietary | AI-generated art: declare in Steam's content survey |
| Arena crowd cheering loops | `StreamingAssets/backdrops/crowd/` | Brawl Circuit team (the fan rows animated as 2D puppet loops) | Proprietary | AI-generated art: declare in Steam's content survey |
| Broadcast scoreboards (design version 4, red / blue horizontal) | `StreamingAssets/ui/kit/broadcast/` | Brawl Circuit team (materials generated with an image generator, assembled as UI) | Proprietary | AI-generated art: declare in Steam's content survey |
| Combat effects (hits, KO blast, psychic ring, muzzle flash, dust, landing ring, shield bubble) | `StreamingAssets/ui/kit/fx/` | Brawl Circuit team (3D effects reconstructed with Runway from generated concepts, animated and rendered in Blender) | Proprietary | AI-generated art: declare in Steam's content survey |
| Combat and rule sounds (hits, swings, shield, launches, material layers; Surge ready / lost, Circuit Breaker, clock tick, time up) | `StreamingAssets/sounds/combat/`, `sounds/rules/` | Brawl Circuit team (synthesised from scratch by `tools/sounds/make_combat_sounds.py`, `make_rules_sounds.py` and `make_breaker_sounds.py`, brought over from the team's prototype; the prototype's supplied punch / kick / swing / guard / blow-away recordings are not used, they are synthesised here too) | Proprietary | No recordings or samples |
| Stage colour grades (warm sunset, cool night, painted film) | `StreamingAssets/luts/` | Brawl Circuit team (computed by `tools/render/make_luts.py`, brought over from the team's prototype) | Proprietary | No source images |
| Polished combat effect sheets (hit sparks, hit ring, slash, crit flash, spike burst, launch smoke / fire trails, KO blast column, KO twinkle, dust puffs, jump rings, skid dust, shield shards, parry flash, charge glint / swirl, Surge aura, speed lines, Darwin's psychic fist impact / sphere / barrier / slash, Koko's muzzle flashes, energy bolt, barrel smoke, overheat steam, cartoon boom) | `StreamingAssets/ui/kit/fx/` (the 32 sheets named in its `animation.json` with source "polished image-generated FX pack") | Brawl Circuit team (original, made with an AI image generator from the team's own prompts, halved to 256 px cells; prompts in the pack's `generation-prompts.json`) | Proprietary | AI-generated images: declare in Steam's content survey |
| Effect props (psychic fist, psychic hand, rocks, singularity, banana mine, banana, Koko's finale cannons) | `StreamingAssets/models/props/psy_fist.glb`, `psy_hand.glb`, `rocks.glb`, `singularity.glb`, `banana_mine.glb`, `banana.glb`, `cannon.l.glb`, `cannon.r.glb` | Brawl Circuit team (original low-poly meshes authored in Blender; sources in `tools/props/pack/`) | Proprietary | Not image-to-3D |
| Generated sound effects (punches, kicks, slashes, critical hit, launch whooshes, shield break, cartoon explosion, psychic blast, pistol shot and whack, mech-arm whirr) | `StreamingAssets/sounds/combat/` (`hit_smack_5`, `hit_whack_5`, `hit_kraack_4`, `hit_kick_3`-`5`, `mat_blade_3`-`5`, `hit_crit_3`, `launch_whoosh_4`-`6`, `shield_break_3`, `mat_cartoon_3`, `mat_magic_3`, `mat_laser_4`, `mat_metal_4`, `mat_robot_3`); not yet used: `tools/sounds/pack/` | Brawl Circuit team (made with Runway) | Proprietary | AI-generated audio: declare in Steam's content survey; keep the Runway plan's commercial-use terms on file |
| Music: Jungle Combat, Shinobi Overdrive, Neon Grid, Gold Rush, Glorious | `StreamingAssets/music/` | Brawl Circuit team (made with Runway) | Proprietary | AI-generated music: declare in Steam's content survey; keep the Runway plan's commercial-use terms on file |
| Fighter victory / defeat / VS poses, title, loading and results backgrounds | `StreamingAssets/ui/kit/characters`, `ui/kit/backgrounds`, `ui/kit/results/background.png`, `store/steam` | Brawl Circuit team (generated with an image generator, composed by the owner) | Proprietary | AI-generated art: declare in Steam's content survey |
| Results, pause, callouts, glyphs, effects | `StreamingAssets/ui/kit/{results,pause,callouts,prompts,fx}` | Brawl Circuit team (native SVG, rasterized) | Proprietary | Callout lettering set in Barlow Condensed (SIL OFL 1.1) |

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
