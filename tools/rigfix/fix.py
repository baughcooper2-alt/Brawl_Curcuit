# Clean up a fighter GLB for Brawl Circuit:
#  - bone names in the runtime's convention (hips, upperarm.l, lowerleg.r, ...), plus toes and handslot bones
#  - stray unskinned objects and the baked test animation removed
#  - meshes decimated toward a triangle budget, then (optionally) re-skinned with Blender's heat weights
#  - weights smoothed, capped at 4 influences, normalized; meshes joined
# blender -b --python fix.py -- in.glb out.glb <darwin|duddud>
import bpy, bmesh, sys, json
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:]
src, dst, who = argv[0], argv[1], argv[2]

RENAME = {
    "pelvis": "hips",
    "upper_arm.L": "upperarm.l", "upper_arm.R": "upperarm.r",
    "forearm.L": "lowerarm.l", "forearm.R": "lowerarm.r",
    "hand.L": "hand.l", "hand.R": "hand.r",
    "clavicle.L": "shoulder.l", "clavicle.R": "shoulder.r",
    "thigh.L": "upperleg.l", "thigh.R": "upperleg.r",
    "shin.L": "lowerleg.l", "shin.R": "lowerleg.r",
    "foot.L": "foot.l", "foot.R": "foot.r",
    "mech_upper.L": "mech_upper.l", "mech_upper.R": "mech_upper.r",
    "mech_forearm.L": "mech_forearm.l", "mech_forearm.R": "mech_forearm.r",
    "gun.L": "gun.l", "gun.R": "gun.r",
}

CFG = {
    # decimate ratio per mesh name prefix (1 = keep); reweight: meshes re-skinned with heat weights
    "darwin": {"ratio": {"Darwin_Body": 0.50, "Darwin_brain_dome": 0.30}, "reweight": ["Darwin_Body"],
               "rigid": {"Darwin_brain_dome": None}, "guns_to_hands": False},
    "duddud": {"ratio": {"Duddud_Body": 0.50, "Duddud_backpack": 0.22, "Duddud_gun": 0.3, "Duddud_mech": 0.3},
               "reweight": [], "rigid": {}, "guns_to_hands": True},
}[who]

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")

# --- junk: unparented meshes (an 80-face icosphere ships in both files), the test animation
for o in list(bpy.data.objects):
    if o.type != "ARMATURE" and o.parent is None:
        bpy.data.objects.remove(o)
for o in bpy.data.objects:
    if o.animation_data: o.animation_data_clear()
for a in list(bpy.data.actions): bpy.data.actions.remove(a)

def tris(objs):
    return sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in objs)

meshes = [o for o in bpy.data.objects if o.type == "MESH"]
report = {"tris_before": tris(meshes)}

# --- bone names (vertex groups follow a bone's rename)
for b in arm.data.bones:
    if b.name in RENAME: b.name = RENAME[b.name]
for o in meshes:
    for vg in o.vertex_groups:
        if vg.name in RENAME: vg.name = RENAME[vg.name]

# --- new bones: toes (the foot's front, for kicks and foot reach) and handslots (where held props go)
bpy.context.view_layer.objects.active = arm
for o in bpy.context.view_layer.objects: o.select_set(False)
arm.select_set(True)
bpy.ops.object.mode_set(mode="EDIT")
eb = arm.data.edit_bones
for s in ("l", "r"):
    foot = eb["foot." + s]
    d = (foot.tail - foot.head)
    toes = eb.new("toes." + s)
    toes.head = foot.tail.copy()
    toes.tail = foot.tail + d.normalized() * max(d.length * 0.5, 0.02)
    toes.roll = foot.roll
    toes.parent = foot; toes.use_connect = False; toes.use_deform = False
    hand = eb["hand." + s]
    slot = eb.new("handslot." + s)
    slot.head = hand.head.lerp(hand.tail, 0.55)
    slot.tail = slot.head + (hand.tail - hand.head) * 0.5
    slot.roll = hand.roll
    slot.parent = hand; slot.use_connect = False; slot.use_deform = False
    if CFG["guns_to_hands"] and ("gun." + s) in eb:
        eb["gun." + s].parent = hand
        eb["gun." + s].use_connect = False
bpy.ops.object.mode_set(mode="OBJECT")

def activate(o):
    for x in bpy.context.view_layer.objects: x.select_set(False)
    o.select_set(True)
    bpy.context.view_layer.objects.active = o

# --- decimate (before the armature modifier, so groups are interpolated)
for o in meshes:
    r = next((v for k, v in CFG["ratio"].items() if o.name.startswith(k)), 1.0)
    if r >= 1: continue
    activate(o)
    # a body: the import cuts it along its texture seams, so weld them first, or each side is simplified on its own and
    # the two drift apart (dark cracks all over the fur and skin, like a jigsaw). (Not the gear: across its tight, hard
    # edged islands the collapse then scrambles the texture.)
    if o.name.endswith("_Body") or "_Body." in o.name:
        bm = bmesh.new(); bm.from_mesh(o.data)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=max(o.dimensions) * 1e-5)
        bm.to_mesh(o.data); bm.free(); o.data.update()
    m = o.modifiers.new("dec", "DECIMATE")
    m.ratio = r
    m.use_collapse_triangulate = True
    while o.modifiers.find("dec") > 0:
        bpy.ops.object.modifier_move_up(modifier="dec")
    bpy.ops.object.modifier_apply(modifier="dec")

# --- heat weights for the meshes that smear (only real deform bones, not the dome / helpers)
def deform_only(names_off):
    saved = {}
    for b in arm.data.bones:
        saved[b.name] = b.use_deform
        if b.name in names_off: b.use_deform = False
    return saved

for o in meshes:
    if o.name not in CFG["reweight"]: continue
    saved = deform_only({"brain_dome"})
    for vg in list(o.vertex_groups): o.vertex_groups.remove(vg)
    for md in list(o.modifiers):
        if md.type == "ARMATURE": o.modifiers.remove(md)
    # The fur is hundreds of loose clumps: heat weights on them directly differ clump to clump and the fur shreds.
    # So: a solid voxel stand-in of the body gets the heat weights, and the real mesh copies them from its nearest
    # point on the stand-in (neighbouring clumps then share weights and move together).
    proxy = o.copy(); proxy.data = o.data.copy(); proxy.name = "proxy"
    bpy.context.scene.collection.objects.link(proxy)
    for md in list(proxy.modifiers): proxy.modifiers.remove(md)
    mw = proxy.matrix_world.copy(); proxy.parent = None; proxy.matrix_world = mw
    activate(proxy)
    # a closed blob: a sphere round every vertex, fused into one volume and meshed (open fur cards can't be voxel-remeshed)
    ng = bpy.data.node_groups.new("blob", "GeometryNodeTree")
    ng.interface.new_socket("Geometry", in_out="INPUT", socket_type="NodeSocketGeometry")
    ng.interface.new_socket("Geometry", in_out="OUTPUT", socket_type="NodeSocketGeometry")
    N = ng.nodes
    gin = N.new("NodeGroupInput"); gout = N.new("NodeGroupOutput")
    m2p = N.new("GeometryNodeMeshToPoints")
    p2v = N.new("GeometryNodePointsToVolume")
    v2m = N.new("GeometryNodeVolumeToMesh")
    p2v.inputs["Radius"].default_value = CFG.get("blob_radius", 0.014)
    if "Voxel Size" in p2v.inputs: p2v.inputs["Voxel Size"].default_value = CFG.get("blob_voxel", 0.006)
    if "Resolution Mode" in p2v.inputs:
        p2v.inputs["Resolution Mode"].default_value = "Size"
    elif hasattr(p2v, "resolution_mode"):
        p2v.resolution_mode = "VOXEL_SIZE"
    ng.links.new(gin.outputs[0], m2p.inputs["Mesh"])
    ng.links.new(m2p.outputs["Points"], p2v.inputs["Points"])
    ng.links.new(p2v.outputs["Volume"], v2m.inputs["Volume"])
    ng.links.new(v2m.outputs["Mesh"], gout.inputs[0])
    gm = proxy.modifiers.new("blob", "NODES"); gm.node_group = ng
    bpy.ops.object.modifier_apply(modifier="blob")
    if len(proxy.data.polygons) > 40000:
        dm = proxy.modifiers.new("dm", "DECIMATE"); dm.ratio = 40000 / len(proxy.data.polygons)
        bpy.ops.object.modifier_apply(modifier="dm")
    # keep only the biggest shell (voxel remesh can leave small inner / floating ones that break heat weighting)
    bm = bmesh.new(); bm.from_mesh(proxy.data)
    seen, shells = set(), []
    for f0 in bm.faces:
        if f0.index in seen: continue
        stack, shell = [f0], []
        seen.add(f0.index)
        while stack:
            f = stack.pop(); shell.append(f)
            for e in f.edges:
                for g in e.link_faces:
                    if g.index not in seen: seen.add(g.index); stack.append(g)
        shells.append(shell)
    shells.sort(key=len, reverse=True)
    report["proxy_shells"] = [len(s) for s in shells[:5]]
    drop = [f for s in shells[1:] for f in s]
    bmesh.ops.delete(bm, geom=drop, context="FACES")
    bm.to_mesh(proxy.data); bm.free()
    report["proxy_faces"] = len(proxy.data.polygons)
    for x in bpy.context.view_layer.objects: x.select_set(False)
    proxy.select_set(True); arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.parent_set(type="ARMATURE_AUTO")
    for k, v in saved.items(): arm.data.bones[k].use_deform = v
    report["proxy_unweighted"] = sum(1 for v in proxy.data.vertices if not v.groups)
    # copy onto the real mesh
    activate(o)
    for vg in proxy.vertex_groups:
        if o.vertex_groups.get(vg.name) is None: o.vertex_groups.new(name=vg.name)
    dt = o.modifiers.new("dt", "DATA_TRANSFER")
    dt.object = proxy
    dt.use_vert_data = True
    dt.data_types_verts = {"VGROUP_WEIGHTS"}
    dt.vert_mapping = "POLYINTERP_NEAREST"
    dt.layers_vgroup_select_src = "ALL"
    dt.layers_vgroup_select_dst = "NAME"
    while o.modifiers.find("dt") > 0: bpy.ops.object.modifier_move_up(modifier="dt")
    bpy.ops.object.modifier_apply(modifier="dt")
    bpy.data.objects.remove(proxy)
    if not any(md.type == "ARMATURE" for md in o.modifiers):
        am = o.modifiers.new("Armature", "ARMATURE"); am.object = arm
    mw = o.matrix_world.copy(); o.parent = arm; o.matrix_world = mw
    empty = [v for v in o.data.vertices if not v.groups]
    report["unweighted_after_heat_" + o.name] = len(empty)
    # heat leaves a few loose islands empty: each goes fully to the nearest deforming bone
    segs = [(b.name, arm.matrix_world @ b.head_local, arm.matrix_world @ b.tail_local)
            for b in arm.data.bones if b.use_deform and b.name != "brain_dome"]
    def seg_dist(p, a, b):
        ab = b - a
        t = max(0.0, min(1.0, (p - a).dot(ab) / max(ab.length_squared, 1e-12)))
        return (p - (a + ab * t)).length
    for v in empty:
        p = o.matrix_world @ v.co
        name = min(segs, key=lambda s: seg_dist(p, s[1], s[2]))[0]
        vg = o.vertex_groups.get(name) or o.vertex_groups.new(name=name)
        vg.add([v.index], 1.0, "REPLACE")

# --- rigid pieces: every vertex on one bone
for o in meshes:
    if o.name in CFG["rigid"]:
        pass  # already single-bone in the source (head / brain_dome)

# --- weight cleanup: smooth (deforming meshes only), keep 4 influences, normalize
for o in meshes:
    if not o.vertex_groups: continue
    activate(o)
    bpy.ops.object.mode_set(mode="WEIGHT_PAINT")
    multi = sum(1 for v in o.data.vertices if len(v.groups) > 1)
    if multi > 0 and o.name in CFG["reweight"] + [n for n in (x.name for x in meshes) if n.startswith(("Duddud_Body",))]:
        bpy.ops.object.vertex_group_smooth(group_select_mode="ALL", factor=0.5, repeat=2, expand=0.0)
    bpy.ops.object.vertex_group_clean(group_select_mode="ALL", limit=0.01, keep_single=True)
    bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=4)
    bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)
    bpy.ops.object.mode_set(mode="OBJECT")

# --- join everything into one skinned mesh (one renderer per material in the game)
meshes = [o for o in bpy.data.objects if o.type == "MESH"]
for o in meshes:
    if o.parent != arm:
        mw = o.matrix_world.copy(); o.parent = arm; o.matrix_world = mw
for x in bpy.context.view_layer.objects: x.select_set(False)
for o in meshes: o.select_set(True)
body = next(o for o in meshes if o.name.endswith("_Body"))
bpy.context.view_layer.objects.active = body
if len(meshes) > 1: bpy.ops.object.join()
body.name = {"darwin": "Darwin", "duddud": "Duddud"}[who] + "_Body"
# one armature modifier, last
arms = [m for m in body.modifiers if m.type == "ARMATURE"]
for m in arms[1:]: body.modifiers.remove(m)
if arms: arms[0].object = arm

report["tris_after"] = tris([body])
report["materials"] = len(body.data.materials)
report["bones"] = [b.name for b in arm.data.bones]
report["max_influences"] = max((len(v.groups) for v in body.data.vertices), default=0)
report["unweighted"] = sum(1 for v in body.data.vertices if not v.groups)

bpy.ops.export_scene.gltf(filepath=dst, export_format="GLB", export_animations=False, export_skins=True,
                          export_morph=False, export_apply=False, export_yup=True, export_texcoords=True,
                          export_normals=True, export_materials="EXPORT", export_all_influences=False)
print("REPORT " + json.dumps(report))
