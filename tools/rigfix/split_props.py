# Split held props (Koko's pistols) off a fighter GLB's body so each moves as one rigid piece on its own bone.
#
#     python split_props.py <in.glb> <out.glb> [bone ...]        (bones default: gun.l gun.r)
#
# The pistols were generated as part of Koko's one body mesh, joined to his hands. When the backpack claws take them, the
# triangles joining pistol to hand stretched into long strands, and pistol vertices still partly on the arm pulled out
# of shape. Here:
#   * a triangle is the prop's when two or more of its corners have their strongest weight on one of the bones;
#   * every vertex shared by a prop triangle and a body triangle is copied, the prop's triangles taking the copy, so the
#     mesh is cut along that line (the copy keeps position, normal and UV: nothing shows until they move apart);
#   * every vertex of a prop triangle is put 100% on its bone; body vertices lose any weight on those bones.
# Run it LAST, after seams.py (which joins the weights of vertices on the same spot and would close the cut again).
# Clips, materials and textures are left as they are. Re-running it on its own output changes nothing.
import json
import struct
import sys

import numpy as np

COMP = {5120: np.int8, 5121: np.uint8, 5122: np.int16, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
WIDTH = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4, "MAT2": 4, "MAT3": 9, "MAT4": 16}


def main(src, dst, bones):
    data = open(src, "rb").read()
    jlen = struct.unpack("<I", data[12:16])[0]
    gltf = json.loads(data[20:20 + jlen])
    blen = struct.unpack("<I", data[20 + jlen:24 + jlen])[0]
    binbuf = data[28 + jlen:28 + jlen + blen]
    views = [binbuf[bv.get("byteOffset", 0):bv.get("byteOffset", 0) + bv["byteLength"]] for bv in gltf["bufferViews"]]

    def read(i):
        a = gltf["accessors"][i]
        bv = gltf["bufferViews"][a["bufferView"]]
        dt, k = np.dtype(COMP[a["componentType"]]), WIDTH[a["type"]]
        if bv.get("byteStride", dt.itemsize * k) != dt.itemsize * k:
            sys.exit("interleaved accessors are not handled")
        return np.frombuffer(views[a["bufferView"]], dtype=dt, count=a["count"] * k, offset=a.get("byteOffset", 0)).reshape(-1, k).copy()

    def write(i, arr, target=None):
        """Point accessor i at a new view holding arr."""
        a = gltf["accessors"][i]
        a["componentType"] = {np.dtype(v): k for k, v in COMP.items()}[arr.dtype]
        a["count"] = int(arr.shape[0]); a.pop("byteOffset", None)
        bv = {"buffer": 0, "byteLength": arr.nbytes}
        if target: bv["target"] = target
        gltf["bufferViews"].append(bv); views.append(arr.tobytes())
        a["bufferView"] = len(gltf["bufferViews"]) - 1

    names = None
    for skin in gltf.get("skins", []):
        names = [gltf["nodes"][j].get("name") for j in skin["joints"]]
    if names is None:
        sys.exit("no skin")
    count = {}
    for mesh in gltf["meshes"]:
        for prim in mesh["primitives"]:
            for ai in list(prim["attributes"].values()) + [prim.get("indices")]:
                if ai is not None: count[ai] = count.get(ai, 0) + 1
    if any(n > 1 for n in count.values()):
        sys.exit("accessors shared between primitives are not handled")
    want = [names.index(b) for b in bones if b in names]
    if not want:
        sys.exit("none of %s in the skin" % bones)
    total_split = total_tris = 0
    for mesh in gltf["meshes"]:
        for prim in mesh["primitives"]:
            at = prim["attributes"]
            if "JOINTS_0" not in at or "WEIGHTS_0" not in at or "indices" not in prim:
                continue
            if prim.get("targets"):
                sys.exit("morph targets are not handled")
            J, W = read(at["JOINTS_0"]), read(at["WEIGHTS_0"])
            if W.dtype != np.float32:
                sys.exit("normalized integer weights are not handled")
            idx = read(prim["indices"]).reshape(-1, 3).astype(np.int64)
            dom = J[np.arange(len(J)), W.argmax(1)].astype(np.int64)
            onprop = np.isin(dom, want)
            ptri = onprop[idx].sum(1) >= 2
            if not ptri.any():
                continue
            # each prop triangle's bone: the one most of its prop corners have
            tri_bone = np.zeros(len(idx), np.int64)
            for t in np.nonzero(ptri)[0]:
                c = [dom[v] for v in idx[t] if onprop[v]]
                tri_bone[t] = max(set(c), key=c.count)
            used_p = np.zeros(len(J), bool); used_p[idx[ptri].ravel()] = True
            used_b = np.zeros(len(J), bool); used_b[idx[~ptri].ravel()] = True
            shared = np.nonzero(used_p & used_b)[0]
            remap = np.arange(len(J))
            remap[shared] = len(J) + np.arange(len(shared))
            n_new = len(J) + len(shared)
            # copy every vertex attribute for the shared vertices
            arrays = {}
            for name, ai in at.items():
                arr = read(ai)
                arrays[name] = np.concatenate([arr, arr[shared]]) if len(shared) else arr
            idx[ptri] = remap[idx[ptri]]
            # the prop's vertices: all on their bone
            J2, W2 = arrays["JOINTS_0"], arrays["WEIGHTS_0"]
            vb = {}
            for t in np.nonzero(ptri)[0]:
                for v in idx[t]: vb.setdefault(int(v), tri_bone[t])
            for v, b in vb.items():
                J2[v] = (b, 0, 0, 0); W2[v] = (1, 0, 0, 0)
            # the body's vertices: no weight on the prop bones
            body_v = np.unique(idx[~ptri].ravel())
            Wb = W2[body_v].copy()
            Wb[np.isin(J2[body_v], want)] = 0
            s = Wb.sum(1)
            keep = s > 1e-6
            Wb[keep] /= s[keep][:, None]
            W2[body_v[keep]] = Wb[keep]
            # a body vertex that was all on a prop bone: the weights of another corner of a body triangle it is in
            lost = set(int(v) for v in body_v[~keep])
            if lost:
                for tri in idx[~ptri]:
                    for v in tri:
                        if int(v) in lost:
                            donor = next((int(o) for o in tri if int(o) not in lost), None)
                            if donor is not None:
                                J2[v] = J2[donor]; W2[v] = W2[donor]; lost.discard(int(v))
                print("  %d body vertices were all on a prop bone: given a neighbour's weights (%d left)" % (len(body_v[~keep]), len(lost)))
            for name, ai in at.items():
                write(ai, arrays[name], 34962)
            itype = np.uint32 if n_new > 65535 else np.uint16
            write(prim["indices"], idx.astype(itype).reshape(-1, 1), 34963)
            total_split += len(shared); total_tris += int(ptri.sum())
            print("primitive: %d prop triangles, %d vertices cut free" % (ptri.sum(), len(shared)))
    # pack the buffer again with only the views still referenced
    refs = set(a["bufferView"] for a in gltf["accessors"] if "bufferView" in a)
    refs |= set(im["bufferView"] for im in gltf.get("images", []) if "bufferView" in im)
    old = gltf["bufferViews"]; newviews = []; out = bytearray(); where = {}
    for i, bv in enumerate(old):
        if i not in refs: continue
        while len(out) % 4: out.append(0)
        nb = dict(bv); nb["byteOffset"] = len(out); nb["byteLength"] = len(views[i])
        out += views[i]; where[i] = len(newviews); newviews.append(nb)
    while len(out) % 4: out.append(0)
    gltf["bufferViews"] = newviews
    for a in gltf["accessors"]:
        if "bufferView" in a: a["bufferView"] = where[a["bufferView"]]
    for im in gltf.get("images", []):
        if "bufferView" in im: im["bufferView"] = where[im["bufferView"]]
    gltf["buffers"] = [{"byteLength": len(out)}]
    js = json.dumps(gltf, separators=(",", ":")).encode()
    js += b" " * (-len(js) % 4)
    glb = struct.pack("<III", 0x46546C67, 2, 12 + 8 + len(js) + 8 + len(out))
    glb += struct.pack("<II", len(js), 0x4E4F534A) + js + struct.pack("<II", len(out), 0x004E4942) + bytes(out)
    open(dst, "wb").write(glb)
    print("SPLIT %d prop triangles, %d vertices cut free (bones %s)" % (total_tris, total_split, " ".join(bones)))


if __name__ == "__main__":
    if len(sys.argv) < 3:
        sys.exit(__doc__ if __doc__ else "usage: split_props.py <in.glb> <out.glb> [bone ...]")
    main(sys.argv[1], sys.argv[2], sys.argv[3:] or ["gun.l", "gun.r"])
