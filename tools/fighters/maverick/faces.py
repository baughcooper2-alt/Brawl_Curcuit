"""What his face does, clip by clip (data; the previews wear it, and the game's own table for him is to be filled in from it).
His sculpted face, determined and half smiling, is his calm face (the owner: "used exactly as displayed"), so CALM is nothing at all and everything here comes back to it.
Lids and looks are degrees (lidu / lidd: upper, lower; look: + to his left; lookup: + up), the rest are the shapes of kit/face.py, 0..1."""
import numpy as np

CALM = {}
SET = dict(browDown=.45, lidu=8, cheek=.15)                                            # eyes on it
STRAIN = dict(browDown=.8, lidu=16, lidd=6, cheek=.45)
SHUT = dict(lidu=72, lidd=17, cheek=.45)
BLINK = dict(lidu=74, lidd=17)
SMIRK = dict(smile=.9, browCock=.55, lidu=12, cheek=.35)
ASIDE = dict(look=-30, lookup=4, lidu=14, browDown=.2)                                 # out of the corner of his eye, his head still

# clip: [(frame, face)]: eased from each to the next
WHEN = {
    'Idle': [(0, CALM), (52, CALM), (55, BLINK), (59, CALM), (73, CALM), (77, dict(look=-20)), (86, dict(look=-2)), (143, CALM), (147, dict(look=18)), (151, dict(BLINK, look=12)), (156, CALM),
             (208, CALM), (220, STRAIN), (236, STRAIN), (243, SHUT), (252, SET), (264, CALM), (300, CALM)],
    'IdleFidget': [(0, CALM), (11, CALM), (15, dict(lidu=-9, browUp=.35)), (24, dict(lidu=-6, browUp=.25)), (29, ASIDE), (40, ASIDE), (47, dict(ASIDE, browCock=.9)), (84, dict(ASIDE, browCock=.6)),
                   (91, dict(ASIDE, lidu=34, lidd=10, cheek=.6)), (102, dict(ASIDE, lidu=30, lidd=8, cheek=.5)), (112, SMIRK), (128, dict(lidu=16, look=-12, lookup=-8)), (146, dict(lidu=36, lidd=6, cheek=.8, look=-12, lookup=-8)),
                   (157, dict(lidu=30, cheek=.2, look=-12, lookup=-8, jaw=7)), (168, dict(lidu=30, look=-12, lookup=-8, jaw=5)), (178, BLINK), (186, SMIRK), (228, SMIRK), (250, CALM)],
    'Walk': [(0, CALM)], 'Run': [(0, SET)],
    'JumpSquat': [(0, SET), (5, STRAIN), (12, SET), (20, dict(browDown=.25))], 'Air': [(0, dict(browDown=.25))], 'DoubleJump': [(0, SET), (6, STRAIN), (14, SET), (30, dict(browDown=.25))],
    'Fall': [(0, dict(browDown=.3, lidu=6))], 'Land': [(0, SET), (4, SET), (8, SHUT), (13, SHUT), (20, SET), (36, CALM)],
}


def face(clip, f):
    """The parts of his face at frame f of a clip."""
    w = WHEN.get(clip, [(0, CALM)])
    if f <= w[0][0] or len(w) == 1:
        return dict(w[0][1])
    for (a, p), (b, q) in zip(w, w[1:]):
        if f <= b:
            k = (f - a) / (b - a)
            k = k * k * (3 - 2 * k)
            return {n: p.get(n, 0) + (q.get(n, 0) - p.get(n, 0)) * k for n in {*p, *q}}
    return dict(w[-1][1])


assert all(np.diff([a for a, _ in w]).min(initial=1) > 0 for w in WHEN.values())
