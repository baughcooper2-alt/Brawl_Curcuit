"""The crowd: small sculpted people, posed and rendered to the sheets the game flips through.
blender -b --python fans.py -- <backdrops/crowd folder>      writes fans-a..d.png (4 x 4 frames, 12 a second, 8 fans a frame)"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy  # noqa: E402

bpy.ops.wm.read_factory_settings(use_empty=True)
from stagekit import A, Field, K, Shape, fbm, load, make, np, norm, png_save, prism, rod, smooth  # noqa: E402,F401

FRAMES, W, H = 16, 64, 128
DIM = .82                                                                   # the stands are darker than the ring: the fighters stand out
SKIN = [K(236, 188, 156), K(214, 158, 120), K(178, 118, 82), K(128, 82, 58), K(92, 58, 44), K(224, 172, 134)]
HAIR = [K(40, 30, 28), K(74, 46, 32), K(120, 74, 42), K(178, 130, 74), K(130, 50, 34), K(196, 190, 186), K(60, 52, 60)]
CLOTH = [K(52, 76, 140), K(160, 56, 48), K(206, 148, 56), K(70, 110, 116), K(96, 66, 136), K(196, 190, 180), K(62, 66, 84), K(98, 116, 66), K(180, 96, 52)]
ACT = ['cheer', 'wave', 'clap', 'finger', 'fist', 'scarf', 'bounce', 'flag']


def material(name, rough=.8, texture=True):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    n = m.node_tree
    p = n.nodes['Principled BSDF']
    c = n.nodes.new('ShaderNodeVertexColor')
    c.layer_name = 'c'
    n.links.new(c.outputs[0], p.inputs['Base Color'])
    p.inputs['Roughness'].default_value = rough
    return m


MAT = material('fan')


def solid(name, F, colour, tris=2600):
    """A sculpted field as an object, painted by the vertex."""
    v, f = F.mesh()
    o = make(name, v, f, tris)
    paint(o, colour)
    return o


def paint(o, colour):
    me = o.data
    p = np.array([v.co[:] for v in me.vertices])
    n = np.array([v.normal[:] for v in me.vertices])
    c = colour(p, n) if callable(colour) else np.broadcast_to(colour, p.shape)
    t = fbm(p * 7, len(o.name), 3)
    c = np.clip(c * (.82 + .34 * t)[:, None], 0, 1) ** 2.2                   # (as light)
    a = me.color_attributes.new('c', 'FLOAT_COLOR', 'POINT')
    a.data.foreach_set('color', np.concatenate([c, np.ones((len(c), 1))], 1).astype(np.float32).ravel())
    me.materials.append(MAT)


def ball(c, r):
    c, r = A(*c), np.broadcast_to(np.asarray(r, float), 3)
    return Shape(lambda p: ((np.linalg.norm((p - c) / r, axis=1) - 1) * r.min()).astype(np.float32), c - r, c + r)


def limb(name, r0, r1, colour):
    """A sausage 1 long up z, stretched into place each frame."""
    n, k = 10, 9
    t = np.linspace(0, np.pi, k)
    V = []
    for a in t:
        z, s = -np.cos(a), np.sin(a)
        r = r0 + (r1 - r0) * (z * .5 + .5)
        V += [(r * s * np.cos(b), r * s * np.sin(b), (0 if z < 0 else 1) + z * r) for b in np.arange(n) * 2 * np.pi / n]
    f = [(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(k - 1) for j in range(n)]
    o = make(name, np.array(V), f, 0)
    paint(o, colour)
    return o


def place(o, a, b):
    from mathutils import Matrix, Vector
    d = Vector(b) - Vector(a)
    q = Vector((0, 0, 1)).rotation_difference(d)
    o.matrix_world = Matrix.LocRotScale(Vector(a), q, Vector((1, 1, d.length)))


class Fan:
    def __init__(self, i, x, rng):
        self.x, self.rng = x, rng
        self.act = ACT[(i + rng.integers(0, 3) * 0) % 8]
        self.ph = rng.integers(0, FRAMES)
        skin, hair = SKIN[rng.integers(len(SKIN))], HAIR[rng.integers(len(HAIR))]
        cl = CLOTH[(i * 5 + rng.integers(9)) % len(CLOTH)]
        cl2 = CLOTH[(i * 5 + 3 + rng.integers(9)) % len(CLOTH)]
        self.skin_ = skin
        self.w = rng.uniform(.92, 1.14)
        w = self.w
        T = Field((-.44, -.26, -.10), (.44, .28, .86), .020)
        T.add(rod((0, .02, .02), (0, .0, .44), .200 * w, .215 * w))
        T.add(rod((-.17 * w, 0, .52), (.17 * w, 0, .52), .100, .100), .10)
        T.add(rod((0, 0, .55), (0, -.01, .70), .072, .070), .05)
        kind = rng.integers(3)

        def body(p, n):
            c = np.broadcast_to(cl, p.shape).copy()
            z = p[:, 2]
            if kind == 0:
                c[(z > .26) & (z < .38)] = cl2
            elif kind == 1:
                c[np.abs(p[:, 0]) > .15 * w] = cl2
            else:
                c[(np.abs(p[:, 0]) < .035) & (p[:, 1] < 0)] = cl2 * 1.1
            c[z > .615 + .06 * (np.abs(p[:, 0]) > .05)] = skin
            return c * (.72 + .28 * smooth(-.05, .5, z))[:, None]
        self.body = solid('body', T, body, 7000)
        # the head: skull, jaw, nose, ears, brow; eyes and an open mouth painted
        E = Field((-.30, -.32, -.26), (.30, .32, .42), .0145)
        E.add(ball((0, .01, .05), (.150, .165, .165)))
        E.add(ball((0, -.035, -.055), (.108, .118, .105)), .06)
        E.add(ball((0, -.165, -.005), (.028, .036, .038)), .025)
        E.add(rod((-.075, -.135, .055), (.075, -.135, .055), .020), .02)
        for m in (-1, 1):
            E.add(ball((m * .152, .02, .0), (.022, .036, .046)), .012)
            E.cut(ball((m * .058, -.170, .022), (.030, .018, .020)), .015)
        E.cut(ball((0, -.160, -.082), (.050, .030, .026)), .010)

        def face(p, n):
            c = np.broadcast_to(skin, p.shape).copy()
            x, y, z = p.T
            for m in (-1, 1):
                d = np.hypot((x - m * .058) / .030, (z - .022) / .018)
                c[(d < 1.0) & (y < -.08)] = K(230, 226, 214)
                c[(np.hypot(x - m * .054, z - .020) < .015) & (y < -.08)] = K(30, 24, 26)
                c[(np.abs(np.abs(x) - .060) < .036) & (np.abs(z - .064 + .22 * (np.abs(x) - .06)) < .010) & (y < -.08)] = hair * .8
            c[(np.hypot(x / .050, (z + .082) / .026) < 1) & (y < -.06)] = K(96, 34, 34)
            c[(np.abs(x) < .038) & (np.abs(z + .064) < .009) & (y < -.06)] = K(232, 226, 212)
            c = c + (.05 * np.exp(-((np.abs(x) - .085) ** 2 + (z + .03) ** 2) / .0014) * (y < 0))[:, None] * A(1, -.2, -.2)
            return c
        self.head = solid('head', E, face, 4200)
        style = rng.integers(7)
        G = Field((-.34, -.34, -.30), (.34, .36, .46), .0165)
        top = ball((0, .025, .070), (.168, .180, .172))
        G.add(top)
        G.keep(lambda p: (-(p[:, 2] - .085 - .55 * np.minimum(0, -p[:, 1] - .02) * -1 * 0 + .42 * np.maximum(0, p[:, 1] + .06))).astype(np.float32), .012)
        cap = False
        if style == 0:
            for a in np.linspace(-1.1, 1.1, 7):                                # spikes
                for b in (-.4, .3, .9):
                    d = norm(A(np.sin(a), np.sin(b) * .9 - .2, 1.0))
                    G.add(rod(A(0, .02, .07) + d * .13, A(0, .02, .07) + d * (.26 + .03 * np.cos(9 * a + b)), .050, .008), .02)
        elif style == 1:
            G.add(ball((0, .10, .26), .085), .03)                              # a bun
        elif style == 2:                                                       # long hair
            for m in (-1, 1):
                G.add(rod((m * .13, .06, .08), (m * .165, .05, -.20), .070, .040), .04)
            G.add(rod((0, .13, .05), (0, .14, -.22), .12, .09), .05)
        elif style == 3:                                                       # a big round cloud of curls
            for q in np.random.default_rng(i).normal(size=(34, 3)):
                q = q / np.linalg.norm(q) * A(.17, .16, .15)
                if q[2] > -.04 and not (q[1] < -.09 and q[2] < .06):
                    G.add(ball(q + A(0, .04, .12), .070), .012)
        elif style in (4, 5):                                                  # a cap; a woolly hat
            cap = True
            G.add(ball((0, .02, .085), (.180, .190, .165)), .01)
            G.keep(lambda p: (.075 - p[:, 2]).astype(np.float32), .01)
            if style == 4:
                G.add(prism([(-.11, -.33), (.11, -.33), (.13, -.13), (-.13, -.13)], .080, .100, .012), .02)
            else:
                G.add(ball((0, .02, .27), .052), .006)
        else:
            G.add(rod((0, -.12, .20), (0, .14, .20), .05), .05)                # swept back
        hc = cl2 if cap else hair
        self.hair = solid('hair', G, lambda p, n: hc * (.80 + .30 * np.sin(p[:, 0] * 60 + p[:, 1] * 18) * (0 if cap else 1) * .5 + .15 * n[:, 2])[:, None], 2600)
        sl = cl if rng.random() < .6 else skin
        self.arm = [(limb('ua', .072, .060, cl), limb('fa', .058, .046, sl), solid('hand', Field((-.09,) * 3, (.09,) * 3, .012).add(ball((0, 0, 0), (.060, .055, .066))).add(ball((.03, -.03, .03), .03), .02), skin, 300)) for _ in (0, 1)]
        self.prop = None
        if self.act == 'finger':                                               # a foam finger
            P = Field((-.20, -.10, -.14), (.20, .10, .50), .016)
            P.add(ball((0, 0, .08), (.135, .06, .15)))
            P.add(rod((-.035, 0, .12), (-.035, 0, .40), .052, .046), .02)
            P.add(rod((.08, 0, .08), (.135, 0, .16), .040), .02)
            self.prop = solid('prop', P, CLOTH[2] * 1.12, 900)
        elif self.act == 'scarf':
            self.prop = 'scarf'
        elif self.act == 'flag':
            self.prop = 'flag'
        self.cl2, self.cl = cl2, cl
        self.cloth = None

    def strip(self, V, f, col):
        if self.cloth:
            bpy.data.objects.remove(self.cloth)
        o = make('cloth', V, f, 0)
        paint(o, col)
        self.cloth = o

    def pose(self, fr):
        t = 2 * np.pi * ((fr + self.ph) % FRAMES) / FRAMES
        s, c, s2 = np.sin(t), np.cos(t), np.sin(2 * t)
        up = lambda q: .5 - .5 * np.cos(q)
        bob, lean, nod = .015 * s2, .03 * s, .06 * s2
        w = self.w
        rest = lambda m: A(m * .20, -.24, .16)
        L, R = rest(-1), rest(1)
        a = self.act
        if a == 'cheer':
            k = up(2 * t)
            L, R = A(-.27 - .03 * s, -.06, .98 + .17 * k), A(.27 - .03 * s, -.06, .98 + .17 * k)
            bob = .055 * k
        elif a == 'wave':
            R = A(.30 + .13 * np.sin(2 * t), -.08, 1.12 + .03 * np.cos(2 * t))
        elif a == 'clap':
            k = up(3 * t) ** 1.6
            L, R = A(-.045 - .13 * k, -.22, .66 + .03 * s), A(.045 + .13 * k, -.22, .66 + .03 * s)
        elif a == 'finger':
            R = A(.21 + .05 * s, -.07, 1.02 + .12 * up(2 * t))
            bob = .035 * up(2 * t)
        elif a == 'fist':
            k = up(2 * t)
            R = A(.27, -.12, .92 + .22 * k)
            bob = .04 * k
        elif a == 'scarf':
            L, R = A(-.31 + .06 * s, -.08, 1.06 + .03 * s2), A(.31 + .06 * s, -.08, 1.06 + .03 * s2)
            lean = .07 * s
        elif a == 'bounce':
            k = up(2 * t)
            L, R = A(-.25, -.22, .60 + .12 * k), A(.25, -.22, .60 + .12 * k)
            bob = .085 * k
        elif a == 'flag':
            R = A(.20 + .16 * s, -.10, .98 + .05 * np.abs(c))
        o = A(self.x, 0, bob)
        from mathutils import Euler, Vector
        self.body.location = Vector(o)
        self.body.rotation_euler = Euler((0, lean, 0))
        hd = o + A(lean * .74, -.02, .79)
        for h in (self.head, self.hair):
            h.location = Vector(hd)
            h.rotation_euler = Euler((nod - .04, lean * .9, .12 * np.sin(t + self.x)))
        for m, H_, (ua, fa, ha) in ((-1, L, self.arm[0]), (1, R, self.arm[1])):
            S_ = o + A(m * .205 * w + lean * .5, 0, .53)
            H_ = H_ + o
            d = H_ - S_
            l, a1, a2 = np.linalg.norm(d), .29, .29
            l = min(l, a1 + a2 - .004)
            H_ = S_ + norm(d) * l
            pole = norm(A(m * 1.0, .1, -.35))
            pole = norm(pole - norm(d) * (pole @ norm(d)))
            x = (a1 ** 2 - a2 ** 2 + l * l) / (2 * l)
            E_ = S_ + norm(d) * x + pole * np.sqrt(max(1e-5, a1 ** 2 - x * x))
            place(ua, S_, E_)
            place(fa, E_, H_)
            ha.location = Vector(H_ + norm(H_ - E_) * .03)
            if m > 0:
                R = H_
            else:
                L = H_
        if self.act == 'finger':
            self.prop.location = Vector(R + A(0, -.03, .02))
            self.prop.rotation_euler = Euler((0, .22 * s, 0))
        elif self.act == 'scarf':
            n = 12
            V = []
            for i in range(n + 1):
                q = i / n
                p = L + (R - L) * (q * 1.3 - .15) + A(0, -.05 + .02 * np.sin(q * 9 + t * 2), -.05 * np.sin(np.pi * q) + (.0 if .1 < q < .9 else -.05))
                V += [p + A(0, 0, .065), p - A(0, 0, .065)]
            i = np.arange(n)
            band = lambda p, n_: np.where((np.floor((p[:, 0] - self.x) / .085) % 2 == 0)[:, None], self.cl2, CLOTH[5])
            self.strip(np.array(V), [(2 * k, 2 * k + 1, 2 * k + 3, 2 * k + 2) for k in i], band)
        elif self.act == 'flag':
            top = R + A(.10 * s, 0, .52)
            n, V = 10, []
            sd = -1 if c > 0 else 1
            for i in range(n + 1):
                q = i / n
                b = R + (top - R) * .42
                sway = .045 * np.sin(q * 6 - t * 2) * q
                V += [top + A(-.40 * q, 0, sway - .05 * q), b + A(-.40 * q, 0, sway - .05 * q)]
            V += [R + A(-.012, -.01, -.1), R + A(.012, -.01, -.1), top + A(.012, -.01, .02), top + A(-.012, -.01, .02)]
            m_ = len(V) - 4
            col = lambda p, n_: np.where((np.arange(len(p)) >= m_)[:, None], K(120, 84, 58), np.where((np.arange(len(p)) % 2 == 0)[:, None], self.cl2, self.cl2 * .9))
            self.strip(np.array(V), [(2 * k, 2 * k + 1, 2 * k + 3, 2 * k + 2) for k in range(n)] + [(m_, m_ + 1, m_ + 2, m_ + 3)], col)


SUNS = (((-.5, -.8, 1.1), 2.6, (1, .92, .80)), ((.7, .55, .9), 2.6, (.55, .74, 1)), ((-.9, .6, .5), 1.4, (1, .62, .36)))


def render(out, name='fans', sheets='abcd', person=Fan, seed=100, w_=W, h=H, mid=.84, pitch=0.0, dim=DIM, sky=(.36, .40, .62, 1), amb=.75, suns=SUNS):
    """The sheets: 16 frames of 8 people side by side. mid: the height the picture is centred on; pitch: how far it looks down."""
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_EEVEE'
    sc.render.film_transparent = True
    sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y = w_ * 8 * 2, h * 2
    sc.render.image_settings.file_format = 'PNG'
    sc.render.image_settings.color_mode = 'RGBA'
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c'))
    sc.collection.objects.link(cam)
    sc.camera = cam
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = 8 * .86
    cam.location, cam.rotation_euler = (3.5 * .86, -6, mid + 6 * np.tan(pitch)), (np.pi / 2 - pitch, 0, 0)
    wd = bpy.data.worlds.new('w')
    sc.world = wd
    wd.use_nodes = True
    wd.node_tree.nodes['Background'].inputs[0].default_value = sky
    wd.node_tree.nodes['Background'].inputs[1].default_value = amb
    from mathutils import Vector
    for d, e, c in suns:
        s = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN'))
        s.data.energy, s.data.color, s.data.angle = e, c, .2
        s.rotation_euler = (-Vector(d)).to_track_quat('-Z', 'Y').to_euler()
        sc.collection.objects.link(s)
    tmp = os.path.join(bpy.app.tempdir, 'f.png')
    sc.render.filepath = tmp
    for k, sh in enumerate(sheets):
        rng = np.random.default_rng(seed + k)
        keep = {cam, *[o for o in bpy.data.objects if o.type == 'LIGHT']}
        fans = [person(i, i * .86, rng) for i in range(8)]
        sheet = np.zeros((h * 4, w_ * 8 * 4, 4), np.float32)
        for fr in range(FRAMES):
            for f in fans:
                f.pose(fr)
            bpy.ops.render.render(write_still=True)
            a = load(tmp)
            rgb, al = a[..., :3] * a[..., 3:], a[..., 3:]
            q = lambda z: z.reshape(h, 2, w_ * 8, 2, -1).mean((1, 3))
            rgb, al = q(rgb), q(al)
            rgb = rgb / np.maximum(al, 1e-4)
            y, x = fr // 4 * h, fr % 4 * w_ * 8
            sheet[y:y + h, x:x + w_ * 8] = np.concatenate([rgb * dim, al], 2)
        m = sheet[..., 3] > .02                                                     # colour under the clear parts too, for clean edges when small
        from stagekit import finish
        sheet[..., :3] = finish.spread(sheet[..., :3], m, 6)
        png_save(sheet, os.path.join(out, f'{name}-{sh}.png'))
        print('sheet', sh)
        for o in list(bpy.data.objects):
            if o not in keep:
                bpy.data.objects.remove(o)


if __name__ == '__main__':
    argv = sys.argv[sys.argv.index('--') + 1:]
    render(argv[0], sheets=argv[1] if len(argv) > 1 else 'abcd')
