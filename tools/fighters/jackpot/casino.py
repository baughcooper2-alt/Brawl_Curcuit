"""Jackpot's ultimate, "JACKPOT!": the back room of his casino, 8 s (data/breakers.json "scenes", played by Runtime/View/BreakerScene.cs), and
the room's furniture (models/props/jackpot_*):  python casino.py

They fall onto a roulette wheel as big as a house and it starts to turn. He sits down at a slot machine to match and pulls the lever: three
golden sevens. The lights go off, his eyes light up, everything in the room that can be bet with comes up off the floor round him; he snaps
his fingers, and all of it lands on them. Then it rains money.
Times in seconds, lengths in Jackpot's heights: +x to the right (yaw 0 faces it, 90 the camera), the camera looks from -z."""
import json
import os
import sys

import numpy as np

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '../kit'))
from propkit import O, box, flat, tube, write  # noqa: E402

DATA = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../BrawlCircuit/Assets/StreamingAssets/data/breakers.json')
J, V = 0, 1
HITS = [f / 60 for f in (84, 176, 300, 372, 384, 398)]                      # (moves.py, breaker.sceneHits)
CLAMP, DICE, ALARM, C1, C2, BOOM = HITS
END = 8.0
WX, WY, WZ = 4.6, 1.62, 0.55                                                # the wheel's middle
REELS, RY = (-0.95, 0.0, 0.95), 1.98                                        # the machine's windows
MZ = 1.45                                                                   # its front
STOP = (4.20, 4.48, 4.78)
PULL, SNAP = 3.30, 5.95

# --- the furniture (front toward -z; the game mirrors x, so a seven is drawn back to front) -------------------------------------------------
GOLD, RED, BLACK, CREAM, WINE, GREEN = 'f0b434', 'b8182f', '1d1722', 'fff4d8', '6a1226', '14623a'


def join(m):
    return np.concatenate([a for a, _ in m]), np.concatenate([b for _, b in m])


def ring(r0, r1, z0, z1, a0=0.0, a1=2 * np.pi, n=48):
    """A flat ring standing up, its front at z0."""
    A, T = np.linspace(a0, a1, n + 1), []
    q = lambda r, a, z: (r * np.cos(a), r * np.sin(a), z)
    for a, b in zip(A, A[1:]):
        for p in ((q(r0, a, z0), q(r0, b, z0), q(r1, b, z0), q(r1, a, z0)), (q(r1, a, z0), q(r1, b, z0), q(r1, b, z1), q(r1, a, z1)), (q(r0, b, z0), q(r0, a, z0), q(r0, a, z1), q(r0, b, z1))):
            T += [[p[0], p[1], p[2]], [p[0], p[2], p[3]]]
    return flat(T)


def models():
    n = 26
    pocket = {RED: [], BLACK: [], GREEN: []}
    for i in range(n):
        a = 2 * np.pi * i / n
        pocket[GREEN if i == 0 else RED if i % 2 else BLACK].append(ring(0.98, 1.28, -0.02, 0.10, a, a + 2 * np.pi / n, 3))
    bulbs = join([tube([(-0.075, 0.0), (-0.065, 0.028), (-0.03, 0.036)], 2, (1.36 * np.cos(a), 1.36 * np.sin(a), 0), 8) for a in np.linspace(0, 2 * np.pi, 27)[:-1]])
    write('jackpot_bigwheel', [('rim', GOLD, join([ring(1.28, 1.44, -0.04, 0.16), ring(0.93, 0.98, -0.045, 0.1), ring(0.30, 0.36, -0.045, 0.05)]), O)] + [('p' + c, c, join(m), O) for c, m in pocket.items()]
          + [('bed', WINE, ring(0.36, 0.93, -0.01, 0.1), O), ('hub', GOLD, tube([(-0.10, 0.05), (-0.06, 0.16), (0.1, 0.30)], 2, O, 20), O),
             ('spokes', GOLD, join([ring(0.33, 0.95, -0.03, 0.0, a - 0.035, a + 0.035, 2) for a in np.linspace(0, 2 * np.pi, 9)[:-1]]), O), ('glow_bulbs', 'ffe9a0', bulbs, O)])
    A = np.linspace(np.pi, 2 * np.pi, 15)
    T = []
    for a, b in zip(A, A[1:]):
        P = lambda t, r, y: (0.44 * r * np.cos(t), y, 0.36 * r * np.sin(t))
        T += [[P(a, 1, -0.035), P(b, 1, -0.035), P(b, 1, 0.035)], [P(a, 1, -0.035), P(b, 1, 0.035), P(a, 1, 0.035)]]
        T += [[P(a, 1, 0.035), P(b, 1, 0.035), P(b, 0.93, 0.035)], [P(a, 1, 0.035), P(b, 0.93, 0.035), P(a, 0.93, 0.035)], [P(b, 1, -0.035), P(a, 1, -0.035), P(a, 0.93, -0.035)], [P(b, 1, -0.035), P(a, 0.93, -0.035), P(b, 0.93, -0.035)]]
    write('jackpot_strap', [('strap', GOLD, flat([t[::-1] for t in T]), O)])

    win = [box((x, RY, 0.0), (0.82, 1.06, 0.05)) for x in REELS]
    frame = [box((x, RY + s * 0.57, -0.03), (0.94, 0.08, 0.10)) for x in REELS for s in (1, -1)] + [box((x, RY, -0.03), (0.08, 1.2, 0.10)) for x in (-1.42, -0.475, 0.475, 1.42)]
    top = [ring(0.0001, 1.62, 0.05, 0.55, 0.16, np.pi - 0.16, 24)]
    top = [(p + (0, 2.55, 0), q) for p, q in top]
    arch = [(p + (0, 2.55, 0), q) for p, q in [ring(1.56, 1.72, -0.02, 0.58, 0.13, np.pi - 0.13, 24)]]
    lamps = [tube([(-0.10, 0.0), (-0.09, 0.045), (-0.04, 0.055)], 2, (1.64 * np.cos(a), 2.55 + 1.64 * np.sin(a), 0), 8) for a in np.linspace(0.2, np.pi - 0.2, 13)]
    lamps += [tube([(-0.10, 0.0), (-0.09, 0.04), (-0.04, 0.05)], 2, (s * 1.62, y, 0.05), 8) for s in (1, -1) for y in np.linspace(0.35, 2.6, 8)]
    write('jackpot_bigslot', [('body', RED, join([box((0, 1.42, 0.45), (3.3, 2.84, 0.8))] + top), O), ('trim', GOLD, join(frame + arch + [box((0, 1.18, -0.02), (3.36, 0.10, 0.2)), box((0, 0.10, 0.1), (3.5, 0.2, 1.0)), box((0, 2.72, 0.02), (3.36, 0.09, 0.2)), box((0, 0.62, -0.08), (1.7, 0.07, 0.3)), box((-1.66, 1.42, 0.05), (0.10, 2.7, 0.16)), box((1.66, 1.42, 0.05), (0.10, 2.7, 0.16))]), O),
                              ('windows', CREAM, join(win), O), ('tray', BLACK, box((0, 0.78, 0.02), (1.6, 0.30, 0.1)), O), ('panel', WINE, join([box((x, 0.70, 0.04), (0.6, 0.70, 0.06)) for x in (-1.25, 1.25)]), O), ('glow_lamps', 'ffe08a', join(lamps), O)])
    from props import ears
    seven = [(-0.30, 0.42), (0.30, 0.42), (0.30, 0.26), (0.02, -0.42), (-0.19, -0.42), (0.07, 0.20), (-0.17, 0.20), (-0.17, 0.12), (-0.30, 0.12)]
    flip = [(-x, y) for x, y in seven]
    big = [(-x * 1.13 - 0.004, y * 1.10) for x, y in seven]
    write('jackpot_seven', [('back', RED, ears(big, 0.012), O), ('seven', 'ffc62e', ears(flip, 0.040), O)])
    write('jackpot_alarm', [('glow_red', 'ff3030', tube([(0, 0.20), (0.16, 0.19), (0.28, 0.12), (0.32, 0.0)], 1, O, 16), O)])
    wall = [box((0, 2.4, 0.3), (4.0, 4.8, 0.2))]
    drape = [tube([(0.12, 0.17), (4.6, 0.14)], 1, (x, 0, 0.12), 8) for x in np.linspace(-1.55, 1.55, 11)]
    write('jackpot_wall', [('wall', '2a0d1a', join(wall), O), ('drape', '7a1430', join(drape), O), ('post', GOLD, join([tube([(0, 0.20), (0.12, 0.20), (0.16, 0.12), (4.3, 0.12), (4.4, 0.2), (4.7, 0.2)], 1, (2.0, 0, 0.0), 12), box((0, 4.35, 0.0), (4.0, 0.22, 0.4)), box((0, 0.07, 0.0), (4.0, 0.14, 0.4))]), O),
                           ('glow_strip', 'ffdf90', join([tube([(-0.05, 0.0), (0, 0.05), (0.05, 0.0)], 1, (x, 4.20, -0.2), 6) for x in np.linspace(-1.8, 1.8, 10)]), O)])


# --- the scene -------------------------------------------------------------------------------------------------------------------------------
clip = lambda t, a, c, **k: dict(t=round(t, 4), actor=a, clip='Jackpot_' + c, **k)
state = lambda t, a, s, **k: dict(t=round(t, 4), actor=a, state=s, **k)
at = lambda t, a, **k: dict(t=round(t, 4), actor=a, **k)
sfx = lambda t, s, vol=0.9, **k: dict(t=round(t, 4), actor=J, sfx=s, vol=vol, **k)
fx = lambda t, a, kind, p, **k: dict(t=round(t, 4), actor=a, fx=kind, at=list(p), **k)
key = lambda t, **k: dict(t=round(t, 4), **{q: round(float(v), 3) if not isinstance(v, str) else v for q, v in k.items()})
pieces = []


def put(model=None, on=None, size=(1, 1, 1), keys=(), **k):
    pieces.append({q: v for q, v in dict(model=model and 'jackpot_' + model, on=on and [round(o, 3) for o in on], size=list(size), keys=list(keys), **k).items() if v is not None})


still = lambda **k: [key(0, **k)]


def turned(t):
    """How far round the wheel is (degrees, clockwise)."""
    return 0 if t < CLAMP + 0.1 else 210 * (t - CLAMP - 0.1) + 60 * max(0, t - DICE)


def scene():
    clips = [clip(0, J, 'Idle', loop=True), clip(2.62, J, 'DownSpecial_SlotMachine', fade=0, speed=0.85), clip(ALARM, J, 'DownSpecial_Jackpot', fade=3), clip(ALARM + 0.36, J, 'Casino_Snap', fade=5, speed=0.75), clip(BOOM + 0.05, J, 'EmoteUp_HatBow', fade=0, speed=1.25),
             state(0, V, 'tumble'), state(CLAMP - 0.08, V, 'hitHeavy', once=True, fade=2), state(CLAMP + 0.45, V, 'dizzy', fade=8, speed=1.8), state(DICE, V, 'hitHeavy', once=True, fade=2), state(DICE + 0.4, V, 'dizzy', fade=8, speed=2), state(C1, V, 'hitHeavy', once=True, fade=1)]
    path = [at(0, J, x=0, y=0, z=0, yaw=20), at(ALARM + 0.36, J, yaw=20), at(ALARM + 0.55, J, yaw=38), at(BOOM, J, yaw=38), at(BOOM + 0.05, J, x=0, yaw=62, ease='linear')]
    path += [at(0, V, x=WX - 0.2, y=4.9, z=WZ - 0.30, yaw=90, bank=0), at(CLAMP - 0.10, V, x=WX, y=WY - 0.48, z=WZ - 0.24, ease='in')]
    t = CLAMP + 0.1
    while t <= BOOM + 0.001:
        a = np.radians(turned(t))
        path.append(at(t, V, x=round(WX - 0.48 * np.sin(a), 3), y=round(WY - 0.48 * np.cos(a), 3), bank=round(turned(t), 1), ease='linear'))
        t += 0.06
    path.append(at(BOOM + 0.05, V, x=WX, y=-20, ease='linear'))

    # the room
    for i in range(-2, 4):
        put('wall', keys=still(x=4 * i, y=0, z=2.75))
    pieces.append(dict(box='#4a1022', size=[26, 0.1, 9], keys=[key(0, x=3, y=-0.05, z=0)]))
    for i in range(7):
        pieces.append(dict(box='#c8902a', size=[26, 0.012, 0.05], keys=[key(0, x=3, y=0.004, z=-3 + 0.9 * i)]))
    put('bigwheel', keys=[key(0, x=WX, y=WY, z=WZ, roll=0, ease='linear'), key(CLAMP + 0.1, roll=0, ease='linear'), key(DICE, roll=-turned(DICE), ease='linear'), key(BOOM, roll=-turned(BOOM), ease='linear'), key(BOOM + 0.4, roll=-turned(BOOM) - 200, ease='linear')])
    for r in (0.13, -0.17):                                                                                     # the straps over them
        ks = [key(CLAMP - 0.06, x=WX, y=WY + r, z=WZ - 0.9, roll=0), key(CLAMP, z=WZ - 0.02, ease='in')]
        t = CLAMP + 0.1
        while t <= BOOM + 0.001:
            a = np.radians(turned(t))
            ks.append(key(t, x=WX + r * np.sin(a), y=WY + r * np.cos(a), z=WZ - 0.02, roll=-turned(t), ease='linear'))
            t += 0.06
        put('strap', [CLAMP - 0.06, BOOM], keys=ks)
    pieces.append(dict(box='#3a2018', size=[0.24, WY, 0.24], keys=[key(0, x=WX, y=WY / 2, z=WZ + 0.35)]))
    pieces.append(dict(box='#f0b434', size=[1.4, 0.12, 0.9], keys=[key(0, x=WX, y=0.06, z=WZ + 0.3)]))
    put('bigslot', keys=still(x=0, y=0, z=MZ))
    put('chip', keys=still(x=-2.6, y=0.15, z=1.5), size=(1.6, 1.6, 1.6))
    for i in range(6):                                                                                          # stacks of chips about the place
        for h in range(3 + i % 3):
            put('chip', keys=still(x=(-2.7, 2.35, 7.0, 7.5, 2.75, -3.2)[i], y=0.04 + 0.075 * h, z=(0.7, 1.5, 0.9, 1.3, 1.1, 1.2)[i], yaw=37 * h + 20 * i), size=(0.5, 0.5, 0.5))
    # two dice, as big as they are
    for i, s in enumerate((-1, 1)):
        put('die', [2.05, DICE + 0.7], size=(0.42, 0.42, 0.42), keys=[key(2.05, x=WX + 2.6 * s, y=0.5, z=-2.9, roll=0, yaw=0, ease='linear'), key(DICE - 0.02 + 0.03 * i, x=WX + 0.22 * s, y=WY + 0.1 * s, z=WZ - 0.62, roll=520 * s, yaw=400, ease='linear'), key(DICE + 0.7, x=WX + 1.9 * s, y=0.2, z=-1.6, roll=900 * s, yaw=640, ease='out')])
    # the reels
    faces = ('chip', 'heart', 'die', 'spade', 'coin', 'club')
    rng = np.random.default_rng(3)
    for r, x in enumerate(REELS):
        lay = lambda f: dict(pitch=-90) if f in ('chip', 'coin') else dict(pitch=0)
        f0 = faces[r * 2]
        put(f0, [0, PULL], size=(0.55, 0.55, 0.55) if f0 != 'die' else (0.42, 0.42, 0.42), keys=still(x=x, y=RY, z=MZ - 0.10, **lay(f0)))
        t, k = PULL, r
        while t < STOP[r] - 0.02:
            f, d = faces[k % 6], 0.085 + 0.05 * max(0, 1 - (STOP[r] - t) / 0.5)
            put(f, [t, min(t + d, STOP[r])], size=(0.5, 0.5, 0.5) if f != 'die' else (0.38, 0.38, 0.38), keys=[key(t, x=x, y=RY + 0.26, z=MZ - 0.10, ease='linear', **lay(f)), key(t + d, y=RY - 0.26, ease='linear')])
            t += d
            k += 1
        put('seven', [STOP[r], -1], size=(1.08, 1.08, 1.08), keys=[key(STOP[r], x=x, y=RY + 0.30, z=MZ - 0.12, ease='linear'), key(STOP[r] + 0.07, y=RY - 0.07, ease='out'), key(STOP[r] + 0.15, y=RY)])
    for i in range(6):                                                                                          # the alarm: on, off
        put('alarm', [ALARM + 0.40 * i, ALARM + 0.40 * i + 0.24], keys=still(x=0, y=4.28, z=MZ + 0.25))
        for s in (1, -1):
            put('alarm', [ALARM + 0.40 * i + 0.20, ALARM + 0.40 * i + 0.42], size=(0.7, 0.7, 0.7), keys=still(x=1.45 * s, y=3.3, z=MZ + 0.25))
    # everything in the room that can be bet with
    kinds = ('spade', 'coin', 'heart', 'chip', 'die', 'club', 'coin', 'diamond')
    for i in range(44):
        a, f = 2.399963 * i, kinds[i % 8]
        rr, h = 0.95 + 1.25 * ((i * 0.618) % 1), 0.35 + 2.3 * ((i * 0.377) % 1)
        up, go = ALARM + 0.30 + 0.35 * ((i * 0.27) % 1), (C1, C2, BOOM)[i % 3]
        s = dict(coin=0.17, chip=0.20, die=0.17).get(f, 0.32)
        px = lambda t: (rr * np.cos(a + 1.1 * (t - up)), rr * np.sin(a + 1.1 * (t - up)))
        ks = [key(up, x=px(up)[0], y=-0.15, z=0.2 + 0.7 * px(up)[1], yaw=0, roll=30 * (i % 5), pitch=0, ease='out')]
        for q in (0.35, 0.7, 1.0):
            t = up + (go - 0.22 - up) * q
            ks.append(key(t, x=px(t)[0], y=h * (0.9 + 0.1 * q), z=0.2 + 0.7 * px(t)[1], yaw=140 * q, roll=30 * (i % 5) + 40 * q, pitch=60 * q))
        ks.append(key(go + 0.004 * (i % 7), x=WX + 0.30 * np.cos(a * 2), y=WY + 0.45 * np.sin(a * 3), z=WZ - 0.4, yaw=700, roll=400, pitch=300, ease='in'))
        put(f, [up, go + 0.03], size=(s, s, s), keys=ks)
    # and then it rains money
    for i in range(40):
        t0, x, z = BOOM + 0.10 + 1.0 * ((i * 0.618) % 1), -1.9 + 3.8 * ((i * 0.377) % 1), -0.9 + 1.9 * ((i * 0.71) % 1)
        put(kinds[i % 8] if i % 3 == 0 else 'coin', [t0, -1], size=(0.15, 0.15, 0.15) if i % 3 else (0.26, 0.26, 0.26), keys=[key(t0, x=x, y=3.0, z=z, yaw=40 * i, roll=0, pitch=0, ease='linear'), key(t0 + 0.62, x=x + 0.1, y=0.03, yaw=40 * i + 500, roll=0, pitch=720, ease='in'), key(t0 + 0.74, y=0.18, ease='out'), key(t0 + 0.88, y=0.03, ease='in')])

    camera = [key(0, x=WX + 0.6, y=0.75, z=-4.3, tx=WX, ty=2.3, tz=0, fov=46, roll=-3), key(CLAMP, x=WX + 0.4, y=1.2, z=-3.9, tx=WX, ty=WY, tz=0, roll=0, ease='in'), key(2.2, x=WX + 0.1, y=1.35, z=-3.5, tx=WX, ty=WY, fov=46), key(DICE + 0.02, x=WX - 0.1, y=1.4, z=-3.2, tx=WX, ty=WY, fov=44),
              key(DICE + 0.10, x=1.6, y=1.05, z=-4.4, tx=0.05, ty=1.55, tz=0.6, fov=46, roll=0, ease='linear'), key(3.95, x=1.1, y=1.15, z=-3.9, tx=0.02, ty=1.65, tz=0.8, fov=46),
              key(3.96, x=0.25, y=1.55, z=-2.6, tx=0, ty=RY, tz=MZ, fov=46, roll=0, ease='linear'), key(ALARM - 0.01, x=0.05, y=1.70, z=-2.2, tx=0, ty=RY + 0.02, tz=MZ, fov=44),
              key(ALARM, x=0.75, y=0.95, z=-1.9, tx=0.05, ty=0.95, tz=0, fov=42, roll=3, ease='linear'), key(ALARM + 0.62, x=0.70, y=0.95, z=-1.45, tx=0.05, ty=0.90, tz=0, fov=38, roll=3),
              key(ALARM + 0.63, x=2.1, y=0.95, z=-6.3, tx=2.1, ty=1.45, tz=0, fov=48, roll=0, ease='linear'), key(SNAP, x=2.2, y=1.05, z=-5.9, tx=2.2, ty=1.45, fov=48), key(C1, x=2.7, y=1.15, z=-5.6, tx=2.9, ty=1.45, fov=46, ease='in'), key(BOOM, x=3.2, y=1.2, z=-5.2, tx=3.5, ty=1.5, fov=44),
              key(BOOM + 0.05, x=0.8, y=0.75, z=-3.0, tx=0.05, ty=0.85, tz=0, fov=44, roll=-2, ease='linear'), key(END, x=0.3, y=0.95, z=-3.9, tx=0.0, ty=1.25, tz=0.4, fov=46, roll=0)]
    hit = lambda t, d, k: [dict(t=round(t, 4), actor=V, hit=k, dir=d)]
    events = [sfx(0, 'jackpot/riffle', 0.9), sfx(0.25, 'jackpot/ding', 0.6), sfx(CLAMP - 0.04, 'jackpot/clang_1', 0.9), sfx(CLAMP, 'combat/hit_thump_1', 0.9), dict(t=CLAMP, actor=V, shake=1.4, dur=0.25), fx(CLAMP, V, 'stars', (0, 0.6, 0), count=7), sfx(CLAMP + 0.12, 'jackpot/wheelBig', 1.0),
              sfx(DICE, 'jackpot/dieLand_1', 1.0), sfx(DICE, 'combat/hit_whack_1', 0.8), dict(t=DICE, actor=V, shake=1.0, dur=0.2), fx(DICE, V, 'stars', (0, 0.5, -0.3), count=6), sfx(DICE + 0.1, 'jackpot/lever', 0.0),
              sfx(PULL - 0.02, 'jackpot/lever', 1.0), sfx(PULL + 0.05, 'jackpot/reels', 0.9), sfx(PULL + 0.75, 'jackpot/reels', 0.8, pitch=0.9)]
    for i, t in enumerate(STOP):
        events += [sfx(t, 'jackpot/clang_2', 0.55, pitch=1.0 + 0.12 * i), sfx(t, 'jackpot/ding', 0.9, pitch=round(1.0 + 0.19 * i, 2)), dict(t=round(t, 4), actor=J, shake=0.5, dur=0.1), fx(t, J, 'sparkles', (REELS[i], RY, MZ - 0.4))]
    events += [sfx(ALARM, 'jackpot/win', 1.0), sfx(ALARM + 0.03, 'announcer/jackpot', 1.0), fx(ALARM, J, 'goldBurst', (0, 2.2, 0.8), size=1.4), fx(ALARM + 0.12, J, 'confetti', (-1.2, 2.6, 0), count=22), fx(ALARM + 0.12, J, 'confetti', (1.2, 2.6, 0), count=22),
               sfx(ALARM + 0.32, 'jackpot/gather', 0.9), sfx(ALARM + 0.5, 'jackpot/riffle', 0.8, pitch=0.85), sfx(SNAP, 'jackpot/flick', 1.0, pitch=0.8), sfx(SNAP + 0.02, 'jackpot/barrage', 1.0), fx(SNAP, J, 'flash', (0.25, 1.0, -0.2), color='#ffe08a', size=0.6),
               sfx(C1, 'combat/hit_whack_2', 0.9), sfx(C2, 'combat/hit_kraack_1', 0.9), sfx(BOOM, 'jackpot/boom', 1.0), sfx(BOOM, 'combat/hit_boom_1', 1.0), dict(t=C1, actor=V, shake=1.2, dur=0.15), dict(t=C2, actor=V, shake=1.6, dur=0.15), dict(t=BOOM, actor=J, shake=3.0, dur=0.7),
               fx(C1, J, 'goldBurst', (WX, WY, -0.3), size=1.3), fx(C2, J, 'goldBurst', (WX, WY, -0.3), size=1.8), fx(BOOM - 0.02, J, 'explosion', (WX, WY, -0.4), size=2.8), fx(BOOM - 0.02, J, 'flash', (WX, WY, -0.5), color='#ffd45a', size=5),
               sfx(BOOM + 0.3, 'jackpot/coins', 1.0), sfx(BOOM + 0.62, 'jackpot/coins', 0.9, pitch=1.1), sfx(BOOM + 0.45, 'lines/jackpot_taunt_1', 1.0)]
    events += hit(CLAMP, 1, 0.5) + hit(DICE, 1, 0.4) + hit(C1, 1, 0.4) + hit(C2, 1, 0.6)
    return dict(title='Jackpot!', end=END, bg='#12040b', white=[[round(BOOM, 4), 0.34]], silent=[0, END], actors=[dict(char='victim')], status=dict(sounds='placeholder: made in sounds.py'), clips=sorted(clips, key=lambda c: c['t']),
                path=sorted(path, key=lambda c: c['t']), camera=camera, events=sorted(events, key=lambda c: c['t']),
                emitters=[{'from': ALARM + 0.36, 'to': BOOM, 'fx': 'eyeGlow', 'actor': J, 'bone': b, 'at': [0, 0, 0], 'rate': 24, 'size': 0.8, 'color': '#ffd23a'} for b in ('ball.l', 'ball.r')], set=pieces)


if __name__ == '__main__':
    models()
    raw = open(DATA, encoding='utf8', newline='').read()
    d = json.loads(raw)
    d['scenes']['jackpot_casino'] = scene()
    nl = '\r\n' if '\r\n' in raw else '\n'
    out = json.dumps(d, indent=1 if '\n "' in raw else None, ensure_ascii=False)
    open(DATA, 'w', encoding='utf8', newline='').write(out.replace('\n', nl) + (nl if raw.endswith('\n') else ''))
    print(len(pieces), 'pieces')
