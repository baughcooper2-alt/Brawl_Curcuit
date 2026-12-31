"""What shows round Morana's moves. The owner's rule: whatever swipes leaves yellow, and lands in yellow. Her gas is the yellow of what is in the barrel (with a little green left in it: the owner, 2026-12-30).
Data, and how the previews draw it (shapes()); the game would read the same data. Frames are the move's own; sides are those of the clip she plays facing right."""
import zlib

from anatomy import *

CORE, GOLD, AMBER = (1.0, .99, .70), (1.0, .88, .10), (.98, .76, .04)                    # yellow, hottest at the leading edge, deeper as it goes
GAS, RESIN = (.90, .86, .20), (1.0, .62, .05)
BIG, SMALLS = lambda s, a, b: ('claw.' + s, a, b), lambda s, a, b: ('claw2.' + s, a, b)

# move: [(what draws it, first frame, last frame)]: 'claw' (each claw its own line), 'claw2' (a small hand's), 'needle', 'muzzle', 'boot', 'hose'; a hit can also be just 'ahead' of her
TRAILS = {
    'jab1': [BIG('l', 2, 7), SMALLS('l', 2, 7)], 'jab2': [BIG('r', 3, 8), SMALLS('r', 3, 8)], 'jab3': [BIG('l', 5.5, 11), BIG('r', 5.5, 11)], 'dashAttack': [('boot.l', 2, 8), ('boot.r', 2, 8), BIG('l', 20, 25), BIG('r', 20, 25)],
    'ftilt': [('muzzle', 6.5, 13)], 'utilt': [('needle', 4, 10)], 'dtilt': [('hose', 4, 10)], 'fsmash': [('muzzle', 16.5, 19)], 'dsmash': [('boot.l', 10.4, 16), ('boot.r', 10.4, 16)],
    'nair': [('needle', 4, 27)], 'fair': [BIG('r', 7, 13), SMALLS('r', 7, 13)], 'bair': [('needle', 7, 12)], 'uair': [BIG(s, b - 3, b + 1) for b, s in zip((7, 10, 13, 16, 19, 23), 'rlrlrl')], 'dair': [('needle', 10, 33)],
    'grab': [BIG('l', 5, 10)], 'dashGrab': [BIG('l', 8, 13)], 'pivotGrab': [BIG('l', 2, 11)], 'pummel1': [BIG('r', 2, 7)], 'pummel2': [SMALLS('r', 2, 7)], 'pummel3': [SMALLS('l', 2, 7)],
    'bthrow': [('boot.l', 26, 32), ('boot.r', 26, 32)], 'dthrow': [BIG('l', 25, 33)], 'sspecial': [BIG('l', 13, 20), BIG('r', 13, 20)], 'pinClawR': [BIG('r', 2.5, 8)], 'pinClawL': [BIG('l', 2.5, 8)], 'pinNeedle': [('needle', 5, 11)],
    'uspecial': [('boot.l', 6, 16), ('boot.r', 6, 16)], 'super1': [('needle', 8, 13), ('needle', 102, 108)], 'getupAttack': [('needle', 10, 25)], 'getupAttackDown': [('needle', 10.5, 15)], 'getupAttackTrip': [('muzzle', 9.5, 16)],
}
# move: [(frame, where, size, no lower than)]: where it lands
HITS = {
    'jab1': [(4, 'claw.l', .7)], 'jab2': [(5, 'claw.r', .75)], 'jab3': [(8, 'claw.r', 1.05)], 'dashAttack': [(8, 'ahead', 1.0)], 'ftilt': [(9, 'muzzle', .9)], 'utilt': [(7, 'needle', .9)], 'dtilt': [(7, 'hose', .75)],
    'fsmash': [(19, 'muzzle', 1.7)], 'usmash': [(16, 'muzzle', 1.6)], 'dsmash': [(12, 'boot.l', 1.3), (12, 'boot.r', 1.3)], 'nair': [(7, 'needle', .9)], 'fair': [(9, 'claw.r', 1.0)], 'bair': [(10, 'needle', 1.3)],
    'uair': [(b, 'claw.' + s, .5 if b < 23 else 1.0) for b, s in zip((7, 10, 13, 16, 19, 23), 'rlrlrl')], 'dair': [(15, 'needle', 1.3)], 'grab': [(8, 'claw.l', .45)], 'dashGrab': [(11, 'claw.l', .45)], 'pivotGrab': [(9, 'claw.l', .45)],
    'pummel1': [(4, 'claw.r', .45)], 'pummel2': [(4, 'claw2.r', .4)], 'pummel3': [(4, 'claw2.l', .4)], 'fthrow': [(26, 'muzzle', 1.4)], 'bthrow': [(28, 'boot.l', 1.3)], 'uthrow': [(28, 'muzzle', 1.4)], 'dthrow': [(30, 'claw.l', 1.4, .16)],
    'sspecial': [(16, 'claw.l', .9)], 'pinClawR': [(5, 'claw.r', .6, .20)], 'pinClawL': [(5, 'claw.l', .6, .20)], 'pinNeedle': [(9, 'needle', .9, .20)], 'super1': [(12, 'needle', 1.6), (103, 'needle', 1.0)], 'uspecial': [(9, 'ahead', .8)],
    'getupAttack': [(15, 'needle', 1.0), (21, 'needle', 1.0)], 'getupAttackDown': [(14, 'needle', 1.0)], 'getupAttackTrip': [(12, 'muzzle', .9)], 'ledgeAttack': [(22, 'muzzle', 1.4)],
}
# clip: [(where it comes out, first frame, last frame, how thick, how fast (metres a frame), which way (None: the way that thing points))]
VENTS = {
    'Fume': [('muzzle', 0, 160, 1.3, .062, None)], 'FumeWalk': [('muzzle', 0, 48, 1.3, .062, None)], 'FumeWalkBack': [('muzzle', 0, 48, 1.3, .062, None)], 'FumeAir': [('muzzle', 0, 48, 1.3, .062, None)],
    'ReliefValve': [('needle', 7, 13, 1.3, .050, None)], 'PointBlank': [('muzzle', 19, 23, 1.6, .060, None), ('muzzle', 24, 40, .5, .006, (0, 0, 1))], 'Artillery': [('muzzle', 16, 20, 1.6, .070, None), ('muzzle', 21, 38, .5, .006, (0, 0, 1))],
    'Evicted': [('muzzle', 26, 30, 1.6, .060, None)], 'Flue': [('muzzle', 28, 32, 1.6, .070, None)], 'OverTheEdge': [('muzzle', 22, 26, 1.6, .060, None)], 'BothWays': [('needle', 14, 23, 1.2, .050, (0, -1, .05)), ('needle', 14, 23, 1.2, .050, (0, 1, .05))],
    'OverHerShoulder': [('muzzle', 64, 68, 1.6, .030, None)], 'PressureHold': [('needle', 0, 60, 1.4, .020, (0, 1, .3)), ('needle', 0, 60, 1.4, .020, (0, -1, .1))], 'PressureLast': [('needle', 0, 60, 2.2, .044, (0, y, z)) for y, z in ((1, .1), (1, .9), (-1, .1), (-1, .9))], 'PressureBurst': [('needle', 1, 5, 2.6, .085, (0, y, z)) for y, z in ((1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0))],
}
GLOB = {'Resin': (18, 'needle')}                                                         # the resin she lobs
BREAKS = {'PressureBurst': (2, 'needle')}                                                  # her barrel's glass
LIFE = 8                                                                                 # frames a trail lasts

# --- where those things are on her ----------------------------------------------------------------------------------------------------------------------------------
_poses = {}


def _pose(clip, f):
    from acts import C
    from poser import solve
    s, _, loop, fn = C['Morana_' + clip]
    n = round(s * 60)
    f = f % n if loop else min(max(f, 0), n)
    if (clip, f) not in _poses:
        _poses[clip, f] = solve(fn(f / n))[:2]
    return _poses[clip, f]


def _spots(clip, f, what):
    """[(outer end, inner end)] of each line that thing draws, at a whole frame."""
    from poser import REST
    D, H = _pose(clip, f)
    kind, _, s = what.partition('.')
    m, s = (MIRROR if s == 'r' else A(1, 1, 1)), '.' + s
    on = lambda b, p: H[b] + D[b] @ (np.asarray(p, float) - REST[b])
    if kind == 'claw':
        return [(on(n + s, finger(n[:-1])[3] * m), H[n[:-1] + '1' + s]) for n in (x + '3' for x in FINGERS)] + [(H['thumb3' + s] + (H['thumb3' + s] - H['thumb2' + s]) * .8, H['thumb1' + s])]
    if kind == 'claw2':
        return [(H[c + '3' + s] + (H[c + '3' + s] - H[c + '2' + s]) * .9, H['hand2' + s]) for c in CLAWS2]
    if kind == 'needle':
        return [(on('sting', STING), on('tank', TANK1 - BARREL * .06))]
    if kind == 'muzzle':
        return [(H['muzzle'], H['muzzle'] + (H['gun'] - H['muzzle']) * .45)]
    if kind == 'boot':
        return [(H['toes' + s] + (H['toes' + s] - H['foot' + s]) * .5, H['foot' + s])]
    if kind == 'hose':
        return [(H['line.04'], H['line.04'] + (H['line.02'] - H['line.04']) * .5)]
    return [(H['head'] + A(0, -.20, .02), H['head'])]                                    # ahead of her


def _between(clip, t, what):
    """The same at any time, on a curve through the frames."""
    i, u = int(np.floor(t)), t - np.floor(t)
    P = [np.array(_spots(clip, max(0, i + d), what)) for d in (-1, 0, 1, 2)]
    return .5 * (2 * P[1] + (P[2] - P[0]) * u + (2 * P[0] - 5 * P[1] + 4 * P[2] - P[3]) * u ** 2 + (3 * P[1] - P[0] - 3 * P[2] + P[3]) * u ** 3)


def _way(clip, f, what):
    a, b = _spots(clip, f, what)[0]
    return unit(a - b)


_mix = lambda a, b, u: tuple(x + (y - x) * u for x, y in zip(a, b))


def shapes(clip, f, right, up):
    """[(corners, their colours with alpha)]: everything to draw at frame f of a clip, turned to a camera with those axes."""
    from acts import CLIP_OF
    out = []
    left = clip.endswith('Left')
    move = next((m for m, (c, _) in CLIP_OF.items() if c == 'Morana_' + clip), '')
    move = move[:-4] if left else move
    other = lambda w: w[:-1] + {'l': 'r', 'r': 'l'}[w[-1]] if left and move != 'dthrow' and w[-2:] in ('.l', '.r') else w
    sprite = lambda c, r, n, a0=0.0, thin=1.0, tilt=0.0: [c + r * (np.cos(a) * (right * np.cos(tilt) + up * np.sin(tilt)) + thin * np.sin(a) * (up * np.cos(tilt) - right * np.sin(tilt))) for a in a0 + np.linspace(0, 2 * np.pi, n, endpoint=False)]

    def disc(c, r, colour, alpha, n=14, core=0.0):
        rim = sprite(c, r, n)
        for i in range(n):
            out.append(([c, rim[i], rim[(i + 1) % n]], [(*colour, alpha), (*colour, core), (*colour, core)]))
    # gas, behind everything: puffs that slow down, swell and rise
    for v, (what, a, b, thick, fast, way) in enumerate(VENTS.get(clip, ())):
        from acts import C
        n, loop = round(C['Morana_' + clip][0] * 60), C['Morana_' + clip][2]
        for j in np.arange(a - (54 if loop else 0), b, 1.5):
            age = f - j
            if not 0 <= age < 54:
                continue
            rnd = np.random.default_rng(zlib.crc32(f'{clip}{v}{round(j % n if loop else j, 1)}'.encode()))
            i = int(j) % n if loop else int(j)
            d = unit((_way(clip, i, what) if way is None else A(*way)) + rnd.normal(0, .16, 3)) * (.7 + .6 * rnd.random())
            c = _spots(clip, i, what)[0][0] + d * fast * 11 * (1 - np.exp(-age / 11)) + A(0, 0, .0022 * age) + rnd.normal(0, .012, 3) * age / 10
            r = (.026 + (.10 + .13 * rnd.random()) * (1 - np.exp(-age / 18))) * thick ** .5
            c[2] = max(c[2], r * .5)
            disc(c, r, _mix(GAS, (.96, .90, .30), rnd.random()), .15 * thick ** .5 * min(1, age / 3 + .3) * (1 - age / 54), core=0)
    if clip in GLOB:
        a, what = GLOB[clip]
        t = f - a
        if 0 <= t < 26:
            c = _spots(clip, a, what)[0][0] + _way(clip, a, what) * .055 * t + A(0, 0, .004 * t - .0019 * t * t)
            if c[2] > .03:
                disc(c, .085, RESIN, .30)
                disc(c, .046, RESIN, 1.0, core=.95)
                disc(c + (up + right * -.5) * .014, .018, CORE, 1.0)
    if clip in BREAKS and f >= BREAKS[clip][0]:
        a, what = BREAKS[clip]
        t, P, rnd = f - a, _spots(clip, 0, what)[0][1], np.random.default_rng(3)
        if t < 9:
            disc(P, .20 + .05 * t, CORE, .9 * (1 - t / 9), n=24)
        for i in range(34):
            q, v, sp, z = rnd.random() * 2 * np.pi, .030 + .045 * rnd.random(), rnd.normal(0, .4), .020 + .022 * rnd.random()
            c = P + (right * np.cos(q) + up * np.sin(q)) * v * 16 * (1 - np.exp(-t / 16)) + A(0, 0, -.0011 * t * t)
            if c[2] > .01 and t < 40:
                out.append((sprite(c, z, 3, sp * t + i, thin=.35), [(.80, 1.0, .45, .95 * (1 - t / 40)), (.95, 1.0, .85, .95 * (1 - t / 40)), (.60, .90, .20, .95 * (1 - t / 40))]))
    # trails: a line for each claw, brightest at its outer edge, thinning out behind
    for what, a, b in TRAILS.get(move, ()):
        what = other(what)
        t0, t1 = max(a, f - LIFE), min(f, b)
        if t1 <= t0:
            continue
        ts = np.linspace(t0, t1, max(2, int((t1 - t0) * 5) + 1))
        rows = np.array([_between(clip, t, what) for t in ts])                           # (time, line, outer/inner, xyz)
        wide = {'claw': .52, 'claw2': .62, 'needle': .75, 'hose': .9}.get(what.split('.')[0], .8)
        for q in range(rows.shape[1]):
            o, n_ = rows[:, q, 0], rows[:, q, 1]
            k = np.clip(1 - (f - ts) / LIFE, 0, 1)
            inner = o + (n_ - o) * (wide * k ** .7)[:, None]
            mid = o + (inner - o) * .30
            for i in range(len(ts) - 1):
                x, y = k[i] ** .8, k[i + 1] ** .8
                cx, cy = _mix(AMBER, CORE, x), _mix(AMBER, CORE, y)
                gx, gy = _mix(AMBER, GOLD, x), _mix(AMBER, GOLD, y)
                out.append(([o[i], o[i + 1], mid[i + 1], mid[i]], [(*cx, x), (*cy, y), (*gy, .85 * y), (*gx, .85 * x)]))
                out.append(([mid[i], mid[i + 1], inner[i + 1], inner[i]], [(*gx, .85 * x), (*gy, .85 * y), (*gy, 0), (*gx, 0)]))
        # crumbs of light it sheds
        rnd = np.random.default_rng(zlib.crc32((clip + what).encode()))
        for j in np.arange(a, b, .8):
            v, r0 = rnd.normal(0, .004, 3), rnd.random()
            age = f - j
            if 0 <= age < 14 and r0 < .9:
                s = _between(clip, j, what)
                c = s[int(r0 * 7) % len(s), 0] + v * age + A(0, 0, -.00035 * age * age)
                out.append((sprite(c, .011 * (1 - age / 14) + .003, 6, r0 * 6), [(*_mix(GOLD, AMBER, age / 14), 1 - age / 14)] * 6))
    # contact: a flash, one cell of a comb opening round it, sparks, and bits of comb
    for h, what, size, *high in HITS.get(move, ()):
        t = f - h
        if not 0 <= t < 16:
            continue
        P = np.array(_spots(clip, h, other(what)))[:, 0].mean(0)
        P[2] = max(P[2], .07 * size, *high)
        rnd = np.random.default_rng(zlib.crc32(f'{move}{h}{what}'.encode()))
        a0 = rnd.random() * 6
        if t < 6:
            r, al = size * (.10 + .034 * t), 1 - t / 6
            pts = []
            for i in range(16):
                q = a0 + i * np.pi / 8
                pts.append(P + (right * np.cos(q) + up * np.sin(q)) * r * ((1.55 if i % 8 == 0 else .95 if i % 4 == 0 else .60) if i % 2 == 0 else .24))
            for i in range(16):
                out.append(([P, pts[i], pts[(i + 1) % 16]], [(*CORE, al), (*GOLD, al), (*GOLD, al)]))
            disc(P, size * .075 * (1 - t / 7), (1, 1, .92), al, core=al * .5)
        if 1 <= t < 10:
            r, w = size * (.07 + .17 * (1 - np.exp(-t / 3.5))), size * .017 * (1 - t / 10)
            a, b = sprite(P, r, 6, a0), sprite(P, r - w, 6, a0)
            for i in range(6):
                j = (i + 1) % 6
                out.append(([a[i], a[j], b[j], b[i]], [(*GOLD, .75 * (1 - t / 10))] * 4))
        for i in range(int(7 + 7 * size)):
            q, v, late = a0 + rnd.random() * 2 * np.pi, size * (.016 + .026 * rnd.random()), 9 + 6 * rnd.random()
            if t < late:
                d = right * np.cos(q) + up * np.sin(q)
                n = right * -np.sin(q) + up * np.cos(q)
                go = lambda x: P + d * v * 7 * (1 - np.exp(-max(0, x) / 7))
                w = .0065 * size ** .5 * (1 - t / late)
                out.append(([go(t + .6) + n * w, go(t + .6) - n * w, go(t - 3.0)], [(*CORE, 1), (*CORE, 1), (*AMBER, 0)]))
        for i in range(int(3 + 4 * size)):
            q, v, sp, r = rnd.random() * 2 * np.pi, size * (.010 + .014 * rnd.random()), rnd.normal(0, .35), (.013 + .012 * rnd.random()) * size ** .5
            c = P + (right * np.cos(q) + up * np.sin(q)) * v * 9 * (1 - np.exp(-t / 9)) + A(0, 0, -.0006 * t * t)
            out.append((sprite(c, r, 6, thin=.45 + .55 * abs(np.cos(sp * t + i)), tilt=q + sp * t), [(*_mix(GOLD, AMBER, rnd.random()), min(1, 1.8 * (1 - t / 16)))] * 6))
    return out
