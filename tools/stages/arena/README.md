# Brawl Circuit Arena (the `arena_v2` stage), built in code

The main stage in Kaiser's and Grudge's style: sculpted shapes, painted wear, no outside models. Gameplay is untouched (`stage.py` checks it).

- `stagekit.py`: sculpting, painting (`worn`, `cast`), texture baking, writing the GLB
- `deck.py`: the main deck and the three platforms (thin underneath, so they don't hide a fighter's head)
- `bowl.py`: stands, screen, gates, legs, field, crowd cards; `fans.py`: the 32 fans, drawn as 16-frame loops; `art.py`: signs, banners, sky
- `stage.py`: lights, spotlights, haze and the moving ribbon in `data/stages/arena_v2.json`

Rebuild (Blender 5.2; about 9 minutes; `work` is any empty folder). The logo comes from `../arena_v2/bcsn_display_logo.png`.

    blender -b --python art.py -- <work> <StreamingAssets>
    blender -b --python fans.py -- <work>/crowd
    blender -b --python build.py -- <work>/arena.glb <work> all
    python stage.py <StreamingAssets>/data/stages/arena_v2.json

Then copy `arena.glb` to `models/stages/arena_v2.glb`, `sky.png` to `backdrops/arena_v2_sky.png` and `crowd/fans-*.png` to `backdrops/crowd/`.
Add `quick` to the build for a rough one, or name parts instead of `all` (deck, plat, bowl, screen, gates, legs, floor, crowd).
