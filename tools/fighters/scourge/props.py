"""Scourge's things, as GLBs in models/props:  python3 props.py <his finished glb> <the anchor's glb (anchor.py, built by kit/build.py)>

The anchor keeps its own textures and carries its place in his fist in its node, so it can hang straight from handslot.r. The boot is cut
from his own model, placed so it's where his foot was on the frame it comes off (Taunt_Boot)."""
import io
import json
import os
import struct
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '../kit'))
import gear  # noqa: E402
from bake import read  # noqa: E402
from propkit import O, OUT, STEEL, box, rot, tube, write  # noqa: E402
from rig import SEG  # noqa: E402

SKIN, ANCHOR = sys.argv[1], sys.argv[2]
OFF_AT = 56                                              # (Taunt_Boot: the last frame his foot's in it)
KIND = {5121: np.uint8, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
WIDE = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}
YUP = np.array([[1, 0, 0], [0, 0, 1], [0, -1, 0]], float)      # (Blender's axes to glTF's)


def acc(G, B, i):
    a = G['accessors'][i]
    v = G['bufferViews'][a['bufferView']]
    return np.frombuffer(B, KIND[a['componentType']], a['count'] * WIDE[a['type']], v.get('byteOffset', 0) + a.get('byteOffset', 0)).reshape(a['count'], -1)


def quat(R):
    w = np.sqrt(max(0, 1 + R[0, 0] + R[1, 1] + R[2, 2])) / 2
    x, y, z = (np.copysign(np.sqrt(max(0, 1 + 2 * R[i, i] - np.trace(R))) / 2, R[(i + 2) % 3, (i + 1) % 3] - R[(i + 1) % 3, (i + 2) % 3]) for i in range(3))
    return [float(c) for c in (x, y, z, w)]


def trs(t, q, s):
    x, y, z, w = q
    M = np.eye(4)
    M[:3, :3] = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]]) * np.array(s)
    M[:3, 3] = t
    return M


G, B = read(SKIN)
N, JOINTS = G['nodes'], G['skins'][0]['joints']
AT = {n['name']: i for i, n in enumerate(N)}
UP = {c: i for i, n in enumerate(N) for c in n.get('children', [])}
bind = lambda b: np.linalg.inv(acc(G, B, G['skins'][0]['inverseBindMatrices'])[JOINTS.index(AT[b])].reshape(4, 4).T.astype(float))


def posed(bone, clip, frame):
    c = next(c for c in G['animations'] if c['name'] == clip)
    key = {(h['target']['node'], h['target']['path']): c['samplers'][h['sampler']] for h in c['channels']}
    M, i = np.eye(4), AT[bone]
    while i is not None:
        v = []
        for k, d in (('translation', (0, 0, 0)), ('rotation', (0, 0, 0, 1)), ('scale', (1, 1, 1))):
            x = N[i].get(k, d)
            if (i, k) in key:
                t, o = acc(G, B, key[i, k]['input'])[:, 0], acc(G, B, key[i, k]['output'])
                x = o[min(len(t) - 1, np.searchsorted(t, frame / 60 - 1e-4))]
            v.append(x)
        M, i = trs(*v) @ M, UP.get(i)
    return M


def save(name, g, chunks):
    buf = b''
    g['bufferViews'] = []
    for c in chunks:
        g['bufferViews'].append(dict(buffer=0, byteOffset=len(buf), byteLength=len(c)))
        buf += c + b'\0' * (-len(c) % 4)
    g['buffers'] = [dict(byteLength=len(buf))]
    j = json.dumps(g, separators=(',', ':')).encode()
    j += b' ' * (-len(j) % 4)
    with open(os.path.join(OUT, name + '.glb'), 'wb') as f:
        f.write(struct.pack('<III', 0x46546C67, 2, 28 + len(j) + len(buf)) + struct.pack('<II', len(j), 0x4E4F534A) + j + struct.pack('<II', len(buf), 0x004E4942) + buf)
    print(name, os.path.getsize(os.path.join(OUT, name + '.glb')) // 1024, 'KB')


def anchor():
    g, b = read(ANCHOR)
    M = np.eye(4)
    M[:3, :3] = YUP @ gear.HOLD @ YUP.T
    M[:3, 3] = YUP @ np.asarray(SEG['handslot.r'][0], float)
    M = np.linalg.inv(bind('handslot.r')) @ M
    g['nodes'][0].update(translation=[float(x) for x in M[:3, 3]], rotation=quat(M[:3, :3]))
    save('scourge_anchor', g, [bytes(b[v.get('byteOffset', 0):v.get('byteOffset', 0) + v['byteLength']]) for v in g['bufferViews']])


def boot():
    p = G['meshes'][0]['primitives'][0]
    a = p['attributes']
    P, Nr, U, J, W = (acc(G, B, a[k]) for k in ('POSITION', 'NORMAL', 'TEXCOORD_0', 'JOINTS_0', 'WEIGHTS_0'))
    W = W / W.sum(1, keepdims=True)
    his = (np.isin(J, [JOINTS.index(AT[b]) for b in ('lowerleg.l', 'foot.l', 'toes.l')]) * W).sum(1) > 0.5
    T = acc(G, B, p['indices'])[:, 0].reshape(-1, 3)
    T = T[his[T].all(1)]
    ids, T = np.unique(T, return_inverse=True)
    T = T.reshape(-1, 3)
    M = np.linalg.inv(posed('handslot.l', 'Scourge_Taunt_Boot', OFF_AT)) @ posed('lowerleg.l', 'Scourge_Taunt_Boot', OFF_AT) @ np.linalg.inv(bind('lowerleg.l'))
    P, Nr = P[ids] @ M[:3, :3].T + M[:3, 3], Nr[ids] @ M[:3, :3].T
    mat = G['materials'][p['material']]['pbrMetallicRoughness']
    v = G['bufferViews'][G['images'][G['textures'][mat['baseColorTexture']['index']]['source']]['bufferView']]
    im, out = Image.open(io.BytesIO(B[v.get('byteOffset', 0):v.get('byteOffset', 0) + v['byteLength']])).convert('RGB').resize((1024, 1024), Image.LANCZOS), io.BytesIO()
    im.save(out, 'JPEG', quality=88)
    box3 = dict(min=[float(x) for x in P.min(0)], max=[float(x) for x in P.max(0)])
    g = dict(asset=dict(version='2.0', generator='Brawl Circuit tools/fighters/scourge/props.py'), scene=0, scenes=[dict(nodes=[0])], nodes=[dict(name='boot', mesh=0)],
             meshes=[dict(primitives=[dict(attributes=dict(POSITION=0, NORMAL=1, TEXCOORD_0=2), indices=3, material=0)])],
             materials=[dict(name='boot', doubleSided=True, pbrMetallicRoughness=dict(baseColorTexture=dict(index=0), metallicFactor=0.0, roughnessFactor=0.6))],
             textures=[dict(source=0)], images=[dict(bufferView=4, mimeType='image/jpeg')],
             accessors=[dict(bufferView=0, componentType=5126, count=len(P), type='VEC3', **box3), dict(bufferView=1, componentType=5126, count=len(P), type='VEC3'), dict(bufferView=2, componentType=5126, count=len(P), type='VEC2'), dict(bufferView=3, componentType=5123, count=T.size, type='SCALAR')])
    save('scourge_boot', g, [np.asarray(P, np.float32).tobytes(), np.asarray(Nr, np.float32).tobytes(), np.asarray(U[ids], np.float32).tobytes(), np.asarray(T, np.uint16).tobytes(), out.getvalue()])


def flintlock():
    """Barrel out along his arm (+Y), its butt turned down into his palm."""
    wood, brass, dark = '5a3018', 'e0a52e', '2b2118'
    at = lambda m: (lambda P, N: ((np.stack([P[:, 0], P[:, 1], P[:, 2]], 1)) @ R.T, N @ R.T))(*m)
    R = np.stack([[0.743, 0, 0.669], [0, 1, 0], [-0.669, 0, 0.743]], 1)
    parts = [('stock', wood, box((0, 0.040, 0.030), (0.036, 0.150, 0.032))), ('fore', wood, box((0, 0.125, 0.030), (0.030, 0.060, 0.022))),
             ('butt', wood, rot(box((0, -0.065, 0.004), (0.036, 0.095, 0.038)), 0, 42, (0, -0.030, 0.026))), ('cap', brass, rot(tube([(-0.128, 0.018), (-0.120, 0.027), (-0.106, 0.026), (-0.100, 0.020)], 1, (0, 0, 0.004)), 0, 42, (0, -0.030, 0.026))),
             ('barrel', STEEL, tube([(-0.015, 0.0190), (0.150, 0.0165), (0.168, 0.0175), (0.196, 0.0260), (0.200, 0.0260)], 1, (0, 0, 0.056))), ('bore', '101214', tube([(0.2005, 0.0195), (0.2010, 0.0195)], 1, (0, 0, 0.056))),
             ('band1', brass, tube([(0.080, 0.0205), (0.092, 0.0205)], 1, (0, 0, 0.055))), ('band2', brass, tube([(0.140, 0.0200), (0.150, 0.0200)], 1, (0, 0, 0.055))), ('ring', brass, tube([(-0.018, 0.0205), (-0.008, 0.0205)], 1, (0, 0, 0.055))),
             ('plate', brass, box((0.0195, 0.018, 0.036), (0.004, 0.066, 0.024))), ('hammer', dark, rot(box((0.026, 0.004, 0.062), (0.009, 0.012, 0.042)), 0, 24, (0.026, 0.004, 0.044))), ('jaw', dark, box((0.026, 0.004, 0.082), (0.011, 0.026, 0.010))), ('pan', dark, box((0.026, 0.040, 0.052), (0.009, 0.020, 0.024))),
             ('guard', brass, box((0, 0.012, -0.010), (0.008, 0.050, 0.004))), ('guard2', brass, box((0, 0.036, 0.002), (0.008, 0.004, 0.026))), ('trigger', dark, box((0, 0.008, 0.002), (0.005, 0.006, 0.020)))]
    write('scourge_flintlock', [(n, c, at(m), O) for n, c, m in parts])


def junk():
    """What else was in the boot. (Lengthways along X.)"""
    squash = lambda m, s: (m[0] * s, m[1])
    write('scourge_fish', [('body', '7fa7b8', squash(tube([(-0.075, 0.006), (-0.055, 0.016), (-0.020, 0.030), (0.020, 0.034), (0.055, 0.026), (0.080, 0.010), (0.084, 0.004)], 0), (1, 1, 0.45)), O), ('belly', 'e4e2d2', squash(tube([(-0.050, 0.010), (-0.010, 0.026), (0.030, 0.028), (0.070, 0.012)], 0, (0, -0.008, 0)), (1, 1, 0.47)), O),
                           ('tail1', '4f7484', rot(box((-0.092, 0.012, 0), (0.044, 0.018, 0.006)), 2, -34, (-0.075, 0, 0)), O), ('tail2', '4f7484', rot(box((-0.092, -0.012, 0), (0.044, 0.018, 0.006)), 2, 34, (-0.075, 0, 0)), O), ('fin', '4f7484', rot(box((0.004, 0.040, 0), (0.044, 0.018, 0.005)), 2, -16, (0, 0.03, 0)), O),
                           ('eye1', 'f5f1e2', tube([(0.0105, 0.0075), (0.0150, 0.0060)], 2, (0.058, 0.007, 0)), O), ('eye2', 'f5f1e2', tube([(-0.0150, 0.0060), (-0.0105, 0.0075)], 2, (0.058, 0.007, 0)), O), ('pupil1', '14181a', tube([(0.0150, 0.0035), (0.0158, 0.0030)], 2, (0.059, 0.007, 0)), O), ('pupil2', '14181a', tube([(-0.0158, 0.0030), (-0.0150, 0.0035)], 2, (0.059, 0.007, 0)), O)])
    write('scourge_bottle', [('glass', '2f6b46', tube([(-0.080, 0.026), (-0.076, 0.031), (0.020, 0.031), (0.046, 0.014), (0.080, 0.0125), (0.082, 0.0155), (0.092, 0.0155)], 0), O), ('label', 'd9c79a', tube([(-0.052, 0.0318), (0.002, 0.0318)], 0), O), ('cork', '9a6b3c', tube([(0.092, 0.0105), (0.104, 0.0115)], 0), O)])
    ball = [(-0.034 * np.cos(a), max(0.001, 0.034 * np.sin(a))) for a in np.linspace(0, np.pi, 9)]
    write('scourge_orange', [('orange', 'f28a1c', tube(ball, 1), O), ('stalk', '4d7a2a', tube([(0.032, 0.005), (0.038, 0.003)], 1), O), ('leaf', '4d7a2a', rot(box((0.014, 0.036, 0), (0.026, 0.003, 0.013)), 2, 16, (0, 0.036, 0)), O)])


anchor()
boot()
flintlock()
junk()
