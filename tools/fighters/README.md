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

**Every fighter gets a face** (the owner, 2026-12-24): it is part of building a fighter, not an extra. `Editor/ModelCheck` fails a model
without the jaw, eye and eyelid bones and the twelve shapes. For a new one:

1. `visage.py`: copy the nearest one (Kroakus's for a wide mouth with no lips, Kaiser's for a muzzle), measure the new head, run `face.py`.
2. A line in `KindOf` (`FighterView.Face.cs`): how far the jaw and lids go, how much the brows and mouth do. `sour` caps or raises the
   frown, `pinch` keeps a shocked mouth from showing the gum line, `worry` lifts the brows when hurt so pain doesn't read as anger.
3. Look at every expression with `faces.py`: calm, angry, hit, big hit, scared, smile, eyes shut. Pain must not look like laughing.
4. His own faces for his own moves, one method like `KroakusFace` (`FighterView.Kroakus.cs`), called from `MoveFace`: what he feels
   while aiming, tricking someone, in his supers, and one per emote.

## Loose cloth, straps and chains

Any strip of bones named `cloth_<strip>.00, .01 ...` (root to tip, 3 to 6 of them) moves by itself in the game: no keys and no profile
entry. `cloth_skirt_*` is heavy and stays near its pose, `cloth_chain*` hangs and swings, anything else (a headband's or sash's tails)
streams out behind and waves. The clip's own pose is the shape it comes back to, so key only what a move does on purpose. How it
moves is `Runtime/View/FighterView.Cloth.cs`; `kroakus/rig.py` shows how to build and weight the strips. Plan it with the design: whatever
would move in life on this fighter gets a strip.

## Weapons carried on the body

Give each its own bone, resting where it is worn, and move it to the hand in the clips that use it. When a move throws it, the game hides
the worn one and draws the flying one from `models/props` (made from the same shapes: `kroakus/props.py`), so there are never two.

## Colours

Every fighter has four colours and the golden CHAMPION besides their own. `palettes/palettes.py` holds them, a few lines each: which of the
fighter's own colours change and to what. Run it after adding a fighter or changing a picture: it writes the colour tables
(`models/palettes`), the little heads for the menus (`ui/kit/icons`) and the entries in `models.json`. `--sheet <file.jpg>` draws a preview
of them all. The fifth colour opens at mastery level 5 and CHAMPION at 10 (`GameUI.Mastery.cs`).

## Where a new fighter has to be added

Finn (2026-12-25) is the latest whole example, and the one to follow for a body that is not a person's: Kroakus (2026-12-24) is one that is. Data: `roster.json`, `characters/<id>.json`, `models.json`, `hitfx.json`, `voices.json`,
`victories.json` (written by `tools/anim/podium.py`; run it again after every rebuilt model, it adds the trophy and clap clips; Finn brings his own).
Pictures: `kit/wear.py` `LOOKS`, his `art.py`, `tools/ui/broadcast_art.py` `FACE`. Screens: the fighter lists in `GameUI.HubPages.cs` and
`GameUI.QuickPlay.cs`, `FighterMarks`, `HasKitState` and `KitStateRow` in `GameUI.HubHud.cs`. Checks: `ModelCheck.cs`, `Tests/Editor`.

Maverick (2026-12-28) adds three things: a move that is a flight with bombs let go from it (`Sim/Engine/Maverick.cs`), a cutscene built from his own set
pieces (`maverick/film.py` into `breakers.json`, `maverick/props.py`), and sounds made by one script (`maverick/sounds.py`). To add one fighter's pictures
without redrawing everyone's, cut `FACE` and `HEX_CAST` in `broadcast_art.py` down to them and call `busts()` and `hexagons()`.

Morana (2026-12-30: model, sample clips and moveset approved one after the other, then made playable) is built by `tools/fighters/morana`: `states.py`, `ground.py`, `air.py`, `specials.py`,
`grabs.py`, `rest.py` and `reacts.py` (hit reactions, tumbles, the trophy) are her clips, `effects.py` the yellow trails and hits of the preview films, `sounds.py` her sounds, `art.py` her portraits,
`trophy.py` her line in `victories.json`. `python3 tools/fighters/morana/publish.py <finished.glb>` puts the model and her clip table into the game. She adds to the kit: `sculpt.PIECES`, for things that
come off or are only shown sometimes, each a mesh and texture of its own on the same bones (`Morana_Mask`, `_Lens`, `_Gun`, `_Wings`); `paint.SEE_THROUGH`, for glass and wings (the game draws them:
`Materials.cs`, `Toon.shader`); `kit/organic.py` and `kit/fields.py`, which were Maverick's. `FighterView.Morana.cs` hides `_Mask` and `_Lens` when her mask is off; her pincers belong to the body and
move through the mask's holes by the rig. All her pieces together are 61,997 triangles, three under `ModelCheck.cs`'s budget: nothing more fits.

## Baking a few clips without Blender

`kit/quickbake.py` writes changed clips into a finished model: from the fighter's folder,
`python ../kit/quickbake.py <finished.glb> <out.glb> Clip,Clip [--compare]`. It matches the Blender bake to within 0.05 degrees on Briggs and
Cairn. Always bake from the finished model, check the result with `tools/anim/audit.py`, then copy it in.
