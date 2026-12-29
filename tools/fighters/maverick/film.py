"""WARHEAD, the scene his Final Smash cuts to, shot by shot as the owner wrote it and approved it:   python3 film.py   -> data/breakers.json, scenes.maverick_warhead
Times in seconds, lengths in his heights. The sky is at y 60, the stage at 0, space at -200. Actor 0 is Maverick, 1 whoever he caught. props.py made the set."""
import json
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [HERE, os.path.join(HERE, '../kit')]
from props import HELD_BY, HELD_SIZE, MODEL, Glb, held  # noqa: E402

DATA = os.path.join(HERE, '../../../BrawlCircuit/Assets/StreamingAssets/data/breakers.json')
M, V = 0, 1
SKY, SPACE_Y = 60.0, -200.0
IN = 1.2                                    # he's under the clouds till here
LOOSE = 242                                 # the frame of his clip on which it comes off his back: he is nearly over
DROP = IN + LOOSE / 60
OVER = IN + 246 / 60
FOLLOW, PAST, STAGE, SPACE, END = OVER + .55, OVER + 1.90, OVER + 2.65, OVER + 7.75, OVER + 11.35
NEAR = PAST + .60                           # the camera is down with them
FIT = 1.0                                   # his model's metres to his heights, once he is drawn TALL as big: the game fits his crest into his height too
TALL = 1 / .8828                            # (any bone's scale in the game / 20)

A = lambda *q: np.array(q, float)
e01 = lambda t, a, b: min(1., max(0., (t - a) / (b - a)))
sm = lambda t, a, b: (lambda u: u * u * (3 - 2 * u))(e01(t, a, b))
mix = lambda a, b, u: a + (b - a) * u
r3 = lambda k: {n: round(float(v), 4) if isinstance(v, (int, float, np.floating)) and not isinstance(v, bool) else v for n, v in k.items()}
key = lambda t, **k: r3(dict(t=t, **k))
sfx = lambda t, s, vol=.8, pitch=1.0, a=M: dict(t=round(t, 3), actor=a, sfx=s, vol=vol, pitch=pitch)
span = lambda a, b, n: np.linspace(a, b, n)

# --- he soars ---------------------------------------------------------------------------------------------------------------------------------------
near = lambda t: sm(t, IN + .2, IN + 3.6)
high = lambda t: sm(t, IN, IN + 1.5)
him = lambda t: A(.10 * np.sin(t * 1.1), SKY + mix(-2.1, -.42, high(t)) + .05 * np.sin(t * 2.1), mix(2.6, 0, near(t)))


def dropped(f=LOOSE):
    """Where the warhead is, and how it's turned, on frame f of his clip (the scene's own space: x right, y up, z away from us)."""
    m = Glb(MODEL)
    names, inv = m.joints()
    X = m.pose('Maverick_WarheadSoar', f / 60)[HELD_BY] @ inv[names.index(HELD_BY)] @ held()
    S, Y = np.diag([-1., 1, 1]), np.diag([-1., 1, -1])                    # the game mirrors a model across x; then it is turned to face us
    return him(IN + f / 60) + Y @ S @ X[:3, 3] * FIT, Y @ (S @ (X[:3, :3] / HELD_SIZE) @ S)


def quat(R):
    w = np.sqrt(max(0, 1 + R[0, 0] + R[1, 1] + R[2, 2])) / 2
    if w > .05:
        return A(w, (R[2, 1] - R[1, 2]) / (4 * w), (R[0, 2] - R[2, 0]) / (4 * w), (R[1, 0] - R[0, 1]) / (4 * w))
    v = A(*[np.sqrt(max(0, 1 + 2 * R[i, i] - np.trace(R))) / 2 for i in range(3)])
    i = int(v.argmax())
    q = np.array([R[(i + 2) % 3, (i + 1) % 3] - R[(i + 1) % 3, (i + 2) % 3], *[4 * v[i] ** 2 if j == i else R[i, j] + R[j, i] for j in range(3)]]) / (4 * v[i])
    return q / np.linalg.norm(q)


def turned(q):
    w, x, y, z = q
    return A((1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)), (2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)), (2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)))


def slerp(a, b, u):
    if a @ b < 0:
        b = -b
    t = np.arccos(np.clip(a @ b, -1, 1))
    return a if t < 1e-5 else (np.sin((1 - u) * t) * a + np.sin(u * t) * b) / np.sin(t)


B0, R0 = dropped()
FLUNG, CARRY = (B0 - dropped(LOOSE - 1)[0]) * 60, .11      # his roll throws it a little: how fast it is going, and how long the air lets it


def bomb(t):
    """Falling: end over end till its nose is down, then turning slowly about itself."""
    s = t - DROP
    fall = 2.6 * s * s if s < .55 else 2.6 * .3025 + 2.86 * (s - .55)
    a = (.5 + s * .9) / 2
    q = slerp(quat(R0), A(np.cos(a), 0, np.sin(a), 0), sm(s, .05, .75))
    return B0 + A(0, -fall, -.10 * min(s, 1)) + FLUNG * CARRY * (1 - np.exp(-s / CARRY)), turned(q)


def euler(Rs):
    """The turns the game wants (z, then x, then y), each running on from the last."""
    e = np.array([(np.arcsin(np.clip(-R[1, 2], -1, 1)), np.arctan2(R[0, 2], R[2, 2]), np.arctan2(R[1, 0], R[1, 1])) for R in Rs])
    out = [e[0]]
    for x, y, z in e[1:]:                                                 # (either way of saying it, whichever is closer)
        c = [np.array([p + 2 * np.pi * np.round((w - p) / (2 * np.pi)) for p, w in zip(q, out[-1])]) for q in ((x, y, z), (np.pi - x, y + np.pi, z + np.pi))]
        out.append(min(c, key=lambda q: np.abs(q - out[-1]).sum()))
    return np.degrees(out)


# --- the camera -------------------------------------------------------------------------------------------------------------------------------------
FOV = {35: 32.3, 38: 29.8, 24: 45.7, 42: 27.1}
shake = lambda t, k: A(np.sin(t * 5.1) + .6 * np.sin(t * 8.7 + 1), np.sin(t * 6.3 + 2) + .6 * np.sin(t * 9.9), 0) * k


def shot(t):
    """(where it is, what it looks at, field of view)"""
    if t < FOLLOW:
        n, d = near(t), sm(t, OVER - .30, FOLLOW - .05)                    # over his back while he has it there, then down to see it go
        c = A(mix(mix(-.6, -1.75, n), -1.35, d), SKY + mix(mix(.30, 1.75, n), .20, d), mix(mix(-2.75, -2.10, n), -2.75, d)) + shake(t, .012)
        at = A(0, SKY + mix(.10, 0, high(t)), mix(1.5, -.05, n))
        return c, at + (bomb(t)[0] - at) * sm(t, DROP, FOLLOW) if t >= DROP else at, FOV[35]
    if t < PAST:                                                          # beside it, all the way down
        b = bomb(t)[0]
        return b + A(-1.15, .55 - .35 * e01(t, FOLLOW, PAST), -1.75) + shake(t, .020), b + A(.12, .05, 0), FOV[35]
    if t < NEAR:                                                          # and past it, faster than it can fall
        u = e01(t, PAST, NEAR)
        c = bomb(t)[0] + A(-1.15, .20 - 9 * u * u, -1.75 + .2 * u)
        return c, c + A(.45, -.35 - 1.1 * u, 1.0), mix(FOV[35], FOV[24], u)
    if t < SPACE:
        k = 1 - (1 - e01(t, NEAR, NEAR + .75)) ** 3
        c = mix(mix(A(0, 6.5, -5.2), A(0, 1.62, -3.7), k), A(0, 1.45, -3.35), sm(t, STAGE + .4, STAGE + 3.0))
        v = sm(t, STAGE + 2.95, STAGE + 3.75)
        c = mix(mix(c, A(0, 3.35, -2.05), v), A(0, 3.75, -1.85), sm(t, STAGE + 3.7, SPACE))
        return c + shake(t, .004), A(0, mix(mix(0, .44, k), .55, v), mix(0, .12, v)), FOV[38]
    s = t - SPACE
    return A(-.6, SPACE_Y + 1.3, -26 + .35 * s), A(-.6, SPACE_Y + 1.25, 0), FOV[42]


def filmed():
    out = []
    for a, b in ((0, FOLLOW), (FOLLOW, PAST), (PAST, NEAR), (NEAR, SPACE), (SPACE, END)):       # (a cut between each and the next)
        for t in span(a, b - .002, max(2, int((b - a) * 15))):
            c, at, fov = shot(t)
            out.append(key(t, x=c[0], y=c[1], z=c[2], tx=at[0], ty=at[1], tz=at[2], fov=fov, ease='linear'))
    return out


# --- the set ----------------------------------------------------------------------------------------------------------------------------------------
pieces = []
put = lambda what, on, keys, size=(1, 1, 1), **k: pieces.append(dict(**(dict(model='maverick_' + what) if isinstance(what, str) else what), size=list(size), on=[round(on[0], 3), round(on[1], 3)], keys=keys, **k))
put(dict(image='canopy_sky', uv=[0, .42, 1, 1]), (0, SPACE), [key(0, x=0, y=0, z=90)], (230, 130, 1), cam=0)
for i in range(-2, 3):                                                    # the floor of cloud, going by under him
    put('sky', (0, FOLLOW), [key(0, y=SKY - 1.05, z=18 * i - 6.5, ease='linear'), key(FOLLOW, z=18 * i - 6.5 + 3.4 * FOLLOW, ease='linear')], plain=True)
for i in range(-3, 1):                                                    # the clouds it falls past
    rel = lambda t: 6.5 * (t - FOLLOW) + 40 * max(0, t - PAST)
    keys = [key(t, y=bomb(t)[0][1] - 8 + 21 * i + rel(t), z=.4, sx=1 - .5 * e01(t, PAST, NEAR), sz=1 - .4 * e01(t, PAST, NEAR), ease='linear') for t in [*span(FOLLOW, PAST, 7), *span(PAST + .05, NEAR, 6)]]
    put('tower', (FOLLOW, NEAR), keys, plain=True)


def blow(on, start, step, every, along):
    """Wind going past from on[0] to on[1]: `step` a cycle, its middle at start(t)."""
    keys, t = [], on[0]
    while t < on[1]:
        for q, d in ((t, 0), (min(on[1], t + every) - .001, step * min(1, (on[1] - t) / every))):
            c = start(q)
            keys.append(key(q, x=c[0], y=c[1] + (d - 9 if along == 'y' else 0), z=c[2] + (d - 9 if along == 'z' else 0), pitch=90 if along == 'z' else 0, ease='linear'))
        t += every
    put('wind', on, keys)


blow((0, FOLLOW), lambda t: A(0, SKY + .1, 0), 6, .85, 'z')
blow((FOLLOW, PAST), lambda t: bomb(t)[0], 6, .55, 'y')
blow((PAST, NEAR), lambda t: shot(t)[0] + A(.4, 0, 1.2), 6, .11, 'y')
blow((NEAR, NEAR + .45), lambda t: shot(t)[1], 6, .15, 'y')

T = [*span(DROP, DROP + .8, 25), *span(DROP + .87, NEAR, 24)]
E = euler([bomb(t)[1] for t in T])
put('warhead', (DROP, NEAR), [key(t, x=bomb(t)[0][0], y=bomb(t)[0][1], z=bomb(t)[0][2], pitch=e[0], yaw=e[1], roll=e[2], ease='linear') for t, e in zip(T, E)], [HELD_SIZE * FIT] * 3)

put('deck', (NEAR, SPACE), [key(0)])
grow = lambda t: .13 + 2.6 * e01(t, STAGE + .95, SPACE) ** 2.2
put(dict(shadow='#04050c'), (STAGE + .95, SPACE), [key(t, y=.012, z=-.05, sx=grow(t), sz=grow(t), a=.50 + .38 * e01(t, STAGE + .95, SPACE) ** .7, ease='linear') for t in span(STAGE + .95, SPACE, 24)])

space = lambda what, keys, size: put(what, (SPACE, END + 1), keys, size)
space('earth', [key(SPACE, y=SPACE_Y, yaw=108, pitch=18, roll=-9, ease='linear'), key(END, yaw=105.5, ease='linear')], (5, 5, 5))
space('halo', [key(SPACE, y=SPACE_Y, z=1.2)], (5, 5, 5))
space('stars', [key(SPACE, y=SPACE_Y, z=60)], (40, 24, 1))

# --- who does what ----------------------------------------------------------------------------------------------------------------------------------
clips = [dict(t=IN, actor=M, clip='Maverick_WarheadSoar', once=True), dict(t=round(STAGE - .15, 3), actor=V, state='idle', loop=True)]
path = [dict(actor=M, **key(t, x=him(t)[0], y=him(t)[1], z=him(t)[2], yaw=90, sx=TALL, sy=TALL, ease='linear')) for t in span(0, FOLLOW, 60)] + [dict(actor=M, **key(FOLLOW + .02, x=0, y=300, z=0, yaw=90, ease='linear'))]
look = [(0, 0), (.25, 0), (.50, 52), (1.05, 52), (1.40, -52), (1.95, -52), (2.30, 52), (2.65, 52), (2.95, 0)]
path += [dict(actor=V, **key(STAGE + t, lookYaw=v)) for t, v in look]
path += [dict(actor=V, **key(STAGE + t, lookPitch=v)) for t, v in ((0, 0), (3.05, 0), (3.30, 64), (3.42, 58))]
path += [dict(actor=V, **key(STAGE + t, shock=v)) for t, v in ((0, 0), (3.22, 0), (3.42, 1))]
path += [dict(actor=V, **key(STAGE + t, y=y, sx=2 - sy, sy=sy, yaw=90)) for t, y, sy in ((-.2, 0, 1), (3.12, 0, 1), (3.20, 0, .90), (3.27, .04, 1.06), (3.39, .13, 1.04), (3.54, 0, .98), (3.60, 0, .92), (3.72, 0, 1))]

events = [
    sfx(0, 'maverick/skywind', .8), sfx(IN - .1, 'maverick/bigflap', .7), sfx(IN + 1.05, 'maverick/flap_1', .5), sfx(IN + 2.0, 'maverick/flap_2', .5), sfx(IN + 2.95, 'maverick/flap_1', .5),
    sfx(DROP - .52, 'maverick/swoop', .7), sfx(DROP, 'maverick/release', 1.0), dict(t=round(DROP, 3), actor=M, shake=.6, dur=.25), sfx(FOLLOW, 'maverick/falling', .9), sfx(PAST - .05, 'maverick/flyby', .9),
    sfx(STAGE + .95, 'maverick/incoming', 1.0), sfx(STAGE + 3.24, 'maverick/notice', .8),
    sfx(SPACE + .45, 'maverick/nuke', 1.0), dict(t=round(SPACE + .45, 3), actor=V, fx='mushroom', at=[round(v, 3) for v in A(-.60, .742, -.30) / np.linalg.norm([-.60, .742, -.30]) * 4.92 + A(0, SPACE_Y, 0)], size=1, dur=round(END - SPACE + .3, 3)),
    dict(t=round(SPACE + .45, 3), actor=V, shake=.5, dur=1.6)]

scene = dict(title='Warhead', end=round(END, 3), bg='#03030a', white=[[round(PAST + .47, 3), .55]], silent=[0, round(END, 3)], actors=[dict(char='victim')], status=dict(sounds='placeholder: made in sounds.py'),
             clips=clips, path=sorted(path, key=lambda c: c['t']), camera=filmed(), events=sorted(events, key=lambda c: c['t']), set=pieces,
             props=[dict(id='maverick_warhead_held', actor=M, phases=[dict(t=0, bone=HELD_BY), dict(t=round(DROP, 3), bone=HELD_BY, hide=True)])])

if __name__ == '__main__':
    raw = open(DATA, encoding='utf8', newline='').read()
    d = json.loads(raw)
    d['scenes']['maverick_warhead'] = scene
    nl = '\r\n' if '\r\n' in raw else '\n'
    out = json.dumps(d, indent=1 if '\n "' in raw else None, ensure_ascii=False)
    open(DATA, 'w', encoding='utf8', newline='').write(out.replace('\n', nl) + (nl if raw.endswith('\n') else ''))
    print(len(pieces), 'pieces,', len(scene['camera']), 'camera keys,', round(END, 2), 's =', round(END * 60), 'frames; dropped at', B0.round(3))
