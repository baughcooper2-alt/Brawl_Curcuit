# Master Kroakus

Built, rigged and animated in code from the owner's key art. His moves in the owner's words: `docs/kroakus-moveset.md`; how he moves and why:
`docs/kroakus-motion.md`. The shared tools are in `../kit`; run them from this folder (Blender 5).

    blender -b --python ../kit/build.py -- kroakus.blend               # sculpt, texture, rig
    blender -b --python ../kit/animate.py -- kroakus.blend body.glb    # every clip
    python ../kit/unflip.py body.glb body.glb <models.json> kroakus
    python ../kit/face.py body.glb kroakus.glb                         # his face (visage.py)
    python ../kit/verify.py kroakus.glb
    copy kroakus.glb to BrawlCircuit/Assets/StreamingAssets/models/
    python publish.py                                                  # his models.json entry
    python ../../anim/podium.py <models folder> <victories.json> kroakus   # trophy and clap: again after every rebuild

- `anatomy.py`, `rig.py` joints and weights; `sculpt.py`, `gear.py`, `paint.py` shapes, weapons and colours.
- `states.py` standing, moving and being hit; `acts.py` attacks, specials, throws and emotes; `clips.py` puts them together.
- `moves.py` writes `data/characters/kroakus.json`; the rules only he has are in `Sim/Engine/Kroakus.cs`.
- `props.py` what leaves his hands (crescent, kunai, fly); `sounds.py` his sounds (placeholders); `art.py` portraits and icons.
- Drawn live, not keyed: the chain and the tongue (`FighterView.Kroakus.cs`), smoke and aim lines (`EffectsView.Kroakus.cs`), and the
  headband tails, coat panels and hip chain (`FighterView.Cloth.cs`).
