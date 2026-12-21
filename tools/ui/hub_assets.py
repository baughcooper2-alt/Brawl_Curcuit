"""Installs the owner's UI kit and builds the menu sounds (Runtime/UI/GameUI.Hub*.cs, the broadcast HUD).

    python tools/ui/hub_assets.py <kit dir> [<platforms dir>]

<platforms dir>  the owner's character-select platforms (character-select-platforms/: platform-p1-red.png,
           platform-p2-blue.png), copied into ui/kit/platforms
<kit dir>  the owner's UI asset kit (brawl-circuit-ui-kit/: START-HERE-FOR-CLAUDE.txt, asset-manifest.json).

Writes:
    BrawlCircuit/Assets/StreamingAssets/ui/kit/   the kit's PNGs, folder paths kept (backgrounds, components, icons,
                                                  logos, portraits, characters); card-art is cut to the mode card's art
                                                  window here (its clipped corners), so the game only stacks pictures
    BrawlCircuit/Assets/BrawlCircuit/Resources/BrawlCircuit/Fonts/   the kit's Barlow Condensed fonts and their OFL licence
    BrawlCircuit/Assets/StreamingAssets/sounds/ui/*.wav   the menu sounds, synthesised here (original, no samples)
"""
import os
import shutil
import sys
import wave

import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ASSETS = os.path.join(HERE, "..", "..", "BrawlCircuit", "Assets")
ROOT = os.path.join(ASSETS, "StreamingAssets")
KIT = os.path.join(ROOT, "ui", "kit")
FONTS = os.path.join(ASSETS, "BrawlCircuit", "Resources", "BrawlCircuit", "Fonts")
SND = os.path.join(ROOT, "sounds", "ui")

# the mode card's art window (components/svg/mode-card-idle.svg: inside the frame, above the label strip at y 460)
CARD = (960, 640)
WINDOW = [(50, 22), (910, 22), (938, 50), (938, 460), (22, 460), (22, 50)]


def copytree(src, dst, only_png=True):
    for dirpath, _, files in os.walk(src):
        for f in files:
            if only_png and not f.lower().endswith(".png"):
                continue
            rel = os.path.relpath(os.path.join(dirpath, f), src)
            out = os.path.join(dst, rel)
            os.makedirs(os.path.dirname(out), exist_ok=True)
            shutil.copyfile(os.path.join(dirpath, f), out)


def card_art(kit):
    """Each card picture, cover-fitted into the card's art window and cut to its shape: a 960 x 640 overlay."""
    out = os.path.join(KIT, "card-art")
    os.makedirs(out, exist_ok=True)
    x0, y0 = 22, 22
    ww, wh = 938 - 22, 460 - 22
    mask = Image.new("L", CARD, 0)
    ImageDraw.Draw(mask).polygon(WINDOW, fill=255)
    for f in os.listdir(os.path.join(kit, "card-art")):
        if not f.endswith(".png"):
            continue
        im = Image.open(os.path.join(kit, "card-art", f)).convert("RGB")
        k = max(ww / im.width, wh / im.height)
        im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
        cx, cy = (im.width - ww) // 2, (im.height - wh) // 2
        im = im.crop((cx, cy, cx + ww, cy + wh))
        card = Image.new("RGBA", CARD, (0, 0, 0, 0))
        card.paste(im, (x0, y0))
        card.putalpha(mask)
        card.save(os.path.join(out, f), optimize=True)


def install(kit, platforms=None):
    if not os.path.exists(os.path.join(kit, "asset-manifest.json")):
        sys.exit("not a UI kit folder: " + kit)
    if os.path.isdir(KIT):
        shutil.rmtree(KIT)
    for sub in ("backgrounds", "characters", "logos", "portraits"):
        copytree(os.path.join(kit, sub), os.path.join(KIT, sub))
    copytree(os.path.join(kit, "components", "png"), os.path.join(KIT, "components"))
    copytree(os.path.join(kit, "icons", "png"), os.path.join(KIT, "icons"))
    card_art(kit)
    if platforms:
        os.makedirs(os.path.join(KIT, "platforms"), exist_ok=True)
        for f in ("platform-p1-red.png", "platform-p2-blue.png"):
            shutil.copyfile(os.path.join(platforms, f), os.path.join(KIT, "platforms", f))
    os.makedirs(FONTS, exist_ok=True)
    for f in ("BarlowCondensed-ExtraBoldItalic.ttf", "BarlowCondensed-SemiBold.ttf"):
        shutil.copyfile(os.path.join(kit, "fonts", f), os.path.join(FONTS, f))
    shutil.copyfile(os.path.join(kit, "fonts", "OFL.txt"), os.path.join(FONTS, "BarlowCondensed-OFL.txt"))


# --- sounds: short synthesised blips and pops ---
RATE = 44100


def env(n, attack=0.002, decay=0.05):
    t = np.arange(n) / RATE
    a = np.clip(t / attack, 0, 1)
    return a * np.exp(-t / decay)


def tone(f0, f1, dur, decay, harm=(1.0,), attack=0.002):
    n = int(RATE * dur)
    t = np.arange(n) / RATE
    f = f0 * (f1 / f0) ** (t / dur)          # an exponential glide
    ph = 2 * np.pi * np.cumsum(f) / RATE
    y = sum(a * np.sin(ph * (k + 1)) for k, a in enumerate(harm))
    return y * env(n, attack, decay)


def click(dur=0.006, amp=0.4):
    n = int(RATE * dur)
    rng = np.random.default_rng(7)
    return rng.standard_normal(n) * np.exp(-np.arange(n) / (RATE * dur / 4)) * amp


def mix(*parts):
    n = max(off + len(p) for off, p in parts)
    y = np.zeros(n)
    for off, p in parts:
        y[off:off + len(p)] += p
    return y


def save(name, y, peak=0.7):
    os.makedirs(SND, exist_ok=True)
    y = y / max(1e-9, np.abs(y).max()) * peak
    fade = min(len(y), int(RATE * 0.004))
    y[-fade:] *= np.linspace(1, 0, fade)
    data = (y * 32767).astype("<i2").tobytes()
    with wave.open(os.path.join(SND, name + ".wav"), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(data)


def ms(x):
    return int(RATE * x / 1000)


def sounds():
    glass = (1.0, 0.0, 0.25, 0.0, 0.08)  # a bright, glassy tone (odd harmonics)
    # main menu: a glassy blip to move, a rising two-note chime to select, a falling one for back
    # moving the focus: a soft, warm tick (a rounded low tone with a touch of air on top; the old glassy 1.5 kHz blip
    # was shrill when moving fast)
    soft = (1.0, 0.18, 0.04)
    save("menu_move", mix((0, tone(740, 700, 0.075, 0.02, soft, 0.003)), (0, tone(2200, 2100, 0.03, 0.006) * 0.12)), 0.32)
    save("menu_select", mix((0, tone(880, 900, 0.16, 0.05, glass)), (ms(55), tone(1320, 1340, 0.22, 0.07, glass)),
                             (ms(55), tone(2640, 2650, 0.12, 0.03) * 0.25)), 0.7)
    save("menu_back", mix((0, tone(1180, 1150, 0.12, 0.04, glass)), (ms(50), tone(780, 760, 0.16, 0.05, glass))), 0.6)
    # character select: a round wooden pop to move, a springy button pop to pick, a double pop to ready
    pop = (1.0, 0.35, 0.1)
    save("pick_move", mix((0, tone(600, 520, 0.07, 0.018, soft, 0.003)), (0, tone(1800, 1700, 0.025, 0.005) * 0.1)), 0.32)
    save("pick_select", mix((0, tone(260, 820, 0.09, 0.035, pop)), (0, click(0.005, 0.25))), 0.75)
    save("pick_ready", mix((0, tone(330, 900, 0.08, 0.03, pop)), (ms(80), tone(440, 1250, 0.12, 0.045, pop)),
                           (0, click(0.005, 0.2))), 0.8)
    save("pick_back", mix((0, tone(700, 260, 0.1, 0.035, pop)), (0, click(0.004, 0.15))), 0.6)


if __name__ == "__main__":
    if len(sys.argv) < 2:
        sys.exit(__doc__)
    install(sys.argv[1], sys.argv[2] if len(sys.argv) > 2 else None)
    sounds()
    print("UI kit installed in", os.path.normpath(KIT), "; sounds in", os.path.normpath(SND))
