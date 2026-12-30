"""Sculpt and light the inventory icons so every item shares one hand, one lamp and one outline.

Run: py -3.13 tools/item_icons.py [names...]
"""
from __future__ import annotations
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path
import numpy as np
from PIL import Image, ImageFilter

ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'game/assets/ui/items'
SIZE=256
SCALE=2

# --- noise -----------------------------------------------------------------
def _hash(cell,seed):
    h=(cell[...,0]*374761393+cell[...,1]*668265263+cell[...,2]*2147483647+seed*1274126177)&0xffffffff
    h=((h^(h>>13))*1274126177)&0xffffffff
    return ((h^(h>>16))&0xffff)/65535.0
def noise(p,frequency,seed=0):
    q=p*frequency;base=np.floor(q).astype(np.int64);f=q-base;f=f*f*(3-2*f);total=0
    for x in (0,1):
        for y in (0,1):
            for z in (0,1):
                w=(f[...,0] if x else 1-f[...,0])*(f[...,1] if y else 1-f[...,1])*(f[...,2] if z else 1-f[...,2])
                total=total+w*_hash(base+np.array([x,y,z]),seed)
    return total
def fbm(p,frequency,seed=0,octaves=4):
    return sum(noise(p,frequency*2**i,seed+i)*.5**i for i in range(octaves))/(2-.5**(octaves-1))
def cells(p,frequency,seed=0):
    """Distance to the nearest scattered point: chips, hammer marks and broken rock."""
    q=p*frequency;base=np.floor(q).astype(np.int64);best=np.full(p.shape[:-1],9.0)
    for x in (-1,0,1):
        for y in (-1,0,1):
            for z in (-1,0,1):
                c=base+np.array([x,y,z])
                site=c+np.stack([_hash(c,seed+k) for k in range(3)],-1)
                best=np.minimum(best,np.linalg.norm(q-site,axis=-1))
    return best

# --- shapes ----------------------------------------------------------------
def box(p,half,r=.0):
    q=np.abs(p)-(np.asarray(half)-r)
    return np.linalg.norm(np.maximum(q,0),axis=-1)+np.minimum(q.max(-1),0)-r
def cylinder(p,radius,half,r=.0,axis=1):
    others=[i for i in range(3) if i!=axis]
    d=np.stack([np.linalg.norm(p[...,others],axis=-1)-radius+r,np.abs(p[...,axis])-half+r],-1)
    return np.linalg.norm(np.maximum(d,0),axis=-1)+np.minimum(d.max(-1),0)-r
def ellipsoid(p,radii):
    radii=np.asarray(radii);k=np.linalg.norm(p/radii,axis=-1)
    return (k-1)*radii.min()
def capsule(p,a,b,ra,rb):
    a,b=np.asarray(a),np.asarray(b);d=b-a
    t=np.clip(((p-a)@d)/(d@d),0,1)
    return np.linalg.norm(p-a-t[...,None]*d,axis=-1)-(ra+(rb-ra)*t)
def torus(p,major,minor,axis=1):
    others=[i for i in range(3) if i!=axis]
    return np.hypot(np.linalg.norm(p[...,others],axis=-1)-major,p[...,axis])-minor
def smooth(a,b,k):
    h=np.clip(.5+.5*(b-a)/k,0,1);return b+(a-b)*h-k*h*(1-h)
def turn(p,axis,degrees):
    a=np.radians(degrees);c,s=np.cos(a),np.sin(a);i,j=[(1,2),(2,0),(0,1)][axis]
    q=p.copy();q[...,i]=c*p[...,i]+s*p[...,j];q[...,j]=-s*p[...,i]+c*p[...,j];return q
def step(a,b,x):
    t=np.clip((x-a)/(b-a),0,1);return t*t*(3-2*t)

# --- materials: position, normal -> albedo, roughness, metalness, glow -------
def mix(a,b,t):return np.asarray(a)*(1-t[...,None])+np.asarray(b)*t[...,None]
def metal(base,tarnish,amount,rough=.36,seed=0):
    def make(p,n):
        wear=step(.50,.66,fbm(p,3.6,seed))*amount
        grime=step(.45,.75,fbm(p,11,seed+9))
        c=mix(base,tarnish,wear);c=c*(1-.45*grime[...,None])
        c=c*(.80+.35*noise(p,26,seed+4))[...,None];return c,rough+.35*wear+.15*grime,1-.75*wear,None
    return make
def wood(light,dark,seed=0):
    def make(p,n):
        g=fbm(p*np.array([7,.7,7]),2.2,seed);c=mix(dark,light,step(.36,.62,g));c=c*(1-.6*step(.60,.70,noise(p*np.array([9,.45,9]),3,seed+3)))[...,None]
        return c*(.72+.5*fbm(p,3,seed+5))[...,None],np.full(g.shape,.78),np.zeros(g.shape),None
    return make
def leather(color,pitch=9.0,seed=0):
    def make(p,n):
        s=.5+.5*np.sin((p[...,1]*pitch+np.arctan2(p[...,2],p[...,0])/(2*np.pi))*2*np.pi)
        c=np.asarray(color)*(.35+.8*s*(.7+.5*fbm(p,7,seed)))[...,None]
        return c,np.full(s.shape,.62),np.zeros(s.shape),None
    return make
STEEL=metal([.50,.53,.58],[.17,.15,.16],.45,.30,3)
IRON=metal([.17,.17,.19],[.13,.075,.05],.8,.48,5)
BRONZE=metal([.50,.285,.115],[.075,.115,.095],.95,.34,7)
COPPER=metal([.60,.235,.115],[.07,.17,.145],.90,.36,11)
GOLD=metal([.80,.52,.17],[.24,.13,.05],.8,.32,13)
ASH=wood([.35,.235,.14],[.12,.075,.045],2)
WRAP=leather([.27,.125,.08])

# --- items: list of (distance function, material); +y is up before the pose --
def blade(half,length,thick,base=0.0,leaf=0.0,hook=0.0,serrate=0.0,fuller=True,seed=1):
    def f(p):
        q=p.copy();t=np.clip((q[...,1]-base)/length,0,1);q[...,0]=q[...,0]-hook*t*t
        w=half*(1-.30*t+leaf*np.sin(np.pi*np.clip(t*1.15,0,1)))*np.where(t>.80,np.sqrt(np.clip((1-t)/.20,0,1)),1)
        w=w-.012*step(.63,.80,noise(q*np.array([0,1,0])+3,17,seed))-serrate*np.abs((q[...,1]*7.5)%1-.5)*(q[...,0]<0)
        x=np.abs(q[...,0]);section=thick*np.clip(1-x/np.maximum(w,.012),0,1)**.8
        if fuller:section=section-.030*step(.045,.0,x)*step(.86,.70,t)
        d=np.maximum(np.abs(q[...,2])-section,x-w)
        return np.maximum(d,np.maximum(base-q[...,1],q[...,1]-base-length))*.42
    return f
def hilt(guard,metal_,grip=WRAP,curl=.05,pommel=.085):
    def bar(p):
        q=p.copy();q[...,1]=q[...,1]+.42-curl*(q[...,0]/guard)**2*2.2
        return smooth(box(q,[guard,.045,.055],.03),np.minimum(ellipsoid(q-np.array([guard,0,0]),[.07,.07,.07]),ellipsoid(q+np.array([guard,0,0]),[.07,.07,.07])),.05)*.8
    def handle(p):
        return cylinder(p-np.array([0,-.68,0]),.062+.006*np.sin(p[...,1]*9*2*np.pi+np.arctan2(p[...,2],p[...,0])),.24,.02)*.8
    def knob(p):return smooth(ellipsoid(p-np.array([0,-.99,0]),[pommel,pommel*.9,pommel*.8]),cylinder(p-np.array([0,-.91,0]),.05,.04),.04)*.8
    return [(bar,metal_),(handle,grip),(knob,metal_)]
def edged(base,bright=(.80,.76,.68),half=.17):
    """The honed edge catches light where the tarnish has been ground away."""
    def make(p,n):
        c,r,m,g=base(p,n);e=step(.45,.9,np.abs(n[...,0]))
        return mix(c,bright,.0*e+.30*e),r-.08*e,m,g
    return make
def bronze_sword():return [(blade(.120,1.50,.055,-.40,.20,seed=2),edged(BRONZE,(.95,.68,.36))),*hilt(.27,BRONZE,curl=.05)]
def tempered_sword():
    base=edged(STEEL,(.86,.90,.98))
    def tempered(p,n):
        c,r,m,g=base(p,n);t=step(.02,.13,np.abs(p[...,0]))*step(-.3,.4,p[...,1])
        return mix(c,[.30,.33,.55],.42*t),r-.08,m,g
    return [(blade(.108,1.62,.050,-.40,0,seed=8),tempered),*hilt(.31,IRON,leather([.10,.085,.11]),curl=.07),
            (lambda p:ellipsoid(p-np.array([0,-.42,.07]),[.045,.045,.035]),lambda p,n:(np.full(p.shape,[.45,.05,.04]),np.full(p.shape[:-1],.12),np.zeros(p.shape[:-1]),None))]
def warden_blade():
    iron=metal([.105,.125,.125],[.055,.085,.065],.7,.40,21)
    def cursed(p,n):
        c,r,m,_=edged(iron,(.40,.52,.47))(p,n);t=(p[...,1]+.36)/1.4;x=p[...,0]+.18*np.clip(t,0,1)**2
        rune=step(.030,.010,np.abs(x-.030*np.sign(np.sin(t*46))*(np.sin(t*23)>-.2)))*step(.03,.08,t)*step(.80,.68,t)
        vein=step(.035,.0,np.abs(fbm(p,5,31)-.5))*.22
        return c,r,m,np.asarray([.16,1.0,.50])*(rune*1.15+vein*step(.9,.2,t))[...,None]
    def thorns(p):
        d=np.full(p.shape[:-1],9.)
        for s in (-1,1):
            d=np.minimum(d,capsule(p,[s*.05,-.42,0],[s*.30,-.36,0],.062,.040));d=np.minimum(d,capsule(p,[s*.29,-.37,0],[s*.40,-.14,.0],.042,.006))
            d=np.minimum(d,capsule(p,[s*.16,-.40,0],[s*.24,-.60,.02],.034,.004))
        return smooth(d,ellipsoid(p-np.array([0,-.42,0]),[.10,.09,.09]),.05)*.8+.010*noise(p,16,4)
    grip=wood([.17,.12,.085],[.045,.035,.03],8)
    return [(blade(.135,1.52,.062,-.36,.10,-.18,.075,False,12),cursed),(thorns,iron),
            (lambda p:(np.minimum(capsule(p,[.035*np.sin(0),-.46,.0],[0,-.92,0],.055,.05),torus(turn(p-np.array([0,-.62,0]),0,18),.055,.022))+.008*noise(p,14,3))*.8,grip),
            (lambda p:ellipsoid(p-np.array([0,-1.0,0]),[.085,.10,.08]),lambda p,n:(np.full(p.shape,[.04,.12,.08]),np.full(p.shape[:-1],.10),np.zeros(p.shape[:-1]),np.asarray([.05,.55,.26])*step(.3,1,n[...,2])[...,None]))]
def haft(p,top=.92,bottom=-1.05):
    q=p.copy();q[...,0]=q[...,0]-.045*np.sin((q[...,1]+1)*1.7);knot=.018*fbm(q*np.array([1,.4,1]),6,3)
    return (np.minimum(capsule(q,[0,bottom,0],[0,top,0],.074,.066),ellipsoid(q-np.array([0,bottom,0]),[.10,.10,.095]))-knot)*.8
def binding(at,half,r=.092):
    return lambda p:cylinder(p-np.array([.045*np.sin((at+1)*1.7),at,0]),r+.008*np.sin(p[...,1]*13*2*np.pi),half,.02)*.7
def bronze_axe():
    def head(p):
        q=p-np.array([0,.62,0]);x=q[...,0];t=np.clip((x-.02)/.56,0,1)
        top=.13+.17*t**1.6;low=.13+.42*t**1.7;y=q[...,1]
        arc=np.maximum(x-.62+.30*(y+.12)**2,-.13-x)
        d=np.maximum(np.maximum(y-top,-low-y),np.maximum(np.abs(q[...,2])-(.105*(1-t)+.010),arc))
        return smooth(d,cylinder(q-np.array([0,-.01,0]),.125,.16,.03),.05)*.5+.006*cells(p,7,3)
    def keen(p,n):
        c,r,m,g=BRONZE(p,n);x,y=p[...,0],p[...,1]-.62;e=step(.12,.045,.62-.30*(y+.12)**2-x)
        return mix(c,[.98,.74,.42],.75*e),r-.12*e,np.maximum(m,e),g
    return [(haft,ASH),(head,keen),(binding(-.72,.20),WRAP),(binding(.34,.06,.088),leather([.30,.26,.19],14)),
            (lambda p:box(turn(p-np.array([.045*np.sin(1.92*1.7),.90,0]),2,8),[.03,.05,.055],.01),IRON)]
def bronze_pickaxe():
    def head(p):
        q=p-np.array([.02,.66,0]);x=q[...,0];y=q[...,1]+.42*x*x+.05*np.abs(x);t=np.clip(np.abs(x)/.74,0,1)
        h=.105*(1-t)**.75+.012;z=np.where(x>0,.095*(1-t)+.008,.085*(1-t)+.030)
        d=np.maximum(np.maximum(np.abs(y)-np.where(x>0,h,.085*(1-t)+.050),np.abs(q[...,2])-z),np.abs(x)-np.where(x>0,.74,.62))
        return smooth(d,box(q,[.115,.125,.12],.03),.06)*.55+.006*cells(p,7,5)
    def keen(p,n):
        c,r,m,g=BRONZE(p,n);e=step(.50,.72,np.abs(p[...,0]));return mix(c,[.95,.70,.40],.6*e),r-.1*e,m,g
    return [(haft,ASH),(head,keen),(binding(-.72,.20),WRAP),(binding(.40,.06,.088),leather([.30,.26,.19],14))]
def coins():
    parts=[]
    def coin(at,tilt,spin,seed):
        def local(p):return turn(turn(p-np.asarray(at),0,tilt),1,spin)
        def f(p):
            q=local(p);r=np.linalg.norm(q[...,[0,2]],axis=-1);a=np.arctan2(q[...,2],q[...,0])
            d=cylinder(q,.36+.010*np.sin(a*5+seed)+.008*np.sin(a*11),.040,.014)
            relief=.016*step(.31,.335,r)
            willow=np.minimum(np.abs(np.maximum(np.hypot(q[...,0],q[...,2])-.19,.17-np.hypot(q[...,0]-.075,q[...,2]))),np.maximum(np.hypot(q[...,0]-.09,q[...,2])-.035,0))
            return (d-relief-.014*step(.030,.012,willow)*(r<.27))*.7
        return f,metal([.78,.50,.17] if seed%3 else [.66,.32,.15],[.20,.11,.05],.75,.30,40+seed)
    for i in range(4):parts.append(coin([-.36+.03*(i%2),-.52+i*.088,-.10+.02*i],4*(i%2)-2,40*i,i+1))
    for i in range(2):parts.append(coin([.42-.03*i,-.52+i*.088,-.22],3*i,70*i,i+6))
    parts.append(coin([.28,-.22,.34],58,20,9));parts.append(coin([-.20,-.50,.62],8,130,4));return parts
def rock_form(p,seed):
    q=p*np.array([.95,1.05,1.0]);return (np.linalg.norm(q,axis=-1)-.72-.20*(cells(p,1.7,seed)-.5)-.055*(cells(p,4.3,seed+7)-.5)-.02*fbm(p,12,seed))*.6
def copper_ore():
    def make(p,n):
        seam=np.abs(fbm(p*np.array([1,1.5,1]),1.9,5)-.52)+.09*step(.62,.40,noise(p,2.1,17));v=step(.075,.030,seam);green=step(.10,.06,seam)*(1-v)*step(.35,.6,noise(p,6,3))
        stone=mix([.085,.082,.090],[.20,.185,.175],fbm(p,5,2));c=mix(stone,[.72,.27,.12],v);c=mix(c,[.10,.36,.30],.8*green)
        return c,.85-.55*v,v,None
    return [(lambda p:rock_form(p,3)-.012*step(.060,.02,np.abs(fbm(p*np.array([1,1.5,1]),1.9,5)-.52)),make),
            (lambda p:rock_form((p-np.array([.52,-.56,.40]))*2.7,9)/2.7,make),(lambda p:rock_form((p-np.array([-.60,-.62,.30]))*3.6,12)/3.6,make)]
def copper_bar():
    def ingot(at,spin):
        def f(p):
            q=turn(p-np.asarray(at),1,spin);s=1-.30*np.clip((q[...,1]+.15)/.30,0,1)
            r=np.stack([q[...,0]/s,q[...,1],q[...,2]/(s*.98)],-1)
            return (box(r,[.62,.15,.27],.05)+.040*step(.10,.06,np.abs(np.hypot(q[...,0]*.9,q[...,2])-.0)-.02)*(q[...,1]>.08)-.010*fbm(p,8,3)+.006*cells(p,9,2))*.6
        return f
    return [(ingot([0,-.30,.32],24),COPPER),(ingot([.06,-.30,-.34],24),metal([.66,.27,.13],[.12,.27,.24],.8,.4,61)),(ingot([.0,.02,.0],-32),metal([.82,.36,.18],[.14,.33,.28],.55,.33,63))]
def bread():
    def loaf(p):
        q=p-np.array([0,-.12,0]);d=ellipsoid(q,[.80,.46,.56]);d=smooth(d,box(q+np.array([0,.20,0]),[.64,.13,.42],.12),.12);d=np.maximum(d,-q[...,1]-.34)
        cut=np.minimum.reduce([np.abs(q[...,0]*.82+q[...,2]*.5-o) for o in (-.36,0,.36)])
        return (d+.085*step(.10,.0,cut)*step(.05,.30,q[...,1])-.018*fbm(p,6,2))*.6
    def crust(p,n):
        q=p-np.array([0,-.12,0]);cut=np.minimum.reduce([np.abs(q[...,0]*.82+q[...,2]*.5-o) for o in (-.36,0,.36)])
        open_=step(.085,.03,cut)*step(.05,.30,q[...,1]);bake=fbm(p,3,4)
        c=mix([.40,.185,.065],[.17,.065,.025],step(.35,.75,bake+.25*(q[...,1]<-.1)));c=mix(c,[.80,.58,.33],open_);flour=step(.52,.72,fbm(p,9,8))*step(.45,.9,n[...,1])*(1-open_)
        return mix(c,[.80,.74,.64],.55*flour),.62+.3*np.maximum(open_,flour),np.zeros(bake.shape),None
    return [(loaf,crust)]
def willow_logs():
    parts=[]
    def log(a,b,r,seed):
        a,b=np.asarray(a,float),np.asarray(b,float);d=(b-a)/np.linalg.norm(b-a);L=np.linalg.norm(b-a)
        u=np.cross(d,[0,1,0]);u/=np.linalg.norm(u);v=np.cross(u,d)
        def frame(p):q=p-a;return q@u,q@v,q@d
        def f(p):
            x,y,z=frame(p);ang=np.arctan2(y,x);ridges=np.abs(np.sin(ang*7+1.6*noise(np.stack([ang*0,ang*0,z],-1),3,seed)+z*1.3))
            return np.maximum(np.hypot(x,y)-r+.035*ridges-.02*fbm(p,5,seed),np.maximum(-z,z-L))*.6
        def make(p,n):
            x,y,z=frame(p);end=(np.abs(n@d)>.7);q=np.hypot(x,y)
            rings=.5+.5*np.sin((q+.018*noise(p,6,seed))*92);crack=step(.018,.0,np.abs(y-.4*x))*(x>0)*step(.0,.05,q)
            heart=mix([.55,.39,.215],[.34,.205,.10],rings*.65);heart=mix(heart,[.10,.055,.03],np.maximum(crack,step(r-.05,r-.02,q)))
            bark=mix([.055,.043,.035],[.20,.150,.105],fbm(p,8,seed+3));moss=step(.55,.72,fbm(p,3.5,seed+6))*step(.1,.7,n[...,1]);bark=mix(bark,[.12,.16,.055],.75*moss)
            return np.where(end[...,None],heart,bark),np.full(q.shape,.85),np.zeros(q.shape),None
        return f,make
    parts+=[log([-.62,-.42,.62],[.42,-.42,-.62],.27,1),log([-.06,-.42,.80],[.92,-.42,-.40],.25,4),log([-.36,.03,.68],[.66,.03,-.52],.26,7)]
    mid=np.array([.13,-.20,.10]);axis=np.array([.66,0,-.78]);side=np.cross(axis,[0,1,0])
    centres=[((c-mid)@side,c[1]-mid[1]) for c in (np.array([-.10,-.42,0.]),np.array([.43,-.42,.20]),np.array([.15,.03,.08]))]
    def rope(p):
        # A constant distance outside the triangle of log centres is exactly a taut loop.
        q=p-mid;x,y,z=q@side,q[...,1],q@axis;reach=np.full(x.shape,9.)
        for (ax,ay),(bx,by) in zip(centres,centres[1:]+centres[:1]):
            u=np.clip(((x-ax)*(bx-ax)+(y-ay)*(by-ay))/((bx-ax)**2+(by-ay)**2),0,1);reach=np.minimum(reach,np.hypot(x-ax-u*(bx-ax),y-ay-u*(by-ay)))
        return np.minimum(np.hypot(reach-.285,z+.03),np.hypot(reach-.285,z-.05))*.6-.022
    parts.append((rope,leather([.30,.215,.12],20)));return parts

def ore_of(seam_,green_,seeds):
    def make(p,n):
        seam=np.abs(fbm(p*np.array([1,1.5,1]),1.9,seeds)-.52)+.09*step(.62,.40,noise(p,2.1,17));v=step(.085,.030,seam);rust=step(.13,.06,seam)*(1-v)
        c=mix(mix([.075,.078,.090],[.17,.17,.19],fbm(p,5,2)),seam_,v);return mix(c,green_,.8*rust),.82-.50*v,v,None
    return [(lambda p:rock_form(p,seeds)-.012*step(.060,.02,np.abs(fbm(p*np.array([1,1.5,1]),1.9,seeds)-.52)),make),(lambda p:rock_form((p-np.array([-.54,-.54,.42]))*2.6,9)/2.6,make),(lambda p:rock_form((p-np.array([.60,-.60,.34]))*3.4,12)/3.4,make)]
def iron_ore():return ore_of([.46,.47,.52],[.34,.13,.06],8)
def iron_bar():
    parts=copper_bar();return [(f,metal(c,[.20,.085,.05],a,.42,k)) for (f,_),c,a,k in zip(parts,([.30,.31,.35],[.36,.37,.41],[.44,.46,.51]),(.55,.45,.30),(61,64,67))]
def steel_bar():
    parts=copper_bar();return [(f,metal(c,[.055,.065,.10],a,.24,k)) for (f,_),c,a,k in zip(parts,([.20,.25,.34],[.27,.33,.43],[.38,.45,.56]),(.35,.25,.15),(71,74,77))]
def coal():
    def make(p,n):
        face=cells(p,3.1,4);gleam=step(.30,.75,fbm(p,2.6,9));band=.5+.5*np.sin(p[...,1]*26+5*fbm(p,3,2))
        c=mix([.012,.012,.016],[.060,.062,.078],.6*gleam+.4*band*step(.5,.2,face));return c,.60-.42*gleam,.25*gleam,None
    def lump(at,scale,seed):
        def f(p):
            q=turn((p-np.asarray(at))*scale,1,seed*40);d=rock_form(q,seed)
            for a in (0,2):r=turn(turn(q,a,23+seed*7),1,31);d=np.maximum(d,box(r,[.60,.56,.60],.02))
            return d/scale*.8
        return f
    return [(lump([.0,.10,0],1.15,5),make),(lump([-.56,-.46,.36],2.0,8),make),(lump([.56,-.48,.30],1.8,3),make),(lump([.05,-.62,.62],2.9,6),make)]
def oak_log(tint=(.78,.66,.58),rope=(.16,.10,.07)):
    parts=willow_logs()
    def deep(make):
        def f(p,n):c,r,m,g=make(p,n);return c*np.asarray(tint),r,m,g
        return f
    return [(f,deep(m)) for f,m in parts[:3]]+[(parts[3][0],leather(list(rope),20))]
def elm_log():return oak_log((.80,.86,.92),(.30,.10,.07))
def pelt(top,under,spots,seed):
    """A raw skin pinned flat: four legs, a tail stub and a torn, curling edge."""
    def outline(p):
        x,y=p[...,0],p[...,1];d=np.hypot(x/.46,(y+.02)/.66)-1;d=d*.46
        for ax,ay,bx,by,r in ((.25,.38,.66,.66,.13),(-.25,.38,-.66,.62,.13),(.27,-.42,.62,-.74,.12),(-.27,-.42,-.60,-.78,.12),(0,.50,.02,.84,.15),(0,-.55,.05,-.98,.06)):
            u=np.clip(((x-ax)*(bx-ax)+(y-ay)*(by-ay))/((bx-ax)**2+(by-ay)**2),0,1);d=smooth(d,np.hypot(x-ax-u*(bx-ax),y-ay-u*(by-ay))-r,.10)
        return d+.035*(fbm(np.stack([x,y,0*x],-1),5,seed)-.5)
    def f(p):
        o=outline(p);bow=.10*np.cos(p[...,0]*2.6)+.05*np.sin(p[...,1]*3+1)-.10*step(-.10,.02,o);fur=.006*np.abs(np.sin(p[...,1]*42+14*fbm(p,3,seed)))
        return np.maximum(o,np.abs(p[...,2]-bow)-.035-fur)*.55
    def make(p,n):
        o=outline(p);strand=.5+.5*np.sin(p[...,0]*60+9*fbm(p*np.array([3,1,1]),4,seed)+p[...,1]*18);c=mix(under,top,.35+.65*step(-.05,-.26,o))*(.60+.55*strand)[...,None]
        spine=step(.13,.02,np.abs(p[...,0]))*step(.75,.3,np.abs(p[...,1]));c=mix(c,np.asarray(spots),.6*spine);return mix(c,[.46,.24,.20],.8*step(-.030,-.004,o)),np.full(o.shape,.95),np.zeros(o.shape),None
    return [(f,make)]
def rat_hide():return pelt([.105,.080,.060],[.175,.130,.095],[.07,.055,.045],3)
def hound_hide():return pelt([.115,.11,.125],[.24,.215,.21],[.035,.033,.042],11)
def boar_hide():return pelt([.045,.034,.032],[.115,.078,.064],[.24,.20,.14],19)
def tanned(color,dark,seed):
    """Finished leather, rolled and tied."""
    def roll(p):
        r=np.hypot(p[...,1],p[...,2]);a=np.arctan2(p[...,1],p[...,2]);spiral=.050*np.abs(((r/.105-a/(2*np.pi))%1)-.5)*step(.80,.86,np.abs(p[...,0]))
        return np.maximum(r-.40-.018*np.sin(a+1)-.010*fbm(p,5,seed),np.abs(p[...,0])-.88+spiral+.02*noise(p,4,seed))*.7
    def flap(p):return box(p-np.array([0,-.385,.40]),[.86,.022,.36],.015)*.8-.004*fbm(p,6,seed)
    def make(p,n):
        g=fbm(p,14,seed);c=mix(dark,color,.25+.75*g);r=np.hypot(p[...,1],p[...,2]);end=np.abs(n[...,0])>.7;ring=.5+.5*np.sin((r/.105-np.arctan2(p[...,1],p[...,2])/(2*np.pi))*2*np.pi)
        c=np.where(end[...,None],c*(.35+.9*ring)[...,None],c*(.75+.35*fbm(p,2.4,seed+2))[...,None]);return c,np.full(r.shape,.58),np.zeros(r.shape),None
    def tie(x):return lambda p:np.maximum(np.abs(np.hypot(p[...,1],p[...,2])-.425)-.022,np.abs(p[...,0]-x)-.030)*.7
    return [(roll,make),(flap,make),(tie(-.42),leather([.10,.07,.05],16)),(tie(.42),leather([.10,.07,.05],16))]
def leather_roll():return tanned([.215,.108,.055],[.105,.050,.028],5)
def hound_leather():return tanned([.115,.092,.092],[.045,.038,.043],9)
def boar_leather():return tanned([.088,.040,.032],[.030,.016,.015],13)
def wight_bone():
    # Three finger bones, the middle one broken at the joint.
    def bone(at,length,r,lean):
        def f(p):
            q=turn(p-np.asarray(at),2,lean);d=capsule(q,[0,-length,0],[0,length,0],r*.62,r*.50)
            for y,w in ((-length,1.),(length,.85)):
                for s in (-1,1):d=smooth(d,np.linalg.norm(q-[s*r*.55*w,y,0],axis=-1)-r*.80*w,.07)
            return (d-.014*fbm(p,8,6))*.75
        return f
    def make(p,n):
        soot=step(.38,.68,fbm(p,2.4,7));c=mix([.52,.50,.45],[.050,.055,.066],soot);return mix(c,[.10,.34,.33],.55*step(.60,.78,fbm(p,5,3))),.50+.3*soot,np.zeros(soot.shape),None
    return [(bone([-.40,.02,0],.56,.20,16),make),(bone([.10,.06,.10],.62,.22,-6),make),(bone([.58,-.12,.0],.46,.18,-30),make)]
def ghoul_tooth():
    def tooth(at,scale,lean):
        def f(p):
            q=turn((p-np.asarray(at))/scale,2,lean);t=np.clip((q[...,1]+.75)/1.6,0,1);x=q[...,0]-.34*t*t;r=.25*(1-t)**.75*(1+.16*np.sin(np.arctan2(q[...,2],x)*3));return np.maximum(np.hypot(x,q[...,2]*1.15)-r-.012*fbm(p,9,3),np.abs(q[...,1]-.05)-.80)*.55*scale
        return f
    def make(p,n):
        low=step(-.10,-.62,p[...,1]);c=mix([.66,.58,.43],[.36,.26,.15],fbm(p*np.array([3,.8,3]),3,2));return mix(c,[.17,.035,.03],low*(.45+.55*fbm(p,5,6))),.42+.3*low,np.zeros(low.shape),None
    return [(tooth([-.10,.02,0],1.0,8),make),(tooth([.42,-.36,.24],.52,-26),make)]
def fish(back,belly,stripe,cooked,deep,seed):
    """One fish on its side; cooking browns the skin and scores it to the bone."""
    def half(x):return deep*np.sqrt(np.clip(1-((x-.08)/.80)**2,0,1))*(1-.30*step(-.15,-.72,x))
    def body(p):
        x,y,z=p[...,0],p[...,1],p[...,2];h=half(np.clip(x,-.70,.87))+.018;d=(np.sqrt((y/h)**2+(z/(h*.50))**2)-1)*h*.55;d=np.maximum(d,np.abs(x-.08)-.80)
        cut=np.minimum.reduce([np.abs(x+y*.35-o) for o in (-.28,0.,.28)]) if cooked else np.full(x.shape,1.);return (d+.035*step(.030,.0,cut)*step(.0,.08,z))*.7
    def fin(points,thick):
        P=np.asarray(points,float)
        def f(p):
            x,y=p[...,0],p[...,1];d=np.full(x.shape,9.);inside=np.ones(x.shape)
            for i in range(len(P)):
                a,b=P[i],P[(i+1)%len(P)];e=b-a;u=np.clip(((x-a[0])*e[0]+(y-a[1])*e[1])/(e@e),0,1);d=np.minimum(d,np.hypot(x-a[0]-u*e[0],y-a[1]-u*e[1]));cond=((y>=a[1])&(y<b[1]))|((y<a[1])&(y>=b[1]));cross=x<(b[0]-a[0])*(y-a[1])/np.where(b[1]==a[1],1e-9,b[1]-a[1])+a[0];inside=np.where(cond&cross,-inside,inside)
            return np.maximum(d*inside,np.abs(p[...,2])-thick-.010*np.sin((x*3+y*7)*9))*.6
        return f
    def skin(p,n):
        x,y=p[...,0],p[...,1];h=half(np.clip(x,-.70,.87))+.018;t=y/h;c=mix(belly,back,step(-.35,.45,t+.25*(fbm(p,4,seed)-.5)));scale=np.abs(np.sin(x*34+np.floor(y*30)*np.pi/2))*step(.62,.45,x);c=c*(.80+.35*scale)[...,None]
        c=mix(c,stripe,.65*step(.35,.75,np.sin(x*15+noise(p,3,seed)*2))*step(-.2,.3,t)*step(.55,.40,x)*(0 if cooked else 1));gill=step(.020,.0,np.abs(x-.52+.35*(y*y)/deep));c=mix(c,[.10,.03,.03],.8*gill)
        if cooked:
            cut=np.minimum.reduce([np.abs(x+y*.35-o) for o in (-.28,0.,.28)]);c=mix(c,[.05,.025,.015],.75*step(.45,.75,fbm(p,4,seed+5)));c=mix(c,[.78,.62,.44],step(.034,.018,cut)*step(.0,.05,n[...,2]))
        eye=np.hypot(x-.68,y-.05);c=mix(c,[.62,.50,.20] if not cooked else [.70,.66,.58],step(.062,.050,eye));c=mix(c,[.01,.01,.012],step(.036,.028,eye));wet=.24 if not cooked else .55;return c,np.full(x.shape,wet),.35*np.ones(x.shape)*(0 if cooked else 1),None
    def web(p,n):c=mix(np.asarray(back)*.8,np.asarray(stripe)*1.3,.5+.5*np.sin((p[...,0]*3+p[...,1]*7)*9));return c,np.full(c.shape[:-1],.5),np.zeros(c.shape[:-1]),None
    return [(body,skin),(fin([(-.66,.02),(-1.02,deep*1.05),(-.93,0),(-1.02,-deep*1.05)],.014),web),(fin([(-.35,deep*.72),(-.12,deep*1.55),(.34,deep*.88)],.012),web),(fin([(-.30,-deep*.70),(-.36,-deep*1.30),(.0,-deep*.90)],.012),web)]
def raw_minnow():return fish([.065,.090,.110],[.36,.38,.38],[.03,.045,.06],False,.21,3)
def minnow():return fish([.15,.065,.028],[.34,.18,.075],[.10,.05,.02],True,.21,3)
def raw_perch():return fish([.075,.090,.045],[.36,.31,.21],[.018,.024,.018],False,.33,8)
def perch():return fish([.16,.070,.028],[.36,.19,.075],[.11,.05,.02],True,.33,8)
def raw_pike():return fish([.045,.075,.048],[.40,.38,.24],[.30,.31,.16],False,.17,14)
def pike():return fish([.14,.062,.026],[.38,.21,.085],[.09,.04,.018],True,.17,14)
def joint(skin,flesh,fat,cooked):
    """A thick cut on the bone, tied once around."""
    def meat(p):
        q=p-np.array([.14,0,0]);d=ellipsoid(q,[.66,.52,.40]);d=smooth(d,ellipsoid(q-[-.42,-.02,0],[.36,.34,.30]),.16);d=np.maximum(d,q[...,2]-.24)
        return (d-.022*fbm(p,6,4)+.030*step(.05,.0,np.abs(q[...,0]+.12*q[...,1]-.10)))*.7
    def make(p,n):
        q=p-np.array([.14,0,0]);r=np.hypot(q[...,0]/.66,q[...,1]/.52);cut=step(.16,.21,q[...,2]);grain=fbm(p*np.array([1,3,1]),6,5)
        c=np.asarray(skin)*(.65+.7*fbm(p,5,8))[...,None];face=mix(flesh,np.asarray(flesh)*.45,step(.35,.70,grain));face=mix(face,fat,step(.76,.84,r));face=mix(face,fat,.75*step(.060,.02,np.abs(fbm(p,2.4,11)-.5)))
        c=mix(c,face,cut)
        if cooked:c=mix(c,[.018,.010,.008],.8*step(.52,.72,fbm(p,4,2)))
        return c,np.where(cut>.5,.30 if not cooked else .42,.55),np.zeros(r.shape),None
    def shaft(p):
        d=capsule(p,[-.50,-.02,-.02],[-1.0,-.10,-.02],.085,.075)
        for y in (.03,-.20):d=smooth(d,np.linalg.norm(p-[-1.04,y,-.02],axis=-1)-.105,.05)
        return d*.9
    def ivory(p,n):return mix([.62,.54,.40],[.34,.20,.12],fbm(p,5,3)),np.full(p.shape[:-1],.45),np.zeros(p.shape[:-1]),None
    def cord(p):q=p-np.array([.14,0,0]);return np.maximum(np.abs(ellipsoid(q,[.685,.545,.425]))-.020,np.abs(q[...,0]+.12*q[...,1]-.10)-.024)*.6
    return [(meat,make),(shaft,ivory),(cord,leather([.40,.31,.19],20))]
def raw_boar():return joint([.23,.075,.062],[.36,.045,.040],[.66,.50,.41],False)
def roast_boar():return joint([.115,.042,.018],[.30,.115,.060],[.52,.31,.14],True)
def fish_stew():
    def bowl(p):
        q=p-np.array([0,.10,0]);d=np.maximum(np.abs(ellipsoid(q,[.88,.72,.88])+.045)-.045,q[...,1]);foot=cylinder(p-np.array([0,-.60,0]),.34,.07,.02);return np.minimum(d,foot)*.7-.004*fbm(p,8,2)
    def broth(p):return (cylinder(p-np.array([0,-.04,0]),.79,.03)-.010*fbm(p,5,3))*.8
    def soup(p,n):
        fatty=step(.60,.72,cells(p,5.5,6)*0+fbm(p,6,6));herb=step(.13,.08,cells(p*np.array([1,.3,1]),8,9));c=mix([.33,.175,.062],[.62,.40,.15],fatty);return mix(c,[.085,.15,.035],herb),np.full(fatty.shape,.18),np.zeros(fatty.shape),None
    def chunk(at,size,yaw):return lambda p:(box(turn(p-np.asarray(at),1,yaw),size,.05)-.020*fbm(p,7,4))*.8
    def white(p,n):return mix([.66,.55,.38],[.40,.25,.12],fbm(p*np.array([4,1,1]),4,5)),np.full(p.shape[:-1],.40),np.zeros(p.shape[:-1]),None
    parts=[(bowl,wood([.205,.115,.060],[.075,.040,.024],7)),(broth,soup)]
    return parts+[(chunk(a,s,y),white) for a,s,y in (([-.30,.02,.18],[.20,.07,.12],20),([.24,.03,-.10],[.17,.08,.13],-35),([.10,.02,.42],[.16,.06,.10],65),([-.18,.03,-.36],[.18,.07,.11],-10))]
def pike_pie():
    def crust(p):
        q=p-np.array([0,-.10,0]);a=np.arctan2(q[...,2],q[...,0]);r=np.hypot(q[...,0],q[...,2]);top=ellipsoid(q-[0,.02,0],[.80,.36,.80]);rim=torus(q,.78,.085+.0*a)-.026*np.sin(a*22);side=np.maximum(r-.74-.22*q[...,1],np.abs(q[...,1]+.18)-.20)
        d=smooth(np.minimum(np.maximum(top,-q[...,1]),side),rim,.05);slit=np.minimum.reduce([np.abs(q[...,0]*np.cos(t)+q[...,2]*np.sin(t)) for t in (0,np.pi/3,2*np.pi/3)])
        return (d+.060*step(.045,.0,slit)*step(.42,.30,r)*step(.05,.12,q[...,1])-.016*fbm(p,6,3))*.55
    def make(p,n):
        q=p-np.array([0,-.10,0]);r=np.hypot(q[...,0],q[...,2]);slit=np.minimum.reduce([np.abs(q[...,0]*np.cos(t)+q[...,2]*np.sin(t)) for t in (0,np.pi/3,2*np.pi/3)]);hole=step(.050,.02,slit)*step(.42,.32,r)*step(.05,.12,q[...,1])
        bake=fbm(p,3,4);c=mix([.50,.26,.095],[.20,.080,.028],step(.38,.75,bake));c=mix(c,[.13,.050,.020],.55*step(.80,.88,r));return mix(c,[.075,.030,.016],hole),.42+.2*bake,np.zeros(r.shape),None
    return [(crust,make)]

def plain(color,rough=.8):return lambda p,n:(np.asarray(color)*(.65+.6*fbm(p,9,3))[...,None],np.full(p.shape[:-1],rough),np.zeros(p.shape[:-1]),None)
def placed(parts,scale=1.,offset=(0,0,0),rotation=(0,0,0)):
    """Whole sculpts reused smaller, moved and turned (roll, pitch, yaw) inside another picture."""
    def into(q):return turn(turn(turn((q-np.asarray(offset,float)),2,rotation[0]),0,rotation[1]),1,rotation[2])/scale
    def pair(f,m):return lambda p:f(into(p))*scale,lambda p,n:m(into(p),into(n+np.asarray(offset,float))*scale)
    return [pair(f,m) for f,m in parts]
SHAFT=wood([.46,.34,.21],[.24,.155,.085],6)
def arrow(at=(0,0,0),head=None,feathers=(.62,.58,.50),lean=0,length=.92):
    """Point up; the head and the feathers are left off for bare shafts."""
    def q(p):return turn(p-np.asarray(at,float),2,lean)
    parts=[(lambda p:capsule(q(p),[0,-length,0],[0,length,0],.034,.030)*.8,SHAFT)]
    if head:
        def point(p):
            r=q(p)-np.array([0,length-.06,0]);t=np.clip(r[...,1]/.36,0,1);w=.135*(1-t)*np.where(r[...,1]<.05,.55+9*np.clip(r[...,1],0,.05),1)
            return np.maximum(np.maximum(np.abs(r[...,0])-w,np.abs(r[...,2])-.045*(1-np.abs(r[...,0])/np.maximum(w,.01)).clip(0,1)-.004),np.maximum(-r[...,1],r[...,1]-.36))*.45
        parts.append((point,edged(head)))
    if feathers:
        def vanes(p):
            r=q(p)-np.array([0,-length+.24,0]);y=r[...,1];d=np.full(y.shape,9.)
            for a in (90,210,330):s=turn(r,1,a);x=s[...,0];d=np.minimum(d,np.maximum(np.maximum(np.abs(y+.35*x)-.20,x-.150),np.maximum(-x,np.abs(s[...,2])-.007)))
            return d*.7
        parts.append((vanes,plain(feathers)))
    return parts
def arrows(head,f):return lambda:[*arrow((-.26,-.02,-.05),head,f,-9),*arrow((.24,-.04,-.10),head,f,11),*arrow((0,.05,.10),head,f,1)]
def arrow_shafts():return [part for x,z,l in ((-.24,0,-6),(-.09,.12,3),(.05,-.02,-2),(.20,.09,5),(.02,.22,-4)) for part in arrow((x,0,z),None,False,l)]+[(lambda p:np.maximum(ellipsoid(p-np.array([0,-.05,.09]),[.235,.9,.20]),np.abs(p[...,1]+.05)-.10-.012*np.sin(p[...,0]*9))*.8,leather([.30,.215,.12],16))]
def arrowheads(head):
    def one(at,lean,yaw,s=1.75):return placed([arrow(head=head,feathers=False)[1]],s,at,(lean,0,yaw))
    return lambda:[*one((-.10,-1.05,.18),6,0),*one((-.95,-1.10,-.15),-34,20),*one((.85,-1.25,-.1),42,-20)]
def bow(light_,dark_,curve,recurve,wrap):
    def spine(y):t=np.abs(y)/1.02;return -.40*curve*t*t+recurve*np.clip(t-.72,0,1)**2*4.2
    def limb(p):
        y=p[...,1];t=np.abs(y)/1.02;d=np.hypot((p[...,0]-.20-spine(y))*.80,p[...,2]*.9)-(.078-.045*t)-.006*fbm(p,8,2);return np.maximum(d,np.abs(y)-1.02)*.6
    end=.20+spine(np.array(1.0))
    return lambda:[(limb,wood(light_,dark_,4)),(lambda p:np.maximum(np.hypot(p[...,0]-.20-spine(p[...,1]),p[...,2])-.098-.006*np.sin(p[...,1]*70),np.abs(p[...,1])-.19)*.7,leather(wrap,13)),
        (lambda p:capsule(p,[end-.02,-.97,0],[end-.02,.97,0],.011,.011),plain([.62,.56,.44])),
        (lambda p:np.minimum(ellipsoid(p-np.array([end,.97,0]),[.055,.07,.055]),ellipsoid(p-np.array([end,-.97,0]),[.055,.07,.055])),plain([.42,.36,.27],.5))]
def knife():
    def edge(p):
        q=p-np.array([0,-.06,0]);t=np.clip(q[...,1]/.92,0,1);left=-.115;right=.115-.21*t**2.6
        d=np.maximum(np.maximum(left-q[...,0],q[...,0]-right),np.maximum(-q[...,1],q[...,1]-.92));return np.maximum(d,np.abs(q[...,2])-.004-.038*np.clip((right-q[...,0])/.23,0,1))*.5
    return [(edge,edged(STEEL)),(lambda p:box(p-np.array([0,-.09,0]),[.150,.055,.075],.03),BRONZE),(lambda p:(ellipsoid(p-np.array([0,-.56,0]),[.140,.47,.110])+.012*np.sin(p[...,1]*30)*(np.abs(p[...,1]+.56)<.3))*.7,wood([.40,.21,.10],[.17,.075,.035],3)),(lambda p:ellipsoid(p-np.array([0,-1.0,0]),[.115,.075,.095]),BRONZE)]
def needle():
    bone=plain([.72,.66,.52],.45)
    def spool(p):
        q=turn(p-np.array([-.30,-.42,-.05]),0,-14);y=q[...,1];r=np.hypot(q[...,0],q[...,2]);return np.maximum(r-.30-.016*np.abs(np.sin(y*62)),np.abs(y)-.30)*.7
    def caps(p):q=turn(p-np.array([-.30,-.42,-.05]),0,-14);return np.minimum(cylinder(q-np.array([0,.36,0]),.40,.055,.03),cylinder(q+np.array([0,.36,0]),.40,.055,.03))
    def pin(p):q=turn(p-np.array([.36,.08,.32]),2,24);return np.maximum(capsule(q,[0,-.95,0],[0,.70,0],.012,.062),-(np.maximum(np.abs(q[...,0])-.022,np.abs(q[...,1]-.58)-.075)))*.8
    def thread(p):
        a=np.linspace(0,1,15);P=np.c_[.10+.0*a-.16*np.sin(a*3.1)-.12*a,.62-.86*a+.22*np.sin(a*5),.34-.1*a];return np.minimum.reduce([capsule(p,P[i],P[i+1],.020,.020) for i in range(14)])
    return [(spool,plain([.40,.10,.07])),(caps,ASH),(pin,bone),(thread,plain([.46,.12,.08]))]
def tinderbox():
    def tin(p):q=p-np.array([-.06,-.36,0]);return np.maximum(box(q,[.70,.27,.46],.05),-box(q-np.array([0,.14,0]),[.61,.24,.37],.03))*.8
    def lid(p):return box(turn(p-np.array([-.06,.20,-.62]),0,68),[.70,.05,.44],.03)*.8
    def moss(p):q=p-np.array([-.08,-.25,0]);return (ellipsoid(q,[.56,.24,.33])+.05*fbm(p,11,4)-.02)*.6
    def flint(p):return rock_form((p-np.array([.56,-.42,.62]))*3.0,5)/3.0
    def steel(p):q=turn(p-np.array([-.36,-.10,.52]),2,20);return np.maximum(torus(q*np.array([.72,1,1]),.24,.050,2),-q[...,1]-.12)*.8
    ember=lambda p,n:(np.full(p.shape,[.5,.12,.03]),np.full(p.shape[:-1],.7),np.zeros(p.shape[:-1]),np.array([2.4,.72,.12])*step(.5,.75,fbm(p,9,2))[...,None])
    return [(tin,IRON),(lid,IRON),(moss,plain([.20,.165,.065])),(flint,plain([.13,.135,.16],.35)),(steel,STEEL),(lambda p:(ellipsoid(p-np.array([.16,-.06,.10]),[.17,.09,.13])+.03*fbm(p,14,4)-.01)*.7,ember)]

# --- worn gear and hand tools: the icon is the model players see --------------
WORN={'head':(('Head',),(0,14,-32)),'body':(('Body',),(0,8,-28)),'legs':(('Legs',),(0,6,-26)),'hands':(('Hands',),(0,0,0)),'feet':(('Feet',),(0,16,-38))}
CUT={'hood':('head',('MaleRangerHeadHood',)),'body':('body',('MaleRangerBody','MaleRangerBodyBelt1','MaleRangerBodyBelt2','MaleRangerAccPauldron','MaleRangerArms')),'legs':('legs',('MaleRangerLegs',)),'gloves':('hands',('MaleLeatherGloves','MaleRangerArmsBracer')),'boots':('feet',('MaleRangerFeetBoots',))}
PLATE={'helm':'head','body':'body','legs':'legs','gauntlets':'hands','boots':'feet'}
HELD={'sword':((-43,10,-24),),'dagger':((-43,10,-24),),'mace':((-43,10,-20),),'axe':((38,12,24),),'pickaxe':((-40,12,-24),)}

def gear_model(name):
    """Triangles, normals, colours and how metallic they are, plus the pose, for one gear item."""
    import character_gear as gear
    from import_kaykit import Asset
    material,_,kind=name.rpartition('_');vendor=ROOT/'game/assets/vendor/quaternius';picked=[];pose=(0,0,0)
    if kind in HELD or kind=='rod':picked=[(gear.tools(['hand_r'])[kind.title()].geometry(),True)];pose=HELD[kind][0] if kind in HELD else (-52,0,-10)
    else:
        import json
        model=Asset.load(vendor/'OathmereAdultModular.gltf');parts={p['name']:p for p in json.loads((vendor/'import-manifest.json').read_text())['parts']}
        if kind=='shield':names,pose=('Shield',),None
        elif kind=='charm':names,pose=('Ward',),(0,0,-16)
        elif material in ('ranger','hound','boar'):slot,names=CUT[kind];pose=WORN[slot][1]
        else:slot=PLATE[kind];names=('MalePlate'+slot.title(),);pose=WORN[slot][1]
        for n in names:
            a=model.doc['meshes'][0]['primitives'][parts[n]['index']];picked.append(({k:np.asarray(model.read(a['attributes'][k])) for k in ('POSITION','NORMAL','TEXCOORD_0')}|{'indices':np.asarray(model.read(a['indices'])).ravel()},parts[n]['colorRole']=='gear'))
    out=[];clothes=np.asarray(Image.open(vendor/('G_'+material+'_clothes.png' if material in ('hound','boar') else json.loads((vendor/'import-manifest.json').read_text())['colorways']['Ranger'][0])).convert('RGB')) if kind not in HELD and kind!='rod' else None;sheet=gear.sheet(material if material in gear.SHEETS else 'iron')
    for g,own in picked:
        P,N,UV=(np.asarray(g[k],float) for k in ('POSITION','NORMAL','TEXCOORD_0'));T=np.asarray(g['indices'],int).reshape(-1,3)
        if kind in ('gauntlets','gloves'):
            # Lay the pair out as matching hands instead of a figure with arms spread.
            left=(P[T][:,:,0]>0).all(1);T=T[left];x,y,z=P.T;P=np.stack([z*1.0,x-.70,-(y-1.45)],-1);N=np.stack([N[:,2],N[:,0],-N[:,1]],-1);other=P*[-1,1,1]
            T=np.concatenate([T,T[:,::-1]+len(P)]);P=np.concatenate([turn(P,2,-10)+[.105,0,0],turn(other,2,10)+[-.105,-.045,.03]]);N=np.concatenate([turn(N,2,-10),turn(N*[-1,1,1],2,10)]);UV=np.concatenate([UV,UV])
        elif kind=='rod':
            # Hang the line close to the rod; its full cast would shrink the rod to a stub.
            tip=np.array([-.10,1.35,0]);d=P-tip;line=(np.abs(d@[-.502,.865,0])<.02)&(d[:,1]<-.003)&(d[:,0]<-.004);P=P.copy();P[line]=tip+turn(d[line],2,-82)*.62;P=P*[2.4,1,2.4]
        elif kind=='shield':P=np.stack([P[:,2],-P[:,0],P[:,1]],-1);N=np.stack([N[:,2],-N[:,0],N[:,1]],-1)
        elif kind=='body' and not own:keep=(np.abs(P[T][:,:,0])<.40).all(1);T=T[keep]
        out.append((P,N,UV,T,sheet if own else clothes,own))
    return out,(8,10,-24) if pose is None else pose

def render_model(name):
    import character_gear as gear
    parts,(roll,pitch,yaw)=gear_model(name);side=SIZE*SCALE;depth=np.full(side*side,-1e9);normal=np.zeros((side*side,3));color=np.zeros((side*side,3));shine=np.zeros(side*side)
    # SDF items rotate the space, so a mesh turns the other way to land in the same pose.
    def pose(p):return turn(turn(turn(p,1,-yaw),0,-pitch),2,-roll)
    placed=[(pose(P),pose(N),UV,T,im,own) for P,N,UV,T,im,own in parts];used=np.concatenate([P[np.unique(T)] for P,_,_,T,_,_ in placed]);lo,hi=used.min(0),used.max(0);centre=(lo+hi)/2;k=side*.455/max((hi-lo)[:2]/2)
    for P,N,UV,T,im,own in placed:
        S=(P-centre)*k*[1,-1,1]+[side/2,side/2,0];tri=S[T];low=np.floor(tri[:,:,:2].min(1)).astype(int);high=np.ceil(tri[:,:,:2].max(1)).astype(int)+1
        for t in range(len(T)):
            a,b,c=tri[t];area=(b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
            if abs(area)<1e-7:continue
            x0,y0=np.maximum(low[t],0);x1,y1=np.minimum(high[t],side);yy,xx=np.mgrid[y0:y1,x0:x1]+.5;w1=((xx-a[0])*(c[1]-a[1])-(yy-a[1])*(c[0]-a[0]))/area;w2=((b[0]-a[0])*(yy-a[1])-(b[1]-a[1])*(xx-a[0]))/area;w0=1-w1-w2;ok=(w0>=-1e-4)&(w1>=-1e-4)&(w2>=-1e-4)
            if not ok.any():continue
            w=np.stack([w0[ok],w1[ok],w2[ok]],-1);z=w@tri[t][:,2];i=(yy[ok]-.5).astype(int)*side+(xx[ok]-.5).astype(int);near=z>depth[i];i,w=i[near],w[near]
            if not len(i):continue
            depth[i]=z[near];n=w@N[T[t]];n/=np.maximum(np.linalg.norm(n,axis=1)[:,None],1e-9);normal[i]=np.where(n[:,2:]<0,-n,n);uv=w@UV[T[t]];h,wd=im.shape[:2];color[i]=im[np.clip((uv[:,1]%1*h).astype(int),0,h-1),np.clip((uv[:,0]%1*wd).astype(int),0,wd-1)]
            band=uv[:,1]%1;shine[i]=((band<.62)|(band>.93)) if own and not name.startswith(('ranger','hound','boar')) and not name.endswith('_rod') else 0
    hit=depth>-1e9;index=np.flatnonzero(hit);flat=np.where(hit,depth,np.nan).reshape(side,side);shade=np.ones((side,side))
    # Creases: how far the neighbourhood stands in front of each point.
    solid=np.where(hit.reshape(side,side),flat,np.nanmin(flat)-20)
    for r,weight in ((5,.30),(14,.34)):
        taps=np.arange(-6,7);blur=solid
        for axis_ in (0,1):blur=sum(np.exp(-(q/3)**2)*np.roll(blur,round(q*r/3),axis_) for q in taps)/np.exp(-(taps/3)**2).sum()
        shade-=np.clip((blur-solid)/(r*1.1),0,1)*weight
    p=np.zeros((len(index),3));p[:,0]=index%side/side*2-1;p[:,1]=1-index//side/side*2;p[:,2]=depth[index]/side*2;n=normal[index];grain=np.stack([fbm(p,11,s) for s in (2,5,8)],-1)-.5;n=n+grain*.30;n/=np.linalg.norm(n,axis=1)[:,None];n[:,2]=np.maximum(n[:,2],.02)
    # Cloth keeps the muted dye it has in the world, and dark trousers still read on a dark slot.
    albedo=(color[index]/255)**2.2;gray=(albedo@[.2126,.7152,.0722])[:,None];fade=.55 if name.startswith(('ranger','hound','boar')) else .22;albedo=(albedo*(1-fade)+gray*fade)*(2.2 if name.endswith('_legs') and fade>.5 else 1);m=shine[index].astype(float);wear=fbm(p,5,4);albedo=albedo*(.95+.55*m*(.4+wear))[:,None];rough=np.where(m>0,.34+.30*wear,.78);shaded=light(p,n,albedo,rough,m,None,np.clip(shade.ravel()[index],.2,1))
    picture=np.zeros((side*side,3));picture[index]=shaded;finish(picture.reshape(side,side,3),hit.reshape(side,side)).save(OUT/(name+'.png'),optimize=True);return name

GEAR=[f'{m}_{k}' for m in ('copper','iron','steel') for k in ('sword','mace','dagger','axe','pickaxe','shield','helm','body','legs','gauntlets','boots','charm')]+[f'{m}_{k}' for m in ('ranger','hound','boar') for k in ('hood','body','legs','gloves','boots')]+['reed_rod','bound_rod','elm_rod']

# name -> parts, pose (roll, pitch, yaw), half-height of the view
DIAGONAL=(-43,10,-24)
ITEMS={
 'bronze_axe':(bronze_axe,(-40,10,-24),1.0,(.04,-.04)),'bronze_pickaxe':(bronze_pickaxe,(-40,12,-24),1.0,(.02,-.03)),
 'bronze_sword':(bronze_sword,DIAGONAL,.90,(.02,.02)),
 'tempered_sword':(tempered_sword,DIAGONAL,.95,(.05,.06)),'warden_blade':(warden_blade,DIAGONAL,1.02,(-.06,.05)),
 'coins':(coins,(0,38,-14),.92,(.03,-.44)),'copper_ore':(copper_ore,(0,18,-20),.98,(.0,-.10)),
 'copper_bar':(copper_bar,(0,34,14),.84,(0,-.13)),'bread':(bread,(-8,42,-24),.92,(0,-.06)),
 'willow_logs':(willow_logs,(0,26,0),1.14,(.12,-.16)),'oak_log':(oak_log,(0,26,0),1.14,(.12,-.16)),
 'iron_ore':(iron_ore,(0,18,-20),1.08,(.0,-.10)),'iron_bar':(iron_bar,(0,34,14),.84,(0,-.13)),
 'rat_hide':(rat_hide,(-14,-22,14),1.10,(0,-.02)),'hound_hide':(hound_hide,(12,-22,-14),1.10,(0,-.02)),
 'leather':(leather_roll,(-14,24,-26),1.16,(-.12,-.04)),'hound_leather':(hound_leather,(-14,24,-26),1.16,(-.12,-.04)),'ghoul_tooth':(ghoul_tooth,(-16,8,-10),.96,(.06,-.02)),
 'steel_bar':(steel_bar,(0,34,14),.84,(0,-.13)),'coal':(coal,(0,20,-18),1.10,(0,-.14)),'elm_log':(elm_log,(0,26,0),1.14,(.12,-.16)),
 'boar_hide':(boar_hide,(-6,-22,14),1.10,(0,-.02)),'boar_leather':(boar_leather,(-14,24,-26),1.16,(-.12,-.04)),'wight_bone':(wight_bone,(-10,14,-12),1.12,(.08,-.02)),
 'raw_pike':(raw_pike,(24,-10,16),1.1,(-.05,0)),'pike':(pike,(24,-10,16),1.1,(-.05,0)),'raw_boar':(raw_boar,(-14,-8,16),1.08,(-.10,-.02)),'roast_boar':(roast_boar,(-14,-8,16),1.08,(-.10,-.02)),
 'fish_stew':(fish_stew,(0,40,-16),1.0,(0,-.16)),'pike_pie':(pike_pie,(0,40,-16),.98,(0,-.12)),
 'raw_minnow':(raw_minnow,(24,-10,16),1.1,(-.05,0)),'minnow':(minnow,(24,-10,16),1.1,(-.05,0)),'raw_perch':(raw_perch,(24,-10,16),1.1,(-.05,0)),'perch':(perch,(24,-10,16),1.1,(-.05,0)),
 'arrow_shaft':(arrow_shafts,(-43,8,-24),.92,(0,0)),'knife':(knife,DIAGONAL,.92,(0,-.03)),'needle':(needle,(0,14,-10),1.08,(.02,-.05)),'tinderbox':(tinderbox,(0,34,-20),1.22,(0,.02)),
 **{m+'_arrow':(arrows(c,f),(-43,8,-20),1.22,(.05,.05)) for m,c,f in (('copper',COPPER,[.62,.58,.50]),('iron',IRON,[.17,.15,.14]),('steel',STEEL,[.42,.060,.045]))},
 **{m+'_arrowhead':(arrowheads(c),(0,12,-14),.94,(-.04,.17)) for m,c in (('copper',COPPER),('iron',IRON),('steel',STEEL))},
 'softwood_bow':(bow([.44,.32,.19],[.20,.13,.07],1.,0,[.27,.125,.08]),(-38,10,-22),1.02,(0,0)),
 'oak_bow':(bow([.30,.165,.085],[.11,.055,.030],1.1,.35,[.10,.085,.08]),(-38,10,-22),1.02,(0,0)),
 'elm_bow':(bow([.20,.19,.19],[.065,.060,.065],1.25,.75,[.30,.07,.05]),(-38,10,-22),1.02,(0,0)),
}

# --- one bold picture per skill, composed from the same sculpts --------------
def fire(tongues,seed=1):
    """Tongues of flame: (x, z, height, width) standing on y=0."""
    def f(p):
        q=p.copy();sway=.10*np.sin(p[...,1]*5+seed)*np.clip(p[...,1],0,1);q[...,0]=q[...,0]-sway;d=np.full(p.shape[:-1],9.)
        for x,z,h,w in tongues:
            t=np.clip(q[...,1]/h,0,1);r=w*np.sqrt(np.clip(t*3.2+.12,0,1))*(1-t)**.75;d=smooth(d,np.maximum(np.hypot(q[...,0]-x,q[...,2]-z)-r,np.maximum(-q[...,1]-.02,q[...,1]-h)),.05)
        return d*.5
    top=max(h for _,_,h,_ in tongues)
    def make(p,n):
        heat=np.clip(1.15-p[...,1]/top-.55*(1-np.abs(n[...,2])),0,1);c=mix([.70,.045,.008],[1.0,.40,.045],step(.10,.70,heat));c=mix(c,[1.,.72,.26],step(.72,1.02,heat));return c*.05,np.full(heat.shape,.9),np.zeros(heat.shape),c*(.42+.45*heat)[...,None]
    return f,make
def stump(p):
    q=p-np.array([0,-.60,0]);a=np.arctan2(q[...,2],q[...,0]);r=np.hypot(q[...,0],q[...,2]);foot=.24*np.clip(-q[...,1]/.36,0,1)**2*(.55+.45*np.cos(a*5+.6))
    return np.maximum(r-.62-foot-.03*np.abs(np.sin(a*11)),np.abs(q[...,1])-.36-.02*fbm(p,5,3))*.6
def stump_wood(p,n):
    r=np.hypot(p[...,0],p[...,2]);top=n[...,1]>.7;rings=.5+.5*np.sin((r+.03*noise(p,5,2))*52);heart=mix(mix([.62,.42,.22],[.36,.21,.10],rings*.7),[.10,.06,.035],step(.55,.62,r));bark=mix([.055,.042,.034],[.23,.165,.11],fbm(p*np.array([1,.4,1]),8,3));bark=mix(bark,[.12,.17,.05],.7*step(.55,.7,fbm(p,3.5,6)))
    return np.where(top[...,None],heart,bark),np.full(r.shape,.85),np.zeros(r.shape),None
def skill_woodcutting():return [(stump,stump_wood),*placed(bronze_axe(),1.0,(-.36,.34,.12),(-124,0,8))]
def skill_mining():return [*placed(ore_of([.80,.34,.14],[.10,.36,.30],3),.86,(.10,-.36,-.25)),*placed(bronze_pickaxe(),1.02,(-.08,.12,.55),(38,0,0))]
def skill_fishing():
    steel=STEEL
    def hook(p):
        q=p-np.array([-.16,.62,.16]);bend=np.maximum(np.abs(np.hypot(q[...,0]-.24,q[...,1]+.30)-.24),0);bend=np.hypot(np.where(q[...,1]<-.30,bend,9.),q[...,2])-.052
        return np.minimum.reduce([capsule(q,[0,-.30,0],[0,.34,0],.052,.046),bend,capsule(q,[.48,-.30,0],[.48,-.06,0],.052,.012),capsule(q,[.48,-.08,0],[.37,-.20,0],.012,.035),torus(q-np.array([0,.42,0]),.085,.030,2)])*.8
    return [*placed(raw_perch(),.92,(-.10,-.52,0),(68,0,0)),(hook,steel),(lambda p:capsule(p,[-.16,1.06,.16],[.10,1.6,.10],.022,.022),plain([.7,.66,.55]))]
def skill_cooking():
    def pot(p):
        q=p-np.array([0,.10,0]);r=np.hypot(q[...,0],q[...,2]);body=np.maximum(ellipsoid(q,[.74,.56,.74]),q[...,1]-.26);lip=np.hypot(r-.68,(q[...,1]-.28))-.075
        return np.minimum(np.maximum(body,-np.maximum(r-.60,-(q[...,1]-.10))),lip)*.7
    def ears(p):q=np.abs(p-np.array([0,.30,0]))*np.array([1,0,1])+(p-np.array([0,.30,0]))*np.array([0,1,0]);return torus(q-np.array([.78,0,0]),.13,.040,2)*.8
    def stew(p):return np.maximum(cylinder(p-np.array([0,.24,0]),.62,.05),-9)-.03*fbm(p,8,4)
    def broth(p,n):c=mix([.42,.17,.05],[.62,.34,.10],fbm(p,5,3));return mix(c,[.20,.34,.08],step(.62,.68,noise(p,11,5))),np.full(p.shape[:-1],.25),np.zeros(p.shape[:-1]),None
    def spoon(p):return capsule(p,[.10,.20,.0],[.52,1.02,-.25],.052,.062)
    return [(pot,IRON),(ears,IRON),(stew,broth),(spoon,ASH),placed([fire([(-.42,.2,.62,.21),(0,.34,.74,.25),(.42,.18,.60,.21),(.20,.40,.42,.15),(-.20,.42,.44,.15)])],1,(0,-1.02,.25))[0]]
def skill_smithing():
    def anvil(p):
        q=p-np.array([0,-.30,0]);face=box(q-np.array([.10,.16,0]),[.56,.15,.26],.03);x=q[...,0]+.36;t=np.clip(-x/.62,0,1);horn=np.maximum(np.hypot(np.maximum(q[...,1]-.14,q[...,1]*0-9)*0+q[...,1]-.17+.02*t,q[...,2])-.20*(1-t)**.7,np.maximum(x-.1,-x-.62))
        waist=box(q-np.array([.08,-.17,0]),[.26,.24,.19],.05);foot=box(q-np.array([.08,-.46,0]),[.50,.11,.30],.05);return smooth(smooth(np.minimum(face,horn),waist,.10),foot,.10)*.6
    def bar(p):return box(turn(p-np.array([.14,.06,.05]),1,-16),[.42,.055,.10],.025)*.8
    def hot(p,n):h=step(.55,-.35,p[...,0]);c=mix([.9,.10,.01],[1.,.62,.16],h);return c*.2,np.full(h.shape,.6),np.zeros(h.shape),c*(.6+1.5*h)[...,None]
    def hammer(p):q=turn(p-np.array([.16,.62,.20]),2,-20);return smooth(box(q,[.34,.155,.155],.035),box(q-np.array([-.30,0,0]),[.07,.19,.19],.03),.03)*.8
    def handle(p):q=turn(p-np.array([.16,.62,.20]),2,-20);return np.minimum(capsule(q,[0,-.05,0],[.30,.74,0],.062,.080),capsule(q,[0,0,0],[0,-.20,0],.062,.055))
    return [(anvil,IRON),(bar,hot),(hammer,STEEL),(handle,ASH)]
def skill_leatherworking():
    seam=[(lambda p,i=i:capsule(p,[-.33+.17*i,-.44+.19*i,.17],[-.17+.17*i,-.42+.19*i,.17],.030,.030),plain([.72,.62,.42])) for i in range(5)]
    return [*pelt([.30,.145,.065],[.42,.235,.12],[.16,.075,.035],5),*seam,(lambda p:np.maximum(capsule(p,[.10,-.75,.42],[.80,.72,.42],.012,.072),-(np.linalg.norm((p-np.array([.735,.59,.42]))[...,:2],axis=-1)-.030))*.8,edged(STEEL))]
def skill_fletching():return [*placed(bow([.42,.25,.12],[.16,.08,.04],1.15,.6,[.34,.09,.05])(),1.08,(-.04,0,0)),*placed(arrow(head=STEEL,feathers=(.62,.12,.07),length=1.0),1.0,(.02,0,.16),(90,0,0))]
def skill_firemaking():
    def log(a,b,r,seed):
        a,b=np.asarray(a,float),np.asarray(b,float);d=(b-a)/np.linalg.norm(b-a)
        def make(p,n):
            end=np.abs(n@d)>.75;bark=mix([.045,.035,.030],[.22,.15,.095],fbm(p,8,seed));char=step(.55,.1,np.hypot(p[...,0],p[...,2]));bark=mix(bark,[.02,.017,.018],.8*char);ember=step(.60,.70,fbm(p,9,seed+4))*char
            return np.where(end[...,None],[.52,.35,.18],bark),np.full(end.shape,.88),np.zeros(end.shape),np.array([1.8,.42,.05])*ember[...,None]
        return (lambda p:np.maximum(capsule(p,a,b,r,r*.92)-.02*np.abs(np.sin(18*fbm(p,2,seed))),np.maximum((a-p)@d,(p-b)@d))*.7),make
    return [log([-.92,-.78,.30],[.62,-.46,-.30],.185,1),log([.92,-.78,.32],[-.62,-.44,-.28],.185,4),log([0,-.80,.86],[.02,-.52,-.4],.165,7),placed([fire([(0,0,1.62,.36),(-.34,.05,1.02,.23),(.34,.02,1.18,.24),(.12,.2,.8,.2)],2)],1,(0,-.62,.05))[0]]
def skill_combat():
    def heater(p):
        x,y=np.abs(p[...,0]),p[...,1]-.05;w=.62*np.where(y>.0,1,np.sqrt(np.clip(1-(y/.92)**2,0,1)));return np.maximum(np.maximum(np.maximum(x-w,-y-.915),y-.62),np.abs(p[...,2]+.30*p[...,0]**2)-.075)*.6
    def paint(p,n):
        x,y=np.abs(p[...,0]),p[...,1]-.05;w=.62*np.where(y>.0,1,np.sqrt(np.clip(1-(y/.92)**2,0,1)));rim=step(.10,.075,np.minimum(w-x,.62-y));band=np.maximum(step(.095,.080,x),step(.095,.080,np.abs(y-.10)));trim=np.maximum(rim,band)
        c=mix([.30,.035,.028],[.16,.022,.020],step(.4,.7,fbm(p,4,2)));return mix(c,[.62,.43,.20],trim),.62-.30*trim,trim,None
    sword=lambda s:placed([(blade(.120,1.62,.055,-.40,.05,seed=8),edged(STEEL,(.86,.90,.98))),*hilt(.30,GOLD,curl=.06)],1.24,(0,.04,-.26),(s*46,0,0))
    return [*sword(1),*sword(-1),(heater,paint),(lambda p:ellipsoid(p-np.array([0,.15,.06]),[.17,.17,.10]),GOLD)]
SKILLS={
 'woodcutting':(skill_woodcutting,(0,22,-14),1.24,(-.14,-.04)),'mining':(skill_mining,(0,12,-14),1.12,(0,0)),'fishing':(skill_fishing,(0,0,10),1.38,(-.08,.06)),
 'cooking':(skill_cooking,(0,22,-10),1.20,(0,-.08)),'smithing':(skill_smithing,(0,16,-22),1.14,(.04,.14)),'leatherworking':(skill_leatherworking,(0,-10,12),1.06,(0,-.04)),
 'fletching':(skill_fletching,(-45,6,-10),1.02,(0,0)),'firemaking':(skill_firemaking,(0,14,-10),1.10,(0,.02)),'combat':(skill_combat,(0,6,-8),1.12,(0,.04)),
}

def light(p,n,albedo,rough,metalness,glow,occlusion):
    view=np.array([0,0,1.]);nv=np.clip(n[...,2],.02,1);f0=.04*(1-metalness[...,None])+albedo*metalness[...,None];a2=np.maximum(rough,.08)**4
    color=np.zeros_like(albedo)
    for direction,tint in (((-.55,.68,.52),(3.7,2.85,1.95)),((.82,.18,-.42),(.70,1.05,2.0)),((.35,-.30,.85),(.10,.09,.12))):
        l=np.asarray(direction)/np.linalg.norm(direction);nl=np.clip(n@l,0,1);h=(l+view)/np.linalg.norm(l+view);nh=np.clip(n@h,0,1)
        spec=a2/(np.pi*(nh*nh*(a2-1)+1)**2)*.25/np.maximum(nl*nv*.8+.2,.05)
        color+=np.asarray(tint)*nl[...,None]*(albedo*(1-metalness[...,None])*.75+f0*np.minimum(spec,5)[...,None])
    r=2*nv[...,None]*n-view;up=r[...,1]*.5+.5
    sky=np.where((up<.5)[...,None],[.05,.045,.05]+up[...,None]*np.array([.70,.42,.26]),np.array([.40,.255,.18])+(up-.5)[...,None]*np.array([.20,.62,1.05]))
    ambient=(np.array([.10,.095,.125])+n[...,1:2]*np.array([.04,.045,.07]))*albedo*(1-metalness[...,None])*1.5
    color+=(ambient+f0*sky*(1.35-.65*rough)[...,None])*occlusion[...,None]
    color*=(.45+.55*occlusion)[...,None]
    return color if glow is None else color+glow

def finish(color,mask,glow=None):
    """Tone-map, add the shared ink outline and drop to the shipped size without fringing."""
    c=np.maximum(color,0)*.80;rgb=np.clip(c*(2.51*c+.03)/(c*(2.43*c+.59)+.14),0,1)**(1/2.2)
    rgb=np.clip(rgb+(rgb-rgb.mean(-1,keepdims=True))*.22,0,1)
    alpha=Image.fromarray((mask*255).astype('uint8'));line=np.asarray(alpha.filter(ImageFilter.MaxFilter(4*SCALE+1)).filter(ImageFilter.GaussianBlur(.6*SCALE)),float)/255
    rgb=np.where(mask[...,None],rgb,np.array([.035,.028,.034]));out=np.maximum(line,mask)
    if glow is not None:
        halo=np.stack([np.asarray(Image.fromarray(np.clip(glow[...,i]*255,0,255).astype('uint8')).filter(ImageFilter.GaussianBlur(7*SCALE)),float)/255 for i in range(3)],-1)
        rgb=np.clip(rgb+halo*.8,0,1);out=np.maximum(out,np.clip(halo.max(-1)*1.3,0,.75))
    image=Image.fromarray((np.dstack([rgb,out])*255+.5).astype('uint8'),'RGBA')
    return image.convert('RGBa').resize((SIZE,SIZE),Image.Resampling.LANCZOS).convert('RGBA')

def render(name):
    build,(roll,pitch,yaw),extent,offset={**ITEMS,**SKILLS}[name];parts=build();side=SIZE*SCALE
    def pose(p):return turn(turn(turn(p,2,roll),0,pitch),1,yaw)
    def every(p):q=pose(p);return np.stack([f(q) for f,_ in parts],-1)
    axis=(np.arange(side)+.5)/side*2-1;x,y=np.meshgrid(axis*extent+offset[0],-axis*extent+offset[1])
    origin=np.stack([x.ravel(),y.ravel(),np.full(x.size,2.2)],-1);t=np.zeros(len(origin));live=np.arange(len(origin));hit=np.zeros(len(origin),bool)
    # A quarter-size pass finds where each ray can start and which rays can never hit.
    small=side//4;coarse=origin.reshape(side,side,3)[2::4,2::4].reshape(-1,3);start=np.zeros(len(coarse));near=np.full(len(coarse),9.);live=np.arange(len(coarse))
    for _ in range(70):
        d=every(coarse[live]-np.array([0,0,1.])*start[live,None]).min(-1);better=d<near[live];near[live[better]]=d[better]
        go=d>.03;start[live[go]]+=d[go];live=live[go&(start[live]<4.6)]
        if not len(live):break
    image=Image.fromarray(np.where(near<.07,start,9.).reshape(small,small).astype('float32')).filter(ImageFilter.MinFilter(5))
    t=np.repeat(np.repeat(np.asarray(image),4,0),4,1).ravel().astype(float);live=np.flatnonzero(t<9);t[live]=np.maximum(t[live]-.10,0)
    for _ in range(110):
        p=origin[live]-np.array([0,0,1.])*t[live,None];d=every(p).min(-1);t[live]+=np.maximum(d,.0008)
        done=d<.0018;hit[live[done]]=True;live=live[~done&(t[live]<4.6)]
        if not len(live):break
    index=np.flatnonzero(hit);p=origin[index]-np.array([0,0,1.])*t[index,None];part=every(p).argmin(-1)
    e=.0035;k=np.array([[1,-1,-1],[-1,-1,1],[-1,1,-1],[1,1,1]]);n=sum(s*every(p+s*e).min(-1)[:,None] for s in k);n/=np.maximum(np.linalg.norm(n,axis=-1,keepdims=True),1e-9)
    occlusion=np.ones(len(p))
    for i,h in enumerate((.04,.10,.20)):occlusion-=np.clip(h-every(p+n*h).min(-1)*1.6,0,h)/h*(.34,.26,.20)[i]
    worn=np.clip((every(p-n*.022).min(-1)+.022*.62)/.022,0,1)
    q=pose(p);local=pose(n);albedo=np.zeros_like(p);rough=np.ones(len(p));metalness=np.zeros(len(p));glow=np.zeros_like(p)
    for i,(_,make) in enumerate(parts):
        s=part==i
        if s.any():
            c,r,m,g=make(q[s],local[s]);albedo[s],rough[s],metalness[s]=c,r,m
            if g is not None:glow[s]=g
    albedo=albedo*(.80+1.5*worn**1.5*(.35+.65*metalness))[:,None];rough=rough-.12*worn*metalness
    shaded=light(p,n,albedo,np.clip(rough,.1,1),metalness,glow if glow.any() else None,np.clip(occlusion,.15,1))
    picture=np.zeros((side*side,3));picture[index]=shaded;halo=np.zeros((side*side,3));halo[index]=glow
    finish(picture.reshape(side,side,3),hit.reshape(side,side),halo.reshape(side,side,3) if glow.any() else None).save((OUT.parent/'skills' if name in SKILLS else OUT)/(name+'.png'),optimize=True)
    return name

def draw(name):return render_model(name) if name in GEAR else render(name)

def main(names):
    with ProcessPoolExecutor(5) as pool:
        for name in pool.map(draw,names or [*ITEMS,*GEAR,*SKILLS]):print(name)

if __name__=='__main__':main(sys.argv[1:])
