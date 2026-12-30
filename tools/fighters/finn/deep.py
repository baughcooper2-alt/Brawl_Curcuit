"""Finn's ultimate, "The Big Deep": its cutscene, 9.8 s (data/breakers.json "scenes", played by Runtime/View/BreakerScene.cs):
  python deep.py

The surge has carried them out to sea. They sink through the dark; two big happy eyes come out of it, and he bumps them into play. He
races through the glowing coral, and the current behind him bowls them after him: through the arch, off a coral as round and soft as a
ball, off another. He swims rings round them till the water itself is turning and throws them up. Then the light goes out: something is over the
deep. Looking down past them, a face as big as a house comes up out of the black: his mother. She takes them on her nose, up and out through
the surface into the sunset, the little one leaping beside her, and comes down on the sea.
Times in seconds, lengths in Finn's heights: +x is along the reef (yaw 0 faces it, 90 the camera), the camera looks from -z."""
import json
import os
from math import cos, exp as np_exp, pi, sin

DATA = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../BrawlCircuit/Assets/StreamingAssets/data/breakers.json')
F, V = 0, 1
BUMP, REEF1, REEF2, LAP1, LAP2, TAIL, NOSE, OUT = HITS = [f / 60 for f in (110, 190, 250, 276, 292, 310, 402, 432)]     # (moves.py, breaker.sceneHits)
END = 9.8
M = 2                                                                       # his mother: him again, BIG times the size
BIG, HUSH, SLAM = 7.0, 5.62, 9.10
GO, RISE = BUMP + 0.24, TAIL + 0.16
B1, B2 = 7.4, 12.2                                                          # the two round corals
MID = 14.6                                                                  # where he swims his rings
TOP = 9.0                                                                   # the surface

clip = lambda t, a, c, **k: dict(t=round(t, 4), actor=a, clip='Finn_' + c, **k)
state = lambda t, a, s, **k: dict(t=round(t, 4), actor=a, state=s, **k)
at = lambda t, a, **k: dict(t=round(t, 4), actor=a, **{q: round(v, 3) if isinstance(v, float) else v for q, v in k.items()})
sfx = lambda t, s, vol=0.9, **k: dict(t=round(t, 4), actor=F, sfx=s, vol=vol, **k)
fx = lambda t, a, kind, p=(0, 0, 0), **k: dict(t=round(t, 4), actor=a, fx=kind, at=list(p), **k)
key = lambda t, **k: dict(t=round(t, 4), **{q: round(v, 3) if isinstance(v, float) else v for q, v in k.items()})
shake = lambda t, a, s, d=0.25: dict(t=round(t, 4), actor=a, shake=s, dur=d)

clips = [clip(0, F, 'Swim', loop=True), clip(1.36, F, 'SwimFast', loop=True, fade=8), clip(BUMP + 0.04, F, 'SwimLaugh', loop=True, fade=5), clip(GO + 0.12, F, 'SwimFast', loop=True, fade=8),
         clip(2.72, F, 'SwimTwirl', fade=5), clip(3.50, F, 'SwimFast', loop=True, fade=6), clip(TAIL + 0.10, F, 'SwimFast', loop=True, fade=6), clip(OUT + 0.02, F, 'SwimLaugh', loop=True, fade=6),
         state(0, V, 'tumble'), state(BUMP, V, 'hitAir', fade=1), state(BUMP + 0.62, V, 'tumble', fade=8), state(REEF1, V, 'hitAir', fade=1), state(REEF1 + 0.50, V, 'tumble', fade=8), state(REEF2, V, 'hitAir', fade=1),
         state(LAP1, V, 'hitAir', fade=1), state(LAP2, V, 'hitAir', fade=1), state(TAIL, V, 'launch', fade=1), state(HUSH, V, 'tumble', fade=8), state(NOSE, V, 'hitAir', fade=1), state(OUT, V, 'launch', fade=1),
         clip(HUSH, M, 'SwimFast', loop=True, speed=0.45), clip(OUT, M, 'SwimLaugh', loop=True, fade=10, speed=0.45)]
path = [at(0, V, x=0.2, y=4.4, z=0, yaw=160, tilt=-30), at(1.45, V, x=0.75, y=1.55, z=0, tilt=30, ease='out'), at(BUMP, V, x=0.78, y=1.42, z=0, tilt=20),
        at(BUMP + 0.30, V, x=1.7, y=2.35, z=0.1, tilt=170, ease='out'), at(GO + 0.30, V, x=2.3, y=2.0, z=0.1, tilt=230)]
# he comes up out of the dark, straight at the camera; stops, looks; then a nudge
path += [at(0, F, x=-4.2, y=1.5, z=7.0, yaw=40, tilt=0), at(0.95, F, x=-1.6, y=1.15, z=0.7, yaw=52, ease='linear'), at(1.36, F, x=-0.95, y=1.05, z=0.0, yaw=12, tilt=6, ease='out'), at(BUMP - 0.10, F, x=-1.15, y=0.95, z=0, yaw=0, tilt=0), at(BUMP, F, x=-0.05, y=1.10, z=0, yaw=0, tilt=-14, ease='in'),
         at(BUMP + 0.14, F, x=0.10, y=1.2, z=0, tilt=-20, ease='out'), at(GO, F, x=0.05, y=1.2, z=0, yaw=14, tilt=0)]
# through the reef: over and under, them bowled along in his wake
way = [(GO + 0.40, 2.4, 1.10, -0.35, 0), (2.72, 4.5, 1.30, 0.0, -14), (2.98, 6.0, 1.55, 0.35, 4), (REEF1, 7.3, 1.95, 0.9, 12), (3.50, 9.4, 1.10, 0.5, 14), (3.86, 11.4, 0.95, -0.35, -8), (REEF2, 13.0, 1.75, -0.5, -12)]
path += [at(t, F, x=x, y=y, z=z, yaw=0, tilt=q, ease='linear') for t, x, y, z, q in way]
path += [at(2.72, V, x=3.0, y=1.55, z=0.0, tilt=330, ease='in'), at(REEF1, V, x=B1 - 0.32, y=1.28, z=0.0, tilt=560, ease='linear'), at(REEF1 + 0.34, V, x=B1 + 1.6, y=2.55, z=-0.1, tilt=760, ease='out'), at(REEF2, V, x=B2 - 0.30, y=1.25, z=0.0, tilt=1060, ease='in'),
         at(REEF2 + 0.42, V, x=MID, y=2.15, z=0.0, tilt=1300, ease='out')]
# rings round them, faster and faster, tighter and tighter
n, t0 = 30, REEF2
for i in range(1, n + 1):
    u = i / n
    a = pi * 0.92 + 2 * pi * 2.25 * (0.55 * u + 0.45 * u * u)
    ram = max(np_exp(-((t0 + (TAIL - 0.06 - t0) * u - h) / 0.05) ** 2) for h in (LAP1, LAP2))   # (in at them, twice)
    r = 1.75 - 0.45 * u - 0.75 * ram
    path.append(at(t0 + (TAIL - 0.06 - t0) * u, F, x=MID + r * -cos(a), y=1.55 + 0.35 * sin(a * 0.5) - 0.35 * u + 0.45 * ram, z=-r * sin(a), yaw=round(-(a * 180 / pi) + 90 + 180, 1), tilt=0, ease='linear'))
path[-n] = {**path[-n], 'yaw': path[-n]['yaw']}
lag = path[-1]['yaw']
for i, u in enumerate((0.25, 0.5, 0.75, 1.0)):
    path.append(at(REEF2 + 0.42 + (TAIL - REEF2 - 0.42) * u, V, x=MID + 0.12 * (-1) ** i, y=2.15 + 0.10 * sin(i), z=0.08 * (-1) ** (i // 2), tilt=round(1300 + 520 * u), ease='linear'))
# thrown up out of the whirl, and hanging there in the quiet
DEEP, NOSE_UP = 3.4, 5.3                                                    # where they hang; how far her nose is over her feet's place, stood on her tail
path += [at(TAIL, F, x=MID - 0.1, y=0.75, z=0, tilt=-40, ease='linear'), at(HUSH - 0.01, F, x=MID - 2.6, y=2.6, z=0.4, tilt=-40), at(HUSH, F, x=MID - 7.0, y=2.2, z=0.9, yaw=0, tilt=-80), at(NOSE - 0.13, F, x=MID - 7.0, y=1.0), at(NOSE, F, x=MID - 2.7, y=1.6, z=-1.4, yaw=0, tilt=-86),
         at(TAIL + 0.42, V, x=MID, y=DEEP, z=0, tilt=1900, ease='out'), at(NOSE - 0.02, V, x=MID, y=DEEP - 0.15, z=0, tilt=1960), at(NOSE, V, x=MID, y=DEEP - 0.1, z=0, tilt=1970), at(OUT, V, x=MID + 0.1, y=TOP + 0.5, z=0, tilt=2060, ease='in'),
         at(OUT + 0.75, V, x=MID + 2.6, y=TOP + 10.5, z=0, tilt=2900, ease='out'), at(OUT + 1.6, V, x=MID + 6.5, y=TOP + 12.5, z=0, tilt=3700, ease='linear'), at(END, V, x=MID + 9, y=TOP + 13, z=0, tilt=4200)]
# her: up from nothing, under them, through the surface, over, and down
path += [at(0, M, x=MID + 3.3, y=-23.0, z=2.6, yaw=0, tilt=-90, sx=BIG, sy=BIG), at(HUSH, M, x=MID + 3.3, y=-15.5, z=2.2), at(NOSE - 0.12, M, y=DEEP - NOSE_UP - 1.3, z=0.6, ease='linear'), at(NOSE, M, y=DEEP - NOSE_UP - 0.2, z=0.0, ease='linear'), at(OUT, M, y=TOP - NOSE_UP + 0.6, x=MID + 3.3, tilt=-90, ease='linear'),
         at(OUT + 0.80, M, x=MID + 4.4, y=TOP + 3.0, tilt=-48, ease='out'), at(OUT + 1.15, M, x=MID + 5.4, y=TOP + 3.0, tilt=-8), at(SLAM, M, x=MID + 8.2, y=TOP - 5.2, tilt=40, ease='in'), at(END, M, x=MID + 9.0, y=TOP - 9.5, tilt=48)]
path += [at(OUT - 0.01, F, x=MID - 3.4, y=TOP - 1.4, z=-3.0, tilt=-80, ease='linear'), at(OUT, F, x=MID + 0.1, y=TOP - 1.6, z=-10.5, tilt=-75), at(OUT + 0.66, F, x=MID + 0.9, y=TOP + 2.4, tilt=-35, ease='out'), at(OUT + 1.0, F, x=MID + 1.4, y=TOP + 2.5, tilt=5), at(OUT + 1.62, F, x=MID + 2.3, y=TOP - 1.4, tilt=60, ease='in'), at(END, F, x=MID + 2.4, y=TOP - 3, z=-10.5, tilt=60)]
# flattened by every blow, and springing back out of it
path += [at(0, V, sx=1.0, sy=1.0)]
for t, k in ((BUMP, .8), (REEF1, 1.0), (REEF2, 1.0), (LAP1, .5), (LAP2, .5), (TAIL, .8), (NOSE, 1.0)):
    path += [at(t - 0.03, V, sx=1.0, sy=1.0), at(t, V, sx=1 + .30 * k, sy=1 - .34 * k, ease='linear'), at(t + 0.09, V, sx=1 - .16 * k, sy=1 + .22 * k, ease='out'), at(t + 0.19, V, sx=1.0, sy=1.0)]

pieces = []
def put(model, keys, on=None, size=(1, 1, 1), **kw):
    pieces.append({q: v for q, v in dict(model='finn_' + model if model else None, on=on, size=list(size), keys=keys, **kw).items() if v is not None})


still = lambda **k: [dict(t=0, **k)]
UNDER = [0, HUSH]                                                           # (then there is no floor: only the deep)
REST = [HUSH, OUT]
for i in range(-2, 5):
    put('seabed', still(x=6 * i - 1.0, y=0.0, z=0.0), UNDER)
    if i < 3: put('rays', [key(k * 1.6, x=MID - 6 + 6 * (i + 2) * 0.8, y=10.4, z=6.5, yaw=5 * sin(k + i)) for k in range(6)], [NOSE, OUT], (1.4, 1.6, 1.4))
for q, (x, z, s, y) in enumerate(((-1.9, 1.7, 1.0, 20), (3.2, 1.5, 1.2, 70), (6.1, 1.9, 0.9, 200), (9.3, 1.3, 1.25, 130), (10.9, 2.4, 1.4, 10), (15.9, 2.0, 1.1, 300), (17.4, 1.2, 1.3, 90), (1.0, -1.7, 0.5, 40), (8.8, -1.8, 0.5, 160))):
    put(('coral', 'coral2')[q % 2], still(x=x, y=0.05 + 0.12 * max(0, z - 1.4), z=z, yaw=y), UNDER, (s, s, s))
for q, (x, z, s, y) in enumerate(((-3.2, 2.6, 1.2, 0), (1.5, 2.6, 1.0, 40), (4.6, 2.9, 1.3, 100), (8.1, 2.8, 1.1, 170), (12.7, 2.7, 1.3, 220), (14.6, 3.1, 1.5, 30), (18.6, 2.6, 1.2, 80), (5.2, -2.1, 0.7, 60), (11.0, -2.2, 0.6, 10))):   # it sways
    put('kelp', [key(0.45 * k, x=x, y=0.15 * max(0, z - 1.4), z=z, yaw=y, roll=4.5 * sin(1.1 * k + q), pitch=2.5 * cos(0.9 * k + q)) for k in range(0, 16)], UNDER, (s, s, s))
for x, z, s, y in ((0.2, 2.1, 1.0, 10), (5.6, 1.2, 0.8, -20), (10.2, 1.5, 1.0, 25), (13.6, 2.2, 1.1, -10), (16.8, 2.5, 1.2, 15)):
    put('fan', still(x=x, y=0.10 * max(0, z - 1.2), z=z, yaw=y), UNDER, (s, s, s))
put('arch', still(x=4.9, y=-0.15, z=0.1), UNDER, (1.15, 1.15, 1.15))
for x, h in ((B1, REEF1), (B2, REEF2)):                                     # squashed as they come down on it, and springing back
    put('brain', [key(0, x=x, y=0, z=0.05, sx=1.0, sy=1.0, sz=1.0), key(h, sx=1.0, sy=1.0, sz=1.0), key(h + 0.05, sx=1.22, sy=0.66, sz=1.22, ease='out'), key(h + 0.20, sx=0.90, sy=1.18, sz=0.90), key(h + 0.34, sx=1.07, sy=0.92, sz=1.07), key(h + 0.50, sx=1.0, sy=1.0, sz=1.0)], UNDER, (1.15, 1.15, 1.15))
for x0, x1, y, z, a, b in ((-6, 3.0, 2.6, 2.4, 0, 3.0), (15, 6.0, 2.9, 1.9, 1.9, 4.4), (4, 17, 3.2, 2.7, 2.6, 5.4), (20, 11, 1.2, 1.7, 3.9, 6.5)):
    put('shoal', [key(a, x=float(x0), y=y, z=z, yaw=0 if x1 > x0 else 180, ease='linear'), key(b, x=float(x1), y=y + 0.3, z=z)], [a, min(b, OUT)])
for i in range(5):
    put('rays', [key(k * 1.6, x=-3.4 + 5.2 * i + 0.25 * sin(k * 1.7 + i), y=6.4, z=2.0 - 0.5 * (i % 2), yaw=6 * sin(k + i)) for k in range(5)], UNDER, (1.0, 1.3, 1.0))
put(None, still(x=MID, y=TOP, z=6, pitch=0), [NOSE, END], (70, 1, 44), water='top')
pieces.append(dict(image='finn_sunset', size=[150, 84, 1], on=[OUT, END], keys=still(x=MID + 5.4, y=TOP + 26.5, z=46)))
# the whirl he makes, then the spiral that carries them up
put(None, [key(REEF2 + 0.35, x=MID, y=0.05, z=0, yaw=0, sx=0.4, sy=0.1, sz=0.4, ease='linear'), key(TAIL, yaw=-900, sx=1.0, sy=1.0, sz=1.0), key(RISE + 0.35, yaw=-1500, sx=0.8, sy=1.5, sz=0.8)], [REEF2 + 0.35, RISE + 0.35], (1.9, 2.7, 1.9), water='funnel')
for q, (x, z, t, k) in enumerate(((0.8, 5.0, OUT, 0.9), (-2.4, 6.0, OUT + 0.06, 0.6), (3.8, 6.5, OUT + 0.05, 0.6), (8.6, 1.4, SLAM - 0.30, 1.3), (5.0, 3.0, SLAM - 0.24, 0.9), (12.2, 3.0, SLAM - 0.22, 0.9))):   # the sea thrown up where she leaves it, and where she comes back
    put(None, [key(t, x=MID + x, y=TOP - 0.6, z=z, roll=90, sx=0.05, sy=0.7, sz=0.7, ease='out'), key(t + 0.45, sx=1.0, sy=1.0, sz=1.0), key(t + 1.15, sx=0.08, sy=1.5, sz=1.5, ease='in')], [t, min(END, t + 1.15)], (8.0 * k, 2.6 * k, 2.6 * k), water='geyser')

camera = [
    # they sink; something's coming
    key(0, x=0.5, y=2.7, z=-3.9, tx=0.25, ty=3.2, tz=0.4, fov=44, roll=-4), key(0.85, x=0.45, y=1.55, z=-3.7, tx=-0.25, ty=1.75, tz=0.4, roll=0), key(1.36, x=0.35, y=1.40, z=-3.2, tx=-0.10, ty=1.35, tz=0, fov=42), key(BUMP, x=0.40, y=1.35, z=-3.3, tx=0.30, ty=1.40, fov=40),
    key(GO, x=0.9, y=1.5, z=-3.6, tx=0.9, ty=1.6, tz=0, fov=44),
    # beside them down the reef
    key(2.72, x=4.0, y=1.35, z=-4.0, tx=3.9, ty=1.40, tz=0, fov=46, roll=3, ease='linear'), key(REEF1, x=7.2, y=1.20, z=-3.9, tx=7.2, ty=1.45, fov=44, roll=0), key(3.45, x=8.8, y=1.35, z=-4.1, tx=8.6, ty=1.75, fov=46),
    # from in front: he's coming, and so are they
    key(3.455, x=15.4, y=1.05, z=-1.5, tx=10.0, ty=1.55, tz=0.1, fov=40, roll=-5, ease='linear'), key(REEF2, x=14.9, y=1.15, z=-3.1, tx=12.1, ty=1.45, tz=0, fov=42, roll=-3), key(REEF2 + 0.28, x=16.0, y=1.25, z=-2.4, tx=13.0, ty=1.70, fov=42, roll=0),
    # the rings
    key(REEF2 + 0.285, x=MID, y=3.4, z=-4.6, tx=MID, ty=1.5, tz=0, fov=46, roll=0), key(TAIL, x=MID + 0.5, y=2.5, z=-4.5, tx=MID, ty=1.7, fov=46, roll=7), key(RISE, x=MID + 0.5, y=2.3, z=-4.5, tx=MID, ty=1.9, roll=0)]
camera += [
    # over their shoulder, straight down: the light is gone, and something is coming
    key(HUSH - 0.005, x=MID + 0.5, y=3.6, z=-4.4, tx=MID, ty=3.2, tz=0, fov=44, roll=0), key(HUSH, x=MID + 0.9, y=6.0, z=-2.3, tx=MID + 0.4, ty=0.3, tz=0.4, fov=62, roll=-8, ease='linear'), key(NOSE - 0.12, x=MID + 0.6, y=6.6, z=-2.5, tx=MID + 0.5, ty=1.6, tz=0.1, fov=56, roll=5, ease='linear'),
    # beside them, all of her, up
    key(NOSE - 0.115, x=MID - 3.0, y=-1.5, z=-16.5, tx=MID + 0.8, ty=-0.4, tz=0, fov=50, roll=0, ease='in'), key(OUT - 0.01, x=MID - 2.0, y=3.4, z=-15.5, tx=MID + 0.8, ty=5.2, tz=0, fov=50, roll=0),
    # from the sea, against the sun
    key(OUT, x=MID + 1.6, y=TOP + 0.9, z=-18.0, tx=MID + 3.0, ty=TOP + 3.4, tz=0, fov=46, roll=2, ease='out'), key(OUT + 0.95, x=MID + 2.8, y=TOP + 1.2, z=-20.5, tx=MID + 4.6, ty=TOP + 5.4, fov=48, roll=0), key(SLAM, x=MID + 4.6, y=TOP + 1.7, z=-20.0, tx=MID + 6.6, ty=TOP + 2.6, fov=46), key(END, x=MID + 5.0, y=TOP + 2.0, z=-21.0, tx=MID + 7.0, ty=TOP + 3.0, fov=48)]

events = [sfx(0, 'finn/under', 0.9), sfx(0.55, 'finn/giggle', 0.8), fx(0.02, V, 'bubbles', (0, 0.2, -0.3), count=8), sfx(1.40, 'finn/huh', 0.8)]
for t, p in ((BUMP, 0.9), (REEF1, 1.05), (REEF2, 1.15), (TAIL, 0.9)):
    events += [sfx(t, 'finn/bonk' if t in (BUMP, TAIL) else 'finn/boing', 1.0, pitch=p), shake(t, V, 1.3), fx(t, V, 'stars', (0, 0.5, -0.2), count=7), fx(t, V, 'bubbles', (0, 0.4, -0.3), count=9), fx(t, V, 'ring', (0, 0.4, -0.2), color='#9ef1ff', size=0.9), fx(t, V, 'flash', (0, 0.4, -0.2), color='#c8f6ff', size=0.7)]
# what lands: the match's own hit mark, a crack of coral off the reef, and the picture held for a moment (BreakerScene.Held)
hit = lambda t, k, d, p=(0, 0.45, -0.25): dict(t=round(t, 4), actor=V, hit=k, dir=d, at=list(p))
events += [hit(BUMP, .35, 40), hit(REEF1, .4, 50), hit(REEF2, .4, 40), hit(LAP1, .25, 180), hit(LAP2, .25, 0), hit(TAIL, .35, 90), hit(NOSE, .5, 90)]
for t in (REEF1, REEF2):
    events += [fx(t, V, 'bricks', (0, -0.05, -0.2), size=1.3, count=9, color='#ff6f9c'), shake(t, V, 2.4, 0.35), sfx(t, 'finn/slam', 0.9)]
for t in (LAP1, LAP2):
    events += [sfx(t, 'finn/bonk', 0.9, pitch=1.15), shake(t, V, 1.2), fx(t, V, 'bubbles', (0, 0.4, -0.3), count=5)]
events += [sfx(BUMP, 'finn/slam', 0.7, pitch=1.2), sfx(TAIL, 'finn/slam', 0.8, pitch=1.1), shake(BUMP, V, 2.0, 0.3), shake(TAIL, V, 2.0, 0.3)]
events += [sfx(BUMP + 0.12, 'finn/giggle', 0.9), sfx(GO + 0.05, 'finn/current', 0.9), sfx(2.72, 'finn/current', 0.9, pitch=1.15), sfx(3.45, 'finn/giggle', 0.9, pitch=1.08), sfx(REEF2 + 0.3, 'finn/whirl', 0.9), sfx(TAIL - 0.05, 'finn/tail', 1.0),
           sfx(HUSH - 0.05, 'finn/under', 1.0, pitch=0.6), sfx(HUSH + 0.45, 'finn/huh', 0.9, pitch=0.42), shake(HUSH + 0.3, V, 0.9, 0.8), sfx(NOSE, 'finn/slam', 1.0, pitch=0.7), sfx(NOSE, 'finn/tide', 1.0, pitch=0.8), shake(NOSE, V, 3.0, 0.5),
           fx(NOSE, V, 'ring', (0, 0.4, -0.5), color='#9ef1ff', size=2.4), fx(NOSE, V, 'bubbles', (0, 0.2, -0.6), count=24), sfx(OUT, 'finn/geyser', 1.0, pitch=0.8), sfx(OUT, 'finn/erupt', 1.0, pitch=0.8), shake(OUT, V, 4.0, 0.9),
           sfx(OUT + 0.55, 'finn/giggle', 1.0), sfx(OUT + 0.60, 'finn/giggle', 0.9, pitch=0.45), sfx(SLAM - 0.3, 'finn/erupt', 1.0, pitch=0.62), sfx(SLAM - 0.3, 'finn/slam', 1.0, pitch=0.6), shake(SLAM - 0.25, F, 5.0, 0.7)]
events += [fx(OUT + 0.03 + 0.05 * i, F, 'spray', (1.5 + 1.2 * (i % 5), 1.4 + 0.5 * (i % 3), 2.0), size=3.2) for i in range(10)] + [fx(SLAM - 0.28 + 0.05 * i, F, 'spray', (4.0 + 1.5 * (i % 5), 3.0 + 0.6 * (i % 3), 2.0), size=4.0) for i in range(8)]

USED = {os.path.splitext(q)[0] for q in os.listdir(os.path.join(os.path.dirname(DATA), '../sounds/finn'))}
missing = sorted({e['sfx'][5:] for e in events if e.get('sfx', '').startswith('finn/')} - USED)

scene = dict(title='The Big Deep', end=END, bg='#04103a', white=[[OUT - 0.02, 0.25], [SLAM + 0.30, 0.5]], light=dict(sun='#e6f3ff', power=1.0, pitch=52, yaw=-28, sky='#6f9be6', mid='#4766b8', ground='#182a66', rim='#9ff0ff', rimAmt=0.55), silent=[0, END], hud=[BUMP - 0.15, OUT + 0.6], actors=[dict(char='victim'), dict(char='finn', on=[HUSH, END])], status=dict(sounds='placeholder: made in sounds.py'),
             clips=sorted(clips, key=lambda c: c['t']), path=sorted(path, key=lambda c: c['t']), camera=sorted(camera, key=lambda c: c['t']), events=sorted(events, key=lambda c: c['t']),
             emitters=[{'from': 0.1, 'to': 7.1, 'fx': 'bubbles', 'actor': V, 'at': [0, 0.3, -0.2], 'rate': 5, 'size': 0.8}, {'from': 0.4, 'to': 7.1, 'fx': 'bubbles', 'actor': F, 'at': [0.2, 0.3, 0.2], 'rate': 7, 'size': 0.7},
                       {'from': 0, 'to': 5.2, 'fx': 'dustDrift', 'actor': V, 'at': [0, -0.6, 0.6], 'rate': 6, 'size': 1.0, 'color': '#7ff4ff'}], set=pieces)

if __name__ == '__main__':
    raw = open(DATA, encoding='utf8', newline='').read()
    d = json.loads(raw)
    d['scenes']['finn_sea'] = scene
    nl = '\r\n' if '\r\n' in raw else '\n'
    out = json.dumps(d, indent=1 if '\n "' in raw else None, ensure_ascii=False)
    open(DATA, 'w', encoding='utf8', newline='').write(out.replace('\n', nl) + (nl if raw.endswith('\n') else ''))
    print(len(pieces), 'pieces; sounds not there yet:', missing)
