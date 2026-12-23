"""Takes the one-frame snaps out of a finished fighter's clips.

    python unflip.py <in.glb> <out.glb> [<models.json> <fighter> [clips,to,leave,alone]]

A limb whose target swings to the other side of its shoulder (or whose palm turns over) can spin half a turn between two
frames: the pose is right on both sides of it, the way there isn't. Each such snap (a limb bone turning more than LIMIT
degrees in one frame, as it shows) is spread, eased, over the few frames before it, so the pose it arrives in (the hit) stays
exactly as keyed; at a clip's start, over the few after it. Given models.json, the frame a move's blow lands on is never touched: a
snap beside it is spread on its other side. Only that limb's keys there change: the mesh, the timing and every
other key are left byte for byte. Run it after animate.py; `../../anim/audit.py` checks the result."""
import json, math, struct, sys
import numpy as np

LIMIT, SPANS = 112.0, (3, 4, 5, 6, 8)
ARM, LEG = ('upperarm', 'lowerarm', 'hand'), ('upperleg', 'lowerleg', 'foot')


def mul(a, b):
    ax, ay, az, aw = a.T; bx, by, bz, bw = b.T
    return np.stack([aw * bx + ax * bw + ay * bz - az * by, aw * by - ax * bz + ay * bw + az * bx, aw * bz + ax * by - ay * bx + az * bw, aw * bw - ax * bx - ay * by - az * bz], 1)


def slerp(a, b, u):
    d = float(a @ b)
    if d < 0: b, d = -b, -d
    if d > 0.9995: q = a + (b - a) * u
    else:
        t = math.acos(d); q = (a * math.sin((1 - u) * t) + b * math.sin(u * t)) / math.sin(t)
    return q / np.linalg.norm(q)


def hits(models, rig):
    """{clip: where in it (0..1) its blows land}"""
    out = {}
    def walk(x):
        if isinstance(x, list) and len(x) >= 2 and isinstance(x[0], str) and isinstance(x[1], (int, float)): out.setdefault(x[0], set()).add(float(x[1]))
        elif isinstance(x, dict): [walk(v) for v in x.values()]
    walk(json.load(open(models, encoding='utf8'))['rigs'][rig]['moves'])
    return out


def main(src, out, models=None, rig=None, keep=''):
    land = hits(models, rig) if models else {}
    d = bytearray(open(src, 'rb').read())
    n = struct.unpack('<I', d[12:16])[0]
    g, base = json.loads(d[20:20 + n]), 28 + n
    nodes = g['nodes']
    par = {k: i for i, x in enumerate(nodes) for k in x.get('children', [])}
    ids = {x.get('name'): i for i, x in enumerate(nodes)}
    used = {}
    for a in g['animations']:
        for s in a['samplers']: used[s['output']] = used.get(s['output'], 0) + 1

    def where(i):
        ac = g['accessors'][i]; v = g['bufferViews'][ac['bufferView']]
        return base + v.get('byteOffset', 0) + ac.get('byteOffset', 0), ac['count']
    total, clips, left = 0, [], []
    for a in g['animations']:
        if a['name'] in keep.split(','): continue
        Q, out_of, N = {}, {}, 0
        for c in a['channels']:
            if c['target']['path'] != 'rotation': continue
            o = a['samplers'][c['sampler']]['output']; at, cnt = where(o)
            Q[c['target']['node']] = np.frombuffer(bytes(d[at:at + cnt * 16]), '<f4').reshape(-1, 4).astype(float).copy()
            out_of[c['target']['node']] = o; N = max(N, cnt)
        if N < 3: continue

        def world(i):
            q = Q.get(i)
            if q is None or len(q) != N: q = np.tile(np.array((q[0] if q is not None else nodes[i].get('rotation', (0, 0, 0, 1))), float), (N, 1))
            return mul(world(par[i]), q) if i in par else q

        def steps(b):
            w = world(b); return 2 * np.degrees(np.arccos(np.minimum(1, np.abs((w[1:] * w[:-1]).sum(1)))))
        pins = sorted({int(round(h * (N - 1))) for h in land.get(a['name'], ()) if 0 < h < 1})
        touched = set()
        for limb in (ARM, LEG):
            for side in ('.l', '.r'):
                chain = [ids[b + side] for b in limb if b + side in ids and ids[b + side] in Q and len(Q[ids[b + side]]) == N and used[out_of[ids[b + side]]] == 1]
                for span in SPANS:
                    bad = sorted({i for b in chain for i, s in enumerate(steps(b)) if s > LIMIT})
                    if not bad: break
                    for i in bad:
                        if max(steps(b)[i] for b in chain) <= LIMIT: continue
                        e = i + 1; s = e - span
                        if s < 0: s, e = 0, min(N - 1, max(e, span))
                        for p in pins:
                            if not s < p < e: continue
                            if p <= i: s, e = p, min(N - 1, p + span)
                            else: s, e = max(0, p - span), p
                        for b in chain:
                            q = Q[b]; q0, q1 = q[s].copy(), q[e].copy()
                            for k in range(s + 1, e): q[k] = slerp(q0, q1, (k - s) / (e - s))
                            touched.add(b)
                        total += 1
                w = max([steps(b).max() for b in chain] or [0])
                if w > 120: left.append('%s %s%s %d' % (a['name'], limb[0], side, w))
        for b in touched:
            q = Q[b]
            for i in range(1, N):   # (one hemisphere, for the game's straight-line blend between keys)
                if q[i] @ q[i - 1] < 0: q[i] = -q[i]
            at, cnt = where(out_of[b]); d[at:at + cnt * 16] = q.astype('<f4').tobytes()
        if touched: clips.append(a['name'])
    open(out, 'wb').write(d)
    print('%d snaps spread out in %d clips: %s' % (total, len(clips), ', '.join(clips)))
    if left: print('still over 120:', '; '.join(left))


if __name__ == '__main__': main(*sys.argv[1:6])
