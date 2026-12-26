"""Finn's measurements, in one place: metres, z up, facing -y, his left is +x. Off the owner's turnaround (388 of its pixels to the metre):
nose to tail 1.17, the top of his back 0.72, the tips of his tail 1.0 (20 units in the game).

He stands on four legs. The front pair are the 'arms' of the game's skeleton (shoulder, upperarm, lowerarm, hand), the hind pair its legs,
so everything the game does by a bone's name works on him too."""
import numpy as np

NAME = 'Finn'
A = lambda *a: np.array(a, float)
unit = lambda v: np.asarray(v, float) / max(1e-9, np.linalg.norm(v))
MIRROR = A(-1, 1, 1)
SIDES = ((1, A(1, 1, 1)), (-1, MIRROR))
PX = 1 / 388
side_px = lambda x, y: A(0, (x - 728) * PX, (425 - y) * PX)              # a place in the turnaround's left-side picture

# front legs: collarbone, shoulder, elbow, wrist, the middle of the paw
COLLAR, SHOULDER, ELBOW, WRIST, PAW = A(0.110, -0.170, 0.330), A(0.205, -0.205, 0.300), A(0.272, -0.212, 0.190), A(0.306, -0.262, 0.082), A(0.328, -0.300, 0.044)
# hind legs: hip, knee, ankle, the middle of the paw
HIP, KNEE, ANKLE, HINDPAW = A(0.180, 0.215, 0.300), A(0.262, 0.182, 0.192), A(0.300, 0.246, 0.082), A(0.326, 0.236, 0.044)
SPLAY = 24                                                               # degrees his toes point outward, in front and behind

EYE, EYE_R = A(0.2010, -0.3780, 0.6050), 0.1000
TAIL = [A(0, 0.345, 0.400), A(0, 0.448, 0.440), A(0, 0.520, 0.545), A(0, 0.524, 0.660), A(0, 0.500, 0.752)]     # the last is where the flukes part
FLUKE = A(0.215, 0.530, 1.000)
FIN = [A(0, 0.055, 0.665), A(0, 0.112, 0.760), A(0, 0.158, 0.850)]
JAW = A(0, -0.235, 0.480)
TONGUE = [A(0, -0.330, 0.462), A(0, -0.425, 0.466), A(0, -0.520, 0.470)]
BELLY, CHEEK = A(0, 0.0, 0.340), A(0.215, -0.370, 0.400)


def bones():
    """[(name, parent, head, tail)], parents first."""
    up = A(0, 0, 0.10)
    b = [('root', None, A(0, 0, 0), up)]
    for n, par, at in (('hips', 'root', A(0, 0.180, 0.380)), ('spine', 'hips', A(0, 0.050, 0.390)), ('chest', 'spine', A(0, -0.110, 0.390)), ('neck', 'chest', A(0, -0.190, 0.400)), ('head', 'neck', A(0, -0.245, 0.420)),
                       ('jaw', 'head', JAW)):
        b.append((n, par, at, at + up))
    b += [('tongue.0', 'jaw', TONGUE[0], TONGUE[1]), ('tongue.1', 'tongue.0', TONGUE[1], TONGUE[2])]
    b += [('belly', 'spine', BELLY, BELLY + up)]
    for i in range(4):
        b.append((f'tail.{i:02d}', 'hips' if i == 0 else f'tail.{i - 1:02d}', TAIL[i], TAIL[i + 1]))
    b.append(('tail.04', 'tail.03', TAIL[4], TAIL[4] + A(0, 0.010, 0.10)))
    b += [('fin.0', 'spine', FIN[0], FIN[1]), ('fin.1', 'fin.0', FIN[1], FIN[2])]
    for s, m in (('.l', A(1, 1, 1)), ('.r', MIRROR)):
        toe, htoe = PAW + A(0.030, -0.075, 0), HINDPAW + A(0.030, -0.075, 0)
        b += [('cheek' + s, 'head', CHEEK * m, CHEEK * m + up), ('fluke' + s, 'tail.04', TAIL[4] + A(0.012, 0, 0.01) * m, FLUKE * m),
              ('shoulder' + s, 'chest', COLLAR * m, SHOULDER * m), ('upperarm' + s, 'shoulder' + s, SHOULDER * m, ELBOW * m), ('lowerarm' + s, 'upperarm' + s, ELBOW * m, WRIST * m),
              ('hand' + s, 'lowerarm' + s, WRIST * m, PAW * m), ('handslot' + s, 'hand' + s, (PAW + A(0, 0, -0.03)) * m, (PAW + A(0, 0, 0.05)) * m), ('fingers' + s, 'hand' + s, (PAW + A(0.012, -0.030, -0.01)) * m, toe * m),
              ('upperleg' + s, 'hips', HIP * m, KNEE * m), ('lowerleg' + s, 'upperleg' + s, KNEE * m, ANKLE * m), ('foot' + s, 'lowerleg' + s, ANKLE * m, HINDPAW * m),
              ('toes' + s, 'foot' + s, (HINDPAW + A(0.012, -0.030, -0.01)) * m, htoe * m)]
    return b
