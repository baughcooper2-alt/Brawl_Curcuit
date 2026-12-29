#!/usr/bin/env python3
# =============================================================================
# tools/sounds/make_step_sounds.py
# Every fighter's own footsteps (docs/smash-weight-study-2026-12-28.md): sounds/step/<fighter>_<walk|run|turn>_<n>.wav.
# The body coming down is here; the floor under it (move/step_stone, metal, wood, grass) is played quietly on top by the game
# (CombatAudio.Moves.cs, SharedStep). Synthesised from scratch with make_move_sounds.py's tools; Briggs, Finn and Cairn are
# made from the footsteps they already had. Mono, 44.1 kHz, 16-bit.
#   walk  a foot set down        run  a deeper, harder thud        turn  the foot planted to stop or turn, with a scrape
#   hand  (Darwin) his knuckles coming down in the gallop
#   python3 tools/sounds/make_step_sounds.py [fighter ...]
# =============================================================================
import sys, wave, os
import numpy as np
import make_move_sounds as M
from make_move_sounds import SR, ROOT, times, env, sweep_phase, bandpass, lowpass, highpass, modes, nz, bump, trim_tail, write


def thud(t, f0, f1, ring, second=0.45):
    """The weight: a low drop, with its octave so that small speakers still say it."""
    p = sweep_phase(t, f0, f1, 0.016)
    return np.sin(p) * env(t, 0.0015, ring) + second * np.sin(2 * p) * env(t, 0.001, ring * 0.6)


def slap(r, t, lo, hi, d):
    return bandpass(nz(r, t), lo, hi) * env(t, 0.0008, d)


def scrape(r, t, lo, hi, at, width):
    return bandpass(nz(r, t), lo, hi) * bump(t, at, width) * (0.6 + 0.4 * np.sign(np.sin(2 * np.pi * r.uniform(45, 70) * t)))


# f0, f1: the drop in Hz; ring: how long it lasts; top: what the foot itself is made of
def darwin(t, r, k):  # a gorilla's bare palms: a big soft boom and a leathery slap
    return thud(t, 175 - 20 * k, 76 - 8 * k, 0.045 + 0.025 * k, 0.75) + 1.1 * slap(r, t, 180, 700, 0.024) + 0.25 * slap(r, t, 900, 2600, 0.008)


def knuckles(t, r, k):  # Darwin's fists in his gallop: harder and drier than his feet, with the knock of bone in it
    knock = modes(t, ((290, .45, .020), (520, .22, .012)), r, 0.05)
    return 0.8 * thud(t, 205, 105, 0.034, 0.6) + 0.8 * knock + 0.7 * slap(r, t, 300, 1100, 0.012)


def duddud(t, r, k):  # Koko: small bare feet, and a tick from the arms on his back
    tick = modes(t, ((1450, .12, .012), (2300, .08, .009)), r, 0.05) * (t > 0.022)
    return 0.8 * thud(t, 260 - 30 * k, 130, 0.022 + 0.01 * k, 0.35) + 0.45 * slap(r, t, 500, 1900, 0.01) + tick


def kaiser(t, r, k):  # boots: the heel, then the sole
    heel = modes(t, ((330, .5, .018), (610, .22, .012)), r, 0.04) + 0.35 * slap(r, t, 1500, 4200, 0.004)
    sole = np.roll(slap(r, t, 300, 1300, 0.014), int(0.03 * SR)); sole[:int(0.03 * SR)] = 0
    return 0.9 * thud(t, 185 - 30 * k, 88 - 8 * k, 0.03 + 0.018 * k) + 0.7 * heel + 0.4 * sole


def grudge(t, r, k):  # heavy boots with a buckle that shakes
    chink = sum(modes(np.clip(t - d, 0, None), ((3100, .06, .02), (4300, .04, .014)), r, 0.06) * (t > d) for d in (0.018, 0.05))
    return thud(t, 175 - 25 * k, 80, 0.032 + 0.016 * k) + 0.5 * slap(r, t, 350, 1500, 0.012) + chink


def echo(t, r, k):  # a little bat: claws, hardly any weight
    claws = sum(modes(np.clip(t - d, 0, None), ((1700, .3, .007), (2700, .16, .005)), r, 0.08) * (t > d) for d in (0.0, 0.009, 0.017))
    return 0.4 * thud(t, 300, 170, 0.014 + 0.006 * k, 0.3) + 0.6 * claws + 0.2 * slap(r, t, 1200, 4000, 0.006)


def kroakus(t, r, k):  # wet webbed feet
    wet = bandpass(nz(r, t), 500, 2400) * (env(t, 0.002, 0.014) + 0.5 * bump(t, 0.045, 0.01))
    blip = np.sin(sweep_phase(t, 280, 620, 0.03)) * bump(t, 0.05, 0.012) * 0.22
    return 0.75 * thud(t, 215 - 25 * k, 110, 0.024 + 0.012 * k, 0.35) + 0.55 * wet + blip


def scourge(t, r, k):  # talons and a heavy cloak
    talon = modes(t, ((880, .2, .012), (1430, .12, .009)), r, 0.05) + 0.25 * slap(r, t, 1800, 5000, 0.004)
    cloak = bandpass(nz(r, t), 300, 1100) * bump(t, 0.05, 0.02) * 0.3
    return thud(t, 170 - 20 * k, 76 - 6 * k, 0.036 + 0.02 * k, 0.65) + 0.9 * talon + cloak


def maverick(t, r, k):  # big flat webbed feet, dry: a leathery flap that lands heel to toe, and the bombs shifting in the crate behind him
    flap = slap(r, t, 380, 1500, 0.013) + 0.6 * bandpass(nz(r, t), 700, 2300) * bump(t, 0.022, 0.006)
    crate = sum(modes(np.clip(t - d, 0, None), ((410, .16, .016), (930, .08, .010)), r, 0.07) * (t > d) for d in (0.034, 0.061))
    return 0.9 * thud(t, 205 - 25 * k, 98, 0.028 + 0.014 * k, 0.45) + 0.7 * flap + (0.5 + 0.4 * k) * crate


def jackpot(t, r, k):  # hard leather heels: heel, then toe
    tap = modes(t, ((640, .25, .010), (1180, .14, .007)), r, 0.05) + 0.35 * slap(r, t, 900, 3600, 0.005)
    toe = bandpass(nz(r, t), 700, 2600) * bump(t, 0.045 - 0.012 * k, 0.006) * 0.4
    return 0.8 * thud(t, 205 - 20 * k, 98, 0.024 + 0.012 * k, 0.5) + 0.75 * tap + toe


def kurenai(t, r, k):  # bare pads and a hint of claw: hardly there
    return 0.7 * thud(t, 260 - 20 * k, 130, 0.018 + 0.008 * k, 0.35) + 0.30 * slap(r, t, 500, 2600, 0.006) + 0.16 * bandpass(nz(r, t), 2600, 6000) * bump(t, 0.010, 0.004)


def own(name):  # a fighter who already has steps: those, lower and longer for a run, softer for a walk
    folder = os.path.join(ROOT, name)
    files = sorted(f for f in os.listdir(folder) if f.startswith("step_") and f.endswith(".wav") and f[5].isdigit())

    def make(t, r, k, i):
        with wave.open(os.path.join(folder, files[i % len(files)])) as w:
            a = np.frombuffer(w.readframes(w.getnframes()), np.int16).astype(float) / 32768
        speed = (1.12 if k < 0.5 else 0.97) * (1 + r.uniform(-0.04, 0.04))
        a = np.interp(np.arange(0, len(a) - 1, speed), np.arange(len(a)), a)
        out = np.zeros(len(t)); n = min(len(a), len(t)); out[:n] = a[:n] / np.max(np.abs(a))
        grit = {"briggs": (500, 2200, 0.02), "finn": (900, 3200, 0.014), "cairn": (1100, 4200, 0.024)}[name]
        return out + 0.35 * thud(t, 170, 85, 0.03, 0.8) + (0.22 + 0.12 * k) * slap(r, t, *grit)
    return make


# peak: walk, run, turn (a heavy body louder, a light one hardly there)
WHO = {"darwin": (darwin, .36, .6), "briggs": (own("briggs"), .38, .62), "cairn": (own("cairn"), .38, .62), "scourge": (scourge, .32, .54),
       "finn": (own("finn"), .32, .54), "kaiser": (kaiser, .32, .54), "grudge": (grudge, .31, .52), "duddud": (duddud, .26, .42),
       "kroakus": (kroakus, .27, .42), "maverick": (maverick, .30, .48), "echo": (echo, .24, .38),
       "jackpot": (jackpot, .28, .46), "kurenai": (kurenai, .22, .36)}


# How far a walk is brought down in tone, and where its top is rolled off (the owner, 2026-12-28: "the sfx for walking should have a
# lower tone", "for bigger characters atleast"). The four biggest go down most, the middle ones half as much, Koko, Kroakus and Echo stay
# light. Briggs and Cairn start low: much further and a small speaker would lose them.
LOWER = {"darwin": (.76, 700), "scourge": (.76, 700), "briggs": (.82, 700), "cairn": (.94, 600), "grudge": (.86, 1000), "kaiser": (.86, 1000),
         "finn": (.86, 1100), "maverick": (.90, 1200), "jackpot": (.90, 1200)}


def lower(x, k, top):
    n = int(len(x) / k); x = np.interp(np.arange(n) * k, np.arange(len(x)), x)
    f = np.fft.rfftfreq(n, 1 / SR); return np.fft.irfft(np.fft.rfft(x) / np.sqrt(1 + (f / top) ** 2), n)


def main():
    for who, (fn, walk, run) in WHO.items():
        if len(sys.argv) > 1 and who not in sys.argv[1:]: continue
        for what, k, peak, count in (("walk", 0, walk, 4), ("run", 1, run, 5), ("turn", 1, run * 0.9, 3)) + ((("hand", 1, 0.5, 4),) if who == "darwin" else ()):
            line = []
            for i in range(count):
                r = np.random.default_rng(sum(map(ord, who + what)) * 37 + i)
                t = times(0.5 if what == "turn" else 0.36)
                x = np.asarray(fn(t, r, k, i) if fn.__name__ == "make" else (knuckles if what == "hand" else fn)(t, r, k), float)
                if what == "walk" and who in LOWER: x = lower(x, *LOWER[who])
                x = x / np.max(np.abs(x))
                if what == "turn": x = x + 0.4 * scrape(r, t, 350, 2200, 0.09, 0.045)
                x -= np.mean(x); n = int(0.06 * SR); x[-n:] *= np.cos(np.linspace(0, np.pi / 2, n)) ** 2
                x = trim_tail(x); write("step/%s_%s_%d" % (who, what, i + 1), x, peak)
                p = np.abs(np.fft.rfft(x)) ** 2; hz = np.fft.rfftfreq(len(x), 1 / SR); line.append(np.sum(hz * p) / np.sum(p))
            print("%-8s %-5s x%d  %.2f s  centre %4.0f Hz  peak %.2f" % (who, what, count, len(x) / SR, np.mean(line), peak))


if __name__ == "__main__":
    main()
