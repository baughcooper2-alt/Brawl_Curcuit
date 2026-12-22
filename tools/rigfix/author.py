# Author a new fighter clip from key poses (clip_fix.py's "author" step, which runs first so the later steps also see it).
#
# A clip is a list of keys. Each key is a pose made of:
#   "from": [<clip>, <frame>]     the base pose (fingers, feet, anything not set below); a key without one keeps the last
#   "hips": [x, y, z]             the hips moved this far (game units, in the fighter's frame: x to its left, y up, z ahead)
#   "body": {"hips" | "spine" | "chest" | "head": [pitch, yaw, roll]}   each turned this far (degrees, in the fighter's
#                                 frame: pitch + bends forward, yaw + turns to its left, roll + leans to its right),
#                                 on top of the base pose, from the hips up (each part carries the ones above it); any
#                                 other bone named here (a tail's links) is turned after the trunk, in the body's own
#                                 frame (the fighter's frame turned as the hips are), so it rides with a body that tumbles
#   "hand.l" / "hand.r" / "foot.l" / "foot.r": [x, y, z] or {"pos": [x, y, z], "pole": [x, y, z], "turn": [p, y, r]}
#                                 where the wrist / ankle goes (game units from the fighter's origin on the floor, its
#                                 frame as above); "pole" is the way the elbow / knee points (default: the rest pose's
#                                 hinge swung onto the new reach, with no roll about the bone's length, then turned
#                                 about the reach by as much as each key's base pose turns it, eased between keys; so
#                                 the plane matches the base pose at the keys and never wrings the skin in between);
#                                 "turn" turns the hand / foot on top of its base pose.
#                                 A limb given at every key follows the curve through those places (a hand's as a
#                                 direction and a distance from its shoulder, so it swings in an arc); one given at some
#                                 keys is offset from where the base pose has it (the offset eased between keys, zero
#                                 where not given); one never given is left to the base pose. "base" in place of a
#                                 place means where the base pose has it (the limb is still solved on its hinge); at a
#                                 key that leaves a limb out, the limb is exactly the base pose's (eased to and from it).
# Between keys every value is eased along a Catmull-Rom curve (two keys on one base clip play that clip through between
# their frames; on different clips their poses are blended with an ease in-out), and every
# frame at 60 fps is solved and written down, so the clip is as smooth as its keys. The arms and legs are solved by
# two-bone IK on the rig's own bone lengths; the elbow / knee hinge stays the hinge the fighter's clips use (the bend plane
# from the pole, the upper bone turned so its hinge lies across that plane), so nothing bends sideways or backward. A
# foot keeps the base pose's turn in the world (planted flat) unless "turn" says otherwise; a hand keeps its pose on the
# forearm.
#
#   {"name": "<new clip>", "frames": 30, "scale": 25.19, "keys": [{"f": 0, "from": ["Darwin_V3_State_Idle", 0], ...}, ...],
#    "hinges": {"elbow.l": [x, y, z], ...}}   (hinges: each upper bone's hinge axis in its own frame, as anatomy.py learns it)
import numpy as np
from skin_eval import qmat

FPS = 60.0


def q_from_m(m):
    t = np.trace(m)
    if t > 0:
        s = np.sqrt(t + 1) * 2; return np.array([(m[2, 1] - m[1, 2]) / s, (m[0, 2] - m[2, 0]) / s, (m[1, 0] - m[0, 1]) / s, 0.25 * s])
    i = int(np.argmax([m[0, 0], m[1, 1], m[2, 2]])); j, k = (i + 1) % 3, (i + 2) % 3
    s = np.sqrt(1 + m[i, i] - m[j, j] - m[k, k]) * 2
    q = np.zeros(4); q[i] = 0.25 * s; q[j] = (m[j, i] + m[i, j]) / s; q[k] = (m[k, i] + m[i, k]) / s; q[3] = (m[k, j] - m[j, k]) / s
    return q / np.linalg.norm(q)


def axis_angle(ax, deg):
    ax = np.asarray(ax, float); ax = ax / np.linalg.norm(ax); h = np.radians(deg) / 2
    return qmat(np.r_[ax * np.sin(h), np.cos(h)])


def euler(p, y, r):  # the fighter's frame: pitch about x (forward bends down), yaw about y, roll about z
    return axis_angle([0, 1, 0], y) @ axis_angle([1, 0, 0], p) @ axis_angle([0, 0, 1], -r)


def frame_from(a, b):  # an orthonormal frame whose first axis is a and second lies toward b
    a = a / np.linalg.norm(a); b = b - a * np.dot(a, b); b = b / max(np.linalg.norm(b), 1e-9)
    return np.stack([a, b, np.cross(a, b)], 1)


def catmull(keys_f, vals, f):
    """Catmull-Rom through (keys_f, vals) at frame f (clamped ends)."""
    n = len(keys_f)
    if n == 1: return vals[0]
    i = int(np.clip(np.searchsorted(keys_f, f, side='right') - 1, 0, n - 2))
    f0, f1 = keys_f[i], keys_f[i + 1]; u = (f - f0) / max(f1 - f0, 1e-9)
    p0, p1, p2, p3 = vals[max(i - 1, 0)], vals[i], vals[i + 1], vals[min(i + 2, n - 1)]
    # tangents scaled by the spacing of the keys (non-uniform Catmull-Rom), so uneven keys don't overshoot
    d0 = (p2 - p0) / max(keys_f[min(i + 1, n - 1)] - keys_f[max(i - 1, 0)], 1e-9) * (f1 - f0)
    d1 = (p3 - p1) / max(keys_f[min(i + 2, n - 1)] - keys_f[i], 1e-9) * (f1 - f0)
    h00, h10, h01, h11 = 2 * u ** 3 - 3 * u ** 2 + 1, u ** 3 - 2 * u ** 2 + u, -2 * u ** 3 + 3 * u ** 2, u ** 3 - u ** 2
    return h00 * p1 + h10 * d0 + h01 * p2 + h11 * d1


LIMBS = {'hand.l': ('upperarm.l', 'lowerarm.l', 'hand.l', 'elbow.l'), 'hand.r': ('upperarm.r', 'lowerarm.r', 'hand.r', 'elbow.r'),
         'foot.l': ('upperleg.l', 'lowerleg.l', 'foot.l', 'knee.l'), 'foot.r': ('upperleg.r', 'lowerleg.r', 'foot.r', 'knee.r')}
BODY = ['hips', 'spine', 'chest', 'head']


def author(g, spec, poser):
    I = g.index; sc = float(spec['scale']); F = int(spec['frames'])
    keys = sorted(spec['keys'], key=lambda k: k['f'])
    # the parts turned: the trunk, then any other bone a key names in "body" (a tail's links, in the order first named)
    body_n = list(BODY) + [n for n in dict.fromkeys(x for k in keys for x in k.get('body', {})) if n not in BODY and n in I]
    src = None
    for k in keys:
        src = k.get('from', src); k['_from'] = src
    kf = np.array([k['f'] for k in keys], float)
    hinges = {k: np.array(v, float) for k, v in spec['hinges'].items()}
    P = poser; par = P.parent
    # the base pose at every key, and the joints it puts where (world, model units)
    base = []
    for k in keys:
        c, fr = k['_from']
        T, R, S = P.local(c, np.array([fr / FPS]))
        base.append((T[0], R[0], S[0]))
    bone_len = {}
    for lim, (u, l, e, _) in LIMBS.items():
        bone_len[lim] = (np.linalg.norm(P.rest_t[I[l]] * P.rest_s[I[u]]), np.linalg.norm(P.rest_t[I[e]] * P.rest_s[I[l]]))

    def pose_world(T, R, S):
        return P.world(T[None], R[None], S[None])[0]

    # key values of every control (filled from the base pose where a key leaves it out)
    def ctl(k, b, kind, name):
        T, R, S = b
        if kind == 'hips': return np.array(k.get('hips', [0, 0, 0]), float)
        if kind == 'body': return np.array(k.get('body', {}).get(name, [0, 0, 0]), float)
        v = k.get(name)
        if kind == 'pole':
            return np.array(v['pole'], float) if isinstance(v, dict) and 'pole' in v else np.zeros(3)
        if kind == 'polew':
            return np.array([1.0 if isinstance(v, dict) and 'pole' in v else 0.0])
        if kind == 'turn':
            return np.array(v['turn'], float) if isinstance(v, dict) and 'turn' in v else np.zeros(3)
        if v is None: return None
        pos = v['pos'] if isinstance(v, dict) else v
        if isinstance(pos, str): return 'base'  # "base": where the base pose puts it (the limb is still solved, on its hinge)
        return np.array(pos, float)
    curves = {}
    curves['hips'] = np.array([ctl(k, b, 'hips', None) for k, b in zip(keys, base)])
    for n in body_n: curves['body.' + n] = np.array([ctl(k, b, 'body', n) for k, b in zip(keys, base)])
    for lim in LIMBS:
        curves['pole.' + lim] = np.array([ctl(k, b, 'pole', lim) for k, b in zip(keys, base)])
        curves['polew.' + lim] = np.array([ctl(k, b, 'polew', lim) for k, b in zip(keys, base)])
        curves['turn.' + lim] = np.array([ctl(k, b, 'turn', lim) for k, b in zip(keys, base)])
    # each limb: placed at every key (absolute: the curve through the given places), at none (left to the base pose),
    # or at some (offset: the curve through each key's offset from where its base pose puts the limb, zero where not
    # given, added to the base pose's own place on every frame, so the limb follows the base clip's motion in between)
    mode = {}
    posed_keys = []
    for k, b in zip(keys, base):
        T, R, S = (x.copy() for x in b)
        posed_keys.append(apply_body(P, I, T, R, S, k.get('hips', [0, 0, 0]), {n: k.get('body', {}).get(n, [0, 0, 0]) for n in body_n}, sc))
    for lim, (u, l, e, _) in LIMBS.items():
        given = [ctl(k, b, 'pos', lim) for k, b in zip(keys, base)]
        any_base = any(isinstance(v, str) for v in given)
        curves['fk.' + lim] = np.array([[1.0 if v is None else 0.0] for v in given])
        given = [W[I[e], :3, 3] * sc if isinstance(v, str) else v for v, W in zip(given, posed_keys)]
        n_given = sum(v is not None for v in given)
        # (a "base" anywhere makes it an offset limb, so it follows the base clip's own motion between keys)
        mode[lim] = 'abs' if n_given == len(keys) and not any_base else ('none' if n_given == 0 else 'off')
        if mode[lim] in ('abs', 'off') and lim.startswith('hand'):
            # a hand swings about its shoulder: its places are eased as a direction and a distance from the shoulder,
            # so between keys it sweeps an arc instead of cutting a straight line in past the shoulder
            # (a hand given at only some keys: the base pose's own places fill the others, and the arc of those base
            # places is taken back off, so between such keys the hand still follows the base clip's motion)
            def arcs(pts):
                rel = np.array([v - W[I[u], :3, 3] * sc for v, W in zip(pts, posed_keys)]); ln = np.linalg.norm(rel, axis=1)
                return rel / np.maximum(ln, 1e-9)[:, None], ln[:, None]
            basep = [W[I[e], :3, 3] * sc for W in posed_keys]
            curves['dir.' + lim], curves['len.' + lim] = arcs([v if v is not None else bp for v, bp in zip(given, basep)])
            if mode[lim] == 'off': curves['bdir.' + lim], curves['blen.' + lim] = arcs(basep)
            mode[lim] = 'arc' if mode[lim] == 'abs' else 'arcoff'
        elif mode[lim] == 'abs': curves['pos.' + lim] = np.array(given)
        elif mode[lim] == 'off':
            curves['pos.' + lim] = np.array([v - W[I[e], :3, 3] * sc if v is not None else np.zeros(3) for v, W in zip(given, posed_keys)])

    for lim, (u, l, e, hn) in LIMBS.items():
        if u not in I: continue
        tw = np.unwrap([plane_twist(P, I, W, u, l, e, hinges[hn]) for W in posed_keys])
        curves['twist.' + lim] = tw[:, None]

    def base_pose(f):
        """The base pose at frame f: where two keys share a base clip, that clip sampled at the frame eased between
        theirs (so it plays through); otherwise the two keys' poses blended with an ease in-out."""
        i = int(np.clip(np.searchsorted(kf, f, side='right') - 1, 0, len(kf) - 1)); j = min(i + 1, len(kf) - 1)
        if j != i and keys[i]['_from'][0] == keys[j]['_from'][0]:
            fr = catmull(kf, np.array([float(k['_from'][1]) if k['_from'][0] == keys[i]['_from'][0] else np.nan for k in keys]), f)
            if not np.isfinite(fr):  # a neighbour key on another clip: plain linear between the two
                fr = keys[i]['_from'][1] + (keys[j]['_from'][1] - keys[i]['_from'][1]) * (f - kf[i]) / (kf[j] - kf[i])
            T, R, S = P.local(keys[i]['_from'][0], np.array([fr / FPS]))
            return T[0].copy(), R[0].copy(), S[0].copy()
        u = 0.0 if j == i else (f - kf[i]) / (kf[j] - kf[i]); u = u * u * (3 - 2 * u)
        T = base[i][0] + (base[j][0] - base[i][0]) * u
        S = base[i][2] + (base[j][2] - base[i][2]) * u
        qa, qb = base[i][1], base[j][1]
        dot = np.sum(qa * qb, -1, keepdims=True); qb = np.where(dot < 0, -qb, qb)
        R = qa + (qb - qa) * u; R = R / np.linalg.norm(R, axis=-1, keepdims=True)  # (nlerp: the keys are close poses)
        return T, R, S

    caps = capsules(P, I)
    hands = [h for h in ('hand.l', 'hand.r') if h in I and mode[h] != 'none']

    def solve_frame(f, push, keep):
        T, R, S = base_pose(f)
        c = {n: catmull(kf, curves[n], f) for n in curves}
        W = apply_body(P, I, T, R, S, c['hips'], {n: c['body.' + n] for n in body_n}, sc)
        # how far the base pose itself already has each hand in the body: the keep-out pushes only past that
        base_need = {}
        for h in hands:
            v0 = clearance(caps, W, I, h[-1]); base_need[h] = 0.0 if v0 is None else float(np.linalg.norm(v0))
        tg = {}
        for lim, (bu, bl, be, hn) in LIMBS.items():
            if bu not in I or mode[lim] == 'none': continue
            if mode[lim] in ('arc', 'arcoff'):
                dv = c['dir.' + lim]; dv = dv / max(np.linalg.norm(dv), 1e-9)
                tg[lim] = W[I[bu], :3, 3] + dv * c['len.' + lim][0] / sc
                if mode[lim] == 'arcoff':
                    bd = c['bdir.' + lim]; bd = bd / max(np.linalg.norm(bd), 1e-9)
                    tg[lim] = tg[lim] + W[I[be], :3, 3] - (W[I[bu], :3, 3] + bd * c['blen.' + lim][0] / sc)
            elif mode[lim] == 'abs': tg[lim] = c['pos.' + lim] / sc
            else: tg[lim] = W[I[be], :3, 3] + c['pos.' + lim] / sc
            tg[lim] = tg[lim] + push.get(lim, 0)
            solve_limb(P, I, T, R, S, W, bu, bl, be, hinges[hn], tg[lim], c['pole.' + lim],
                       float(np.clip(c['polew.' + lim][0], 0, 1)), c['turn.' + lim], bone_len[lim], foot=lim.startswith('foot'),
                       twist=float(np.degrees(c['twist.' + lim][0])))
            W = pose_world(T, R, S)
        extra = {}
        if keep:  # keep the hands and forearms out of the body (no deeper than the base pose has them): push the wrist out
            for h in hands:
                bu, bl, be, hn = LIMBS[h]; add = np.zeros(3)
                for _ in range(6):
                    v = clearance(caps, W, I, h[-1])
                    if v is None: break
                    nv_ = float(np.linalg.norm(v))
                    if nv_ <= base_need[h] + 1e-4: break
                    add = add + v * (nv_ - base_need[h]) / nv_
                    solve_limb(P, I, T, R, S, W, bu, bl, be, hinges[hn], tg[h] + add, c['pole.' + h],
                               float(np.clip(c['polew.' + h][0], 0, 1)), c['turn.' + h], bone_len[h], foot=False,
                               twist=float(np.degrees(c['twist.' + h][0])))
                    W = pose_world(T, R, S)
                extra[h] = add
        return T, R, extra

    # pass 1 finds how far each hand must be pushed out of the body on each frame; that push is smoothed over the
    # frames (so the hand eases around the body instead of sliding along it), and pass 2 solves again with it, still
    # clearing whatever little is left
    push1 = [solve_frame(f, {}, True)[2] for f in range(F + 1)]
    push = [{} for _ in range(F + 1)]
    for h in hands:
        v = np.array([p.get(h, np.zeros(3)) for p in push1])
        mag = np.linalg.norm(v, axis=1)
        for _ in range(3):  # widen, so the smoothing doesn't eat the peak
            mag = np.maximum(mag, np.maximum(np.r_[mag[1:], 0], np.r_[0, mag[:-1]]) * 0.8)
        for _ in range(4):
            v = np.r_[v[:1], v, v[-1:]]; v = (v[:-2] + 2 * v[1:-1] + v[2:]) / 4
        n = np.linalg.norm(v, axis=1); v = v * (mag / np.maximum(n, 1e-9) * (n > 1e-9))[:, None]
        raw = np.array([p.get(h, np.zeros(3)) for p in push1])
        env = np.clip(np.minimum(np.arange(F + 1), F - np.arange(F + 1)) / 3.0, 0, 1)[:, None]
        v = env * v + (1 - env) * raw  # (the ends keep their own push, so a clip still starts and ends on its base pose)
        for f in range(F + 1): push[f][h] = v[f]
    out_T = np.zeros((F + 1, P.N, 3)); out_R = np.zeros((F + 1, P.N, 4)); out_S = np.ones((F + 1, P.N, 3))
    for f in range(F + 1):
        T, R, _ = solve_frame(f, push[f], True)
        # a limb a key leaves out is the base pose's own there (eased in and out around it)
        T0, R0, S0 = base_pose(f); c = {n: catmull(kf, curves[n], f) for n in curves}
        apply_body(P, I, T0, R0, S0, c['hips'], {n: c['body.' + n] for n in body_n}, sc)
        for lim, bones in LIMBS.items():
            if bones[0] not in I or mode[lim] == 'none': continue
            i = int(np.clip(np.searchsorted(kf, f, side='right') - 1, 0, len(kf) - 1)); j = min(i + 1, len(kf) - 1)
            u = 0.0 if j == i else (f - kf[i]) / (kf[j] - kf[i]); u = u * u * (3 - 2 * u)
            w = curves['fk.' + lim][i, 0] * (1 - u) + curves['fk.' + lim][j, 0] * u
            if w <= 1e-6: continue
            for b in bones[:3]:
                qa, qb = R[I[b]], R0[I[b]]
                if np.dot(qa, qb) < 0: qb = -qb
                R[I[b]] = slerp_q(qa, qb, w)
        out_S[f] = S0
        out_T[f], out_R[f] = T, R
    author.last_S = out_S
    return out_T, out_R


OBST = ['hips', 'spine', 'chest', 'head', 'upperleg.l', 'lowerleg.l', 'upperleg.r', 'lowerleg.r']
CHILD = {'hips': 'spine', 'spine': 'chest', 'chest': 'head', 'upperarm.l': 'lowerarm.l', 'lowerarm.l': 'hand.l',
         'upperarm.r': 'lowerarm.r', 'lowerarm.r': 'hand.r', 'upperleg.l': 'lowerleg.l', 'lowerleg.l': 'foot.l',
         'upperleg.r': 'lowerleg.r', 'lowerleg.r': 'foot.r'}


def slerp_q(a, b, u):
    d = float(np.clip(np.dot(a, b), -1, 1))
    if d > 0.9995: q = a + (b - a) * u; return q / np.linalg.norm(q)
    th = np.arccos(d); return (np.sin((1 - u) * th) * a + np.sin(u * th) * b) / np.sin(th)


def capsules(P, I):
    """Each body part as a capsule (its bone, and the radius of the skin it drives), from the rest pose, the same way
    the anatomy check measures them."""
    if getattr(P, '_caps', None) is not None: return P._caps
    RW = P.world(P.rest_t[None], P.rest_r[None], P.rest_s[None])[0]
    pts_all = P.body['pos']; dom = P.body['dom']; caps = {}
    for b in OBST + ['lowerarm.l', 'lowerarm.r', 'hand.l', 'hand.r']:
        if b not in I: continue
        sel = dom == I[b]
        if sel.sum() < 10: continue
        pts = pts_all[sel]; p0 = RW[I[b], :3, 3]; c = CHILD.get(b)
        if c and c in I: p1 = RW[I[c], :3, 3]; tip = None
        else:
            far = pts[np.argmax(np.linalg.norm(pts - p0, axis=1))]; p1 = p0 + (far - p0) * 0.7
            tip = (np.linalg.inv(RW[I[b]]) @ np.r_[p1, 1])[:3]
        d = np.array([seg_pt(p0, p1, q)[1] for q in pts])
        caps[b] = dict(r=float(np.percentile(d, 55)), child=c if tip is None else None, tip=tip)
    P._caps = caps
    return caps


def seg_pt(p0, p1, q):
    d = p1 - p0; t = np.clip(np.dot(q - p0, d) / max(np.dot(d, d), 1e-12), 0, 1); c = p0 + d * t
    return c, np.linalg.norm(q - c)


def seg_seg(p0, p1, q0, q1):
    """The closest points of two segments."""
    d1 = p1 - p0; d2 = q1 - q0; r = p0 - q0
    a = np.dot(d1, d1); e = np.dot(d2, d2); f = np.dot(d2, r); c = np.dot(d1, r); b = np.dot(d1, d2)
    den = max(a * e - b * b, 1e-12)
    sv = np.clip((b * f - c * e) / den, 0, 1)
    t = np.clip((b * sv + f) / max(e, 1e-12), 0, 1)
    sv = np.clip((b * t - c) / max(a, 1e-12), 0, 1)
    return p0 + d1 * sv, q0 + d2 * t


def cap_seg(caps, W, I, b):
    cp = caps[b]; p0 = W[I[b], :3, 3]
    p1 = W[I[cp['child']], :3, 3] if cp['child'] else (W[I[b]] @ np.r_[cp['tip'], 1])[:3]
    return p0, p1


def clearance(caps, W, I, side, allow=0.4):
    """How far to move one side's wrist so its hand and forearm clear the body, legs and the other arm (None when
    clear). A part may touch: it may sink in by `allow` of the smaller radius."""
    other = 'r' if side == 'l' else 'l'
    worst, vec = 0.0, None
    for m in ('hand.' + side, 'lowerarm.' + side):
        if m not in caps: continue
        a0, a1 = cap_seg(caps, W, I, m)
        for o in OBST + ['lowerarm.' + other, 'hand.' + other]:
            if o not in caps: continue
            b0, b1 = cap_seg(caps, W, I, o)
            pa, pb = seg_seg(a0, a1, b0, b1)
            ra, rb = caps[m]['r'], caps[o]['r']
            need = (ra + rb - allow * min(ra, rb)) - np.linalg.norm(pa - pb)
            if need > worst:
                n = pa - pb
                if np.linalg.norm(n) < 1e-9: n = np.array([1.0 if side == 'l' else -1.0, 0, 0])
                worst, vec = need, n / np.linalg.norm(n) * (need + 1e-4)
    return vec


def apply_body(P, I, T, R, S, hips, body, sc):
    """Moves the hips and turns the body parts (the fighter's frame) in place; returns the world matrices."""
    par = P.parent
    W = P.world(T[None], R[None], S[None])[0]
    h = I['hips']; ph = par[h]
    Mp = W[ph, :3, :3] if ph >= 0 else np.eye(3)
    T[h] = T[h] + np.linalg.solve(Mp, np.asarray(hips, float) / sc)
    W = P.world(T[None], R[None], S[None])[0]
    H = euler(*body.get('hips', [0, 0, 0]))  # the hips' own turn: other parts are turned in the body's frame
    for n in body:  # (in the order given: the trunk from the hips up, then any other parts)
        if n not in I: continue
        ang = body[n]
        if not np.any(np.abs(ang) > 1e-6): continue
        b = I[n]; p = par[b]
        Wb = W[b, :3, :3] / np.linalg.norm(W[b, :3, :3], axis=0)
        Wp = W[p, :3, :3] / np.linalg.norm(W[p, :3, :3], axis=0) if p >= 0 else np.eye(3)
        new = (euler(*ang) if n in BODY else H @ euler(*ang) @ H.T) @ Wb
        R[b] = q_from_m(Wp.T @ new)
        W = P.world(T[None], R[None], S[None])[0]
    return W


def arc(a, b):
    a = a / np.linalg.norm(a); b = b / np.linalg.norm(b); c = np.cross(a, b); sn = np.linalg.norm(c); cs = np.dot(a, b)
    if sn < 1e-9: return np.eye(3) if cs > 0 else axis_angle(np.cross(a, [1, 0, 0]) if abs(a[0]) < 0.9 else np.cross(a, [0, 1, 0]), 180)
    return axis_angle(c / sn, np.degrees(np.arctan2(sn, cs)))


def rest_plane(P, I, W, bu, bl, hinge, dn):
    """The bend plane's normal if the upper bone, from its rest turn on its parent, only swung onto the reach `dn`."""
    iu = I[bu]; Wp = W[P.parent[iu], :3, :3]; Wp = Wp / np.linalg.norm(Wp, axis=0)
    Wr = Wp @ qmat(P.rest_r[iu]); a_up = P.rest_t[I[bl]] / np.linalg.norm(P.rest_t[I[bl]])
    n = arc(Wr @ a_up, dn) @ Wr @ hinge; n = n - dn * np.dot(n, dn)
    return n / max(np.linalg.norm(n), 1e-9)


def plane_twist(P, I, W, bu, bl, be, hinge):
    """How far a pose's bend plane is turned about its reach from the rest-swing plane (radians)."""
    s = W[I[bu], :3, 3]; dn = W[I[be], :3, 3] - s; dn = dn / np.linalg.norm(dn)
    Wu = W[I[bu], :3, :3]; Wu = Wu / np.linalg.norm(Wu, axis=0)
    e = W[I[bl], :3, 3]; n = np.cross(e - s, W[I[be], :3, 3] - e)
    nh = Wu @ hinge
    if np.linalg.norm(n) < 1e-3 * np.linalg.norm(e - s) ** 2 or np.dot(n, nh) == 0: n = nh  # straight: the bone's own hinge
    elif np.dot(n, nh) < 0: n = -n
    n = n - dn * np.dot(n, dn); n = n / max(np.linalg.norm(n), 1e-9)
    r = rest_plane(P, I, W, bu, bl, hinge, dn)
    return float(np.arctan2(np.dot(np.cross(r, n), dn), np.dot(r, n)))


def solve_limb(P, I, T, R, S, W, bu, bl, be, hinge, target, pole, pole_w, turn, lens, foot, twist=None, soft=True,
               low_rest=False):
    par = P.parent
    iu, il, ie = I[bu], I[bl], I[be]
    rot = lambda k: W[k, :3, :3] / np.linalg.norm(W[k, :3, :3], axis=0)
    end_world = rot(ie)  # the hand / foot's turn before the solve (a foot keeps it in the world; a hand on its forearm)
    low_world = rot(il)
    s = W[iu, :3, 3]; a, b = lens
    d = target - s; dist = np.linalg.norm(d)
    # a soft reach limit: past 92% of the limb's length the reach eases toward 99.5% instead of stopping dead, so the
    # elbow / knee straightens smoothly rather than snapping straight
    L = a + b; k0 = 0.92 * L; span = 0.995 * L - k0
    if soft and dist > k0: dist = k0 + span * np.tanh((dist - k0) / span)
    if not soft: dist = min(dist, L * 0.99999)
    dist = max(dist, abs(a - b) * 1.02 + 1e-6)
    dn = d / max(np.linalg.norm(d), 1e-9); tgt = s + dn * dist
    # the bend plane: by default the one the upper bone's hinge lies across after only swinging the bone from its base
    # pose to the new reach (no roll about its length, so the skin doesn't wring); a key's "pole" blends toward its own
    a_up = P.rest_t[il] / np.linalg.norm(P.rest_t[il])
    Wu0 = rot(iu); u0 = Wu0 @ a_up
    if twist is None:
        n_auto = arc(u0, dn) @ Wu0 @ hinge  # the hinge after swinging the upper bone onto the reach line
    else:  # the rest pose's hinge swung onto the reach line, then turned about it by the eased twist (degrees)
        n_auto = axis_angle(dn, twist) @ rest_plane(P, I, W, bu, bl, hinge, dn)
    n_auto = n_auto - dn * np.dot(n_auto, dn); n_auto = n_auto / max(np.linalg.norm(n_auto), 1e-9)
    nv = n_auto
    if pole_w > 1e-6 and np.linalg.norm(pole) > 1e-6:
        pp = np.asarray(pole, float); pp = pp - dn * np.dot(pp, dn)
        if np.linalg.norm(pp) > 1e-6:
            n_pole = np.cross(pp / np.linalg.norm(pp), dn)
            nv = (1 - pole_w) * n_auto + pole_w * n_pole
            if np.linalg.norm(nv) < 1e-6: nv = n_pole
            nv = nv - dn * np.dot(nv, dn); nv = nv / np.linalg.norm(nv)
    pl = np.cross(dn, nv)
    x = (a * a - b * b + dist * dist) / (2 * dist); hgt = np.sqrt(max(a * a - x * x, 0))
    e = s + dn * x + pl * hgt
    ua, fa = e - s, tgt - e
    n = np.cross(ua, fa); n = n / max(np.linalg.norm(n), 1e-9)
    # upper bone: its own bone axis onto ua, its hinge across the bend plane
    Fl = frame_from(a_up, hinge); Fw = frame_from(ua, n)
    Wu = Fw @ Fl.T
    pu = par[iu]; Wpu = rot(pu)
    R[iu] = q_from_m(Wpu.T @ Wu)
    # lower bone: the same hinge (in its frame, from its base turn on the upper bone, or with low_rest from its rest turn,
    # so a shin / forearm the base pose had wrung on its thigh / upper arm comes back untwisted), its axis onto fa
    Rl_loc = qmat(P.rest_r[il] if low_rest else R[il]); h_low = Rl_loc.T @ hinge
    a_lo = P.rest_t[ie] / np.linalg.norm(P.rest_t[ie])
    Wl = frame_from(fa, n) @ frame_from(a_lo, h_low).T
    R[il] = q_from_m(Wu.T @ Wl)
    if foot:
        R[ie] = q_from_m(Wl.T @ (euler(*turn) @ end_world))
    else:
        # the hand keeps its pose on the forearm as the forearm only swung there (any roll the solve gave the forearm
        # about its length is taken back off at the wrist), so the hand faces the way it did in the base pose
        Q = arc(low_world @ a_lo, Wl @ a_lo) @ low_world
        R[ie] = q_from_m(Wl.T @ (euler(*turn) @ (Q @ (low_world.T @ end_world))))
    return dn, nv


def write_clip(g, name, out_T, out_R, nodes, hips, base_clips=(), out_S=None):
    """Adds the authored clip to the GLB at 60 fps: rotation keys of each node in `nodes` and of every node the base clips
    turn, translation keys of the hips and of every node the base clips move, scale keys of every node they scale (so
    whatever else the base clips animate, such as props, packs or fingers, comes along)."""
    F = len(out_T)
    times = (np.arange(F) / FPS)[:, None]
    like_in = next(i for i, ac in enumerate(g.j['accessors']) if ac['type'] == 'SCALAR' and ac['componentType'] == 5126)
    like_q = next(i for i, ac in enumerate(g.j['accessors']) if ac['type'] == 'VEC4' and ac['componentType'] == 5126)
    like_v = next(i for i, ac in enumerate(g.j['accessors']) if ac['type'] == 'VEC3' and ac['componentType'] == 5126)
    ti = g.add_accessor(like_in, times)
    g.j['accessors'][ti]['min'] = [0.0]; g.j['accessors'][ti]['max'] = [float(times[-1, 0])]
    chans = {'rotation': set(int(n) for n in nodes), 'translation': {int(hips)}, 'scale': set()}
    for c in base_clips:
        for ch in g.anims[c]['channels']:
            if ch['target']['path'] in chans: chans[ch['target']['path']].add(int(ch['target']['node']))
    anim = {'name': name, 'channels': [], 'samplers': []}
    for path, src in (('rotation', out_R), ('translation', out_T), ('scale', out_S)):
        if src is None: continue
        for nd in sorted(chans[path]):
            v = src[:, nd].copy()
            if path == 'rotation':
                for k in range(1, F):
                    if np.dot(v[k], v[k - 1]) < 0: v[k] = -v[k]
            anim['samplers'].append({'input': ti, 'output': g.add_accessor(like_q if path == 'rotation' else like_v, v), 'interpolation': 'LINEAR'})
            anim['channels'].append({'sampler': len(anim['samplers']) - 1, 'target': {'node': nd, 'path': path}})
    old = [k for k, a in enumerate(g.j['animations']) if a['name'] == name]
    if old: g.j['animations'][old[0]] = anim
    else: g.j['animations'].append(anim)
    g.anims[name] = anim; g.json_dirty = True


def rehinge(g, spec, poser, move_joint=False):
    """Puts a clip's elbows and knees back on their hinges in place (clip_fix.py's "rehinge" step).

    On every key the shoulder / hip, elbow / knee and wrist / ankle stay exactly where they are, and so does the way the
    hand / foot faces: only the upper and lower bones' roll about their length changes, so the joint bends about its own
    hinge instead of sideways (the skin then folds the way the hinge was weighted for). A nearly straight limb, whose
    bend plane is not defined, keeps its roll, and so does one bent against its hinge (backward), which needs the joint
    moved rather than the bone rolled half a turn.
    {"clips": [...], "hinges": {...}}  (hinges as for "author")

    With move_joint=True (clip_fix.py's "rehinge_joint" list) it does move the joint: on every bent key the shoulder /
    hip and wrist / ankle stay put and the elbow / knee goes to the side its hinge bends to (the plane is the rest
    pose's hinge plane swung the least way onto the reach line, so the joint points where it does at rest), so a knee bent backward comes round to the front by
    mirroring across the hip-ankle line instead of the thigh rolling half a turn. A limb that already bends the right
    way is left very nearly as it was. The change eases in over the clip's first 4 frames and out over its last 4, so
    the clip still meets the ones before and after it."""
    P = poser; I = g.index; hinges = {k: np.array(v, float) for k, v in spec['hinges'].items()}
    # a clip may be given as {"clip": ..., "limbs": ["foot.l", "foot.r"], "ease": 0} to treat only those limbs, or to
    # change how many frames the joint fix eases in and out over at the clip's ends (default 4; 0 for a set of clips
    # that all start on the same bad pose, such as a shield hold, so they are fixed alike)
    only = {c['clip']: c['limbs'] for c in spec['clips'] if isinstance(c, dict) and 'limbs' in c}
    ease_n = {c['clip']: float(c['ease']) for c in spec['clips'] if isinstance(c, dict) and 'ease' in c}
    for clip in [c['clip'] if isinstance(c, dict) else c for c in spec['clips']]:
        rots = g.rotations(clip)
        limbs = [(lim, b) for lim, b in LIMBS.items() if all(I.get(x) in rots for x in b[:3])]
        if not limbs: continue
        times = np.unique(np.concatenate([rots[I[x]][1] for _, b in limbs for x in b[:3]]))
        T, R, S = P.local(clip, times); new = R.copy(); worst = 0.0
        # a limb bent against its hinge (backward) on any bent key is left alone in the whole clip (rolling it half a
        # turn would wring the skin; it needs the joint moved): one weight per limb, so its roll never varies key to key
        back_w = {}
        Wall = P.world(T, R, S)
        for lim, (bu, bl, be, hn) in limbs:
            cs = []
            for W in Wall:
                ua, fa = W[I[bl], :3, 3] - W[I[bu], :3, 3], W[I[be], :3, 3] - W[I[bl], :3, 3]
                bend = np.degrees(np.arccos(np.clip(np.dot(ua, fa) / (np.linalg.norm(ua) * np.linalg.norm(fa)), -1, 1)))
                if bend < 22: continue
                Wu = W[I[bu], :3, :3] / np.linalg.norm(W[I[bu], :3, :3], axis=0)
                nb = np.cross(ua, fa); cs.append(float(np.dot(nb / np.linalg.norm(nb), Wu @ hinges[hn])))
            v = float(np.clip((min(cs) + 0.1) / 0.5, 0, 1)) if cs else 1.0
            back_w[lim] = 1.0 if move_joint else v * v * (3 - 2 * v)
        for f in range(len(times)):
            Tf, Rf, Sf = T[f].copy(), R[f].copy(), S[f].copy()
            W = P.world(Tf[None], Rf[None], Sf[None])[0]
            for lim, (bu, bl, be, hn) in limbs:
                sh, el, wr = W[I[bu], :3, 3], W[I[bl], :3, 3], W[I[be], :3, 3]
                ua, fa = el - sh, wr - el
                bend = np.degrees(np.arccos(np.clip(np.dot(ua, fa) / (np.linalg.norm(ua) * np.linalg.norm(fa)), -1, 1)))
                w = float(np.clip((bend - 8) / 14, 0, 1)); w = w * w * (3 - 2 * w)
                w *= back_w[lim]
                if move_joint: w = 1.0 if lim in only.get(clip, LIMBS) else 0.0  # (every key: a straight one too gets the rest roll)
                if w <= 1e-6: continue
                before = Rf[[I[bu], I[bl], I[be]]].copy()
                solve_limb(P, I, Tf, Rf, Sf, W, bu, bl, be, hinges[hn], wr, el - sh, 0.0 if move_joint else w, np.zeros(3),
                           (np.linalg.norm(ua), np.linalg.norm(fa)), foot=True, twist=0.0 if move_joint else None, soft=False,
                           low_rest=move_joint)
                if move_joint:  # eased in over the clip's first and out over its last 4 frames, so its ends still meet
                    n_e = ease_n.get(clip, 4.0)
                    e = 1.0 if n_e <= 0 else float(np.clip(min(times[f] - times[0], times[-1] - times[f]) * FPS / n_e, 0, 1))
                    e = e * e * (3 - 2 * e)
                    for k, x in enumerate((bu, bl, be)):
                        qa, qb = before[k], Rf[I[x]]
                        if np.dot(qa, qb) < 0: qb = -qb
                        Rf[I[x]] = slerp_q(qa, qb, e)
                W = P.world(Tf[None], Rf[None], Sf[None])[0]
                worst = max(worst, max(np.degrees(2 * np.arccos(min(1, abs(np.dot(a, b))))) for a, b in zip(before, Rf[[I[bu], I[bl], I[be]]])))
            new[f] = Rf
        for lim, (bu, bl, be, hn) in limbs:
            for x in (bu, bl, be):
                sm, tt, q = rots[I[x]]
                idx = np.searchsorted(times, tt)
                out = new[idx, I[x]].copy()
                for k in range(1, len(out)):
                    if np.dot(out[k], out[k - 1]) < 0: out[k] = -out[k]
                if np.dot(out[0], q[0]) < 0: out = -out
                if sm['output'] in g.shared:
                    sm['output'] = g.add_accessor(sm['output'], g.read(sm['output'])); g.json_dirty = True
                    uses = {}
                    for an in g.j['animations']:
                        for xx in an['samplers']: uses[xx['output']] = uses.get(xx['output'], 0) + 1
                    g.shared = {k for k, v in uses.items() if v > 1}
                g.write(sm['output'], out)
        print('rehinge%s %-34s %d keys, %s; bones turned up to %.0f deg' % ('_joint' if move_joint else '', clip, len(times), ','.join(l for l, _ in limbs), worst))
