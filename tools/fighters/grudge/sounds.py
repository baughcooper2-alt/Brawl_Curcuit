"""Grudge's sounds, made here (nothing recorded):  python3 sounds.py
  sounds/grudge/*.wav   her claws, dirt, honey, bees and tiers (Audio/Sfx.cs)
  sounds/voice, lines   her snarls, efforts and yelps; announcer and crowd: macOS speech, placeholders for a recorded voice
                        (needs `say`; without it those files are left as they are)
Swap any of them for a recording of the same name."""
import os
import subprocess
import sys

import numpy as np

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '../kit'))
from synth import R, T, announce, band, beep, crack, curve, env, formants, mix, noise, rng, room, save, thump, tone, voice

THROAT = [(720, 200, 1.0), (1500, 300, 0.8), (2900, 500, 0.45)]                               # small, wide open


def snarl(s, p=170, up=1.35, rough=0.95, shape=((0, 0), (0.08, 1), (0.6, 0.85), (1, 0))):
    x = voice(s, [(0, p), (0.35, p * up), (1, p * 0.85)], rough=rough, breath=0.6, jitter=0.10)
    return formants(x, THROAT) * env(s, shape) * (0.72 + 0.28 * np.sin(2 * np.pi * 31 * T(s)))


def shout(s, a, b, c, rough=0.5):
    x = voice(s, [(0, a), (0.2, b), (1, c)], rough=rough, breath=0.35, jitter=0.03)
    return formants(x, THROAT) * env(s, [(0, 0), (0.05, 1), (0.55, 0.8), (1, 0)])


def gloop(s, f0, f1):
    """Something thick letting go: a bubble's rising note, wet noise round it."""
    return np.sin(2 * np.pi * np.cumsum(curve(s, [(0, f0), (1, f1)])) / R) * env(s, [(0, 0), (0.15, 1), (1, 0)]) + 0.4 * band(noise(s), 300, 1800) * env(s, [(0, 1), (0.4, 0.3), (1, 0)])


def buzz(s, n, lo=190, hi=250):
    out = 0
    for i in range(n):
        f = rng.uniform(lo, hi) * (1 + 0.10 * np.sin(2 * np.pi * rng.uniform(0.6, 2.2) * T(s) + rng.uniform(0, 6)))
        ph = np.cumsum(f) / R
        out = out + (2 * (ph % 1) - 1) * (0.55 + 0.45 * np.sin(2 * np.pi * rng.uniform(0.5, 1.7) * T(s) + rng.uniform(0, 6)))
    return band(out / n, 180, 4200)


rise = lambda s, a, b: np.sin(2 * np.pi * np.cumsum(curve(s, [(0, a), (1, b)])) / R)

if __name__ == '__main__':
    for i in range(3):
        save(f'grudge/claw_{i + 1}', mix((0, crack(0.05, 2500 - 200 * i, 9500)), (0.012, 0.7 * crack(0.05, 1800, 7000)), (0.024, 0.6 * crack(0.09, 900, 5000, 6)), (0, 0.4 * thump(0.07, 240, 130))), 0.6)
        save(f'grudge/dig_{i + 1}', mix((0, 0.9 * thump(0.12, 130 + 12 * i, 60)), (0, band(noise(0.26), 250, 2600) * env(0.26, [(0, 0.3), (0.12, 1), (0.5, 0.35), (1, 0)]) * 2.4), (0.10, 0.5 * band(noise(0.30), 1500, 6500) * env(0.30, [(0, 0), (0.2, 1), (1, 0)]))), 0.7)
    save('grudge/riled', room(mix((0, 0.8 * snarl(0.5, 180)), (0, 0.5 * rise(0.4, 220, 660) * env(0.4, [(0, 0), (0.7, 0.8), (1, 0)])), (0.30, 0.7 * thump(0.25, 150, 60)))), 0.8)
    save('grudge/unhinged', room(mix((0, snarl(0.85, 200, 1.6)), (0, 0.5 * rise(0.45, 200, 990) * env(0.45, [(0, 0), (0.8, 1), (1, 0)])), (0.40, 1.1 * thump(0.45, 130, 40)), (0.40, 0.8 * crack(0.35, 500, 7500, 7))), 0.5, 0.25), 0.95)
    save('grudge/roar', room(mix((0, snarl(1.0, 150, 1.75, shape=((0, 0), (0.12, 1), (0.7, 0.95), (1, 0)))), (0.05, 0.7 * snarl(0.9, 226, 1.6)), (0, 0.9 * thump(0.5, 110, 38))), 0.6, 0.3), 0.95)
    save('grudge/launch', mix((0, crack(0.10, 400, 6000)), (0, 0.9 * thump(0.22, 170, 60)), (0.02, band(noise(0.40), 500, 5200) * env(0.40, [(0, 0.4), (0.15, 1), (1, 0)]) * 2)), 0.85)
    z = sum(np.sign(np.sin(2 * np.pi * f * T(0.7))) * (rng.uniform(0, 1, int(0.7 * R) // 300 + 1).repeat(300)[:int(0.7 * R)] > 0.45) for f in (110, 163, 247))
    save('grudge/zap', room(mix((0, crack(0.09, 1200, 9500)), (0, band(z, 400, 7000) * env(0.7, [(0, 1), (0.3, 0.6), (1, 0)]) * 0.5), (0, 0.8 * thump(0.25, 160, 60)))), 0.85)
    save('grudge/brace', mix((0, 0.8 * thump(0.18, 180, 80)), (0.02, 0.6 * snarl(0.32, 140, 1.1)), (0.02, 0.35 * tone(0.35, 392, 5))), 0.65)
    save('grudge/puff', band(noise(0.55), 350, 2600) * env(0.55, [(0, 0), (0.25, 1), (1, 0)]) * (0.8 + 0.2 * np.sin(2 * np.pi * 9 * T(0.55))), 0.5)
    save('grudge/swirl', mix((0, 0.7 * gloop(0.18, 190, 330)), (0.14, 0.6 * gloop(0.17, 230, 380))), 0.45)
    save('grudge/pop', mix((0, crack(0.02, 700, 4000)), (0.005, gloop(0.11, 300, 900))), 0.6)
    save('grudge/lick', mix((0, band(noise(0.22), 600, 3600) * env(0.22, [(0, 0), (0.5, 1), (1, 0)]) * 1.6), (0.12, 0.8 * gloop(0.13, 420, 240)), (0.34, 0.6 * beep(0.08, 880)), (0.42, 0.6 * beep(0.14, 1174))), 0.65)
    save('grudge/jar_full', mix((0, 0.6 * gloop(0.12, 260, 520)), (0.10, 0.8 * tone(0.5, 1046, 5)), (0.10, 0.4 * tone(0.5, 2093, 6))), 0.55)
    save('grudge/splat', mix((0, 1.2 * thump(0.16, 170, 60)), (0, band(noise(0.30), 200, 2400) * env(0.30, [(0, 1), (0.3, 0.5), (1, 0)]) * 2), (0.05, 0.7 * gloop(0.16, 480, 180)), (0.13, 0.5 * gloop(0.14, 380, 160)), (0.22, 0.4 * gloop(0.13, 420, 150))), 0.85)
    save('grudge/hive', mix((0, 1.1 * thump(0.2, 190, 70)), (0, crack(0.12, 300, 4200)), (0.05, 0.7 * crack(0.16, 700, 5200, 7)), (0.03, 0.6 * gloop(0.2, 360, 160))), 0.9)
    save('grudge/bees', buzz(5.0, 14) * env(5.0, [(0, 0), (0.05, 1), (0.8, 0.8), (1, 0)]), 0.55)
    save('grudge/flick', mix((0, crack(0.02, 2200, 9000)), (0.01, 0.5 * rise(0.14, 1900, 3400) * env(0.14, [(0, 1), (1, 0)]))), 0.5)

    for i, k in enumerate((1.0, 1.13, 0.9)):
        save(f'voice/grudge_grunt_{i + 1}', shout(0.17, 250 * k, 340 * k, 210 * k, 0.75), 0.6)
    save('voice/grudge_gruntHeavy_1', snarl(0.36, 230, 1.5), 0.8)
    save('voice/grudge_gruntHeavy_2', mix((0, shout(0.32, 260, 470, 240, 0.8)), (0, 0.4 * snarl(0.32, 210))), 0.8)
    save('voice/grudge_damage_1', shout(0.20, 420, 560, 330, 0.35), 0.65)
    save('voice/grudge_damage_2', shout(0.24, 380, 500, 290, 0.5), 0.62)
    save('voice/grudge_damageHeavy_1', shout(0.42, 430, 690, 300, 0.45), 0.78)
    save('voice/grudge_ko_1', mix((0, shout(0.8, 480, 760, 260, 0.4)), (0, 0.4 * snarl(0.8, 240, 1.4))), 0.82)
    save('voice/grudge_ko_2', shout(1.1, 520, 700, 200, 0.4), 0.8)
    save('lines/grudge_spawn', room(mix((0, 0.6 * snarl(0.55, 150)), (0.5, snarl(0.6, 215, 1.6)))), 0.85)
    save('lines/grudge_taunt_1', room(mix((0, shout(0.18, 280, 380, 260, 0.6)), (0.26, shout(0.30, 300, 470, 240, 0.7)))), 0.85)
    ha = lambda k: shout(0.13, 380 * k, 460 * k, 330 * k, 0.55)
    save('lines/grudge_victory', room(mix((0, ha(1.0)), (0.17, ha(1.06)), (0.34, ha(1.0)), (0.51, ha(0.94)), (0.75, snarl(0.8, 210, 1.65))), 0.5, 0.22), 0.85)
    try:
        announce('grudge', 'Grudge', (('grudge_riled', "She's riled!"), ('grudge_unhinged', 'Unhinged!')))
    except (OSError, subprocess.CalledProcessError) as e:
        print('no speech on this machine: announcer and crowd not made', e)
