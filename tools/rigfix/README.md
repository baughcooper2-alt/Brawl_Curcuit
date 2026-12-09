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
- Meshes are decimated to the per-mesh ratios in `CFG`.
- Darwin's body is re-skinned. A closed stand-in body (a sphere round every vertex, fused) gets Blender's heat
  weights, and the real mesh copies them from its nearest point. Heat weights on the loose fur clumps directly
  give each clump different weights and the fur shreds.
- DudDud's pistol bones are parented to his hands.
- Weights are smoothed where needed, capped at 4 influences and normalized, and all meshes are joined.

`stress.py` renders rest, arms up, punch, T-pose and kick from the front and side, to compare before and after.

In Unity, **Brawl Circuit > Check Fighter Models** loads both GLBs with the game's loader and checks the bone names,
skinning and the triangle budget.
