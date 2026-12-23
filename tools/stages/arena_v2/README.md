# Arena V2 (test stage)

A separate, selectable stage (`arena_v2`). The original `arena` is untouched. Gameplay (solids, platforms, ledges, spawns, respawns, blast zones, camera bounds) is copied from `arena.json` unchanged.

Layout: you fight IN a stadium.
- The supplied deck and floating platforms are at gameplay size.
- They stand on an open field at y -70. The field starts behind the deck (z 40), and a dark pit face drops away in front of it, so a falling fighter never passes through the floor.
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
