# podium.py <models dir> <victories.json> [fighter ...] [--preview <dir>]
# The results screen's clips, for every fighter (2026-12-23, the owner: "for all characters a clapping animation for 2nd and 3rd place
# and then when you are first you are holding the trophy up showing it off"):
#   <Name>_Clap        loops, for the ones who came after        <Name>_Trophy      the trophy brought up from the belly, played once
#   <Name>_TrophyHold  loops: held up there and shown about
# Each is posed here from numbers (SPEC), the hands put on the trophy, the feet on the floor. It adds the clips to the finished model
# (a clip of the same name is replaced, so it can be run again) and writes the fighter's victory into victories.json: when the call
# lands, the confetti, and where the trophy sits in the hand that carries it. Run it last: a model built again loses these clips.
import copy, json, os, struct, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from supple import Rig, Glb, _pack, squeeze, qm, qc, qr, norm, qexp
from bound import frame

FPS = 60
rad = np.radians
V = lambda *a: np.array(a, float)

# Lengths are metres of the model, angles degrees. Sides are the fighter's own: x is + to their left, z is forward, y up.
#   feet (x, z, turned out), cup: metres for each of the trophy's 3 units, fist: a clip whose first frame has the hand shut
#   grip: how the hand that carries it holds on. 'palm': under it, 'stem': a fist round the stem, 'sides': both hands on the base
# A key (seconds, {...}): hip (down -), spine / chest / head (pitch, yaw, roll; pitch + is forward, yaw + to their left, roll + to their right),
#   cup (where its foot is), tip (its pitch, roll), on (how far the free hand holds it, 0-1), off (where the free hand is otherwise:
#   place, the way the fingers point, the way the index finger's side faces), hop, elbow (which way the carrying elbow points), wing
SPEC = {
    # one giant palm, effortless; the other fist thumps the chest twice, then sits on the hip
    'darwin': dict(name='Darwin', feet=(.150, .0, 16), cup=.145, fist='Darwin_Jog', grip='palm', hand='.r', fingers=V(-.75, 0, -.65), offclosed=True, beat=.72, end=2.5,
        keys=[(0, dict(hip=-.030, spine=(10, 0, 0), chest=(10, 0, 0), head=(12, -4, 0), cup=(-.07, .30, .27), tip=(-6, 0), on=1, off=((.20, .33, .24), (-.6, .3, .7), (0, 1, 0)), elbow=(-.9, -.4, -.3))),
              (.36, dict(hip=-.085, spine=(17, -6, 3), chest=(14, -8, 0), head=(16, -6, 0), cup=(-.10, .22, .30), tip=(-9, 3), on=1, off=((.20, .33, .24), (-.6, .3, .7), (0, 1, 0)), elbow=(-.9, -.4, -.3))),
              (.58, dict(hip=.004, spine=(-7, 5, 4), chest=(-8, 8, 6), head=(-13, -10, -2), cup=(-.27, .78, .15), tip=(-14, 5), on=0, off=((.30, .36, .12), (0, -.7, .7), (-.3, .6, .6)), elbow=(-1, -.1, -.2))),
              (.74, dict(hip=.010, spine=(-10, 7, 6), chest=(-10, 11, 8), head=(-14, -13, -4), cup=(-.315, .950, .02), tip=(5, -4), on=0, off=((.34, .42, .10), (-.2, -.4, .9), (-.5, .8, .2)), elbow=(-1, -.1, -.1))),
              (.96, dict(hip=-.014, spine=(-5, 4, 4), chest=(-6, 8, 6), head=(-8, -8, -4), cup=(-.315, .900, .03), tip=(-2, 2), on=0, off=((.26, .45, .24), (-1, .1, .1), (0, 1, .1)), elbow=(-1, -.1, -.1))),
              (1.10, dict(hip=-.016, spine=(-6, 3, 4), chest=(-7, 6, 6), head=(-10, -4, -4), cup=(-.315, .915, .03), tip=(0, 0), on=0, off=((.075, .425, .155), (-1, .05, .12), (0, 1, .1)), elbow=(-1, -.1, -.1))),
              (1.28, dict(hip=-.010, spine=(-7, 5, 4), chest=(-8, 9, 6), head=(-9, -6, -4), cup=(-.315, .925, .03), tip=(2, -1), on=0, off=((.28, .47, .27), (-1, .1, .1), (0, 1, .1)), elbow=(-1, -.1, -.1))),
              (1.42, dict(hip=-.016, spine=(-6, 3, 4), chest=(-7, 6, 6), head=(-10, -4, -4), cup=(-.315, .915, .03), tip=(0, 0), on=0, off=((.075, .425, .155), (-1, .05, .12), (0, 1, .1)), elbow=(-1, -.1, -.1))),
              (1.75, dict(hip=-.012, spine=(-6, 5, 4), chest=(-7, 8, 6), head=(-8, -6, -4), cup=(-.315, .925, .03), tip=(1, 1), on=0, off=((.33, .34, .12), (-.5, -.5, .5), (-.3, .3, .9)), elbow=(-1, -.1, -.1))),
              (2.1, dict(hip=-.012, spine=(-6, 4, 4), chest=(-7, 7, 6), head=(-9, -4, -4), cup=(-.315, .920, .03), tip=(0, 0), on=0, off=((.255, .27, .06), (-.8, -.5, .2), (-.3, .1, 1)), elbow=(-1, -.1, -.1)))],
        hold=dict(length=3.2, pump=1, up=.018, sway=3, look=9, breath=2.0, turn=16),
        clap=dict(length=3.6, at=(.35, 1.25, 2.15, 3.05), gap=.36, centre=(0, .40, .27), fingers=(66, 56), lean=(2, 1), nod=6, dip=.016, look=-6, tilt=6, sway=2.5, hit=1.0)),
    # a hop, and pumped up and down beside his head
    'duddud': dict(name='Koko', feet=(.215, .0, 20), cup=.158, fist='Koko_H_Idle', grip='stem', hand='.r', fingers=V(-.55, .10, .85), beat=.60, end=2.4,
        keys=[(0, dict(hip=-.03, spine=(8, 0, 0), chest=(6, 0, 0), head=(10, 0, 0), cup=(-.03, .40, .27), tip=(-4, 0), on=1, off=((.35, .45, .2), (0, .3, 1), (-.5, .8, 0)), elbow=(-.9, -.5, -.2))),
              (.30, dict(hip=-.115, spine=(16, -4, 0), chest=(12, -6, 0), head=(6, -4, 0), cup=(-.06, .27, .29), tip=(-8, 0), on=1, off=((.35, .45, .2), (0, .3, 1), (-.5, .8, 0)), elbow=(-.9, -.5, -.2))),
              (.46, dict(hip=.0, hop=.10, spine=(-6, 4, 5), chest=(-6, 6, 8), head=(-10, -6, 0), cup=(-.40, .74, .12), tip=(-10, 6), on=0, off=((.42, .60, .12), (.5, .7, .4), (-.6, .6, 0)), elbow=(-1, -.3, 0))),
              (.60, dict(hip=.0, hop=.16, spine=(-9, 6, 6), chest=(-8, 9, 11), head=(-12, -10, -3), cup=(-.50, 0.900, .02), tip=(6, -5), on=0, off=((.47, .76, .08), (.4, .9, .2), (-.8, .4, 0)), elbow=(-1, -.3, 0))),
              (.80, dict(hip=-.09, hop=.0, spine=(4, 2, 5), chest=(4, 4, 8), head=(-2, -6, -2), cup=(-.50, 0.790, .02), tip=(-7, 4), on=0, off=((.44, .55, .14), (.6, .5, .5), (-.6, .7, 0)), elbow=(-1, -.4, 0))),
              (1.02, dict(hip=-.015, spine=(-7, 5, 6), chest=(-6, 7, 10), head=(-9, -8, -3), cup=(-.50, 0.895, .02), tip=(4, -3), on=0, off=((.47, .72, .10), (.4, .9, .2), (-.8, .4, 0)), elbow=(-1, -.3, 0))),
              (1.24, dict(hip=-.05, spine=(0, 3, 5), chest=(0, 5, 8), head=(-4, -6, -2), cup=(-.50, 0.825, .02), tip=(-4, 2), on=0, off=((.45, .60, .12), (.5, .7, .4), (-.7, .6, 0)), elbow=(-1, -.4, 0))),
              (1.52, dict(hip=-.025, spine=(-5, 4, 6), chest=(-5, 6, 10), head=(-7, -7, -3), cup=(-.50, 0.880, .02), tip=(1, 0), on=0, off=((.42, .50, .12), (-.2, .5, .8), (-.7, .6, 0)), elbow=(-1, -.3, 0))),
              (2.0, dict(hip=-.03, spine=(-4, 4, 6), chest=(-4, 6, 10), head=(-6, -6, -3), cup=(-.50, 0.870, .02), tip=(0, 0), on=0, off=((.29, .325, .15), (-.9, -.3, .3), (-.1, .4, .9)), elbow=(-1, -.3, 0)))],
        hold=dict(length=2.4, pump=4, up=.045, sway=4, look=11, breath=1.4, turn=14),
        clap=dict(length=1.92, at=(.10, .42, .74, 1.06, 1.38, 1.70), gap=.27, centre=(0, .47, .29), fingers=(74, 66), lean=(5, 3), nod=5, dip=.028, look=-6, tilt=7, sway=5, hit=.9)),
    # nearly as big as he is: he heaves, his wings snap open, it wobbles, he has it
    'echo': dict(name='Echo', feet=(.175, .10, 14), cup=.170, fist=None, grip='stem', hand='.r', fingers=V(-.65, .10, .75), beat=.78, end=2.5, wings=True, sit=.022,
        keys=[(0, dict(hip=-.02, spine=(8, 0, 0), chest=(6, 0, 0), head=(12, 0, 0), cup=(-.03, .28, .37), tip=(-4, 0), on=1, off=((.35, .32, .3), (0, .2, 1), (-.5, .8, 0)), elbow=(-.9, -.4, -.3), wing=.25)),
              (.42, dict(hip=-.075, spine=(18, -4, 0), chest=(14, -6, 0), head=(14, -4, 0), cup=(-.05, .20, .39), tip=(-10, 0), on=1, off=((.35, .32, .3), (0, .2, 1), (-.5, .8, 0)), elbow=(-.9, -.4, -.3), wing=.0)),
              (.62, dict(hip=.0, spine=(-6, 4, 6), chest=(-6, 6, 9), head=(-8, -6, 0), cup=(-.44, .56, .22), tip=(-15, 9), on=0, off=((.40, .42, .24), (.5, .3, .8), (-.5, .8, 0)), elbow=(-1, -.3, 0), wing=.55)),
              (.78, dict(hip=.012, spine=(-10, 7, 8), chest=(-9, 10, 12), head=(-12, -10, -4), cup=(-.56, 0.735, .10), tip=(8, -9), on=0, off=((.43, .52, .20), (.8, .4, .4), (-.4, .9, 0)), elbow=(-1, -.3, 0), wing=1.15)),
              (1.0, dict(hip=-.03, spine=(-2, -2, -5), chest=(-2, -3, -6), head=(-6, -4, 3), cup=(-.56, 0.685, .10), tip=(-5, 9), on=0, off=((.44, .44, .20), (.9, .2, .4), (-.2, .9, 0)), elbow=(-1, -.3, 0), wing=.85)),
              (1.22, dict(hip=-.012, spine=(-6, 4, 8), chest=(-6, 7, 12), head=(-8, -8, -4), cup=(-.56, 0.715, .10), tip=(3, -6), on=0, off=((.43, .48, .20), (.8, .4, .4), (-.4, .9, 0)), elbow=(-1, -.3, 0), wing=1.05)),
              (1.5, dict(hip=-.02, spine=(-4, 3, 3), chest=(-5, 5, 6), head=(-7, -7, -2), cup=(-.56, 0.700, .10), tip=(-1, 2), on=0, off=((.36, .38, .24), (-.2, .4, .9), (-.6, .7, 0)), elbow=(-1, -.3, 0), wing=.95)),
              (2.1, dict(hip=-.02, spine=(-5, 4, 4), chest=(-5, 6, 8), head=(-7, -6, -3), cup=(-.56, 0.705, .10), tip=(0, 0), on=0, off=((.265, .245, .20), (-.7, -.6, .4), (-.2, .2, 1)), elbow=(-1, -.3, 0), wing=1.0))],
        hold=dict(length=3.0, pump=2, up=.020, sway=4, look=10, breath=1.6, turn=14, flap=2),
        clap=dict(length=2.72, at=(.12, .52, .92, 1.32, 1.92, 2.32), gap=.25, centre=(0, .31, .37), fingers=(70, 58), lean=(7, 4), nod=4, dip=.010, look=-16, tilt=9, sway=2, hit=.8, wing=.22)),
    # to attention: up in his left hand in one clean line, his right hand to his helmet
    'kaiser': dict(name='Kaiser', feet=(.105, .0, 14), cup=.150, fist='Kaiser_Idle', grip='stem', hand='.l', fingers=V(-.25, .15, 1), beat=.66, end=2.4, sit=.012,
        keys=[(0, dict(hip=-.012, spine=(3, 0, 0), chest=(3, 0, 0), head=(14, 0, 0), cup=(.03, .47, .27), tip=(-3, 0), on=1, off=((-.22, .42, .12), (0, -1, .2), (0, .2, 1)), elbow=(.8, -.6, -.2))),
              (.32, dict(hip=-.045, spine=(8, 5, 0), chest=(7, 6, 0), head=(10, 3, 0), cup=(.05, .40, .29), tip=(-6, 0), on=1, off=((-.22, .42, .12), (0, -1, .2), (0, .2, 1)), elbow=(.8, -.6, -.2))),
              (.50, dict(hip=.0, spine=(-4, -3, -2), chest=(-5, -5, -3), head=(-6, 5, 0), cup=(.36, .78, .16), tip=(-10, -5), on=0, off=((-.27, .42, .08), (0, -1, .2), (.1, .2, 1)), elbow=(1, -.4, 0))),
              (.66, dict(hip=.006, spine=(-6, -5, -3), chest=(-7, -8, -5), head=(-9, 8, 2), cup=(.42, .96, .05), tip=(5, 4), on=0, off=((-.26, .40, .04), (.05, -1, .1), (.1, .1, 1)), elbow=(1, -.4, 0))),
              (.86, dict(hip=-.004, spine=(-4, -3, -2), chest=(-4, -5, -3), head=(-5, 4, 1), cup=(.42, .94, .06), tip=(-2, -1), on=0, off=((-.27, .48, .14), (.2, -.2, 1), (.2, 1, 0)), elbow=(1, -.4, 0))),
              (1.10, dict(hip=0, spine=(-4, -2, -2), chest=(-5, -3, -3), head=(-3, 1, 0), cup=(.42, .94, .06), tip=(0, 0), on=0, off=((-.250, .900, .165), (.75, .55, -.15), (.1, .1, 1)), elbow=(1, -.4, 0))),
              (1.24, dict(hip=0, spine=(-4, -2, -2), chest=(-5, -3, -3), head=(-3, 0, 0), cup=(.42, .94, .06), tip=(0, 0), on=0, off=((-.222, .872, .155), (.75, .55, -.15), (.1, .1, 1)), elbow=(1, -.4, 0))),
              (2.0, dict(hip=0, spine=(-4, -2, -2), chest=(-5, -3, -3), head=(-3, 0, 0), cup=(.42, .94, .06), tip=(0, 0), on=0, off=((-.226, .876, .155), (.75, .55, -.15), (.1, .1, 1)), elbow=(1, -.4, 0)))],
        hold=dict(length=3.4, pump=1, up=.010, sway=1.2, look=3, breath=1.5, turn=12), offopen=True,
        clap=dict(length=2.24, at=(.20, .76, 1.32, 1.88), gap=.27, centre=(0, .56, .26), fingers=(68, 62), lean=(-2, -2), nod=2.5, dip=.005, look=-8, tilt=0, sway=0, hit=1.1)),
    # carried up on one flat palm like a tea tray, unhurried; it rocks, he stills it; the other hand up before his chest, and a small bow
    'kroakus': dict(name='Kroakus', feet=(.175, .0, 24), cup=.140, fist=None, grip='palm', hand='.r', fingers=V(-.80, 0, .55), beat=.84, end=2.7, sit=.045, offopen=True,
        keys=[(0, dict(hip=-.020, spine=(6, 0, 0), chest=(5, 0, 0), head=(16, 0, 0), cup=(-.02, .44, .27), tip=(-3, 0), on=1, off=((.10, .54, .20), (-.2, .9, .4), (0, .3, -1)), elbow=(-.8, -.6, -.2))),
              (.40, dict(hip=-.085, spine=(12, 7, 0), chest=(9, 9, 0), head=(12, -4, 0), cup=(-.05, .36, .28), tip=(-5, 0), on=1, off=((.10, .54, .20), (-.2, .9, .4), (0, .3, -1)), elbow=(-.8, -.6, -.2))),
              (.64, dict(hip=-.020, spine=(-2, -4, 4), chest=(-3, -6, 5), head=(-6, -10, 0), cup=(-.29, .70, .17), tip=(-12, 6), on=0, off=((.22, .56, .20), (.2, .5, .8), (-.4, .6, -.5)), elbow=(-1, -.5, 0))),
              (.84, dict(hip=.004, spine=(-6, -6, 6), chest=(-6, -9, 7), head=(-12, -16, -4), cup=(-.33, .93, .07), tip=(6, -8), on=0, off=((.28, .52, .16), (.6, .1, .8), (-.2, .9, 0)), elbow=(-1, -.4, 0))),
              (1.08, dict(hip=-.012, spine=(-3, -3, 4), chest=(-3, -5, 5), head=(-9, -14, -2), cup=(-.33, .90, .08), tip=(-4, 5), on=0, off=((.20, .55, .19), (.2, .7, .6), (-.2, .5, -.7)), elbow=(-1, -.4, 0))),
              (1.30, dict(hip=-.008, spine=(-3, 0, 3), chest=(-3, -1, 4), head=(-5, -5, 0), cup=(-.33, .915, .08), tip=(2, -2), on=0, off=((.035, .555, .175), (-.10, 1, .18), (0, .18, -1)), elbow=(-1, -.4, 0))),
              (1.62, dict(hip=-.024, spine=(5, 0, 2), chest=(5, 0, 2), head=(17, 0, 0), cup=(-.33, .895, .09), tip=(0, 0), on=0, off=((.030, .550, .185), (-.10, 1, .18), (0, .18, -1)), elbow=(-1, -.4, 0))),
              (2.2, dict(hip=-.010, spine=(-2, 0, 3), chest=(-3, 0, 4), head=(-5, -2, 0), cup=(-.33, .910, .08), tip=(0, 0), on=0, off=((.035, .555, .175), (-.10, 1, .18), (0, .18, -1)), elbow=(-1, -.4, 0)))],
        hold=dict(length=3.8, pump=1, up=.012, sway=2, look=7, breath=2.4, turn=10),
        clap=dict(length=2.70, at=(.30, .74, 1.18), gap=.17, centre=(0, .585, .24), fingers=(78, 72), lean=(3, 2), nod=7, dip=.012, look=0, tilt=0, sway=1.0, hit=.7)),
    # hugged and gloated over, then thrust up in one claw, the other thrown wide, and shaken at everyone
    'grudge': dict(name='Grudge', feet=(.175, .0, 18), cup=.150, fist=None, grip='stem', hand='.r', fingers=V(.45, .15, .9), beat=1.02, end=2.9, wide=.115, sit=.014, offopen=True,
        keys=[(0, dict(hip=-.06, spine=(18, 0, 0), chest=(16, 0, 0), head=(16, 0, 8), cup=(0, .34, .27), tip=(-6, 0), on=1, off=((.30, .5, .3), (.2, .6, .8), (-.8, .5, 0)), elbow=(-1, -.5, -.3))),
              (.34, dict(hip=-.055, spine=(17, 8, 0), chest=(14, 8, 0), head=(14, 10, -12), cup=(.04, .37, .25), tip=(-6, -10), on=1, off=((.30, .5, .3), (.2, .6, .8), (-.8, .5, 0)), elbow=(-1, -.5, -.3))),
              (.66, dict(hip=-.13, spine=(24, 0, 0), chest=(20, 0, 0), head=(12, 0, 0), cup=(0, .22, .28), tip=(-10, 0), on=1, off=((.30, .5, .3), (.2, .6, .8), (-.8, .5, 0)), elbow=(-1, -.4, -.4))),
              (.86, dict(hip=-.01, spine=(2, 4, 3), chest=(0, 5, 4), head=(-12, -4, 0), cup=(-.34, .72, .22), tip=(-16, 8), on=0, off=((.36, .62, .26), (.5, .5, .7), (-.6, .8, 0)), elbow=(-1, -.3, 0))),
              (1.02, dict(hip=.0, spine=(-7, 7, 5), chest=(-10, 9, 8), head=(-18, -8, -4), cup=(-.47, .97, .04), tip=(8, -8), on=0, off=((.42, .84, .10), (.45, .85, .15), (-.75, .45, 0)), elbow=(-1, -.3, 0))),
              (1.20, dict(hip=-.05, spine=(3, 3, -2), chest=(2, 4, -2), head=(-10, -4, 6), cup=(-.46, .84, .10), tip=(-8, 9), on=0, off=((.41, .76, .16), (.6, .7, .3), (-.75, .55, 0)), elbow=(-1, -.4, 0))),
              (1.36, dict(hip=-.02, spine=(-3, 6, 6), chest=(-5, 8, 8), head=(-15, -8, -6), cup=(-.47, .94, .05), tip=(5, -8), on=0, off=((.42, .84, .12), (.4, .85, .2), (-.8, .4, 0)), elbow=(-1, -.3, 0))),
              (1.52, dict(hip=-.045, spine=(2, 4, 0), chest=(0, 5, 0), head=(-11, -5, 4), cup=(-.46, .87, .09), tip=(-5, 6), on=0, off=((.42, .78, .15), (.55, .75, .3), (-.75, .5, 0)), elbow=(-1, -.4, 0))),
              (1.72, dict(hip=-.028, spine=(-1, 5, 5), chest=(-3, 7, 7), head=(-13, -7, -4), cup=(-.47, .92, .06), tip=(2, -4), on=0, off=((.42, .82, .13), (.45, .8, .25), (-.8, .45, 0)), elbow=(-1, -.3, 0))),
              (2.3, dict(hip=-.035, spine=(0, 5, 4), chest=(-2, 7, 6), head=(-11, -6, -3), cup=(-.47, .91, .07), tip=(0, 0), on=0, off=((.42, .80, .14), (.5, .78, .25), (-.78, .5, 0)), elbow=(-1, -.3, 0)))],
        hold=dict(length=2.8, pump=3, up=.030, sway=8, look=16, breath=2.4, turn=16),
        clap=dict(length=3.3, at=(.30, .72, 1.62, 2.04, 2.46), gap=.32, centre=(0, .38, .27), fingers=(64, 50), lean=(16, 12), nod=6, dip=.018, look=-18, tilt=-10, sway=5, hit=.9)),
    # dug up like the best nugget of his life: a deep heave, hoisted on one great claw, the other fist pumped at the crowd, a belly laugh
    'briggs': dict(name='Briggs', feet=(.215, .0, 22), cup=.135, fist=None, grip='palm', hand='.r', fingers=V(-.80, 0, .55), beat=.80, end=2.6, sit=.030, offopen=False,
        keys=[(0, dict(hip=-.045, spine=(14, 0, 0), chest=(10, 0, 0), head=(12, 0, 0), cup=(-.02, .33, .33), tip=(-4, 0), on=1, off=((.40, .46, .16), (.1, -.6, .7), (0, .7, .7)), elbow=(-.9, -.5, -.2))),
              (.40, dict(hip=-.120, spine=(24, 5, 0), chest=(15, 6, 0), head=(8, -4, 0), cup=(-.05, .22, .35), tip=(-9, 0), on=1, off=((.40, .46, .16), (.1, -.6, .7), (0, .7, .7)), elbow=(-.9, -.5, -.2))),
              (.62, dict(hip=-.010, spine=(-6, -4, 5), chest=(-7, -6, 7), head=(-10, -8, 0), cup=(-.38, .78, .20), tip=(-15, 8), on=0, off=((.44, .62, .20), (.3, .5, .8), (-.5, .8, 0)), elbow=(-1, -.4, 0))),
              (.80, dict(hip=.004, spine=(-11, -6, 8), chest=(-11, -9, 10), head=(-16, -12, -4), cup=(-.42, .98, .07), tip=(8, -9), on=0, off=((.47, .84, .12), (.35, .9, .2), (-.8, .4, 0)), elbow=(-1, -.3, 0))),
              (1.02, dict(hip=-.045, spine=(-2, -3, 5), chest=(-3, -5, 7), head=(-6, -10, 0), cup=(-.42, .88, .10), tip=(-7, 7), on=0, off=((.44, .56, .20), (.4, .6, .6), (-.6, .7, 0)), elbow=(-1, -.4, 0))),
              (1.24, dict(hip=-.010, spine=(-9, -5, 7), chest=(-9, -8, 9), head=(-14, -11, -4), cup=(-.42, .96, .07), tip=(4, -5), on=0, off=((.47, .82, .12), (.35, .9, .2), (-.8, .4, 0)), elbow=(-1, -.3, 0))),
              (1.48, dict(hip=-.036, spine=(-3, -3, 5), chest=(-4, -5, 7), head=(-8, -8, 0), cup=(-.42, .90, .09), tip=(-3, 3), on=0, off=((.44, .58, .20), (.4, .6, .6), (-.6, .7, 0)), elbow=(-1, -.4, 0))),
              (2.1, dict(hip=-.022, spine=(-6, -3, 6), chest=(-6, -5, 8), head=(-10, -6, -3), cup=(-.42, .93, .08), tip=(0, 0), on=0, off=((.36, .40, .12), (-.8, -.3, .5), (-.2, .4, .9)), elbow=(-1, -.35, 0)))],
        hold=dict(length=2.9, pump=2, up=.030, sway=5, look=10, breath=2.6, turn=12),
        clap=dict(length=2.70, at=(.22, .67, 1.12, 1.57, 2.02, 2.47), gap=.36, centre=(0, .47, .27), fingers=(70, 60), lean=(4, 2), nod=6, dip=.030, look=-6, tilt=6, sway=6, hit=1.0)),
    # hauled up one-handed from beside him, like one more thing they want him to carry: one curt thrust at them, dropped to his shoulder, his face turned away from it; the
    # other fist hangs. His clap is slow, and the last one is late
    'cairn': dict(name='Cairn', feet=(.200, .0, 20), cup=.150, fist=None, grip='stem', hand='.r', fingers=V(-.55, .10, .85), beat=1.06, end=3.0, sit=.012,
        keys=[(0, dict(hip=-.020, spine=(12, -8, 6), chest=(9, -8, 7), head=(18, -24, 0), cup=(-.47, .16, .24), tip=(4, 6), on=0, off=((.42, .33, .20), (0, -1, .25), (-.1, .2, 1)), elbow=(-1, -.4, -.3))),
              (.52, dict(hip=-.056, spine=(16, -10, 9), chest=(12, -10, 9), head=(20, -28, 0), cup=(-.47, .09, .25), tip=(8, 8), on=0, off=((.42, .33, .20), (0, -1, .25), (-.1, .2, 1)), elbow=(-1, -.4, -.3))),
              (.80, dict(hip=-.030, spine=(6, 6, 5), chest=(4, 9, 7), head=(8, -10, 0), cup=(-.50, .50, .30), tip=(-16, 9), on=0, off=((.45, .35, .16), (.1, -1, .2), (-.1, .2, 1)), elbow=(-1, -.5, -.2))),
              (1.06, dict(hip=.0, spine=(-4, 9, 8), chest=(-4, 13, 10), head=(4, -6, -3), cup=(-.50, .835, .17), tip=(7, -7), on=0, off=((.47, .37, .13), (.2, -1, .15), (-.1, .2, 1)), elbow=(-1, -.3, 0))),
              (1.38, dict(hip=-.004, spine=(-3, 8, 8), chest=(-3, 12, 10), head=(5, -4, -3), cup=(-.50, .82, .17), tip=(1, -2), on=0, off=((.47, .36, .13), (.2, -1, .15), (-.1, .2, 1)), elbow=(-1, -.3, 0))),
              (1.66, dict(hip=-.034, spine=(6, 4, 4), chest=(5, 6, 5), head=(12, -2, 0), cup=(-.53, .60, .20), tip=(-6, 5), on=0, off=((.45, .33, .17), (.1, -1, .2), (-.1, .2, 1)), elbow=(-1, -.6, -.1))),
              (2.00, dict(hip=-.016, spine=(3, 5, 5), chest=(3, 7, 6), head=(8, -20, -5), cup=(-.53, .645, .19), tip=(2, -1), on=0, off=((.45, .34, .16), (.1, -1, .2), (-.1, .2, 1)), elbow=(-1, -.5, -.1))),
              (2.6, dict(hip=-.018, spine=(3, 5, 5), chest=(3, 7, 6), head=(9, 20, 5), cup=(-.53, .640, .19), tip=(0, 0), on=0, off=((.45, .34, .16), (.1, -1, .2), (-.1, .2, 1)), elbow=(-1, -.5, -.1)))],
        hold=dict(length=4.4, pump=1, up=.014, sway=2.5, look=8, breath=3.0, turn=7),
        clap=dict(length=4.2, at=(.50, 1.50, 2.50, 3.86), gap=.30, centre=(0, .37, .39), fingers=(58, 46), lean=(7, 4), nod=4, dip=.012, look=14, tilt=5, sway=1.5, hit=.7)),
    # swung up beside his head at the end of his wing, chest out; the other wing snaps him a salute for it, holds it, and goes to his hip. He claps
    # with his chin up, as if he were the one who had taught them
    'maverick': dict(name='Maverick', feet=(.146, .0, 16), cup=.120, fist=None, grip='stem', hand='.r', fingers=V(-.45, .35, .80), beat=.94, end=3.0,
        keys=[(0, dict(hip=-.016, spine=(8, 0, 0), chest=(6, 0, 0), head=(12, -4, 0), cup=(-.05, .29, .26), tip=(-5, 0), on=1, off=((.31, .38, .10), (.2, -1, .2), (0, .2, 1)), elbow=(-.9, -.4, -.3))),
              (.44, dict(hip=-.050, spine=(15, 5, 0), chest=(9, 6, 0), head=(16, -6, 0), cup=(-.08, .21, .27), tip=(-9, 2), on=1, off=((.31, .38, .10), (.2, -1, .2), (0, .2, 1)), elbow=(-.9, -.4, -.3))),
              (.72, dict(hip=.004, spine=(-4, -3, 3), chest=(-6, -4, 5), head=(-6, -12, 0), cup=(-.34, .56, .18), tip=(-14, 7), on=0, off=((.35, .46, .05), (.6, -.7, .2), (0, .3, 1)), elbow=(-1, -.3, -.1))),
              (.94, dict(hip=.012, spine=(-8, -4, 5), chest=(-9, -6, 7), head=(-13, -14, -3), cup=(-.35, .72, .08), tip=(6, -8), on=0, off=((.355, .53, .05), (.8, -.3, .2), (0, .4, 1)), elbow=(-1, -.2, 0))),
              (1.22, dict(hip=-.006, spine=(-5, -2, 4), chest=(-7, -3, 5), head=(-8, 6, -4), cup=(-.35, .69, .09), tip=(-3, 3), on=0, off=((.215, .715, .13), (-.75, .60, .10), (-.2, -.2, 1)), elbow=(-1, -.2, 0))),
              (1.74, dict(hip=-.004, spine=(-6, -2, 4), chest=(-8, -3, 6), head=(-9, 5, -4), cup=(-.35, .70, .09), tip=(0, 0), on=0, off=((.212, .720, .13), (-.75, .60, .10), (-.2, -.2, 1)), elbow=(-1, -.2, 0))),
              (1.90, dict(hip=-.008, spine=(-5, 0, 4), chest=(-7, 0, 6), head=(-7, -6, -3), cup=(-.35, .70, .09), tip=(1, -1), on=0, off=((.29, .60, .17), (.4, .4, .8), (0, .5, 1)), elbow=(-1, -.2, 0))),
              (2.35, dict(hip=-.008, spine=(-5, -2, 4), chest=(-7, -2, 6), head=(-9, -8, -3), cup=(-.35, .70, .09), tip=(0, 0), on=0, off=((.262, .335, .04), (-.7, -.6, .3), (-.2, .2, 1)), elbow=(-1, -.2, 0)))],
        hold=dict(length=3.2, pump=2, up=.024, sway=4, look=12, breath=2.6, turn=14),
        clap=dict(length=3.0, at=(.30, .90, 1.50, 2.10, 2.70), gap=.30, centre=(0, .45, .175), fingers=(44, 36), lean=(-2, -3), nod=5, dip=.014, look=-10, tilt=-6, sway=3, hit=.9)),
}


def curve(ts, vs, t):  # smooth through every key, no swinging past one unless it is keyed (Fritsch-Carlson)
    ts, vs = np.array(ts, float), np.array(vs, float); t = np.clip(t, ts[0], ts[-1]); h = np.diff(ts)[:, None]; d = np.diff(vs, axis=0) / h; m = np.zeros_like(vs)
    a, b = d[:-1], d[1:]; ha, hb = h[:-1], h[1:]; same = a * b > 0
    with np.errstate(all='ignore'): m[1:-1] = np.where(same, 3 * (ha + hb) / ((2 * hb + ha) / a + (hb + 2 * ha) / b), 0)
    i = np.clip(np.searchsorted(ts, t, 'right') - 1, 0, len(ts) - 2); H = h[i]; s = ((t - ts[i])[:, None]) / H
    return (2*s**3-3*s**2+1)*vs[i] + (s**3-2*s**2+s)*H*m[i] + (-2*s**3+3*s**2)*vs[i+1] + (s**3-s**2)*H*m[i+1]


class Body:
    def __init__(s, path, who):
        s.sp = SPEC[who]; s.who = who; s.G = Glb(path); s.g = s.G.g; s.r = Rig(s.g); s.I = s.r.id; s.B = bytearray(s.G.b); r, I = s.r, s.I
        s.P0, s.Q0, _ = ({k: v[0] for k, v in x.items()} for x in r.world(*[[x[k][None] for x in r.rest] for k in range(3)]))
        idle = json.load(open(os.path.join(os.path.dirname(path), '..', 'data', 'models.json'), encoding='utf-8'))['rigs'][who]['states']['idle']
        s.idle = s.pose(idle); shut = s.pose(s.sp['fist']) if s.sp['fist'] else None
        skin = s.skins(); s.hand = {}; s.reach = {e: np.linalg.norm(s.P0[I['lowerarm'+e]] - s.P0[I['upperarm'+e]]) + np.linalg.norm(s.P0[I['hand'+e]] - s.P0[I['lowerarm'+e]]) for e in ('.l', '.r')}
        for e, o in (('.l', 1.), ('.r', -1.)):
            h = I['hand' + e]; at = s.P0[h]; mid = next((I[k] for k in ('middle1' + e, 'MiddleCurl' + e.upper(), 'two1' + e) if k in I), None)
            F = norm(s.P0[mid] - at) if mid is not None else V(0, -1, .08); U = V(0, 0, 1.); U = norm(U - (U @ F) * F)
            if mid is not None:
                a = next(I[k] for k in ('index1' + e, 'IndexCurl' + e.upper(), 'one1' + e) if k in I); b = next(I[k] for k in ('pinky1' + e, 'ring1' + e, 'OuterCurl' + e.upper(), 'three1' + e) if k in I); U = s.P0[a] - s.P0[b]; U = norm(U - (U @ F) * F)
            palm = np.cross(F, U) * o; q = np.concatenate([v for i, v in skin.items() if s.under(i, h)]) - at; own = skin[h] - at
            size = np.linalg.norm(s.P0[mid] - at) if mid is not None else .10; near = q[(np.abs(q @ F - size * .75) < size * .45) & (np.abs(q @ U) < size * .5)]
            fingers = [i for i in r.par if s.under(i, h) and i != h and any(k in r.N[i]['name'].lower() for k in ('index', 'middle', 'ring', 'pinky', 'thumb', 'outer') + (('one', 'two', 'three') if s.who == 'maverick' else ()))]
            s.hand[e] = dict(F=F, U=U, base=qm(qc(frame(F, U)), s.Q0[h]), size=size, thick=np.percentile(near @ palm, 85), fingers=fingers,
                             shut={i: shut[1][i] for i in fingers} if shut else {}, palm=palm)
            if not shut:  # no clip with a fist: the fingers curled here, toward the palm
                for i in fingers: s.hand[e]['shut'][i] = qm(qm(qc(s.Q0[r.par[i]]), qexp(norm(np.cross(F, palm)) * rad(18 if 'thumb' in r.N[i]['name'] else 52))), s.Q0[i])

    def under(s, i, h):
        while i is not None:
            if i == h: return True
            i = s.r.par.get(i)
        return False

    def skins(s):
        sk = s.g['skins'][0]['joints']; out = {}
        for m in s.g['meshes']:
            for p in m['primitives']:
                a = p['attributes']
                if 'JOINTS_0' not in a: continue
                v = s.G.acc(a['POSITION']).astype(float); J = s.G.acc(a['JOINTS_0']).astype(int); W = s.G.acc(a['WEIGHTS_0']); b = np.array(sk)[np.take_along_axis(J, W.argmax(1)[:, None], 1)[:, 0]]
                for i in np.unique(b): out.setdefault(int(i), []).append(v[b == i])
        return {i: np.concatenate(v) for i, v in out.items()}

    def pose(s, name):  # a clip's first frame
        T, R, K = ([x[k].copy() for x in s.r.rest] for k in range(3)); a = next(x for x in s.g['animations'] if x['name'] == name)
        for c in a['channels']:
            w = {'translation': T, 'rotation': R, 'scale': K}.get(c['target']['path'])
            if w is not None: w[c['target']['node']] = s.G.acc(a['samplers'][c['sampler']]['output'])[0].astype(float)
        return T, R, K

    def grab(s, e, F, U):  # the hand's turn in the world, its fingers along F, the index finger's side to U; and its palm's way
        F = norm(F); U = norm(U - (U @ F) * F); return qm(frame(F, U), s.hand[e]['base']), np.cross(F, U) * (1. if e == '.l' else -1.)

    def bend(s, i, j, A, goal, hinge, L, ref):
        D = goal - A; n = np.linalg.norm(D); m = np.clip(n, abs(L[0] - L[1]) * 1.02, sum(L) * .995); x = D / n; t = A + x * m
        c = np.clip((L[0]**2 + m*m - L[1]**2) / (2 * L[0] * m), -1, 1); h = norm(hinge - (hinge @ x) * x); k = A + (x * c + np.cross(x, h) * np.sqrt(1 - c*c)) * L[0]
        return qm(frame(k - A, h), qm(qc(frame(ref[0], ref[2])), s.Q0[i])), qm(frame(t - k, h), qm(qc(frame(ref[1], ref[2])), s.Q0[j])), n - m

    def limb(s, u, l, e, side, goal, turn, hinge, Q, P, R, f, ref2, parts=()):
        """Shoulder or hip, elbow or knee, and the end put at `goal` with the turn `turn`."""
        I, r, P0 = s.I, s.r, s.P0; u, l, e = I[u + side], I[l + side], I[e + side]; a, b = P0[l] - P0[u], P0[e] - P0[l]; L = np.linalg.norm(a), np.linalg.norm(b)
        qu, ql, miss = s.bend(u, l, P[u][f], goal, hinge, L, (a, b, ref2)); par = Q[r.par[u]][f]
        if parts:  # half of the wrist's turn is the forearm's
            rel = qm(turn, qc(qm(ql, qm(qc(s.Q0[l]), s.Q0[e])))); fore = norm(goal - (P[u][f] + qr(qm(qu, qc(s.Q0[u]))[None], a[None])[0])); tw = 2 * np.arctan2(rel[:3] @ fore, rel[3]); tw = (tw + np.pi) % (2 * np.pi) - np.pi; ql = qm(qexp(fore * tw * .55), ql)
        R[u][f] = norm(qm(qc(par), qu)); R[l][f] = norm(qm(qc(qu), ql)); q = ql
        w = r.par[e]
        if w != l: R[w][f] = r.rest[w][1]; q = qm(ql, r.rest[w][1])
        R[e][f] = norm(qm(qc(q), turn)); return miss

    def make(s, name, n, ch):
        """ch: every channel over n frames. The body is stood on its feet, turned, and its hands put where they belong."""
        I, r, sp = s.I, s.r, s.sp; T, R, K = ([np.repeat(np.asarray(x)[None], n, 0) for x in part] for part in s.idle)
        for b in ('hips', 'spine', 'chest', 'neck', 'head', 'shoulder.l', 'shoulder.r'):
            if b in I: R[I[b]] = np.repeat(r.rest[I[b]][1][None], n, 0)
        for e in ('.l', '.r'):
            H = s.hand[e]; w = ch['shut' + e]
            for i in H['fingers']:
                a = r.rest[i][1]; b = H['shut'].get(i, a); b = b if a @ b > 0 else -b; R[i] = norm(a[None] * (1 - w[:, None]) + b[None] * w[:, None])
        hips = I['hips']; T[hips] = np.repeat(r.rest[hips][0][None], n, 0); lift = np.stack([0 * ch['hip'], ch['hip'] + ch['hop'] - sp.get('sit', 0), 0 * ch['hip']], 1)
        def turn(i, deg, share=1.):
            Q = r.world(T, R, K)[1]; v = rad(deg) * share; R[i] = norm(qm(qm(qc(Q[r.par[i]]), qm(qexp(np.stack([0*v[:, 0], v[:, 1], 0*v[:, 0]], 1)), qm(qexp(np.stack([v[:, 0], 0*v[:, 0], 0*v[:, 0]], 1)), qexp(np.stack([0*v[:, 0], 0*v[:, 0], v[:, 2]], 1))))), Q[i]))
        Q = r.world(T, R, K)[1]; T[hips] = T[hips] + qr(qc(Q[r.par[hips]]), lift) / r.world(T, R, K)[2][r.par[hips]]
        turn(hips, ch['chest'] * V(.0, .25, .3)); turn(I['spine'], ch['spine']); turn(I['chest'], ch['chest'])
        # the head faces where it is told whatever the back does: what the back leans is taken off again, most of it
        back = ch['spine'] + ch['chest']; look = ch['head'] - back * V(.8, .7, .9)
        if 'neck' in I: turn(I['neck'], look, .4); turn(I['head'], look, .6)
        else: turn(I['head'], look)
        if sp.get('wings'):
            for e, o in (('.l', 1.), ('.r', -1.)):
                w = ch['wing'][:, None]; turn(I['wing' + e], np.concatenate([0 * w, -o * w * 16 + o * 8, o * w * 34], 1)); turn(I['wingtip' + e], np.concatenate([0 * w, -o * w * 6, o * (w - .3) * 26], 1))
                lag = np.roll(ch['head'][:, :1], 3, 0) if n > 9 else ch['head'][:, :1]; turn(I['ear' + e], np.concatenate([(ch['head'][:, :1] - lag) * 1.6, 0 * w, o * w * 3], 1))
        P, Q, S = r.world(T, R, K); miss = []; x, z, out = sp['feet']
        for e, o in (('.l', 1.), ('.r', -1.)):
            foot = I['foot' + e]; goal = V(o * x, s.P0[foot][1], s.P0[foot][2] + z * 0); toe = qm(qexp(V(0, rad(out) * o, 0)), s.Q0[foot]); Rl = R
            for f in range(n): miss.append(('foot', s.limb('upperleg', 'lowerleg', 'foot', e, goal + V(0, ch['hop'][f], 0), toe, V(1., 0, -o * np.tan(rad(out + 6))), Q, P, Rl, f, V(1., 0, 0))))
            t = I.get('toes' + e)
            if t is not None: R[t] = np.repeat(r.rest[t][1][None], n, 0)
            for f in range(n):
                at, q, pole = ch['hand' + e](f, P); u = P[I['upperarm' + e]][f]; reach = norm(at - u); hinge = np.cross(norm(pole), reach); a, b = s.P0[I['lowerarm'+e]] - s.P0[I['upperarm'+e]], s.P0[I['hand'+e]] - s.P0[I['lowerarm'+e]]
                miss.append(('hand', s.limb('upperarm', 'lowerarm', 'hand', e, at, q, hinge, Q, P, R, f, norm(np.cross(b, a)), (1,))))
        for e in ('.L', '.R'):  # Koko's magazines ride with their guns
            c, w = I.get('Clip' + e), I.get('gun' + e.lower())
            if c is None or w is None: continue
            p0, q0, _ = r.world(*[[np.asarray(x)[None] for x in part] for part in s.idle]); P, Q, S = r.world(T, R, K); rel = qr(qc(q0[w]), p0[c] - p0[w]); rot = qm(qc(q0[w]), q0[c]); pa = r.par[c]
            T[c] = qr(qc(Q[pa]), P[w] + qr(Q[w], np.repeat(rel, n, 0)) - P[pa]) / S[pa]; R[c] = norm(qm(qc(Q[pa]), qm(Q[w], np.repeat(rot, n, 0))))
        s.write(name, T, R, K, n); P, Q, _ = r.world(T, R, K); s.last = (P, Q)
        print(f"  {name}: {n / FPS:.2f} s; short of the mark by at most: " + ', '.join(f"{k} {max(m for a, m in miss if a == k) * 100:.1f} cm" for k in ('foot', 'hand')))
        return P, Q

    def write(s, name, T, R, K, n):
        g, B, r = s.g, s.B, s.r; g['animations'] = [a for a in g['animations'] if a['name'] != name]; a = {'name': name, 'samplers': [], 'channels': []}; t = (np.arange(n) / FPS).astype('<f4')
        g['accessors'].append({'bufferView': _pack(B, g, t.tobytes()), 'componentType': 5126, 'count': n, 'type': 'SCALAR', 'min': [0.0], 'max': [float(t[-1])]}); clock = len(g['accessors']) - 1
        # every joint any other clip moves is keyed here too, so nothing is left where the last clip had it
        moved = {(c['target']['node'], c['target']['path']) for x in g['animations'] for c in x['channels']}
        for i in range(len(r.N)):
            for k, (path, W) in enumerate((('translation', T), ('rotation', R), ('scale', K))):
                if (i, path) not in moved and np.allclose(W[i], r.rest[i][k], atol=1e-6): continue
                o = W[i].copy()
                if path == 'rotation':
                    for j in range(1, n):
                        if o[j] @ o[j-1] < 0: o[j] = -o[j]
                if np.ptp(o, 0).max() < 1e-6: o = o[:1]
                c = clock
                if len(o) == 1:
                    if not hasattr(s, 'one') or s.one[0] is not a: g['accessors'].append({'bufferView': _pack(B, g, t[:1].tobytes()), 'componentType': 5126, 'count': 1, 'type': 'SCALAR', 'min': [0.0], 'max': [0.0]}); s.one = (a, len(g['accessors']) - 1)
                    c = s.one[1]
                g['accessors'].append({'bufferView': _pack(B, g, o.astype('<f4').tobytes()), 'componentType': 5126, 'count': len(o), 'type': 'VEC4' if path == 'rotation' else 'VEC3'})
                a['samplers'].append({'input': c, 'output': len(g['accessors']) - 1, 'interpolation': 'LINEAR'}); a['channels'].append({'sampler': len(a['samplers']) - 1, 'target': {'node': i, 'path': path}})
        g['animations'].append(a)

    # --- the trophy --------------------------------------------------------------------------------------------------------
    def on_cup(s, e, cup, tip, grip, fingers):  # where a hand is and how it is turned, holding the trophy
        k, o = s.sp['cup'], 1. if e == '.l' else -1.; H = s.hand[e]
        if grip == 'palm': F = fingers; F = norm(F - V(0, 1, 0) * F[1]); U = np.cross(F, V(0, 1, 0)) * o; spot = V(0, 0, 0); palm = V(0, 1, 0)  # flat under it
        elif grip == 'stem': F = norm(fingers); U = V(0, 1, 0); spot = V(0, .95 * k, 0); palm = None
        else: F = norm(V(-o * .10, 1, .12)); U = V(0, 0, -1.); spot = V(o * s.sp.get('wide', .8 * k), .22 * k, 0); palm = V(-o, 0, 0)  # up the sides of the foot
        q, p = s.grab(e, F, U); at = spot - norm(F) * H['size'] * (.80 if grip != 'sides' else .55) - p * (H['thick'] + (.20 * k if grip == 'stem' else 0))
        return cup + qr(tip[None], at[None])[0], qm(tip, q)

    def trophy(s, name, t, ch, loop=False):
        sp = s.sp; n = len(t); carry = sp['hand']; free = '.l' if carry == '.r' else '.r'; grip = sp['grip']; o = 1. if free == '.l' else -1.; tip = qm(qexp(np.stack([rad(ch['tip'][:, 0]), 0 * t, 0 * t], 1)), qexp(np.stack([0 * t, 0 * t, rad(ch['tip'][:, 1])], 1)))
        shut = 1. if grip == 'stem' else .30 if grip == 'palm' else 0.; ch['shut' + carry] = np.full(n, shut); ch['shut' + free] = np.zeros(n) if sp.get('offopen') or grip == 'sides' else np.clip(1 - ch['on'], 0, 1) * (1 if sp.get('offclosed') or s.who == 'duddud' else 0)
        cup = ch['cup'] + np.stack([0 * t, ch['hop'], 0 * t], 1)
        kept = {}
        def held(f, P):  # the trophy brought in until the arms on it reach, their elbows still a little bent
            if f in kept: return kept[f]
            c = cup[f].copy()
            for _ in range(12):
                for e, w, g in ((carry, 1., grip), (free, ch['on'][f], 'sides')):
                    at, _q = s.on_cup(e, c, tip[f], g, sp['fingers']); u = P[s.I['upperarm' + e]][f]; d = at - u; m = np.linalg.norm(d); most = s.reach[e] * .97
                    if m > most: c = c - d / m * (m - most) * w
            kept[f] = c; return c
        def main(f, P): at, q = s.on_cup(carry, held(f, P), tip[f], grip, sp['fingers']); return at, q, ch['elbow'][f]
        def other(f, P):
            w = ch['on'][f]; at, q = s.on_cup(free, held(f, P), tip[f], 'sides', None); mirror = ch['elbow'][f] * V(-1, 1, 1)
            if w >= 1: return at, q, mirror
            place, F, U = ch['off'][f, :3], ch['off'][f, 3:6], ch['off'][f, 6:9]; q2, _ = s.grab(free, F, U); q2 = q2 if q2 @ q > 0 else -q2; place = place + V(0, ch['hop'][f] + ch['hip'][f] * .7, 0)
            return at * w + place * (1 - w), norm(q * w + q2 * (1 - w)), mirror * w + V(o, -.35, -.45) * (1 - w)
        ch['hand' + carry], ch['hand' + free] = main, other; P, Q = s.make(name, n, ch); h = s.I['hand' + carry]
        # where the trophy is, seen from the hand (the same all through: checked)
        rel, rot = qr(qc(Q[h]), np.array([kept[f] for f in range(n)]) - P[h]), qm(qc(Q[h]), tip); s.offset = (rel[-1], rot[-1] * np.sign(rot[-1][3] or 1)); s.drift = max(getattr(s, 'drift', 0), np.linalg.norm(rel - rel[-1], axis=1).max())

    def run(s):
        sp = s.sp; keys = [(t, dict({'hop': 0, 'wing': 0, 'off': ((0, 0, 0), (0, 1, 0), (0, 0, 1))}, **d)) for t, d in sp['keys']]; ts = [k for k, _ in keys]; n = int(round(ts[-1] * FPS)) + 1; t = np.arange(n) / FPS
        col = lambda d, c: np.concatenate([np.atleast_1d(np.array(v, float)) for v in d[c]]) if c == 'off' else np.atleast_1d(np.array(d[c], float))
        # the hips start, the chest follows, the head and the free hand after them
        lag = dict(spine=.012, chest=.030, head=.055, off=.035, wing=.050); base = {}; end = {}
        for c in ('hip', 'hop', 'spine', 'chest', 'head', 'cup', 'tip', 'on', 'off', 'elbow', 'wing'):
            vs = [col(d, c) for _, d in keys]; v = curve(ts, vs, t - lag.get(c, 0)); w = np.clip((t - (ts[-1] - .12)) / .12, 0, 1)[:, None]; v = v * (1 - w) + vs[-1] * w; base[c] = v[:, 0] if v.shape[1] == 1 and c in ('hip', 'hop', 'on', 'wing') else v; end[c] = vs[-1]
        s.trophy(sp['name'] + '_Trophy', t, base)
        h = sp['hold']; n = int(round(h['length'] * FPS)) + 1; u = np.arange(n) / (n - 1); rep = lambda c: np.repeat(end[c][None], n, 0); wave = lambda k, late=0.: np.sin(2 * np.pi * (k * u - late)) + np.sin(2 * np.pi * late); rise = lambda k: (1 - np.cos(2 * np.pi * k * u)) / 2
        ease = np.sin(np.pi * u) ** 2; o3 = lambda a, b, c: np.stack([a + 0 * u, b + 0 * u, c + 0 * u], 1); beat = rise(h['pump']); show = np.sin(2 * np.pi * u) * ease ** .5  # shown to one side, then the other
        ch = dict(hip=rep('hip')[:, 0] - beat * h['up'] * .5, hop=0 * u, spine=rep('spine') + o3(-beat * 1.5, show * h['turn'] * .35, show * h['sway'] * .4), chest=rep('chest') + o3(-rise(h['pump']) * h['breath'], show * h['turn'] * .65, show * h['sway'] * .6),
                  head=rep('head') + o3(-beat * 2, show * h['look'], -show * h['sway'] * .5), cup=rep('cup') + o3(-show * .02, beat * h['up'], show * .025 * -np.sign(end['cup'][0] or 1)), tip=rep('tip') + o3(beat * 2, wave(1) * h['sway'] * .5, 0)[:, :2], on=rep('on')[:, 0], off=rep('off'), elbow=rep('elbow'),
                  wing=rep('wing')[:, 0] - rise(h.get('flap', 1)) * (.35 if h.get('flap') else 0))
        s.trophy(sp['name'] + '_TrophyHold', u, ch)
        s.clap(sp['clap'])

    def clap(s, c):
        n = int(round(c['length'] * FPS)) + 1; t = np.arange(n) / FPS; L = c['length']; at = np.array(c['at']); cyc = np.concatenate([[at[-1] - L], at, [at[0] + L]]); gap = np.zeros(n); since = np.zeros(n); wide = np.diff(cyc); common = np.median(wide)
        for f, x in enumerate(t):
            i = np.searchsorted(cyc, x, 'right') - 1; a, d = cyc[i], wide[i]; hold = .045; v = (x - a - hold / 2) / (d - hold); since[f] = min(x - a, L)
            # they spring apart, hang open, and snap shut; a longer wait hangs lower, not wider
            if 0 < v < 1: gap[f] = c['gap'] * (np.sin(np.pi * v ** .72) ** .85) * min(1.15, (d / common) ** .3)
        jolt = lambda late, soft: np.interp((t - late) % L, t, np.exp(-since / soft) * np.minimum(1, since / .03 + .35))
        w = 2 * np.pi * t / L; o3 = lambda a, b, c_: np.stack([a + 0 * t, b + 0 * t, c_ + 0 * t], 1); j0, j1, j2 = jolt(0, .10), jolt(.025, .12), jolt(.055, .15); sw = np.sin(w); sw2 = np.sin(w - .5)
        ch = dict(hip=-.012 - c['dip'] * j0, hop=0 * t, spine=o3(c['lean'][0] + j0 * 1.5, 0, sw * c['sway']), chest=o3(c['lean'][1] + j1 * 3 * c['hit'], sw2 * c['sway'] * .8, sw * c['sway'] * .6),
                  head=o3(-2 + c['nod'] * j2, c['look'] + sw2 * 3, c['tilt'] - sw2 * c['sway'] * .7), wing=c.get('wing', 0) + .16 * j1 * (1 if s.sp.get('wings') else 0), **{'shut.l': np.zeros(n), 'shut.r': np.zeros(n)})
        C = np.array(c['centre'], float)
        def hand(e):
            o = 1. if e == '.l' else -1.; H = s.hand[e]; up = c['fingers'][0 if e == '.r' else 1]
            def go(f, P):
                open_ = gap[f] / c['gap']; a = rad(up + open_ * 6); out = open_ * .34; F = norm(V(o * out - o * .10, np.sin(a), np.cos(a))); U = V(-o * .1 * open_, np.cos(a), -np.sin(a)); q, p = s.grab(e, F, U)
                mid = C + V(0, ch['hip'][f] - .012 * open_ + (.012 if e == '.r' else -.004), -.03 * open_ + (0 if e == '.r' else .010)) + V(np.sin(w[f]) * c['sway'] * .002, 0, 0)
                return mid + V(o * gap[f] * .5, 0, 0) - F * H['size'] * .75 - p * H['thick'] * .92, q, V(o, -.55 + .25 * open_, -.35)
            return go
        ch['hand.l'], ch['hand.r'] = hand('.l'), hand('.r'); s.make(s.sp['name'] + '_Clap', n, ch)

    # --- out -----------------------------------------------------------------------------------------------------------------
    def victory(s, file):  # the fighter's entry on the results screen
        sp = s.sp; p, q = s.offset; bone = s.r.N[s.I['hand' + sp['hand']]]['name']; p = [-p[0], p[1], p[2]]; x, y, z, w = q[0], -q[1], -q[2], q[3]  # (the game mirrors x)
        M = np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]]); e = np.degrees([np.arcsin(np.clip(-M[1, 2], -1, 1)), np.arctan2(M[0, 2], M[2, 2]), np.arctan2(M[1, 0], M[1, 1])])
        up = sp['keys'][-1][0]; d = {'title': 'Champion', 'winsAt': sp['beat'], 'end': sp['end'], 'enterUntil': 0,
             'clips': [{'t': 0, 'clip': sp['name'] + '_Trophy', 'fade': 1}, {'t': up, 'clip': sp['name'] + '_TrophyHold', 'loop': True, 'fade': 6}],
             'props': [{'id': 'trophy', 'scale': sp['cup'], 'phases': [{'t': 0, 'bone': bone, 'pos': [round(float(v), 4) for v in p], 'rot': [round(float(v), 2) for v in e]}]}],
             'events': [{'t': sp['beat'], 'fx': 'confetti', 'n': 34, 'at': [-.8, .45, 0]}, {'t': sp['beat'], 'fx': 'confetti', 'n': 34, 'at': [.8, .45, 0]}, {'t': sp['beat'], 'fx': 'sparkles', 'bone': bone, 'at': [0, .25, 0]}]}
        data = json.load(open(file, encoding='utf-8')); data['fighters'][s.who] = d; 
        with open(file, 'w', encoding='utf-8', newline='\n') as f: f.write(json.dumps(data, indent=1, ensure_ascii=False) + '\n')
        # and the clap to the fighter's states (only that line of models.json changes)
        path = os.path.join(os.path.dirname(file), 'models.json'); text = open(path, encoding='utf-8', newline='').read(); name = sp['name'] + '_Clap'
        if json.loads(text)['rigs'][s.who]['states'].get('clap') != name:
            k = text.index('"states"', text.index('"' + s.who + '"', text.index('"rigs"'))); k = text.index('{', k) + 1; gap = text[k:text.index('"', k)]; text = text[:k] + gap + '"clap": "' + name + '",' + (gap or ' ') + text[k + len(gap):]
            assert json.loads(text)['rigs'][s.who]['states']['clap'] == name
            with open(path, 'w', encoding='utf-8', newline='') as f: f.write(text)


    def preview(s, dst, cup):  # the model with the trophy in its hand, to look at outside the game
        T = Glb(cup); g, B = copy.deepcopy(s.g), bytearray(s.B); t = copy.deepcopy(T.g); n = {k: len(g.get(k, [])) for k in ('bufferViews', 'accessors', 'images', 'textures', 'materials', 'meshes', 'samplers')}
        while len(B) % 4: B.append(0)
        for v in t['bufferViews']: v['byteOffset'] = v.get('byteOffset', 0) + len(B); v['buffer'] = 0
        for a in t['accessors']: a['bufferView'] += n['bufferViews']
        for i in t.get('images', []): i['bufferView'] += n['bufferViews']
        for x in t.get('textures', []):
            x['source'] = x.get('source', 0) + n['images']
            if 'sampler' in x: x['sampler'] += n['samplers']
        def walk(o):
            if isinstance(o, dict):
                for k, v in o.items():
                    if k.endswith('Texture') and isinstance(v, dict) and 'index' in v: v['index'] += n['textures']
                    walk(v)
            elif isinstance(o, list): [walk(v) for v in o]
        walk(t.get('materials', []))
        for m in t['meshes']:
            for p in m['primitives']:
                p['attributes'] = {k: v + n['accessors'] for k, v in p['attributes'].items()}
                if 'indices' in p: p['indices'] += n['accessors']
                if 'material' in p: p['material'] += n['materials']
        for k in n: g[k] = g.get(k, []) + t.get(k, [])
        p, q = s.offset; h = g['nodes'][s.I['hand' + s.sp['hand']]]; h['children'] = h.get('children', []) + [len(g['nodes'])]; g['nodes'].append({'name': 'cup', 'mesh': n['meshes'], 'translation': [float(v) for v in p], 'rotation': [float(v) for v in q], 'scale': [s.sp['cup']] * 3})
        g['animations'] = [a for a in g['animations'] if a['name'].split('_')[-1] in ('Trophy', 'TrophyHold', 'Clap')]; squeeze(g, B + T.b, dst)


def main(models, file, *who):
    look = None
    if '--preview' in who: i = who.index('--preview'); look = who[i+1]; who = who[:i] + who[i+2:]
    for w in who or SPEC:
        path = os.path.join(models, w + '.glb'); print(w); s = Body(path, w); s.run(); print(f'  the trophy moves {s.drift * 1000:.2f} mm in the hand')
        if look: s.preview(os.path.join(look, w + '.glb'), os.path.join(models, 'props', 'trophy.glb'))
        else: s.victory(file); squeeze(s.g, s.B, path)


if __name__ == '__main__': main(*sys.argv[1:])
