"""Original work swings: the tool follows a keyed arc and the body is solved to it.

Character space is +Y up, +Z forward, +X the character's left. A tool's haft is +Y and
its cutting edge -X, so an edge always leads the arc between the two haft directions.
"""
import math
import numpy as np

def unit(v):v=np.asarray(v,float);return v/np.linalg.norm(v)
def perp(v,axis):v=np.asarray(v,float);return unit(v-axis*(v@axis))
def turn(axis,degrees):
    x,y,z=unit(axis);a=math.radians(degrees);c,s=math.cos(a),math.sin(a);K=np.array([[0,-z,y],[z,0,-x],[-y,x,0]]);return np.eye(3)+s*K+(1-c)*K@K
def swing(a,b):
    a,b=unit(a),unit(b);axis=np.cross(a,b);n=np.linalg.norm(axis);return np.eye(3) if n<1e-9 else turn(axis,math.degrees(math.atan2(n,a@b)))
def twist(rotation,axis):
    """Signed degrees a rotation turns about an axis."""
    q=np.array([rotation[2,1]-rotation[1,2],rotation[0,2]-rotation[2,0],rotation[1,0]-rotation[0,1]]);return math.degrees(2*math.atan2(q@axis,1+np.trace(rotation)))

# time: 0 is fully wound up, 1 is the strike. Values between follow the haft around its arc.
CLIPS={
    # A two-handed felling cut, from over the right shoulder down into the trunk.
    'Chop':dict(seconds=1.3,phase=[(0,0),(.10,-.06),(.24,.10),(.36,1),(.42,1.02),(.52,.98),(.62,.90),(.86,.12),(1,0)],
        haft=((-.42,.72,-.55),(.10,.06,.99)),palm=((-.27,1.47,.02),(-.10,1.30,.34),(.02,.94,.38)),lean=(-6,24),turn=(-38,18),drop=(.05,.12),other=-.165),
    # Overhead with both hands, the lower point finding the seam.
    'Mine':dict(seconds=1.6,phase=[(0,0),(.12,-.05),(.26,.12),(.38,1),(.44,1.03),(.54,.98),(.64,.88),(.88,.10),(1,0)],
        haft=((-.16,.62,-.77),(.02,-.06,.98)),palm=((-.15,1.60,.08),(-.08,1.42,.36),(-.03,.88,.40)),lean=(-10,34),turn=(-10,6),drop=(.03,.15),other=-.165),
    # Short, square blows onto the anvil face; the left hand steadies the work.
    'Hammer':dict(seconds=1.0,phase=[(0,0),(.10,-.05),(.24,.10),(.38,1),(.44,.93),(.52,.99),(.62,.90),(.88,.08),(1,0)],
        haft=((-.10,.93,-.35),(.10,.12,.99)),palm=((-.25,1.36,.17),(-.20,1.22,.30),(-.13,.98,.32)),lean=(6,20),turn=(-10,6),drop=(.03,.07),steady=(.17,1.06,.25)),
    # The rod out over the water, breathing, with one small lift of the tip.
    'Fish':dict(seconds=4.0,phase=[(0,0),(.25,.35),(.5,0),(.62,-.1),(.70,1),(.80,.55),(1,0)],
        haft=((.10,.42,.90),(.08,.60,.80)),palm=((-.09,1.06,.31),(-.09,1.08,.31),(-.09,1.10,.30)),lean=(4,1),turn=(-8,-10),drop=(.02,.02),other=-.125,edge=(0,-1,0)),
    # Side-on behind an upright bow: the free hand hooks the string, draws to the jaw and lets go.
    'Shoot':dict(seconds=2.0,phase=[(0,.1),(.12,.45),(.24,.85),(.40,1),(.42,1.05),(.50,1),(.72,.7),(1,.1)],
        haft=((-.10,.99,.10),(-.05,1,.02)),palm=((-.06,1.20,.43),(.0,1.36,.50),(.05,1.43,.53)),lean=(4,-2),turn=(50,72),drop=(.02,.04),edge=(0,0,1),face=.08,
        feet={'l':((.17,-.20),62),'r':((-.10,.22),12)},
        free=[(0,.10,1.24,.24),(.10,.06,1.40,.29),(.16,.06,1.46,.265),(.40,.085,1.475,-.09),(.42,.11,1.475,-.15),(.52,.15,1.44,-.15),(.74,.20,1.24,.06),(1,.10,1.24,.24)]),
    # Down on the heels over the kindling, striking steel along flint.
    'Kindle':dict(seconds=1.0,phase=[(0,0),(.16,-.1),(.34,1),(.46,.9),(.62,0),(.72,-.1),(.86,.7),(1,0)],
        haft=((-.2,.8,.5),(.1,.3,.95)),palm=((-.16,.76,.33),(-.12,.69,.36),(-.05,.61,.35)),lean=(44,50),turn=(-4,4),drop=(.45,.47),steady=(.10,.60,.28),feet={'l':((.17,.16),24),'r':((-.19,-.12),-26)}),
}
FEET={'l':((.21,.18),18),'r':((-.23,-.13),-30)}

def solve(names,bind,grips,clip,fps=60):
    """World pose per frame. `bind` and `grips` are matrices; `grips` map each hand to its held haft."""
    spec=CLIPS[clip];at={n:i for i,n in enumerate(names)};rest={n:np.asarray(bind[i]) for n,i in at.items()};times=np.linspace(0,1,round(spec['seconds']*fps)+1)
    keys=np.array(spec['phase'],float);start,end=map(unit,spec['haft']);axis=np.cross(start,end);arc=math.degrees(math.atan2(np.linalg.norm(axis),start@end));P=np.array(spec['palm']);frames=[];worst=9.
    for time in times:
        k=min(int(np.searchsorted(keys[:,0],time,side='right'))-1,len(keys)-2);u=(time-keys[k,0])/(keys[k+1,0]-keys[k,0]);u=u*u*(3-2*u);s=keys[k,1]*(1-u)+keys[k+1,1]*u
        mix=lambda pair:pair[0]*(1-s)+pair[1]*s
        haft=turn(axis,arc*s)@start;edge=perp(spec['edge'],haft) if 'edge' in spec else np.cross(unit(axis),haft)
        palm=P[0]*(1-s)**2+(2*P[1]-(P[0]+P[2])/2)*2*s*(1-s)+P[2]*s*s
        tool=np.column_stack((-edge,haft,np.cross(-edge,haft)));world={}
        def child(name,parent,rotation):
            m=np.eye(4);m[:3,:3]=rotation;m[:3,3]=(world[parent]@np.linalg.inv(rest[parent])@rest[name])[:3,3];world[name]=m
        pelvis=rest['pelvis'].copy();pelvis[:3,3]+=[0,-mix(spec['drop'])-.02,-.0028*mix(spec['lean'])]
        def body(share):return turn([0,1,0],-mix(spec['turn'])*-share)@turn([1,0,0],mix(spec['lean'])*share)
        pelvis[:3,:3]=body(.25)@rest['pelvis'][:3,:3];world['root']=rest['root'].copy();world['pelvis']=pelvis
        face=spec.get('face',.30)
        for name,parent,share in (('spine_01','pelvis',.45),('spine_02','spine_01',.75),('spine_03','spine_02',1.),('neck_01','spine_03',2*face),('Head','neck_01',face)):child(name,parent,body(share)@rest[name][:3,:3])
        def limb(root,mid,tip,target,pole):
            a,b=np.linalg.norm(rest[mid][:3,3]-rest[root][:3,3]),np.linalg.norm(rest[tip][:3,3]-rest[mid][:3,3]);o=world[root][:3,3];d=target-o;n=np.linalg.norm(d);slack=a+b-n;n=min(n,(a+b)*.998);d=unit(d)
            along=(a*a-b*b+n*n)/(2*n);joint=o+d*along+perp(pole,d)*math.sqrt(max(0,a*a-along*along))
            base=world[root][:3,:3];world[root][:3,:3]=swing(base@rest[root][:3,:3].T@(rest[mid][:3,3]-rest[root][:3,3]),joint-o)@base
            child(mid,root,world[root][:3,:3]@rest[root][:3,:3].T@rest[mid][:3,:3]);base=world[mid][:3,:3];world[mid][:3,:3]=swing(base@rest[mid][:3,:3].T@(rest[tip][:3,3]-rest[mid][:3,3]),o+d*n-joint)@base
            return slack
        for side,sign in (('l',1),('r',-1)):
            child('clavicle_'+side,'spine_03',body(1.)@rest['clavicle_'+side][:3,:3]);child('upperarm_'+side,'clavicle_'+side,body(1.)@rest['upperarm_'+side][:3,:3])
            G=grips[side];elbow=np.array([sign*(.55+.35*s),-.75+.95*s,-.35]);held=side=='r' or 'other' in spec
            if held:
                spot=palm if side=='r' else palm+haft*spec['other'];frame=tool
                if side=='l':
                    away=perp(spot-world['upperarm_l'][:3,3],haft);frame=np.column_stack((-away,haft,np.cross(-away,haft)))
                hand=frame@G[:3,:3].T;wrist=spot-hand@G[:3,3]
            elif 'free' in spec:
                hand=None;path=np.array(spec['free'],float);j=min(int(np.searchsorted(path[:,0],time,side='right'))-1,len(path)-2);v=(time-path[j,0])/(path[j+1,0]-path[j,0]);v=v*v*(3-2*v);wrist=path[j,1:]*(1-v)+path[j+1,1:]*v;elbow=np.array([.8,.15,-.7])
            else:hand=None;wrist=np.array(spec['steady'])
            worst=min(worst,limb('upperarm_'+side,'lowerarm_'+side,'hand_'+side,wrist,elbow))
            follow=world['lowerarm_'+side][:3,:3]@rest['lowerarm_'+side][:3,:3].T@rest['hand_'+side][:3,:3]
            forearm=unit(world['lowerarm_'+side][:3,:3]@rest['lowerarm_'+side][:3,:3].T@(rest['hand_'+side][:3,3]-rest['lowerarm_'+side][:3,3]))
            # The drawing hand always points down the arrow.
            if hand is None:hand=swing(forearm,[0,0,1])@follow if 'free' in spec else follow
            along=forearm
            world['lowerarm_'+side][:3,:3]=turn(along,.6*twist(hand@follow.T,along))@world['lowerarm_'+side][:3,:3];child('hand_'+side,'lowerarm_'+side,hand)
            child('thigh_'+side,'pelvis',world['pelvis'][:3,:3]@rest['pelvis'][:3,:3].T@rest['thigh_'+side][:3,:3])
            (x,z),yaw=spec.get('feet',FEET)[side];limb('thigh_'+side,'calf_'+side,'foot_'+side,np.array([x,rest['foot_'+side][1,3],z]),np.array([math.sin(math.radians(yaw)),0,1.]))
            child('foot_'+side,'calf_'+side,turn([0,1,0],yaw)@rest['foot_'+side][:3,:3])
        frames.append(world)
    return times*spec['seconds'],frames,worst
