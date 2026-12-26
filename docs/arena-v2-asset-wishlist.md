# Arena V2: what to ask ChatGPT and Meshy for

Arena V2 is now an open stadium:
- the stage stands on the field
- two tiers of grandstand curve around it 1,000+ units back
- a cartoon fan sits in every seat (code-drawn, animated)
- six moving spotlights (four roof floodlights with beams, two overhead lamps that cast the fighters' shadows)
- a starry sky

The list below is what would lift it most. It is all original Brawl Circuit content (clean IP): no real brands, sponsors, people or logos other than ours.

## Meshy (3D models)

General specs for every model:
- FBX or GLB, in real-world metres
- pivot at the base centre
- front facing -Y in Blender (or say which way it faces)
- one shared trim-sheet material where possible
- PBR maps: BaseColor, Normal, MetallicRoughness (G = roughness, B = metal)
- 2K textures
- glowing parts as a separate material whose name starts with `glow_`
- moving parts as separate, named objects with their pivot where they turn

Most wanted first:

1. **A moving-head stadium light, in two parts.**
   - A base and yoke (fixed), plus a head that tilts and pans. Give each its own object and its pivot at the hinge, so the game can aim the head along the beam. Right now the fixture and its beam don't line up.
   - ≤ 3k triangles.
   - A matching **light tower or roof truss** to mount four to eight of them high above the stands (≤ 10k triangles).
2. **A curved grandstand module.**
   - The same style as BC_StadiumGrandstand, but bent to a 12-15° arc, so the bowl closes without the small wedge gaps between straight modules.
   - Same chair layout: 14 lower and 12 upper chairs per module.
   - ≤ 20k triangles.
3. **A stadium roof rim / canopy ring.** The top edge of the stadium against the sky, with lights along it. It frames the picture the way Smash's stadium roof does. A modular arc piece is fine.
4. **A stage plinth.** A base under the main deck down to the field: support columns, a lift or skirt, lights. Right now the deck floats over the field.
5. **Field-edge dressing.** A low LED board wall around the field edge (modular straight and curved pieces), speaker stacks, pyro / CO2 cannons, a camera crane, team benches. Low poly; these are seen from far.
6. **Two side screens** to flank the jumbotron (the same style, smaller).
7. **Rigged human fans for the front rows (optional, later).**
   - Low poly (≤ 2k triangles), the same cartoon style as Darwin and Koko.
   - Rigged, with seated cheer, clap, wave and stand-and-jump loops.
   - The far seats stay 2D; these would only fill the nearest rows. The spectator pack we already have is unrigged, so it would also need rigging to be used.

## ChatGPT (2D art)

General specs: PNG, transparent background where noted, our palette (navy #141a3c, gold #f6ba28, cyan #1ec8f0), the same cartoon look as the fighters (bold dark outline, flat colour with one shade step).

1. **Jumbotron screen content.**
   - 2048 x 620 (3.3:1). Our logo plus a few title cards: FIGHT!, KO!, GAME!, a "BRAWL CIRCUIT LEAGUE" bumper.
   - Ideally several frames per card for a short animated loop.
2. **LED ad-board strip.** 4096 x 256, seamless side to side, with made-up sponsors and Brawl Circuit slogans. It glows (used as emissive) on the field-edge wall.
3. **Field floor art.**
   - 4096 x 2048, seen straight down.
   - A big Brawl Circuit logo in the centre circle, lane lines, a rim stripe, our colours.
   - Replaces the current code-drawn grid.
4. **Night sky panorama.** 4096 x 2048 (2:1): stars, a faint glow on the horizon, a distant cartoon city skyline. Replaces the current plain starry gradient.
5. **Stand banners and fan signs.** About 10 small transparent PNGs (512 x 256) to hang on the stand fronts and for fans to hold up: "GO DARWIN!", "KOKO #1", hearts, lightning bolts.
6. **Better crowd art (optional).**
   - The code-drawn fans work and are animated, but hand-drawn art could look richer.
   - Each sheet is transparent PNG, a 4 x 4 grid of 16 frames (a seamless loop at 12 fps). Each frame is a row of 8 fans, each 128 x 256, with the hips on the bottom edge.
   - Warning: image generators rarely keep a character identical from frame to frame, so it may be easier to ask for one still pose per fan and let the code animate it.

## What we can make ourselves (no outside art needed)

- the stage's preview card in the stage select (a game render)
- the jumbotron's screen loops from our own UI art
- more fan variety, poses and the colours of the fans' shirts (make_fans.py)
- the spotlight sweep patterns and colours (the stage's settings file)
