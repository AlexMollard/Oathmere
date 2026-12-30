"""Fit the drawn heads and hairstyles to the game rig, and slim its heroic build to match them."""
from __future__ import annotations
from pathlib import Path
import numpy as np

ART=Path(__file__).resolve().parent/'art/anime-heads'
SCALE=1.17
# Rig height the metric 1.75 m prefab scale is measured from.
CROWN=1.8100767135620117
# Each style was drawn over one skull; refit it to the other.
FIT={('swept',0):.955,('tousled',1):1.075,('shaggy',1):1.075}
# Wardrobe order; the saved appearance stores this index.
STYLES=('tousled','shaggy','swept','ponytail','long','cropped')
SHEET={'ponytail':'swept','long':'swept','cropped':'tousled'}
BUILD={'upperarm':(.84,.90),'lowerarm':(.86,.92),'thigh':(.88,.95),'calf':(.90,.96),'spine':(.90,.97)}

def smooth(a,b,x):
    t=np.clip((x-a)/(b-a),0,1);return t*t*(3-2*t)
def load(name):
    with np.load(ART/'heads.npz') as data:g={k.split('.')[-1]:data[k] for k in data.files if k.rsplit('.',1)[0]==name}
    return {k:v.astype(int if k=='T' else float) for k,v in g.items()}
def normals(P,T):
    n=np.zeros_like(P);face=np.cross(P[T[:,1]]-P[T[:,0]],P[T[:,2]]-P[T[:,0]])
    for i in range(3):np.add.at(n,T[:,i],face)
    return n/np.maximum(np.linalg.norm(n,axis=1)[:,None],1e-12)
def tail():
    """A tied, tapering bundle; every lock follows the same fall with its own offset."""
    P,UV,T=[],[],[];rng=np.random.default_rng(5);rings,sides=14,7
    for lock in range(11):
        angle=lock*2.399;spread=.020*np.sqrt(lock/11);length=rng.uniform(.86,1.04);base=len(P)
        for i in range(rings):
            t=i/(rings-1);s=t*length;fall=np.array([.014*np.sin(3*s+lock),.150+.050*np.sin(min(s*4,np.pi/2))-.36*s**1.5,-.105-.085*np.sin(min(s*3,np.pi/2))+.030*s])
            swell=1+2.3*np.sin(np.pi*min(t*1.25,1))*.55;centre=fall+np.array([np.cos(angle),0,np.sin(angle)])*spread*swell;radius=.0165*(1.05+.35*np.sin(np.pi*t))*max(1-t**3,.02)
            for k in range(sides):
                a=k*2*np.pi/sides;P.append(centre+radius*np.array([np.cos(a),.25*np.sin(a),np.sin(a)]));UV.append((.04+.45*k/(sides-1),.03+.94*t))
        for i in range(rings-1):
            for k in range(sides):
                a,b=base+i*sides+k,base+i*sides+(k+1)%sides;T+=[(a,b,a+sides),(b,b+sides,a+sides)]
    P,T=np.array(P),np.array(T);return {'P':P,'UV':np.array(UV),'T':T,'N':normals(P,T)}
def style(name):
    """Return the lock geometry in head space and how much each vertex follows the back instead of the skull."""
    g=load('hair.'+SHEET.get(name,name));P=g['P'].copy();back=smooth(.035,-.02,P[:,2]);below=np.clip(.055-P[:,1],0,None);hang=np.zeros(len(P))
    if name=='cropped':P[:,1]+=below*.60*back;P[:,2]+=below*.25*back
    elif name=='ponytail':P[:,1]+=below*.85*back;P[:,2]+=below*.55*back;P[:,0]*=1-.25*smooth(0,.10,below)*back
    elif name=='long':
        fall=below*back;P[:,1]-=fall*2.5;P[:,2]-=.030*smooth(0,.05,fall)+fall*.20;P[:,0]*=1+.16*smooth(0,.08,fall);hang=smooth(.09,.34,.055-P[:,1])*back
    g['P']=P
    if name in ('long','cropped','ponytail'):g['N']=normals(P,g['T'])
    if name=='ponytail':
        more=tail();n=len(P);g={k:np.concatenate([g[k],more[k]+(n if k=='T' else 0)]) for k in ('P','UV','N','T')};hang=np.zeros(len(g['P']))
    return g,hang
def place(g,joints,weights,head):
    """Head-space geometry to the importer's rig-space attribute lists."""
    return {'POSITION':(g['P']*SCALE+head).tolist(),'NORMAL':g['N'].tolist(),'TEXCOORD_0':g['UV'].tolist(),'JOINTS_0':joints.astype(int).tolist(),'WEIGHTS_0':weights.tolist(),'indices':g['T'].ravel().tolist()}
def bind(first,second,share,count):
    joints=np.zeros((count,4),int);joints[:,0],joints[:,1]=first,second;weights=np.zeros((count,4));weights[:,1]=share;weights[:,0]=1-weights[:,1];return joints,weights
def head_part(body,part,names,world):
    g=load(('male','female')[body]+'.'+part)
    if part=='skin':
        # No style is bald, so the scalp can sit safely beneath the roots.
        P=g['P'];top=P[:,1].max();sink=(top-(CROWN-world[names.index('Head')][1,3])/SCALE)/(top-.09)*smooth(.095,.150,P[:,1]+.45*np.clip(-P[:,2],0,.09));g['P']=P+(np.array([0,.09,-.02])-P)*sink[:,None]
    share=np.clip(g['NECK']/np.maximum(g['NECK']+g['HEAD'],1e-6),0,1) if part=='skin' else np.zeros(len(g['P']))
    return place(g,*bind(names.index('Head'),names.index('neck_01'),share,len(g['P'])),world[names.index('Head')][:3,3])
def hair_part(index,body,names,world):
    name=STYLES[index];g,hang=style(name);g['P']=(g['P']-[0,.08,0])*FIT.get((SHEET.get(name,name),body),1)+[0,.08,0];return place(g,*bind(names.index('Head'),names.index('spine_03'),hang,len(g['P'])),world[names.index('Head')][:3,3])

def slim(g,body,names,world):
    """Draw each limb in towards its own bone; joints, lengths, hands and feet stay exact."""
    P=np.asarray(g['POSITION'],float);J=np.asarray(g['JOINTS_0'],int);W=np.asarray(g['WEIGHTS_0'],float);out=np.zeros_like(P);ends={'upperarm':'lowerarm','lowerarm':'hand','thigh':'calf','calf':'foot'}
    for joint,name in enumerate(names):
        weight=np.where(J==joint,W,0).sum(1);used=weight>0
        if not used.any():continue
        limb,_,side=name.rpartition('_');moved=P[used]
        if limb in ends:a,b,factor=world[joint][:3,3],world[names.index(ends[limb]+'_'+side)][:3,3],BUILD[limb][body]
        elif name.startswith('spine') or name=='pelvis':a,b,factor=world[names.index('spine_01')][:3,3],world[names.index('spine_03')][:3,3],BUILD['spine'][body]
        else:a=None
        if a is not None:
            d=(b-a)/np.linalg.norm(b-a);axis=a+((moved-a)@d)[:,None]*d;along=(moved-a)@d/np.linalg.norm(b-a)
            # Ease to the untouched joint at hands and feet so gloves and boots still meet the limb.
            ease=1-smooth(.70,1.0,along) if limb in ('lowerarm','calf') else np.ones(len(moved));moved=axis+(moved-axis)*(1-(1-factor)*ease)[:,None]
        out[used]+=moved*weight[used,None]
    g['POSITION']=(out/np.maximum(W.sum(1)[:,None],1e-9)).tolist();return g
