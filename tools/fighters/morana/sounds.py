"""Morana's sounds, made here (nothing recorded):   python3 sounds.py
  sounds/morana/*.wav    her wings, claws and boots, the gun and its hose, gas, resin, the needle (moves.py's sfx events, Audio/Sfx.cs, data/sounds.json)
  sounds/voice, lines    a wasp behind a gas mask: short, low, breathed more than spoken
  sounds/announcer       this computer's own speech, placeholders for a recorded voice
Swap any of them for a recording of the same name."""
import os
import subprocess
import sys

import numpy as np

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '../kit'))
from synth import R, T, announce, band, crack, curve, env, formants, mix, noise, rng, room, save, thump, tone, voice  # noqa: E402

MASK = [(430, 120, 1.0), (980, 190, .55), (2150, 380, .22)]                            # a throat, and a filter in front of it
TAU = 2 * np.pi
air = lambda s, lo, hi, pts: band(noise(s), lo, hi) * env(s, pts) * 2.2
sweep = lambda s, pts: np.sin(TAU * np.cumsum(curve(s, pts)) / R)
steel = lambda s, f, d: sum(a * tone(s, f * r, d * q) for a, r, q in ((1, 1, 1), (.6, 2.76, 1.4), (.35, 5.4, 2)))
swing = lambda s, k=1.0: air(s, 420 * k, 6200 * k, [(0, 0), (.35, .5), (.5, 1), (.7, .3), (1, 0)])
hollow = lambda s, f, d=16: mix((0, steel(s, f, d)), (0, .5 * thump(min(s, .12), f * .5, f * .25)), (0, .6 * crack(.02, 900, 5200)))


def buzz(s, pts, amp, rough=.25):
    """Four wings: a hard-edged hum and the air they throw."""
    p = np.cumsum(curve(s, pts)) / R
    w = sum(np.sin(TAU * p * k) / k ** .8 for k in range(1, 9)) * (1 + rough * np.sin(TAU * p * .5))
    return (.30 * w + .5 * band(noise(s), 300, 3200) * (.5 + .5 * np.sin(TAU * p))) * env(s, amp)


def rake(s, k=1.0):
    """Four claws arriving one behind another."""
    return mix((0, swing(s, k)), *[(s * .36 + .012 * i, .42 * band(noise(.08), 1700 * k, 9000) * env(.08, [(0, 0), (.1, 1), (1, 0)])) for i in range(4)])


def gas(s, pts, k=1.0):
    """Let out through a nozzle: a tight hiss with some throat in it."""
    m = env(s, pts)
    return (1.3 * band(noise(s), 1500 * k, 9500) + .8 * band(noise(s), 240 * k, 900 * k)) * m


def wet(s, a, b):
    """Something thick being moved."""
    x = sum(np.sin(TAU * np.cumsum(curve(s, [(0, a * r), (.4, b * r), (1, a * .7 * r)])) / R + i) * u for i, (r, u) in enumerate(((1, 1), (1.7, .5), (2.6, .3))))
    return (.5 * x + .8 * band(noise(s), 200, 1700)) * env(s, [(0, 0), (.12, 1), (.45, .5), (1, 0)])


def breath(s, k=1.0):
    """In, and out through the filter."""
    n = band(noise(s), 260 * k, 2100 * k)
    return n * env(s, [(0, 0), (.22, .75), (.40, .1), (.48, .08), (.62, 1), (1, 0)]) * 1.8 + .25 * band(noise(s), 90, 260) * env(s, [(0, 0), (.45, 0), (.62, 1), (1, 0)])


def cry(s, a, b, c, rough=.35, breathy=.45):
    x = formants(voice(s, [(0, a), (.3, b), (1, c)], rough=rough, breath=breathy, jitter=.02), MASK) * env(s, [(0, 0), (.07, 1), (.55, .8), (1, 0)])
    x = x / np.abs(x).max() + .20 * band(noise(s), 1500, 5200) * env(s, [(0, 0), (.1, 1), (1, 0)])       # (the valve)
    return x / np.abs(x).max()


def main():
    S = lambda n, x, v: save('morana/' + n, x, v)
    S('swipe', rake(.20, 1.10), .5)
    S('swipe2', rake(.21, .95), .5)
    S('swipeBig', mix((0, rake(.30, .80)), (0, .6 * air(.28, 160, 1700, [(0, 0), (.5, 1), (1, 0)]))), .7)
    S('rake', mix((0, rake(.24, 1.0)), (.06, .7 * rake(.20, 1.18))), .6)
    S('claws', mix(*[(.10 * i, (1 - .12 * i) * rake(.18, 1.0 + .07 * i)) for i in range(3)]), .55)
    S('spin', mix(*[(.09 * i, (.95 - .12 * i) * swing(.18, .85 + .06 * i)) for i in range(4)], (0, .35 * buzz(.5, [(0, 150), (.4, 210), (1, 140)], [(0, 0), (.3, 1), (1, 0)]))), .55)
    S('thud', mix((0, thump(.20, 150, 46)), (0, .8 * crack(.05, 260, 2600, 9)), (.01, .25 * air(.14, 300, 2200, [(0, 0), (.1, 1), (1, 0)]))), .8)
    S('slam', mix((0, 1.3 * thump(.34, 128, 38)), (0, crack(.08, 220, 2600, 9)), (.01, .4 * hollow(.35, 260, 12))), .9)
    S('buzz', buzz(.34, [(0, 130), (.3, 220), (1, 150)], [(0, 0), (.25, 1), (1, 0)]), .5)
    S('wings', buzz(.55, [(0, 110), (.35, 235), (1, 190)], [(0, 0), (.2, 1), (.7, .7), (1, 0)]), .45)
    S('fly', mix((0, buzz(.75, [(0, 120), (.18, 290), (1, 170)], [(0, 0), (.12, 1), (.6, .7), (1, 0)])), (0, .8 * air(.6, 220, 3000, [(0, 0), (.2, 1), (1, 0)])), (0, .5 * thump(.16, 170, 60))), .75)
    S('draw', mix((0, .5 * crack(.02, 800, 5200)), (.02, .6 * air(.16, 500, 3600, [(0, 0), (.6, 1), (1, 0)])), (.10, .55 * hollow(.22, 420, 20))), .5)
    S('pipe', mix((0, .8 * air(.18, 300, 3400, [(0, 0), (.6, 1), (1, 0)])), (.09, .8 * hollow(.40, 330, 9))), .65)
    S('blast', mix((0, crack(.07, 300, 7000, 7)), (0, 1.2 * thump(.34, 150, 36)), (.01, 1.1 * gas(.6, [(0, 0), (.04, 1), (.3, .5), (1, 0)], .8))), .88)
    S('vent', gas(.42, [(0, 0), (.06, 1), (.4, .55), (1, 0)]), .5)
    S('whip', mix((0, air(.18, 600, 5200, [(0, 0), (.8, 1), (1, .2)])), (.13, 1.1 * crack(.035, 900, 8000, 14)), (.13, .4 * wet(.14, 130, 210))), .65)
    S('slosh', mix((0, wet(.34, 95, 170)), (.12, .6 * wet(.26, 120, 80))), .5)
    S('needle', mix((0, air(.13, 1500, 11000, [(0, 0), (.8, 1), (1, 0)])), (.07, .5 * steel(.35, 3100, 9)), (.07, .4 * thump(.08, 240, 100))), .6)
    S('reach', mix((0, air(.17, 420, 3600, [(0, 0), (.55, 1), (1, 0)])), (.06, .25 * crack(.02, 900, 5200))), .42)
    S('click', mix((0, crack(.015, 1500, 8000)), (.03, .5 * steel(.12, 980, 30))), .45)
    S('tap', mix((0, .7 * steel(.16, 2350, 26)), (0, .6 * crack(.012, 1800, 9000))), .35)
    S('coil', mix(*[(.045 * i, (.6 + .06 * i) * mix((0, crack(.015, 700, 4200)), (0, .3 * steel(.06, 620 + 40 * i, 34)))) for i in range(6)], (0, .4 * air(.32, 200, 1400, [(0, 0), (.8, 1), (1, 0)]))), .5)
    S('inject', mix((0, crack(.03, 700, 6500)), (0, .7 * thump(.12, 210, 80)), (.04, .8 * gas(.7, [(0, 0), (.1, .5), (.8, 1), (1, 0)], 1.3)), (.05, .5 * sweep(.75, [(0, 160), (1, 520)]) * env(.75, [(0, 0), (.3, .6), (.9, 1), (1, 0)])), (.05, .4 * wet(.7, 150, 260))), .75)
    S('pull', mix((0, wet(.16, 240, 110)), (.02, .6 * air(.2, 700, 6000, [(0, 0), (.3, 1), (1, 0)])), (.05, .35 * steel(.3, 2700, 9))), .55)
    S('pressure', mix((0, .7 * sweep(1.1, [(0, 90), (1, 340)]) * env(1.1, [(0, 0), (.85, 1), (1, 0)])), (0, .7 * gas(1.1, [(0, 0), (.9, 1), (1, 0)], 1.2)), *[(t, .35 * hollow(.12, 500 + 260 * t, 24)) for t in (.1, .45, .7, .88, .98)]), .7)
    S('beep', mix((0, .7 * tone(.10, 1760, 8)), (0, .25 * tone(.10, 3520, 12))), .3)
    S('screw', mix(*[(.07 * i, .7 * mix((0, crack(.02, 900, 5200)), (0, .3 * steel(.05, 1250, 40)))) for i in range(5)], (0, .3 * air(.34, 1200, 5200, [(0, 0), (.5, 1), (1, 0)]))), .42)
    S('breath', breath(1.5), .5)
    S('scrape', mix((0, band(noise(.4), 700, 5200) * (.55 + .45 * np.sin(TAU * 31 * T(.4))) * env(.4, [(0, 0), (.2, 1), (1, 0)]) * 2), (0, .3 * steel(.4, 720, 7))), .42)
    # her rules (Audio/Sfx.cs)
    S('maskOff', mix((0, crack(.03, 700, 5600, 9)), (.02, 1.1 * gas(.5, [(0, 0), (.05, 1), (.3, .4), (1, 0)])), (0, .7 * thump(.14, 220, 80)), (.05, .5 * hollow(.35, 560, 12)), (.38, .5 * cry(.40, 210, 300, 170, .55, .5))), .8)
    S('dry', mix(*[(.11 * i, (.8 - .16 * i) * gas(.07, [(0, 0), (.15, 1), (1, 0)], 1.2)) for i in range(4)], (.02, .6 * crack(.02, 900, 5200)), (.42, .5 * hollow(.12, 640, 26))), .5)
    S('glob', mix((0, .8 * thump(.13, 260, 90)), (0, wet(.24, 170, 330)), (.02, .5 * air(.16, 250, 1800, [(0, 0), (.2, 1), (1, 0)]))), .62)
    S('sizzle', gas(.22, [(0, 0), (.2, 1), (1, 0)], 1.5) * (.6 + .4 * np.sign(np.sin(TAU * 43 * T(.22)))), .35)
    S('choke', mix(*[(t, v * formants(band(noise(.13), 180, 3200) * env(.13, [(0, 0), (.1, 1), (1, 0)]), [(520, 160, 1), (1250, 260, .6)]) * 3) for t, v in ((0, 1), (.17, .8), (.40, .95))]), .6)
    S('ignite', mix((0, crack(.05, 400, 6000, 8)), (0, .9 * thump(.24, 190, 50)), (.01, .9 * gas(.4, [(0, 0), (.06, 1), (1, 0)], .9))), .75)
    S('clear', air(.6, 220, 1700, [(0, 0), (.3, 1), (1, 0)]), .3)
    S('goo', mix((0, 1.2 * thump(.36, 150, 40)), (0, .8 * crack(.06, 260, 4200, 8)), (.01, 1.2 * wet(.40, 210, 90)), *[(.12 + .05 * i, .4 * wet(.12, 260 + 40 * i, 150)) for i in range(4)]), .85)
    s = 2.6
    S('burst', room(mix((0, crack(.12, 260, 9000, 6)), (0, 1.6 * thump(1.1, 82, 26)), (0, 1.5 * band(noise(s), 30, 260) * env(s, [(0, 0), (.02, 1), (.3, .55), (1, 0)]) * 2.4), (.02, 1.0 * gas(1.6, [(0, 0), (.03, 1), (.3, .5), (1, 0)], .8)),
                        *[(float(t), float(v) * steel(.35, float(f), 11)) for t, v, f in zip(rng.uniform(.05, 1.2, 26), rng.uniform(.08, .30, 26), rng.uniform(2200, 5600, 26))]), .7, .3), .95)      # (the glass comes down after it)
    n = np.arange(2 * R) / R                                                             # (loops: whole turns in two seconds, a filtered noise that meets itself)
    hiss = lambda seed, lo, hi: band(np.random.default_rng(seed).uniform(-1, 1, 2 * R), lo, hi)
    S('gas_loop', 1.5 * hiss(3, 1500, 9000) * (.88 + .12 * np.sin(TAU * 9 * n)) + 1.1 * hiss(4, 220, 800), .4)
    S('cloud_loop', 1.6 * hiss(5, 300, 3400) * (.75 + .25 * np.sin(TAU * 1.5 * n)) + .5 * np.sin(TAU * 58 * n) * (.7 + .3 * np.sin(TAU * 3 * n)) + .8 * hiss(6, 40, 160), .5)

    for i, k in enumerate((1.0, 1.09, .93)):
        save(f'voice/morana_grunt_{i + 1}', cry(.13, 205 * k, 250 * k, 170 * k, .25, .7), .45)
    save('voice/morana_gruntHeavy_1', cry(.30, 220, 330, 170, .5), .68)
    save('voice/morana_gruntHeavy_2', cry(.34, 250, 360, 185, .55), .68)
    save('voice/morana_damage_1', cry(.17, 300, 270, 190, .3), .55)
    save('voice/morana_damage_2', cry(.19, 265, 315, 195, .35), .55)
    save('voice/morana_damageHeavy_1', cry(.42, 310, 410, 180, .55), .7)
    save('voice/morana_ko_1', cry(.95, 330, 480, 150, .55), .78)
    save('voice/morana_ko_2', mix((0, cry(.85, 400, 440, 140, .5)), (.1, .3 * buzz(.8, [(0, 240), (1, 90)], [(0, 0), (.2, 1), (1, 0)]))), .78)
    save('lines/morana_spawn', room(mix((0, breath(1.3, .9)), (1.05, .7 * crack(.02, 900, 5200)), (1.08, .5 * hollow(.25, 520, 16)))), .7)
    save('lines/morana_taunt_1', room(mix((0, cry(.16, 190, 175, 150, .4, .7)), (.24, cry(.30, 180, 160, 125, .45, .7)))), .6)
    save('lines/morana_victory', room(mix((0, .8 * buzz(.5, [(0, 130), (.4, 220), (1, 130)], [(0, 0), (.3, 1), (1, 0)])), (.55, breath(1.4, .85)))), .7)
    try:
        announce('morana', 'More ah nah')
    except (OSError, subprocess.CalledProcessError, IndexError) as e:
        print('no speech on this machine: announcer and crowd not made', e)


if __name__ == '__main__':
    main()
