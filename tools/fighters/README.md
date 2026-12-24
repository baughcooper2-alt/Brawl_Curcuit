# Fighters built in code

Every fighter here is sculpted, painted and rigged by Python in Blender 5.2, from the owner's pictures.

- `kaiser/`, `grudge/`: built whole, animations included (see their READMEs).
- `darwin/`, `koko/` (`duddud` in the game's files), `echo/`: a new body (2026-12-23) on the skeleton they already moved with.
  Their pictures: `handoff/references-2026-12-23/*-final.png`. Their animations: `../anim/{darwin_moveset,koko_moveset,echo}.py`.

## A new body for Darwin, Koko or Echo

In each folder: `anatomy.py` (joints, read from the rig GLB), `sculpt.py` (shapes, as distance fields), `paint.py` (colours, height,
roughness, metal), `rig.py` (which bone moves what), and for Koko and Echo `reskeleton.py` (moves the old skeleton's joints to fit).

    python reskeleton.py <old.glb> <rig.glb>                              # Koko, Echo only: then KOKO_RIG / ECHO_RIG = that file
    sh kit/try.sh <fighter> <rig.glb> <work folder> full <shots ...>      # builds <work>/<fighter>.glb and takes pictures (kit/look.py)

Any GLB of theirs from before will do as `<old.glb>` (git history has them); Darwin's own live GLB works as his rig.
Then bake his clips on the new body, put them in and check them: `../anim/README.md`, "A whole new set of clips at once".

- `kit/rebody.py` does the building; `kit/graft.py` puts the mesh on the skeleton; `kit/pelage.py` is the short painted fur;
  `kit/forms.py` the hard gear; `kit/surface.py` worn paint and leather.
- Lamps: a surface painted metal 1, roughness 0 gives its own light in the game (`Toon.shader`). `kit/lamps.py` does the same in previews.
- Darwin's fists are sculpted shut (`CURL` in his `sculpt.py`); his animations close them by those same angles (`FINGERS`, "sculpted").
- Darwin's glass dome is the game's (`models.json` "dome", `FighterView.Dome.cs`), not in the GLB.

Portraits for all three: `sh ../props/portraits_dk.sh <work> darwin koko echo`, then `portraits_dk.py` from `<work>`, then copy `kit/`.

## Faces (last step, after every other build step)

    cd tools/fighters/<fighter>
    python ../kit/face.py <fighter without a face>.glb <out>.glb     (about 2 s, no Blender)
    python ../kit/faces.py <out>.glb <pictures>.jpg                  (its expressions, drawn with Blender)

`kit/face.py` parts the mouth and gives it an inside (gums, teeth, tongue), and adds a jaw, eyelids, eyes that turn and shapes for
brows, cheeks and lips. Each fighter's measures are in its `visage.py`. The clips are left exactly as they were. It refuses a model that
already has a face: after rebuilding a fighter, run it on the fresh build; the models from before faces are at commit adee508.
What the game does with a face is `Runtime/View/FighterView.Face.cs` (a new fighter gets a line in `KindOf`).
