"""Darwin's anti-gravity boots, made like his gauntlets (gauntlets.py: the same metals, bolts and lit coils), and the projector that puts
up his banana shield. Run again after changing his model or his rig:

    python tools/fighters/darwin/boots.py

Writes, in StreamingAssets/models/props:
    boot_worn_r|l.glb    worn: skinned to his bones (FighterView.AddWorn puts them on his skeleton)
    dar_projector.glb, dar_projector_held.glb    the projector: standing on the ground, and in his left hand
Needs only numpy."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from gauntlets import Body, Glove, write, rounded_box, lathe, tube, stud, turned, MODELS, GLOW, BRONZE, RUBBER, SILVER, STEEL, IRON
from gadgets import Prop, box, can, spin, quat, X, Y, Z


class Boot(Glove):
    def at(self, mat, bone, shape):
        """A shape given where it stands in the bind pose."""
        p, n, f = shape
        w = np.zeros((len(p), len(self.b.names)))
        w[:, self.b.bone(bone)] = 1
        self.add(mat, p, n, f, w)

    def build(self):
        b, s = self.b, "." + self.s
        foot, shin = "foot" + s, "lowerleg" + s
        share = b.w[:, b.bone(foot)]
        own = share > 0.5
        self.skin((share > 0.15) | ((b.w[:, b.bone(shin)] > 0.5) & (b.p[:, 1] < b.p[own][:, 1].max() + 0.05)), 0.008)
        q = b.p[own]
        lo, hi = np.percentile(q, 1, axis=0), np.percentile(q, 99, axis=0)
        lo[1] = min(0.0, q[:, 1].min())
        mid = (lo + hi) / 2
        L, H = hi[2] - lo[2], hi[1] - lo[1]
        pad = 0.014
        # the upper: a toe cap, a lower heel block, a plate over the instep between them
        self.at(STEEL, foot, rounded_box([lo[0] - pad, lo[1] + 0.012, mid[2] + L * 0.08], [hi[0] + pad, lo[1] + H * 0.80, hi[2] + 0.02], 0.045, 5))
        self.at(STEEL, foot, rounded_box([lo[0] - pad * 0.6, lo[1] + 0.012, lo[2] - 0.016], [hi[0] + pad * 0.6, lo[1] + H * 0.92, mid[2] + L * 0.02], 0.040, 5))
        self.at(IRON, foot, rounded_box([lo[0] + 0.012, lo[1] + H * 0.35, mid[2] - L * 0.08], [hi[0] - 0.012, lo[1] + H * 0.98, mid[2] + L * 0.22], 0.030, 4))
        # the sole: iron, with a lit slab under it that does the work
        self.at(IRON, foot, rounded_box([lo[0] - 0.022, lo[1] - 0.004, lo[2] - 0.024], [hi[0] + 0.022, lo[1] + 0.034, hi[2] + 0.030], 0.014, 3))
        self.at(GLOW, foot, rounded_box([lo[0] - 0.026, lo[1] + 0.010, lo[2] - 0.012], [hi[0] + 0.026, lo[1] + 0.021, hi[2] + 0.012], 0.004, 2))
        # a power cell on each side of the ankle, bolts along the toe cap, a lit slot over the toes
        for side in (-1, 1):
            x = (lo[0] if side < 0 else hi[0]) + side * 0.010
            c = [x, lo[1] + H * 0.55, mid[2] - L * 0.22]
            self.at(BRONZE, foot, turned(c, [side, 0, 0], [(0.046, 0), (0.046, 0.012), (0.038, 0.017), (0.031, 0.017), (0.031, 0.006)]))
            self.at(GLOW, foot, turned(c, [side, 0, 0], [(0.032, 0.004), (0.029, 0.014), (0.018, 0.020), (0.0, 0.022)]))
            for k in range(3):
                self.at(BRONZE, foot, stud([x + side * 0.004, lo[1] + H * 0.30, mid[2] + L * (0.18 + 0.12 * k)], [side, 0, 0], 0.011, 0.010))
        top = lo[1] + H * 0.80
        for k in (-1, 0, 1):
            self.at(GLOW, foot, rounded_box([mid[0] + k * (hi[0] - lo[0]) * 0.27 - 0.008, top - 0.004, mid[2] + L * 0.16], [mid[0] + k * (hi[0] - lo[0]) * 0.27 + 0.008, top + 0.008, mid[2] + L * 0.40], 0.004, 2))
        # the shaft: a flared steel sleeve round the shin, with the gauntlets' rings and coils
        leg = b.p[b.w[:, b.bone(shin)] > 0.5]
        y0, y1 = lo[1] + H * 0.72, lo[1] + H * 0.72 + min(0.16, (leg[:, 1].max() - lo[1] - H * 0.72) * 0.75)

        def round_(y, k):
            m = leg[np.abs(leg[:, 1] - y) < 0.03]
            m = m if len(m) > 8 else leg
            a, c = np.percentile(m, 3, axis=0), np.percentile(m, 97, axis=0)
            return (y, (a[0] + c[0]) / 2, (a[2] + c[2]) / 2, (c[0] - a[0]) / 2 * 1.08 + k, (c[2] - a[2]) / 2 * 1.08 + k)
        rings = [round_(y, k) for y, k in zip(np.linspace(y0, y1, 5), (0.016, 0.016, 0.018, 0.022, 0.030))]
        inner = [(r[0], r[1], r[2], r[3] - 0.012, r[4] - 0.012) for r in rings]
        self.at(STEEL, shin, lathe([inner[0]] + rings + [inner[-1]]))
        for r, half, k, mat in ((rings[4], 0.012, 0.012, SILVER), (rings[2], 0.008, 0.008, RUBBER), (rings[0], 0.012, 0.010, IRON)):
            c = lambda dy, dk: (r[0] + dy, r[1], r[2], r[3] + dk, r[4] + dk)
            self.at(mat, shin, lathe([c(-half, -0.006), c(-half, k * 0.7), c(-half * 0.6, k), c(half * 0.6, k), c(half, k * 0.7), c(half, -0.006)]))
        for x in (-0.040, 0.040):
            z0, z1 = rings[0][2] + rings[0][4], rings[4][2] + rings[4][4]
            path = [[rings[2][1] + x, y0 + (y1 - y0) * u, z0 + (z1 - z0) * u - 0.008 + 0.040 * np.sin(np.pi * u) ** 0.7] for u in np.linspace(0, 1, 13)]
            self.at(GLOW, shin, tube(path, 0.0085))
        return self


def projector(name="projector", held=False):
    p = Prop(name)
    if held:  # (standing on his left palm)
        b = p.nodes[0]
        b["t"], b["q"], b["s"] = [0.0, 0.10, 0.06], quat(X, 90).tolist(), [0.85] * 3
    # three feet, a drum, a lit lens slot the wall comes out of, and a banana for a handle
    for k in range(3):
        a = np.radians(90 + 120 * k); d = np.array([np.cos(a), 0, np.sin(a)])
        p.add("steel", box(d * 0.11 + Y * 0.018, (0.12, 0.026, 0.045), 0.010, (Y, -np.degrees(a))))
        p.add("dark", can(d * 0.16, Y, 0.026, 0.020, 0.005))
    p.add("steel", spin(Y * 0.02, Y, [(0, 0), (0.100, 0), (0.108, 0.012), (0.108, 0.060), (0.092, 0.078), (0, 0.078)], 26))
    p.add("yellow", spin(Y * 0.038, Y, [(0.110, 0), (0.114, 0.004), (0.114, 0.022), (0.110, 0.026)], 26))
    p.add("cyan", box(Y * 0.100, (0.036, 0.014, 0.17), 0.005))
    for s in (-1, 1): p.add("iron", box(Y * 0.100 + X * s * 0.030, (0.020, 0.028, 0.19), 0.006))
    for s in (-1, 1):
        pts = [np.array([s * (0.085 + 0.055 * np.sin(np.pi * u)), 0.03 + 0.17 * u, 0]) for u in np.linspace(0, 1, 12)]
        q, n, f = tube(pts, 0.026, 12)
        c = np.repeat(np.array(pts), 12, 0); u = np.repeat(np.linspace(0, 1, 12), 12)[:, None]
        q = c + (q - c) * (0.35 + 0.65 * np.sin(np.pi * np.clip(u * 0.86 + 0.07, 0, 1)) ** 0.6)
        turned_in = (np.cross(q[f[:, 1]] - q[f[:, 0]], q[f[:, 2]] - q[f[:, 0]]) * n[f].sum(1)).sum(1) < 0
        f = f.copy(); f[turned_in] = f[turned_in][:, [0, 2, 1]]
        p.add("yellow", (q, n, f))
        p.add("dark", can(pts[-1] - Y * 0.004, Y, 0.012, 0.022, 0.003, 10))
    p.write()


if __name__ == "__main__":
    body = Body()
    for side in "rl":
        write(os.path.join(MODELS, "props", f"boot_worn_{side}.glb"), body, Boot(body, side).build(), True)
    projector()
    projector("projector_held", True)
