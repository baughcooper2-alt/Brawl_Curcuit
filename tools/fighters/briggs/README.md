# Briggs, the mole miner

Built with the shared kit (`tools/fighters/kit`, see `tools/fighters/README.md`). What he should do is in `docs/briggs-moveset.md`
(the owner's words) and how he moves in `docs/briggs-motion.md`.

| File | What it holds |
|---|---|
| `anatomy.py`, `sculpt.py`, `paint.py`, `visage.py`, `rig.py` | his body, clothes, colours, face and bones |
| `gear.py`, `gadgets.py` | what his clips carry as bones: crate, ore, helmet, headlamp beam, rail, dynamite, cart, nugget, lunch |
| `moves.py` | every move's numbers; `publish.py` writes them to `data/characters/briggs.json` |
| `clips.py`, `acts.py`, `states.py` | the animation |
| `props.py` | the things that leave his hands and the pieces of the mine: `blender -b --python props.py -- [name ...]` |
| `meltdown.py` | the ultimate's cutscene (scene `briggs_mine` in `data/breakers.json`): `python meltdown.py` |
| `art.py` | portraits, icons and the select screen's backdrop, rendered from the model |
| `sounds.py` | placeholder sounds and voice, all made in code |

## After the model is built again

1. `python publish.py` (copies the model and the move data into the game).
2. `python tools/anim/podium.py <models folder> <victories.json> briggs`, always last: a new model has no trophy or clapping clips.
3. `python kit/verify.py <glb>` and `tools/anim/audit.py`, then the rule checks.

His room in CUSTOMIZE is `briggs` in `tools/stages/menu/rooms.py`.
