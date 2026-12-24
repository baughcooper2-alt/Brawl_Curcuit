"""Master Kroakus's meshes: each part is (name, painter, vertices, faces, triangles to keep, weight rule)."""
import numpy as np

from anatomy import *
from forms import curve
from sdf import *
from solid import Hard, around

TAU = 2 * np.pi
MOUTH_X = np.array([0.0, 0.020, 0.045, 0.070, 0.092, 0.108, 0.119])
MOUTH_Z = np.array([0.8270, 0.8285, 0.8300, 0.8300, 0.8345, 0.8430, 0.8540])
S = lambda fn, f: Shape(fn, f.lo, f.lo + f.vox * (f.n - 1))


# =====================================================================================================================
# Head and skin
# =====================================================================================================================
def skull(p):
    d = ell((0, 0.004, 0.905), (0.124, 0.116, 0.076))(p)
    d = smin(d, ell((0, -0.036, 0.838), (0.134, 0.122, 0.060))(p), 0.045)        # wide jaws
    return smin(d, ell((0, -0.080, 0.850), (0.088, 0.086, 0.044))(p), 0.03)      # blunt snout


def band_z(p):
    return 0.944 - 0.05 * np.asarray(p)[:, 1]


def face_y(x, z):
    """How far forward his face is at (x, z)."""
    x, z = np.broadcast_arrays(np.asarray(x, float), np.asarray(z, float))
    if x.ndim != 1:
        y = face_y(x.reshape(-1), z.reshape(-1)).reshape(x.shape)
        return y if x.ndim else float(y)
    lo, hi = np.full(x.shape, -0.30), np.full(x.shape, 0.0)
    for _ in range(24):
        m = (lo + hi) / 2
        out = skull(np.stack([x, m, z], -1).astype(np.float32)) > 0
        lo, hi = np.where(out, m, lo), np.where(out, hi, m)
    return hi


MOUTH = np.stack([MOUTH_X, face_y(MOUTH_X, MOUTH_Z), MOUTH_Z], 1)


def body():
    f = Field((-0.44, -0.24, -0.004), (0.44, 0.17, 1.035), 0.0036)
    f._op(S(skull, f), lambda a, b: b, 0)
    f.add(cone((0, 0.010, 0.74), (0, 0.002, 0.82), 0.082, 0.082), 0.02)
    for sx, m in SIDES:
        a = lambda p: tuple(np.asarray(p) * m)
        f.add(ell(a((0.044, 0.004, 0.976)), (0.037, 0.038, 0.036)), 0.010)           # the domes on his crown
        f.add(ell(a((0.088, 0.018, 0.962)), (0.028, 0.030, 0.028)), 0.010)
        f.add(ell(a((0.030, 0.062, 0.962)), (0.024, 0.026, 0.022)), 0.010)
        f.add(ell(a((0.098, -0.046, 0.838)), (0.042, 0.052, 0.036)), 0.02)           # cheeks
        f.cut(ell(a(EYE + A(0.001, -0.022, 0.000)), (0.036, 0.028, 0.026)), 0.010)   # eye sockets
        f.add(cone(a((0.016, -0.124, 0.8960)), a((0.060, -0.121, 0.9110)), 0.0130, 0.0160), 0.026)   # an angry brow
        f.add(cone(a((0.060, -0.121, 0.9110)), a((0.106, -0.088, 0.9180)), 0.0160, 0.0105), 0.024)
        f.add(cone(a((0.030, -0.137, 0.8600)), a((0.086, -0.120, 0.8580)), 0.0080, 0.0080), 0.016)   # the bag under it
        f.cut(ell(a((0.0180, face_y(0.018, 0.861) - 0.001, 0.8620)), (0.0050, 0.008, 0.0040)), 0.002)  # nostrils
        for p, q in zip(MOUTH, MOUTH[1:]):
            f.cut(cone(a(p), a(q), 0.0042, 0.0042), 0.004)
        f.add(ell(a((0.126, -0.060, 0.862)), (0.010, 0.016, 0.012)), 0.010)          # the smile's dimple
        # arms
        f.add(cone(a(SHOULDER + ARM * 0.09), a(ELBOW), 0.039, 0.037), 0.01)
        f.add(cone(a(ELBOW), a(ELBOW + ARM * 0.05), 0.0355, 0.0325), 0.012)
        f.add(cone(a(ELBOW + ARM * 0.05), a(WRIST), 0.0325, 0.0235), 0.012)
        R = np.stack([FWD, PALM, ARM], 1) * m[:, None]
        f.add(box(a(WRIST + ARM * 0.030), (0.036, 0.0185, 0.034), 0.0175, R), 0.020)
        for n, (_, _, r, _) in FINGERS.items():
            k, j, t = finger(n)
            f.add(cone(a(k - ARM * 0.012), a(j), r * 1.10, r * 0.98), 0.010)
            f.add(ell(a(j - PALM * 0.002), (r * 1.10,) * 3), 0.006)
            f.add(cone(a(j), a(t), r * 0.92, r * 0.90), 0.004)
            f.add(ell(a(t), (r * 1.52,) * 3), 0.008)                                  # his round finger pads
        f.add(cone(a(THUMB[0]), a(THUMB[1]), 0.0165, 0.0135), 0.012)
        f.add(cone(a(THUMB[1]), a(THUMB[2]), 0.0125, 0.0120), 0.004)
        f.add(ell(a(THUMB[2]), (0.0190,) * 3), 0.008)
        # feet
        f.add(cone(a(ANKLE + A(-0.006, 0, 0.05)), a(ANKLE), 0.030, 0.034), 0.0)
        f.add(ell(a((0.190, 0.012, 0.038)), (0.036, 0.046, 0.037)), 0.02)
        f.add(ell(a((0.197, -0.040, 0.030)), (0.042, 0.050, 0.026)), 0.02)
        for i, (k, t) in enumerate(TOES):
            f.add(cone(a(k), a(t), 0.0195, 0.0150), 0.012)
            f.add(ell(a(t), (0.0250, 0.0260, 0.0225)), 0.010)
        for (k, t), (k2, t2) in zip(TOES, TOES[1:]):                                   # webs between
            for u in np.linspace(0.1, 0.62, 5):
                f.add(cone(a(k + (t - k) * u - A(0, 0, 0.010)), a(k2 + (t2 - k2) * u - A(0, 0, 0.010)), 0.0075, 0.0075), 0.008)
    f.keep(lambda p: 0.0005 - p[:, 2], 0.004)
    return f


def headband():
    f = Field((-0.16, -0.17, 0.87), (0.16, 0.15, 0.99), 0.0032)

    def fn(p):
        z = p[:, 2] - band_z(p)
        w = 0.0245 + 0.002 * np.sin(np.arctan2(p[:, 0], -p[:, 1]) * 3)
        roll = 0.0024 * np.sin(z * 260 + 1.6 * np.sin(np.arctan2(p[:, 0], -p[:, 1]) * 2.0))
        s = skull(p)
        s = smin(s, np.minimum(ell((0.044, 0.004, 0.955), (0.034, 0.036, 0.034))(p), ell((-0.044, 0.004, 0.955), (0.034, 0.036, 0.034))(p)), 0.02)
        return smax(np.abs(s - 0.004) - (0.0105 + roll), np.abs(z) - w, 0.010)
    f._op(S(fn, f), lambda a, b: b, 0)
    for c, r in ((KNOT, (0.019, 0.017, 0.021)), (KNOT + A(0.012, 0.010, 0.012), (0.016, 0.013, 0.012)), (KNOT + A(0.013, 0.010, -0.012), (0.016, 0.013, 0.012))):
        f.add(ell(c, r), 0.005)
    return f


def scarf():
    f = Field((-0.19, -0.19, 0.67), (0.19, 0.17, 0.87), 0.0036)
    a = np.linspace(0, TAU, 41)
    rolls = [(0.790, 0.112, 0.092, 0.0185, 0.032, 0.2), (0.766, 0.124, 0.100, 0.0215, 0.032, 1.4), (0.741, 0.120, 0.102, 0.0210, 0.034, 2.9)]
    for z, rx, ry, r, dip, ph in rolls:
        front = np.clip(np.cos(a), 0, 1) ** 1.5
        P = np.stack([np.sin(a) * rx, -np.cos(a) * ry + 0.002 - 0.012 * front, z - dip * front + 0.006 * np.sin(a * 2 + ph)], 1)
        for i in range(40):
            q = r * (1 + 0.10 * np.sin(a[i] * 5 + ph))
            f.add(cone(P[i], P[i + 1], q, q), 0.004)
    f.add(ell((0, 0.008, 0.752), (0.112, 0.090, 0.044)), 0.012)

    def wrinkle(p):
        an = np.arctan2(p[:, 0], -p[:, 1])
        return 0.0022 * np.sin(p[:, 2] * 240 + 3.0 * np.sin(an * 2.0) + an * 2)
    d = f.d.ravel()
    sl, g = f._slab(S(lambda p: p[:, 0], f), 0)
    f.d = np.clip(d + wrinkle(g), -f.far, f.far).reshape(f.d.shape).astype(np.float32)
    return f


# =====================================================================================================================
# Clothes
# =====================================================================================================================
def tunic_fn(p):
    p = np.asarray(p, np.float32)
    d = ell((0, 0.004, 0.668), (0.136, 0.099, 0.086))(p)
    d = smin(d, ell((0, -0.004, 0.560), (0.126, 0.097, 0.090))(p), 0.06)
    d = smin(d, cone((0, 0.006, 0.52), (0, 0.004, 0.60), 0.098, 0.100)(p) + 0.004, 0.03)
    for sx, m in SIDES:
        d = smin(d, cone(A(0.050, 0.010, 0.725) * m, SHOULDER * m, 0.050, 0.056)(p), 0.035)
        d = smin(d, cone(SHOULDER * m, (SHOULDER + ARM * 0.115) * m, 0.057, 0.0490)(p), 0.018)
    return d


def folds(p):
    """Soft creases: across the waist, and pulled round each sleeve."""
    ax = np.abs(p[:, 0])
    q = np.stack([ax, p[:, 1], p[:, 2]], 1)
    t = (q - SHOULDER) @ ARM
    arm = smooth(0.030, 0.075, t) * smooth(0.12, 0.17, ax)
    a = np.arctan2(p[:, 0], -p[:, 1])
    w = np.sin(p[:, 2] * 150 + 2.2 * np.sin(a * 2.3 + 0.6) + a * 1.2)
    s = np.sin(t * 190 + 2.4 * np.sin(p[:, 1] * 40 + 1.0))
    return 0.0024 * s * arm + 0.0022 * w * smooth(0.625, 0.570, p[:, 2]) * (1 - arm) + 0.0022 * (fbm(p * 22, 3, 2) - 0.5)


def lapel(p):
    """The crossed front: signed distance above each neckline edge (his left side lies over)."""
    x, z = p[:, 0], p[:, 2]
    over = (-x - 0.062) * 0.80 - (z - 0.735) * 0.60         # from his right collar down to his left hip
    under = (x - 0.062) * 0.80 - (z - 0.735) * 0.60
    return over, under


def tunic():
    f = Field((-0.30, -0.15, 0.485), (0.30, 0.15, 0.80), 0.0038)

    def fn(p):
        d = tunic_fn(p) - folds(p)
        o, u = lapel(p)
        front = smooth(0.0, -0.05, p[:, 1]) * (p[:, 2] < 0.75)
        d = d - 0.0045 * smooth(-0.002, 0.002, o) * front - 0.0040 * np.exp(-((o - 0.008) / 0.008) ** 2) * front      # the over-flap and its rolled edge
        return smax(d, 0.498 - p[:, 2], 0.004)
    f._op(S(fn, f), lambda a, b: b, 0)
    for sx, m in SIDES:
        e = SHOULDER + ARM * 0.165
        f.cut(cone(tuple((SHOULDER + ARM * 0.128) * m), tuple((e + ARM * 0.05) * m), 0.046, 0.046), 0.004)
    return f


def cuffs():
    """The orange rolls at his sleeves' ends."""
    f = Field((-0.30, -0.08, 0.53), (0.30, 0.10, 0.68), 0.0032)
    R = frame(ARM, (0, 1, 0))
    a = np.linspace(0, TAU, 25)
    for sx, m in SIDES:
        for i, (t, r, w) in enumerate(((0.103, 0.0490, 0.0155), (0.124, 0.0485, 0.0160), (0.145, 0.0440, 0.0140))):
            P = SHOULDER + ARM * t + A(0, 0.004, 0) + r * (np.cos(a)[:, None] * R[:, 0] + np.sin(a)[:, None] * R[:, 1]) + ARM * (0.004 * np.sin(a * 2 + i))[:, None]
            for p, q in zip(P, P[1:]):
                f.add(cone(p * m, q * m, w, w), 0.003)
    return f


def pants_fn(p):
    p = np.asarray(p, np.float32)
    ax = np.abs(p[:, 0])
    q = np.stack([ax, p[:, 1], p[:, 2]], 1)
    d = ell((0, 0.004, 0.455), (0.124, 0.092, 0.070))(p)
    leg = cone(HIP + A(0.006, 0, -0.01), (0.128, -0.004, 0.318), 0.080, 0.090)(q)
    leg = smin(leg, ell((0.136, -0.004, 0.292), (0.098, 0.090, 0.062))(q), 0.03)            # bloused over the wraps
    leg = smin(leg, cone((0.146, -0.006, 0.262), (0.153, -0.006, 0.222), 0.068, 0.056)(q), 0.03)
    d = smin(d, leg, 0.022)
    a = np.arctan2(q[:, 0] - 0.136, -q[:, 1])
    low = smooth(0.360, 0.275, p[:, 2])
    pl = 0.0050 * np.sin(a * 11 + 1.5 * np.sin(p[:, 2] * 40)) * smooth(0.31, 0.235, p[:, 2])       # gathers into the band
    sw = 0.0042 * np.sin(p[:, 2] * 105 + 2.2 * np.sin(a * 1.6 + 0.8) + a) * low * smooth(0.235, 0.275, p[:, 2])
    return d - pl - sw


def pants():
    f = Field((-0.26, -0.13, 0.19), (0.26, 0.13, 0.53), 0.0038)
    f._op(S(lambda p: smax(pants_fn(p), 0.214 - p[:, 2], 0.004), f), lambda a, b: b, 0)
    for sx, m in SIDES:                                                                      # the band at the knee
        a = np.linspace(0, TAU, 25)
        P = A(0.1535, -0.006, 0.217) + np.stack([np.cos(a) * 0.050, np.sin(a) * 0.050, 0.10 * np.cos(a) * 0.05], 1)
        for p, q in zip(P, P[1:]):
            f.add(cone(p * m, q * m, 0.0115, 0.0115), 0.004)
    return f


SHIN = (A(0.1530, -0.006, 0.232), A(0.1820, 0.006, 0.076))


def wrap_turn(p):
    """Along the bandage's spiral, in turns (left leg's side)."""
    ax = unit(SHIN[1] - SHIN[0])
    d = p - SHIN[0]
    R = frame(ax, (0, 1, 0))
    return (d @ ax) / 0.0185 + 0.12 * np.sin(np.arctan2(d @ R[:, 1], d @ R[:, 0]) + 0.6) + np.arctan2(d @ R[:, 1], d @ R[:, 0]) / TAU


def wraps():
    f = Field((-0.25, -0.07, 0.05), (0.25, 0.08, 0.24), 0.0030)

    def fn(p):
        q = p * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0)
        d = cone(SHIN[0], SHIN[1], 0.0480, 0.0385)(q)
        t = wrap_turn(q) % 1
        d = d - 0.0042 * (1 - t) * smooth(0.0, 0.08, t)
        return smax(d, 0.066 - p[:, 2], 0.004)
    f._op(S(fn, f), lambda a, b: b, 0)
    return f


def belt():
    f = Field((-0.17, -0.18, 0.47), (0.17, 0.14, 0.585), 0.0032)

    def fn(p):
        a = np.arctan2(p[:, 0], -p[:, 1])
        c = np.where(np.abs(a) < 1.2, 0.531, 0.533)
        k = 0.0030 * np.sin((p[:, 2] - c) * 260 + 2.2 * np.sin(a * 1.5 + 0.5))
        d = np.sqrt((p[:, 0] / 0.1330) ** 2 + ((p[:, 1] + 0.002) / 0.1070) ** 2) - 1
        return smax(np.abs(d * 0.11) - 0.0095 - k, np.abs(p[:, 2] - c) - 0.034, 0.010)
    f._op(S(fn, f), lambda a, b: b, 0)
    f.add(ell(SASH + A(0, 0.006, 0.004), (0.027, 0.020, 0.024)), 0.006)
    for sx in (1, -1):
        f.add(ell(SASH + A(0.022 * sx, 0.010, 0.006), (0.022, 0.015, 0.017)), 0.004)
    f.cut(cone(SASH + A(-0.012, -0.016, 0.026), SASH + A(-0.006, -0.018, -0.018), 0.0030, 0.0020), 0.004)
    f.cut(cone(SASH + A(0.012, -0.016, 0.026), SASH + A(0.007, -0.018, -0.018), 0.0030, 0.0020), 0.004)
    return f


def ribbon(pts, width, face, n=20, m=7, t=0.0035, wave=0.10, cut=0.0, twist=0.0):
    """A cloth strip along pts: `width` half-widths along it, `face` the way its broad side looks, `cut` slants its end."""
    P = curve(np.asarray(pts, float), n)
    w = curve(np.asarray(width, float), n)
    T = np.gradient(P, axis=0)
    T /= np.linalg.norm(T, axis=1, keepdims=True)
    F = np.asarray(face, float) - T * (T @ np.asarray(face, float))[:, None]
    F /= np.linalg.norm(F, axis=1, keepdims=True)
    B = np.cross(T, F)
    tw = np.radians(twist) * np.linspace(-0.3, 1, n)
    F, B = F * np.cos(tw)[:, None] + B * np.sin(tw)[:, None], B * np.cos(tw)[:, None] - F * np.sin(tw)[:, None]
    u = np.linspace(-1, 1, m)
    s = np.linspace(0, 1, n)
    L = np.linalg.norm(np.diff(P, axis=0), axis=1).sum()
    g = P[:, None] + B[:, None] * (w[:, None] * u)[..., None]
    g = g + F[:, None] * (wave * w[:, None] * np.cos(u * 2.6 + 3.5 * s[:, None]) + 0.35 * w[:, None] * wave * np.sin(u * 7))[..., None]
    g = g + T[:, None] * (cut * L * u[None] * smooth(0.75, 1.0, s)[:, None])[..., None]
    h = Hard()
    h.sheet(g, t)
    return h


def skirt():
    h = Hard()
    for a0, a1, n in ((-86, 86, 45), (92, 268, 43)):
        deg = np.linspace(a0, a1, n)
        t = np.linspace(0, 1, 9)
        g = skirt_at(deg[None, :], t[:, None])
        edge = np.minimum(deg - a0, a1 - deg)                              # its open sides flare a little
        out = g * A(1, 1, 0)
        out = out / np.linalg.norm(out, axis=2, keepdims=True)
        g = g + out * (0.012 * np.exp(-(edge / 9) ** 2)[None, :] * t[:, None])[..., None]
        if a0 < 0:                                                          # the over-flap's step, down the front
            g = g + out * (0.006 * smooth(-2, 1.5, deg)[None, :] * smooth(80, 30, deg)[None, :] * smooth(0, 0.3, t)[:, None])[..., None]
        h.sheet(g, 0.0070)
    return h


# =====================================================================================================================
# Gear
# =====================================================================================================================
def strap_path(n=64):
    pts = np.array([(-0.108, -0.105, 0.545), (-0.070, -0.125, 0.585), (-0.010, -0.130, 0.640), (0.040, -0.125, 0.690), (0.078, -0.095, 0.740), (0.095, -0.040, 0.785),
                    (0.092, 0.030, 0.785), (0.066, 0.090, 0.730), (0.015, 0.110, 0.660), (-0.045, 0.110, 0.600), (-0.095, 0.085, 0.550)])
    return curve(pts, n)


def ring_of(prof, c, ax, h, seg=26, squash=None):
    h.tube(prof, c, frame(ax, (0, 1, 0)), seg)


def leaf(h, c, down, out, L, w, t, top=0.0, n=15, belly=0.42, ridge=0.0):
    """A leaf-shaped blade or sheath from c along `down`: half-width w, half-thickness t; ridge: how sharp its spine is."""
    down = unit(down)
    out = unit(out - down * (out @ down))
    side = np.cross(down, out)
    s = np.linspace(0, 1, n)
    ww = w * np.where(s < belly, top + (1 - top) * np.sin(s / belly * np.pi / 2), np.cos((s - belly) / (1 - belly) * np.pi / 2) ** 0.85) + 0.0006
    th = t * (0.45 + 0.55 * np.minimum(1, ww / w))
    k = 14
    a = np.arange(k) / k * TAU
    ca, sa = np.cos(a), np.sin(a)
    px = np.sign(ca) * np.abs(ca) ** (1.0 if ridge else 0.7)
    pz = np.sign(sa) * (np.abs(sa) ** 0.7 if not ridge else 1 - np.abs(px))
    v = (c + down * (s * L)[:, None])[:, None] + side * (ww[:, None] * px)[..., None] + out * (th[:, None] * pz)[..., None]
    f = [[i * k + j, i * k + (j + 1) % k, (i + 1) * k + (j + 1) % k, (i + 1) * k + j] for i in range(n - 1) for j in range(k)]
    f += [list(range(k))[::-1], [(n - 1) * k + j for j in range(k)]]
    h.put(v.reshape(-1, 3), f)
    return c + down * (s * L)[:, None], ww, side, out, th


def knife_frame(m):
    """A hip knife: guard, the way it hangs, the way its face looks (left; m mirrors)."""
    return A(0.112, -0.133, 0.496) * m, unit(A(0.066, 0.012, -0.140)) * m, unit(A(0.42, -0.90, 0.02)) * m


def knives(sheath, trim, steel, gold, grip, m):
    """The sheath and its trim stay on his hip; blade, guard and grip come out into his hand."""
    g, d, o = knife_frame(m)
    P, w, sd, o, th = leaf(sheath, g, d, o, 0.152, 0.0300, 0.0105, top=0.72, belly=0.30, n=11)
    leaf(steel, g, d, o, 0.142, 0.0205, 0.0062, top=0.80, belly=0.24, n=8, ridge=1)
    for s in (1, -1):                                                      # gold rope trim round the sheath
        trim.rope(P + sd * (w * s)[:, None] + o * 0.002, np.r_[np.full(len(P) - 1, 0.0046), 0.0036], 5)
    trim.rope(np.array([P[0] + sd * x + o * 0.004 for x in np.linspace(-0.030, 0.030, 6)]), 0.0062, 6)
    # the guard: a winged plate with a drop
    gx = np.linspace(-1, 1, 11)
    gold.rope(np.array([g - d * (0.008 + 0.010 * x * x) + sd * (0.036 * x) + o * 0.004 for x in gx]), 0.0085 - 0.0030 * np.abs(gx), 8, side=o, flat=1.0)
    leaf(gold, g - d * 0.004 + o * 0.0085, d, o, 0.040, 0.0135, 0.0055, top=0.8, belly=0.2, n=8)
    gold.tube([(0, -0.006), (0.010, -0.006), (0.0125, 0), (0.010, 0.006), (0, 0.006)], g - d * 0.016 + o * 0.002, frame(-d, tuple(sd)), 14)
    grip.tube([(0, 0.0)] + [(0.0108 + 0.0016 * np.sin(i * np.pi / 1.5), 0.004 + 0.044 * i / 14) for i in range(0, 15, 2)] + [(0, 0.050)], g - d * 0.016 + o * 0.002, frame(-d, tuple(sd)), 14)
    gold.tube([(0, 0.044), (0.0125, 0.045), (0.0125, 0.050), (0.0105, 0.052)] + [(0.0165 * np.sin(q), 0.0650 - 0.0155 * np.cos(q)) for q in np.linspace(0.7, np.pi, 7)][:-1] + [(0, 0.0805)],
              g - d * 0.016 + o * 0.002, frame(-d, tuple(sd)), 12)


# --- the bladed crescent: outlines read off the picture's back view (its pixels from the ring's middle, 1.45 mm each) -----
PX = 0.00142
OUT = np.array([(-34, 84), (-60, 86), (-106, 104), (-88, 150), (-66, 200), (-24, 241), (43, 271), (112, 288), (184, 296)], float)
INN = np.array([(34, 88), (36, 104), (35, 128), (37, 156), (46, 188), (64, 216), (88, 239), (116, 240), (184, 296)], float)


def blade_mesh():
    """One blade, in the crescent's flat frame (x to the viewer's right from behind, z up): back and front, bevelled."""
    n = 41
    u = np.linspace(0, 1, n)
    k = np.linspace(0, 1, len(OUT))
    at = lambda P: np.stack([np.interp(u, k, P[:, i]) for i in (0, 1)], 1)

    def soft(P):                                                             # smooth between its corners (the heel, the barb)
        Q = curve(P, n)
        H = at(P)
        c = np.exp(-(np.abs(u - k[2]) / 0.05) ** 2) if P is OUT else np.exp(-(np.abs(u - k[7]) / 0.03) ** 2)
        return Q * (1 - c[:, None]) + H * c[:, None]
    O, I = soft(OUT) * PX, soft(INN) * PX
    wd = np.linalg.norm(O - I, axis=1)
    f = np.minimum(0.46, 0.042 / np.maximum(wd, 1e-6) * np.interp(u, [0, 0.2, 0.3, 0.8, 1], [0.3, 0.8, 1, 0.9, 0.4]))       # the silver edge's share
    taper = np.interp(u, [0, 0.7, 1], [1, 0.85, 0.05])
    cols = [(O, 0 * u), (O + (I - O) * f[:, None], 0.0085 * taper), (O + (I - O) * (f + (1 - f) * 0.42)[:, None], 0.0150 * taper), (O + (I - O) * 0.90, 0.0065 * taper), (I, 0 * u + 0.0008)]
    v, fc = [], []
    rows = [[(q[i], y[i]) for q, y in cols] + [(q[i], -y[i]) for q, y in cols[-2:0:-1]] for i in range(n)]
    m = len(rows[0])
    for r in rows:
        v += [(q[0], y, q[1]) for q, y in r]
    fc = [[i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m, (i + 1) * m + j] for i in range(n - 1) for j in range(m)]
    fc += [list(range(m)), [(n - 1) * m + j for j in range(m)][::-1]]
    return np.array(v, float), fc


def turn3(v, i):
    a = np.radians(120 * i)
    c, s = np.cos(a), np.sin(a)
    return np.stack([v[:, 0] * c - v[:, 2] * s, v[:, 1], v[:, 0] * s + v[:, 2] * c], 1)


def to_back(v):
    """From the crescent's flat frame to his back (seen from behind, right is his right)."""
    v = v * A(-1, 1, 1)
    c, s = np.cos(np.radians(-4)), np.sin(np.radians(-4))
    return np.stack([v[:, 0], v[:, 1] * c - v[:, 2] * s, v[:, 1] * s + v[:, 2] * c], 1) + CRESCENT


def flat_frame(p):
    q = np.asarray(p, float) - CRESCENT
    c, s = np.cos(np.radians(4)), np.sin(np.radians(4))
    q = np.stack([q[:, 0], q[:, 1] * c - q[:, 2] * s, q[:, 1] * s + q[:, 2] * c], 1)
    return q * A(-1, 1, 1)


def frame2d(q):
    """The gold frame's outline: a ring in a three-pointed star with hollow sides. Distance in the flat frame."""
    r = np.hypot(q[:, 0], q[:, 2])
    d = np.full(len(q), 9.0)
    for i in range(3):
        a = np.radians(90 + 120 * i)
        x = q[:, 0] * np.cos(a) + q[:, 2] * np.sin(a)
        y = np.abs(-q[:, 0] * np.sin(a) + q[:, 2] * np.cos(a))
        w = 0.0040 + 0.070 * np.clip((0.190 - x) / 0.130, 0, 1.4) ** 1.12
        d = np.minimum(d, np.maximum(np.maximum((y - w) * 0.80, -x), x - 0.172))
    return d, r


def gold_frame():
    f = Field((-0.20, -0.04, -0.20), (0.20, 0.04, 0.21), 0.0030)

    def fn(q):
        d, r = frame2d(q)
        star = smax(d, np.abs(q[:, 1]) - 0.0165, 0.005)
        rim = smax(np.maximum(d - 0.001, -(d + 0.0085)), np.abs(q[:, 1]) - 0.0205, 0.004)       # a raised border
        ring = smax(np.abs(r - 0.0950) - 0.0150, np.abs(q[:, 1]) - 0.0240, 0.007)
        out = smin(smin(star, rim, 0.004), ring, 0.004)
        for i in range(3):                                                                         # carved bosses in the points
            a = np.radians(90 + 120 * i)
            for rr, s in ((0.118, 0.012), (0.139, 0.0085), (0.155, 0.006)):
                c = A(np.cos(a) * rr, 0, np.sin(a) * rr)
                out = smin(out, ell(c, (s, 0.0225, s))(q), 0.003)
            a += np.radians(60)
            out = smin(out, ell((np.cos(a) * 0.0925, 0, np.sin(a) * 0.0925), (0.0085, 0.0275, 0.0085))(q), 0.003)
        return smax(out, 0.0800 - r, 0.003)
    f._op(S(fn, f), lambda a, b: b, 0)
    return f


KUNAI = A(0.176, 0.022, 0.500), unit(A(0.075, 0.006, -0.200)), unit(A(0.90, 0.16, 0.2))      # guard, hang, face


def links(h, pts, r=0.0104, wire=0.0030, pitch=0.0142, start=0):
    """Chain links along a path, each a quarter turn from the last."""
    P = curve(np.asarray(pts, float), 400)
    s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]
    n = int(s[-1] / pitch)
    for i in range(n):
        u = (i + 0.5) * pitch
        c = np.array([np.interp(u, s, P[:, k]) for k in range(3)])
        e = np.array([np.interp(min(u + 0.004, s[-1]), s, P[:, k]) - np.interp(max(u - 0.004, 0), s, P[:, k]) for k in range(3)])
        t = unit(e)
        x = np.cross(t, unit(A(0.9, 0.3, 0.1)))
        x = unit(x)
        y = np.cross(t, x)
        q = x if (i + start) % 2 else y
        a = np.arange(8) / 8 * TAU
        h.rope(c + np.outer(np.cos(a), t) * r + np.outer(np.sin(a), q) * r * 0.62, wire, 4, closed=True)


def chained_kunai():
    """(steel, gold, grip, coil, hanging end)"""
    st, gd, gr, ch, tail, hook = Hard(), Hard(), Hard(), Hard(), Hard(), Hard()
    g, d, o = KUNAI
    P, w, sd, o, _ = leaf(st, g, d, o, 0.125, 0.0225, 0.0085, top=0.30, belly=0.26, ridge=1)
    gd.tube([(0, -0.004), (0.0125, -0.004), (0.0145, 0), (0.0125, 0.005), (0.009, 0.007), (0, 0.007)], g, frame(-d, tuple(sd)), 12)
    gr.tube([(0, 0.004)] + [(0.0082 + 0.0013 * np.sin(i * np.pi / 1.5), 0.006 + 0.038 * i / 11) for i in range(12)] + [(0, 0.046)], g, frame(-d, tuple(sd)), 12)
    top = g - d * 0.062
    a = np.arange(16) / 16 * TAU
    gd.rope(top + np.outer(np.cos(a), -d) * 0.0165 + np.outer(np.sin(a), sd) * 0.0165, 0.0044, 7, closed=True)
    # the chain: from the ring, twice round in a hanging coil on a gold hook, then its loose end
    c = g + A(0.006, 0.052, -0.052)
    e1, e2 = unit(A(-0.10, 1.0, 0.0)), A(0, 0, 1)
    coil = [top + o * 0.004]
    for i in range(1, 27):
        q = TAU * i / 12 - 0.6
        coil.append(c + e1 * 0.030 * np.sin(q) + e2 * 0.068 * np.cos(q) + unit(A(0.95, 0.10, 0)) * (0.004 + 0.0062 * i / 12) + A(0.012, 0, 0) * (1 - np.cos(q)) / 2)
    links(ch, coil)
    hook.rope(np.array([c + e2 * 0.078 + unit(A(1, 0.1, 0)) * x + e2 * z for x, z in ((-0.024, 0.006), (-0.006, 0.010), (0.012, 0.004), (0.024, -0.004), (0.027, 0.006), (0.022, 0.012))]), 0.0040, 7)
    links(tail, CHAIN, start=1)
    gd2 = Hard()
    gd2.tube([(0, -0.012)] + [(0.0115 * np.sin(q), -0.0115 * np.cos(q)) for q in np.linspace(0.3, np.pi - 0.3, 7)] + [(0, 0.012)], CHAIN[-1] - A(0, 0, 0.008), None, 12)
    return st, gd, gr, ch, tail, gd2, hook


def parts():
    out = []

    def field(name, painter, f, tris, w, move=None):
        v, q = f.mesh()
        out.append((name, painter, v if move is None else move(v), q.tolist(), tris, w))

    def hard(name, painter, h, w):
        v, q = h.out()
        out.append((name, painter, v, q, None, w))

    field('body', 'body', body(), 10700, 'skin')
    field('headband', 'band', headband(), 2000, 'head')
    field('scarf', 'scarf', scarf(), 2400, 'scarf')
    field('tunic', 'tunic', tunic(), 3400, 'tunic')
    field('cuffs', 'band', cuffs(), 1300, 'cuffs')
    field('pants', 'pants', pants(), 3000, 'pants')
    field('wraps', 'wraps', wraps(), 1500, 'wraps')
    field('belt', 'sash', belt(), 1500, 'hips')
    hard('skirt', 'skirt', skirt(), 'skirt')
    W = [0.012, 0.017, 0.030, 0.037, 0.034, 0.024, 0.0015]
    hard('band_a', 'band', ribbon(BAND_A, W, A(0.35, -0.9, 0.25), wave=0.22, twist=34), 'strip:band_a')
    hard('band_b', 'band', ribbon(BAND_B, W, A(0.30, -0.9, 0.30), wave=0.24, twist=-26), 'strip:band_b')
    for s, sg in (('l', 1), ('r', -1)):
        hard('sash_' + s, 'sash', ribbon(STRIPS['sash_' + s][1], [0.012, 0.018, 0.023, 0.026], A(0.12 * sg, -1, 0.05), n=16, m=7, wave=0.16, cut=0.05 * sg), 'strip:sash_' + s)

    h = Hard()
    for sx, m in SIDES:
        a = np.linspace(0, np.pi * 0.62, 9)
        h.tube([(EYE_R * np.sin(t), EYE_R * np.cos(t)) for t in a], EYE * m, frame(unit(A(0.26 * sx, -1, 0.0))), 18)
    hard('eyes', 'eyes', h, 'head')

    # headband plate: a riveted square of gold
    h = Hard()
    zc = 0.950
    X, Z = np.meshgrid(np.linspace(-0.0345, 0.0345, 9), np.linspace(-0.0180, 0.0180, 5))
    q = np.stack([X, face_y(X, zc + Z), zc + Z], -1).reshape(-1, 3)
    g = q + grad(skull, q) * 0.0325
    g[:, 2] += zc - g[22, 2]
    mid = g[22]
    up = unit(g[40] - g[4])                                                # (flat across its height, curved round his brow)
    g = np.array([[g[18 + c] + up * z for c in range(9)] for z in np.linspace(-0.0180, 0.0180, 5)])
    g[..., 1] -= 0.0015
    h.sheet(g[::-1], 0.0070, 0.6)
    fo = np.cross(up, A(-1, 0, 0))
    fo = fo if fo[1] < 0 else -fo
    for x in (1, 7):
        for z in (0.0125, -0.0125):
            h.tube([(0.0036, 0.0), (0.0032, 0.0022), (0, 0.0034)], g[2, x] + up * z + fo * 0.0026, frame(fo, (1, 0, 0)), 8)
    hard('plate', 'plate', h, 'head')

    # the strap over his shoulder, its buckle and holes
    h, b = Hard(), Hard()
    p, g = project(lambda q: tunic_fn(q), strap_path(), 0.0050)
    for _ in range(4):
        p[1:-1] = 0.5 * p[1:-1] + 0.25 * (p[:-2] + p[2:])
        g[1:-1] = 0.5 * g[1:-1] + 0.25 * (g[:-2] + g[2:])
    g = g / np.linalg.norm(g, axis=1, keepdims=True)
    h.strap(p, g, 0.0185, 0.0065)
    i = 17
    t = unit(p[i + 1] - p[i - 1])
    s = unit(np.cross(g[i], t))
    c = p[i] + g[i] * 0.0085
    sq = [c + t * x + s * z for x, z in ((-.021, -.024), (0, -.0245), (.021, -.024), (.0215, 0), (.021, .024), (0, .0245), (-.021, .024), (-.0215, 0))]
    b.rope(np.array(sq), 0.0050, 8, closed=True)
    b.rope(np.array([c + s * 0.0245, c + g[i] * 0.004, c - s * 0.0245]), 0.0036, 7)
    b.rope(np.array([c, c + t * 0.012 + g[i] * 0.004, c + t * 0.026 + g[i] * 0.002]), [0.0036, 0.0034, 0.0026], 7)
    hard('strap', 'leather', h, 'tunic')
    hard('buckle', 'gold', b, 'chest')

    # bracers: green leather between gold rims, a stud on the outside
    lea, gold = Hard(), Hard()
    for sx, m in SIDES:
        R = frame(ARM * m, (0, 1, 0))
        o = (SHOULDER + A(0, 0.003, 0)) * m
        lea.tube([(0.030, 0.168), (0.0425, 0.170), (0.0435, 0.185), (0.0400, 0.215), (0.0350, 0.248), (0.0335, 0.262), (0.022, 0.264)], o, R, 28)
        for z, r in ((0.172, 0.0430), (0.260, 0.0340)):
            gold.tube([(r - 0.010, z - 0.008), (r + 0.0015, z - 0.0085), (r + 0.0050, z - 0.0045), (r + 0.0050, z + 0.0045), (r + 0.0015, z + 0.0085), (r - 0.010, z + 0.008)], o, R, 20)
        n = unit(-PALM * 0.85 + FWD * 0.5) * m
        gold.tube([(0.0125, -0.004), (0.0125, 0.003), (0.0095, 0.0075), (0.0050, 0.0105), (0, 0.0115)], o + ARM * m * 0.215 + n * 0.0385, frame(n, (0, 0, 1)), 14)
    hard('bracers', 'leather', lea, 'bracers')
    hard('bracer_gold', 'gold', gold, 'bracers')

    for s, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
        sh, tr, st, gd, gr = Hard(), Hard(), Hard(), Hard(), Hard()
        knives(sh, tr, st, gd, gr, m)
        hard('sheath' + s, 'sheath', sh, 'sheath' + s)
        hard('sheath_gold' + s, 'gold', tr, 'sheath' + s)
        hard('knife_blade' + s, 'kunai', st, 'knife' + s)
        hard('knife_gold' + s, 'gold', gd, 'knife' + s)
        hard('grip' + s, 'grip', gr, 'knife' + s)

    st, gd, gr, ch, tail, end, hook = chained_kunai()
    hard('kunai', 'kunai', st, 'kunai')
    hard('kunai_gold', 'gold', gd, 'kunai')
    hard('kunai_grip', 'grip', gr, 'kunai')
    hard('coil', 'chain', ch, 'hips')
    hard('hook', 'gold', hook, 'hips')
    hard('chain_end', 'chain', tail, 'strip:chain')
    hard('chain_weight', 'gold', end, 'cloth_chain.02')

    v, q = blade_mesh()
    h = Hard()
    for i in range(3):
        h.put(to_back(turn3(v, i)), q)
    hard('blades', 'blade', h, 'crescent')
    field('frame', 'frame', gold_frame(), 2400, 'crescent', to_back)
    h = Hard()
    h.tube([(0.0725, -0.017), (0.0850, -0.0215), (0.0850, 0.0215), (0.0725, 0.017), (0.0705, 0.0), (0.0725, -0.017)], CRESCENT, frame(to_back(np.array([[0, 1.0, 0]]))[0] - CRESCENT, (1, 0, 0)), 44)
    hard('ring', 'ring', h, 'crescent')
    return out
