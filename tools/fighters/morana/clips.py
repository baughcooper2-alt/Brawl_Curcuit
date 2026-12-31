"""Morana's clips. So far only the rig's test poses (CHECKS): one for each kind of thing her moves ask of her, held still. Stage 2 brings the clips."""
from anatomy import *
from motion import base, clip, key

CLIPS = {}


def small(at, f=(0, -.5, -1), p=(-1, .3, 0), e=(.6, 1, 0), c=.2, w=0.0):
    return at, f, p, e, c, w


def pose(b=None, l=None, r=None, **kw):
    """key(), with the small arms told like the big ones: l / r = small(...)."""
    for U, v in (('L', l), ('R', r)):
        if v:
            for n, x in zip(('s', 'sf', 'sp', 'se', 'sc', 'sw'), v):
                kw[U + n] = x
    return key(b if b is not None else base(), **kw)


# the big picture's: feet wide, knees bent, pitched forward, big arms hung wide with the claws open, small ones bent forward, head down, looking out from under her brow
STANCE = pose(hip=(0, .030, -.050), lean=(13, 0, 0), sp=(5, 0, 0), ch=(3, 0, 0), nk=(-4, -4, 0), hd=(3, -14, 0), la=(.178, .015, .085), ra=(.170, -.050, .085), lf=(0, 18, 0), rf=(0, 24, 0), lk=(.36, -1, 0), rk=(.36, -1, 0),
              L=('hang', (.335, -.070, .562), dict(f=(.45, -.45, -1), p=(-.75, -.60, 0), e=(1, .55, .25), c=-.10)), R=('hang', (.316, -.100, .556), dict(f=(.30, -.40, -1), p=(-.75, -.60, 0), e=(1, .55, .25), c=-.05)),
              l=small((.196, -.110, .575), (.25, -.45, -1), e=(1, .6, .2), c=.05), r=small((.150, -.135, .545), (.05, -.45, -1), e=(1, .6, .2), c=.05), tank=(-6, 0, 0), md=0)

HOVER = pose(STANCE, hip=(0, 0, .16), lean=(20, 0, 0), la=(.095, .070, .30), ra=(.080, .010, .36), lf=(52, 10, 0), rf=(46, 10, 0), lt=20, rt=20, lk=(.25, -1, 0), rk=(.25, -1, 0), Lwu=(-12, -18, 10), Rwu=(-12, -18, 10), Lwl=(-10, -14, 8), Rwl=(-10, -14, 8), tank=(18, 0, 0))
UNDER = pose(STANCE, hip=(0, .06, -.035), lean=(-14, 0, 0), sp=(12, 0, 0), ch=(10, 0, 0), hd=(6, 0, 0), la=(.200, -.02, .085), ra=(.200, -.02, .085), lk=(.9, -1, 0), rk=(.9, -1, 0), tank=(112, 0, 0), tkat=(0, -.05, -.13), sting=.03)
OVER = pose(STANCE, hip=(0, .02, -.09), lean=(34, 0, 0), sp=(10, 0, 0), nk=(-22, 0, 0), hd=(2, 0, 0), tank=(-122, 0, 0), tkat=(0, .06, .05), sting=.02, Lwu=(34, 10, 0), Rwu=(34, 10, 0), Lwl=(30, 10, 0), Rwl=(30, 10, 0))
SPLIT = pose(hip=(0, 0, -.330), lean=(74, 0, 0), sp=(4, 0, 0), ch=(0, 0, 0), nk=(-26, 0, 0), hd=(8, 0, 0), la=(.455, .110, .175), ra=(.455, .110, .175), lf=(0, 90, 62), rf=(0, 90, 62), lk=(0, -.4, 1), rk=(0, -.4, 1), lw=0, rw=0,
             L=('floor', (.215, -.300, .062), dict(f=(.25, -1, -.10), p=(0, .1, -1), e=(1, .3, .6), c=-.1, w=1)), R=('floor', (.215, -.300, .062), dict(f=(.25, -1, -.10), p=(0, .1, -1), e=(1, .3, .6), c=-.1, w=1)),
             l=small((.120, -.180, .040), (.2, -1, -.1), (0, .1, -1), (1, .3, .5), 0, 1), r=small((.120, -.180, .040), (.2, -1, -.1), (0, .1, -1), (1, .3, .5), 0, 1), tank=(-30, 0, 0))
KNEEL = pose(hip=(.01, .02, -.250), lean=(6, 0, 0), sp=(4, 0, 0), ch=(2, 0, 0), nk=(0, 0, 0), hd=(-14, -10, 0), la=(.120, -.150, .085), ra=(.095, .230, .110), lf=(0, 14, 0), rf=(58, 0, 0), rt=-52, lk=(.3, -1, 0), rk=(.15, -1, -.5), gun=1, fore=1,
             R=('up', (.030, -.215, .265), dict(f=(0, 0, 1), p=(-1, 0, 0), e=(1, .5, -.1), c=.8, w=1)), l=small((.200, -.080, .640), (.1, -1, .5), c=.3), r=small((.170, -.130, .600), (-.2, -1, .3), c=.3), tank=(-38, 0, 0), tkat=(0, .02, .0))
AIM = pose(STANCE, lean=(9, -16, 0), nk=(-4, 8, 0), hd=(3, 4, 0), gun=1, fore=1, R=('punch', (.165, -.020, .585), dict(f=(-.34, -1, -.10), p=(-1, .34, 0), e=(1, .8, -.1), c=.8)), l=small((.150, -.110, .580), (-.2, -1, 0), c=.3))
LOW_AIM = pose(STANCE, gun=1, fore2=1, R=('punch', (.130, -.120, .520), dict(f=(-.10, -1, -.50), p=(-1, .10, 0), e=(1, .5, -.2), c=.8)))
CURL = pose(hip=(0, 0, .20), lean=(40, 0, 0), sp=(26, 0, 0), ch=(22, 0, 0), nk=(20, 0, 0), hd=(20, 0, 0), headw=0, lw=1, rw=1, la=(.080, -.130, .330), ra=(.080, -.130, .330), lf=(20, 6, 0), rf=(20, 6, 0), lk=(.25, -1, .3), rk=(.25, -1, .3), turn=(80, 0, 0), piv=(0, -.02, .72), tank=(-26, 0, 0), sting=.03,
            L=('cross', (.120, -.170, .600), dict(c=.4)), R=('cross', (.120, -.170, .600), dict(c=.4)), l=small((.100, -.130, .580), c=.4), r=small((.100, -.130, .580), c=.4))
LATCH = pose(STANCE, hip=(0, -.04, .10), lean=(26, 0, 0), lw=0, rw=0, la=(.160, -.270, .330), ra=(.160, -.270, .330), lf=(-20, -20, 0), rf=(-20, -20, 0), lk=(1, -.6, .4), rk=(1, -.6, .4), L=('reach', (.200, -.250, .690), dict(f=(-.55, -1, .1), p=(-1, .3, -.2), e=(1, .2, .1), c=.1)),
             R=('over', (.260, -.130, .930), dict(f=(-.3, -.6, .7), p=(-.2, -1, -.2), e=(1, .1, .1), c=-.1)), l=small((.130, -.190, .600), (-.6, -1, 0), (-1, .3, 0), c=.1), r=small((.130, -.190, .600), (-.6, -1, 0), (-1, .3, 0), c=.1), tank=(100, 0, 0), tkat=(0, -.05, -.10), sting=.03, md=22, puff=1)
SWIPE = pose(STANCE, hip=(0, -.05, -.07), lean=(16, -26, 0), sp=(4, -20, 0), ch=(0, -18, 6), nk=(0, 30, 0), hd=(2, 0, 0), la=(.185, -.140, .085), ra=(.155, .130, .100), rf=(18, 34, 0), rt=-16, L=('cross', (.050, -.285, .640), dict(f=(-.8, -.7, -.1), p=(-.4, .8, 0), e=(1, -.2, .2), c=-.1)),
             R=('wide', (.330, .120, .640), dict(f=(1, .5, 0), p=(0, -1, -.3), e=(.4, 1, 0), c=.1)), l=small((.050, -.200, .580), (-.7, -1, 0), (-.7, .7, 0), c=0), tank=(-4, 24, 0), md=16)
BARE = pose(STANCE, hip=(0, .03, -.05), lean=(4, 0, 0), hd=(-6, 0, 0), mask=(-.16, -.16, .22), maskr=(-38, -30, 40), md=26, puff=1, L=('wide', (.300, -.060, .700), dict(c=-.2)), R=('wide', (.300, -.060, .700), dict(c=-.2)))
REAR = pose(STANCE, hip=(0, -.02, -.02), lean=(-10, 0, 0), sp=(-4, 0, 0), ch=(-4, 0, 0), nk=(6, 0, 0), hd=(6, 0, 0), R=('over', (.200, .020, 1.02), dict(f=(-.2, -.3, 1), p=(0, -1, 0), e=(1, .2, 0), c=0)), L=('up', (.230, -.120, .930), dict(c=.1)), l=small((.150, -.150, .700), (0, -.8, .6), (0, -.6, -.6), c=0),
            r=small((.150, -.150, .700), (0, -.8, .6), (0, -.6, -.6), c=0), tank=(20, 0, 0), Lwu=(-16, 0, 0), Rwu=(-16, 0, 0))

still = lambda k, air=False: clip(2, [(0, k, 'lin'), (2, k, 'lin')], air=air)
POSES = dict(stance=(STANCE, 0), hover=(HOVER, 1), under=(UNDER, 0), over=(OVER, 0), split=(SPLIT, 1), kneel=(KNEEL, 0), aim=(AIM, 0), low=(LOW_AIM, 0), curl=(CURL, 1), latch=(LATCH, 1), swipe=(SWIPE, 0), bare=(BARE, 0), rear=(REAR, 0))
CHECKS = {'Check_' + n: still(k, bool(a)) for n, (k, a) in POSES.items()}
CLIPS.update(CHECKS)
