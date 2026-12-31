"""Morana's abdomen: a glass barrel of venom, banded in riveted steel, on a stalk that stretches; its stinger; and the pressure gauge at the small of
her back with its two hoses."""
import numpy as np

from anatomy import *
from forms import curve
from sdf import frame
from solid import Hard

TAU = 2 * np.pi
R = frame(BARREL, (1, 0, 0))                       # x across, z down along it
# its outline: metres along from the top, radius
LINE = curve(np.array([(0, .0300), (.010, .0470), (.025, .0605), (.045, .0720), (.070, .0830), (.100, .0915), (.135, .0962), (.167, .0975), (.200, .0950), (.230, .0885), (.255, .0785), (.280, .0635), (.300, .0465), (.312, .0350), (.320, .0300)]), 80)
rad = lambda s: np.interp(s, LINE[:, 0], LINE[:, 1])
BANDS = (.082, .167, .245)
BAND_H = .0130
RIBS = [np.radians(a) for a in (38, 142, 218, 322)]
LEVEL = .4560                                      # how high the venom stands as she stands (world height)
GAUGE_C, GAUGE_N = A(0, .0830, .6140), unit(A(0, 1, .10))
at = lambda s, a, r: TANK0 + BARREL * s + (R @ A(np.cos(a), np.sin(a), 0)) * r


def lathe(h, s, seg=36, lift=0.0, shut=True):
    r = rad(s) + lift
    prof = [(a, b) for a, b in zip(r, s)]
    if shut:
        prof = [(0, s[0] + .002)] + prof + [(0, s[-1] - .002)]
    h.tube(prof, TANK0, R, seg)


def shells():
    """The amber caps at both ends."""
    h = Hard()
    lathe(h, np.array([.002, .010, .020, .034, .050, .066, .080]))
    lathe(h, np.array([.247, .258, .270, .282, .294, .305, .314, .320]))
    return h.out()


def glass():
    h = Hard()
    lathe(h, np.array([.079, .088, .098, .110, .124, .138, .152, .167, .182, .196, .210, .224, .236, .248]), 40, -.0010)
    return h.out()


def bands():
    """The steel hoops; their rivets; the wooden-brown staves between them."""
    h, k, w = Hard(), Hard(), Hard()
    for s in BANDS:
        e = np.array([-1, -.92, -.78, .78, .92, 1]) * BAND_H
        r = rad(s + e) + np.array([-.002, .0046, .0036, .0036, .0046, -.002])
        prof = [(a, s + b) for a, b in zip(r, e)]
        h.tube(prof, TANK0, R, 40)
        n = 10
        slope = (rad(s + .01) - rad(s - .01)) / .02
        for i in range(n):
            a = TAU * (i + .5) / n
            d = unit(R @ A(np.cos(a), np.sin(a), 0) - BARREL * slope)
            k.tube([(0, .0040), (.0026, .0034), (.0042, .0016), (.0046, -.0008)], at(s, a, rad(s) + .0034), frame(d), 7)
    for i, a in enumerate(RIBS):                                                   # staves from band to band
        for lo, hi in ((.092, .158), (.176, .236)):
            s = np.linspace(lo, hi, 7)
            P = np.array([at(x, a, rad(x) + .0002) for x in s])
            nr = np.array([R @ A(np.cos(a), np.sin(a), 0)] * 7)
            w.strap(P, nr, .0052, .0030)
    return h.out(), k.out(), w.out()


def collars():
    """Dark steel round its neck; brass round the stinger."""
    d, b = Hard(), Hard()
    d.tube([(.026, -.016), (.0400, -.016), (.0430, -.0135), (.0430, -.0070), (.0480, -.0050), (.0500, .0010), (.0500, .0080), (.0470, .0110), (.036, .012)], TANK0, R, 32)
    b.tube([(.020, .312), (.0330, .312), (.0350, .3150), (.0350, .3250), (.0310, .3280), (.0290, .3300), (.0290, .3370), (.0270, .3400), (.0230, .3405), (.0180, .3390), (0, .3380)], TANK0, R, 28)
    return d.out(), b.out()


def sting():
    h = Hard()
    s = np.array([-.006, .006, .020, .040, .062, .084, .100])
    side = A(0, 1, 0)
    P = [TANK1 + BARREL * (x + .016) + side * .06 * max(0, x) ** 2 * 10 for x in s]
    h.rope(np.array(P), [.0140, .0150, .0128, .0092, .0056, .0024, .0002], 12)
    return h.out()


def stalk():
    """A ribbed sleeve from under the belt into the barrel's collar: folded short as she stands, drawn out when the barrel swings under her."""
    h = Hard()
    P = curve(np.array(STALK), 27)
    r = np.where(np.arange(27) % 2 == 0, .0300, .0235)
    h.rope(P, r, 14)
    return h.out()


HOSE = [A(.0400, .0830, .6130), A(.0560, .0900, .6110), A(.0720, .1010, .5980), A(.0830, .1020, .5720), A(.0880, .0920, .5480), A(.0940, .0760, .5320)]


def gauge():
    """The pressure gauge: a brass drum with a white face, its fittings, and the hoses' far ends."""
    b, face, hose = Hard(), Hard(), Hard()
    F = frame(GAUGE_N)
    b.tube([(.024, -.022), (.0275, -.022), (.0290, -.016), (.0290, .0080), (.0310, .0100), (.0315, .0150), (.0300, .0180), (.0268, .0185), (.0252, .0165), (.0248, .0125)], GAUGE_C, F, 32)
    face.tube([(0, .0132), (.0120, .0132), (.0250, .0130), (.0252, .0100)], GAUGE_C, F, 28)
    for m in (A(1, 1, 1), MIRROR):
        x = A(1, 0, 0) * m
        b.tube([(0, .024), (.0085, .024), (.0125, .0255), (.0130, .0300), (.0130, .0350), (.0105, .0365), (.0105, .0400), (.0125, .0410), (.0125, .0450), (.0095, .0465), (0, .0465)], GAUGE_C + A(0, .002, 0), frame(x), 16)
        P = curve(np.array(HOSE), 37)
        r = np.where(np.arange(37) % 2 == 0, .0100, .0086)
        hose.rope(P * m, r, 8)
        d = unit(HOSE[-1] - HOSE[-2]) * m
        b.tube([(0, -.008), (.0118, -.008), (.0135, -.006), (.0135, .0010), (.0118, .0024), (.0118, .0090), (.0090, .0110), (0, .0110)], HOSE[-1] * m, frame(d), 14)
    return b.out(), face.out(), hose.out()


FIELDS = {}


def parts(soft):
    ring, rivets, staves = bands()
    dark, brass = collars()
    g, face, hose = gauge()
    return [('shells', 'amber', *shells(), None, 'tank'), ('tank_glass', 'venom', *glass(), None, 'glass'), ('bands', 'steel', *ring, None, 'tank'), ('rivets', 'rivet', *rivets, None, 'tank'), ('staves', 'stave', *staves, None, 'tank'), ('collar', 'steel', *dark, None, 'tank'),
            ('sting_ring', 'brass', *brass, None, 'tank'), ('stinger', 'sting', *sting(), None, 'sting'), ('stalk', 'stalk', *stalk(), None, 'stalk'), ('gauge', 'brass', *g, None, 'hips'), ('dial', 'dial', *face, None, 'hips'),
            ('hoses', 'hose', *hose, None, 'hips')]
