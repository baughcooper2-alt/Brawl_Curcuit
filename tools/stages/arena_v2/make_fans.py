# Arena V2's crowd: cartoon human fans, drawn in code (bold outlines, big heads, flat colour with one shade step, the
# fighters' cartoon look), each animated: cheering, waving, clapping, pumping a foam finger, bouncing.
# Writes <out>/fans-a..d.png: a 4 x 4 grid of 16 frames (12 fps), each cell a row of 8 fans (64 x 128 each, the hips at
# the bottom edge: the seat in front hides the rest), and fans.json (the grid, for SceneryStage's crowd).
# args: out_dir
import sys, math, random, json, os
from PIL import Image, ImageDraw, ImageChops

OUT = sys.argv[1]
SS = 4                     # supersampling
FW, FH = 64, 128           # one fan, output pixels
COLS, ROWS, FRAMES = 4, 4, 16
PER = 8                    # fans per cell
SHEETS = "abcd"
INK = (20, 24, 46, 255)

SKIN = [(255, 224, 196), (241, 194, 160), (224, 172, 130), (198, 140, 98), (160, 104, 70), (122, 78, 52), (92, 58, 40)]
HAIR = [(30, 24, 22), (64, 40, 26), (110, 70, 38), (176, 120, 60), (226, 190, 110), (150, 40, 30), (60, 60, 70), (230, 230, 230),
        (40, 140, 220), (230, 90, 160)]
SHIRT = [(28, 52, 120), (246, 186, 40), (30, 200, 240), (220, 50, 70), (40, 110, 230), (245, 245, 250), (40, 170, 90),
         (130, 70, 200), (250, 120, 40), (24, 30, 60)]
ACTIONS = ["cheer", "wave", "clap", "finger", "bounce", "cheer", "wave", "clap"]
HAIRSTYLES = ["short", "spiky", "long", "bun", "afro", "cap", "beanie", "bald", "ponytail", "mohawk"]

def shade(c, k=0.78):
    return tuple(int(v * k) for v in c[:3]) + (255,)

def C(c):
    return tuple(c[:3]) + (255,)

class Fan:
    def __init__(self, rng):
        self.skin = rng.choice(SKIN)
        self.hair = rng.choice(HAIR[:8] if rng.random() < 0.85 else HAIR)
        self.shirt = rng.choice(SHIRT)
        self.trim = rng.choice([s for s in SHIRT if s != self.shirt])
        self.style = rng.choice(HAIRSTYLES)
        self.action = rng.choice(ACTIONS)
        self.phase = rng.randrange(FRAMES)
        self.head = rng.uniform(0.92, 1.08)
        self.broad = rng.uniform(0.9, 1.12)
        self.glasses = rng.random() < 0.15
        self.paint = rng.random() < 0.18
        self.mouth_open = rng.random() < 0.7
        self.finger_col = rng.choice([(246, 186, 40), (30, 200, 240), (220, 50, 70)])

def limb(d, a, b, w, col):
    d.line([a, b], fill=INK, width=int(w + 2.4 * SS * 2))
    for p in (a, b):
        r = (w + 2.4 * SS * 2) / 2; d.ellipse([p[0] - r, p[1] - r, p[0] + r, p[1] + r], fill=INK)
    d.line([a, b], fill=col, width=int(w))
    for p in (a, b):
        r = w / 2; d.ellipse([p[0] - r, p[1] - r, p[0] + r, p[1] + r], fill=col)

def blob(d, box, col, ow=2.6):
    o = ow * SS
    d.ellipse([box[0] - o, box[1] - o, box[2] + o, box[3] + o], fill=INK)
    d.ellipse(box, fill=col)

def draw_fan(f, frame):
    W, H = FW * SS, FH * SS
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    t = ((frame + f.phase) % FRAMES) / FRAMES          # 0..1 round the loop
    s1 = math.sin(t * 2 * math.pi); s2 = math.sin(t * 4 * math.pi)
    bob = {"cheer": 4 * abs(s2), "bounce": 10 * abs(s1), "clap": 1.5 * abs(s2), "wave": 1.5 * s1, "finger": 3 * abs(s1)}[f.action] * SS
    cx = W / 2
    hip = H + 2 * SS - bob
    sh_y = hip - 38 * SS                                  # shoulders
    sw = 17 * SS * f.broad                                # half shoulder width
    hr = 15 * SS * f.head                                 # head radius
    hy = sh_y - hr * 0.95 - 3 * SS                         # head centre
    skin, shirt = C(f.skin), C(f.shirt)

    # arms: shoulder -> elbow -> hand, by action
    L = (cx - sw + 3 * SS, sh_y + 4 * SS); R = (cx + sw - 3 * SS, sh_y + 4 * SS)
    def arm_up(side, lift, spread):
        sx = L if side < 0 else R
        e = (sx[0] + side * (6 + spread * 0.5) * SS, sx[1] - (10 + lift * 0.4) * SS)
        h = (sx[0] + side * (4 + spread) * SS, sx[1] - (22 + lift) * SS)
        return sx, e, h
    def arm_down(side):
        sx = L if side < 0 else R
        return sx, (sx[0] + side * 2 * SS, sx[1] + 13 * SS), (sx[0] - side * 4 * SS, sx[1] + 25 * SS)  # (resting on the lap)
    a = f.action
    if a in ("cheer", "bounce"):
        lift = 6 + 5 * s2 if a == "cheer" else 6 + 4 * s1
        arms = [arm_up(-1, lift, 6 + 2 * s2), arm_up(1, lift, 6 - 2 * s2)]
    elif a == "wave":
        sw_ = 9 * s1
        arms = [arm_down(-1), (R, (R[0] + 5 * SS, R[1] - 12 * SS), (R[0] + (5 + sw_) * SS, R[1] - 26 * SS))]
    elif a == "clap":
        k = (1 - abs(s2)) * 11                              # hands apart -> together
        arms = [(L, (L[0] - 2 * SS, L[1] + 9 * SS), (cx - (1.5 + k) * SS, sh_y + 7 * SS)),
                (R, (R[0] + 2 * SS, R[1] + 9 * SS), (cx + (1.5 + k) * SS, sh_y + 7 * SS))]
    else:  # finger
        lift = 8 + 7 * abs(s1)
        arms = [arm_down(-1), arm_up(1, lift, 2)]
    aw = 6.5 * SS

    # arms behind the body when down (drawn first), above when up (drawn after)
    low = [arm for arm in arms if arm[2][1] > sh_y]
    front = [arm for arm in arms if arm[2][1] <= sh_y]

    # torso: a rounded trapezoid, the shirt, a stripe of the trim colour, one shade step on the right
    tor = [(cx - sw, sh_y), (cx + sw, sh_y), (cx + sw * 0.86, hip), (cx - sw * 0.86, hip)]
    o = 2.6 * SS
    d.rounded_rectangle([cx - sw - o, sh_y - 6 * SS - o, cx + sw + o, hip + o], radius=int(9 * SS), fill=INK)
    d.rounded_rectangle([cx - sw, sh_y - 6 * SS, cx + sw, hip], radius=int(8 * SS), fill=shirt)
    d.rectangle([cx + sw * 0.35, sh_y - 2 * SS, cx + sw - 2 * SS, hip], fill=shade(shirt))
    d.rectangle([cx - sw + 1 * SS, sh_y + 10 * SS, cx + sw - 1 * SS, sh_y + 15 * SS], fill=C(f.trim))
    for sx, e, h in low:
        limb(d, sx, e, aw, shade(shirt, 0.9)); limb(d, e, h, aw * 0.9, skin)
    # neck
    d.rectangle([cx - 4 * SS, hy + hr * 0.6, cx + 4 * SS, sh_y - 3 * SS], fill=shade(skin, 0.85))

    # head
    style = f.style
    hair = C(f.hair)
    if style == "long":     # hair behind the head, hanging down either side to the shoulders
        for sx in (-1, 1):
            x0, x1 = sorted((cx + sx * hr * 0.55, cx + sx * hr * 1.15))
            d.rounded_rectangle([x0 - 2.6 * SS, hy - hr * 0.6 - 2.6 * SS, x1 + 2.6 * SS, hy + hr * 1.35 + 2.6 * SS], radius=int(5 * SS), fill=INK)
            d.rounded_rectangle([x0, hy - hr * 0.6, x1, hy + hr * 1.35], radius=int(5 * SS), fill=hair)
    if style == "afro":
        blob(d, [cx - hr * 1.35, hy - hr * 1.45, cx + hr * 1.35, hy + hr * 0.7], hair)
    if style == "bun":
        blob(d, [cx - hr * 0.45, hy - hr * 1.65, cx + hr * 0.45, hy - hr * 0.8], hair)
    if style == "ponytail":
        blob(d, [cx + hr * 0.7, hy - hr * 0.6, cx + hr * 1.35, hy + hr * 0.9], hair)
    blob(d, [cx - hr, hy - hr, cx + hr, hy + hr], skin)
    # one shade step on the head's right (the key light from the left)
    m = Image.new("L", img.size, 0); md = ImageDraw.Draw(m)
    md.ellipse([cx - hr, hy - hr, cx + hr, hy + hr], fill=255)
    md.ellipse([cx - hr * 1.25, hy - hr * 1.15, cx + hr * 0.55, hy + hr * 0.95], fill=0)
    img.paste(Image.new("RGBA", img.size, shade(skin, 0.86)), (0, 0), m)
    d = ImageDraw.Draw(img)
    # ears
    for sx in (-1, 1):
        ex = cx + sx * hr * 0.98
        blob(d, [ex - 3.2 * SS, hy - 1 * SS, ex + 3.2 * SS, hy + 6 * SS], skin, 2.0)
    # hair on top
    if style in ("short", "long", "bun", "ponytail", "spiky"):
        d.chord([cx - hr * 1.08, hy - hr * 1.12, cx + hr * 1.08, hy + hr * 0.75], 180, 360, fill=INK)
        d.chord([cx - hr, hy - hr, cx + hr, hy + hr * 0.6], 180, 360, fill=hair)
        if style == "spiky":
            for i in range(5):
                x0 = cx - hr + i * hr * 0.5
                d.polygon([(x0 - 1 * SS, hy - hr * 0.55), (x0 + hr * 0.25, hy - hr * 1.5), (x0 + hr * 0.55, hy - hr * 0.55)], fill=hair, outline=INK)
        # a fringe
        d.pieslice([cx - hr * 0.95, hy - hr * 0.95, cx + hr * 0.2, hy - hr * 0.1], 180, 360, fill=hair)
    elif style == "afro":
        pass
    elif style == "mohawk":
        d.rounded_rectangle([cx - 3.5 * SS - 2 * SS, hy - hr * 1.6 - 2 * SS, cx + 3.5 * SS + 2 * SS, hy - hr * 0.3], radius=int(3 * SS), fill=INK)
        d.rounded_rectangle([cx - 3.5 * SS, hy - hr * 1.6, cx + 3.5 * SS, hy - hr * 0.35], radius=int(3 * SS), fill=hair)
    elif style == "cap":
        cap = C(f.trim)
        d.chord([cx - hr * 1.1, hy - hr * 1.15, cx + hr * 1.1, hy + hr * 0.5], 180, 360, fill=INK)
        d.chord([cx - hr * 1.02, hy - hr * 1.07, cx + hr * 1.02, hy + hr * 0.42], 180, 360, fill=cap)
        d.rounded_rectangle([cx - hr * 1.25, hy - hr * 0.42, cx + hr * 0.4, hy - hr * 0.2], radius=int(2 * SS), fill=shade(cap), outline=INK, width=int(1.6 * SS))
    elif style == "beanie":
        bc = C(f.trim)
        d.chord([cx - hr * 1.1, hy - hr * 1.2, cx + hr * 1.1, hy + hr * 0.4], 180, 360, fill=INK)
        d.chord([cx - hr * 1.02, hy - hr * 1.12, cx + hr * 1.02, hy + hr * 0.32], 180, 360, fill=bc)
        d.rectangle([cx - hr * 1.04, hy - hr * 0.3, cx + hr * 1.04, hy - hr * 0.08], fill=shade(bc), outline=INK, width=int(1.6 * SS))
        blob(d, [cx - 4 * SS, hy - hr * 1.5, cx + 4 * SS, hy - hr * 1.0], C(f.shirt), 1.8)

    # face: eyes with a glint, brows, a big smile (open when cheering), face paint now and then
    ey = hy + hr * 0.05
    for sx in (-1, 1):
        ex = cx + sx * hr * 0.38
        d.ellipse([ex - 2.4 * SS, ey - 3.4 * SS, ex + 2.4 * SS, ey + 3.4 * SS], fill=INK)
        d.ellipse([ex - 0.6 * SS, ey - 2.6 * SS, ex + 1.2 * SS, ey - 0.8 * SS], fill=(255, 255, 255, 255))
        d.line([(ex - 3 * SS, ey - 6.5 * SS - sx * 0.6 * SS), (ex + 3 * SS, ey - 6.5 * SS + sx * 0.6 * SS)], fill=INK, width=int(1.6 * SS))
    if f.paint:
        for sx in (-1, 1):
            px = cx + sx * hr * 0.62
            d.line([(px - 2 * SS, ey + 4 * SS), (px + 2 * SS, ey + 4 * SS)], fill=C(f.trim), width=int(2 * SS))
    else:
        for sx in (-1, 1):
            px = cx + sx * hr * 0.6
            d.ellipse([px - 2.4 * SS, ey + 3 * SS, px + 2.4 * SS, ey + 5.6 * SS], fill=(255, 140, 140, 150))
    my = hy + hr * 0.5
    if f.mouth_open and (a in ("cheer", "bounce", "finger") or abs(s1) > 0.5):
        d.chord([cx - 5 * SS, my - 3.5 * SS, cx + 5 * SS, my + 5 * SS], 0, 180, fill=INK)
        d.chord([cx - 3 * SS, my + 0.5 * SS, cx + 3 * SS, my + 4 * SS], 0, 180, fill=(230, 90, 100, 255))
    else:
        d.arc([cx - 5 * SS, my - 4 * SS, cx + 5 * SS, my + 3 * SS], 20, 160, fill=INK, width=int(1.8 * SS))
    if f.glasses:
        for sx in (-1, 1):
            ex = cx + sx * hr * 0.38
            d.ellipse([ex - 4.5 * SS, ey - 4.5 * SS, ex + 4.5 * SS, ey + 4.5 * SS], outline=INK, width=int(1.4 * SS))
        d.line([(cx - hr * 0.38 + 4.5 * SS, ey), (cx + hr * 0.38 - 4.5 * SS, ey)], fill=INK, width=int(1.4 * SS))

    # raised arms over the head and body
    for sx, e, h in front:
        limb(d, sx, e, aw, shirt); limb(d, e, h, aw * 0.9, skin)
    if a == "finger":
        h = arms[1][2]
        fc = C(f.finger_col)
        # the foam finger: a mitt with the pointing finger up
        d.rounded_rectangle([h[0] - 6 * SS - 2 * SS, h[1] - 6 * SS - 2 * SS, h[0] + 6 * SS + 2 * SS, h[1] + 6 * SS + 2 * SS], radius=int(4 * SS), fill=INK)
        d.rounded_rectangle([h[0] - 6 * SS, h[1] - 6 * SS, h[0] + 6 * SS, h[1] + 6 * SS], radius=int(3 * SS), fill=fc)
        d.rounded_rectangle([h[0] - 2.5 * SS - 2 * SS, h[1] - 20 * SS - 2 * SS, h[0] + 2.5 * SS + 2 * SS, h[1] - 4 * SS], radius=int(3 * SS), fill=INK)
        d.rounded_rectangle([h[0] - 2.5 * SS, h[1] - 20 * SS, h[0] + 2.5 * SS, h[1] - 4 * SS], radius=int(2 * SS), fill=fc)
    else:
        for sx, e, h in arms:
            blob(d, [h[0] - 3.6 * SS, h[1] - 3.6 * SS, h[0] + 3.6 * SS, h[1] + 3.6 * SS], skin, 2.0)
    return img.resize((FW, FH), Image.LANCZOS)

def main():
    rng = random.Random(7)
    os.makedirs(OUT, exist_ok=True)
    for si, letter in enumerate(SHEETS):
        fans = [Fan(rng) for _ in range(PER)]
        sheet = Image.new("RGBA", (COLS * PER * FW, ROWS * FH), (0, 0, 0, 0))
        for fr in range(FRAMES):
            col, row = fr % COLS, fr // COLS
            for k, fan in enumerate(fans):
                sheet.alpha_composite(draw_fan(fan, fr), (col * PER * FW + k * FW, row * FH))
        sheet.save(os.path.join(OUT, f"fans-{letter}.png"))
    json.dump({"columns": COLS, "rows": ROWS, "frames": FRAMES, "fps": 12, "content": [0, 0, 1, 1], "perCell": PER},
              open(os.path.join(OUT, "fans.json"), "w"), indent=1)
    print("sheets", len(SHEETS), "x", PER, "fans")

main()
