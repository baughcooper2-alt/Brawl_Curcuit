# Close a fighter GLB's texture seams for animation: every vertex on the same spot gets the same bone weights.
#
#     python seams.py <in.glb> <out.glb>
#
# glTF cuts a mesh along its texture seams (each side of a seam has its own vertices). animate.py gives every loose piece
# (a fur clump, and so every texture island of the skin) one rigid set of weights, so the two sides of a seam often follow
# different bones: when the fighter moved, the textured surface pulled apart along its seams like a jigsaw. Here the
# vertices on each spot share their combined weights (strongest 4, normalised), so a seam stays closed whatever the pose.
# Run it last, on animate.py's output: positions, UVs, normals and clips are left as they are.
import json
import struct
import sys

import numpy as np

COMP = {5121: np.uint8, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
WIDTH = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}


def main(src, dst):
    data = bytearray(open(src, "rb").read())
    jlen = struct.unpack("<I", data[12:16])[0]
    gltf = json.loads(bytes(data[20:20 + jlen]))
    bin0 = 20 + jlen + 8

    def view(i):
        a = gltf["accessors"][i]
        bv = gltf["bufferViews"][a["bufferView"]]
        dt, k = COMP[a["componentType"]], WIDTH[a["type"]]
        if bv.get("byteStride", np.dtype(dt).itemsize * k) != np.dtype(dt).itemsize * k:
            sys.exit("interleaved accessors are not handled")
        off = bin0 + bv.get("byteOffset", 0) + a.get("byteOffset", 0)
        return np.frombuffer(data, dtype=dt, count=a["count"] * k, offset=off).reshape(-1, k), a, off

    total = 0
    for mesh in gltf["meshes"]:
        for prim in mesh["primitives"]:
            at = prim["attributes"]
            if "JOINTS_0" not in at or "WEIGHTS_0" not in at:
                continue
            P, _, _ = view(at["POSITION"])
            J, ja, joff = view(at["JOINTS_0"])
            W, wa, woff = view(at["WEIGHTS_0"])
            w = W.astype(np.float64)
            if wa.get("normalized") and W.dtype != np.float32:
                w /= np.iinfo(W.dtype).max
            ext = float((P.max(0) - P.min(0)).max()) or 1.0
            key = np.round(P / (ext * 1e-5)).astype(np.int64)
            _, inv = np.unique(key, axis=0, return_inverse=True)
            inv = inv.ravel()
            order = np.argsort(inv, kind="stable")
            si = inv[order]
            starts = np.r_[0, np.flatnonzero(np.diff(si)) + 1]
            ends = np.r_[starts[1:], len(si)]
            J2, W2 = J.astype(np.int64).copy(), w.copy()
            for s, e in zip(starts, ends):
                if e - s < 2:
                    continue
                idx = order[s:e]
                acc = {}
                for v in idx:
                    for k in range(4):
                        if w[v, k] > 0:
                            acc[int(J[v, k])] = acc.get(int(J[v, k]), 0.0) + w[v, k]
                top = sorted(acc.items(), key=lambda t: -t[1])[:4]
                tot = sum(x for _, x in top) or 1.0
                jj = [b for b, _ in top] + [0] * (4 - len(top))
                ww = [x / tot for _, x in top] + [0.0] * (4 - len(top))
                J2[idx] = jj
                W2[idx] = ww
                total += len(idx)
            # write back in the accessors' own formats
            jbytes = J2.astype(J.dtype).tobytes()
            data[joff:joff + len(jbytes)] = jbytes
            if W.dtype == np.float32:
                wbytes = W2.astype(np.float32).tobytes()
            else:
                wbytes = np.round(W2 * np.iinfo(W.dtype).max).astype(W.dtype).tobytes()
            data[woff:woff + len(wbytes)] = wbytes
    open(dst, "wb").write(bytes(data))
    print("seams: %d vertices share their spot's weights" % total)


if __name__ == "__main__":
    if len(sys.argv) < 3:
        sys.exit(__doc__)
    main(sys.argv[1], sys.argv[2])
