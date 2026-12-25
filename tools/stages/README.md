# Stage sets

(The set behind the menus: `menu/README.md`.)

`build_stage.py` turns an assembled battlefield GLB (nodes MainDeck, PlatformLeft / Right / Center, BackgroundScenery)
into the set a stage's `"scenery": {"model": ...}` loads from `StreamingAssets/models/stages/`.

```
& "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b --python build_stage.py -- <assembled.glb> <out.glb> <deck_top>
```

- `deck_top`: height of the deck's flat top in the source (arena -0.2, canopy -0.32; measure the stone, not the moss).
- Scale 6.5 makes the 24-unit deck the game's 156-wide deck. The soft platforms are lifted to the game's tuned
  heights (27 and 54), so the stage JSON's `platforms` match the models. `"ownPlatforms": true` stops StageView
  drawing its own.
- The background is grown 2.4x so it fills the widest camera shot. The set is turned 180 degrees so the source's
  back is behind the fighters after GlbLoader mirrors x. Meshes are decimated to half.

## Hazards: `hazards.py` (2026-12-25)

    blender -b --python tools/stages/hazards.py -- BrawlCircuit/Assets/StreamingAssets/models/stages/hazards.glb

The props of the stages' hazards, one node each: Drone, Crate, Sign (and its lit tubes, SignGlow), Rocket, Wave, Buggy. Built with the
places' kit, each at its size in the game with its foot at the origin. The rules are in the stage JSONs (`"hazard"`) and
`Sim/Engine/Hazards.cs`, the drawing in `Runtime/View/EffectsView.Hazards.cs`.
