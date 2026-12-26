# Grudge: moveset

Badger berserker. Her own damage percent is her power meter, and every move below is scaled by its tier:

| Tier | Her percent | Damage |
|---|---|---|
| Scrappy | 0-49 | x1 |
| Riled | 50-99 | x1.15 |
| Unhinged | 100+ | x1.30 (at 150+ her smashes have super armor) |

The announcer calls each tier as she reaches it, her claws glow brighter, and three pips by her damage show it. Weight 97.

Numbers live in `tools/fighters/grudge/moves.py`, which writes `data/characters/grudge.json`: edit there, run it, then
`dotnet run -c Release --project SimTests -- --only=grudge`. Damage below is the Scrappy figure (1v1 matches add the game's
x1.2). Hits are the first active frame.

| Move | Damage | Hits | Notes |
|---|---|---|---|
| Jab 1 / 2 | 2 / 2 | 3 / 4 | left swipe, right swipe, straight into the rapid jab |
| Rapid jab | 0.7 a hit | 4 | the finisher is a double uppercut |
| Dash attack | 8.5, late 5.5 | 7 | headfirst tackle |
| Forward tilt | 8.5 tip, 7.5 | 8 | backhand rake |
| Up tilt | 5.5, then 6.5 | 5 | upward clap |
| Down tilt | 5 | 5 | pops them up a little |
| Forward smash | 15.5 tip, 14 | 18 | two-claw slam |
| Up smash | 14 | 13 | overhead arc |
| Down smash | 12.5 | 9 | both sides |
| Neutral air | 8, late 5 | 5 | spiky ball |
| Forward air | 11 | 10 | |
| Back air | 12.5 | 11 | the far claw swings her round, full 360 |
| Up air | 6-7 | 5 | arc over her head |
| Down air | 13 spike, 9-10 | 15 | 30 frames of landing lag: her claws stick in |
| Grab / dash / pivot | - | 6 / 9 / 9 | pummel 1.3 |
| Throws F / B / U / D | 7.5 / 10 / 7.5 / 3 + stomps | | down throw sets up a follow-up |
| Get-up up / down / trip | 6.5 / 6.5 / 5 | 13 / 14 / 10 | both sides |
| Ledge attack | 8.5 | 22 | |
| Neutral special | heals 5% | | honey: 34 of 100 a lick, refills slowly, faster while swirled (hold) |
| Side special, close | 7 | 24 | pink lightning, they kneel, stunned |
| Side special, far | 13 | 28 + 7 | claws the ground and lunges |
| Up special | 6 + 4 | 9 | corkscrew; into a wall or ceiling it becomes Claw Climb (150 frames) |
| Down special | - | | Shrug It Off: tanks one hit at half damage; unused for 300 frames, 8 tired frames |
| Super 1 | - | | Bad Attitude: Unhinged for 8 s |
| Super 2 | 6 + 1.4 a sting | 26 | Bee Swarm: about 6.5 s |
| Final Smash | 24 + 12 a lunge | | Dash Barrage: two aimed lunges |

Hit during the honey lick, she takes the damage and the honey bursts on whoever hit her: 25% slower for 6 s.

## Good to know

- The supers need the Surge Meter on and METER MODE: SUPERS (both on by default): right trigger + A plays the best one filled.
- Dash Barrage: the first perch is on the left of the stage (the bar turns from 30 to 230 degrees, 0 being straight up,
  clockwise), the second is the mirror image on the right. She never lunges past the blast zones.
- Her rules are in `Sim/Engine/Grudge.cs`, her effects in `Runtime/View/EffectsView.Grudge.cs` and `FighterView.Grudge.cs`.
- Her sounds are synthesised (`sounds.py`); her announcer lines and chant are macOS speech. Menu art is rendered from the
  model (`art.py`). All are placeholders: replace any file with one of the same name.
