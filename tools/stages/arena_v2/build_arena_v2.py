# Assemble Brawl Circuit Arena V2's set from the supplied FBX packs into one GLB for SceneryStage.
#   blender -b --python build_arena_v2.py -- <src dir> <old arena.glb> <logo.png> <out.glb> <seats.json> [<shell scale>]
# Placements are given in the game's (Unity) units: Unity (x, y, z) = Blender (-x, -y... see U2B). Every asset's front
# (Blender -Y) is turned to face the gameplay camera (Unity -z).
import bpy, sys, os, json, math, mathutils, bmesh

argv = sys.argv[sys.argv.index("--") + 1:]
SRC, OLD, LOGO, OUT, SEATS = argv[:5]
SHELL = float(argv[5]) if len(argv) > 5 else 1.3
KIT = os.path.join(SRC, "Brawl-Circuit-Arena-Kit-Unity", "BrawlCircuit-Arena-Kit")
TEX = os.path.join(KIT, "Textures")

def U2B(u):  # Unity world position -> Blender (glTF exporter Y-up, GlbLoader mirrors x)
    return mathutils.Vector((-u[0], -u[2], u[1]))

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene

def load_img(path):
    return bpy.data.images.load(path, check_existing=True)

# ---- materials --------------------------------------------------------------------------------------------------
def pbr_material(name, base, normal, mr):
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial"); bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    nt.links.new(bsdf.outputs[0], out.inputs[0])
    tb = nt.nodes.new("ShaderNodeTexImage"); tb.image = load_img(base); nt.links.new(tb.outputs[0], bsdf.inputs["Base Color"])
    tn = nt.nodes.new("ShaderNodeTexImage"); tn.image = load_img(normal); tn.image.colorspace_settings.name = "Non-Color"
    nm = nt.nodes.new("ShaderNodeNormalMap"); nt.links.new(tn.outputs[0], nm.inputs["Color"]); nt.links.new(nm.outputs[0], bsdf.inputs["Normal"])
    tm = nt.nodes.new("ShaderNodeTexImage"); tm.image = load_img(mr); tm.image.colorspace_settings.name = "Non-Color"
    sep = nt.nodes.new("ShaderNodeSeparateColor"); nt.links.new(tm.outputs[0], sep.inputs[0])
    nt.links.new(sep.outputs[1], bsdf.inputs["Roughness"]); nt.links.new(sep.outputs[2], bsdf.inputs["Metallic"])
    return m

def flat_material(name, rgba, image=None, metal=0.0, rough=0.6):
    m = bpy.data.materials.new(name); m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = rgba
    bsdf.inputs["Metallic"].default_value = metal; bsdf.inputs["Roughness"].default_value = rough
    if image:
        t = m.node_tree.nodes.new("ShaderNodeTexImage"); t.image = load_img(image)
        m.node_tree.links.new(t.outputs[0], bsdf.inputs["Base Color"])
    return m

MATS = {
    "trim": pbr_material("bc_trim", *[os.path.join(TEX, f"BC_Arena_Trim_{k}.png") for k in ("BaseColor", "Normal", "MetallicRoughness")]),
    "main": pbr_material("bc_maindeck", *[os.path.join(TEX, f"BC_Arena_MainDeck_{k}.png") for k in ("BaseColor", "Normal", "MetallicRoughness")]),
    "float": pbr_material("bc_floatdeck", *[os.path.join(TEX, f"BC_Arena_FloatDeck_{k}.png") for k in ("BaseColor", "Normal", "MetallicRoughness")]),
    # the far set (stands, booth, tunnels): the trim's colour with flat metal / roughness, no normal map: their normal
    # maps don't read at that distance and the full PBR path over most of the screen cost ~2.4 ms at 1080p (GTX 1650)
    "trim_far": flat_material("bc_trim_far", (1, 1, 1, 1), os.path.join(TEX, "BC_Arena_Trim_BaseColor.png"), 0.35, 0.5),
    "display": flat_material("glow_display", (1, 1, 1, 1), LOGO),
    "glass": flat_material("glass_booth", (0.16, 0.42, 0.62, 1), None, 0.0, 0.1),
}
emis_cache = {}

def emission_material(src):
    key = src.name.split(".")[0]
    if key in emis_cache: return emis_cache[key]
    col = (0.3, 0.9, 1.0, 1)
    if src.node_tree:
        for n in src.node_tree.nodes:
            if n.type == "BSDF_PRINCIPLED":
                e = n.inputs.get("Emission Color")
                if e is not None and max(e.default_value[:3]) > 0.01: col = tuple(e.default_value[:3]) + (1,)
                elif max(n.inputs["Base Color"].default_value[:3]) > 0.01: col = tuple(n.inputs["Base Color"].default_value[:3]) + (1,)
            elif n.type == "EMISSION":
                col = tuple(n.inputs["Color"].default_value[:3]) + (1,)
    tag = key.replace("BC_Emission_Arena_", "").lower()
    m = flat_material("glow_" + tag, col)
    print("emission", key, "->", m.name, [round(c, 3) for c in col])
    emis_cache[key] = m
    return m

FAR = [False]

def remap(src):
    n = src.name
    if n.startswith("BC_Arena_SharedTrim"): return MATS["trim_far" if FAR[0] else "trim"]
    if n.startswith("BC_Arena_MainDeck"): return MATS["main"]
    if n.startswith("BC_Arena_FloatDeck"): return MATS["float"]
    if n.startswith("BCSN_Display"): return MATS["display"]
    if n.startswith("BC_Booth_Transparent"): return MATS["glass"]
    if n.startswith("BC_Emission"): return emission_material(src)
    print("unmapped material", n); return src

# ---- import + place ---------------------------------------------------------------------------------------------
def import_fbx(path):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]
    root = [o for o in new if o.parent is None][0]
    for o in new:
        if o.type == "MESH":
            for i, ms in enumerate(o.data.materials):
                if ms: o.data.materials[i] = remap(ms)
    return root, new

def fix_up_faces(o):
    """The standing deck's faces point down in the source: point every face of a flat deck up."""
    me = o.data; bm = bmesh.new(); bm.from_mesh(me)
    flip = [f for f in bm.faces if (o.matrix_world.to_3x3() @ f.normal).z < -0.5 and f.calc_center_median().z > -0.02]
    if flip:
        bmesh.ops.reverse_faces(bm, faces=flip); bm.to_mesh(me); print("flipped", len(flip), "deck faces on", o.name)
    bm.free()

def duplicate_tree(root, objs, name):
    m = {}
    for o in objs:
        c = o.copy()  # shares the mesh data (the GLB keeps one mesh, many nodes)
        bpy.context.collection.objects.link(c); m[o] = c
    for o, c in m.items():
        if o.parent in m: c.parent = m[o.parent]; c.matrix_parent_inverse = o.matrix_parent_inverse.copy()
    r = m[root]; r.name = name
    for o, c in m.items():
        if c is not r: c.name = name + "_" + o.name.split(".")[0]
    return r, list(m.values())

def place(root, at, scale, yaw_deg=0.0):
    root.location = U2B(at)
    root.rotation_mode = "XYZ"
    root.rotation_euler = (0, 0, math.radians(180 + yaw_deg))
    root.scale = (scale, scale, scale)

def chair_islands(root, objs):
    """Each chair (a cluster of islands of the chair meshes), in the asset's own space: (tier, centre, lo, hi)."""
    inv = root.matrix_world.inverted(); out = []
    for o in objs:
        if o.type != "MESH" or "Molded_Chairs" not in o.name: continue
        tier = "lower" if "Lower" in o.name else "upper"
        bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table()
        seen = set(); mw = inv @ o.matrix_world
        for v in bm.verts:
            if v.index in seen: continue
            stack = [v]; isl = []; seen.add(v.index)
            while stack:
                a = stack.pop(); isl.append(a)
                for e in a.link_edges:
                    b = e.other_vert(a)
                    if b.index not in seen: seen.add(b.index); stack.append(b)
            ws = [mw @ p.co for p in isl]
            lo = mathutils.Vector([min(p[i] for p in ws) for i in range(3)]); hi = mathutils.Vector([max(p[i] for p in ws) for i in range(3)])
            out.append((tier, lo, hi))
        bm.free()
    return out

def join_meshes(root, objs, name):
    meshes = [o for o in objs if o.type == "MESH"]
    empties = [o for o in objs if o.type == "EMPTY" and o is not root]
    bpy.ops.object.select_all(action="DESELECT")
    for o in meshes: o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM")
    bpy.ops.object.join()
    j = bpy.context.view_layer.objects.active
    j.name = name + "_mesh"
    for o in empties: bpy.data.objects.remove(o, do_unlink=True)
    j.parent = root; j.matrix_parent_inverse = root.matrix_world.inverted()
    return [root, j]

CHAIRS = {}

def asset(path, placements, far=False):
    FAR[0] = far
    root, objs = import_fbx(path)
    for o in objs:
        if o.type == "MESH" and "Standing_Deck" in o.name: fix_up_faces(o)
    CHAIRS[placements[0][0]] = chair_islands(root, objs)
    objs = join_meshes(root, objs, "tmpl")
    out = []
    for i, (name, at, sc, yaw) in enumerate(placements):
        if i == 0:
            r, os_ = root, objs; r.name = name
            for o in objs:
                if o is not r: o.name = name + "_" + o.name.split(".")[0]
        else:
            r, os_ = duplicate_tree(root, objs, name)
        place(r, at, sc, yaw); out.append((r, os_))
    return out

K = lambda f: os.path.join(KIT, f)
FLOOR_IMG = os.path.join(os.path.dirname(os.path.abspath(OUT)), "arena_v2_floor.png") if not os.path.exists(os.path.join(os.path.dirname(os.path.abspath(__file__)), "arena_v2_floor.png")) else os.path.join(os.path.dirname(os.path.abspath(__file__)), "arena_v2_floor.png")

def decimate(objs, ratio):
    for o in objs:
        if o.type != "MESH": continue
        m = o.modifiers.new("dec", "DECIMATE"); m.ratio = ratio
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.modifier_apply(modifier=m.name)

asset(K("BC_MainFightingPlatform.fbx"), [("MainDeck", (0, 0, 0), 13.0, 0)])
asset(K("BC_FloatingPlatform.fbx"), [("PlatformLeft", (-42.25, 27, 0), 7.10, 0), ("PlatformRight", (42.25, 27, 0), 7.10, 0),
                                     ("PlatformCenter", (0, 54, 0), 7.12, 0)])

# ---- the stadium: fighting IN it (the stage on the field, the stands far back in a bowl, the big screen over them) ----
FLOOR_Y = -70            # the field, below the deck's underside; it starts behind the deck (z 40), so a fighter falling
                         # off the front never passes through it
S = 26.0                 # grandstand modules: 218 wide, 102 tall, 110 deep
ZC = 100.0               # the bowl's centre (behind the stage)
RF = 1000.0               # the lower tier's front edge from that centre
SPAN = 80.0              # degrees either side
FRONT, BACK, HEIGHT, UP_OFF = 2.31, 1.92, 3.93, 3.06  # the module's front / back from its pivot, its height, the upper row's set-back (m)

def bowl(rf, y, prefix):
    out = []
    step = 2 * math.degrees(math.asin(4.2 * S / rf))      # front corners meeting
    n = int(SPAN * 2 / step) + 1
    if n % 2 == 0: n += 1
    for i in range(n):
        th = (i - n // 2) * step
        r = rf + FRONT * S                                  # the pivot sits FRONT behind the front edge
        x = r * math.sin(math.radians(th)); z = ZC + r * math.cos(math.radians(th))
        out.append((f"{prefix}{i:02d}", (round(x, 2), y, round(z, 2)), S, -th))
    return out

lower = bowl(RF, FLOOR_Y, "StandLo")
upper = bowl(RF + UP_OFF * S, FLOOR_Y + HEIGHT * S, "StandUp")
root, objs = import_fbx(K("BC_StadiumGrandstand.fbx"))
FAR[0] = True
# every chair of the module (its islands clustered: the parts overlapping in plan), in the module's own space
isl = [[lo.copy(), hi.copy()] for _, lo, hi in chair_islands(root, objs)]
merged = True
while merged:
    merged = False
    for i in range(len(isl)):
        for j in range(i + 1, len(isl)):
            a, b = isl[i], isl[j]
            if a[0].x < b[1].x and a[1].x > b[0].x and a[0].y < b[1].y and a[1].y > b[0].y:
                for k in range(3): a[0][k] = min(a[0][k], b[0][k]); a[1][k] = max(a[1][k], b[1][k])
                del isl[j]; merged = True; break
        if merged: break
SEATS_LOCAL = isl
print("chairs per module", len(SEATS_LOCAL))
for o in objs:
    if o.type == "MESH":
        for i, ms in enumerate(o.data.materials):
            if ms and ms.name.startswith("bc_trim") and ms.name != "bc_trim_far": o.data.materials[i] = MATS["trim_far"]
objs = join_meshes(root, objs, "tmpl")
decimate(objs, 0.35)                                        # (800 units away: a third of the triangles reads the same)
stands = []
for i, (name, at, sc, yaw) in enumerate(lower + upper):
    if i == 0:
        r, os_ = root, objs; r.name = name
        for o in objs:
            if o is not r: o.name = name + "_" + o.name.split(".")[0]
    else:
        r, os_ = duplicate_tree(root, objs, name)
    place(r, at, sc, yaw); stands.append((r, os_))
print("stands", len(lower), "+", len(upper))

# ---- the crowd: a cartoon fan in every seat (one card each, the hips on the seat, facing out of the stand); per stand,
# one mesh per fan sheet (Crowd_<stand>_<a..d>, material CrowdRow_<a..d>: SceneryStage.SetUpCrowd plays each sheet's
# loop; a card's UVs pick one of the 8 fans in the sheet's row) ----
import random as _r
rng = _r.Random(11)
LETTERS = "abcd"; PER = 8
crowd_mats = {}
for l in LETTERS:
    m = bpy.data.materials.new("CrowdRow_" + l); m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    t = m.node_tree.nodes.new("ShaderNodeTexImage"); t.image = load_img(os.path.join(os.path.dirname(os.path.abspath(__file__)), "card_placeholder.png"))
    m.node_tree.links.new(t.outputs["Color"], bsdf.inputs["Base Color"]); m.node_tree.links.new(t.outputs["Alpha"], bsdf.inputs["Alpha"])
    try: m.surface_render_method = "BLENDED"
    except Exception: m.blend_method = "BLEND"
    crowd_mats[l] = m
bpy.context.view_layer.update()
FAN_W, FAN_H = 0.54, 1.08
nfans = 0
for r, _ in stands:
    mw = r.matrix_world
    quads = {l: [] for l in LETTERS}
    for lo, hi in SEATS_LOCAL:
        cx, cy = (lo.x + hi.x) / 2, (lo.y + hi.y) / 2
        z0 = lo.z + 0.12
        l = rng.choice(LETTERS); k = rng.randrange(PER)
        quads[l].append(([mw @ mathutils.Vector(v) for v in [(cx - FAN_W / 2, cy, z0), (cx + FAN_W / 2, cy, z0), (cx + FAN_W / 2, cy, z0 + FAN_H), (cx - FAN_W / 2, cy, z0 + FAN_H)]], k))
    for l, qs in quads.items():
        if not qs: continue
        me = bpy.data.meshes.new("crowd"); verts = []; faces = []
        for q, k in qs:
            b = len(verts); verts += [tuple(v) for v in q]; faces.append((b, b + 1, b + 2, b + 3))
        me.from_pydata(verts, [], faces)
        uv = me.uv_layers.new(name="UVMap")
        for fi, (q, k) in enumerate(qs):
            for c, (u, v) in enumerate([(k / PER, 0), ((k + 1) / PER, 0), ((k + 1) / PER, 1), (k / PER, 1)]):
                uv.data[fi * 4 + c].uv = (u, v)
        # the faces point out of the stand (toward the camera)
        me.validate()
        for poly in me.polygons:
            n = poly.normal
        me.materials.append(crowd_mats[l])
        o = bpy.data.objects.new(f"Crowd_{r.name}_{l}", me); bpy.context.collection.objects.link(o)
        nfans += len(qs)
print("fans", nfans)
TOP_Y = FLOOR_Y + 2 * HEIGHT * S
CENTRE_Z = ZC + RF + (UP_OFF + FRONT) * S
asset(K("BCSN_Jumbotron.fbx"), [("Jumbotron", (0, TOP_Y + 70, CENTRE_Z + 60), 45.0, 0)])
asset(os.path.join(SRC, "Brawl-Circuit-Broadcast-Booth-Unity", "BC_BroadcastBooth.fbx"), [("Booth", (0, TOP_Y, CENTRE_Z - 20), 18.0, 0)], far=True)
arch = []
for sx in (-1, 1):
    th = math.radians(42 * sx); r = RF - 40
    arch.append((f"Tunnel{'L' if sx < 0 else 'R'}", (round(r * math.sin(th), 2), FLOOR_Y, round(ZC + r * math.cos(th), 2)), 16.0, -42 * sx))
asset(os.path.join(SRC, "Brawl-Circuit-Tunnel-Arch-Unity", "BC_TunnelArch.fbx"), arch, far=True)

# ---- the field --------------------------------------------------------------------------------------------------
fm = flat_material("bc_field", (1, 1, 1, 1), FLOOR_IMG, 0.1, 0.55)
me = bpy.data.meshes.new("field")
corners = [(-1800, 40), (1800, 40), (1800, 1600), (-1800, 1600)]
me.from_pydata([tuple(U2B((x, FLOOR_Y, z))) for x, z in corners], [], [(0, 3, 2, 1)])
me.uv_layers.new(name="UVMap")
for li, vi in enumerate([0, 3, 2, 1]):
    x, z = corners[vi]; me.uv_layers[0].data[li].uv = ((x + 1800) / 3600, (z - 40) / 1560)
me.materials.append(fm)
fo = bpy.data.objects.new("Field", me); bpy.context.collection.objects.link(fo)
# the pit in front of the field: its front face dropping away under the stage (a fighter falling off the front passes
# in front of it, never through the floor)
pm = flat_material("bc_pit", (0.03, 0.045, 0.11, 1), None, 0.1, 0.8)
pme = bpy.data.meshes.new("pit")
pme.from_pydata([tuple(U2B(v)) for v in [(-1800, FLOOR_Y, 40), (1800, FLOOR_Y, 40), (1800, FLOOR_Y - 900, 40), (-1800, FLOOR_Y - 900, 40)]], [], [(0, 1, 2, 3)])
pme.materials.append(pm)
po = bpy.data.objects.new("FieldPit", pme); bpy.context.collection.objects.link(po)
json.dump({"floorY": FLOOR_Y, "topY": TOP_Y, "centreZ": CENTRE_Z, "zc": ZC, "rf": RF, "S": S,
           "upper": [u[1] for u in upper]}, open(SEATS, "w"), indent=1)

for o in list(bpy.data.objects):
    if o.type not in ("MESH", "EMPTY"): bpy.data.objects.remove(o, do_unlink=True)

bpy.ops.export_scene.gltf(filepath=OUT, export_format="GLB", export_yup=True, export_apply=True,
                          export_image_format="AUTO", export_materials="EXPORT", export_animations=False,
                          export_lights=False, export_cameras=False, export_tangents=True)
print("wrote", OUT, os.path.getsize(OUT) // 1024, "KB")
