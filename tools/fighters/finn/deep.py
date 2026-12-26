"""Finn's ultimate, "The Big Deep": its cutscene, 8 s (data/breakers.json "scenes", played by Runtime/View/BreakerScene.cs):
  python deep.py

The surge has carried them out to sea. They sink through the dark; two big happy eyes come out of it, and he bumps them into play. He
races through the glowing coral, and the current behind him bowls them after him: through the arch, off a coral as round and soft as a
ball, off another. He swims rings round them till the water itself is turning, then it's a race to the top, them in front, the whole spiral
behind; and out they go.
Times in seconds, lengths in Finn's heights: +x is along the reef (yaw 0 faces it, 90 the camera), the camera looks from -z."""
import json
import os
from math import cos, exp as np_exp, pi, sin

DATA = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../BrawlCircuit/Assets/StreamingAssets/data/breakers.json')
F, V = 0, 1
BUMP, REEF1, REEF2, LAP1, LAP2, TAIL, OUT = HITS = [f / 60 for f in (110, 190, 250, 276, 292, 310, 392)]     # (moves.py, breaker.sceneHits)
END = 8.0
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
         state(LAP1, V, 'hitAir', fade=1), state(LAP2, V, 'hitAir', fade=1), state(TAIL, V, 'launch', fade=1), state(OUT, V, 'launch', fade=1)]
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
# and up
up = lambda t: 1.0 + (TOP - 1.0) * ((t - RISE) / (OUT - RISE)) ** 1.35 if t > RISE else 1.0
path += [at(TAIL, F, x=MID - 0.1, y=0.55, z=0, tilt=-55, ease='linear'), at(RISE, F, x=MID, y=0.75, tilt=-90, ease='linear')]
for i in range(1, 9):
    t = RISE + (OUT - RISE) * i / 8
    path += [at(t, F, x=MID + 0.35 * sin(i * 1.5), y=up(t) - 0.6, z=0.35 * cos(i * 1.5) - 0.2, tilt=-90, ease='linear'), at(t, V, x=MID + 0.10 * sin(i * 2.1), y=up(t) + 1.35, z=0.0, tilt=round(1820 + 95 * i), ease='linear')]
path += [at(OUT + 0.55, V, x=MID + 1.6, y=TOP + 5.6, z=-1.6, tilt=3100, ease='out'), at(END, V, x=MID + 2.4, y=TOP + 7.4, z=-3.4, tilt=3900, ease='linear'),
         at(OUT + 0.42, F, x=MID - 0.25, y=TOP + 1.75, z=-1.7, yaw=lag, tilt=-60, ease='out'), at(OUT + 0.85, F, x=MID - 0.45, y=TOP + 2.0, z=-1.7, tilt=0), at(END, F, x=MID - 0.7, y=TOP + 0.75, z=-1.7, tilt=26, ease='in')]
# (turned to where the camera will be while he's out of the picture's way)
face = round(lag / 360) * 360 + 90
path = [{**k, 'yaw': face} if k['actor'] == F and k['t'] >= round(OUT + 0.42, 4) and 'yaw' in k else k for k in path]
path.append(at(OUT + 0.10, F, yaw=lag))
# flattened by every blow, and springing back out of it
path += [at(0, V, sx=1.0, sy=1.0)]
for t, k in ((BUMP, .8), (REEF1, 1.0), (REEF2, 1.0), (LAP1, .5), (LAP2, .5), (TAIL, .8), (OUT, 1.0)):
    path += [at(t - 0.03, V, sx=1.0, sy=1.0), at(t, V, sx=1 + .30 * k, sy=1 - .34 * k, ease='linear'), at(t + 0.09, V, sx=1 - .16 * k, sy=1 + .22 * k, ease='out'), at(t + 0.19, V, sx=1.0, sy=1.0)]

pieces = []
def put(model, keys, on=None, size=(1, 1, 1), **kw):
    pieces.append({q: v for q, v in dict(model='finn_' + model if model else None, on=on, size=list(size), keys=keys, **kw).items() if v is not None})


still = lambda **k: [dict(t=0, **k)]
UNDER = [0, OUT]
for i in range(-2, 5):
    put('seabed', still(x=6 * i - 1.0, y=0.0, z=0.0), UNDER)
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
put(None, still(x=MID, y=TOP, z=0, pitch=0), [RISE - 0.2, END], (16, 1, 16), water='top')
# the whirl he makes, then the spiral that carries them up
put(None, [key(REEF2 + 0.35, x=MID, y=0.05, z=0, yaw=0, sx=0.4, sy=0.1, sz=0.4, ease='linear'), key(TAIL, yaw=-900, sx=1.0, sy=1.0, sz=1.0), key(RISE + 0.35, yaw=-1500, sx=0.8, sy=1.5, sz=0.8)], [REEF2 + 0.35, RISE + 0.35], (1.9, 2.7, 1.9), water='funnel')
put(None, [key(RISE, x=MID, y=-0.4, z=0.05, roll=90, sx=0.12, ease='linear'), key(OUT, sx=1.02), key(OUT + 0.4, sx=1.42, ease='out'), key(END, sx=1.12)], [RISE, END], (TOP + 0.6, 1.25, 1.25), water='geyser')
put(None, [key(RISE, x=MID, y=-0.4, z=-0.05, roll=90, pitch=0, sx=0.10, ease='linear'), key(OUT, sx=0.94), key(OUT + 0.4, sx=1.62, ease='out'), key(END, sx=1.25)], [RISE, END], (TOP + 0.6, 0.72, 0.72), water='geyser')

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
for i in range(1, 9):                                                       # up with them
    t = RISE + (OUT - RISE) * i / 8
    camera.append(key(t, x=MID + 0.5 - 1.1 * i / 8, y=up(t) - 1.2 + 0.5 * i / 8, z=-4.6, tx=MID, ty=up(t) + 0.45, tz=0, fov=46 + i, roll=1.5 * i, ease='linear'))
camera += [key(OUT + 0.005, x=MID - 1.2, y=TOP + 0.75, z=-5.6, tx=MID + 0.1, ty=TOP + 1.3, tz=0, fov=46, roll=0), key(OUT + 0.55, x=MID - 1.3, y=TOP + 0.9, z=-5.7, tx=MID + 0.2, ty=TOP + 2.7, fov=50, ease='out'), key(OUT + 0.95, x=MID - 1.2, y=TOP + 1.0, z=-4.8, tx=MID - 0.3, ty=TOP + 2.0, fov=42), key(END, x=MID - 1.2, y=TOP + 0.9, z=-4.2, tx=MID - 0.5, ty=TOP + 1.5, fov=40)]

events = [sfx(0, 'finn/under', 0.9), sfx(0.55, 'finn/giggle', 0.8), fx(0.02, V, 'bubbles', (0, 0.2, -0.3), count=8), sfx(1.40, 'finn/huh', 0.8)]
for t, p in ((BUMP, 0.9), (REEF1, 1.05), (REEF2, 1.15), (TAIL, 0.9)):
    events += [sfx(t, 'finn/bonk' if t in (BUMP, TAIL) else 'finn/boing', 1.0, pitch=p), shake(t, V, 1.3), fx(t, V, 'stars', (0, 0.5, -0.2), count=7), fx(t, V, 'bubbles', (0, 0.4, -0.3), count=9), fx(t, V, 'ring', (0, 0.4, -0.2), color='#9ef1ff', size=0.9), fx(t, V, 'flash', (0, 0.4, -0.2), color='#c8f6ff', size=0.7)]
# what lands: the match's own hit mark, a crack of coral off the reef, and the picture held for a moment (BreakerScene.Held)
hit = lambda t, k, d, p=(0, 0.45, -0.25): dict(t=round(t, 4), actor=V, hit=k, dir=d, at=list(p))
events += [hit(BUMP, .7, 40), hit(REEF1, .9, 50), hit(REEF2, .9, 40), hit(LAP1, .4, 180), hit(LAP2, .4, 0), hit(TAIL, .7, 90), hit(OUT, 1.0, 80)]
for t in (REEF1, REEF2):
    events += [fx(t, V, 'bricks', (0, -0.05, -0.2), size=1.3, count=9, color='#ff6f9c'), shake(t, V, 2.4, 0.35), sfx(t, 'finn/slam', 0.9)]
for t in (LAP1, LAP2):
    events += [sfx(t, 'finn/bonk', 0.9, pitch=1.15), shake(t, V, 1.2), fx(t, V, 'bubbles', (0, 0.4, -0.3), count=5)]
events += [sfx(BUMP, 'finn/slam', 0.7, pitch=1.2), sfx(TAIL, 'finn/slam', 0.8, pitch=1.1), shake(BUMP, V, 2.0, 0.3), shake(TAIL, V, 2.0, 0.3)]
events += [sfx(BUMP + 0.12, 'finn/giggle', 0.9), sfx(GO + 0.05, 'finn/current', 0.9), sfx(2.72, 'finn/current', 0.9, pitch=1.15), sfx(3.45, 'finn/giggle', 0.9, pitch=1.08), sfx(REEF2 + 0.3, 'finn/whirl', 0.9), sfx(TAIL - 0.05, 'finn/tail', 1.0),
           sfx(RISE, 'finn/tide', 1.0), shake(RISE, F, 1.0, 1.2), sfx(OUT, 'finn/geyser', 1.0), sfx(OUT, 'finn/erupt', 1.0), shake(OUT, F, 3.0, 0.8), sfx(OUT + 0.4, 'finn/giggle', 1.0), fx(OUT + 0.02, F, 'splash', (0, 0.6, 0), size=2.4), fx(OUT + 0.05, F, 'spray', (0.4, 1.0, -0.6), size=2.2),
           fx(OUT + 0.10, F, 'spray', (-0.9, 0.8, -0.6), size=2.0)]
events += [fx(OUT + 0.2 + 0.13 * i, F, 'spray', ((0.9, -1.1, 1.6, -0.3)[i % 4], 0.3 + 0.3 * (i % 3), -0.4), size=1.3) for i in range(8)]

USED = {os.path.splitext(q)[0] for q in os.listdir(os.path.join(os.path.dirname(DATA), '../sounds/finn'))}
missing = sorted({e['sfx'][5:] for e in events if e.get('sfx', '').startswith('finn/')} - USED)

scene = dict(title='The Big Deep', end=END, bg='#04103a', white=[[OUT - 0.02, 0.30]], silent=[0, END], hud=[BUMP - 0.15, OUT + 0.9], actors=[dict(char='victim')], status=dict(sounds='placeholder: made in sounds.py'),
             clips=sorted(clips, key=lambda c: c['t']), path=sorted(path, key=lambda c: c['t']), camera=sorted(camera, key=lambda c: c['t']), events=sorted(events, key=lambda c: c['t']),
             emitters=[{'from': 0.1, 'to': 6.4, 'fx': 'bubbles', 'actor': V, 'at': [0, 0.3, -0.2], 'rate': 5, 'size': 0.8}, {'from': 0.4, 'to': 6.4, 'fx': 'bubbles', 'actor': F, 'at': [0.2, 0.3, 0.2], 'rate': 7, 'size': 0.7},
                       {'from': 0, 'to': 5.2, 'fx': 'dustDrift', 'actor': V, 'at': [0, -0.6, 0.6], 'rate': 6, 'size': 1.0, 'color': '#7ff4ff'}], set=pieces)

if __name__ == '__main__':
    raw = open(DATA, encoding='utf8', newline='').read()
    d = json.loads(raw)
    d['scenes']['finn_sea'] = scene
    nl = '\r\n' if '\r\n' in raw else '\n'
    out = json.dumps(d, indent=1 if '\n "' in raw else None, ensure_ascii=False)
    open(DATA, 'w', encoding='utf8', newline='').write(out.replace('\n', nl) + (nl if raw.endswith('\n') else ''))
    print(len(pieces), 'pieces; sounds not there yet:', missing)
