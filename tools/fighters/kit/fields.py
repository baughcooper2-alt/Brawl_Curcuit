"""Work out some of a fighter's sculpted shapes and keep them, several at once, so a build after a small change is quick (each fighter's try.sh).

    cd tools/fighters/<fighter>; SCULPT_CACHE=<folder> blender -b --python ../kit/fields.py -- <part,part>"""
import os
import sys
import time

import numpy as np

sys.path[:0] = [os.getcwd(), os.path.dirname(os.path.abspath(__file__))]
import sculpt  # noqa: E402

for n in sys.argv[sys.argv.index('--') + 1].split(','):
    t = time.time()
    f = sculpt.FIELDS[n]()
    np.savez(os.path.join(os.environ['SCULPT_CACHE'], n + '.npz'), d=f.d.astype(np.float32), lo=f.lo, vox=f.vox)
    print(f'[field] {n} {time.time() - t:.0f}s', flush=True)
