# Kaiser

Builds, rigs and animates Kaiser from scratch in Blender 5 (no source assets), from the owner's key art. The
tools shared by every fighter are in `../kit`; run them from this folder.

    blender -b --python ../kit/build.py -- kaiser.blend            # sculpt, texture, rig (add --draft for a quick one)
    blender -b --python ../kit/animate.py -- kaiser.blend kaiser.glb   # bake every clip and export
    python3 check.py                                        # foot drift, floor and reach, straight from the clips
    python3 ../kit/verify.py kaiser.glb                            # skins the finished GLB: floor, loops, stretch, budget
    blender -b --python ../kit/sheet.py -- kaiser.glb out.png Kaiser_Walk:s,Kaiser_Crawl:q   # contact sheets

Then take the one-frame arm snaps out: `python3 ../kit/unflip.py kaiser.glb kaiser.glb <models.json> kaiser`, and check with `../../anim/audit.py`.

Then copy `kaiser.glb` to `BrawlCircuit/Assets/StreamingAssets/models/`. If a clip's travel changes, update his `strides`
in `models.json` (travel in metres / 1.095, his height with ears).

- `anatomy.py` joints and bones, `sculpt.py` shapes, `paint.py` + `../kit/finish.py` textures and materials, `rig.py` skin weights,
  `../kit/poser.py` posing (FK/IK), `clips.py` the animations themselves.
- Recon clips swing the `goggles` bone down over his eyes and scale `goggle_beam` up from 1/100 size, so the light is hidden
  in every other clip. Its brightness is tuned for the game's additive glow (`Mats.GlowParts`), not for Blender.
- `models.json` maps the recon clips; `Runtime/View/FighterView.Recon.cs` picks them and holds the goggles down in Recon Mode.

For the game (moves, damage and notes: `docs/kaiser-moveset.md`):

- `moves.py` writes `data/characters/kaiser.json`; `acts.py` holds the move clips and which clip plays for which move.
- `publish.py` installs the GLB and his `models.json` entry; `props.py` (Blender) makes the baton, flashbang, charge, drones, room and door.
- `breach.py` writes the Final Smash cutscene into `data/breakers.json`; its house, front door, pistol and boot are in `props.py`.
- A few clips only: `python3 ../kit/bake.py kaiser.blend <the installed kaiser.glb> Kaiser_Scene_Trot,...` puts them into that file by bone
  name and leaves everything else in it (his face, the podium clips) as it was. He is on all fours in every `Scene_` clip (`docs/kaiser-motion.md`).
- `sounds.py` makes his sounds (placeholders); `art.py` renders his portraits and icons.
