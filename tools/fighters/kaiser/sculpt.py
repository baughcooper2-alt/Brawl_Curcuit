"""Kaiser's meshes: each part is (name, painter, vertices, faces, weight rule)."""
import numpy as np
from anatomy import *
from sdf import *
from solid import Hard, around

TAU = 2 * np.pi
NOSE, NOSE_R = (0, -0.217, 0.793), (0.0320, 0.0220, 0.0235)
MOUTH = [(0.0, -0.222, 0.757), (0.018, -0.214, 0.750), (0.040, -0.186, 0.7465), (0.052, -0.150, 0.7460), (0.059, -0.114, 0.741), (0.064, -0.090, 0.728)]
SIDES = ((1, A(1, 1, 1)), (-1, MIRROR))


# =====================================================================================================================
# Body
# =====================================================================================================================
def torso_shapes():
    return [(ell((0, 0.004, 0.600), (0.128, 0.094, 0.098)), 0),
            (ell((0, 0.000, 0.505), (0.104, 0.082, 0.090)), 0.05),
            (ell((0, 0.006, 0.415), (0.116, 0.086, 0.062)), 0.05)]


def body():
    f = Field((-0.46, -0.27, 0.05), (0.46, 0.34, 1.13), 0.0040)
    for s, k in torso_shapes():
        f.add(s, k)
    f.add(cone((0, 0.020, 0.655), (0, 0.004, 0.760), 0.070, 0.066), 0.03)
    for sx, m in SIDES:
        a = lambda p: tuple(np.asarray(p) * m)
        f.add(cone(a((0.035, 0.022, 0.700)), a((0.145, 0.014, 0.672)), 0.040, 0.040), 0.03)
        # legs
        f.add(cone(a(HIP + A(0.004, 0, -0.005)), a(KNEE), 0.079, 0.055), 0.022)
        f.add(ell(a((0.092, -0.020, 0.310)), (0.066, 0.066, 0.082)), 0.03)     # quads
        f.add(ell(a((0.084, 0.034, 0.335)), (0.062, 0.058, 0.070)), 0.03)      # glutes
        f.add(ell(a(KNEE + A(0.002, -0.010, 0.006)), (0.054, 0.052, 0.048)), 0.02)
        f.add(cone(a(KNEE), a(ANKLE + A(0, 0, 0.03)), 0.053, 0.044), 0.02)
        f.add(ell(a((0.092, 0.018, 0.180)), (0.052, 0.050, 0.050)), 0.02)      # calves
        for i, (x, y, z, dx, dy, dz) in enumerate([(0.134, 0.012, 0.250, 0.022, 0.018, -0.052), (0.120, 0.042, 0.240, 0.010, 0.030, -0.052),
                                                   (0.090, 0.052, 0.232, 0.000, 0.030, -0.050), (0.056, 0.034, 0.240, -0.006, 0.026, -0.048),
                                                   (0.138, -0.022, 0.240, 0.018, -0.002, -0.048)]):
            f.add(spike(a((x, y, z)), a((x + dx, y + dy, z + dz)), 0.022), 0.022)  # tufts over the knee
        # arms
        f.add(ell(a(SHOULDER + A(0.004, 0, 0.004)), (0.070, 0.068, 0.066)), 0.026)
        f.add(cone(a(SHOULDER), a(ELBOW), 0.056, 0.047), 0.02)
        f.add(ell(a((SHOULDER + ELBOW) / 2 + A(0.0, -0.016, 0.004)), (0.052, 0.050, 0.058)), 0.02)   # biceps
        f.add(ell(a((SHOULDER + ELBOW) / 2 + A(0.010, 0.020, 0.0)), (0.048, 0.044, 0.062)), 0.02)    # triceps
        f.add(cone(a(ELBOW), a(ELBOW + ARM * 0.055), 0.048, 0.058), 0.02)
        f.add(cone(a(ELBOW + ARM * 0.055), a(WRIST), 0.058, 0.040), 0.02)
        for j, (al, back, out, r, ln) in enumerate([(-0.012, 0.030, 0.010, 0.030, 0.062), (0.020, 0.038, 0.000, 0.030, 0.064), (0.052, 0.036, -0.012, 0.027, 0.058),
                                                    (0.004, 0.016, 0.034, 0.028, 0.056), (0.040, 0.014, 0.036, 0.026, 0.052), (0.078, 0.028, 0.012, 0.022, 0.046)]):
            o = ELBOW + ARM * al + A(0, back, 0) - PALM * out
            d = A(0, 0.62 * back / 0.038, 0) - PALM * (out / 0.036 * 0.55) + ARM * 0.62
            f.add(spike(a(o), a(o + d / np.linalg.norm(d) * ln), r), 0.022)         # the elbow's fur
        # hands (their backs and the fingers' lower halves are his gloves: a little thicker)
        R = np.stack([FWD, PALM, ARM], 1) * m[:, None]
        f.add(box(a(WRIST + ARM * 0.042 + PALM * 0.002), (0.056, 0.032, 0.046), 0.028, R), 0.018)
        f.add(box(a(WRIST + ARM * 0.050 - PALM * 0.017), (0.047, 0.020, 0.034), 0.015, R), 0.010)     # knuckle guard
        for n, (_, _, r, _) in FINGERS.items():
            k, j, t = finger(n)
            f.add(ell(a(k - PALM * 0.004), (r * 1.18,) * 3), 0.008)
            f.add(cone(a(k), a(k + (j - k) * 0.86), r * 1.12, r * 1.10), 0.004)
            f.add(cone(a(j), a(t - (t - j) * 0.35), r * 0.98, r * 0.90), 0.0015)
        f.add(cone(a(THUMB[0]), a(THUMB[1]), 0.0265, 0.0232), 0.010)
        f.add(cone(a(THUMB[1]), a(THUMB[2] - (THUMB[2] - THUMB[1]) * 0.3), 0.0210, 0.0185), 0.002)
    # tail: a full brush
    for i, (r0, r1) in enumerate([(0.028, 0.040), (0.042, 0.052), (0.052, 0.046), (0.046, 0.012)]):
        f.add(cone(TAIL[i], TAIL[i + 1], r0, r1), 0.02)
    for i, (t, ang, r) in enumerate([(1.0, 0.6, .026), (1.2, 2.4, .026), (1.6, 1.5, .030), (1.9, 0.2, .030), (2.0, 3.0, .030), (2.3, 1.5, .030),
                                     (2.6, 0.5, .028), (2.7, 2.6, .028), (3.0, 1.5, .028), (2.4, -1.4, .030), (3.0, -1.2, .026), (3.3, 0.6, .022), (3.4, 2.4, .022)]):
        i0 = min(3, int(t))
        c = TAIL[i0] + (TAIL[i0 + 1] - TAIL[i0]) * (t - i0)
        d = norm(TAIL[i0 + 1] - TAIL[i0])
        up = norm(np.cross(d, (1, 0, 0)))
        o = np.array([1, 0, 0]) * np.cos(ang) + (up if up[1] > 0 else -up) * np.sin(ang)
        f.add(spike(c + o * 0.020, c + o * 0.056 + d * 0.056, r), 0.018)
    head(f)
    return f


def ear_shape(m, grow=1.0, fwd=0.0):
    base, tip = EAR[0] * m, EAR[2] * m
    d = tip - base
    L = np.linalg.norm(d)
    z = d / L
    face = norm(A(0.42 * m[0], -1, 0.05) - z * np.dot(A(0.42 * m[0], -1, 0.05), z))   # its cup looks ahead and a little out
    x = np.cross(face, z)
    R = np.stack([x, face, z], 1).astype(np.float32)
    b = (base + face * fwd).astype(np.float32)

    def fn(p):
        q = (p - b) @ R
        t = np.clip(q[:, 2] / L, -0.25, 1)
        w = 0.050 * grow * np.power(np.clip(1 - np.maximum(t, 0) ** 1.7, 0, 1), 0.85) * (1 - 0.15 * np.clip(-t * 4, 0, 1)) + 0.0025
        th = 0.017 * (1 - 0.55 * np.maximum(t, 0)) * grow
        y = q[:, 1] - 7.0 * q[:, 0] ** 2          # curled back at the edges into a cup
        k = np.sqrt((q[:, 0] / w) ** 2 + (y / th) ** 2)
        d2 = (k - 1) * np.minimum(w, th)
        return np.maximum(d2, np.abs(q[:, 2] - L * 0.375) - L * 0.625)
    e = A(0.07, 0.05, 0.03)
    return Shape(fn, np.minimum(base, tip) - e, np.maximum(base, tip) + e)


def head(f):
    f.add(ell((0, 0.008, 0.838), (0.103, 0.103, 0.100)), 0.02)
    f.add(cone((0, -0.060, 0.785), (0, -0.176, 0.770), 0.058, 0.042), 0.035)       # muzzle
    f.add(cone((0, -0.080, 0.808), (0, -0.196, 0.787), 0.033, 0.026), 0.022)       # its bridge
    f.add(cone((0, -0.040, 0.752), (0, -0.156, 0.741), 0.044, 0.029), 0.012)       # lower jaw
    for sx, m in SIDES:
        a = lambda p: tuple(np.asarray(p) * m)
        f.add(ell(a((0.058, -0.030, 0.790)), (0.054, 0.060, 0.052)), 0.03)         # cheeks
        f.add(ell(a((0.024, -0.164, 0.764)), (0.029, 0.044, 0.027)), 0.012)        # flews
        f.add(cone(a((0.020, -0.092, 0.853)), a((0.074, -0.070, 0.872)), 0.019, 0.017), 0.02)  # brow ridge
        f.cut(ell(a(EYE + A(0.002, -0.026, 0.000)), (0.028, 0.022, 0.022)), 0.014) # eye sockets
        for p0, d, r, ln in [((0.088, -0.018, 0.800), (0.62, 0.45, -0.55), 0.024, 0.060), ((0.082, -0.012, 0.772), (0.50, 0.40, -0.78), 0.024, 0.058),
                             ((0.066, -0.014, 0.752), (0.30, 0.25, -0.92), 0.022, 0.050), ((0.094, 0.020, 0.812), (0.55, 0.70, -0.45), 0.024, 0.056),
                             ((0.080, 0.045, 0.785), (0.35, 0.70, -0.62), 0.026, 0.056)]:
            f.add(spike(a(p0), a(A(*p0) + norm(d) * ln), r), 0.018)                # cheek ruff
        f.add(ear_shape(m), 0.012)
        f.cut(ear_shape(m, 0.80, 0.0150), 0.004)
    for x, z in ((0, 0.700), (0.045, 0.705), (-0.045, 0.705)):
        f.add(spike((x, 0.055, z + 0.05), (x * 1.3, 0.100, z - 0.01), 0.030), 0.02)   # nape
    # mouth: a line back from under the nose, turned down at the corners (his scowl)
    pts = MOUTH
    for sx in (1, -1):
        for p, q in zip(pts, pts[1:]):
            f.cut(cone((p[0] * sx, p[1], p[2]), (q[0] * sx, q[1], q[2]), 0.0062, 0.0062), 0.004)
    f.add(ell(NOSE, NOSE_R), 0.004)                # nose
    for sx in (1, -1):
        f.cut(ell((0.0160 * sx, -0.2370, 0.788), (0.0070, 0.0090, 0.0060)), 0.004)


# =====================================================================================================================
# Clothing sculpted over the body
# =====================================================================================================================
def torso_fn(p):
    d = None
    for s, k in torso_shapes():
        v = s(p)
        d = v if d is None else smin(d, v, k)
    return d


def vest_fn(p):
    """The plate carrier: the torso a finger thicker, squared off front and back, open at the neck and arms."""
    p = np.asarray(p, np.float32)
    d = torso_fn(p) - 0.022
    d = smin(d, box((0, -0.062, 0.560), (0.098, 0.050, 0.098), 0.030)(p), 0.03)        # front plate
    d = smin(d, box((0, 0.070, 0.565), (0.098, 0.044, 0.105), 0.030)(p), 0.03)         # back plate
    for sx in (1, -1):                                                                 # shoulder straps
        d = smin(d, cone((0.080 * sx, -0.070, 0.640), (0.086 * sx, 0.010, 0.722), 0.030, 0.024)(p), 0.02)
        d = smin(d, cone((0.086 * sx, 0.010, 0.722), (0.080 * sx, 0.075, 0.645), 0.024, 0.030)(p), 0.02)
    d = smax(d, 0.452 - p[:, 2], 0.008)                                                # hem
    neck = cone((0, -0.045, 0.745), (0, 0.010, 0.690), 0.074, 0.064)(p)
    d = smax(d, -neck, 0.008)
    for sx in (1, -1):
        arm = cone(SHOULDER * A(sx, 1, 1) + A(0.006 * sx, 0, -0.012), SHOULDER * A(sx, 1, 1) + A(0.10 * sx, 0, -0.06), 0.071, 0.090)(p)
        d = smax(d, -arm, 0.008)
    return d


def vest():
    f = Field((-0.19, -0.17, 0.43), (0.19, 0.17, 0.78), 0.0045)
    f.keep(lambda p: 0 * p[:, 0] - FAR)
    f.d[:] = FAR
    whole = Shape(vest_fn, f.lo, f.lo + f.vox * (f.n - 1))
    f._op(whole, lambda a, b: b, 0)
    for z in (0.468, 0.636):                         # piping round the hem and across the chest
        f.cut(Shape(lambda p, z=z: np.maximum(np.abs(vest_fn(p)) - 0.0022, np.abs(p[:, 2] - z) - 0.0018), f.lo, f.lo + f.vox * (f.n - 1)), 0.002)
    return f


def helmet_fn(p, grow=0.0):
    p = np.asarray(p, np.float32)
    d = ell((0, 0.012, 0.852), (0.126 + grow, 0.134 + grow, 0.116 + grow))(p)
    # its edge: high over the brow, down over the sides and nape
    edge = 0.866 - 0.062 * smooth(-0.085, -0.010, p[:, 1]) - 0.012 * smooth(0.02, 0.10, p[:, 1])
    return smax(d, edge - p[:, 2], 0.006)


def helmet():
    f = Field((-0.16, -0.16, 0.77), (0.16, 0.18, 0.99), 0.0042)
    dom = (f.lo, f.lo + f.vox * (f.n - 1))
    f._op(Shape(helmet_fn, *dom), lambda a, b: b, 0)
    # rim, a raised crown panel, a band and the side rails
    f.add(Shape(lambda p: np.maximum(np.abs(helmet_fn(p)) - 0.0050, helmet_fn(p + V(0, 0, -0.012)) * -1 - 0.0), *dom), 0.003)
    f.add(Shape(lambda p: smax(helmet_fn(p, 0.0065), np.maximum(np.abs(p[:, 0]) - 0.030, 0.884 - p[:, 2]), 0.005), *dom), 0.003)
    f.add(Shape(lambda p: smax(helmet_fn(p, 0.0055), np.abs(p[:, 2] - 0.884 + 0.25 * np.maximum(p[:, 1], 0)) - 0.0105, 0.005), *dom), 0.003)
    for sx, m in SIDES:
        f.add(box((0.127 * sx, 0.020, 0.846), (0.0105, 0.046, 0.022), 0.008), 0.004)
        f.add(cone((0.128 * sx, -0.034, 0.856), (0.143 * sx, -0.034, 0.856), 0.0165, 0.0150), 0.002)
        f.add(cone((0.128 * sx, 0.052, 0.844), (0.142 * sx, 0.052, 0.844), 0.0135, 0.0125), 0.002)
        f.cut(ear_shape(m, 1.06), 0.004)
    f.add(box((0, -0.126, 0.905), (0.024, 0.0135, 0.024), 0.006, frame((0, 0.32, 1))), 0.003)        # the goggles' shroud
    f.add(box((0, 0.142, 0.862), (0.034, 0.014, 0.026), 0.008), 0.003)          # battery box
    return f


def boots():
    f = Field((-0.20, -0.20, -0.006), (0.20, 0.12, 0.21), 0.0040)
    for sx, m in SIDES:
        a = lambda p: tuple(np.asarray(p) * m)
        f.add(cone(a((0.092, 0.012, 0.050)), a((0.091, 0.008, 0.160)), 0.056, 0.061), 0)
        f.add(ell(a((0.094, 0.020, 0.052)), (0.056, 0.066, 0.052)), 0.02)
        f.add(cone(a((0.096, -0.030, 0.055)), a((0.099, -0.088, 0.046)), 0.054, 0.050), 0.03)
        f.add(ell(a((0.100, -0.100, 0.046)), (0.062, 0.064, 0.048)), 0.012)       # toe cap
        f.cut(cone(a((0.091, 0.008, 0.166)), a((0.091, 0.008, 0.24)), 0.052, 0.054), 0.006)
    f.keep(lambda p: 0.018 - p[:, 2], 0.004)
    for sx, m in SIDES:
        a = lambda p: tuple(np.asarray(p) * m)

        def sole(p, m=m):
            q = p * m.astype(np.float32)
            t = np.clip((0.055 - q[:, 1]) / 0.175, 0, 1)
            c = np.stack([0.093 + 0.008 * t, 0.040 - 0.146 * t], 1)
            d = np.linalg.norm(q[:, :2] - c, axis=1) - (0.054 + 0.014 * t - 0.007 * np.exp(-((t - 0.42) / 0.16) ** 2))
            return smax(d, np.abs(q[:, 2] - 0.0135) - 0.0135, 0.004)
        dom = (A(0.02, -0.19, 0), A(0.18, 0.12, 0.03)) if sx > 0 else (A(-0.18, -0.19, 0), A(-0.02, 0.12, 0.03))
        f.add(Shape(sole, *dom), 0)
        for y in (-0.135, -0.105, -0.075, -0.045, 0.005, 0.035, 0.065):           # treads
            for x in (0.030, 0.165):
                f.cut(box(a((x + 0.004, y, 0.0)), (0.014, 0.0055, 0.012), 0.002), 0.001)
    return f


# =====================================================================================================================
# Hard parts (bevelled boxes, tubes, straps)
# =====================================================================================================================
def pouch(h, c, half, R):
    """An ammo pouch: body, flap, tab."""
    h.bevel_box(c, half, R, 0.007)
    up, out = R[:, 2], -R[:, 1]
    h.bevel_box(c + up * half[2] * 0.62 + out * half[1] * 0.42, (half[0] * 1.06, half[1] * 0.78, half[2] * 0.46), R, 0.007)


def parts():
    """[(name, painter, verts, faces, target triangles or None, weights)]; weights: 'body', 'near' (copied from the body) or a bone."""
    out = []

    def field(name, painter, f, tris, w):
        v, q = f.mesh()
        out.append((name, painter, v, q.tolist(), tris, w))

    def hard(name, painter, h, w):
        v, q = h.out()
        out.append((name, painter, v, q, None, w))

    field('body', 'body', body(), 23000, 'body')
    field('vest', 'vest', vest(), 4200, 'near')
    field('helmet', 'helmet', helmet(), 5200, 'head')
    field('boots', 'boots', boots(), 5200, 'boots')

    # eyes, lids and brows -------------------------------------------------------------------------------------------
    h, lids, br = Hard(), Hard(), Hard()
    for sx, m in SIDES:
        e = EYE * m
        R = frame(norm(A(0.16 * sx, -1, -0.02)))
        a = np.linspace(0, np.pi * 0.62, 9)
        h.tube([(0.0275 * np.sin(t), 0.0275 * np.cos(t)) for t in a], e, R, 20)
        # the upper lid: a shell over the eye's top, slanting down to the nose
        tilt = 0.40
        L = np.stack([norm(A(np.cos(tilt) * 1, 0, np.sin(tilt) * sx)), A(0, 1, 0), norm(A(-np.sin(tilt) * sx, 0, np.cos(tilt)))], 1)
        sh = []
        nu, nv = 13, 6
        for r in (0.0298, 0.0270):
            for i in range(nv):
                el = np.radians(16) + (np.radians(86) - np.radians(16)) * i / (nv - 1)
                for j in range(nu):
                    az = np.radians(-98) + np.radians(196) * j / (nu - 1)
                    sh.append((r * np.cos(el) * np.sin(az), -r * np.cos(el) * np.cos(az), r * np.sin(el)))
        N = nu * nv
        fc = []
        for i in range(nv - 1):
            for j in range(nu - 1):
                p = i * nu + j
                fc.append([p, p + 1, p + nu + 1, p + nu])
                fc.append([N + p + nu, N + p + nu + 1, N + p + 1, N + p])
        for j in range(nu - 1):
            fc.append([N + j, N + j + 1, j + 1, j])
        lids.put(np.array(sh) @ L.T + e, fc)
        # brow: a heavy wedge, low over the nose
        q = np.array([(0.012, -0.124, 0.838), (0.026, -0.1235, 0.846), (0.044, -0.119, 0.857), (0.062, -0.106, 0.866), (0.078, -0.086, 0.868)]) * m
        nr = np.array([(0.05, -1, 0.35), (0.15, -1, 0.35), (0.3, -1, 0.35), (0.6, -1, 0.35), (0.9, -0.8, 0.3)]) * m
        nr /= np.linalg.norm(nr, axis=1, keepdims=True)
        wd = np.array([0.0085, 0.0105, 0.0100, 0.0075, 0.0035])
        tan = np.gradient(q, axis=0)
        sd = np.cross(nr, tan)
        sd /= np.linalg.norm(sd, axis=1, keepdims=True)
        sd *= np.sign(sd[:, 2:3])
        rr = [(-1, -1.2), (-0.8, 0.5), (0, 1), (0.8, 0.5), (1, -1.2)]
        v = np.concatenate([q + sd * (b * wd)[:, None] + nr * (c * 0.0062) for b, c in rr])
        n = len(q)
        fc = [[k * n + i, k * n + i + 1, (k + 1) * n + i + 1, (k + 1) * n + i] for k in range(4) for i in range(n - 1)]
        fc += [[k * n for k in range(5)], [k * n + n - 1 for k in range(4, -1, -1)]]
        br.put(v, fc if sx < 0 else [t[::-1] for t in fc])
    hard('eyes', 'eyes', h, 'head')
    hard('lids', 'lids', lids, 'head')
    hard('brows', 'brows', br, 'head')

    # collar, chin strap ------------------------------------------------------------------------------------------------
    h = Hard()
    neck = lambda p: ell((0, 0.004, 0.715), (0.092, 0.090, 0.10))(p)
    for z, w, l, tl in ((0.706, 0.016, 0.004, 0.030), (0.728, 0.014, -0.002, 0.035)):
        p, g = around(neck, z, 28, l, tl)
        h.strap(p, g, w, 0.008, True)
    h.bevel_box((0.052, -0.082, 0.712), (0.012, 0.007, 0.020), frame((0, 0.1, 1), (1, 0.7, 0)), 0.003)
    hard('collar', 'fabric', h, 'near')
    h = Hard()
    for sx, m in SIDES:
        for path in ([(0.124, -0.030, 0.842), (0.117, -0.038, 0.812), (0.108, -0.046, 0.782), (0.092, -0.052, 0.752), (0.066, -0.060, 0.728), (0.034, -0.068, 0.714), (0, -0.071, 0.709)],
                     [(0.126, 0.040, 0.830), (0.121, 0.014, 0.802), (0.110, -0.016, 0.774), (0.099, -0.042, 0.762)]):
            q = np.array(path) * m
            c = np.array([0, 0.0, 0.80])
            nr = q - c
            nr[:, 2] *= 0.6
            nr[-1] = nr[-1] if abs(q[-1][0]) > 1e-6 else (0, -0.6, -0.8)
            nr /= np.linalg.norm(nr, axis=1, keepdims=True)
            h.strap(q[::sx], nr[::sx], 0.0072, 0.0036)
        h.bevel_box(A(0.099, -0.049, 0.762) * m, (0.011, 0.005, 0.012), frame((0.3 * sx, 0, 1), (0.55, 0.85 * sx, 0)), 0.003)
    hard('chinstrap', 'strap_dark', h, 'head')

    # goggles: three tubes on an arm --------------------------------------------------------------------------------------
    h, g, lens = Hard(), Hard(), Hard()
    for i, (x, r) in enumerate(((-0.057, 0.0285), (0, 0.0285), (0.057, 0.0285))):
        c = LENS_UP + A(x, 0.010 * abs(x) / 0.057, 0)
        R = frame(norm(A(x * 3.2, -1, 0)), (1, 0, 0))
        h.tube([(0, -0.034), (r * 0.66, -0.034), (r * 0.74, -0.030), (r * 0.74, -0.014), (r * 0.92, -0.008), (r * 0.92, 0.006), (r * 0.86, 0.008), (r * 0.86, 0.012),
                (r, 0.015), (r, 0.031), (r * 0.94, 0.034), (r * 0.80, 0.034), (r * 0.77, 0.026)], c, R, 20)
        lens.tube([(r * 0.79, 0.026), (r * 0.58, 0.0295), (r * 0.30, 0.0315), (0, 0.0320)], c, R, 20)
        g.tube([(r * 0.78, 0.0275), (r * 0.58, 0.0310), (r * 0.30, 0.0330), (0, 0.0335)], c, R, 16)
    hard('goggles', 'goggles', h, 'goggles')
    hard('lenses', 'lens', lens, 'goggles')
    hard('lens_glow', 'glow', g, 'goggles')
    h = Hard()
    h.bevel_box(LENS_UP + A(0, 0.006, 0.030), (0.052, 0.014, 0.0075), None, 0.003)       # bridge
    h.bevel_box(LENS_UP + A(0, 0.016, 0.043), (0.017, 0.022, 0.0085), None, 0.003)
    h.bevel_box(GOGGLE + A(0, -0.026, 0.020), (0.0115, 0.020, 0.015), None, 0.003)       # arm
    for sx in (1, -1):
        h.tube([(0, -0.004), (0.0085, -0.004), (0.0095, -0.002), (0.0095, 0.006), (0.0080, 0.008), (0, 0.008)], GOGGLE + A(0.0125 * sx, -0.026, 0.026), frame((sx, 0, 0), (0, 1, 0)), 12)
        h.bevel_box(LENS_UP + A(0.040 * sx, 0.012, 0.036), (0.012, 0.012, 0.006), None, 0.003)
    hard('goggle_mount', 'metal_dark', h, 'goggles')
    # the light they throw in recon: nested cones, tiny in the bind pose (the recon clips scale the bone up 100 times)
    h = Hard()
    o = LENS_UP + A(0, -0.022, 0)
    for i in range(9):
        k = 1 - i / 9
        ln, r0, n = 0.10 + 0.56 * k, 0.034 + 0.028 * k, 20
        r1 = r0 + ln * (0.06 + 0.13 * k)
        v = [(r * np.cos(TAU * i / n) * sq, -d, r * np.sin(TAU * i / n) * (1.0 if d else 0.42)) for d, r, sq in ((0, r0, 1.35), (ln, r1, 1.0)) for i in range(n)]
        h.put(np.array(v) * 0.01 + o, [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)])
    hard('beam', 'beam', h, 'goggle_beam')

    # vest webbing, pouches, patch ------------------------------------------------------------------------------------------
    h = Hard()
    for sx, m in SIDES:
        t = np.linspace(0, 1, 15)
        th = np.radians(-62 + 124 * t)
        q = np.stack([0.080 + 0 * t, 0.006 + 0.11 * np.sin(th), 0.625 + 0.115 * np.cos(th)], 1) * m
        p, g = project(vest_fn, q, 0.0008)
        h.strap(p[::sx], g[::sx], 0.0145, 0.0045)
        for k in (3, 5):
            h.bevel_box(p[k] + g[k] * 0.004, (0.019, 0.0045, 0.0055), frame(np.gradient(p, axis=0)[k], (1, 0, 0)), 0.002)
    for z in (0.500, 0.532):
        p, g = around(vest_fn, z, 40, 0.0005, 0, 0.22, (np.radians(48), np.radians(312)))
        h.strap(p, g, 0.0085, 0.0034)
    p, g = around(vest_fn, 0.600, 14, 0.0005, 0, 0.22, (np.radians(-42), np.radians(42)))
    h.strap(p, g, 0.0070, 0.0030)
    hard('webbing', 'webbing', h, 'near')
    h = Hard()
    h.bevel_box((0.040, -0.1165, 0.628), (0.030, 0.0050, 0.0200), frame((0, 0.16, 1), (1, 0.16, 0)), 0.003)
    hard('patch', 'patch', h, 'chest')
    for i, x in enumerate((0.068, 0, -0.068)):
        h = Hard()
        p, g = project(vest_fn, [(x, -0.16, 0.527)], 0)
        n = norm(A(g[0][0] * 0.75, -1, 0))
        R = frame((0, 0, 1), np.cross((0, 0, 1), -n))
        R = np.stack([np.cross(-n, A(0, 0, 1)), -n, A(0, 0, 1)], 1)
        pouch(h, p[0] + n * 0.013, (0.0300, 0.0165, 0.0480), R)
        hard(f'pouch_{i + 1}', 'pouch', h, f'pouch_{i + 1}')

    # belt and what hangs off it -------------------------------------------------------------------------------------------
    hipf = lambda p: smin(smin(torso_fn(p), cone(HIP, KNEE, 0.079, 0.055)(p), 0.022), cone(HIP * MIRROR, KNEE * MIRROR, 0.079, 0.055)(p), 0.022)
    h = Hard()
    p, g = around(hipf, 0.430, 36, 0.004)
    h.strap(p, g, 0.0185, 0.0085, True)
    for deg in (-52, -28, 28, 52, 110, 150, 210, 250):
        p, g = around(hipf, 0.430, 2, 0.0135, 0, 0.2, (np.radians(deg), np.radians(deg + 1)))
        h.bevel_box(p[0], (0.0095, 0.0040, 0.0220), np.stack([np.cross(-g[0], A(0, 0, 1)), -g[0], A(0, 0, 1)], 1), 0.002)
    hard('belt', 'leather', h, 'hips')
    h = Hard()
    p, g = around(hipf, 0.430, 2, 0.0165, 0, 0.2, (0, 0.01))
    c = p[0]
    for dx, dz, hx, hz in ((0, 0.0235, 0.033, 0.0055), (0, -0.0235, 0.033, 0.0055), (0.0285, 0, 0.0055, 0.029), (-0.0285, 0, 0.0055, 0.029), (0.004, 0, 0.0040, 0.020)):
        h.bevel_box(c + A(dx, 0 if hx != 0.004 else 0.001, dz), (hx, 0.0055, hz), None, 0.0025)
    hard('buckle', 'buckle', h, 'hips')
    h = Hard()
    R = np.stack([norm(A(0.28, 0.96, 0)), norm(A(0.96, -0.28, 0)), A(0, 0, 1)], 1)        # his right hip's pouch
    R = np.stack([np.cross(norm(A(0.96, 0.28, 0)), A(0, 0, 1)), norm(A(0.96, 0.28, 0)), A(0, 0, 1)], 1)
    pouch(h, A(-0.150, -0.040, 0.402), (0.034, 0.019, 0.040), R)
    hard('pouch_hip', 'pouch', h, 'pouch_hip')
    h = Hard()
    ax = norm(A(0.34, 0.42, 0.84))
    R = frame(ax, (1, 0, 0))
    o = A(0.146, -0.012, 0.418)
    r = 0.0165
    h.tube([(0, -0.012), (r * 0.9, -0.012), (r, -0.008), (r, 0.030), (r * 1.18, 0.032), (r * 1.18, 0.040), (r * 0.94, 0.042), (r * 0.94, 0.108), (r * 1.10, 0.110), (r * 1.10, 0.120),
            (r * 1.02, 0.125), (r * 0.7, 0.131), (0, 0.133)], o, R, 14)
    hard('baton', 'baton', h, 'baton')
    h = Hard()
    h.bevel_box(o + A(-0.004, 0.002, -0.006), (0.017, 0.026, 0.026), frame(ax, (1, 0, 0)), 0.005)
    h.bevel_box(o + A(0.004, -0.006, -0.050), (0.0150, 0.0240, 0.0300), frame(A(0.12, 0.05, 1), (1, 0, 0)), 0.005)
    h.bevel_box(o + A(0.018, -0.006, -0.046), (0.0050, 0.0180, 0.0210), frame(A(0.12, 0.05, 1), (1, 0, 0)), 0.003)
    hard('holster', 'metal_dark', h, 'baton')

    # wrist cuffs, boot straps ---------------------------------------------------------------------------------------------
    h = Hard()
    for sx, m in SIDES:
        c, ax = (WRIST - ARM * 0.006) * m, ARM * m
        for off, r, w in ((-0.016, 0.0515, 0.0125), (0.006, 0.0490, 0.0115)):
            a = np.linspace(0, TAU, 20, endpoint=False)
            R = frame(ax, (0, 1, 0))
            d = np.cos(a)[:, None] * R[:, 0] + np.sin(a)[:, None] * R[:, 1]
            h.strap(c + ax * off + d * r, d, w, 0.0065, True)
        h.bevel_box(c - PALM * m * 0.0555 + ax * -0.004 + A(0, -0.014, 0), (0.011, 0.0045, 0.019), np.stack([A(0, 1, 0), PALM * m, np.cross(A(0, 1, 0), PALM * m)], 1), 0.002)
    hard('cuffs', 'leather', h, 'cuffs')
    h = Hard()
    for sx, m in SIDES:
        for z, r, tilt, w in ((0.158, 0.0635, 0.0, 0.0125), (0.122, 0.0620, 0.06, 0.0100), (0.092, 0.0605, 0.14, 0.0095)):
            a = np.linspace(0, TAU, 22, endpoint=False)
            d = np.stack([np.cos(a), np.sin(a), 0 * a], 1)
            ex = 0.010 * np.maximum(0, -d[:, 1]) * (0.165 - z) / 0.06 * 1.2
            q = A(0.0915, 0.009, z) + d * (r + ex)[:, None] + np.stack([0 * a, 0 * a, tilt * d[:, 1] * r * 2.2], 1)
            h.strap(q * m if sx > 0 else (q * m)[::-1], d * m if sx > 0 else (d * m)[::-1], w, 0.0055, True)
            h.bevel_box((A(0.0915 + (r + 0.004) * 0.60, 0.009 - (r + 0.006) * 0.80, z - tilt * r * 1.7)) * m, (0.012, 0.0045, w * 1.1), frame((0, 0, 1), A(0.8, 0.6 * sx, 0)), 0.002)
        q = np.array([(0.097, -0.052, 0.103), (0.098, -0.070, 0.0985), (0.099, -0.086, 0.094)])
    hard('boot_straps', 'boot_strap', h, 'boots')
    return out
