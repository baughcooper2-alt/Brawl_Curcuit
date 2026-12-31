"""Briggs's ultimate, "Mining Meltdown": its cutscene, 9.2 s (data/breakers.json "scenes", played by Runtime/View/BreakerScene.cs):
  python3 meltdown.py

They drop through the roof of the mine; he slings the one he caught into a cart full of dynamite and sets it rolling; he races it
down the shaft, smashing the props that hold the roof up, so the rocks come down on them; the track is broken off over a cavern
with a mountain of TNT in it; he turns his back on the bang, and the roof rains down.
Times in seconds, lengths in Briggs's heights: +x is down the shaft (yaw 0 faces it, 90 the camera), the camera looks from -z."""
import json
import math
import os

DATA = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../BrawlCircuit/Assets/StreamingAssets/data/breakers.json')
B, V = 0, 1
HITS = [f / 60 for f in (96, 196, 236, 276, 408)]                          # (moves.py, breaker.sceneHits)
LAND, SMASH, BOOM, END = HITS[0], HITS[1:4], HITS[4], 9.2
CUT = BOOM + 0.74                                                           # from the bang to him, his back to it
DROP, KICK, EDGE = 0.62, 2.05, 5.35
X0, SPEED = 1.35, 7.0
RIM = X0 + SPEED * (EDGE - KICK - 0.12)                                     # where the track stops
PILE = RIM + 7.6
LOW = -1.9                                                                  # the cavern's floor
LANE = -0.80                                                                # he runs beside the track, on the camera's side
SEAT = 0.80                                                                 # how high they stand on the load
PX = PILE - (RIM - 0.62)                                                     # the pile, from where he stands
cartx = lambda t: X0 if t < KICK else X0 + SPEED * max(0, t - KICK - 0.12)

clip = lambda t, a, c, **k: dict(t=t, actor=a, clip='Briggs_' + c, **k)
state = lambda t, a, s, **k: dict(t=t, actor=a, state=s, **k)
at = lambda t, a, **k: dict(t=round(t, 4), actor=a, **k)
sfx = lambda t, s, vol=0.9, **k: dict(t=round(t, 4), actor=B, sfx=s, vol=vol, **k)
fx = lambda t, a, kind, p, **k: dict(t=round(t, 4), actor=a, fx=kind, at=list(p), **k)
key = lambda t, **k: dict(t=round(t, 4), **k)

clips = [clip(0, B, 'DownAir_Drill', loop=True), clip(DROP, B, 'LandHard', fade=2), clip(0.98, B, 'UpTilt_Scoop', fade=5), clip(KICK - 0.50, B, 'BackThrow_CartKick', fade=5, **{'from': 0.05}),
         state(KICK + 0.26, B, 'run', fade=6),
         state(0, V, 'tumble'), state(DROP, V, 'lieDown', fade=2), state(1.12, V, 'tumble', fade=3), state(LAND, V, 'land', once=True, fade=2), state(LAND + 0.25, V, 'dizzy', fade=8, speed=1.7), state(EDGE + 0.05, V, 'tumble', fade=8)]
path = [at(0, B, x=0, y=4.6, z=0, yaw=20), at(DROP, B, y=0, ease='in'), at(1.55, B, x=0, z=0, yaw=20), at(KICK, B, x=0.25, z=-0.35, yaw=180), at(KICK + 0.26, B, x=0.45, z=-0.6, yaw=180), at(KICK + 0.42, B, yaw=0),
        at(0, V, x=0.35, y=5.6, z=-0.1, yaw=180, tilt=0), at(DROP, V, x=0.55, y=0, z=-0.25, ease='in'), at(DROP + 0.10, V, y=0.16, ease='out'), at(DROP + 0.20, V, y=0, ease='in'), at(1.12, V, x=0.55, y=0, z=-0.25, yaw=180), at(1.38, V, x=0.90, y=1.62, z=-0.1, ease='out'), at(LAND, V, x=X0, y=SEAT, z=0, yaw=135, ease='in'), at(KICK, V, x=X0, y=SEAT)]
# the race: he closes on it, and is a length ahead of the cart at every prop
t = KICK + 0.42
path += [at(t, B, x=0.9, z=LANE, ease='linear')]
for i, h in enumerate(SMASH):
    c = ('DashAttack_Shoulder', 'Jab3_BothClaws', 'DashAttack_Shoulder')[i]
    lead = {'DashAttack_Shoulder': 0.167, 'Jab3_BothClaws': 0.167}[c]
    clips += [clip(round(h - lead, 4), B, c, fade=3), state(round(h + 0.24, 4), B, 'run', fade=7)]
    path += [at(h, B, x=round(cartx(h) + 0.75, 3), ease='linear')]
clips += [clip(EDGE - 0.42, B, 'Skid', fade=4), clip(EDGE - 0.10, B, 'Idle', loop=True, fade=10), clip(CUT - 0.05, B, 'Taunt_Headlamp', fade=4), clip(CUT + 0.10, B, 'ShieldHit', fade=2), clip(CUT + 0.62, B, 'Clap', loop=True, fade=10)]
path += [at(EDGE - 0.42, B, x=round(RIM - 1.7, 3), ease='linear'), at(EDGE - 0.05, B, x=round(RIM - 0.62, 3), z=LANE, yaw=0, ease='out'), at(BOOM, B, yaw=0, z=LANE), at(CUT - 0.05, B, yaw=118, z=LANE + 0.1), at(END, B, yaw=112)]
# the cart, and them in it: along the rails, off the end, over the top, down into it
T = [KICK, KICK + 0.24] + [EDGE]
ride = [key(0, x=X0, y=0.07, z=0, yaw=0, roll=0, ease='linear'), key(LAND, y=0.07), key(LAND + 0.05, y=0.0, roll=-2), key(LAND + 0.16, y=0.11, roll=1), key(LAND + 0.28, y=0.07, roll=0), key(KICK, x=X0, y=0.07, roll=0), key(KICK + 0.05, roll=-7), key(KICK + 0.24, x=X0 + SPEED * .10, y=0.07, roll=0, ease='in')]
t, k = KICK + 0.34, 0
while t < EDGE - 0.05:                                                      # it jumps about on the joints
    j = max((1 - abs(t - h) / .16 for h in SMASH), default=0)
    ride.append(key(t, x=round(cartx(t), 3), y=round(0.07 + (0.045 if k % 2 else 0) + 0.10 * max(0, j), 3), roll=round((2.2 if k % 2 else -1.6) - 5 * max(0, j), 2), ease='linear'))
    path.append(at(t, V, x=round(cartx(t), 3), y=round(SEAT + (0.06 if k % 2 else 0) + 0.12 * max(0, j), 3), ease='linear'))
    t += 0.11; k += 1
ride.append(key(EDGE, x=round(RIM, 3), y=0.12, roll=6, ease='linear'))
path.append(at(EDGE, V, x=round(RIM, 3), y=SEAT + 0.06, ease='linear'))
FLY = BOOM - EDGE
for i in range(1, 9):
    u = i / 8
    y = 0.12 + 3.3 * u - (3.3 - (LOW + 0.55 - 0.12)) * u * u
    ride.append(key(EDGE + u * FLY, x=round(RIM + (PILE - 0.75 - RIM) * u, 3), y=round(y, 3), roll=round(10 - 48 * u, 1), ease='linear'))
    path.append(at(EDGE + u * FLY, V, x=round(RIM + (PILE - 0.75 - RIM) * u - 0.1 * u, 3), y=round(y + SEAT + 0.75 * u * (1 - 0.35 * u), 3), z=0, yaw=round(135 + 300 * u), ease='linear'))

# --- the mine
pieces = []
def put(model, on=None, size=(1, 1, 1), keys=()):
    """A piece as it was built: along +x, its far side away from the camera (the game's own axes have a model's back to front)."""
    keys = [dict(k) for k in keys]
    if model in ('tunnel', 'track', 'pillar', 'beam', 'tntpile'):
        keys[0].setdefault('yaw', 0)
        for k in keys:
            k.update({q: s * k[q] for q, s in (('roll', -1), ('pitch', -1)) if q in k}, **({'yaw': k['yaw'] + 180} if 'yaw' in k else {}))
    pieces.append({q: v for q, v in dict(model='briggs_' + model, on=on, size=list(size), keys=keys).items() if v is not None})



still = lambda **k: [dict(t=0, **k)]
n = int((RIM + 0.4) // 4) + 2
for i in range(-1, n - 1):
    put('tunnel', [0, EDGE + 1.9] if i < n - 3 else None, keys=still(x=4 * i + RIM - 4 * (n - 2) + 0.15))
for i in range(0, n):                                                       # the shaft's near side, only for the shots from inside it
    put('tunnel', [SMASH[0] + 0.335, SMASH[2] + 0.402], keys=still(x=4 * i + RIM - 4 * (n - 2) + 2.0, y=-0.03, z=-1.75, yaw=180))
rails = RIM - 0.35
i = 0
while rails - 4 * (i + 1) > -7:
    put('track', keys=still(x=round(rails - 4 * (i + 1), 3), y=0.0))
    i += 1
put('track', size=(0.30, 1, 1), keys=still(x=round(rails, 3), y=0.0, roll=13))                                # broken off, bent up into the dark
# the cavern: the same rock, three times the size, and what's waiting on its floor
for i in range(-1, 3):
    put('tunnel', [SMASH[2] + 0.38, -1], size=(2.4, 2.9, 2.4), keys=still(x=round(RIM + 0.35 + 9.6 * i - 0.1, 3), y=LOW, z=0.9))
put('tntpile', [EDGE - 1.2, BOOM + 0.02], size=(1.35, 1.35, 1.35), keys=still(x=round(PILE, 3), y=LOW))
put('tntpile', [EDGE - 1.2, BOOM + 0.02], size=(0.95, 0.95, 0.95), keys=still(x=round(PILE + 1.9, 3), y=LOW, z=0.9, yaw=70))
put('bigcart', [0, BOOM + 0.02], keys=ride)
# props that stay up on the far side, their lanterns lighting the way; a beam over each
for i in range(9):
    x = -1.6 + 3.05 * i
    if x > RIM - 0.4:
        break
    put('pillar', keys=still(x=round(x, 3), z=0.98))
for i, h in enumerate(SMASH):
    x = round(cartx(h) + 1.22, 3)
    s = (-1) ** i
    put('pillar', [0, h], keys=still(x=x, z=LANE - 0.05))
    put('beam', keys=[key(0, x=x, y=1.95, z=0.05, pitch=0, roll=0), key(h, y=1.95, pitch=0, roll=0), key(h + 0.42, x=x + 0.9, y=0.12, pitch=24 * s, roll=-70, ease='in'), key(h + 0.6, x=x + 1.2, y=0.02, pitch=30 * s, roll=-95)])
    for lo, up, sp in ((0.52, 0.0, 1), (0.48, 1.0, -1)):                                                       # snapped in two, end over end
        put('pillar', [h, h + 1.3], size=(1, lo, 1), keys=[key(h, x=x, y=up, z=LANE - 0.05, roll=0, pitch=0, ease='linear'), key(h + 0.30, x=x + 2.6 - 0.5 * up, y=0.75 + 0.75 * up, z=LANE - 0.5 - 0.25 * up, roll=-190 * sp, pitch=50, ease='out'),
                                                                 key(h + 0.62, x=x + 4.4 - 0.9 * up, y=0.05, z=LANE - 0.9, roll=-380 * sp, pitch=70, ease='in'), key(h + 1.0, x=x + 4.8 - 0.9 * up, y=0.03, roll=-450 * sp, pitch=80, ease='out')])
    for q, (dx, r, dt) in enumerate(((0.0, 0.25, 0.0), (0.55, 0.17, 0.07), (-0.5, 0.15, 0.12))):               # and the roof on their head
        T0, T1 = h + 0.10 + dt, h + 0.32 + dt
        gx = cartx(T1) + dx * 0.6
        put('boulder', [T0 - 0.12, T1 + 1.2], size=(r, r, r), keys=[key(T0 - 0.12, x=round(gx - 0.5, 3), y=2.75, z=0.0, roll=0, ease='linear'), key(T1, x=round(gx, 3), y=SEAT + (0.75 if q == 0 else 0.25), z=-0.05 * q, roll=-60, ease='in'),
                                                                     key(T1 + 0.22, x=round(gx + 0.9 + 0.3 * q, 3), y=SEAT + 1.0 - 0.3 * q, z=-0.55 - 0.3 * q, roll=-200, ease='out'), key(T1 + 0.62, x=round(gx + 1.5 + 0.5 * q, 3), y=r, z=-1.1 - 0.4 * q, roll=-380, ease='in'), key(T1 + 1.1, x=round(gx + 2.0 + 0.5 * q, 3), y=r, roll=-460, ease='out')])
# the shaft caving in behind them: once the first prop is gone the roof follows them down it, rock after rock, and stays where it fell
q, t = 0, SMASH[0] + 0.16
while t < EDGE + 0.75:
    ra = (0.46, 0.30, 0.62, 0.36, 0.52, 0.26)[q % 6]
    x, z = min(cartx(t), RIM) - 2.3 + 0.55 * math.sin(q * 2.4), (0.62, -0.35, 0.10, 0.95, -0.62, 0.35)[q % 6]
    put('boulder', [round(t, 3), -1], size=(ra, ra, ra), keys=[key(t, x=round(x, 3), y=2.9, z=z, roll=40 * q, ease='linear'), key(t + 0.36, x=round(x + 0.25, 3), y=round(ra * 0.75, 3), roll=40 * q - 110, ease='in'), key(t + 0.48, y=round(ra * 0.75 + 0.18, 3), roll=40 * q - 150, ease='out'), key(t + 0.60, x=round(x + 0.45, 3), y=round(ra * 0.70, 3), roll=40 * q - 175, ease='in')])
    if q % 5 == 2:                                                              # and the timbers with it
        put('beam', [round(t, 3), -1], keys=[key(t, x=round(x + 0.5, 3), y=2.1, z=0.05, pitch=0, roll=0), key(t + 0.34, x=round(x + 0.9, 3), y=0.75, pitch=20 * (-1) ** q, roll=-46, ease='in'), key(t + 0.5, x=round(x + 1.0, 3), y=0.35, pitch=26 * (-1) ** q, roll=-62, ease='in')])
    t += 0.075; q += 1
CAVE = q
# the roof coming down behind him at the end
for q in range(11):
    t0, r = CUT + 0.10 + 0.085 * q, (0.20, 0.12, 0.16, 0.10, 0.26)[q % 5]
    x, z = RIM - 2.6 + (q * 1.37) % 4.6, (0.9, -0.1, 1.3, 0.35, -1.5)[q % 5]
    put('boulder', [t0, -1], size=(r, r, r), keys=[key(t0, x=round(x, 3), y=3.1, z=z, roll=0, ease='linear'), key(t0 + 0.42, x=round(x + 0.1, 3), y=r, roll=-90, ease='in'), key(t0 + 0.55, y=r + 0.22, roll=-140, ease='out'), key(t0 + 0.68, x=round(x + 0.3, 3), y=r * .9, roll=-190, ease='in')])

# --- the shots
c0 = lambda t: cartx(t)
camera = [
    key(0, x=0.9, y=0.72, z=-4.0, tx=0.65, ty=2.15, tz=0, fov=44, roll=-3), key(0.30, ty=2.0), key(DROP + 0.02, x=0.9, y=0.72, z=-3.8, tx=0.65, ty=0.75, roll=0, ease='in'), key(1.05, x=0.9, y=0.8, z=-3.7, tx=0.7, ty=0.85, fov=42),
    key(LAND, x=1.0, y=0.9, z=-3.7, tx=0.85, ty=1.0), key(KICK, x=1.2, y=0.85, z=-3.6, tx=1.0, ty=0.85, fov=42, roll=0),
    # beside them
    key(KICK + 0.42, x=1.9, y=0.95, z=-3.9, tx=1.7, ty=0.85, tz=0, fov=44, ease='linear'), key(2.75, x=c0(2.75) + 0.5, y=0.95, z=-4.0, tx=c0(2.75) + 0.35, ty=0.85, ease='linear'),
    key(SMASH[0] + 0.33, x=c0(SMASH[0] + 0.33) + 0.55, y=0.92, z=-3.7, tx=c0(SMASH[0] + 0.33) + 0.55, ty=0.85, tz=0, fov=44, roll=2, ease='linear'),
    # ahead of them, looking back
    key(SMASH[0] + 0.335, x=c0(SMASH[0] + 0.335) + 4.1, y=0.55, z=-1.75, tx=c0(SMASH[0] + 0.335) + 0.3, ty=0.85, tz=-0.35, fov=46, roll=-5, ease='linear'),
    key(SMASH[1] + 0.36, x=c0(SMASH[1] + 0.36) + 3.5, y=0.50, z=-1.75, tx=c0(SMASH[1] + 0.36) + 0.3, ty=0.90, tz=-0.35, fov=48, roll=-7, ease='linear'),
    # low, behind his shoulder
    key(SMASH[1] + 0.365, x=c0(SMASH[1] + 0.365) - 2.3, y=0.85, z=-2.3, tx=c0(SMASH[1] + 0.365) + 1.6, ty=0.85, tz=-0.3, fov=50, roll=4, ease='linear'),
    key(SMASH[2] + 0.40, x=c0(SMASH[2] + 0.40) - 1.6, y=0.95, z=-2.6, tx=c0(SMASH[2] + 0.40) + 1.8, ty=0.85, tz=-0.2, fov=50, roll=2, ease='linear'),
    # the end of the line: beside the cart as it leaves the rails, round it as it goes over, down after it into the pile
    key(SMASH[2] + 0.405, x=RIM - 0.5, y=0.75, z=-3.6, tx=RIM - 1.9, ty=0.75, tz=0, fov=46, roll=3), key(EDGE, x=RIM + 1.0, y=0.85, z=-4.0, tx=RIM + 0.1, ty=0.95, fov=46, roll=0, ease='linear'),
    key(EDGE + 0.45 * FLY, x=RIM + 4.4, y=1.25, z=-4.3, tx=RIM + 3.1, ty=1.15, tz=0, fov=46, roll=-6, ease='linear'), key(EDGE + 0.80 * FLY, x=RIM + 6.9, y=0.6, z=-5.0, tx=RIM + 5.7, ty=-0.15, fov=48, roll=-8, ease='linear'),
    key(BOOM, x=RIM + 6.6, y=0.0, z=-6.2, tx=PILE - 0.6, ty=-0.75, fov=50, roll=-4, ease='out'), key(CUT, x=RIM + 5.8, y=0.4, z=-8.6, tx=PILE - 0.4, ty=0.2, fov=52, roll=0, ease='out'),
    # he has better things to look at
    key(CUT + 0.005, x=RIM - 1.25, y=0.62, z=-3.15, tx=RIM - 0.25, ty=0.78, tz=0, fov=38, roll=-2), key(CUT + 0.35, x=RIM - 1.15, y=0.62, z=-2.95, tx=RIM - 0.30, ty=0.80, fov=36), key(END, x=RIM - 1.35, y=0.66, z=-3.6, tx=RIM - 0.45, ty=0.80, fov=38, roll=0)]
camera = [{k: round(v, 3) if isinstance(v, float) and k != 't' else v for k, v in c.items()} for c in camera]

events = [
    sfx(0, 'briggs/drill', 0.9), sfx(0.02, 'briggs/rocks', 0.8), fx(0.02, B, 'bricks', (0, -1.7, 0), color='#6b4a3a', count=14, size=1.4), fx(0.10, B, 'dust', (0, -1.9, 0), size=1.2),
    sfx(DROP, 'briggs/slam', 1.0), dict(t=DROP, actor=B, shake=1.8, dur=0.35), fx(DROP, B, 'dust', (0, 0.05, 0), size=1.3), fx(DROP, B, 'crack', (0, 0.03, 0), size=1.2),
    sfx(1.14, 'briggs/heave', 0.9), sfx(1.14, 'voice/briggs_gruntHeavy_1', 0.8), sfx(LAND, 'briggs/crash', 0.9), dict(t=LAND, actor=V, shake=1.4, dur=0.25), fx(LAND, V, 'stars', (0, 0.9, 0), count=7), fx(LAND, V, 'boardSparks', (0, -0.3, -0.3), count=8),
    sfx(KICK, 'briggs/clang', 1.0), sfx(KICK + 0.02, 'briggs/cart_out', 1.0), dict(t=KICK, actor=V, shake=1.0, dur=0.2), fx(KICK, V, 'boardSparks', (-0.8, -0.6, -0.3), count=12)]
t = KICK + 0.5
while t < EDGE:
    events.append(sfx(t, 'briggs/cart_run', 0.55, pitch=round(1.0 + 0.10 * (t - KICK), 2))); t += 0.46
for i, h in enumerate(SMASH):
    events += [sfx(h, 'briggs/shatter', 1.0, pitch=1.0 + 0.06 * i), sfx(h, 'combat/hit_kraack_' + str(i + 1), 0.8), sfx(h - 0.05, f'voice/briggs_grunt_{i + 1}', 0.7), dict(t=round(h, 4), actor=B, shake=1.5, dur=0.25),
               fx(h, B, 'bricks', (0.5, 0.9, 0), color='#8a5a34', count=12, size=1.2), fx(h, B, 'flash', (0.5, 0.8, -0.2), color='#fff0cc', size=0.9), fx(h, B, 'dust', (0.4, 0.05, 0), size=0.9),
               sfx(h + 0.32, 'briggs/rocks', 0.9), dict(t=round(h + 0.32, 4), actor=V, shake=0.9, dur=0.18), fx(h + 0.32, V, 'stars', (0.1, 0.8, 0), count=6), fx(h + 0.32, V, 'bricks', (0.1, 0.8, 0), color='#7d6a66', count=8)]
events += [
    sfx(EDGE - 0.42, 'briggs/brake', 0.8), fx(EDGE - 0.2, B, 'dust', (0.3, 0.05, 0), size=1.0), sfx(EDGE, 'briggs/clang', 0.9, pitch=0.8), fx(EDGE, V, 'boardSparks', (-0.4, -0.7, -0.3), count=14), sfx(EDGE + 0.05, 'briggs/rail_out', 0.8),
    sfx(EDGE + 0.35, 'voice/briggs_grunt_2', 0.5), sfx(BOOM - 0.42, 'briggs/fuse', 1.0), sfx(BOOM - 0.06, 'briggs/crash', 0.9),
    sfx(BOOM, 'briggs/erupt', 1.0), sfx(BOOM, 'combat/hit_boom_1', 1.0), sfx(BOOM + 0.05, 'combat/hit_boom_2', 0.9, pitch=0.75), sfx(BOOM + 0.25, 'briggs/rockslide', 1.0), dict(t=BOOM, actor=B, shake=3.4, dur=1.1),
    *[fx(BOOM + d, B, 'explosion', (PX + x, y, z), size=q) for d, x, y, z, q in ((0.0, -0.4, -0.6, 0, 4.6), (0.08, 1.6, -0.4, 0.4, 3.8), (0.17, -2.0, 0.0, 0.2, 3.6), (0.26, 0.4, 0.9, 0, 5.2), (0.38, 2.4, 0.9, 0.3, 4.0), (0.48, -1.0, 1.8, 0, 4.4))],
    fx(BOOM + 0.03, B, 'ring', (PX, -0.7, 0), color='#ffd28a', size=5.0), fx(BOOM + 0.16, B, 'bricks', (PX - 0.4, 0, 0), color='#5a4a44', count=26, size=2.0), fx(BOOM + 0.12, B, 'dustHaze', (PX, -0.6, 0), count=8, size=2.4),
    fx(CUT + 0.02, B, 'explosion', (3.4, 0.5, 0), size=2.4), fx(CUT + 0.12, B, 'explosion', (2.3, 1.5, 0), size=1.9), sfx(CUT + 0.04, 'combat/hit_boom_2', 0.8, pitch=0.7), sfx(CUT + 0.2, 'briggs/rockslide', 0.8), dict(t=CUT + 0.03, actor=B, shake=1.8, dur=0.7),
    sfx(CUT + 0.72, 'lines/briggs_taunt_1', 1.0)]
events += [q for i in range(0, CAVE, 2) for t in [SMASH[0] + 0.16 + 0.075 * i + 0.36] for q in (fx(t, V, 'dust', (min(cartx(t - 0.36), RIM) - 2.1 - min(cartx(t), RIM), 0.05 - SEAT, 0.2), size=1.3),) + ((sfx(t, 'briggs/rocks', 0.6, pitch=round(0.8 + 0.05 * (i % 5), 2)), dict(t=round(t, 4), actor=V, shake=0.7, dur=0.16)) if i % 4 == 0 else ())]
events += [fx(CUT + 0.5 + 0.12 * i, B, 'dust', ((-1.2, 0.7, -0.4, 1.0)[i % 4], 0.05, (1.0, 0.2, 1.3, 0.5)[i % 4]), size=0.8) for i in range(8)]

scene = dict(title='Mining Meltdown', end=END, bg='#0b0709', white=[[BOOM, 0.16], [CUT, 0.14]], silent=[0, END], actors=[dict(char='victim')], status=dict(sounds='placeholder: made in sounds.py'),
             clips=sorted(clips, key=lambda c: c['t']), path=sorted(path, key=lambda c: c['t']), camera=camera, events=sorted(events, key=lambda c: c['t']),
             emitters=[{'from': 0.7, 'to': 5.2, 'fx': 'dustDrift', 'actor': V, 'at': [0, 0.6, -0.8], 'rate': 5, 'size': 1.0}, {'from': KICK + 0.1, 'to': EDGE, 'fx': 'boardSparks', 'actor': V, 'at': [-0.45, -0.72, -0.25], 'rate': 9, 'size': 0.6}], set=pieces)

if __name__ == '__main__':
    raw = open(DATA, encoding='utf8', newline='').read()
    d = json.loads(raw)
    d['scenes']['briggs_mine'] = scene
    nl = '\r\n' if '\r\n' in raw else '\n'
    out = json.dumps(d, indent=1 if '\n "' in raw else None, ensure_ascii=False)
    open(DATA, 'w', encoding='utf8', newline='').write(out.replace('\n', nl) + (nl if raw.endswith('\n') else ''))
    print(len(pieces), 'pieces, rim at', round(RIM, 2), 'pile at', round(PILE, 2))
