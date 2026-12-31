"""Shapes only Maverick needs: shearling, and his broad masses (../kit/organic.py has the rest)."""
import numpy as np

from anatomy import A, unit
from forms import curve
from organic import *  # noqa: F401,F403
from sdf import cone, ell, smin


def fleece(f, path, r, seed=0, lump=.30, step=.60, k=.010, flat=None, crowd=6.2):
    """Shearling along a line: soft lumps crowded round it. r: its thickness at each point. flat: (direction, how much of its thickness that way)."""
    rng = np.random.default_rng(seed)
    n = 60
    P, R = curve(np.array(path, float), n), curve(np.array(r, float), n)
    T, N, B = frames(P, (0, 0, 1))
    if flat:
        d, s = unit(flat[0]), flat[1]
    ln = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))])
    for i in range(n - 1):                                                                       # the roll itself
        f.add(squash(P[i], P[i + 1], R[i] * .96, R[i + 1] * .96, (d, s) if flat else None), .004)
    x = 0.0
    while x < ln[-1]:
        i = min(n - 1, int(np.searchsorted(ln, x)))
        q = R[i]
        m = max(4, int(round(crowd + rng.uniform(-1, 1))))
        a0 = rng.uniform(0, TAU)
        for j in range(m):
            a = a0 + TAU * j / m + rng.uniform(-.28, .28)
            o = (N[i] * np.cos(a) + B[i] * np.sin(a)) * q * (1.10 - lump) * rng.uniform(.92, 1.07) + T[i] * rng.uniform(-.25, .25) * q
            if flat:
                o = o - d * (o @ d) * (1 - s)
            c = P[i] + o
            s_ = q * lump * rng.uniform(.90, 1.15)
            f.add(ball(c, s_), k)
        x += q * step
    return f


# --- his broad masses, under everything else ---
def skull(p):
    ax = np.stack([np.abs(p[:, 0]), p[:, 1], p[:, 2]], 1)
    d = ell((0, -.006, .834), (.1350, .1120, .0980))(p)
    d = smin(d, ell((.062, .024, .788), (.0730, .0720, .0600))(ax), .040)                               # cheeks behind the smile
    return smin(d, ell((0, .034, .800), (.098, .082, .085))(p), .030)


def neck_fn(p):
    q = p / np.array([1.30, 1, 1], np.float32)
    d = cone((0, .038, .770), (0, .022, .640), .070, .076)(q)
    return smin(d, cone((0, .022, .640), (0, .000, .540), .076, .100)(q), .02)


def form(p):
    """His trunk under the jacket: a bird's deep chest."""
    d = ell((0, -.022, .505), (.158, .142, .125))(p)
    d = smin(d, ell((0, -.018, .405), (.152, .142, .110))(p), .05)
    return smin(d, ell((0, .004, .575), (.150, .105, .070))(p), .04)
