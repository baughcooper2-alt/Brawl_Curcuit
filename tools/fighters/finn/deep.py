"""Finn's ultimate, "Deep Sea Rampage" (the owner's idea, 2026-12-30; third version the same day, at the owner's word: only Finn in it, and a
bite that goes off like a bomb): its cutscene, 10.7 s (data/breakers.json "scenes", finn_sea, played by Runtime/View/BreakerScene.cs):
  python deep.py

His wave (Sim/Engine/Finn.cs) has gone over them all. One shot from there on: they sink past drowned columns until there is no light at all. Blue
spots come in under them. Then he is a streak: through them, out into the black, round, and through them again from somewhere else, six times, each
sooner than the last; the seventh comes from straight below and drives them out of the sea. The camera goes up with them and over, and looks down:
they hang in the night air, a light grows under the water, he bursts out of it brighter and brighter, white by the time he gets to them, and bites.
It goes off: three white flashes (no more than three in a second), and the match is behind the last. All there is to see by is him.
Times in seconds, lengths in Finn's heights: +x is to the right, the camera looks from -z; a turn of -90 (yaw) faces away from it."""
import json
import os
from math import atan2, cos, degrees, exp, hypot, pi, radians, sin, sqrt

DATA = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../BrawlCircuit/Assets/StreamingAssets/data/breakers.json')
F, V = 0, 1
ZIPS = [f / 60 for f in (207, 249, 285, 315, 342, 366)]                     # (these, UP and BITE: moves.py, breaker.sceneHits)
UP, BITE = 411 / 60, 573 / 60
END = 10.7
DARK, SPOTS = 2.3, 2.45                                                     # no light; his spots
SURF, LEAP = UP + 0.42, 8.40                                                # they leave the water; so does he
VY, TOP = 3.4, 13.0                                                         # how high they hang; the surface
OUT = -1.45                                                                 # (his spots put out)

clip = lambda t, a, c, **k: dict(t=round(t, 4), actor=a, clip='Finn_' + c, **k)
state = lambda t, a, s, **k: dict(t=round(t, 4), actor=a, state=s, **k)
key = lambda t, **k: dict(t=round(t, 4), **{q: round(v, 3) if isinstance(v, float) else v for q, v in k.items()})
at = lambda t, a, **k: dict(key(t, **k), actor=a)
sfx = lambda t, s, vol=0.9, **k: dict(t=round(t, 4), actor=F, sfx='finn/' + s, vol=vol, **k)
fx = lambda t, a, kind, p=(0, 0, 0), **k: dict(t=round(t, 4), actor=a, fx=kind, at=list(p), **k)
shake = lambda t, s, d=0.25: dict(t=round(t, 4), actor=V, shake=s, dur=d)
soft = lambda u: (lambda q: q * q * (3 - 2 * q))(min(1, max(0, u)))


def curve(points):
    """A smooth line through (t, value, value, ...): it goes through every point without stopping at any."""
    T = [p[0] for p in points]
    n = len(points)
    def slope(i, k):
        a, b = max(0, i - 1), min(n - 1, i + 1)
        return (points[b][k] - points[a][k]) / (T[b] - T[a]) if 0 < i < n - 1 else 0.0
    def f(t):
        t = min(T[-1], max(T[0], t))
        i = max(j for j in range(n - 1) if T[j] <= t)
        h = T[i + 1] - T[i]
        u = (t - T[i]) / h
        a, b, c, d = 2 * u ** 3 - 3 * u * u + 1, u ** 3 - 2 * u * u + u, 3 * u * u - 2 * u ** 3, u ** 3 - u * u
        return [a * points[i][k] + b * h * slope(i, k) + c * points[i + 1][k] + d * h * slope(i + 1, k) for k in range(1, len(points[0]))]
    return f


def ticks(a, b, step=0.05):
    n = max(1, round((b - a) / step))
    return [a + (b - a) * i / n for i in range(n + 1)]


def heading(f, t, last=None, d=0.02):
    """The way something going along f faces at t, (yaw, pitch), its yaw never jumping a turn."""
    a, b = f(t - d), f(t + d)
    v = [b[i] - a[i] for i in range(3)]
    yaw = degrees(atan2(-v[2], v[0]))
    while last is not None and yaw - last > 180: yaw -= 360
    while last is not None and yaw - last < -180: yaw += 360
    return yaw, degrees(atan2(v[1], hypot(v[0], v[2])))


# --- him: in out of the dark, then through them again and again -------------------------------------------------------------------------------------
def way(az, el): return [cos(radians(az)) * cos(radians(el)), sin(radians(el)), sin(radians(az)) * cos(radians(el))]
# where he comes from each time (round from the right, up): never from close by the camera
FROM = [way(180, -8), way(28, 14), way(165, 38), way(8, -30), way(150, 6), way(35, 42)]
HANG = TOP + 6.6                                                            # where they float, out of the water
KNOCK = 1.15


def hit_at(i): return [0.0, VY, 0.0]


pts = [(SPOTS - 0.05, -7.5, VY - 1.6, 3.4), (2.85, -4.4, VY - 1.4, 1.6), (3.12, -5.4, VY - 0.8, 0.9)]
for i, (t, d) in enumerate(zip(ZIPS, FROM)):
    pts += [(t - 0.13, d[0] * 4.6, VY + d[1] * 4.6, d[2] * 4.6), (t, 0.0, VY, 0.0), (t + 0.13, -d[0] * 4.6, VY - d[1] * 4.6, -d[2] * 3.4)]
    n = [-q for q in d]                                                     # out there he turns, for the next
    e = FROM[i + 1] if i + 1 < len(FROM) else (0.1, -1.0, 0.1)
    m = [n[k] + e[k] for k in range(3)]
    l = max(0.3, sqrt(sum(q * q for q in m)))
    gap = (ZIPS + [UP])[i + 1] - t
    pts.append((t + gap / 2, m[0] / l * 7.2, max(0.8, VY + m[1] / l * 6.0), max(-1.5, m[2] / l * 7.2)))
pts += [(UP - 0.16, 0.05, VY - 5.6, 0.1), (UP, 0.0, VY - 0.3, 0.0), (UP + 0.30, 0.1, TOP - 4.2, 0.0), (UP + 0.62, -2.4, TOP - 2.6, 0.3), (UP + 0.95, -7.0, TOP - 5.0, 0.6), (LEAP - 0.22, -7.2, TOP - 4.0, 0.2),
        (LEAP, -6.0, TOP + 0.1, 0.0), (LEAP + 0.42, -4.3, TOP + 4.2, 0.0), (BITE - 0.28, -2.6, HANG + 0.35, 0.0), (BITE, -0.95, HANG + 0.05, 0.0), (END, -0.75, HANG + 0.1, 0.0)]
him = curve(pts)
lamp = curve([(0, OUT), (SPOTS, OUT), (SPOTS + 0.35, 2.6), (ZIPS[0], 4.6), (UP, 6.0), (UP + 0.9, 4.0), (LEAP - 0.2, 6.0), (LEAP, 8.2), (LEAP + 0.55, 10.0), (BITE - 0.25, 13.0), (BITE, 17.0), (END, 17.0)])
path, yaw = [at(0, F, x=-20, y=0.5, z=10, yaw=0, tilt=0, bank=0, lamp=OUT)], None
for t in ticks(SPOTS - 0.05, END, 1 / 60):
    p = him(t)
    if t < BITE - 0.05: yaw, up = heading(him, t, yaw, 0.012)
    if t > LEAP + 0.1:                                                      # (in the air: at them, levelling out)
        k = soft((t - LEAP - 0.1) / 0.6)
        up, yaw = up * (1 - k) + 6 * k, yaw + (round(yaw / 360) * 360 - yaw) * k
    spin = sum(360 * soft((t - q + 0.17) / 0.34) for q in ZIPS + [UP])
    path.append(at(t, F, x=p[0], y=p[1], z=p[2], yaw=round(yaw, 1), tilt=round(-(1.0 if t > UP - 0.3 else 0.8) * up, 1), bank=round(spin, 1), lamp=lamp(t)[0], ease='linear'))

# --- the one caught: knocked along by each blow, drawn back in; then out of the sea, and hung in the air ----------------------------------------------
sink = curve([(0, -0.3, 10.6, 0.0), (1.1, 0.0, 7.0, 0.0), (DARK, 0.0, VY + 0.6, 0.0), (ZIPS[0], 0.0, VY, 0.0), (UP, 0.0, VY, 0.0)])
rise = curve([(UP, 0.0, VY, 0.0), (UP + 0.10, 0.0, VY + 2.4, 0.0), (SURF, 0.0, TOP, 0.0), (SURF + 0.45, 0.05, HANG - 1.6, 0.0), (SURF + 0.95, 0.0, HANG - 0.05, 0.0), (BITE, 0.0, HANG, 0.0), (END, 0.0, HANG, 0.0)])
def them(t):
    if t > UP: return rise(t)
    p = sink(t)
    for h, d in zip(ZIPS, FROM):
        if t > h:
            s = t - h
            e = (1 - exp(-s * 26)) * exp(-s * 5.5) * KNOCK * 1.5             # out at once, and back before the next
            p = [p[i] - d[i] * e for i in range(3)]
    return p
turning = curve([(0, -40.0), (1.1, 60.0), (DARK, 150.0), (ZIPS[0], 190.0)] + [(t, 190.0 + 170 * (i + 1)) for i, t in enumerate(ZIPS[1:])] + [(UP, 1230.0), (SURF, 1560.0), (SURF + 0.9, 1800.0), (BITE, 1870.0), (END, 1880.0)])
for t in ticks(0, END, 0.025):
    p = them(t)
    path.append(at(t, V, x=p[0], y=p[1], z=p[2], tilt=round(turning(t)[0], 1), ease='linear'))
path += [at(0, V, yaw=160, sx=1.0, sy=1.0)]
for t, k in [(q, .55 + .08 * i) for i, q in enumerate(ZIPS)] + [(UP, 1.1), (BITE, 1.0)]:
    path += [at(t - 0.02, V, sx=1.0, sy=1.0), at(t, V, sx=1 + .30 * k, sy=1 - .34 * k, ease='linear'), at(t + 0.09, V, sx=1 - .16 * k, sy=1 + .22 * k, ease='out'), at(t + 0.20, V, sx=1.0, sy=1.0)]

clips = [clip(0, F, 'SwimFast', loop=True), clip(LEAP - 0.1, F, 'SwimFast', loop=True, fade=6, speed=0.8), clip(BITE - 0.57, F, 'ForwardAir', fade=8, speed=0.35), state(0, V, 'tumble')]
for t in ZIPS: clips.append(state(t, V, 'hitAir', fade=2))
clips += [state(UP, V, 'launch', fade=2), state(SURF + 0.5, V, 'tumble', fade=16), state(BITE, V, 'hitAir', fade=1)]

# --- the place ---------------------------------------------------------------------------------------------------------------------------------
pieces = []
def put(model, keys, on=None, size=(1, 1, 1), **kw):
    pieces.append({q: v for q, v in dict(model='finn_' + model if model else None, on=on, size=list(size), keys=keys, **kw).items() if v is not None})


still = lambda **k: [dict(t=0, **k)]
SEEN = (0, SPOTS - 0.1)                                                     # nothing of the place shows in the dark, not even by him
for i in range(-3, 4):
    put('seabed_dark', still(x=6 * i, y=0.0, z=2.0), SEEN, (1, 1, 1.6))
put('ruins', still(x=0.4, y=-0.1, z=2.6), SEEN)
put('ruins', still(x=2.0, y=-0.6, z=9.5, yaw=172), SEEN, (1.5, 1.6, 1.2))
for q, (x, z, s, y) in enumerate(((-7.8, 2.6, 2.0, 0), (-4.9, 5.8, 2.6, 40), (-1.4, 4.2, 1.6, 100), (2.4, 6.4, 2.8, 170), (5.4, 3.0, 1.8, 220), (8.2, 5.8, 2.6, 30))):
    put('kelp_dark', [key(0.45 * k, x=x, y=0.1, z=z, yaw=y, roll=4.5 * sin(1.1 * k + q), pitch=2.5 * cos(0.9 * k + q)) for k in range(0, 7)], SEEN, (s, s, s))
for i in range(6):                                                          # the last of the daylight, going
    put('rays', [key(k * 0.55, x=-7.0 + 2.9 * i + 0.25 * sin(k * 1.7 + i), y=12.6, z=5.0 - 0.9 * (i % 2), yaw=6 * sin(k + i), sy=[1.0, 0.95, 0.8, 0.5, 0.05][k], sx=[1.0, 0.8, 0.5, 0.22, 0.02][k]) for k in range(5)], [0, 2.2], (1.2, 2.4, 1.2))
put(None, still(x=0, y=TOP, z=4), [0, 1.30], (60, 1, 40), water='top')

# what he leaves in the water behind him, each time through
for t, d in zip(ZIPS, FROM):
    y, r = degrees(atan2(d[2], -d[0])), degrees(atan2(-d[1], hypot(d[0], d[2])))
    k = lambda s: dict(x=-d[0] * s, y=VY - d[1] * s, z=-d[2] * s)
    put('dash', [key(t - 0.16, yaw=y, roll=r, sx=0.3, sy=0.4, sz=0.4, **k(-4.5), ease='in'), key(t, yaw=y, roll=r, sx=1.5, sy=0.7, sz=0.7, **k(-0.2), ease='linear'), key(t + 0.14, yaw=y, roll=r, sx=2.0, sy=0.7, sz=0.7, **k(4.6)), key(t + 0.32, yaw=y, roll=r, sx=0.5, sy=0.05, sz=0.05, **k(8.0))], [t - 0.16, t + 0.32], (1.3, 0.9, 0.9))
put('dash', [key(UP - 0.18, x=0, y=VY - 5, z=0, roll=90, sx=0.3, sy=0.4, sz=0.4, ease='in'), key(UP, y=VY - 0.4, sx=1.7, sy=0.8, sz=0.8, ease='linear'), key(SURF, y=TOP - 1.5, sx=2.4), key(SURF + 0.12, y=TOP - 1.0, sx=0.4, sy=0.1, sz=0.1)], [UP - 0.18, SURF + 0.12], (1.4, 1.0, 1.0))

# the top of the sea, from above; what they, and then he, throw up coming through it
put('sea', [key(SURF - 0.3 + 0.5 * k, x=0.25 * sin(k), y=TOP - 0.25 + 0.06 * sin(1.7 * k), z=0.2 * cos(k)) for k in range(9)], [SURF - 0.02, END + 0.5])
for x, a, b, w in ((0.0, SURF, SURF + 0.75, 1.5), (-6.0, LEAP, LEAP + 0.75, 1.9)):
    put(None, [key(a - 0.02, x=x, y=TOP - 0.6, z=0, roll=90, sx=0.05, sy=0.5, sz=0.5, ease='out'), key(a + 0.26, sx=1.0, sy=1.0, sz=1.0), key(b, sx=0.05, sy=1.5, sz=1.5, ease='in')], [a - 0.02, b], (4.2, w, w), water='geyser', color='#2a6fe0')

# his light: on the water over him before he comes; behind him, growing, as he goes up; and going off
turn = lambda t, r: round(t * r % 360 if False else t * r, 1)
def light(model, t0, t1, where, big, rate):
    ks = [key(t, yaw=turn(t, rate), sx=big(t), sy=1.0, sz=big(t), ease='linear', **dict(zip('xyz', where(t)))) for t in ticks(t0, t1, 0.05)]
    put(model, ks, [t0, t1])
light('halo', LEAP - 0.60, LEAP + 0.25, lambda t: (-6.0, TOP + 0.30, 0.0), lambda t: 0.1 + 2.2 * soft((t - LEAP + 0.60) / 0.6) * (1 - 0.95 * soft((t - LEAP) / 0.25)), 60)
throb = lambda t: 1 + 0.10 * sin(2 * pi * 2.5 * (t - LEAP))                 # (slowly: it is not to flicker)
behind = lambda t: (lambda p: (p[0], p[1] - 0.75, p[2]))(him(t))
grow = lambda t: soft((t - LEAP) / (BITE - LEAP)) ** 1.4
light('halo', LEAP, BITE, behind, lambda t: (0.7 + 2.9 * grow(t)) * throb(t), 70)
light('halo2', LEAP + 0.25, BITE, lambda t: (lambda p: (p[0], p[1] + 0.06, p[2]))(behind(t)), lambda t: (0.2 + 1.9 * grow(t)) * throb(t), -95)
light('halo', BITE, END + 0.5, lambda t: (-0.5, HANG - 1.0, 0.0), lambda t: 6 + 16 * soft((t - BITE) / 0.7), 40)
light('halo2', BITE, END + 0.5, lambda t: (-0.5, HANG - 0.9, 0.0), lambda t: 4.5 + 13 * soft((t - BITE) / 0.6), -60)

# --- the camera: one line, from the wave to the bite; at the end from over their heads ------------------------------------------------------------------
#                 t     from: x     y         z     at: x    y         z    fov   roll
shot = curve([(0.00,  0.9, 8.6, -3.0,  -0.3, 10.7, 0.0, 52.0, -10.0),
              (0.70,  0.8, 6.9, -3.6,   0.0, 8.6, 0.0, 50.0, -4.0),
              (1.40, -0.9, 4.2, -5.6,   0.1, 5.9, 0.3, 50.0, 2.0),
              (2.10, -1.4, 4.3, -4.8,   0.0, 4.3, 0.3, 48.0, 2.0),
              (2.75, -1.3, 4.7, -3.4,  -0.6, VY - 0.1, 0.0, 47.0, -2.0),
              (3.45, -0.4, 4.2, -3.5,   0.1, VY + 0.25, 0.0, 47.0, -3.0),
              (4.30,  0.7, 3.9, -3.4,   0.0, VY + 0.25, 0.0, 47.0, 3.0),
              (5.20,  1.0, 3.2, -3.3,   0.0, VY + 0.25, 0.0, 48.0, 5.0),
              (6.10,  0.2, 2.7, -3.5,   0.0, VY + 0.3, 0.0, 50.0, 0.0),
              (UP,   -0.2, 2.8, -4.2,   0.0, VY + 0.9, 0.0, 54.0, -2.0),
              (SURF,  -0.3, 10.0, -5.2,   0.0, TOP - 0.1, 0.0, 56.0, 0.0),
              (SURF + 0.45, -0.6, TOP + 8.5, -5.2, -0.2, HANG - 1.3, 0.0, 52.0, 0.0),
              (SURF + 0.95, -1.4, TOP + 12.6, -2.8, -1.4, HANG - 1.0, 0.0, 50.0, 0.0),
              (LEAP + 0.10, -2.7, TOP + 13.0, -2.0, -2.8, HANG - 1.5, 0.0, 52.0, 0.0),
              (LEAP + 0.60, -1.8, TOP + 11.8, -1.8, -1.9, HANG, 0.0, 48.0, 0.0),
              (BITE - 0.25, -0.9, TOP + 10.4, -1.5, -0.9, HANG + 0.2, 0.0, 44.0, 0.0),
              (BITE, -0.45, TOP + 9.9, -1.4, -0.45, HANG + 0.2, 0.0, 42.0, 0.0),
              (BITE + 0.12, -0.45, TOP + 10.8, -1.5, -0.45, HANG + 0.2, 0.0, 50.0, 0.0),
              (END, -0.45, TOP + 12.5, -1.7, -0.45, HANG + 0.2, 0.0, 55.0, 0.0)])
camera = [key(t, **dict(zip(('x', 'y', 'z', 'tx', 'ty', 'tz', 'fov', 'roll'), shot(t))), ease='linear') for t in ticks(0, END, 0.05)]

# --- sound and water ----------------------------------------------------------------------------------------------------------------------------
blow = lambda t, k: [fx(t, V, 'ring', (0, 0.4, -0.3), color='#2a7cff', size=1.2 + 1.2 * k), fx(t, V, 'bubbles', (0, 0.4, -0.3), count=round(8 + 14 * k)), shake(t, 1.6 + 2.6 * k, 0.12 + 0.16 * k)]
events = [sfx(0, 'under', 1.0), fx(0.02, V, 'bubbles', (0, 0.4, -0.3), count=26), shake(0, 1.2, 0.8), sfx(1.6, 'under', 1.0, pitch=0.6),
          sfx(SPOTS + 0.05, 'twinkle', 0.7, pitch=0.6), sfx(SPOTS + 0.35, 'giggle', 0.6, pitch=0.85)]
for i, t in enumerate(ZIPS):
    events += [sfx(t - 0.20, 'spin', 0.7, pitch=1.0 + 0.09 * i), sfx(t, ('bonk', 'slam')[i % 2], 1.0, pitch=0.95 + 0.06 * i), sfx(t, ('wet_1', 'wet_2')[i % 2], 0.8, pitch=0.9), *blow(t, 0.25 + 0.09 * i)]
events += [sfx(UP - 0.40, 'charge', 0.9), sfx(UP, 'slam', 1.0, pitch=0.75), sfx(UP, 'blast', 0.8), *blow(UP, 1.0), sfx(SURF, 'geyser', 1.0), shake(SURF, 2.6, 0.4),
           sfx(LEAP - 0.55, 'under', 0.9, pitch=1.2), sfx(LEAP, 'erupt', 1.0), shake(LEAP, 2.4, 0.4), sfx(LEAP + 0.1, 'fill', 1.0, pitch=0.8), sfx(LEAP + 0.6, 'charge', 1.0, pitch=1.3),
           sfx(BITE - 0.03, 'chomp', 1.0, pitch=0.8), sfx(BITE, 'burst', 1.0, pitch=0.7), sfx(BITE + 0.02, 'blast', 1.0, pitch=0.8), sfx(BITE + 0.36, 'erupt', 0.9, pitch=0.7), shake(BITE, 5.0, 0.9)]
for t, x in ((SURF, 0.0), (LEAP, -6.0)):
    events += [fx(t + 0.05 * i, F if x else V, 'spray', ((0.6, -0.7, 0.2)[i % 3], -0.3, (0.5, -0.2, -0.6)[i % 3]), size=1.8) for i in range(4)]

dim = [[0, 1, 0.6], [0.9, 0.85, 0.6], [DARK, 0.0, 0.0], [SURF, 0.0, 0.0], [SURF + 0.35, 0.20, 0.25], [LEAP, 0.12, 0.2], [END, 0.12, 0.2]]
white = [[BITE, 0.40], [BITE + 0.40, 0.40], [BITE + 0.80, 1.4]]

USED = {os.path.splitext(q)[0] for q in os.listdir(os.path.join(os.path.dirname(DATA), '../sounds/finn'))}
missing = sorted({e['sfx'][5:] for e in events if 'sfx' in e} - USED)

scene = dict(title='Deep Sea Rampage', end=END, bg='#052a5c', wash=True, light=dict(sun='#bfe4ff', power=0.85, pitch=62, yaw=-20, sky='#4f8fd0', mid='#2c5a9c', ground='#10284e', rim='#58b8ff', rimAmt=0.8), dim=[[round(q, 3) for q in k] for k in dim],
             glow=dict(color='#3f94ff', reach=5.2, power=2.2), silent=[0, END], hud=[ZIPS[0] - 0.15, BITE + 0.15], white=[[round(q, 3) for q in k] for k in white], actors=[dict(char='victim')], status=dict(sounds='placeholder: made in sounds.py'),
             clips=sorted(clips, key=lambda c: c['t']), path=sorted(path, key=lambda c: c['t']), camera=camera, events=sorted(events, key=lambda c: c['t']),
             emitters=[{'from': 0.0, 'to': 1.9, 'fx': 'bubbles', 'actor': V, 'at': [0, 0.3, -0.2], 'rate': 12, 'size': 0.9}], set=pieces)

if __name__ == '__main__':
    raw = open(DATA, encoding='utf8', newline='').read()
    d = json.loads(raw)
    d['scenes']['finn_sea'] = scene
    nl = '\r\n' if '\r\n' in raw else '\n'
    out = json.dumps(d, indent=1 if '\n "' in raw else None, ensure_ascii=False)
    open(DATA, 'w', encoding='utf8', newline='').write(out.replace('\n', nl) + (nl if raw.endswith('\n') else ''))
    print(len(pieces), 'pieces; sounds not there yet:', missing)
