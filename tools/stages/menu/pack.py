"""Packs a built model's pictures the way the graphics card holds them, so the game has nothing to work out as it loads.

    python tools/stages/menu/pack.py <in.glb> <out.glb>        (plain Python with numpy and Pillow, no Blender)

The kits write their painted maps as JPEG. Unpacking one and squeezing it into the card's own format (BC1, a sixth of the
size) took the game about 1.7 seconds for one room, with the menus frozen. Here that's done once, ahead: every picture with
no see-through parts becomes `image/x-bc1z`:

    "BC1Z", width, height, mip count (three little-endian 32-bit numbers), then the BC1 blocks of every mip level, largest
    first and bottom row first (as Unity holds them), deflated (raw, no zlib header).

GlbLoader.cs reads them (GlbLoader.Prepare: on a thread of its own). Normal and roughness maps of 1024 and up are halved:
at the menus' distances nobody can tell, and it halves the file.
"""
import io
import json
import struct
import sys
import zlib

import numpy as np
from PIL import Image

W = np.array([1, 2 / 3, 1 / 3, 0], np.float32)  # how much of the first end colour, in ramp order
CODE = np.array([0, 2, 3, 1], np.uint32)         # each ramp step's number in the file


def to565(c):
    q = np.rint(np.clip(c, 0, 255) * (np.array([31, 63, 31], np.float32) / 255)).astype(np.uint32)
    return q[:, 0] << 11 | q[:, 1] << 5 | q[:, 2]


def from565(v):
    r, g, b = v >> 11 & 31, v >> 5 & 63, v & 31
    return np.stack([r << 3 | r >> 2, g << 2 | g >> 4, b << 3 | b >> 2], 1).astype(np.float32)


def fit(px, a, b):
    """Each block's nearest step on its ramp between end colours a and b (565), and how far off that is."""
    ca, cb = from565(a), from565(b)
    ramp = ca[:, None] * W[None, :, None] + cb[:, None] * (1 - W)[None, :, None]
    d = ((px[:, :, None] - ramp[:, None]) ** 2).sum(3)
    k = d.argmin(2)
    return k, np.take_along_axis(d, k[:, :, None], 2)[:, :, 0].sum(1)


def bc1_blocks(px):
    """BC1 for blocks of 16 colours (n, 16, 3): the ends along each block's main direction, then settled by least squares."""
    mean = px.mean(1, keepdims=True)
    e = px - mean
    cov = np.einsum('nij,nik->njk', e, e)
    ax = cov.sum(2) + 1e-3
    for _ in range(6):
        ax = np.einsum('njk,nk->nj', cov, ax) + 1e-6
        ax /= np.abs(ax).max(1, keepdims=True)
    ax /= np.linalg.norm(ax, axis=1, keepdims=True)
    t = np.einsum('nij,nj->ni', e, ax)
    lo, hi = t.min(1), t.max(1)
    pad = (hi - lo) / 32
    a = to565(mean[:, 0] + ax * (hi - pad)[:, None])
    b = to565(mean[:, 0] + ax * (lo + pad)[:, None])
    k, err = fit(px, a, b)
    for _ in range(2):
        w = W[k]
        v = 1 - w
        aa, bb, ab = (w * w).sum(1), (v * v).sum(1), (w * v).sum(1)
        det = aa * bb - ab * ab
        ok = det > 1e-3
        inv = np.where(ok, 1 / np.where(ok, det, 1), 0)[:, None]
        pa, pb = np.einsum('ni,nij->nj', w, px), np.einsum('ni,nij->nj', v, px)
        a2 = np.where(ok, to565((pa * bb[:, None] - pb * ab[:, None]) * inv), a)
        b2 = np.where(ok, to565((pb * aa[:, None] - pa * ab[:, None]) * inv), b)
        k2, err2 = fit(px, a2, b2)
        better = err2 < err
        a, b, err = np.where(better, a2, a), np.where(better, b2, b), np.where(better, err2, err)
        k = np.where(better[:, None], k2, k)
    swap = a < b  # (the first end the larger number: the four-colour kind of block)
    a, b = np.where(swap, b, a), np.where(swap, a, b)
    k = np.where(swap[:, None], 3 - k, k)
    k = np.where((a == b)[:, None], 0, k)
    bits = (CODE[k] << (2 * np.arange(16, dtype=np.uint32))).sum(1, dtype=np.uint32)
    out = np.empty((len(px), 2), '<u4')
    out[:, 0] = a | b << 16
    out[:, 1] = bits
    return out.tobytes()


def bc1(im):
    """One level: its rows bottom first, in blocks of 4 x 4 (a level smaller than a block repeats its edge)."""
    p = np.asarray(im, np.float32)[::-1]
    h, w = p.shape[:2]
    p = np.pad(p, ((0, -h % 4), (0, -w % 4), (0, 0)), 'edge')
    h, w = p.shape[:2]
    b = p.reshape(h // 4, 4, w // 4, 4, 3).transpose(0, 2, 1, 3, 4).reshape(-1, 16, 3)
    return b''.join(bc1_blocks(b[i:i + 65536]) for i in range(0, len(b), 65536))


def pack(im):
    w, h = im.size
    levels = []
    while True:
        levels.append(bc1(im.resize((max(1, w >> len(levels)), max(1, h >> len(levels))), Image.BOX) if levels else im))
        if max(w, h) >> len(levels) == 0:
            break
    z = zlib.compressobj(9, zlib.DEFLATED, -15)
    return b'BC1Z' + struct.pack('<3I', w, h, len(levels)) + z.compress(b''.join(levels)) + z.flush()


def main(src, dst):
    data = open(src, 'rb').read()
    n = struct.unpack('<I', data[12:16])[0]
    g = json.loads(data[20:20 + n])
    blob = data[28 + n:]
    views = g['bufferViews']
    parts = [blob[v.get('byteOffset', 0):v.get('byteOffset', 0) + v['byteLength']] for v in views]
    tex = [t.get('source') for t in g.get('textures', [])]
    colour = {tex[m['pbrMetallicRoughness']['baseColorTexture']['index']] for m in g.get('materials', [])
              if 'baseColorTexture' in m.get('pbrMetallicRoughness', {})}
    for i, im in enumerate(g.get('images', [])):
        v = im['bufferView']
        p = Image.open(io.BytesIO(parts[v]))
        if 'A' in p.getbands() and np.asarray(p.getchannel('A')).min() < 255:
            continue
        p = p.convert('RGB')
        if i not in colour and min(p.size) >= 1024:
            p = p.resize((p.width // 2, p.height // 2), Image.BOX)
        if p.width % 4 or p.height % 4:
            p = p.resize((max(4, round(p.width / 4) * 4), max(4, round(p.height / 4) * 4)), Image.LANCZOS)
        parts[v] = pack(p)
        im['mimeType'] = 'image/x-bc1z'
    out = bytearray()
    for v, b in zip(views, parts):
        out += b'\0' * (-len(out) % 4)
        v['byteOffset'], v['byteLength'] = len(out), len(b)
        out += b
    out += b'\0' * (-len(out) % 4)
    g['buffers'][0]['byteLength'] = len(out)
    js = json.dumps(g, separators=(',', ':')).encode()
    js += b' ' * (-len(js) % 4)
    with open(dst, 'wb') as f:
        f.write(struct.pack('<3I', 0x46546C67, 2, 28 + len(js) + len(out)) + struct.pack('<2I', len(js), 0x4E4F534A) + js
                + struct.pack('<2I', len(out), 0x004E4942) + out)
    print(f'{dst}: {len(data) // 1024} KB as JPEG, {(28 + len(js) + len(out)) // 1024} KB packed')


if __name__ == '__main__':
    main(*sys.argv[1:3])
