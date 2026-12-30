# Kurenai: motion brief

Her moves, word for word from the owner: `docs/kurenai-moveset.md`. Read the row there before keying a clip. Her look: `handoff/kurenai/kurenai-hero.webp`.
**dev** = the owner said it; **inf** = inferred here, open to correction.

## What the developers asked for
- "She's a swordsman." (dev) "The tails should kinda float behind her." (dev)
- "Quickly draws", "precise, long-reaching", "spins gracefully", "cinematic", "a dramatic moment of silence before the final explosion". (dev)

## Character
- Calm, exact, amused. She has already decided how this ends. (inf, from the picture's half smile and open hand)
- Archetype: the swordsman who draws. Departure: she is a **fox**. The still, upright swordswoman is the trick; the tails and the clones are the truth. (inf)
- Body: middling height, small waist, big head, seven tails wider than she is, a long coat. Light on wide paws.
- Attitude: fighting is a courtesy she extends to you. One cut should be enough, and she looks faintly sorry when it isn't.

## How that becomes movement
| Trait | What you see | Where |
|---|---|---|
| Exact | Almost nothing, then all of it at once: the wind-up is a hand closing on the hilt, the cut is one or two frames, the end is held still | jabs, tilts, forward smash |
| Calm | Her head stays level while everything under it moves. Eyes on you, always | walk, run, landings |
| Fox | Tails do what hands won't: they strike, throw, catch, sit under her | jab 3, back air, grabs, down emote |
| Courteous | She sheathes. The sword goes home at the end of a string, never in the middle of one | jab 3, forward throw, victories |
| Floating | The tails arrive last and never quite stop | everything |

- Leads with: the hips turn, the hilt follows, the edge last. Rhythm: still, still, cut, still.
- Weight: light (84). Sinks a little and silently; the coat and tails land after her.
- Resting line: weight on the back foot, body turned three-quarters, left hand on the sheath, right hand open and low, chin tucked.
- Trails: seven tails (bones, and the game's own swing), scarf ends, coat panels, red sash, tassel.
- Signature: the thumb pushes the guard a finger's width out of the sheath before she moves, and the click when it goes back.
- Would never: hurry, swing twice where once will do, show her back by accident, shout before a cut.

## Against the roster
Darwin: heavy knuckles; Kurenai never pushes, she passes through. Kaiser: drilled and square; she is turned and soft at the knee. Jackpot: performs to a crowd; she
performs for one person. Kroakus (the other blade): straight lines and flat holds, moves by rope; she draws from the hip in long curves and moves by vanishing. Scourge: drags iron.
Jump: she rises straight with her legs together and the tails push down like a jellyfish. Double jump: the tails sweep and turn her once. Landing: one paw, coat after.
Shield: the sheathed sword held across, both hands. Run: low, level, right hand on the hilt, tails straight out.

## Clips
| Clip | Wind-up / start | Impact / extreme | Follow-through | Source |
|---|---|---|---|---|
| Idle | hand on the sheath, the other open and low | breath in the shoulders, tails on their own time | loop | inf |
| Idle fidget | thumbs the guard out | looks along the bare inch of blade | click | inf |
| Walk | level head, heel to toe, one line | right hand swings free | loop | inf |
| Jog / run | leans in / bent low over long steps, hand on hilt, tails straight behind | | loop | inf |
| Crawl | on her toes and one hand, belly low, tails down | | loop | inf |
| Dash stop / turnaround | paws skid, coat and tails go past her | one hand out for balance | hand back to the sheath | inf |
| Jump / double jump / fall | sinks, tails up / tails sweep, one turn / arms a little out, tails high | | | inf |
| Landing / hard landing | one paw / one knee and a hand | coat settles after her | | inf |
| Shield / parry | sheath and hilt held across / one inch drawn | | click | inf |
| Shield break / dizzy | knocked upright, tails fan / leans on the sheathed sword | | | inf |
| Dodges and rolls | goes thin and sideways / low turn with the tails wrapped round | | | inf |
| Hits | head stays turned to you if it can / folded round it / spread out, tails everywhere | | | inf |
| Moves, throws, powers | as written | | | dev |

## Faces (inferred unless marked)
| When | Face |
|---|---|
| Standing | the picture's half smile, lids low (dev, the picture) |
| Attacking | mouth shut, brows down, eyes narrow |
| Smashes and big cuts | teeth show for the length of the blow |
| Charging | eyes almost closed |
| Powers and ultimate | eyes and markings glow crimson (dev); Power 2 with her eyes closed (dev), then open wide |
| Hurt | one eye shut, teeth; big hits both shut, mouth open |
| Winning / losing | eyes closed, small smile / ears down, brows up in the middle |

## Feedback
2026-12-29, the model: "she looks a little rough, the tails should kinda float behind her". The tails now leave her back on a thin stem and open in a loose fan clear of her.

2026-12-29, clothes: "make sure her clothes and tail move with the character and flow". Coat, sash, scarf and tails are loose bones. Filmed in the
game: they stream straight back in a run, swing past her on a stop, whip round on a turn, drag down on the way up and lift on the way down.

2026-12-29, found by filming her in the game and fixed:
- the red crescent's shape had a bad number at its tip and froze the game when it was thrown;
- light slashes took a magenta trail from the shared preset (her own white one is now set on each move);
- her copies were drawn at a twentieth of their size and without their material;
- fire on her tails pointed anywhere (an angle in the wrong unit), and floor rings showed in mid-air;
- in the ultimate she walked above the ground, the sky stopped short, and the tails of light opened beside her.

2026-12-29, the ultimate: "make it more cinematic and make it flash back to the match on the final hit". The courtyard is now shot like a film: wide black
bars, a new shot every two cuts, a close-up of her hand at the sword, her leap framed on the moon before the fox forms, a flat red picture for the blow,
and her face with the nine cuts burning on them behind her as the sword clicks home. A line of light crosses the picture on the click, and its two halves
fly off the match, where all nine cuts land in slow motion. What the first take got wrong, and is worth checking in any cutscene:
- the stage's own light tinted the courtyard (salmon on Canopy), so the scene now carries its own light (`light` in `breakers.json`);
- the blow was drawn on the wind-up: time its clip so the blade is through them when the picture stops;
- the rocks from the split ground hid both fighters, and the halves stayed over the last hit too long.

2026-12-29, new specials, the ghost and the ultimate's end (the owner's words are in `kurenai-moveset.md`). Clips made or remade:
- `GatherMoon` (neutral, held): the blade is drawn and stood up before her face, two hands near it, tails spread. A still picture, so the charge
  can be held as long as the player likes; the light in the sword does the moving.
- `SpiritCrescent` (neutral, let go): hips turn first, then the blade comes up from the floor.
- `PhantomStep` (side): the blade is out ahead of her from the first frame of the dash and drawn past them as she stops.
- `FoxsPatience` is now the parry on down attack, set in 4 frames.
- `CallGhost` (down): a breath in, everything small; then a hand opens behind her and somebody steps out of it. She doesn't turn to look.
- `NineMoonsEnd`: the match comes back on the falling strike itself. She lands on one knee with the blade through them and stays there.
Fixed after the first look: the tails hid her in the ghost's call, and in the kneel her leg came through the coat and her tails covered her face.

2026-12-30, the tails as the charge (`FighterView.Tails.cs`, `FoxTail.shader`), and changing places with the ghost. No new clips.
Fixed after looking: the fire washed the tails out to pink on white fur, so it is deep red with only the edges hot; the gold charging glow every
fighter has hid the tails, so her sword's charge no longer has it; the two spirit tails hid in the fan, so each is aimed (33 and 6 degrees back from
upright) and keeps the sway of the tail it is copied from.
