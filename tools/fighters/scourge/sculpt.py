"""Scourge's shapes, part by part (see parts() at the end): head and arms are blended solids, everything he wears is built plate
by plate. Every measurement is off the owner's key art."""
import copy
import functools

import numpy as np

from anatomy import *
from forms import bevel, blade, edging, frames, gon, join, loft, mirror, rope, sheet, sucker, turned, unit
from sdf import FAR, Field, Shape, cone, ell, frame, grad, project, smin, smooth
from solid import Hard

CRISP = True                         # (kit/build.py: hard parts keep flat faces between their bevels)
FACE_VOX, ARM_VOX = 0.0025, 0.0030


# --- Head -----------------------------------------------------------------------------------------------------------------
BROW = [(0.108, 0.002, 0.923, 0.0060), (0.098, -0.042, 0.940, 0.0135), (0.076, -0.080, 0.946, 0.0185), (0.046, -0.108, 0.920, 0.0245), (0.009, -0.124, 0.889, 0.0230)]      # temple, up to a hard corner, down to the nose; half its height there


@functools.lru_cache(None)
def head_field():
    F = Field((-0.225, -0.215, 0.520), (0.225, 0.130, 1.040), FACE_VOX)
    F.add(ell((0, 0.006, 0.915), (0.100, 0.104, 0.104)))                                     # skull and mask
    F.add(ell((0, 0.040, 0.885), (0.088, 0.075, 0.080)), 0.03)
    F.add(cone((0, 0.012, 0.850), (0, 0.014, 0.780), 0.056, 0.052), 0.03)                    # neck
    F.add(ell((0, -0.072, 0.850), (0.088, 0.038, 0.0205)), 0.014)                            # the mass the tendrils grow from
    for n, (pts, rad) in TENDRILS.items():
        c = curve(np.array(pts), 26)
        r = np.interp(np.linspace(0, 1, 26), np.linspace(0, 1, len(rad)), rad)
        T = _like(F)
        for i in range(25):
            T.add(cone(c[i], c[i + 1], r[i], r[i + 1]), 0.004)
        root = smooth(0.795, 0.835, _z(F))                                                   # (they melt together only at their roots)
        k = 0.002 + 0.018 * root
        h = np.maximum(k - np.abs(F.d - T.d), 0) / k
        F.d = np.minimum(F.d, T.d) - h * h * k * 0.25
    for s in (-1, 1):                                                                        # the brow: one heavy slab a side, thin at the temple, meeting low in the middle
        c = A(*BROW) * A(s, 1, 1, 1)
        T = _like(F)
        for i, (p, q) in enumerate(zip(c, c[1:])):
            T.add(_plank(p[:3], q[:3], p[3], q[3]), 0.0015 if i == 2 else 0.012)               # (hard only at the corner)
        k = 0.004
        h = np.maximum(k - np.abs(F.d - T.d), 0) / k
        F.d = np.minimum(F.d, T.d) - h * h * k * 0.25
    F.add(ell((0, -0.074, 0.938), (0.080, 0.048, 0.034)), 0.016)                             # (forehead, up into the hat)
    F.add(ell((0, -0.120, 0.9000), (0.0260, 0.0235, 0.0260)), 0.010)                         # (the bridge between them)
    F.add(ell((0, -0.137, 0.8790), (0.0235, 0.0200, 0.0170)), 0.008)                         # and the lump they end in, between his eyes
    for s in (-1, 1):                                                                        # the scowl's creases there
        for x, z, l in ((0.017, 0.889, 0.017), (0.029, 0.893, 0.014)):
            F.cut(cone((s * x, -0.151, z - l), (s * (x + 0.011), -0.143, z + l), 0.0034, 0.0016), 0.003)
    for s in (-1, 1):                                                                        # sockets: a clean shelf under the brow
        t = np.radians(24 * s)                                                               # (slanted down to the nose)
        F.cut(ell((s * EYE[0], EYE[1] - 0.026, EYE[2] - 0.004), (0.0325, 0.0320, 0.0262), np.array([[np.cos(t), 0, -np.sin(t)], [0, 1, 0], [np.sin(t), 0, np.cos(t)]])), 0.002)
    return F


def _plank(a, b, ra, rb):
    """A flat-faced beam from a to b, half its height ra to rb there, its face out from his head."""
    t = unit(b - a)
    a, b = a - t * 0.005, b + t * 0.005                                                      # (run past each other at a corner, so it stays hard)
    m = (a + b) / 2
    n = unit(A(m[0], m[1] - 0.02, 0.022))
    n = unit(n - t * (n @ t))
    u, L = np.cross(t, n), np.linalg.norm(b - a)

    def fn(p):
        q = p - a
        x = q @ t
        r = ra + (rb - ra) * np.clip(x / L, 0, 1)
        w, v = np.abs(q @ u) - r * 0.68, np.abs(q @ n) - r * 0.52                              # (rounded by the rest of r)
        e = np.maximum(0, np.abs(x - L / 2) - L / 2)
        return (np.sqrt(np.maximum(0, w) ** 2 + np.maximum(0, v) ** 2 + e * e) + np.minimum(0, np.maximum(w, v)) - r * 0.30).astype(np.float32)
    k = max(ra, rb) * 1.5
    return Shape(fn, np.minimum(a, b) - k, np.maximum(a, b) + k)


def _like(F):
    """An empty field on the same grid."""
    T = copy.copy(F)
    T.d = np.full(F.n, FAR, dtype=np.float32)
    return T


def _z(F):
    return (F.lo[2] + F.vox * np.arange(F.n[2]))[None, None, :]


def eye(s):
    h = Hard()
    prof = [(EYE_R * np.sin(a), -EYE_R * np.cos(a)) for a in np.radians([180, 168, 152, 134, 116, 98, 80])]
    h.tube([(r if r > 1e-4 else 0, z) for r, z in prof], EYE * A(s, 1, 1), frame((0, -1, 0)), 20)
    return h.out()


def lid(s):
    """His eyelid: a shell over the eye, turned up under the brow until he blinks."""
    c, r = EYE * A(s, 1, 1), EYE_R + 0.0016
    g = [[c + r * A(np.sin(b) * np.cos(a), -np.cos(b) * np.cos(a), np.sin(a)) for b in np.linspace(-1.15, 1.15, 11)] for a in np.linspace(0.62, 1.95, 9)]
    return sheet(np.array(g), 0.0016)


def cups(path, radii, inner, us, k=0.62, lift=0.0, fn=None, seg=10):
    """Suckers along a tentacle: at shares us of its length, on the side facing `inner` (a direction, or one a point)."""
    c = curve(path, 60)
    r = np.interp(np.linspace(0, 1, 60), np.linspace(0, 1, len(radii)), radii)
    t = unit(np.gradient(c, axis=0))
    out = []
    for u in us:
        i = min(59, int(round(u * 59)))
        d = np.asarray(inner(u) if callable(inner) else inner, float)
        d = unit(d - t[i] * (d @ t[i]))
        p = c[i] + d * r[i] * 0.96
        if fn is not None:
            p, _ = project(fn, [c[i] + d * r[i]])
            p = p[0]
        out.append(sucker(p + d * lift, d, max(0.0042, r[i] * k), seg + 4 if r[i] * k > 0.0095 else seg if r[i] > 0.013 else seg - 2, t[i]))
    return out


@functools.lru_cache(None)
def face_suckers():
    """[(tendril, part)]: big cups down the long one's inner edge, smaller ones on the others."""
    fn = head_field().fn()
    plan = {'long': ([0.335, 0.47, 0.61, 0.74, 0.85, 0.93], 0.74), 'mid_r': ([0.44, 0.55, 0.65, 0.75, 0.84], 0.56), 'mid_l': ([0.50, 0.61, 0.72, 0.82, 0.90], 0.62),
            'drop_l': ([0.42, 0.55, 0.67, 0.78], 0.56), 'curl_r': ([0.45, 0.58, 0.70, 0.81], 0.54), 'curl_l': ([0.45, 0.58, 0.70, 0.81], 0.54)}
    out = []
    for n, (us, k) in plan.items():
        out += [(n, q) for q in cups(TENDRILS[n][0], TENDRILS[n][1], INNER[n], us, k, fn=fn)]
    return out


# --- Arms -----------------------------------------------------------------------------------------------------------------
@functools.lru_cache(None)
def arm_field():
    F = Field((0.120, -0.085, 0.215), (0.640, 0.095, 0.790), ARM_VOX)
    F.add(cone(SHOULDER + ARM * 0.030, ELBOW, 0.047, 0.043))
    F.add(cone(ELBOW, WRIST, 0.043, 0.055), 0.02)
    for path, rad in ((LOBE, LOBE_R), (THUMB_PATH, THUMB_R)):
        c = curve(path, 24)
        r = np.interp(np.linspace(0, 1, 24), np.linspace(0, 1, len(rad)), rad)
        T = _like(F)
        for i in range(23):
            T.add(cone(c[i], c[i + 1], r[i], r[i + 1]), 0.004)
        k = 0.028 if path is LOBE else 0.022
        h = np.maximum(k - np.abs(F.d - T.d), 0) / k
        F.d = np.minimum(F.d, T.d) - h * h * k * 0.25
    return F


THUMB_PATH = THUMB


@functools.lru_cache(None)
def hand_suckers():
    fn = arm_field().fn()
    a = cups(LOBE, LOBE_R, PALM + FWD * 0.35, [0.30, 0.43, 0.555, 0.67, 0.775, 0.87], 0.60, fn=fn)
    return [('lobe', q) for q in a] 


# --- Torso ----------------------------------------------------------------------------------------------------------------
TZ = [0.490, 0.520, 0.560, 0.590, 0.620, 0.665, 0.715, 0.755, 0.790, 0.812, 0.840]
TRX = [0.096, 0.098, 0.091, 0.088, 0.092, 0.120, 0.146, 0.156, 0.138, 0.088, 0.060]
TRY = [0.084, 0.085, 0.080, 0.077, 0.079, 0.096, 0.111, 0.111, 0.094, 0.070, 0.056]


def body_r(az, z, out=0.0, sharp=0.35, n=8):
    """How far his (faceted) torso reaches at azimuth az and height z."""
    a = np.radians(np.asarray(az, float))
    x, y = np.interp(z, TZ, TRX), np.interp(z, TZ, TRY)
    e = 1 / np.sqrt((np.sin(a) / x) ** 2 + (np.cos(a) / y) ** 2)
    b = np.mod(a, TAU / n) - np.pi / n
    return e * ((1 - sharp) + sharp * np.cos(np.pi / n) / np.cos(b)) * 1.0 + out


def on_body(az, z, out=0.0, **k):
    a = np.radians(np.asarray(az, float))
    r = body_r(az, z, out, **k)
    return np.stack([r * np.sin(a), 0.008 - r * np.cos(a), np.broadcast_to(z, r.shape) + 0.0 * r], -1)


def vest():
    az = np.linspace(0, 360, 28, endpoint=False)
    zs = np.array([0.500, 0.530, 0.560, 0.590, 0.620, 0.645, 0.670, 0.700, 0.735, 0.765, 0.790, 0.812, 0.840])
    return loft([on_body(az, z) for z in zs])


# the jacket's cloth, by azimuth: its lower edge arches up over his front and drops to points behind his hips
FRONT = 20.0


def jacket_hem(az):
    d = (np.asarray(az, float) + 180) % 360 - 180
    a = np.abs(d)
    return np.where(d > 0, 0.022 * smooth(58, 34, a), 0) + np.interp(a, [20, 24, 35, 50, 62, 74, 84, 96, 112, 135, 180], [0.640, 0.651, 0.661, 0.650, 0.640, 0.629, 0.612, 0.590, 0.612, 0.606, 0.612])


def jacket_flare(az):
    a = np.abs((np.asarray(az, float) + 180) % 360 - 180)
    return np.interp(a, [20, 34, 70, 96, 112, 180], [0.014, 0.018, 0.022, 0.044, 0.030, 0.024])


def jacket_top(az):
    """The neck opening: a V down his chest at the front."""
    a = np.abs((np.asarray(az, float) + 180) % 360 - 180)
    return np.interp(a, [20, 28, 42, 60, 90, 180], [0.726, 0.775, 0.812, 0.820, 0.818, 0.822])


def jacket_at(az, u):
    """u 0 at the neck opening, 1 at the hem."""
    az = np.asarray(az, float)
    z0, z1 = jacket_top(az), jacket_hem(az)
    z = z0 + (z1 - z0) * u
    a = np.radians(az)
    out = 0.011 + jacket_flare(az) * np.clip((u - 0.55) / 0.45, 0, 1) ** 1.4
    p = np.stack([on_body(x, y, o, sharp=0.55, n=8) for x, y, o in zip(az, z, out)])
    return p


JAZ = np.concatenate([[FRONT, 23, 27, 32, 38, 45], np.arange(53, 88, 8), [90, 96, 102, 108, 115], np.arange(123, 181, 8)[:-1]])
JAZ = np.concatenate([JAZ, [180], 360 - JAZ[::-1]])


def jacket():
    g = np.stack([jacket_at(JAZ, u) for u in (0, 0.12, 0.26, 0.42, 0.58, 0.72, 0.84, 0.93, 1.0)])
    return sheet(g, 0.006, 0.4)


def _cloth_edge(fn, az, u, du=0.05):
    """An edge point of a param cloth with its outward normal and the way in."""
    p, q = fn(az, u), fn(az, u + du)
    inn = unit(q - p)
    t = unit(np.gradient(p, axis=0))
    out = np.cross(t, inn)
    c = p * A(1, 1, 0) - A(0, 0.008, 0)
    s = np.sign((out * c).sum(1, keepdims=True))
    return p, out * np.where(s == 0, 1, s), inn


def jacket_trims():
    p, o, i = _cloth_edge(jacket_at, JAZ, 1.0, -0.08)
    out = [edging(p + o * 0.001, o, i, 0.0205, 0.0048)]
    for s in (1, -1):                                     # the front edges, from the V's point down
        u = np.linspace(0, 1, 7)
        az = np.full(7, FRONT * s)
        q = np.stack([jacket_at(az[:1], x)[0] for x in u])
        r = np.stack([jacket_at(az[:1] + s * 6, x)[0] for x in u])
        out.append(edging(q, unit(q * A(1, 1, 0) - A(0, 0.008, 0)), unit(r - q), 0.010, 0.0035))
    return join(*out)


# lapels: broad notched blades of cloth lying down either side of the V, gold along their outer edge
def lapel(s):
    outer = np.array([(0.074, 0.826), (0.130, 0.788), (0.111, 0.776), (0.103, 0.754), (0.088, 0.722), (0.073, 0.692), (0.060, 0.660)])
    inner = np.array([(0.052, 0.829), (0.056, 0.804), (0.054, 0.782), (0.051, 0.756), (0.047, 0.726), (0.044, 0.694), (0.043, 0.656)])
    rows = []
    for k in np.linspace(0, 1, 4):
        q = inner + (outer - inner) * k
        az = np.degrees(np.arcsin(np.clip(q[:, 0] / np.interp(q[:, 1], TZ, TRX), -0.93, 0.93)))
        rows.append(np.stack([on_body(a, z, 0.019 + 0.005 * np.sin(np.pi * k), sharp=0.3) for a, z in zip(az, q[:, 1])]))
    g = np.array(rows) * A(s, 1, 1)
    e = g[-1]
    o = unit(e * A(1, 1, 0) - A(0, 0.008, 0))
    return sheet(g if s < 0 else g[::-1], 0.005), edging(e, o, unit(g[-2] - g[-1]), 0.0180, 0.0048)


CK = np.array([0, 0.05, 0.11, 0.18, 0.27, 0.38, 0.52, 0.68, 0.84, 1.0])
CK = np.concatenate([CK, 2 - CK[-2::-1]])


def collar_at(k, u):
    """The popped collar (k 0 its front edge on his left, 1 behind his neck, 2 on his right): it stands off his neck and rises to a
    tall point beside his face, the corner where the front edge meets the top one."""
    k = np.asarray(k, float)
    s, b = np.where(k > 1, -1.0, 1.0), np.where(k > 1, 2 - k, k)
    f = 34 + 40 * u ** 0.8
    a = np.radians((f + (180 - f) * b) * s)
    tip = np.exp(-(b / 0.20) ** 2)
    base = np.stack([0.094 * np.sin(a), 0.010 - 0.074 * np.cos(a), 0 * a + 0.806], -1)
    top = np.stack([(0.156 + 0.080 * tip) * np.sin(a), 0.016 + 0.012 * tip - (0.118 + 0.024 * tip) * np.cos(a), 0.888 + 0.058 * tip], -1)
    w = u ** 0.85
    return base + (top - base) * w - np.stack([np.sin(a), -np.cos(a), 0 * a], -1) * 0.012 * np.sin(np.pi * w)


def collar():
    us = (0, 0.25, 0.5, 0.75, 1.0)
    g = np.stack([collar_at(CK, u) for u in us])
    p, o, i = _cloth_edge(collar_at, CK, 1.0, -0.12)
    out = [edging(p, o, i, 0.0205, 0.0044)]
    for k, d in ((0.0, 0.05), (2.0, -0.05)):
        q = np.stack([collar_at(A(k), x)[0] for x in np.linspace(0, 1, 7)])
        r = np.stack([collar_at(A(k + d), x)[0] for x in np.linspace(0, 1, 7)])
        out.append(edging(*_edge(q, unit(r - q)), 0.0205, 0.0044))
    return sheet(g, 0.005), join(*out)


def cravat():
    """The pale neckcloth: a tapering strip down his chest and the squared tab it ends in, with a stud."""
    rows = []
    for z, w, o in ((0.820, 0.017, 0.018), (0.790, 0.020, 0.020), (0.755, 0.022, 0.020), (0.720, 0.026, 0.018), (0.700, 0.029, 0.017)):
        rows.append([on_body(np.degrees(x * w / np.interp(z, TZ, TRX)), z, o - 0.003 * abs(x), sharp=0.0) for x in (-1, -0.4, 0.4, 1)])
    a = sheet(np.array(rows), 0.006)
    rows = []
    for z, w, o in ((0.702, 0.0315, 0.019), (0.678, 0.0325, 0.020), (0.654, 0.0335, 0.020)):
        rows.append([on_body(np.degrees(x * w / np.interp(z, TZ, TRX)), z + 0.003 * x, o - 0.003 * abs(x), sharp=0.0) for x in (-1, -0.4, 0.4, 1)])
    b = sheet(np.array(rows), 0.008)
    h = Hard()
    h.tube([(0, 0.005), (0.0045, 0.004), (0.0065, 0.0005), (0.006, -0.003)], on_body(A(0.0), 0.682, 0.026, sharp=0)[0], frame((0, -1, 0.1)), 12)
    return join(a, b), h.out()


# --- Sleeves, epaulets, cuffs (left; mirrored) -------------------------------------------------------------------------------
E1, E2 = FWD, -PALM                       # round the arm: forward, outward
along = lambda t: SHOULDER + ARM * t


def sleeve():
    rings = []
    for t, r, s in ((-0.070, 0.050, 0.2), (-0.046, 0.055, 0.4), (-0.014, 0.0645, 0.5), (0.018, 0.0680, 0.5), (0.046, 0.0670, 0.5), (0.072, 0.0660, 0.5), (0.098, 0.0720, 0.5)):
        rings.append(gon(along(t) + (A(-0.004, 0, 0.004) if t < 0 else 0), r, r, 8, 24, s, 11, E1, E2))
    inside = [gon(along(t), r, r, 8, 24, 0.5, 11, E1, E2) for t, r in ((0.098, 0.067), (0.060, 0.056), (0.030, 0.045))]
    c = gon(along(0.098), 0.072, 0.072, 8, 24, 0.5, 11, E1, E2)
    return loft(rings + inside), edging(c + ARM * 0.001, unit(c - along(0.098)), np.broadcast_to(-ARM, c.shape), 0.0165, 0.0045, closed=True)


def epaulet():
    """A squashed gold ring round a dark cap with a gold stud, and chunky gold bars hanging off it."""
    n = unit(A(0.42, -0.52, 1.0))
    R = frame(n, (1, 0, 0))
    x, y = R[:, 0], R[:, 1]
    c = EPAULET
    rx_, ry_ = 0.068, 0.060
    ring = lambda k, h: gon(c + n * h, rx_ * k, ry_ * k, 12, 28, 0.35, 5, x, y)
    band = loft([ring(0.76, 0.000), ring(0.80, 0.0135), ring(0.95, 0.0150), ring(1.03, 0.010), ring(1.03, -0.009), ring(0.95, -0.0145), ring(0.74, -0.014)], closed=True)
    cap = loft([ring(0.80, -0.006), ring(0.78, 0.001), ring(0.55, 0.006), ring(0.22, 0.008)])
    h = Hard()
    h.tube([(0, 0.0045), (0.55, 0.0045), (0.80, 0.0035), (1.0, 0.0), (1.0, -0.003)], (0, 0, 0), None, 18)
    stud = h.out()
    stud = turned((stud[0] * A(0.0270, 0.0185, 1.3), stud[1]), R, c + n * 0.0085)
    bars = []
    for i, d in enumerate(np.linspace(-108, 122, 12)):            # from his front, round the outside, to his back
        a = np.radians(d)
        o = x * np.cos(a) + y * np.sin(a)                        # out from the ring
        s = -x * np.sin(a) + y * np.cos(a)
        ln = 0.102 + 0.012 * np.sin(i * 2.4) + 0.010 * np.cos(a)
        down = unit(A(0.10, 0, -0.72) + o * (1.05 + 0.10 * np.cos(a)))
        up = np.cross(s, down)
        w, th = 0.0152 + 0.0014 * np.cos(i * 1.7), 0.0075
        p0 = c + (x * np.cos(a) * rx_ + y * np.sin(a) * ry_) * 0.96 - n * 0.004
        rg = [np.stack([p0 + down * t + s * (w * k * a_) + up * (th * b_) for a_, b_ in ((-1, -1), (1, -1), (1, 1), (-1, 1))]) for t, k in ((0, 0.74), (ln * 0.55, 1.04), (ln, 1.28))]
        rg[-1] = rg[-1] + down * np.array([0.004, -0.003, -0.003, 0.004])[:, None]
        bars.append(bevel(loft(rg), 0.0022, 1))
    return join(band, stud), cap, join(*bars)


CUFF_0, CUFF_L = 0.000, 0.168              # where the cuff starts below the elbow, and how long it is
CUFF_TURNS, CUFF_A = 1.13, 102.0          # it laps over itself; where round the arm its lapped edge is (degrees, out from the front)


def cuff_at(v, t):
    """v: turns round the arm from its lapped front corner; t 0 at the elbow, 1 at the mouth."""
    v, t = np.broadcast_arrays(np.asarray(v, float), np.asarray(t, float))
    a = np.radians(CUFF_A) - TAU * v
    r = 0.060 + 0.094 * np.clip(t, 0, 1.2) ** 1.20 + 0.0085 * smooth(0.20, 0.10, v)
    b = np.mod(a - 0.2, TAU / 9) - np.pi / 9
    r = r * (0.72 + 0.28 * np.cos(np.pi / 9) / np.cos(b) * 1.02)
    c = ELBOW + (WRIST - ELBOW) / np.linalg.norm(WRIST - ELBOW) * (CUFF_0 + CUFF_L * t)[..., None]
    return c + (r * np.cos(a))[..., None] * E1 + (r * np.sin(a))[..., None] * E2


def cuff_mouth(v):
    """The mouth's line: the lapping end sweeps down to a point."""
    return 1.0 + 0.15 * np.exp(-(np.asarray(v) / 0.075) ** 2) + 0.05 * np.exp(-((np.asarray(v) - 0.95) / 0.10) ** 2) - 0.04 * np.sin(np.pi * np.clip(v, 0, 1)) ** 2


CV = np.linspace(0, CUFF_TURNS, 41)


def cuff():
    m = cuff_mouth(CV)
    g = np.stack([cuff_at(CV, m * t) for t in (0, 0.18, 0.36, 0.54, 0.70, 0.85, 1.0)])
    e = g[-1]
    inn = unit(g[-2] - g[-1])
    ax = unit(WRIST - ELBOW)
    rad = e - (ELBOW + ((e - ELBOW) @ ax)[:, None] * ax)
    o = unit(np.cross(unit(np.gradient(e, axis=0)), inn))
    o = o * np.sign((o * rad).sum(1, keepdims=True))
    trims = [edging(e, o, inn, 0.0240 * (0.12 + 0.88 * smooth(0.0, 0.09, CV)), 0.0060, 0.004)]
    return sheet(g, 0.0065, 0.5), join(*trims)


def cuff_spike():
    """The gold-edged corner of cloth that stands up at the cuff's elbow end."""
    ax = unit(WRIST - ELBOW)
    c = cuff_at(0.72, 0.16)
    o = unit(c - (ELBOW + ((c - ELBOW) @ ax) * ax))
    s = np.cross(ax, o)
    pts = [c - s * 0.038 - o * 0.010 + ax * 0.040, c + s * 0.040 - o * 0.010 + ax * 0.036, c + o * 0.056 - ax * 0.036, c - o * 0.012 - ax * 0.020 + s * 0.002]
    return bevel((np.array(pts), [[0, 1, 2], [0, 2, 3], [1, 3, 2], [0, 3, 1]]), 0.0035, 2)


# --- The coat's skirt ---------------------------------------------------------------------------------------------------------
CUSP = [(EDGE_R, 0.134), (-64, 0.200), (-135, 0.185), (-170, 0.150), (-205, 0.145), (-243, 0.120), (-285, 0.150), (EDGE_L - 360, 0.128)]
SAG = [0.004, 0.125, 0.078, 0.076, 0.078, 0.086, 0.088]
_n = [9, 13, 9, 9, 10, 10, 10]
SAZ = np.concatenate([np.linspace(a[0], b[0], n, endpoint=False) for a, b, n in zip(CUSP, CUSP[1:], _n)] + [[CUSP[-1][0]]])


def drape(az, z):
    """The right front edge isn't plumb: it swings back to his right on its way down (traced off the art), the cloth beside it too."""
    e = np.interp(-np.asarray(z), -np.array([0.566, 0.471, 0.364, 0.330, 0.281, 0.168, 0.134]), [6, -11, -23, -29, -32, -32, -31])
    return az + (e - EDGE_R) * np.clip(1 - (EDGE_R - az) / (EDGE_R + 64), 0, 1)


def hem(az):
    """The hem: long points with deep scallops cut between them."""
    az = np.asarray(az, float)
    z = np.empty_like(az)
    for (a, za), (b, zb), s in zip(CUSP, CUSP[1:], SAG):
        k = (az <= a + 1e-6) & (az >= b - 1e-6)
        t = (az[k] - a) / (b - a)
        z[k] = za + (zb - za) * t + s * np.clip(np.sin(np.pi * t), 0, 1) ** 0.72
    return z


def skirt_at(az, u):
    az = np.asarray(az, float)
    z = 0.576 + (hem(az) - 0.576) * u
    d = np.min([np.abs(az - c[0]) for c in CUSP[1:-1]], axis=0)
    fold = 0.007 * u * np.sin(np.radians(az * 7.0)) + 0.020 * u ** 3 * np.exp(-(d / 7.0) ** 2)
    return skirt(drape(az, z), z, fold)


def coat():
    us = [0, 0.10, 0.22, 0.34, 0.46, 0.58, 0.69, 0.79, 0.88, 0.95, 1.0]
    g = np.stack([skirt_at(SAZ, u) for u in us])
    e = g[-1]
    trims = [edging(*_edge(e, unit(g[-2] - g[-1])), 0.0175, 0.0045)]
    for j, d in ((0, 1), (len(SAZ) - 1, -1)):                # the two front edges
        q = np.stack([skirt_at(SAZ[j:j + 1], u)[0] for u in us])        # (at the cloth's own rows, so they bend as one)
        r = np.stack([skirt_at(SAZ[j:j + 1] - 4 * d, u)[0] for u in us])
        trims.append(edging(*_edge(q, unit(r - q)), 0.0195, 0.0058))
    # thorns of gold growing off the trim into the cloth
    for az, w in ((-46, 0.010), (-156, 0.009), (-222, 0.009), (-300, 0.009)):
        q = skirt_at(A(az), 1.0)[0]
        up = unit(skirt_at(A(az), 0.9)[0] - q)
        o = unit(q * A(1, 1, 0))
        s = np.cross(up, o)
        b = q + up * 0.014
        trims.append(bevel((np.array([b - s * w, b + s * w, b + up * 0.030 + s * 0.003, b + o * 0.006 + up * 0.004, b - o * 0.006 + up * 0.004]),
                            [[0, 1, 3], [1, 2, 3], [2, 0, 3], [1, 0, 4], [2, 1, 4], [0, 2, 4]]), 0.0012, 1))
    return sheet(g, 0.0055), join(*trims)


def _edge(p, inn):
    t = unit(np.gradient(p, axis=0))
    o = np.cross(t, inn)
    o = o * np.sign((o * (p * A(1, 1, 0))).sum(1, keepdims=True))
    return p, o, inn


# --- Waist: sash, buckle, rope, pendant ------------------------------------------------------------------------------------------
def sash():
    az = np.linspace(0, 360, 44, endpoint=False)
    rows = []
    for v in np.linspace(0, 1, 14):
        z = 0.578 + 0.066 * v
        f = np.abs(np.sin(np.pi * (3.0 * v + 0.35 * np.sin(np.radians(az + 40))))) ** 0.7
        o = 0.006 + 0.0095 * f * np.sin(np.pi * np.clip(v, 0.04, 0.96)) ** 0.4
        rows.append(np.stack([on_body(a, z + 0.004 * np.sin(np.radians(a * 2)), k, sharp=0.1) for a, k in zip(az, o)]))
    return loft(rows)


def buckle():
    """A heavy square frame, tilted, with two teeth."""
    c = on_body(A(23.0), 0.606, 0.034, sharp=0)[0]
    n = unit(A(0.08, -1, 0.02))
    a = np.radians(-7)
    x0, z0 = unit(np.cross(A(0, 0, 1), -n)), A(0, 0, 1)
    x = x0 * np.cos(a) + z0 * np.sin(a)
    z = np.cross(x, n) * -1
    z = z if z[2] > 0 else -z
    rec = lambda w, h, d: np.stack([c + x * w * i + z * h * j + n * d for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
    fr = bevel(loft([rec(0.0370, 0.0430, -0.008), rec(0.0370, 0.0430, 0.006), rec(0.0345, 0.0405, 0.009), rec(0.0245, 0.0300, 0.008), rec(0.0220, 0.0275, 0.003), rec(0.0220, 0.0275, -0.008)], closed=True), 0.0016, 1)
    pins = []
    for k in (-1, 1):
        b, e = c + x * 0.0255 * k + n * 0.005 + z * 0.002 * k, c + x * 0.006 * k + n * 0.0095 + z * 0.001
        t = unit(e - b)
        s = unit(np.cross(t, n))
        rg = [np.stack([q + s * w * i + n * w * j for i, j in ((-1, 0), (0, -1), (1, 0), (0, 1))]) for q, w in ((b, 0.0060), (b * 0.4 + e * 0.6, 0.0055), (e, 0.0006))]
        pins.append(loft(rg))
    return join(fr, *pins)


def belt_line():
    az = np.linspace(0, 360, 48, endpoint=False)
    return np.stack([on_body(a, 0.564 + 0.012 * np.sin(np.radians(a - 10)), 0.0270, sharp=0) for a in az])


def belt():
    k = KNOT
    coil = [k + A(0.003, 0.014, -0.028), k + A(0.002, -0.014, -0.022), k + A(0.000, -0.022, 0.004), k + A(-0.002, -0.006, 0.026), k + A(-0.002, 0.016, 0.020)]
    tail = [k + A(0.001, -0.008, -0.012), k + A(0.004, -0.022, -0.034), k + A(0.002, -0.024, -0.052)]
    return rope(belt_line(), 0.0235, 0.0092, 0.100, closed=True), join(rope(curve(coil, 12), 0.0190, 0.008, 0.096, taper=True), rope(tail, 0.0165, 0.008, 0.084, taper=True))


def loops():
    """The two linked rope rings the little anchor hangs from."""
    a = np.linspace(0, TAU, 22, endpoint=False)
    c1, c2 = KNOT + A(0.004, -0.026, -0.056), PENDANT + A(0.0, 0.000, 0.004)
    r1 = np.stack([c1 + A(0.0200 * np.cos(t), -0.005 * np.sin(2 * t), 0.0205 * np.sin(t)) for t in a])
    r2 = np.stack([c2 + A(0.004 * np.cos(t) + 0.009 * np.cos(t), 0.012 * np.cos(t), 0.0165 * np.sin(t)) for t in a])
    return rope(r1, 0.0100, 0.0066, 0.056, closed=True), rope(r2, 0.0078, 0.0062, 0.046, closed=True)


def pendant():
    """The gold anchor charm: chiselled like the big one (anchor.py), with a stock across its top."""
    from anchor import CHARM, head
    dia = lambda c, w, d, x=(1, 0, 0), y=(0, 1, 0): np.stack([A(*c) + A(*x) * w * i + A(*y) * d * j for i, j in ((-1, 0), (0, -1), (1, 0), (0, 1))])
    v, f = head(CHARM, 0.0011, 1)
    ps = [(v - A(0, 0, 0.140), f), bevel(loft([dia((0, 0, -0.094), 0.0140, 0.0130), dia((0, 0, -0.012), 0.0092, 0.0090)]), 0.0012, 1),
          bevel(loft([dia((x, 0, -0.026), h, 0.0085, (0, 0, 1)) for x, h in ((-0.031, 0.0090), (-0.014, 0.0068), (0.014, 0.0068), (0.031, 0.0090))]), 0.0012, 1)]
    return turned(join(*ps), None, PENDANT, 1.06)


def rope_end():
    """The flared gold cap on the rope belt over his right hip."""
    c = belt_line()[int(48 * 0.735)]
    d = unit(A(c[0], c[1] - 0.008, 0) + A(0, 0, -0.030))
    R = frame(d, (0, 0, 1))
    rg = [gon(c + d * h, r, r, 4, 4, 1, 45, R[:, 0], R[:, 1]) for r, h in ((0.026, -0.014), (0.023, 0.004), (0.034, 0.032), (0.027, 0.034), (0.018, 0.012))]
    s = skirt(A(-111.0), 0.462, 0.004)[0]                    # and, lower, the gold corner of the pleat behind it
    o = unit(s * A(1, 1, 0))
    t = np.cross(A(0, 0, 1), o)
    pts = np.array([s - t * 0.026 + A(0, 0, 0.012) - o * 0.004, s + t * 0.026 + A(0, 0, 0.014) - o * 0.004, s + o * 0.040 + A(0, 0, 0.006), s - A(0, 0, 0.030) - o * 0.003])
    return join(bevel(loft(rg), 0.002, 1), bevel((pts, [[0, 2, 1], [0, 3, 2], [1, 2, 3], [0, 1, 3]]), 0.0024, 1))


def torn(spine, width, ends, starts, holes, side, t=0.0045, n=22, bow=0.18):
    """A torn strip along a spine: tears between its tongues (ends: how far down each tongue reaches, starts: where each tear parts
    them) and holes along the same tears [(tear, from, to)]. width(u): its half-width."""
    p = curve(spine, n)
    tn, s, o = frames(p, np.broadcast_to(np.asarray(side, float), p.shape))
    k = len(ends)
    xs = np.concatenate([[c - 0.86 / k, c, c + 0.86 / k] for c in (2 * np.arange(k) + 1) / k - 1])          # three columns a tongue
    m = len(xs)
    u = np.arange(n) / (n - 1)
    X = np.tile(xs, (n, 1))
    for i in range(n):
        for j in range(k):
            f = starts[max(0, j - 1)] if j == k - 1 else starts[j] if j == 0 else max(starts[j - 1], starts[j])
            mid = xs[3 * j + 1]
            q = 1 - smooth(f, ends[j], u[i]) if u[i] > f else 1.0
            X[i, 3 * j:3 * j + 3] = mid + (X[i, 3 * j:3 * j + 3] - mid) * max(0.03, q)
        for tear, a, b in holes:
            if a < u[i] < b:
                d = 0.30 / k * np.sin(np.pi * (u[i] - a) / (b - a))
                X[i, 3 * tear + 2] -= d
                X[i, 3 * tear + 3] += d
    w = np.array([width(x) for x in u])[:, None]
    g = p[:, None] + s[:, None] * (X * w)[..., None] + o[:, None] * (-bow * w * X ** 2 + 0.10 * w * np.sin(X * 5 + u[:, None] * 3))[..., None]
    keep = np.ones((n - 1, m - 1), bool)
    for i in range(n - 1):
        c = (u[i] + u[i + 1]) / 2
        for j in range(k):
            if u[i + 1] > ends[j] + 0.5 / n:
                keep[i, 3 * j:3 * j + 2] = False
        for j in range(k - 1):
            if c > starts[j] or any(h == j and a < c < b for h, a, b in holes):
                keep[i, 3 * j + 2] = False
    nn = unit(np.cross(np.gradient(g, axis=0), np.gradient(g, axis=1)))
    v = np.concatenate([(g + nn * t / 2).reshape(-1, 3), (g - nn * t / 2).reshape(-1, 3)])
    N, f, edge = n * m, [], {}
    for i, j in zip(*np.nonzero(keep)):
        q = [i * m + j, (i + 1) * m + j, (i + 1) * m + j + 1, i * m + j + 1]
        f += [q, [x + N for x in q[::-1]]]
        for a, b in zip(q, q[1:] + q[:1]):
            edge[(a, b)] = 1
    f += [[b, a, a + N, b + N] for a, b in edge if (b, a) not in edge]
    used = np.unique(np.concatenate(f))
    ix = np.full(2 * N, -1)
    ix[used] = np.arange(len(used))
    return v[used], [[int(ix[x]) for x in q] for q in f]


def tails():
    """The sash's torn ends: a broad one in tatters, and a narrower one beside it."""
    return [('sash_a', torn(SASH['sash_a'], lambda u: 0.019 + 0.036 * smooth(0.0, 0.62, u), (0.84, 1.0, 0.72), (0.80, 0.56), [(1, 0.32, 0.47), (0, 0.55, 0.70)], (0.97, 0.22, 0))),
            ('sash_b', torn(SASH['sash_b'], lambda u: 0.017 + 0.020 * smooth(0.0, 0.6, u), (1.0, 0.80), (0.60,), [(0, 0.34, 0.48)], (0.88, 0.45, 0), n=17))]


# --- Legs -----------------------------------------------------------------------------------------------------------------------
@functools.lru_cache(None)
def pants_field():
    F = Field((-0.200, -0.130, 0.215), (0.200, 0.135, 0.600), 0.0032)
    F.add(ell((0, 0.004, 0.535), (0.098, 0.086, 0.070)))
    K = KNEE
    F.add(cone(HIP + A(0.004, 0, 0.0), K + A(0.004, 0.002, 0.035), 0.0740, 0.0700), 0.030)
    F.add(ell(K + A(0.004, 0.002, 0.034), (0.0790, 0.0760, 0.0480)), 0.030)                # the left leg balloons over the boot
    F.add(cone(K + A(0.004, 0.004, 0.000), K + A(0.004, 0.004, -0.055), 0.052, 0.040), 0.010)
    H, R = HIP * MIRROR, K * MIRROR
    F.add(cone(H, R + A(0, 0.002, 0.075), 0.0700, 0.0540), 0.030)                          # the right one narrows to the iron
    F.add(cone(R + A(0, 0.002, 0.075), R + A(0, 0.002, 0.020), 0.0480, 0.0360), 0.014)
    return F


def _band(field, c, n, w, t, m=30, lift=0.002, arc=None):
    """A leather strap round a leg: the slice of `field` across c, square to n."""
    fn = field.fn()
    R = frame(n, (0, -1, 0))
    a = np.linspace(0, TAU, m, endpoint=False) if arc is None else np.linspace(*np.radians(arc), m)
    d = np.cos(a)[:, None] * R[:, 0] + np.sin(a)[:, None] * R[:, 1]
    lo, hi = np.zeros(m), np.full(m, 0.12)
    for _ in range(22):
        mid = (lo + hi) / 2
        ins = fn(A(*c) + d * mid[:, None]) < 0
        lo, hi = np.where(ins, mid, lo), np.where(ins, hi, mid)
    p = A(*c) + d * (lo + lift)[:, None]
    h = Hard()
    h.strap(p, d, w, t, closed=arc is None)
    return h.out(), p, d


def leg_straps():
    F = pants_field()
    c = HIP * 0.55 + KNEE * 0.45 + A(0.004, 0, 0)
    n = unit(A(-0.30, 0.10, 1))
    a, p, d = _band(F, c + A(0, 0, 0.018), n, 0.0190, 0.0075)
    q = [c + A(0, 0, 0.012), c + A(0.0, 0, -0.075)]
    fn = F.fn()
    ln, ns = [], []
    for z in np.linspace(0.012, -0.090, 9):
        s = project(fn, [c + A(-0.004, -0.095, z)])
        ln.append(s[0][0] + s[1][0] * 0.003)
        ns.append(unit(s[1][0] * A(1, 1, 0.2)))
    h = Hard()
    h.strap(np.array(ln), np.array(ns), 0.0165, 0.0060)
    st = Hard()
    at = [(p[k], d[k]) for k in (0, 2, 28)] + [(ln[6] + ns[6] * 0.004, ns[6])]
    for x, y in at:
        st.tube([(0, 0.0052), (0.0045, 0.0045), (0.0072, 0.001), (0.0072, -0.003)], x + y * 0.0062, frame(y), 10)
    return join(a, h.out()), st.out()


def boot():
    """The left boot: a deep folded cuff, a narrow shaft, a block heel, steel plates over the instep and a square toe."""
    o = A(ANKLE[0] + 0.002, 0.012, 0)
    ring = lambda z, r, dy=0.0, s=0.75, t=0.0: gon(o + A(0, dy, z), r, r * 1.02, 8, 24, s, 22.5, lift=(lambda a: t * np.sin(a)))
    top = bevel(loft([ring(0.246, 0.0545), ring(0.250, 0.0655), ring(0.205, 0.0700), ring(0.182, 0.0725), ring(0.182, 0.0600), ring(0.246, 0.0500)], closed=True), 0.0030, 1, 32)
    low = bevel(loft([ring(0.196, 0.066, t=-0.004), ring(0.184, 0.0765, t=-0.004), ring(0.146, 0.0800, t=-0.006), ring(0.146, 0.0640, t=-0.006)], closed=True), 0.0030, 1, 32)
    shaft = loft([ring(0.200, 0.046), ring(0.150, 0.0415), ring(0.115, 0.0410, -0.001), ring(0.085, 0.0430, -0.004), ring(0.060, 0.0430, -0.006)])

    def sec(y, w, zb, zs, zt, wt):
        x = o[0] + 0.05 * -(y - 0.012)                       # (toes a touch out)
        return np.array([(x - w, y, zb), (x + w, y, zb), (x + w * 1.02, y, zs), (x + wt, y, zt), (x - wt, y, zt), (x - w * 1.02, y, zs)])
    foot = bevel(loft([sec(0.066, 0.030, 0.026, 0.060, 0.092, 0.024), sec(0.050, 0.037, 0.024, 0.062, 0.108, 0.030), sec(0.010, 0.039, 0.026, 0.058, 0.116, 0.032), sec(-0.030, 0.039, 0.016, 0.046, 0.090, 0.031),
                       sec(-0.072, 0.044, 0.004, 0.034, 0.069, 0.032), sec(-0.120, 0.045, 0.004, 0.030, 0.052, 0.034), sec(-0.158, 0.039, 0.004, 0.024, 0.036, 0.030)]), 0.0035, 2, 28)
    heel = bevel(loft([[(o[0] + x * k, y, z) for x, y in ((-0.036, 0.070), (0.036, 0.070), (0.034, 0.016), (-0.034, 0.016))] for z, k in ((0.0, 1.0), (0.034, 0.96))]), 0.003, 2)
    sole = bevel(loft([[(o[0] + 0.05 * -(y - 0.012) + x, y, z) for x, y in ((-0.044, -0.070), (0.044, -0.070), (0.049, -0.120), (0.040, -0.166), (-0.040, -0.166), (-0.049, -0.120))] for z in (0.0, 0.013)]), 0.0025, 2)
    toe = bevel(loft([sec(-0.092, 0.0470, 0.010, 0.036, 0.0665, 0.0345), sec(-0.124, 0.0472, 0.010, 0.033, 0.0560, 0.0355), sec(-0.163, 0.0405, 0.010, 0.026, 0.0385, 0.0310)]), 0.0032, 2, 28)
    pl = []
    for y0, y1, z0, z1, w in ((-0.010, -0.058, 0.1125, 0.0820, 0.0365), (-0.052, -0.094, 0.0880, 0.0705, 0.0385)):
        pl.append(bevel(loft([sec(y0, w + 0.004, z0 - 0.050, z0 - 0.040, z0, w - 0.008), sec(y1, w + 0.007, z1 - 0.046, z1 - 0.036, z1, w - 0.006)]), 0.0028, 2, 28))
    collar_ = bevel(loft([ring(0.118, 0.0460, 0.004), ring(0.112, 0.0530, 0.004), ring(0.078, 0.0500, 0.000), ring(0.074, 0.0430, 0.000)]), 0.003, 1, 32)
    return join(shaft, foot, toe), join(top, low, collar_), join(*pl), join(heel, sole)


def iron_leg():
    """The right leg from the knee down: a faceted iron knee, a shin flaring to a bell, and a pointed iron hoof of a boot."""
    k, a = KNEE * MIRROR, ANKLE * MIRROR
    ax = lambda z: A(np.interp(z, [a[2], k[2]], [a[0], k[0]]), np.interp(z, [a[2], k[2]], [a[1], k[1]]), z)
    ring = lambda z, r, ry=None, lift=None, dy=0.0: gon(ax(z) + A(0, dy, 0), r, ry or r * 1.06, 6, 6, 1, 30, lift=lift)
    knee = bevel(loft([ring(0.318, 0.040), ring(0.306, 0.0530), ring(0.262, 0.0720, dy=-0.004), ring(0.218, 0.0500), ring(0.208, 0.034)]), 0.0034, 2, 18)
    arch = lambda h: (lambda t: h * max(0.0, -np.sin(t)) ** 2)        # (its lower edge rises to a peak at the front)
    shin = bevel(loft([ring(0.228, 0.0390), ring(0.200, 0.0400), ring(0.160, 0.0470, lift=arch(0.006)), ring(0.122, 0.0570, dy=-0.003, lift=arch(0.012)), ring(0.108, 0.0590, dy=-0.004, lift=arch(0.014)), ring(0.108, 0.0480, dy=-0.004, lift=arch(0.014))]), 0.0032, 2, 18)
    lame = bevel(loft([ring(0.124, 0.0450, dy=-0.004), ring(0.118, 0.0530, dy=-0.004), ring(0.084, 0.0650, dy=-0.008, lift=arch(0.012)), ring(0.074, 0.0660, dy=-0.008, lift=arch(0.014)), ring(0.074, 0.0540, dy=-0.008, lift=arch(0.014))]), 0.0030, 1, 18)
    ankle = loft([gon(ax(z) + A(0, dy, 0), r, r * 1.1, 6, 12, 0.6, 30) for z, r, dy in ((0.150, 0.040, 0), (0.105, 0.0430, -0.004), (0.070, 0.0430, -0.006), (0.040, 0.042, -0.006))])

    def sec(y, w, zs, zt, wb=None):
        x = a[0] - 0.05 * -(y - 0.012)
        b = wb if wb is not None else w * 0.96
        return np.array([(x - b, y, 0), (x + b, y, 0), (x + w, y, zs), (x, y, zt), (x - w, y, zs)])
    foot = bevel(loft([sec(0.062, 0.030, 0.030, 0.060), sec(0.036, 0.050, 0.030, 0.092), sec(-0.012, 0.062, 0.026, 0.1000), sec(-0.070, 0.064, 0.020, 0.0720), sec(-0.128, 0.046, 0.013, 0.0400), sec(-0.176, 0.008, 0.005, 0.0110)]), 0.0032, 2, 14)
    return join(knee, shin, lame, foot), ankle


# --- Hat --------------------------------------------------------------------------------------------------------------------------
# by azimuth (0 front, both sides alike): the band round his head, the fold the brim turns up at, and its top edge
H_B = [(0, 0.106, 0.968), (40, 0.106, 0.984), (75, 0.102, 0.945), (110, 0.103, 0.922), (150, 0.112, 0.900), (180, 0.114, 0.894)]
H_K = [(0, 0.154, 0.944), (10, 0.153, 0.950), (24, 0.154, 0.962), (36, 0.158, 0.974), (45, 0.162, 0.977), (56, 0.165, 0.964), (66, 0.167, 0.948), (76, 0.169, 0.932), (88, 0.170, 0.921), (103, 0.170, 0.911), (120, 0.170, 0.896), (150, 0.164, 0.880), (180, 0.158, 0.876)]
H_E = [(0, 0.172, 1.055), (8, 0.173, 1.060), (15, 0.176, 1.073), (21, 0.179, 1.098), (25.5, 0.181, 1.121), (31, 0.184, 1.108), (40, 0.189, 1.089), (52, 0.199, 1.063), (60, 0.206, 1.043), (67, 0.214, 1.019), (74, 0.222, 1.000), (81, 0.230, 0.988), (88, 0.238, 0.981), (95, 0.247, 0.975), (102, 0.256, 0.969),
       (108, 0.264, 0.967), (118, 0.238, 0.972), (132, 0.206, 0.984), (150, 0.186, 0.997), (165, 0.178, 1.004), (180, 0.175, 1.007)]
HAZ = np.array([0, 5, 10, 15, 20, 25.5, 31, 39, 46, 53, 60, 67, 74, 81, 88, 95, 102, 108, 113, 119, 127, 137, 148, 160, 170], float)
HAZ = np.concatenate([HAZ, [180], 360 - HAZ[:0:-1]])


def _tab(tab, az):
    d = np.abs((np.asarray(az, float) + 180) % 360 - 180)
    t = np.array(tab)
    return np.interp(d, t[:, 0], t[:, 1]), np.interp(d, t[:, 0], t[:, 2])


def _pol(az, r, z):
    a = np.radians(az)
    return np.stack([r * np.sin(a), HAT_O[1] - r * np.cos(a), z + 0 * r], -1)


def brim_at(az, v):
    """The hat's cloth: v 0 at the band, 1 at the fold, 2 at the top edge."""
    (rb, zb), (rk, zk), (re, ze) = _tab(H_B, az), _tab(H_K, az), _tab(H_E, az)
    if v <= 1:
        k = v
        return _pol(az, rb + (rk - rb) * k, zb + (zk - zb) * k - 0.006 * np.sin(np.pi * k))
    k = v - 1
    return _pol(az, rk + (re - rk) * k ** 1.35 + 0.010 * np.sin(np.pi * k) * (np.abs(np.cos(np.radians(az))) ** 2), zk + (ze - zk) * k)


def hat():
    g = np.stack([brim_at(HAZ, v) for v in (0, 0.5, 0.93, 1.05, 1.25, 1.5, 1.75, 2.0)])
    d = unit(np.cross(np.gradient(g, axis=0), np.gradient(g, axis=1)))
    n, m, _ = g.shape
    rad = np.stack([np.sin(np.radians(HAZ)), -np.cos(np.radians(HAZ)), 0 * HAZ], -1)
    s = np.sign((d[5] * rad).sum(-1)).mean()
    out = g + d * s * 0.004
    inn = [g[k] - d[k] * s * 0.0045 for k in (7, 6, 5, 4)]
    r1, z1 = _tab(H_K, HAZ)
    inn += [_pol(HAZ, 0.122 + 0 * r1, 0.968 + 0 * z1)]
    v, f = loft(np.concatenate([out, np.stack(inn)]), caps=(False, False))
    dome = loft([_pol(np.linspace(0, 360, 28, endpoint=False), np.full(28, r), np.full(28, z)) for r, z in ((0.124, 0.955), (0.127, 0.985), (0.122, 1.015), (0.104, 1.040), (0.072, 1.054), (0.030, 1.060))])
    p = g[-1]
    inw = unit(g[-2] - g[-1])
    o = unit(np.cross(unit(np.roll(p, -1, 0) - np.roll(p, 1, 0)), inw))
    o = o * np.sign((o * rad).sum(1, keepdims=True))
    trims = [edging(p, o, inw, 0.0255, 0.0062, 0.004, closed=True, back=0.7)]
    lip = np.stack([brim_at(HAZ, 1.0)])[0]                     # the fold's own thin gold line
    # the braid looped under the trim at each side
    for s_ in (-1, 1):
        a = np.linspace(0, np.pi, 17)
        az = s_ * (76 - 17 * np.cos(a))
        k = 1.95 - 0.60 * np.sin(a) ** 0.7
        q = np.stack([brim_at(A(x), y)[0] for x, y in zip(az, k)])
        w = np.stack([brim_at(A(s_ * (76 - 10 * np.cos(t))), 1.95 - 0.42 * np.sin(t) ** 0.7)[0] for t in a])
        i_ = unit(w - q)
        o_ = unit(np.cross(unit(np.gradient(q, axis=0)), i_))
        o_ = o_ * np.sign((o_ * np.stack([np.sin(np.radians(az)), -np.cos(np.radians(az)), 0 * az], -1)).sum(1, keepdims=True))
        trims.append(edging(q + o_ * (0.0035 * np.sin(a) ** 0.5 - 0.0005)[:, None], o_, i_, 0.0160, 0.0045, 0.002))
        # thorns: a short one behind each horn, a long sliver under it
        for az_, v0, v1, w_ in ((s_ * 47, 1.86, 1.50, 6.0), (s_ * 27, 1.92, 1.38, 3.4)):
            c = [brim_at(A(az_ - w_), v0)[0], brim_at(A(az_ + w_), v0)[0], brim_at(A(az_ + 0.8 * s_), v1)[0]]
            nn = unit(np.cross(c[1] - c[0], c[2] - c[0]))
            nn = nn * np.sign(nn @ A(np.sin(np.radians(az_)), -np.cos(np.radians(az_)), 0))
            c = [c[0] + nn * 0.0075, c[1] + nn * 0.0075, c[2] + nn * 0.0045]
            m_ = (c[0] + c[1] + c[2]) / 3
            trims.append(bevel((np.array(c + [m_ + nn * 0.0085, m_ - nn * 0.003]), [[0, 1, 3], [1, 2, 3], [2, 0, 3], [1, 0, 4], [2, 1, 4], [0, 2, 4]]), 0.0010, 1))
    return (v, f), dome, join(*trims)


def feathers():
    out = []
    for n, wd, side in (('plume_a', 0.0470, (0.25, 0.10, 0.95)), ('plume_b', 0.0450, (0.20, 0.05, 0.97))):
        c = curve(FEATHER[n], 36)

        def w(u, s, wd=wd):
            body = np.sin(np.pi * np.clip(u * 0.90 + 0.085, 0, 1)) ** 0.62 * (1 - 0.35 * u)
            t = (u * (6.3 if s > 0 else 5.2) + (0.2 if s > 0 else 0.6)) % 1.0
            cut = 1 - 0.34 * smooth(0.80, 0.98, t) * (u > 0.12)
            return max(0.0012, wd * body * cut * (1.0 if s > 0 else 0.92))
        out.append((n, blade(c, w, np.broadcast_to(side, (36, 3)), 0.0034, bow=0.16, slant=0.75)))
    return out


def crest():
    """The cut red gem of a plume standing up behind the feathers."""
    b, t = A(-0.082, 0.020, 1.000), A(-0.088, 0.034, 1.118)
    ax = unit(t - b)
    x = unit(np.cross(ax, A(0, 1, 0)))
    y = np.cross(ax, x)
    ln = np.linalg.norm(t - b)
    rg = [np.stack([b + ax * ln * h + x * w * i + y * w * 0.62 * j for i, j in ((-1, 0), (-0.2, -1), (1, 0), (0.2, 1))]) for h, w in ((0, 0.018), (0.45, 0.030), (0.72, 0.026), (1.0, 0.002))]
    return bevel(loft(rg), 0.0022, 2)


# --- Everything -----------------------------------------------------------------------------------------------------------------------
OWNERS = {}                             # rule: [(bone, vertices)] for parts made of pieces that each follow one bone (or one chain)


ON_HEAD, ON_HAT = ('head', 'face_cups', 'eye', 'lid'), ('hat', 'hat_dome', 'hat_trim', 'feathers', 'crest')


def owned(rule, pieces):
    OWNERS[rule], n = [], 0
    for b, (v, f) in pieces:
        n += len(v)
        OWNERS[rule].append((b, n))
    return join(*[q for _, q in pieces])


@functools.lru_cache(None)
def _parts():
    out = []

    def put(name, painter, part, weights, tris=None):
        n = name.split('.')[0]
        v = on_head(part[0]) if n in ON_HEAD else on_hat(part[0]) if n in ON_HAT else part[0]
        out.append((name, painter, v, part[1], tris, weights))
    v, q = head_field().mesh()
    put('head', 'face', (v, q.tolist()), 'face', 9600)
    put('face_cups', 'sucker', owned('face_cups', face_suckers()), 'face_cups')
    v, q = arm_field().mesh()
    q = q.tolist()
    for s, m in SIDES:
        S = (lambda p: p) if s == '.l' else mirror
        put('arm' + s, 'arm', S((v, q)), 'arm' + s, 2200)
        put('arm_cups' + s, 'sucker', S(owned('arm_cups', hand_suckers())), 'arm_cups' + s)
        put('eye' + s, 'eye', eye(m[0]), 'eye' + s)
        put('lid' + s, 'lid', lid(m[0]), 'lid' + s)
        a, b = sleeve()
        put('sleeve' + s, 'jacket', S(a), 'sleeve' + s)
        put('sleeve_trim' + s, 'gold', S(b), 'sleeve' + s)
        a, b, c = epaulet()
        put('epaulet' + s, 'gold', S(a), 'epaulet' + s)
        put('epaulet_cap' + s, 'navy', S(b), 'epaulet' + s)
        put('fringe' + s, 'fringe', S(c), 'epaulet' + s)
        a, b = cuff()
        put('cuff' + s, 'cuff', S(a), 'cuff' + s)
        put('cuff_trim' + s, 'gold', S(join(b, cuff_spike())), 'cuff' + s)
    put('vest', 'vest', vest(), 'torso')
    put('jacket', 'jacket', jacket(), 'jacket')
    put('jacket_trim', 'gold', jacket_trims(), 'jacket')
    for s in (1, -1):
        a, b = lapel(s)
        put(f'lapel{s}', 'navy', a, 'jacket')
        put(f'lapel_trim{s}', 'gold', b, 'jacket')
    a, b = collar()
    put('collar', 'navy', a, 'collar')
    put('collar_trim', 'gold', b, 'collar')
    a, b = cravat()
    put('cravat', 'cream', a, 'torso')
    put('stud', 'gold', b, 'torso')
    a, b = coat()
    put('coat', 'coat', a, 'coat')
    put('coat_trim', 'gold', b, 'coat')
    put('sash', 'sash', sash(), 'torso')
    put('tails', 'sash', owned('tails', tails()), 'tails')
    put('buckle', 'gold', buckle(), 'torso')
    a, b = belt()
    put('belt', 'rope', join(a, b), 'hips')
    put('rope_end', 'gold', rope_end(), 'hips')
    a, b = loops()
    put('loops', 'rope', owned('loops', [('pendant1', a), ('pendant2', b)]), 'loops')
    put('pendant', 'gold', pendant(), 'pendant2')
    v, q = pants_field().mesh()
    put('pants', 'pants', (v, q.tolist()), 'pants', 2000)
    a, b = leg_straps()
    put('straps', 'leather', a, 'upperleg.l')
    put('rivets', 'stud', b, 'upperleg.l')
    a, b, c, d = boot()
    put('boot', 'boot', a, 'boot.l')
    put('boot_top', 'leather', b, 'boot.l')
    put('boot_plates', 'steel', c, 'boot.l')
    put('boot_sole', 'sole', d, 'boot.l')
    a, b = iron_leg()
    put('iron', 'iron', a, 'boot.r')
    put('iron_ankle', 'dark', b, 'boot.r')
    a, b, c = hat()
    put('hat', 'hat', a, 'hat')
    put('hat_dome', 'dark', b, 'hat')
    put('hat_trim', 'gold', c, 'hat')
    put('feathers', 'feather', owned('feathers', feathers()), 'feathers')
    put('crest', 'gem', crest(), 'hat')
    return out


EXTRA_TEXTURE = 1024


@functools.lru_cache(None)
def tent_cups():
    return [(n, q) for n in TENT for q in cups(tentacle(n), TENT_R, FWD, TENT_CUPS, 0.66, seg=6)]


def extra():
    """His cloak tentacles (kit/build.py: a mesh of their own)."""
    for n in TENT:
        c = curve(tentacle(n), 30)
        a = np.linspace(0, TAU, 14, endpoint=False)
        r = np.interp(np.linspace(0, 1, 30), np.linspace(0, 1, len(TENT_R)), TENT_R)
        flat = 1 - 0.16 * np.maximum(0, -np.sin(a))                                          # (flatter along its suckers)
        v = np.concatenate([(c[:, None] + r[:, None, None] * np.stack([np.cos(a), np.sin(a) * flat, 0 * a], 1)).reshape(-1, 3), c[-1:] + A(0, 0, 0.004), c[:1] - A(0, 0, 0.010)])
        f = [[i * 14 + j, i * 14 + (j + 1) % 14, (i + 1) * 14 + (j + 1) % 14, (i + 1) * 14 + j] for i in range(29) for j in range(14)]
        f += [[29 * 14 + j, 29 * 14 + (j + 1) % 14, 420] for j in range(14)] + [[(j + 1) % 14, j, 421] for j in range(14)]
        yield n, 'tentacle', v, f, None, n
    v, f = owned('tent_cups', tent_cups())
    yield 'tent_cups', 'sucker', v, f, None, 'tent_cups'


def parts():
    """(name, painter, vertices, faces, triangle count to thin it to or None, weight rule)."""
    yield from _parts()
