"""Darwin's ultimate, PORTAL: the laboratory it opens on, and its cutscene (data/breakers.json "darwin_lair"; Runtime/View/BreakerScene.cs).

    python tools/fighters/darwin/lair.py

They fall out of the portal into the chair; the cuffs shut and the helmet comes down; he has a laugh about it and throws the switch;
the coils light, and so do they; one more, for luck, and the chair fires them out through the roof.
Models in props/ (dar_lab, dar_throne, dar_gate, dar_cuffs, dar_helm, dar_console, dar_switch, dar_tower), in his heights. Built like his gadgets
(gadgets.py). Times in seconds, lengths in his heights: the camera looks from -z, yaw 90 faces it."""
import json, math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from gadgets import Prop, box, can, ball, spin, ring, X, Y, Z
from gauntlets import tube
import gadgets

gadgets.MATS.update(brass=((0.86, 0.44, 0.13), 0.0, 0.5, 0), slate=((0.17, 0.19, 0.27), 0.0, 0.6, 0))   # (flat metals: the room has nothing for shiny ones to reflect)



class Prop(Prop):
    def add(self, mat, shape, node="base"):
        """(every closed shape facing out, its normals with it: some of the tubes come inside out)"""
        p, n, f = (np.asarray(q) for q in shape)
        c = p.mean(0); a, b, d = p[f[:, 0]] - c, p[f[:, 1]] - c, p[f[:, 2]] - c
        if (a * np.cross(b, d)).sum() < 0: f = f[:, ::-1]
        if (np.cross(p[f[:, 1]] - p[f[:, 0]], p[f[:, 2]] - p[f[:, 0]]) * n[f].sum(1)).sum() < 0: n = -n
        super().add(mat, (p, n, f), node)


SEAT, HELM, CX, CZ = 0.50, 1.30, 0.55, 0.35                             # the chair
DX, DZ = -1.35, -0.10                                      # him
LX, LY, LZ = -0.336, 0.54, -0.315                          # the switch's handle from him, as his Lair clip has it
END, PULL, HITS, LAST = 8.4, 3.75, [4.05, 4.55, 5.05, 5.55, 6.05], 7.25


def models():
    p = Prop("lab")
    p.add("slate", box((0, -0.06, 0.6), (9.0, 0.12, 5.6), 0.02))
    for i in range(-5, 6):
        for k in range(-2, 5): p.add("dark" if (i + k) % 2 else "steel", box((i * 0.80, 0.004, k * 0.80 - 0.4), (0.76, 0.02, 0.76), 0.012))
    a = np.linspace(0, 2 * np.pi, 25)[:-1]                  # the stripes round the chair
    for i, t in enumerate(a): p.add("yellow" if i % 2 else "dark", box((CX + math.cos(t) * 1.12, 0.018, CZ + math.sin(t) * 1.12), (0.16, 0.02, 0.24), 0.006, (Y, -math.degrees(t))))
    p.add("dark", box((0, 1.9, 3.0), (9.0, 4.0, 0.12), 0.02))
    for i in range(-3, 4):                                  # ribs, and between them panels, screens and pipes
        x = i * 1.35
        p.add("steel", box((x - 0.675, 1.9, 2.86), (0.13, 3.9, 0.22), 0.03))
        for y in (0.5, 2.9): p.add("slate", box((x, y, 2.92), (1.10, 0.80, 0.08), 0.04))
        for dx in (-0.46, 0.46):
            for y in (0.2, 0.8): p.add("brass", ball((x + dx, y, 2.87), 0.025, 8))
        if i % 2:
            p.add("steel", can((x, 1.75, 2.93), -Z, 0.52, 0.10, 0.03, 28)); p.add("violet", can((x, 1.75, 2.90), -Z, 0.42, 0.09, 0.02, 28))
            for t in (0, 60, 120): p.add("slate", box((x, 1.75, 2.79), (0.90, 0.05, 0.05), 0.01, (Z, t)))
        else:
            p.add("steel", box((x, 1.75, 2.88), (1.08, 0.80, 0.14), 0.05)); p.add("void", box((x, 1.75, 2.81), (0.96, 0.68, 0.04), 0.02))
            w = np.linspace(-0.42, 0.42, 40)
            p.add("cyan", tube(np.c_[x + w, 1.75 + 0.20 * np.sin(w * 22 + i) * np.exp(-(w * 2.4) ** 2), np.full(40, 2.775)], 0.012))
            for q in range(5): p.add("fire" if q == 3 else "cyan", box((x - 0.36 + q * 0.10, 1.47, 2.78), (0.06, 0.05 + 0.03 * ((q * 7) % 4), 0.02), 0.004))
    for y, r in ((3.45, 0.10), (3.68, 0.07), (0.05, 0.08)): p.add("brass", tube([(-4.5, y, 2.72), (0, y, 2.72), (4.5, y, 2.72)], r, 12))
    for x in (-3.0, 3.2): p.add("steel", box((x, 3.55, 0.8), (0.20, 0.26, 4.4), 0.03))
    p.add("steel", box((CX, 3.55, CZ + 0.1), (0.34, 0.24, 5.4), 0.03)); p.add("slate", box((0, 3.75, 0.8), (9, 0.10, 0.4), 0.02))
    for x, z in ((-3.5, 1.9), (3.7, 1.7)):                  # tanks of something purple
        p.add("steel", can((x, 0, z), Y, 0.42, 0.24)); p.add("lilac", can((x, 0.22, z), Y, 0.34, 1.25)); p.add("steel", can((x, 1.45, z), Y, 0.42, 0.22)); p.add("brass", tube([(x, 1.65, z), (x, 2.3, z), (x, 2.6, z + 0.5), (x, 2.7, 2.7)], 0.07, 10))
        for k in range(4): t = k * np.pi / 2 + 0.6; p.add("slate", can((x + math.cos(t) * 0.37, 0.22, z + math.sin(t) * 0.37), Y, 0.03, 1.25))
    p.write()

    p = Prop("tower")                                       # a coil as tall as the room
    p.add("slate", can((0, 0, 0), Y, 0.40, 0.16)); p.add("yellow", can((0, 0.15, 0), Y, 0.36, 0.05)); p.add("steel", spin((0, 0.2, 0), Y, [(0.34, 0), (0.24, 0.16), (0.24, 0.2), (0, 0.2)]))
    p.add("cream", can((0, 0.3, 0), Y, 0.16, 1.55))
    for i in range(17): p.add("brass", ring((0, 0.44 + i * 0.075, 0), Y, 0.20 - 0.002 * i, 0.030, 24))
    p.add("steel", ring((0, 1.92, 0), Y, 0.30, 0.10, 32, sides=14)); p.add("steel", can((0, 1.82, 0), Y, 0.26, 0.10)); p.add("cyan", ball((0, 2.10, 0), 0.13)); p.write()

    p = Prop("throne")                                      # +z is behind them
    p.add("slate", can((0, 0, 0), Y, 0.70, 0.09, 0.02, 36)); p.add("steel", can((0, 0.08, 0), Y, 0.58, 0.05, 0.015, 36)); p.add("cyan", ring((0, 0.10, 0), Y, 0.62, 0.014, 40))
    p.add("dark", spin((0, 0.12, 0.05), Y, [(0.26, 0), (0.15, 0.10), (0.15, 0.24), (0.26, 0.29), (0, 0.29)], 24))
    p.add("steel", box((0, 0.42, 0.02), (0.62, 0.09, 0.60), 0.03)); p.add("leather", box((0, 0.475, 0.0), (0.50, 0.05, 0.50), 0.022))
    p.add("steel", box((0, 1.02, 0.34), (0.60, 1.22, 0.11), 0.05, (X, 6))); p.add("leather", box((0, 0.96, 0.275), (0.46, 0.90, 0.05), 0.022, (X, 6)))
    for y in (0.72, 0.95, 1.18): p.add("dark", box((0, y, 0.25 + (y - .96) * .105), (0.44, 0.014, 0.012), 0.004))
    for s in (-1, 1):
        p.add("steel", box((s * 0.40, 0.70, -0.02), (0.11, 0.06, 0.60), 0.024)); p.add("leather", box((s * 0.40, 0.735, -0.02), (0.085, 0.022, 0.52), 0.010)); p.add("slate", box((s * 0.40, 0.55, 0.16), (0.07, 0.28, 0.10), 0.02)); p.add("slate", box((s * 0.40, 0.55, -0.22), (0.07, 0.28, 0.07), 0.02))
        p.add("steel", box((s * 0.18, 0.10, -0.44), (0.18, 0.07, 0.22), 0.02)); p.add("slate", box((s * 0.16, 0.26, -0.33), (0.06, 0.32, 0.05), 0.015))
        p.add("steel", can((s * 0.42, 0.95, 0.40), Y, 0.085, 0.72))
        for i in range(7): p.add("brass", ring((s * 0.42, 1.02 + i * 0.085, 0.40), Y, 0.095, 0.024, 20))
        p.add("steel", ring((s * 0.42, 1.70, 0.40), Y, 0.10, 0.035, 20)); p.add("cyan", ball((s * 0.42, 1.80, 0.40), 0.075))
        for q in (0, 1): p.add(("red", "yellow")[q], tube([(s * 0.42, 1.0, 0.48), (s * (0.62 + 0.1 * q), 0.7, 0.62), (s * (0.60 + 0.1 * q), 0.20, 0.62), (s * 1.0, 0.03, 0.8 + 0.2 * q), (s * 1.9, 0.03, 1.0 + 0.2 * q)], 0.028, 8))
    p.add("yellow", box((0, 0.42, -0.285), (0.50, 0.07, 0.02), 0.006))
    for i in range(-2, 3): p.add("dark", box((i * 0.10, 0.42, -0.297), (0.035, 0.07, 0.006), 0.002, (Z, 25)))
    p.write()

    p = Prop("cuffs")
    for s in (-1, 1):
        p.add("steel", ring((s * 0.40, 0.775, -0.16), Z, 0.085, 0.026, 24)); p.add("steel", ring((s * 0.40, 0.775, -0.10), Z, 0.085, 0.020, 24)); p.add("red", ball((s * 0.40, 0.87, -0.13), 0.022))
        p.add("steel", ring((s * 0.17, 0.24, -0.40), Y, 0.10, 0.026, 24)); p.add("red", ball((s * 0.17, 0.24, -0.51), 0.022))
    p.write()

    p = Prop("helm")                                        # y 0: the rim
    p.add("steel", spin((0, 0, 0), Y, [(0.27, -0.02), (0.30, 0), (0.29, 0.05), (0.27, 0.15), (0.20, 0.25), (0.10, 0.30), (0, 0.31)], 32)); p.add("brass", ring((0, 0.01, 0), Y, 0.295, 0.026, 36)); p.add("cyan", ring((0, 0.085, 0), Y, 0.288, 0.013, 36))
    for i in range(6): t = i * np.pi / 3 + 0.3; p.add("brass", spin((math.cos(t) * 0.26, 0.15, math.sin(t) * 0.26), (math.cos(t), 0.4, math.sin(t)), [(0.034, 0), (0.034, 0.05), (0.014, 0.08), (0, 0.08)], 12)); p.add("cyan", ball((math.cos(t) * 0.35, 0.187, math.sin(t) * 0.35), 0.024, 10))
    for i in range(5): p.add("brass", ring((0, 0.36 + i * 0.05, 0), Y, 0.075, 0.020, 18))
    p.add("steel", can((0, 0.28, 0), Y, 0.055, 2.9)); 
    for s in (-1, 1): p.add("red" if s > 0 else "yellow", tube([(s * 0.12, 0.27, 0.05), (s * 0.34, 0.5, 0.12), (s * 0.20, 1.1, 0.1), (s * 0.26, 2.0, 0.1), (s * 0.12, 3.0, 0.05)], 0.026, 8))
    p.write()

    p = Prop("gate")                                        # the portal in the roof
    p.add("void", can((0, 0, 0), Y, 0.62, 0.03, 0.01, 36)); p.add("violet", ring((0, 0.0, 0), Y, 0.64, 0.055, 44)); p.add("lilac", ring((0, -0.01, 0), Y, 0.46, 0.022, 40)); p.add("violet", ring((0, -0.01, 0), Y, 0.26, 0.018, 32)); p.write()

    p = Prop("console")
    p.add("slate", box((0, 0.20, 0), (0.44, 0.40, 0.34), 0.03)); p.add("steel", box((0, 0.42, 0), (0.50, 0.06, 0.40), 0.02)); p.add("dark", box((0, 0.46, 0), (0.34, 0.03, 0.24), 0.01)); p.add("yellow", box((0, 0.30, -0.175), (0.40, 0.05, 0.015), 0.005))
    for s in (-1, 1): p.add("brass", box((s * 0.07, 0.50, 0.0), (0.02, 0.08, 0.10), 0.006)); p.add("fire", ball((s * 0.16, 0.47, -0.12), 0.026)); p.add("cyan", box((s * 0.10, 0.18, -0.175), (0.10, 0.10, 0.015), 0.005))
    p.write()
    p = Prop("switch")                                      # its pivot at 0, its handle 0.2 up
    p.add("steel", can((-0.09, 0, 0), X, 0.026, 0.18, 0.005, 14)); p.add("brass", box((-0.055, 0.09, 0), (0.018, 0.19, 0.034), 0.005)); p.add("brass", box((0.055, 0.09, 0), (0.018, 0.19, 0.034), 0.005)); p.add("dark", box((0, 0.185, 0), (0.14, 0.022, 0.034), 0.006)); p.add("red", can((-0.075, 0.215, 0), X, 0.030, 0.15, 0.01, 16))
    p.write()


def scene():
    B, V = 0, 1
    r = lambda v: round(v, 3)
    k = lambda t, **q: dict(t=r(t), **{a: r(b) if isinstance(b, float) else b for a, b in q.items()})
    sfx = lambda t, s, vol=0.9, **q: k(t, actor=B, sfx=s, vol=vol, **q)
    fx = lambda t, a, kind, p, **q: k(t, actor=a, fx=kind, at=list(p), **q)
    head = SEAT + 1.0
    clips = [k(0, actor=B, clip="Darwin_Portal_Hold", loop=True), k(0.70, actor=B, state="idle", fade=8), k(1.95, actor=B, clip="Darwin_Emote_Laugh", fade=6), k(3.0, actor=B, clip="Darwin_Lair", fade=6, **{"from": PULL - 3.0 and 1.37 - (PULL - 3.0)}),
             k(4.85, actor=B, clip="Darwin_Emote_Laugh", loop=True, fade=8), k(6.45, actor=B, clip="Darwin_Emote_Ponder", fade=8), k(LAST - 0.30, actor=B, clip="Darwin_Smash_D", fade=3), k(LAST + 0.45, actor=B, clip="Darwin_Clap", loop=True, fade=8),
             k(0, actor=V, state="tumble"), k(0.62, actor=V, state="idle", fade=3), k(HITS[0], actor=V, state="hitstun", fade=2), k(6.3, actor=V, state="dizzy", fade=10), k(LAST, actor=V, state="tumble", fade=2)]
    path = [k(0, actor=B, x=DX, y=0, z=DZ, yaw=20), k(0.8, actor=B, yaw=20), k(1.9, actor=B, yaw=62), k(2.9, actor=B, yaw=62), k(3.12, actor=B, yaw=90), k(4.4, actor=B, yaw=90), k(4.85, actor=B, yaw=40), k(END, actor=B, yaw=40),
            k(0, actor=V, x=CX, y=2.7, z=CZ - 0.02, yaw=90, tilt=0, sit=0, zap=0, shock=0, lookYaw=0, lookPitch=0), k(0.18, actor=V, y=2.7), k(0.62, actor=V, y=SEAT, ease="in"), k(0.50, actor=V, sit=0), k(0.62, actor=V, sit=1),
            k(0.72, actor=V, y=SEAT + 0.06), k(0.82, actor=V, y=SEAT)]
    for t, a, u in ((0.95, 0, -10), (1.15, 40, -14), (1.42, -42, -10), (1.62, -10, 16), (1.95, 0, 20), (3.0, 20, 0), (3.6, 35, 4), (3.9, 0, 0)): path.append(k(t, actor=V, lookYaw=a, lookPitch=u))
    path += [k(0.9, actor=V, shock=0), k(1.3, actor=V, shock=0.8), (k(3.9, actor=V, shock=1)), k(4.0, actor=V, shock=0, zap=0), k(4.04, actor=V, zap=1), k(6.28, actor=V, zap=1), k(6.40, actor=V, zap=0), k(6.5, actor=V, lookPitch=0, lookYaw=0), k(6.8, actor=V, lookPitch=-24, lookYaw=12), k(LAST - 0.26, actor=V, zap=0), k(LAST - 0.22, actor=V, zap=1), k(LAST, actor=V, zap=1), k(LAST + 0.01, actor=V, zap=0, sit=1), k(LAST + 0.06, actor=V, sit=0, y=SEAT + 0.2, tilt=0), k(LAST + 0.75, actor=V, y=7.5, tilt=-300, ease="linear")]
    cut = 0.005
    cam = [k(0, x=-0.2, y=2.7, z=-5.2, tx=0.1, ty=1.5, tz=0.3, fov=42, roll=-4), k(0.60, x=0.2, y=1.7, z=-4.3, tx=0.35, ty=1.0, fov=42, roll=0), k(0.92, x=0.25, y=1.6, z=-4.1, tx=0.4, ty=0.95),
           k(0.92 + cut, x=0.98, y=0.98, z=-1.75, tx=CX, ty=0.98, tz=CZ, fov=42, roll=5), k(1.95, x=0.72, y=1.12, z=-1.95, tx=CX, ty=1.18, tz=CZ, fov=42, roll=2),
           k(1.95 + cut, x=DX + 0.75, y=0.30, z=-1.85, tx=DX + 0.02, ty=0.72, tz=DZ, fov=40, roll=-7), k(3.0, x=DX + 0.62, y=0.36, z=-1.55, tx=DX + 0.02, ty=0.78, tz=DZ, fov=38, roll=-5),
           k(3.0 + cut, x=DX - 0.95, y=0.98, z=-1.50, tx=DX - 0.22, ty=0.56, tz=-0.36, fov=34, roll=0), k(PULL + 0.12, x=DX - 0.88, y=0.92, z=-1.38, tx=DX - 0.24, ty=0.54, tz=-0.38, fov=30),
           k(PULL + 0.12 + cut, x=0.15, y=1.1, z=-4.9, tx=0.25, ty=1.2, tz=0.4, fov=44, roll=0), k(4.62, x=0.35, y=1.0, z=-3.6, tx=0.45, ty=1.1, tz=0.4, fov=44),
           k(4.62 + cut, x=0.92, y=1.30, z=-1.50, tx=CX, ty=1.20, tz=CZ, fov=36, roll=9), k(5.22, x=0.76, y=1.25, z=-1.22, tx=CX, ty=1.20, tz=CZ, fov=36, roll=13),
           k(5.22 + cut, x=2.35, y=0.30, z=-1.35, tx=0.45, ty=0.95, tz=0.2, fov=46, roll=-10), k(5.75, x=2.10, y=0.34, z=-1.55, tx=0.40, ty=1.0, tz=0.2, fov=46, roll=-7),
           k(5.75 + cut, x=DX - 0.55, y=0.80, z=-1.85, tx=DX + 0.55, ty=0.92, tz=0.1, fov=42, roll=5), k(6.38, x=DX - 0.50, y=0.80, z=-1.70, tx=DX + 0.60, ty=0.92, tz=0.1, fov=42, roll=3),
           k(6.38 + cut, x=0.62, y=1.05, z=-2.05, tx=CX, ty=1.02, tz=CZ, fov=38, roll=0), k(LAST - 0.27, x=0.60, y=1.05, z=-1.75, tx=CX, ty=1.05, tz=CZ, fov=38),
           k(LAST - 0.27 + cut, x=0.0, y=0.50, z=-4.4, tx=0.2, ty=1.15, tz=0.3, fov=46, roll=-3), k(LAST + 0.10, x=0.0, y=0.42, z=-4.5, tx=0.2, ty=1.5, fov=48), k(LAST + 0.55, y=0.40, ty=3.4, fov=50, roll=2), k(END, y=0.45, z=-4.3, tx=-0.4, ty=1.2, fov=44, roll=0)]
    TOP = [(-1.05, 2.12, 1.55), (2.15, 2.12, 1.55)]
    crown, tips = [CX, HELM + 0.36, CZ + 0.02], [(CX - 0.42, 1.80, CZ + 0.40), (CX + 0.42, 1.80, CZ + 0.40)]
    sets = [dict(model="dar_lab", keys=[k(0)]), dict(model="dar_throne", keys=[k(0, x=CX, z=CZ)]), dict(model="dar_cuffs", on=[0.98, LAST], keys=[k(0, x=CX, z=CZ)]), dict(model="dar_console", keys=[k(0, x=DX + LX, z=LZ + DZ)]),
            dict(model="dar_switch", keys=[k(0, x=DX + LX, y=LY - 0.16, z=LZ + DZ, pitch=32), k(PULL - 0.16, pitch=32), k(PULL, pitch=-62, ease="in"), k(6.40, pitch=-62), k(6.60, pitch=20), k(LAST - 0.30, pitch=20), k(LAST - 0.22, pitch=-70, ease="in")]),
            dict(model="dar_helm", keys=[k(0, x=CX, y=3.0, z=CZ + 0.02), k(1.30, y=3.0), k(1.82, y=HELM, ease="in"), k(1.90, y=HELM + 0.06), k(1.97, y=HELM), k(LAST, y=HELM, roll=0), k(LAST + 0.12, y=3.4, roll=25, ease="linear"), k(LAST + 0.5, y=7.0, roll=140, ease="linear")])]
    sets.append(dict(model="dar_gate", on=[0, 0.9], keys=[k(0, x=CX, y=3.0, z=CZ, sx=0.05, sy=1, sz=0.05), k(0.16, sx=1.15, sz=1.15, ease="out"), k(0.24, sx=1, sz=1), k(0.60, sx=1, sz=1, yaw=140), k(0.88, sx=0.02, sz=0.02, yaw=220, ease="in")]))
    for x, _, z in TOP: sets.append(dict(model="dar_tower", keys=[k(0, x=x, z=z)]))
    def bolt(on, frm, to, col="#7fd8ff", size=(1, 1)): sets.append(dict(bolt=col, on=[r(q) for q in on], to=[r(q) for q in to], size=[*size, 1], keys=[k(0, x=float(frm[0]), y=float(frm[1]), z=float(frm[2]))]))
    for a, b in ((PULL + 0.10, 6.34), (LAST - 0.24, LAST + 0.10)):
        big = 1.7 if b > 7 else 1
        for i, c in enumerate(TOP):
            bolt((a, b), c, crown, size=(1.25 * big, 1)); bolt((a + 0.1, b), c, tips[i], "#b98cff", (0.8 * big, 1.1)); bolt((a + 0.2, b), c, (c[0] * 1.35, 3.4, 1.2), "#7fd8ff", (0.6, 1.3))
        bolt((a, b), tips[0], crown, "#c9a6ff", (0.7, 0.6)); bolt((a, b), tips[1], crown, "#c9a6ff", (0.7, 0.6))
        for chain in (["hand.l", "lowerarm.l", "upperarm.l", "chest", "head"], ["hand.r", "lowerarm.r", "upperarm.r", "chest", "hips"], ["foot.l", "lowerleg.l", "upperleg.l", "hips"], ["foot.r", "lowerleg.r", "upperleg.r", "hips", "head"]):
            sets.append(dict(bolt="#7fd8ff", bones=chain, on=[r(max(a, HITS[0] - 0.03)), r(min(b, LAST))], size=[0.42 * big, 0.6, 1]))
    for a, b in ((PULL + 0.02, PULL + 0.12), (LAST - 0.24, LAST - 0.1)): bolt((a, b), (DX + LX, LY - 0.05, LZ + DZ), (DX + LX, LY + 0.25, LZ + DZ - 0.1), "#ffe27a", (0.6, 0.5))
    ev = [sfx(0, "darwin/portal", 0.9), sfx(0.05, "darwin/hum_1", 0.5), fx(0.16, V, "ring", (0, -0.5, 0), color="#b05cff", size=1.6), fx(0.62, V, "dust", (0, -0.4, 0), size=1.1), sfx(0.62, "combat/hit_boom_1", 0.6), dict(t=0.62, actor=V, shake=1.4, dur=0.25),
          sfx(0.98, "darwin/strap", 1.0), sfx(1.03, "darwin/gauntlet_on", 0.8), fx(0.98, V, "boardSparks", (-0.40, 0.28, -0.2), count=8), fx(0.98, V, "boardSparks", (0.40, 0.28, -0.2), count=8), dict(t=0.98, actor=V, shake=0.7, dur=0.15),
          sfx(1.32, "darwin/servo_1", 0.9), sfx(1.82, "darwin/gauntlet_on", 1.0), dict(t=1.82, actor=V, shake=0.9, dur=0.18), sfx(2.02, "voice/darwin_laugh", 1.0), sfx(2.05, "darwin/hum_2", 0.6), sfx(3.05, "darwin/hum_3", 0.7),
          sfx(PULL - 0.04, "darwin/lever", 1.0), dict(t=PULL, actor=B, shake=1.0, dur=0.15), fx(PULL + 0.02, B, "boardSparks", (LX, LY, LZ), color="#ffe27a", count=14), sfx(PULL + 0.06, "darwin/lair_charge", 1.0), sfx(PULL + 0.12, "darwin/lair_beam", 0.9),
          sfx(4.86, "voice/darwin_laugh", 0.55), sfx(6.34, "darwin/fall", 0.8), sfx(6.55, "darwin/lever", 0.5), sfx(6.62, "voice/darwin_taunt_1", 0.9), sfx(LAST - 0.26, "darwin/lever", 1.0), sfx(LAST - 0.22, "darwin/lair_beam", 1.0),
          sfx(LAST, "combat/hit_boom_1", 1.0), sfx(LAST, "darwin/zap_big", 1.0), sfx(LAST + 0.04, "combat/hit_boom_2", 0.9), dict(t=LAST, actor=V, shake=2.8, dur=0.7), fx(LAST + 0.01, B, "explosion", (CX - DX, 0.8, 0), size=2.4), fx(LAST + 0.02, B, "ring", (CX - DX, 0.7, 0), color="#7fd8ff", size=3.2),
          fx(LAST + 0.02, B, "burst", (CX - DX, 1.0, 0), color="#7fd8ff", size=2.6), fx(LAST + 0.42, B, "dustHaze", (CX - DX, 0.6, 0), count=6, size=1.4), sfx(LAST + 0.42, "briggs/rocks", 0.8), sfx(LAST + 0.5, "voice/darwin_victory", 0.9)]
    for i, h in enumerate(HITS): ev += [dict(t=h, actor=V, hit=0.6, dir=(-1) ** i * 60, at=[0, 0.4, -0.4]), sfx(h, "darwin/zap_big" if i % 2 == 0 else "darwin/zap_%d" % (i % 3 + 1), 1.0), dict(t=h, actor=V, shake=1.2, dur=0.25), fx(h, V, "boardSparks", (0, 0.7, -0.3), count=12), fx(h, V, "flash", (0, 0.6, 0.2), color="#7fd8ff", size=1.5)]
    em = [{"from": 4.05, "to": 6.3, "fx": "boardSparks", "actor": V, "at": [0, 1.05, -0.3], "rate": 9, "size": 0.8}, {"from": 5.2, "to": 7.0, "fx": "smoke", "actor": V, "at": [0, 1.1, 0], "rate": 7, "size": 0.7}, {"from": LAST + 0.1, "to": END, "fx": "smoke", "actor": B, "at": [CX - DX, 0.7, 0], "rate": 9, "size": 1.1}]
    for q in clips: q.setdefault("actor", 0)
    return dict(title="Lair", end=END, bg="#0b0a16", cinema=False, silent=[0, END], white=[[PULL + 0.12, 0.22], [LAST, 0.45]], actors=[dict(char="victim")], status=dict(sounds="his own, and the shared hits"),
                light=dict(sun="#c9d6ff", power=0.95, pitch=48, yaw=-28, sky="#5a5f9a", mid="#443f72", ground="#1d1a35", rim="#a06bff", rimAmt=0.8),
                clips=sorted(clips, key=lambda c: c["t"]), path=sorted(path, key=lambda c: c["t"]), camera=cam, events=sorted(ev, key=lambda c: c["t"]), emitters=em, set=sets)


if __name__ == "__main__":
    models()
    f = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../../BrawlCircuit/Assets/StreamingAssets/data/breakers.json")
    raw = open(f, encoding="utf8", newline="").read()
    d = json.loads(raw); d["scenes"]["darwin_lair"] = scene()
    nl = "\r\n" if "\r\n" in raw else "\n"
    open(f, "w", encoding="utf8", newline="").write(json.dumps(d, indent=1, ensure_ascii=False).replace("\n", nl) + (nl if raw.endswith("\n") else ""))
