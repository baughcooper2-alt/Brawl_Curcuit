# Arena V2 (test stage)

**Replaced on 2026-12-23:** the stage is now built by `tools/stages/arena`. This folder is the older version; its logo is still used.

A separate, selectable stage (`arena_v2`). The original `arena` is untouched. Gameplay (solids, platforms, ledges, spawns, respawns, side and top blast zones) is copied from `arena.json`; the bottom blast line is higher (-120, was -196) and the camera's bottom edge -130 (was -141).

Layout: you fight IN a stadium.
- The supplied deck and floating platforms are at gameplay size.
- They hang high over the field at y -125 (since 2026-12-23). The floor runs all the way under the stage and out past the camera, and the bottom blast line (-120) meets it, so a falling fighter is KO'd as they reach the floor.
- Two tiers of the supplied grandstand (x26, decimated to 35%) form a bowl 1000-1240 units back, ±80 degrees.
- The jumbotron (x45, the Brawl Circuit logo) and the booth sit on top. The tunnel arches stand on the field.
- The sky is a starry night, and four sweeping floodlights stand on the upper tier.
- A cartoon fan in every seat: 728 animated cards, 26 per grandstand module. The art is drawn by `make_fans.py`: four sheets, `backdrops/crowd/fans-a..d.png`. Each sheet is a 4 x 4 grid of 16 frames at 12 fps, every frame a row of 8 fans. Scenery `"crowd"` points SceneryStage.SetUpCrowd at them.
- Six moving spotlights (scenery `"spots"`, Runtime/View/StageSpots.cs):
  - four sweeping floodlights from the roof fixtures, with visible beams (Resources/BrawlCircuit/LightBeam.shader) and light pools on the field and deck;
  - two lamps high over the camera that cast moving shadows from the fighters across the deck (ContactShadows).
  - The Toon and SceneryLit shaders take the lights as globals (no extra passes).

Rebuild (Blender 5.2, then python):

    python -I make_fans.py <StreamingAssets>/backdrops/crowd
    python -I make_textures.py <StreamingAssets>/backdrops/arena_sky.png <this folder> 1000 100
    blender -b --python build_arena_v2.py -- <packs unzipped> <StreamingAssets>/models/stages/arena.glb bcsn_display_logo.png arena_v2.glb layout.json 0   (card_placeholder.png beside the script)
    python make_stage.py <folder holding layout.json> <StreamingAssets>

Copy `arena_v2.glb` to `models/stages/`, and `arena_v2_sky.png` to `backdrops/`. `make_stage.py` writes `data/stages/arena_v2.json`.

Last step, after the build and `make_stage.py` (they still make the old low field with a pit):

    python -I raise_stage.py <arena_v2.glb in> <arena_v2.glb out> <arena_v2.json in> <arena_v2.json out>
