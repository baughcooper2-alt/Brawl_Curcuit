"""Being hit. His head is on a long neck and his back is a lid: the head goes first, the lid lands on him afterwards, and he is furious both times."""
from basics import *
from specials import FLAT, RISER, ONBACK
from ways import B_, PRONE, REEL, SAT

W_ = lambda a, b, **k: dict(L=arm('flop', a, **k), R=arm('flop', b, **k))


def struck(name, n, first, hit, back, to=None, air=False, sink=0.030):
    """At once in the worst of it, a little further, the lid comes down, and he pulls himself together."""
    to = to or (AIR if air else G)
    ks = [(0, first), (0.18 * n, hit, 'out'), (0.45 * n, back)]
    ks += [(n, to)] if air else home(back, 0.45 * n, n, to, sink=sink)
    add(name, n, ks, air=air)


F1 = S(hip=(0, 0.060, -0.030), lean=(-10, 8, 3), sp=(-4, 0, 0), ch=(-10, 6, 2), nk=(16, 0, 0), hd=(-16, 10, 8), poke=0.036, shell=(-5, 0, 0), shup=0.026, la=(0.200, -0.060, 0.100), lf=(-10, 4, 0), ra=(0.210, 0.110, 0.090), rf=(6, 14, 0), **W_((0.450, -0.160, 0.560), (0.460, -0.100, 0.540)))
F2 = key(F1, hip=(0, 0.080, -0.044), lean=(-13, 10, 4), hd=(-24, 14, 11), shup=0.034)
F3 = S(hip=(0, 0.060, -0.080), lean=(8, 4, 0), sp=(6, 0, 0), ch=(6, 0, 0), hd=(18, 0, 0), poke=-0.070, shell=(5, 0, 0), shup=-0.006, ra=(0.210, 0.110, 0.080), rf=(0, 14, 0), L=arm('fist_', at(0.030, -0.100, 0.030)), R=arm('fist_', at(0.030, -0.070, 0.020)))
struck('Hit', 22, F1, F2, F3)
struck('HitFront', 23, key(F1, hd=(-12, -14, -10)), key(F2, hd=(-20, -20, -14), lean=(-14, -10, -3)), F3)
BK = S(hip=(0, -0.070, -0.050), lean=(20, 0, 0), sp=(-6, 0, 0), ch=(-12, 0, 0), nk=(-20, 0, 0), hd=(-14, 0, 6), poke=0.070, shell=(-7, 0, 0), shup=0.030, la=(0.200, -0.120, 0.080), ra=(0.210, 0.090, 0.110), rf=(28, 12, 0), rt=-24, **W_((0.470, 0.040, 0.600), (0.470, 0.060, 0.580)))
struck('HitBack', 23, key(BK, hip=(0, -0.050, -0.040)), BK, key(F3, hip=(0, -0.080, -0.080), lean=(28, 0, 0), la=(0.200, -0.120, 0.080)))
AB = S(hip=(0, 0.010, -0.140), lean=(14, 0, 0), sp=(10, 0, 0), ch=(10, 0, 0), nk=(4, 0, 0), hd=(28, 0, 6), poke=-0.170, shell=(6, 0, 0), shup=-0.012, la=(0.232, -0.030, 0.080), lf=(0, 14, 0), ra=(0.232, 0.030, 0.080), rf=(0, 16, 0), lk=(0.8, -1, 0), rk=(0.8, -1, 0), **W_((0.480, -0.140, 0.600), (0.480, -0.120, 0.590)))
struck('HitAbove', 23, key(AB, hip=(0, 0.010, -0.110)), AB, key(AB, hip=(0, 0.010, -0.100), poke=-0.140, shup=0.010, L=arm('fist_', at(0.040, -0.090, 0.050)), R=arm('fist_', at(0.040, -0.070, 0.040))))
BL = S(hip=(0, 0.030, 0.040), lean=(-14, 0, 0), sp=(-8, 0, 0), ch=(-10, 0, 0), nk=(14, 0, 0), hd=(-40, 0, 6), poke=0.064, shell=(-8, 0, 0), la=(0.206, -0.020, 0.124), lf=(36, 8, 0), lt=-30, ra=(0.206, 0.050, 0.126), rf=(40, 10, 0), rt=-32, **W_((0.460, -0.060, 0.500), (0.460, -0.040, 0.490)))
struck('HitBelow', 23, key(BL, hd=(-30, 0, 4)), BL, key(F3, hip=(0, 0.030, -0.090)))
struck('HitAir', 24, key(AIR, lean=(-14, 8, 4), ch=(-10, 0, 0), hd=(-14, 6, 8), poke=0.030, shup=0.020, **W_((0.490, -0.160, 0.700), (0.490, -0.120, 0.680))), key(AIR, lean=(-20, 10, 6), ch=(-12, 0, 0), hd=(-22, 8, 10), poke=0.040, shup=0.030, turn=(-8, 0, 0), **W_((0.500, -0.200, 0.740), (0.500, -0.160, 0.720))), key(AIR, lean=(12, 0, 0), sp=(6, 0, 0), poke=-0.060, hd=(14, 0, 0)), air=True)
HV = key(F2, hip=(0, 0.120, -0.060), lean=(-24, 16, 6), sp=(-8, 4, 0), ch=(-16, 10, 4), nk=(22, 0, 0), hd=(-34, 20, 16), poke=0.066, shup=0.050, la=(0.200, -0.130, 0.120), lf=(-26, 4, 0), ra=(0.214, 0.140, 0.080), **W_((0.480, -0.260, 0.780), (0.490, -0.160, 0.740)))
struck('HitHeavy', 30, key(HV, lean=(-16, 12, 4), hd=(-24, 14, 10)), HV, key(REEL, hip=(0, 0.080, -0.100), lean=(10, 0, 0), hd=(22, 0, -4), poke=-0.060, shell=(8, 0, 0), shup=-0.008), sink=0.04)
add('HitStagger', 36, [(0, key(HV, lean=(-16, 12, 4), hd=(-24, 14, 10))), (6, HV, 'out'), (14, key(REEL, hip=(-0.040, 0.090, -0.080), lean=(-4, 0, -9), la=(0.170, 0.040, 0.080), hd=(14, 0, -14)), 'in'), (22, key(REEL, hip=(0.040, 0.070, -0.100), lean=(14, 0, 9), ra=(0.230, 0.160, 0.080))), *home(key(REEL, ra=(0.230, 0.130, 0.080)), 22, 36)])

# --- off his feet: the lid is the heavy end, so that's the end that goes first ---------------------------------------------------------------------------------------------------
THROWN = key(ONBACK, lean=(-10, 0, 0), sp=(-6, 0, 0), ch=(-8, 0, 0), turn=(-46, 0, 0), hd=(6, 0, 10), poke=0.040, shup=0.016, la=(0.260, -0.140, 0.130), ra=(0.250, -0.100, 0.100), **W_((0.480, -0.340, 0.700), (0.490, -0.300, 0.660)))
add('Launch', 40, [(0, key(THROWN, turn=(-20, 0, 0))), (6, THROWN, 'out'), (20, key(THROWN, turn=(-58, 0, 10), hd=(12, 0, -8))), (40, key(THROWN, turn=(-70, 0, -4)))], air=True, live=lambda f, k: k.update(shell=k['shell'] + A(2 * sin(TAU * f / 9), 0, 0)))
HALF = key(B_, sit=0, piv=(0, 0.050, 0.600), poke=-0.090, hd=(14, 0, 0), L=arm('flop', (0.450, -0.300, 0.640), c=0.6), R=arm('flop', (0.460, -0.260, 0.600), c=0.6), la=(0.230, -0.120, 0.140), ra=(0.230, -0.070, 0.120))
add('Tumble', 44, [(0, key(HALF, turn=(-70, 0, 0)))], loop=True, air=True, live=lambda f, k: k.update(turn=A(-70 - 360 * f / 44, 0, 9 * sin(TAU * f / 44)), Lat=k['Lat'] + A(0.02 * sin(TAU * f / 22), 0.03 * cos(TAU * f / 22), 0), Rat=k['Rat'] + A(0.02 * cos(TAU * f / 22), 0.03 * sin(TAU * f / 22), 0)))
add('Thrown', 30, [(0, key(THROWN, turn=(-10, 0, 0))), (8, key(THROWN, turn=(-64, 0, 14)), 'out'), (30, key(THROWN, turn=(-78, 0, -6)))], air=True)
# held up by the collar: he goes in as far as he can and kicks
HELD = key(AIR, hip=(0, 0.0, 0.020), lean=(-4, 0, 0), sp=(2, 0, 0), ch=(4, 0, 0), nk=(-2, 0, 0), hd=(14, 0, 0), poke=-0.110, shup=0.026, L=arm('fist_', at(0.060, -0.140, 0.120)), R=arm('fist_', at(0.060, -0.120, 0.100)), la=(0.216, -0.020, 0.090), lf=(24, 8, 0), lw=1, ra=(0.216, 0.030, 0.084), rf=(30, 8, 0), rw=1)


def kicks(f, k):
    u = TAU * f / 60
    for a, o in (('la', 0.0), ('ra', np.pi)):
        k[a] = k[a] + A(0, 0.060 * sin(2 * u + o), 0.026 * (1 + sin(2 * u + o + 1.2)))
    k['lean'] = k['lean'] + A(0, 6 * sin(2 * u), 4 * sin(u))
    k['shell'] = k['shell'] + A(0, 0, -3 * sin(u - 0.8))
    k['hd'] = k['hd'] + A(0, 8 * sin(u), 0)


add('Captured', 60, [(0, HELD)], loop=True, air=True, live=kicks)
add('CapturedHit', 10, [(0, key(HELD, lean=(-16, 8, 4), hd=(-8, 10, 8), poke=-0.050)), (3, key(HELD, lean=(-20, 10, 5), hd=(-12, 12, 10), poke=-0.040), 'out'), (10, HELD)], air=True)
add('Stuck', 50, [(0, key(HELD, lean=(8, 0, 0), sp=(8, 0, 0), poke=-0.140, L=arm('across', (0.120, -0.380, 0.600)), R=arm('across', (0.150, -0.350, 0.540))))], loop=True, air=True, live=lambda f, k: k.update(lean=k['lean'] + A(0, 3 * sin(TAU * f * 5 / 50), 3 * sin(TAU * f * 4 / 50)), shell=k['shell'] + A(0, 0, 2 * sin(TAU * f * 5 / 50 - 1))))

# --- on the floor: on his back he is a bowl, and he rocks -------------------------------------------------------------------------------------------------------------------------------------


def rocks(n, amp=5.0):
    def live(f, k):
        u = TAU * f / n
        k['turn'] = k['turn'] + A(amp * sin(u), 0, 0.9 * amp * sin(u + 1.2))
        k['hd'] = k['hd'] + A(3 * sin(u - 0.6), 0, 5 * sin(u + 0.4))
        for a, o in (('la', 0.0), ('ra', 2.2)):
            k[a] = k[a] + A(0, 0.020 * sin(2 * u + o), 0.014 * cos(2 * u + o))
        for h, o in (('L', 0.0), ('R', 2.0)):
            k[h + 'at'] = k[h + 'at'] + A(0.012 * sin(u + o), 0.020 * sin(u + o + 0.7), 0)
    return live


LAID = key(FLAT, hd=(14, 0, 8), poke=-0.010)
add('Lie', 110, [(0, LAID)], loop=True, live=rocks(110))
add('LieDown', 26, [(0, key(LAID, turn=(-58, 0, 4), off=(0, 0, 0.02), poke=-0.060)), (4, key(LAID, turn=(-102, 0, 0), poke=-0.090, shell=(6, 0, 0)), 'out'), (11, key(LAID, turn=(-78, 0, -6)), 'io'), (18, key(LAID, turn=(-95, 0, 4))), (26, LAID)])
add('LieFaceDown', 110, [(0, PRONE)], loop=True, live=lambda f, k: k.update(hip=k['hip'] + A(0, 0, 0.005 * breath(f / 110)), ch=k['ch'] + A(-2 * breath(f / 110 - 0.06), 0, 0), hd=k['hd'] + A(1.5 * breath(f / 110 - 0.1), 0, 0)))
# rocks back, throws his legs over, and spins up off the dome
add('GetUp', 30, [(0, LAID), (6, key(B_, turn=(-116, 0, 0), poke=-0.120), 'io'), (13, key(B_, turn=(-84, -150, 0), poke=-0.140), 'in'), (19, key(B_, turn=(-38, -300, 0), poke=-0.130), 'lin'), (24, key(RISER, turn=(0, -352, 0)), 'out'), (30, key(G, turn=(0, -360, 0)))])
SHOVED = key(PRONE, hip=(0, 0.080, -0.120), lean=(40, 0, 0), poke=-0.060, hd=(16, 0, 0), L=arm('floor_', (0.330, -0.390, 0.104), w=1), R=arm('floor_', (0.340, -0.360, 0.104), w=1), la=(0.236, 0.060, 0.080), lf=(0, 14, 0), ra=(0.236, 0.080, 0.080), rf=(0, 16, 0))
add('GetUpDown', 30, [(0, PRONE), (5, key(PRONE, poke=-0.090, hd=(26, 0, 0)), 'out'), (13, SHOVED), (21, key(RISER, sit=0)), (30, key(G, poke=0.010))])
add('GetUpTrip', 30, [(0, SAT), (6, key(SAT, lean=(-22, 0, 0), poke=-0.060, la=(0.226, -0.180, 0.150), ra=(0.226, -0.160, 0.140)), 'out'), (13, key(SHOVED, sit=1, lean=(30, 0, 0), hip=(0, 0.030, -0.150), la=(0.226, -0.020, 0.080), ra=(0.226, 0.010, 0.080)), 'in'), (21, RISER), (30, key(G, poke=0.010))])
add('Tech', 26, [(0, key(B_, turn=(-60, 0, 0))), (5, key(B_, turn=(-96, 0, 0), poke=-0.150), 'out'), (13, key(RISER, turn=(0, 0, 0), sit=1), 'in'), (17, RISER, 'out'), (26, G)])
