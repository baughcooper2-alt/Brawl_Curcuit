# Finn, the whale-shark pup

Built with the shared kit (`tools/fighters/kit`, see `tools/fighters/README.md`). He is the only fighter on four legs. What he should do is in
`docs/finn-moveset.md` (the owner's words) and how he moves in `docs/finn-motion.md`.

| File | What it holds |
|---|---|
| `anatomy.py`, `sculpt.py`, `paint.py`, `visage.py`, `rig.py` | his body, spots, mouth, teeth, eyes and bones |
| `poser.py`, `motion.py` | posing a four-legged body: feet that stay where they are put, a tail that follows |
| `states.py`, `acts.py`, `clips.py` | the animation: standing and moving; every move, emote and victory; the list of them all |
| `gear.py`, `props.py` | what his clips carry, and the water, bubbles and reef pieces: `blender -b --python props.py -- [name ...]` |
| `moves.py` | every move's numbers |
| `deep.py` | the ultimate's cutscene (scene `finn_sea` in `data/breakers.json`): `python deep.py` |
| `art.py`, `sounds.py` | portraits and icons rendered from the model; placeholder sounds and voice, all made in code |

## Building

1. `sh build.sh <work folder>`: his skin (two minutes).
2. `sh try.sh <work folder> [clip,clip]`: bakes the clips and gives him his face. With a list, only those clips are in the file: good for a look, not for the game.
3. Copy `<work folder>/finn.glb` over `StreamingAssets/models/finn.glb`, then `python publish.py` (with `PYTHONPATH=../kit`): the move data, the clip
   names and the trophy's place on his head. He has his own trophy and clapping clips, so `tools/anim/podium.py` is not for him.
4. `python tools/fighters/palettes/palettes.py`, always after `publish.py`: his other colours.
5. `kit/verify.py`, `tools/anim/audit.py`, then the rule checks. The audit flags a few one-frame turns of his tail's tip: they are the hits themselves,
   at most 53 degrees in any one joint.

His room in CUSTOMIZE is `finn` in `tools/stages/menu/rooms.py`.
