# Turns the Frame Lab recorder's PNG frames (Runtime/MotionRecorder.cs: F7 in a training match) into GIFs.
#
#     python -I frames_to_gif.py <MotionRuns folder or one fighter's folder or one run's folder> [--fps 30] [--scale 0.5]
#
# Every folder of NNN.png frames under the path becomes <folder>.gif beside it (dashdance.gif next to dashdance/).
# --fps: the GIF's playback rate. The frames are one per sim frame (60 a second), so the default 30 plays them at half
# speed, every frame shown (GIF viewers can't keep up with 60 reliably). --scale shrinks them (default 0.5: 480x270).
import os, sys
from PIL import Image


def folders(root):
    for dirpath, dirnames, filenames in os.walk(root):
        pngs = sorted(f for f in filenames if f.lower().endswith('.png') and f[:-4].isdigit())
        if pngs: yield dirpath, pngs


def main(argv):
    if not argv:
        print(open(__file__).read().split('\nimport')[0]); return 2
    root, fps, scale = argv[0], 30.0, 0.5
    if '--fps' in argv: fps = float(argv[argv.index('--fps') + 1])
    if '--scale' in argv: scale = float(argv[argv.index('--scale') + 1])
    made = 0
    for d, pngs in folders(root):
        frames = []
        for p in pngs:
            im = Image.open(os.path.join(d, p)).convert('RGB')
            if scale != 1: im = im.resize((max(1, int(im.width * scale)), max(1, int(im.height * scale))), Image.LANCZOS)
            frames.append(im.quantize(colors=255, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE))
        out = d.rstrip('\\/') + '.gif'
        frames[0].save(out, save_all=True, append_images=frames[1:], duration=int(round(1000 / fps)), loop=0, optimize=False, disposal=1)
        print('%s  (%d frames)' % (out, len(frames)))
        made += 1
    if not made: print('no frame folders under', root); return 1
    return 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1:]))
