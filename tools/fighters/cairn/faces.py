"""What his face does, clip by clip (data; the previews wear it, and the game's own table for him is to be filled in from it).
The parts are the game's (Runtime/View/FighterView.Face.cs): the shapes of kit/face.py, jaw 0..1, lids 0 as sculpted .. 1 shut (l, r).
His sculpted scowl is his calm face, so CALM is nothing at all."""
from moves import M, impact

JAW, LID_UP, LID_LOW = 26, 62, 28                                                   # degrees: the jaw at a full roar, each lid shut

CALM = {}
SET = dict(browDown=0.8, lids=0.18, cheek=0.2)                                      # eyes on it
STRAIN = dict(browDown=1.0, lipDown=0.5, cheek=0.7, lids=0.34, narrow=0.2)          # heaving
SHOUT = dict(browDown=0.95, jaw=0.55, lipDown=0.3, cheek=0.4)
ROAR = dict(browDown=1.1, jaw=1.0, lipDown=0.4, cheek=0.6, lids=0.10)
SCREWED = dict(browDown=1.1, lids=1.0, cheek=0.9, lipDown=0.4)                      # his own blow rattles his skull
PAIN = dict(browSad=1.0, browUp=0.4, jaw=0.55, frown=0.8, cheek=0.5, lids=(0.95, 0.60))
WINCE = dict(browSad=0.8, frown=0.7, cheek=0.7, jaw=0.18, lids=(1.0, 0.70))
FURIOUS = dict(browDown=1.0, jaw=0.45, frown=0.5, lids=0.05)                        # helpless, and somebody will pay for it
BORED = dict(lids=0.50, frown=0.35)
GLARE = dict(browDown=1.0, lids=0.36, narrow=0.2)                                   # all that shows of him in his shell
SMUG = dict(browCock=1.0, lids=0.34, frown=0.2)
SQUINT = dict(browDown=0.7, lids=(0.92, 0.12), cheek=0.5)                           # one eye down the throw
DISGUST = dict(browDown=0.6, frown=1.0, lids=0.42, lipUp=0.5)
DAZED = dict(browSad=0.9, frown=0.6, jaw=0.30, lids=(0.55, 0.42))
SHUT = dict(lids=1.0, cheek=0.4)

# clip: [(from this frame, face), ...]
WHEN = {
    'Jab5': [(0, STRAIN), (10, SCREWED), (22, WINCE), (34, CALM)],
    'ForwardSmash': [(0, SQUINT), (18, STRAIN), (24, ROAR), (38, SET), (56, CALM)],
    'UpSmash': [(0, STRAIN), (19, ROAR), (33, SET), (50, CALM)],
    'DownSmash': [(0, STRAIN), (22, GLARE), (28, SCREWED), (42, FURIOUS), (62, STRAIN), (76, CALM)],
    'DashAttack': [(0, SET), (11, SCREWED), (24, FURIOUS), (46, STRAIN), (56, CALM)],
    'Grab': [(0, SET), (13, BORED)], 'DashGrab': [(0, SET), (16, BORED)], 'PivotGrab': [(0, SET), (15, BORED)],
    'GrabHold': [(0, BORED)], 'Pummel': [(0, BORED)],
    'ForwardThrow': [(0, BORED), (12, STRAIN), (22, SHOUT), (34, CALM)],
    'BackThrow': [(0, STRAIN), (33, SCREWED), (48, SET), (62, CALM)],
    'UpThrow': [(0, STRAIN), (22, SHOUT), (34, SMUG), (52, CALM)],
    'DownThrow': [(0, BORED), (24, GLARE), (43, ROAR), (58, BORED), (78, CALM)],
    'GeodeIn': [(0, SET), (8, GLARE)], 'Geode': [(0, GLARE)], 'GeodeHit': [(0, SHUT), (6, GLARE)], 'GeodeOut': [(0, GLARE), (8, SHOUT), (15, CALM)],
    'ShardShot': [(0, STRAIN), (13, WINCE), (19, SQUINT), (32, SET), (46, CALM)],
    'Booster': [(0, STRAIN), (15, SCREWED), (28, FURIOUS)], 'FallSpecial': [(0, FURIOUS)], 'LandHard': [(0, SCREWED), (9, DISGUST), (20, CALM)],
    'BedrockSlam': [(0, STRAIN), (25, ROAR), (40, STRAIN), (60, CALM)], 'BedrockDrop': [(0, STRAIN), (17, ROAR)], 'BedrockLand': [(0, ROAR), (9, STRAIN), (34, CALM)],
    'FullPlating': [(0, SCREWED), (29, ROAR), (46, SMUG), (66, CALM)],
    'CircuitBreaker': [(0, SET), (12, STRAIN), (22, ROAR), (62, WINCE), (78, STRAIN), (128, SCREWED), (138, STRAIN), (143, SCREWED), (153, STRAIN), (159, ROAR), (184, GLARE)],
    'BreakerAim': [(0, GLARE)], 'BreakerShot': [(0, STRAIN)], 'BreakerEnd': [(0, WINCE), (24, DAZED), (48, DISGUST), (66, CALM)],
    'DownAir': [(0, SET), (14, ROAR)], 'DownAirLand': [(0, SCREWED), (9, STRAIN), (24, CALM)],
    'Hit': [(0, WINCE), (12, SET), (18, CALM)], 'HitBack': [(0, WINCE), (12, SET), (18, CALM)], 'HitAbove': [(0, SHUT), (10, WINCE), (18, CALM)], 'HitAir': [(0, WINCE), (14, FURIOUS)],
    'HitFront': [(0, WINCE), (12, SET), (18, CALM)], 'HitBelow': [(0, WINCE), (12, SET), (18, CALM)], 'LedgeTrumped': [(0, PAIN), (12, FURIOUS)], 'LedgeRoll': [(0, STRAIN), (42, CALM)],
    'Tech': [(0, SCREWED), (12, CALM)], 'TechRoll': [(0, SHUT), (30, CALM)], 'TechRollBack': [(0, SHUT), (30, CALM)],
    'HitHeavy': [(0, PAIN), (18, WINCE), (27, SET)], 'HitStagger': [(0, PAIN), (18, WINCE)],
    'Launch': [(0, PAIN), (14, FURIOUS)], 'Tumble': [(0, FURIOUS)], 'Thrown': [(0, PAIN), (14, FURIOUS)], 'Captured': [(0, FURIOUS)], 'CapturedHit': [(0, PAIN)], 'Stuck': [(0, FURIOUS)],
    'Lie': [(0, FURIOUS), (50, DISGUST)], 'LieDown': [(0, PAIN), (14, DISGUST)], 'LieFaceDown': [(0, DISGUST)],
    'GetUp': [(0, STRAIN), (24, CALM)], 'GetUpDown': [(0, STRAIN), (24, CALM)], 'GetUpTrip': [(0, WINCE), (8, STRAIN), (24, CALM)],
    'ShieldBreak': [(0, PAIN)], 'Dizzy': [(0, DAZED)],
    'Shield': [(0, GLARE)], 'ShieldOn': [(0, SET), (3, GLARE)], 'ShieldHit': [(0, SHUT), (6, STRAIN)], 'ShieldOff': [(0, SET), (6, CALM)], 'Parry': [(0, SHOUT), (9, SMUG)],
    'SpotDodge': [(0, SHUT), (18, GLARE)], 'Roll': [(0, SHUT), (22, SET)], 'RollBack': [(0, SHUT), (26, SET)], 'AirDodge': [(0, SHUT), (32, CALM)],
    'LedgeCatch': [(0, STRAIN)], 'LedgeHang': [(0, STRAIN), (14, DISGUST)], 'LedgeGetup': [(0, STRAIN), (28, CALM)], 'LedgeAttack': [(0, STRAIN), (25, ROAR), (38, STRAIN), (52, CALM)],
    'Skid': [(0, SCREWED), (18, SET)], 'Sprint': [(0, SET)], 'InitialDash': [(0, STRAIN)], 'Land': [(0, SHUT), (9, SET), (18, CALM)], 'JumpSquat': [(0, STRAIN)], 'DoubleJump': [(0, SCREWED), (14, SET)],
    'Fall': [(0, SET)], 'FastFall': [(0, SCREWED)],
    'TauntKnuckles': [(0, GLARE), (22, SMUG), (66, WINCE), (76, SMUG), (112, CALM)],
    'TauntSit': [(0, STRAIN), (30, SMUG), (76, BORED), (150, STRAIN), (178, CALM)],
    'TauntFlick': [(0, SET), (44, SQUINT), (74, WINCE), (84, DISGUST), (112, SMUG), (138, CALM)],
}


def face(clip, f, move=None):
    """The parts of his face at a frame of a clip. A blow with nothing of its own: eyes on it, a shout as big as the blow, and let go."""
    clip = clip[:-4] if clip.endswith('Left') and clip[:-4] in WHEN else clip
    if clip in WHEN:
        return [q for at, q in WHEN[clip] if f >= at or at == 0][-1]
    m = M.get(move)
    if m and m.get('hitboxes'):
        hit, dmg = impact(m), max(h['dmg'] for h in m['hitboxes'])
        if f < hit - 2:
            return SET if dmg < 11 else STRAIN
        if f < hit + 9:
            return dict(SHOUT, jaw=min(0.9, 0.15 + dmg / 28))
        return dict(browDown=0.4) if f < m['total'] * 0.8 else CALM
    return CALM
