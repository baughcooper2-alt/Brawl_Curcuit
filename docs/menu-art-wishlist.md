# Brawl Circuit — Menu and Screen Art Wishlist

Note (2026-12-24): the menus no longer use imported 3D models, so the Meshy set pieces below are not needed. The arena, podiums and rooms are built in code now: `tools/stages/menu/README.md`.

Everything that would make the menus and all the other screens look finished. The list is grouped by who makes each
item:
- **ChatGPT** (2D images): tabs, buttons, icons, panels, overlays, 2D effect sheets.
- **Meshy** (3D models and animation): set pieces, podiums, props, fighter menu animations.
- **Audio, fonts and decisions**: things neither tool does well, and choices only you can make.

Each item says what it is, where it is used, and the file format to deliver. Drop finished files where each section
says, and I wire them in.

---

## 0. Rules for every asset (paste these first into ChatGPT and Meshy)

**Style**
- Premium sports-entertainment broadcast look: a night stadium, glossy navy metal, glowing light strips, angular
  slanted plates (about a 12° lean, top to the right), bold and clean.
- Original art only. No logos, characters or UI copied from any existing game or brand.

**Palette (exact hex)**

| Name | Hex | Use |
|---|---|---|
| Navy | #08182E | backgrounds, plate fill |
| Cobalt | #174B9E | secondary fill, gradients |
| Cyan | #00D8F5 | outlines, glow, idle accent |
| Amber/Gold | #FFC629 | focus and selection, primary button |
| White | #F4F8FF | text, highlights |
| P1 Red | #FF243D | player 1 |
| P2 Blue | #2F8CFF | player 2 |
| P3 Green | #3BE37A | player 3 |
| P4 Yellow | #FFD23F | player 4 |
| Ready Green | #3BFF8A | ready state |

**2D delivery (ChatGPT)**
- PNG with a transparent background, unless the item says otherwise.
- Draw at 2× the size listed. The menu canvas is 1920×1080, so a button listed at 560×150 is drawn at 1120×300.
- No text baked into buttons, tabs or banners. The game draws all words live so they can change and be translated.
  The only exceptions are the logo and the numbers or words named in an item.
- Each state as a separate file, same size and same alignment: `_idle`, `_focus`, `_pressed`, `_disabled`.
- Frames and plates that stretch need flat, even edges so they can be 9-sliced (stretched without distortion). Say
  the corner size in the prompt, for example "keep a 48 px border uniform".

**3D delivery (Meshy)**
- GLB (preferred) and FBX. Metres, Y-up, root pivot at the floor centre, front facing +Z.
- Under about 30k triangles for props and 60k for big set pieces. One shared texture sheet where possible.
- **Light parts must have their own material, named by colour.** The game recolours these automatically per fighter:
  - names containing `Cyan` are recoloured with the cyan accent;
  - `Gold` or `Amber`: the gold accent;
  - `Flood`: white floodlight;
  - `Emission` or `LED`: glow.

  Example: `BC_Emission_Cyan_Strip`.
- Moving parts (screens, arms, fans, doors) as separate named meshes.

**Where files go**
- 2D: `BrawlCircuit/Assets/StreamingAssets/ui/kit/<folder>/`. Each section below names the folder.
- 3D: `BrawlCircuit/Assets/StreamingAssets/models/menu/`, as GLB. Put the FBX originals in
  `Assets/BrawlCircuit/Menu/Models/`.

---

## 1. ChatGPT — 2D interface art

### 1A. Top navigation tabs (Home, Fighters, Customize, Training, Stats, Settings) — `kit/nav/`
1. A tab plate, 300×72, slanted, in 4 states:
   - idle: navy, thin cyan bottom line;
   - focus: gold fill, white edge;
   - pressed: slightly darker gold, inset;
   - disabled: grey navy.
2. An active-tab underline, 300×10: a gold bar with soft glow, plus a 6-frame sliding glow sheet.
3. Six tab icons, 96×96, white line icons on transparent, 6 px stroke, rounded ends: home, fighters (two silhouettes),
   customize (paint brush and palette), training (target and dummy), stats (bar chart), settings (gear).
4. Player chip, 260×72: slanted plate with a slot for a small avatar circle (P1 to P4 colour versions).
5. Nav bar backing, 1920×110: a dark navy gradient strip with a thin cyan line along the bottom and faint angular
   panel cuts.

### 1B. Buttons — `kit/buttons/`
1. Primary button (PLAY, APPLY, READY), 560×150, slanted gold plate with a bevel, 4 states.
2. Secondary button (LOCAL MATCH, ONLINE MATCH), 500×100, navy plate, cyan edge, 4 states.
3. Small pill button (BACK, CONFIRM, options), 240×64, 4 states.
4. Square icon button, 96×96 (rotate, random, info), 4 states.
5. Gold side marker, 14×150: the small amber bar that sits left of the focused button. Make a 6-frame "pulse" sheet.
6. Button glint sweep: a 12-frame sheet, 560×150, of a white diagonal shine passing left to right (additive, on
   black).
7. Press burst: an 8-frame sheet, 256×256, of a quick gold ring and spark pop when a button is confirmed.

### 1C. Focus and selection effects — `kit/focus/`
1. Animated cyan outline: a 16-frame sheet of a glowing cyan border with a light pulse running round it. It must fit
   a 9-sliced rectangle, so draw it on a 256×256 square frame with a 48 px uniform border.
2. Amber selection chevrons: a pair of »« arrows, 64×64, plus a 6-frame bounce sheet.
3. Corner brackets, 4 L-shaped gold corners, 48×48: they snap round the focused tile.
4. Hover glow: a soft cyan radial glow, 512×512, additive.

### 1D. Icon set (one consistent family) — `kit/icons/`
96×96, white line icons, same stroke and corner style as 1A. You already have 78 icons; this set restyles and fills
them out:
- play, local match, online, ranked trophy, friends, room, join code, globe;
- lock, star, new badge, check, cross, warning, info, question;
- controller, keyboard, mouse, headset, volume, music note, display, accessibility (reduced motion);
- clock or timer, stock or lives, damage, KO, crown, medal (gold, silver, bronze), streak flame;
- random (dice), CPU (chip), rotate (circular arrows), zoom, palette, emote, intro (film clapper), skin (hanger);
- back arrow, home, pause, restart, exit door, save, reset.

### 1E. Controller and keyboard prompt glyphs — `kit/prompts/`
64×64 each, in the brand style:
- **Gamepad:** a generic round face-button set in 4 colours, labelled A, B, X, Y; LB, RB, LT, RT; D-pad (each
  direction plus whole); left and right stick (plus pressed); Start (≡); View (⧉).
- **Keyboard:** keys Enter, Esc, Space, Tab, Shift, Q, E, W, A, S, D, arrow keys, and a blank key cap for any letter.
- **Mouse:** left click, right click, wheel, drag.

  Use your own generic shapes, not any console maker's official art.

### 1F. Panels, plates and banners — `kit/components/`
1. Name banner, 520×90: a slanted red plate for the fighter's name (plus P2 to P4 colour versions).
2. READY plate, 360×80: green, with a 10-frame "stamp in" sheet.
3. CPU plate and CPU difficulty pips (1 to 9 dots).
4. Info card, 9-slice, 600×400: dark glass with a cyan edge (for descriptions and tooltips).
5. Section header plate, 9-slice, 700×70.
6. Toast or notification plate, 9-slice, 640×90 (for "Saved", "Controller connected").
7. Dialog box, 9-slice, 900×500 (confirm quit, overwrite), with a dim backdrop.
8. Tab strip for the CUSTOMIZE sub-tabs (Skins, Colors, Emotes, Intro), 260×64, 4 states.

### 1G. Fighter select (roster) — `kit/roster/`
1. Roster tile frame, 220×220, in 6 states:
   - idle;
   - hover (cyan);
   - P1 picked (red corner tag), with P2 to P4 versions;
   - locked;
   - random;
   - empty slot.
2. Tile backgrounds per fighter, 220×220: an abstract background in each fighter's theme colour, with no character
   on it.
3. Player cursor tokens, 96×96: P1 to P4 gloves or hands, plus CPU.
4. Roster grid backing, 9-slice.
5. VS screen splash, 1920×1080, background only: two diagonal halves with a lightning split down the middle. Make a
   P1 red / P2 blue version plus a neutral one.
6. Ready-to-brawl banner background, 1920×300 (text drawn live), plus an 8-frame swipe-in sheet.

### 1H. Fighter portraits (one set per fighter: Darwin, Koko, and every future fighter) — `kit/characters/<id>/`

Make them from your own Meshy renders or model screenshots so they match the 3D look.

| File | Size | Use |
|---|---|---|
| `splash.png` | 1200×1600 | full-body hero render, transparent, for VS / results / title |
| `bust.png` | 800×800 | chest-up, for select panel and home tab |
| `head.png` | 256×256 | round head icon, for HUD and roster |
| `stock.png` | 64×64 | tiny head for stock/lives |
| `silhouette.png` | 800×800 | solid white silhouette, for locked state and effects |
| `tile.png` | 220×220 | roster tile art |

### 1I. Customize screen — `kit/customize/`
1. Skin swatch frame, 140×140, 4 states, plus a "locked" overlay.
2. Colour swatch circles, 80×80, 4 states.
3. Emote card, 300×200, 4 states, with a play-icon badge.
4. Intro card, 300×200, with a film-strip edge.
5. Rotate hint graphic: a curved double arrow under the fighter, 600×120.
6. Workshop backdrop glow: a soft cyan-and-gold radial light, 1200×1200, additive (behind the fighter).

### 1J. Title, loading, pause, results, settings, stats, training, online
- **Title — `kit/logos/`**
  - Logo master, 2400×1300, transparent; plus a small nav version, 500×300.
  - A white-only version, and a separate glow layer (the logo's outline glow alone, additive).
  - 12-frame logo shine sheet.
  - "PRESS START" plate background (text drawn live).
- **Loading card — `kit/backgrounds/`:** 1920×1080 background, plus a spinning circuit loader, 16 frames at 128×128.
- **Pause — `kit/pause/`:** pause panel 9-slice, and a pause menu backdrop blur tint.
- **Results — `kit/results/`:**
  - winner banner, 1400×220;
  - placement badges 1ST to 4TH (numbers may be baked in);
  - stat row plate, 9-slice;
  - confetti sheet;
  - "NEW RECORD" stamp.
- **Settings — `kit/settings/`:**
  - slider track and knob, 4 states;
  - toggle switch on and off, plus a 6-frame flip sheet;
  - stepper arrows ◀ ▶;
  - dropdown plate;
  - key-rebind cell.
- **Stats — `kit/stats/`:** stat card, 9-slice; bar-chart bar caps; win-rate ring, 256×256 (empty and fill as separate
  layers); and a trophy shelf backdrop.
- **Training — `kit/training/`:** 3 mode cards, 600×340, background only: Free Practice, Dummy Defense and Movement
  Lab.
- **Online — `kit/online/`:**
  - 3 mode cards, 600×340: Find Match, Create Room, Join Room;
  - room code entry boxes (8 cells);
  - a "searching" radar sheet, 16 frames;
  - connection signal bars (0 to 4).

### 1K. Screen transitions and overlays — `kit/fx/`
1. Angular wipe transition: a 16-frame sheet at 1920×1080 (half resolution is fine), of navy slanted panels sweeping
   across the screen with a cyan edge.
2. Light streak: 1024×64, additive (crosses during camera moves).
3. Vignette, 1920×1080 (dark corners, transparent centre).
4. Broadcast scanline or LED-dot overlay, a tileable 256×256 at low opacity.
5. Lens flare elements: a glow, a streak and 3 hexagon ghosts, additive.

### 1L. 2D particle sprites for the menu environments — `kit/fx/menu/`
Flipbook sheets: an 8×8 grid of 128 px frames, additive on pure black, unless noted.

| Sheet | Used for |
|---|---|
| soft round mote (single frame plus a 4-frame twinkle) | default "circuit" environment |
| data bit / hex chip (8 frames spin) | Darwin's neon lab |
| ember (16 frames flicker) and spark streak (8 frames) | Koko's ember environment |
| confetti pieces (8 shapes × 4 colours, alpha PNG) | wins, results |
| bokeh circles (soft out-of-focus lights) | stadium depth behind fighters |
| smoke wisp (32 frames) | entrance tunnel, podium base |
| ring pulse (16 frames) | podium lock-in, ready |
| light rays (god rays, 1 frame, 1024×1024) | floodlight beams |
| electric arc (16 frames) | Darwin entrance |
| speed lines radial (8 frames) | VS screen |

Tell ChatGPT the frame order is left to right, then top to bottom, and the loop must be seamless where it applies.

---

## 2. Meshy — 3D models and animation

### 2A. Stadium dressing (goes into the existing arena)
1. **Jumbotron**: a big hanging 4-sided screen cube. Each screen face is a separate mesh named `Screen_1` to
   `Screen_4`; the game shows the featured fighter on them.
2. **Scoreboard and ribbon boards**: thin LED strips running around the bowl (emissive `Cyan` / `Gold` slots).
3. **Light truss rig**: overhead trusses with spotlight cans; each can's head is separate so it can swivel.
4. **Spotlight beam cones**: simple open cones (additive material slot named `Flood_Beam`).
5. **Crowd**: 3 low-poly crowd "card" panels (rows of stylised seated people, about 2k triangles each) to fill the
   seats. They should be stylised and generic, not real people.
6. **Banners and flags**: 4 hanging banners with a blank face (the game prints the art).
7. **Confetti cannon and pyro launcher**: floor props, emissive tips.
8. **LED barrier wall**: the low wall around the floor, with an emissive strip.
9. **Entrance tunnel**: one wide arch with doors that open (the doors as separate meshes), smoke vents.
10. **Commentary desk**: a desk, two chairs and monitors, set dressing for the wide shot.
11. **Camera crane and a dolly camera**: set dressing that sells "broadcast".

### 2B. Per-fighter menu environments (set pieces placed behind each fighter)
One small "corner set" per fighter, about 4×4 m, built to the naming rules so the game recolours them:
- **Darwin — neon lab:**
  - holo console desk;
  - 2 tesla coils (emissive tips);
  - floating screen panels;
  - lab tubes with glowing liquid (`Cyan` material);
  - a portal ring frame (it matches his portal move).
- **Koko:** tell me Koko's theme first (see section 5). The current placeholder is "ember glow": braziers, a
  stone-and-metal platform and hanging lanterns.
- **Default set** for new fighters: an LED pillar pair and a holographic emblem stand.

### 2C. Podiums and stages
1. P1 to P4 podium variants: the same podium with a colour-named ring material per player.
2. Results podium: tiers for 1st, 2nd and 3rd, with gold, silver and bronze trim and emissive numbers.
3. Customize turntable: a podium with a rotating top disc as a separate mesh, a holo scanner ring above it, and floor
   arrows.
4. Training dummy and target stand (for the Training screen preview).
5. Online hologram globe on a stand (for the Online screen).

### 2D. Logo and trophies
1. **3D Brawl Circuit logo**: an extruded, bevelled version of your logo, with front face texture and an emissive edge,
   for the title screen fly-in. You supply the logo image to Meshy.
2. **Trophy, championship belt and medals** (gold, silver, bronze) for Results and Stats.

### 2E. Fighter menu animations (per fighter, on their existing rig)
Same rig and skeleton as their game model. Each clip loops cleanly where noted. Export as GLB with the animation, or as
separate clips.

| Clip | Length | Use |
|---|---|---|
| `menu_entrance` | 1.5–2.5 s | steps onto the podium / title reveal |
| `menu_idle` | 3–4 s loop | standing on the podium (calmer than fight idle) |
| `menu_fidget_1`, `menu_fidget_2` | 2–3 s | random idle extras |
| `menu_hover` | 1 s | cursor lands on them in the roster |
| `menu_lockin` | 1–1.5 s | picked / READY |
| `menu_victory_1..3` | 3 s | results screen |
| `menu_defeat` | 2 s loop | results, losers clap or slump |
| `menu_emote_1..4` | 2 s | customize emotes / taunts |
| `menu_turntable_pose` | loop, still-ish | customize, so rotation reads well |

Until these exist, the game uses the taunts set in `data/menu_environments.json`.

---

## 3. Audio (not ChatGPT or Meshy)

ChatGPT cannot make usable game audio. Use a licensed sound library, an AI audio tool you hold rights to, or record
your own. Deliver WAV files, 44.1 kHz, mono for effects.

**Menu effects — `StreamingAssets/sounds/ui/`**
- move, tab switch (a short whoosh), select, back, error or locked;
- slider tick, toggle on, toggle off;
- READY, lock-in;
- camera whoosh (screen change), logo sting, press start.

**Loops**
- stadium crowd ambience (low murmur);
- a menu music loop or loops (30–90 s, seamless);
- character select music;
- results jingle.

**Per-fighter voice**
- name call ("DARWIN!"), an announcer line on select, and a short entrance line.

---

## 4. Fonts

Neither tool makes fonts. Choose open-licence fonts (SIL OFL), for example from Google Fonts:
- **Headings:** Passion One is already in the project. Alternatives: Bebas Neue, Anton, Teko.
- **Body:** Barlow or Rajdhani (the body text now uses Unity's default face, which looks plain).

Send me the .ttf files and I add them.

---

## 5. Decisions only you can make
1. Each fighter's theme for their menu environment (Koko especially). For each, give: colours, a mood word, and a
   particle type (motes, embers, bubbles, leaves, data bits, snow).
2. Whether 2v2 and 4-player select is wanted. If so, I need P3 and P4 art in every player-coloured item.
3. Whether the home screen should show one fighter (as now) or a rotating "featured" fighter.
4. The music direction (electronic sports, hip-hop, rock).
5. Whether the title screen should have a full camera fly-through of the stadium (I can do this once the dressing from
   2A exists).

---

## 6. What I do with each delivery
- Tabs, buttons, focus art and icons replace the flat drawn plates; the existing focus, press and glint motion stays.
- Effect sheets become flipbooks for transitions, lock-ins and environment particles, replacing today's plain glowing
  squares.
- Portraits go on the roster, the select panels, the VS screen, results and the HUD.
- Meshy models are placed in the arena, recoloured per fighter through their light materials. The jumbotron shows the
  featured fighter.
- Fighter menu clips are added to `menu_environments.json` (entrance, fidget, lock-in, victory). The taunt stand-ins
  are then dropped.
- Audio goes into the existing sound calls, plus new calls for tab whoosh, camera move and crowd.

---

## 7. Ready-to-paste prompts

**ChatGPT, starting a session**
> I'm making original UI art for my fighting game "Brawl Circuit". The style is a premium night-stadium sports
> broadcast: glossy navy metal, glowing cyan light strips, gold for focus/selection, angular slanted plates leaning
> about 12°. Palette, exact: navy #08182E, cobalt #174B9E, cyan #00D8F5, gold #FFC629, white #F4F8FF. Original
> designs only; nothing copied from any existing game or brand. Every image: transparent PNG, no text unless I ask,
> drawn at 2× size, centred with even margins. When I ask for states, make idle / focus / pressed / disabled as
> separate images at identical size and alignment. When I ask for a sprite sheet, make an evenly spaced grid, frames
> ordered left to right then top to bottom, additive glow on pure black.
> First item: [paste one item from section 1].

**Meshy, for a prop**
> Stylised game prop for a night sports arena, clean bevelled shapes, glossy navy metal with gold trim and glowing cyan
> light strips. [item description]. Real-world scale in metres, pivot at floor centre, front facing +Z, under 30k
> triangles. Put every glowing part on its own material named with its colour: BC_Emission_Cyan_*, BC_Emission_Gold_*,
> BC_Emission_Flood_*. Export GLB and FBX.

**Meshy, for a fighter animation**
> Animate my rigged character [name] for a game menu: [clip name and description from 2E], [length], [looping or not].
> Keep the same skeleton and root at the feet; no root travel except where described. Exaggerated, readable,
> confident pose; a sports-entertainment showman feel.
