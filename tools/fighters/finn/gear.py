"""What the bake needs to know about Finn's skeleton (../kit/animate.py): the bones whose place and size are keyed as well as their turn.
His legs stretch a little (he is rubber), his belly and cheeks swell, his tongue comes out."""
SIDE = ('.l', '.r')
LEGS = tuple(b + s for s in SIDE for b in ('upperarm', 'lowerarm', 'hand', 'fingers', 'upperleg', 'lowerleg', 'foot', 'toes'))
SCALED = ('belly', 'cheek.l', 'cheek.r', 'tongue.0', 'tongue.1', *LEGS)
