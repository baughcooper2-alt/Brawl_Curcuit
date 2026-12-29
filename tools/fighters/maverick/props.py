"""What leaves Maverick's hands and what his Final Smash is filmed with, as GLBs in models/props:   python3 props.py [name ...]
bomb       one off his crate, cut out of his own model with its paint (so it is the same bomb), its middle at the origin, fuse up
map        what he reads in his left emote
warhead    warhead.py, nose down, its middle at the origin, 1 long; warhead_held is the same one where the crate on his back has it, in that bone's own space
sky, tower a square of cloud floor that repeats every 18 along z, and a shaft of clouds that repeats every 21 up
earth, halo, stars, deck
wind       thin streaks along y, repeating every 6: moved along its length it is wind going past"""
import io
import json
import os
import struct
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [HERE, os.path.join(HERE, '../kit')]
import propkit  # noqa: E402
import warhead  # noqa: E402
from PIL import Image, ImageDraw  # noqa: E402

A = lambda *q: np.array(q, float)
MODEL = os.path.join(HERE, '../../../BrawlCircuit/Assets/StreamingAssets/models/maverick.glb')
HELD_BY, HELD_AT, HELD_TIP, HELD_SIZE = 'crate', A(0, .455, .560), 180, .62      # the warhead on his back, nose to his head, in his rest pose (metres, z up, he faces -y)
hexed = lambda c: ''.join('%02x' % round(255 * (12.92 * v if v < .0031308 else 1.055 * v ** (1 / 2.4) - .055)) for v in c)
upright = lambda P: np.stack([P[:, 0], P[:, 2], -P[:, 1]], 1)             # z up -> y up


class Glb:
    def __init__(self, path):
        b = open(path, 'rb').read()
        n = struct.unpack('<I', b[12:16])[0]
        self.g, self.bin = json.loads(b[20:20 + n]), b[28 + n:]

    def read(self, i):
        a = self.g['accessors'][i]
        v = self.g['bufferViews'][a['bufferView']]
        t = {5126: np.float32, 5123: np.uint16, 5121: np.uint8, 5125: np.uint32}[a['componentType']]
        c = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}[a['type']]
        o, s = v.get('byteOffset', 0) + a.get('byteOffset', 0), v.get('byteStride', 0)
        if s and s != c * t().nbytes:
            return np.stack([np.frombuffer(self.bin, t, c, o + s * k) for k in range(a['count'])])
        return np.frombuffer(self.bin, t, c * a['count'], o).reshape(-1, c)

    def image(self, material):
        t = self.g['materials'][material]['pbrMetallicRoughness']['baseColorTexture']['index']
        v = self.g['bufferViews'][self.g['images'][self.g['textures'][t]['source']]['bufferView']]
        return Image.open(io.BytesIO(self.bin[v.get('byteOffset', 0):v.get('byteOffset', 0) + v['byteLength']])).convert('RGB')

    def joints(self):
        s = self.g['skins'][0]
        return [self.g['nodes'][k]['name'] for k in s['joints']], self.read(s['inverseBindMatrices']).reshape(-1, 4, 4).transpose(0, 2, 1)

    def pose(self, clip, t):
        """Where every node is `t` seconds into a clip: {name: 4 x 4}."""
        an = next(a for a in self.g['animations'] if a['name'] == clip)
        own = {}
        for ch in an['channels']:
            s = an['samplers'][ch['sampler']]
            T, V = self.read(s['input'])[:, 0], self.read(s['output']).astype(float)
            i = int(np.clip(np.searchsorted(T, t) - 1, 0, max(0, len(T) - 2)))
            u = 0 if len(T) < 2 else float(np.clip((t - T[i]) / max(1e-9, T[i + 1] - T[i]), 0, 1))
            a, b = V[i], V[min(i + 1, len(V) - 1)]
            if ch['target']['path'] == 'rotation' and a @ b < 0:
                b = -b
            q = a + (b - a) * u
            own.setdefault(ch['target']['node'], {})[ch['target']['path']] = q / np.linalg.norm(q) if ch['target']['path'] == 'rotation' else q
        out = {}

        def walk(k, M):
            n = self.g['nodes'][k]
            o = own.get(k, {})
            L = np.eye(4)
            x, y, z, w = o.get('rotation', n.get('rotation', (0, 0, 0, 1)))
            L[:3, :3] = A((1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)), (2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)), (2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y))) * np.array(o.get('scale', n.get('scale', (1, 1, 1))))
            L[:3, 3] = o.get('translation', n.get('translation', (0, 0, 0)))
            out[n.get('name')] = M = M @ L
            for c in n.get('children', ()):
                walk(c, M)
        for k in self.g['scenes'][0]['nodes']:
            walk(k, np.eye(4))
        return out


def held():
    """The warhead's own space (y up, nose down) -> where it lies on his back in his rest pose (y up, he faces +z)."""
    a = np.radians(HELD_TIP)
    R = A((1, 0, 0), (0, np.cos(a), -np.sin(a)), (0, np.sin(a), np.cos(a))) @ A((0, -1, 0), (1, 0, 0), (0, 0, 1))      # (about x, after a quarter turn about its own length)
    S = A((1, 0, 0), (0, 0, 1), (0, -1, 0))                                                                                # z up -> y up
    M = np.eye(4)
    M[:3, :3], M[:3, 3] = S @ R @ S.T * HELD_SIZE, S @ HELD_AT
    return M


def painted(name, P, N, UV, T, img):
    """One mesh with one picture on it."""
    buf, views, acc = b'', [], []

    def put(b):
        nonlocal buf
        views.append(dict(buffer=0, byteOffset=len(buf), byteLength=len(b)))
        buf += b + b'\0' * (-len(b) % 4)
        return len(views) - 1
    for a, t, ct, ty in ((P, np.float32, 5126, 'VEC3'), (N, np.float32, 5126, 'VEC3'), (UV, np.float32, 5126, 'VEC2'), (np.asarray(T).reshape(-1), np.uint16, 5123, 'SCALAR')):
        a = np.asarray(a, t)
        acc.append(dict(bufferView=put(a.tobytes()), componentType=ct, count=len(a), type=ty, **(dict(min=[float(x) for x in a.min(0)], max=[float(x) for x in a.max(0)]) if ty == 'VEC3' else {})))
    f = io.BytesIO()
    img.save(f, 'PNG', optimize=True)
    pic = put(f.getvalue())
    g = dict(asset=dict(version='2.0', generator='Brawl Circuit tools/fighters/maverick/props.py'), scene=0, scenes=[dict(nodes=[0])], nodes=[dict(name=name, mesh=0)],
             meshes=[dict(name=name, primitives=[dict(attributes=dict(POSITION=0, NORMAL=1, TEXCOORD_0=2), indices=3, material=0)])],
             materials=[dict(name=name, pbrMetallicRoughness=dict(baseColorTexture=dict(index=0), metallicFactor=0, roughnessFactor=.6))], textures=[dict(source=0, sampler=0)], samplers=[dict(magFilter=9729, minFilter=9987)],
             images=[dict(bufferView=pic, mimeType='image/png')], accessors=acc, bufferViews=views, buffers=[dict(byteLength=len(buf))])
    j = json.dumps(g, separators=(',', ':')).encode()
    j += b' ' * (-len(j) % 4)
    open(os.path.join(propkit.OUT, name + '.glb'), 'wb').write(struct.pack('<III', 0x46546C67, 2, 28 + len(j) + len(buf)) + struct.pack('<II', len(j), 0x4E4F534A) + j + struct.pack('<II', len(buf), 0x004E4942) + buf)
    print(name, len(T), 'triangles, picture', img.size)


def bomb(across=192):
    """His own bomb: every patch of his paint it uses is packed again, small."""
    m = Glb(MODEL)
    names, inv = m.joints()
    q = m.g['meshes'][0]['primitives'][0]
    at = q['attributes']
    J, W = m.read(at['JOINTS_0']), m.read(at['WEIGHTS_0']).astype(float)
    W /= W.sum(1, keepdims=True)
    mine = sum(((J == names.index(n)) * W).sum(1) for n in ('bomb.l', 'fuse.l')) > .5
    T = m.read(q['indices']).reshape(-1, 3).astype(int)
    T = T[mine[T].all(1)]
    keep = np.unique(T)
    at_ = np.full(len(mine), -1)
    at_[keep] = np.arange(len(keep))
    T = at_[T]
    P, N, UV = (m.read(at[k])[keep].astype(float) for k in ('POSITION', 'NORMAL', 'TEXCOORD_0'))
    group = np.arange(len(P))                                              # the patches: triangles that share corners
    while True:
        low = group.copy()
        for k in range(3):
            np.minimum.at(low, T[:, k], group[T].min(1))
        if (low == group).all():
            break
        group = low
    pic, tall = m.image(q['material']), 0
    size = pic.size[0]
    boxes = []
    for k in np.unique(group):
        u = UV[group == k] * size
        boxes.append((k, np.floor(u.min(0)).astype(int) - 3, np.ceil(u.max(0)).astype(int) + 3))
    boxes.sort(key=lambda b: -(b[2] - b[1])[1])
    wide = max(across * 2, max((b[2] - b[1])[0] for b in boxes))
    out, x, y, row = [], 0, 0, 0
    for k, a, b in boxes:                                                   # shelves
        w, h = b - a
        if x + w > wide:
            x, y, row = 0, y + row, 0
        out.append((k, a, b, x, y))
        x, row, tall = x + w, max(row, h), max(tall, y + max(row, h))
    sheet, new = Image.new('RGB', (int(wide), int(tall))), UV.copy()
    for k, a, b, x, y in out:
        sheet.paste(pic.crop((*map(int, a), *map(int, b))), (int(x), int(y)))
        s = group == k
        new[s] = (UV[s] * size - a + (x, y)) / (wide, tall)
    body = (J[keep] == names.index('bomb.l')).any(1)
    P -= (P[body].min(0) + P[body].max(0)) / 2
    painted('maverick_bomb', P, N, new, T, sheet)
    print('  the bomb is', (P.max(0) - P.min(0)).round(3), 'm')


def chart():
    """A map with a dotted way across it, a little curled."""
    im = Image.new('RGB', (384, 270), (226, 205, 160))
    d = ImageDraw.Draw(im)
    s = .75
    for x in range(1, 8):
        d.rectangle((x * 48, 0, x * 48 + 1, 270), fill=(206, 182, 134))
    for y in range(1, 6):
        d.rectangle((0, y * 45, 384, y * 45 + 1), fill=(206, 182, 134))
    for c, xy in (((150, 176, 120), (60, 70, 230, 250)), ((150, 176, 120), (270, 40, 470, 170)), ((120, 160, 186), (250, 200, 440, 320))):
        d.ellipse([v * s for v in xy], fill=c)
    pts = [(50, 310), (130, 250), (210, 270), (280, 190), (350, 210), (430, 96)]
    for (x, y), (X, Y) in zip(pts, pts[1:]):
        for u in np.linspace(0, .85, 5):
            d.ellipse([v * s for v in (x + (X - x) * u - 5, y + (Y - y) * u - 5, x + (X - x) * u + 5, y + (Y - y) * u + 5)], fill=(190, 44, 34))
    d.line([v * s for v in (410, 76, 450, 116)], fill=(190, 44, 34), width=8)
    d.line([v * s for v in (450, 76, 410, 116)], fill=(190, 44, 34), width=8)
    d.rectangle((0, 0, 383, 269), outline=(150, 112, 66), width=7)
    P, N, UV, T = [], [], [], []
    for side in (1, -1):
        for i in range(9):
            u = i / 8
            for v in (0, 1):
                P.append(((u - .5), (v - .5) * .70, .07 * (2 * u - 1) ** 2 + .002 * side))
                N.append((0, 0, side))
                UV.append((u if side > 0 else 1 - u, 1 - v))
        b = 0 if side > 0 else 18
        T += [t if side > 0 else t[::-1] for i in range(8) for t in ((b + 2 * i, b + 2 * i + 2, b + 2 * i + 3), (b + 2 * i, b + 2 * i + 3, b + 2 * i + 1))]
    painted('maverick_map', A(*P), A(*N), A(*UV), T, im)


def smooth(P, F):
    """Triangles and smooth normals out of quads and triangles that share corners."""
    T = np.array([t for f in F for t in ([(f[0], f[1], f[2])] if len(f) == 3 else [(f[0], f[1], f[2]), (f[0], f[2], f[3])])])
    n = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]])
    N = np.zeros_like(P)
    for k in range(3):
        np.add.at(N, T[:, k], n)
    N /= np.maximum(1e-12, np.linalg.norm(N, axis=1))[:, None]
    return P[T].reshape(-1, 3), N[T].reshape(-1, 3)


def shell():
    """The warhead, y up: [(colour, triangles, normals)], every part turned outwards."""
    out = []
    for n, P, F, c in warhead.parts():
        P = np.asarray(P, float)
        flat = n.startswith(('fin', 'stripe'))
        p, q = smooth(P, F)
        if flat:
            p, q = propkit.flat(p.reshape(-1, 3, 3))
        mid = P.mean(0) if n.startswith(('skull', 'jaw', 'eye', 'nose_', 'tooth', 'fin')) else A(0, 0, 0)
        o = p - mid
        if not n.startswith(('skull', 'jaw', 'eye', 'nose_', 'tooth', 'fin')):
            o = o * (1, 1, 0) + 1e-6
        if (o * q).sum() < 0:                                             # (inside out)
            p, q = p.reshape(-1, 3, 3)[:, ::-1].reshape(-1, 3), -q.reshape(-1, 3, 3)[:, ::-1].reshape(-1, 3)
        out.append((n, hexed(c), upright(p), upright(q)))
    return out


def bombs_away():
    parts = shell()
    propkit.write('maverick_warhead', [(n, c, (p, q), propkit.O) for n, c, p, q in parts])
    names, inv = Glb(MODEL).joints()
    M = inv[names.index(HELD_BY)] @ held()
    R = M[:3, :3] / HELD_SIZE
    propkit.write('maverick_warhead_held', [(n, c, (p @ M[:3, :3].T + M[:3, 3], q @ R.T), propkit.O) for n, c, p, q in parts])


def ball(n=11, m=7):
    a, b = np.meshgrid(np.arange(n) * 2 * np.pi / n, np.linspace(0, np.pi, m + 1), indexing='ij')
    P = np.stack([np.cos(a) * np.sin(b), np.cos(b), np.sin(a) * np.sin(b)], -1).reshape(-1, 3)
    k = m + 1
    F = [(i * k + j, ((i + 1) % n) * k + j, ((i + 1) % n) * k + j + 1, i * k + j + 1) for i in range(n) for j in range(m)]
    T = np.array([t for f in F for t in ((f[0], f[1], f[2]), (f[0], f[2], f[3]))])
    return P, T[(P[T[:, 0]] - P[T[:, 1]]).any(1) & (P[T[:, 1]] - P[T[:, 2]]).any(1) & (P[T[:, 0]] - P[T[:, 2]]).any(1)]


def cloud(r, size, turn, under):
    """A heap of round lumps, flat below; what is inside another lump is left out, and what faces down unless it's seen from below."""
    P0, T0 = ball()
    L = []
    for _ in range(9):
        x = r.normal(0, .55)
        s = max(.16, .52 - .24 * abs(x)) * r.uniform(.75, 1.15)
        L.append((A(x, s * .35 + r.uniform(-.06, .10), r.normal(0, .22)), s * A(1.15, .80, 1)))
    P, N = [], []
    for i, (c, s) in enumerate(L):
        p, n = P0 * s + c, P0 / s
        n /= np.linalg.norm(n, axis=1)[:, None]
        p[:, 1] = np.maximum(p[:, 1], -.10 + .05 * p[:, 1])
        hid = np.zeros(len(p), bool)
        for j, (c2, s2) in enumerate(L):
            if j != i:
                hid |= (((p - c2) / (s2 * .97)) ** 2).sum(1) < 1
        t = T0[~hid[T0].all(1)]
        if not under:
            t = t[n[t][:, :, 1].mean(1) > -.35]
        P.append(p[t].reshape(-1, 3))
        N.append(n[t].reshape(-1, 3))
    P, N = np.concatenate(P), np.concatenate(N)
    c, s = np.cos(turn), np.sin(turn)
    R = A((c, 0, s), (0, 1, 0), (-s, 0, c))
    k = A(1.3, .8, 1) * size
    N = N / k
    return P * k @ R.T, N / np.linalg.norm(N, axis=1)[:, None] @ R.T


def clouds(name, places, under, tint='bfcae6', most=60000):
    parts, P, N = [], [], []
    for i, (at, size, turn, r) in enumerate(places):
        p, n = cloud(r, size, turn, under)
        if sum(map(len, P)) + len(p) > most:
            parts.append(('cloud%d' % len(parts), tint, (np.concatenate(P), np.concatenate(N)), propkit.O))
            P, N = [], []
        P.append(p + at)
        N.append(n)
    parts.append(('cloud%d' % len(parts), tint, (np.concatenate(P), np.concatenate(N)), propkit.O))
    propkit.write(name, parts)


def sky():
    r = np.random.default_rng(4)
    clouds('maverick_sky', [(A((i % 11 - 5) * 1.7 + r.uniform(-.5, .5), r.uniform(-.25, .12), (i // 11) * 2.0 + r.uniform(-.7, .7)), r.uniform(1.15, 2.0), r.uniform(-.5, .5), r) for i in range(99)], False)
    clouds('maverick_tower', [(A(r.choice((-1, 1)) * r.uniform(1.0, 3.6), i * .62, r.uniform(.6, 5.4)), r.uniform(.7, 1.5), r.uniform(-3, 3), r) for i in range(34)], True)


def noise(D, seed, octaves, rough=.55, warp=0.):
    """Smooth noise over directions or points (n, 3), about 0..1."""
    r = np.random.default_rng(seed)
    G = r.random((32, 32, 32))

    def one(q):
        i = np.floor(q).astype(int)
        f = q - i
        f = f * f * (3 - 2 * f)
        out = 0
        for a in (0, 1):
            for b in (0, 1):
                for c in (0, 1):
                    out = out + G[(i[:, 0] + a) % 32, (i[:, 1] + b) % 32, (i[:, 2] + c) % 32] * (f[:, 0] if a else 1 - f[:, 0]) * (f[:, 1] if b else 1 - f[:, 1]) * (f[:, 2] if c else 1 - f[:, 2])
        return out
    if warp:
        D = D + warp * (np.stack([one(D * 2 + k * 7.3) for k in range(3)], 1) - .5)
    v, a, t = 0, 1, 0
    for k in range(octaves):
        v, t, a, D = v + a * one(D), t + a, a * rough, D * 2.03 + 5.7
    return v / t


def earth(w=1024, h=512):
    lon, lat = (np.arange(w) + .5) / w * 2 * np.pi, (np.arange(h) + .5) / h * np.pi
    o, a = np.meshgrid(lon, lat)
    D = np.stack([np.cos(o) * np.sin(a), np.cos(a), np.sin(o) * np.sin(a)], -1).reshape(-1, 3)
    land = noise(D * 1.9 + 11, 3, 7, .56, .5)
    ramp = [(.40, (13, 58, 128)), (.505, (32, 110, 172)), (.52, (176, 170, 122)), (.54, (82, 134, 72)), (.62, (104, 138, 74)), (.70, (160, 142, 98))]
    C = np.stack([np.interp(land, [p for p, _ in ramp], [c[k] for _, c in ramp]) for k in range(3)], 1)
    ice = np.clip((np.abs(D[:, 1]) + .10 * (noise(D * 4, 8, 4) - .5) - .90) / .03, 0, 1)[:, None]
    C = C * (1 - ice) + 244 * ice
    wisp = np.clip((noise(D * (3.0, 6.0, 3.0) + 3, 5, 7, .62, 1.4) - .54) / .13, 0, 1)[:, None] * .92
    C = C * (1 - wisp) + np.array((250, 252, 255)) * wisp
    n, m = 64, 32
    u, v = np.meshgrid(np.linspace(0, 1, n + 1), np.linspace(0, 1, m + 1), indexing='ij')
    P = np.stack([np.cos(u * 2 * np.pi) * np.sin(v * np.pi), np.cos(v * np.pi), np.sin(u * 2 * np.pi) * np.sin(v * np.pi)], -1).reshape(-1, 3)
    k = m + 1
    T = np.array([t for i in range(n) for j in range(m) for t in ((i * k + j, (i + 1) * k + j, (i + 1) * k + j + 1), (i * k + j, (i + 1) * k + j + 1, i * k + j + 1))])
    painted('maverick_earth', P, P, np.stack([u, v], -1).reshape(-1, 2), T, Image.fromarray(C.reshape(h, w, 3).clip(0, 255).astype(np.uint8)))
    parts, rings = [], np.linspace(.985, 1.10, 9)                         # the air round it, thinner and thinner, facing whoever looks along +z
    for i, (a, b) in enumerate(zip(rings, rings[1:])):
        t = np.linspace(0, 2 * np.pi, 97)
        tri = [q for p, s in zip(t, t[1:]) for q in ((A(np.cos(p) * a, np.sin(p) * a, 0), A(np.cos(p) * b, np.sin(p) * b, 0), A(np.cos(s) * b, np.sin(s) * b, 0)), (A(np.cos(p) * a, np.sin(p) * a, 0), A(np.cos(s) * b, np.sin(s) * b, 0), A(np.cos(s) * a, np.sin(s) * a, 0)))]
        tri += [x[::-1] for x in tri]
        f = (1 - i / 8) ** 1.8
        parts.append(('glow_%d' % i, '%02x%02x%02x' % (int(70 * f), int(150 * f), int(255 * f)), propkit.flat(tri), propkit.O))
    propkit.write('maverick_halo', parts)
    r = np.random.default_rng(9)
    big = {'ffffff': [], 'a9c4ff': [], 'ffe2b8': []}
    for i in range(260):                                                   # a wall of them, 1 deep behind the origin's plane
        c, s = A(r.uniform(-1, 1), r.uniform(-1, 1), 0), .0016 + .0032 * r.random() ** 3
        q = [c + A(s, 0, 0), c + A(0, s, 0), c - A(s, 0, 0), c - A(0, s, 0)]
        big[('ffffff', 'ffffff', 'a9c4ff', 'ffe2b8')[i % 4]] += [(q[0], q[1], q[2]), (q[0], q[2], q[3]), (q[2], q[1], q[0]), (q[3], q[2], q[0])]
    propkit.write('maverick_stars', [('glow_' + c, c, propkit.flat(t), propkit.O) for c, t in big.items()])


def deck():
    """The floor they stand on: dark plates with light seams, a bright line down each side."""
    plate, seam, trim = [], [], []
    add = lambda to, at, size: to.append(propkit.box(at, size))
    for i in range(-9, 9):
        for j in range(-2, 3):
            add(plate, (i * 1.0 + .5, -.10, j * 1.0 + .2), (.965, .2, .965))
    add(seam, (0, -.13, .2), (18, .2, 5.0))
    for s in (-1, 1):
        add(trim, (0, -.10, .2 + s * 2.56), (18, .22, .09))
    join = lambda ms: (np.concatenate([m[0] for m in ms]), np.concatenate([m[1] for m in ms]))
    propkit.write('maverick_deck', [('plate', '565e70', join(plate), propkit.O), ('seam', '9fb0cc', join(seam), propkit.O), ('trim', 'f0b429', join(trim), propkit.O)])


def wind():
    r = np.random.default_rng(5)
    tri = []
    for i in range(44):
        x, z, y, L, w = r.uniform(-2.4, 2.4), r.uniform(-1.2, 2.6), r.uniform(0, 6), r.uniform(.45, 1.1), r.uniform(.004, .008)
        for k in (0, 6):
            a, m, b = A(x, y + k - L / 2, z), A(x, y + k, z), A(x, y + k + L / 2, z)
            for s in (A(w, 0, 0), A(0, 0, w)):                             # (two crossed: seen from any side)
                q = [(a, m + s, m - s), (b, m - s, m + s)]
                tri += q + [t[::-1] for t in q]
    propkit.write('maverick_wind', [('glow_wind', '9fb4cc', propkit.flat(tri), propkit.O)])


ALL = dict(bomb=bomb, map=chart, warhead=bombs_away, sky=sky, earth=earth, deck=deck, wind=wind)
if __name__ == '__main__':
    for n in sys.argv[1:] or ALL:
        ALL[n]()
