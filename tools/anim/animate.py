# Keyframe a fighter's attack clips onto its rigged GLB, check every frame for deformities, export.
#
#   blender -b --python animate.py -- <in.glb> <out.glb> <spec.py> <report.json> [<sheet_dir>]
#
# <spec.py> (darwin.py, duddud.py) defines HEIGHT (the fighter's height in game units) and MOVES: each move is a clip of
# `frames` frames at 60 fps, posed at key frames, and the points its hits come from. Poses are written in the fighter's own
# frame, in metres from the floor under him: (f, u, l) = forward, up, toward his left. (Blender's import has the model
# facing -Y, Z up, his left at +X.)
#
# A key is (frame, pose) or (frame, pose, ease) with ease "inout" (default), "in" (speeding up into it: a strike), "out"
# (slowing into it: a wind-up) or "linear". Every key carries on from the one before it; frame 0 and the last frame are
# the bind pose unless keyed. Every frame between keys is posed from the eased values (so planted feet stay planted and
# IK hands go where they're told on every frame, not just on the keys) and keyed.
#   "hips": {"rot": (pitch, yaw, roll), "at": (f, u, l)}   pitch + leans forward, yaw + turns to his left, roll + tips left;
#                                                          "at" moves him (only the up part shows in game: the view keeps
#                                                          the root bone over his feet)
#   "<bone>": {"rot": (pitch, yaw, roll)}                  any bone turned in world space about its head (spine, chest, ...)
#   "arm.r" / "arm.l" / "leg.r" / "leg.l": {"to": (f, u, l), "pole": (f, u, l), "hand"/"foot": (pitch, yaw, roll)}
#        two-bone IK: wrist / ankle to that point, the elbow / knee toward the pole; the hinge is lined up with the joint's
#        own bend in the bind pose, so an elbow or knee never bends sideways or backwards. "hand" turns the hand on top of
#        the forearm; "foot" is the foot's turn from flat (feet are always set in world space)
#        "off": (f, u, l) in place of "to" puts the wrist / ankle that far from where the bind pose has it
#   "leg.r": "plant"                                       the foot stays where the bind pose has it, flat
#   "mech.r" / "mech.l": {"to": ..., "pole": ...}          DudDud's backpack arms, the same way (to: the claw's tip)
#   "mech.r": {"grab": 1, "pole": ...}                     the claw's tip on the pistol's grip in his hand (0..1 blends)
#   "gun.r" / "gun.l": "hand" | "claw" | 0..1              DudDud's pistols in his hand or in the backpack claw
#   "tail": {"rot": (pitch, yaw, roll)}                    the same turn on every tail bone (a curl)
#   a limb's "rel": 1 has its target (and pole) turn with the chest (arms, mech arms) or hips (legs): for spins
#
# A move with "loop": True is a cycle (idle, walk, run): its last frame is posed as its first. A move with "state": [keys]
# is a state clip, not an attack: apply.py maps it to those state keys ("stride": body heights a walk / run loop covers).
#
# Loose pieces (fur clumps) under RIGID_BELOW vertices get one set of weights each, so they can't tear (see below).
#
# The check: every frame of every clip is deformed and each edge's length compared with the bind pose's. An edge stretched
# past STRETCH or squashed under SQUASH counts as torn; a clip fails if a frame has more than BAD_EDGES of them, if an
# elbow or knee folds past FOLD degrees, or if a ground move's body goes through the floor.
import bpy, sys, json, math, importlib.util, os
import numpy as np
from mathutils import Vector, Matrix, Quaternion

argv = sys.argv[sys.argv.index("--") + 1:]
SRC, DST, SPEC, REPORT = argv[:4]
SHEETS = argv[4] if len(argv) > 4 else None

STRETCH, SQUASH, BAD_EDGES, FOLD = 1.7, 0.4, 40, 165.0

sys.path.insert(0, os.path.dirname(os.path.abspath(SPEC)))  # (specs share loco.py)
spec_mod = importlib.util.spec_from_file_location("spec", SPEC)
spec = importlib.util.module_from_spec(spec_mod)
spec_mod.loader.exec_module(spec)
# A spec's BAD_EDGES: its own torn-edge limit (the Meshy fur is many tiny strands: its own clips tear a few thousand edges
# by this measure, and look right)
BAD_EDGES = getattr(spec, "BAD_EDGES", BAD_EDGES)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=SRC)
for o in list(bpy.data.objects):
    if o.type == "MESH" and o.parent is None:  # the importer's bone-shape sphere
        bpy.data.objects.remove(o)
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
body = next(o for o in bpy.data.objects if o.type == "MESH")
for a in list(bpy.data.actions):
    bpy.data.actions.remove(a)
scene = bpy.context.scene
scene.render.fps = 60

B = arm.data.bones
PB = arm.pose.bones
for pb in PB:
    pb.rotation_mode = "QUATERNION"


def W(p):  # fighter frame (f, u, l) -> world
    return Vector((p[2], -p[0], p[1]))


def F(v):  # world -> fighter frame
    return (-v.y, v.z, v.x)


def Rot(r):  # (pitch, yaw, roll) degrees -> world rotation
    p, y, ro = (math.radians(v) for v in r)
    return Quaternion((0, 0, 1), y) @ Quaternion((1, 0, 0), p) @ Quaternion((0, 1, 0), ro)


# --- our own forward kinematics -----------------------------------------------------------------------------------------
REST = {b.name: b.matrix_local.copy() for b in B}
REL = {b.name: (b.parent.matrix_local.inverted() @ b.matrix_local) if b.parent else b.matrix_local.copy() for b in B}
ORDER = []
def _walk(b):
    ORDER.append(b.name)
    for c in b.children: _walk(c)
for b in B:
    if b.parent is None: _walk(b)


# A spec's BONE_LENGTH_FROM_CHILD: each bone with one child (or one hand / foot under it) is as long as the way to that child's joint (a GLB that keeps
# no bone tails, like the Meshy rig, comes in with the importer's guessed lengths: a forearm half as long as it is).
BLEN = {}
if getattr(spec, "BONE_LENGTH_FROM_CHILD", False):
    for _b in B:  # (a forearm or shin with helper bones under it: the hand or foot is the child that counts)
        _kids = [c for c in _b.children if c.name.split(".")[0] in ("hand", "foot")] or list(_b.children)
        if len(_kids) == 1:
            BLEN[_b.name] = (_kids[0].head_local - _b.head_local).length


def blen(n):
    return BLEN.get(n) or (B[n].tail_local - B[n].head_local).length


class Pose:
    def __init__(self):
        self.basis = {n: Matrix.Identity(4) for n in ORDER}
        self.cache = {}

    def world(self, n):
        if n not in self.cache:
            b = B[n]
            pm = self.world(b.parent.name) if b.parent else Matrix.Identity(4)
            self.cache[n] = pm @ REL[n] @ self.basis[n]
        return self.cache[n]

    def world0(self, n):  # the bone's world matrix with no turn of its own
        b = B[n]
        pm = self.world(b.parent.name) if b.parent else Matrix.Identity(4)
        return pm @ REL[n]

    def head(self, n):
        return self.world(n).to_translation()

    def tail(self, n):
        return self.world(n) @ Vector((0, blen(n), 0))

    def set_world_rot(self, n, q):
        w0 = self.world0(n).to_quaternion()
        loc = self.basis[n].to_translation()
        self.basis[n] = Matrix.Translation(loc) @ (w0.inverted() @ q).to_matrix().to_4x4()
        self.cache = {}

    def turn(self, n, r):
        self.set_world_rot(n, Rot(r) @ self.world0(n).to_quaternion())

    def aim(self, n, d, hinge=None, hinge_rest=None):
        w0 = self.world0(n).to_quaternion()
        d = Vector(d).normalized()
        if hinge is None:
            cur = w0 @ Vector((0, 1, 0))
            self.set_world_rot(n, cur.rotation_difference(d) @ w0)
            return
        y = d
        hv = Vector(hinge)
        x = (hv - y * hv.dot(y)).normalized()
        target = Matrix((x, y, x.cross(y))).transposed()
        hx = Vector(hinge_rest).normalized()
        local = Matrix((hx, Vector((0, 1, 0)), hx.cross(Vector((0, 1, 0))))).transposed()
        self.set_world_rot(n, (target @ local.inverted()).to_quaternion())


LIMBS = {}
for side in ("l", "r"):
    LIMBS["arm." + side] = ("upperarm." + side, "lowerarm." + side)
    LIMBS["leg." + side] = ("upperleg." + side, "lowerleg." + side)
    LIMBS["mech." + side] = ("mech_upper." + side, "mech_forearm." + side)
LIMBS = {k: v for k, v in LIMBS.items() if v[0] in B and v[1] in B}


def rest_hinge(upper, lower):
    du = (REST[upper].to_3x3() @ Vector((0, 1, 0))).normalized()
    dl = (REST[lower].to_3x3() @ Vector((0, 1, 0))).normalized()
    h = du.cross(dl)
    if h.length < 1e-4:
        h = REST[upper].to_3x3() @ Vector((1, 0, 0))
    return (REST[upper].to_3x3().inverted() @ h).normalized()


HINGE = {k: rest_hinge(*v) for k, v in LIMBS.items()}


def rest_tip(limb):
    u, l = LIMBS[limb]
    return F(REST[l] @ Vector((0, blen(l), 0)))


def rest_pole(limb):
    u, l = LIMBS[limb]
    s, e = REST[u].to_translation(), REST[l].to_translation()
    t = REST[l] @ Vector((0, blen(l), 0))
    ax = (t - s).normalized()
    p = (e - s) - ax * (e - s).dot(ax)
    return F(p.normalized()) if p.length > 1e-5 else (1, 0, 0)


SHRUG = getattr(spec, "SHRUG", 0.0)


def shrug(pose, limb, to):
    """The collarbone takes SHRUG of the arm's swing (a shoulder lifting with a raised arm), so a big swing is two smaller
    turns: the seams in the fur at the shoulder open half as far."""
    sh = "shoulder." + limb[-1]
    if SHRUG <= 0 or sh not in B: return
    upper = LIMBS[limb][0]
    S = pose.head(upper)
    rest_dir = (REST[LIMBS[limb][1]].to_translation() - REST[upper].to_translation()).normalized()
    rest_dir = pose.world0(sh).to_quaternion() @ REST[sh].to_quaternion().inverted() @ rest_dir
    want = (W(to) - S).normalized()
    q = Quaternion().slerp(rest_dir.rotation_difference(want), SHRUG)
    pose.set_world_rot(sh, q @ pose.world0(sh).to_quaternion())


# A spec's FOLD_MAX = {"arm": deg, "leg": deg}: the furthest an elbow / knee folds (0 straight); a target closer to the
# shoulder / hip than that allows is pushed out along the same line (a thick-limbed body can't fold its arm shut)
FOLD_MAX = getattr(spec, "FOLD_MAX", {})


def ik(pose, limb, to, pole):
    upper, lower = LIMBS[limb]
    if limb.startswith("arm"): shrug(pose, limb, to)
    a, b = blen(upper), blen(lower)
    S = pose.head(upper)
    v = W(to) - S
    fm = FOLD_MAX.get(limb.split(".")[0])
    near = abs(a - b) + 1e-3 if fm is None else math.sqrt(a * a + b * b - 2 * a * b * math.cos(math.radians(180 - fm)))
    d = max(near, min((a + b) * 0.995, v.length))
    u = v.normalized()
    P = W(pole)
    n = P - u * P.dot(u)
    if n.length < 1e-5:
        n = W(rest_pole(limb)) - u * W(rest_pole(limb)).dot(u)
    n.normalize()
    ca = max(-1, min(1, (a * a + d * d - b * b) / (2 * a * d)))
    sa = math.sqrt(max(0, 1 - ca * ca))
    E = S + (u * ca + n * sa) * a
    T = S + u * d
    h = (E - S).cross(T - E)
    if h.length < 1e-7:
        h = n.cross(u)
    pose.aim(upper, E - S, hinge=h, hinge_rest=HINGE[limb])
    pose.aim(lower, T - E)


# --- DudDud's pistols: in the hand or in the backpack claw ---------------------------------------------------------------
GUN_HAND, GUN_CLAW, GRIP = {}, {}, {}
for side in ("l", "r"):
    g, h, m = "gun." + side, "hand." + side, "mech_forearm." + side
    if g in B and h in B and m in B:
        GUN_HAND[side] = REST[h].inverted() @ REST[g]
        grip = REST[h] @ Vector((0, blen(h), 0))
        tip = REST[m] @ Vector((0, blen(m), 0))
        GUN_CLAW[side] = REST[m].inverted() @ Matrix.Translation(tip - grip) @ REST[g]
        GRIP[side] = REST[g].inverted() @ grip  # the grip (where the fist closes) in the pistol's own frame


def place_gun(pose, side, k, grab=0.0):
    g = "gun." + side
    a = pose.world("hand." + side) @ GUN_HAND[side]
    b = pose.world("mech_forearm." + side) @ GUN_CLAW[side]
    qb = b.to_quaternion().slerp(a.to_quaternion(), grab)  # a claw on the grip holds the pistol as the hand did: no flip
    m = "mech_forearm." + side
    tip = pose.world(m) @ Vector((0, blen(m), 0))
    lb = tip - qb.to_matrix() @ GRIP[side]  # turned that way, the grip still sits in the claw
    loc = a.to_translation().lerp(lb, k)
    q = a.to_quaternion().slerp(qb, k)
    pose.basis[g] = pose.world0(g).inverted() @ Matrix.Translation(loc) @ q.to_matrix().to_4x4()
    pose.cache = {}


# --- states: a key's pose as numbers, so frames between keys can be eased ------------------------------------------------
Z3 = (0.0, 0.0, 0.0)


def normalise(keys):
    """The keys' poses with every value any of them uses filled in (rest where a key leaves it out)."""
    used_rot, used_limb, guns = set(), set(), set()
    for _, k, *_ in keys:
        for n, v in k.items():
            if n in LIMBS: used_limb.add(n)
            elif n.startswith("gun."): guns.add(n)
            elif isinstance(v, dict): used_rot.add(n)
    out, cur = [], {}
    for item in keys:
        f, k = item[0], item[1]
        ease = item[2] if len(item) > 2 else "inout"
        cur = {n: (dict(v) if isinstance(v, dict) else v) for n, v in cur.items()}
        for n, v in k.items():
            cur[n] = v
        st = {}
        for n in used_rot:
            v = cur.get(n) or {}
            st[n + "/rot"] = tuple(v.get("rot", Z3))
            if n == "hips": st["hips/at"] = tuple(v.get("at", Z3))
        for n in used_limb:
            v = cur.get(n)
            side = n[-1]
            if v == "plant" or v is None:
                st[n + "/to"] = rest_tip(n)
                st[n + "/pole"] = rest_pole(n)
                st[n + "/end"] = Z3
                st[n + "/rel"] = 0.0
                if n.startswith("leg"): st[n + "/plant"] = 1.0  # (a levitating fighter's planted feet hang instead: hover())
            elif n.startswith("mech") and v.get("grab"):  # the claw's tip on the pistol's grip, wherever the hand is
                st[n + "/to"] = rest_tip(n)
                st[n + "/pole"] = tuple(v.get("pole", rest_pole(n)))
                st[n + "/end"] = Z3
                st[n + "/rel"] = 0.0
            else:
                st[n + "/to"] = (tuple(v["to"]) if "to" in v
                                 else tuple(a + b for a, b in zip(rest_tip(n), v["off"])))  # "off": from where the bind pose has it
                st[n + "/pole"] = tuple(v.get("pole", rest_pole(n)))
                st[n + "/end"] = tuple(v.get("hand" if n.startswith("arm") else "foot", Z3))
                st[n + "/rel"] = float(v.get("rel", 0))
                if n.startswith("leg"): st[n + "/plant"] = 0.0
        for n in used_limb:
            if n.startswith("mech"):
                v = cur.get(n)
                st[n + "/grab"] = float(v.get("grab", 0)) if isinstance(v, dict) else 0.0
        for g in guns:
            v = cur.get(g, "hand")
            st[g] = {"hand": 0.0, "claw": 1.0}.get(v, v) if isinstance(v, str) else float(v)
        out.append((f, st, ease))
    return out


def ease(u, how):
    if how == "linear": return u
    if how == "in": return u * u * u          # speeding up into the key
    if how == "out": return 1 - (1 - u) ** 3  # slowing into the key
    return u * u * (3 - 2 * u)


def state_at(keys, f):
    if f <= keys[0][0]: return keys[0][1]
    for (fa, a, _), (fb, b, how) in zip(keys, keys[1:]):
        if fa <= f <= fb:
            u = ease((f - fa) / max(1, fb - fa), how)
            s = {}
            for n in a:
                x, y = a[n], b[n]
                s[n] = x + (y - x) * u if isinstance(x, float) else tuple(p + (q - p) * u for p, q in zip(x, y))
            return s
    return keys[-1][1]


def build(st):
    pose = Pose()
    if "hips/at" in st:
        w0 = pose.world0("hips")
        pose.basis["hips"] = Matrix.Translation(w0.to_3x3().inverted() @ W(st["hips/at"]))
    if "hips/rot" in st:
        pose.turn("hips", st["hips/rot"])
    for n in ORDER:
        if n != "hips" and n + "/rot" in st:
            pose.turn(n, st[n + "/rot"])
    if "tail/rot" in st:
        for n in ORDER:
            if n.startswith("tail."): pose.turn(n, st["tail/rot"])
    for limb in ("leg.l", "leg.r", "arm.l", "arm.r", "mech.l", "mech.r"):
        if limb + "/to" not in st: continue
        side = limb[-1]
        to, pole, rel = st[limb + "/to"], st[limb + "/pole"], st[limb + "/rel"]
        spin = Quaternion()
        if rel > 0:  # the target turns with the body (spins): given in the bind pose's frame, carried by the chest / hips
            ref = "hips" if limb.startswith("leg") else "chest"
            carry = pose.world(ref) @ REST[ref].inverted()
            to = F(W(to).lerp(carry @ W(to), rel))
            pole = F(W(pole).lerp(carry.to_3x3() @ W(pole), rel))
            spin = Quaternion().slerp(carry.to_quaternion(), rel)  # the foot turns with the body too, or the ankle folds
        if st.get(limb + "/grab", 0) > 0:  # reaching for the pistol in the hand (the hands are posed by now)
            side = limb[-1]
            grip = F(pose.world("hand." + side) @ Vector((0, blen("hand." + side), 0)))
            to = tuple(a + (b - a) * st[limb + "/grab"] for a, b in zip(to, grip))
        ik(pose, limb, to, pole)
        if limb.startswith("leg"):
            ft = "foot." + side
            if ft in B: pose.set_world_rot(ft, spin @ Rot(st[limb + "/end"]) @ REST[ft].to_quaternion())
        elif limb.startswith("arm") and any(st[limb + "/end"]):
            pose.turn("hand." + side, st[limb + "/end"])
    for side in GUN_HAND:
        k = st.get("gun." + side)
        if k is not None: place_gun(pose, side, k, st.get("mech.%s/grab" % side, 0.0))
    return pose


# --- exaggeration: attacks read from the match camera ---------------------------------------------------------------------
# A spec's EXAGGERATE = {"rot": k, "at": k, "reach": k, "end": k} scales every attack key's distance from the bind pose
# (a move with "hits" or "data"; a move's own "exaggerate": False leaves it as keyed): turns by "rot" (a turn already past
# ROT_CAP degrees, a flip or a spin, is left as it is; the rest stop at ROT_CAP), the hips' shift by "at", each hand / foot
# / claw's target's distance from where the bind pose has it by "reach" (the IK still stops at a straight limb), and the
# wrist / ankle turns by "end". The wind-up is a key away from rest too, so it grows with the strike: more anticipation.
ROT_CAP = 100.0


def _amp_rot(v, k):
    out = []
    for x in v:
        if abs(x) > ROT_CAP: out.append(x)
        else: out.append(max(-ROT_CAP, min(ROT_CAP, x * k)))
    return tuple(out)


def exaggerate(nk, mv, spec_amp):
    if not spec_amp or mv.get("exaggerate") is False or not (mv.get("hits") or mv.get("data")): return nk
    kr, ka, kt, ke = (spec_amp.get(n, 1.0) for n in ("rot", "at", "reach", "end"))
    out = []
    for f, st, how in nk:
        s = dict(st)
        for n, v in st.items():
            if n.endswith("/rot"): s[n] = _amp_rot(v, kr)
            elif n == "hips/at": s[n] = tuple(x * ka for x in v)
            elif n.endswith("/to"):
                r = rest_tip(n[:-3])
                s[n] = tuple(a + (b - a) * kt for a, b in zip(r, v))
            elif n.endswith("/end"): s[n] = _amp_rot(v, ke)
        out.append((f, s, how))
    return out


AMP = None  # the spec's EXAGGERATE, set once the spec is loaded


# --- recoveries: attacks start from and settle back into the fighter's stance ----------------------------------------------
# A ground attack (data kind "ground") starts from the idle clip's first pose and recovers into it, an aerial (kind "air")
# from and into the air clip's: so the game's blend into the move and back out of it has nothing to cover (no dropping to
# the bind pose between a strike and the guard). Where the recovery is long enough, it dips a little past the stance and
# settles back up into it (weight landing back on the feet). A move's "recover": False keeps the old rest-pose ending.
# Specials do the same into the stance (a helpless up special into the helpless fall, the break into the air pose).
def stance_of(name):
    for m in spec.MOVES:
        if m["move"] == name and m.get("keys"):
            k = m["keys"][0]
            return dict(k[1]) if k[0] == 0 else None
    return None


STANCES = {}
def recovery_base(mv):
    if mv.get("stance_end"):  # a state clip that ends standing (a landing): recovers into the stance
        if "idle" not in STANCES: STANCES["idle"] = stance_of("idle")
        return STANCES["idle"]
    if mv.get("loop") or "state" in mv or mv.get("recover") is False: return None
    data = mv.get("data") or {}
    kind = data.get("kind")
    src = {"ground": "idle", "air": "air"}.get(kind)
    # specials: into the stance, a helpless one (an up special) into the helpless fall, the break (a flip away) into the
    # air; a Circuit Breaker's cutscene clips chain into each other and are left alone
    if kind == "special" and not mv["move"].startswith("breaker"):
        src = "fallSpecial" if data.get("helpless") else "air" if mv["move"] == "burst" else "idle"
    if src is None: return None
    if src not in STANCES: STANCES[src] = stance_of(src)
    return STANCES[src]


# --- levitation: a spec's HOVER (metres) floats the fighter that far over the floor -----------------------------------------
# Every clip's hips go up by HOVER (after the exaggeration, so it isn't scaled), and a "plant"ed foot hangs instead: under
# the hips, toes pointing down, never below the floor (a deep crouch still puts the feet down). Clips on the floor or a
# ledge (lying, getting up, hanging) and a Circuit Breaker's cutscene clips stay put; a move's own "hover" overrides.
HOVER = getattr(spec, "HOVER", 0.0)
NO_HOVER = ("lie", "getUp", "getup", "ledge", "hang", "breaker", "techRoll")


def hovers(mv):
    return HOVER > 0 and mv.get("hover", not mv["move"].startswith(NO_HOVER))


def hover(nk, mv):
    if not hovers(mv): return nk
    out = []
    for f, st, how in nk:
        st = dict(st)
        at = tuple(st.get("hips/at", Z3))
        lift = at[1] + HOVER
        st["hips/at"] = (at[0], lift, at[2])
        st.setdefault("hips/rot", Z3)
        drop = max(0.0, lift - 0.008)  # (a little slack: the knees soften)
        for n in ("leg.l", "leg.r"):
            if st.get(n + "/plant", 0) >= 0.5:
                rt = rest_tip(n)
                st[n + "/to"] = (rt[0] + at[0] * 0.8 + 0.012, rt[1] + drop, rt[2] + at[2])
                e = st[n + "/end"]
                st[n + "/end"] = (max(e[0], min(30.0, drop * 800)), e[1], e[2])
        out.append((f, st, how))
    return out


def frames_of(mv):
    last = mv["frames"] - 1
    keys = []
    for item in mv["keys"]:  # keys on the same frame are one key (a helper's key and the move's own)
        if keys and keys[-1][0] == item[0]:
            keys[-1] = (item[0], dict(keys[-1][1], **item[1])) + tuple(item[2:] or keys[-1][2:])
        else:
            keys.append(tuple(item))
    # a key holding STANCE ({"__stance__": True}, states_more.py) is the idle clip's first pose under its other values
    if any(k.get("__stance__") for _, k, *_ in keys):
        if "idle" not in STANCES: STANCES["idle"] = stance_of("idle")
        st0 = dict(STANCES["idle"] or {})
        for _, k, *_ in keys:  # (a bone the clip turns that the stance leaves alone goes back to rest in it)
            for n in k:
                if n != "__stance__" and n not in st0:
                    st0[n] = "plant" if n in LIMBS else ("hand" if n.startswith("gun.") else {})
        keys = [(f, dict(st0, **{n: v for n, v in k.items() if n != "__stance__"}) if k.get("__stance__") else k) + tuple(rest)
                for f, k, *rest in keys]
    base = recovery_base(mv)
    if base is not None:
        # from the stance: frame 0 is it (under the move's own frame-0 values); a key's None ("back to neutral") is it too
        keys = [(f, {n: (base[n] if v is None and n in base else v) for n, v in k.items()}) + tuple(rest)
                for f, k, *rest in keys]
        # (a get-up or ledge attack starts lying down or hanging: it only recovers into the stance)
        if mv.get("from_stance", not mv["move"].startswith(("getup", "ledge")) and not mv.get("stance_end")):
            if keys[0][0] != 0: keys.insert(0, (0, dict(base)))
            else: keys[0] = (0, dict(base, **keys[0][1])) + tuple(keys[0][2:])
        if keys[-1][0] < last:
            gap = last - keys[-1][0]
            if gap >= 8 and "hips" in base:  # the settle: a touch low and forward, then up into the stance
                h = dict(base["hips"]) if isinstance(base["hips"], dict) else {}
                at = tuple(h.get("at", Z3))
                h["at"] = (at[0], at[1] - 0.012, at[2])
                rot = tuple(h.get("rot", Z3))
                h["rot"] = (rot[0] + 3, rot[1], rot[2])
                keys.append((last - max(3, gap // 3), dict(base, hips=h), "out"))
            keys.append((last, dict(base), mv.get("end_ease", "inout")))
    if keys[0][0] != 0: keys.insert(0, (0, {}))
    if keys[-1][0] < last:
        rest = {}
        for _, k, *_ in keys:
            for n in k:
                rest[n] = "plant" if n in LIMBS else ("hand" if n.startswith("gun.") else {})
        keys.append((last, rest, mv.get("end_ease", "inout")))
    if mv.get("loop"):  # a cycle: its last frame is its first, so it repeats without a jump
        if keys[-1][0] < last: keys.append((last, {}, "linear"))
        nk = hover(exaggerate(normalise(keys), mv, AMP), mv)
        nk[-1] = (last, nk[0][1], nk[-1][2])
        return [build(state_at(nk, f)) for f in range(mv["frames"])], [k[0] for k in keys]
    nk = hover(exaggerate(normalise(keys), mv, AMP), mv)
    return [build(state_at(nk, f)) for f in range(mv["frames"])], [k[0] for k in keys]


# --- smoothing: follow-through and settle ---------------------------------------------------------------------------------
# A spec's SMOOTH = {"freq": w, "damp": z, "lead": d} runs every non-looping clip's body and arm bones (not the legs: a
# lagging thigh tears the fur at the hip, and planted feet would slide) through a damped spring that chases the keyed pose: each bone eases out of the stance
# instead of popping on frame 1, carries a little past a strike and settles back instead of freezing in the held pose,
# and never turns further in a frame than the spring can (no one-frame flips). On the move's hit frames the pose is the
# keyed one exactly (eased in over two frames), so every hitbox keeps its reach and timing. "lead" chases the pose that many frames
# ahead, so the spring's lag doesn't make the strikes late. The last SMOOTH_LAND frames ease back onto the keyed pose so
# the clip still ends where it was keyed. The check, the hit points and the clip all use the smoothed poses.
SMOOTH_UPPER = ("spine", "chest", "neck", "head", "shoulder", "upperarm", "lowerarm", "hand")
SMOOTH_LAND = 4
SMOOTH_SUB = 4  # spring sub-steps a frame (stable at these stiffnesses)


def _qlog(q):
    """A turn as a rotation vector (radians): the shortest way round."""
    if q.w < 0: q = -q
    ax, ang = q.to_axis_angle()
    return Vector(ax) * ang


def _qexp(v):
    ang = v.length
    return Quaternion() if ang < 1e-9 else Quaternion(v / ang, ang)


NO_SMOOTH = False  # (set while a move is tried again as keyed: its smoothed version tore)


def smooth(mv, poses):
    cfg = getattr(spec, "SMOOTH", None)
    if not cfg or mv.get("loop") or mv.get("smooth") is False or len(poses) < 4 or os.environ.get("ANIM_NOSMOOTH") or NO_SMOOTH: return poses
    w0, z, lead = float(cfg.get("freq", 0.6)), float(cfg.get("damp", 0.6)), int(cfg.get("lead", 2))
    names = [n for n in ORDER if n.split(".")[0] in SMOOTH_UPPER]
    n = len(poses)
    out = []
    for p in poses:
        q = Pose()
        q.basis = {k: m.copy() for k, m in p.basis.items()}
        out.append(q)
    dt = 1.0 / SMOOTH_SUB
    hit_frames = sorted({h["frame"] for h in mv.get("hits", [])})
    for name in names:
        keyed = [p.basis[name].to_quaternion() for p in poses]
        cur, vel = keyed[0].copy(), Vector((0, 0, 0))
        got = []
        for f in range(n):
            target = keyed[min(n - 1, f + lead)]
            for _ in range(SMOOTH_SUB):
                err = _qlog(target @ cur.inverted())
                vel += (err * (w0 * w0) - vel * (2 * z * w0)) * dt
                cur = _qexp(vel * dt) @ cur
                cur.normalize()
            got.append(cur.copy())
        got[0] = keyed[0]
        for f in hit_frames:  # on the hit frames, exactly as keyed (the hitboxes' reach and timing), eased in and out
            for d, k in ((-2, 0.35), (-1, 0.7), (0, 1.0), (1, 0.6), (2, 0.25)):
                g = f + d
                if 0 < g < n: got[g] = got[g].slerp(keyed[g], k)  # (a frame already on the keyed pose stays there)
        for i in range(1, SMOOTH_LAND + 1):  # back onto the keyed ending
            f = n - 1 - SMOOTH_LAND + i
            if f > 0: got[f] = got[f].slerp(keyed[f], i / SMOOTH_LAND)
        for f in range(n):
            loc = poses[f].basis[name].to_translation()
            out[f].basis[name] = Matrix.Translation(loc) @ got[f].to_matrix().to_4x4()
    for q in out: q.cache = {}
    return out


# --- writing a clip ------------------------------------------------------------------------------------------------------
def write_action(name, poses):
    act = bpy.data.actions.new(name)
    arm.animation_data_create()
    arm.animation_data.action = act
    for pb in PB:  # make the channels (on frame 0) the supported way, then fill them in bulk
        pb.rotation_quaternion = (1, 0, 0, 0); pb.location = (0, 0, 0)
        pb.keyframe_insert("rotation_quaternion", frame=0, group=pb.name)
        pb.keyframe_insert("location", frame=0, group=pb.name)
    fcs = {}
    for fc in all_fcurves(act):
        fcs[(fc.data_path, fc.array_index)] = fc
    for n in ORDER:
        qs, ls, prev = [], [], None
        for p in poses:
            q = p.basis[n].to_quaternion()
            if prev is not None and prev.dot(q) < 0: q.negate()
            prev = q
            qs.append(q); ls.append(p.basis[n].to_translation())
        for i in range(4):
            fill(fcs[('pose.bones["%s"].rotation_quaternion' % n, i)], [q[i] for q in qs])
        for i in range(3):
            fill(fcs[('pose.bones["%s"].location' % n, i)], [l[i] for l in ls])
    track = arm.animation_data.nla_tracks.new()
    track.name = name
    track.strips.new(name, 0, act)
    track.mute = True  # (unmuted for the export; till then it would override the poses being checked)
    arm.animation_data.action = None
    return act


def all_fcurves(act):
    if hasattr(act, "fcurves") and len(act.fcurves):
        return list(act.fcurves)
    out = []
    for layer in act.layers:
        for strip in layer.strips:
            for cb in strip.channelbags:
                out.extend(cb.fcurves)
    return out


def fill(fc, vals):
    kp = fc.keyframe_points
    kp.clear()
    kp.add(len(vals))
    co = []
    for i, v in enumerate(vals): co += [float(i), float(v)]
    kp.foreach_set("co", co)
    kp.foreach_set("interpolation", [1] * len(vals))  # LINEAR
    fc.update()


# --- an under-coat: a solid body under loose fur ---------------------------------------------------------------------------
# Darwin is hundreds of fur clumps with nothing under them, so a swung arm or a twist opens gaps you can see through. With
# UNDERCOAT, a closed skin is built from the clumps (a sphere round every vertex, fused and meshed), pulled in under the fur,
# cut down to UNDERCOAT["faces"] faces, given the fur's own weights (from the nearest clump vertex, then smoothed: it is one
# continuous skin, so it bends rather than parts) and a fur-coloured material, and joined to the body. A gap between clumps
# then shows more fur, not the background.
import bmesh


REGIONS = {"arm.l": ("shoulder.l", "upperarm.l", "lowerarm.l", "hand.l", "handslot.l"),
           "arm.r": ("shoulder.r", "upperarm.r", "lowerarm.r", "hand.r", "handslot.r"),
           "leg.l": ("upperleg.l", "lowerleg.l", "foot.l", "toes.l"),
           "leg.r": ("upperleg.r", "lowerleg.r", "foot.r", "toes.r")}  # (everything else: the trunk)
REGION_SHARE = {"trunk": 0.45, "arm.l": 0.18, "arm.r": 0.18, "leg.l": 0.095, "leg.r": 0.095}


def region_of(bone):
    for r, bones in REGIONS.items():
        if bone in bones: return r
    return "trunk"


def keep_biggest_shell(me):
    bm = bmesh.new(); bm.from_mesh(me)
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
    bmesh.ops.delete(bm, geom=[f for sh in shells[1:] for f in sh], context="FACES")
    bm.to_mesh(me); bm.free()


def blob_group(cfg):
    ng = bpy.data.node_groups.new("blob", "GeometryNodeTree")
    ng.interface.new_socket("Geometry", in_out="INPUT", socket_type="NodeSocketGeometry")
    ng.interface.new_socket("Geometry", in_out="OUTPUT", socket_type="NodeSocketGeometry")
    N = ng.nodes
    gin, gout = N.new("NodeGroupInput"), N.new("NodeGroupOutput")
    m2p, p2v, v2m = N.new("GeometryNodeMeshToPoints"), N.new("GeometryNodePointsToVolume"), N.new("GeometryNodeVolumeToMesh")
    na = N.new("GeometryNodeInputNamedAttribute"); na.data_type = "FLOAT"; na.inputs["Name"].default_value = "r"
    ng.links.new(na.outputs["Attribute"], m2p.inputs["Radius"])
    na2 = N.new("GeometryNodeInputRadius")
    ng.links.new(na2.outputs[0], p2v.inputs["Radius"])
    if "Voxel Size" in p2v.inputs: p2v.inputs["Voxel Size"].default_value = cfg.get("voxel", 0.008)
    if "Resolution Mode" in p2v.inputs: p2v.inputs["Resolution Mode"].default_value = "Size"
    ng.links.new(gin.outputs[0], m2p.inputs["Mesh"]); ng.links.new(m2p.outputs["Points"], p2v.inputs["Points"])
    ng.links.new(p2v.outputs["Volume"], v2m.inputs["Volume"]); ng.links.new(v2m.outputs["Mesh"], gout.inputs[0])
    return ng


def undercoat(cfg):
    """One closed skin per body part (trunk, each arm, each leg), so none of them bridges a gap that opens when a limb
    moves (one skin round the whole body webs from the arm to the side). Each is built from that part's clumps only, pulled
    in under them, given their weights (smoothed, so it bends at a joint instead of parting) and joined to the body."""
    # an undercoat already there (the input is a model this script made before): taken off first, so they don't stack up
    old = [i for i, m in enumerate(body.data.materials) if m and m.name.startswith("Undercoat")]
    if old:
        bm = bmesh.new(); bm.from_mesh(body.data)
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index in old], context="FACES")
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
        bm.to_mesh(body.data); bm.free()
        for i in sorted(old, reverse=True): body.data.materials.pop(index=i)
        print("undercoat: took off the one already on the model")
    names = {g.index: g.name for g in body.vertex_groups}
    region = []
    for v in body.data.vertices:
        g = max(v.groups, key=lambda e: e.weight, default=None)
        region.append(region_of(names[g.group]) if g else "trunk")
    mat = bpy.data.materials.new("Undercoat")
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    col = (*cfg.get("color", (0.09, 0.04, 0.02)), 1)
    bsdf.inputs["Base Color"].default_value = col
    bsdf.inputs["Roughness"].default_value = 0.9
    # a tiny one-colour texture too: the game's loader and the contact sheets both colour a mesh from its texture
    img = bpy.data.images.new("undercoat", 4, 4)
    img.pixels = list(col) * 16
    img.pack()
    tex = mat.node_tree.nodes.new("ShaderNodeTexImage"); tex.image = img
    mat.node_tree.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    mat.node_tree.nodes.active = tex
    mat.diffuse_color = col
    ng = blob_group(cfg)
    global KD
    from mathutils import kdtree
    KD = kdtree.KDTree(len(body.data.vertices))
    for v in body.data.vertices: KD.insert(body.matrix_world @ v.co, v.index)
    KD.balance()
    parts, total = [], 0
    for rname, share in REGION_SHARE.items():
        idx = [i for i, r in enumerate(region) if r == rname]
        if len(idx) < 50: continue
        part = bpy.data.objects.new("uc_src_" + rname, body.data.copy())
        scene.collection.objects.link(part); part.matrix_world = body.matrix_world.copy()
        for vg in body.vertex_groups: part.vertex_groups.new(name=vg.name)
        for v in body.data.vertices:
            for g in v.groups: part.vertex_groups[g.group].add([v.index], g.weight, "REPLACE")
        keep = set(idx)
        bm = bmesh.new(); bm.from_mesh(part.data); bm.verts.ensure_lookup_table()
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.index not in keep], context="VERTS")
        bm.to_mesh(part.data); bm.free()
        # the skin: a sphere every centimetre along this part's bones, each INSET short of the nearest fur (all of the
        # body's), fused; so it lies under the fur everywhere and only shows where clumps part
        pts, rad = [], []
        for bn in B:
            if region_of(bn.name) != rname or not bn.use_deform or bn.name.startswith(("handslot", "gun", "mech", "backpack", "tail", "foot", "toes", "hand.")):
                continue
            h, t = REST[bn.name].to_translation(), REST[bn.name] @ Vector((0, blen(bn.name), 0))
            n = max(2, int((t - h).length / 0.01) + 1)
            for i in range(n):
                p = h.lerp(t, i / (n - 1))
                _, _, d = KD.find(p)
                r = d - cfg.get("inset", 0.02)
                if r > 0.008: pts.append(p); rad.append(r)
        print("UCPTS", rname, len(pts), round(min(rad), 3) if rad else None, round(max(rad), 3) if rad else None)
        me = bpy.data.meshes.new("uc_" + rname)
        me.from_pydata([tuple(p) for p in pts], [], [])
        at = me.attributes.new("r", "FLOAT", "POINT"); at.data.foreach_set("value", rad)
        uc = bpy.data.objects.new("uc_" + rname, me)
        scene.collection.objects.link(uc)
        for x in scene.objects: x.select_set(False)
        bpy.context.view_layer.objects.active = uc; uc.select_set(True)
        md = uc.modifiers.new("blob", "NODES"); md.node_group = ng
        bpy.ops.object.modifier_apply(modifier="blob")
        keep_biggest_shell(uc.data)
        dm = uc.modifiers.new("dm", "DECIMATE")
        dm.ratio = min(1.0, cfg.get("faces", 3000) * share / max(1, len(uc.data.polygons)))
        bpy.ops.object.modifier_apply(modifier="dm")
        sm = uc.modifiers.new("sm", "SMOOTH"); sm.iterations = 4; sm.factor = 0.5
        bpy.ops.object.modifier_apply(modifier="sm")

        for vg in body.vertex_groups: uc.vertex_groups.new(name=vg.name)
        dt = uc.modifiers.new("dt", "DATA_TRANSFER"); dt.object = part
        dt.use_vert_data = True; dt.data_types_verts = {"VGROUP_WEIGHTS"}; dt.vert_mapping = "NEAREST"
        dt.layers_vgroup_select_src = "ALL"; dt.layers_vgroup_select_dst = "NAME"
        bpy.ops.object.modifier_apply(modifier="dt")
        bpy.ops.object.mode_set(mode="WEIGHT_PAINT")
        bpy.ops.object.vertex_group_smooth(group_select_mode="ALL", factor=0.5, repeat=cfg.get("smooth", 8))
        bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=4)
        bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)
        bpy.ops.object.mode_set(mode="OBJECT")
        uc.data.materials.append(mat)
        if body.data.uv_layers:  # one UV map under the body's name (all at the one-colour texture's middle)
            uv = uc.data.uv_layers.new(name=body.data.uv_layers.active.name)
            uv.data.foreach_set("uv", [0.5] * (2 * len(uv.data)))
        for p in uc.data.polygons: p.use_smooth = True
        total += len(uc.data.polygons)
        bpy.data.objects.remove(part)
        parts.append(uc)
    for x in scene.objects: x.select_set(False)
    for uc in parts: uc.select_set(True)
    body.select_set(True); bpy.context.view_layer.objects.active = body
    bpy.ops.object.join()
    for slot in body.material_slots:  # (the join can leave the skins' slot empty)
        if slot.material is None: slot.material = mat
    print("UNDERCOAT %d faces in %d parts" % (total, len(parts)))


# --- checking -------------------------------------------------------------------------------------------------------------
def mesh_edges():
    bm = bmesh.new()
    bm.from_mesh(body.data)
    e = np.array([(e.verts[0].index, e.verts[1].index) for e in bm.edges], dtype=np.int64)
    bm.free()
    return e


EDGES = mesh_edges()


# --- loose pieces move as one ---------------------------------------------------------------------------------------------
# Darwin's fur is hundreds of loose clumps. One that sits where the arm meets the body has some arm and some body weight on
# each vertex, different from vertex to vertex, so when the arm moves it pulls apart (a torn clump: tufts flying off the
# shoulder). Every loose piece under RIGID_BELOW vertices gets one set of weights, the piece's average (its strongest
# MAX_INFLUENCES, normalised), so it moves as one piece; the body's own skin keeps its per-vertex weights.
RIGID_BELOW = getattr(spec, "RIGID_BELOW", 600)
MAX_INFLUENCES = 4


ISLAND_WEIGHTS = getattr(spec, "ISLAND_WEIGHTS", "average")
JOINT_BAND = getattr(spec, "JOINT_BAND", 0.045)  # metres either side of a joint where a piece shares the two bones


SOLO = set(getattr(spec, "SOLO_BONES", ("gun.l", "gun.r")))  # props: their pieces never take a body bone's weights


def rigid_islands():
    """Every loose piece under RIGID_BELOW vertices gets one set of weights.
    "average": the piece's average weights. "bones": the bone with most of its weight (what the auto weights say it is
    part of) alone, shared with that bone's parent or child only near the joint between them, by where the piece's middle
    is along the bone. A piece with several bones' weights spread over it moves with them all and pulls away from its
    neighbours when they turn a lot (the gorilla's arm fur scattering as the arm lifts); one bone each keeps a limb's fur
    together, and the joint is the only seam."""
    nv = len(body.data.vertices)
    par = list(range(nv))
    def find(a):
        while par[a] != a:
            par[a] = par[par[a]]; a = par[a]
        return a
    for a, b in EDGES:
        ra, rb = find(int(a)), find(int(b))
        if ra != rb: par[ra] = rb
    # glTF splits vertices at UV/material seams; those copies are not loose pieces. A model that sets
    # `weld_uv_islands` (Koko's repaired body) has its coincident copies joined before the pieces are sorted.
    if bool(body.get("weld_uv_islands", False)):
        positions = {}
        for i, vertex in enumerate(body.data.vertices):
            key = tuple(round(float(v), 6) for v in vertex.co)
            if key in positions:
                a, b = find(i), find(positions[key])
                if a != b: par[a] = b
            else: positions[key] = i
    groups = {}
    for i in range(nv): groups.setdefault(find(i), []).append(i)
    vg = body.vertex_groups
    names = {g.index: g.name for g in vg}
    index = {g.name: g.index for g in vg}
    done = 0
    for verts in groups.values():
        if len(verts) >= RIGID_BELOW: continue
        tot = {}
        for i in verts:
            for g in body.data.vertices[i].groups:
                tot[g.group] = tot.get(g.group, 0.0) + g.weight
        if not tot: continue
        if names[max(tot, key=tot.get)] in SOLO:  # a prop's piece (a pistol's grip) stays all on the prop
            top = [(max(tot, key=tot.get), 1.0)]
        elif ISLAND_WEIGHTS == "bones":
            top = island_bones(verts, tot, names, index)
        else:
            top = sorted(tot.items(), key=lambda kv: -kv[1])[:MAX_INFLUENCES]
            top = [(g, w) for g, w in top if w > 0.05 * top[0][1]]
        s = sum(w for _, w in top)
        if s <= 0: continue
        for i in verts:
            for g in list(body.data.vertices[i].groups):
                vg[g.group].remove([i])
        for g, w in top:
            vg[g].add(verts, w / s, "REPLACE")
        done += 1
    # specks (a few vertices: bits of trim, gun details) follow what they sit on: the nearest bigger piece's weights
    from mathutils import kdtree
    TINY = getattr(spec, "TINY_PIECE", 16)
    big = [i for vs in groups.values() if len(vs) >= TINY for i in vs]
    kd = kdtree.KDTree(len(big))
    for i in big: kd.insert(body.data.vertices[i].co, i)
    kd.balance()
    specks = 0
    for verts in groups.values():
        if len(verts) >= TINY: continue
        own = {}
        for i in verts:
            for g in body.data.vertices[i].groups: own[g.group] = own.get(g.group, 0.0) + g.weight
        if own and names[max(own, key=own.get)] in SOLO:
            src = [(max(own, key=own.get), 1.0)]
        else:
            c = sum((body.data.vertices[i].co for i in verts), Vector()) / len(verts)
            _, j, _ = kd.find(c)
            src = [(g.group, g.weight) for g in body.data.vertices[j].groups]
        for i in verts:
            for g in list(body.data.vertices[i].groups): vg[g.group].remove([i])
        for g, w in src: vg[g].add(verts, w, "REPLACE")
        specks += 1
    print("SPECKS %d tiny pieces now follow the piece they sit on" % specks)
    print("RIGID %d loose pieces (under %d vertices) now move as one (%s)" % (done, RIGID_BELOW, ISLAND_WEIGHTS))


def island_bones(verts, tot, names, index):
    main = names[max(tot, key=tot.get)]
    if main not in B: return [(index[main], 1.0)]
    c = Vector((0, 0, 0))
    for i in verts: c += body.data.vertices[i].co
    c = body.matrix_world @ (c / len(verts))
    h, t = B[main].head_local, B[main].tail_local
    L = (t - h).length
    s = (c - h).dot((t - h) / L)  # how far along the bone (metres from its head)
    def other(name):
        return index.get(name) if name and name in index else None
    if s < JOINT_BAND and B[main].parent is not None and other(B[main].parent.name) is not None:
        k = 0.5 + 0.5 * max(-1.0, s / JOINT_BAND)
        return [(index[main], k), (other(B[main].parent.name), 1 - k)]
    if s > L - JOINT_BAND:
        kids = [k for k in B[main].children if other(k.name) is not None and tot.get(index[k.name], 0) > 0]
        if kids:
            kid = max(kids, key=lambda k: tot.get(index[k.name], 0))
            k = 0.5 + 0.5 * min(1.0, (L - s) / JOINT_BAND)
            return [(index[main], k), (index[kid.name], 1 - k)]
    return [(index[main], 1.0)]


if RIGID_BELOW > 0:
    rigid_islands()
if getattr(spec, "UNDERCOAT", None):  # (after the clumps have their weights: the skins take theirs from them)
    undercoat(spec.UNDERCOAT)
    EDGES = mesh_edges()


def coords(obj_eval_mesh, mw):
    n = len(obj_eval_mesh.vertices)
    a = np.empty(n * 3, dtype=np.float64)
    obj_eval_mesh.vertices.foreach_get("co", a)
    a = a.reshape(n, 3)
    M = np.array(mw)
    return a @ M[:3, :3].T + M[:3, 3]


def apply(pose):
    for n in ORDER:
        PB[n].rotation_quaternion = pose.basis[n].to_quaternion()
        PB[n].location = pose.basis[n].to_translation()
    bpy.context.view_layer.update()


def deformed():
    dg = bpy.context.evaluated_depsgraph_get()
    ev = body.evaluated_get(dg)
    m = ev.to_mesh()
    co = coords(m, ev.matrix_world)
    ev.to_mesh_clear()
    return co


apply(Pose())
REST_CO = deformed()
REST_LEN = np.linalg.norm(REST_CO[EDGES[:, 0]] - REST_CO[EDGES[:, 1]], axis=1)
KEEP = REST_LEN > 0.002
# The under-coat skins (UNDERCOAT) are hidden under the fur and stretch at the joints like any skin: their edges only
# count as torn past SKIN_STRETCH / SKIN_SQUASH (a fold-through or a tear you would see), the rest by STRETCH / SQUASH.
SKIN_STRETCH, SKIN_SQUASH = 4.0, 0.1
_skin = np.zeros(len(body.data.vertices), dtype=bool)
if getattr(spec, "UNDERCOAT", None):
    mi = [i for i, m in enumerate(body.data.materials) if m and m.name.startswith("Undercoat")]
    for p in body.data.polygons:
        if p.material_index in mi: _skin[list(p.vertices)] = True
SKIN_EDGE = _skin[EDGES[:, 0]] & _skin[EDGES[:, 1]]
H = float(REST_CO[:, 2].max())
UNITS = spec.HEIGHT / H  # game units per metre (the view fits the model to the fighter's height)


def fold(pose, upper, lower):
    a = (pose.tail(upper) - pose.head(upper)).normalized()
    b = (pose.tail(lower) - pose.head(lower)).normalized()
    return math.degrees(a.angle(b))


# --- contact sheets -------------------------------------------------------------------------------------------------------
if SHEETS:
    os.makedirs(SHEETS, exist_ok=True)
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "TEXTURE"
    scene.render.resolution_x = scene.render.resolution_y = 420
    scene.world = bpy.data.worlds.new("w"); scene.world.color = (0.35, 0.38, 0.42)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    scene.collection.objects.link(cam); scene.camera = cam
    cam.data.type = "ORTHO"; cam.data.ortho_scale = H * 1.75


def render(path, view):
    # "side": the game's view (him facing right, seen from his left); "front": facing the camera
    if view == "side":
        cam.location = (-6, 0, H * 0.55); cam.rotation_euler = (math.radians(90), 0, math.radians(-90))
    else:
        cam.location = (0, -6, H * 0.55); cam.rotation_euler = (math.radians(90), 0, 0)
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)


# --- every move --------------------------------------------------------------------------------------------------------------
report = {"units_per_m": UNITS, "height_m": H, "moves": {}}
failed = []
ONLY = os.environ.get("ANIM_ONLY")  # comma-separated moves, to iterate on a few (the GLB then holds only those)
AMP = getattr(spec, "EXAGGERATE", None)
# A spec's FLOOR_SKIP = ("thumb", "index", ...): vertices those bones carry most are left out of the floor check (a model
# whose hands bake open and are closed into fists afterwards: the open fingers reach a hand's length further than a fist)
FLOOR_SKIP = tuple(getattr(spec, "FLOOR_SKIP", ()))
_FLOOR_MASK = []


def floor_mask():
    if not _FLOOR_MASK:
        names = {g.index: g.name for g in body.vertex_groups}
        m = np.ones(len(body.data.vertices), bool)
        if FLOOR_SKIP:
            for v in body.data.vertices:
                if len(v.groups) and names[max(v.groups, key=lambda g: g.weight).group].split(".")[0].rstrip("0123456789") in FLOOR_SKIP:
                    m[v.index] = False
        _FLOOR_MASK.append(m)
    return _FLOOR_MASK[0]


def measure(mv, poses):
    """The clip's worst frame: torn edges, the most folded elbow / knee, the lowest point under the floor."""
    worst = {"bad": 0, "bad_frame": 0, "max_stretch": 1.0, "min_squash": 1.0, "fold": 0.0, "floor": 0.0}
    for f, pose in enumerate(poses):
        apply(pose)
        co = deformed()
        r = np.linalg.norm(co[EDGES[:, 0]] - co[EDGES[:, 1]], axis=1)[KEEP] / REST_LEN[KEEP]
        sk = SKIN_EDGE[KEEP]
        hi, lo = np.where(sk, SKIN_STRETCH, STRETCH), np.where(sk, SKIN_SQUASH, SQUASH)
        bad = int(((r > hi) | (r < lo)).sum())
        worst["max_stretch"] = max(worst["max_stretch"], float(r.max()))
        worst["min_squash"] = min(worst["min_squash"], float(r.min()))
        if bad > worst["bad"]: worst["bad"], worst["bad_frame"] = bad, f
        for limb, (u, l) in LIMBS.items():
            if not limb.startswith("mech"): worst["fold"] = max(worst["fold"], fold(pose, u, l))
        z = np.where(floor_mask(), co[:, 2], np.inf)
        if not mv.get("air") and float(z.min()) < worst["floor"]:
            i = int(z.argmin())
            worst["floor"] = float(co[i, 2])
            vgs = body.data.vertices[i].groups  # which bone pushed through the floor, to know what to fix
            worst["floor_at"] = [f, body.vertex_groups[max(vgs, key=lambda g: g.weight).group].name if len(vgs) else "?"]
    return worst


def passes(w): return w["bad"] <= BAD_EDGES and w["fold"] <= FOLD and w["floor"] > -0.02


def no_worse(w, base):  # (a move that fails as keyed may be exaggerated as long as it fails no worse)
    return (w["bad"] <= max(BAD_EDGES, base["bad"] * 1.1 + 5) and w["fold"] <= max(FOLD, base["fold"] + 0.5)
            and w["floor"] > min(-0.02, base["floor"] - 0.005))


# Each attack is tried at the spec's full exaggeration, then less (STEPS: the share kept of the body's turns and shift,
# and of the limbs' reach) until its body holds together: no more torn edges, folded joints or floor sink than the check
# allows (or than the move as keyed has). The body's motion reads best from afar, so it gives way after the reach does.
STEPS = ((1.0, 1.0), (1.0, 0.5), (1.0, 0.0), (0.7, 0.7), (0.7, 0.0), (0.45, 0.45), (0.45, 0.0), (0.2, 0.2), (0.2, 0.0),
         (0.0, 0.0))
BODY = ("rot", "at")
FULL = AMP
def attempt(mv):
    """The move at the most exaggeration its body holds together under (see STEPS): its poses, key frames and check."""
    global AMP
    base = None
    for tb, tl in (STEPS if FULL and mv.get("exaggerate") is not False and (mv.get("hits") or mv.get("data")) else ((0.0, 0.0),)):
        AMP = {k: 1 + (v - 1) * (tb if k in BODY else tl) for k, v in FULL.items()} if FULL and (tb or tl) else None
        poses, keyframes = frames_of(mv)
        poses = smooth(mv, poses)
        worst = measure(mv, poses)
        if not (tb or tl): break
        if passes(worst): break
        if base is None:
            AMP = None
            base = measure(mv, smooth(mv, frames_of(mv)[0]))
        if not passes(base) and no_worse(worst, base): break
    worst["amp"] = [tb, tl]
    return poses, keyframes, worst


for mv in [m for m in spec.MOVES if not ONLY or m["move"] in ONLY.split(",")]:
    NO_SMOOTH = False
    poses, keyframes, worst = attempt(mv)
    worst["smooth"] = bool(getattr(spec, "SMOOTH", None)) and not mv.get("loop")
    if worst["smooth"] and not passes(worst):  # smoothed, it tore: as keyed instead, if that holds together better
        NO_SMOOTH = True
        p2, k2, w2 = attempt(mv)
        if passes(w2) or w2["bad"] < worst["bad"]:
            poses, keyframes, worst = p2, k2, w2
            worst["smooth"] = False
        NO_SMOOTH = False
    hits = []
    for h in mv.get("hits", []):
        p = poses[h["frame"]]
        pt = p.head(h["bone"]).lerp(p.tail(h["bone"]), h.get("t", 1.0))
        hits.append({"frame": h["frame"], "x": round(-pt.y * UNITS, 2), "y": round(pt.z * UNITS, 2)})
    ok = worst["bad"] <= BAD_EDGES and worst["fold"] <= FOLD and worst["floor"] > -0.02
    if not ok: failed.append(mv["clip"])
    w = {k: (round(v, 3) if isinstance(v, float) else v) for k, v in worst.items()}
    report["moves"][mv["move"]] = {"clip": mv["clip"], "frames": mv["frames"], "hits": hits, "check": w, "ok": ok}
    print("MOVE %-11s %-20s ok=%s %s hits=%s" % (mv["move"], mv["clip"], ok, json.dumps(w), hits))
    write_action(mv["clip"], poses)
    if SHEETS:
        for f in mv.get("sheet") or keyframes:
            apply(poses[f])
            for view in ("side", "front"):
                render(os.path.join(SHEETS, "%s_%03d_%s.png" % (mv["clip"], f, view)), view)

with open(REPORT, "w") as fh:
    json.dump(report, fh, indent=1)

# --- export ---------------------------------------------------------------------------------------------------------------
apply(Pose())
arm.animation_data.action = None
for t in arm.animation_data.nla_tracks:
    t.mute = False
bpy.ops.export_scene.gltf(filepath=DST, export_format="GLB", export_animations=True, export_animation_mode="ACTIONS",
                          export_skins=True, export_morph=False, export_apply=False, export_yup=True, export_texcoords=True,
                          export_normals=True, export_tangents=True, export_materials="EXPORT", export_all_influences=False,
                          export_force_sampling=True, export_frame_step=1, export_reset_pose_bones=True,
                          export_optimize_animation_size=False)
print("FAILED " + json.dumps(failed))
print("DONE")
