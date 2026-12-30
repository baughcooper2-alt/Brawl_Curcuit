"""Kurenai's sounds:  python sounds.py
  sounds/kurenai/*.wav   her sword (the draw, thin cuts, the click home), her tails (fur and air), cloth, and the red fire of her spirit
  sounds/voice, lines    a low, cool voice: short breaths on the light cuts, a sharp kiai on the big ones
  sounds/announcer       this computer's own speech (Windows), placeholders for a recorded voice; skipped where there's none
Steel, cloth, ground and fire have real recordings in them (CC0, tools/sounds/real/cuts, credits.json there); the rest is made here."""
import os
import subprocess
import sys

import numpy as np

H = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [os.path.join(H, '../kit')]
import importlib.util  # noqa: E402

_s = importlib.util.spec_from_file_location('jackpot_sounds', os.path.join(H, '../jackpot/sounds.py'))
J = importlib.util.module_from_spec(_s)
_s.loader.exec_module(J)
from synth import R, T, band, crack, curve, env, formants, mix, noise, rng, room, thump, tone, voice  # noqa: E402

save, real, air, sweep, u = J.save, J.real, J.air, J.sweep, J.u
WOMAN = [(720, 130, 1.0), (1420, 210, 0.75), (2950, 380, 0.40)]


def steel(f=2350, s=0.7, d=4):
    """A thin blade ringing: high, uneven, gone quickly."""
    return mix(*[(0, a * tone(s * k2, f * k, d)) for k, a, k2 in ((1, 0.8, 1), (1.51, 0.6, 0.8), (2.32, 0.45, 0.6), (3.17, 0.3, 0.45))])


def cut(s, k=1.0, ring=0.25, edge=1.0):
    """A thin blade through air: a rising hiss with a bright front, a little steel left in it."""
    return mix((0, air(s, 1100 * k, 9500 * k, [(0, 0), (0.38, 0.5), (0.5, 1), (0.66, 0.35), (1, 0)])),
               (s * 0.22, 0.7 * edge * real('rpg_knifeSlice2', 2 * np.log2(k) * 6, 0.3)), (s * 0.45, ring * steel(2500 * k, 0.45, 5)))


def fur(s, k=1.0):
    """The tails: a broad soft push of air, seven of them a moment apart."""
    return mix(*[(0.013 * i * s / 0.25, u(0.5, 1) * air(s, 130 * k, 1500 * k * u(0.8, 1.2), [(0, 0), (0.45, 1), (1, 0)])) for i in range(7)], (0.02, 0.3 * real('rpg_cloth2', -3, min(s, 0.3))))


def fire(s, k=1.0, pts=((0, 0), (0.2, 1), (1, 0))):
    """Spirit fire: breathy, low, with a hum in it."""
    f = air(s, 180 * k, 2600 * k, list(pts)) * (0.8 + 0.2 * np.sin(2 * np.pi * 13 * T(s)))
    return mix((0, f), (0, 0.35 * (sweep(s, [(0, 150 * k), (1, 210 * k)]) + 0.6 * sweep(s, [(0, 226 * k), (1, 316 * k)])) * env(s, list(pts))))


def shimmer(s, notes, a=0.5):
    """Petals and spirits: small glassy notes let go one after another."""
    return mix(*[(float(t), a * u(0.4, 1) * tone(u(0.18, 0.4), n * (1 + 0.003 * u(-1, 1)), 5)) for t, n in zip(np.linspace(0, s, len(notes)), notes)])


PENT = (1174.7, 1244.5, 1568.0, 1760.0, 1864.7, 2349.3, 2489.0, 3136.0)          # (D in, a Japanese scale)


def cry(s, a, b, c, rough=0.12, breath=0.35):
    x = formants(voice(s, [(0, a), (0.3, b), (1, c)], rough=rough, breath=breath, jitter=0.015), WOMAN) * env(s, [(0, 0), (0.07, 1), (0.55, 0.8), (1, 0)])
    return x / np.abs(x).max()


def hum(notes, gap=0.42):
    return mix(*[(gap * i, formants(voice(gap * 1.15, [(0, n * 0.985), (0.2, n), (1, n)], rough=0.02, breath=0.12, jitter=0.008), [(330, 90, 1), (1100, 200, 0.18), (2500, 300, 0.05)]) * env(gap * 1.15, [(0, 0), (0.2, 1), (0.7, 0.8), (1, 0)])) for i, n in enumerate(notes)])


def main():
    S = lambda n, x, v: save('kurenai/' + n, x, v)
    draw = mix((0, 0.6 * real('rpg_metalClick', 5, 0.08)), (0.015, air(0.16, 2600, 11000, [(0, 0), (0.2, 0.6), (0.85, 1), (1, 0)])), (0.06, 0.35 * steel(2900, 0.45, 5)))
    S('draw', draw, 0.5)
    S('drawSlow', mix((0, 0.5 * real('rpg_metalClick', 3, 0.08)), (0.03, 0.8 * air(0.24, 2000, 9000, [(0, 0), (0.3, 0.5), (1, 1)])), (0.05, 0.45 * steel(2100, 0.6, 4)), (0, 0.4 * fire(0.3))), 0.5)
    S('cut1', cut(0.20, 1.10), 0.55)
    S('cut2', cut(0.22, 0.95), 0.55)
    S('cut3', cut(0.26, 0.88, 0.35), 0.65)
    S('cutLong', cut(0.30, 1.02, 0.4), 0.65)
    S('cutUp', mix((0, cut(0.28, 1.08, 0.3)), (0, 0.3 * air(0.28, 500, 3500, [(0, 0), (0.6, 1), (1, 0)]))), 0.62)
    S('cutLow', mix((0, cut(0.22, 0.85, 0.2)), (0.04, 0.35 * air(0.2, 300, 2200, [(0, 0), (0.4, 1), (1, 0)]))), 0.55)
    S('cutDown', mix((0, cut(0.28, 0.80, 0.3)), (0.02, 0.4 * air(0.24, 250, 2000, [(0, 0), (0.6, 1), (1, 0)]))), 0.65)
    S('cutBig', mix((0, cut(0.36, 0.74, 0.55)), (0, 0.9 * air(0.34, 160, 2200, [(0, 0), (0.42, 1), (1, 0)])), (0.12, 0.8 * thump(0.25, 150, 46)), (0.12, 0.6 * fire(0.5, 1.0, ((0, 0), (0.08, 1), (1, 0))))), 0.88)
    S('dashCut', mix((0, 0.8 * air(0.26, 300, 5000, [(0, 0), (0.25, 1), (1, 0)])), (0.05, cut(0.24, 1.0, 0.45))), 0.7)
    S('thrust', mix((0, air(0.14, 900, 9000, [(0, 0), (0.75, 1), (1, 0)])), (0.08, 0.5 * steel(2700, 0.4, 5)), (0.05, 0.5 * thump(0.1, 220, 90))), 0.6)
    S('click', mix((0, 0.7 * real('rpg_metalClick', 1, 0.08)), (0.03, 0.8 * crack(0.014, 900, 7000, 9)), (0.03, 0.25 * tone(0.12, 1480, 7)), (0.03, 0.4 * thump(0.05, 260, 160))), 0.42)
    S('tails', fur(0.28), 0.55)
    S('reach', mix((0, air(0.16, 500, 3500, [(0, 0), (0.5, 1), (1, 0)])), (0, 0.4 * real('rpg_cloth4', 2, 0.2))), 0.4)
    S('shove', mix((0, 0.7 * fur(0.2, 1.2)), (0.04, 0.8 * thump(0.1, 190, 90))), 0.55)
    S('wrap', mix((0, fur(0.32, 0.9)), (0.05, 0.5 * real('rpg_handleSmallLeather', -3, 0.22))), 0.5)
    S('slam', mix((0, 1.2 * thump(0.26, 130, 42)), (0, 0.8 * real('fs711657', -1, 0.6)), (0.01, 0.6 * fire(0.45, 1.0, ((0, 0), (0.05, 1), (1, 0))))), 0.9)
    S('erupt', mix((0, 1.1 * thump(0.35, 120, 40)), (0, 0.9 * fire(0.6, 1.2, ((0, 0), (0.08, 1), (0.4, 0.6), (1, 0)))), (0.02, 0.8 * fur(0.34, 1.3)), (0.04, 0.4 * real('fs711657', 2, 0.6))), 0.88)
    S('spin', mix(*[(0.10 * i, (1 - 0.15 * i) * cut(0.20, 1.0 + 0.06 * i, 0.12)) for i in range(4)], (0, 0.5 * fur(0.45))), 0.55)
    S('gather', mix((0, fire(0.55, 1.0, ((0, 0), (0.85, 1), (1, 0)))), (0.08, 0.35 * shimmer(0.4, PENT[:6]))), 0.5)
    S('release', mix((0, cut(0.30, 0.82, 0.4)), (0, fire(0.55, 1.4, ((0, 0), (0.06, 1), (1, 0)))), (0, 0.6 * thump(0.16, 210, 70))), 0.78)
    S('phantom', mix((0, air(0.22, 400, 7000, [(0, 0), (0.12, 1), (1, 0)])), (0, 0.5 * fire(0.4, 1.6, ((0, 0), (0.05, 1), (1, 0)))), (0.04, 0.5 * shimmer(0.22, PENT[::-1][:6]))), 0.55)
    S('rise', mix((0, 1.1 * fire(0.75, 1.3, ((0, 0), (0.15, 1), (0.6, 0.7), (1, 0)))), (0.03, cut(0.30, 1.05, 0.4)), (0.02, 0.6 * sweep(0.5, [(0, 180), (1, 760)]) * env(0.5, [(0, 0), (0.2, 1), (1, 0)])), (0, 0.6 * thump(0.2, 170, 60))), 0.78)
    S('stance', mix((0, 0.5 * steel(1760, 1.0, 4)), (0, 0.6 * draw), (0, 0.4 * fire(0.5))), 0.42)
    S('dissolve', mix((0, air(0.30, 500, 8000, [(0, 0), (0.08, 1), (1, 0)])), (0, 0.8 * shimmer(0.45, PENT[::-1])), (0, 0.6 * fire(0.5, 1.5, ((0, 0), (0.1, 1), (1, 0)))), (0, 0.5 * steel(3100, 0.4, 5))), 0.68)
    S('clones', mix(*[(0.09 * i, 0.8 * mix((0, air(0.22, 400, 7000, [(0, 0), (0.12, 1), (1, 0)])), (0.02, 0.5 * steel(2300 + 260 * i, 0.4, 5)))) for i in range(3)], (0, 0.7 * fire(0.6, 1.2))), 0.68)
    S('plant', mix((0, 0.9 * thump(0.22, 160, 52)), (0, 0.6 * real('fs385938', 2, 0.4)), (0, 0.7 * steel(1870, 0.9, 4))), 0.8)
    S('awaken', mix((0, 1.2 * thump(0.7, 95, 34)), (0, fire(1.3, 0.9, ((0, 0), (0.06, 1), (0.5, 0.6), (1, 0)))), (0, 0.9 * real('fs539972', -4, 0.7)), (0.05, 0.7 * shimmer(0.7, PENT + PENT[::-1])), (0.02, 0.6 * cry(0.55, 330, 480, 300, 0.3, 0.5))), 0.95)
    S('nine', mix(*[(0.055 * i, u(0.7, 1) * cut(0.17, u(0.8, 1.25), 0.3)) for i in range(9)], (0.55, 0.8 * thump(0.3, 120, 40))), 0.85)
    S('cloth', real('rpg_cloth1', 0, 0.3), 0.3)
    S('wipe', mix((0, 0.8 * real('rpg_cloth4', 4, 0.2)), (0.02, 0.35 * air(0.3, 3000, 11000, [(0, 0), (0.4, 1), (1, 0)])), (0.2, 0.3 * steel(2600, 0.5, 4))), 0.35)
    S('purr', formants(voice(1.0, [(0, 52), (0.5, 58), (1, 50)], rough=0.4, breath=0.5), [(210, 90, 1), (640, 160, 0.4)]) * env(1.0, [(0, 0), (0.2, 1), (0.7, 0.8), (1, 0)]), 0.35)
    S('hum', room(hum((440, 466.2, 587.3, 440)), 0.4, 0.25), 0.4)
    # the moon in her sword, and her ghost (Audio/Sfx.cs)
    S('moonFull', mix((0, 0.8 * steel(1760, 1.1, 3.5)), (0, 0.6 * steel(2637, 0.9, 4)), (0, 0.7 * shimmer(0.35, PENT)), (0, 0.7 * thump(0.2, 180, 70)), (0, 0.5 * fire(0.6, 1.5, ((0, 0), (0.06, 1), (1, 0))))), 0.62)
    S('moonWhole', mix((0, cut(0.40, 0.70, 0.6)), (0.02, 1.2 * fire(1.0, 1.1, ((0, 0), (0.05, 1), (0.4, 0.7), (1, 0)))), (0.02, 1.1 * thump(0.4, 140, 38)), (0, 0.6 * real('fs711657', -2, 0.6)), (0.05, 0.6 * sweep(0.7, [(0, 520), (1, 130)]) * env(0.7, [(0, 0), (0.08, 1), (1, 0)])), (0.04, 0.4 * shimmer(0.5, PENT[::-1]))), 0.95)
    S('ghostOut', mix((0, air(0.45, 300, 5200, [(0, 0), (0.5, 1), (1, 0)])), (0.12, 0.7 * fire(0.6, 1.3)), (0.10, 0.5 * shimmer(0.4, PENT[:7])), (0.14, 0.45 * hum((293.7,), 0.5))), 0.6)
    S('ghostIn', mix((0, air(0.35, 300, 5200, [(0, 0), (0.1, 1), (1, 0)])), (0, 0.6 * fire(0.45, 1.4, ((0, 0), (0.08, 1), (1, 0)))), (0, 0.5 * shimmer(0.35, PENT[:7][::-1]))), 0.5)
    S('ghostSwap', mix((0, 0.9 * air(0.13, 500, 7500, [(0, 0), (0.85, 1), (1, 0)])), (0.10, air(0.30, 400, 6000, [(0, 0), (0.06, 1), (1, 0)])), (0.10, 0.6 * thump(0.14, 210, 80)), (0.10, 0.6 * fire(0.35, 1.5, ((0, 0), (0.06, 1), (1, 0)))), (0.02, 0.45 * shimmer(0.22, PENT[:5])), (0.12, 0.45 * shimmer(0.30, PENT[:5][::-1]))), 0.6)
    S('ghostNone', mix((0, 0.8 * fire(0.22, 0.8, ((0, 0), (0.1, 1), (1, 0)))), (0.05, 0.3 * tone(0.14, 220, 6))), 0.35)
    S('ghostCut', room(mix((0, cut(0.20, 1.2, 0.15)), (0, 0.4 * fire(0.25, 1.7, ((0, 0), (0.1, 1), (1, 0))))), 0.3, 0.25), 0.45)
    S('ghostBig', room(mix((0, cut(0.30, 0.9, 0.25)), (0, 0.7 * fire(0.45, 1.3, ((0, 0), (0.1, 1), (1, 0)))), (0.1, 0.5 * thump(0.18, 160, 60))), 0.3, 0.25), 0.65)
    # her rules (Audio/Sfx.cs)
    S('echo', mix((0, cut(0.16, 1.35, 0.3)), (0, 0.4 * fire(0.25, 1.8, ((0, 0), (0.1, 1), (1, 0))))), 0.45)
    S('out', mix((0, fire(0.6, 0.8, ((0, 0), (0.05, 1), (1, 0)))), (0.05, 0.4 * shimmer(0.4, PENT[:5][::-1]))), 0.45)
    n = np.arange(2 * R) / R
    loop = band(np.random.default_rng(5).uniform(-1, 1, 2 * R), 160, 1500) * (0.8 + 0.2 * np.sin(2 * np.pi * 6.5 * n)) * 2.4
    S('fire_loop', loop + 0.22 * np.sin(2 * np.pi * 147 * n) + 0.12 * np.sin(2 * np.pi * 220 * n) * (0.7 + 0.3 * np.sin(2 * np.pi * 2 * n)), 0.35)

    for i, k in enumerate((1.0, 1.10, 0.93)):
        save(f'voice/kurenai_grunt_{i + 1}', cry(0.12, 285 * k, 345 * k, 240 * k, 0.05, 0.6), 0.45)
    save('voice/kurenai_gruntHeavy_1', cry(0.30, 320, 470, 260, 0.18, 0.4), 0.68)
    save('voice/kurenai_gruntHeavy_2', mix((0, cry(0.07, 300, 330, 300, 0.05, 0.5)), (0.06, cry(0.28, 370, 520, 280, 0.2, 0.4))), 0.68)
    save('voice/kurenai_damage_1', cry(0.17, 430, 390, 270, 0.12), 0.55)
    save('voice/kurenai_damage_2', cry(0.19, 380, 450, 280, 0.15), 0.55)
    save('voice/kurenai_damageHeavy_1', cry(0.40, 430, 560, 250, 0.25), 0.7)
    save('voice/kurenai_ko_1', cry(0.90, 420, 640, 210, 0.18), 0.75)
    save('voice/kurenai_ko_2', cry(1.05, 560, 600, 190, 0.15), 0.75)
    save('lines/kurenai_spawn', room(mix((0, 0.6 * shimmer(0.4, PENT[:6])), (0.35, draw), (0.75, 0.8 * hum((293.7, 349.2), 0.26)))), 0.7)
    save('lines/kurenai_taunt_1', room(mix(*[(0.15 * i, (1 - 0.12 * i) * cry(0.12, 350 * 0.95 ** i, 330 * 0.95 ** i, 260 * 0.95 ** i, 0.05, 0.6)) for i in range(4)])), 0.6)
    save('lines/kurenai_victory', room(mix((0, cut(0.3, 0.9, 0.5)), (0.45, hum((293.7, 440, 466.2, 440), 0.30)), (1.75, mix((0, real('rpg_metalClick', 1, 0.08)), (0.03, crack(0.014, 900, 7000, 9)))))), 0.7)
    try:
        for f, text in ('kurenai', 'Koo reh nigh!'), ('kurenai_wins', 'Koo reh nigh wins!'):
            x = J.speak(text)
            save('announcer/' + f, room(x + 0.35 * band(x, 80, 260), 0.5, 0.2), 0.9)
    except (OSError, subprocess.CalledProcessError, IndexError) as e:
        print('no speech on this machine: announcer not made', e)


if __name__ == '__main__':
    main()
