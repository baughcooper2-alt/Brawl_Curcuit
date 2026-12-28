"""In the air: he's a boulder with arms. The shell swings late, and he comes out of every blow falling."""
from basics import *

OUT = dict(lw=1, rw=1)
LOOSE = dict(la=(0.236, 0.020, 0.110), lf=(20, 8, 0), lw=1, ra=(0.228, 0.060, 0.098), rf=(28, 8, 0), rw=1)
DRAWN = dict(la=(0.220, -0.110, 0.190), lf=(0, 8, 0), lw=1, ra=(0.220, -0.080, 0.180), rf=(4, 8, 0), rw=1, lk=(0.8, -1, 0.1), rk=(0.8, -1, 0.1))
BALL_ = key(IN, headw=0, hd=(22, 0, 0), poke=-0.140, L=arm('guard', (0.060, -0.340, 0.620)), R=arm('guard', (0.120, -0.310, 0.540)))


def away(F, f0, n, wait=0.0, over=None):
    """Out of a blow in the air: hips first, head last, into hanging there, a little past it and back."""
    d = n - f0
    a = key(part(F, AIR, hips=0.65, trunk=0.35, head=0.10, arms=0.22), poke=min(F['poke'], -0.03))
    b = part(F, AIR, hips=1.05, trunk=0.90, head=0.55, arms=0.85)
    return [(f0 + 0.36 * d, a, 'io'), (f0 + 0.70 * d, b, 'io'), (n, AIR, 'out')]


# --- neutral air: pulls everything in and goes round like a top, leaning, crystals outermost ------------------------------------------------------
W = key(BALL_, turn=(4, 34, -10), poke=-0.110, hip=(0, 0, 0.01))
spin = lambda yaw, roll, **k: key(BALL_, turn=(30, yaw, roll), **k)
mvs('nair', 'NeutralAir', [(0, start(W, .7, AIR)), (4.5, W), (9, spin(-160, 14), 'in'), (15, spin(-360, 18), 'lin'), (22, spin(-560, 12), 'lin'), (29, spin(-690, 6), 'lin'),
    (34, key(AIR, turn=(0, -742, -5), poke=-0.050, L=arm('spread', (0.480, -0.180, 0.720)), R=arm('spread', (0.490, -0.120, 0.700))), 'out'), (42, key(AIR, turn=(0, -728, 3), poke=-0.020)), (54, key(AIR, turn=(0, -720, 0)), 'io')], air=True)

# --- forward air: the hand nearest the camera is wound up to his face, and the back of the brace goes through them ------------------------------------
W = aim(key(AIR, hip=(0, 0.030, -0.01), lean=(-4, 24, 5), sp=(-2, 8, 2), ch=(2, 22, 6), nk=(4, -16, 0), hd=(8, 2, 0), poke=-0.050, L=arm('back', (0.480, 0.060, 0.560), c=1), **dict(DRAWN, la=(0.225, -0.060, 0.160), ra=(0.210, -0.130, 0.190))), R=((-0.80, -0.62, 0.62), 0.27, 'across', dict(f=(-0.55, 0.15, 0.80), p=(0.2, 0.9, -0.3), c=1)))
H = aim(key(AIR, hip=(0, -0.050, 0.01), lean=(16, -2, -4), sp=(4, 2, -2), ch=(6, 4, -5), nk=(-10, 0, 0), hd=(10, -2, 0), poke=-0.075, shell=(3, 0, 0), L=arm('back', (0.470, 0.140, 0.560), c=1), la=(0.225, 0.080, 0.110), lf=(34, 8, 0), lw=1, ra=(0.220, 0.120, 0.120), rf=(44, 8, 0), rw=1), R=((0.02, -1, 0.14), 0.398, 'backhand'))
F = aim(key(H, hip=(0, -0.044, 0.0), lean=(20, -22, -9), ch=(8, -22, -8), hd=(13, -3, -3), turn=(6, -10, 0)), R=((0.80, -0.62, -0.10), 0.394, 'backhand', dict(f=(0.80, -0.60, -0.10), p=(-0.60, -0.80, 0))))
mvs('fair', 'ForwardAir', [(0, start(W, .55, AIR)), (9, W), (13, deeper(W, 1.12, 0.0)), (18, H, 'lin'), (21.5, F, 'out'), (29, key(F, hip=(0, -0.030, -0.01), lean=(16, -24, -8))), *away(F, 29, 58)], wind=13, air=True, left=True, live=strain(8, 14, .003))

# --- back air: folds in the middle and slams his rear and the edge of the shell into them ---------------------------------------------------------------
W = key(AIR, hip=(0, -0.090, 0.01), lean=(-10, 20, 0), sp=(-10, 6, 0), ch=(-10, 8, 0), nk=(14, -4, 0), hd=(4, 24, 0), poke=0.030, L=arm('back', (0.450, 0.140, 0.560)), R=arm('back', (0.460, 0.160, 0.540)), la=(0.215, 0.090, 0.110), lf=(40, 8, 0), lw=1, ra=(0.215, 0.110, 0.115), rf=(44, 8, 0), rw=1)
H = aim(key(AIR, hip=(0, 0.150, 0.02), lean=(14, -10, 2), sp=(20, 0, 0), ch=(16, 0, 0), nk=(-4, 0, 0), hd=(14, -40, 0), poke=-0.120, shell=(-10, 0, 0), shup=0.012, tail=(26, 0), turn=(-30, -22, 0), off=(0, 0.100, 0.0), la=(0.215, -0.215, 0.180), lf=(-34, 8, 0), lw=1, ra=(0.215, -0.190, 0.150), rf=(-30, 8, 0), rw=1, lk=(0.6, -1, 0.5), rk=(0.6, -1, 0.5)), L=((0.16, -1, -0.30), 0.385, 'limp', dict(f=(0.1, -0.9, -0.1), p=(-0.6, 0.1, -0.8))), R=((0.16, -1, -0.34), 0.385, 'limp', dict(f=(0.1, -0.9, -0.1), p=(-0.6, 0.1, -0.8))))
F = key(H, turn=(-38, -24, 0), off=(0, 0.135, 0.0), shell=(-14, 0, 0), shup=0.020, tail=(38, 0), sp=(24, 0, 0))
mvs('bair', 'BackAir', [(0, start(W, .55, AIR)), (6.5, W), (9, deeper(W, 1.1, 0.0)), (14, H, 'lin'), (18, F, 'out'), (25, key(F, turn=(-28, -18, 0), off=(0, 0.090, 0.0), shell=(-6, 0, 0), shup=0.0)), *away(F, 25, 52)], wind=9, air=True, lead=(0.55, 0.95, 1.0, 1.3), left=True)

# --- up air: braces crossed over his head, then thrown apart like shears -------------------------------------------------------------------------------------
W = key(AIR, hip=(0, 0.010, -0.03), lean=(12, 0, 0), sp=(8, 0, 0), ch=(8, 0, 0), nk=(-4, 0, 0), hd=(6, -30, 0), turn=(0, -26, 0), poke=-0.080, L=arm('across', (-0.040, -0.350, 0.640), c=1), R=arm('across', (-0.010, -0.390, 0.580), c=1), **DRAWN)
X = aim(key(AIR, lean=(-2, 0, 0), sp=(-3, 0, 0), ch=(-6, 0, 0), nk=(6, 0, 0), hd=(-14, -34, 0), turn=(0, -30, 0), poke=-0.030, **LOOSE), L=((-0.62, -0.42, 0.90), 0.36, 'raise', dict(f=(-0.55, -0.1, 0.85), p=(-0.3, 0.9, 0))), R=((-0.62, -0.62, 0.90), 0.36, 'raise', dict(f=(-0.55, -0.1, 0.85), p=(-0.3, 0.9, 0))))
H = aim(key(X, ch=(-9, 0, 0), hd=(-20, -34, 0), poke=0.010, shell=(-5, 0, 0)), L=((0.42, -0.22, 1.0), 0.396, 'raise', dict(f=(0.35, 0, 0.95), p=(-0.5, -0.8, 0.2))), R=((0.42, -0.30, 1.0), 0.396, 'raise', dict(f=(0.35, 0, 0.95), p=(-0.5, -0.8, 0.2))))
F = aim(key(H, hip=(0, 0, -0.01), ch=(-6, 0, 0), hd=(-10, -34, 0), poke=-0.020), L=((1.0, 0.05, 0.10), 0.398, 'raise', dict(f=(1.0, 0, -0.1), p=(0, -0.6, -0.8))), R=((1.0, 0.0, 0.14), 0.398, 'raise', dict(f=(1.0, 0, -0.1), p=(0, -0.6, -0.8))))
mvs('uair', 'UpAir', [(0, start(W, .6, AIR)), (5, W), (9, X, 'in'), (12, H, 'lin'), (15.5, F, 'out'), (22, key(F, L=arm('spread', (0.500, -0.080, 0.640)), R=arm('spread', (0.500, -0.060, 0.630)))), *away(key(F, turn=(0, -20, 0), L=arm('spread', (0.500, -0.080, 0.640)), R=arm('spread', (0.500, -0.060, 0.630))), 22, 48)], air=True, left=True, wind=9, lead=(0.7, 0.85, 0.8, 1.7))

# --- down air: knees up to his chin, then both feet and all of his weight ---------------------------------------------------------------------------------------
W = key(AIR, hip=(0, 0.010, 0.05), lean=(16, 0, 0), sp=(10, 0, 0), ch=(4, 0, 0), nk=(-6, 0, 0), hd=(22, -10, 0), poke=-0.060, L=arm('raise', (0.400, -0.160, 0.980)), R=arm('raise', (0.410, -0.130, 0.960)), la=(0.215, -0.180, 0.260), lf=(-8, 6, 0), lw=1, ra=(0.215, -0.160, 0.250), rf=(-8, 6, 0), rw=1, lk=(0.6, -1, 0.3), rk=(0.6, -1, 0.3))
H = aim(key(AIR, hip=(0, 0.0, 0.0), lean=(-13, 0, 0), sp=(4, 0, 0), ch=(8, 0, 0), nk=(-2, 0, 0), hd=(34, -14, 0), poke=-0.100, shup=0.030, turn=(0, -16, 0), la=(0.165, -0.105, 0.070), lf=(-16, 4, 0), lt=-6, lw=1, ra=(0.165, -0.085, 0.066), rf=(-14, 4, 0), rt=-6, rw=1), L=((0.80, 0.30, 0.75), 0.390, 'raise', dict(f=(0.75, 0.2, 0.65), p=(0, -0.6, -0.8))), R=((0.80, 0.36, 0.70), 0.390, 'raise', dict(f=(0.75, 0.2, 0.65), p=(0, -0.6, -0.8))))
F = aim(key(H, hip=(0, 0, -0.012), ch=(12, 0, 0), poke=-0.125, shup=0.044), L=((0.62, 0.30, 0.95), 0.392, 'raise', dict(f=(0.5, 0.2, 0.85), p=(0, -0.6, -0.8))), R=((0.62, 0.36, 0.90), 0.392, 'raise', dict(f=(0.5, 0.2, 0.85), p=(0, -0.6, -0.8))))
mvs('dair', 'DownAir', [(0, start(W, .5, AIR)), (9, W), (13, deeper(W, 1, -0.012)), (18, H, 'lin'), (22, F, 'out'), (46, F, 'lin'), *away(F, 46, 72)], wind=13, lead=(1.7, 2.2, 1.2, 3.0), air=True, live=strain(7, 14, .003))
D0 = key(LANDED, hip=(0, 0.030, -0.170), lean=(30, 0, 0), poke=-0.110, shup=-0.008)
mvs('dairLand', 'DownAirLand', [(0, key(H, hip=(0, 0, -0.060), turn=(0, 0, 0), lean=(6, -16, 0), lt=0, rt=0, lw=0, rw=0, la=(0.205, -0.010, 0.080), lf=(0, 8, 0), ra=(0.205, 0.006, 0.080), rf=(0, 8, 0))), (3, D0, 'out'), (9, key(D0, hip=(0, 0.024, -0.150), lean=(26, 0, 0), shup=0.004)), *home(D0, 9, 34, sink=0.040)], live=quake(1, 14, 0.010))
