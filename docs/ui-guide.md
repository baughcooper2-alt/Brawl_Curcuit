# UI guide

How Brawl Circuit's interface looks, how it is built, and how to check it. Read before any menu or HUD work.

## The look

Sports broadcast. Slanted plates (tops lean right), white extra-bold italic type, gold for the one thing to do next, the
fighters breaking out of their frames.

- **Gold** `#FFC629`: the main action, the page you are on, whatever has focus. **Navy** `#081A33` plates with a **cyan**
  `#28E0F6` line for everything else. Dark ink `#0B1830` on gold, white on navy.
- One hero per screen. On HOME it is PLAY.
- No taglines or subheadings. Say it once: a name, a number, a state.
- Type is Barlow Condensed (extra-bold italic; semi-bold for body), 18 px or larger on the 1920 x 1080 canvas.
- Colour is never the only sign: focus also lifts, lights an edge or adds a bar; a lost stock is hollow as well as grey.

## The match broadcast

`Runtime/UI/GameUI.HubHud.cs`, after the owner's three boards of 2026-12-23. Chosen in SETTINGS > GRAPHICS > MATCH HUD.

| Network | Plate | Accent | Surge bars | Gauges |
|---|---|---|---|---|
| BCSN | navy, thin cyan line | cyan | gold, with the word SURGE | filled chips |
| CAGE | black, worn steel rails, red corners | red | red; gold edge when full | slanted outlined chips |
| WAC | indigo, rounded, lavender line | lavender | lavender | filled chips |
| PLAIN | near-black, grey line | grey | white | filled chips |

Every panel reads left to right: stripe and portrait, name / damage / stocks, the fighter's own gauges, Surge (PWR 1, PWR 2,
ULT; gold and glowing when all three are full). One on one uses wide panels, three or four players and 2 vs 2 slim ones; with the
Surge Meter off in the rules both have shorter versions. The small tab over a panel (P1, CPU, a name tag) is the player.

Gauges come from the live match (`KitStateRow`):

- Grudge: SCRAPPY / RILED / UNHINGED, honey (lit when there is enough for one use), armour.
- Kaiser: recon, a marked opponent, the drone and its seconds left.
- Koko: where his blasters are (ARMS or HANDS).
- Echo: his sonar disc, lit while it is out.
- Darwin: charged gauntlet punches left, Eureka stacks.
- Kroakus: his crescent (READY, OUT, RETURNING) and his chain (READY, ATTACHED, RETRACTING).
- Tuga (id `cairn`): his crystal bar, cut in thirds (a shard takes up to one), with what was just spent paling away; its icon greys while it has
  stopped growing. In Full Plating a shield and its seconds.
- Kurenai: her spirit fire's seconds while it burns (Power 2).
- Maverick: his rack, four bombs. A spent one is dark, and the next one coming back fills with honey from the bottom.
- Morana: her tank (a bar: nothing refills it until her next life), the resin globs left, her gas mask (OFF once it has flown off).

A new fighter needs a stripe and dot colour (`FighterMarks`), a row in `KitStateRow` and `HasKitState`, and a face cut in
`tools/ui/broadcast_art.py` (`FACE`). For their ultimate, a line in `FloodFace` (`GameUI.Flood.cs`): where their head is in their portrait. Without them it still works, with its player's colour and plain portrait.

### An ultimate on the panel

`GameUI.Flood.cs` (the owner's pick, 2026-12-28). It happens on the fighter's own panel and nowhere else: no band across the
screen, no black bars (cutscenes too), no announcer. The three bars burst, their light sweeps the panel right to left in the
fighter's colour, they lean out over its top edge and the name lands; about two seconds on, the light goes back and the panel
returns. Damage and stocks are hidden meanwhile, the other panels dim. A KO ends it early, a cutscene ends it at once. Reduced
motion: a plain fade. Its art is white and tinted live (`broadcast_art.py --only=flood`).
Check it with `UI Shots -ultOnly` (`-fighters kaiser,echo` for some of them).

## The menus

- `GameUI.Hub.cs`: screens, focus, input, screen changes, footer. `GameUI.Lobby.cs`: the title.
  `GameUI.Custom.cs`: CUSTOMIZE.
  `GameUI.Home.cs`: HOME and the strip of pages along the top. LB / RB go through its pages (`NavBumpers`, `GameUI.Lobby.cs`). `GameUI.HubPages.cs`: PLAY, ONLINE, GAME MODES. `GameUI.PausePages.cs`: the pause menu's MOVES and CONTROLS.
  `GameUI.Pause.cs`: the pause menu and its parts (buttons, steppers, 5% sliders). `GameUI.Training.cs`: training's; game speed, your own damage and the testing tools are under its ADVANCED.
  `GameUI.Prompts.cs`: button prompts. Always ask it (`RoleKey`, `KeyLine`) for the button that does a thing, never write "A" or "B".
  `GameUI.Settings.cs`: SETTINGS, and the tab strip and rows other pages share. `GameUI.StatsPage.cs`: STATS. `GameUI.Controls.cs`: button mapping.
  `GameUI.HubSelect.cs`: what the character select does; `GameUI.PickLook.cs`: how it looks. `View/MenuWorld.cs`: the 3D arena behind them and its camera per screen
  (its models are built in code: `tools/stages/menu/README.md`; its light is `data/menu_arena.json`).
- The menus' look (the owner's two boards, approved 2026-12-31) is in two files. Use their parts, never new plates:
  - `GameUI.Slab.cs`: the colours (`MNavy`, `MLine`, `MGold`...), `Slab` with a `Look` (one plate, one shader: `MenuSlab.shader`) and what is
    made of it: `NavyPlate`, `GoldFrame`, `Brackets`, `Chevrons` (the arrows beside the selected button), `Ribbon` (IN USE, SOON),
    `ActionPlate` (APPLY, START), `TabLights` and `TabFoot` (the open tab's bars: blue, never red).
  - `GameUI.SideBars.cs`: the side panels with their slanted gold edges, and the bars that drift up and down them. A new screen needs a line in `SideFor`.
  - Selected gold swells softly (`GoldPulse`); arrows sway (`Sway`).
  - Pages swipe on: `var m = SwipeOn(side, order, underTabs); ... SwipeEnd(m);` round each button, faster and faster, then a soft landing.
    The mouse and the focus work at once, while they still move.
- Everything is drawn in code with Unity's IMGUI on a 1920 x 1080 canvas (`HubCanvas`). Stay with it; do not add a second UI system.
- `HubItem(id, rect)` makes a box focusable by stick, keys and mouse at once and returns true when pressed. `LFocusAmt(id)` is its
  eased focus, `HubSquish(id)` its press. `Slant` and `Skewed` draw slanted shapes, `FitText` shrinks type to its box.
- Character select, who stands where: the roster is always in the middle, P1 left of it, P2 (or the computer) right. A third and a
  fourth player stand further out, P3 beside P1 and P4 beside P2 (`SeatSide`, `SeatPanel`): nobody already there moves over, the camera
  pulls back until the new platforms are in (`MenuWorld`: `Shot.Four`, `Added`) and the roster and cards make room in step (`PickRoom`).
- Character select, the roster: one honeycomb, cells sharing whole edges (columns of 3, 2, 3, 2, 3, 2; `PickFlow.CellX/CellY`), a face filling each steel
  frame. A hexagon lights in the colour of the player on it, rings nest when players share one, the tag on its foot says who and an arrow
  bobs over it while they choose. `ColorLook` is the plate in a player's or a state's own colour; gold stays for what is theirs to do. CUSTOMIZE
  uses the same cells in three columns. A new fighter needs a line in `HEX_CAST` (`tools/ui/broadcast_art.py`: where the face is, how much
  shows); without one their plain portrait is used. Fourteen of its fifteen cells are taken (Morana's is the first of the
  sixth column, the last stands locked): a sixteenth fighter needs a bigger honeycomb, and CUSTOMIZE has room for fifteen too.
- Rules (`GameUI.RulesPanel.cs`): on the character select, once everyone is ready, the stage card's RULES (RB / R) opens them;
  ONLINE > RULES has the same rows for `RulePresets.Online`, kept apart from the local sets: a room's owner plays by them. A new rule goes in
  `RuleRows` once and shows in both.
- ONLINE (`GameUI.Online.cs`): FIND MATCH, ROOMS, LEADERBOARD, RULES; in a room the page is the room, without the strip of pages. How online
  play works and what it needs: `docs/ONLINE.md`.
- STORY (`GameUI.Story.cs`): the circuit's map, the talk over the arena, the fight. Every line of it is in `data/story.json`,
  and all of them are a draft: the tile says SOON until `StoryReady` (`GameUI.HubPages.cs`) is true. ARCADE and
  HOME-RUN: `GameUI.Arcade.cs`. ITEMS and replays have rows on the rules panel and STATS.
- VS screen (`GameUI.HubVs.cs`): `ui/kit/vs/panel.png` is grey and tinted per player. Fighter pictures (`characters/<id>-vs.png`,
  `-full.png`) must all face right; the code turns the ones on the right side.
- CUSTOMIZE > INFO (`GameUI.FighterInfo.cs`): the character select's bars, then the fighter's country, bio and quote from
  `data/fighter_info.json`; what is empty there reads [Coming soon...].
- SOCIAL (`GameUI.Profile.cs`): the player's banner, icon and title. It opens from the player's card at the end of the top strip.
- CUSTOMIZE > KO (`GameUI.CustomKo.cs`): the effect a fighter knocks others out with, saved for each fighter. Their own runs across the top,
  the standard ones sit under it. The focused one plays past the fighter by the match's own code (`KoShow.cs`); locked ones can be
  watched but not picked. Names, colours and the mastery level each opens at are one table, `View/KoStyles.cs`; the shapes are
  `KoBurst3D*.cs`. A new fighter needs a line in that table and a burst of their own (`KoStyleChecks` fails without).
- CUSTOMIZE shows a tab only when there is something in it: COLORS appears by itself once a fighter's model lists skins.
- Victory and results: `GameUI.Results.cs` is what they do, `GameUI.ResultsLook.cs` how they look. The call along the bottom, a card per
  player with their live fighter (`ResultsStage.cardTex`), then those cards heading the stats table, the best of a row on gold.
  Lettering on a player's colour goes through `ResInk` (dark on yellow).
- Timing: focus 120 ms, press 80 ms down and 130 ms back, screens 300 ms, each button's swipe 460 ms (35 ms after the one before). Motion never holds back input.
- `LCalm` is the player's reduced-motion setting: no slides, swipes, glints, pulses, sways, moving side bars or jolts when it is on.
- Sounds: `HubSfx("menu_move" / "menu_select" / "menu_back")`.

## The art

`python -I tools/ui/broadcast_art.py` redraws the panels, clocks, tags, faces, icons (`ui/kit/broadcast/v5`) and HOME's tiles
(`ui/kit/home`) and the character select's hexagons (`ui/kit/pick`) at twice their size; `--only=match`, `home`, `pick` or `vs` draws one set. Change the script, not the pictures. Anything that changes in play is drawn live, never
baked in.

## Checking

- In Unity: **Brawl Circuit > UI Shots (Menu + Broadcast)** plays the game and saves pictures of the title, HOME with each
  button focused, and the bars on every network with two to four players, teams and training, to `Captures/UIShots`.
  From a command line: `-executeMethod BrawlCircuit.EditorTools.UIShots.Run`, plus `-homeOnly` for the menu alone or `-resultsOnly` for
  the victory, placings and stats (two players, four, teams, and nobody winning), `-customOnly` for CUSTOMIZE and SOCIAL, `-koOnly` for every KO effect in CUSTOMIZE and in real knockouts, `-pagesOnly` for SETTINGS and STATS, `-modesOnly` for PLAY, ONLINE, GAME MODES and button mapping, `-pauseOnly` for the pause menu, `-trainOnly` for training's pause menu, or `-rulesOnly` for the rules. Also `-arcadeOnly`, `-homerunOnly`, `-storyOnly`, `-itemsOnly`, `-replaysOnly`, `-teamsOnly`, `-lessonOnly`, `-onlineOnly` (every online screen and real matches
  against pretend players).
- **UI Check** does the same for the character select, the VS screen and a match; `-selectOnly` stops before the match, `-vsOnly` shows only the VS and loading screens.
- Look at them at full size beside the reference: text inside its plate, nothing over the fighters, focus obvious at a glance.
- Run the rule tests (`SimTests`) if any game code changed.
- Pictures cannot show how it feels: play it with a controller as well.
- The song's name shows for a few seconds at the right edge: along the bottom on menus, along the top in a match. Keep both clear.

### The Surge bar on the nameplates

- Three parts, SUPER 1 / SUPER 2 / ULT, filling left to right. The one a press would play right now has a white ring.
  Morana's is in two halves, SUPER / ULT (the owner: her super costs one bar, half of the whole meter): draw `world.BarsOf(owner)` bars, never three.
- Wide (two-player) plates also show the buttons that player would press and the move's name: grey while nothing is
  filled, white for a super, gold for the ultimate. Three- and four-player plates have room for the bars and ring only: name and
  stocks, then percent and gauges, then the bars, all beside a portrait as tall as the plate (130 high, 100 without the bars).
- The meter fills by landing hits (not for 6 seconds after spending it), a little by taking them, and slowly by itself. A
  combo break takes all of it.
- The buttons come from the player's own controller (`PadFamily`): keep that when adding a new pad type.
- Check it with `UI Shots -surgeOnly`: all four networks, and a real right trigger + A at 1, 2 and 3 bars.
