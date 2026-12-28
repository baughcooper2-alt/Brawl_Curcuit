# Grudge: motion brief

Her moves: `docs/grudge-moveset.md`. **dev** = the owner said it; **inf** = inferred here, open to correction.
Written 2026-12-27 for her new stance, so it covers her character and the clips touched then. Add a row before changing another clip.

## What the developers asked for
- Badger berserker: her own damage percent is her power meter. (dev, moveset)
- Idle, 2026-12-27: left wrist pointing slightly up, "claws ever so slightly clenched (her fingers would be bent)", the left arm 15 degrees
  lower but still bent and raised, "her palm should be facing outward away from her", her thumb facing outward. Right arm lowered toward her
  side, its palm angled 30 degrees upward, "not straight up". Hands 10% smaller. (dev)

## Character
- Reckless, grudge-bearing, loves the scrap; the more she is hurt the happier and stronger she gets. (inf, from the moveset)
- Body: short, wide, low; a head as big as her chest, forearms wrapped to the wrist, long claws. (from the model)

## How that becomes movement
| Trait | What you see | Where |
|---|---|---|
| Spoiling for it | The left palm is shown to the other fighter, claws bent and ready; the right hangs low and loose by the knee | idle, and every clip that starts or ends there |
| Can't keep still | Her weight rocks between her feet, the claws drum | idle |
| All claws | The claws arrive last and carry on past | attacks |

- Resting line: a deep wide crouch, left side forward. The two hands never match: one up and open, one down and loose.
- Trails: mohawk, jacket fronts, honey jar and its drip.
- Would never: hold both hands alike at rest, or put a claw through the floor while standing.

## Clips
| Clip | Start | Extreme | Settle | Source |
|---|---|---|---|---|
| Idle | pose A3 | rocks back and forward over her feet, twice a loop; claws drum | loop, 128 frames | dev |
| Forward tilt | A3 | unchanged | the left hand comes up from below, not across her face | inf |
| Honey feast (taunt) | the left hand drops before her head goes down to the jar | unchanged | the palm turns over out in front of her face | inf |

## How the hands are made
- `CLAW_OUT` / `CLAW_LOW` in `tools/fighters/grudge/acts.py` are the two hand shapes; `HAND_K` in `anatomy.py` is the size of the hands.
- A hand with a shape of its own turns over whole between keys (`turned` in `tools/fighters/kit/motion.py`). Eased straight, a palm going from
  the floor to facing out snapped round in one frame.
- The last turn of each wrist wrap leans with the hand and there is fur under it, so a wrist bent back shows no hole.

## Feedback
- 2026-12-27, idle, pose A: right arm good; left palm wrong, it "should be facing outward away from her".
- 2026-12-27, idle, A2: close; the thumb should face outward more, the right palm angle upward 30 degrees more.
- 2026-12-27, idle, **A3: approved**, with smaller hands and the wrist wrap gaps closed.

Hands (2026-12-28): the owner asked for no more "throwing up fours". Her open hands are hooked claws with the thumb out (`CLAW_OUT`, `CLAW_LOW` in `acts.py`), in every clip.
