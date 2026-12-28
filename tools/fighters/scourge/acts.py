"""Every clip of Scourge's besides his approved loops (clips.py), by what it's for, and which one the game plays when."""
from basics import C, CLIP_OF  # noqa: F401
import movement  # noqa: F401
import hurt  # noqa: F401
import away  # noqa: F401
import ground  # noqa: F401
import aerials  # noqa: F401
import specials  # noqa: F401
import throws  # noqa: F401
import emotes  # noqa: F401

STATES = {
    'idle': 'Idle', 'idleFidget': 'IdleFidget', 'walkSlow': 'Walk', 'walk': 'Jog', 'run': 'Sprint', 'dash': 'Sprint', 'initialDash': 'InitialDash', 'dashTurn': 'DashTurn', 'skid': 'Skid', 'runTurn': 'RunTurn', 'turn': 'Turn',
    'crouchDown': 'CrouchDown', 'crouch': 'Crouch', 'crouchUp': 'CrouchUp', 'jumpSquat': 'JumpSquat', 'air': 'Air', 'fall': 'Fall', 'djump': 'DoubleJump', 'land': 'Land', 'landFallSpecial': 'LandHard', 'fallSpecial': 'FallSpecial', 'airDodge': 'AirDodge',
    'shieldOn': 'ShieldOn', 'shield': 'Shield', 'shieldOff': 'ShieldOff', 'shieldHit': 'ShieldHit', 'shieldBreak': 'ShieldBreak', 'dizzy': 'Dizzy', 'parry': 'Parry', 'spotDodge': 'SpotDodge', 'roll': 'Roll', 'rollBack': 'RollBack',
    'hit': 'Hit', 'hitHeavy': 'HitHeavy', 'hitFront': 'HitFront', 'hitBack': 'HitBack', 'hitAbove': 'HitAbove', 'hitBelow': 'HitBelow', 'hitAir': 'HitAir', 'hitStagger': 'HitStagger', 'launch': 'Launch', 'tumble': 'Tumble', 'thrown': 'Thrown',
    'captured': 'Captured', 'capturedHit': 'CapturedHit', 'stuck': 'Stuck', 'lieDown': 'LieDown', 'lie': 'Lie', 'lieFaceDown': 'LieFaceDown',
    'getUp': 'GetUp', 'getUpDown': 'GetUpDown', 'getUpTrip': 'GetUpTrip', 'tech': 'Tech', 'techRoll': 'TechRoll', 'techRollBack': 'TechRollBack', 'grabHold': 'GrabHold',
    'hang': 'LedgeHang', 'ledgeWait': 'LedgeHang', 'ledgeCatch': 'LedgeCatch', 'ledgeGetup': 'LedgeGetup', 'ledgeRoll': 'LedgeRoll', 'ledgeJump': 'LedgeJump', 'ledgeTrumped': 'LedgeTrumped', 'respawn': 'Respawn',
}
# without the anchor (the game asks for 'away:<state>' first while it's out: FighterView.Scourge); the rest are the same clip with his sleeve empty
STATES |= {'away:' + k: 'Away' + v for k, v in {
    'idle': 'Idle', 'idleFidget': 'Idle', 'walkSlow': 'Walk', 'walk': 'Jog', 'run': 'Sprint', 'dash': 'Sprint', 'initialDash': 'Dash', 'dashTurn': 'Turn', 'runTurn': 'Turn', 'turn': 'Turn', 'skid': 'Skid', 'crawl': 'Crawl', 'crouchDown': 'CrouchDown', 'crouch': 'Crouch', 'crouchUp': 'CrouchUp',
    'jumpSquat': 'Jump', 'air': 'Air', 'fall': 'Fall', 'djump': 'DoubleJump', 'land': 'Land', 'hang': 'LedgeHang', 'ledgeWait': 'LedgeHang', 'ledgeCatch': 'LedgeCatch', 'grabHold': 'GrabHold'}.items()}
