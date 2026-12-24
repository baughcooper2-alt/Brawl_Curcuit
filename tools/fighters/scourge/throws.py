"""Grabs, pummels and throws, and getting up fighting. He takes people by the collar with the free tentacle; the anchor does the rest."""
from away import E, FLOAT
from basics import *
from ground import DRAG
from hurt import CLIMB, COLLAR, GRIP_, HEAVE, HOLDING, HOOKED, ONBACK, ONFACE, OVERTOP, SHRUG, SWEPT, UPHOOK

HOLDS2 = key(HOLDING, **BARE, R=arm((0.390, 0.150, 0.640), (0.5, 0.7, -0.5)))      # the same, with nothing in the other hand
OPENED = (-4, -2, 4, 14, 26)                                    # a tentacle about to close on something
ENDS = ((G, HOLDING, {}, ''), (E, HOLDS2, BARE, 'Away'))

# --- Taking hold ---------------------------------------------------------------------------------------------------------------------------------
for end, held, own, tag in ENDS:
    via = 'away:' if tag else ''
    trail_ = dict(R=arm((0.420, 0.160, 0.680), (0.6, 0.8, 0)), Rt=LONG) if tag else {}
    drags = dict(R=arm((0.420, 0.200, 0.640), (0.5, 0.85, -0.1)), Rt=LONG) if tag else dict(R=an((0.390, 0.180, 0.560), (0.25, 0.85, -0.45)), plant=0.0, heft=0.3)
    back = key(end, hip=(0.010, 0.030, -0.070), lean=(4, 16, -2), sp=(-6, 6, 0), ch=(2, 12, 0), nk=(12, -14, 0), hd=(4, 4, 0), L=arm((0.380, 0.100, 0.740), (0.2, -0.7, 0.4)), Lt=COILED, fl=20)
    snatch = key(end, hip=(0.010, -0.090, -0.090), lean=(18, -14, 0), sp=(4, -8, 0), ch=(6, -10, 0), nk=(-4, 22, 0), hd=(4, 8, 0), L=to((0.050, -0.470, 0.730), (-0.05, -1, 0.05), (-1, 0, 0), (1, 0.2, -0.2)), Lt=OPENED, fl=30, wind=A(0, 6, 0), **(STEP | trail_))
    shut = key(snatch, hip=(0.01, -0.07, -0.085), Lt=GRIP_, L=to((0.040, -0.440, 0.740), (-0.35, -0.95, 0.05), (-1, 0, 0), (1, 0.2, -0.2)))
    empty = key(end, hip=(0.01, -0.03, -0.060), lean=(12, -10, 0), nk=(10, 14, -4), hd=(8, 8, -4), L=arm((0.300, -0.280, 0.700), (-0.1, -0.8, 0.5)), Lt=(16, 30, 44, 54, 60), **trail_)
    mvs(via + 'grab', tag + 'Grab_Collar', [(0, back), (4, key(back, hip=(0.01, 0.036, -0.080)), 'out'), (6, key(later(snatch, back, 'Lt'), hip=(0.01, -0.05, -0.085)), 'in'), (8, snatch, 'lin'), (11, shut, 'out'), (17, empty, 'io'), (26, key(empty, hd=(10, 16, 4)), 'io'), (36, end, 'io')])
    dive = key(snatch, hip=(0.01, -0.13, -0.130), lean=(36, -12, 0), sp=(6, -6, 0), ch=(4, -8, 0), nk=(-22, 18, 0), hd=(6, 8, 0), L=to((0.050, -0.530, 0.690), (-0.05, -1, 0.05), (-1, 0, 0), (1, 0.2, -0.2)), la=(0.130, -0.290, 0.085), lf=(0, 10, 0), ra=on_point(0.150, 0.230, 40), rf=(40, 26, 0), wind=A(0, 20, 0), **drags)
    mvs(via + 'dashGrab', tag + 'DashGrab_Collar', [(0, key(dive, hip=(0, -0.04, -0.09), lean=(22, 10, 0), ch=(4, 10, 0), nk=(-10, -12, 0), L=arm((0.390, 0.100, 0.740), (0.3, -0.6, 0.4)), Lt=COILED)), (7, key(dive, hip=(0, -0.06, -0.130), lean=(28, 16, 0), ch=(4, 14, 0), nk=(-14, -18, 0), L=arm((0.380, 0.140, 0.740), (0.3, -0.5, 0.4)), Lt=COILED), 'out'), (9.4, key(dive, lean=(32, 0, 0), Lt=COILED, L=to((0.140, -0.380, 0.700), (0, -1, 0.1))), 'in'), (11, dive, 'lin'), (15, key(dive, Lt=GRIP_), 'out'),
                                                 (24, key(empty, hip=(0.01, -0.06, -0.120), lean=(24, -10, 0), nk=(-4, 14, -4), **drags), 'io'), (34, key(empty), 'io'), (44, end, 'io')])
    round_ = key(snatch, L=to((0.050, -0.520, 0.720), (-0.05, -1, 0.05), (-1, 0, 0), (1, 0.2, -0.2)), hip=(0.01, -0.12, -0.100), lean=(24, -20, 0), fl=70, fr=50)
    mvs(via + 'pivotGrab', tag + 'PivotGrab_Collar', [(0, key(back, lean=(6, -50, 0), ch=(2, -34, 0), nk=(8, 40, 0), hd=(4, 40, 0), L=arm((0.400, 0.040, 0.740), (0.7, 0.3, 0)), Lt=LONG, **({} if tag else dict(plant=0.0, R=an((0.420, 0.060, 0.560), (0.6, 0.3, -0.7)))))), (6, key(back, lean=(8, 24, 0), ch=(4, 20, 0), nk=(8, -30, 0), fl=60, **({} if tag else dict(plant=0.0, R=an((0.420, 0.160, 0.580), (0.5, 0.8, -0.3))))), 'io'), (8.4, key(later(round_, back, 'Lt'), lean=(20, 0, 0), L=to((0.260, -0.360, 0.740), (0.3, -0.95, 0.1)), **({} if tag else dict(plant=0.0, R=an((0.420, 0.180, 0.600), (0.5, 0.85, -0.2))))), 'in'),
                                                   (10, key(round_, **({} if tag else dict(plant=0.0, R=an((0.420, 0.180, 0.620), (0.5, 0.85, -0.1))))), 'lin'), (14, key(round_, Lt=GRIP_, **({} if tag else dict(plant=0.0, R=an((0.420, 0.120, 0.560), (0.5, 0.5, -0.7))))), 'out'), (22, key(empty, **({} if tag else dict(plant=0.0, R=an((0.400, 0.060, 0.560), (0.3, 0.2, -0.95)), heft=0.7))), 'io'), (40, end, 'io')])

# --- While he has them: the anchor in the belly; or slapped back and forth across the chops ---------------------------------------------------------
GUTB = key(HOLDING, plant=0.0, heft=-0.6, hip=(0.02, 0.03, -0.080), lean=(8, -30, -4), ch=(4, -24, 0), nk=(14, 28, 0), hd=(4, 26, 0), R=to((0.360, 0.190, 0.500), (-0.10, -0.99, 0.02), (-1, 0, 0), (1, 0.6, 0)))
mvs('pummel', 'Pummel_Gut', [(0, HOLDING), (7, GUTB, 'io'), (9, key(GUTB, hip=(0.02, 0.036, -0.086)), 'lin'), (12, key(GUTB, hip=(0, -0.050, -0.090), lean=(14, 4, 0), ch=(4, 6, 0), nk=(4, -4, 0), hd=(6, 10, 0), R=to((0.200, -0.120, 0.560), (-0.22, -0.97, 0.10), (-1, 0, 0), (1, 0.5, 0)), heft=-1.0), 'in'), (16, key(GUTB, hip=(0, -0.055, -0.095), lean=(16, 6, 0), ch=(4, 6, 0), nk=(2, -4, 0), hd=(8, 10, 0), R=to((0.190, -0.130, 0.580), (-0.22, -0.97, 0.14), (-1, 0, 0), (1, 0.5, 0))), 'out'), (28, HOLDING, 'io')])
SL = lambda x, d, **k: to((x, -0.360, 0.830), (d, -0.80, 0.10), (-d, -0.2, 0.2), (1, 0.3, 0.2), **k)
mvs('pummelAway', 'AwayPummel_BackAndForth', [(0, HOLDS2), (3, key(HOLDS2, ch=(4, -26, -4), nk=(18, 22, -4), R=SL(0.380, 0.75), Rt=WHIP), 'out'), (5, key(HOLDS2, ch=(4, -8, -4), nk=(18, 8, -4), hd=(2, 20, 0), R=SL(-0.020, -0.60), Rt=(-4, -6, -8, -10, -14)), 'in'), (7, key(HOLDS2, ch=(4, -4, -4), nk=(18, 4, -4), R=SL(-0.120, -0.75), Rt=(2, 6, 10, 14, 18)), 'out'), (9.5, key(HOLDS2, ch=(4, -18, -4), nk=(18, 16, -4), hd=(0, 26, 4), R=SL(0.220, 0.60), Rt=(10, 14, 18, 22, 26)), 'in'), (15, HOLDS2, 'io')])

# --- Throws. (Where they are: moves.py's hold paths) --------------------------------------------------------------------------------------------------
# forward, Home: hung on a fluke like a coat on a peg, and swung off it
PEG = key(G, plant=0.0, heft=-0.4, Lt=GRIP_, hip=(0.01, 0.02, -0.090), lean=(10, -16, -2), ch=(4, -16, 0), nk=(4, 20, 0), hd=(8, 16, 0), L=to((0.050, -0.300, 0.760), (-0.1, -0.5, -0.7), (-1, 0, 0), (1, 0.2, 0)), R=to((0.170, -0.190, 0.620), (-0.20, -0.60, 0.25), (-1, 0, 0), (1, 0.4, 0)), wind=STILL, **feet_((0.140, -0.160), (0.155, 0.110)))
mvs('fthrow', 'Fthrow_OffThePeg', [(0, HOLDING), (8, PEG, 'io'), (14, key(PEG, hip=(0.02, 0.050, -0.120), lean=(4, -40, -8), sp=(-4, -14, 0), ch=(2, -22, 0), nk=(8, 40, 0), hd=(6, 26, 0), R=to((0.400, 0.040, 0.660), (0.85, 0.20, 0.30), (-0.2, 0, -1), (0.8, 0.6, 0)), L=arm((0.300, -0.260, 0.740), (-0.2, -0.9, 0))), 'io'), (19, key(PEG, hip=(0, -0.04, -0.110), lean=(12, -4, 0), ch=(4, 0, 0), nk=(-2, 0, 0), R=to((0.330, -0.260, 0.660), (0.55, -0.80, 0.05), (-0.2, 0, -1), (0.8, 0.6, 0)), L=arm((0.360, -0.120, 0.720), (0.5, -0.7, 0)), heft=-1.0), 'in'),
                                   (22, key(PEG, hip=(-0.01, -0.100, -0.110), lean=(20, 24, 2), sp=(4, 12, 0), ch=(6, 20, 0), nk=(-6, -36, 0), hd=(6, 0, 0), R=to((0.040, -0.460, 0.680), (-0.05, -1, 0.10), (-0.2, 0, -1), (1, 0.4, 0)), L=arm((0.420, 0.120, 0.700), (0.7, 0.6, 0)), Lt=LONG, heft=-1.0, fl=60, wind=A(10, 0, 0), la=(0.130, -0.250, 0.085), lf=(0, 8, 0), ra=on_point(0.140, 0.190, 34), rf=(34, 20, 0)), 'lin'),
                                   (28, key(PEG, hip=(-0.02, -0.090, -0.120), lean=(18, 44, 6), sp=(4, 14, 0), ch=(6, 26, 0), nk=(-2, -50, 0), hd=(6, -6, 0), R=to((-0.220, -0.300, 0.560), (-0.85, -0.45, -0.3), (-0.2, 0, -1), (1, 0.4, 0)), L=arm((0.420, 0.140, 0.700), (0.7, 0.6, 0)), Lt=LONG, heft=0.0, fl=40, la=(0.130, -0.250, 0.085), ra=on_point(0.140, 0.190, 34), rf=(34, 20, 0)), 'out'), (46, G, 'io')])
# forward, Away: straightens their collar for them, then both tentacles in the chest
mvs('fthrowAway', 'AwayFthrow_BothHands', [(0, HOLDS2), (7, key(E, hip=(0, 0.0, -0.070), lean=(12, 0, 0), sp=(4, 0, 0), ch=(6, 0, 0), nk=(4, 0, 0), hd=(10, 6, 6), L=to((0.090, -0.300, 0.760), (-0.15, -0.95, 0)), R=to((0.110, -0.290, 0.740), (-0.15, -0.95, 0)), Lt=GRIP_, Rt=GRIP_), 'io'), (13, key(E, hip=(0, 0.080, -0.130), lean=(-16, 0, 0), sp=(-6, 0, 0), ch=(-6, 0, 0), nk=(16, 0, 0), hd=(10, 6, 4), L=to((0.200, -0.140, 0.720), (-0.1, -1, 0)), R=to((0.210, -0.130, 0.700), (-0.1, -1, 0)), Lt=COILED, Rt=COILED, wind=STILL, **feet_((0.140, -0.180), (0.150, 0.120))), 'io'),
                                          (18, key(E, hip=(0, -0.120, -0.110), lean=(32, 0, 0), sp=(8, 0, 0), ch=(8, 0, 0), nk=(-16, 0, 0), hd=(6, 6, 0), hat=(-7, 0, 0), L=to((0.080, -0.540, 0.700), (0.05, -1, 0.05)), R=to((0.090, -0.540, 0.680), (0.05, -1, 0.05)), Lt=WHIP, Rt=WHIP, fl=50, fr=46, wind=A(0, 10, 0), la=(0.140, -0.270, 0.085), ra=on_point(0.150, 0.200, 36), rf=(36, 30, 0)), 'in'), (23, key(E, hip=(0, -0.110, -0.120), lean=(34, 0, 0), sp=(8, 0, 0), ch=(8, 0, 0), nk=(-16, 0, 0), L=to((0.100, -0.540, 0.640), (0.1, -1, -0.1)), R=to((0.110, -0.540, 0.620), (0.1, -1, -0.1)), wind=STILL, la=(0.140, -0.270, 0.085), ra=on_point(0.150, 0.200, 36), rf=(36, 30, 0)), 'out'), (40, E, 'io')])
for end, held, own, tag in ENDS:
    via = 'away:' if tag else ''
    lean_on = {} if tag else dict(plant=1.0, Rtip=(0.400, -0.020), heft=0.3)
    # back: over his shoulder, without looking
    mvs(via + 'bthrow', tag + 'Bthrow_OverTheShoulder', [(0, held), (8, key(end, hip=(0.01, -0.03, -0.180), lean=(34, -6, 4), sp=(10, 0, 0), ch=(8, -4, 2), nk=(-14, 8, 0), hd=(8, 10, 0), L=to((0.080, -0.390, 0.560), (-0.1, -1, -0.1)), Lt=GRIP_, wind=STILL, **(feet_((0.160, -0.170), (0.155, 0.110)) | lean_on)), 'io'), (12, key(end, hip=(0.01, 0.0, -0.110), lean=(14, 0, 2), L=to((0.090, -0.440, 0.820), (-0.05, -0.8, 0.5)), Lt=GRIP_, **(feet_((0.160, -0.170), (0.155, 0.110)) | lean_on)), 'in'),
                                               (17, key(end, hip=(0, 0.02, -0.020), lean=(-6, 10, 6), sp=(-12, 4, 4), ch=(-10, 6, 4), nk=(10, -10, -4), hd=(8, 4, -4), L=to((0.140, -0.120, 1.100), (0, -0.35, 0.95), (-1, 0, 0), (1, 0, 0)), Lt=GRIP_, **(feet_((0.150, -0.160), (0.155, 0.110)) | lean_on)), 'lin'), (22, key(end, hip=(0, -0.01, -0.030), lean=(4, 30, 4), sp=(-10, 12, 2), ch=(-8, 18, 0), nk=(8, -34, 0), hd=(6, -6, -4), L=to((0.220, 0.230, 1.020), (0, 0.75, 0.6), (-1, 0, 0), (1, 0, 0)), Lt=GRIP_, **(feet_((0.150, -0.160), (0.155, 0.110)) | lean_on)), 'lin'),
                                               (27, key(end, hip=(0, -0.05, -0.110), lean=(20, 40, 0), sp=(2, 14, 0), ch=(4, 26, 0), nk=(0, -46, 0), hd=(6, -10, -4), L=to((0.260, 0.390, 0.660), (0, 1, -0.2), (-1, 0, 0), (1, 0, 0.3)), Lt=LONG, fl=50, wind=A(0, -10, 0), **(feet_((0.150, -0.190), (0.155, 0.120)) | lean_on)), 'lin'), (33, key(end, hip=(0, -0.05, -0.120), lean=(24, 44, 0), sp=(2, 14, 0), ch=(4, 26, 0), nk=(0, -48, 0), hd=(8, -10, -4), L=to((0.300, 0.350, 0.500), (0.1, 0.9, -0.5), (-1, 0, 0), (1, 0, 0.3)), Lt=LONG, **(feet_((0.150, -0.190), (0.155, 0.120)) | lean_on)), 'out'),
                                               (42, key(end, hip=(0, 0, -0.040), nk=(18, 4, -4), hd=(6, 10, -10), L=arm((0.340, -0.240, 0.720), (0.1, -0.8, 0.5)), Lt=(-6, 10, 24, 34, 40)), 'io'), (52, end, 'io')])
    # up: both of them under, and heave
    under = dict(L=to((0.110, -0.380, 0.400), (-0.1, -0.95, 0.2), (0, 0.2, 1), (1, 0.4, 0)), **(dict(R=to((0.120, -0.380, 0.380), (-0.1, -0.95, 0.2), (0, 0.2, 1), (1, 0.4, 0))) if tag else dict(R=to((0.170, -0.200, 0.380), (-0.05, -0.97, 0.15), (-1, 0, 0), (1, 0.5, 0)), plant=0.0, heft=-0.5)))
    over = dict(L=to((0.130, -0.170, 1.080), (0, -0.2, 1), (0, -0.8, 0.5), (1, 0.1, 0)), Lt=WHIP, **(dict(R=to((0.130, -0.170, 1.070), (0, -0.2, 1), (0, -0.8, 0.5), (1, 0.1, 0)), Rt=WHIP) if tag else dict(R=to((0.150, -0.190, 1.060), (0, -0.25, 0.97), (-1, 0, 0), (1, 0.1, 0)), plant=0.0, heft=-1.0)))
    mvs(via + 'uthrow', tag + 'Uthrow_Heave', [(0, held), (9, key(end, hip=(0, 0.0, -0.220), lean=(36, 0, 0), sp=(12, 0, 0), ch=(12, 0, 0), nk=(-18, 0, 0), hd=(6, 8, 0), Lt=(8, 14, 20, 26, 32), wind=STILL, **feet_((0.170, -0.170), (0.165, 0.110)), **under), 'io'), (14, key(end, hip=(0, -0.01, -0.235), lean=(34, 0, 0), sp=(12, 0, 0), ch=(12, 0, 0), nk=(-20, 0, 0), hd=(4, 8, 0), Lt=(8, 14, 20, 26, 32), wind=STILL, **feet_((0.170, -0.170), (0.165, 0.110)), **under), 'lin'),
                                              (21, key(end, hip=(0, -0.02, 0.030), lean=(-6, 0, 0), sp=(-18, 0, 0), ch=(-16, 0, 0), nk=(-2, 0, 0), hd=(-28, 8, 0), wind=A(0, 0, -20), fl=6, fr=6, la=(0.140, -0.110, 0.120), lf=(32, 12, 0), lt=-30, ra=on_point(0.150, 0.080, 36), rf=(36, 34, 0), **over), 'in'), (28, key(end, hip=(0, -0.01, 0.010), lean=(-4, 0, 0), sp=(-16, 0, 0), ch=(-14, 0, 0), nk=(0, 0, 0), hd=(-30, 8, 0), wind=A(0, 0, 10), **feet_((0.140, -0.130), (0.150, 0.090)), **over), 'out'), (46, end, 'io')])
    # down: flat on their back, a boot on the chest, then up over them, sat back at his ease on a jet of his own ink
    perch = key(FLOAT if tag else AIR, hip=(0, 0, 0), off=(0, -0.450, 0.560), lean=(-16, 0, 0), sp=(6, 0, 0), ch=(4, 0, 0), nk=(14, 0, 0), hd=(26, 8, 4), L=arm((0.420, 0.140, 0.640), (0.6, 0.5, -0.5)), Lt=(4, 8, 12, 16, 20), la=(0.130, -0.340, 0.330), lf=(-8, 12, 0), lk=(0.7, -1, 0.5), ra=(0.030, -0.360, 0.420), rf=(-10, 30, 0), rk=(1.0, -0.6, 0.4), wind=A(0, 0, 60), fl=60, fr=60, **(dict(R=arm((0.420, 0.140, 0.620), (0.6, 0.5, -0.5))) if tag else dict(R=an((0.215, -0.120, 0.850), (0.16, 0.96, 0.22), (-0.9, 0.1, 0.1), (0.9, 0.2, -0.3)), heft=0.0)))
    stamp = key(end, hip=(0, -0.06, -0.060), lean=(14, 0, 0), sp=(4, 0, 0), ch=(6, 0, 0), nk=(0, 0, 0), hd=(16, 8, 0), L=arm((0.420, 0.060, 0.680), (0.8, 0.2, 0)), Lt=LONG, la=(0.080, -0.430, 0.240), lf=(-6, 6, 0), lk=(0.5, -1, 0.5), ra=(0.140, 0.060, 0.085), rf=(0, 40, 0), **({} if tag else dict(plant=1.0, Rtip=(0.400, -0.100))))
    jet = lambda f, k: k.update(off=k['off'] + min(1, max(0, (f - 22) / 4)) * max(0, min(1, (54 - f) / 4)) * A(0.010 * wave(f / 23), 0.012 * wave(f / 19), 0.016 * wave(f / 13)), hd=k['hd'] + A(0, 6 * wave(f / 30), 0) if 24 < f < 50 else k['hd'])
    mvs(via + 'dthrow', tag + 'Dthrow_InkJet', [(0, held), (7, key(held, hip=(0, 0.02, -0.01), lean=(-6, -10, 0), L=to((0.070, -0.390, 0.860), (-0.2, -0.9, 0.2)), Lt=GRIP_), 'io'), (12, key(end, hip=(0, -0.09, -0.220), lean=(48, 0, 0), sp=(14, 0, 0), ch=(12, 0, 0), nk=(-24, 0, 0), hd=(12, 6, 0), L=to((0.080, -0.440, 0.260), (0, -0.7, -0.7)), Lt=GRIP_, wind=A(0, 0, 10), **(feet_((0.150, -0.190), (0.155, 0.120)) | ({} if tag else dict(plant=1.0, Rtip=(0.400, -0.140), heft=0.0)))), 'in'), (17, stamp, 'io'),
                                                (22, key(perch, hip=(0, 0, 0), off=(0, -0.380, 0.360), lean=(10, 0, 0), sp=(-6, 0, 0), la=(0.110, -0.100, 0.150), lf=(50, 8, 0), ra=(0.110, 0.030, 0.150), rf=(60, 14, 0), wind=A(0, 0, -10)), 'in'), (28, perch, 'out'), (50, perch, 'lin'), (55, key(perch, off=(0, -0.40, 0.480), lean=(6, 0, 0), wind=A(0, 0, 20)), 'io'), (62, key(end, off=(0, 0, 0), plant=0.0, **({} if tag else dict(R=an((0.400, 0.060, 0.560), (0.3, 0.3, -0.9)), heft=0.3)), hip=(0, 0.02, -0.180), lean=(28, 0, 0), sp=(8, 0, 0), ch=(8, 0, 0), nk=(-6, 0, 0), hd=(8, 8, 0), L=arm((0.430, -0.040, 0.660), (0.8, -0.3, 0))), 'in'), (72, end, 'io')], air=True, live=jet)

# --- Up off his back, kicking: round on the mantle of his coat, two boots and four tentacles out like spokes ---------------------------------------------------------------------------
def spokes(f, k):
    s = float(np.clip((f - 10) / 4, 0, 1) * np.clip((27 - f) / 4, 0, 1))
    if s <= 0:
        return
    a0 = np.interp(f, (10, 15, 19, 27), (-40, 40, 190, 330))
    T = {}
    c = A(0, 0.03 + 0.0, 0.235)
    for i, da in enumerate((60, 120, 200, 340)):
        def r(lag, m, z):
            q = np.radians(a0 + da - 90 - lag)
            return c + A(np.cos(q) * m, np.sin(q) * m, z)
        T[f't{i + 1}'] = (1.05 * s, [r(0, 0.03, 0.02), r(0, 0.12, 0.05), r(4, 0.26, 0.05), r(10, 0.40, 0.02), r(18, 0.54, -0.02), r(28, 0.66, -0.04)], A(0, 0, -1))
    k.update(tent(**T))


for end, held, own, tag in ENDS:
    via = 'away:' if tag else ''
    lie = key(ONBACK, **(dict(BARE, R=arm((0.430, 0.030, 0.640), (0.8, 0.0, -0.5), (0.2, -0.95, 0))) if tag else {}))
    tuck = key(lie, hip=(0, -0.10, 0.02), sp=(26, 0, 0), ch=(20, 0, 0), nk=(20, 0, 0), hd=(24, 0, 0), la=(0.110, -0.240, 0.360), lf=(-10, 10, 0), lk=(0.4, -1, 0.3), ra=(0.110, -0.220, 0.340), rf=(-10, 16, 0), rk=(0.5, -1, 0.3))
    split = key(tuck, sp=(18, 0, 0), ch=(14, 0, 0), la=(0.370, -0.140, 0.290), lf=(0, 70, -30), lk=(1, -0.6, 0.3), ra=(0.370, -0.120, 0.270), rf=(0, 70, -30), rk=(1, -0.6, 0.3), L=arm((0.420, 0.040, 0.760), (0.9, 0.1, 0.1)), Lt=LONG, fl=70, fr=70)
    mvs(via + 'getupAttack', tag + 'GetupAttack_Spokes', [(0, lie), (8, key(tuck, turn=(-90, -24, 0)), 'io'), (11, key(tuck, turn=(-92, -10, 0)), 'in'), (15, key(split, turn=(-96, 80, 0)), 'in'), (19, key(split, turn=(-96, 230, 0)), 'lin'), (26, key(tuck, turn=(-80, 350, 0)), 'out'), (33, key(HEAVE if not tag else key(E, sit=1, hip=(0.010, 0.120, -0.290), lean=(-10, 0, 0), sp=(16, 0, 0), ch=(14, 0, 0), nk=(4, 6, 0), hd=(6, 14, 0), L=arm((0.330, 0.230, 0.160), (0.4, 0.3, -0.9), w=1.0), R=arm((0.330, 0.230, 0.160), (0.4, 0.3, -0.9), w=1.0), la=(0.170, -0.200, 0.085), lk=(0.5, -1, 0.6), ra=(0.160, -0.100, 0.085), rk=(0.8, -1, 0.5)), turn=(0, 360, 0)), 'io'), (46, key(end, turn=(0, 360, 0)), 'io')], live=spokes)
    # tripped: one cross sweep at the ankles, sat where he is, his hat over one eye
    sat = key(HEAVE, hat=(14, 0, -14), **(dict(BARE, R=arm((0.330, 0.230, 0.160), (0.4, 0.3, -0.9), w=1.0)) if tag else dict(Rtip=(0.340, -0.140))))

    def ankle(f, k):
        s = float(np.clip((f - 5) / 3, 0, 1) * np.clip((26 - f) / 5, 0, 1))
        if s <= 0:
            return
        T = []
        for j, m in enumerate((0.03, 0.14, 0.30, 0.46, 0.60, 0.72)):      # (round by his right, the tip well behind the root)
            q = np.radians(np.interp(f - 0.5 * j, (6, 11, 13, 17, 19, 25), (-20, -84, -116, -236, -284, -330)))
            T.append(A(np.cos(q) * m, 0.04 + np.sin(q) * m, (0.24, 0.18, 0.13, 0.11, 0.12, 0.13)[j]))
        k.update(tent(t2=(1.05 * s, T, A(0, 0, -1))))
    mvs(via + 'getupAttackTrip', tag + 'GetupAttack_Ankles', [(0, key(ONBACK, hat=(18, 0, -14), **(dict(BARE, R=arm((0.430, 0.030, 0.640), (0.8, 0.0, -0.5), (0.2, -0.95, 0))) if tag else {}))), (8, sat, 'io'), (11, key(sat, lean=(-4, -20, -6), nk=(2, 16, 0), hd=(12, 16, 0)), 'lin'), (17, key(sat, lean=(-8, 14, 8), nk=(2, -8, 0), hd=(10, 0, -4)), 'io'), (24, key(CLIMB, hat=(12, 0, -12), **(dict(BARE, R=arm((0.360, -0.160, 0.440), (0.3, -0.4, -0.9))) if tag else {})), 'io'), (31, key(end, hat=(4, 0, -6), L=('head', (0.215, -0.170, 0.985), dict(f=(-0.45, 0.05, 0.85), p=(-0.6, 0.5, 0.2), e=(1, -0.1, -0.5))), Lt=(8, 16, 26, 34, 40)), 'io'), (38, end, 'io')], live=ankle)

def low_sweep(f, k):
    """Two of them go round with him, flat along the deck, to where the anchor would have reached."""
    s = float(np.clip((f - 10) / 4, 0, 1) * np.clip((31 - f) / 4, 0, 1))
    if s <= 0:
        return
    T = {}
    for i, (n, da) in enumerate((('t2', 0), ('t1', -26))):
        P = []
        for j, m in enumerate((0.03, 0.15, 0.31, 0.47, 0.61, 0.72)):
            q = np.radians(np.interp(f - 0.5 * j, (10, 16, 18, 22, 24, 31), (10, -70, -112, -240, -292, -420)) + da)
            P.append(A(np.cos(q) * m, 0.02 + np.sin(q) * m, (0.40, 0.30, 0.20, 0.13, 0.11, 0.12)[j]))
        T[n] = (1.05 * s, P, A(0, 0, -1))
    k.update(tent(**T))


# face down: he shoves off the deck and it goes round him, low (Away: his long arm does)
for mv_, end, tag in (('getupAttackDown', G, ''), ('getupAttackDownAway', E, 'Away')):
    dr = key(DRAG, **(dict(BARE, R=arm((0.430, -0.080, 0.330), (0.93, -0.18, -0.10), (-0.1, 0, -1)), Rt=LONG, hip=(0, 0.02, -0.230), lean=(30, 0, -14)) if tag else {}))
    face = key(ONFACE, **(dict(BARE, R=arm((0.380, -0.060, 0.780), (0.5, 0.05, 0.8), (0, 1, 0))) if tag else {}))
    mvs(mv_, tag + 'GetupAttack_LowSwing', [(0, face), (8, key(SHRUG, **(dict(BARE, R=arm((0.300, -0.280, 0.190), (0.5, -0.8, -0.3), w=1.0)) if tag else {})), 'io'), (12, key(dr, turn=(0, -30, 0), headw=0.8), 'io'), (16, key(dr, turn=(0, 74, 0)), 'in'), (18, key(dr, turn=(0, 118, 0)), 'lin'), (22, key(dr, turn=(0, 236, 0)), 'lin'), (24, key(dr, turn=(0, 292, 0)), 'lin'), (30, key(dr, turn=(0, 360, 0), headw=0.8, hip=(0, 0, -0.17)), 'out'), (48, key(end, turn=(0, 360, 0)), 'io')], live=low_sweep if tag else None)

# --- Up off the ledge, the anchor first ------------------------------------------------------------------------------------------------------------------------------------------------
UPPED = key(OVERTOP, plant=0.0, R=('guard', (0.250, -0.260, 0.560), dict(f=(-0.1, -0.7, 0.3), w=1.0)), heft=0.0)
CHOP = S(hip=(0, -0.100, -0.190), lean=(44, 6, 0), sp=(14, 4, 0), ch=(12, 6, 0), nk=(-24, -8, 0), hd=(14, 4, 0), hat=(5, 0, 0), R=to((0.070, -0.450, 0.480), (0, -0.92, -0.38), (-1, 0, 0), (1, 0.2, 0)), L=arm((0.400, 0.180, 0.720), (0.5, 0.8, 0.2)), Lt=LONG, heft=-1.0, fl=50, fr=40, wind=A(0, 0, 24), la=(0.150, -0.230, 0.085), lf=(0, 12, 0), ra=on_point(0.150, 0.150, 34), rf=(34, 30, 0))
VAULT = key(AIR, hip=(0, 0, 0.110), lean=(10, 0, 0), sp=(-14, 0, 0), ch=(-14, 0, 0), nk=(4, 0, 0), hd=(6, 6, 0), R=to((0.160, 0.060, 1.110), (0, 0.55, 0.80), (-1, 0, 0), (1, 0, 0)), L=arm((0.390, -0.180, 0.820), (0.5, -0.7, 0.5)), heft=-0.6, la=(0.130, -0.200, 0.340), lf=(10, 10, 0), ra=(0.140, 0.100, 0.260), rf=(60, 16, 0), wind=A(0, 0, -10))
mvs('ledgeAttack', 'LedgeAttack_AnchorFirst', [(0, HOOKED), (8, key(HOOKED, hip=(0, 0.030, 0.040), lean=(14, -12, 4), hd=(-18, 12, 0), R=('up', (0.210, -0.240, 0.720), UPHOOK), la=(0.120, -0.200, 0.300), lf=(-10, 10, 0)), 'io'), (14, UPPED, 'lin'), (20, VAULT, 'out'), (22.4, key(VAULT, hip=(0, -0.05, 0.02), lean=(26, 0, 0), R=to((0.130, -0.250, 1.020), (0, -0.70, 0.72), (-1, 0, 0), (1, 0, 0)), heft=-1.0, la=(0.150, -0.220, 0.200), ra=(0.150, 0.100, 0.200)), 'in'), (24, CHOP, 'lin'), (28, key(CHOP, hip=(0, -0.10, -0.215), lean=(48, 6, 0), R=to((0.090, -0.440, 0.420), (0, -0.88, -0.46), (-1, 0, 0), (1, 0.2, 0))), 'out'), (40, key(HAULED, hip=(-0.01, -0.09, -0.130), Rtip=(0.220, -0.560)), 'io'), (48, BACK, 'io'), (56, G, 'io')], air=True)
HANG2 = key(HOOKED, **BARE, hip=(0, 0.020, -0.050), L=to((0.080, -0.270, 1.020), (-0.05, -0.55, 0.85), (0, -0.85, -0.5), (1, 0.1, -0.3)), R=arm((0.390, 0.040, 0.560), (0.2, -0.1, -1)), Lt=(2, 10, 26, 40, 40))
SLAP2 = key(E, hip=(0, -0.10, -0.190), lean=(46, 0, 0), sp=(14, 0, 0), ch=(14, 0, 0), nk=(-24, 0, 0), hd=(14, 6, 0), hat=(5, 0, 0), L=to((0.120, -0.560, 0.380), (0, -0.92, -0.38), (-0.3, 0.3, -0.9), (1, 0, 0.3)), R=to((0.120, -0.560, 0.360), (0, -0.92, -0.38), (-0.3, 0.3, -0.9), (1, 0, 0.3)), Lt=(-4, -6, -8, -10, -12), Rt=(-4, -6, -8, -10, -12), fl=40, fr=40, wind=A(0, 0, 24), la=(0.150, -0.230, 0.085), lf=(0, 12, 0), ra=on_point(0.150, 0.150, 34), rf=(34, 30, 0))
VAULT2 = key(FLOAT, hip=(0, 0, 0.110), lean=(0, 0, 0), sp=(-18, 0, 0), ch=(-18, 0, 0), nk=(4, 0, 0), hd=(4, 6, 0), L=to((0.200, 0.020, 1.110), (0, 0.45, 0.85)), R=to((0.200, 0.020, 1.100), (0, 0.45, 0.85)), Lt=WHIP, Rt=WHIP, la=(0.130, -0.200, 0.340), lf=(10, 10, 0), ra=(0.140, 0.100, 0.260), rf=(60, 16, 0), wind=A(0, 0, -10))
mvs('ledgeAttackAway', 'AwayLedgeAttack_BothOver', [(0, HANG2), (8, key(HANG2, hip=(0, 0.030, 0.040), lean=(14, 0, 4), hd=(-18, 12, 0), L=('up', (0.180, -0.250, 0.720), UPHOOK), R=('up', (0.200, -0.250, 0.700), UPHOOK), Rt=(2, 10, 26, 40, 40), la=(0.120, -0.200, 0.300), lf=(-10, 10, 0)), 'io'), (14, key(FLOAT, hip=(0, 0.02, -0.060), lean=(46, 0, 0), sp=(10, 0, 0), ch=(6, 0, 0), nk=(-24, 0, 0), L=to((0.250, -0.260, 0.340), (0.1, -0.6, -0.8)), R=to((0.260, -0.260, 0.320), (0.1, -0.6, -0.8)), la=(0.140, 0.040, 0.110), lf=(50, 10, 0), ra=(0.150, 0.120, 0.180), rf=(60, 14, 0)), 'lin'), (19, VAULT2, 'out'), (21.4, key(VAULT2, hip=(0, -0.05, 0.0), lean=(26, 0, 0), L=to((0.160, -0.330, 0.960), (0, -0.5, 0.85)), R=to((0.160, -0.330, 0.950), (0, -0.5, 0.85))), 'in'), (23, SLAP2, 'lin'), (28, key(SLAP2, hip=(0, -0.09, -0.215)), 'out'), (40, key(E, hip=(0, -0.05, -0.100), lean=(20, 0, 0), L=arm((0.36, -0.2, 0.60), (0.3, -0.6, -0.7)), R=arm((0.36, -0.2, 0.60), (0.3, -0.6, -0.7))), 'io'), (54, E, 'io')], air=True)
