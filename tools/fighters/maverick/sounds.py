"""Maverick's sounds, made here (nothing recorded):   python3 sounds.py
  sounds/maverick/*.wav  wings, bill, fuses, bombs, and the ones his Final Smash is filmed with (Audio/Sfx.cs, the moves' own sfx events, film.py)
  sounds/voice, lines    a big bird's voice: a honk with a deep pouch to ring in, and very sure of itself
  sounds/announcer       this computer's own speech, placeholders for a recorded voice
Swap any of them for a recording of the same name."""
import os
import subprocess
import sys

import numpy as np

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '../kit'))
from synth import R, T, announce, band, crack, curve, env, formants, mix, noise, rng, room, save, thump, tone, voice  # noqa: E402

BILL = [(520, 130, 1.0), (1180, 210, .8), (2350, 420, .45)]                             # a long hard bill
POUCH = [(210, 70, 1.0), (640, 150, .5)]                                                # and what hangs under it
air = lambda s, lo, hi, pts: band(noise(s), lo, hi) * env(s, pts) * 2.2
sweep = lambda s, pts: np.sin(2 * np.pi * np.cumsum(curve(s, pts)) / R)
wing = lambda s, k=1.0: air(s, 110 * k, 1500 * k, [(0, 0), (.30, 1), (.55, .5), (1, 0)]) + .5 * air(s, 1200 * k, 5200 * k, [(0, 0), (.35, 1), (1, 0)])
clack = lambda k=1.0: mix((0, crack(.028, 900 * k, 6200 * k)), (0, .5 * tone(.07, 640 * k, 40)), (0, .4 * thump(.05, 260 * k, 140)))
metal = lambda s, f, d: sum(a * tone(s, f * r, d * q) for a, r, q in ((1, 1, 1), (.6, 2.76, 1.4), (.35, 5.4, 2)))


def honk(s, a, b, c, rough=.35):
    x = voice(s, [(0, a), (.3, b), (1, c)], rough=rough, breath=.18, jitter=.02)
    x = (formants(x, BILL) + .7 * formants(x, POUCH)) * env(s, [(0, 0), (.06, 1), (.65, .8), (1, 0)])
    return x / np.abs(x).max()


def fizz(s):
    """A fuse."""
    return band(noise(s), 3300, 13000) * (.55 + .45 * np.clip(band(noise(s), 6, 60) * 4, -1, 1)) * env(s, [(0, 0), (.08, 1), (.9, .8), (1, 0)]) * 2


def blast(s, deep=1.0, k=1.0):
    """Crack, body, and a tail of rubble and smoke."""
    return mix((0, crack(.10, 260 * k, 6500 * k, 7)), (0, 1.35 * thump(.46 * s, 140 * k, 34 * k)), (.01, 1.2 * deep * band(noise(.9 * s), 40, 420 * k) * env(.9 * s, [(0, 0), (.04, 1), (.35, .45), (1, 0)]) * 3),
               (.03, .5 * air(.6 * s, 500 * k, 3600 * k, [(0, 0), (.05, 1), (1, 0)])))


def rush(s, pts, lo=250, hi=2600):
    """Wind going by, its body moving with pts."""
    m = curve(s, pts)
    return (band(noise(s), 90, lo * 2) * 1.2 + band(noise(s), lo, hi) * m + .5 * band(noise(s), hi, hi * 3) * m ** 2) * m * 2


if __name__ == '__main__':
    S = lambda n, x, v: save('maverick/' + n, x, v)
    for i, k in enumerate((1.0, 1.12, .92)):
        S(f'peck_{i + 1}', clack(k), .5)
        S(f'flap_{i + 1}', mix((0, wing(.24, k)), (.07, .5 * thump(.09, 150 * k, 70))), .5)
    S('skim', mix((0, rush(.55, [(0, 0), (.25, 1), (1, 0)], 400, 3000)), (0, .3 * crack(.05, 500, 3000))), .5)
    S('swing', air(.24, 260, 3400, [(0, 0), (.5, 1), (1, 0)]), .5)
    S('gape', mix((0, air(.14, 300, 2200, [(0, 0), (.7, 1), (1, 0)])), (0, .5 * sweep(.14, [(0, 170), (1, 420)]) * env(.14, [(0, 0), (.7, 1), (1, 0)]))), .4)
    S('clack', mix((0, 1.3 * clack(.72)), (0, 1.0 * thump(.12, 210, 80)), (.02, .35 * clack(1.3))), .85)
    S('slap', mix((0, crack(.05, 380, 3400, 12)), (0, .9 * thump(.10, 210, 85))), .6)
    S('fuse', fizz(.55), .35)
    S('boom', mix((0, blast(1.0)), (.10, .25 * metal(.5, 180, 7))), .95)
    S('flak', blast(.55, .7, 1.45), .7)
    S('slam', mix((0, 1.2 * thump(.30, 135, 44)), (0, crack(.07, 260, 2800, 9)), (0, .5 * wing(.26))), .85)
    S('spin', mix(*[(.11 * i, (.9 - .1 * i) * wing(.17, 1.05 + .05 * i)) for i in range(4)]), .5)
    S('clap', mix((0, crack(.035, 600, 5200)), (0, .8 * thump(.10, 190, 85)), (0, 1.0 * wing(.22, 1.2))), .7)
    S('dive', mix((0, rush(.65, [(0, 0), (.6, 1), (1, .2)], 350, 3200)), (0, .28 * sweep(.6, [(0, 980), (1, 520)]) * env(.6, [(0, 0), (.4, 1), (1, 0)]))), .6)
    S('kick', mix((0, air(.13, 300, 3000, [(0, 0), (.5, 1), (1, 0)])), (.05, .8 * thump(.10, 200, 80))), .55)
    whistle = lambda s, a, b, v: (sweep(s, [(0, a), (1, b)]) + .25 * sweep(s, [(0, 2 * a), (1, 2 * b)])) * env(s, v) + .10 * band(noise(s), b, a * 2) * env(s, v)
    S('whistle', whistle(.55, 2300, 1100, [(0, 0), (.2, .7), (.9, 1), (1, 0)]), .32)
    S('click', mix((0, crack(.015, 1500, 8000)), (.03, .5 * metal(.12, 900, 30))), .45)
    S('load', mix((0, .7 * crack(.02, 800, 5000)), (.05, crack(.025, 500, 3600)), (.05, .5 * metal(.20, 520, 22)), (.05, .6 * thump(.06, 190, 100))), .5)
    S('rattle', mix(*[(t, v * mix((0, crack(.02, 500, 3800)), (0, .4 * thump(.05, 260, 140)))) for t, v in ((0, 1), (.07, .7), (.13, .85), (.22, .5))]), .45)
    S('swoop', mix((0, rush(.50, [(0, 0), (.35, 1), (1, 0)], 400, 4200)), (0, .5 * wing(.26, 1.2))), .65)
    S('gather', mix((0, air(.30, 150, 1400, [(0, 0), (.85, 1), (1, 0)])), (.0, .3 * sweep(.30, [(0, 90), (1, 210)]) * env(.30, [(0, 0), (.85, 1), (1, 0)]))), .5)
    S('bigflap', mix((0, 1.3 * wing(.50, .7)), (.05, 1.2 * thump(.26, 115, 40)), (.08, .7 * rush(.60, [(0, 0), (.15, 1), (1, 0)]))), .85)
    S('glide', rush(.45, [(0, 0), (.3, .8), (1, 0)], 300, 2200), .3)
    S('stuck', mix((0, 1.1 * thump(.20, 170, 55)), (0, crack(.05, 500, 3600)), (.09, .5 * mix(*[(.05 * i, (.8 ** i) * tone(.10, 190 + 12 * (i % 2), 24)) for i in range(6)]))), .75)
    S('pop', mix((0, crack(.03, 700, 6000)), (0, sweep(.11, [(0, 260), (1, 900)]) * env(.11, [(0, 0), (.15, 1), (1, 0)])), (.05, .4 * wing(.2, 1.2))), .6)
    S('flyby', rush(1.1, [(0, 0), (.42, 1), (.55, .9), (1, 0)], 260, 3400) + .35 * sweep(1.1, [(0, 240), (.45, 220), (.6, 150), (1, 130)]) * env(1.1, [(0, 0), (.45, 1), (1, 0)]), .85)
    S('lick', mix((0, air(.18, 700, 4200, [(0, 0), (.6, 1), (1, 0)])), (.05, .4 * sweep(.12, [(0, 330), (1, 620)]) * env(.12, [(0, 0), (.5, 1), (1, 0)]))), .35)
    S('wind', rush(.9, [(0, 0), (.4, .7), (.6, .5), (1, 0)], 260, 1800), .3)
    S('seat', mix((0, thump(.12, 170, 70)), (0, .5 * crack(.03, 400, 2600)), (.06, .4 * metal(.15, 420, 20))), .5)
    s = 1.7                                                                              # he does the engine himself
    p = curve(s, [(0, 70), (.25, 118), (.6, 128), (.8, 165), (1, 88)])
    putt = np.maximum(0, np.sin(2 * np.pi * np.cumsum(p / 5) / R)) ** 2
    S('engine', formants(voice(s, [(0, 70), (.25, 118), (.6, 128), (.8, 165), (1, 88)], rough=.5, breath=.3), POUCH + BILL[:1]) * (.35 + .65 * putt) * env(s, [(0, 0), (.08, 1), (.9, 1), (1, 0)]), .6)
    S('salute', mix((0, air(.10, 500, 3600, [(0, 0), (.5, 1), (1, 0)])), (.08, .7 * clack(1.1))), .4)
    S('goggles', mix((0, .7 * sweep(.10, [(0, 280), (1, 520)]) * env(.10, [(0, 0), (.8, 1), (1, 0)])), (.11, crack(.03, 700, 5200)), (.11, .5 * thump(.07, 240, 120))), .5)
    S('thumb', mix(*[(.07 * i, .6 * tone(.35, f, 9)) for i, f in enumerate((1318.5, 1975.5))]), .3)
    for i, k in enumerate((1.0, 1.15, .9)):
        S(f'paper_{i + 1}', mix(*[(float(t), float(v) * crack(.02, 1400 * k, 9000)) for t, v in zip(rng.uniform(0, .2, 12), rng.uniform(.3, 1, 12))], (0, .5 * air(.24, 1800 * k, 9000, [(0, 0), (.4, 1), (1, 0)]))), .35)
    S('gulp', mix((0, sweep(.13, [(0, 420), (1, 150)]) * env(.13, [(0, 0), (.2, 1), (1, 0)])), (.10, .8 * sweep(.10, [(0, 150), (1, 300)]) * env(.10, [(0, 0), (.3, 1), (1, 0)])), (0, .4 * thump(.12, 170, 70))), .55)
    # the scene (film.py): the wind up there, the bomb let go of and falling, the whistle the one below hears (light and high; louder and lower till it's cut off), what they think of it, and the end of it all from very far away
    s = 5.9
    S('skywind', (rush(s, [(0, .35), (.15, .6), (.35, .45), (.55, .7), (.8, .55), (1, .5)], 260, 1900)) * env(s, [(0, 0), (.05, 1), (.97, 1), (1, 0)]), .55)
    S('release', mix((0, crack(.05, 400, 4200, 9)), (0, thump(.22, 150, 48)), (.01, .8 * metal(.7, 210, 6)), (.05, .5 * sweep(.10, [(0, 300), (1, 760)]) * env(.10, [(0, 0), (.2, 1), (1, 0)]))), .8)
    S('falling', rush(1.95, [(0, .3), (.3, .8), (.68, .85), (.9, 1), (1, 0)], 330, 3000), .7)
    s = 5.1 - .95
    v = [(0, 0), (.04, .05), (.35, .18), (.7, .5), (1, 1)]
    S('incoming', np.where(T(s) > s - .012, 0, 1) * ((sweep(s, [(0, 2900), (.35, 2350), (.7, 1500), (1, 620)]) + .22 * sweep(s, [(0, 5800), (.35, 4700), (.7, 3000), (1, 1240)])) * curve(s, v) * (1 + .06 * np.sin(2 * np.pi * 6.5 * T(s)))
                                                     + .55 * rush(s, [(0, 0), (.5, .05), (1, .9)], 200, 1500)), .85)
    S('notice', mix((0, .6 * tone(.45, 987.8, 7)), (.07, .6 * tone(.5, 1480, 6)), (0, .5 * crack(.03, 800, 5000))), .4)
    s = 3.2
    S('nuke', room(mix((0, 1.6 * thump(1.5, 62, 24)), (0, 2.2 * band(noise(s), 22, 130) * env(s, [(0, 0), (.05, 1), (.3, .7), (1, 0)]) * 3), (.06, .7 * band(noise(s - .3), 90, 520) * env(s - .3, [(0, 0), (.12, 1), (.45, .35), (1, 0)]) * 2)), .9, .35), .95)

    for i, k in enumerate((1.0, 1.10, .93)):
        save(f'voice/maverick_grunt_{i + 1}', honk(.17, 190 * k, 260 * k, 165 * k), .6)
    save('voice/maverick_gruntHeavy_1', honk(.40, 175, 330, 150, .5), .8)
    save('voice/maverick_gruntHeavy_2', mix((0, honk(.15, 210, 250, 200)), (.14, honk(.34, 205, 365, 160, .5))), .8)
    save('voice/maverick_damage_1', honk(.20, 340, 420, 230, .3), .65)
    save('voice/maverick_damage_2', honk(.24, 300, 375, 205, .4), .62)
    save('voice/maverick_damageHeavy_1', honk(.46, 330, 520, 185, .5), .78)
    save('voice/maverick_ko_1', honk(.95, 380, 560, 150, .4), .82)
    save('voice/maverick_ko_2', mix((0, honk(.30, 400, 500, 360, .4)), (.28, honk(.85, 420, 470, 130, .45))), .8)
    ha = lambda n, a: mix(*[(.15 * i, (1 - .07 * i) * honk(.12, a, a * 1.22, a * .86)) for i in range(n)])
    save('lines/maverick_spawn', room(mix((0, .8 * wing(.4, .8)), (.30, honk(.22, 210, 300, 230)), (.60, honk(.40, 230, 350, 190)))), .85)
    save('lines/maverick_taunt_1', room(ha(4, 235)), .8)
    save('lines/maverick_victory', room(mix((0, honk(.24, 240, 320, 260)), (.26, honk(.24, 270, 360, 290)), (.54, honk(.62, 290, 430, 220))), .5, .22), .85)
    try:
        announce('maverick', 'Maverick')
    except (OSError, subprocess.CalledProcessError, IndexError) as e:
        print('no speech on this machine: announcer and crowd not made', e)
