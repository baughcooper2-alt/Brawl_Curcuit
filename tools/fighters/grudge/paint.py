"""Grudge's painted surface: for points on a part, their colour (sRGB 0..1), height (metres), roughness and metal. Colours are
sampled off the owner's key art."""
import functools

import numpy as np

from anatomy import *
from sdf import cone, fbm, noise, norm, smooth, frame, project
import sculpt

C = lambda *c: np.array(c, float) / 255
mix = lambda a, b, t: a + (b - a) * np.asarray(t)[:, None]
# the light along her claws (the game turns it up with her Grudge tier: FighterView.Grudge.cs)
LIGHTS = ('glow_claw', (0.95, 0.20, 0.56), 0.35, 1.2), ('glow_beam', (0.10, 0.02, 0.06), 0.05, 1.0)
FUR, FUR_HI, FUR_LO, PLUM = C(57, 42, 49), C(92, 70, 79), C(37, 26, 31), C(122, 70, 96)
TAUPE, TAN, CREAM = C(86, 63, 56), C(134, 102, 84), C(226, 184, 146)
WHITE, WHITE_LO, WHITE_HI = C(230, 216, 208), C(182, 166, 174), C(246, 235, 224)
PINK, PINK_HI, PINK_LO = C(234, 46, 128), C(255, 104, 166), C(160, 26, 84)
BLACK, BLACK_HI, BLACK_LO = C(48, 38, 38), C(78, 63, 60), C(26, 19, 20)
CLOTH, CLOTH_HI, CLOTH_LO = C(80, 60, 46), C(112, 88, 70), C(48, 34, 26)
FLAT = {}


def _flow():
    """Fur direction: (from, to, radius) segments, the hair lying from the first point to the second."""
    s = [(A(0, 0, 0.66), A(0, 0, 0.36), 0.10), (A(0, -0.225, 0.80), A(0, -0.02, 0.79), 0.05)]
    for m in (A(1, 1, 1), MIRROR):
        s += [(SHOULDER * m, ELBOW * m, 0.062), (ELBOW * m, WRIST * m, 0.06), (WRIST * m, (WRIST + ARM * 0.16) * m, 0.06), (HIP * m, KNEE * m, 0.08),
              (KNEE * m, ANKLE * m, 0.06), (ANKLE * m, TOE * m, 0.05), (EAR[0] * m, EAR[2] * m, 0.03), (A(0.05, -0.07, 0.80) * m, A(0.135, 0.02, 0.77) * m, 0.055),
              (A(0.095, -0.012, 0.92) * m, A(0.012, -0.146, 0.838) * m, 0.05), (A(0.03, 0.02, 0.935) * m, A(0.03, 0.12, 0.80) * m, 0.05)]
    return s


FLOW = _flow()


def fur(p, scale=1.0):
    """Strand and clump noise (0..1) lying along the fur, and the along-the-flow jitter for ragged colour edges."""
    k = np.stack([cone(a, b, r, r)(p) for a, b, r in FLOW]).argmin(0)
    st, cl, wd = (np.zeros(len(p)) for _ in range(3))
    for i, (a, b, r) in enumerate(FLOW):
        s = k == i
        if not s.any():
            continue
        q = (p[s] - a) @ frame(b - a)
        w = fbm(q * 28 + 5, 11, 2)[:, None] - 0.5
        q = q + w * np.array([0.006, 0.006, 0.0])
        st[s] = fbm(q * np.array([460, 460, 40]) * scale, 3 + i, 2)
        cl[s] = fbm(q * np.array([130, 130, 24]) * scale, 40 + i, 2)
        wd[s] = noise(q * np.array([75, 75, 9]), 80 + i)
    return np.clip((st - 0.5) * 1.7 + 0.5, 0, 1), np.clip((cl - 0.5) * 1.8 + 0.5, 0, 1), wd


def coat(p, n, st, cl):
    """Dark plum-black fur, catching magenta where it turns away."""
    tone = 0.55 * st + 0.45 * cl
    c = mix(FUR_LO, FUR, smooth(0.10, 0.50, tone))
    c = mix(c, FUR_HI, smooth(0.62, 1.0, tone) * 0.55)
    edge = smooth(0.35, 1.0, np.abs(n[:, 0]) * 0.75 + np.maximum(0, n[:, 1]) * 0.6) * (0.35 + 0.65 * cl)
    return mix(c, PLUM, edge * 0.42)


def seg_t(p, a, b):
    ab = b - a
    return (p - a) @ ab / (ab @ ab)


@functools.lru_cache(None)
def lips():
    return tuple(sculpt.lay(sculpt.path(q, 24))[0] for q in (sculpt.MOUTH_L, sculpt.MOUTH_R)) + sculpt.lips()


def dist(p, pts):
    d = np.full(len(p), 9.0)
    for a, b in zip(pts, pts[1:]):
        d = np.minimum(d, cone(a, b, 0, 0)(p))
    return d


def head(p, n):
    p = off_head(p)
    ax = np.abs(p[:, 0])
    m = np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0)
    q = p * m
    st, cl, wd = fur(p)
    jag = (cl - 0.5) * 0.7 + (wd - 0.5) * 0.7 + (st - 0.5) * 0.3
    col = coat(p, n, st, cl)
    # the cheeks: warmer and lighter toward the muzzle, plum in the ruff
    ruff = smooth(0.108, 0.150, ax + jag * 0.012) * smooth(0.87, 0.82, p[:, 2])
    col = mix(col, PLUM * 0.95, ruff * (0.15 + 0.40 * cl))
    mz = smooth(-0.095, -0.165, p[:, 1])
    col = mix(col, C(88, 66, 68), mz * smooth(0.728, 0.748, p[:, 2]) * (0.30 + 0.2 * st))
    # chin and throat: taupe, going to tan at the lip
    under = smooth(0.742, 0.720, p[:, 2] + 0.06 * np.maximum(0, -0.12 - p[:, 1]) * 0) * smooth(0.100, 0.055, ax + jag * 0.015) * smooth(0.03, -0.01, p[:, 1])
    tan = mix(TAUPE * 0.86, TAN, smooth(0.15, 0.95, st) * 0.40 + 0.3 * mz)
    col = mix(col, tan, under * 0.92)
    # the pale patch under her nose
    pt = np.linalg.norm((p - A(0.004, -0.200, 0.7490)) / A(0.0200, 0.024, 0.0115), axis=1)
    col = mix(col, CREAM * (0.88 + 0.2 * st[:, None]), smooth(1.12, 0.72, pt + jag * 0.12) * (p[:, 1] < -0.172) * 0.95)
    # freckles and whisker pits
    sp = (noise(p * 430, 6) > 0.86) & (p[:, 1] < -0.13) & (p[:, 2] > 0.742) & (p[:, 2] < 0.775) & (ax > 0.02)
    col[sp] *= 0.72
    # round the eyes
    e = np.linalg.norm((q - EYE) / A(0.050, 0.060, 0.045), axis=1)
    col = mix(col, FUR_LO * 1.05, smooth(1.20, 0.90, e) * 0.75)
    # brows
    bd = dist(q, sculpt.brow())
    col = mix(col, C(28, 19, 24) + 0.05 * st[:, None], smooth(0.0275, 0.0230, bd + jag * 0.0015) * 0.96)
    # the mane
    im = sculpt.mane(p)
    lob = np.full(len(p), 9.0)
    rel = []                                                                   # how far across each lock, 1 at its edge
    for c, _, r in sculpt.lobes():
        k = np.full(len(p), 9.0)
        for i in range(len(c) - 1):
            t = np.clip(seg_t(q, c[i], c[i + 1]), 0, 1)
            w = np.linalg.norm(q - c[i] - t[:, None] * (c[i + 1] - c[i]), axis=1)
            lob = np.minimum(lob, w - (r[i] + (r[i + 1] - r[i]) * t))
            k = np.minimum(k, w / r.max())
        rel.append(k)
    wh = np.maximum(smooth(-0.004, 0.003, im + jag * 0.010), smooth(0.003, -0.002, lob + jag * 0.003))
    wh = np.maximum(wh * smooth(0.0200, 0.0225, bd + 9 * (p[:, 1] > -0.02)), smooth(0.001, -0.002, lob))
    tone = 0.55 * st + 0.45 * cl
    w = mix(WHITE_LO, WHITE, smooth(-0.05, 0.26, tone))
    w = mix(w, WHITE_HI, smooth(0.45, 0.85, tone))
    gap = np.zeros(len(p))
    ds = np.sort(np.stack(rel), 0)
    gap = smooth(0.14, 0.02, ds[1] - ds[0]) * (p[:, 1] < -0.02)
    w = mix(w, WHITE_LO * 0.92, gap * 0.50)
    w = mix(w, WHITE_LO * 0.80, smooth(0.0050, 0.0008, ax) * (p[:, 1] < -0.095) * 0.75)       # the parting
    col = mix(col, w, wh)
    # ears
    ears = np.minimum(sculpt.ear_shape(A(1, 1, 1))(p), sculpt.ear_shape(MIRROR)(p)) < 0.004
    ears &= (ax > 0.100) & (p[:, 2] > 0.862)
    ec = mix(FUR_LO, FUR_HI * 0.9, smooth(0.2, 0.9, st))
    col = mix(col, ec, ears)
    cup = np.minimum(sculpt.ear_shape(A(1, 1, 1), 0.74, 0.010)(p), sculpt.ear_shape(MIRROR, 0.74, 0.010)(p))
    fc = n @ norm(A(0, -1, 0.1)) > 0.15
    ln = smooth(0.35, 0.5, np.abs(noise(p * np.array([70, 70, 70]), 33) - 0.5) * 6)
    pk = mix(C(176, 28, 84), C(232, 52, 122), 0.5 * ln + 0.5 * smooth(0.87, 0.92, p[:, 2]))
    fz = smooth(0.872, 0.890, p[:, 2] + (st - 0.5) * 0.010 + 0.25 * (ax - 0.12))               # dark tufts over its root
    col = mix(col, pk, np.where(ears & fc, smooth(0.0045, -0.001, cup + (st - .5) * .002), 0) * fz)
    # lips, and the dark of her mouth
    ML, MR, UP, LO = lips()
    d0 = np.minimum(dist(p, ML), dist(p, MR))
    col = mix(col, C(30, 15, 18), smooth(0.0072, 0.0044, d0))
    rim = np.minimum(dist(p, UP), dist(p, LO))
    lipc = mix(C(120, 80, 78), C(196, 146, 136), smooth(0.2, 0.9, st) * 0.4 + 0.5 * smooth(-0.2, 0.8, n[:, 2]))
    col = mix(col, lipc, smooth(0.0074, 0.0046, rim))
    sn = sculpt.snarl(p)
    deep = smooth(-0.0065, -0.0110, sculpt.skull().fn()(p)) * (sn < 0.002)
    col = mix(col, C(40, 12, 18), deep)
    # nose: wet, dark, a warm bloom on top
    nk = np.minimum(np.linalg.norm((p - A(*sculpt.NOSE)) / (A(*sculpt.NOSE_R) + 0.0030), axis=1), np.linalg.norm((p - A(0, -0.1975, 0.7705)) / A(0.0180, 0.0185, 0.0170), axis=1))
    nk = (np.minimum(nk, np.linalg.norm((p * A(0, 1, 1) + A(1, 0, 0) * ax[:, None] - A(0.0165, -0.1955, 0.7755)) / A(0.0150, 0.0180, 0.0145), axis=1)) < 1) & (p[:, 1] < -0.182)
    nc = mix(C(44, 28, 32), C(120, 84, 86), smooth(0.35, 0.95, n[:, 2]) * 0.75)
    col[nk] = nc[nk]
    hgt = (st - 0.5) * 0.0010 + (cl - 0.5) * 0.0024
    hgt[nk] = noise(p[nk] * 600, 5) * 0.0004
    rough = np.full(len(p), 0.84)
    rough[nk] = 0.20
    rough[(rim < 0.006)] = 0.45
    return col, hgt, rough, np.zeros(len(p))


def body(p, n):
    p = off_hand(p)
    ax = np.abs(p[:, 0])
    q = p * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0)
    st, cl, wd = fur(p)
    jag = (cl - 0.5) * 0.7 + (wd - 0.5) * 0.7 + (st - 0.5) * 0.3
    col = coat(p, n, st, cl)
    d_arm = np.minimum(cone(SHOULDER, ELBOW, 0.062, 0.058)(q), cone(ELBOW, WRIST, 0.06, 0.05)(q))
    arm = (d_arm < 0.03) & (ax > 0.130) | (ax > 0.21)
    hgt = (st - 0.5) * 0.0010 + (cl - 0.5) * 0.0026
    rough = np.full(len(p), 0.86)
    # her front: tan from the throat down the middle of the belly
    fr = (n[:, 1] < 0.25) & (p[:, 1] < 0.0) & ~arm & (p[:, 2] > 0.40)
    half = np.interp(p[:, 2], [0.40, 0.46, 0.52, 0.60, 0.66, 0.74], [0.026, 0.040, 0.052, 0.052, 0.058, 0.070])
    tan = mix(TAUPE, TAN * 1.04, smooth(0.15, 0.85, 0.6 * st + 0.4 * cl))
    tan = mix(tan, TAUPE * 0.70, smooth(0.61, 0.67, p[:, 2]) * 0.9)
    col = mix(col, tan, np.where(fr, smooth(0.012, -0.010, ax - half + jag * 0.022), 0))
    # what's left of her vest: dark plum rag printed in pink, laced down the middle, torn away over the ribs
    x, z = p[:, 0], p[:, 2]
    torn = 0.028 * (noise(np.stack([x * 34, z * 34, 0 * x], 1), 15) - 0.5) + 0.012 * (noise(np.stack([x * 110, z * 110, 0 * x], 1), 16) - 0.5)
    low = np.where(x < 0, 0.522, 0.548) + 0.30 * np.maximum(0, ax - 0.02) * np.where(x < 0, -0.6, 0.7)
    rag = fr & (z + torn > low) & (z + torn * 0.6 < 0.634 - 0.42 * np.maximum(0, 0.040 - ax)) & (ax < 0.12)
    rag &= ~((np.hypot((x - 0.034) / 0.017, (z - 0.585) / 0.026) + torn * 14 < 1))                 # the hole over her left breast
    g = fbm(p * 70, 21, 3)
    rc = mix(C(44, 20, 34), C(84, 36, 62), smooth(0.25, 0.8, g))
    a = np.hypot(x + 0.088, z - 0.592)
    ring = (smooth(0.0052, 0.0038, np.abs(a - 0.050)) + smooth(0.0030, 0.0018, np.abs(a - 0.066))) * (x < -0.008) * (z > 0.560)
    dot = smooth(1.0, 0.86, np.hypot((x + 0.040) / 0.0115, (z - 0.556) / 0.0135))
    strap = smooth(0.0095, 0.0075, np.abs((x - 0.052) * 0.86 + (z - 0.606) * 0.5)) * (z > 0.586)
    pk = np.clip(np.maximum(np.maximum(ring * 0.9, dot), strap), 0, 1)
    rc = mix(rc, mix(C(168, 34, 92), C(224, 66, 130), smooth(0.2, 0.8, g)), pk)
    lace = np.minimum(np.abs(x - 0.0042 * np.sin(z * 700)), 9)
    rc = mix(rc, C(190, 150, 132), smooth(0.0022, 0.0010, lace) * (z < 0.605) * 0.8)
    rc = mix(rc, C(26, 10, 18), smooth(0.0085, 0.0050, np.abs(x)) * smooth(0.0022, 0.0034, lace) * 0.7)
    edge = np.zeros(len(p))
    col = np.where(rag[:, None], rc, col)
    hgt = np.where(rag, 0.0016 + g * 0.0010 + pk * 0.0008, hgt)
    # under the shorts, where the rip shows it: a pink lining
    pinkleg = (np.linalg.norm(p - sculpt.RIP, axis=1) < 0.075) & (sculpt.shorts_fn(p.astype(np.float32)) < -0.003) & (sculpt.leg_axis(p) < -0.012)
    lin = mix(C(196, 58, 100), C(236, 122, 146), smooth(0.2, 0.8, fbm(p * 60, 24, 2)))
    lin = mix(lin, C(206, 128, 104), smooth(0.322, 0.334, z))
    col = np.where(pinkleg[:, None], lin, col)
    hgt = np.where(pinkleg, 0.0, hgt)
    # paws: smoother, greyer hide over the knuckles and toes, dark pads, a pale rim where each claw comes out
    u = (q - WRIST) @ ARM
    hand = (ax > 0.33) & (u > 0.0)
    pads = hand & (n @ A(0, 0, 0) * 0 + ((q - WRIST) @ PALM) > 0.030)
    kn = np.zeros(len(p))
    rimc = np.full(len(p), 9.0)
    for bone, sg, pts, r, _ in sculpt.CLAWS:
        rimc = np.minimum(rimc, np.where(p[:, 0] * sg > 0, np.linalg.norm(p - pts[1], axis=1) - r, 9))
    knk = smooth(0.036, 0.012, rimc)
    hide = mix(C(50, 37, 44), C(106, 82, 95), smooth(0.35, 1.0, 0.35 * st + 0.65 * smooth(0.0, 0.9, n[:, 2] * 0.5 + 0.5)))
    foot = p[:, 2] < 0.075
    fd = np.sort(np.stack([cone(finger(f)[0], finger(f)[2], 0, 0)(q) for f in FINGERS]), 0)                # the dark between her fingers
    cleft = smooth(0.016, 0.003, fd[1] - fd[0]) * hand * smooth(0.055, 0.075, u)
    col = mix(col, hide, np.where(hand | foot, 0.45 + 0.35 * knk, 0))
    col = mix(col, C(28, 19, 24), cleft * 0.6)
    col = mix(col, C(72, 44, 54), pads * 0.75)
    col = mix(col, C(34, 23, 29), smooth(0.0060, 0.0, rimc) * 0.5)
    hgt = np.where(hand | foot, hgt * (0.45 - 0.35 * knk), hgt)
    sole = (n[:, 2] < -0.6) & (p[:, 2] < 0.02)
    col[sole] = C(48, 32, 38)
    return col, hgt, rough, np.zeros(len(p))


def hair(p, n):
    """The mohawk: ivory where the light falls, lavender down its flanks, strands running to the tips."""
    p = off_head(p)
    best, T, W, Z = np.full(len(p), 9.0), np.zeros(len(p)), np.zeros(len(p)), np.zeros(len(p))
    for i, (a, b, bow, w, th) in enumerate(sculpt.SPIKES):
        a, b, bow = A(*a), A(*b), A(*bow)
        t = np.clip(seg_t(p, a, b), 0, 1)
        for _ in range(3):
            c = a + (b - a) * t[:, None] + bow * (4 * t * (1 - t))[:, None]
            tan = (b - a) + bow * (4 - 8 * t)[:, None]
            t = np.clip(t + ((p - c) * tan).sum(1) / (tan * tan).sum(1), 0, 1)
        c = a + (b - a) * t[:, None] + bow * (4 * t * (1 - t))[:, None]
        tan = (b - a) + bow * (4 - 8 * t)[:, None]
        tan /= np.linalg.norm(tan, axis=1, keepdims=True)
        fw = A(0, -1, 0) - tan * (tan @ A(0, -1, 0))[:, None]
        fw /= np.linalg.norm(fw, axis=1, keepdims=True)
        d = np.linalg.norm(p - c, axis=1) / (w * np.maximum(0.12, sculpt.SPIKE_K(t)))
        s = d < best
        best = np.where(s, d, best)
        T, W, Z = np.where(s, t, T), np.where(s, ((p - c) * fw).sum(1) / (w * np.maximum(0.15, sculpt.SPIKE_K(t))), W), np.where(s, i, Z)
    st = fbm(np.stack([W * 9 + Z * 7, T * 1.6, np.sign(p[:, 0]) * 3 + Z], 1), 5, 3)
    st = np.clip((st - 0.5) * 2 + 0.5, 0, 1)
    lt = 0.60 * smooth(-0.8, 0.8, W) + 0.24 * T + 0.24 * smooth(-0.3, 0.9, n[:, 2])
    col = mix(C(168, 155, 180), C(232, 217, 215), smooth(0.06, 0.50, lt + (st - 0.5) * 0.45))
    col = mix(col, C(255, 246, 232), smooth(0.46, 0.86, lt + (st - 0.5) * 0.35))
    col = mix(col, C(116, 100, 128), smooth(0.13, 0.03, np.abs((W * 1.05 + 0.20 * np.sin(T * 3 + Z) + 0.3 * Z) % 1.0 - 0.5)) * smooth(0.95, 0.2, T) * 0.45)        # the partings between strands
    col = mix(col, C(150, 132, 150), smooth(0.14, 0.0, T) * 0.45)
    return col, st * 0.0014, np.full(len(p), 0.62), np.zeros(len(p))


def claw(p, n):
    """Pearl over the back, pink up the inside, coral at the tip."""
    p = off_hand(p)
    best, T, O = np.full(len(p), 9.0), np.zeros(len(p)), np.zeros(len(p))
    for bone, sg, pts, r, back in sculpt.CLAWS:
        s0 = p[:, 0] * sg > 0
        for i in range(len(pts) - 1):
            ab = pts[i + 1] - pts[i]
            t = np.clip((p - pts[i]) @ ab / (ab @ ab), 0, 1)
            v = p - pts[i] - t[:, None] * ab
            d = np.where(s0, np.linalg.norm(v, axis=1), 9)
            s = d < best
            tt = (i + t) / (len(pts) - 1)
            best, T = np.where(s, d, best), np.where(s, tt, T)
            O = np.where(s, (v @ (back[i] / np.linalg.norm(back[i]))) / (r * np.maximum(0.12, (1 - tt ** 1.7)) ** 0.82), O)
    st = noise(np.stack([O * 7, T * 3, n[:, 0] * 3], 1), 8)
    e = O + 0.10 * (st - 0.5) - 0.75 * smooth(0.45, 1.0, T)
    col = mix(C(214, 62, 112), C(240, 122, 152), smooth(-0.9, -0.1, O))
    col = mix(col, mix(C(236, 226, 230), C(204, 186, 204), st), smooth(0.16, 0.50, e))
    col = mix(col, C(250, 244, 242), smooth(0.74, 1.0, O) * smooth(0.9, 0.3, T) * 0.8)
    col = mix(col, C(214, 78, 104), smooth(0.55, 0.98, T) * 0.80)
    col = mix(col, C(150, 96, 116), smooth(0.13, 0.03, T) * 0.7)
    return col, st * 0.0002, np.full(len(p), 0.24), np.zeros(len(p))


def eyes(p, n):
    p = off_head(p)
    q = p * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0)
    s = np.where(p[:, 0] < 0, -1.0, 1.0)
    d = p - EYE * np.stack([s, np.ones(len(p)), np.ones(len(p))], 1)
    d /= np.linalg.norm(d, axis=1, keepdims=True)
    g = np.stack([-0.10 * s + 0.10, -np.ones(len(p)), np.full(len(p), -0.09)], 1)               # (both looking a little to her left)
    g /= np.linalg.norm(g, axis=1, keepdims=True)
    a = np.degrees(np.arccos(np.clip((d * g).sum(1), -1, 1)))
    col = np.tile(C(250, 245, 238), (len(p), 1))
    col = mix(col, C(206, 188, 188), smooth(32, 62, a))
    ang = np.arctan2(d[:, 2] - g[:, 2], d[:, 0] - g[:, 0])
    ir = mix(C(104, 58, 14), C(198, 138, 44), smooth(12, 24, a + 2.4 * np.sin(ang * 19)) * smooth(0.25, -0.5, d[:, 2] - g[:, 2]) + 0.25)
    ir = mix(ir, C(58, 28, 10), smooth(24, 30, a))
    ir = mix(ir, C(46, 22, 10), smooth(-0.05, 0.30, d[:, 2] - g[:, 2]) * 0.8)
    col = mix(col, ir, smooth(33.0, 31.0, a))
    col = mix(col, C(28, 14, 10), smooth(29.0, 31.0, a) * smooth(33.8, 32.2, a))
    col = mix(col, C(12, 7, 7), smooth(18.5, 17.0, a))
    for dx, dz, r in ((-0.20, 0.17, 7.0), (0.16, -0.16, 2.6)):
        h = g + A(dx, 0, dz)
        h /= np.linalg.norm(h, axis=1, keepdims=True)
        col = mix(col, C(255, 255, 255), smooth(r + 1, r - 0.6, np.degrees(np.arccos(np.clip((d * h).sum(1), -1, 1)))) * (1 if r > 4 else 0.6))
    return col, 0 * a, np.full(len(p), 0.10), 0 * a


def leather(base=BLACK, wear=0.5, sc=1.0):
    def fn(p, n):
        g = fbm(p * 46 * sc, 31, 3)
        c = mix(BLACK_LO, base, smooth(0.15, 0.55, g))
        c = mix(c, BLACK_HI, smooth(0.62, 0.92, g) * 0.45 * wear)
        c = mix(c, C(128, 106, 100), smooth(0.80, 0.86, noise(p * np.array([110, 110, 240]) * sc, 8)) * 0.25 * wear)
        up = smooth(0.1, 0.95, n[:, 2])
        c = mix(c, C(104, 88, 90), up * 0.14)                                                      # a cool sheen along its tops
        return c, g * 0.0016 + 0.0005 * noise(p * 420, 9), np.full(len(p), 0.52), np.zeros(len(p))
    return fn


def jacket(p, n):
    col, h, r, m = leather()(p, n)
    ax = np.abs(p[:, 0])
    inn = sculpt.jacket_fn(p) < -0.0008
    lin = mix(C(20, 14, 16), C(44, 30, 34), smooth(0.2, 0.8, fbm(p * 60, 33, 2)))
    col = np.where(inn[:, None], lin, col)
    seam = np.minimum.reduce([np.abs(p[:, 2] - 0.4655), np.where(p[:, 1] > 0, np.abs(p[:, 2] - 0.590 - 0.25 * ax), 9), np.where(p[:, 1] < 0, np.abs(ax - 0.150 + 0.1 * (0.6 - p[:, 2])) + 9 * (p[:, 2] > 0.56), 9)])
    col = mix(col, C(16, 11, 13), smooth(0.0020, 0.0007, seam) * ~inn * 0.9)
    st_ = (np.abs(seam - 0.0042) < 0.0008) & (np.sin((p[:, 0] + p[:, 1] + p[:, 2]) * 1100) > -0.2) & ~inn
    col = mix(col, C(134, 112, 104), st_ * 0.6)
    return col, h - 0.0010 * smooth(0.0022, 0.0006, seam), np.where(inn, 0.8, r), m


def collar(p, n):
    col, h, r, m = leather(wear=0.8)(p, n)
    return col, h, r, m


def shorts(p, n):
    g = fbm(p * 30, 41, 3)
    w = 0.5 + 0.25 * np.sin((p[:, 0] + p[:, 1] * 0.6 + p[:, 2]) * 2100) + 0.25 * np.sin((p[:, 0] - p[:, 2]) * 2100)
    c = mix(CLOTH_LO, CLOTH, smooth(0.15, 0.55, 0.8 * g + 0.2 * w))
    c = mix(c, CLOTH_HI, smooth(0.55, 0.95, 0.9 * g + 0.1 * w) * 0.8)
    q = p * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0)
    d = sculpt.shorts_fn(p)
    t = sculpt.leg_axis(q)
    cuff = (t > -0.0215) & (d > 0.0015)
    c = mix(c, mix(C(92, 70, 56), C(132, 106, 84), smooth(0.2, 0.8, g)), cuff * 0.40)
    line = np.where(cuff, np.abs(t + 0.0200), np.abs(t + 0.0245))
    c = mix(c, CLOTH_LO * 0.55, smooth(0.0032, 0.0010, line) * 0.8)
    for off in (-0.0135, 0.0050):                                                                  # the cuff's stitching
        s = (np.abs(t - off) < 0.0010) & cuff & (np.sin(np.arctan2(q[:, 1] + 0.01, q[:, 0] - 0.108) * 70) > -0.1)
        c = mix(c, C(160, 132, 104), s * 0.16)
    fray = smooth(0.0060, 0.0125, t + 0.004 * (noise(p * 160, 5) - 0.5)) * cuff
    c = mix(c, C(138, 112, 90), fray * 0.6)
    # fly: a double row of stitches and the seams that meet under it
    x = p[:, 0] - 0.004
    fr = p[:, 1] < -0.04
    sm = np.where(fr, np.minimum(np.abs(np.abs(x) - 0.0150), np.where(p[:, 2] < 0.322, np.abs(x), 9)), np.where(p[:, 1] > 0.04, np.abs(p[:, 0]), 9))
    side = np.abs(np.arctan2(p[:, 1] + 0.004, np.abs(p[:, 0]) - 0.05)) * 0.1
    pocket = np.where(fr, np.abs(np.abs(p[:, 0]) - 0.092 - 0.55 * (0.400 - p[:, 2])) + 9 * (p[:, 2] < 0.345), 9)
    sm = np.minimum.reduce([sm, side + 9 * (p[:, 2] < 0.27), pocket])
    c = mix(c, CLOTH_LO * 0.50, smooth(0.0022, 0.0008, sm) * ~cuff * 0.9)
    s = np.where(fr, np.minimum(np.abs(np.abs(x) - 0.0115), np.abs(np.abs(x) - 0.0082)) + 9 * (p[:, 2] < 0.324), 9)
    s = np.minimum(s, np.abs(sm - 0.0045))
    dash = np.sin((p[:, 2] + p[:, 0] * 0.5) * 1000) > -0.25
    c = mix(c, C(166, 142, 106), ((s < 0.0009) & dash & ~cuff) * 0.35)
    # worn pale over the thighs, dark in the folds; its edges round the rips bleached
    c = mix(c, CLOTH_HI, smooth(0.5, 0.95, -n[:, 1]) * smooth(0.36, 0.30, p[:, 2]) * 0.22)
    rp = np.minimum(np.linalg.norm((p - sculpt.RIP), axis=1) / 0.043, np.linalg.norm((p - sculpt.RIP2) / A(1, 1, 0.5), axis=1) / 0.026)
    c = mix(c, C(160, 138, 108), smooth(1.12, 0.90, rp) * (p[:, 0] > 0) * 0.45)
    inn = d < -0.0065
    c = np.where(inn[:, None], C(38, 28, 22) * 1.0, c)
    return c, g * 0.0016 - 0.0010 * smooth(0.0024, 0.0006, sm), np.full(len(p), 0.92), np.zeros(len(p))


def wrap(p, n):
    q = p * np.where(p[:, :1] < 0, A(-1, 1, 1), 1.0)
    ax = norm(WRIST - ELBOW)
    F = frame(ax, (0, 1, 0))
    v = q - ELBOW
    t, a = v @ ax, np.arctan2(v @ F[:, 1], v @ F[:, 0])
    g = fbm(np.stack([a * 1.6, t * 120, 0 * t + p[:, 0].clip(-.01, .01) * 300], 1), 51, 3)
    c = mix(C(216, 42, 114), C(236, 62, 138), smooth(0.2, 0.65, g))
    c = mix(c, C(248, 92, 158), smooth(0.66, 0.95, g) * 0.5)
    c = mix(c, C(252, 104, 164), smooth(0.25, 0.95, n[:, 2]) * 0.30)
    th = np.sin(t * 1500 + 0.8 * np.sin(a * 6)) * 0.5 + 0.5
    c = mix(c, C(180, 22, 88), (th > 0.93) * 0.22)
    sc = smooth(0.80, 0.86, noise(np.stack([a * 5, t * 200, 0 * t], 1), 55))
    c = mix(c, C(255, 150, 194), sc * 0.18)
    return c, g * 0.0014 + th * 0.0002, np.full(len(p), 0.66), np.zeros(len(p))


def plaster(p, n):
    g = noise(p * 260, 3)
    c = mix(C(224, 44, 118), C(236, 60, 134), smooth(0.2, 0.8, g))
    c = mix(c, C(255, 142, 188), smooth(0.4, 1.0, n[:, 2]) * 0.35)
    return c, g * 0.0003, np.full(len(p), 0.45), np.zeros(len(p))


def honey(p, n):
    g = fbm(p * 60, 61, 3)
    c = mix(C(150, 82, 14), C(224, 146, 34), smooth(0.2, 0.7, g * 0.6 + 0.4 * (n[:, 2] * 0.5 + 0.5)))
    c = mix(c, C(255, 204, 92), smooth(0.35, 0.95, n[:, 2]) * 0.55)
    c = mix(c, C(255, 226, 140), smooth(0.80, 0.97, n @ norm(A(-0.5, -0.8, 0.5))) * 0.6)
    drop = smooth(0.352, 0.330, off_jar(p)[:, 2])
    c = mix(c, C(248, 178, 42), drop * 0.65)
    return c, 0 * g, np.full(len(p), 0.16), np.zeros(len(p))


def wood(p, n):
    ax = norm(JAR_AXIS)
    p = off_jar(p)
    t = (p - JAR) @ ax
    g = fbm(np.stack([p[:, 0] * 300, p[:, 1] * 300, t * 26], 1), 65, 2)
    c = mix(C(116, 62, 22), C(190, 118, 48), smooth(0.2, 0.8, g))
    c = mix(c, C(214, 142, 60), smooth(0.4, 0.9, -n[:, 1]) * 0.35)
    c = mix(c, C(222, 146, 34), smooth(0.050, 0.034, t) * 0.8)
    return c, g * 0.0006, np.full(len(p), 0.42), np.zeros(len(p))


def flat(c, var=0.16, rough=0.6, metal=0.0, scale=45, bump=0.0006, scratch=0.0):
    def fn(p, n):
        g = fbm(p * scale, 71, 3)
        col = mix(c * (1 - var), np.minimum(1, c * (1 + var)), smooth(0.25, 0.8, g))
        col = mix(col, np.minimum(1, c * 1.45 + 0.06), smooth(0.45, 0.95, n[:, 2]) * 0.6 * (metal > 0))       # (light from above, painted in)
        col = mix(col, c * 0.55, smooth(-0.1, -0.8, n[:, 2]) * 0.6 * (metal > 0))
        if scratch:
            col = mix(col, np.minimum(1, c * 1.5 + 0.08), smooth(0.70, 0.76, noise(p * np.array([160, 160, 300]), 8)) * scratch)
        return col, g * bump, np.full(len(p), rough), np.full(len(p), metal)
    return fn


def tuft(on):
    """Loose locks of the coat: dark at the root, catching plum and light toward the point (on: the skin they grow from)."""
    def fn(p, n):
        q = off_head(p) if on == 'head' else off_hand(p)
        st, cl, _ = fur(q)
        c = coat(q, n, st, cl)
        k = smooth(0.35, 0.85, cl * 0.5 + 0.5 * noise(q * 40, 91))
        c = mix(c, FUR_HI * 1.05, smooth(0.0, 0.9, n[:, 2]) * 0.35)
        c = mix(c, PLUM, k * (0.42 if on == 'head' else 0.30))
        return c, (st - 0.5) * 0.0008, np.full(len(p), 0.84), np.zeros(len(p))
    return fn


PAINT = {'tuft': tuft('body'), 'ruff': tuft('head'), 'head': head, 'body': body, 'hair': hair, 'claw': claw, 'eyes': eyes, 'lids': flat(C(36, 25, 30), 0.2, 0.7), 'teeth': flat(C(252, 243, 230), 0.07, 0.22, 0, 90, 0.0002),
         'plaster': plaster, 'jacket': jacket, 'leather': collar, 'trim': flat(C(72, 58, 58), 0.30, 0.38, 0, 80, 0.0004, 0.35), 'metal': flat(C(176, 162, 160), 0.18, 0.28, 0.35, 90, 0.0002, 0.4),
         'zip': flat(C(170, 148, 132), 0.22, 0.32, 0.35, 120, 0.0002, 0.4), 'belt': leather(C(50, 42, 42), 0.7), 'buckle': flat(C(150, 138, 134), 0.2, 0.28, 0.45, 80, 0.0002, 0.5),
         'honey': honey, 'wood': wood, 'wrap': wrap, 'shorts': shorts}
for _k, _c in dict(tuft=C(80, 56, 70), ruff=C(80, 56, 70), head=FUR, body=FUR, hair=WHITE, claw=C(240, 210, 226), eyes=WHITE_HI, lids=FUR_LO, teeth=WHITE, plaster=PINK, jacket=BLACK, leather=BLACK, trim=C(72, 58, 58), metal=C(176, 162, 160), zip=C(170, 148, 132),
                   belt=C(40, 32, 32), buckle=C(150, 138, 134), honey=C(224, 146, 34), wood=C(150, 86, 32), wrap=PINK, shorts=CLOTH, glow=C(255, 60, 150)).items():
    FLAT[_k] = _c
