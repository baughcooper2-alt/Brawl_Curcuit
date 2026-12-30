"""Finn's ultimate, "Deep Sea Rampage" (the owner's idea, 2026-12-30; remade the same day at the owner's word: no cuts, a black sea lit by
him alone, the animals one after another): its cutscene, 11.2 s (data/breakers.json "scenes", finn_sea, played by Runtime/View/BreakerScene.cs):
  python deep.py

His wave (Sim/Engine/Finn.cs) has gone over them all. One shot from there on: they sink past drowned columns until there is no light at all; blue
spots come gliding in under them, and round. The water starts to turn with him. Out of the black, into the turning water, comes a jellyfish; it
swings round, hits them and is carried off; then a swordfish, an octopus, a hammerhead, each faster, the whirl each time bigger. Then he goes wide,
turns, and comes straight through them; and the sea throws everybody out. All there is to see by is him: what is near him shows (scene "glow").
Times in seconds, lengths in Finn's heights: +x is to the right, the camera looks from -z; a turn of -90 (yaw) faces away from it."""
import json
import os
from math import atan2, cos, degrees, exp, hypot, pi, sin

DATA = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../BrawlCircuit/Assets/StreamingAssets/data/breakers.json')
F, V = 0, 1
JELLY, SWORD, OCTO, HAMMER, CHARGE, UP = HITS = [f / 60 for f in (270, 333, 396, 459, 561, 609)]    # (moves.py, breaker.sceneHits)
END = 11.2
DARK, SPOTS, RING, WIDE = 2.3, 2.45, 3.5, 7.95                              # no light; his spots; he starts round them; he leaves the ring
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


# --- him: in out of the dark, round and round, wide, and through ------------------------------------------------------------------------------
W0, TURN = -pi / 2, 2 * pi * 5 + pi                                         # (round from in front of them, five times and a half: off to the left at the end of it)
def angle(t):
    u = (t - RING) / (WIDE - RING)
    return W0 + TURN * (0.40 * u + 0.60 * u * u)
def ring(t):
    a, r = angle(t), 1.95 + 0.25 * sin((t - RING) * 1.7)
    return [r * cos(a), VY - 0.35 + 0.65 * sin((t - RING) * 2.1), r * sin(a)]
r0, r1 = ring(RING), ring(WIDE)
into = curve([(SPOTS - 0.05, -7.5, VY - 1.6, 3.2), (2.85, -4.2, VY - 1.2, 1.2), (3.20, -2.0, VY - 0.7, -1.2), (RING, *r0), (RING + 0.12, *ring(RING + 0.12))])
away = curve([(WIDE - 0.08, *ring(WIDE - 0.08)), (WIDE, *r1), (WIDE + 0.32, -3.9, VY + 0.35, 2.3), (WIDE + 0.62, -7.0, VY + 0.4, 1.7), (WIDE + 0.86, -8.4, VY + 0.2, 0.5), (WIDE + 1.05, -7.9, VY, -0.1), (CHARGE - 0.15, -4.8, VY - 0.05, -0.1), (CHARGE, -0.5, VY, 0.0), (CHARGE + 0.18, 6.5, VY + 0.1, 0.1), (CHARGE + 0.4, 14.0, VY + 0.5, 0.6)])
him = lambda t: into(t) if t < RING else ring(t) if t < WIDE else away(t)
lamp = curve([(0, OUT), (SPOTS, OUT), (SPOTS + 0.35, 2.6), (RING, 2.6), (WIDE, 3.2), (CHARGE - 0.35, 3.4), (CHARGE, 4.2), (CHARGE + 0.4, 3.0)])
path, yaw = [at(0, F, x=-20, y=0.5, z=10, yaw=0, tilt=0, bank=0, lamp=OUT)], None
for t in ticks(SPOTS - 0.05, CHARGE + 0.4, 0.035):
    p = him(t)
    yaw, up = heading(him, t, yaw)
    path.append(at(t, F, x=p[0], y=p[1], z=p[2], yaw=round(yaw, 1), tilt=round(-0.7 * up, 1), bank=round(20 * soft((t - RING) / 0.4) * (1 - soft((t - WIDE) / 0.4)) + 360 * soft((t - CHARGE + 0.2) / 0.5), 1), lamp=lamp(t)[0], ease='linear'))
path += [at(UP - 0.10, F, x=3.0, y=-5.0, z=-3.0, yaw=round(yaw / 360) * 360, tilt=-90, bank=360, lamp=1.0), at(UP + 0.15, F, x=2.2, y=0.4, z=-3.0, ease='linear'), at(UP + 0.62, F, x=1.9, y=6.6, z=-3.0, ease='in'), at(END, F, x=1.9, y=TOP + 1, z=-3.0, ease='linear')]

# --- the one caught: hung in the water, knocked one way by each blow and drawn back in ---------------------------------------------------------
KNOCK = {JELLY: (0.75, 0.55, 0.25), SWORD: (-0.85, -0.35, 0.30), OCTO: (0.90, 0.45, 0.35), HAMMER: (-1.15, 0.75, 0.40)}
sink = curve([(0, -0.3, 10.6, 0.0), (1.1, 0.0, 7.0, 0.0), (DARK, 0.0, VY + 0.6, 0.0), (RING, 0.0, VY, 0.0), (CHARGE, 0.0, VY, 0.0)])
def them(t):
    p = sink(t)
    for h, k in KNOCK.items():
        if t > h:
            s = t - h
            e = (1 - exp(-s * 14)) * exp(-s * 2.6) * 1.35                    # out at once, back slowly
            p = [p[i] + k[i] * e for i in range(3)]
    w = soft((t - RING) / 2) * 0.22                                          # (carried round a little by the water)
    return [p[0] + w * cos(angle(min(t, WIDE)) * 0.4), p[1], p[2] + w * sin(angle(min(t, WIDE)) * 0.4)]
turning = curve([(0, -40.0), (1.1, 60.0), (DARK, 150.0), (RING, 190.0), (JELLY, 230.0), (SWORD, 420.0), (OCTO, 660.0), (HAMMER, 940.0), (CHARGE - 0.4, 1260.0), (CHARGE, 1300.0)])
for t in ticks(0, CHARGE - 0.01):
    p = them(t)
    path.append(at(t, V, x=p[0], y=p[1], z=p[2], tilt=round(turning(t)[0], 1), ease='linear'))
path += [at(0, V, yaw=160, sx=1.0, sy=1.0), at(CHARGE + 0.16, V, x=1.9, y=VY + 0.4, z=0, tilt=1560, ease='out'), at(UP - 0.02, V, x=3.0, y=VY + 0.1, z=-1.6, tilt=1720), at(UP + 0.62, V, x=3.2, y=8.8, z=-2.7, tilt=2300, ease='in'), at(END, V, x=3.2, y=TOP + 2, z=-2.7, tilt=2900, ease='linear')]
for t, k in ((JELLY, .6), (SWORD, .7), (OCTO, .8), (HAMMER, 1.0), (CHARGE, 1.1), (UP, .6)):
    path += [at(t - 0.02, V, sx=1.0, sy=1.0), at(t, V, sx=1 + .30 * k, sy=1 - .34 * k, ease='linear'), at(t + 0.10, V, sx=1 - .16 * k, sy=1 + .22 * k, ease='out'), at(t + 0.24, V, sx=1.0, sy=1.0)]

clips = [clip(0, F, 'SwimFast', loop=True), clip(WIDE + 0.1, F, 'Swim', loop=True, fade=12), clip(CHARGE - 0.42, F, 'SwimFast', loop=True, fade=10, speed=1.6), state(0, V, 'tumble')]
for t in (JELLY, SWORD, OCTO, HAMMER):
    clips += [state(t, V, 'hitAir', fade=2), state(t + 0.50, V, 'tumble', fade=14)]
clips += [state(CHARGE, V, 'launch', fade=2), state(CHARGE + 0.45, V, 'tumble', fade=12), state(UP, V, 'launch', fade=6)]

# --- the place ---------------------------------------------------------------------------------------------------------------------------------
pieces = []
def put(model, keys, on=None, size=(1, 1, 1), **kw):
    pieces.append({q: v for q, v in dict(model='finn_' + model if model else None, on=on, size=list(size), keys=keys, **kw).items() if v is not None})


still = lambda **k: [dict(t=0, **k)]
LIT = ((0, SPOTS - 0.1), (CHARGE + 0.30, END))                              # nothing of the place shows in the dark, not even by him
for lit in LIT:
    for i in range(-3, 4):
        put('seabed_dark', still(x=6 * i, y=0.0, z=2.0), lit, (1, 1, 1.6))
    put('ruins', still(x=0.4, y=-0.1, z=2.6), lit)
    put('ruins', still(x=2.0, y=-0.6, z=9.5, yaw=172), lit, (1.5, 1.6, 1.2))
    for q, (x, z, s, y) in enumerate(((-7.8, 2.6, 2.0, 0), (-4.9, 5.8, 2.6, 40), (-1.4, 4.2, 1.6, 100), (2.4, 6.4, 2.8, 170), (5.4, 3.0, 1.8, 220), (8.2, 5.8, 2.6, 30))):
        put('kelp_dark', [key(0.45 * k, x=x, y=0.1, z=z, yaw=y, roll=4.5 * sin(1.1 * k + q), pitch=2.5 * cos(0.9 * k + q)) for k in range(0, 26)], lit, (s, s, s))
for i in range(6):                                                          # the last of the daylight, going
    put('rays', [key(k * 0.55, x=-7.0 + 2.9 * i + 0.25 * sin(k * 1.7 + i), y=12.6, z=5.0 - 0.9 * (i % 2), yaw=6 * sin(k + i), sy=[1.0, 0.95, 0.8, 0.5, 0.05][k], sx=[1.0, 0.8, 0.5, 0.22, 0.02][k]) for k in range(5)], [0, 2.2], (1.2, 2.4, 1.2))
put(None, still(x=0, y=TOP, z=4), [0, 1.30], (60, 1, 40), water='top')
put(None, still(x=0, y=TOP, z=4), [UP + 0.3, END], (60, 1, 40), water='top')

# the water he turns: his own blue in it, a ring more with every blow
GONE = WIDE + 0.75
for model, t0, r, h, y, rate in (('currents', RING + 0.35, 1.5, 1.4, 0.4, 1.0), ('currents2', JELLY + 0.05, 2.0, 2.2, 0.0, 0.9), ('currents', SWORD + 0.05, 1.25, 2.8, -0.2, 1.15), ('currents2', OCTO + 0.05, 2.6, 3.2, -0.4, 0.85), ('currents', HAMMER + 0.05, 3.1, 3.8, -0.6, 0.8)):
    ks = []
    for t in ticks(t0, GONE, 0.12):
        g, w = soft((t - t0) / 0.7), soft((t - WIDE) / (GONE - WIDE))
        spin = degrees(angle(min(t, WIDE)) - angle(t0)) + max(0, t - WIDE) * 900
        ks.append(key(t, x=0.0, y=VY - 1.1 + y, z=0.0, yaw=round(-spin * rate, 1), sx=0.25 + 0.75 * g + 0.8 * w, sy=(0.3 + 0.7 * g) * (1 - 0.97 * w), sz=0.25 + 0.75 * g + 0.8 * w, ease='linear'))
    put(model, ks, [t0, GONE], (r, h, r))
put(None, [key(t, x=0, y=VY - 2.7, z=0, yaw=round(-degrees(angle(min(t, WIDE))) * 0.5, 1), sx=0.15 + 0.95 * soft((t - JELLY) / 3) + 0.7 * soft((t - WIDE) / 0.75), sy=(0.1 + 0.95 * soft((t - JELLY) / 2.6)) * (1 - 0.98 * soft((t - WIDE) / 0.75)), sz=0.15 + 0.95 * soft((t - JELLY) / 3) + 0.7 * soft((t - WIDE) / 0.75), ease='linear') for t in ticks(JELLY, GONE, 0.12)], [JELLY, GONE], (3.0, 4.8, 3.0), water='funnel', color='#123f9a')

# --- the animals: each jumps into the turning water, swings round with it, hits, and is carried off before the next one comes ------------------------
def visitor(model, hit, size, reach, side, high, before=0.85, after=0.75, nose=1.0, wag=6.0, turns=0.40, off=0.06, roll=None, pulse=0.0):
    """side: the angle it hits from; it comes round with the water by `turns` of a circle, and goes off by `off` of one: never
    between them and the camera."""
    v = them(hit)
    def f(t):
        s = t - hit
        u = min(1, -s / before) if s < 0 else min(1, s / after)
        r = nose + (reach - nose) * (u ** 1.7 if s < 0 else u ** 1.25)
        a = side + (-turns * 2 * pi * u ** 0.9 if s < 0 else off * 2 * pi * u ** 0.9)
        return [v[0] + r * cos(a), v[1] + 0.35 + high * u * (1 if s < 0 else -0.6), v[2] + r * sin(a)]
    ks, last = [], None
    for t in ticks(hit - before, hit + after, 0.045):
        p, s = f(t), (t - hit)
        y, up = heading(f, t, last)
        last = y
        # it turns in at them for the blow
        q = degrees(atan2(-(v[2] - p[2]), v[0] - p[0]))
        while q - y > 180: q -= 360
        while q - y < -180: q += 360
        m = exp(-(s / 0.16) ** 2)
        e = pulse * sin(t * 13)
        ks.append(key(t, x=p[0], y=p[1], z=p[2], yaw=round(y + (q - y) * m + wag * sin(t * 21) * (1 - m), 1), roll=round((up * 0.8 if roll is None else roll(s)), 1), sx=1 + e, sy=1 - e, sz=1 + e, ease='linear'))
    put(model, ks, [hit - before, hit + after], (size, size, size))
visitor('jelly', JELLY, 1.55, 6.5, pi * 0.95, -1.8, nose=0.75, wag=0, pulse=0.13, roll=lambda s: -70 * exp(-((s + 0.02) / 0.22) ** 2))
visitor('swordfish', SWORD, 1.25, 8.0, pi * 0.04, 1.5, nose=1.35, turns=0.14, off=0.36)
visitor('octopus', OCTO, 1.05, 7.0, pi * 0.92, -1.6, nose=1.15, wag=3, roll=lambda s: 200 * s)
visitor('hammerhead', HAMMER, 1.45, 9.0, pi * 0.03, -1.4, nose=1.75, turns=0.13, off=0.34)

# what he leaves behind him in the water, coming through
put('dash', [key(CHARGE - 0.26, x=-7.5, y=VY + 0.3, z=0, sx=0.2, sy=0.5, sz=0.5, ease='in'), key(CHARGE, x=-1.2, sx=1.6, sy=1.0, sz=1.0, ease='linear'), key(CHARGE + 0.18, x=7.0, sx=2.4), key(CHARGE + 0.45, x=16, sx=3.0, sy=1.3, sz=1.3)], [CHARGE - 0.26, CHARGE + 0.45], (1.6, 1.1, 1.1))

# the sea throwing them out
for wide, a, b in ((3.0, 0.0, 1.0), (1.9, 0.05, 1.12)):
    put(None, [key(UP - 0.30 + a, x=3.0, y=-0.6, z=0.1 - a, roll=90, sx=0.02, sy=0.4, sz=0.4, ease='in'), key(UP + a, sx=0.26 * b, sy=1.0, sz=1.0, ease='linear'), key(UP + 0.62, sx=0.84 * b), key(END, sx=1.35 * b, sy=1.3, sz=1.3)], [UP - 0.30 + a, END], (TOP, wide, wide), water='geyser')

# --- the camera: one line, from the wave to the geyser -------------------------------------------------------------------------------------------
#                 t     from: x     y         z     at: x    y         z    fov   roll
shot = curve([(0.00,  0.9, 8.6, -3.0,  -0.3, 10.7, 0.0, 52.0, -10.0),
              (0.70,  0.8, 6.9, -3.6,   0.0, 8.6, 0.0, 50.0, -4.0),
              (1.40, -0.9, 4.2, -5.6,   0.1, 5.9, 0.3, 50.0, 2.0),
              (2.10, -1.6, 4.3, -5.2,   0.0, 4.3, 0.3, 48.0, 2.0),
              (2.75, -1.9, 5.6, -3.9,  -0.9, VY - 0.3, 0.0, 46.0, -2.0),
              (3.40, -0.5, 5.2, -3.7,  -0.1, VY, 0.0, 47.0, -4.0),
              (4.40,  1.0, 4.4, -3.9,   0.1, VY + 0.3, 0.0, 50.0, 1.0),
              (5.55,  2.0, 4.1, -3.7,   0.1, VY + 0.3, 0.0, 51.0, 5.0),
              (6.60,  1.0, 4.6, -4.1,   0.0, VY + 0.3, 0.0, 53.0, -2.0),
              (7.60, -0.7, 4.4, -4.5,   0.0, VY + 0.4, 0.0, 54.0, -4.0),
              (8.25, -2.2, 4.8, -5.8,  -1.6, VY + 0.4, 0.4, 52.0, 0.0),
              (8.80, -3.6, 4.6, -5.4,  -4.6, VY + 0.4, 0.3, 50.0, 3.0),
              (9.12, -2.4, 4.0, -5.7,  -3.0, VY + 0.4, 0.0, 52.0, 0.0),
              (CHARGE,  0.4, 3.4, -5.8,  0.5, VY + 0.4, 0.0, 53.0, -3.0),
              (9.75,  2.0, 2.4, -7.0,   2.4, VY + 0.3, 0.0, 53.0, 0.0),
              (UP + 0.05,  2.2, 1.9, -7.9,   2.9, 3.9, 0.0, 56.0, 2.0),
              (UP + 0.62,  1.7, 6.2, -7.7,   2.8, 8.6, 0.0, 58.0, -2.0),
              (END,  1.4, 10.4, -7.6,   2.8, TOP + 1.2, 0.0, 60.0, -5.0)])
camera = [key(t, **dict(zip(('x', 'y', 'z', 'tx', 'ty', 'tz', 'fov', 'roll'), shot(t))), ease='linear') for t in ticks(0, END, 0.07)]

# --- sound and water ----------------------------------------------------------------------------------------------------------------------------
blow = lambda t, k: [fx(t, V, 'ring', (0, 0.4, -0.3), color='#2a7cff', size=1.2 + 1.2 * k), fx(t, V, 'bubbles', (0, 0.4, -0.3), count=round(8 + 14 * k)), shake(t, 1.6 + 2.6 * k, 0.2 + 0.2 * k)]
events = [sfx(0, 'under', 1.0), fx(0.02, V, 'bubbles', (0, 0.4, -0.3), count=26), shake(0, 1.2, 0.8), sfx(1.6, 'under', 1.0, pitch=0.6),
          sfx(SPOTS + 0.05, 'twinkle', 0.7, pitch=0.6), sfx(SPOTS + 0.35, 'giggle', 0.6, pitch=0.85), sfx(RING, 'current', 0.8), sfx(JELLY + 0.05, 'whirl', 0.6, pitch=0.8), sfx(SWORD + 0.05, 'whirl', 0.75, pitch=0.95), sfx(OCTO + 0.05, 'whirl', 0.9, pitch=1.1), sfx(HAMMER + 0.05, 'whirl', 1.0, pitch=1.25),
          sfx(JELLY - 0.5, 'bubble', 0.8, pitch=0.7), sfx(JELLY, 'boing', 0.9, pitch=0.8), sfx(JELLY, 'wet_1', 1.0), *blow(JELLY, 0.2),
          sfx(SWORD - 0.3, 'spin', 0.8, pitch=1.2), sfx(SWORD, 'bonk', 1.0, pitch=1.1), sfx(SWORD, 'peck', 0.9), *blow(SWORD, 0.4),
          sfx(OCTO - 0.5, 'huff', 0.7, pitch=0.6), sfx(OCTO, 'flop', 1.0, pitch=0.8), sfx(OCTO + 0.04, 'wet_2', 1.0, pitch=0.8), *blow(OCTO, 0.5),
          sfx(HAMMER - 0.5, 'under', 0.9, pitch=0.8), sfx(HAMMER, 'slam', 1.0, pitch=0.8), sfx(HAMMER, 'bonk', 0.9, pitch=0.7), *blow(HAMMER, 0.8),
          sfx(WIDE + 0.1, 'under', 0.8, pitch=0.5), sfx(WIDE + 0.6, 'charge', 1.0), sfx(CHARGE - 0.30, 'current', 1.0, pitch=1.3), sfx(CHARGE, 'slam', 1.0, pitch=0.8), sfx(CHARGE, 'blast', 1.0), *blow(CHARGE, 1.0), fx(CHARGE + 0.05, V, 'ring', (0, 0.4, -0.3), color='#7fdcff', size=4.0),
          sfx(UP - 0.45, 'under', 1.0, pitch=0.8), shake(UP - 0.45, 1.4, 0.4), sfx(UP - 0.08, 'geyser', 1.0, pitch=0.8), sfx(UP, 'erupt', 1.0), shake(UP, 3.4, 0.9), sfx(UP + 0.4, 'giggle', 1.0)]
events += [fx(UP + 0.09 * i, V, 'spray', ((1.0, -1.1, 0.4, -0.5)[i % 4], -0.4, -0.6), size=2.2) for i in range(9)]

dim = [[0, 1, 0.6], [0.9, 0.85, 0.6], [DARK, 0.0, 0.0], [CHARGE + 0.12, 0.0, 0.0], [UP - 0.05, 0.55, 0.5], [UP + 0.35, 1.0, 0.7]]

USED = {os.path.splitext(q)[0] for q in os.listdir(os.path.join(os.path.dirname(DATA), '../sounds/finn'))}
missing = sorted({e['sfx'][5:] for e in events if 'sfx' in e} - USED)

scene = dict(title='Deep Sea Rampage', end=END, bg='#052a5c', wash=True, light=dict(sun='#bfe4ff', power=0.85, pitch=62, yaw=-20, sky='#4f8fd0', mid='#2c5a9c', ground='#10284e', rim='#58b8ff', rimAmt=0.8), dim=[[round(q, 3) for q in k] for k in dim],
             glow=dict(color='#3f94ff', reach=5.2, power=2.6), silent=[0, END], hud=[JELLY - 0.15, END - 0.4], actors=[dict(char='victim')], status=dict(sounds='placeholder: made in sounds.py'),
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
