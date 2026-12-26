# Kaiser: moveset

K9 soldier, two modes. His normals are the same in both; movement and the neutral / side specials change in Recon Mode, and
any hit on a **Marked** opponent does x1.15 damage and x1.12 knockback. Weight 102.

Numbers live in `tools/fighters/kaiser/moves.py`, which writes `data/characters/kaiser.json`: edit there, run it, then
`dotnet run -c Release --project SimTests -- --only=kaiser`. Damage below is the base figure (1v1 matches add the game's x1.2,
except where marked exact). Hits are the first active frame.

| Move | Damage | Hits | Notes |
|---|---|---|---|
| Jab 1 / 2 / 3 | 2.5 / 3 / 5 | 4 / 5 / 7 | left, right cross, bite that pushes away; no rapid jab |
| Dash attack | 9, late 6 | 8 | pops them up |
| Forward tilt | 10 tip, 8 | 9 | baton thrust, long reach |
| Up tilt | 7 | 6 | front to back |
| Down tilt | 6 | 6 | trips |
| Forward smash | 17 tip, 15 | 17 | full charge crackles: electric, longer stun |
| Up smash | 15 | flashbang | thrown on 13, bursts overhead |
| Down smash | 14, last 10 | 10 / 14 / 19 | front, back, front |
| Neutral air | 9, late 6 | 6 | all round him |
| Forward air | 13 | 11 | strong sideways |
| Back air | 14 | 10 | main aerial KO |
| Up air | 7.5 | 6 | juggles |
| Down air | 14, late 9 | 15 | spikes on 15-17 |
| Grab / dash / pivot | - | 7 / 10 / 10 | pummel 1.4 |
| Throws F / B / U / D | 8 / 10 / 7 / 5 | | down throw sets up an aerial |
| Get-up up / down / trip | 7 / 7 / 5 | 15 / 14 / 11 | both sides |
| Ledge attack | 9 | 22 | |
| Neutral special | 4 / Recon 0 | 12 | Bark Command interrupts / Laser Mark |
| Side special | 11 / Recon 12 | 12 | K9 Takedown / Breach Charge (press again to detonate) |
| Up special | 6 | | Rappel Line; reels to ledges |
| Down special | - | | Goggles: switches mode, with a moment of armour |
| Super 1 | - | | Recon Drone: 8 s, Marks everyone |
| Super 2 | 5 exact | every 4 s | Armed Drone: 12 s, Marks, stuns, no knockback to speak of |
| Final Smash | 18 + 14 | 14 | Breach and Clear (`breach.py` writes its scene) |

Movement: first dash 2.05 (fastest on the roster), run 1.78. Recon: walk x0.72, dash and run x0.85, crawl x0.8. His crawl
lowers him to 42% of his height.

## Good to know

- The supers need the Surge Meter on and METER MODE: SUPERS (both on by default): right trigger + A plays the best one filled.
- No fighter can camouflage yet. The drone's Mark shows on everyone; a future camouflage should drop while `markTimer > 0`.
- Sounds are synthesised (`sounds.py`), and the announcer, the chant and "Good boy." are macOS speech: placeholders for
  recordings. Menu art is rendered from the model (`art.py`). Replace any file with one of the same name.
