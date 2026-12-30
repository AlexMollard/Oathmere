"""Worn plate, gloves, shields and hand tools, fitted to the game rig and coloured by one small sheet per material."""
from __future__ import annotations
import numpy as np
from anime_heads import normals,smooth

# Sheet rows (v from the top): one mesh wears any material by swapping the sheet.
BANDS={'plate':(.02,.48),'trim':(.52,.60),'leather':(.64,.72),'wood':(.76,.84),'cloth':(.86,.92),'edge':(.94,.99)}
# plate, trim, leather, wood, cloth; how far tarnish reaches, and its colour.
SHEETS={
    'worn':((112,82,48),(138,104,62),(66,46,34),(92,68,46),(58,50,44),.55,(70,78,62)),
    'copper':((146,84,56),(182,116,78),(66,44,34),(84,60,44),(60,46,42),.10,(82,84,70)),
    'iron':((96,102,114),(138,144,154),(54,42,38),(76,58,46),(48,46,54),.28,(92,64,50)),
    'steel':((66,80,102),(172,182,198),(74,38,36),(64,52,46),(40,42,54),.04,(54,58,74)),
    'tempered':((150,150,152),(192,176,140),(58,38,34),(70,48,38),(52,46,50),.08,(110,96,84)),
    'warden':((62,78,74),(118,138,124),(44,40,38),(56,50,44),(40,46,46),.45,(40,58,50)),
    'ranger':((104,74,48),(128,96,62),(96,66,42),(88,62,42),(70,58,44),.20,(66,50,36)),
    'hound':((74,66,64),(106,92,82),(70,58,54),(66,54,48),(50,46,48),.30,(48,42,42)),
    'boar':((52,44,42),(120,98,78),(48,38,36),(46,38,34),(40,34,34),.34,(34,28,28)),
    'bound':((72,52,38),(120,96,66),(92,60,40),(92,64,42),(104,94,78),.20,(54,42,32)),
    'elm':((92,90,84),(136,140,146),(58,42,36),(112,106,94),(126,120,108),.15,(66,62,56)),
    'reed':((104,92,58),(128,112,72),(70,54,40),(134,116,70),(120,112,92),.20,(88,84,52)),
}

def sheet(name,size=256):
    plate,trim,leather,wood,cloth,amount,tarnish=SHEETS[name];rng=np.random.default_rng(sum(name.encode()));v,u=np.mgrid[0:size,0:size]/size
    def noise(cu,cv):
        g=rng.random((cv+1,cu));g=np.c_[g,g[:,:1]];x,y=u*cu,v*cv;i,j=x.astype(int),y.astype(int);a,b=smooth(0,1,x-i),smooth(0,1,y-j)
        return (g[j,i]*(1-a)+g[j,i+1]*a)*(1-b)+(g[j+1,i]*(1-a)+g[j+1,i+1]*a)*b
    image=np.zeros((size,size,3));streak,cloud,grain=noise(48,6),noise(6,6)*.6+noise(14,14)*.4,noise(6,90)
    for band,color in (('plate',plate),('trim',trim),('leather',leather),('wood',wood),('cloth',cloth),('edge',tuple(min(255,c+52) for c in trim))):
        lo,hi=BANDS[band];rows=(v>=lo-.02)&(v<hi+.02);t=np.clip((v-lo)/(hi-lo),0,1);c=np.array(color,float)[None,None]*np.ones((size,size,1))
        if band=='plate':
            # Painted form: a lit upper edge, a shaded lower lip and worn patches between them.
            c*=(1.10-.34*smooth(.35,1,t)+.16*smooth(.10,.02,t)+.10*(streak-.5))[:,:,None];worn=(smooth(.62-amount*.35,.80-amount*.35,cloud+.22*smooth(.55,1,t))*.62)[:,:,None];c=c*(1-worn)+np.array(tarnish)*worn
        elif band=='wood':c*=(1+.42*(grain-.5))[:,:,None]
        elif band=='leather':c*=(1+.30*(cloud-.5)-.22*(np.abs(t-.5)>.38))[:,:,None]
        else:c*=(1+.16*(streak-.5))[:,:,None]
        image[rows]=c[rows]
    return np.clip(image,0,255).astype('uint8')

class Mesh:
    def __init__(self,names):self.names=names;self.P,self.N,self.UV,self.J,self.W,self.T=[],[],[],[],[],[];self.count=0
    def put(self,P,N,UV,T,bone):
        P=np.asarray(P,float);J=np.zeros((len(P),4),int);W=np.zeros((len(P),4));pairs=bone if isinstance(bone,list) else [(bone,1.)]
        for k,(name,weight) in enumerate(pairs):J[:,k]=self.names.index(name);W[:,k]=weight
        J[W==0]=0
        for bucket,value in ((self.P,P),(self.N,N),(self.UV,UV),(self.J,J),(self.W,W),(self.T,np.asarray(T)+self.count)):bucket.append(np.asarray(value))
        self.count+=len(P)
    def grid(self,P,band,bone,away,closed=False,span=1.,u0=0.):
        """A sheet of rows x columns; `away` is a point or points the visible side faces from."""
        P=np.asarray(P,float);R,C=P.shape[:2];lo,hi=BANDS[band];wrap=C if closed else C-1
        T=np.array([(r*C+c,r*C+(c+1)%C,(r+1)*C+c) for r in range(R-1) for c in range(wrap)]+[(r*C+(c+1)%C,(r+1)*C+(c+1)%C,(r+1)*C+c) for r in range(R-1) for c in range(wrap)])
        Q=P.reshape(-1,3);N=normals(Q,T);out=Q-np.broadcast_to(np.asarray(away,float),P.shape).reshape(-1,3)
        if (N*out).sum()<0:T=T[:,::-1];N=-N
        u,v=np.meshgrid(u0+np.linspace(0,span,C),np.linspace(lo,hi,R));flat=lambda x:x.reshape(-1) if isinstance(x,np.ndarray) else x
        self.put(Q,N,np.c_[u.ravel(),v.ravel()],T,[(n,flat(w)) for n,w in bone] if isinstance(bone,list) else bone)
    def bar(self,centres,wide,thick,section,band,bone,caps=True,span=None):
        """Sweep a flat-sided section; wide and thick are half extents per station along two axes."""
        C=np.asarray(centres,float);section=np.asarray(section,float);S=np.array([[c+u*a+v*b for u,v in section] for c,a,b in zip(C,np.asarray(wide,float),np.asarray(thick,float))]);length=np.linalg.norm(np.diff(C,axis=0),axis=1).sum()
        for k in range(len(section)):self.grid(S[:,[k,(k+1)%len(section)]].transpose(1,0,2),band,bone,C[None],span=length*1.6 if span is None else span,u0=.13*k)
        if caps:
            for end,inner in ((0,1),(-1,-2)):
                mid=S[end].mean(0);self.grid(np.stack([S[end],np.repeat(mid[None],len(section),0)]),band,bone,C[inner],closed=True,span=.2)
    def rod(self,centres,radius,band,bone,sides=8,caps=True,up=(0,0,1)):
        C=np.asarray(centres,float);r=np.broadcast_to(radius,(len(C),));d=np.gradient(C,axis=0);d/=np.maximum(np.linalg.norm(d,axis=1)[:,None],1e-9);a=np.cross(d,up);a/=np.maximum(np.linalg.norm(a,axis=1)[:,None],1e-9);b=np.cross(a,d);q=np.arange(sides)*2*np.pi/sides
        self.grid(np.array([[C[i]+r[i]*(np.cos(t)*a[i]+np.sin(t)*b[i]) for i in range(len(C))] for t in np.r_[q,0]]),band,bone,C[None],span=max(.1,len(C)*.06))
        if caps:
            for end,inner in ((0,1),(-1,-2)):self.grid(np.stack([[C[end]+r[end]*(np.cos(t)*a[end]+np.sin(t)*b[end]) for t in q],np.repeat(C[end][None],sides,0)]),band,bone,C[inner],closed=True,span=.2)
    def rim(self,line,bone,radius=.0045,band='trim'):
        line=np.asarray(line,float);self.rod(line,radius,band,bone,4,caps=False,up=(.31,.52,.79))
    def mirror(self):
        """Everything so far, repeated on the other side of the body."""
        swap=[self.names.index(n[:-1]+{'l':'r','r':'l'}[n[-1]]) if n[-2:] in ('_l','_r') else i for i,n in enumerate(self.names)];n=self.count
        for bucket,change in ((self.P,lambda x:x*[-1,1,1]),(self.N,lambda x:x*[-1,1,1]),(self.UV,lambda x:x),(self.J,lambda x:np.array(swap)[x]),(self.W,lambda x:x),(self.T,lambda x:x[:,::-1]+n)):bucket.append(change(np.concatenate(bucket)))
        self.count*=2
    def move(self,matrix):
        P,N=np.concatenate(self.P),np.concatenate(self.N);self.P=[P@matrix[:3,:3].T+matrix[:3,3]];self.N=[N@np.linalg.inv(matrix[:3,:3])];self.N[0]/=np.maximum(np.linalg.norm(self.N[0],axis=1)[:,None],1e-9)
    def geometry(self):
        cat=np.concatenate;return {'POSITION':cat(self.P).tolist(),'NORMAL':cat(self.N).tolist(),'TEXCOORD_0':cat(self.UV).tolist(),'JOINTS_0':cat(self.J).tolist(),'WEIGHTS_0':cat(self.W).tolist(),'indices':cat(self.T).ravel().tolist()}

def cloud(parts,count=60000):
    """Even samples of the garments a plate must clear."""
    rng=np.random.default_rng(7);out=[]
    for g in parts:
        P=np.asarray(g['POSITION'])[np.asarray(g['indices']).reshape(-1,3)];area=np.linalg.norm(np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]),axis=1);pick=rng.choice(len(P),count//len(parts),p=area/area.sum());w=rng.dirichlet((1,1,1),len(pick));out.append((P[pick]*w[:,:,None]).sum(1))
    return np.concatenate(out)

def shell(points,origin,along,front,ts,angles,clear,reach=.022,blur=2):
    """Radii that clear the points around an axis, smoothed into a hammered form."""
    along,front=np.asarray(along,float),np.asarray(front,float);side=np.cross(along,front);d=points-origin;t=d@along;x,y=d@front,d@side;theta,r=np.arctan2(y,x),np.hypot(x,y);R=np.full((len(ts),len(angles)),np.nan)
    for i,q in enumerate(ts):
        near=np.abs(t-q)<reach
        for k,a in enumerate(angles):
            hit=near&(np.abs((theta-a+np.pi)%(2*np.pi)-np.pi)<.16)
            if hit.sum()>2:R[i,k]=np.quantile(r[hit],.985)
        good=np.isfinite(R[i])
        if good.sum()<3:raise ValueError('Plate has no body beneath it')
        R[i]=np.interp(angles,np.asarray(angles)[good],R[i][good])
    for _ in range(blur):
        padded=np.pad(R,1,mode='edge');R=np.maximum(R,(padded[1:-1,:-2]+padded[1:-1,2:]+padded[:-2,1:-1]+padded[2:,1:-1]+2*R)/6)
    R=R+clear;return np.array([[origin+along*q+(front*np.cos(a)+side*np.sin(a))*R[i,k] for k,a in enumerate(angles)] for i,q in enumerate(ts)])

def edges(mesh,P,bone,sides=True,top=True,bottom=True):
    def cut(i):return [(n,w if np.ndim(w)==0 else np.repeat(np.asarray(w)[i][None],6,0).ravel()) for n,w in bone] if isinstance(bone,list) else bone
    if bottom:mesh.rim(P[-1],cut((-1,slice(None))))
    if top:mesh.rim(P[0],cut((0,slice(None))))
    if sides:mesh.rim(P[:,0],cut((slice(None),0)));mesh.rim(P[:,-1],cut((slice(None),-1)))

def plate(body,names,world,garments):
    """Five wearable pieces over the plain clothes: {slot: geometry}."""
    B={n:np.asarray(world[i])[:3,3] for i,n in enumerate(names)};torso=cloud([garments[k] for k in ('body','rangerbody')],120000);legs=cloud([garments[k] for k in ('legs','feet','rangerlegs','rangerfeet')],160000);arms=cloud([garments[k] for k in ('arms','rangerarms','bracer','skin')],160000);out={}
    # Breastplate, collar and skirt lames.
    m=Mesh(names);full=np.linspace(-np.pi,np.pi,37);core=torso[~((np.abs(torso[:,0])>.155)&(torso[:,1]>1.36))];axis=np.array([0,0,-.030]);up,front=np.array([0,1,0.]),np.array([0,0,1.])
    ys=np.r_[np.linspace(1.515,1.44,5),np.linspace(1.40,1.055,9)];P=shell(core,axis,up,front,ys,full,.010);ridge=np.exp(-(full/.16)**2)[None]*(.012*smooth(1.50,1.36,ys)*smooth(1.02,1.12,ys))[:,None];P+=ridge[:,:,None]*front
    P[:,0]=P[:,-1]=(P[:,0]+P[:,-1])/2;s=smooth(1.12,1.30,ys)[:,None]*np.ones((1,37));bone=[('spine_03',s),('spine_02',1-s)];m.grid(P,'plate',bone,axis+up*ys[:,None,None],span=3)
    m.rim(P[-1],[('spine_03',0.),('spine_02',1.)],.006);m.rim(P[0],'spine_03',.007)
    # Raised borders where the front plate overlaps the back one.
    for k in (9,27):
        line=P[3:,k]+(P[3:,k]-axis-up*ys[3:,None])*.02;m.bar(line,np.repeat([[0,0,.012]],len(line),0),(line-axis-up*ys[3:,None])*.04,[(1,-1),(1,1),(-1,1),(-1,-1)],'trim',[('spine_03',.5),('spine_02',.5)])
    collar=np.array([[np.array([np.sin(a)*(.082+.012*t),1.512+.045*t+.006*np.cos(a)*t,-.036+np.cos(a)*(.080+.012*t)]) for a in full] for t in (0,.5,1)]);m.grid(collar[::-1],'plate','spine_03',[0,1.53,-.036],span=2);m.rim(collar[-1],'spine_03',.005)
    for lame in range(3):
        top=1.070-.052*lame;ts=np.linspace(top,top-.068,4);Q=shell(core,axis,up,front,np.maximum(ts,.955),full,.014+.007*lame);Q[:,:,1]=ts[:,None]-.018*np.exp(-(full/.5)**2)*(lame+1)/3;Q*=1+np.linspace(0,.05,4)[:,None,None]*[1,0,1];Q[:,0]=Q[:,-1]
        weight=(.5,.85,1)[lame];b=[('pelvis',weight),('spine_01',1-weight)];m.grid(Q,'plate',b,axis+up*ts[:,None,None],span=3,u0=.31*lame);m.rim(Q[-1],b,.0045)
    belt=shell(core,axis,up,front,np.array([1.082,1.066,1.050]),full,.020);m.grid(belt,'leather','spine_01',axis+up*1.066,span=5);buckle=belt[1,18]+[0,0,.004];m.bar([buckle-[.022,0,0],buckle+[.022,0,0]],[[0,.020,0]]*2,[[0,0,.006]]*2,[(1,-1),(1,1),(-1,1),(-1,-1)],'edge','spine_01')
    # Shoulders: three lames over the joint, half carried by the collarbone.
    p=Mesh(names);shoulder,elbow=B['upperarm_l'],B['lowerarm_l'];d=(elbow-shoulder)/np.linalg.norm(elbow-shoulder);above=np.array([0,1,0.]);arc=np.linspace(-1.95,1.95,19);sleeve=arms[arms[:,0]>.12]
    for lame,(a,b,gap,weight) in enumerate(((.150,.205,.012,.55),(.085,.160,.018,.45),(-.052,.108,.026,.35))):
        ts=np.linspace(a,b,7);Q=shell(sleeve,shoulder,d,above,np.clip(ts,.0,.24),arc*(1-.07*lame),gap);t=np.linspace(0,1,7);swell=(.030*np.sin(np.pi*t**.8)-.020*(1-t)**3 if lame==2 else .008*np.sin(np.pi*t))
        Q=Q+(ts-np.clip(ts,.0,.24))[:,None,None]*d;centre=shoulder+d*ts[:,None];radial=Q-centre[:,None];radial/=np.linalg.norm(radial,axis=2)[:,:,None];Q+=radial*swell[:,None,None]
        bone=[('upperarm_l',1-weight),('clavicle_l',weight)];p.grid(Q,'plate',bone,centre[:,None],span=1.4,u0=.2*lame);p.rim(Q[-1],bone,.005);p.rim(Q[0],bone,.004)
        for k in (0,-1):p.rim(Q[:,k],bone,.004)
    p.mirror();g=p.geometry();m.put(g['POSITION'],g['NORMAL'],g['TEXCOORD_0'],np.array(g['indices']).reshape(-1,3),'pelvis');m.J[-1],m.W[-1]=np.array(g['JOINTS_0']),np.array(g['WEIGHTS_0']);out['body']=m.geometry()
    # Thigh plates and knees.
    m=Mesh(names);thigh,knee,ankle=B['thigh_l'],B['calf_l'],B['foot_l'];left=legs[legs[:,0]>.012];down=np.array([0,-1,0.]);outer=np.linspace(-1.15,2.05,17)
    for a,b,gap in ((.120,.275,.016),(.235,.385,.011)):
        Q=shell(left,thigh,down,front,np.linspace(a,b,5),-outer if np.cross(down,front)[0]>0 else outer,gap);m.grid(Q,'plate','thigh_l',thigh+down*np.linspace(a,b,5)[:,None,None],span=1.6,u0=a);edges(m,Q,'thigh_l')
    ts=np.linspace(-.075,.070,7);face=np.linspace(-1.25,1.25,15);Q=shell(left,knee,down,front,ts,face,.016);bump=np.exp(-(ts/.045)**2)[:,None]*np.exp(-(face/.75)**2)[None]*.022;Q+=bump[:,:,None]*front;joint=[('calf_l',.5),('thigh_l',.5)];m.grid(Q,'plate',joint,knee+down*ts[:,None,None],u0=.4);edges(m,Q,joint);m.mirror();out['legs']=m.geometry()
    # Greaves and jointed foot plates.
    m=Mesh(names);ts=np.linspace(.085,.400,8);wrap=np.linspace(-2.25,2.25,21);Q=shell(left,knee,down,front,ts,wrap,.010);Q+=(np.exp(-(wrap/.13)**2)[None]*.010*np.sin(np.pi*np.linspace(0,1,8))[:,None])[:,:,None]*front;m.grid(Q,'plate','calf_l',knee+down*ts[:,None,None],span=2);edges(m,Q,'calf_l')
    foot=left[left[:,1]<.135];base=np.array([ankle[0],.018,0]);over=np.linspace(-1.42,1.42,13)
    for a,b,gap,bone in ((.035,.090,.010,'ball_l'),(-.005,.055,.013,'foot_l'),(-.045,.012,.016,'foot_l'),(.075,.158,.008,'ball_l')):
        ts=np.linspace(b,a,4);Q=shell(foot,base,front,np.array([0,1,0.]),np.minimum(ts,.150),over,gap,reach=.014);Q[:,:,2]+=(ts-np.minimum(ts,.150))[:,None];Q[:,:,1]=np.maximum(Q[:,:,1],.010);m.grid(Q[::-1],'plate',bone,base+front*ts[::-1][:,None,None],u0=.7+a);m.rim(Q[0],bone,.0035)
    m.mirror();out['feet']=m.geometry()
    # Glove, flared cuff and knuckle plate.
    m=Mesh(names);hand(m,garments['skin'],names,.0035,'leather');wrist=B['hand_l'];d=(wrist-elbow)/np.linalg.norm(wrist-elbow);length=np.linalg.norm(wrist-elbow);arm=arms[arms[:,0]>.4];ts=np.linspace(.045,length-.012,7);round_=np.linspace(-np.pi,np.pi,21);Q=shell(arm,elbow,d,above,ts,round_,.009);Q[:,0]=Q[:,-1]
    m.grid(Q,'plate','lowerarm_l',elbow+d*ts[:,None,None],span=1.6);m.rim(Q[0],'lowerarm_l',.006);m.rim(Q[-1],'lowerarm_l',.005)
    ts=np.linspace(-.006,.092,4);back=np.linspace(-1.1,1.1,9);palm=arm[(arm[:,0]>wrist[0]-.02)&(arm[:,2]<-.030)];Q=shell(palm,wrist-above*.012,d,above,ts,back,.009,reach=.016);m.grid(Q,'plate','hand_l',wrist+d*ts[:,None,None]-above*.03,u0=.5);edges(m,Q,'hand_l');m.mirror();out['hands']=m.geometry()
    # Open sallet: one bowl whose lower edge rises over the face and drops behind the neck.
    m=Mesh(names);C=np.array([0,1.705,-.018]);angle=np.linspace(-np.pi,np.pi,61);turn=np.abs(angle);bottom=1.752-.205*smooth(.80,1.12,turn)+.040*smooth(1.35,1.9,turn)-.045*smooth(2.0,2.8,turn);rows=np.linspace(.04,1,15);wide=.150 if body==0 else .156;Q=np.zeros((15,61,3))
    for i,s in enumerate(rows):
        y=1.905-(1.905-bottom)*s**1.55;h=np.clip((1.905-y)/.175,0,1);r=np.sqrt(np.maximum(1-(1-h)**2,0));flare=.030*smooth(1.62,1.53,y)*smooth(1.6,2.6,turn)
        Q[i,:,0]=np.sin(angle)*wide*r*(1-.10*smooth(1.66,1.55,y));Q[i,:,1]=y;Q[i,:,2]=C[2]+np.cos(angle)*(.158*r+flare)+np.cos(angle)*.004
    crest=np.exp(-(Q[:,:,0]/.011)**2)*smooth(1.76,1.80,Q[:,:,1]);Q[:,:,1]+=.012*crest;Q[:,:,2]+=np.sign(Q[:,:,2]-C[2])*.006*crest;Q[:,0]=Q[:,-1]
    m.grid(Q,'plate','Head',C-[0,.05,0],span=3);m.rim(Q[-1],'Head',.0065);brow=Q[-3,19:42];m.rim(brow+(brow-C)*.02,'Head',.004)
    lining=C+(Q[4:]-C)*.955;m.grid(lining,'cloth','Head',lining+(lining-C),span=2)
    for a in np.linspace(-2.7,2.7,12):
        k=np.argmin(np.abs(angle-a));rivet=Q[-2,k]+(Q[-2,k]-C)*.02;m.rod([rivet,rivet+(Q[-2,k]-C)*.03],[.0055,.0035],'edge','Head',6)
    out['head']=m.geometry();return out

def hand(mesh,skin,names,puff,band):
    """The bare left hand, thickened into a glove that starts above the wrist."""
    P,N=np.asarray(skin['POSITION']),np.asarray(skin['NORMAL']);T=np.asarray(skin['indices']).reshape(-1,3);T=T[(P[T][:,:,0]>.660).all(1)];used,T=np.unique(T,return_inverse=True);T=T.reshape(-1,3);P,N=P[used],N[used];lo,hi=BANDS[band]
    mesh.put(P+N*puff,N,np.c_[P[:,0]*4,lo+(hi-lo)*np.clip((P[:,2]+.12)/.14,.15,.85)],T,'hand_l');mesh.J[-1],mesh.W[-1]=np.asarray(skin['JOINTS_0'])[used],np.asarray(skin['WEIGHTS_0'])[used]

def gloves(names,world,skin):
    """Soft gloves with a turned cuff; the ranger bracers are worn with them."""
    m=Mesh(names);hand(m,skin,names,.003,'leather');wrist=np.asarray(world[names.index('hand_l')])[:3,3];pts=cloud([skin]);pts=pts[pts[:,0]>.6];d=np.array([1,0,0.]);round_=np.linspace(-np.pi,np.pi,25);ts=np.array([-.034,-.020,0,.012]);Q=shell(pts,wrist,d,np.array([0,1,0.]),ts,round_,.007);Q[:,0]=Q[:,-1];m.grid(Q,'leather','lowerarm_l',wrist+d*ts[:,None,None],span=2);m.rim(Q[0],'lowerarm_l',.004,'leather');m.rim(Q[-1],'lowerarm_l',.004,'leather');m.mirror();return m.geometry()

def shield(names,world):
    """A bowed heater strapped outside the left forearm; its point hangs past the hand."""
    m=Mesh(names);elbow=np.asarray(world[names.index('lowerarm_l')])[:3,3];base=elbow+[.165,.072,0];n=19;rows=np.linspace(0,1,n);cols=np.linspace(-1,1,15);half=.205*np.where(rows<.42,1-.03*(1-rows/.42),np.sqrt(np.maximum(1-((rows-.42)/.60)**2,0)))
    def face(lift,grow=1.):return np.array([[base+[-.265+.56*t,lift-.052*c*c*h/.205+.016*np.sin(np.pi*t),c*h*grow] for c in cols] for t,h in zip(rows,half)])
    front,back=face(.014),face(0.);bone='lowerarm_l';m.grid(front,'plate',bone,base-[0,1,0],span=.9);m.grid(back,'wood',bone,base+[0,1,0],span=.8);outline=np.concatenate([front[0],front[1:,-1],front[::-1][:,0],front[0,:1]]);m.rim(outline-[0,.006,0],bone,.011)
    spine=front[:,7]+[0,.004,0];m.bar(spine,np.repeat([[0,0,.011]],n,0),np.repeat([[0,.007,0]],n,0),[(1,0),(0,1),(-1,0)],'trim',bone);cross=front[6]+[0,.004,0];m.bar(cross,np.repeat([[.011,0,0]],15,0),np.repeat([[0,.007,0]],15,0),[(1,0),(0,1),(-1,0)],'trim',bone)
    q=np.linspace(0,2*np.pi,17);boss=np.array([[front[6,7]+[r*np.cos(a),h,r*np.sin(a)] for a in q] for h,r in ((.044,.001),(.040,.022),(.024,.040),(.004,.048))]);m.grid(boss,'plate',bone,front[6,7]-[0,.05,0]);m.rim(boss[-1],bone,.005)
    for t in (3,11):
        for c in (2,12):p=front[t,c];m.rod([p,p+[0,.007,0]],[.009,.005],'edge',bone,6)
    for x in (-.07,.06):m.bar([base+[x,-.008,-.055],base+[x,-.075,-.045],base+[x,-.105,0],base+[x,-.075,.045],base+[x,-.008,.055]],[[.013,0,0]]*5,[[0,.004,0]]*5,[(1,-1),(1,1),(-1,1),(-1,-1)],'leather',bone)
    return m.geometry()

def charm(names):
    """The ward: a stamped disc and a tooth on a cord at the left hip."""
    m=Mesh(names);C=np.array([.118,.948,.128]);b='pelvis';m.rod([C+[-.010,.092,-.012],C+[-.003,.040,0],C+[0,.022,.002]],.0028,'leather',b,5);q=np.linspace(0,2*np.pi,13);disc=np.array([[C+[r*np.cos(a),r*np.sin(a),h] for a in q] for h,r in ((.010,.001),(.007,.015),(.004,.022))]);m.grid(disc,'plate',b,C-[0,0,.03]);m.rim(disc[-1],b,.0032);m.rod([C+[0,-.020,.002],C+[.002,-.045,.006],C+[.007,-.064,.002]],[.0065,.005,.0008],'cloth',b,6);return m.geometry()

SQUARE=[(1,-1),(1,1),(-1,1),(-1,-1)];LENS=[(1,0),(.45,1),(-.45,1),(-1,0),(-.45,-1),(.45,-1)]
def tools(names):
    """Held in the right hand: +Y runs up the haft from the palm and blades lie across X."""
    b='hand_r';out={}
    def grip(m,lo,hi,r=.0145):
        ys=np.linspace(lo,hi,13);m.rod([[0,y,0] for y in ys],r+.0016*(np.arange(13)%2),'leather',b,8)
    def blade(m,lo,hi,width,thick,leaf=0.,point=.12):
        t=np.linspace(0,1,15);ys=lo+(hi-lo)*t;w=width*(1-.18*t+leaf*np.sin(np.pi*t)*(1-t))*np.where(t>1-point,np.sqrt(np.maximum((1-t)/point,0)),1)+.0006;k=thick*(1-.45*t)
        C=[[0,y,0] for y in ys];m.bar(C,[[x,0,0] for x in w],[[0,0,x] for x in k],LENS,'plate',b,span=.9)
        for s in (-1,1):m.bar([[s*x*.93,y,0] for x,y in zip(w,ys)],[[x*.085,0,0] for x in w],[[0,0,x*.24] for x in k],[(1,0),(0,1),(-1,0),(0,-1)],'edge',b,span=1)
        m.bar([[0,y,0] for y in ys[:10]],[[x*.16,0,0] for x in w[:10]],[[0,0,x*1.06] for x in k[:10]],SQUARE,'trim',b)
    def pommel(m,y,r):q=np.linspace(0,np.pi,7);m.rod([[0,y-r*np.cos(a),0] for a in q],np.maximum(r*np.sin(q),.0008),'trim',b,8)
    m=Mesh(names);grip(m,-.105,.060);pommel(m,-.122,.021);m.bar([[-.098,.090,0],[-.055,.072,0],[0,.068,0],[.055,.072,0],[.098,.090,0]],[[0,.008,0],[0,.010,0],[0,.014,0],[0,.010,0],[0,.008,0]],[[0,0,.008],[0,0,.010],[0,0,.014],[0,0,.010],[0,0,.008]],SQUARE,'trim',b);blade(m,.070,.735,.034,.0085,.10);out['Sword']=m
    m=Mesh(names);grip(m,-.075,.055,.0135);pommel(m,-.088,.017);m.bar([[-.052,.052,0],[0,.066,0],[.052,.052,0]],[[0,.007,0],[0,.011,0],[0,.007,0]],[[0,0,.008],[0,0,.012],[0,0,.008]],SQUARE,'trim',b);blade(m,.066,.345,.026,.0070,.30,.34);out['Dagger']=m
    def haft(m,lo,hi,r=.0165,wrap=.13):
        ys=np.linspace(lo,hi,9);m.rod([[.002*np.sin(y*14),y,0] for y in ys],r*(1+.05*np.cos(ys*30)),'wood',b,8);grip(m,-.075,wrap-.06,r+.0015);m.rod([[0,lo-.004,0],[0,lo+.022,0]],r+.004,'trim',b,8)
    m=Mesh(names);haft(m,-.150,.470)
    for k in range(7):
        a=k*2*np.pi/7;d=np.array([np.cos(a),0,np.sin(a)]);side=np.array([-d[2],0,d[0]]);ys=np.array([.405,.445,.490,.535,.570]);r=np.array([.020,.046,.058,.044,.018]);m.bar([d*x*.62+[0,y,0] for x,y in zip(r,ys)],[d*x*.42 for x in r],[side*.006]*5,[(1,0),(.2,1),(-1,1),(-1,-1),(.2,-1)],'plate',b)
    m.rod([[0,.392,0],[0,.400,0],[0,.575,0],[0,.590,0],[0,.622,0]],[.020,.026,.026,.018,.001],'trim',b,10);out['Mace']=m
    m=Mesh(names);haft(m,-.250,.500,.0175);xs=np.array([.052,.020,-.030,-.075,-.120,-.152]);hs=np.array([.030,.034,.032,.050,.082,.108]);cy=np.array([.405,.405,.405,.398,.384,.374]);m.bar([[x,y,0] for x,y in zip(xs,cy)],[[0,h,0] for h in hs],[[0,0,t] for t in (.020,.026,.022,.013,.007,.0025)],[(1,-.6),(1,.6),(0,1),(-1,.6),(-1,-.6),(0,-1)],'plate',b,span=.6)
    arc=np.linspace(-1,1,9);m.bar([[-.153-.012*(1-a*a),.374+.108*a,0] for a in arc],[[.012,0,0]]*9,[[0,0,.0038]]*9,[(1,0),(0,1),(-1,0),(0,-1)],'edge',b);m.rod([[0,.365,0],[0,.445,0]],.024,'trim',b,8);out['Axe']=m
    m=Mesh(names);haft(m,-.250,.545,.0170,.09);xs=np.linspace(-.300,.300,13);u=np.abs(xs)/.300;m.bar([[x,.485-.085*(x/.300)**2,0] for x in xs],[[0,h,0] for h in .030*(1-u**1.4)+.004],[[0,0,h] for h in .021*(1-u**1.5)+.003],[(1,-.7),(1,.7),(0,1),(-1,.7),(-1,-.7),(0,-1)],'plate',b,span=1);m.rod([[0,.440,0],[0,.530,0]],.027,'trim',b,8);out['Pickaxe']=m
    m=Mesh(names);haft(m,-.146,.300,.0165);m.bar([[-.088,.262,0],[-.070,.262,0],[-.045,.262,0],[.045,.262,0],[.070,.262,0],[.092,.262,0]],[[0,.030,0],[0,.034,0],[0,.026,0],[0,.026,0],[0,.032,0],[0,.026,0]],[[0,0,.030],[0,0,.034],[0,0,.026],[0,0,.026],[0,0,.032],[0,0,.026]],[(1,-.6),(1,.6),(.6,1),(-.6,1),(-1,.6),(-1,-.6),(-.6,-1),(.6,-1)],'plate',b);m.rod([[0,.228,0],[0,.300,0]],.022,'trim',b,8);out['Hammer']=m
    m=Mesh(names);ys=np.linspace(-.21,1.35,18);bend=lambda y:.10*np.clip(y/1.35,0,1)**2.4;m.rod([[-bend(y),y,0] for y in ys],np.linspace(.0145,.0035,18),'wood',b,7);grip(m,-.16,.07,.0165)
    for y in (.30,.62,.95,1.28):m.rod([[-bend(y),y-.008,0],[-bend(y),y+.008,0]],.0145-.0075*y,'leather',b,7)
    tip=np.array([-bend(1.35),1.35,0]);end=tip+[-1.31,-.76,0];m.rod([tip,(tip+end)/2,end],.0013,'cloth',b,4);m.rod([end,end+[-.026,-.015,0],end+[-.047,-.028,0]],[.004,.011,.003],'edge',b,7);out['Rod']=m
    for label in ('Bow','BowDrawn'):
        m=Mesh(names);t=np.linspace(-1,1,25);y=t*(.60 if label=='Bow' else .575);curve=(.17 if label=='Bow' else .215)*t*t-.045*np.clip(np.abs(t)-.72,0,1)**2*12
        m.bar(np.c_[curve,y,0*t],[[.0125-.005*abs(q),0,0] for q in t],[[0,0,.019-.011*abs(q)] for q in t],[(1,-.7),(1,.7),(0,1),(-1,.7),(-1,-.7),(0,-1)],'wood',b,span=2);grip(m,-.065,.065,.0185)
        for q in (-1,-.46,.46,1):k=np.argmin(np.abs(t-q));p=np.array([curve[k],y[k],0]);m.rod([p-[0,.012,0],p+[0,.012,0]],.0155 if abs(q)<1 else .0125,'trim',b,7)
        m.tips=[[curve[0],y[0],0],[curve[-1],y[-1],0]]
        if label=='Bow':m.rod([m.tips[0],m.tips[1]],.0022,'cloth',b,4)
        out[label]=m
    return out

def nock(mesh,names,world):
    """The string and arrow of a drawn bow: tied to the limb tips, carried by the drawing hand."""
    W={n:np.asarray(world[names.index(n)])[:3,3] for n in ('hand_l','lowerarm_l')};along=W['hand_l']-W['lowerarm_l'];along/=np.linalg.norm(along);tail=W['hand_l']+along*.095
    for tip in mesh.string:
        C=np.array([tip,tail]);start=mesh.count;mesh.rod(C,.0024,'cloth','hand_r',4,caps=False);P=mesh.P[-1];near=np.linalg.norm(P-tail,axis=1)<np.linalg.norm(P-C[0],axis=1);mesh.J[-1][near,0]=names.index('hand_l')
    side=np.cross(along,[0,1,0]);side/=np.linalg.norm(side);up=np.cross(side,along);mesh.rod([tail-along*.02,tail+along*.76],.0048,'wood','hand_l',6)
    h=tail+along*.74;mesh.bar([h,h+along*.018,h+along*.075],[side*.004,side*.014,side*.0006],[up*.003,up*.005,up*.0006],[(1,0),(0,1),(-1,0),(0,-1)],'edge','hand_l')
    for a in (90,210,330):
        d=side*np.cos(np.radians(a))+up*np.sin(np.radians(a));mesh.grid(np.array([[tail+along*x+d*y for x,y in ((.03,.004),(.15,.004))],[tail+along*x+d*y for x,y in ((.02,.024),(.12,.020))]]),'cloth','hand_l',tail+along*.08+np.cross(d,along))
