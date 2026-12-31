"""Scourge's sounds, made here (nothing recorded):  python3 sounds.py
  sounds/scourge/*.wav   his anchor and its chain, powder, ink, tentacles, seawater, and the Kraken (Audio/Sfx.cs)
  sounds/voice, lines    his growls, efforts and laugh; announcer and crowd: macOS speech, placeholders for a recorded voice
                         (needs `say`; without it those files are left as they are)
Swap any of them for a recording of the same name."""
import os
import subprocess
import sys

import numpy as np

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '../kit'))
from synth import R, T, announce, band, crack, curve, env, formants, mix, noise, rng, room, save, thump, tone, voice

THROAT = [(330, 120, 1.0), (760, 180, 0.75), (2100, 420, 0.30)]                               # big, low, half full of water


def growl(s, p=72, up=1.25, rough=0.95, shape=((0, 0), (0.1, 1), (0.6, 0.85), (1, 0)), wet=0.35):
    x = voice(s, [(0, p), (0.4, p * up), (1, p * 0.82)], rough=rough, breath=0.55, jitter=0.07)
    w = 1 - wet * (0.5 + 0.5 * np.sin(2 * np.pi * np.cumsum(curve(s, [(0, 17), (1, 11)])) / R))
    return formants(x, THROAT) * env(s, shape) * w


def bark(s, a, b, c, rough=0.7):
    x = voice(s, [(0, a), (0.2, b), (1, c)], rough=rough, breath=0.4, jitter=0.03)
    return formants(x, THROAT) * env(s, [(0, 0), (0.05, 1), (0.5, 0.8), (1, 0)])


def iron(s, f, d=6, bright=1.0):
    """A heavy forging struck: a few partials that don't agree with each other."""
    return sum(a * tone(s, f * r, d * (1 + 0.5 * i)) for i, (r, a) in enumerate(((1, 1), (1.51, 0.7), (2.33, 0.6 * bright), (3.17, 0.45 * bright), (4.64, 0.3 * bright), (6.13, 0.2 * bright))))


def links(s, n, lo=1500, hi=3400, every=None):
    """Chain running: n links knocking, evenly (every: hurrying or slowing, curve points) with a little scatter."""
    at = np.interp(np.linspace(0, 1, n), *zip(*(every or ((0, 0), (1, 1))))) * (s - 0.08)
    return mix(*[(max(0, t + rng.uniform(-0.006, 0.006)), rng.uniform(0.5, 1) * mix((0, tone(0.07, rng.uniform(lo, hi), 7)), (0, 0.6 * tone(0.05, rng.uniform(lo, hi) * 1.7, 8)), (0, 0.5 * crack(0.02, 2500, 9000)))) for t in at])


def bubble(s, f0, f1):
    return np.sin(2 * np.pi * np.cumsum(curve(s, [(0, f0), (1, f1)])) / R) * env(s, [(0, 0), (0.15, 1), (1, 0)])


def splash(s, lo=250, hi=5200):
    drops = [(rng.uniform(0.1, 0.8) * s, rng.uniform(0.15, 0.4) * bubble(rng.uniform(0.03, 0.08), rng.uniform(500, 900), rng.uniform(900, 1700))) for _ in range(int(14 * s) + 3)]
    return mix((0, band(noise(s), lo, hi) * env(s, [(0, 0.3), (0.08, 1), (0.35, 0.45), (1, 0)]) * 2.2), (0, 0.8 * thump(min(0.3, s), 120, 45)), *drops)


rumble = lambda s, lo=28, hi=150: band(noise(s), lo, hi) * 4

def drag(s=3.0):
    """The anchor's point drawn slowly over stone, for as long as he walks (a loop: everything in it comes round in s seconds)."""
    turn = lambda n, at=0.0: np.sin(2 * np.pi * (n * T(s) / s + at))
    grit = band(noise(s), 6, 30)                                                              # it sticks and slips
    grit = np.clip(0.55 + 0.45 * grit / np.abs(grit).std() * 0.6, 0.15, 1.3)
    stone = band(noise(s), 260, 1500) + 0.35 * band(noise(s), 1500, 3600)
    ring = band(noise(s), 505, 545, 0.05) + 0.6 * band(noise(s), 815, 860, 0.05)             # the iron humming with it
    return (stone + 1.1 * ring) * grit * (0.8 + 0.14 * turn(2) + 0.06 * turn(5, 0.3))


if __name__ == '__main__':
    for i in range(3):
        k = (1.0, 0.92, 1.08)[i]
        save(f'scourge/iron_{i + 1}', mix((0, crack(0.04, 900, 8000)), (0, 0.8 * iron(0.55, 196 * k, 7)), (0, 0.9 * thump(0.16, 130, 50))), 0.75)
        save(f'scourge/slap_{i + 1}', mix((0, crack(0.05, 500, 5200, 7)), (0, 0.9 * thump(0.11, 190 * k, 80)), (0.012, 0.5 * band(noise(0.12), 400, 2600) * env(0.12, [(0, 1), (1, 0)]) * 2), (0.05, 0.25 * bubble(0.06, 500, 260))), 0.7)
        save(f'scourge/scuff_{i + 1}', band(noise(0.16), 300, 2400) * env(0.16, [(0, 0), (0.25, 1), (1, 0)]) + 0.0, 0.4)
    # the anchor
    save('scourge/scrape', mix((0, band(noise(0.42), 1100, 6200) * env(0.42, [(0, 0), (0.15, 1), (0.7, 0.7), (1, 0)]) * (0.7 + 0.3 * np.sign(np.sin(2 * np.pi * 63 * T(0.42))))), (0, 0.35 * iron(0.42, 260, 3))), 0.5)
    save('scourge/slam', room(mix((0, crack(0.10, 200, 6000)), (0, 1.3 * thump(0.45, 110, 32)), (0, 0.8 * iron(0.8, 147, 6)), (0.03, 0.8 * crack(0.35, 200, 2600, 6))), 0.4, 0.2), 0.95)
    save('scourge/lodge', mix((0, crack(0.06, 400, 7000)), (0, 1.1 * thump(0.25, 150, 48)), (0, 0.7 * iron(0.5, 172, 9)), (0.04, 0.5 * crack(0.22, 300, 3200, 6))), 0.85)
    save('scourge/loose', mix((0, 0.7 * crack(0.16, 300, 3600, 5)), (0.05, 0.8 * iron(0.45, 233, 8)), (0.08, 0.4 * links(0.25, 4))), 0.65)
    save('scourge/home', mix((0, 0.9 * iron(0.35, 278, 10)), (0, 0.8 * thump(0.12, 170, 80)), (0.02, 0.5 * links(0.22, 4))), 0.65)
    save('scourge/chain_out', links(0.75, 17, every=((0, 0), (0.6, 0.45), (1, 1))), 0.5)
    save('scourge/chain_in', links(0.6, 16, 1700, 3700), 0.5)
    save('scourge/chain_taut', mix((0, crack(0.03, 1500, 9000)), (0, 0.9 * iron(0.4, 330, 8, 1.4)), (0, 0.6 * thump(0.1, 160, 70)), (0.03, 0.4 * links(0.2, 4))), 0.7)
    save('scourge/cannon', room(mix((0, crack(0.12, 250, 7000)), (0, 1.4 * thump(0.5, 140, 34)), (0.02, band(noise(0.7), 120, 1800) * env(0.7, [(0, 1), (0.2, 0.5), (1, 0)]) * 1.6)), 0.6, 0.3), 0.95)
    save('scourge/flintlock', room(mix((0, 0.5 * crack(0.015, 3000, 10000)), (0.03, crack(0.09, 500, 8000)), (0.03, 0.9 * thump(0.2, 190, 60)), (0.05, 0.6 * splash(0.3, 200, 2200))), 0.45, 0.25), 0.85)
    s = 1.3
    save('scourge/shine', mix((0, 0.8 * tone(s, 2093, 5)), (0.06, 0.6 * tone(s, 2637, 5)), (0.12, 0.6 * tone(s, 3136, 6)), (0.18, 0.4 * tone(s, 4186, 7))), 0.45)
    save('scourge/heave', mix((0, 0.8 * growl(0.4, 78, 1.35)), (0.05, 0.5 * links(0.35, 8))), 0.75)
    # ink, water, skin
    save('scourge/ink', mix((0, splash(0.55, 180, 2400)), (0, 0.8 * thump(0.16, 210, 70)), (0.08, 0.6 * bubble(0.16, 420, 170)), (0.20, 0.5 * bubble(0.14, 360, 150))), 0.8)
    save('scourge/ink_off', mix((0, 0.7 * bubble(0.12, 260, 520)), (0.09, 0.5 * bubble(0.1, 330, 640))), 0.35)
    save('scourge/camouflage', mix((0, band(noise(0.7), 700, 5200) * env(0.7, [(0, 0), (0.4, 1), (1, 0)]) * (0.6 + 0.4 * np.sin(2 * np.pi * 23 * T(0.7)))), (0.05, 0.5 * bubble(0.45, 640, 210)), (0.25, 0.3 * bubble(0.3, 880, 300))), 0.45)
    save('scourge/pour', mix((0, band(noise(0.95), 350, 4600) * env(0.95, [(0, 0), (0.1, 1), (0.7, 0.8), (1, 0)]) * 1.6), *[(rng.uniform(0, 0.85), 0.4 * bubble(0.07, rng.uniform(350, 700), rng.uniform(700, 1300))) for _ in range(16)]), 0.6)
    save('scourge/plop', mix((0, bubble(0.10, 380, 900)), (0.05, 0.7 * thump(0.1, 160, 80)), (0.05, 0.4 * splash(0.2))), 0.55)
    save('scourge/regen', mix((0, 0.6 * bubble(0.5, 180, 420)), (0.14, 0.5 * tone(0.6, 392, 4)), (0.24, 0.4 * tone(0.6, 587, 5))), 0.4)
    save('scourge/splash_big', room(mix((0, splash(1.1, 120, 4200)), (0, 1.1 * thump(0.5, 95, 30))), 0.5, 0.2), 0.9)
    for i in range(2): save(f'scourge/splash_{i + 1}', splash(0.4 + 0.1 * i), 0.55)
    # the Kraken: thunder and the sea getting up; the thing's own voice; an arm coming down on the deck
    s = 3.4
    thunder = rumble(s) * env(s, [(0, 0.1), (0.06, 1), (0.2, 0.6), (0.34, 0.95), (0.6, 0.4), (1, 0)])
    save('scourge/kraken_rise', room(mix((0, thunder), (0, 0.8 * crack(0.5, 90, 1600, 6)), (0.6, 0.5 * band(noise(2.6), 150, 1900) * env(2.6, [(0, 0), (0.6, 1), (1, 0)]) * 1.6)), 0.9, 0.3), 0.95)
    s = 2.4
    save('scourge/kraken_roar', room(mix((0, growl(s, 38, 1.5, 0.9, ((0, 0), (0.15, 1), (0.7, 0.9), (1, 0)), 0.2)), (0.04, 0.8 * growl(s, 57, 1.45, 0.95, ((0, 0), (0.2, 1), (0.7, 0.8), (1, 0)))), (0, 0.7 * rumble(s, 25, 90) * env(s, [(0, 0), (0.2, 1), (1, 0)]))), 1.0, 0.35), 0.98)
    save('scourge/kraken_slam', room(mix((0, crack(0.14, 120, 4200)), (0, 1.5 * thump(0.8, 85, 24)), (0.04, 0.7 * splash(0.9, 120, 3200)), (0.05, 0.6 * rumble(0.8) * env(0.8, [(0, 1), (1, 0)]))), 0.7, 0.3), 0.98)
    save('scourge/kraken_reach', band(noise(0.55), 90, 1100) * env(0.55, [(0, 0), (0.75, 1), (1, 0)]) * 1.0, 0.7)

    for i, k in enumerate((1.0, 1.12, 0.9)):
        save(f'voice/scourge_grunt_{i + 1}', bark(0.20, 104 * k, 142 * k, 84 * k, 0.8), 0.6)
    save('voice/scourge_gruntHeavy_1', growl(0.42, 92, 1.4), 0.82)
    save('voice/scourge_gruntHeavy_2', mix((0, bark(0.38, 110, 178, 92, 0.85)), (0, 0.4 * growl(0.38, 74))), 0.82)
    save('voice/scourge_damage_1', bark(0.22, 150, 196, 110, 0.5), 0.65)
    save('voice/scourge_damage_2', bark(0.26, 136, 172, 98, 0.65), 0.62)
    save('voice/scourge_damageHeavy_1', bark(0.46, 158, 238, 100, 0.6), 0.78)
    save('voice/scourge_ko_1', mix((0, bark(0.95, 172, 262, 88, 0.55)), (0.45, 0.5 * bubble(0.4, 240, 90))), 0.82)
    save('voice/scourge_ko_2', growl(1.2, 150, 1.4, 0.7), 0.8)
    ha = lambda k: bark(0.17, 104 * k, 132 * k, 84 * k, 0.75)
    save('lines/scourge_spawn', room(mix((0, growl(0.7, 66, 1.2)), (0.7, ha(1.0)), (0.92, ha(0.94)), (1.14, ha(0.88)))), 0.85)
    save('lines/scourge_taunt_1', room(mix((0, ha(1.05)), (0.22, ha(1.0)), (0.44, growl(0.5, 70, 1.3)))), 0.85)
    save('lines/scourge_victory', room(mix((0, ha(1.0)), (0.21, ha(1.08)), (0.42, ha(1.0)), (0.63, ha(0.93)), (0.86, ha(0.86)), (1.14, growl(0.9, 80, 1.5))), 0.5, 0.22), 0.85)
    save('scourge/drag_loop', drag(), 0.45)
    try:
        announce('scourge', 'Scourge', ())
    except (OSError, subprocess.CalledProcessError) as e:
        print('no speech on this machine: announcer and crowd not made', e)
