"""Cairn's shell, as a map: every place on the dome has a pair of numbers (u, v: radians from the middle of his back, u to his left, v up
over the top to the front lip) and a height off it. The plates, their growth ridges, the split and its cracks are all drawn on that map,
once, for the sculpt and the paint alike.

Places are read off handoff/cairn/cairn-turnaround.jpg: back(px, py) and side(px, py) take the pixels of a view as cropped to 1084 x 1100
(back, front) or 940 x 1100 (side)."""
import functools

import numpy as np

from anatomy import A, unit
from sdf import Field, fbm, noise, smax, smin, smooth

C0 = A(0, -0.030, 0.620)
RX, RY, RU, RD = 0.362, 0.366, 0.360, 0.445
POLE = unit(A(0, 0.79, 0.61))
UP = A(0, -POLE[2], POLE[1])
K = 0.375                                # metres a radian
THICK, BAND = 0.030, 0.060               # how thick it is, how wide its rim plates are


def _rad(dz):
    R = np.empty((len(dz), 3))
    R[:, 0], R[:, 1], R[:, 2] = RX, RY, np.where(dz >= 0, RU, RD)
    return R


def chart(p):
    q = np.asarray(p, float) - C0
    s = q / _rad(q[:, 2])
    n = np.maximum(1e-6, np.linalg.norm(s, axis=1))
    d = s / n[:, None]
    rho = np.arccos(np.clip(d @ POLE, -1, 1))
    a, b = d[:, 0], d @ UP
    k = np.maximum(1e-9, np.hypot(a, b))
    return rho * a / k, rho * b / k, np.linalg.norm(q, axis=1) * (1 - 1 / n)


def place(u, v, h=0.0):
    u, v = np.atleast_1d(np.asarray(u, float)), np.atleast_1d(np.asarray(v, float))
    rho = np.maximum(1e-9, np.hypot(u, v))
    d = np.cos(rho)[:, None] * POLE + (np.sin(rho) / rho)[:, None] * (u[:, None] * A(1, 0, 0) + v[:, None] * UP)
    q = d * _rad(d[:, 2])
    return C0 + q * (1 + np.broadcast_to(h, u.shape) / np.linalg.norm(q, axis=1))[:, None]


def _on(p):
    u, v, _ = chart(np.array([p]))
    return float(u[0]), float(v[0])


PX = 0.001058


def back(px, py):
    x, z = (538 - px) * PX, (1055 - py) * PX
    rz = RU if z >= C0[2] else RD
    return _on(A(x, C0[1] + RY * np.sqrt(max(0.0, 1 - ((z - C0[2]) / rz) ** 2 - (x / RX) ** 2)), z))


def side(px, py):
    y, z = (px - 560) * PX, (1068 - py) * PX
    rz = RU if z >= C0[2] else RD
    return _on(A(RX * np.sqrt(max(0.0, 1 - ((z - C0[2]) / rz) ** 2 - ((y - C0[1]) / RY) ** 2)), y, z))


# --- the rim ----------------------------------------------------------------------------------------------------------
_RIM = np.array([(0, -.290, .902), (.055, -.286, .899), (.104, -.262, .884), (.178, -.200, .840), (.254, -.112, .790), (.320, -.028, .748), (.359, .024, .690), (.371, .058, .605), (.367, .082, .510), (.342, .106, .418),
                 (.290, .150, .340), (.205, .206, .280), (.105, .246, .244), (0, .260, .234)])
_ru, _rv, _rh = chart(_RIM)
_ra, _rr = np.arctan2(_ru, _rv), np.hypot(_ru, _rv)
_o = np.argsort(_ra)
_ra, _rr, _rh = _ra[_o], _rr[_o], _rh[_o]
_fa = np.linspace(0, np.pi, 721)
_fr = np.convolve(np.pad(np.interp(_fa, _ra, _rr), 30, 'reflect'), np.hanning(61) / np.hanning(61).sum(), 'valid')
_fh = np.convolve(np.pad(np.interp(_fa, _ra, _rh), 30, 'reflect'), np.hanning(61) / np.hanning(61).sum(), 'valid')
_fp = place(_fr * np.sin(_fa), _fr * np.cos(_fa), _fh)
_fs = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(_fp, axis=0), axis=1))])
HALF = _fs[-1]
# the seams between the rim's plates, metres along it from the middle of the front (each side alike)
SEAMS = np.array([.074, .160, .262, .368, .474, .578, .680, .780, .878, .974])
SEAMS = SEAMS * (HALF - .108) / .974


def rim(u, v):
    """Metres in from the rim's edge, metres along it from the front (either side), how far the rim flares off the dome there."""
    a, r = np.abs(np.arctan2(u, v)), np.hypot(u, v)
    return (np.interp(a, _fa, _fr) - r) * K, np.interp(a, _fa, _fs), np.interp(a, _fa, _fh)


# --- the plates -------------------------------------------------------------------------------------------------------
_c = [(0, -.150, .970), (0, .095, .975), (0, .240, .835), (0, .333, .630), (0, .300, .405)]          # the five down the middle, front to tail
_d = [(.255, -.060, .870), (.225, .120, .855), (.290, .175, .690), (.215, .225, .475)]               # four down each side
CELLS = np.array([_on(A(*p)) for p in _c] + [_on(A(*p)) for p in _d] + [_on(A(-p[0], p[1], p[2])) for p in _d])
NINE = _on(A(0, .32, .388))                                                                          # where the 09 goes


def plates(u, v):
    """The plate a place is on, and metres to that plate's edge (the plates of the rim apart)."""
    q = np.stack([u, v], 1)
    d2 = ((q[:, None] - CELLS[None]) ** 2).sum(2)
    i = d2.argmin(1)
    ci = CELLS[i]
    gap = np.linalg.norm(CELLS[None] - ci[:, None], axis=2)
    e = np.where(gap > 1e-6, (d2 - d2[np.arange(len(q)), i][:, None]) / np.maximum(1e-6, 2 * gap), 9.0)
    return i, e.min(1) * K


def poly(u, v, P):
    """Metres outside a closed outline on the map (inside: less than 0)."""
    P = np.asarray(P, float)
    d, ins = np.full(len(u), 9.0), np.zeros(len(u), bool)
    for (ax, ay), (bx, by) in zip(P, np.roll(P, -1, 0)):
        t = np.clip(((u - ax) * (bx - ax) + (v - ay) * (by - ay)) / max(1e-12, (bx - ax) ** 2 + (by - ay) ** 2), 0, 1)
        d = np.minimum(d, np.hypot(u - ax - t * (bx - ax), v - ay - t * (by - ay)))
        c = (ay > v) != (by > v)
        ins ^= c & (u < (bx - ax) * (v - ay) / np.where(by == ay, 1e-12, by - ay) + ax)
    return np.where(ins, -d, d) * K


def line(u, v, P, W):
    """How far inside a crack a place is (metres, less than 0 outside), and the crack's half width there."""
    best, wide = np.full(len(u), -9.0), np.zeros(len(u))
    for (a, b), (wa, wb) in zip(zip(P, P[1:]), zip(W, W[1:])):
        ab = np.subtract(b, a)
        t = np.clip(((u - a[0]) * ab[0] + (v - a[1]) * ab[1]) / max(1e-12, ab @ ab), 0, 1)
        w = wa + (wb - wa) * t
        k = w - np.hypot(u - a[0] - t * ab[0], v - a[1] - t * ab[1]) * K
        wide = np.where(k > best, w, wide)
        best = np.maximum(best, k)
    return best, wide


# --- the split ------------------------------------------------------------------------------------------------------------
HOLE = [back(*p) for p in ((488, 140), (512, 200), (500, 232), (528, 252), (468, 288), (478, 330), (512, 346), (508, 372), (520, 404), (492, 412), (470, 392), (436, 380), (404, 408), (396, 440), (372, 452), (362, 424), (338, 372))] + \
       [side(*p) for p in ((800, 372), (768, 306), (712, 300), (698, 322), (684, 300), (640, 312), (656, 262), (640, 226), (606, 176), (586, 128))]
MAIN = [back(*p) for p in ((505, 392), (526, 418), (556, 464), (578, 476), (632, 486), (664, 534), (700, 566), (711, 602))], (.0100, .0100, .0085, .0088, .0065, .0055, .0035, .0008)
LEFT = [back(*p) for p in ((384, 436), (372, 472), (386, 510), (360, 550), (350, 588), (345, 625))], (.0105, .0085, .0070, .0050, .0025, .0006)
GLOWING = [MAIN, LEFT, ([back(655, 350), back(585, 356), back(512, 350)], (.0012, .0036, .0070)), ([side(698, 310), side(694, 345), side(672, 382), side(676, 402)], (.0060, .0042, .0026, .0006))]
_t = lambda f, *p: ([f(*q) for q in p], [.0029] * (len(p) - 1) + [.0006])
DARK = [_t(back, (580, 482), (577, 500), (592, 536)), _t(back, (408, 440), (452, 458), (482, 436), (488, 404)), _t(back, (452, 458), (456, 492), (476, 526)), _t(back, (312, 412), (296, 436), (281, 466)), _t(back, (491, 806), (487, 848)),
        _t(back, (396, 512), (420, 528)), _t(back, (524, 230), (548, 262), (596, 268)), _t(back, (500, 264), (506, 284)), _t(back, (580, 312), (568, 340)), _t(back, (512, 152), (540, 158)), _t(back, (603, 806), (606, 838)),
        _t(side, (556, 184), (590, 194), (632, 197)), ([side(*p) for p in ((652, 256), (628, 252), (610, 258))], (.0055, .0030, .0008)), _t(side, (690, 512), (700, 480)), _t(side, (800, 545), (806, 572), (800, 590)), _t(side, (715, 392), (706, 380), (690, 372)),
        _t(side, (440, 300), (452, 318)), _t(side, (650, 470), (640, 492)), _t(side, (708, 720), (724, 726)),
        ([_on(A(-.20, -.10, .90)), _on(A(-.17, -.06, .93)), _on(A(-.15, -.05, .945))], (.0022, .0018, .0005)), ([_on(A(-.33, .10, .66)), _on(A(-.32, .14, .64)), _on(A(-.33, .15, .60))], (.0005, .0020, .0005))]


def hole(u, v):
    w = K * 0.020
    return poly(u, v, HOLE) + w * (fbm(np.stack([u * 26, v * 26, 0 * u], 1), 5, 2) - 0.5)


def cracks(u, v):
    """Glow of the split's cracks (0..1 across them), how deep they cut (metres), and the thin dark cracks (0..1: only painted)."""
    j = 0.0050 * (fbm(np.stack([u * 34, v * 34, 0 * u], 1), 9, 2) - 0.5) / K * 2
    glow, deep, thin = np.zeros(len(u)), np.zeros(len(u)), np.zeros(len(u))
    for P, W in GLOWING:
        k, w = line(u + j, v - j, P, W)
        s = np.clip(k / np.maximum(1e-5, w), 0, 1)
        glow, deep = np.maximum(glow, s), np.maximum(deep, (0.003 + 1.7 * w) * smooth(0, 0.8, s))
    for P, W in DARK:
        k, w = line(u + j, v - j, P, W)
        thin = np.maximum(thin, np.clip(k / np.maximum(1e-5, w), 0, 1))
    return glow, deep, thin


RINGS = (.018, .031, .046)


def relief(u, v):
    """Everything drawn on the shell at a place: its height off the dome, and what the paint wants to know."""
    r, s, flare = rim(u, v)
    band = r - BAND * (1 + 0.10 * np.sin(s * 40))
    i, e = plates(u, v)
    e = np.minimum(e, band)
    wob = 0.004 * (fbm(np.stack([u * 14, v * 14, i * 3.7], 1), 21, 2) - 0.5) * 2
    # a plate: up out of the groove, then ridge on ridge to a flat top
    ee = e + wob * smooth(0.012, 0.03, e)
    H = -0.012 + 0.020 * smooth(0.0008, 0.0100, e)
    worn = fade(u, v)
    for a in RINGS:
        H = H + 0.0032 * smooth(a, a + 0.0026, ee)
    H = H + 0.004 * smooth(0.05, 0.12, e)
    # the rim: blocks, bevelled all round
    es = np.abs(s[:, None] - SEAMS[None]).min(1)
    er = np.minimum(np.minimum(es, -band), r + 0.006)
    Hr = -0.012 + 0.026 * smooth(0.0015, 0.0125, er) + 0.0022 * smooth(0.019, 0.022, er + wob)
    front = smooth(0.42, 0.10, s)                                                                     # (the lip over his head: it swells, then turns down)
    Hr = Hr + front * (0.014 * np.exp(-((r - 0.050) / 0.026) ** 2) - 0.012 * smooth(0.020, 0.0, r))
    H = np.where(band > 0, H, Hr)
    H = H + 0.0050 * (fbm(np.stack([u * 9, v * 9, 0 * u], 1), 31, 3) - 0.5)
    dh = hole(u, v)
    lift = 0.6 + 0.8 * ((i * 0.618) % 1)
    H = H + 0.014 * lift * smooth(0.085, 0.0, dh) * (dh > 0) * (band > 0)                             # (the plates pushed up round the break)
    g, deep, thin = cracks(u, v)
    H = H - deep
    return dict(H=H + flare * smooth(0.17, 0.0, r), base=flare * smooth(0.17, 0.0, r), r=r, s=s, es=es, band=band, cell=i, e=e, ee=ee, er=er, hole=dh, glow=g, deep=deep, thin=thin, worn=worn)


def fade(u, v):
    """How plainly the growth rings show: worn away here and there."""
    return 0.30 + 0.95 * smooth(0.36, 0.62, fbm(np.stack([u * 7, v * 7, 0 * u], 1), 61, 2))


def fn(p):
    u, v, h = chart(p)
    m = relief(u, v)
    dh = m['hole']
    t = THICK + (0.006 + 0.014 * smooth(0.50, 0.15, m['s'])) * smooth(0.10, 0.03, m['r']) + 0.085 * smooth(0.055, -0.005, dh)
    d = smax(h - m['H'], -(h - m['base'] + t), 0.008)
    d = smax(d, -(m['r'] - 0.004 * np.exp(-(m['es'] / 0.008) ** 2)), 0.014)
    floor = 0.046 + 0.012 * noise(np.stack([u * 30, v * 30, 0 * u], 1), 3)
    return smax(d, -np.maximum(dh, -(h + floor)), 0.003)


@functools.lru_cache(None)
def field(vox=0.0032):
    f = Field((-0.44, -0.36, 0.190), (0.44, 0.40, 1.050), vox)
    ax = [f.lo[i] + f.vox * np.arange(f.n[i], dtype=np.float32) for i in range(3)]
    gy, gz = np.meshgrid(ax[1], ax[2], indexing='ij')
    for i0 in range(0, f.n[0], 6):
        xs = ax[0][i0:i0 + 6]
        g = np.stack([np.broadcast_to(xs[:, None, None], (len(xs),) + gy.shape), np.broadcast_to(gy, (len(xs),) + gy.shape), np.broadcast_to(gz, (len(xs),) + gy.shape)], -1).reshape(-1, 3)
        q = (g - C0) / _rad(g[:, 2] - C0[2])
        n = np.linalg.norm(q, axis=1)
        s = np.nonzero((n > 0.70) & (n < 1.36))[0]
        u, v, h = chart(g[s])
        r, _, flare = rim(u, v)
        s = s[(r > -0.045) & (h - flare * smooth(0.17, 0.0, r) > -0.125) & (h - flare * smooth(0.17, 0.0, r) < 0.075)]      # (only where there is any shell)
        out = np.full(len(g), f.far, np.float32)
        out[s] = np.clip(fn(g[s]), -f.far, f.far)
        f.d[i0:i0 + 6] = out.reshape((len(xs),) + gy.shape)
    return f
