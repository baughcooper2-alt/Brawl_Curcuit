# Grudge

Builds, rigs and animates Grudge from scratch in Blender 5 (no source assets), from the owner's key art. The tools shared by
every fighter are in `../kit`. Run them from this folder:

    blender -b --python ../kit/build.py -- grudge.blend                # sculpt, texture, rig (add --draft for a quick one)
    blender -b --python ../kit/animate.py -- grudge.blend grudge.glb   # bake every clip and export (add Clip,Clip for a few)
    python3 ../kit/verify.py grudge.glb                                # skins the finished GLB: floor, loops, stretch
    blender -b --python ../kit/sheet.py -- grudge.glb out.png Grudge_Idle:s,Grudge_Walk:q   # contact sheets

Then take the one-frame arm snaps out: `python3 ../kit/unflip.py grudge.glb grudge.glb <models.json> grudge Grudge_Jab1_LeftClaw` (her first jab is one fast swipe on purpose), and check with `../../anim/audit.py`.

Then copy `grudge.glb` to `BrawlCircuit/Assets/StreamingAssets/models/` and run `python3 publish.py` (her `models.json` entry).
The clips are kept out of the floor with the installed model's shape: after changing her body, bake one clip first and pass
that file in `FIGHTER_GLB` for the full bake.

- `anatomy.py` joints and bones, `sculpt.py` shapes, `paint.py` colours, `rig.py` skin weights, `gear.py` her mohawk, jacket
  and honey jar in motion. The head and the jar are sculpted smaller and scaled up at the end (`on_head`, `on_jar`).
- `clips.py` walk, jog, sprint and crawl; `acts.py` everything else. `G` in `acts.py` is the stance of the key art.
- The `glow_claw` shell round her claws is lit by the game (`FighterView.Grudge.cs`).

For the game (moves, damage and notes: `docs/grudge-moveset.md`): `moves.py` writes `data/characters/grudge.json`, `props.py`
(Blender) makes the honey wand, jar, hive, bee and stinger, `sounds.py` her sounds, `art.py` her portraits and icons.
