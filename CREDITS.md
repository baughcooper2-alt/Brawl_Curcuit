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
