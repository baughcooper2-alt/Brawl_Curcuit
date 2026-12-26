"""Home-Run's painted signs (plain Python with PIL): python homerun_art.py <work folder> <Fonts folder>
boards: 4 x 4 of 256 x 128, 50..700 M then the bolt and HOME-RUN; numbers: the same grid in white, cut out, for the grass."""
import os
import sys

from PIL import Image, ImageDraw, ImageFont

work, fonts = sys.argv[1:3]
F = lambda s: ImageFont.truetype(os.path.join(fonts, 'PassionOne-Bold.ttf'), s)
BOLT = [(.58, .06), (.24, .56), (.47, .56), (.36, .94), (.76, .40), (.52, .40), (.66, .06)]
B, N = Image.new('RGB', (1024, 512)), Image.new('RGBA', (1024, 512), (255, 255, 255, 0))
b, n = ImageDraw.Draw(B), ImageDraw.Draw(N)
for i in range(16):
    x, y = i % 4 * 256, i // 4 * 128
    b.rectangle([x, y, x + 255, y + 127], fill=(24, 20, 56))
    b.rectangle([x + 6, y + 6, x + 249, y + 121], outline=(255, 190, 60), width=6)
    t = f'{(i + 1) * 50}' if i < 14 else 'HOME-RUN' if i == 15 else ''
    if t:
        f = F(118 if i < 14 else 62)
        w = b.textbbox((0, 0), t, font=f)
        c = (x + 128 - (w[0] + w[2]) / 2, y + 64 - (w[1] + w[3]) / 2)
        b.text(c, t, font=f, fill=(255, 240, 210))
        n.text(c, t, font=f, fill=(244, 250, 240, 255))
    else:
        b.polygon([(x + 78 + p * 100, y + 14 + q * 100) for p, q in BOLT], fill=(255, 200, 60))
B.save(os.path.join(work, 'homerun_boards.jpg'), quality=94)
N.save(os.path.join(work, 'homerun_numbers.png'))
G = Image.new('RGBA', (256, 512), (0, 0, 0, 0))                             # a banner, swallow-tailed
g = ImageDraw.Draw(G)
g.polygon([(6, 0), (249, 0), (249, 505), (128, 420), (6, 505)], fill=(236, 164, 40, 255))
g.polygon([(28, 0), (227, 0), (227, 455), (128, 386), (28, 455)], fill=(22, 84, 118, 255))
g.polygon([(28 + p * 200, 90 + q * 230) for p, q in BOLT], fill=(255, 190, 50, 255))
G.save(os.path.join(work, 'homerun_banner.png'))
