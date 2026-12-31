# The menus' arena

The 3D set behind the menus, sculpted and painted in code with the stage kit (`tools/stages/arena`, `tools/stages/places`),
so it matches the maps and the fighters. It replaced the imported Meshy models on 2026-12-24.

| Model (`StreamingAssets/models/menu`) | What it is | Built by |
|---|---|---|
| `arena.glb` | The bowl, its stands and crowd, the gates and the floor | `arena.py` (`court`), `arena/bowl.py` |
| `podium.glb` | A fighter's podium. `glow_ring` takes the player's colour | `arena.py` (`podium`) |
| `hall.glb` | The passage from the bowl to the rooms | `arena.py` (`hall`) |
| `room_<name>.glb` | A fighter's own room, seen on CUSTOMIZE | `rooms.py`, one function a room |

## Building

```
blender -b --python tools/stages/menu/build.py -- <arena|podium|hall|darwin|koko|kaiser|grudge|echo|kroakus|briggs|finn|jackpot|scourge|cairn|maverick|kurenai|morana> <out.glb> <art folder> [quick]
python tools/stages/menu/pack.py <out.glb> <BrawlCircuit/Assets/StreamingAssets/models/menu/...glb>
```

- `quick` bakes small, rough maps for a look at the shapes. A full room takes about two and a half minutes, the arena ten.
- Always run `pack.py` on the result: it stores the pictures the way the graphics card holds them. Without it a room takes
  about 1.7 seconds to load, with the menus frozen.
- `look.py` renders a model from the menus' own cameras, without opening Unity (its header has the arguments).

## In the game

- `View/MenuWorld.cs` puts it together and moves the camera. `data/menu_arena.json` holds the light, the haze and the
  spotlights, in the same words as a stage's file.
- `data/menu_environments.json` gives each fighter their colours and their room. Lamps named `glow_cyan`, `glow_gold` and
  `glow_warmwhite` take those colours; any other `glow_` material keeps its own.
- `"scroll"` in `menu_arena.json` slides a material's picture along (the arena's ribbon board, the snow and pines outside Morana's
  window). With reduced motion on they stand still.

## A room for a new fighter

1. Add a function to `rooms.py` and its name to the list in `build.py`. A room's origin is the podium's centre, its back wall
   is 3 m behind, and it is 10.6 m wide. Leave the podium out: the game adds it.
2. On CUSTOMIZE the fighter list covers the left 15% of the picture and the skin card the right 38%. Put what matters between.
   A room with more to show can stand its back wall further off: Morana's carriage has it at 6 m, so its whole wall fits in the gap.
3. Build it, pack it as `room_<name>.glb`, and add an environment with `"room": "<name>"` to `menu_environments.json`.
