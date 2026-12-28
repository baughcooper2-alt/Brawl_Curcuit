# Weight and footsteps: Smash Ultimate against Brawl Circuit, 28 December 2026

What makes a step in Super Smash Bros. Ultimate feel heavy, what ours lacked, and what was changed. Smash was studied for
principles only: no picture, sound, pose or motion data of it is kept here or used in the game.

## How it was studied

- 50 full matches on YouTube (listed at the end), sampled rather than watched second by second: six overview pictures and
  about 30 to 36 frames in a row from each. Some samples fell on player cameras or menus. Two matches were looked at closely
  for dust, and a footstep comparison video for sound.
- Wiki pages on dash, walk, weight, traction, landing lag, hitlag and hitstun, and articles on hit freeze and animation.
- Our own game: scripted walk, run, stop, run back, jump and land in a real match, one picture every two frames, with the
  height of the hips and every sound logged. Darwin, Briggs, Koko, Kaiser, Cairn and Echo were filmed.

## What we found

| | Smash Ultimate | Ours before | Verdict |
|---|---|---|---|
| Dust | Solid white. Thrown points for about 4 frames, a cloud about half a body tall, small curls, gone at 20 to 25 | About half see-through, small, gone at 9 to 12 | Biggest gap you can see |
| Step sound | Each fighter has their own; walk, run and turn differ. Heavy about 150 to 270 Hz, light about 950 | 7 of 10 fighters shared one set, the same for walk and run | Biggest gap you can hear |
| Body on a step | Heavy bodies slam down and stretch out | Hips sank about a quarter of what the settings asked for | A mistake in our sums |
| Ground shake | A very heavy fighter's every step | Small, five fighters | Raised a little |
| Run cycle | 22 to 31 frames, heavy fighters 24 to 30 | 20 to 26, Darwin 17 | Fine, except perhaps Darwin |
| Run speed | 1.2 to 2.5 for most | Similar | Not a cause |
| Landing pose | Deep crouch, then a settle | Already plays on after control returns | Not a cause |

The mistake: LocomotionSettings says how far the knees give as a share of height, but the push given to the spring only
reached a quarter of it (a critically damped spring sinks push / (w e), not push / w). Darwin's "2% a step" was 0.5%.

## What changed

- **Dust** (`tools/fx/make_step_dust.py`, sheet `step-cloud`): our own drawing, thrown points, then a cloud, then curls. Up to
  24 frames on dashes, stops, landings and jumps, smaller and quicker on each running step. Its size follows height and
  `stepDust`. The large clouds are drawn behind the fighters so they never hide one.
- **Step sounds** (`tools/sounds/make_step_sounds.py`, `sounds/step`): 120 sounds, a walk, run and turn set for each of the ten
  fighters, with the floor's own sound quietly on top. Stopping, turning and landing play them too. Made from scratch;
  Briggs, Finn and Cairn build on the steps they had.
- **Body**: the spring now reaches the depth the settings ask for, and the settings were set again to suit. Walking gives a little too.
- **Shake**: stronger for Darwin, Briggs and Cairn, a little for Scourge and Finn, none with Reduced Motion on.

No rule, speed, hitbox or animation clip was changed.

## Checks

- Every rules test passes.
- Loudness and tone of the steps as mixed in a match (median): Darwin 190 to 154 Hz and about 1.8 times louder; Briggs 108 to
  126 Hz, 1.2 times; Echo 255 to 550 Hz, 1.3 times. A Darwin running step is about half as loud as a hit's thump.
- Hips at the bottom of a landing: Darwin 4.5 to about 3.7 units, Briggs 4.0 to 3.5 (standing about 6.5).
- Foot slide while running stays 0 to 3% for all ten.
- **One thing got worse:** Briggs' feet slide more while he brakes (13% to 60% of the stop, about half his height long). He is
  skidding with dust at that moment, but look at it.
- Not checked: nobody has listened to it in play or felt it on a controller.

## Follow-up, same day

- **Braking.** The cause was a fully stretched back leg that was not allowed to lift while the other foot was in the air, so it was
  dragged. It now lets go, peels off where it stood and takes one whole step (`peel` in `FighterView.Steps.cs`). Floor dragged by a foot
  that is down, in game units over the test's stops and running turns, before to after: Briggs 2.6 to 0.7 and 1.2 to 0.5, Darwin 5.0 to
  1.4 and 3.5 to 2.4, Finn 3.5 to 0.5, Grudge 2.1 to 0.6, Kaiser 1.7 to 0.4, Koko 1.5 to 0.1. Cairn's stop went from 0.9 to 1.5, his turn
  from 1.7 to 1.1. At 30 fps Darwin's running turn went from 2.5 to 4.3. At 144 fps Briggs went from 8.8 to 1.0.
- **Bigger runs.** Briggs (deeper lean, more bob, crate rocks, claws haul), Cairn (longer reach, bigger arm swing), Darwin (deeper tuck, longer
  flight). Speeds, hitboxes and cycle lengths are the same. Feet stay planted (0 to 2% of the run at 60 fps).
- **Darwin's hands** have their own sound, `step/darwin_hand_1` to `_4`, and a little dust. The second fist of a pair is quieter.
- **Lower walking steps** for bigger fighters, asked for by the owner. Mixed with the stone floor: Darwin 174 to 120 Hz, Briggs 140 to 103,
  Scourge 186 to 121, Cairn 130 to 94, Kaiser 197 to 154, Grudge 185 to 142, Finn 323 to 192. Koko, Kroakus and Echo are unchanged. Runs
  and turns are unchanged.
- Seen before this too: Echo's back foot keeps lifting while he stands still after a stop. Not fixed.

## Next, if wanted

1. Darwin's run cycle at 24 frames instead of 17, in line with heavy Smash fighters. His speed was kept as asked.
2. Bigger poses in the heavy runs. Done, see the follow-up.
3. A sound for Darwin's hands in his gallop. Done, see the follow-up.

## Sources

ssbwiki.com: Dash, Walk, Weight, Traction, Landing lag, Hitlag, Hitstun. gonintendo.com/contents/13581 and /25030.
sourcegaming.info (hit stop column), nintendowire.com (hit stop), destructoid.com (Mega Man's run).
Footstep and movement videos: youtube A6LdW9bf3xM, u4uZjOf_SV8.

Matches (YouTube ids): V4Qe9f5O-5o, 3xkVp3ffFGw, x7Ls3vkli7U, KesM9Skbdi0, TnaWdkiBKhs, DPIA2Sup5Gc, Oxvq6nRPr7k,
yp3eXUr_UC4, tLRozB4jaGY, DHomflJIMSs, eWEGK5dqXcM, q0UHkIAHqDs, vW4YCXVHnS8, 8ypzF7WS_eo, VFh7lRAPkfs, XK3vXiW5Z8o,
zD3_xVFlrEw, D9KDl1-mtXI, J7FexpnBoks, 8B9SRUjcAf4, 7IAzK6kOtcg, S9FkimYYbRo, Zeskg4j8R0c, WhbnQ2I21_c, O3AgjBNaaUo,
LcwYv327ejo, 5K5tDjTdsFE, 3fXHC0Z48I0, aUHQzRwmyNc, 1_oUZf3pk4M, cbQ9do7St_A, 0mb-xBbNzcs, eAO5F3Fzp8k, _eRXU0og1fA,
_YQc5hHKggs, vupTY12YN80, WtmevVS_EsM, -Rf7srs_7e4, EeZP2Z7A_oI, hI9gPuGN07c, 68hvE8okWQs, 4oNXxkZuqxQ, DbEyNA6SzoA,
1SPa-D__f2E, 6QZp7nrGblc, vAXE1dwc5ds, Rc0y5b3o0qo, t4n0cEdUutI, xLKuCexxlv0, gMR3ja05Q6c.
