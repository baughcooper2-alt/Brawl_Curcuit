"""His specials and his two Powers: into the shell, a piece torn off it, blown up by it, the floor, and Circuit Breaker."""
from air import DRAWN
from basics import *
from ground import FOURS
from grabs import SQUAT

# --- Geode: the pose of the reference sheet. Down on his haunches, head in, one brace over the other across the opening, and the eyes over them ----------
HIDE = S(hip=(0, 0.026, -0.150), lean=(20, 0, 0), sp=(6, 0, 0), ch=(2, 0, 0), nk=(-8, 0, 0), hd=(7, 0, 0), poke=-0.165, shell=(9, 0, 0), shup=-0.006, tail=(-14, 0), L=arm('guard', (-0.020, -0.345, 0.655), f=(-1, 0.16, 0.02), e=(0.95, -0.45, -0.05)), R=arm('guard', (-0.005, -0.375, 0.530), f=(-1, 0.16, 0.10), e=(0.90, -0.45, -0.30)),
         la=(0.232, -0.030, 0.080), lf=(0, 14, 0), ra=(0.232, 0.030, 0.080), rf=(0, 18, 0), lk=(0.8, -1, 0), rk=(0.8, -1, 0))
W = S(hip=(0, 0.010, 0.010), lean=(-3, 0, 0), sp=(-3, 0, 0), ch=(-7, 0, 0), nk=(4, 0, 0), hd=(4, 0, 0), poke=0.040, shell=(-4, 0, 0), shup=0.018, L=arm('spread', (0.500, -0.200, 0.700)), R=arm('spread', (0.500, -0.190, 0.700)))
mvs('nspecial', 'GeodeIn', [(0, start(W, .7)), (5, W), (8, part(W, HIDE, hips=.45, trunk=.55, head=.95, arms=.10), 'in'), (11, part(W, HIDE, hips=1.05, trunk=.95, head=1.0, arms=.62), 'lin'), (13, key(HIDE, hip=(0, 0.028, -0.172), poke=-0.180, shell=(12, 0, 0), shup=-0.012), 'out'), (18, key(HIDE, hip=(0, 0.024, -0.142), shell=(7, 0, 0))), (24, HIDE)], live=quake(12, 22, .006))


def sulk(f, k):
    """In there: slow breath that lifts the lid; the eyes go one way, then the other; and once a shrug as something grows."""
    u = TAU * f / 120
    b = sin(2 * u)
    q = np.exp(-((f - 84) / 5.0) ** 2) - 0.6 * np.exp(-((f - 93) / 6.0) ** 2)
    k['hip'] = k['hip'] + A(0, 0, 0.005 * b + 0.010 * q)
    k['shup'] += 0.004 * sin(2 * u - 0.7) + 0.012 * q
    k['shell'] = k['shell'] + A(1.0 * sin(2 * u - 0.7) - 3.0 * q, 0, 1.6 * q)
    k['hd'] = k['hd'] + A(2.0 * q, 9 * cyc(f / 120, (0.06, 0.0), (0.16, 1.0), (0.36, 1.0), (0.46, -0.9), (0.62, -0.9), (0.74, 0.0)), 0)
    for h, s in (('L', 1), ('R', -1)):
        k[h + 'at'] = k[h + 'at'] + A(0, -0.004 * sin(2 * u - 0.4), 0.004 * sin(2 * u - 0.4) + 0.008 * q)


add('Geode', 120, [(0, HIDE)], loop=True, live=sulk)
CLIP_OF['geode'] = ('Cairn_Geode', 0.0083)
add('GeodeHit', 14, [(0, key(HIDE, hip=(0, 0.060, -0.150), lean=(8, 0, 0), shell=(-6, 0, 4), poke=-0.185)), (5, key(HIDE, hip=(0, 0.010, -0.160), lean=(25, 0, 0), shell=(14, 0, -2)), 'out'), (14, HIDE)])
OPENED = S(hip=(0, -0.020, 0.020), lean=(2, 0, 0), sp=(-4, 0, 0), ch=(-9, 0, 0), nk=(2, 0, 0), hd=(-2, 0, 0), poke=0.050, shell=(-6, 0, 0), shup=0.022, L=arm('spread', (0.520, -0.170, 0.760)), R=arm('spread', (0.520, -0.150, 0.760)), la=(0.232, -0.030, 0.090), lf=(12, 12, 0), lt=-12, ra=(0.232, 0.030, 0.090), rf=(12, 14, 0), rt=-12)
mvs('geodeOut', 'GeodeOut', [(0, HIDE), (3, key(HIDE, hip=(0, 0.030, -0.174), poke=-0.185)), (8, OPENED, 'lin'), (12, key(OPENED, hip=(0, -0.014, 0.0), la=(0.232, -0.030, 0.080), lf=(0, 12, 0), lt=0, ra=(0.232, 0.030, 0.080), rf=(0, 14, 0), rt=0, shup=0.0), 'out'), *home(key(OPENED, la=(0.232, -0.030, 0.080), lf=(0, 12, 0), lt=0, ra=(0.232, 0.030, 0.080), rf=(0, 14, 0), rt=0), 12, 22)], wind=3)

# --- Shard Shot: bends right down, gets a hand on the biggest one, and pulls against himself till it gives ----------------------------------------------------------
GRIP = aim(S(hip=(0.010, 0.040, -0.120), lean=(30, 12, -4), sp=(8, 4, -2), ch=(6, 6, -4), nk=(-20, -10, 0), hd=(20, 6, 4), poke=-0.040, R=arm('floor_', (0.300, -0.260, 0.330), f=(0.1, -0.7, -0.6), c=0.6), la=(0.206, -0.120, 0.080), lf=(0, 0, 0), ra=(0.226, 0.110, 0.080), rf=(0, 20, 0), rk=(0.7, -1, 0)), L=((0.02, 0.70, 0.72), 0.330, 'over', dict(f=(-0.1, 0.8, 0.45), c=0.40)))
PULL = aim(key(GRIP, hip=(0.016, 0.066, -0.142), lean=(36, 14, -6), ch=(10, 10, -6), hd=(26, 6, 6), poke=-0.075, shell=(-7, 0, 3), shup=0.010), L=((0.06, 0.72, 0.66), 0.345, 'over', dict(f=(-0.1, 0.8, 0.45), c=0.80)))
SNAP = aim(S(hip=(0.030, 0.086, -0.050), lean=(-10, 26, 6), sp=(-6, 8, 3), ch=(-8, 24, 8), nk=(12, -24, 0), hd=(8, 2, 0), poke=-0.010, shell=(5, 0, -3), R=arm('punch', (0.200, -0.450, 0.660), c=0.3), la=(0.196, -0.090, 0.150), lf=(-18, 0, 0), ra=(0.214, 0.120, 0.080), rf=(0, 20, 0), rk=(0.6, -1, 0)), L=((0.34, 0.50, 0.95), 0.385, 'over', dict(f=(0.1, 0.5, 0.85), c=0.80)))
H = aim(S(hip=(-0.022, -0.170, -0.086), lean=(24, -18, -5), sp=(7, -8, -3), ch=(7, -26, -7), nk=(-20, 14, 2), hd=(8, -4, 0), poke=-0.050, shell=(4, 0, -2), R=arm('cocked', (0.440, 0.170, 0.560), f=(0.15, 0.5, -0.85)), la=(0.182, -0.260, 0.080), lf=(0, -6, 0), ra=(0.210, 0.110, 0.122), rf=(38, 14, 0), rt=-32), L=((-0.05, -1, 0.40), 0.396, 'grab', dict(f=(0, -1.0, 0.05), p=(-0.2, -0.1, -1), c=0.25)))
F = aim(key(H, hip=(-0.030, -0.200, -0.112), lean=(34, -24, -7), ch=(10, -36, -9), hd=(12, -6, 0), shell=(7, 0, -3)), L=((-0.34, -1, -0.52), 0.392, 'grab', dict(f=(-0.2, -0.8, -0.6), c=0.35)))
mvs('sspecial', 'ShardShot', [(0, start(GRIP, .6)), (7, GRIP), (14, PULL, 'io'), (18.4, SNAP, 'in'), (20, key(SNAP, hip=(0.032, 0.092, -0.062))), (24, H, 'lin'), (28, F, 'out'), (35, key(F, hip=(-0.026, -0.186, -0.126), poke=-0.030)), *home(F, 35, 56, sink=0.036)], wind=20, live=strain(6, 15, 0.005))

# --- Booster: rocks back onto the crystals, and lights them ---------------------------------------------------------------------------------------------------------------------
ROCK = key(IN, headw=0, hd=(20, 0, 0), poke=-0.150, L=arm('guard', (0.050, -0.340, 0.620)), R=arm('guard', (0.110, -0.310, 0.540)), sit=0)
BLOWN_UP = aim(key(ROCK, hip=(0, 0, 0.02), lean=(-6, 0, 0), sp=(-8, 0, 0), ch=(-10, 0, 0), hd=(8, 0, 0), poke=0.020, la=(0.270, -0.080, 0.090), lf=(20, 14, 0), lw=1, ra=(0.265, -0.040, 0.075), rf=(30, 14, 0), rw=1), L=((0.95, 0.55, -0.25), 0.390, 'flop'), R=((0.95, 0.62, -0.20), 0.390, 'flop'))
RISE_ = key(ROCK, turn=(-70, 0, 0), hd=(16, 0, 0), poke=-0.110, L=arm('guard', (0.120, -0.350, 0.640)), R=arm('guard', (0.170, -0.330, 0.560)))
ONBACK = aim(key(AIR, lean=(6, 0, 0), sp=(4, 0, 0), ch=(4, 0, 0), headw=0, hd=(22, 0, 0), poke=-0.020, turn=(-82, 0, 0), la=(0.250, -0.090, 0.130), lf=(6, 12, 0), lw=1, ra=(0.250, -0.060, 0.110), rf=(12, 12, 0), rw=1), L=((0.72, -0.72, 0.10), 0.360, 'flop', dict(f=(0.4, -0.8, 0.2))), R=((0.72, -0.72, 0.04), 0.360, 'flop', dict(f=(0.4, -0.8, 0.2))))
mvs('uspecial', 'Booster', [(0, S(hip=(0, 0.020, -0.110), lean=(24, 0, 0), sp=(8, 0, 0), ch=(6, 0, 0), nk=(-8, 0, 0), hd=(12, 0, 0), poke=-0.060, L=arm('across', (0.200, -0.380, 0.620)), R=arm('across', (0.220, -0.350, 0.560)))), (6, key(ROCK, turn=(-34, 0, 0), off=(0, 0, 0.0))), (12, key(ROCK, turn=(-88, 0, 0), poke=-0.170, off=(0, 0, -0.040))), (15, key(ROCK, turn=(-94, 0, 0), poke=-0.175, off=(0, 0, -0.060))),
    (17.5, key(BLOWN_UP, turn=(-88, 0, 0)), 'lin'), (24, key(BLOWN_UP, turn=(-78, 0, 5), poke=0.0), 'out'), (32, key(RISE_, turn=(-72, 0, -4))), (44, key(RISE_, turn=(-78, 0, 3))), (54, key(ONBACK, turn=(-88, 0, -3)), 'io'), (66, ONBACK)], air=True, live=strain(5, 16, .004))


def upset(n):
    """On his back in the air with nothing to push on: everything paddles, none of it helps, and he knows how it looks."""
    def live(f, k):
        u = TAU * f / n
        k['turn'] = k['turn'] + A(3 * sin(u), 0, 7 * sin(u + 0.6))
        k['shell'] = k['shell'] + A(0, 0, -2.5 * sin(u - 0.2))
        for h, l, o in (('L', 'l', 0), ('R', 'r', np.pi)):
            k[h + 'at'] = k[h + 'at'] + A(0.035 * sin(2 * u + o), 0.030 * cos(2 * u + o), 0.040 * sin(2 * u + o + 0.8))
            k[l + 'a'] = k[l + 'a'] + A(0, 0.040 * sin(2 * u + o + 2), 0.030 * cos(2 * u + o + 2))
            k[l + 'f'] = k[l + 'f'] + A(12 * sin(2 * u + o + 1.4), 0, 0)
    return live


add('FallSpecial', 64, [(0, ONBACK)], loop=True, air=True, live=upset(64))
FLAT = key(ONBACK, off=(0, 0, 0), turn=(-90, 0, 0), sit=1.0)
RISER = S(hip=(0, 0.010, -0.120), lean=(24, 0, 0), sp=(8, 0, 0), ch=(8, 0, 0), nk=(-8, 0, 0), hd=(14, 0, 0), poke=-0.080, L=arm('fist_', at(0.040, -0.110, 0.030)), R=arm('fist_', at(0.040, -0.080, 0.020)), la=(0.216, -0.010, 0.080), ra=(0.216, 0.020, 0.080))
add('LandHard', 24, [(0, key(FLAT, hd=(30, 0, 0))), (3, key(FLAT, turn=(-104, 0, 0), poke=-0.090, shell=(6, 0, 0), sp=(12, 0, 0)), 'out'), (9, key(FLAT, turn=(-60, 0, 0), poke=-0.110, lean=(16, 0, 0), sp=(12, 0, 0), la=(0.226, -0.130, 0.130), ra=(0.226, -0.110, 0.120))), (15, key(RISER, sit=1.0, turn=(-8, 0, 0)), 'in'), (19, RISER, 'out'), (24, key(G, poke=-0.040, hip=(0, 0, -0.030)))])

# --- Bedrock Slam: rears up as tall as he gets, both fists locked over his head, and puts them through the floor -------------------------------------------------------------------------
W = aim(S(hip=(0, 0.060, 0.020), lean=(-12, 0, 0), sp=(-8, 0, 0), ch=(-12, 0, 0), nk=(14, 0, 0), hd=(2, 0, 0), poke=-0.010, shell=(-4, 0, 0), la=(0.206, -0.090, 0.130), lf=(-14, 4, 0), ra=(0.214, 0.110, 0.080), rf=(0, 16, 0)), L=((-0.26, 0.10, 1.0), 0.385, 'raise', dict(f=(-0.1, 0.35, 0.9), p=(-0.95, 0, 0))), R=((-0.26, 0.10, 1.0), 0.385, 'raise', dict(f=(-0.1, 0.35, 0.9), p=(-0.95, 0, 0))))
W2 = aim(key(deeper(W, 1.15, 0.0), hip=(0, 0.076, 0.026), sp=(-10, 0, 0), ch=(-16, 0, 0), poke=-0.030), L=((-0.24, 0.30, 0.95), 0.385, 'raise', dict(f=(-0.1, 0.6, 0.75), p=(-0.95, 0, 0))), R=((-0.24, 0.30, 0.95), 0.385, 'raise', dict(f=(-0.1, 0.6, 0.75), p=(-0.95, 0, 0))))
SLAM = S(hip=(0, -0.130, -0.128), lean=(37, 0, 0), sp=(8, 0, 0), ch=(8, 0, 0), nk=(-22, 0, 0), hd=(24, 0, 0), poke=-0.110, shup=0.030, L=arm('down_', (0.120, -0.700, 0.165), w=1, f=(0, -0.45, -0.9), p=(-1, 0, 0)), R=arm('down_', (0.126, -0.695, 0.165), w=1, f=(0, -0.45, -0.9), p=(-1, 0, 0)), la=(0.216, -0.150, 0.080), lf=(0, 6, 0), ra=(0.226, 0.090, 0.112), rf=(30, 14, 0), rt=-26, lk=(0.8, -1, 0), rk=(0.8, -1, 0))
SUNK = key(SLAM, hip=(0, -0.140, -0.146), lean=(42, 0, 0), poke=-0.130, shup=-0.010, shell=(6, 0, 0))
UPAGAIN = S(hip=(0, -0.020, -0.110), lean=(32, 0, 0), sp=(10, 0, 0), ch=(8, 0, 0), nk=(-16, 0, 0), hd=(16, 0, 0), poke=-0.080, L=arm('fist_', at(-0.040, -0.200, -0.020)), R=arm('fist_', at(-0.030, -0.190, -0.020)), la=(0.216, -0.150, 0.080), lf=(0, 6, 0), ra=(0.226, 0.090, 0.080), rf=(0, 14, 0))
mvs('dspecial', 'BedrockSlam', [(0, start(W, .55)), (12, W), (19, W2, 'io'), (21, key(W2, hip=(0, 0.082, 0.030))), (28, SLAM, 'lin'), (31, SUNK, 'out'), (42, key(SUNK, hip=(0, -0.130, -0.136), poke=-0.110, shup=0.0)), (54, UPAGAIN), (64, S(hip=(0, 0, -0.040), lean=(9, 0, 0), sp=(3, 0, 0), ch=(3, 0, 0), hd=(8, 0, 0), poke=-0.050, L=arm('fist_', at(0.010, -0.030, 0.0), c=0.6), R=arm('fist_', at(0.010, -0.020, 0.0), c=0.6))), (72, key(G, poke=0.012), 'out')], wind=21, lead=(0.62, 0.80, 0.95, 1.25), live=both(strain(11, 22, .003), quake(28, 48, .014)))
AW = aim(key(AIR, hip=(0, 0.030, 0.04), lean=(-14, 0, 0), sp=(-8, 0, 0), ch=(-14, 0, 0), nk=(14, 0, 0), hd=(22, -10, 0), poke=-0.020, la=(0.220, 0.080, 0.130), lf=(40, 8, 0), lw=1, ra=(0.220, 0.110, 0.130), rf=(46, 8, 0), rw=1), L=((-0.24, 0.26, 0.98), 0.385, 'raise', dict(f=(-0.1, 0.5, 0.8), p=(-0.95, 0, 0))), R=((-0.24, 0.26, 0.98), 0.385, 'raise', dict(f=(-0.1, 0.5, 0.8), p=(-0.95, 0, 0))))
AD = aim(key(AIR, hip=(0, -0.010, 0.10), lean=(48, 0, 0), sp=(12, 0, 0), ch=(10, 0, 0), nk=(-20, 0, 0), hd=(40, -8, 0), poke=-0.090, shup=0.030, la=(0.226, 0.130, 0.250), lf=(60, 8, 0), lw=1, ra=(0.226, 0.150, 0.240), rf=(66, 8, 0), rw=1), L=((-0.30, -0.42, -1.0), 0.398, 'down_', dict(f=(0, -0.15, -1), p=(-1, 0, 0))), R=((-0.30, -0.42, -1.0), 0.398, 'down_', dict(f=(0, -0.15, -1), p=(-1, 0, 0))))
mvs('dspecialAir', 'BedrockDrop', [(0, start(AW, .55, AIR)), (9, AW), (13, deeper(AW, 1.1, -0.01)), (18, AD, 'lin'), (24, key(AD, shup=0.044, lean=(52, 0, 0)), 'out'), (60, key(AD, shup=0.040, lean=(51, 0, 0)))], air=True, wind=13, lead=(1.0, 1.5, 0.9, 2.4))
mvs('dspecialLand', 'BedrockLand', [(0, key(SLAM, hip=(0, -0.110, -0.090), la=(0.216, -0.030, 0.150), lf=(20, 6, 0), ra=(0.226, 0.090, 0.150), rf=(40, 14, 0), rt=0)), (3, SUNK, 'out'), (14, key(SUNK, hip=(0, -0.130, -0.136), poke=-0.110, shup=0.0)), (26, UPAGAIN), (36, S(hip=(0, 0, -0.040), lean=(9, 0, 0), sp=(3, 0, 0), ch=(3, 0, 0), hd=(8, 0, 0), poke=-0.050)), (44, key(G, poke=0.012), 'out')], live=quake(1, 18, .014))

# --- Tier 1, Full Plating: shuts himself up tight round it, and it comes out through every seam ---------------------------------------------------------------------------------------------------
W = S(hip=(0, 0.040, -0.140), lean=(34, 0, 0), sp=(12, 0, 0), ch=(12, 0, 0), nk=(-6, 0, 0), hd=(26, 0, 0), poke=-0.140, shell=(8, 0, 0), L=arm('across', (-0.030, -0.350, 0.560), c=1), R=arm('across', (0.0, -0.380, 0.480), c=1), **SQUAT)
BURST = aim(S(hip=(0, -0.030, -0.040), lean=(6, -20, 0), sp=(-4, 0, 0), ch=(-14, 0, 0), nk=(0, 0, 0), hd=(-6, -24, 0), poke=0.056, shell=(-8, 0, 0), shup=0.030, la=(0.250, -0.050, 0.080), lf=(0, 14, 0), ra=(0.250, 0.050, 0.080), rf=(0, 18, 0), lk=(0.8, -1, 0), rk=(0.8, -1, 0)), L=((0.95, -0.22, -0.42), 0.385, 'raise', dict(f=(0.5, -0.45, -0.75), p=(-0.6, 0.2, -0.6))), R=((0.95, -0.22, -0.42), 0.385, 'raise', dict(f=(0.5, -0.45, -0.75), p=(-0.6, 0.2, -0.6))))
FLEX = aim(key(BURST, hip=(0, -0.016, -0.070), lean=(14, -14, 0), sp=(4, 0, 0), ch=(0, 0, 0), hd=(8, -16, 0), poke=-0.010, shell=(0, 0, 0), shup=0.006), L=((0.70, -0.70, -0.30), 0.330, 'curl_', dict(f=(-0.3, -0.75, 0.55), p=(-0.5, 0.6, 0.6))), R=((0.70, -0.70, -0.30), 0.330, 'curl_', dict(f=(-0.3, -0.75, 0.55), p=(-0.5, 0.6, 0.6))))
mvs('super2', 'FullPlating', [(0, start(W, .55)), (10, W), (26, key(W, hip=(0, 0.050, -0.166), poke=-0.165, lean=(38, 0, 0)), 'io'), (30, BURST, 'lin'), (34, key(BURST, ch=(-19, 0, 0), poke=0.070), 'out'), (44, key(BURST, ch=(-15, 0, 0))), (54, FLEX, 'io'), (60, key(FLEX, hip=(0, -0.012, -0.080))), *home(FLEX, 60, 74)], wind=26, lead=(0.6, 0.9, 1.5, 1.9), live=both(strain(9, 28, .006), quake(30, 46, .010)))
