"""Work out some of his sculpted shapes and keep them, several at once, so a build after a small change is quick:

    SCULPT_CACHE=<folder> sh try.sh <work folder> <part,part|all> [draft]"""
import os
import sys
import time

import numpy as np

sys.path.insert(0, os.getcwd())
import sculpt  # noqa: E402

for n in sys.argv[sys.argv.index('--') + 1].split(','):
    t = time.time()
    f = sculpt.FIELDS[n]()
    np.savez(os.path.join(os.environ['SCULPT_CACHE'], n + '.npz'), d=f.d.astype(np.float32), lo=f.lo, vox=f.vox)
    print(f'[field] {n} {time.time() - t:.0f}s', flush=True)
