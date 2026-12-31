"""Every clip of Morana's by what it is for, and which one the game plays when. Her standing and getting about: states.py; her moves: ground.py, air.py, specials.py, grabs.py, rest.py; what happens to her: reacts.py."""
import air, grabs, ground, hood, reacts, rest, specials  # noqa: E401, F401
from basics import CLIP_OF  # noqa: F401
from states import C, STATES  # noqa: F401

STATES.update({**air.STATES_, **specials.STATES_, **grabs.STATES_, **rest.STATES_, **reacts.STATES_})
assert not [n for n in STATES.values() if 'Morana_' + n not in C]
