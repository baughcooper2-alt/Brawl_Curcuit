"""Her gas gun, "State Issue" (handoff/wasp/morana-gun.webp, design 1): made lying along +x with its measures in the picture's own pixels (gun_px), then hung on
her back. Its flat butt is the foot it stands on in the up smash."""
import numpy as np

from anatomy import *
from forms import curve
from sdf import frame
from solid import Hard

G = GUN_S
FWD_, SIDE, UPW = A(1, 0, 0), A(0, 1, 0), A(0, 0, 1)
at = lambda x, y, s=0.0: gun_px(x, y) + SIDE * s
LONG = frame(FWD_, SIDE)                               # a lathe's axis along the barrel
AXIS_Y = 131                                           # how high the barrel's middle is in the picture


def plate(h, P, t, b=.0016, s=0.0):
    """An outline of the picture made t metres thick either way, its edges bevelled."""
    import bmesh
    bm = bmesh.new()
    P = [at(x, y) for x, y in P]
    a = [bm.verts.new(tuple(p - SIDE * t)) for p in P]
    c = [bm.verts.new(tuple(p + SIDE * t)) for p in P]
    n = len(P)
    bm.faces.new(a)
    bm.faces.new(c[::-1])
    for i in range(n):
        bm.faces.new([a[i], c[i], c[(i + 1) % n], a[(i + 1) % n]])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bmesh.ops.bevel(bm, geom=bm.edges[:], offset=b, segments=2, profile=.6, affect='EDGES', clamp_overlap=True)
    h._bm(bm, SIDE * s, None)


def lathe(h, prof, x, y, R=LONG, seg=20):
    """prof: (radius, along) in pixels."""
    h.tube([(r * G, z * G) for r, z in prof], at(x, y), R, seg)


ribbed = lambda n, a, b: np.where(np.arange(n) % 2 == 0, a, b) * G


def made():
    out = {k: Hard() for k in ('green', 'gunsteel', 'rubber', 'gunbrass', 'gunhose', 'lamp')}
    g, st, ru, br, ho, la = out.values()
    # --- the stock: butt plate, hose, rod
    plate(st, [(150, 148), (176, 144), (182, 160), (190, 186), (191, 250), (184, 284), (178, 298), (152, 296), (158, 270), (163, 220), (158, 176)], .0215, .0022)
    P = curve(np.array([(196, 208), (235, 206), (270, 186), (305, 156), (352, 143)], float), 43)
    ho.rope([at(x, y) for x, y in P], ribbed(43, 16, 13.5), 12)
    lathe(br, [(0, -12), (18, -12), (21, -9), (21, 9), (18, 13), (0, 13)], 199, 208, seg=18)
    lathe(br, [(0, -11), (17, -11), (20, -8), (20, 8), (17, 11), (0, 11)], 348, 143, seg=18)
    P = curve(np.array([(184, 262), (250, 262), (296, 275), (340, 291)], float), 12)
    st.rope([at(x, y) for x, y in P], 7 * G, 8)
    lathe(st, [(0, -6), (11, -6), (12, 0), (11, 8), (0, 8)], 188, 262, seg=12)
    lathe(st, [(0, -8), (11, -8), (11, 8), (0, 8)], 330, 288, frame(unit(A(.94, 0, -.34)), SIDE), 12)
    # --- the receiver
    T = .0225
    plate(g, [(372, 124), (404, 97), (654, 92), (661, 99), (661, 208), (654, 214), (546, 209), (524, 178), (372, 174)], T, .0024)
    plate(st, [(366, 122), (384, 122), (384, 160), (366, 160)], T * .82, .0014)
    plate(st, [(426, 94), (430, 70), (438, 61), (455, 61), (463, 72), (500, 80), (504, 94)], .0085, .0014)
    plate(st, [(500, 80), (640, 80), (640, 94), (500, 94)], .0062, .0010)
    plate(st, [(630, 94), (634, 72), (650, 72), (656, 94)], .0075, .0012)
    for s in (-1, 1):
        plate(st, [(430, 119), (600, 119), (600, 138), (430, 138)], .0011, .0005, s * (T + .0002))
        plate(st, [(512, 116), (592, 116), (592, 140), (512, 140)], .0024, .0009, s * (T + .0006))
        st.tube([(0, .0095), (.0056, .0095), (.0070, .0080), (.0070, .0060), (.0046, .0050), (.0046, 0)], at(579, 127, s * T), frame(SIDE * s), 14)
        for x, y in ((411, 112), (386, 160), (480, 160), (549, 176), (645, 198), (450, 77), (712, 183), (760, 183), (426, 187)):
            st.tube([(0, .0020), (.0026, .0017), (.0038, .0006), (.0038, -.002)], at(x, y, s * (T if y != 77 and x < 700 else .0085 if y == 77 else .0150)), frame(SIDE * s), 8)
        a = np.linspace(0, np.pi, 7)                                                                       # the window: what is left in the gun, glowing
        rim = [(628 + 13 * np.cos(q), 117 - 13 * np.sin(q)) for q in a] + [(628 - 13 * np.cos(q), 181 + 13 * np.sin(q)) for q in a]
        ins = [(628 + 8.5 * np.cos(q), 117 - 8.5 * np.sin(q)) for q in a] + [(628 - 8.5 * np.cos(q), 181 + 8.5 * np.sin(q)) for q in a]
        plate(st, rim, .0012, .0005, s * (T + .0002))
        plate(la, ins, .0016, .0007, s * (T + .0008))
    # --- grip, trigger, guard
    plate(g, [(384, 172), (520, 174), (508, 190), (436, 190), (438, 214), (426, 262), (408, 326), (400, 328), (336, 300), (338, 290), (352, 276), (374, 226), (384, 196)], .0150, .0024)
    plate(ru, [(396, 208), (428, 212), (411, 262), (397, 306), (354, 288), (378, 242)], .0172, .0022)
    P = curve(np.array([(434, 196), (438, 226), (450, 236), (486, 236), (502, 226), (516, 196)], float), 16)
    g.rope([at(x, y) for x, y in P], 5 * G, 7, side=SIDE, flat=1.9)
    st.rope([at(x, y) for x, y in ((462, 188), (459, 204), (462, 214), (469, 222))], [4.5 * G, 4.5 * G, 4 * G, 2.5 * G], 7)
    # --- the drum
    plate(st, [(552, 206), (598, 206), (592, 220), (558, 220)], .0140, .0014)
    tilt = frame(unit(A(1, -.10, .06)), SIDE)
    lathe(g, [(0, -39), (56, -39), (62, -36), (62, -27), (58, -25), (58, 25), (62, 27), (62, 36), (56, 39), (0, 39)], 580, 272, tilt, 30)
    lathe(st, [(0, 47), (18, 47), (22, 44), (22, 38), (0, 38)], 580, 272, tilt, 16)
    lathe(st, [(0, -44), (30, -44), (34, -41), (34, -38), (0, -38)], 580, 272, tilt, 18)
    # --- barrel and its holed sleeve
    lathe(st, [(0, -14), (30, -14), (34, -10), (34, 8), (30, 12), (0, 12)], 674, AXIS_Y, seg=24)
    lathe(g, [(0, 686), (34, 686), (37, 690), (37, 1046), (34, 1050), (0, 1050)], 0, AXIS_Y, seg=28)
    lathe(st, [(0, 1050), (34, 1050), (36, 1054), (36, 1078), (33, 1082), (0, 1082)], 0, AXIS_Y, seg=18)
    plate(st, [(1054, 98), (1060, 74), (1066, 70), (1076, 70), (1080, 98)], .0052, .0012)
    lathe(st, [(0, 1080), (18, 1080), (18, 1142), (24, 1144), (26, 1148), (26, 1166), (24, 1170), (17, 1172), (18, 1182), (24, 1210), (32, 1244), (38, 1256), (39, 1266), (36, 1270), (31, 1268), (25, 1236), (14, 1200), (0, 1196)], 0, AXIS_Y, seg=18)
    # --- the rail under it and the two foregrips
    st.rope([at(655, 187), at(760, 187), at(900, 187), at(1090, 187)], 8.5 * G, 9)
    plate(st, [(1052, 160), (1084, 160), (1084, 200), (1078, 206), (1058, 206), (1052, 200)], .0080, .0014)
    lathe(st, [(0, -8), (12, -8), (13, 0), (12, 8), (0, 8)], 1096, 187, seg=12)
    plate(st, [(664, 176), (684, 176), (684, 200), (664, 200)], .0090, .0012)
    plate(g, [(698, 176), (770, 174), (771, 196), (760, 206), (750, 226), (738, 262), (738, 298), (730, 304), (698, 294), (694, 286), (704, 262), (712, 226), (712, 206), (700, 198)], .0150, .0022)
    for i in range(5):
        y = 218 + i * 14
        x = np.interp(y, [218, 262, 290], [750, 737, 736])
        plate(ru, [(x - 22, y - 5), (x + 2, y - 4), (x + 2, y + 5), (x - 22, y + 4)], .0160, .0014)
    plate(st, [(837, 172), (870, 172), (872, 180), (872, 200), (866, 206), (840, 206), (835, 200), (835, 180)], .0120, .0014)
    prof = [(0, 0), (11, 0)] + [(15 if i % 2 else 12.5, 4 + i * 6) for i in range(12)] + [(16, 78), (16, 84), (12, 88), (0, 88)]
    lathe(ru, prof, 853, 200, frame(-UPW, SIDE), 14)
    return out


HOLES = [(x, r) for r, xs in ((0, range(740, 1040, 41)), (1, range(720, 1020, 41)), (2, range(740, 1040, 41))) for x in xs]
FIELDS = {}


def to_gun(p):
    """Places on her back, back in the gun's own frame."""
    return (np.asarray(p, float) - GUN_AT) @ GUN_R


def line():
    h = Hard()
    P = curve(np.array(gas_line()), 61)
    h.rope(P, np.where(np.arange(61) % 2 == 0, .0074, .0062), 7)
    return h.out()


def ends():
    """The line's brass fittings: on the butt, on the barrel's collar."""
    a, b = Hard(), Hard()
    L = np.array(gas_line())
    prof = [(0, -.007), (.0100, -.007), (.0118, -.005), (.0118, .004), (.0096, .006), (.0096, .012), (0, .012)]
    a.tube(prof, L[0], frame(L[1] - L[0]), 14)
    b.tube(prof, L[-1], frame(L[-2] - L[-1]), 14)
    return a.out(), b.out()


def parts(soft):
    out = []
    for k, h in made().items():
        v, f = h.out()
        out.append(('gun_' + k, k, on_back(v), f, None, 'gun'))
    a, b = ends()
    return out + [('gas_line', 'gunhose', *line(), None, 'line'), ('line_a', 'gunbrass', *a, None, 'gun'), ('line_b', 'gunbrass', *b, None, f'line.{LINE_N - 1:02d}')]
