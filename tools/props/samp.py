import json,struct,sys,numpy as np
def load(p):
    d=open(p,'rb').read(); n=struct.unpack('<I',d[12:16])[0]; return json.loads(d[20:20+n]),d[28+n:]
def acc(j,b,i):
    a=j['accessors'][i]; v=j['bufferViews'][a['bufferView']]; n={'SCALAR':1,'VEC3':3,'VEC4':4}[a['type']]; return np.frombuffer(b,'<f4',a['count']*n,v.get('byteOffset',0)+a.get('byteOffset',0)).reshape(-1,n)
def M(t,q,s):
    x,y,z,w=q; R=np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]]); m=np.eye(4); m[:3,:3]=R*np.array(s); m[:3,3]=t; return m
class G:
    def __init__(s,p):
        s.j,s.b=load(p); s.N=s.j['nodes']; s.par={k:i for i,n in enumerate(s.N) for k in n.get('children',[])}; s.name={n.get('name'):i for i,n in enumerate(s.N)}
    def pose(s,clip,t):
        a=next(x for x in s.j['animations'] if x['name']==clip); T=[[n.get('translation',[0,0,0]),n.get('rotation',[0,0,0,1]),n.get('scale',[1,1,1])] for n in s.N]
        for ch in a['channels']:
            k={'translation':0,'rotation':1,'scale':2}.get(ch['target']['path'])
            if k is None: continue
            sm=a['samplers'][ch['sampler']]; tt=acc(s.j,s.b,sm['input'])[:,0]; v=acc(s.j,s.b,sm['output']); i=min(len(tt)-1,int(np.searchsorted(tt,t))); T[ch['target']['node']][k]=v[i]
        s.end=float(tt[-1])
        def W(i): m=M(*T[i]); return W(s.par[i])@m if i in s.par else m
        return W
    def at(s,clip,t,names):
        W=s.pose(clip,t); return {n:[round(float(W(s.name[n])[k,3]),2) for k in(2,1,0)] for n in names}   # f,u,l
if __name__=='__main__':
    g=G('old/darwin.glb')
    for t in np.arange(0,3,.2): print('%.1f'%t,g.at('Darwin_V3_FinalSmash_LairSequence',t,['hand.r','hand.l','hips','head']),round(g.end,2))
    print('hang',g.at('Darwin_V3_State_Ledge_Hang',0,['hand.r','hand.l','hips'])); 
    for c in('Darwin_V3_Special_Neutral','Darwin_V3_Special_Down_GauntletBuildRight'):
        for t in(0,.3,.5,1,2,3,4,5): print(c,t,g.at(c,t,['hand.r','hand.l','hips','lowerarm.r']),round(g.end,2))
    k=G('old/duddud.glb'); print('kh',k.at('Koko_V5_ledge_hang',0,['hand.r','hand.l','hips']))
