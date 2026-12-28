"""Every clip of Maverick's by what it is for, and which one the game plays when."""
import about, air, emotes, grabs, ground, specials  # noqa: E401, F401
from basics import CLIP_OF  # noqa: F401
from states import C, STATES  # noqa: F401

STATES.update(about.STATES_)
assert not [n for n in STATES.values() if 'Maverick_' + n not in C]
