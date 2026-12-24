# Scourge: moveset

Octopus pirate. His anchor is his weight: with it (**Home**) he hits hardest of anyone on the roster and moves like it; once it is
out of his hand (**Away**) he is 20 lighter, a third faster, and all tentacles, until he gets it back.

| | Weight | Walk | Run | Air |
|---|---|---|---|---|
| Home | 118 | 0.52 | 1.25 | 1.0 |
| Away | 98 | 0.68 | 1.65 | 1.15 |

- He goes Away by missing with the cannon shot, lobbing it, planting it, dropping it in the air, or letting go at the end of a forward smash.
- He comes Home by reeling it in, hauling himself to it or walking over it. Off the stage or past the end of its chain (92 units) it comes back by itself.
- Unhurt for 10 seconds, he heals 1% a second until somebody hits him.

Numbers live in `tools/fighters/scourge/moves.py`, which writes `data/characters/scourge.json`: edit there, run it, then
`dotnet run -c Release --project SimTests -- --only=scourge`. 1v1 matches add the game's x1.2. Hits are the first active frame.
Moves come from the owner's document unless marked **ours**: those were blank in it (most are from draft 1 in `captain-octo-moveset.md`).

| Move | Home: damage | Hits | Away: damage | Hits | Notes |
|---|---|---|---|---|---|
| Jab 1 / 2 | 3 / 6 | 5 / 8 | 2.5 / 2.5 | 5 / 4 | Away goes on: jab 3 (3), rapid jab (0.6 a hit), uppercut finish (4) |
| Dash attack | 5, then 8.5 | 8, 24 | 7.5, late 5 | 7 | shoulder, then the anchor; Away a slide on his back |
| Forward tilt | 7.5 tip, 6.5 | 7 | same | | one tentacle out of the coat |
| Up tilt | 6-6.5 | 6 | same | | front to back over his head |
| Down tilt | 6 | 7 | same | | |
| Forward smash | 20 tip, 15; 14 behind | 21 | 15 tip, 13 | 16 | Home lets go of the anchor after (8 more, and he is Away) |
| Up smash | 13-18 | 17 | 14, sides 12 | 12 | all the way over; Away four tentacles burst out |
| Down smash | 16 tip, 13 | 15, 23 | 12, 10 | 10 | |
| Neutral air | 5, then 8 | 9, 19 | 8.5, late 5.5 | 7 | |
| Forward air | 15 tip, 13 | 16 | 9 tip, 8 | 8 | the end of the Home swing sends them down |
| Back air | 5 + ink 4 | 11 | same | | flintlock over his shoulder; the kick pushes him forward |
| Up air | 11 | 10 | 7 | 6 | Home slings it up and catches it |
| Down air | 14 | 14 | 1.6 a stamp, last 5 | 10 | Home drops it: Away until it is back, and its chain snapping tight pulls him down after it |
| Neutral special | 14, up to about 24 charged | 20 | reel it in, 6 on the way | 6 | cannon shot; charge up to 50 frames. Hits: it comes straight back. Misses: it lodges. Hold to reel faster |
| Side special | 12 | 24 | 9 | 10 | a lob that always lodges; Away he hauls himself to it |
| Up special | 3 + 4 | 12 | 1.5 a hit, last 4 | 6 | thrown straight up and it takes him with it; Away a burst of tentacles |
| Down special | 11 | 18 | parry | 4-24 | Home plants it, armour up to 12% on frames 5-24; Away, a caught blow brings the anchor back through them (11) |
| Grab / dash / pivot | - | 8 / 11 / 10 | same | | dash and pivot **ours**. Pummel 2.6 Home, 1.2 Away |
| Throws F / B / U | 9 / 10.5 / 7 | | F 7 | | forward **ours** |
| Down throw | 4 + 3 | | same | | up on a jet of his own ink; they are 15% slower for 7 s |
| Get-up up / down / trip | 7 / 7 / 5 | 15 / 16 / 11 | | | both sides |
| Ledge attack | 9.5 tip, 9 | 24 | 8 | 23 | |
| Super 1, ALL HANDS HEAVE **ours** | 14 | 14 | 10 | 10 | point-blank with armour; Away it tears home through whoever is in the way |
| Super 2, KEELHAUL **ours** | 24 | 14 | same | | a catch: along the deck, over his head, along it again |
| Final Smash, KRAKEN | 15 a slap | | same | | 13 seconds. He steps off the ship and what comes up has his face. Attack slaps left, right or middle; anyone in the sea is held under (7% a second) until they mash free |

Emotes: up, anchor on his shoulder into the wind; down, a boot full of seawater and whatever else was in it (a fish, a bottle or an orange); side, polishes the
anchor; left, turns the colour of the floor, except the hat.

## Good to know

- The supers need GAME RULES > METER MODE: SUPERS, with the Surge Meter on.
- His rules are in `Sim/Engine/Scourge.cs` and `Kraken.cs`, his looks in `Runtime/View/` (`FighterView.Scourge.cs`, `FighterView.Forms.cs`,
  `ProjectilesView.Scourge.cs`, `EffectsView.Scourge.cs`, `KrakenScene.cs`), his checks in `Tests/Editor/ScourgeKitChecks.cs`.
- Everything he strikes with is deep yellow: `characters.scourge` in `data/hitfx.json` (`trailOwn` keeps the shared white streaks off his trails).
- A victim held *under* him (the ink jet, Keelhaul) uses the `under` flag on that throw's hold keys, or the engine pushes them clear of his body.
- His sounds are synthesised (`sounds.py`); his announcer lines and chant are macOS speech. Menu art is rendered from the model (`art.py`).
  All are placeholders: replace any file with one of the same name.
