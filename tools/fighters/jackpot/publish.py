"""Writes Jackpot's entry in models.json: which clip each state and move plays, where each blow lands, his stride lengths.  python publish.py"""
import json
import os

from acts import C, CLIP_OF, STATES

P = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../BrawlCircuit/Assets/StreamingAssets/data/models.json')
TALL = 1.05                                                         # his height in the model, hat and all but its crown
HELD = {'junkIdle1': 'IdleUmbrella', 'junkIdle2': 'IdleLid', 'junkIdle3': 'IdleBag', 'brollyFloat': 'Umbrella_Float'}      # (FighterView.Jackpot.cs)


def write(P):
    raw = open(P, encoding='utf-8', newline='').read()
    nl = '\r\n' if '\r\n' in raw else '\n'
    raw = raw.replace('\r\n', '\n')
    d = json.loads(raw)
    prof = d['profiles'].setdefault('jackpot', dict(file='assets/models/jackpot.glb', rig='jackpot', fit=1, look='painted', tintAmt=0, rimAmt=0.8, credit="Original Brawl Circuit fighter (built from the owner's key art by tools/fighters/jackpot)"))
    prof['strides'] = {k: round(C['Jackpot_' + STATES[k]][1] / TALL, 3) for k in ('walkSlow', 'walk', 'run', 'dash')}   # (in his heights)
    prof['keepLunge'] = sorted(m for m in CLIP_OF if not m.startswith(('getup', 'taunt', 'ledge')))
    prof['ledgeShift'] = [1.0, 0.0]                                 # (his fingers over the lip)
    prof['goodSide'] = 1
    d['rigs']['jackpot'] = {'anims': None, 'rootBone': 'hips', 'states': {**{k: 'Jackpot_' + v for k, v in {**STATES, **HELD}.items()}, 'clap': 'Jackpot_Clap'}, 'moves': {k: list(v) for k, v in CLIP_OF.items()}}
    ind = 2 if raw.startswith('{\n  "') else 1 if raw.startswith('{\n "') else None
    out = json.dumps(d, indent=ind, ensure_ascii=False) + ('\n' if raw.endswith('\n') else '')
    open(P, 'w', encoding='utf-8', newline='').write(out.replace('\n', nl))
    print(len(STATES), 'states,', len(CLIP_OF), 'moves', prof['strides'])


if __name__ == '__main__':
    write(P)
