#!/usr/bin/env python3
"""Real recordings laid into the game's own sounds.

    python tools/sounds/real/make_real_sounds.py [folder or folder/name ...]     rebuild (none: all of them)
    python tools/sounds/real/make_real_sounds.py --list                          the names this script owns

Each sound below is a few cut pieces of public-domain (CC0) recordings over what is worth keeping of the synthesised
version it replaces: usually its low weight, sometimes a tonal part no recording has. A recording owns the attack.
Every result keeps the old file's name, its loudness and its peak, so volumes in the game's data still hold.

    base/     the synthesised versions, as they were (make_combat_sounds.py, make_move_sounds.py, fighters/*/sounds.py)
    cuts/     the pieces of the recordings used here, and nothing else of them; credits.json says whose they are
    --cut <decoded>   takes the pieces again from whole recordings, decoded to <name>.npy (mono, 44.1 kHz)

The other makers would write their own versions over these: run this script again after any of them. If a synthesised
sound was changed on purpose, copy its new version into base/ first.
"""
import io, json, os, sys, time, wave
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "../../../BrawlCircuit/Assets/StreamingAssets/sounds"))
BASE, CUTS = os.path.join(HERE, "base"), os.path.join(HERE, "cuts")
SR = 44100
DECODED = None
S = {}


# --- the pieces ---------------------------------------------------------------------------------------------------
def c(src, at=0.0, dur=0.5, st=0.0, db=0.0, hp=0, lp=0, dly=0.0, fade=0.35, onset=True, soft=False):
    """A cut: recording, second it starts near (its attack is found from there), length, semitones, level in the mix,
    filters, delay after the attack, the share of its length that fades out; soft: it swells in (a swish), keep that."""
    return dict(src=src, at=at, dur=dur, st=st, db=db, hp=hp, lp=lp, dly=dly, fade=fade, onset=onset, soft=soft)


def old(db=0.0, hp=0, lp=0, dly=0.0):
    return dict(src=None, db=db, hp=hp, lp=lp, dly=dly)


def each(name, *variants, also=()):
    """name_1, name_2...: one list of layers each, plus the layers they share. A name alone has one variant."""
    for i, v in enumerate(variants):
        S[name if len(variants) == 1 and name[-1] != "_" else name.rstrip("_") + "_%d" % (i + 1)] = list(v) + list(also)


def one(name, *layers):
    S[name] = list(layers)


FLESH = [0.94, 2.59, 4.16]                                     # three takes of a fist on meat
P = lambda k, n: "impact_impact%s_%03d" % (k, n)               # Kenney's impact set
W = lambda n: "rpg_footstep%02d" % n

# --- hits: a real smack in front, the game's own weight under it ----------------------------------------------------
smack = lambda k, st=0, db=4, dur=.35: c("fs344409", FLESH[k], dur, st, db, hp=220)
slap = lambda st=0, db=0, dur=.25: c("fs395357", .07, dur, st, db, hp=250)
clap = lambda st=0, db=0, dur=.2: c("fs770176", 0, dur, st, db, hp=300)
each("combat/hit_tap_", [clap(3, 2, .16)], [slap(4, 2, .16)], [clap(5, 2, .15)], [slap(2, 2, .15)], also=[old(-4)])
each("combat/hit_smack_", [smack(0), clap(0, 0)], [smack(1, 1), slap(0, -1)], [smack(2, -1), clap(-1, 0)], [slap(-1, 3, .3), smack(0, 2, 0)], also=[old(-3, lp=1200)])
each("combat/hit_punch_", [smack(1, 1), clap(1, 1)], [smack(2, 2), slap(1, 1)], also=[old(-3, lp=1200)])
for k in (0, 1):                                               # (kicks 3 to 5 come from an earlier audio pack and stay)
    one("combat/hit_kick_%d" % (k + 1), c("fs779805", .01, .5, k, 3, hp=150), slap(-3, 1), c("fs659460", 0, .3, -k, -3), old(-4, lp=900))
each("combat/hit_whack_", [c("fs779805", .01, .55, -1, 3, hp=150), smack(1, -2, 2)], [smack(1, -3), slap(-3, 1), c("fs659460", 0, .35, -1, -3)],
     [c("fs779805", .01, .55, -2, 3, hp=150), smack(2, -1, 2)], [smack(2, -3), clap(-3, 1), c("fs519262", .16, .5, 0, -1, hp=150)], also=[old(-3, lp=900)])
for k in (0, 1, 2):
    one("combat/hit_kraack_%d" % (k + 1), smack(2, (-2, -3.5, -5)[k], 5, .4), (clap(-3, 3), slap(-4, 3), clap(-5, 3))[k], c("fs251759", .08, .9, 1 - k, 1, hp=150),
        c("fs711657", .66, .6, k, -3, hp=400), old(-3, lp=900))
each("combat/hit_thump_", [c(P("Punch_heavy", 0), 0, .5, -2)], [c(P("Punch_heavy", 2), 0, .5, -2)], [c(P("Soft_heavy", 0), 0, .5, 0)], also=[old(-2)])
each("combat/hit_crack_", [c("rpg_chop", .04, .12, 0), c("fs385938", .15, .12, 4, -5, hp=300)], [c("fs103997", .06, .12, 1), c("fs385938", .15, .12, 6, -5, hp=300)],
     [c("rpg_chop", .04, .12, -2), c("fs103997", .06, .1, 3, -6)], also=[old(-4)])
each("combat/hit_boom_", [c("fs251759", .08, 1.6, -3), c("sci_lowFrequency_explosion_001", 0, .9, 0, -3)], [c("sci_explosionCrunch_003", 0, 1.4, -3), c("sci_lowFrequency_explosion_000", 0, 1.2, 0, -3)], also=[old(-1)])
each("combat/hit_meteor_", [c("fs251759", .08, 1.0, -1), c("fs519262", .16, .6, -2, -4)], [c("sci_explosionCrunch_001", 0, 1.0, 0), c("fs519262", 1.42, .6, -2, -4)], also=[old(-1)])
each("combat/land_thud_", [c("fs646662", .16, .35, -3), ], [c("fs646661", .09, .22, -2)], [c("fs614064", .02, .35, 0)], also=[old(-2)])
for k, g in ((1, ("fs848312", 1.07)), (2, ("fs554564", .06))):
    one("combat/shield_break_%d" % k, c(g[0], g[1], 1.2, 0), c("fs521342", .01, .8, 0, -6), old(-2))

# --- what a hit is made of --------------------------------------------------------------------------------------------
each("combat/mat_metal_", [c("fs614062", 0, .8, 1, hp=250)], [c("fs815763", .08, .7, 0)], [c(P("Metal_medium", 0), 0, .3, 0), c("fs815762", .06, .6, -3, -7)], also=[old(-7)])
each("combat/mat_rock_", [c("fs385938", .15, .5, 0)], [c("fs711657", .66, .55, 1)], also=[old(-6)])
each("combat/mat_wood_", [c("fs103997", .06, .35, 0)], [c(P("Plank_medium", 4), 0, .35, 2), c("rpg_chop", .04, .15, 0, -5)], also=[old(-8)])
each("combat/mat_water_", [c("fs676380", 0, .5, 1, hp=250)], [c("fs469608", 0, .5, 2, hp=250)], also=[old(-6)])
each("combat/mat_blade_", [c("rpg_knifeSlice2", 0, .3, 0)], [c("rpg_knifeSlice", .07, .45, 0)], also=[old(-7)])
each("combat/mat_ice_", [c("fs624163", .04, .5, 0)], [c("fs764657", .78, .5, 1)], also=[old(-6)])
each("combat/mat_fire_", [c("fs539972", 0, .7, 1, onset=False)], [c("fs267887", .04, .8, 0)], also=[old(-4)])
each("combat/mat_electric_", [c("fs582631", .1, .45, 3)], [c("fs707648", 3.16, .45, 0)], also=[old(-3)])
each("combat/mat_goo_", [c("fs433819", .56, .28, -2)], [c("fs649977", .45, .4, -2)], also=[old(-3)])

# --- swings and air ---------------------------------------------------------------------------------------------------
air = lambda src, at, dur, st=0, db=0, hp=300: c(src, at, dur, st, db, hp=hp, fade=.5, soft=True)
each("combat/swing_light_", [air("fs393811", 0, .14, 2)], [air("fs855286", 1.18, .14, 3)], [air("fs855286", 2.0, .14, 3)], also=[old(-5)])
each("combat/swing_strike_", [air("fs263595", .02, .24)], [air("fs263595", .55, .24)], [air("fs263595", 1.07, .24)], also=[old(-6)])
each("combat/swing_kick_", [air("fs855286", 1.71, .2, 1)], [air("fs855286", 2.28, .2, 1)], [air("fs855286", 2.79, .2, 0)], also=[old(-5)])
each("combat/swing_heavy_", [air("fs422495", .03, .3, -1, hp=60)], [air("fs485277", .03, .32, 0, hp=60)], [air("fs422499", .02, .3, -2, hp=60)],
     also=[air("fs263595", .02, .28, -5, -4), old(-4)])

# --- moving about -----------------------------------------------------------------------------------------------------
each("move/step_wood_", *[[c(W(n), 0, .22, 0)] for n in (0, 2, 5, 8, 9)], also=[old(-7)])
each("move/step_stone_", [c("fs517124", .12, .22)], [c("fs517136", .15, .22)], [c("impact_footstep_concrete_001", 0, .12)], [c("impact_footstep_concrete_002", 0, .12)],
     [c("fs517124", .12, .22, 1.5)], also=[old(-6)])
each("move/step_grass_", *[[c("impact_footstep_grass_%03d" % n, 0, .24, 2, hp=200, fade=.6)] for n in range(5)], also=[old(-5)])
each("move/land_", [c("fs646661", .09, .22)], [c("fs572459", .15, .24)], [c("fs646662", .16, .28)], [c("fs646661", .09, .22, -1.5)], also=[old(-1)])
each("move/roll_", [c("fs494796", .2, .45, onset=False)], [c("fs494790", .2, .45, onset=False)], [c("fs494791", .2, .45, onset=False)], also=[old(-2)])
each("move/grab_catch_", [c("fs395357", .07, .2, -2)], [c("rpg_dropLeather", .05, .24, 2)], [c("fs395357", .07, .2, -4)], also=[c("rpg_cloth4", .02, .2, 0, -7), old(-3)])
each("move/walljump_", *[[c("impact_footstep_concrete_%03d" % n, 0, .12, -1)] for n in (1, 2, 0)], also=[old(-2)])
each("move/throw_", [c("rpg_cloth2", .08, .3, 0, -5)], [c("rpg_cloth1", .08, .3, 1, -5)], [c("fs494795", .36, .35, 1, -5)], also=[old(0)])
each("move/ledge_", *[[c("fs395357", .07, .15, s)] for s in (0, 1.5, -1.5)], also=[old(-3)])

# --- Darwin ------------------------------------------------------------------------------------------------------------
each("darwin/page_", [c("rpg_bookFlip1", .57, .19)], [c("rpg_bookFlip3", .01, .23)], [c("rpg_bookFlip2", .3, .13, 0), c("rpg_bookFlip3", .01, .2, 2, -5)])
one("darwin/book_shut", c("rpg_bookClose", .05, .2, -1), old(-7))
each("darwin/rip_", [c("fs222521", 1.0, .8, 0, onset=False), c("fs711657", .66, .7, 0, -3)], [c("fs711657", .66, .8, -2), c("fs569745", .33, .5, 0, -7)], also=[old(-2)])
each("darwin/forge_", *[[c("fs815762", t, .4, -4)] for t in (.07, 1.49, 2.9, 4.37)], also=[c("rpg_metalLatch", .03, .22, -2, -5), old(-3)])
one("darwin/gauntlet_on", c("rpg_metalLatch", .03, .22, -4), c("fs740246", .1, .5, -6, -9, dly=.05, onset=False), c("fs784155", 0, .4, -3, -4, dly=.3), old(-2))

# --- Koko: his blasters stay his own (energy cannons), with real mechanism and real blast air behind them ----------------
each("koko/click_", [c("rpg_metalClick", .08, .09, 0)], [c("rpg_metalClick", .26, .09, 0)], [c("rpg_metalLatch", .03, .09, 3)], also=[old(-6)])
each("koko/mount_", [c("rpg_metalLatch", .03, .22, -3)], [c("rpg_metalClick", .08, .3, -4)], also=[c("fs740246", .1, .3, -5, -10, onset=False), old(-2)])
each("koko/heavy_", [c("fs559842", .16, .6, -3)], [c("sci_explosionCrunch_000", 0, .7, 2), c("fs559842", .16, .4, -5, -5)], also=[old(-1)])
each("koko/scatter_", [c("fs702672", .03, .42, -1)], [c("fs559842", .16, .42, 0)], [c("fs702672", .03, .42, -3)], also=[old(-2)])
each("koko/rocket_", *[[c("fs267887", .04, .8, s), c("fs559842", .16, .3, -4, -7)] for s in (0, -2, 1.5)], also=[old(-1)])
each("koko/thrust_", *[[c("fs539972", 0, .5, s, onset=False)] for s in (2, 0, 3.5)], also=[old(-1)])

# --- Echo ----------------------------------------------------------------------------------------------------------------
each("echo/flap_", *[[c("fs844390", t, .3, 1, -2, hp=60, dly=.03)] for t in (.08, 1.42, 2.51, 3.94, 4.87)], also=[old(-1)])
one("echo/slam", c("fs251759", .08, 1.3, -2), c(P("Mining", 0), 0, .7, 0, -4), old(-1))

# --- Briggs: dirt, rock and iron ----------------------------------------------------------------------------------------------
each("briggs/dig_", [c("fs569745", .33, .45, -3)], [c("fs734669", .36, .45, -5)], [c("fs569745", 1.17, .45, -4)], also=[c("fs691985", 0, .4, 2, -4), old(-3)])
one("briggs/dig", c("fs588590", 1.98, .7, -4), c("fs691985", 0, .5, 1, -3), old(-3))
one("briggs/rocks", c("fs443959", .02, .8, 0), c("fs569745", .33, .7, -4, -5), old(-3))
one("briggs/rockslide", c("fs222521", 1.0, 1.6, 0, onset=False), c("fs711657", .66, 1.4, -3, -1), c("fs569745", .33, 1.4, -5, -6), old(-2))
one("briggs/shatter", c("fs711657", .66, .9, 0), c("fs385938", .15, .5, -2, -2), old(-4))
one("briggs/slam", c(P("Mining", 1), 0, .7, -1), c("fs385938", .15, .5, -4, -4), old(-2))
one("briggs/erupt", c("fs251759", .08, 1.0, -1), c("fs711657", .66, 1.0, -2, -3), old(-2))
one("briggs/clang", c("fs718749", .19, .7, 0), c("fs815763", .08, .7, -2, -7), old(-3))
one("briggs/clack", c(P("Plank_medium", 4), 0, .18, 4), c("rpg_chop", .04, .12, 1, -3), old(-6))
one("briggs/crash", c("fs614062", 0, .88, -3), c("fs711657", .66, .8, 1, -4), c("fs614062", 0, .5, 2, -7, dly=.09), old(-3))

# --- Kroakus: steel, chain and smoke ---------------------------------------------------------------------------------------------
each("kroakus/cut_", [c("fs118797", .07, .22, 0)], [c("rpg_knifeSlice", .07, .22, 0)], [c("rpg_knifeSlice2", 0, .2, 1)], also=[old(-5)])
one("kroakus/draw", c("fs788532", .15, .6, 0), old(-6))
one("kroakus/chain_ready", c("fs448917", 1.37, .5, -3), old(-4))
one("kroakus/chain_reel", c("fs448917", 4.3, .7, -2, onset=False), old(-5))
one("kroakus/chain_swing", c("fs448917", 2.04, .58, -4), old(-3))
one("kroakus/chain_throw", c("fs448917", 6.9, .6, -3), old(-3))
one("kroakus/chain_bite", c("fs614062", 0, .4, 3), c("fs448917", 7.9, .5, -3, -3, dly=.02), old(-3))
one("kroakus/crash", c("fs385938", .15, .5, -2), c("fs711657", .66, .58, 0, -2), old(-2))
each("kroakus/smoke_", [c("fs332602", .08, .62, 0)], [c("fs714257", 0, .45, 0), c("fs332602", .08, .6, -2, -5)], also=[old(-3)])
one("kroakus/tongue", c("fs148974", .11, .3, -4), old(-1))

# --- Kaiser: kit and breaching -------------------------------------------------------------------------------------------------
one("kaiser/click", c("rpg_metalClick", .08, .07, 2), old(-6))
one("kaiser/static", c("fs607405", 1.38, .3, -3), old(-5))
one("kaiser/doorkick", c("fs519262", 1.41, .6, -1), c("rpg_doorClose_4", .09, .5, -3, -2), c("fs103997", .06, .4, -4, -4), old(-2))
one("kaiser/flashbang", c("fs559842", .16, 1.2, 0), old(-1))
one("kaiser/pin", c("rpg_metalLatch", .03, .22, 3), old(-4))

# --- Grudge ------------------------------------------------------------------------------------------------------------------------
each("grudge/dig_", [c("fs569745", .54, .38, -2)], [c("fs734669", .77, .38, -4)], [c("fs569745", 1.54, .38, -3)], also=[c("fs691985", 0, .35, 4, -5), old(-3)])
one("grudge/splat", c("fs649977", .45, .35, -4), c("fs469608", .1, .3, -3, -6), old(-1))
one("grudge/hive", c("fs103997", .06, .23, -3), c("rpg_chop", .04, .16, -3, -4), old(-3))

# --- Finn: water ----------------------------------------------------------------------------------------------------------------------
each("finn/wet_", [c("fs316590", .01, .28, 1)], [c("fs316590", .2, .28, 2)], also=[old(-5)])
one("finn/blast", c("fs676380", 0, .8, -2), c("fs532492", 1.2, .6, 0, -5, onset=False), old(-3))
one("finn/burst", c("fs676380", 0, .58, 2), old(-4))
one("finn/erupt", c("fs469608", 0, 1.1, -3), c("fs532492", 1.2, 1.0, -3, -4, onset=False), old(-1))
one("finn/geyser", c("fs532492", 1.2, 1.05, -2, onset=False), c("fs469608", 0, .9, 0, -3), old(-2))
one("finn/flop", c("fs676380", 0, .34, -1), c("fs395357", .07, .2, -5, -4), old(-3))
one("finn/slam", c("fs676380", 0, .68, -4), c("fs519262", .16, .5, -2, -3), old(-2))
one("finn/squirt", c("fs532492", 1.2, .3, 4, onset=False), old(-3))
one("finn/slide", c("fs611289", .05, .5, 0, onset=False), old(-4))
one("finn/tide", c("fs587227", 1.7, 1.8, -2, onset=False), old(-2))
one("finn/wave", c("fs587227", 3.1, 1.1, 0, onset=False), old(-3))
one("finn/tail", c("fs611289", .05, .33, -2, onset=False), old(-3))

# --- stage hazards and items ------------------------------------------------------------------------------------------------------------
each("hazard/crate_land_", *[[c(P("Plank_medium", n), 0, .6, -3), c("fs519262", t, .6, 0, -4)] for n, t in ((1, .16), (3, 1.42), (4, 2.79))], also=[old(-3)])
each("hazard/sign_land_", [c("fs614062", 0, .75, 0)], [c("fs614062", 0, .75, -2)], also=[c("fs848312", 1.07, .6, 0, -9), old(-3)])
each("hazard/geyser_go_", [c("fs532492", 1.2, 1.2, -5, onset=False)], [c("fs457294", .02, 1.2, -5)], also=[old(-2)])
one("hazard/wave_go", c("fs587227", 1.6, 2.3, -3, onset=False), old(-3))
each("hazard/firework_go_", *[[c("fs559842", .16, 1.0, s, dly=.37), c("fs251759", .08, 1.0, s, -5, dly=.37)] for s in (0, -2, 2)], also=[old(-2)])
each("item/boom_go_", [c("fs251759", .08, 1.7, -1), ], [c("fs251759", .08, 1.7, -3), c("sci_explosionCrunch_003", 0, 1.4, 0, -5)], also=[old(-1)])
one("item/boom_land", c(P("Metal_heavy", 0), 0, .16, -2), old(-1))
each("item/chair_hit_", *[[c(P("Metal_medium", n), 0, .26, 0), c("fs784155", 0, .5, s, -3)] for n, s in ((0, 0), (1, 2), (3, -2))], also=[old(-3)])
each("item/chair_land_", *[[c(P("Tin_medium", n), 0, .2, 0), c("fs784155", 0, .4, 4, -5)] for n in (0, 1, 3)], also=[old(-4)])
one("item/chair_bits", c("rpg_metalPot3", .05, .86, 0), old(-3))
each("item/throw_", [air("fs263595", .02, .26, 1)], [air("fs263595", .55, .26, 2)], also=[old(-4)])

SEA = c("fs619424", 1.0, 16.4, onset=False)                    # Tidebreak's bed: real waves under its gulls and ropes; loops


# --- making them -------------------------------------------------------------------------------------------------------
def read(path):
    with wave.open(path, "rb") as f:
        assert f.getsampwidth() == 2 and f.getframerate() == SR, path
        return (np.frombuffer(f.readframes(f.getnframes()), "<i2").astype(float) / 32768).reshape(-1, f.getnchannels()).mean(1)


def save(path, x):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    b = io.BytesIO()
    with wave.open(b, "wb") as f:
        f.setnchannels(1); f.setsampwidth(2); f.setframerate(SR)
        f.writeframes(np.round(np.clip(x, -1, 1) * 32767).astype("<i2").tobytes())
    for again in range(40):                                    # (an open Unity editor may be reading it just now)
        try:
            with open(path, "wb") as f: f.write(b.getvalue())
            return
        except OSError:
            if again == 39: raise
            time.sleep(.25)


def filt(x, hp, lp):
    """Gentle (12 dB an octave) and without a shift in time."""
    if not hp and not lp:
        return x
    n = len(x) + SR // 4
    f = np.fft.rfftfreq(n, 1 / SR)
    g = np.ones(len(f))
    if hp: g *= (f / hp) ** 2 / (1 + (f / hp) ** 2)
    if lp: g *= 1 / (1 + (f / lp) ** 2)
    return np.fft.irfft(np.fft.rfft(x, n) * g, n)[:len(x)]


def cut_name(l):
    return "%s@%05d+%04d%s.wav" % (l["src"], round(l["at"] * 1000), round(l["dur"] * 1000 * 2 ** (l["st"] / 12)), "w" if l["soft"] else "" if l["onset"] else "s")


def cut(l):
    path = os.path.join(CUTS, cut_name(l))
    if DECODED:
        x = np.load(os.path.join(DECODED, l["src"] + ".npy")).astype(float)
        n = int(l["dur"] * SR * 2 ** (l["st"] / 12)) + 1
        a = int(l["at"] * SR)
        if l["onset"]:  # the attack: the first moment of the next 0.12 s to reach a third of what follows
            w = np.abs(x[max(0, a - int(.03 * SR)):a + int(.12 * SR)])
            a = max(0, max(0, a - int(.03 * SR)) + int(np.argmax(w > w.max() * (.08 if l["soft"] else .33))) - int((.01 if l["soft"] else .0015) * SR))
        x = x[a:a + n]
        if np.abs(x).max() < 1e-4: raise SystemExit("silent cut: %s" % l)
        save(path, x / np.abs(x).max() * .98)
    return read(path)


def pitch(x, st):
    if not st: return x
    k = 2 ** (st / 12)
    if k > 1: x = filt(x, 0, SR / 2 / k * .95)
    return np.interp(np.arange(0, len(x) - 1, k), np.arange(len(x)), x)


def loud(x):
    """How loud it seems: the loudest 60 ms, with the ear's dullness to the lowest and highest sounds."""
    n = max(len(x), SR // 4)
    f = np.fft.rfftfreq(n, 1 / SR) + 1e-9
    a = 12194 ** 2 * f ** 4 / ((f ** 2 + 20.6 ** 2) * np.sqrt((f ** 2 + 107.7 ** 2) * (f ** 2 + 737.9 ** 2)) * (f ** 2 + 12194 ** 2)) * 1.2589
    y = np.fft.irfft(np.fft.rfft(x, n) * a, n)
    w = int(.06 * SR)
    p = np.convolve(y ** 2, np.ones(w) / w)
    return 10 * np.log10(p.max() + 1e-12)


def limit(x, top):
    """Peaks above 80 % of the ceiling are rounded off, never clipped."""
    k = top * .8
    a = np.abs(x)
    return np.where(a <= k, x, np.sign(x) * (k + (top - k) * np.tanh((a - k) / (top - k))))


def build(name):
    was = read(os.path.join(BASE, name + ".wav"))
    peak = np.abs(was).max()
    parts = []
    for l in S[name]:
        if l["src"]:
            x = pitch(cut(l), l["st"])
            n = max(1, int(len(x) * l["fade"]))
            x = x * 1.0; x[-n:] *= np.cos(np.linspace(0, np.pi / 2, n)) ** 2
            k = int(.012 * SR) if l["soft"] else 40 if l["onset"] else int(min(.04 * SR, len(x) / 6))
            x[:k] *= np.linspace(0, 1, k)
        else:
            x = was
        x = filt(x - x.mean(), l["hp"], l["lp"])
        if l["src"]:                                           # a recording's one stray spike does not set its level
            w = int(.008 * SR)
            x = limit(x, min(np.abs(x).max(), 2.0 * np.sqrt(np.convolve(x ** 2, np.ones(w) / w).max())))
        parts.append((int(l["dly"] * SR), x / np.abs(x).max() * 10 ** (l["db"] / 20)))
    y = np.zeros(max(d + len(x) for d, x in parts))
    for d, x in parts: y[d:d + len(x)] += x
    y = filt(y, 25, 0)
    y *= peak / np.abs(y).max()
    want = loud(was)
    y, up = y * 1.0, 0.0
    for _ in range(6):                                         # as loud as it was, with never more than 7 dB of rounding
        up = min(7.0, up + want - loud(limit(y * 10 ** (up / 20), peak)))
    y = limit(y * 10 ** (up / 20), peak)
    last = np.flatnonzero(np.abs(y) > 10 ** (-52 / 20) * peak)[-1]
    y = y[:min(len(y), last + 400)]
    y[-300:] *= np.linspace(1, 0, 300)
    save(os.path.join(ROOT, name + ".wav"), y)
    return was, y


def build_sea():
    was = read(os.path.join(BASE, "stage/harbor.wav"))
    x, over = filt(cut(SEA), 90, 0), int(2.2 * SR)
    y = x[:len(was)].copy()                                    # its end runs on under its start, so the loop has no seam
    k = np.linspace(0, np.pi / 2, over)
    y[:over] = y[:over] * np.sin(k) + x[len(was):len(was) + over] * np.cos(k)
    rms = lambda v: np.sqrt(np.mean(v ** 2))
    y = y / rms(y) * rms(was) * .9 + was * .6
    y = limit(y * rms(was) / rms(y), np.abs(was).max())
    save(os.path.join(ROOT, "stage/harbor.wav"), y)


def main():
    global DECODED
    a = sys.argv[1:]
    if "--list" in a: print("\n".join(sorted(list(S) + ["stage/harbor"]))); return
    if "--cut" in a: i = a.index("--cut"); DECODED = a[i + 1]; del a[i:i + 2]
    n = 0
    for name in S:
        if a and not any(name == o or name.startswith(o.rstrip("/") + "/") or name.rsplit("_", 1)[0] == o for o in a): continue
        was, y = build(name); n += 1
        print("%-24s %.2f > %.2f s   loudness %+5.1f dB   peak %.2f > %.2f" % (name, len(was) / SR, len(y) / SR, loud(y) - loud(was), np.abs(was).max(), np.abs(y).max()))
    if not a or "stage" in a or "stage/harbor" in a: build_sea(); n += 1
    print("made", n, "sounds")


if __name__ == "__main__":
    main()
