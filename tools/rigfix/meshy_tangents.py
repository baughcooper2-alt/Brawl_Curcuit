# MikkTSpace tangents for a GLB's first mesh, computed by Blender, written into the GLB as a TANGENT attribute.
#
#     blender -b --python meshy_tangents.py -- <in.glb> <out.glb>
#
# The game's loader uses a GLB's own tangents for the normal map; tangents it guesses itself light every texture seam
# as a thin line (tools/anim/README.md). Meshy exports none. Blender builds a mesh straight from the GLB's own vertex and
# index arrays (so the vertex order is kept), computes MikkTSpace tangents on it with the GLB's normals and UVs (V
# flipped to Blender's convention), and each vertex gets the mean of its corners' tangents. Nothing else in the GLB
# changes.
import bpy, sys, json, struct
import numpy as np

argv = sys.argv[sys.argv.index('--') + 1:]
src, dst = argv[0], argv[1]
data = open(src, 'rb').read()
jl = struct.unpack('<I', data[12:16])[0]
g = json.loads(data[20:20 + jl]); b0 = 20 + jl + 8
binlen = struct.unpack('<I', data[20 + jl:24 + jl])[0]
binc = bytearray(data[b0:b0 + binlen])
COMP = {5121: np.uint8, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
W = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}

def acc(i):
    a = g['accessors'][i]; v = g['bufferViews'][a['bufferView']]
    return np.frombuffer(binc, COMP[a['componentType']], a['count'] * W[a['type']],
                         v.get('byteOffset', 0) + a.get('byteOffset', 0)).reshape(a['count'], -1).copy()

prim = g['meshes'][0]['primitives'][0]
P = acc(prim['attributes']['POSITION']); N = acc(prim['attributes']['NORMAL']); UV = acc(prim['attributes']['TEXCOORD_0'])
I = acc(prim['indices']).reshape(-1, 3)
me = bpy.data.meshes.new('m')
me.vertices.add(len(P)); me.vertices.foreach_set('co', P.ravel())
me.loops.add(I.size); me.loops.foreach_set('vertex_index', I.ravel().astype(np.int32))
me.polygons.add(len(I)); me.polygons.foreach_set('loop_start', np.arange(0, I.size, 3, dtype=np.int32))
me.update(); me.validate(clean_customdata=False)
if len(me.loops) != I.size: sys.exit('mesh changed on validate')
uvl = me.uv_layers.new(name='UV')
uv = UV[I.ravel()].copy(); uv[:, 1] = 1 - uv[:, 1]
uvl.data.foreach_set('uv', uv.ravel())
me.normals_split_custom_set([tuple(n) for n in N[I.ravel()]])
me.calc_tangents(uvmap='UV')
lt = np.zeros(I.size * 3, np.float32); me.loops.foreach_get('tangent', lt); lt = lt.reshape(-1, 3)
ls = np.zeros(I.size, np.float32); me.loops.foreach_get('bitangent_sign', ls)
vi = I.ravel()
T = np.zeros((len(P), 3)); S = np.zeros(len(P))
np.add.at(T, vi, lt); np.add.at(S, vi, ls)
T -= N * np.sum(T * N, 1, keepdims=True)
ln = np.linalg.norm(T, axis=1); bad = ln < 1e-8
T[bad] = np.cross(N[bad], [0, 1, 0]) + 1e-6
T /= np.linalg.norm(T, axis=1, keepdims=True)
sign = np.where(S >= 0, 1.0, -1.0)
# w as Blender's own glTF exporter writes it (checked against duddud.glb: same xyz, same sign)
tan = np.c_[T, sign].astype(np.float32)
o = len(binc); binc.extend(tan.tobytes())
while len(binc) % 4: binc.append(0)
g['bufferViews'].append({'buffer': 0, 'byteOffset': o, 'byteLength': tan.nbytes, 'target': 34962})
g['accessors'].append({'bufferView': len(g['bufferViews']) - 1, 'componentType': 5126, 'count': len(tan), 'type': 'VEC4'})
prim['attributes']['TANGENT'] = len(g['accessors']) - 1
g['buffers'][0]['byteLength'] = len(binc)
js = json.dumps(g, separators=(',', ':')).encode()
while len(js) % 4: js += b' '
with open(dst, 'wb') as f:
    f.write(struct.pack('<III', 0x46546C67, 2, 12 + 8 + len(js) + 8 + len(binc)))
    f.write(struct.pack('<II', len(js), 0x4E4F534A)); f.write(js)
    f.write(struct.pack('<II', len(binc), 0x004E4942)); f.write(binc)
print('TANGENTS', len(tan), 'flipped', int((sign < 0).sum()), 'degenerate', int(bad.sum()))
