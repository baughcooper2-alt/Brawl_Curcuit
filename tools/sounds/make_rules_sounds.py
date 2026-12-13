#!/usr/bin/env python3
# =============================================================================
# tools/sounds/make_rules_sounds.py
# The GAME RULES' sounds (mono, 44.1 kHz, 16-bit) -> sounds/rules/<name>.wav, all synthesised here (no recordings, no
# ffmpeg). Played by Runtime/Audio/Sfx.cs on the sim's events.
#   surge_ready  - a Surge Meter filling up: a rising shimmer of chimes over an electric crackle
#   surge_lost   - ...lost unused: a falling power-down whirr
#   breaker      - the Circuit Breaker's placeholder (its 4 s cinematic, GameUI.Breaker.cs): a charging riser under the
#                  call-out, then at the cut (0.667 s) the blast: a crack, a sub boom, the shockwave's rush and a long rumble
#                  with crackle, swelling into the white-out as it lands (keep it BREAKER_FRAMES long)
#   tick         - each of the clock's last 10 seconds
#   time_up      - time's up: a deep gong
#
#   python3 tools/sounds/make_rules_sounds.py
# =============================================================================
import os, sys, uuid
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from synth import save as _save, times, resonator, rng, SR, OUT, env, place, boom, crack, swoosh, blank, noise, tone  # noqa: E402

SUB = "rules"
os.makedirs(os.path.join(OUT, SUB), exist_ok=True)
CUT = 40 / 60  # the cinematic's cut to the blast (GameUI.Breaker.cs CallFrames)
LENGTH = 240 / 60  # its length (mechanics.json BREAKER_FRAMES)


def save(name, sig, peak=0.85):
    _save(SUB + "/" + name, sig, peak)
    path = os.path.join(OUT, SUB, name + ".wav")
    m = path + ".meta"
    if not os.path.exists(m):  # keep the GUID once Unity knows the file
        with open(m, "w") as f:
            f.write("fileFormatVersion: 2\nguid: %s\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n" % uuid.uuid4().hex)


def smooth(x, fc):
    """One-pole low-pass, vectorised a block at a time (long signals)."""
    a = np.exp(-2 * np.pi * fc / SR)
    y = np.empty_like(x)
    acc = 0.0
    for i in range(0, len(x), 4096):
        blk = x[i:i + 4096]
        out = np.empty_like(blk)
        for j, v in enumerate(blk):
            acc = (1 - a) * v + a * acc
            out[j] = acc
        y[i:i + 4096] = out
    return y


def sweep(f0, f1, dur, curve=1.0):
    t = times(dur)
    f = f0 + (f1 - f0) * (t / dur) ** curve
    return np.sin(2 * np.pi * np.cumsum(f) / SR)


def zaps(dur, rate, amp):
    """Sparse electric crackle: short bright band-passed bursts."""
    out = blank(dur)
    n = int(dur * rate)
    for _ in range(n):
        at = rng.uniform(0, dur - 0.03)
        z = crack(0.025, rng.uniform(2500, 6500), 1800, 160) * amp * rng.uniform(0.4, 1)
        place(out, z, at)
    return out


def surge_ready():
    dur = 1.1
    sig = blank(dur)
    for k, f in enumerate([523.25, 659.25, 783.99, 1046.5, 1318.5]):  # C E G C E, rising
        place(sig, tone(f, 0.7, 5, ((1, 1.0), (2, 0.35), (3, 0.12))) * 0.5, k * 0.07)
    t = times(dur)
    sig += sweep(300, 1500, dur, 0.6) * env(t, 0.25, 3) * 0.18
    sig += zaps(dur, 26, 0.35) * np.exp(-t * 2.5)
    save("surge_ready", sig)


def surge_lost():
    dur = 0.8
    t = times(dur)
    sig = sweep(900, 120, dur, 0.5) * np.exp(-t * 3.2) * 0.6
    sig += np.sign(sweep(450, 60, dur, 0.5)) * np.exp(-t * 4) * 0.12
    sig += zaps(dur, 12, 0.25) * np.exp(-t * 5)
    save("surge_lost", sig)


def breaker():
    sig = blank(LENGTH)
    # the call-out: a charging riser (a rising tone with a hum under it, crackle building, a whoosh into the cut)
    rt = times(CUT)
    riser = sweep(110, 880, CUT, 1.6) * (rt / CUT) ** 1.5 * 0.35
    riser += np.sign(sweep(55, 220, CUT, 1.6)) * (rt / CUT) ** 2 * 0.08
    riser += zaps(CUT, 40, 0.5) * (rt / CUT) ** 1.2
    riser += swoosh(CUT, 300, 4000, 0.6) * (rt / CUT) ** 2
    place(sig, riser, 0)
    # the blast at the cut
    rest = LENGTH - CUT
    t = times(rest)
    place(sig, crack(0.35, 1800, 3500, 14) * 1.4, CUT)  # the crack
    place(sig, boom(rest, 70, 24, 0.9) * 1.6, CUT)       # the sub boom, a long tail
    rumble = smooth(noise(rest), 140) * 6 * env(t, 0.05, 0.75)  # the long low roar
    rumble *= 0.75 + 0.25 * np.sin(2 * np.pi * 3.5 * t + np.sin(2 * np.pi * 0.7 * t))
    place(sig, rumble, CUT)
    place(sig, smooth(noise(rest), 900) * 1.5 * env(t, 0.01, 2.2), CUT)  # the roar's upper body
    place(sig, swoosh(1.3, 3000, 300, 0.9), CUT + 0.15)                 # the shockwave rushing past
    place(sig, zaps(rest, 30, 0.45) * np.exp(-t * 0.9), CUT + 0.05)     # crackle: debris, fire
    # swelling into the white-out as it lands
    sw = 0.45
    st = times(sw)
    place(sig, smooth(noise(sw), 600) * 3 * (st / sw) ** 2, LENGTH - sw)
    fade = np.ones(len(sig))
    fade[-int(0.03 * SR):] = np.linspace(1, 0, int(0.03 * SR))
    save("breaker", sig * fade, 0.95)


def tick():
    sig = tone(1760, 0.09, 45, ((1, 1.0), (2.01, 0.3))) * 0.8
    place(sig, crack(0.02, 4000, 2500, 300) * 0.3, 0)
    save("tick", sig, 0.6)


def time_up():
    dur = 2.4
    t = times(dur)
    partials = ((1, 1.0), (2.76, 0.5), (5.4, 0.25), (8.93, 0.12), (1.5, 0.3))
    sig = sum(a * np.sin(2 * np.pi * 98 * k * t) * np.exp(-t * (1.1 + k * 0.35)) for k, a in partials)
    sig *= np.minimum(1, t / 0.004) * (1 + 0.06 * np.sin(2 * np.pi * 4.5 * t))
    place(sig, crack(0.06, 900, 800, 60) * 0.4, 0)
    save("time_up", sig)


if __name__ == "__main__":
    surge_ready()
    surge_lost()
    breaker()
    tick()
    time_up()
