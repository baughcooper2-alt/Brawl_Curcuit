"""Kaiser's painted surface: for points on a part, their colour (sRGB 0..1), height (metres), roughness and metal."""
import numpy as np

from anatomy import *
from sdf import cone, fbm, noise, norm, smooth, frame
import sculpt

C = lambda *c: np.array(c, float) / 255
FLAT = {'body': C(214, 146, 72)}
# the 'glow' and 'beam' parts: material, light, alpha, power (the game adds up the beam's cones, 18 surfaces deep at the goggles, each at
# 0.8 of this colour: Mats.GlowParts)
LIGHTS = ('glow_lens', (0.10, 0.42, 0.04), 0.35, 1.0), ('glow_beam', (0.007, 0.028, 0.004), 0.055, 3.4)
mix = lambda a, b, t: a + (b - a) * np.asarray(t)[:, None]

TAN, LIGHT, DEEP = C(222, 152, 72), C(247, 193, 116), C(176, 104, 44)
BLACK, BLACK_HI, BLACK_LO = C(52, 40, 37), C(92, 72, 64), C(28, 21, 21)
OLIVE, KHAKI, LEATHER, GLOVE = C(118, 118, 74), C(142, 136, 88), C(74, 52, 38), C(56, 50, 54)


def _flow():
    """Fur direction: (from, to, radius) segments, the hair lying from the first point to the second."""
    s = [(A(0, 0, 0.72), A(0, 0, 0.36), 0.10), (A(0, -0.02, 0.94), A(0, 0.03, 0.70), 0.09), (A(0, -0.21, 0.785), A(0, -0.06, 0.785), 0.045)]
    s += [(TAIL[i], TAIL[i + 1], 0.045) for i in range(4)]
    for m in (A(1, 1, 1), MIRROR):
        s += [(SHOULDER * m, ELBOW * m, 0.055), (ELBOW * m, WRIST * m, 0.05), (WRIST * m, (WRIST + ARM * 0.14) * m, 0.05), (HIP * m, KNEE * m, 0.07),
              (KNEE * m, ANKLE * m, 0.05), (EAR[0] * m, EAR[2] * m, 0.02), (A(0.05, -0.05, 0.80) * m, A(0.10, 0.03, 0.75) * m, 0.05)]
    return s


FLOW = _flow()


def fur(p, scale=1.0):
    """Strand and clump noise (0..1) lying along the fur, and the along-the-flow jitter for ragged colour edges."""
    d = np.stack([cone(a, b, r, r)(p) for a, b, r in FLOW])
    k = d.argmin(0)
    st, cl, wd = (np.zeros(len(p)) for _ in range(3))
    for i, (a, b, r) in enumerate(FLOW):
        s = k == i
        if not s.any():
            continue
        q = (p[s] - a) @ frame(b - a)
        w = fbm(q * 28 + 5, 11, 2)[:, None] - 0.5
        q = q + w * np.array([0.006, 0.006, 0.0])
        st[s] = fbm(q * np.array([520, 520, 46]) * scale, 3 + i, 2)
        cl[s] = fbm(q * np.array([150, 150, 26]) * scale, 40 + i, 2)
        wd[s] = noise(q * np.array([75, 75, 9]), 80 + i)
    return np.clip((st - 0.5) * 1.7 + 0.5, 0, 1), np.clip((cl - 0.5) * 1.8 + 0.5, 0, 1), wd


def seg_t(p, a, b):
    ab = b - a
    return (p - a) @ ab / (ab @ ab)


def body(p, n):
    ax = np.abs(p[:, 0])
    q = p * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0)       # both sides painted alike, on the left
    st, cl, wd = fur(p)
    jag = (cl - 0.5) * 0.6 + (wd - 0.5) * 0.9 + (st - 0.5) * 0.25
    dark = np.zeros(len(p))
    d_arm = np.minimum(cone(SHOULDER, ELBOW, 0.055, 0.05)(q), cone(ELBOW, WRIST, 0.06, 0.05)(q))
    arm = (d_arm < 0.050) & (ax > 0.112) & (p[:, 2] > 0.36) | (ax > 0.20)
    leg = (p[:, 2] < 0.43) & (p[:, 1] < 0.105) & ~arm
    hd = p[:, 2] > 0.725
    tail = (p[:, 1] > 0.082) & (p[:, 2] < 0.46) & (ax < 0.10) & ~hd
    # arms: a black cap over the shoulder, running down the outside past the elbow
    t = seg_t(q, SHOULDER, ELBOW)
    out = (q - SHOULDER) @ -PALM / 0.05
    band = 0.56 + 0.26 * out + 0.10 * q[:, 1] / 0.05
    dark = np.where(arm, np.maximum(smooth(-0.08, 0.08, band - t + jag * 0.55), smooth(0.34, 0.22, t + jag * 0.12)), dark)
    t2 = seg_t(q, ELBOW, WRIST)
    patch = 0.42 - np.abs(t2 - 0.30) * 1.3 + 0.55 * (out - 0.75) - 0.28 * np.abs(q[:, 1] / 0.05 - 0.2)
    dark = np.where(arm, np.maximum(dark, smooth(-0.07, 0.07, patch + jag * 0.5)), dark)
    # legs: black saddles on the outside and front of the thighs, tan below
    t = seg_t(q, HIP, KNEE)
    o = (q[:, 0] - 0.080) / 0.06
    sd = 0.50 + 0.38 * o - 0.55 * np.abs(q[:, 1] + 0.01) / 0.07 - 0.75 * np.maximum(0, t - 0.42) + 0.35 * np.maximum(0, 0.12 - t) * 4
    dark = np.where(leg, smooth(-0.08, 0.08, sd - 0.20 + jag * 0.55), dark)
    # tail: black down its back
    tm = (p[:, 2] - (0.405 - (p[:, 1] - 0.072) * 1.35)) / 0.05
    dark = np.where(tail, smooth(-0.1, 0.1, tm * 0.8 - 0.05 + jag * 0.8 + 0.6 * smooth(0.225, 0.155, p[:, 2])), dark)
    # head: black crown, nape and ears; a smoky muzzle
    nape = smooth(-0.1, 0.1, (p[:, 1] - 0.022) / 0.05 - 0.15 + jag * 0.6 + 0.5 * smooth(0.80, 0.90, p[:, 2]))
    dark = np.where(hd, nape, dark)
    neck = (p[:, 2] > 0.66) & ~hd & ~arm
    dark = np.where(neck, np.maximum(smooth(-0.1, 0.1, p[:, 1] / 0.05 + jag * 0.5), ax > 0.072), dark)
    dark = np.where((cone((0.035, 0.022, 0.700), (0.145, 0.014, 0.672), 0.040, 0.040)(q) < 0.032) & (ax > 0.064) & (p[:, 2] < 0.75) & (p[:, 1] > -0.03), 1, dark)   # shoulder tops
    ears = np.minimum(sculpt.ear_shape(A(1, 1, 1))(p), sculpt.ear_shape(MIRROR)(p)) < 0.007
    dark = np.where(ears & (p[:, 2] > 0.92), 1, dark)

    tone = 0.62 * st + 0.38 * cl
    base = mix(DEEP, TAN, smooth(0.10, 0.45, tone))
    base = mix(base, LIGHT, smooth(0.50, 0.92, tone) * 0.85)
    cream = hd * smooth(0.785, 0.735, p[:, 2]) * smooth(0.02, -0.06, p[:, 1])
    base = mix(base, base * 0.55 + C(250, 214, 150) * 0.45, cream * 0.8)
    blk = mix(BLACK_LO, BLACK, smooth(0.1, 0.5, tone))
    blk = mix(blk, BLACK_HI, smooth(0.60, 0.95, tone) * 0.8)
    col = mix(base, blk, dark)
    # muzzle: soot from the nose back along the bridge, and round the eyes
    mz = hd & (p[:, 1] < -0.09)
    soot = np.exp(-(np.linalg.norm((p - A(0, -0.200, 0.803)) / A(0.040, 0.062, 0.030), axis=1) ** 2)) * 1.15
    col = mix(col, C(84, 58, 44), np.where(mz, np.clip(soot + (st - 0.5) * 0.25 * (soot > 0.1), 0, 0.88), 0))
    e = np.linalg.norm((q - EYE) / A(0.036, 0.036, 0.031), axis=1)
    col = mix(col, C(96, 58, 34), np.where(hd, smooth(1.22, 0.92, e) * 0.85, 0))
    wh = np.zeros(len(p))                                            # whisker dots
    for y, z in ((-0.176, 0.770), (-0.190, 0.763), (-0.162, 0.763), (-0.176, 0.756)):
        wh = np.maximum(wh, (np.hypot(p[:, 1] - y, p[:, 2] - z) < 0.0024) & hd & (ax > 0.03))
    col = mix(col, C(70, 44, 32), wh * 0.8)
    d = np.full(len(p), 9.0)
    M = np.array(sculpt.MOUTH)
    for a, b in zip(M, M[1:]):
        d = np.minimum(d, cone(a, b, 0, 0)(q))
    col = mix(col, C(44, 24, 22), np.where(hd, smooth(0.0090, 0.0062, d), 0))
    rough = np.full(len(p), 0.86)
    h = (st - 0.5) * 0.0009 + (cl - 0.5) * 0.0022
    # ears' insides
    inn = ears & (n @ norm(A(0, -1, 0)) > 0.25) & (p[:, 2] > 0.92)
    cup = np.minimum(sculpt.ear_shape(A(1, 1, 1), 0.86, 0.0150)(p), sculpt.ear_shape(MIRROR, 0.86, 0.0150)(p))
    ik = np.where(inn, smooth(0.004, -0.003, cup + (st - 0.5) * 0.004), 0)
    pink = mix(C(150, 84, 66), C(222, 146, 116), smooth(0.93, 1.05, p[:, 2]) * 0.6 + 0.4 * st)
    pink = mix(pink, C(120, 84, 62), smooth(0.975, 0.925, p[:, 2] + (st - 0.5) * 0.05) * 0.8)
    col = mix(col, pink, ik)
    # nose
    nk = (np.linalg.norm((p - A(*sculpt.NOSE)) / (A(*sculpt.NOSE_R) + 0.0035), axis=1) < 1) & (p[:, 1] < -0.198)
    col[nk] = (C(38, 32, 34) + 0.10 * noise(p[nk] * 700, 4)[:, None] * 0.5)
    h[nk] = noise(p[nk] * 600, 5) * 0.0006
    rough[nk] = 0.22
    # shorts and undershirt
    cloth = ~arm & ~hd & ~tail & (p[:, 2] < 0.67) & (p[:, 2] > 0.300)
    crease = 0.318 + 0.80 * np.maximum(0, ax - 0.016)          # briefs: high at the hip, low between the legs
    cloth &= p[:, 2] > np.minimum(crease - 0.030 * smooth(0.0, 0.05, p[:, 1]), 0.405)
    wv = 0.5 + 0.5 * np.sin(p[:, 2] * 2600) * np.sin((p[:, 0] + p[:, 1]) * 2600)
    fold = fbm(p * np.array([14, 14, 46]), 9, 2)
    cc = mix(C(38, 34, 34), C(74, 66, 62), smooth(0.25, 0.8, fold))
    col[cloth] = cc[cloth]
    h[cloth] = (fold * 0.004 + wv * 0.0002)[cloth]
    rough[cloth] = 0.95
    # gloves: hand and the fingers' lower halves
    u = (q - WRIST) @ ARM
    hand = (ax > 0.30) & (u > -0.012)
    tip = np.zeros(len(p), bool)
    best = np.full(len(p), 9.0)
    for f in list(FINGERS) + ['thumb']:
        k, j, e2 = finger(f) if f != 'thumb' else THUMB
        da = np.minimum(cone(k, j, 0, 0)(q), cone(j, e2, 0, 0)(q))
        s = da < best
        best = np.where(s, da, best)
        tip = np.where(s, seg_t(q, j, e2) > (-0.06 if f != 'thumb' else 0.02), tip)
    gl = hand & ~tip
    g1 = fbm(p * 60, 21, 3)
    gc = mix(C(44, 39, 44), C(84, 76, 80), smooth(0.3, 0.8, g1))
    back = (q - WRIST) @ -PALM
    f_ = (q - WRIST) @ FWD
    pan = np.maximum(np.abs(u - 0.046) - 0.030, np.abs(f_) - 0.040)
    seam = np.where((back > 0.008), np.abs(pan), 9)
    gc = mix(gc, C(26, 23, 26), smooth(0.0026, 0.0010, seam))
    gc = mix(gc, C(66, 58, 60), np.where(back > 0.008, smooth(0.0, -0.002, pan), 0) * 0.5)
    col[gl] = gc[gl]
    h[gl] = (g1 * 0.001 - 0.0012 * smooth(0.0026, 0.0008, seam))[gl]
    rough[gl] = 0.62
    tp = hand & tip                                                  # bare fingertips: smooth hide
    tc = mix(C(220, 150, 82), C(248, 196, 126), 0.5 * st + 0.5 * cl)
    col[tp] = tc[tp]
    h[tp] *= 0.25
    rough[tp] = 0.7
    return col, h, rough, np.zeros(len(p))


def eyes(p, n):
    q = p * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0)
    d = q - EYE
    d /= np.linalg.norm(d, axis=1, keepdims=True)
    gaze = norm(A(-0.06, -1, -0.10))
    a = np.degrees(np.arccos(np.clip(d @ gaze, -1, 1)))
    col = np.tile(C(246, 243, 236), (len(p), 1))
    col = mix(col, C(214, 200, 186), smooth(34, 60, a))
    ang = np.arctan2(d[:, 2], d[:, 0])
    ir = mix(C(150, 84, 34), C(206, 132, 58), smooth(9, 22, a + 2 * np.sin(ang * 17)))
    ir = mix(ir, C(88, 46, 20), smooth(20, 25, a))
    ir = mix(ir, C(110, 58, 24), smooth(-0.1, 0.5, d[:, 2]) * 0.7)
    col = mix(col, ir, smooth(27.5, 25.5, a))
    col = mix(col, C(48, 26, 16), smooth(23.5, 25.0, a) * smooth(28.0, 26.5, a))
    col = mix(col, C(16, 11, 11), smooth(13.5, 12.0, a))
    s = np.where(p[:, 0] < 0, 1, -1)                                 # the glint, on the same side of both eyes
    g = norm(A(0, -1, 0))
    gl = np.stack([np.where(p[:, 0] < 0, 0.20, -0.32), -np.ones(len(p)), np.full(len(p), 0.10)], 1)
    gl /= np.linalg.norm(gl, axis=1, keepdims=True)
    ga = np.degrees(np.arccos(np.clip((d * gl).sum(1), -1, 1)))
    col = mix(col, C(255, 255, 255), smooth(6.5, 5.0, ga))
    return col, 0 * a, np.full(len(p), 0.12), 0 * a


def cloth(base, dark=0.72, light=1.22, weave=1900, amp=0.00022, spot=30):
    def fn(p, n):
        g = fbm(p * spot, 31, 3)
        w = 0.5 + 0.25 * np.sin(p[:, 0] * weave + p[:, 1] * weave * 0.6) + 0.25 * np.sin(p[:, 2] * weave)
        t = smooth(0.2, 0.8, g)
        col = mix(base * dark, base * light, 0.75 * t + 0.25 * w)
        return col, w * amp + g * 0.0012, np.full(len(p), 0.93), np.zeros(len(p))
    return fn


def vest(p, n):
    col, h, r, m = cloth(OLIVE)(p, n)
    ax = np.abs(p[:, 0])
    line = np.minimum.reduce([np.where(p[:, 1] < 0, np.abs(ax - 0.104), 9), np.where(p[:, 1] > 0, np.abs(ax - 0.100), 9), np.abs(p[:, 2] - 0.636), np.abs(p[:, 2] - 0.466)])
    col = mix(col, OLIVE * 0.42, smooth(0.0022, 0.0008, line) * 0.85)
    h = h - 0.0012 * smooth(0.0024, 0.0006, line)
    s = np.abs(line - 0.0048) < 0.0008
    dash = np.sin((p[:, 2] + p[:, 0] * 0.9 + p[:, 1]) * 900) > -0.2
    col = mix(col, KHAKI * 1.25, (s & dash) * 0.65)
    side = smooth(0.085, 0.115, ax) * (np.abs(p[:, 1]) < 0.06)
    col = mix(col, OLIVE * 0.62, side * 0.5)
    return col, h, r, m


def helmet(p, n):
    g = fbm(p * 26, 51, 3)
    col = mix(C(104, 104, 66), C(146, 142, 94), smooth(0.25, 0.8, g))
    ax = np.abs(p[:, 0])
    sp = noise(p * 900, 5)
    lin = np.minimum(np.abs(ax - 0.0300) + 9 * (p[:, 2] < 0.89), 9)
    col = mix(col, C(56, 60, 36), smooth(0.0022, 0.0008, lin) * 0.8)
    band = np.abs(p[:, 2] - 0.884 + 0.25 * np.maximum(p[:, 1], 0)) < 0.0108
    col = mix(col, C(112, 108, 68), band * 0.45)
    col[n[:, 2] < -0.85] = C(30, 28, 26)                             # the underside of its rim
    knob = (ax > 0.1335) & (p[:, 2] < 0.875)
    col = mix(col, C(94, 84, 54), knob * 0.7)
    chip = smooth(0.70, 0.76, noise(p * 85, 77)) * smooth(0.55, 0.7, noise(p * 30, 78))
    col = mix(col, C(150, 148, 104), chip * 0.45)
    return col, sp * 0.00025 - 0.001 * smooth(0.0022, 0.0006, lin), np.full(len(p), 0.66), np.zeros(len(p))


def boots(p, n):
    ax = np.abs(p[:, 0])
    g = fbm(p * 42, 61, 3)
    shaft = mix(C(58, 46, 34), C(92, 74, 52), smooth(0.25, 0.8, g))
    cap = mix(C(106, 106, 66), C(150, 146, 98), smooth(0.25, 0.85, g))
    q = np.stack([ax, p[:, 1], p[:, 2]], 1)
    e = np.linalg.norm((q - A(0.100, -0.100, 0.046)) / A(0.0655, 0.0675, 0.054), axis=1)
    k = smooth(1.03, 0.99, e) * (p[:, 1] < -0.052)
    col = mix(shaft, cap, k)
    ln = np.where(p[:, 1] < -0.045, np.abs(p[:, 1] + 0.053), 9)
    col = mix(col, C(34, 27, 21), smooth(0.0030, 0.0010, ln) * (p[:, 2] > 0.028) * 0.9)
    sole = p[:, 2] < 0.0275
    col[sole] = mix(C(56, 50, 40), C(88, 80, 62), smooth(0.2, 0.8, g))[sole]
    gap = smooth(0.0035, 0.001, np.abs(p[:, 2] - 0.028))
    col = mix(col, C(26, 22, 18), gap * 0.85)
    inside = (p[:, 2] > 0.11) & (np.hypot(ax - 0.091, p[:, 1] - 0.008) < 0.0545)
    col[inside] = C(30, 24, 20)
    dust = smooth(0.06, 0.02, p[:, 2]) * smooth(0.4, 0.8, fbm(p * 30, 65, 2))
    col = mix(col, C(150, 134, 100), dust * 0.30)
    return col, g * 0.0014, np.where(k > 0.5, 0.55, 0.74), np.zeros(len(p))


def flat(c, var=0.16, rough=0.6, metal=0.0, scale=45, bump=0.0006, scratch=0.0):
    def fn(p, n):
        g = fbm(p * scale, 71, 3)
        col = mix(c * (1 - var), np.minimum(1, c * (1 + var)), smooth(0.25, 0.8, g))
        if scratch:
            col = mix(col, np.minimum(1, c * 1.7 + 0.05), smooth(0.70, 0.76, noise(p * np.array([90, 90, 240]), 8)) * scratch)
        return col, g * bump, np.full(len(p), rough), np.full(len(p), metal)
    return fn


def leather(p, n):
    g = fbm(p * 70, 81, 3)
    col = mix(C(52, 36, 27), C(104, 74, 52), smooth(0.25, 0.85, g))
    col = mix(col, C(134, 98, 70), smooth(0.66, 0.74, noise(p * np.array([60, 60, 160]), 8)) * 0.35)
    return col, g * 0.0016, np.full(len(p), 0.58), np.zeros(len(p))


def patch(p, n):
    u = ((p[:, 0] - 0.040) * 0.99) / 0.030                          # (his left is +x: the viewer's right)
    v = (p[:, 2] - 0.628) / 0.020
    col = np.tile(C(66, 46, 34), (len(p), 1))
    front = n[:, 1] < -0.5
    for v0, u0 in ((0.52, -0.05), (0.0, 0.10), (-0.52, 0.25)):
        col[front & (np.abs(v - v0) < 0.17) & (u > u0) & (u < 0.80)] = C(232, 154, 44)
    col[front & (np.abs(u + 0.10 - 0) < 0.035) & (np.abs(v) < 0.8)] = C(38, 26, 20)
    edge = np.maximum(np.abs(u), np.abs(v)) > 0.90
    col[edge] = C(104, 78, 54)
    col[front & ~edge & (u < -0.18) & (np.abs(v) < 0.72)] = C(84, 60, 44)
    w = noise(p * 1500, 3)
    return col * (0.9 + 0.2 * w[:, None]), w * 0.0004, np.full(len(p), 0.9), np.zeros(len(p))


def lens(p, n):
    x = p[:, 0]
    c = np.round(x / 0.057) * 0.057
    r = np.hypot(x - c, p[:, 2] - LENS_UP[2]) / 0.0225
    col = mix(C(196, 255, 120), C(74, 226, 22), smooth(0.0, 0.62, r))
    col = mix(col, C(16, 92, 12), smooth(0.66, 1.0, r))
    g = np.hypot(x - c + 0.0075, p[:, 2] - LENS_UP[2] - 0.0085)
    col = mix(col, C(240, 255, 220), smooth(0.0058, 0.0038, g) * 0.9)
    return col, 0 * x, np.full(len(p), 0.08), 0 * x


def pouch(p, n):
    return cloth(C(130, 126, 78), 0.74, 1.22)(p, n)


PAINT = {
    'body': body, 'vest': vest, 'helmet': helmet, 'boots': boots, 'eyes': eyes, 'lids': flat(C(104, 66, 42), 0.12, 0.85), 'brows': flat(C(40, 29, 27), 0.3, 0.9, 0, 160, 0.0015),
    'fabric': cloth(C(54, 50, 52), 0.7, 1.35, spot=40), 'strap_dark': cloth(C(66, 54, 44), 0.72, 1.25), 'goggles': flat(C(76, 84, 52), 0.22, 0.42, 0.15, 50, 0.0003, 0.35), 'lens': lens,
    'metal_dark': flat(C(62, 56, 52), 0.2, 0.40, 0.5, 60, 0.0004, 0.4), 'webbing': cloth(KHAKI, 0.74, 1.2, 2600, 0.0004), 'patch': patch, 'pouch': pouch, 'leather': leather,
    'buckle': flat(C(132, 108, 88), 0.2, 0.35, 0.7, 70, 0.0004, 0.5), 'baton': flat(C(60, 46, 41), 0.2, 0.38, 0, 60, 0.0005, 0.25), 'boot_strap': cloth(C(108, 100, 62), 0.72, 1.2)}
for _k in PAINT:
    FLAT.setdefault(_k, C(110, 110, 80))
FLAT.update(glow=C(90, 255, 40), beam=C(40, 160, 30))
