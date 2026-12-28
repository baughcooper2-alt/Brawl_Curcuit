"""Every clip of Cairn's by what it is for, and which one the game plays when."""
from basics import C, CLIP_OF  # noqa: F401
import ground  # noqa: F401
import air  # noqa: F401
import grabs  # noqa: F401
import specials  # noqa: F401
import breaker  # noqa: F401
import ways  # noqa: F401
import hurt  # noqa: F401
import taunts  # noqa: F401
from states import STATES as _own

STATES = dict(_own, **{
    'run': 'Sprint', 'dash': 'Sprint', 'initialDash': 'InitialDash', 'dashTurn': 'DashTurn', 'skid': 'Skid', 'runTurn': 'RunTurn', 'turn': 'Turn', 'landFallSpecial': 'LandHard', 'fallSpecial': 'FallSpecial', 'airDodge': 'AirDodge',
    'shieldOn': 'ShieldOn', 'shield': 'Shield', 'shieldOff': 'ShieldOff', 'shieldHit': 'ShieldHit', 'shieldBreak': 'ShieldBreak', 'dizzy': 'Dizzy', 'parry': 'Parry', 'spotDodge': 'SpotDodge', 'roll': 'Roll', 'rollBack': 'RollBack',
    'hit': 'Hit', 'hitHeavy': 'HitHeavy', 'hitFront': 'HitFront', 'hitBack': 'HitBack', 'hitAbove': 'HitAbove', 'hitBelow': 'HitBelow', 'hitAir': 'HitAir', 'hitStagger': 'HitStagger', 'launch': 'Launch', 'tumble': 'Tumble', 'thrown': 'Thrown',
    'captured': 'Captured', 'capturedHit': 'CapturedHit', 'stuck': 'Stuck', 'lieDown': 'LieDown', 'lie': 'Lie', 'lieFaceDown': 'LieFaceDown', 'getUp': 'GetUp', 'getUpDown': 'GetUpDown', 'getUpTrip': 'GetUpTrip',
    'tech': 'Tech', 'techRoll': 'TechRoll', 'techRollBack': 'TechRollBack', 'grabHold': 'GrabHold', 'hang': 'LedgeHang', 'ledgeWait': 'LedgeHang', 'ledgeCatch': 'LedgeCatch', 'ledgeGetup': 'LedgeGetup', 'ledgeRoll': 'LedgeRoll',
    'ledgeJump': 'LedgeJump', 'ledgeTrumped': 'LedgeTrumped', 'respawn': 'Respawn', 'geodeHit': 'GeodeHit', 'breakerShot': 'BreakerShot',
})
assert all('Cairn_' + v in C for v in STATES.values()), [v for v in STATES.values() if 'Cairn_' + v not in C]
