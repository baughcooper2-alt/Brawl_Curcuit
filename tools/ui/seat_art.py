"""The fighter select's art for players 3 and 4, made from the kit's own P1 / P2 pictures (python tools/ui/seat_art.py):
components/player-panel-p3 / -p4, and for 3 or 4 players bc/Fighter_Select/Seats/hex_1..4 and badge_1..4 (no lettering:
GameUI.HubSelect.cs writes the number). P1's picture less P2's is the part that carries the player's colour."""
import os
import numpy as np
from PIL import Image

K = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../BrawlCircuit/Assets/StreamingAssets/ui/kit/')
SEATS = [(255, 51, 78), (35, 185, 255), (255, 210, 63), (75, 214, 107)]   # P1 .. P4 (FighterView.PortColors, the kit's red and blue)


def load(p):
    return np.asarray(Image.open(K + p).convert('RGBA'), float)


def recolour(a, b, ca, cb, to):
    t = np.clip(((a - b)[..., :3] @ (np.array(ca, float) - cb)) / np.sum((np.array(ca, float) - cb) ** 2), 0, 1)[..., None]
    out = a.copy()
    out[..., :3] = np.clip(a[..., :3] + t * (np.array(to, float) - ca), 0, 255)
    return out


def save(a, p):
    os.makedirs(os.path.dirname(K + p), exist_ok=True)
    Image.fromarray(a.round().astype(np.uint8), 'RGBA').save(K + p)


p1, p2 = load('components/player-panel-p1.png'), load('components/player-panel-p2.png')
for n in (3, 4):
    save(recolour(p1, p2, SEATS[0], SEATS[1], SEATS[n - 1]), f'components/player-panel-p{n}.png')
F = 'bc/Fighter_Select/'
gold, cyan = (255, 205, 50), (45, 220, 255)
h1, h2 = load(F + 'Hex_Frames/hex_player1.png'), load(F + 'Hex_Frames/hex_player2.png')
b1, b2 = load(F + 'Cursors/cursor_p1.png'), load(F + 'Cursors/cursor_p2.png')
for b in (b1, b2):                       # the lettering painted out with the badge's own fill, row by row
    b[22:74, 40:104] = b[22:74, 34:35]
for n, c in enumerate(SEATS, 1):
    save(recolour(h1, h2, gold, cyan, c), F + f'Seats/hex_{n}.png')
    save(recolour(b1, b2, gold, cyan, c), F + f'Seats/badge_{n}.png')
