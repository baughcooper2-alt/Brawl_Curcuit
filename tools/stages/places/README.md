# The six places: Canopy Outpost, Neon Nightshift, Redrock Overdrive, Moonreed Sanctuary, Aurora Reactor, Tidebreak Harbor

Rebuilt in the arena's style (sculpted shapes, painted wear, no outside models), each on its own theme: not an arena, but places where people would really sit, with a moving crowd on them. Gameplay is untouched (`stage.py` checks it).

- `kit.py`: what they share (on top of `../arena/stagekit.py`): beams, planks, steps, leaves, signs, windows, lights on strings, the seated crowd
- `canopy.py`, `nightshift.py`, `redrock.py`, `moonreed.py`, `aurora.py`, `tidebreak.py`: one place each; its list `PARTS` at the end
- `crowd.py`: the seated people, 24 a place in that place's clothes, as 16-frame loops; `sky.py`: the skies and the painted signs
- `stage.py`: light, haze, weather, moving parts, name and description in `data/stages/<place>.json`

Rebuild (Blender 5.2; 15 to 25 minutes a place; `work` is any empty folder), from this folder:

    python sky.py <work> [place,place]
    blender -b --python crowd.py -- <work>/crowd <place,place>
    bash queue.sh <work> <place> <place> ...
    bash install.sh <work> <StreamingAssets> <place> <place> ...

For a rough one in about 6 minutes: `blender -b --python build.py -- <place> <work>/<place>.glb <work> all quick`; `bash look.sh <work> <place>` takes pictures of it.
