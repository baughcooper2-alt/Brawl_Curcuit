"""Her grabs, pummels and throws. The big left claw has them by the throat, so the right one, which the camera sees when she faces right, is free to work."""
from basics import *
from ground import DRAW, STEP_L, STEP_R
from states import AIR, add, sin

TAU = 2 * np.pi
THROAT = arm('reach', (.150, -.215, .790), (-.05, -1, .15), (-.95, .10, -.1), (1, .4, .1), .45)                    # closed round it
OPEN = arm('reach', (.165, -.230, .800), (-.05, -1, .15), (-.90, .10, -.35), (1, .4, .1), -.25)
FREE = dict(R=arm('guard', (.275, -.110, .690), (.15, -.85, .30), (-.6, -.3, -.7), (1, .6, -.1), -.05), l=small((.160, -.165, .650), (-.1, -1, .1), c=.05), r=small((.165, -.160, .640), (-.1, -1, .1), c=.05))
HOLD = N(hip=(0, -.030, -.066), lean=(12, -14, 0), sp=(2, -10, 0), ch=(0, -10, 0), nk=(-2, 24, 0), hd=(4, -8, 0), **STEP_L, L=THROAT, **FREE, tank=(-10, 0, 0), md=8)
WG = N(hip=(0, .040, -.076), lean=(12, 16, 0), sp=(3, 12, 0), ch=(0, 12, 0), nk=(-2, -30, 0), hd=(4, -8, 0), L=arm('wide', (.330, .060, .700), (.7, .1, .5), (-.2, -.95, .1), (.6, .9, -.3), -.3), R=arm('hang', (.300, -.110, .620), (.2, -.7, -.7), (-.8, -.2, -.4), c=0), md=6)
HG = key(HOLD, hip=(0, -.070, -.078), lean=(16, -20, 0), sp=(3, -14, 0), ch=(1, -16, 0), nk=(-4, 42, 0), Lat=(.165, -.232, .800), Lc=-.25, md=22)
miss = lambda total: [(total * .55, key(HG, Lc=.55, hip=(0, -.060, -.076), md=4), 'io'), (total, N(hip=(0, -.010, -.060), **STEP_L), 'io')]
mvs('grab', 'Throat', [(0, WG), (3, key(WG, hip=(0, .046, -.080)), 'out'), (6.4, early(WG, HG, 'hip', 'lean', 'legs', 'nk'), 'in'), (8, HG, 'lin'), (10.5, key(HG, Lc=.50), 'out'), *miss(32)])
RUNIN = N(hip=(0, -.020, -.090), lean=(34, 14, 0), sp=(5, 10, 0), ch=(2, 10, 0), nk=(-20, -26, 0), hd=(4, -8, 0), la=(.12, .16, .120), lf=(44, 6, 0), lt=-30, ra=(.12, -.14, .085), rf=(0, 8, 0), L=WG_L if (WG_L := arm('wide', (.320, .040, .680), (.6, .1, .4), (-.2, -.95, .1), (.6, .9, -.3), -.3)) else None, tank=(-6, 0, 0), **wings(-60, 34))
SKIDG = key(HG, hip=(0, -.090, -.120), lean=(22, -20, 0), la=(.160, -.260, .085), lf=(0, 6, 0), ra=(.160, .140, .110), rf=(30, 24, 0), rt=-26, tank=(-34, 0, 0))
mvs('dashGrab', 'ThroatRunning', [(0, RUNIN), (5, key(RUNIN, hip=(0, -.040, -.104)), 'lin'), (9.4, early(RUNIN, SKIDG, 'hip', 'lean', 'legs', 'nk'), 'in'), (11, SKIDG, 'lin'), (14, key(SKIDG, Lc=.50, hip=(0, -.120, -.126), tank=(-46, 0, 0)), 'out'), (21, key(HG, Lc=.55, md=4, tank=(8, 0, 0)), 'io'), (38, N(hip=(0, -.010, -.060), **STEP_L), 'io')])
# Behind You: an arm shoots back over her shoulder while she still looks the way she ran; then the rest of her comes round. (The game has turned her already when this starts, so it begins with her back to them.)
BACKH = N(hip=(0, .050, -.070), lean=(6, 40, 0), sp=(0, 26, 0), ch=(-4, 26, 0), nk=(0, -62, 0), hd=(4, -14, 0), L=arm('back', (.330, .115, .800), (.70, .70, .12), (-.5, .7, -.3), (.6, -.3, -.6), -.25), R=arm('hang', (.290, -.130, .620), (.2, -.7, -.7), (-.8, -.2, -.4), c=0), md=16)
AWAY = dict(turn=(0, -180, 0), piv=(0, 0, .45))
mvs('pivotGrab', 'BehindYou', [(0, N(**AWAY, hip=(0, .010, -.076), lean=(16, -10, 0), ch=(4, -10, 0), nk=(-6, 16, 0), hd=(4, -8, 0), L=arm('cross', (.080, -.200, .700), (-.7, -.6, .2), (-.5, .8, -.2), (1, 0, .1), .2))), (4, key(BACKH, **AWAY, Lat=(.300, -.020, .820), lean=(10, 14, 0), ch=(0, 6, 0), nk=(-4, -10, 0)), 'lin'), (9, key(BACKH, **AWAY), 'lin'), (12, key(BACKH, **AWAY, Lc=.5), 'out'), (17, key(BACKH, **AWAY, Lc=.5, hd=(4, 40, 0), nk=(0, 20, 0)), 'io'), (25, N(turn=(0, 6, 0), piv=(0, 0, .45), hip=(0, .010, -.100), lean=(16, 8, 0), nk=(-6, -8, 0), tank=(-4, 16, 0)), 'io'), (36, G, 'io')])
add('GrabHold', 72, [(0, HOLD)], loop=True, live=lambda f, k: (more(k, hip=(0, 0, .003 * sin(TAU * f / 72)), ch=(1.2 * sin(TAU * f / 72), 0, 0), puff=.25 + .25 * sin(TAU * f / 72), tank=(2 * sin(TAU * f / 72 - 1), 5 * sin(TAU * f / 72), 0)), digits(k, 'R', [9 * sin(TAU * f / 36), 9 * sin(TAU * f / 36 - 1), 0])))
# pummels: a different arm each time, never the one that holds
P1w = key(HOLD, lean=(12, -20, 0), ch=(0, -18, 0), nk=(-2, 38, 0), Rat=(.330, .050, .760), Rf=(.6, .1, .75), Rp=(-.1, -.95, .1))
P1h = key(HOLD, hip=(0, -.044, -.070), lean=(14, 4, 0), sp=(2, 4, 0), ch=(2, 8, 3), nk=(-2, -10, 0), Lat=(.170, -.200, .780), Rat=(.150, -.225, .745), Rf=(-.35, -.92, .05), Rp=(-.6, .3, -.7), md=20)
P2w = key(HOLD, lean=(10, -18, 0), Rs=(.215, -.010, .650), Rsf=(.7, -.2, .5), md=2)
P2h = key(HOLD, hip=(0, -.040, -.070), lean=(15, 0, 0), ch=(3, 0, 0), nk=(-4, 4, 0), Rs=(.085, -.190, .690), Rsf=(-.2, -1, .2), md=20)
P3w = key(HOLD, lean=(10, -4, 0), ch=(0, -2, 0), nk=(-2, 4, 0), Ls=(.215, -.010, .650), Lsf=(.7, -.2, .5), md=2)
P3h = key(HOLD, hip=(0, -.044, -.070), lean=(15, -20, 0), ch=(3, -16, 0), nk=(-4, 36, 0), Ls=(.085, -.190, .690), Lsf=(-.2, -1, .2), md=20)
for i, (w, h) in enumerate(((P1w, P1h), (P2w, P2h), (P3w, P3h)), 1):
    mvs(f'pummel{i}', f'Pummel{i}', [(0, w), (1.6, w), (3, early(w, h, 'hip', 'lean', 'nk'), 'in'), (4, h, 'lin'), (7, key(h, hip=(0, -.048, -.074), md=6), 'out'), (14, HOLD, 'io')])

# --- forward throw: her free hand fetches the gun and puts it to their chest -------------------------------------------------------------------------------------
RB = arm('back', (-.040, .150, .665), (-.9, .35, .1), (.2, .3, -1), (1, .6, .3), .7)
FETCH = pose(HOLD, lean=(10, -22, 0), ch=(0, -14, 0), nk=(-2, 40, 0), R=RB)
PUT = pose(HOLD, hip=(0, -.010, -.070), lean=(10, -4, 0), sp=(2, -2, 0), ch=(0, 0, 0), nk=(-2, 4, 0), gun=1, R=arm('punch', (.215, -.060, .600), (-.10, -1, .16), (-1, .1, 0), (.9, 1, 0), .8), md=6)
BANG = key(PUT, hip=(0, .030, -.066), lean=(2, 8, 0), sp=(-3, 4, 0), ch=(-5, 6, 0), nk=(4, -14, 0), Rat=(.225, .010, .660), Rf=(-.05, -.90, .50), Lat=(.250, -.200, .820), Lc=-.35, tank=(-34, 0, 0), md=26, puff=.4, **wings(-20, 16))
mvs('fthrow', 'Evicted', [(0, HOLD), (6, FETCH, 'out3'), (9, FETCH), (16, key(PUT, Rat=(.250, .010, .620)), 'io'), (20, PUT, 'out'), (25, key(PUT, hip=(0, -.016, -.074))), (26, early(PUT, BANG, 'R', 'md', 'nk'), 'in'), (28, BANG, 'out'), (32, key(BANG, hip=(0, .040, -.062), tank=(-10, 0, 0)), 'out'), (38, pose(DRAW, hip=(0, .030, -.056)), 'io'), (46, G, 'io')])

# --- back throw: she turns with them, jumps, and puts both boots into their middle ---------------------------------------------------------------------------------
SWING = key(HOLD, hip=(0, .020, -.110), lean=(16, 0, 0), turn=(0, 100, 0), piv=(0, 0, .3))
TUCK = pose(AIR, turn=(-6, 180, 0), piv=(0, 0, .45), hip=(0, .030, .230), lean=(-24, 0, 0), sp=(12, 0, 0), ch=(10, 0, 0), nk=(16, 0, 0), hd=(4, -8, 0), headw=1, L=THROAT, R=arm('reach', (.170, -.215, .770), (-.05, -1, .1), (-.95, .10, -.1), (1, .4, .1), .45), la=(.085, -.230, .500), lf=(-60, 6, 0), ra=(.085, -.235, .500), rf=(-60, 6, 0), lk=(.6, -.5, 1), rk=(.6, -.5, 1), lw=0, rw=0, tank=(-10, 0, 0))
KICK = key(TUCK, hip=(0, .110, .230), lean=(-46, 0, 0), sp=(2, 0, 0), ch=(0, 0, 0), nk=(30, 0, 0), la=(.075, -.265, .640), lf=(-84, 4, 0), ra=(.075, -.270, .640), rf=(-84, 4, 0), Lat=(.300, -.080, .780), Rat=(.300, -.080, .770), Lc=-.3, Rc=-.3, tank=(20, 0, 0), md=28, puff=.5, **wings(-40, 10))
mvs('bthrow', 'BothBootsBack', [(0, HOLD), (4, key(HOLD, hip=(0, .010, -.120), lean=(20, -20, 0), piv=(0, 0, .3)), 'out'), (13, key(SWING, turn=(0, 180, 0)), 'io'), (17, key(SWING, turn=(0, 180, 0), hip=(0, .010, -.170), lean=(26, 0, 0)), 'out'), (23, TUCK, 'in'), (26, key(TUCK, hip=(0, .020, .240))), (27, early(key(TUCK, hip=(0, .020, .240)), KICK, 'hip', 'lean', 'nk'), 'in'), (28, KICK, 'lin'), (32, key(KICK, hip=(0, .150, .215)), 'out'), (39, N(turn=(0, 216, 0), piv=(0, 0, .45), hip=(0, .050, -.150), lean=(32, 0, 0), nk=(-16, 24, 0), tank=(-30, -14, 0)), 'in'), (46, N(turn=(0, 336, 0), piv=(0, 0, .45), hip=(0, .020, -.110), lean=(18, 0, 0), nk=(-10, 16, 0), tank=(-6, -20, 0)), 'io'), (52, N(turn=(0, 360, 0), piv=(0, 0, .45)), 'out')], air=True)

# --- up throw: stood on the nozzle -----------------------------------------------------------------------------------------------------------------------------------
# (they sit on the muzzle, her claw flat on their chest to steady them)
HOIST = pose(HOLD, hip=(0, -.010, -.060), lean=(4, -8, 0), sp=(0, -4, 0), ch=(-4, -4, 0), nk=(2, 14, 0), hd=(-14, -8, 0), Lat=(.140, -.170, .960), Lf=(-.05, -.6, .8), gun=1, R=arm('punch', (.260, .020, .560), (-.05, -.55, .80), (-1, 0, 0), (1, .5, 0), .8))
UPGUN = pose(HOLD, hip=(0, .020, -.150), lean=(12, -4, 0), sp=(3, 0, 0), ch=(0, 0, 0), nk=(-6, 4, 0), hd=(-16, -6, 0), gun=1, R=arm('punch', (.075, -.050, .350), (.02, -.62, .78), (-1, 0, 0), (1, .6, .1), .8, 1), L=arm('up', (.150, -.190, .900), (-.10, -.75, .75), (-.10, -.75, -.6), (1, .3, 0), .1), tank=(-10, 0, 0))
SHOT = key(UPGUN, hip=(0, .034, -.196), lean=(18, -4, 0), nk=(-16, 4, 0), hd=(-30, -8, 0), Lat=(.300, -.090, .840), Lf=(.6, -.4, .6), Lc=-.3, Rat=(.075, -.030, .305), tank=(-50, 0, 0), md=26, **wings(-26, 12))
mvs('uthrow', 'Flue', [(0, HOLD), (6, FETCH, 'out3'), (9, FETCH), (15, HOIST, 'io'), (21, UPGUN, 'out'), (25, key(UPGUN, hip=(0, .020, -.158))), (28, early(key(UPGUN, hip=(0, .020, -.158)), SHOT, 'R', 'L', 'hd', 'md'), 'in'), (30, SHOT, 'out'), (34, key(SHOT, hip=(0, .030, -.130), Lat=(.300, -.100, .780), Lc=-.2, Rat=(.080, -.030, .370), tank=(-6, 0, 0)), 'out'), (42, pose(DRAW, hip=(0, .030, -.060)), 'io'), (50, G, 'io')])

# --- down throw: up off their feet by the throat, held there, then hauled down to the floor by it: the arm crosses over her and she turns after it --------------------------------
# (the hand's places are the world's before she turns, so they turn with her. Turning to her right, her right is the camera's side: see put_down for facing left)
def neck(xyz, f=(-.10, -1, .10), p=(-.95, .10, -.10), c=.45, e=(1, .4, -.2)):
    return ('reach', xyz, dict(f=f, p=p, e=e, c=c, w=1))


CROUCH = key(HOLD, hip=(0, -.030, -.120), lean=(20, -10, 0), md=4, tank=(4, 0, 0))
UP_ = pose(HOLD, hip=(0, -.030, -.012), lean=(-3, -16, 0), sp=(-5, -8, 0), ch=(-7, -8, 0), nk=(4, 26, 0), hd=(-16, -4, 0), L=neck((.050, -.330, .930), f=(-.10, -.85, .55)), R=arm('hang', (.330, .080, .560), (.35, .10, -.9), (-.5, -.9, 0), c=-.2), l=small((.215, -.060, .600), (.3, -.7, -.6), c=-.1), r=small((.215, -.060, .600), (.3, -.7, -.6), c=-.1), tank=(18, 0, 0), md=18, puff=.8)
GLARE = key(UP_, hip=(0, -.040, -.022), lean=(1, -16, 0), hd=(-13, 6, -6), Lat=(.050, -.325, .945), Lc=.55, md=26, tank=(10, 0, 0), puff=1)
YANK = pose(HOLD, hip=(0, -.010, -.120), lean=(20, -26, 0), sp=(5, -20, 0), ch=(4, -18, 0), nk=(-6, 20, 0), hd=(6, 0, 0), turn=(0, -46, 0), piv=(0, 0, .3), L=neck((-.170, -.270, .720), f=(-.85, -.50, -.15), p=(-.20, .30, -.95)), R=arm('back', (.330, .150, .640), (.5, .6, -.4), (-.3, -.6, -.7), c=-.1), tank=(-24, 20, 0), md=10)
FLOOR = N(turn=(0, -142, 0), piv=(0, 0, .3), hip=(0, .020, -.225), lean=(48, -18, 0), sp=(9, -8, 0), ch=(7, -8, 0), nk=(-22, 14, 0), hd=(20, 6, 0), la=(.205, -.120, .085), lf=(0, 22, 0), ra=(.205, .120, .085), rf=(0, 36, 0), lk=(1, -.7, 0), rk=(1, -.7, 0), L=neck((-.050, -.400, .150), f=(-.30, -.45, -.85), p=(-.75, .20, .10), c=.5), R=arm('back', (.320, .200, .640), (.4, .7, .3), (-.3, -.7, -.5), c=.1), l=small((.200, -.080, .560), (.2, -.8, -.5), c=.1), r=small((.215, .000, .600), (.3, -.6, -.6), c=.1), tank=(-54, 0, 0), md=30, puff=1, **wings(30, -6))


def put_down():
    pin = key(FLOOR, hip=(0, .010, -.235), tank=(-34, 0, 0))
    return [(0, HOLD), (4, CROUCH, 'out'), (11, UP_, 'io'), (14, GLARE, 'out'), (23, key(GLARE, hip=(0, -.044, -.030), hd=(-10, 8, -8))), (25, key(GLARE, hip=(0, -.050, -.050), lean=(4, -20, 0)), 'io'), (29.5, YANK, 'in'), (32, early(key(YANK, turn=(0, -96, 0), Lat=(-.150, -.350, .420), Lf=(-.55, -.55, -.6), Lp=(-.6, .2, -.5)), FLOOR, 'hip', 'legs', 'nk'), 'lin'), (34, FLOOR, 'lin'), (37, pin, 'out'), (44, key(pin, tank=(-14, 0, 0), hd=(14, 14, 0), md=16), 'io'), (50, key(pin, Lat=(-.010, -.380, .300), Lc=-.1, lean=(36, -10, 0), hip=(0, .010, -.180), md=12), 'io'), (68, key(G, turn=(0, 0, 0), piv=(0, 0, .3)), 'io')]


def other_hand(keys):
    """Facing left, the camera is on her other side: her right hand takes them as she gathers herself, and it is the same throw the other way round."""
    both = key(CROUCH, **{n: v for n, v in flip(CROUCH).items() if n[0] == 'R'})
    return [(0, HOLD), (4, both, 'out'), *((f, k if k is G else flip(k), *e) for f, k, *e in keys[2:])]


mvs('dthrow', 'PutDown', put_down(), facing=other_hand(put_down()), settle_feet=False, live=lambda f, k: more(k, puff=.3 * sin(f * .5)) if 34 <= f <= 48 else None)
STATES_ = {'grabHold': 'GrabHold'}
