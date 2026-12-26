# Raise the stage over an all-round floor (2026-12-23): the stadium (field, stands, crowd, tunnels, booth, big screen,
# floodlights) drops by DROP round the deck and platforms, which stay where the game plays them; the field runs on under
# the stage and out past the camera instead of ending in a pit behind the deck; and the bottom blast line comes up to it.
#   python -I raise_stage.py <arena_v2.glb in> <arena_v2.glb out> <arena_v2.json in> <arena_v2.json out>
# Refuses a set that has been raised already.
import io, json, struct, sys
import numpy as np
from PIL import Image, ImageDraw

DROP = 55.0
OLD_FLOOR = -70.0
FLOOR = OLD_FLOOR - DROP                 # -125
BLAST_BOTTOM = FLOOR + 5                 # a falling fighter is KO'd as their feet reach the floor
X, Z0, Z1, C = 1800.0, -900.0, 1600.0, 420.0   # the field's half width, near and far edges; the close-up middle's half size
KEEP = ("MainDeck", "Platform")          # the pieces the game plays on

def floor_art(x0, x1, z0, z1, w, h, ss=2):
    """The floor from above, z1 at the top: panels, the centre rings and the gold boundary, in the arena's colours."""
    W, H = w * ss, h * ss
    im = Image.new("RGB", (W, H), (13, 20, 46)); d = ImageDraw.Draw(im)
    k = W / (x1 - x0)
    P = lambda x, z: ((x - x0) * k, (z1 - z) * k)
    def line(a, b, c, t): d.line([P(*a), P(*b)], fill=c, width=max(1, round(t * k)))
    def ring(r, c, t):
        (ax, ay), (bx, by) = P(-r, r), P(r, -r); d.ellipse([ax, ay, bx, by], outline=c, width=max(1, round(t * k)))
    def disc(r, c):
        (ax, ay), (bx, by) = P(-r, r), P(r, -r); d.ellipse([ax, ay, bx, by], fill=c)
    rng = np.random.default_rng(5); n = 60           # panels: 60 units, each a slightly different navy
    tones = rng.integers(-3, 5, (200, 200))
    for i in range(int(x0 // n) - 1, int(x1 // n) + 2):
        for j in range(int(z0 // n) - 1, int(z1 // n) + 2):
            t = int(tones[i % 200, j % 200]); a, b = P(i * n, (j + 1) * n), P((i + 1) * n, j * n)
            d.rectangle([a[0], a[1], b[0], b[1]], fill=(14 + t, 22 + t, 50 + 2 * t))
    for i in range(int(x0 // n), int(x1 // n) + 2): line((i * n, z0), (i * n, z1), (24, 40, 78), 1.6)
    for j in range(int(z0 // n), int(z1 // n) + 2): line((x0, j * n), (x1, j * n), (24, 40, 78), 1.6)
    disc(330, (17, 28, 62)); disc(170, (20, 36, 78)); disc(150, (15, 25, 56))
    for q in range(48):                                # ticks round the middle ring
        a = q * np.pi / 24; r0, r1 = (300, 326) if q % 4 else (286, 326)
        line((r0 * np.cos(a), r0 * np.sin(a)), (r1 * np.cos(a), r1 * np.sin(a)), (45, 150, 205), 2.4)
    ring(332, (30, 190, 245), 5); ring(172, (232, 176, 40), 4); ring(154, (30, 190, 245), 2.4)
    for s in (-1, 1): line((s * 332, 0), (s * 1800, 0), (30, 150, 205), 5)
    ring(980, (225, 168, 40), 11)
    return im.resize((w, h), Image.LANCZOS)

def main(gi, go, ji, jo):
    b = open(gi, "rb").read(); n = struct.unpack("<I", b[12:16])[0]
    g = json.loads(b[20:20 + n]); B = bytearray(b[28 + n:])
    names = [x.get("name", "") for x in g["nodes"]]
    if "FieldPit" not in names: sys.exit("already raised")
    def view(data, target=None):
        while len(B) % 4: B.append(0)
        v = {"buffer": 0, "byteOffset": len(B), "byteLength": len(data)}
        if target: v["target"] = target
        B.extend(data); g["bufferViews"].append(v); return len(g["bufferViews"]) - 1
    def acc(a, comp, typ, target, mm=False):
        d = {"bufferView": view(a.tobytes(), target), "componentType": comp, "count": len(a), "type": typ}
        if mm: d["min"] = a.min(0).tolist(); d["max"] = a.max(0).tolist()
        g["accessors"].append(d); return len(g["accessors"]) - 1
    roots = g["scenes"][0]["nodes"]
    for i in roots:
        nd = g["nodes"][i]
        if nd["name"].startswith(KEEP + ("Field",)): continue
        t = nd.get("translation", [0, 0, 0]); nd["translation"] = [t[0], t[1] - DROP, t[2]]
    # the floor: the middle square with its own sharp picture, the rest round it (glTF x is mirrored in the game: the art is symmetrical)
    field = names.index("Field"); g["nodes"][field].pop("translation", None)
    fm = g["meshes"][g["nodes"][field]["mesh"]]; mat = fm["primitives"][0]["material"]
    def quads(qs, x0, x1, z0, z1):
        v, uv, ix = [], [], []
        for a, c, e, f in qs:
            o = len(v); v += [(a, FLOOR, e), (c, FLOOR, e), (c, FLOOR, f), (a, FLOOR, f)]
            uv += [((x - x0) / (x1 - x0), (z1 - z) / (z1 - z0)) for x, _, z in v[o:]]
            ix += [o, o + 3, o + 2, o, o + 2, o + 1]
        nrm = [(0, 1, 0)] * len(v); tan = [(1, 0, 0, 1)] * len(v)
        f4 = lambda q: np.array(q, "<f4")
        return {"attributes": {"POSITION": acc(f4(v), 5126, "VEC3", 34962, True), "NORMAL": acc(f4(nrm), 5126, "VEC3", 34962),
                               "TANGENT": acc(f4(tan), 5126, "VEC4", 34962), "TEXCOORD_0": acc(f4(uv), 5126, "VEC2", 34962)},
                "indices": acc(np.array(ix, "<u2"), 5123, "SCALAR", 34963)}
    def png(im):
        s = io.BytesIO(); im.save(s, "PNG", optimize=True); return s.getvalue()
    outer = quads([(-X, X, C, Z1), (-X, X, Z0, -C), (-X, -C, -C, C), (C, X, -C, C)], -X, X, Z0, Z1)
    outer["material"] = mat; fm["primitives"] = [outer]
    tex = g["materials"][mat]["pbrMetallicRoughness"]["baseColorTexture"]["index"]
    im = g["images"][g["textures"][tex]["source"]]; im["bufferView"] = view(png(floor_art(-X, X, Z0, Z1, 2048, 1422)))
    g["images"].append({"bufferView": view(png(floor_art(-C, C, -C, C, 2048, 2048))), "mimeType": "image/png", "name": "arena_v2_floor_middle"})
    g["textures"].append(dict(g["textures"][tex], source=len(g["images"]) - 1))
    m2 = json.loads(json.dumps(g["materials"][mat])); m2["name"] = "bc_field_middle"
    m2["pbrMetallicRoughness"]["baseColorTexture"]["index"] = len(g["textures"]) - 1; g["materials"].append(m2)
    mid = quads([(-C, C, -C, C)], -C, C, -C, C); mid["material"] = len(g["materials"]) - 1
    # the pit's node becomes the middle of the floor
    pit = names.index("FieldPit"); g["nodes"][pit]["name"] = "FieldMiddle"; g["nodes"][pit].pop("translation", None)
    pm = g["meshes"][g["nodes"][pit]["mesh"]]; pm["name"] = "field_middle"; pm["primitives"] = [mid]
    while len(B) % 4: B.append(0)
    g["buffers"][0]["byteLength"] = len(B)
    js = json.dumps(g, separators=(",", ":")).encode(); js += b" " * (-len(js) % 4)
    open(go, "wb").write(struct.pack("<4sIIII", b"glTF", 2, 28 + len(js) + len(B), len(js), 0x4E4F534A) + js + struct.pack("<II", len(B), 0x004E4942) + bytes(B))

    s = json.load(open(ji, encoding="utf-8"))
    s["blast"]["bottom"] = BLAST_BOTTOM; s["camera"]["bottom"] = FLOOR - 5
    s["description"] = "The league floor: the stage raised high over the field of an open stadium, the stands in a bowl far back, the big screen over them."
    c = s["scenery"]
    c["_about"] = c["_about"].replace("the field at y -70 behind the deck", "the field at y -125 all round and under the stage (raise_stage.py)")
    for a in c["actors"]: a["at"][1] = round(a["at"][1] - DROP, 1)
    for a in c["spots"]:
        if a["from"][1] < 500: a["from"][1] = round(a["from"][1] - DROP, 1)     # (the two lamps over the camera stay)
        if a["aim"][1] == OLD_FLOOR: a["aim"][1] = FLOOR
    c["mistY"] = [y - DROP for y in c["mistY"]]
    f = s["look"]["fog"]
    for k in ("heightTop", "heightBottom", "glowY"): f[k] -= DROP
    open(jo, "w", encoding="utf-8", newline="").write(json.dumps(s, indent=2, ensure_ascii=False).replace("\n", "\r\n"))
    print("floor", FLOOR, "blast bottom", BLAST_BOTTOM, "size", len(js) + len(B))

if __name__ == "__main__": main(*sys.argv[1:5])
