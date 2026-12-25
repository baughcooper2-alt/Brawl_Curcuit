# After a stance change that rebakes only the idle clip: carries the change into the start and end of every other clip of that fighter.
# Wherever the changed limb stands as it did in the old stance, it is moved to the new one, less and less the further it is from it.
#
#     python restance.py <old.glb> <new.glb> <out.glb> <idle clip> <bone,bone,...>
#
# old: the model before the change, new: the same with the new idle clip in it. A strike, far from the stance, is left alone.
import json, struct, sys
import numpy as np

NEAR, FAR = 6, 45   # degrees from the old stance (the limb's worst joint): the whole change up to NEAR, none from FAR


def load(p):
    b = open(p, 'rb').read(); n = struct.unpack('<I', b[12:16])[0]
    return json.loads(b[20:20 + n]), bytearray(b[28 + n:]), b[:28 + n]


def mul(a, b):
    ax, ay, az, aw = np.moveaxis(a, -1, 0); bx, by, bz, bw = np.moveaxis(b, -1, 0)
    return np.stack([aw * bx + ax * bw + ay * bz - az * by, aw * by - ax * bz + ay * bw + az * bx, aw * bz + ax * by - ay * bx + az * bw, aw * bw - ax * bx - ay * by - az * bz], -1)


def turn(g, B, clip, bone):
    for c in clip['channels']:
        if g['nodes'][c['target']['node']].get('name') == bone and c['target']['path'] == 'rotation':
            a = g['accessors'][clip['samplers'][c['sampler']]['output']]; v = g['bufferViews'][a['bufferView']]
            return np.frombuffer(B, np.float32, a['count'] * 4, v.get('byteOffset', 0) + a.get('byteOffset', 0)).reshape(-1, 4)


def main(old, new, out, idle, bones):
    bones = bones.split(',')
    go, Bo, _ = load(old); g, B, head = load(new)
    o = next(a for a in go['animations'] if a['name'] == idle); n = next(a for a in g['animations'] if a['name'] == idle)
    was = {b: turn(go, Bo, o, b)[0] for b in bones}; now = {b: turn(g, B, n, b)[0] for b in bones}
    seen, moved = set(), 0
    for a in g['animations']:
        if a['name'] == idle: continue
        q = {b: turn(g, B, a, b) for b in bones}
        if any(v is None for v in q.values()) or q[bones[0]].__array_interface__['data'][0] in seen: continue
        seen.add(q[bones[0]].__array_interface__['data'][0])
        far = np.max([2 * np.degrees(np.arccos(np.clip(np.abs((q[b] * was[b]).sum(1)), 0, 1))) for b in bones], 0)
        w = np.clip((FAR - far) / (FAR - NEAR), 0, 1); w = w * w * (3 - 2 * w)
        if w.max() <= 0: continue
        moved += 1
        for b in bones:
            d = mul(now[b], was[b] * np.array([-1, -1, -1, 1], np.float32)); d = d * (1 if d[3] >= 0 else -1)
            part = np.array([0, 0, 0, 1], np.float32) * (1 - w)[:, None] + d * w[:, None]; part /= np.linalg.norm(part, axis=1, keepdims=True)
            q[b][:] = mul(part, q[b])
    open(out, 'wb').write(head + bytes(B)); print(f'{moved} clips brought to the new stance')


main(*sys.argv[1:6])
