"""Finn's ultimate, "Deep Sea Rampage" (the owner's idea, 2026-12-30): its cutscene, 9.4 s (data/breakers.json "scenes", finn_sea, played by
Runtime/View/BreakerScene.cs):  python deep.py

His wave has swept them out and under. They sink past drowned columns, and the light goes. Nothing; then blue spots, far off, and gone; then
right there. He races round them, the water with him, faster and faster, and what lives down here comes to see: jellyfish, swordfish, an octopus,
something with a lamp and a great many teeth. Then it is still. The spots, a long way off. He comes straight through them. And the sea throws
everybody out.
Times in seconds, lengths in Finn's heights: +x is to the right (yaw 0 faces it, 90 the camera), the camera looks from -z."""
import json
import os
from math import cos, pi, sin

DATA = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../BrawlCircuit/Assets/StreamingAssets/data/breakers.json')
F, V = 0, 1
JELLY, SW1, SW2, SW3, OCTO, BITE, CHARGE, UP = HITS = [f / 60 for f in (257, 294, 309, 324, 353, 399, 463, 507)]    # (moves.py, breaker.sceneHits)
END = 9.4
DARK, SPOTS, NEAR, RING, STILL = 2.15, 2.35, 3.00, 3.42, 7.00             # the light gone; his spots, far; near; he starts round; it stops
VY = 3.2                                                                    # how high they hang
TOP = 13.0                                                                  # the surface

clip = lambda t, a, c, **k: dict(t=round(t, 4), actor=a, clip='Finn_' + c, **k)
state = lambda t, a, s, **k: dict(t=round(t, 4), actor=a, state=s, **k)
key = lambda t, **k: dict(t=round(t, 4), **{q: round(v, 3) if isinstance(v, float) else v for q, v in k.items()})
at = lambda t, a, **k: dict(key(t, **k), actor=a)
sfx = lambda t, s, vol=0.9, **k: dict(t=round(t, 4), actor=F, sfx='finn/' + s, vol=vol, **k)
fx = lambda t, a, kind, p=(0, 0, 0), **k: dict(t=round(t, 4), actor=a, fx=kind, at=list(p), **k)
shake = lambda t, s, d=0.25: dict(t=round(t, 4), actor=V, shake=s, dur=d)
hit = lambda t, k, d: dict(t=round(t, 4), actor=V, hit=k, dir=d, at=[0, 0.45, -0.25])
OUT = -1.45                                                                 # (his spots put out)

clips = [clip(0, F, 'SwimFast', loop=True), clip(NEAR - 0.05, F, 'SwimLaugh', loop=True, fade=3), clip(RING, F, 'SwimFast', loop=True, fade=6), clip(STILL, F, 'SwimLaugh', loop=True, fade=4, speed=0.7),
         clip(CHARGE - 0.30, F, 'SwimTwirl', fade=4), clip(CHARGE + 0.4, F, 'SwimFast', loop=True, fade=6),
         state(0, V, 'tumble'), state(1.5, V, 'hitAir', fade=12)]
for t, back in ((JELLY, 0.42), (SW1, 0), (SW2, 0), (SW3, 0.4), (OCTO, 0), (BITE, 0.45)):
    clips.append(state(t, V, 'hitAir', fade=1))
    if back:
        clips.append(state(t + back, V, 'tumble', fade=8))
clips += [state(CHARGE, V, 'launch', fade=1), state(CHARGE + 0.5, V, 'tumble', fade=8), state(UP, V, 'launch', fade=1)]

# --- them ---------------------------------------------------------------------------------------------------------------------------------
path = [at(0, V, x=-0.6, y=10.2, z=0, yaw=160, tilt=-40, sx=1.0, sy=1.0, zap=0), at(1.25, V, x=0.0, y=6.4, tilt=120, ease='out'), at(DARK, V, y=VY + 0.5, tilt=175), at(DARK + 0.12, V, x=0), at(DARK + 0.125, V, x=0.9, z=2.2), at(NEAR - 0.005, V, x=0.9, z=2.2), at(NEAR, V, x=0.0, z=0.0), at(RING, V, y=VY, tilt=190),
        at(JELLY - 0.02, V, x=0.0, y=VY, tilt=215), at(JELLY, V, zap=1, ease='linear'), at(JELLY + 0.38, V, zap=1), at(JELLY + 0.40, V, zap=0, y=VY + 0.1, tilt=250),
        at(SW1, V, x=0, tilt=270), at(SW1 + 0.10, V, x=0.55, y=VY + 0.15, tilt=330, ease='out'), at(SW2, V, x=0.35, tilt=350), at(SW2 + 0.10, V, x=-0.45, y=VY, tilt=270, ease='out'), at(SW3, V, x=-0.3, tilt=260, z=0), at(SW3 + 0.12, V, x=0.1, y=VY + 0.45, z=-0.4, tilt=380, ease='out'),
        at(OCTO, V, x=0.0, y=VY, z=0, tilt=360), at(OCTO + 0.45, V, x=0.15, y=VY - 0.1, tilt=372), at(OCTO + 0.60, V, x=0.4, y=VY + 0.1, tilt=470, ease='out'),
        at(BITE, V, x=0.2, y=VY, tilt=540), at(BITE + 0.16, V, x=-0.4, y=VY, tilt=560), at(BITE + 0.40, V, x=0.0, y=VY + 0.1, tilt=700, ease='out'), at(CHARGE - 0.03, V, x=0, y=VY, z=0, tilt=735),
        at(CHARGE + 0.14, V, x=2.4, y=VY + 0.5, tilt=1000, ease='out'), at(UP - 0.03, V, x=3.0, y=VY + 0.2, tilt=1130), at(UP + 0.16, V, y=VY + 0.7, z=-2.7), at(UP + 0.55, V, x=3.3, y=8.8, z=-2.7, tilt=1900, ease='in'), at(END, V, x=3.3, y=TOP + 2, tilt=2600, ease='linear')]
for t, k in ((SW1, .5), (SW2, .5), (SW3, .6), (OCTO, .9), (BITE, .9), (CHARGE, 1.1), (UP, .7)):
    path += [at(t - 0.02, V, sx=1.0, sy=1.0), at(t, V, sx=1 + .30 * k, sy=1 - .34 * k, ease='linear'), at(t + 0.09, V, sx=1 - .16 * k, sy=1 + .22 * k, ease='out'), at(t + 0.19, V, sx=1.0, sy=1.0)]

# --- him ----------------------------------------------------------------------------------------------------------------------------------
path += [at(0, F, x=-30, y=3, z=20, yaw=0, tilt=0, lamp=OUT), at(SPOTS - 0.01, F, x=-30, y=3, z=20), at(SPOTS, F, x=-1.2, y=VY - 0.5, z=-0.2, yaw=6, tilt=0, bank=0, lamp=OUT), at(SPOTS + 0.12, F, lamp=3.4, ease='linear'), at(SPOTS + 0.48, F, lamp=3.4), at(SPOTS + 0.62, F, x=1.3, y=VY - 0.3, z=0.6, yaw=-24, lamp=OUT, ease='linear'),
         at(NEAR - 0.005, F, x=1.5, y=VY - 0.3, z=0.6), at(NEAR, F, x=-1.0, y=VY - 0.30, z=-1.8, yaw=22, tilt=0, bank=-14, lamp=OUT), at(NEAR + 0.05, F, lamp=3.0, ease='linear'), at(RING - 0.14, F, x=-0.80, y=VY - 0.24, z=-1.8, yaw=48, bank=0, lamp=2.4), at(RING, F, x=-2.0, y=VY - 0.2, z=0.0, yaw=90, lamp=0.9, ease='in')]
N, TURNS = 132, 7.5
turned = 90
for i in range(1, N + 1):
    u = i / N
    a = 2 * pi * TURNS * (0.42 * u + 0.58 * u * u)
    t = RING + (STILL - 0.10 - RING) * u
    r = 2.05 + 0.25 * sin(u * 9)
    turned = 90 - a * 180 / pi
    path.append(at(t, F, x=-r * cos(a), y=VY - 0.3 + 0.75 * sin(a * 0.37), z=r * sin(a), yaw=round(turned, 1), bank=22, lamp=2.0 + 0.8 * u, ease='linear'))
face = round(turned / 360) * 360
path += [at(STILL, F, x=-9.5, y=VY + 0.1, z=0.2, yaw=face + 14, tilt=0, bank=-16, lamp=OUT, ease='linear'), at(STILL + 0.08, F, lamp=OUT), at(STILL + 0.22, F, lamp=3.4, ease='linear'), at(CHARGE - 0.32, F, x=-9.9, y=VY + 0.1, yaw=face + 4, bank=0, lamp=2.6), at(CHARGE - 0.22, F, x=-10.3, yaw=face, tilt=0),
         at(CHARGE, F, x=-0.7, y=VY - 0.1, z=0, bank=0, lamp=2.2, ease='in'), at(CHARGE + 0.16, F, x=8.5, y=VY, bank=360, lamp=2.0, ease='linear'), at(CHARGE + 0.45, F, x=16, y=VY + 0.6, bank=360, ease='linear'),
         at(UP - 0.02, F, x=3.4, y=-6.0, z=-0.5, yaw=face, tilt=-90, lamp=1.0), at(UP + 0.10, F, x=2.4, y=0.0, z=-3.0, ease='linear'), at(UP + 0.55, F, x=2.0, y=6.6, z=-3.0, ease='in'), at(END, F, x=2.4, y=TOP + 1, lamp=0.8, ease='linear')]

# --- the place, and what lives in it ----------------------------------------------------------------------------------------------------------
pieces = []
def put(model, keys, on=None, size=(1, 1, 1), **kw):
    pieces.append({q: v for q, v in dict(model='finn_' + model if model else None, on=on, size=list(size), keys=keys, **kw).items() if v is not None})


still = lambda **k: [dict(t=0, **k)]
SEEN = ([0, DARK + 0.05], [UP - 0.42, END])                                # (between them there is only the dark)
for seen in SEEN:
    for i in range(-3, 4):
        put('seabed', still(x=6 * i, y=0.0, z=2.0), seen, (1, 1, 1.6))
    put('ruins', still(x=0.4, y=-0.1, z=1.6), seen)
    put('ruins', still(x=2.0, y=-0.6, z=8.5, yaw=172), seen, (1.5, 1.6, 1.2))
for q, (x, z, s, y) in enumerate(((-7.8, 1.6, 2.0, 0), (-4.9, 4.8, 2.6, 40), (-1.4, 3.2, 1.6, 100), (2.4, 5.4, 2.8, 170), (5.4, 2.0, 1.8, 220), (8.2, 4.8, 2.6, 30))):
    put('kelp', [key(0.45 * k, x=x, y=0.1, z=z, yaw=y, roll=4.5 * sin(1.1 * k + q), pitch=2.5 * cos(0.9 * k + q)) for k in range(0, 22)], SEEN[0], (s, s, s))
    put('kelp', [key(0.45 * k, x=x, y=0.1, z=z, yaw=y, roll=4.5 * sin(1.1 * k + q), pitch=2.5 * cos(0.9 * k + q)) for k in range(17, 22)], SEEN[1], (s, s, s))
for i in range(6):                                                          # the last of the daylight, going
    put('rays', [key(k * 0.55, x=-7.0 + 2.9 * i + 0.25 * sin(k * 1.7 + i), y=12.6, z=5.0 - 0.9 * (i % 2), yaw=6 * sin(k + i), sy=1.0 if k < 2 else 1.0 - 0.3 * (k - 1), sx=1.0 if k < 2 else max(0.05, 1.0 - 0.45 * (k - 1))) for k in range(5)], [0, 1.95], (1.2, 2.4, 1.2))
put(None, still(x=0, y=TOP, z=4), [0, 1.26], (60, 1, 40), water='top')
put(None, still(x=0, y=TOP, z=4), [UP, END], (60, 1, 40), water='top')

# the currents: one set, then another, then all of it turning
spin = lambda t0, t1, w, w1, n=14: [(t0 + (t1 - t0) * i / n, -(w * (i / n) + w1 * (i / n) ** 2)) for i in range(n + 1)]
for model, t0, w, w1, r, h, y in (('currents', RING + 0.15, 900, 2400, 1.75, 1.5, 0.75), ('currents2', JELLY + 0.35, 800, 2300, 2.35, 2.4, 0.3), ('currents', SW3 + 0.1, 900, 1500, 1.35, 3.0, 0.0), ('currents2', OCTO + 0.2, 900, 1000, 2.9, 3.4, -0.2)):
    put(model, [key(t, x=0.0, y=VY - 1.2 + y - 0.4, z=0.0, yaw=round(q), ease='linear', **({'sx': 0.3, 'sy': 0.3, 'sz': 0.3} if i == 0 else {'sx': 1.0, 'sy': 1.0, 'sz': 1.0} if i in (2, 13) else {'sx': 1.5, 'sy': 0.1, 'sz': 1.5} if i == 14 else {})) for i, (t, q) in enumerate(spin(t0, STILL + 0.05, w, w1))], [t0, STILL + 0.05], (r, h, r))
put(None, [key(JELLY + 0.5, x=0, y=VY - 2.6, z=0, yaw=0, sx=0.3, sy=0.2, sz=0.3, ease='linear'), key(OCTO, yaw=-900, sx=0.9, sy=0.9, sz=0.9), key(STILL - 0.05, yaw=-2300, sx=1.15, sy=1.1, sz=1.15), key(STILL + 0.1, yaw=-2500, sx=1.7, sy=0.05, sz=1.7)], [JELLY + 0.5, STILL + 0.1], (3.0, 4.6, 3.0), water='funnel', color='#2f8dff')

# jellyfish: up out of nowhere, all round them; and they are live
for q, (x, z, s, d) in enumerate(((-1.25, -0.35, 1.25, 0.0), (1.30, -0.25, 1.05, 0.08), (0.35, 1.30, 1.45, 0.04), (-2.6, 1.6, 0.9, 0.14), (2.7, 1.2, 0.8, 0.10))):
    ks = []
    for k in range(13):
        t = JELLY - 0.62 + d + 0.115 * k
        ks.append(key(t, x=x * (1.7 - 0.7 * min(1, k / 5)), y=VY - 3.4 + 3.5 * min(1, k / 5) + (0 if k < 9 else 0.8 * (k - 8)), z=z, yaw=20 * q, roll=8 * sin(k + q), sx=1 + 0.16 * (-1) ** k, sy=1 - 0.14 * (-1) ** k, sz=1 + 0.16 * (-1) ** k))
    put('jelly', ks, [JELLY - 0.62 + d, JELLY + 0.80 + d], (s, s, s))
    if q < 3:
        pieces.append(dict(bolt='#ff9cf6', size=[1.3, 1.0, 1], on=[JELLY, JELLY + 0.38], to=[0.0, VY + 0.45, -0.1], keys=still(x=x, y=VY + 0.15, z=z)))

# swordfish: one from each side, and one from behind, straight through
for t, (x0, y0, z0), (x1, y1, z1), yaw in ((SW1, (-9, VY + 0.9, 1.0), (9, VY + 0.2, -0.8), 6), (SW2, (9, VY - 0.4, 1.2), (-9, VY + 1.2, -1.0), 187), (SW3, (-4.5, VY + 3.2, 8.0), (3.2, VY - 1.9, -6.0), 61)):
    nose = 1.3
    d = [(x1 - x0), (y1 - y0), (z1 - z0)]
    n = sum(q * q for q in d) ** 0.5
    c = [-q / n * nose for q in d]
    pitch = -28 if t == SW3 else (-2 if t == SW1 else 5)
    put('swordfish', [key(t - 0.30, x=x0 + 0.0, y=y0, z=z0, yaw=yaw, roll=pitch, ease='linear'), key(t, x=c[0], y=VY + 0.4 + c[1], z=c[2], yaw=yaw + 5, ease='linear'), key(t + 0.05, x=c[0] * 0.5, y=VY + 0.4 + c[1] * 0.5, z=c[2] * 0.5, yaw=yaw - 5, ease='linear'), key(t + 0.34, x=x1, y=y1, z=z1, yaw=yaw)], [t - 0.30, t + 0.34], (1.15, 1.15, 1.15))

# the octopus: open, shut, thrown off again
put('octopus', [key(OCTO - 0.42, x=-6.2, y=VY - 2.4, z=2.4, yaw=22, roll=26, sx=0.9, ease='out'), key(OCTO - 0.10, x=-2.3, y=VY + 0.1, z=0.5, yaw=12, roll=6, sx=0.9, ease='in'), key(OCTO, x=-1.25, y=VY + 0.35, z=0.1, yaw=4, roll=0, sx=1.15)], [OCTO - 0.42, OCTO], (1.15, 1.15, 1.15))
put('octopus_shut', [key(OCTO, x=-0.85, y=VY + 0.35, z=0.05, yaw=4, sx=1.2, sy=0.9, sz=0.9), key(OCTO + 0.12, sx=0.9, sy=1.1, sz=1.1), key(OCTO + 0.24, x=-0.75, roll=-9, sx=1.1, sy=0.94, sz=0.94), key(OCTO + 0.36, x=-0.85, roll=8, sx=0.92, sy=1.08, sz=1.08), key(OCTO + 0.46, x=-0.9, roll=0, sx=1.05, sy=1.0, sz=1.0)], [OCTO, OCTO + 0.46], (1.15, 1.15, 1.15))
put('octopus', [key(OCTO + 0.46, x=-1.2, y=VY + 0.35, z=0.1, yaw=0, roll=0, sx=1.0, ease='out'), key(OCTO + 0.95, x=-7.5, y=VY + 3.0, z=4.0, yaw=-20, roll=-60, sx=1.3)], [OCTO + 0.46, OCTO + 0.95], (1.15, 1.15, 1.15))

# the one with the lamp: only the lamp, to begin with
S = 1.9
way = [(BITE - 0.62, 9.0, 0.2, 2.8, 0, 'out'), (BITE - 0.26, 4.3, -0.1, 0.9, 30, 'in'), (BITE - 0.03, 1.7, -0.2, 0.05, 58, 'linear'), (BITE + 0.02, 1.0, -0.15, 0.0, 4, 'linear'), (BITE + 0.13, 0.9, -0.05, 0.0, 9, 'smooth'), (BITE + 0.18, 1.0, -0.15, 0.0, 26, 'out'), (BITE + 0.52, 9.5, -1.6, 4.0, 0, 'linear')]
put('angler', [key(t, x=x, y=VY + 0.35 + y, z=z, yaw=184.0, roll=0.30 * g, ease=e) for t, x, y, z, g, e in way], [BITE - 0.62, BITE + 0.52], (S, S, S))
put('angler_jaw', [key(t, x=x, y=VY + 0.35 + y, z=z, yaw=184.0, roll=-0.70 * g, ease=e) for t, x, y, z, g, e in way], [BITE - 0.62, BITE + 0.52], (S, S, S))

# him, coming: what he leaves behind him in the water
put('dash', [key(CHARGE - 0.17, x=-6.5, y=VY + 0.3, z=0, sx=0.4, ease='in'), key(CHARGE, x=-1.2, sx=1.6, ease='linear'), key(CHARGE + 0.16, x=8.0, sx=2.4, ease='linear'), key(CHARGE + 0.42, x=17, sx=3.0)], [CHARGE - 0.17, CHARGE + 0.42], (1.6, 1.2, 1.2))
put('dash', [key(CHARGE - 0.10, x=-5.5, y=VY + 0.3, z=0, roll=3, sx=0.5, ease='in'), key(CHARGE, x=-2.2, sx=1.8, ease='linear'), key(CHARGE + 0.5, x=7, sx=1.2, sy=1.6, sz=1.6)], [CHARGE - 0.10, CHARGE + 0.5], (2.2, 1.9, 1.9))

# the sea throwing them out
for wide, a, b in ((3.0, 0.0, 1.0), (1.9, 0.05, 1.12)):
    put(None, [key(UP - 0.16 + a, x=3.0, y=-0.6, z=0.1 - a, roll=90, sx=0.05, sy=0.6, sz=0.6, ease='linear'), key(UP + a, sx=0.30 * b, sy=1.0, sz=1.0), key(UP + 0.55, sx=0.84 * b), key(END, sx=1.35 * b, sy=1.3, sz=1.3)], [UP - 0.16 + a, END], (TOP, wide, wide), water='geyser')

# --- the camera ------------------------------------------------------------------------------------------------------------------------------
camera = [key(0, x=0.9, y=7.4, z=-2.6, tx=-0.4, ty=10.3, tz=0, fov=54, roll=-12), key(1.24, x=0.8, y=5.6, z=-3.0, tx=0.0, ty=6.8, tz=0, fov=48, roll=4),
          key(1.245, x=-3.0, y=1.0, z=-8.2, tx=0.2, ty=4.0, tz=1.0, fov=48, roll=0, ease='linear'), key(DARK + 0.12, x=-1.4, y=1.7, z=-6.4, tx=0.1, ty=3.5, tz=0.5, fov=46),
          key(DARK + 0.125, x=-0.6, y=VY + 2.3, z=-2.5, tx=-0.3, ty=VY - 0.3, tz=-0.1, fov=33, roll=-6, ease='linear'), key(NEAR - 0.005, x=0.5, y=VY + 2.1, z=-2.4, tx=0.6, ty=VY - 0.2, tz=0.3, fov=36, roll=4, ease='linear'),
          key(NEAR, x=-0.1, y=VY + 0.1, z=-4.3, tx=-0.35, ty=VY + 0.25, tz=0, fov=40, roll=-4, ease='out'), key(RING, x=0.1, y=VY + 0.5, z=-4.7, tx=0.0, ty=VY + 0.3, tz=0, fov=48, roll=0)]
for i in range(1, 13):                                                      # round with him, slower than he goes
    u = i / 12
    a = -0.95 * u - 0.55 * sin(u * 5)
    camera.append(key(RING + (STILL - 0.02 - RING) * u, x=(5.6 - 0.5 * u) * sin(a), y=VY + 0.9 + 0.9 * sin(u * 4), z=-(5.6 - 0.5 * u) * cos(a), tx=0.0, ty=VY + 0.3, tz=0, fov=50 + 5 * u, roll=9 * u * sin(u * 7), ease='linear'))
camera += [key(STILL, x=-9.0, y=VY + 2.2, z=-2.2, tx=-9.4, ty=VY + 0.3, tz=0.2, fov=38, roll=7, ease='linear'), key(CHARGE - 0.31, x=-8.6, y=VY + 1.5, z=-2.1, tx=-9.7, ty=VY + 0.35, tz=0.1, fov=36, roll=0),
           key(CHARGE - 0.305, x=1.2, y=VY - 0.5, z=-6.8, tx=-2.2, ty=VY + 0.3, tz=0, fov=54, roll=-5, ease='in'), key(CHARGE, x=1.2, y=VY - 0.4, z=-6.2, tx=0.3, ty=VY + 0.35, fov=50, roll=0, ease='out'), key(CHARGE + 0.40, x=2.4, y=VY - 0.3, z=-7.0, tx=2.8, ty=VY + 0.4, fov=50),
           key(UP - 0.17, x=2.2, y=1.4, z=-8.0, tx=3.0, ty=2.6, tz=0, fov=54, roll=0), key(UP + 0.12, x=1.6, y=1.5, z=-8.2, tx=3.0, ty=4.2, tz=0, fov=58, roll=4), key(UP + 0.55, x=1.4, y=6.6, z=-7.6, tx=2.9, ty=9.0, tz=0, fov=58, roll=-3), key(END, x=1.2, y=10.6, z=-7.6, tx=2.9, ty=TOP + 1.4, tz=0, fov=60, roll=-6, ease='linear')]

# --- sound, water, blows -------------------------------------------------------------------------------------------------------------------------
events = [sfx(0, 'tide', 1.0), sfx(0.05, 'under', 1.0), fx(0.02, V, 'bubbles', (0, 0.4, -0.3), count=22), shake(0, 1.6, 0.6), sfx(1.5, 'under', 1.0, pitch=0.6),
          sfx(SPOTS, 'twinkle', 0.7, pitch=0.6), sfx(SPOTS + 0.1, 'giggle', 0.35, pitch=0.8), sfx(NEAR, 'twinkle', 0.9, pitch=0.8), sfx(NEAR + 0.04, 'giggle', 1.0), sfx(RING, 'current', 0.9), sfx(JELLY + 0.5, 'whirl', 0.9), sfx(OCTO, 'whirl', 1.0, pitch=1.2),
          # jellyfish
          sfx(JELLY - 0.4, 'bubble', 0.8, pitch=0.7), sfx(JELLY, 'burst', 0.9, pitch=1.3), sfx(JELLY, 'twinkle', 0.8, pitch=1.5), shake(JELLY, 1.4, 0.38), hit(JELLY, .25, 90),
          # swordfish
          *[e for t, d in ((SW1, 0), (SW2, 180), (SW3, 320)) for e in (sfx(t - 0.12, 'spin', 0.8, pitch=1.3), sfx(t, 'peck', 1.0), sfx(t, 'bonk', 0.7, pitch=1.2), hit(t, .3, d), shake(t, 1.7, 0.16), fx(t, V, 'bubbles', (0, 0.4, -0.3), count=7))],
          # octopus
          sfx(OCTO - 0.35, 'huff', 0.7, pitch=0.6), sfx(OCTO, 'flop', 1.0, pitch=0.8), sfx(OCTO + 0.12, 'wet_1', 1.0, pitch=0.8), sfx(OCTO + 0.30, 'wet_2', 1.0, pitch=0.7), hit(OCTO, .3, 90), shake(OCTO, 2.2, 0.3), sfx(OCTO + 0.46, 'pop', 1.0, pitch=0.7),
          # the lamp
          sfx(BITE - 0.55, 'inhale', 0.7, pitch=0.6), sfx(BITE, 'chomp', 1.0, pitch=0.6), sfx(BITE, 'slam', 0.9, pitch=0.8), hit(BITE, .35, 180), shake(BITE, 3.4, 0.35), sfx(BITE + 0.18, 'spit', 0.9, pitch=0.7),
          # still
          sfx(STILL + 0.02, 'under', 1.0, pitch=0.5), sfx(STILL + 0.14, 'charge', 1.0), sfx(STILL + 0.16, 'twinkle', 1.0, pitch=1.2), sfx(CHARGE - 0.28, 'current', 1.0, pitch=1.3),
          sfx(CHARGE, 'slam', 1.0, pitch=0.8), sfx(CHARGE, 'blast', 1.0), hit(CHARGE, .55, 10), shake(CHARGE, 5.0, 0.5), fx(CHARGE, V, 'ring', (0, 0.4, -0.3), color='#7fdcff', size=2.6), fx(CHARGE + 0.05, V, 'ring', (0, 0.4, -0.3), color='#2a8cff', size=4.0), fx(CHARGE, V, 'bubbles', (0, 0.4, -0.3), count=26),
          # up
          sfx(UP - 0.42, 'under', 1.0, pitch=0.8), shake(UP - 0.45, 1.6, 0.4), sfx(UP - 0.05, 'geyser', 1.0, pitch=0.8), sfx(UP, 'erupt', 1.0), hit(UP, .35, 90), shake(UP, 4.0, 0.9), sfx(UP + 0.3, 'giggle', 1.0)]
events += [fx(UP + 0.08 * i, V, 'spray', ((1.0, -1.1, 0.4, -0.5)[i % 4], -0.4, -0.6), size=2.4) for i in range(10)]

dim = [[0, 1, 0.6], [1.35, 0.75, 0.6], [DARK, 0.0, 0.0], [NEAR, 0.0, 0.0], [NEAR + 0.12, 0.05, 0.4], [RING - 0.10, 0.34, 1.0], [JELLY, 0.44, 1.3], [STILL - 0.05, 0.50, 1.4], [STILL + 0.02, 0.0, 0.0], [STILL + 0.26, 0.04, 0.3], [CHARGE - 0.30, 0.30, 1.0], [CHARGE, 0.55, 1.5], [UP - 0.45, 0.30, 0.8], [UP + 0.05, 0.95, 0.7]]

USED = {os.path.splitext(q)[0] for q in os.listdir(os.path.join(os.path.dirname(DATA), '../sounds/finn'))}
missing = sorted({e['sfx'][5:] for e in events if 'sfx' in e} - USED)

scene = dict(title='Deep Sea Rampage', end=END, bg='#052a5c', white=[[CHARGE, 0.16], [END - 0.10, 0.4]], light=dict(sun='#bfe4ff', power=0.85, pitch=62, yaw=-20, sky='#4f8fd0', mid='#2c5a9c', ground='#10284e', rim='#58b8ff', rimAmt=0.8), dim=[[round(q, 3) for q in k] for k in dim],
             silent=[0, END], hud=[JELLY - 0.15, END - 0.2], actors=[dict(char='victim')], status=dict(sounds='placeholder: made in sounds.py'),
             clips=sorted(clips, key=lambda c: c['t']), path=sorted(path, key=lambda c: c['t']), camera=sorted(camera, key=lambda c: c['t']), events=sorted(events, key=lambda c: c['t']),
             emitters=[{'from': 0.0, 'to': 1.9, 'fx': 'bubbles', 'actor': V, 'at': [0, 0.3, -0.2], 'rate': 12, 'size': 0.9}, {'from': 2.3, 'to': 8.0, 'fx': 'bubbles', 'actor': V, 'at': [0, 0.3, -0.2], 'rate': 4, 'size': 0.7},
                       {'from': 3.4, 'to': 6.9, 'fx': 'bubbles', 'actor': F, 'at': [-0.4, 0.3, 0], 'rate': 14, 'size': 0.6}], set=pieces)

if __name__ == '__main__':
    raw = open(DATA, encoding='utf8', newline='').read()
    d = json.loads(raw)
    d['scenes']['finn_sea'] = scene
    nl = '\r\n' if '\r\n' in raw else '\n'
    out = json.dumps(d, indent=1 if '\n "' in raw else None, ensure_ascii=False)
    open(DATA, 'w', encoding='utf8', newline='').write(out.replace('\n', nl) + (nl if raw.endswith('\n') else ''))
    print(len(pieces), 'pieces; sounds not there yet:', missing)
