# Install the expansion art handoff (results, pause, callouts, glyphs, FX, fighter art, backgrounds, victory set) into
# the game. Only runtime files go into StreamingAssets; the Steam store art goes to store/steam (not shipped in the build).
# The editable sources (source-svg, source-art, .blend files, prompts) stay in the handoff zip.
#
#   python -I tools/ui/expansion_assets.py <unzipped brawl-circuit-expansion-art folder>
import os, shutil, sys
from PIL import Image

src = sys.argv[1]
repo = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
sa = os.path.join(repo, "BrawlCircuit", "Assets", "StreamingAssets")
kit = os.path.join(sa, "ui", "kit")


def copy(rel, dest):
    os.makedirs(os.path.dirname(dest), exist_ok=True)
    shutil.copyfile(os.path.join(src, rel), dest)


# folders copied as they are, under ui/kit
for folder in ("results", "pause", "callouts", "prompts", "fx"):
    for f in os.listdir(os.path.join(src, folder)):
        if f.endswith((".png", ".json")):
            copy(f"{folder}/{f}", os.path.join(kit, folder, f))
for f in os.listdir(os.path.join(src, "components")):
    dest = os.path.join(kit, "components", f)
    if not os.path.exists(dest):  # (the bundled button-main states are the kit's own, unchanged)
        copy(f"components/{f}", dest)
for f in os.listdir(os.path.join(src, "characters")):
    copy(f"characters/{f}", os.path.join(kit, "characters", f))
for f in ("stock-darwin.png", "stock-koko.png"):
    copy(f"icons/{f}", os.path.join(kit, "icons", f))
for f in ("title.png", "loading.png"):
    copy(f"backgrounds/{f}", os.path.join(kit, "backgrounds", f))
copy("stages/random.png", os.path.join(kit, "stages", "random.png"))

# the painted stage cards: the stage select's thumbnails (backdrops/thumbs/<stage id>.jpg)
for name, sid in (("brawl-circuit-arena", "arena"), ("canopy-outpost", "canopy")):
    Image.open(os.path.join(src, "stages", name + ".png")).convert("RGB").save(
        os.path.join(sa, "backdrops", "thumbs", sid + ".jpg"), quality=92)

# the victory set and trophy (normalized, floor at y 0)
copy("models/victory-stage.glb", os.path.join(sa, "models", "stages", "victory.glb"))
copy("models/trophy.glb", os.path.join(sa, "models", "props", "trophy.glb"))

# store art, kept with the repo but out of the build
for f in os.listdir(os.path.join(src, "steam")):
    copy(f"steam/{f}", os.path.join(repo, "store", "steam", f))
print("installed")
