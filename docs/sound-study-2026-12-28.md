# Sound study: 30 minutes of our matches beside Smash Ultimate (2026-12-28)

17 computer matches (11 one-on-ones, 3 team battles, 3 free-for-alls; every fighter, every stage), 25 minutes of fighting, with
the finished mix and every sound recorded. Then 5 minutes more with the music off, to hear the effects alone. Smash Ultimate:
five level 9 computer matches without commentary, one channel, about 7 minutes in all, measured from the video as it played
(nothing saved). A video's own processing blurs small differences, so only the big ones are used here.

## Measured side by side

Levels are against each game's own average, in dB.

| | Ours | Smash Ultimate |
|---|---|---|
| Width (sides against the middle) | -15 (effects alone -15 to -25) | -5 |
| Deep rumble, under 60 Hz | -7 | -15 |
| Low body, 120 to 250 Hz | -9.5 | -6.6 |
| Clarity, 2 to 16 kHz | 1.5 to 3 lower | |
| The quiet moments (lowest 5%) | -11 | -6 |
| Sudden jumps in loudness, a minute | 89 | 25 |

Ours alone: -19.4 to -23.8 LUFS from match to match, highest peak -1.8 dB, no clipping. About 850 to 1,150 sounds start each minute.
38% of them are footsteps (two sounds a step). Voices: about 110 a minute in all, 31 to 46 for each fighter; 39 to 59% repeat
a recording heard in the last 8 seconds.

## What Smash does (from the pages read)

- The crowd chants every fighter's name, cheers and gasps at big moments.
- The announcer says GO!, the names, eliminations and the winner, and is otherwise quiet.
- A finishing hit has a sound of its own, always the same. Almost every fighter has a KO cry, most have two, one of them rare.
- Every stage has its own pool of songs; the player sets how often each comes up, or picks one before the match.
- Sound settings can differ for TV, handheld and headphones, with an equaliser. There is a sound test.
- Sakurai: a hit needs weight, volume follows importance, and the mix is tried on cheap speakers too. Melee's sound team made
  three sizes of every fighter's effects.

Sources: ssbwiki.com (Crowd, Announcer, Special Zoom, KO, My Music, Sound, Taunt), sourcegaming.info 2016/05/19,
nintendowire.com 2023/01/03. Nothing was found on how often Smash fighters grunt, or on its exact hit volumes.

## Ours does need

1. **Crowd gasps never play (bug).** `CrowdAudio.OnEvents` waits for `tumble` on "hit" events; only "launch" events carry it (0 of
   1,476 hits). Six recordings are never heard. S
2. **Left and right.** No effect is ever panned (`panStereo` is not set anywhere), so all the width comes from the music. S
3. **The team winner call.** `team_red_wins`, `team_blue_wins` and the stand-in `victory` are not recorded: a team battle ends without a call. S, needs recordings
4. **Kroakus' crowd chant.** The file is `croakus_crowd_chant`, the game asks for `kroakus`: the general chant plays. S. Finn has none (needs a recording).
5. **Taunt lines.** Eight are recorded and never play: Kaiser, Grudge, Echo, Kroakus, Briggs, Finn, Scourge, Cairn. S
6. **Voices: fewer and more varied.** A grunt on nearly every move, from three recordings. Some moves silent (S), more recordings (M).
7. **Deep rumble down, body and clarity up.** Small speakers cannot play what is under 60 Hz, so that weight is lost there. S to M
8. **Steps out of the way in a busy fight.** More than a third of all sounds. Lower them when four fight. S
9. **A song for each stage, from the start of the match.** One playlist runs through everything: the song changed in mid-fight in 10 of 17 matches. M

## Ours may need

- The six announcer lines recorded and unused: comeback, close match, last chance, overtime, champion, circuit complete (S)
- KNOCKOUT! less often: it is called on every lost life (S)
- Name chants during a match, not only for the winner (S)
- Music a little steadier under the quiet moments, and dipping under a finishing hit (S)
- Launch, dodge and ledge voices, and a rare second KO cry (M, needs recordings)
- Headphones / TV / small speakers settings (M)
- A sound test screen, and song choice for each stage (M)

## Already good

Impacts layered by strength, own sounds for the moves, own steps for every fighter, a finishing-hit sound, crowd that ducks under the
announcer, five volume sliders, safe loudness and no clipping.

## The matches themselves

Nobody fell off by themselves and nothing broke. Average frame rate for a match 84 to 153 (lowest in four-player fights). 17 matches are too few to judge
balance: Darwin won 0 of 4 and Cairn 0 of 4, Briggs and Finn were left standing in 4 of 5.

## Bowser's camera

Measured on a run-by-run video of every fighter on the training stage: the floor line trembles about 1 pixel of a 1080-line picture,
without a pause, for as long as Bowser runs. Donkey Kong, King K. Rool and King Dedede: none. No page read describes it.

Ours was one thump a step for Darwin, Briggs, Cairn (and less for Scourge and Finn): up to 5 pixels for Briggs, 3 to 4 for Cairn, still
between steps. Now a steady rumble of about 1 pixel fills the gaps for Briggs and Cairn (`runRumble` in LocomotionSettings), the same
size however far out the camera is, off with Reduced Motion.
