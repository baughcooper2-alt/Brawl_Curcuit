# Scourge (Captain Octo)

The octopus pirate, sculpted, painted, rigged and animated from code with the shared kit (`../kit`). Run from this folder:

    blender -b --python ../kit/build.py -- scourge.blend                  # sculpt, texture, rig (add --draft for a quick one)
    blender -b --python ../kit/build.py -- anchor.blend --prop anchor     # his anchor, a model of its own (writes scourge_anchor.glb beside it)
    blender -b --python ../kit/animate.py -- scourge.blend scourge.glb    # bake every clip and export (add Clip,Clip for a few)
    python3 ../kit/verify.py scourge.glb

`animate.py` keeps his feet on the floor using his installed model; until he has one, point `FIGHTER_GLB` at any export of `scourge.blend`.

- `anatomy.py`: joints, his seven face tendrils (five traced off the art, the far side mirrored), coat, sash and feather lines.
- `sculpt.py`, `forms.py`: every part. `paint.py`, `decals/`: its surface; the waves and the skull are traced off the art.
- `anchor.py`: the anchor. Its origin is his grip, its shank runs up z; `gear.HOLD` is how it sits in `handslot.r`. The same shape, smaller, hangs at his belt.
- `rig.py`: bones and skin weights. A rule named like a bone follows that bone alone.
- `gear.py`: his tentacle hands, and the chains that swing: tendrils, coat, sash, feathers, bell cuffs, pendant. `../kit/loose.py` simulates them
  over each finished clip, so clips key only the body. `LIFE` gives each face tendril its own weight, timing and the wave that always runs down it. `flare` flings the coat out, both sides alike (0: it hangs); the sash is run after the coat and lies on it; the feathers are stiff quills that hardly sway; `wind` blows on all of it, and `GUST` keeps the gusts for the cloth.
  The anchor has its own weight: `heft` 1 lets it swing from his grip, 0 makes his arm drive it exactly, and `plant` 1 stands its point on the floor at `Rtip` so he moves about it.
  His right boot is rigid armour with no toe bone: `STEEL` is the tip it rolls up onto.
- `clips.py`: `STANCE` is the key art's pose, fitted through its camera, and the clips that loop on the ground (Idle, Walk, Jog, Sprint). `Scourge_RigCheck` is a stress test and `Scourge_TendrilCheck` / `Scourge_TendrilIdle` show his face tendrils, moving and standing still; none is a move.
- `acts.py`: the ones that play once (InitialDash, Skid, JumpSquat, Land) and the two in the air (Air, Fall). Why each moves as it does is in `docs/scourge-motion.md`.

- `basics.py`, `movement.py`, `ground.py`, `aerials.py`, `specials.py`, `throws.py`, `hurt.py`, `emotes.py`: the rest of his Home clips. `away.py`: what he is
  without the anchor (its clips start `Away`). The four cloak tentacles are their own mesh (`sculpt.extra`), folded away except in the clips that key them.

`python3 ../kit/bake.py scourge.blend scourge.glb [Clip,Clip]` does what `animate.py` does in three Blenders at once; name clips to replace only those in a
file that is already there. **The ten approved samples (Idle, Walk, Jog, InitialDash, Sprint, Skid, JumpSquat, Air, Fall, Land) are the owner's choice as they
stand in the installed `scourge.glb`: a fresh bake of them comes out slightly different (the cloth is simulated), so bake the others by name and leave those alone.**

For the game (moves, damage and notes: `docs/scourge-moveset.md`): `moves.py` writes `data/characters/scourge.json`, `publish.py` his `models.json` entry
(run it after `moves.py`), `props.py` (Blender) makes his flintlock, boot and what falls out of it, `sounds.py` his sounds, `art.py` his portraits and icons.

His looks (CUSTOMIZE): a colour table cannot tell his skin from his red coat, so four of them are painted again, texture by texture.

    blender -b --python surface_map.py -- <map folder>             # what each point of his texture is (skin, coat, gold ...) and how it lies; about 50 s
    blender -b --python skins.py -- <map folder> [look ...]        # albino, blue-ring, admiral, aurora -> models/skins/scourge-<look>.jpg and scourge_extra-<look>.jpg
    python3 ../palettes/palettes.py scourge                        # their tables, swatches and entries in models.json
    python3 art.py <work folder> --looks                           # their heads for the menus (art.py's header says how to render them first)

AURORA is painted purple, and the game fades it to blue, green and back with two colour tables: `FLOW` in `palettes.py` holds the colours and the
length of the cycle (15 seconds), `View/FighterView.Flow.cs` the fade.
