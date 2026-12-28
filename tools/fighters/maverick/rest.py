"""python3 rest.py <maverick.glb>: how he stands when no clip moves him. The feathers that only open for flight are folded away to nothing
(their joints' own scale), so the plain file shows him as in the turnaround; a clip that spreads his wings scales them back up."""
import json
import struct
import sys

path = sys.argv[1]
b = open(path, 'rb').read()
n = struct.unpack('<I', b[12:16])[0]
g, rest = json.loads(b[20:20 + n]), b[20 + n:]
folded = [x for x in g['nodes'] if x.get('name', '').startswith(('fan', 'wrist_down')) and 'mesh' not in x]
for x in folded:
    x['scale'] = [.001] * 3
j = json.dumps(g, separators=(',', ':')).encode()
j += b' ' * (-len(j) % 4)
open(path, 'wb').write(struct.pack('<4sII', b'glTF', 2, 20 + len(j) + len(rest)) + struct.pack('<I4s', len(j), b'JSON') + j + rest)
print('folded', len(folded))
