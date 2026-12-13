"""Install the Looks-and-Feel pack's pictures into StreamingAssets.

    python -I tools/ui/install_looks_images.py <pack folder> <StreamingAssets folder>

<pack folder> is the unzipped Brawl-Circuit-Looks-and-Feel folder (images/, textures/).

  * alt colours: textures/<char>/<palette>-color.png -> textures/<char>/<palette>.jpg (q90, 2048 px).
    Only the base-colour map changes per palette; the models keep their own normal / ORM maps.
    The live models' embedded base colour matched the pack's base-color.png to ~2/255, so the
    palettes fit the current UVs (models.json "skins": texture + material).
  * stock heads: images/<kit>/<palette>-stock-128.png -> ui/kit/icons/stock-<kit>-<palette>.png
    (the HUD's stock pips; stock-<kit>.png stays as the fallback).
  * logo: images/brawl-circuit-logo.png -> ui/kit/logos/brawl-circuit-logo.png
  * title: images/title-screen-1920x1080.png -> ui/kit/backgrounds/title-screen.png (logo baked in;
    the title screen prefers it and then skips drawing the logo; title.png stays as the fallback).

Portraits and victory art in the pack were already installed (identical files) and are skipped.
"""
import os
import shutil
import sys

from PIL import Image

PALETTES = ("cobalt", "jade", "royal", "arctic")
FIGHTERS = (("darwin", "darwin"), ("duddud", "koko"))  # (character id, the pack's / kit's name)


def main(pack, sa):
    for char, kit in FIGHTERS:
        src = os.path.join(pack, "textures", kit if os.path.isdir(os.path.join(pack, "textures", kit)) else char)
        out = os.path.join(sa, "textures", char)
        os.makedirs(out, exist_ok=True)
        for p in PALETTES:
            Image.open(os.path.join(src, p + "-color.png")).convert("RGB").save(os.path.join(out, p + ".jpg"), quality=90, optimize=True)
        for p in ("base",) + PALETTES:
            shutil.copyfile(os.path.join(pack, "images", kit, p + "-stock-128.png"),
                            os.path.join(sa, "ui", "kit", "icons", "stock-%s-%s.png" % (kit, p)))
    shutil.copyfile(os.path.join(pack, "images", "brawl-circuit-logo.png"), os.path.join(sa, "ui", "kit", "logos", "brawl-circuit-logo.png"))
    shutil.copyfile(os.path.join(pack, "images", "title-screen-1920x1080.png"), os.path.join(sa, "ui", "kit", "backgrounds", "title-screen.png"))


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
