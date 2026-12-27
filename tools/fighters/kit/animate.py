"""Bake a fighter's clips and write the GLB.

    cd tools/fighters/<fighter>; blender -b --python ../kit/animate.py -- <fighter.blend> <out.glb> [clip,clip]
"""
import json
import os
import sys

import bpy
import numpy as np
from mathutils import Matrix, Quaternion

sys.path[:0] = [os.getcwd(), os.path.dirname(os.path.abspath(__file__))]      # (run it in the fighter's own folder)
import clips  # noqa: E402
import gear  # noqa: E402
from acts import C  # noqa: E402
from anatomy import NAME  # noqa: E402
from clips import CLIPS  # noqa: E402
from poser import settle, solve  # noqa: E402
from rig import BONES, NAMES  # noqa: E402

CLIPS = {**CLIPS, **C}
CHECKS = getattr(clips, 'CHECKS', {})
args = sys.argv[sys.argv.index('--') + 1:]
only = args[2].split(',') if len(args) > 2 else list(CLIPS)
FPS = 60
bpy.ops.wm.open_mainfile(filepath=os.path.abspath(args[0]))
for a in list(bpy.data.actions):                         # (clips an earlier bake left in the file: they'd all be written out again)
    bpy.data.actions.remove(a)
sc = bpy.context.scene
sc.render.fps = FPS
arm = bpy.data.objects[NAME + 'Rig']
RESTM = {b.name: np.array(b.matrix_local) for b in arm.data.bones}
PAR = {n: p for n, p, _, _ in BONES}
for b in arm.pose.bones:
    b.rotation_mode = 'QUATERNION'
arm.animation_data_create()
report = {}
for name in only:
    length, travel, loop, fn = CLIPS.get(name) or CHECKS[name]
    n = max(2, int(round(length * FPS)))
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    arm.animation_data.action = act
    if act.slots:
        arm.animation_data.action_slot = act.slots[0]
    keys = {b: [] for b in NAMES}
    worst = {}
    for f in range(n + 1):
        t = 0.0 if loop and f == n else f / n             # a loop ends on the very pose it starts on
        p = fn(t)
        D, H, S, over = solve(p if p.get('done') else settle(p))
        for k, v in over.items():
            worst[k] = max(worst.get(k, 0), v)
        G = {}
        for b in NAMES:
            g = np.eye(4)
            g[:3, :3] = D[b] @ RESTM[b][:3, :3]
            g[:3, 3] = H[b]
            G[b] = g
            rl = np.linalg.inv(RESTM[PAR[b]]) @ RESTM[b] if PAR[b] else RESTM[b]
            lo = np.linalg.inv(G[PAR[b]]) @ g if PAR[b] else g
            m = np.linalg.inv(rl) @ lo
            q = Matrix(m[:3, :3].tolist()).to_quaternion()
            if keys[b] and keys[b][-1][1].dot(q) < 0:
                q = Quaternion((-q.w, -q.x, -q.y, -q.z))
            keys[b].append((m[:3, 3], q, S.get(b, (1, 1, 1))))
    for b in NAMES:
        pb = arm.pose.bones[b]
        for path, i, cnt in (('location', 0, 3), ('rotation_quaternion', 1, 4), ('scale', 2, 3)):
            if path != 'rotation_quaternion' and b not in ('hips', *gear.SCALED):
                continue
            pb.keyframe_insert(path, frame=0)             # (makes the channel; its keys are written in one go below)
            fcs = [c for c in act.layers[0].strips[0].channelbags[0].fcurves if c.data_path == pb.path_from_id(path)]
            for c in fcs:
                k = c.keyframe_points
                k.add(n + 1 - len(k))
                k.foreach_set('co', [x for f in range(n + 1) for x in (f, float(keys[b][f][i][c.array_index]))])
                k.foreach_set('interpolation', [1] * (n + 1))
                c.update()
    report[name] = {'frames': n, 'seconds': round(n / FPS, 4), 'travel': round(travel, 4), 'speed': round(travel / (n / FPS), 3), 'overreach_mm': {k: round(v * 1000, 1) for k, v in worst.items() if v > 5e-4}}
    print('[clip]', name, json.dumps(report[name]), flush=True)
arm.animation_data.action = None
for b in arm.pose.bones:
    b.matrix_basis.identity()
if only == list(CLIPS):
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args[0]).replace('.blend', '_animated.blend'))
for o in bpy.data.objects:
    o.select_set(True)
bpy.ops.export_scene.gltf(filepath=os.path.abspath(args[1]), export_format='GLB', export_animation_mode='ACTIONS', export_force_sampling=True, export_frame_step=1,
                          export_optimize_animation_size=True, export_tangents=True, export_def_bones=False, export_yup=True, export_materials='EXPORT',
                          export_image_format='AUTO', export_influence_nb=4, export_anim_slide_to_zero=True, export_reset_pose_bones=True, export_rest_position_armature=True)
print('[done]', os.path.getsize(args[1]))
