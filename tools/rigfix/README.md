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

`merge_clips.py` installs a replacement model on the same skeleton (`python merge_clips.py <new.glb> <current.glb>
<out.glb>`): it copies the current model's clips onto the new one by bone name and shrinks its textures to 2048. The v6
Darwin and Koko (December 2026) went in this way, with no new bake: their meshes deform cleanly under the existing clips,
their props (Darwin's brain and band, Koko's pistols, backpack and mech arms) are already rigid on their bones, and their
fur is solid, so `animate.py`, `seams.py` and `split_props.py` are not run on them. Their palette skins swap the
`Darwin_Rebuilt_Toon` and `Koko_Rebuilt_Toon` materials. Re-running `animate.py` on these files would add the old
undercoat; to re-bake, start from the v6 bind-pose GLBs instead.

`smooth_tears.py` (Blender) and `write_weights.py` smooth the weights where a model tears under its clips: the first scans
every frame of every clip and writes smoothed weights for the torn vertices and the rings around them, the second writes
those into the GLB in place. Darwin v6 had two passes at a 4 cm limit (`LIMCM=4`), which took his small spikes over all
91 clips from 2,466 to 943 edges (worst frame 199 to 94), with none over the 8 cm limit before or after.

`fist_adjust.py` (`python fist_adjust.py <in.glb> <out.glb> <degrees> <light>`) turns each of Darwin's fists (the
`Darwin_Fist_Skin` part, 100% on its hand bone) about its hand bone's axis through its own centre, and lightens its skin
map (`c' = 1 - (1 - c) * (1 - light)`). His installed fists are turned 180 degrees and 15% lighter, run after
`merge_clips.py`, the smoothing and the roughness.

`add_clips.py` adds new clips to a model already in the game without touching anything else in it
(`python add_clips.py <live.glb> <baked.glb> <out.glb> <clip> ...`). The live models went through `merge_clips.py`, the
smoothing, the roughness and `fist_adjust.py`, so a full re-bake would lose all that. Bake just the new clips instead,
with `ANIM_ONLY` set, on the model the live clips were baked on (`git show 0cdacf8:BrawlCircuit/Assets/StreamingAssets/models/<fighter>.glb`:
same skeleton), then copy them in with this. A clip of the same name is replaced. It prints the largest rest-pose
difference of the bones the new clips animate, which should be tiny. Then add the clips to `models.json` by hand
(`rigs.<rig>.states`, and a looping clip's `strides`): `apply.py` rewrites the moves from a full report.
After installing clips, run `tools/anim/audit.py` on the result (see that folder's README); it must print `PASS`.

## Darwin on the Meshy model

`meshy_swap.py` builds his model from the Meshy GLB: the old clips retargeted, the Meshy clips added, and cut copies of
the Meshy move clips. `meshy_tangents.py` adds its tangents and `meshy_skins.py` recolours the skins. The rest of his
moveset and his states are baked from `tools/anim/darwin_meshy.py` and copied in with `add_clips.py`.

`meshy_fists.py` then closes his hands in those clips (`python meshy_fists.py <in.glb> <out.glb> Darwin_Jab1 <clip>
...`). Each finger is held at its pose in the first frame of `Darwin_Jab1`, which was retargeted with his fists shut. The
script also packs the buffer again, keeping only what something still uses: `add_clips.py` leaves a replaced clip's
keys behind.

## darwin_rig_v3.py: the v3 Darwin rig

`darwin_rig_v3.py` installs the owner's re-rigged Darwin pack (2026-12-19). Convert the FBX to GLB in Blender first
(import with animation, export GLB with actions, force sampling). Then:

- `rename <in.glb> <out.glb>` renames the bones to the game's names (`Hips` to `hips`, `Forearm.L` to `lowerarm.l`,
  `Thigh.L` to `upperleg.l`, `Brain` to `brain_dome`, `PropSocket.R` to `handslot.r`...) and the takes to
  `Darwin_V3_<take>`.
- `retarget <old.glb> <v3.glb> <out.glb> <clip>...` retargets old Meshy-rig clips onto it with `meshy_retarget.py`'s
  pose copy, keeping their names.
- `join <in.glb> <out.glb> <name>=<first>+<second>...` plays a charged move's start and release as one clip.

Add the results to the live model with `add_clips.py`. An animation-only FBX (like the basic-states pack) needs a
throwaway skinned mesh to export joints from Blender.


`koko_rods.py` makes the hidden ends of Koko's pistons longer, so his metal arms stay in one piece at full reach (2026-12-27; already in the live model).
