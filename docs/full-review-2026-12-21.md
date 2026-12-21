# Brawl Circuit: full play-through review (2026-12-21)

How this review was done: Claude played the build in the Unity editor (Play Mode, Full HD Game view). It went through the title, home, Customize (Genetics Lab room), fighter select, a 3-stock match on Proving Grounds (Darwin vs Koko CPU), results, stats, and Training (Dummy Mode). Input was keyboard layout A. Code and data were read afterwards to confirm the causes. Each finding below says whether it was **seen** in play or **inferred** from code.

Priority key: **P0** broken or blocks testing · **P1** big feel/look win · **P2** polish.

---

## 1. Bugs found (fix first)

| # | Pri | What | Where / cause |
|---|-----|------|---------------|
| B1 | P0 | **Enter on the BRAWL card opened Customize, not Brawl.** Keyboard focus on the Play sub-screen is out of step with the highlighted card. Mouse click on LOCAL MATCH works. (seen) | GameUI.Hub.cs: keyboard focus index on the Play / mode-card screen. |
| B2 | P0 | **Missing files spam the console.** `models/props/omnicage.glb` (title screen) and `sounds/ui/uiswitch13.wav` (menu) are not found. (seen) | An entrance actor and an Sfx name point at files that were never shipped or were renamed. Either ship them or drop the references. |
| B3 | P1 | **Home screen shows no featured fighter at first.** Four empty pedestals until you come back from another tab; then Koko appears. (seen) | Hub home pedestal fighter is not spawned on the first visit. |
| B4 | P1 | **Title screen: Koko stands off his pedestal; the centre pedestal is empty.** (seen) | Title pedestal positions vs fighter spawn points. |
| B5 | P1 | **Customize: the fighter starts facing away from the camera.** Q/E turning works. The `<` `>` arrows did not switch fighter on click or Enter. (seen) | Room spawn yaw; fighter switcher input in Customize. |
| B6 | P1 | **Prompts show controller glyphs (A / B / LB / RB) while playing on keyboard.** Fighter select later switched to ENTER / ESC, so the glyph swap exists but isn't used everywhere. (seen) | Use the same device-aware glyph helper on Home, Customize, results and stats. |
| B7 | P2 | The C-stick arrow keys do nothing for the default keyboard player (control kind `kbA`, not `kbA+c`). Keyboard players have no smash-attack input other than tilt + attack. (seen + code) | GameLoop.Poll. Turn the C-stick on by default for keyboard A, or add a "smash" key. |
| B8 | P2 | The results stats screen shows `Falls -3`, `Self-destructs -1` and `Total -4`. Negative "Falls" reads oddly; show falls as a positive count. (seen) | Stats card formatting. |

## 2. Movement and feel (the main ask)

What it feels like now (seen): run and dash start fast, and dash-dance turnarounds are snappy. FLOW is doing its job on the ground. Short hop is short and quick. The problems are in **reach**, **readability** and **air game**:

1. **Hitboxes don't match what you see (P1).** Darwin's jab whiffed three times while the two models looked like they were touching. It only connected once Darwin was walked into Koko. Jab1 is `x 8.75, r 5`, so its reach is about 13.75 units, and Darwin's arm visibly goes past that. Smash Ultimate's hitboxes run slightly **larger** than the limb ("generous" disjoint), so hits land when they look like they should.
   - Fix: run a pass over every ground normal and aerial. Push each hitbox's `x` out to the fist or foot at the active frame, and add about 10–15% radius. The Frame Lab (training stage) can overlay hitboxes; check each move there.
   - Also check the hurtboxes. If Koko's hurtbox is narrower than his body, attacks will whiff on his silhouette.
2. **Hit feel is thin (P1).** The special shot gave a hit, but there was little visible freeze or shake on contact. FLOW sets `HITLAG_BASE 6, HITLAG_PER_DMG 0.65`, which is roughly Smash 4 levels. Ultimate gives about 15 frames of hitlag for a 15% hit. MultiVersus also uses big freezes on heavies.
   - Fix: scale hitlag up for hits of 10% or more (for example base 4, per-dmg 0.9, max 25). Add a camera punch-in on smash-level hits; `punchInShare` already exists. Make sure the hit spark uses the 60 fps FX pack.
3. **Air game is too short and has too few options (P1).** MultiVersus's smoothness comes mostly from the air: **two air jumps and two air dodges for everyone, and dodges cancel into jump or attack**. That keeps players flowing instead of committing. Ultimate gives one directional air dodge with recovery.
   - Proposed FLOW-only changes:
     - allow 2 air dodges per airtime (refresh on landing or on getting hit);
     - allow a jump or an aerial to cancel an air dodge after about 8 frames;
     - add about 10% more short-hop height so a short-hop aerial fits comfortably.
   - Keep Smash's hitbox quality (exact frame data, angles, knockback growth) unchanged. This mix gives MultiVersus's freedom with Smash's precision.
4. **Dodge as the "smooth" button (P2).** Add a ground dodge (roll) that can cancel into a jump in FLOW (MultiVersus "dodge jump"). Optionally add a dodge meter or the existing `DODGE_STALE_*` rules so it can't be spammed.
5. **Readability of motion (P2).** At the current camera distance the run, lean and turn animations are hard to read. See camera, section 3.

## 3. Camera (P1)

Seen: fighters fill only about 12–15% of the screen height in a 1v1. Smash Ultimate frames a close 1v1 at roughly 20–25%. So the animation work, the motion lean and the hit sparks are mostly lost.

- `CameraSettings`: lower `minDistance` from 165 to about 125, cut `paddingX` from 22 to about 14, and check `stageBoundsMargin` (100), which keeps pulling out to show the whole stage.
- Pull out only when players separate or someone is launched (`fastLaunch` already exists).

## 4. Graphics and art style

What works (seen): the menu art direction is strong. The Customize room is lovely, the illustrated VS screen is great, and the results podium and cards look like a shipping game. The 2D key art (VS splash, mode cards) sets a clear, glossy, Saturday-morning style.

The gap is that **the 3D match does not look like the 2D art**:

| # | Pri | Issue | Fix |
|---|-----|-------|-----|
| G1 | P1 | **No contact shadow under fighters** on Proving Grounds and in the hub. The fighters float. The SceneryLit shader does take shadows, so the sun's shadow distance or angle at match camera distance is likely too short. | Add a soft blob shadow decal under each fighter (cheap, always readable, Smash and MultiVersus both do it). Also raise the sun's shadow distance for matches. |
| G2 | P1 | **Lighting is flat and dark.** Brown fighters on a navy deck have low contrast. There is no rim light. | Add a cool rim or back light (cyan, matching the brand) on fighters only, plus a warm key light. Lift the deck one or two shades lighter. A slight fresnel rim in the fighter shader gives the "toy-like" pop of the 2D art. |
| G3 | P1 | **The fighter shading doesn't match the 2D art.** The key art is soft cel-shaded with clean outlines; the 3D models are plain lit. | Try a two-band toon ramp plus a thin inverted-hull outline on fighters (both cheap). This one change brings the match closest to the key art. |
| G4 | P2 | **Proving Grounds is a placeholder.** That is fine for testing feel, but it is very dark and the glow strips are the only detail. A yellow line runs across the whole background at mid-height and reads like a UI line. | For testing, lighten the deck and add a faint grid (helps judge spacing and speed). Remove or lower the gold line. |
| G5 | P2 | **The match HUD style changes between modes.** The Training HUD uses the "CAGE" banner and metal frames; the regular match HUD uses flat red/blue panels and a "BRAWL CIRCUIT" banner. | Pick one. The flat panels match the menus better. |
| G6 | P2 | The title-screen orange arch is cut off at the left edge, and "PRESS (A) TO ENTER" is low-contrast grey. | Frame the arch fully or crop it on purpose; make the prompt white with a pulse. |
| G7 | P2 | Hub fighters stand on pedestals with no shadow or ground glow. | The same blob shadow (G1) and a pedestal rim light. |

## 5. Suggested order of work

1. B1, B2, B3 (menu bugs, quick).
2. Hitbox reach pass on Darwin and Koko in the Frame Lab (section 2.1). This is the biggest "feels wrong" item.
3. Camera tighten (section 3) and blob shadows (G1). Cheap, and they make every later change visible.
4. FLOW air dodges and dodge-cancel (2.3), then hitlag and punch-in (2.2). Play-test after each one.
5. Toon ramp, outline and rim light test on one fighter (G2, G3). Compare side by side with the VS splash art.
6. The rest of the P2 items.

## 6. Not covered

- Online, two local human players, controller input (no pad was used), and the other hidden stages.
- Long combos and edge-guarding. The computer-use tool can't press two keys at once, so there were no tilt + attack, smash or directional aerial inputs.
- Frame-time profiling. The build ran smoothly to the eye in the editor but was not measured.

## Reference notes

- MultiVersus: every fighter has two air jumps and two air dodges. Dodges cancel into jumps or attacks. A dodge meter limits spamming. Patch 1.3.0 raised air movement on purpose "to improve feel".
- Smash Ultimate: hitlag is much longer than in earlier games (about 15 frames for a 15% hit, versus 8–9 in Melee, Brawl and Smash 4). Hitboxes are slightly generous next to the visuals.

## Fix pass (2026-12-21, uncommitted, not yet play-tested in Unity)

- **Menu:** B1 (a mouse-clicked nav tab no longer becomes a screen's remembered focus; the first direction or confirm focuses the first item), B2 (missing UI sounds remapped to the shipped ui/* set; prop models the build doesn't ship are skipped instead of logging load errors), Wide-shot podiums now show two roster fighters, B5 (fighter switcher reacts to confirm and clicks; starting turn `CustFaceYaw` needs a look), B6 (glyphs follow the last device used: keyboard shows ENTER / ESC / ARROWS), B8 (results total no longer counts an SD twice).
- **Hitboxes:** Darwin and Koko boxes fitted to the models' measured reach at each strike frame (backups in the session scratchpad). Koko jab 7.4 to 15.3, fsmash 8.0 to 16.1; Darwin dash attack 7.4 to 16.4.
- **Camera:** padding 22 to 16, minimum box (100, 58) to (84, 48), minimum distance 165 to 135.
- **Shadows (G1):** a soft contact disc under each fighter (Runtime/View/ContactShadows.cs plus Resources/BrawlCircuit/ContactShadow.shader). It sits on the floor or platform below, and shrinks and fades with height.
- **FLOW:** two air dodges, a jump or aerial cancels an air dodge from frame 8 once its invincibility ends, a jump out of a roll from frame 10, short hop 1.15 to 1.25, hitlag base 6 to 4 and per damage 0.65 to 0.9 (max 25). The camera punch now starts at strength 0.55 (was 0.75) and zooms 0.07 (was 0.05). New Mech fields: AIR_DODGES, AIRDODGE_CANCEL, ROLL_JUMP_CANCEL. Other presets are unchanged.
- **Look (G2, G3, G4):** Proving Grounds has a lighting block: a warm key, a cool fill, and a cyan rim at strength 1.1. The deck and platforms are lighter, the deck has a faint 20-unit grid, and the gold band at fighter height is gone. Painted fighters get a firmer light step (soft 0.42 to 0.24) and rim 0.45 to 0.8. No ink outline: it traced every fur clump.
- **HUD (G5):** with RANDOM, training keeps the last match's look (or BCSN) instead of rolling its own.
- **Title (G6):** the prompt plate is near-solid and the text whiter with a softer pulse.
- **Still open:** B4 (title Koko off his pedestal), B7 (arrow-key C-stick), the title arch crop, hub podium shadows (G7). The first three need a look in Unity.
- Compile check clean; sim tests ALL PASSED.
