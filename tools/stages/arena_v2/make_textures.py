# Arena V2's sky (night gradient + stars, 2:1) and field floor texture. args: arena_sky.png out_dir RF ZC
import sys, math, random
from PIL import Image, ImageDraw, ImageFilter
strip_path, out, RF, ZC = sys.argv[1], sys.argv[2], float(sys.argv[3]), float(sys.argv[4])
X0, X1, Z0, Z1 = -1800, 1800, 40, 1600
strip = Image.open(strip_path).convert("RGB")
W_, H_ = 2048, 1024
# the strip's rows averaged then smoothed (its own rows carry banding)
col = [[sum(strip.getpixel((x, int(y * (strip.height - 1) / (H_ - 1))))[c] for x in range(0, strip.width, 8)) / (strip.width / 8) for c in range(3)] for y in range(H_)]
k = 40
sm = [[sum(col[max(0, min(H_ - 1, y + d))][c] for d in range(-k, k + 1)) / (2 * k + 1) for c in range(3)] for y in range(H_)]
sky = Image.new("RGB", (W_, H_)); px = sky.load(); rng = random.Random(3)
for y in range(H_):
    for x in range(W_):
        n = rng.uniform(-1.2, 1.2)  # dither: no bands
        px[x, y] = tuple(int(max(0, min(255, sm[y][c] + n))) for c in range(3))
d = ImageDraw.Draw(sky)
for i in range(420):
    x, y = rng.uniform(0, W_), rng.uniform(0, H_ * 0.62)
    r = rng.choice([0.8, 1.0, 1.2, 1.8]); a = int(150 + 105 * rng.random() * (1 - y / H_))
    d.ellipse([x - r, y - r, x + r, y + r], fill=(min(255, a), min(255, a + 8), 255))
sky.save(out + "/arena_v2_sky.png")
FW, FH = 2048, 1024
fl = Image.new("RGB", (FW, FH), (12, 19, 44)); d = ImageDraw.Draw(fl)
P = lambda x, z: ((x - X0) / (X1 - X0) * FW, FH - (z - Z0) / (Z1 - Z0) * FH)
for gx in range(X0, X1 + 1, 100): d.line([P(gx, Z0), P(gx, Z1)], fill=(17, 27, 60), width=2)
for gz in range(100, Z1 + 1, 100): d.line([P(X0, gz), P(X1, gz)], fill=(17, 27, 60), width=2)
def ring(cz, r, colr, w, a0=0, a1=360):
    d.line([P(r * math.sin(math.radians(t)), cz + r * math.cos(math.radians(t))) for t in range(a0, a1 + 1)], fill=colr, width=w)
ring(0, 330, (24, 190, 255), 6); ring(0, 300, (230, 170, 40), 3); ring(0, 560, (24, 150, 220), 3)
d.line([P(X0, 330), P(-330, 330)], fill=(24, 150, 220), width=3); d.line([P(330, 330), P(X1, 330)], fill=(24, 150, 220), width=3)
ring(ZC, RF - 25, (230, 170, 40), 7, -85, 85)
fl = fl.filter(ImageFilter.GaussianBlur(0.8)); fl.save(out + "/arena_v2_floor.png")
print("textures", X0, X1, Z0, Z1)
