"""Cairn's sounds, made here (nothing recorded):  python3 sounds.py
  sounds/cairn/*.wav     his weight, his shell, his braces, and the crystal: growing, snapping, breaking (his moves' own, and Audio/Sfx.cs)
  sounds/voice, lines    his grunts, growls and complaints; announcer and crowd: macOS speech, placeholders for a recorded voice
                         (needs `say`; without it those files are left as they are)
Swap any of them for a recording of the same name."""
import os
import subprocess
import sys

import numpy as np

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '../kit'))
from synth import R, T, announce, band, crack, curve, env, formants, mix, noise, rng, room, save, thump, tone, voice

THROAT = [(260, 110, 1.0), (620, 150, 0.7), (1750, 380, 0.22)]                                 # an old one, very low, through his nose


def growl(s, p=52, up=1.2, rough=0.9, shape=((0, 0), (0.12, 1), (0.6, 0.85), (1, 0))):
    return formants(voice(s, [(0, p), (0.4, p * up), (1, p * 0.8)], rough=rough, breath=0.5, jitter=0.06), THROAT) * env(s, shape)


def huff(s, a, b, c, rough=0.75):
    return formants(voice(s, [(0, a), (0.2, b), (1, c)], rough=rough, breath=0.55, jitter=0.03), THROAT) * env(s, [(0, 0), (0.06, 1), (0.5, 0.75), (1, 0)])


def glass(s, f, d=7, bright=1.0):
    """Crystal struck: high, clear, its partials not in tune."""
    return sum(a * tone(s, f * r, d * (1 + 0.45 * i)) for i, (r, a) in enumerate(((1, 1), (1.47, 0.7), (2.09, 0.6 * bright), (2.76, 0.5 * bright), (3.94, 0.35 * bright), (5.21, 0.25 * bright))))


def tinkle(s, n, lo=1800, hi=5200, late=2.0):
    """Bits of it coming down: thick at first, then the odd one."""
    return mix(*[((s - 0.2) * rng.random() ** late, rng.uniform(0.25, 0.8) * glass(rng.uniform(0.08, 0.2), rng.uniform(lo, hi), 6)) for _ in range(n)])


def shell(s, f=150, d=9):
    """His shell: thick horn over rock, dull and hollow."""
    return mix((0, 0.8 * crack(0.03, 300, 3500)), (0, thump(s, f, f * 0.4)), (0, 0.35 * tone(s, f * 2.7, d)), (0, 0.2 * tone(s, f * 4.3, d * 1.5)))


def grind(s, lo=90, hi=900, rate=26):
    return band(noise(s), lo, hi) * (0.55 + 0.45 * np.sign(np.sin(2 * np.pi * np.cumsum(curve(s, [(0, rate), (1, rate * 0.7)])) / R))) * env(s, [(0, 0), (0.2, 1), (0.7, 0.8), (1, 0)]) * 3


whoosh = lambda s, lo, hi: band(noise(s), lo, hi) * env(s, [(0, 0), (0.45, 1), (1, 0)]) * 2.4

if __name__ == '__main__':
    k3 = (1.0, 0.92, 1.09)
    for i, k in enumerate(k3):
        # him, moving
        save(f'cairn/swing_{i + 1}', mix((0, whoosh(0.26, 160 * k, 1300 * k)), (0.02, 0.35 * whoosh(0.22, 60, 260))), 0.5)
        save(f'cairn/heavy_{i + 1}', mix((0, whoosh(0.42, 90 * k, 800 * k)), (0.05, 0.5 * whoosh(0.34, 40, 170))), 0.62)
        save(f'cairn/grunt_{i + 1}', mix((0, 0.8 * huff(0.24, 74 * k, 96 * k, 60 * k)), (0, 0.35 * grind(0.22))), 0.5)
        save(f'cairn/chip_{i + 1}', mix((0, crack(0.03, 1500, 9000)), (0, 0.7 * glass(0.22, 1480 * k, 8)), (0.04, 0.5 * tinkle(0.35, 5))), 0.5)
        # breaking on somebody
        save(f'cairn/crunch_{i + 1}', mix((0, crack(0.08, 700, 9000)), (0, 0.7 * thump(0.16, 180, 60)), (0, 0.8 * glass(0.4, 920 * k, 7)), (0.03, 0.7 * tinkle(0.6, 12))), 0.8)
        save(f'cairn/step_{i + 1}', mix((0, thump(0.18, 92 * k, 34)), (0, 0.35 * crack(0.06, 150, 1500))), 0.6)
    save('cairn/shellBash', mix((0, 1.2 * shell(0.36, 128)), (0, 0.6 * thump(0.3, 95, 30)), (0.02, 0.3 * glass(0.25, 700, 9))), 0.9)
    save('cairn/roll', mix((0, 0.8 * grind(0.6, 60, 700, 17)), *[(0.08 + 0.17 * i, (0.8 - 0.15 * i) * shell(0.16, 120 - 8 * i)) for i in range(3)]), 0.65)
    save('cairn/spin', mix((0, whoosh(0.45, 120, 900) * (0.6 + 0.4 * np.sin(2 * np.pi * 9 * T(0.45)))), (0.1, 0.4 * grind(0.3, 80, 600, 30))), 0.55)
    save('cairn/sweep', mix((0, whoosh(0.34, 140, 1500)), (0.10, 0.7 * grind(0.22, 200, 2200, 45))), 0.55)
    save('cairn/reach', whoosh(0.24, 130, 1000), 0.4)
    save('cairn/stomp', room(mix((0, 1.3 * thump(0.36, 96, 28)), (0, 0.7 * crack(0.12, 120, 2200)), (0.05, 0.4 * crack(0.22, 200, 2600, 6))), 0.3, 0.15), 0.85)
    save('cairn/slam', room(mix((0, 1.5 * thump(0.6, 92, 24)), (0, crack(0.16, 100, 4200)), (0.03, 0.8 * crack(0.45, 140, 2400, 6)), (0.02, 0.6 * shell(0.4, 105))), 0.5, 0.22), 0.97)
    save('cairn/knuckles', mix(*[(0.035 * i + rng.uniform(0, 0.012), rng.uniform(0.5, 1) * crack(0.03, 900, 6500)) for i in range(5)]), 0.5)
    save('cairn/grumble', growl(0.75, 46, 1.25), 0.55)
    # into his shell and out
    save('cairn/shellIn', mix((0, 0.6 * whoosh(0.2, 120, 900)), (0.09, 0.6 * grind(0.16, 120, 1100, 40)), (0.17, shell(0.32, 118))), 0.75)
    save('cairn/shellOut', mix((0, 0.9 * shell(0.2, 150)), (0.02, 0.5 * whoosh(0.2, 160, 1200)), (0.06, 0.4 * tinkle(0.35, 5))), 0.7)
    # the crystal
    save('cairn/pick', mix((0, 0.7 * grind(0.14, 700, 4500, 60)), (0.10, 0.6 * glass(0.24, 1320, 8))), 0.5)
    save('cairn/flick', mix((0, crack(0.02, 2000, 9000)), (0, glass(0.6, 2350, 5)), (0.08, 0.3 * whoosh(0.25, 900, 5000))), 0.5)
    save('cairn/snap', mix((0, crack(0.05, 600, 9000)), (0, 0.9 * glass(0.4, 780, 7)), (0, 0.6 * thump(0.12, 200, 80)), (0.05, 0.5 * tinkle(0.4, 7))), 0.8)
    save('cairn/boost', room(mix((0, crack(0.10, 300, 8000)), (0, 1.2 * thump(0.4, 130, 34)), (0.01, 0.9 * glass(0.5, 640, 6)), (0.03, 0.8 * tinkle(0.8, 16)), (0.03, 0.8 * whoosh(0.6, 150, 2200))), 0.35, 0.18), 0.92)
    s = 1.0
    rise = np.sin(2 * np.pi * np.cumsum(curve(s, [(0, 330), (1, 880)])) / R) * env(s, [(0, 0), (0.8, 1), (1, 0)])
    save('cairn/plating', room(mix((0, 0.35 * rise), *[(0.07 * i, (0.5 + 0.07 * i) * glass(0.4, 640 * 1.19 ** i, 8)) for i in range(7)], (0.48, crack(0.08, 700, 8000)), (0.48, 1.0 * shell(0.4, 140)), (0.48, 0.7 * glass(0.9, 990, 4))), 0.5, 0.25), 0.85)
    save('cairn/platingOff', mix((0, 0.7 * crack(0.08, 900, 8000)), (0.02, tinkle(0.8, 16, 1400, 4200, 1.4))), 0.55)
    save('cairn/full', mix((0, 0.7 * glass(0.9, 1175, 4)), (0.09, 0.6 * glass(0.9, 1760, 4))), 0.35)
    save('cairn/lost', mix((0, crack(0.05, 1000, 9000)), (0, 0.6 * glass(0.25, 1100, 8)), (0.04, 0.7 * tinkle(0.55, 10))), 0.55)
    save('cairn/bounce', mix((0, crack(0.05, 700, 8000)), (0, 0.9 * thump(0.16, 170, 60)), (0, 0.7 * glass(0.35, 700, 8)), (0.03, 0.7 * tinkle(0.5, 9))), 0.75)
    save('cairn/break', mix((0, crack(0.09, 600, 9000)), (0, 0.6 * thump(0.14, 200, 70)), (0.01, tinkle(0.7, 18))), 0.75)
    # his Circuit Breaker
    s = 1.9
    save('cairn/roar', room(mix((0, growl(s, 58, 1.7, 0.85, ((0, 0), (0.12, 1), (0.7, 0.9), (1, 0)))), (0.03, 0.8 * growl(s, 87, 1.55, 0.95, ((0, 0), (0.16, 1), (0.6, 0.8), (1, 0)))), (0, 0.3 * band(noise(s), 200, 2400) * env(s, [(0, 0), (0.2, 1), (1, 0)]) * 2)), 0.7, 0.28), 0.97)
    for i, k in enumerate((1.0, 0.86, 0.74)):
        save(f'cairn/grow_{i + 1}', room(mix((0, 0.8 * grind(0.5, 150, 2600, 34)), *[(0.05 * j, (0.4 + 0.1 * j) * glass(0.35, 520 * k * 1.22 ** j, 7)) for j in range(6)], (0.30, crack(0.12, 300, 7000)), (0.30, 0.9 * thump(0.35, 110 * k, 32))), 0.4, 0.2), 0.88)
    save('cairn/volley', mix((0, crack(0.08, 400, 8000)), (0, 1.1 * thump(0.26, 165, 42)), (0, 0.6 * glass(0.3, 820, 8)), (0.02, 0.6 * whoosh(0.4, 300, 3600))), 0.82)
    save('cairn/shatter', room(mix((0, crack(0.2, 300, 9000)), (0, 0.8 * thump(0.4, 120, 34)), (0, 0.7 * glass(0.7, 560, 5)), (0.02, 1.2 * tinkle(1.5, 42, 1300, 5600, 1.6))), 0.5, 0.25), 0.92)

    for i, k in enumerate((1.0, 1.1, 0.91)):
        save(f'voice/cairn_grunt_{i + 1}', huff(0.22, 84 * k, 112 * k, 66 * k, 0.8), 0.6)
    save('voice/cairn_gruntHeavy_1', growl(0.46, 74, 1.4), 0.82)
    save('voice/cairn_gruntHeavy_2', mix((0, huff(0.42, 88, 140, 70, 0.85)), (0, 0.4 * growl(0.42, 60))), 0.82)
    save('voice/cairn_damage_1', huff(0.24, 118, 150, 84, 0.55), 0.65)
    save('voice/cairn_damage_2', huff(0.28, 106, 134, 78, 0.7), 0.62)
    save('voice/cairn_damageHeavy_1', huff(0.50, 124, 184, 78, 0.65), 0.78)
    save('voice/cairn_ko_1', huff(1.0, 136, 205, 66, 0.6), 0.82)
    save('voice/cairn_ko_2', growl(1.25, 118, 1.4, 0.7), 0.8)
    # what he says: a long breath out through his nose, and a complaint
    sigh = band(noise(0.7), 250, 2200) * env(0.7, [(0, 0), (0.15, 1), (1, 0)]) * 1.2
    save('lines/cairn_spawn', room(mix((0, growl(0.95, 50, 1.35)), (0.9, 0.6 * sigh))), 0.85)
    save('lines/cairn_taunt_1', room(mix((0, huff(0.3, 70, 96, 62)), (0.38, growl(0.8, 48, 1.3)))), 0.85)
    save('lines/cairn_victory', room(mix((0, 0.6 * sigh), (0.55, growl(0.6, 52, 1.4)), (1.25, huff(0.36, 80, 104, 58))), 0.5, 0.22), 0.85)
    try:
        announce('cairn', 'Tooga', ())  # (Tuga, spelled as it's said; his files keep the id cairn)
    except (OSError, subprocess.CalledProcessError) as e:
        print('no speech on this machine: announcer and crowd not made', e)
