# rigfix

Blender 5.2 scripts for the launch fighters' models. Run them headless:

```powershell
& "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b --python fix.py -- <rigged.glb> <out.glb> <darwin|duddud>
& "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b --python stress.py -- <model.glb> <out_prefix>
```

`fix.py` takes the rigged GLB as delivered (the version in commit `49eac73`) and writes the game version:

- Bones get the names the runtime looks up: `hips`, `spine`, `chest`, `neck`, `head`, `shoulder.l`, `upperarm.l`,
  `lowerarm.l`, `hand.l`, `upperleg.l`, `lowerleg.l`, `foot.l`, and the `.r` side.
- New non-deforming bones: `toes.l/.r` at the front of each foot, `handslot.l/.r` in each fist for held props.
- The stray icosphere and the baked test animation are removed.
- Meshes are decimated to the per-mesh ratios in `CFG`, after their texture seams are welded (otherwise each side of a
  seam is simplified on its own and the two drift apart into dark cracks).
- Darwin's body is re-skinned. A closed stand-in body (a sphere round every vertex, fused) gets Blender's heat
  weights, and the real mesh copies them from its nearest point. Heat weights on the loose fur clumps directly
  give each clump different weights and the fur shreds.
- DudDud's pistol bones are parented to his hands.
- Weights are smoothed where needed, capped at 4 influences and normalized, and all meshes are joined.

`seams.py` runs last, on `animate.py`'s output (`python seams.py <in.glb> <out.glb>`, then copy it into the game). glTF
cuts a mesh along its texture seams, and `animate.py` gives each loose piece one rigid set of weights, so the two sides of
a seam could follow different bones and pull apart when the fighter moved (the surface looked like a jigsaw). It gives
every vertex on the same spot the same weights; nothing else in the file changes.

`split_props.py` runs after it for DudDud (`python split_props.py <in.glb> <out.glb> [bone ...]`, bones default
`gun.l gun.r`). His pistols were one mesh with his hands: when the backpack claws took them, the triangles joining pistol
and hand stretched into long strands. It cuts the mesh where pistol meets body (18 vertices copied), puts each pistol
100% on its bone and takes those bones off the body. Running it again changes nothing.

`stress.py` renders rest, arms up, punch, T-pose and kick from the front and side, to compare before and after.

In Unity, **Brawl Circuit > Check Fighter Models** loads both GLBs with the game's loader and checks the bone names,
skinning and the triangle budget.
