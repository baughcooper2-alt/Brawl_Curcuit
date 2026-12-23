"""Kaiser's Final Smash, "Breach and Clear": its cutscene, 8.5 s of body-cam footage (data/breakers.json "scenes", played by
Runtime/View/BreakerScene.cs, its recording overlay by UI/GameUI.Breaker.cs):  python3 breach.py

The camera is on his handler's chest. Down the hall behind him, the door goes in, the flashbang goes through it and the screen
whites out; he barks them down, charges and takes them to the floor by the leg, hauling and shaking (the sim's bites land on
SCENE_HITS); the handler comes round the side; "Good boy."; the feed cuts out.
Times in seconds, lengths in Kaiser's heights: +z is into the room, yaw 270 faces into it, 90 the camera. The door is at z 0."""
import json
import os

DATA = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../BrawlCircuit/Assets/StreamingAssets/data/breakers.json')
K, V = 0, 1
KICK, BANG, BARK, GO, BITE, REL, GOOD, OUT = 1.55, 2.75, 3.45, 4.35, 5.30, 7.30, 7.62, 8.30
HITS = [f / 60 for f in (330, 352, 374, 396, 418, 436)]                    # (moves.py, breaker.sceneHits)
clip = lambda t, a, c, **k: dict(t=t, actor=a, clip='Kaiser_' + c, **k)
state = lambda t, a, s, **k: dict(t=t, actor=a, state=s, **k)
at = lambda t, a, **k: dict(t=t, actor=a, **k)
sfx = lambda t, s, vol=0.9, **k: dict(t=t, actor=K, sfx=s, vol=vol, **k)

clips = [
    state(0, K, 'walk'), clip(0.95, K, 'Crouch', loop=True, fade=10),
    clip(KICK - 17 / 60, K, 'Scene_DoorKick', fade=4), clip(2.22, K, 'Scene_FlashToss', fade=6),
    clip(BARK - 0.1, K, 'Scene_Barks', loop=True, fade=8), state(GO, K, 'run', fade=5),
    clip(BITE - 0.16, K, 'SideSpecial_K9Takedown', **{'from': 0.2, 'fade': 3}), clip(BITE + 0.08, K, 'Scene_Maul', loop=True, fade=5),
    clip(REL, K, 'Scene_GoodBoy', loop=True, fade=12),
    state(0, V, 'idle'), state(BANG, V, 'dizzy', fade=4), state(BITE, V, 'lieDown', once=True, fade=3)]
path = [at(0, K, x=-0.10, y=0, z=-2.6, yaw=270), at(0.95, K, x=-0.05, z=-0.95, ease='linear'), at(1.9, K, z=-0.95), at(2.2, K, z=-0.62), at(BANG + 0.25, K, z=-0.62), at(BARK - 0.1, K, x=0.05, z=0.55),
        at(GO, K, z=0.55), at(BITE - 0.1, K, x=0.30, z=3.62, ease='in'), at(BITE + 0.08, K, z=3.70, yaw=270),
        at(0, V, x=0.45, y=0, z=4.35, yaw=90), at(BITE, V, z=4.35)]
# hauled back toward the door in jerks, one a bite, swinging them side to side
for i, h in enumerate(HITS):
    side, back = (-1) ** i, 0.17 * (i + 1)
    path += [at(h - 0.09, K, z=round(3.70 - back + 0.17, 3)), at(h, K, z=round(3.70 - back, 3), x=round(0.30 + 0.10 * side, 3), yaw=270 + 13 * side, ease='in'),
             at(h - 0.09, V, z=round(4.35 - back + 0.17, 3)), at(h + 0.03, V, z=round(4.35 - back, 3), x=round(0.45 + 0.14 * side, 3), yaw=90 + 15 * side, ease='in')]
end = 3.70 - 0.17 * len(HITS)
path += [at(REL, K, x=0.2, z=round(end, 3), yaw=257), at(REL + 0.3, K, x=0.1, z=round(end - 0.25, 3), yaw=130)]

camera = [dict(t=0, x=0.42, y=1.42, z=-4.1, tx=0, ty=0.75, tz=0, fov=60, roll=0, hand=1, step=1),
          dict(t=1.0, x=0.42, y=1.40, z=-2.55, tx=0, ty=0.75, tz=0, step=0.25, ease='linear'), dict(t=KICK, x=0.42, y=1.38, z=-2.45, tx=0.02, ty=0.78, tz=0, hand=0.8, step=0),
          dict(t=2.3, x=0.36, y=1.36, z=-2.2, tx=0.15, ty=0.75, tz=2), dict(t=BANG, tx=0.25, ty=0.7, tz=3, hand=0.8, step=0), dict(t=BANG + 0.12, tx=0.0, ty=0.3, tz=2, roll=9, hand=2.2),
          dict(t=3.3, x=0.42, y=1.34, z=-0.95, tx=0.2, ty=0.62, tz=3, roll=0, hand=1.2, step=0.8), dict(t=GO, x=-0.30, y=1.32, z=-0.55, tx=0.25, ty=0.55, tz=3, step=0.6, hand=1.1),
          dict(t=BITE - 0.1, x=-0.55, y=1.30, z=2.15, tx=0.35, ty=0.42, tz=4.0, step=1.8, hand=1.6, ease='in'), dict(t=5.7, x=-0.95, y=1.12, z=2.75, tx=0.35, ty=0.26, tz=3.8, fov=58, step=0.9, hand=1.8),
          dict(t=6.6, x=-1.00, y=0.98, z=2.42, tx=0.35, ty=0.24, tz=3.4, step=0.2, hand=1.6), dict(t=REL, x=-0.85, y=1.00, z=1.75, tx=0.25, ty=0.3, tz=2.9, step=0.2, hand=1.0),
          dict(t=GOOD, x=-0.55, y=0.98, z=1.45, tx=0.1, ty=0.50, tz=2.43, fov=50, step=0, hand=0.6), dict(t=8.5, x=-0.50, y=0.96, z=1.52, tx=0.1, ty=0.52, tz=2.43, fov=48, hand=0.5)]

events = [
    sfx(0, 'kaiser/radio', 0.7), dict(t=0.35, actor=K, banner='[RADIO]  "K9 is up. On you."', dur=1.1, color='#e8eef2'),
    sfx(KICK, 'kaiser/doorkick', 1.0), dict(t=KICK, actor=K, shake=1.6, dur=0.3), dict(t=KICK, actor=K, fx='dust', at=[0, 0.05, 0.9], size=0.8), dict(t=KICK, actor=K, fx='bricks', at=[0.3, 0.9, 1.0], color='#4a3421', count=10),
    sfx(2.12, 'kaiser/pin', 0.8), sfx(BANG, 'kaiser/flashbang', 1.0), dict(t=BANG, actor=K, shake=2.0, dur=0.6), dict(t=BANG, actor=V, fx='flash', at=[-0.2, 0.4, -0.6], color='#ffffff', size=5),
    dict(t=BANG + 0.2, actor=V, fx='stars', at=[0, 0.9, 0], count=8)]
events += [sfx(BARK + d, 'kaiser/bark_big', 1.0, pitch=p) for d, p in ((0, 1.0), (0.267, 0.94), (0.6, 1.04))]
events += [sfx(BITE, 'kaiser/bite_1', 1.0), sfx(BITE + 0.12, 'kaiser/growl', 1.0), dict(t=BITE, actor=V, shake=1.4, dur=0.25), dict(t=BITE + 0.12, actor=V, fx='dust', at=[0, 0.02, 0], size=0.8)]
for i, h in enumerate(HITS):
    events += [sfx(h, 'kaiser/bite_1', 0.75, pitch=0.94 + 0.05 * (i % 3)), dict(t=h, actor=V, fx='dust', at=[0, 0.02, -0.3], size=0.5), dict(t=h, actor=V, shake=0.7, dur=0.15)]
events += [sfx(GOOD, 'kaiser/goodboy', 1.0), dict(t=GOOD, actor=K, banner='HANDLER:  "Good boy."', dur=0.95, color='#e8eef2'), sfx(OUT, 'kaiser/static', 0.7)]

scene = dict(
    title='Breach and Clear', end=8.5, bg='#07090a', bodyCam='K9 UNIT 07  KAISER', static=[OUT, 8.51], white=[[BANG, 1.05]], silent=[0, 8.5], actors=[dict(char='victim')],
    status=dict(voice='placeholder: "Good boy." is synthesised speech through a radio filter'), clips=clips, path=path, camera=camera, events=events,
    emitters=[{'from': BANG + 0.1, 'to': 8.3, 'fx': 'dustDrift', 'actor': V, 'at': [0, 0.6, -0.8], 'rate': 5, 'size': 1.2}],
    props=[dict(id='kaiser_flashbang', actor=K, phases=[dict(t=2.1, bone='handslot.r'), dict(t=2.47, floor=[0.25, 0.05, 3.7], dur=0.28, arc=0.55, rot=[0, 0, 540]), dict(t=BANG, hide=True)])],
    set=[dict(model='kaiser_killhouse', keys=[dict(t=0)]),
         dict(model='kaiser_door', keys=[dict(t=0, x=-0.62, z=0.05, yaw=0, roll=0), dict(t=KICK, x=-0.62, yaw=0, roll=0), dict(t=KICK + 0.14, yaw=-104, roll=3, ease='out'), dict(t=KICK + 0.34, yaw=-84, roll=5), dict(t=KICK + 0.6, yaw=-95, roll=4)])])
scene['set'][0]['keys'][0]['x'] = 0

d = json.load(open(DATA, encoding='utf-8'))
d['scenes']['kaiser_breach'] = scene
raw = open(DATA, encoding='utf-8').read()
json.dump(d, open(DATA, 'w', encoding='utf-8'), indent=1 if raw.startswith('{\n "') else 2 if raw.startswith('{\n  "') else None, ensure_ascii='\\u' in raw)
print('kaiser_breach', len(events), 'events ->', os.path.normpath(DATA))
