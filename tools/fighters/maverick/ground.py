"""On the ground: the beak, one foot, and a good deal of explosive."""
from basics import *

# --- peck: the head is thrown at them and pulled back; the rest of him is in its way -----------------------------------------------------------------
BACK = dict(L=arm('flung', at(.030, .100, .050)), R=arm('flung', at(.030, .110, .050)))
COCK = N(hip=(0, .050, -.040), lean=(-9, 12, 2), sp=(-4, 4, 0), ch=(-8, 8, 0), nk=(-20, 4, 0), hd=(16, 8, 0), reach=-.020, L=arm('hang', at(.030, -.060, .060)), R=arm('hang', at(.030, .050, .040)))
PECK = N(hip=(0, -.086, -.052), lean=(25, -12, -3), sp=(7, -4, 0), ch=(9, -12, 0), nk=(36, 0, 0), hd=(8, -4, 6), reach=.036, puff=-.2, pouch=(-10, 0), **STEP, **BACK)
mvs('jab1', 'Jab1', [(0, COCK), (1.6, key(COCK, hip=(0, .044, -.050), nk=(-24, 4, 0)), 'out'), (4, PECK, 'in'), (6, key(PECK, hip=(0, -.094, -.060), lean=(28, -13, -3), hd=(13, -4, 8)), 'out'), (11, N(hip=(0, -.030, -.040), lean=(8, -6, 0), nk=(4, 2, 0), hd=(3, 0, 0), la=(.140, -.140, .080), ra=(.140, .060, .080), L=arm('hang', at(.02, .02, .02)), R=arm('hang', at(.02, .05, .02)))), (18, G)])
COCK2 = N(hip=(0, .010, -.052), lean=(4, -14, 3), sp=(0, -4, 2), ch=(-2, -8, 3), nk=(-22, -6, 5), hd=(-6, -14, -14), reach=-.022, jaw=16, la=(.140, -.140, .080), ra=(.140, .070, .080), L=arm('flung', at(.030, .050, .030)), R=arm('hang', at(.040, -.030, .070)))
PECK2 = key(PECK, hip=(0, -.104, -.076), lean=(34, 12, 4), sp=(8, 4, 0), ch=(11, 12, 0), nk=(34, 0, 0), hd=(24, 6, -12), jaw=0)
mvs('jab2', 'Jab2', [(0, COCK2), (1.4, key(COCK2, nk=(-25, -6, 5), jaw=20), 'out'), (4, PECK2, 'in'), (6, key(PECK2, hip=(0, -.108, -.084), lean=(37, 13, 4), hd=(29, 6, -14)), 'out'), (12, N(hip=(0, -.040, -.050), lean=(12, 3, 1), nk=(2, 0, 0), hd=(5, 0, -3), la=(.140, -.130, .080), ra=(.140, .060, .080), L=arm('hang', at(.02, .03, .02)), R=arm('hang', at(.02, .04, .02)))), (20, G)])

# --- woodpecker: four a lap; the beak is a blur, his eyes never leave the spot, the crate jumps on his back ---------------------------------------------------
DRILL = N(hip=(0, -.070, -.076), lean=(25, 0, 0), sp=(7, 0, 0), ch=(8, 0, 0), nk=(16, 0, 0), hd=(12, 0, 0), reach=.010, la=(.156, -.130, .080), lf=(0, 6, 0), ra=(.150, .100, .092), rf=(20, 14, 0), rt=-20, L=arm('flung', at(.040, .080, .090)), R=arm('flung', at(.040, .070, .070)))


def drill(f, k):
    i, u = int(f % 12) // 3, (f % 3) / 3
    out = (1.0, .25, -.55)[int(round(u * 3)) % 3] if True else 0                         # (frame 0, 3, 6, 9: beak in)
    side = (1, -1, .6, -.6)[int(round(f / 3)) % 4]
    low = (0, 1, -.4, .6)[int(round(f / 3)) % 4]
    k['nk'] = k['nk'] + A(22 * out, 4 * side, 0)
    k['hd'] = k['hd'] + A(9 * low - 3 * out, 7 * side, 9 * side)
    k['reach'] += .026 * out
    k['hip'] = k['hip'] + A(0, -.014 * out, .005 * out)
    k['ch'] = k['ch'] + A(3.5 * out, -3 * side, 0)
    k['crup'] = .010 * max(0, -out)
    for h, o in (('L', 0), ('R', 1.6)):
        k[h + 'at'] = k[h + 'at'] + A(.010 * sin(TAU * f / 6 + o), .008 * cos(TAU * f / 6 + o), .020 * sin(TAU * f / 6 + o))


add('RapidJab', 12, [(0, DRILL)], loop=True, live=drill)
CLIP_OF['rapidJab'] = ('Maverick_RapidJab', .25)
OPENED = N(hip=(0, .060, .004), lean=(-16, 10, -3), sp=(-8, 4, 0), ch=(-14, 8, 0), nk=(4, -6, 0), hd=(4, 0, 0), reach=-.010, la=(.150, -.150, .110), lf=(-24, 4, 0), ra=(.150, .080, .080), rf=(0, 12, 0), **wings(46, 44, 60, 56, 26, .08))
WASH = N(hip=(0, -.070, -.074), lean=(24, -8, 2), sp=(4, -4, 0), ch=(4, -6, 0), nk=(-12, 6, 0), hd=(16, 0, 0), reach=-.016, la=(.166, -.160, .080), lf=(0, 6, 0), ra=(.156, .110, .090), rf=(18, 14, 0), rt=-18, **{**wings(-6, -62, -10, -84, -34, 0, -10), **wing('R', -18, -56, -22, -76, -30, 0, -10)})
CROSSED = N(hip=(0, .020, -.050), lean=(3, 6, 0), sp=(4, 3, 0), ch=(6, 6, 0), nk=(-4, -4, 0), hd=(8, 0, 0), la=(.160, -.110, .080), ra=(.156, .070, .080), **{**wings(-34, -40, -44, -104, -20, .35), **wing('R', -42, -34, -50, -96, -20, .35)})
mvs('rapidJab', 'PropWash', [(0, key(key(DRILL, nk=(0, 0, 0), **wings(10, 40, 20, 50, 20, .5)), Lwg=.5, Rwg=.5)), (4, OPENED, 'out'), (5.5, key(OPENED, hip=(0, .064, .008), **wings(50, 48, 64, 60, 28, .05))), (9, WASH, 'in'), (11, key(WASH, hip=(0, -.074, -.082), **{**wings(-14, -66, -20, -92, -34, 0), **wing('R', -26, -60, -32, -84, -30, 0)}), 'out'),
    (17, CROSSED), (24, hands(S(hip=(-.006, .012, -.036), lean=(5, -2, -1), L=arm('hang', at(.02, -.06, .02)), R=arm('hang', at(.02, -.03, .02))))), (28, S(hip=(-.010, -.002, -.006), ch=(-6, -2, 1.5), nk=(5, 2, 0))), (33, G)], total=33, hit=9)
CLIP_OF['rapidJabFinisher'], CLIP_OF['rapidJab'] = CLIP_OF['rapidJab'], ('Maverick_RapidJab', .25)

# --- bill swing: the whole head is the bat ---------------------------------------------------------------------------------------------------------
BWIND = N(hip=(-.030, .040, -.050), lean=(2, -26, -5), sp=(0, -14, 0), ch=(-2, -24, 0), nk=(-6, -20, -6), hd=(6, -84, -10), reach=-.004, la=(.140, -.060, .080), lf=(10, -8, 0), lt=-10, ra=(.150, .080, .080), rf=(0, 24, 0), L=arm('chest', (.120, -.250, .470)), R=arm('flung', at(.020, .080, .060)))
BHIT = N(hip=(.022, -.088, -.062), lean=(22, 22, 5), sp=(6, 12, 0), ch=(8, 24, 4), nk=(26, 6, 10), hd=(10, 0, 16), reach=.036, puff=.35, pouch=(0, -20), la=(.150, -.150, .080), lf=(0, 8, 0), ra=(.140, .110, .100), rf=(30, 0, 0), rt=-30, L=arm('flung', at(.030, .120, .090)), R=arm('loose', (.420, .080, .560)))
BPAST = key(BHIT, hip=(.034, -.076, -.066), lean=(14, 34, 9), ch=(4, 32, 6), nk=(12, 24, 10), hd=(12, 66, 20), pouch=(0, -26), R=arm('loose', (.400, -.120, .560)))
mvs('ftilt', 'BillSwing', [(0, key(mix(G, BWIND, .72), still=0)), (3.5, BWIND, 'out'), (4.6, key(BWIND, hip=(-.032, .044, -.056), hd=(6, -88, -11))), (8, BHIT, 'in'), (9.5, key(BHIT, hd=(10, 26, 18), ch=(8, 28, 5)), 'lin'), (13, BPAST, 'out'), (18, key(BPAST, hip=(.020, -.050, -.052), hd=(8, 50, 10), pouch=(0, 10))), *home(BPAST, 15, 30)], sides=True)

# --- short fuse -----------------------------------------------------------------------------------------------------------------------------------------
VEST = N(hip=(0, .012, -.030), lean=(6, -8, -1), sp=(2, -3, 0), ch=(5, -8, 0), nk=(-8, 6, 0), hd=(20, -10, -4), R=arm('vest', (.190, -.200, .430)), L=arm('hang', at(.020, -.040, .030)))
AWAY = aim(N(hip=(0, .050, -.046), lean=(-8, 34, 4), sp=(-4, 10, 0), ch=(-8, 26, 6), nk=(-16, -34, 8), hd=(4, -10, 12), reach=-.020, la=(.156, -.110, .080), lf=(0, 6, 0), ra=(.160, .100, .080), rf=(0, 30, 0), L=arm('ears', (.200, .090, .800)), Rth=1, Rtz=1.9), R=((.10, -1, .06), .225, 'hold'))
BANG = aim(N(hip=(0, .130, -.030), lean=(-24, 20, 6), sp=(-8, 6, 0), ch=(-12, 14, 6), nk=(4, -16, 8), hd=(-16, -8, 14), reach=.010, puff=.6, la=(.156, -.120, .108), lf=(-30, 6, 0), ra=(.150, .130, .080), rf=(0, 24, 0), L=arm('loose', (.430, -.120, .640)), Rth=1, Rtz=0, Lsp=14, Rsp=16), R=((.30, -.70, .62), .225, 'loose'))
BLOWN = aim(key(BANG, hip=(0, .150, -.066), lean=(-30, 6, 2), nk=(14, -6, 4), hd=(-26, 0, 8), la=(.160, -.090, .150), lf=(-44, 6, 0), ra=(.156, .120, .100), rf=(-10, 20, 0), L=arm('loose', (.440, -.060, .700))), R=((.50, -.30, .82), .225, 'loose'))
SKID = key(CRUSH, still=0, hip=(0, .070, -.104), lean=(26, 0, 0), la=(.166, -.080, .080), ra=(.160, .080, .080), rf=(0, 14, 0), R=arm('chest', (.150, -.280, .500)), Rth=0, Rtz=0, hd=(20, -6, 0))


def burn(f, k):
    """While it burns he holds it as far away as an arm goes, and trembles."""
    if 7 <= f <= 19:
        shake(f, k, .8 * ease(f, 7, 13), what=('ch',))
    rattle(f, k, 19, 1.0)
    if 38 <= f <= 48:                                                                    # (shakes the hand it was in)
        q = bump(f, 38, 42, 49)
        k['Rat'], k['Rf'] = k['Rat'] + A(.022, 0, .014) * sin(f * 1.9) * q, k['Rf'] + A(.8, 0, 0) * sin(f * 1.9 + .8) * q


mvs('fsmash', 'ShortFuse', [(0, key(mix(G, VEST, .75), still=0)), (3, VEST, 'out'), (3.6, key(VEST, Rth=1, Rtz=1.4)), (8, key(AWAY, hip=(0, .030, -.040)), 'in'), (12, AWAY, 'out'), (18.2, key(AWAY, hip=(0, .054, -.054), nk=(-20, -36, 9))), (19, BANG, 'lin'), (23, BLOWN, 'out'), (27.5, key(mix(BLOWN, SKID, .4), still=0, L=arm('loose', (.420, -.060, .620)), R=arm('swing', (.320, -.200, .600)), Rtz=0)), (32, key(SKID, hip=(0, .080, -.070), lean=(10, 0, 0)), 'in'), (35.5, SKID, 'out'),
    (43, S(hip=(-.004, .012, -.040), lean=(8, -4, -2), nk=(-8, -4, 0), hd=(12, -14, -6), R=arm('swing', (.300, -.180, .520)), Rtz=0, Rth=0)), (50, S(hip=(-.010, -.002, -.008), ch=(-6, -2, 1.5), nk=(5, 2, 0), Rtz=0)), (56, G)], live=burn, sides=True)

# --- snap: looks straight up, opens as wide as it goes, and shuts it on whatever is there -----------------------------------------------------------------------
GAPE = N(hip=(0, .036, -.082), lean=(6, 0, 0), sp=(-6, 0, 0), ch=(-10, 0, 0), nk=(-26, 0, 0), hd=(-74, 0, 0), reach=-.022, jaw=34, puff=.5, **WIDE, L=arm('flung', at(.020, .070, .010)), R=arm('flung', at(.020, .080, .010)))
CLACK = N(hip=(0, -.016, .034), lean=(13, 0, -2), sp=(-1, 0, 0), ch=(-3, 0, 0), nk=(-46, 0, -2), hd=(-80, 0, 0), reach=.026, jaw=0, puff=-.2, **TIPTOE, L=arm('flung', at(.050, .090, .110)), R=arm('flung', at(.050, .090, .090)), Lsp=12, Rsp=12)
SWALLOW = N(hip=(0, .010, -.040), lean=(8, 0, 0), sp=(-1, 0, 0), ch=(-3, 0, 0), nk=(-22, 0, 0), hd=(-42, 0, 6), reach=-.004, puff=1.1, pouch=(6, 0), L=arm('hang', at(.030, .010, .040)), R=arm('hang', at(.030, .030, .040)))
mvs('utilt', 'Snap', [(0, key(mix(G, GAPE, .72), still=0, jaw=20)), (4, GAPE, 'out'), (6.6, key(GAPE, hip=(0, .038, -.090), jaw=37)), (9, CLACK, 'in'), (11.5, key(CLACK, hip=(0, -.020, .036), reach=.030, hd=(-84, 0, 0))), (17, SWALLOW, 'io'), (21, key(SWALLOW, puff=.2, hd=(-30, 0, 4), hip=(0, .010, -.030))), (27, S(hip=(-.010, -.002, -.008), ch=(-6, -2, 1.5), nk=(5, 2, 0), hd=(-3, 0, 0))), (34, G)])

# --- webbed slap: off his haunches, one flat foot -----------------------------------------------------------------------------------------------------------------
PROP = dict(L=arm('prop', (.330, .160, .150), w=1), R=arm('prop', (.300, .200, .150), w=1))
LIFTED = N(hip=(0, .056, -.112), lean=(-2, 6, 0), sp=(4, 0, 0), ch=(4, 4, 0), nk=(-4, 0, 0), hd=(14, 0, 0), la=(.140, -.110, .190), lf=(-46, 0, 0), lk=(.4, -1, .4), ra=(.150, .080, .080), rf=(0, 20, 0), rk=(.7, -1, 0), grip=-18, **PROP)
SLAP = N(hip=(0, .020, -.118), lean=(-16, -8, 0), sp=(2, 0, 0), ch=(4, -8, 0), nk=(4, 4, 0), hd=(12, 0, 4), la=(.096, -.218, .092), lf=(-6, 0, 0), lk=(.3, -1, .4), ra=(.150, .090, .080), rf=(0, 24, 0), rk=(.8, -1, 0), grip=6, **PROP)
FLIP = key(SLAP, hip=(0, .012, -.112), lean=(-20, -8, 0), la=(.094, -.222, .128), lf=(-34, 0, 0), grip=-24)
mvs('dtilt', 'WebbedSlap', [(0, key(mix(K, LIFTED, .7), still=0)), (3, LIFTED, 'out'), (5.4, SLAP, 'in'), (7, FLIP, 'out'), (9, key(FLIP, lf=(-40, 0, 0), la=(.094, -.222, .140))), (14, key(SLAP, la=(.120, -.160, .100), hip=(0, .030, -.118))), (20, key(K, hip=(0, .030, -.112), lean=(20, -4, -2))), (26, K)])

# --- flak: the crate is the gun and he is the thing it is bolted to -----------------------------------------------------------------------------------------------------
EARS = dict(L=arm('ears', (.206, .020, .790)), R=arm('ears', (.208, .030, .786)))
MORTAR = N(hip=(0, .010, -.106), lean=(20, 0, 0), sp=(6, 0, 0), ch=(4, 0, 0), nk=(4, 0, 0), hd=(34, 0, 0), reach=-.022, puff=.8, la=(.180, -.080, .080), lf=(0, 12, 0), lk=(.8, -1, 0), ra=(.176, .070, .080), rf=(0, 20, 0), rk=(.9, -1, 0), crate=(-10, 0, 0), **EARS)
KICK = key(MORTAR, hip=(0, .020, -.142), lean=(28, 0, 3), sp=(9, 0, 0), ch=(8, 0, 0), hd=(46, 0, 5), crate=(-22, 0, 0), crup=-.012, puff=.2)
READY = key(MORTAR, hip=(0, .012, -.096), crate=(-6, 0, 0), crup=.010)
SQUASH = key(KICK, hip=(0, .040, -.166), lean=(40, 0, -5), sp=(12, 0, 0), ch=(12, 0, 0), hd=(62, 0, -8), crate=(-30, 0, 0), crup=-.014, puff=-.4, sit=0)
PEEK = N(hip=(0, .020, -.100), lean=(14, -10, 0), sp=(4, -4, 0), ch=(2, -6, 0), nk=(-8, 0, 0), hd=(-22, -8, -8), **WIDE, L=arm('ears', (.200, -.080, .770)), R=arm('hang', at(.030, -.040, .040)))
mvs('usmash', 'Flak', [(0, key(mix(G, MORTAR, .7), still=0)), (6, MORTAR, 'out'), (14.8, key(READY, hip=(0, .014, -.112))), (16, KICK, 'in'), (18.6, READY, 'out'), (20, key(KICK, lean=(28, 0, -4), hd=(46, 0, -6)), 'in'), (22.6, key(READY, hip=(0, .014, -.100)), 'out'), (24, key(KICK, hip=(0, .024, -.150)), 'in'), (27.6, key(READY, hip=(0, .008, -.084), crup=.018), 'out'),
    (29, SQUASH, 'in'), (32, key(SQUASH, hip=(0, .044, -.172)), 'out'), (38, key(MORTAR, crate=(0, 0, 0))), (43, PEEK, 'out'), (48, PEEK), (54, S(hip=(-.010, -.002, -.008), ch=(-6, -2, 1.5), nk=(5, 2, 0))), (60, G)], live=lambda f, k: shake(f, k, .5) if 6 < f < 15 else None)

# --- clear the deck: round to face you, both wings up, both wings down (keyed facing left: + is toward the camera) ------------------------------------------------------------
FRONT = 65
TALL = N(turn=(0, FRONT, 0), hip=(0, .004, .026), lean=(-6, 0, 0), sp=(-6, 0, 0), ch=(-12, 0, 0), nk=(6, 0, 0), hd=(6, 0, 0), reach=.010, la=(.136, .010, .118), lf=(44, 4, 0), lt=-44, ra=(.138, .024, .118), rf=(44, 10, 0), rt=-44, **{**wings(66, 4, 82, 4, 6, 0, 10), **wing('R', 60, 4, 76, 6, 6, 0, 10)})
SLAM = N(turn=(0, FRONT, 0), hip=(0, .010, -.134), lean=(24, 0, 0), sp=(6, 0, 0), ch=(4, 0, 0), nk=(-20, 0, 0), hd=(12, 0, 5), reach=-.016, puff=.4, la=(.190, -.050, .080), lf=(0, 22, 0), lk=(1, -1, 0), ra=(.186, .000, .080), rf=(0, 26, 0), rk=(1, -1, 0), **{**wings(-36, -8, -50, -14, -14, 0, -10), **wing('R', -40, -4, -52, -10, -14, 0, -10)})
SPREAD = key(SLAM, hip=(0, .004, -.090), lean=(14, 0, 0), hd=(8, 0, -3), **{**wings(-18, 2, -22, 4, 0, 0, 12), **wing('R', -20, 4, -24, 6, 0, 0, 12)})
mvs('dsmash', 'ClearTheDeck', [(0, key(mix(G, TALL, .6), still=0, turn=(0, FRONT * .5, 0), hip=(0, .010, -.050))), (3, key(TALL, hip=(0, .006, -.070), **wings(34, 6, 44, 10, 4, .2)), 'out'), (6.5, TALL, 'out'), (8, key(TALL, hip=(0, .004, .030), **wings(70, 4, 88, 2, 8, 0, 12))), (11, SLAM, 'in'), (13, key(SLAM, hip=(0, .012, -.144), lean=(28, 0, 0))), (19, SPREAD), (25, key(SLAM, hip=(0, .006, -.096), lean=(15, 0, 0), **wings(-34, 0, -42, -4, -6, .2)), 'io'),
    (33, key(hands(S(hip=(-.004, .012, -.050), lean=(10, -4, -2), nk=(-8, 0, 0), hd=(6, 0, 0), L=arm('hang', at(.040, -.040, .030)), R=arm('hang', at(.040, -.030, .030)))), turn=(0, FRONT * .55, 0))), (42, S(hip=(-.010, -.002, -.008), ch=(-6, -2, 1.5), nk=(5, 2, 0))), (52, G)], sides=True)

# --- runway: along the floor on his belly's worth of air, and up off the end of it --------------------------------------------------------------------------------------------
from states import SQ  # noqa: E402
LOW = N(hip=(0, .010, -.106), lean=(46, 0, 0), sp=(6, 0, 0), ch=(4, 0, 0), nk=(-26, 0, 0), hd=(6, 0, 0), la=(.130, -.110, .080), lf=(0, 2, 0), ra=(.130, .120, .110), rf=(44, 6, 0), rt=-40, **wings(56, 30, 70, 44, 14, .1))
SKIM = A_(hip=(0, -.060, -.120), lean=(86, 0, 0), sp=(-3, 0, 0), ch=(-6, 0, 0), nk=(-30, 0, 0), hd=(3, 0, 0), reach=.034, la=(.080, .060, .078), lf=(64, -4, 0), ra=(.076, .044, .084), rf=(60, -4, 0), **wings(10, 62, 14, 76, 6, .5))
PULL = A_(hip=(0, .010, .000), lean=(48, 0, 0), sp=(-8, 0, 0), ch=(-12, 0, 0), nk=(-22, 0, 0), hd=(-24, 0, 0), reach=.026, **wings(-46, 14, -52, 26, -18, 0))
mvs('dashAttack', 'Runway', [(0, key(mix(G, LOW, .75), still=0)), (3.6, LOW, 'out'), (8, SKIM, 'in'), (13, key(SKIM, hip=(0, -.064, -.128), lean=(88, 0, 0))), (17, key(SKIM, hip=(0, -.040, -.080), lean=(76, 0, 0), hd=(-6, 0, 0), **wings(48, 24, 62, 34, 12, .1))), (21, PULL, 'in'), (24, key(PULL, lean=(44, 0, 0), **wings(-54, 12, -64, 24, -10, .1)), 'out'), (33, key(AIR, lean=(56, 0, 0), **wings(26, 10, 22, 22, 12, .05))), (40, AIR)], air=True, floor=(0, 24))
