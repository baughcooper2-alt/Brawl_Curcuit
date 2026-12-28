"""Jackpot's sounds:  python sounds.py
  sounds/jackpot/*.wav   cards, chips, coins, dice, reels, a bin lid, a rubbish bag, an umbrella (his moves' sfx events; Audio/Sfx.cs)
  sounds/voice, lines    a low, sly voice: chuckles, a sharp "hah", a groan
  sounds/announcer       this computer's own speech (Windows), placeholders for a recorded voice; skipped where there's none
Metal, wood and cloth hits have real recordings in them (CC0, tools/sounds/real/cuts, credits.json there); the rest is made here."""
import glob
import os
import subprocess
import sys
import uuid
import wave

import numpy as np

H = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [os.path.join(H, '../kit')]
from synth import OUT, R, T, band, crack, curve, env, formants, mix, noise, rng, room, save as save_, thump, tone, voice  # noqa: E402

MAN = [(560, 120, 1.0), (1180, 190, 0.7), (2550, 360, 0.35)]
air = lambda s, lo, hi, pts: band(noise(s), lo, hi) * env(s, pts) * 2.2
sweep = lambda s, pts: np.sin(2 * np.pi * np.cumsum(curve(s, pts)) / R)
u = lambda a, b: float(rng.uniform(a, b))


def save(name, x, peak):
    save_(name, x, peak)
    p = os.path.join(OUT, name + '.wav.meta')
    if not os.path.exists(p):
        with open(p, 'w', newline='\n') as f:
            f.write('fileFormatVersion: 2\nguid: %s\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n' % uuid.uuid4().hex)


def real(src, st=0.0, s=0.8, hp=0):
    """A piece of a recording (tools/sounds/real/cuts), st semitones up, its first s seconds."""
    p = max(glob.glob(os.path.join(H, '../../sounds/real/cuts', src + '*.wav')), key=os.path.getsize)
    with wave.open(p) as w:
        x = np.frombuffer(w.readframes(w.getnframes()), '<i2').astype(float).reshape(-1, w.getnchannels()).mean(1) / 32768
        x = np.interp(np.arange(0, len(x) - 1, 2 ** (st / 12) * w.getframerate() / R), np.arange(len(x)), x)
    on = int(np.argmax(np.abs(x) > 0.15 * np.abs(x).max()))
    x = x[max(0, on - 60):][:int(s * R)]
    if hp:
        x = band(x, hp, 16000)
    x = x * np.cos(np.linspace(0, np.pi / 2, len(x))) ** 0.7
    return x / np.abs(x).max()


# --- his things ------------------------------------------------------------------------------------------------------------------------
def coin(f=3100, s=0.30):
    """One coin: a hard little ring, none of its notes in tune with another."""
    return mix(*[(0, a * tone(s * (1 - 0.13 * i), f * k, 6)) for i, (k, a) in enumerate(((1, 1), (1.47, 0.6), (2.09, 0.45), (2.56, 0.25)))], (0, 0.5 * crack(0.012, 3000, 14000)))


def coins(s, n, lo=2600, hi=4600):
    return mix(*[(u(0, s) ** 1.0, u(0.25, 1) * coin(u(lo, hi), u(0.10, 0.28))) for _ in range(n)])


def chip(f=1900):
    """One clay chip on another: a dry, hard click with almost no ring."""
    return mix((0, crack(0.018, 1200, 9000, 12)), (0, 0.7 * tone(0.05, f, 7)), (0, 0.4 * tone(0.035, f * 1.72, 7)))


def chips(s, n, gather=False):
    at = np.sort(rng.uniform(0, 1, n)) ** (0.6 if gather else 1.4) * s
    return mix(*[(float(t), u(0.45, 1) * chip(u(1500, 2500))) for t in at])


def flick(s=0.05, k=1.0):
    """A card leaving a finger."""
    return mix((0, crack(0.012, 1800, 12000, 8)), (0.004, 0.55 * air(s, 1500 * k, 9000 * k, [(0, 0), (0.15, 1), (1, 0)])))


def riffle(s, n, up=1.35):
    """A pack let go off both thumbs: faster and faster."""
    at = (1 - (1 - np.linspace(0, 1, n)) ** up) * s
    return mix(*[(float(t), u(0.5, 1) * crack(0.012, 1300 + 900 * i / n, 9000, 8)) for i, t in enumerate(at)], (0, 0.25 * air(s, 900, 5000, [(0, 0), (0.6, 1), (1, 0)])))


def die(f=1250):
    return mix((0, crack(0.016, 700, 7000, 10)), (0, 0.8 * tone(0.045, f, 7)), (0, 0.4 * thump(0.04, 420, 260)))


def ticks(s, a, b, f=1500):
    """A pointer over a wheel's pins: a ticks a second to begin with, b at the end."""
    t, out = 0.0, []
    while t < s:
        out.append((t, 0.8 * mix((0, crack(0.010, 1200, 8000, 9)), (0, 0.5 * tone(0.03, f, 7)))))
        t += 1 / np.interp(t / s, [0, 1], [a, b])
    return mix(*out)


def bell(f, s=0.8):
    return mix(*[(0, a * tone(s * d, f * k, 4)) for k, a, d in ((1, 1, 1), (2.0, 0.5, 0.8), (2.76, 0.35, 0.6), (5.4, 0.2, 0.3))])


def tune(notes, gap, f=1.0, s=0.5):
    return mix(*[(gap * i, 0.8 * bell(n * f, s)) for i, n in enumerate(notes)])


def rustle(s, k=1.0):
    """Thin plastic: a lot of tiny tears."""
    x = band(noise(s), 1500 * k, 9000)
    g = np.repeat(rng.random(int(s * 160) + 1) ** 3, R // 160 + 1)[:len(x)]
    return x * g * env(s, [(0, 0), (0.15, 1), (0.6, 0.7), (1, 0)]) * 4


# --- his voice -------------------------------------------------------------------------------------------------------------------------
def cry(s, a, b, c, rough=0.28, breath=0.28):
    x = formants(voice(s, [(0, a), (0.35, b), (1, c)], rough=rough, breath=breath, jitter=0.02), MAN) * env(s, [(0, 0), (0.08, 1), (0.6, 0.8), (1, 0)])
    return x / np.abs(x).max()


def laugh(n, a=165, gap=0.15, down=0.96):
    return mix(*[(i * gap, (1 - 0.05 * i) * cry(0.11, a * down ** i * 1.25, a * down ** i * 1.1, a * down ** i * 0.8, 0.3, 0.45)) for i in range(n)])


def speak(text, rate=-1):
    sys.path.insert(0, os.path.join(H, '../finn'))
    import importlib.util
    sp = importlib.util.spec_from_file_location('finn_sounds', os.path.join(H, '../finn/sounds.py'))
    m = importlib.util.module_from_spec(sp)
    sp.loader.exec_module(m)
    return m.speak(text, rate)


def main():
    S = lambda n, x, v: save('jackpot/' + n, x, v)
    S('chips', chips(0.16, 7), 0.55)
    S('gather', mix((0, chips(0.42, 26, True)), (0.05, 0.3 * air(0.36, 500, 3000, [(0, 0), (0.8, 1), (1, 0)]))), 0.6)
    S('coins', mix((0, 0.5 * chip()), (0.02, coins(0.34, 15))), 0.55)
    S('wheel', mix((0, ticks(0.55, 34, 20)), (0, 0.4 * air(0.55, 250, 1800, [(0, 0), (0.2, 1), (1, 0)]))), 0.5)
    S('riffle', riffle(0.34, 26), 0.5)
    S('whip', mix((0, air(0.20, 700, 7500, [(0, 0), (0.55, 1), (0.7, 0.4), (1, 0)])), (0.11, 0.9 * crack(0.03, 1500, 12000)), (0.02, 0.5 * riffle(0.12, 8))), 0.6)
    S('grow', mix((0, 0.6 * sweep(0.18, [(0, 180), (1, 620)]) * env(0.18, [(0, 0), (0.3, 1), (1, 0)])), (0.02, 0.7 * chip(900)), (0, 0.5 * air(0.2, 600, 4000, [(0, 0), (0.4, 1), (1, 0)]))), 0.5)
    S('kick', mix((0, thump(0.16, 210, 80)), (0, 0.8 * chip(1200)), (0.02, 0.4 * chips(0.14, 6))), 0.75)
    S('lever', mix((0, real('rpg_metalLatch', -2, 0.3)), (0.05, 0.6 * ticks(0.16, 60, 40, 900)), (0.20, 0.7 * thump(0.08, 200, 110))), 0.6)
    S('win', mix((0, tune((784, 987.8, 1174.7, 1568), 0.07, 1, 0.55)), (0.12, 0.8 * coins(0.75, 34)), (0.30, 0.5 * tune((1568, 1568, 1975.5), 0.08, 1, 0.45))), 0.7)
    S('table', mix((0, real('fs103997', -3, 0.35)), (0, 0.9 * thump(0.2, 170, 60)), (0.02, 0.5 * chips(0.3, 12)), (0.03, 0.5 * crack(0.10, 400, 4000, 6))), 0.9)
    S('shake', mix(*[(0.055 * i, 0.8 * die(u(1000, 1500))) for i in range(6)]), 0.45)
    S('throw', mix((0, air(0.14, 500, 4000, [(0, 0), (0.4, 1), (1, 0)])), (0.02, 0.4 * die())), 0.45)
    S('flick', mix((0, flick(0.07)), (0, 0.35 * coin(3600, 0.16))), 0.5)
    S('lose', mix((0, 0.7 * band(np.sign(sweep(0.20, [(0, 196), (1, 185)])), 90, 1400) * env(0.20, [(0, 0), (0.1, 1), (0.8, 1), (1, 0)])),
                  (0.24, 0.8 * band(np.sign(sweep(0.36, [(0, 147), (1, 131)])), 90, 1200) * env(0.36, [(0, 0), (0.06, 1), (0.6, 0.8), (1, 0)]))), 0.45)
    S('barrage', mix(*[(0.036 * i, u(0.6, 1) * flick(0.06, u(0.8, 1.3))) for i in range(26)], (0, 0.4 * air(0.95, 700, 5000, [(0, 0), (0.1, 1), (0.8, 0.9), (1, 0)]))), 0.6)
    S('wheelBig', mix((0, 1.0 * thump(0.35, 100, 45)), (0, 0.6 * real('fs614062', -7, 0.7)), (0.05, 0.6 * ticks(1.05, 10, 34, 1100)), (0, 0.6 * air(1.1, 120, 1300, [(0, 0), (0.7, 1), (1, 0)]))), 0.75)
    S('boom', mix((0, 1.3 * thump(0.5, 120, 36)), (0, 0.9 * real('fs251759', -2, 0.9)), (0.05, 0.7 * coins(0.9, 34)), (0.02, 0.6 * chips(0.6, 22))), 0.95)
    S('goldCard', mix((0, air(0.42, 900, 9000, [(0, 0), (0.12, 1), (0.5, 0.5), (1, 0)])), (0, 0.8 * tune((1174.7, 1760, 2349.3), 0.035, 1, 0.6)), (0, 0.6 * flick(0.1))), 0.75)
    S('open', mix((0, 0.8 * crack(0.03, 500, 4000)), (0.01, 1.2 * air(0.18, 160, 1500, [(0, 0), (0.12, 1), (0.4, 0.4), (1, 0)])), (0.01, 0.7 * thump(0.09, 170, 90)), (0.03, 0.4 * air(0.3, 700, 5000, [(0, 0), (0.2, 1), (1, 0)]))), 0.65)
    S('gust', mix((0, air(0.55, 200, 2600, [(0, 0), (0.2, 1), (0.5, 0.7), (1, 0)])), (0, 0.5 * band(noise(0.5), 60, 260) * env(0.5, [(0, 0), (0.2, 1), (1, 0)]) * 3)), 0.55)
    S('stick', mix((0, real('fs103997', 3, 0.25)), (0.01, 0.6 * sweep(0.35, [(0, 210), (1, 190)]) * (np.sin(2 * np.pi * 17 * T(0.35)) * 0.5 + 0.5) * env(0.35, [(0, 0), (0.05, 1), (1, 0)]))), 0.7)
    for i, (f, st) in enumerate((('fs614062', 2), ('fs815762', 0))):
        S(f'clang_{i + 1}', mix((0, real(f, st, 0.7)), (0, 0.5 * tone(0.5, 742 + 90 * i, 5)), (0, 0.5 * thump(0.08, 260, 140))), 0.8)
    S('lidThrow', mix((0, air(0.24, 500, 5000, [(0, 0), (0.35, 1), (1, 0)])), (0.02, 0.35 * tone(0.35, 905, 5)), (0.02, 0.25 * tone(0.3, 1387, 5))), 0.55)
    S('lidSpin', air(0.6, 400, 4200, [(0, 0), (0.15, 1), (0.8, 0.8), (1, 0)]) * (0.55 + 0.45 * np.sin(2 * np.pi * 11 * T(0.6))) + 0.12 * np.resize(tone(0.6, 905, 2), int(0.6 * R)), 0.55)
    S('bagSwing', mix((0, air(0.30, 140, 1500, [(0, 0), (0.5, 1), (1, 0)])), (0, 0.45 * rustle(0.3))), 0.6)
    S('bagSlam', mix((0, 1.2 * thump(0.22, 130, 48)), (0, 0.7 * crack(0.06, 200, 2500, 6)), (0.01, 0.8 * rustle(0.35)), (0.02, 0.35 * real('fs614062', 5, 0.3))), 0.9)
    # his rules (Audio/Sfx.cs)
    for i in range(3):
        S(f'dieLand_{i + 1}', mix((0, die(1200 + 130 * i)), (0.09 - 0.01 * i, 0.55 * die(1330)), (0.15, 0.3 * die(1280))), 0.55)
    S('dicePop', mix((0, 0.9 * thump(0.16, 230, 70)), (0, 0.8 * crack(0.08, 400, 6000, 6)), (0.01, 0.5 * riffle(0.12, 7))), 0.75)
    S('reels', ticks(0.8, 40, 26, 1050), 0.4)
    S('ding', bell(1318.5, 0.5), 0.45)
    S('take', mix((0, rustle(0.18)), (0.02, 0.8 * chip(1100)), (0.05, 0.7 * tune((880, 1318.5), 0.06, 1, 0.3))), 0.5)
    S('worn', mix((0, crack(0.05, 500, 5000, 6)), (0.02, 0.4 * rustle(0.12))), 0.4)
    S('broken', mix((0, crack(0.09, 300, 5000, 5)), (0.02, 0.7 * rustle(0.3)), (0.03, 0.5 * real('fs614062', 7, 0.35)), (0, 0.6 * thump(0.12, 190, 80))), 0.65)
    S('joker', mix((0, 0.8 * thump(0.2, 160, 60)), (0.05, 1.0 * room(laugh(6, 235, 0.115, 1.03), 0.4, 0.3))), 0.75)
    S('dealt', mix((0, flick(0.08, 0.8)), (0.02, 0.6 * thump(0.08, 240, 120))), 0.5)
    S('deck_loop', np.resize(mix(*[(0.05 * i, u(0.7, 1) * flick(0.05, u(0.8, 1.2))) for i in range(20)]), R), 0.35)
    n = R
    S('lid_loop', (band(noise(1.0), 500, 4000) * (0.55 + 0.45 * np.sin(2 * np.pi * 10 * np.arange(n) / R)) * 2 + 0.25 * np.sin(2 * np.pi * 905 * np.arange(n) / R)), 0.35)

    for i, k in enumerate((1.0, 1.12, 0.92)):
        save(f'voice/jackpot_grunt_{i + 1}', cry(0.13, 175 * k, 215 * k, 140 * k), 0.55)
    save('voice/jackpot_gruntHeavy_1', cry(0.30, 165, 265, 130, 0.4), 0.72)
    save('voice/jackpot_gruntHeavy_2', mix((0, cry(0.10, 180, 210, 180)), (0.10, cry(0.28, 200, 300, 135, 0.4))), 0.72)
    save('voice/jackpot_damage_1', cry(0.18, 270, 235, 150, 0.35), 0.6)
    save('voice/jackpot_damage_2', cry(0.20, 235, 285, 160, 0.4), 0.6)
    save('voice/jackpot_damageHeavy_1', cry(0.42, 260, 340, 130, 0.45), 0.72)
    save('voice/jackpot_ko_1', cry(0.90, 240, 400, 105, 0.35), 0.78)
    save('voice/jackpot_ko_2', cry(1.05, 330, 360, 95, 0.3), 0.78)
    save('lines/jackpot_spawn', room(mix((0, 0.6 * riffle(0.45, 34)), (0.55, laugh(3, 170)), (1.05, 0.5 * coin(3300)))), 0.8)
    save('lines/jackpot_taunt_1', room(laugh(6, 175)), 0.75)
    save('lines/jackpot_victory', room(mix((0, cry(0.30, 190, 300, 250, 0.2)), (0.38, laugh(7, 180, 0.14)), (0.2, 0.5 * coins(1.1, 30))), 0.5, 0.22), 0.8)
    try:
        for f, text in ('jackpot', 'Jackpot!'), ('jackpot_wins', 'Jackpot wins!'):
            x = speak(text)
            save('announcer/' + f, room(x + 0.35 * band(x, 80, 260), 0.5, 0.2), 0.9)
    except (OSError, subprocess.CalledProcessError, IndexError) as e:
        print('no speech on this machine: announcer not made', e)


if __name__ == '__main__':
    main()
