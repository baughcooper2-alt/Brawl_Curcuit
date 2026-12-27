#!/usr/bin/env python3
"""The sounds moves had none of: bees, electricity, gauntlets, metal arms, rolling and riding (2026-12-27).

    python tools/sounds/real/make_new_sounds.py [name ...]     make them (none: all)
    python tools/sounds/real/make_new_sounds.py --cut <decoded>    take the pieces from the whole recordings again

Real recordings (CC0, cuts/ and credits.json, as in make_real_sounds.py) wherever one fits; made here from nothing where
none does: a swarm of bees, a propeller, a slip. A name ending in _loop joins its own end without a seam and plays as long
as something lasts (sounds.json's "loops"). Which move plays which: StreamingAssets/data/sounds.json.
"""
import os, sys, uuid
import numpy as np
import make_real_sounds as m
from make_real_sounds import c, SR, filt, limit, pitch, loud

rng = np.random.default_rng(7)
N = {}                                                         # name: (peak, loudness, layers); a layer: a cut, or (array, db, delay)
T = lambda d: np.arange(int(d * SR)) / SR
noise = lambda d, hp=0, lp=0: filt(rng.standard_normal(int(d * SR)), hp, lp)
wob = lambda d, hz: np.interp(T(d), np.linspace(0, d, max(3, int(d * hz))), rng.standard_normal(max(3, int(d * hz))))  # a slow random wander
env = lambda d, *p: np.interp(T(d), [a for a, _ in p], [b for _, b in p])


def saw(f):                                                    # a buzz at a changing pitch, its top rounded off
    p = np.cumsum(f) / SR
    return sum(np.sin(2 * np.pi * k * p) / k ** .8 for k in range(1, 15))


def bees(d, n, f0=205, rise=None):
    """n bees, each with its own note and way of drifting nearer and further."""
    y = np.zeros(int(d * SR))
    for _ in range(n):
        f = f0 * rng.uniform(.82, 1.35) * (1 + .035 * wob(d, 5) + .012 * wob(d, 24)) * (1 if rise is None else rise)
        y += saw(f) * np.clip(.5 + .38 * wob(d, 3.5), .06, 1.5)
    return filt(y, 160, 6500)


def arc(d, rate=55):
    """An electric arc: a harsh mains buzz, torn at random."""
    t = T(d)
    buzz = np.sign(np.sin(2 * np.pi * rate * 2 * t)) * (.5 + .5 * np.sin(2 * np.pi * rate * t))
    torn = np.repeat(rng.random(int(d * 130) + 1) ** 2, SR // 130 + 1)[:len(t)]
    return filt(buzz * noise(d, 900) * (.25 + torn), 700, 11000)


def loop(x, d, over=.35):
    """d seconds that run on from their end into their start."""
    n, o = int(d * SR), int(over * SR)
    while len(x) < n + o:                                      # (a short recording: laid end over start until it is long enough)
        k = np.linspace(0, np.pi / 2, q := min(o, len(x) // 3))
        x = np.concatenate([x[:-q], x[-q:] * np.cos(k) + x[:q] * np.sin(k), x[q:]])
    y, k = x[:n].copy(), np.linspace(0, np.pi / 2, o)
    y[:o] = y[:o] * np.sin(k) + x[n:n + o] * np.cos(k)
    return y


def s(name, peak, ld, *layers): N[name] = (peak, ld, layers)
def each(name, peak, ld, *variants, also=()):
    for i, v in enumerate(variants): s("%s_%d" % (name, i + 1), peak, ld, *v, *also)


SPARK, ZAP, BED, SERVO, SERVO2 = "fs807671", "fs707648", "fs871766", "fs740246", "fs687150"
LATCH, CLICK = "rpg_metalLatch", "rpg_metalClick"


def recipes():
    # --- Grudge's bees -------------------------------------------------------------------------------------------------
    s("grudge/bees_loop", .5, -19, (loop(bees(4.6, 26), 4.0), 0, 0))
    out = 1.3
    s("grudge/bees_out", .7, -13, (bees(out, 30, 225, env(out, (0, .7), (.25, 1.3), (1.3, 1.05))) * env(out, (0, 0), (.06, 1), (.6, .8), (1.3, 0)), 0, 0))
    each("grudge/sting", .6, -15, *[[(bees(.17, 3, f, env(.17, (0, .8), (.17, 1.5))) * env(.17, (0, 0), (.015, 1), (.12, .9), (.17, 0)), 0, 0),
                                     c("rpg_knifeSlice2", 0, .08, 7, -7, hp=1500, dly=.1)] for f in (330, 380, 300)])

    # --- Darwin's inventions -------------------------------------------------------------------------------------------
    crack = lambda st, db=0: c(ZAP, 3.13, .16, st, db, hp=300)
    each("darwin/zap", .75, -13, [crack(0), c("fs582631", .1, .3, 5, -2)], [crack(-2), c(SPARK, 1.7, .22, 2, -3)], [crack(2), c(SPARK, 3.6, .22, 0, -3)], also=[(arc(.2) * env(.2, (0, 1), (.2, 0)), -4, 0)])
    each("darwin/shock", .7, -13, *[[c(BED, t, .62, st, 0, fade=.25), c("fs582631", .1, .4, 2, -3)] for t, st in ((1.0, -3), (4.0, -5))],
         also=[(arc(.6, 60) * env(.6, (0, 1), (.42, .9), (.6, 0)), -1, 0)])
    s("darwin/zap_big", .95, -9, crack(-3, 2), c("fs582631", .1, .45, 0, 0), c(SPARK, 5.8, .5, -1, -2, dly=.03), c("sci_explosionCrunch_000", 0, .7, 4, -4), (arc(.35) * env(.35, (0, 1), (.35, 0)), -3, 0))
    s("darwin/coil_up", .55, -17, c(SERVO, .15, .3, 3, 0, onset=False), c(CLICK, .08, .09, 2, -2, dly=.22), (arc(.3, 90) * env(.3, (0, 0), (.3, 1)), -10, .05))
    s("darwin/strap", .6, -16, c("rpg_beltHandle1", .02, .22, 0, 0), c(LATCH, .03, .2, 1, -2, dly=.07))
    s("darwin/lever", .75, -13, c(LATCH, .03, .22, -5, 0), c("impact_impactMetal_medium_000", 0, .25, -3, -5, dly=.02))
    air = lambda src, at, dur, st, db=0: c(src, at, dur, st, db, hp=80, fade=.5, soft=True)
    each("darwin/wrench", .7, -15, [air("fs422495", .03, .3, -2)], [air("fs485277", .03, .32, -3)], also=[c("fs439540", .06, .4, -7, -15, dly=.12)])
    s("darwin/peel", .6, -16, c("fs148974", .11, .22, 3, 0), c("rpg_cloth4", .02, .25, 3, -5, hp=500, soft=True, dly=.03))
    d = .55
    chop = (.5 + .5 * np.sin(2 * np.pi * np.cumsum(env(d, (0, 17), (.2, 27), (d, 21))) / SR)) ** 3
    s("darwin/propeller", .65, -15, (noise(d, 250, 3200) * chop * env(d, (0, .2), (.1, 1), (.4, .9), (d, 0)), 0, 0),
      (filt(saw(env(d, (0, 90), (.2, 175), (d, 140))), 100, 2600) * env(d, (0, .3), (.1, 1), (.4, .8), (d, 0)), -8, 0))
    d = .7
    s("darwin/fall", .45, -19, (np.sin(2 * np.pi * np.cumsum(env(d, (0, 1750), (d, 620)) * (1 + .012 * np.sin(2 * np.pi * 7 * T(d)))) / SR) * env(d, (0, 0), (.05, 1), (.5, .8), (d, 0)), 0, 0),
      (noise(d, 400, 2500) * env(d, (0, 0), (.4, 1), (d, 0)), -9, 0))
    each("darwin/servo", .5, -18, *[[c(SERVO, t, .2, st, 0, onset=False), c(CLICK, .08, .08, st, -3, dly=.12)] for t, st in ((.2, 0), (.4, 2), (.3, -2))])
    each("darwin/gaunt", .75, -14, [air("fs422495", .03, .3, -4)], [air("fs422499", .02, .3, -5)], [air("fs485277", .03, .32, -5)],
         also=[c(SERVO, .3, .26, -5, -7, onset=False), c(LATCH, .03, .2, -5, -8, dly=.09)])
    s("darwin/gaunt_slam", .95, -9, c("impact_impactMetal_heavy_000", 0, .4, -4, 0), c("impact_impactMining_001", 0, .6, -2, -1), c("fs614062", 0, .6, -4, -5, hp=200))
    s("darwin/vortex", .6, -16, c("fs609395", 0, .95, 3, 0, hp=200, onset=False, fade=.6))
    s("darwin/lair_charge", .7, -14, c("fs440147", 4.42, .42, 0, 0, onset=False, fade=.1), (arc(.4, 70) * env(.4, (0, .1), (.4, 1)), -6, 0))
    s("darwin/lair_beam", .9, -11, c("fs440147", 4.85, .8, 0, 0), (arc(.6, 60) * env(.6, (0, 1), (.6, 0)), -5, 0))
    s("darwin/storm_loop", .3, -27, (loop(noise(3.6, 90, 500) * (1 + .4 * np.interp(T(3.6), np.linspace(0, 3.6, 9), rng.random(9))), 3.0), 0, 0),
      (loop(filt(m.cut(c(BED, 2.0, 3.6, 0, onset=False)), 800, 6000), 3.0), -9, 0))
    d = .24
    s("move/slip", .55, -15, (filt(saw(env(d, (0, 480), (.13, 1500), (d, 1150))), 350, 4500) * env(d, (0, 0), (.03, 1), (.17, .7), (d, 0)), 0, 0), c("rpg_cloth2", .08, .25, 2, -5))

    # --- Koko's metal arms, and his cannon filling -----------------------------------------------------------------------
    each("koko/servo", .5, -18, *[[c(SERVO2, t, .22, st, 0, onset=False), c(CLICK, .26, .08, 2, -4, dly=.13)] for t, st in ((.4, 4), (1.2, 6), (3.5, 5))])
    each("koko/arm", .75, -14, *[[c(SERVO, t, .3, st, -2, onset=False), c(LATCH, .03, .22, st - 1, 0, dly=.1), c("fs539972", .02, .3, 4, -7, onset=False)] for t, st in ((.2, 1), (.35, -1), (.28, 3))],
         also=[air("fs422495", .03, .25, 0, -4)])
    d = .16
    s("koko/load", .4, -20, (np.sin(2 * np.pi * np.cumsum(env(d, (0, 620), (d, 1180))) / SR) * env(d, (0, 0), (.01, 1), (d, 0)), 0, 0), c(CLICK, .26, .08, 4, -6))

    # --- Kaiser: straps and buckles, the drone's rotors, the charge waiting -----------------------------------------------
    each("kaiser/gear", .5, -18, [c("rpg_beltHandle2", .02, .22, 0)], [c("rpg_clothBelt", .03, .26, 0)], [c("rpg_handleSmallLeather", .02, .24, -1)], also=[c("rpg_dropLeather", .05, .2, 1, -7)])
    d = 2.4
    rot = sum(filt(saw(f * (1 + .006 * wob(d, 3))), 150, 3500) for f in (171, 178, 187, 193))
    s("kaiser/drone_loop", .3, -27, (loop(rot, 2.0), 0, 0), (loop(noise(d, 600, 5000), 2.0), -7, 0))
    beep = np.zeros(SR); b = T(.07); beep[:len(b)] = np.sin(2 * np.pi * 2100 * b) * env(.07, (0, 0), (.004, 1), (.05, .8), (.07, 0))
    s("kaiser/charge_loop", .3, -24, (beep, 0, 0))

    # --- Kroakus: the shuriken turning in the air, his open hand ------------------------------------------------------------
    d = 1.4
    turn = (.5 + .5 * np.sin(2 * np.pi * 15 * T(d))) ** 4
    s("kroakus/spin_loop", .4, -22, (loop(noise(d, 900, 5500) * turn, 1.0, .4), 0, 0), (loop(np.sin(2 * np.pi * 2300 * T(d)) * turn, 1.0, .4), -19, 0))
    each("kroakus/slap", .7, -14, [c("fs395357", .07, .2, 2), c("fs148974", .11, .15, 2, -4)], [c("fs395357", .07, .2, 0), c("fs148974", .11, .15, 5, -4)])

    # --- Briggs: claws, the boulder, the cart, the earth going by -----------------------------------------------------------------
    each("briggs/claw", .65, -15, [c("rpg_knifeSlice", .07, .28, -5)], [c("rpg_knifeSlice2", 0, .26, -4)], [c("rpg_knifeSlice", .07, .28, -7)], also=[c("fs734669", .36, .25, -2, -6)])
    s("briggs/roll_loop", .55, -19, (loop(filt(m.cut(c("fs222521", 1.0, 2.9, 0, onset=False)), 50, 1800), 2.4), 0, 0), (loop(m.cut(c("fs588590", 3.0, 2.9, -4, onset=False))[:int(2.9 * SR)], 2.4), -6, 0))
    s("briggs/dig_loop", .5, -19, (loop(pitch(m.cut(c("fs588590", 6.0, 2.6, -5, onset=False)), -5), 2.0), 0, 0), (loop(noise(2.6, 40, 220) * (1 + .8 * np.sin(2 * np.pi * 9 * T(2.6))), 2.0), -3, 0))
    s("briggs/cart_loop", .5, -19, (loop(m.read(os.path.join(m.ROOT, "briggs/cart_run.wav")), 2.0, .12), 0, 0))

    # --- Finn: the wave he rides ----------------------------------------------------------------------------------------------------
    s("finn/wave_loop", .5, -20, (loop(m.cut(c("fs587227", 1.8, 3.0, 0, onset=False)), 2.4), 0, 0), (loop(m.cut(c("fs532492", 1.6, 3.0, 0, onset=False)), 2.4), -8, 0))


def make(name):
    peak, want, layers = N[name]
    looped, parts = name.endswith("_loop"), []
    for l in layers:
        if isinstance(l, dict):
            x = pitch(m.cut(l), l["st"]) * 1.0
            n = max(1, int(len(x) * l["fade"])); x[-n:] *= np.cos(np.linspace(0, np.pi / 2, n)) ** 2
            k = int(.012 * SR) if l["soft"] else 40 if l["onset"] else int(min(.04 * SR, len(x) / 6))
            x[:k] *= np.linspace(0, 1, k)
            x, db, dly = filt(x - x.mean(), l["hp"], l["lp"]), l["db"], l["dly"]
        else: x, db, dly = l
        w = int(.008 * SR)
        x = limit(x, min(np.abs(x).max(), 2.0 * np.sqrt(np.convolve(x ** 2, np.ones(w) / w).max())))
        parts.append((int(dly * SR), x / np.abs(x).max() * 10 ** (db / 20)))
    y = np.zeros(max(d + len(x) for d, x in parts))
    for d, x in parts: y[d:d + len(x)] += x
    if not looped: y = filt(y, 25, 0)
    y *= peak / np.abs(y).max()
    up = 0.0
    for _ in range(8): up = min(7.0, up + want - loud(limit(y * 10 ** (up / 20), peak)))
    y = limit(y * 10 ** (up / 20), peak)
    if not looped:
        y = y[:min(len(y), np.flatnonzero(np.abs(y) > .0025 * peak)[-1] + 400)]
        y[-300:] *= np.linspace(1, 0, 300)
    path = os.path.join(m.ROOT, name + ".wav")
    m.save(path, y)
    if not os.path.exists(path + ".meta"):                     # (Unity writes these itself when it is not already open)
        with open(path + ".meta", "w", newline="\n") as f:
            f.write("fileFormatVersion: 2\nguid: %s\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n" % uuid.uuid4().hex)
    print("%-22s %.2f s  peak %.2f  loudness %5.1f (wanted %d)" % (name, len(y) / SR, np.abs(y).max(), loud(y), want))


if __name__ == "__main__":
    a = sys.argv[1:]
    if "--cut" in a: i = a.index("--cut"); m.DECODED = a[i + 1]; del a[i:i + 2]
    cuts = set(); was = m.cut
    m.cut = lambda l: (cuts.add(l["src"]), was(l))[1]
    recipes()
    for name in N:
        if not a or any(name.startswith(o) for o in a): make(name)
    print(len(N), "sounds from", len(cuts), "recordings")
