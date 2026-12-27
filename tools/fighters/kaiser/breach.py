"""Kaiser's Final Smash, "Breach and Clear": its cutscene, 8.5 s of body-cam footage (data/breakers.json "scenes", played by
Runtime/View/BreakerScene.cs, its recording overlay by UI/GameUI.BodyCam.cs):  python3 breach.py

The camera is on his handler's chest, on the porch of a suburban house; the handler's pistol bobs in front of it (no hands are ever
seen). The handler puts a shoulder into the front door, which holds, then a boot, which opens it. There's somebody down the hall,
hands out to keep them off. The handler throws the flashbang in and the screen whites out; Kaiser, a police dog on all fours from
start to end, barks from the doorway, charges and takes them to the floor by the leg, hauling and shaking (the sim's bites land on
SCENE_HITS); the handler comes round the side; "Good boy."; the feed cuts out.
Times in seconds, lengths in Kaiser's heights: +x is right, +z into the house, yaw 270 faces into it, 90 the camera. The door is at z 0."""
import json
import os

import numpy as np

DATA = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../BrawlCircuit/Assets/StreamingAssets/data/breakers.json')
K, V = 0, 1
SHOVE, KICK, TOSS, BANG, BARK, GO, BITE, REL, GOOD, OUT = 1.30, 2.20, 2.72, 3.25, 3.42, 4.28, 5.30, 7.30, 7.62, 8.30
HITS = [f / 60 for f in (330, 352, 374, 396, 418, 436)]                    # (moves.py, breaker.sceneHits)
VX, VZ, KZ = -0.16, 4.20, 3.52                                              # where they stand in the hall, where he has them by the leg
clip = lambda t, a, c, **k: dict(t=t, actor=a, clip='Kaiser_' + c, **k)
state = lambda t, a, s, **k: dict(t=t, actor=a, state=s, **k)
at = lambda t, a, **k: dict(t=t, actor=a, **k)
sfx = lambda t, s, vol=0.9, **k: dict(t=t, actor=K, sfx=s, vol=vol, **k)
fx = lambda t, f, x, y, z, **k: dict(t=t, actor=V, fx=f, at=[round(x - VX, 3), y, round(z - VZ, 3)], **k)      # (placed in the house, before they're hauled about)

clips = [
    clip(0, K, 'Scene_Trot', loop=True, speed=1.3), clip(1.0, K, 'Scene_Ready', loop=True, fade=8), state(KICK + 0.35, K, 'run', fade=6),
    clip(BARK - 0.08, K, 'Scene_Barks', loop=True, fade=6), state(GO, K, 'run', fade=5),
    clip(BITE - 14 / 60, K, 'Scene_Takedown', fade=4), clip(BITE + 12 / 60, K, 'Scene_Maul', loop=True, fade=5), clip(REL, K, 'Scene_GoodBoy', loop=True, fade=14),
    state(0, V, 'idle'), state(BANG, V, 'dizzy', fade=4), state(BITE, V, 'lieDown', once=True, fade=3)]
path = [at(0, K, x=-0.62, y=0, z=-2.35, yaw=272), at(1.0, K, x=-0.98, z=-0.86, yaw=318, ease='out'), at(KICK + 0.35, K, x=-0.98, z=-0.86, yaw=318),
        at(KICK + 0.62, K, x=-0.42, z=-0.36, yaw=312, ease='in'), at(BARK - 0.08, K, x=-0.10, z=0.62, yaw=270, ease='out'),
        at(GO, K, x=-0.10, z=0.62), at(BITE - 14 / 60, K, x=-0.14, z=2.75, ease='in'), at(BITE, K, x=-0.14, z=KZ, yaw=270, ease='linear'),
        at(0, V, x=VX, y=0, z=VZ - 0.10, yaw=90, tilt=-5, ward=1), at(KICK + 0.5, V, z=VZ - 0.10, tilt=-5), at(BANG, V, z=VZ, tilt=-10), at(BANG + 0.3, V, tilt=-3, ward=0.85), at(GO, V, ward=0.9, tilt=-4),
        at(BITE - 0.35, V, ward=1, tilt=-10), at(BITE, V, z=VZ, tilt=0, ward=0.6), at(BITE + 0.12, V, ward=0)]
# hauled back toward the door in jerks, one a bite, swinging them side to side
for i, h in enumerate(HITS):
    side, back = (-1) ** i, 0.17 * (i + 1)
    path += [at(h - 0.09, K, z=round(KZ - back + 0.17, 3)), at(h, K, z=round(KZ - back, 3), x=round(-0.14 + 0.08 * side, 3), yaw=270 + 13 * side, ease='in'),
             at(h - 0.09, V, z=round(VZ - back + 0.17, 3)), at(h + 0.03, V, z=round(VZ - back, 3), x=round(VX + 0.10 * side, 3), yaw=90 + 15 * side, ease='in')]
end = KZ - 0.17 * len(HITS)
path += [at(REL, K, x=-0.06, z=round(end, 3), yaw=257), at(REL + 0.35, K, x=0.0, z=round(end - 0.12, 3), yaw=114)]

cam = lambda t, x, y, z, tx, ty, tz, **k: dict(t=t, x=x, y=y, z=z, tx=tx, ty=ty, tz=tz, **k)
camera = [
    cam(0, 0.20, 1.24, -3.95, 0.0, 0.88, 0, fov=62, roll=0, hand=0.9, step=1), cam(0.95, 0.10, 1.22, -1.42, 0.0, 0.92, 0, step=0.6, ease='linear'),
    # the shoulder: a step back, turned side-on, into the door; it holds, and he comes off it
    cam(SHOVE - 0.17, 0.12, 1.20, -1.46, -0.55, 0.92, -0.25, roll=-3, step=0.2, hand=0.8), cam(SHOVE, 0.06, 1.12, -0.52, -0.62, 0.90, 0.02, roll=-11, step=0, ease='in'),
    cam(SHOVE + 0.10, 0.07, 1.13, -0.60, -0.66, 0.92, 0.02, roll=-8, ease='out'), cam(SHOVE + 0.42, 0.06, 1.22, -1.28, -0.10, 0.90, 0, roll=2), cam(KICK - 0.30, 0.02, 1.22, -1.34, 0.03, 0.80, 0, roll=0),
    # the boot: rocked back as the knee comes up, forward through it
    cam(KICK - 0.12, 0.00, 1.27, -1.36, 0.03, 0.86, 0, roll=2, ease='out'), cam(KICK, 0.02, 1.20, -1.12, 0.03, 0.80, 0, roll=-2, hand=0.8, ease='in'), cam(KICK + 0.10, 0.02, 1.20, -1.14, 0.02, 0.82, 0.3),
    cam(KICK + 0.45, 0.10, 1.20, -1.02, -0.05, 0.86, 2.0, roll=0, step=0.7), cam(TOSS, 0.12, 1.20, -0.86, -0.10, 0.80, 3.0, roll=-4), cam(BANG - 0.05, 0.12, 1.20, -0.66, -0.12, 0.66, 3.2, roll=0, step=0.5, hand=0.8),
    cam(BANG + 0.12, 0.10, 1.12, -0.72, 0.10, 0.36, 2, roll=9, hand=2.2, step=0), cam(3.85, 0.14, 1.20, -0.46, -0.12, 0.62, 3, roll=0, hand=1.2, step=0.6), cam(GO, 0.12, 1.20, -0.20, -0.12, 0.62, 3.2, step=0.8, hand=1.1),
    cam(BITE - 0.1, -0.02, 1.18, 1.75, -0.14, 0.52, 4.0, step=1.8, hand=1.4, ease='in'), cam(5.75, -0.36, 1.10, 2.42, -0.14, 0.24, 3.55, fov=60, step=0.9, hand=1.6),
    cam(6.6, -0.42, 1.02, 2.05, -0.12, 0.22, 3.15, step=0.2, hand=1.4), cam(REL, -0.40, 1.04, 1.48, -0.10, 0.28, 2.65, step=0.2, hand=1.0),
    cam(GOOD, -0.36, 1.02, 1.28, -0.03, 0.42, end - 0.05, fov=52, step=0, hand=0.6), cam(8.5, -0.34, 1.00, 1.34, -0.03, 0.44, end - 0.05, fov=50, hand=0.5)]

events = [
    sfx(0, 'kaiser/radio', 0.7), dict(t=0.25, actor=K, banner='[RADIO]  "K9 is up. On you."', dur=1.0, color='#e8eef2'),
    sfx(SHOVE, 'kaiser/doorshove', 1.0), dict(t=SHOVE, actor=K, shake=1.1, dur=0.25), fx(SHOVE, 'dustHaze', 0.1, 1.62, -0.10, size=0.3, count=2),
    sfx(KICK, 'kaiser/doorkick', 1.0), dict(t=KICK, actor=K, shake=1.6, dur=0.3), fx(KICK + 0.02, 'dustHaze', 0.18, 0.95, 0.20, size=0.9, count=6), fx(KICK + 0.06, 'dustHaze', 0.0, 0.12, 0.30, size=1.1, count=6),
    sfx(TOSS - 0.24, 'kaiser/pin', 0.8), sfx(BANG, 'kaiser/flashbang', 1.0), dict(t=BANG, actor=K, shake=2.0, dur=0.6), fx(BANG, 'flash', -0.1, 0.4, 3.3, color='#ffffff', size=5), fx(BANG + 0.05, 'dustHaze', -0.1, 0.35, 3.2, size=1.6, count=10)]
events += [sfx(BARK + 0.02 + d, 'kaiser/bark_big', 1.0, pitch=p) for d, p in ((0, 1.0), (0.267, 0.94), (0.6, 1.04))]
events += [sfx(BITE, 'kaiser/bite_1', 1.0), sfx(BITE + 0.12, 'kaiser/growl', 1.0), dict(t=BITE, actor=V, shake=1.4, dur=0.25), dict(t=BITE + 0.12, actor=V, fx='dustHaze', at=[0, 0.05, -0.2], size=0.8, count=5)]
for i, h in enumerate(HITS):
    events += [sfx(h, 'kaiser/bite_1', 0.75, pitch=0.94 + 0.05 * (i % 3)), dict(t=h, actor=V, fx='dustHaze', at=[0, 0.05, -0.3], size=0.5, count=3), dict(t=h, actor=V, shake=0.7, dur=0.15)]
events += [sfx(GOOD, 'kaiser/goodboy', 1.0), dict(t=GOOD, actor=K, banner='HANDLER:  "Good boy."', dur=0.95, color='#e8eef2'), sfx(OUT, 'kaiser/static', 0.7)]


def falling(t0, p, v, spin, floor=0.012, g=5.2, dt=0.075):
    """Keys of something thrown from p at v (heights a second): down to the floor, one small bounce, and it lies there."""
    p, v, spin = np.array(p, float), np.array(v, float), np.array(spin, float)
    keys, t, a, hops = [], 0.0, np.zeros(3), 0
    while True:
        keys.append(dict(t=round(t0 + t, 3), ease='linear', **{n: round(float(x), 3) for n, x in zip(('x', 'y', 'z', 'pitch', 'yaw', 'roll'), (*p, *a))}))
        if hops > 1:
            return keys
        v[1] -= g * dt
        p, a, t = p + v * dt, a + spin * dt, t + dt
        if p[1] < floor:
            p[1], hops = floor, hops + 1
            v, spin = v * (0.45, -0.28, 0.45), spin * 0.4
            if hops > 1:
                a[0], a[2] = round(a[0] / 180) * 180, round(a[2] / 180) * 180


# what comes off the frame: splinters from round the lock, flakes of paint from over the door, the strike plate
rg = np.random.default_rng(11)
debris = []
for i in range(14):
    top = i > 9
    p = (rg.uniform(-0.4, 0.4), 1.70, 0.05) if top else (0.45, rg.uniform(0.78, 1.02), 0.06)
    v = (rg.uniform(-0.25, 0.25), rg.uniform(-0.2, 0.2), rg.uniform(-0.3, 0.5)) if top else (rg.uniform(-1.3, -0.1), rg.uniform(0.1, 1.3), rg.uniform(-0.7, 1.9))
    l, col = rg.uniform(0.018, 0.034) if top else rg.uniform(0.035, 0.105), ('#f0f0ec' if top else ('#d9b98a', '#c9a26e', '#f4f5f3', '#7c2a2a')[i % 4])
    debris.append(dict(box=col, size=[round(l, 3), 0.006 if top else round(rg.uniform(0.007, 0.014), 3), round(l * 0.6 if top else 0.012, 3)], on=[KICK, -1], keys=falling(KICK, p, v, rg.uniform(-900, 900, 3))))
debris.append(dict(box='#c9a457', size=[0.03, 0.11, 0.008], on=[KICK, -1], keys=falling(KICK, (0.44, 0.88, 0.05), (-0.7, 0.9, 1.2), (500, 340, -620))))

# the flashbang, out of the bottom of the shot, down the hall, a bounce, and off it goes
bang = [dict(t=TOSS, x=-0.16, y=0.88, z=-0.62, pitch=0, yaw=20, roll=0)]
for u in np.linspace(0.125, 1, 8):
    bang.append(dict(t=round(TOSS + 0.36 * u, 3), x=round(-0.16 + 0.08 * u, 3), y=round(0.88 + (0.05 - 0.88) * u + 0.55 * 4 * u * (1 - u) * 0.5, 3), z=round(-0.62 + 3.55 * u, 3), pitch=round(560 * u), yaw=20, roll=round(130 * u), ease='linear'))
bang += [dict(t=TOSS + 0.43, y=0.13, z=3.12, pitch=700, roll=170, ease='out'), dict(t=TOSS + 0.50, y=0.05, z=3.26, pitch=810, roll=180, ease='in'), dict(t=BANG, x=-0.06, z=3.30, pitch=810)]

# in front of the camera (its own space: x right, y up, z ahead): the pistol, tucked in for the shoulder and the kick, up and level going in
gun = lambda t, x, y, z=0.36, yaw=-3, pitch=-2, roll=0, **k: dict(t=t, x=x, y=y, z=z, yaw=yaw, pitch=pitch, roll=roll, **k)
pistol = [gun(0, 0.125, -0.150), gun(0.95, 0.125, -0.150), gun(SHOVE - 0.17, 0.165, -0.172, 0.33, yaw=-20, pitch=-14, roll=-10), gun(SHOVE, 0.170, -0.195, 0.31, yaw=-26, pitch=-20, roll=-16), gun(SHOVE + 0.42, 0.135, -0.160), gun(KICK - 0.12, 0.165, -0.150, yaw=-8, pitch=-8, roll=6),
          gun(KICK, 0.165, -0.170, 0.35, yaw=-6), gun(KICK + 0.40, 0.120, -0.140), gun(TOSS - 0.10, 0.175, -0.155, yaw=-9, roll=8), gun(TOSS + 0.15, 0.170, -0.150, yaw=-7, roll=5), gun(BANG + 0.1, 0.150, -0.185, pitch=-10, roll=8), gun(3.85, 0.105, -0.138),
          gun(GO, 0.105, -0.138), gun(BITE, 0.115, -0.145), gun(6.2, 0.140, -0.160, pitch=4, yaw=-5), gun(REL, 0.145, -0.170, pitch=8, yaw=-6), gun(GOOD, 0.165, -0.235, pitch=22, yaw=-8), gun(8.5, 0.165, -0.240, pitch=22, yaw=-8)]
leg = lambda t, x, y, z, pitch, **k: dict(t=t, x=x, y=y, z=z, pitch=pitch, yaw=-3, roll=6, **k)
boot = [leg(KICK - 0.32, 0.13, -1.15, 0.42, 48), leg(KICK - 0.13, 0.11, -0.46, 0.56, 22, ease='out'), leg(KICK, 0.05, -0.27, 0.98, -13, ease='in'), leg(KICK + 0.09, 0.05, -0.29, 1.00, -11), leg(KICK + 0.42, 0.12, -1.25, 0.62, 34, ease='in')]

scene = dict(
    title='Breach and Clear', end=8.5, bg='#a9bcc9', bodyCam='K9 UNIT 07 X6039K907', static=[OUT, 8.51], white=[[BANG, 1.05]], silent=[0, 8.5], actors=[dict(char='victim')],
    hideHeld=True, status=dict(voice='placeholder: "Good boy." is synthesised speech through a radio filter'), clips=clips, path=path, camera=camera, events=events,
    emitters=[{'from': KICK + 0.1, 'to': 8.3, 'fx': 'dustDrift', 'actor': V, 'at': [0, 0.5, -3.2], 'rate': 5, 'size': 0.55}],
    set=[dict(model='kaiser_house', keys=[dict(t=0)]),
         dict(model='kaiser_door', keys=[dict(t=0, x=-0.46, z=0.045, yaw=0, roll=0), dict(t=SHOVE, yaw=0), dict(t=SHOVE + 0.03, yaw=-2.2, ease='out'), dict(t=SHOVE + 0.09, yaw=0.5), dict(t=SHOVE + 0.15, yaw=-0.7), dict(t=SHOVE + 0.21, yaw=0),
                                         dict(t=KICK, yaw=0, roll=0), dict(t=KICK + 0.13, yaw=-114, roll=1.5, ease='out'), dict(t=KICK + 0.34, yaw=-97, roll=0.6), dict(t=KICK + 0.62, yaw=-106, roll=1)]),
         dict(model='kaiser_flashbang', size=[1.5, 1.5, 1.5], on=[TOSS, BANG], keys=bang),
         dict(model='kaiser_pistol', cam=1.6, size=[1.25, 1.25, 1.25], keys=pistol), dict(model='kaiser_boot', cam=0, on=[KICK - 0.32, KICK + 0.42], keys=boot)] + debris)

d = json.load(open(DATA, encoding='utf-8'))
d['scenes']['kaiser_breach'] = scene
raw = open(DATA, encoding='utf-8').read()
json.dump(d, open(DATA, 'w', encoding='utf-8'), indent=1 if raw.startswith('{\n "') else 2 if raw.startswith('{\n  "') else None, ensure_ascii='\\u' in raw)
print('kaiser_breach', len(events), 'events ->', os.path.normpath(DATA))
