"""Original low-poly Oathmere characters, using a vendored Mixamo-compatible rig.

Only Python's standard library is needed. See docs/art/2026-11-08-character-
animation-provenance.md for motion provenance and replacement workflow.
"""
import argparse
import copy
import hashlib
import json
import math
from pathlib import Path
import struct

ROOT = Path(__file__).resolve().parents[1]
DEFAULT_SOURCE = ROOT / 'game/assets/models/characters/source/MixamoMotion.gltf'
IDENTITY = [float(i % 5 == 0) for i in range(16)]


def add(a, b): return tuple(x+y for x,y in zip(a,b))
def sub(a, b): return tuple(x-y for x,y in zip(a,b))
def scale(a, b): return tuple(x*b for x in a)
def cross(a,b): return (a[1]*b[2]-a[2]*b[1], a[2]*b[0]-a[0]*b[2], a[0]*b[1]-a[1]*b[0])
def unit(a): return scale(a,1/math.sqrt(sum(v*v for v in a)))
def multiply(a,b): return [sum(a[k*4+r]*b[c*4+k] for k in range(4)) for c in range(4) for r in range(4)]
def point(m,p): return tuple(sum(m[k*4+r]*p[k] for k in range(3))+m[12+r] for r in range(3))


def quaternion(a,b):
    x,y,z,w=a; X,Y,Z,W=b
    return unit((w*X+x*W+y*Z-z*Y,w*Y-x*Z+y*W+z*X,w*Z+x*Y-y*X+z*W,w*W-x*X-y*Y-z*Z))


def euler(x,y,z):
    def axis(i,d):
        q=[0.,0.,0.,math.cos(math.radians(d)/2)];q[i]=math.sin(math.radians(d)/2);return q
    return quaternion(quaternion(axis(0,x),axis(1,y)),axis(2,z))


def rotation_between(a,b):
    a,b=unit(a),unit(b);dot=sum(x*y for x,y in zip(a,b))
    if dot < -.999999:
        axis=unit(cross(a,(1,0,0) if abs(a[0])<.9 else (0,0,1)))
        return (*axis,0.)
    return unit((*cross(a,b),1+dot))


def aim_arm(nodes,names,side,target,hint):
    """Author a two-bone pose in world space without altering bone lengths."""
    upper,fore,hand=[names[side+n] for n in ['Arm','ForeArm','Hand']]
    parents={c:i for i,n in enumerate(nodes) for c in n.get('children',[])}
    world=worlds(nodes);origin=world[upper][12:15]
    l1=math.sqrt(sum(v*v for v in nodes[fore]['translation']))
    l2=math.sqrt(sum(v*v for v in nodes[hand]['translation']))
    delta=sub(target,origin);distance=min(math.sqrt(sum(v*v for v in delta)),l1+l2-.1)
    direction=unit(delta);target=add(origin,scale(direction,distance))
    along=(l1*l1-l2*l2+distance*distance)/(2*distance)
    bend=sub(hint,origin);bend=sub(bend,scale(direction,sum(x*y for x,y in zip(bend,direction))))
    elbow=add(add(origin,scale(direction,along)),scale(unit(bend),math.sqrt(max(0,l1*l1-along*along))))
    for node,child,end in [(upper,fore,elbow),(fore,hand,target)]:
        world=worlds(nodes);parent=world[parents[node]]
        desired=unit(sub(end,world[node][12:15]))
        # Inverse rotation into parent space, keeping the relaxed-pose twist.
        local=tuple(sum(parent[r*4+k]*desired[k] for k in range(3)) for r in range(3))
        rotation=nodes[node].get('rotation',[0,0,0,1])
        rotated=point(matrix({'rotation':rotation}),unit(nodes[child]['translation']))
        nodes[node]['rotation']=quaternion(rotation_between(rotated,local),rotation)


def matrix(n):
    x,y,z,w=unit(n.get('rotation',[0,0,0,1]));t=n.get('translation',[0,0,0])
    return [1-2*(y*y+z*z),2*(x*y+z*w),2*(x*z-y*w),0,2*(x*y-z*w),1-2*(x*x+z*z),2*(y*z+x*w),0,2*(x*z+y*w),2*(y*z-x*w),1-2*(x*x+y*y),0,*t,1]


def worlds(nodes):
    result={}; children={i for n in nodes for i in n.get('children',[])}
    def visit(i,parent):
        result[i]=multiply(parent,matrix(nodes[i]))
        for c in nodes[i].get('children',[]):visit(c,result[i])
    for i in range(len(nodes)):
        if i not in children:visit(i,IDENTITY)
    return result


def read_accessor(g,folder,i):
    a=g['accessors'][i];v=g['bufferViews'][a['bufferView']]
    data=(folder/g['buffers'][v['buffer']]['uri']).read_bytes()
    fmt,size={5126:('f',4),5123:('H',2),5125:('I',4)}[a['componentType']]
    n={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4,'MAT4':16}[a['type']]
    offset=v.get('byteOffset',0)+a.get('byteOffset',0)
    return [list(struct.unpack_from('<'+fmt*n,data,offset+j*v.get('byteStride',n*size))) for j in range(a['count'])]


class Document:
    def __init__(self):
        self.g={'asset':{'version':'2.0','generator':'Oathmere original character generator v2'},'accessors':[],'bufferViews':[]}
        self.binary=bytearray()

    def accessor(self,rows,kind,component=5126,bounds=False):
        while len(self.binary)%4:self.binary.append(0)
        offset=len(self.binary);fmt={5126:'f',5123:'H',5125:'I'}[component]
        for row in rows:self.binary.extend(struct.pack('<'+fmt*len(row),*row))
        view=len(self.g['bufferViews']);self.g['bufferViews'].append({'buffer':0,'byteOffset':offset,'byteLength':len(self.binary)-offset})
        a={'bufferView':view,'componentType':component,'count':len(rows),'type':kind}
        if bounds:a.update(min=[min(r[c] for r in rows) for c in range(len(rows[0]))],max=[max(r[c] for r in rows) for c in range(len(rows[0]))])
        self.g['accessors'].append(a);return len(self.g['accessors'])-1

    def write(self,output,name):
        output.mkdir(parents=True,exist_ok=True)
        self.g['buffers']=[{'uri':name+'.bin','byteLength':len(self.binary)}]
        (output/(name+'.bin')).write_bytes(self.binary)
        (output/(name+'.gltf')).write_text(json.dumps(self.g,separators=(',',':'))+'\n',encoding='utf-8')


def import_source(source,output):
    """Strip stock mesh data; preserve exact skeleton, inverse binds and clip samples."""
    g=json.loads(source.read_text());d=Document();d.g['nodes']=copy.deepcopy(g['nodes'])
    for n in d.g['nodes']:
        n.pop('mesh',None);n.pop('skin',None)
    d.g['skins']=[copy.deepcopy(g['skins'][0])]
    d.g['skins'][0]['inverseBindMatrices']=d.accessor(read_accessor(g,source.parent,g['skins'][0]['inverseBindMatrices']),'MAT4')
    d.g['animations']=copy.deepcopy(g['animations']);mapping={}
    for clip in d.g['animations']:
        for sampler in clip['samplers']:
            for key in ['input','output']:
                old=sampler[key]
                if old not in mapping:
                    a=g['accessors'][old];mapping[old]=d.accessor(read_accessor(g,source.parent,old),a['type'],bounds=key=='input')
                sampler[key]=mapping[old]
    d.g['scenes']=g['scenes'];d.g['scene']=0
    d.g['asset']['extras']={'source':'AetherCore/projects/HumanDemo/assets/models/Human/Human.gltf','source_sha256':hashlib.sha256(source.read_bytes()).hexdigest(),'content':'Skeleton and idle/walk only; stock geometry excluded'}
    d.write(output,'MixamoMotion')


class Geometry:
    def __init__(self,joints):
        self.positions=[];self.normals=[];self.colors=[];self.joints=[];self.weights=[];self.joint_map=joints

    def face(self,vertices,color,weights):
        n=unit(cross(sub(vertices[1],vertices[0]),sub(vertices[2],vertices[0])))
        for p,w in zip(vertices,weights):
            self.positions.append(p);self.normals.append(n);self.colors.append((*color,1.))
            entries=list(w.items());self.joints.append([self.joint_map[j] for j,v in entries]+[0]*(4-len(entries)))
            self.weights.append([v for j,v in entries]+[0.]*(4-len(entries)))

    def tube(self,rings,color,sides=8):
        # Rings contain center, two radial axes, radius, depth and joint weights.
        points=[]
        for c,u,v,r,d,w in rings:
            points.append([add(c,add(scale(u,r*math.cos(2*math.pi*i/sides)),scale(v,d*math.sin(2*math.pi*i/sides)))) for i in range(sides)])
        for k in range(len(points)-1):
            for i in range(sides):
                j=(i+1)%sides;a,b=points[k][i],points[k][j];c,d=points[k+1][j],points[k+1][i]
                wa,wb=rings[k][-1],rings[k+1][-1]
                self.face([a,b,c],color,[wa,wa,wb]);self.face([a,c,d],color,[wa,wb,wb])
        for k,reverse in [(0,True),(-1,False)]:
            for i in range(sides):
                p=[rings[k][0],points[k][i],points[k][(i+1)%sides]]
                if reverse:p.reverse()
                self.face(p,color,[rings[k][-1]]*3)

    def box(self,center,extent,color,weight,transform=None):
        p=[add(center,(x*extent[0],y*extent[1],z*extent[2])) for x,y,z in [(-1,-1,-1),(1,-1,-1),(1,1,-1),(-1,1,-1),(-1,-1,1),(1,-1,1),(1,1,1),(-1,1,1)]]
        if transform:p=[point(transform,v) for v in p]
        for a,b,c,d in [(0,3,2,1),(4,5,6,7),(0,4,7,3),(1,2,6,5),(0,1,5,4),(3,7,6,2)]:
            self.face([p[a],p[b],p[c]],color,[weight]*3);self.face([p[a],p[c],p[d]],color,[weight]*3)

    def solid(self,points,faces,color,weight):
        """Convex authored polyhedron, including correctly wound mirrored tools."""
        center=tuple(sum(p[k] for p in points)/len(points) for k in range(3))
        for face in faces:
            normal=cross(sub(points[face[1]],points[face[0]]),sub(points[face[2]],points[face[0]]))
            if sum(a*b for a,b in zip(normal,sub(points[face[0]],center)))<0:face=tuple(reversed(face))
            for i in range(1,len(face)-1):
                self.face([points[face[0]],points[face[i]],points[face[i+1]]],color,[weight]*3)

    def emit(self,d,material):
        return {'attributes':{'POSITION':d.accessor(self.positions,'VEC3',bounds=True),'NORMAL':d.accessor(self.normals,'VEC3'),'COLOR_0':d.accessor(self.colors,'VEC4'),'JOINTS_0':d.accessor(self.joints,'VEC4',5123),'WEIGHTS_0':d.accessor(self.weights,'VEC4')},'indices':d.accessor([[i] for i in range(len(self.positions))],'SCALAR',5125),'material':material,'mode':4}


def character_geometry(nodes,skin,guide):
    transforms=worlds(nodes);byname={n['name'].removeprefix('mixamorig_'):i for i,n in enumerate(nodes)}
    joint_map={nodes[j]['name'].removeprefix('mixamorig_'):i for i,j in enumerate(skin['joints'])}
    def pos(name):return tuple(transforms[byname[name]][12:15])
    body=Geometry(joint_map)
    skin_color=(.68,.47,.32) if not guide else (.77,.58,.40)
    cloth=(.21,.31,.35) if not guide else (.31,.36,.22)
    cloth_light=(.27,.38,.41) if not guide else (.38,.42,.27)
    trim=(.64,.48,.25);leather=(.25,.17,.105);pants=(.28,.27,.23);hair=(.20,.12,.075) if not guide else (.57,.55,.47)
    def torso_ring(y,r,d,w,z=0):return ((0,y,z),(1,0,0),(0,0,-1),r,d,w)
    # Broad chest, fitted waist and flared hem form an identifiable human
    # silhouette even at the oblique gameplay camera. Overlap only hides seams.
    body.tube([torso_ring(86,25,14,{'Hips':1}),torso_ring(94,23,13,{'Hips':1}),torso_ring(108,20,12,{'Hips':.45,'Spine':.55}),torso_ring(124,26,14,{'Spine1':.5,'Spine2':.5}),torso_ring(140,27,13,{'Spine2':1}),torso_ring(146,19,10,{'Spine2':1})],cloth)
    body.tube([torso_ring(86,25.5,14.4,{'Hips':1}),torso_ring(90,25,14,{'Hips':1})],cloth_light)
    body.tube([torso_ring(102,21.5,13.2,{'Hips':.7,'Spine':.3}),torso_ring(108,21.5,13.2,{'Hips':.45,'Spine':.55})],leather)
    body.box((0,105,13.8),(3.6,2.6,1),trim,{'Hips':.6,'Spine':.4})
    body.box((0,105,15),(1.8,1.3,.5),(.18,.14,.10),{'Hips':.6,'Spine':.4})
    # Open folded collar, inset shirt and two small fastenings.
    body.tube([torso_ring(144,9.6,7.6,{'Spine2':1}),torso_ring(151,7.8,6.5,{'Neck':1})],(.66,.61,.47))
    for sign in [-1,1]:
        body.solid([(sign*2,144,10.8),(sign*13,144,9.4),(sign*8,133,14.8)],[(0,1,2),(2,1,0)],cloth_light,{'Spine2':1})
    for y in [130,123]:body.box((0,y,14.4),(1.2,1.2,.7),trim,{'Spine2':1})
    for side in ['Left','Right']:
        upper,fore,hand=[side+x for x in ['Arm','ForeArm','Hand']]
        a,b,c=pos(upper),pos(fore),pos(hand)
        direction=unit(sub(c,a));u=(0,0,1);v=unit(cross(direction,u))
        middle=add(scale(a,.40),scale(b,.60))
        body.tube([(a,u,v,12,11,{upper:1}),(middle,u,v,10.2,9.5,{upper:1}),(add(middle,scale(direction,3)),u,v,9.7,9,{upper:1})],cloth)
        body.tube([(middle,u,v,10.5,9.8,{upper:1}),(add(middle,scale(direction,3)),u,v,10.2,9.5,{upper:1})],cloth_light)
        body.tube([(middle,u,v,8.5,8.2,{upper:1}),(b,u,v,8,7.5,{upper:.25,fore:.75}),(add(scale(b,.45),scale(c,.55)),u,v,8.8,7.3,{fore:1}),(c,u,v,5.7,5.3,{hand:1})],skin_color)
        # Leather bracer gives the forearm a deliberate broad/narrow profile.
        body.tube([(add(scale(b,.25),scale(c,.75)),u,v,9.2,8.1,{fore:1}),(add(c,scale(direction,-2)),u,v,7.4,6.8,{fore:.7,hand:.3})],leather)
        body.tube([(c,u,v,5.8,4.3,{hand:1}),(add(c,scale(direction,6)),u,v,6.2,4.6,{hand:1}),(add(c,scale(direction,12)),u,v,4.6,3.7,{hand:1})],skin_color,sides=6)
        # Mitten palm, thumb and knuckle block; no disconnected finger sticks.
        thumb=add(add(c,scale(direction,4)),scale(v,5.2))
        body.tube([(thumb,u,v,3,2.8,{hand:1}),(add(thumb,scale(direction,5)),u,v,2.6,2.4,{hand:1})],skin_color,sides=6)
        hip,knee,ankle=[side+x for x in ['UpLeg','Leg','Foot']]
        a,b,c=pos(hip),pos(knee),pos(ankle)
        body.tube([(a,(1,0,0),(0,0,1),11,12,{hip:1}),(add(scale(a,.5),scale(b,.5)),(1,0,0),(0,0,1),10.7,10.5,{hip:1}),(b,(1,0,0),(0,0,1),8.4,8.4,{hip:.25,knee:.75}),(add(c,(0,16,0)),(1,0,0),(0,0,1),8.2,8,{knee:1})],pants)
        body.tube([(add(c,(0,26,0)),(1,0,0),(0,0,1),8.7,8.8,{knee:1}),(add(c,(0,20,0)),(1,0,0),(0,0,1),9,9,{knee:1}),(add(c,(0,0,1)),(1,0,0),(0,0,1),7.5,8,{ankle:1})],leather)
        body.tube([(add(c,(0,25,0)),(1,0,0),(0,0,1),9.1,9.2,{knee:1}),(add(c,(0,28,0)),(1,0,0),(0,0,1),9.1,9.2,{knee:1})],(.37,.26,.15))
        # Tapered footwear has an ankle, broad toe cap and a distinct thick sole.
        body.tube([((c[0],1.8,5),(1,0,0),(0,0,-1),8.3,13.3,{ankle:1}),((c[0],7,5),(1,0,0),(0,0,-1),8.2,13,{ankle:1}),((c[0],12,1),(1,0,0),(0,0,-1),6.5,8,{ankle:1})],leather)
        body.tube([((c[0],0,5),(1,0,0),(0,0,-1),8.7,13.8,{ankle:1}),((c[0],2.8,5),(1,0,0),(0,0,-1),8.7,13.8,{ankle:1})],(.13,.115,.09))
    head=pos('Head');z=head[2];head_w={'Head':1}
    # Jaw, cheeks, brow and flattened crown are deliberately different planes.
    body.tube([torso_ring(150,7,7,head_w,z+1),torso_ring(154,10.5,9,head_w,z+1),torso_ring(163,13.4,11,head_w,z),torso_ring(173,13.1,11,head_w,z),torso_ring(179,9.5,8.5,head_w,z),torso_ring(182,3,3,head_w,z)],skin_color)
    body.tube([torso_ring(172,13.8,11.6,head_w,z-.4),torso_ring(179,11,10,head_w,z-.4),torso_ring(184,4.5,5,head_w,z-1)],hair)
    # A swept fringe, sideburns and ears break the previous cylindrical head.
    body.solid([(-12,174,z+7),(10,176,z+7),(8,168,z+10),(-6,170,z+11)],[(0,1,2,3),(3,2,1,0)],hair,head_w)
    for sign in [-1,1]:
        body.box((sign*12.5,169,z),(1.6,4.5,5),hair,head_w)
        ear=(sign*13.2,162,z-1)
        body.box(ear,(2,3.7,2.6),skin_color,head_w)
        body.box((sign*4.8,166,z+10.5),(2.1,.85,.7),(.08,.085,.065),head_w)
        body.box((sign*4.9,169,z+10.7),(2.8,.7,.5),hair,head_w)
    body.solid([(-2,166,z+10),(2,166,z+10),(2.1,159,z+10),(-2.1,159,z+10),(0,161,z+15)],[(0,1,4),(1,2,4),(2,3,4),(3,0,4),(3,2,1,0)],skin_color,head_w)
    body.box((0,156.5,z+10),(3,.65,.5),(.35,.19,.13),head_w)
    # Tapered backpack and two front straps read as travel equipment, not a cube.
    def pack_ring(y,r,d):return ((0,y,-15),(1,0,0),(0,0,-1),r,d,{'Spine1':.4,'Spine2':.6})
    body.tube([pack_ring(113,10,4),pack_ring(126,13,6),pack_ring(140,10,4)],leather)
    for x in [-14,14]:body.box((x,129,12),(1.6,12,1.3),leather,{'Spine2':1})
    body.box((17,98,12),(5.5,7,3.5),leather,{'Hips':1})
    body.box((17,101,15.8),(1.3,1.8,.6),trim,{'Hips':1})
    if guide:
        body.tube([torso_ring(149,3,3,head_w,z+7),torso_ring(154,8,6,head_w,z+7),torso_ring(159,10,6,head_w,z+7)],hair,sides=6)
        body.box((0,136,14.7),(2.5,3.3,1.3),trim,{'Spine2':1})
    # Tool meshes share the exact skeleton and are rigidly weighted to RightHand.
    # Local +Y points out of the hand, making the grip follow all wrist keys.
    tool_transform=transforms[byname['RightHand']];tools=[]
    for name in ['Axe','Pickaxe','Sword']:
        geo=Geometry(joint_map);w={'RightHand':1}
        geo.box((0,9,0),(1.5,18,1.5),leather,w,tool_transform)
        if name=='Axe':
            vertices=[(-3,20,-2),(-3,28,-2),(12,32,-1),(15,29,-.4),(15,18,-.4),(12,16,-1),(-3,20,2),(-3,28,2),(12,32,1),(15,29,.4),(15,18,.4),(12,16,1)]
            geo.solid([point(tool_transform,p) for p in vertices],[(0,1,2,3,4,5),(11,10,9,8,7,6),(0,6,7,1),(1,7,8,2),(2,8,9,3),(3,9,10,4),(4,10,11,5),(5,11,6,0)],(.54,.59,.59),w)
        elif name=='Pickaxe':
            geo.box((0,24,0),(9,2.5,2),(.47,.53,.55),w,tool_transform)
            for sign in [-1,1]:
                vertices=[(sign*8,21,-2),(sign*8,27,-2),(sign*19,19,0),(sign*8,21,2),(sign*8,27,2)]
                geo.solid([point(tool_transform,p) for p in vertices],[(0,1,2),(4,3,2),(0,3,4,1),(1,4,2),(3,0,2)],(.56,.60,.59),w)
        else:
            vertices=[(-2.6,9,-.5),(2.6,9,-.5),(2.4,37,-.5),(0,46,0),(-2.4,37,-.5),(-2.6,9,.5),(2.6,9,.5),(2.4,37,.5),(-2.4,37,.5)]
            geo.solid([point(tool_transform,p) for p in vertices],[(0,1,2,3,4),(8,3,7,6,5),(0,5,6,1),(1,6,7,2),(2,7,3),(3,8,4),(4,8,5,0)],(.69,.74,.75),w)
            geo.box((0,7,0),(7,1.5,2),trim,w,tool_transform)
        tools.append(geo)
    return [body,*tools]


def animation_clips(d,source,folder,nodes):
    """Preserve source mocap, lock planar hips; actions are original keyframes."""
    clips=[];names={n['name'].removeprefix('mixamorig_'):i for i,n in enumerate(nodes)}
    initial={}
    for source_clip,label in zip(source['animations'],['Idle','Walk']):
        clip={'name':label,'channels':[],'samplers':[],'extras':{'provenance':'Existing HumanDemo Mixamo-compatible motion; planar hips locked'}}
        for ch in source_clip['channels']:
            s=source_clip['samplers'][ch['sampler']];times=read_accessor(source,folder,s['input']);values=read_accessor(source,folder,s['output']);target=ch['target']
            if label=='Idle':initial[(target['node'],target['path'])]=values[0][:]
            if target['node']==names['Hips'] and target['path']=='translation':
                # Keep height/bob from mocap while preventing lateral wander/root motion.
                for v in values:v[0]=nodes[names['Hips']]['translation'][0];v[2]=nodes[names['Hips']]['translation'][2]
            if target['path']=='rotation':values=[unit(v) for v in values]
            sampler={'input':d.accessor(times,'SCALAR',bounds=True),'output':d.accessor(values,source['accessors'][s['output']]['type']),'interpolation':'LINEAR'}
            clip['channels'].append({'sampler':len(clip['samplers']),'target':target.copy()});clip['samplers'].append(sampler)
        clips.append(clip)
    # Angles are local deltas on the source relaxed idle pose. Five authored
    # phases: ready, anticipation, impact/recoil, recovery, ready.
    actions={
        'Chop':(1.,{'RightArm':[(0,0,0),(-15,-12,-80),(35,10,32),(10,5,10),(0,0,0)],'RightForeArm':[(0,0,0),(0,0,-65),(0,0,-15),(0,0,-25),(0,0,0)],'Spine2':[(0,0,0),(-12,-20,0),(22,18,0),(8,6,0),(0,0,0)],'LeftArm':[(0,0,0),(0,0,25),(15,0,-10),(0,0,0),(0,0,0)]}),
        'Mine':(1.1,{'RightArm':[(0,0,0),(-20,0,-105),(45,0,40),(15,0,5),(0,0,0)],'RightForeArm':[(0,0,0),(0,0,-80),(0,0,-20),(0,0,-35),(0,0,0)],'Spine2':[(0,0,0),(-18,0,0),(28,0,0),(9,0,0),(0,0,0)],'LeftArm':[(0,0,0),(0,0,55),(20,0,-15),(0,0,10),(0,0,0)]}),
        'Attack':(.7,{'RightArm':[(0,0,0),(15,-35,-55),(-20,65,35),(5,25,0),(0,0,0)],'RightForeArm':[(0,0,0),(0,0,-60),(0,0,-10),(0,0,-25),(0,0,0)],'Spine2':[(0,0,0),(0,-28,-5),(10,40,5),(0,15,0),(0,0,0)],'LeftArm':[(0,0,0),(0,0,25),(0,0,15),(0,0,5),(0,0,0)]}),
        'Hit':(.5,{'RightArm':[(0,0,0),(0,0,-22),(0,0,-35),(0,0,-12),(0,0,0)],'LeftArm':[(0,0,0),(0,0,22),(0,0,35),(0,0,12),(0,0,0)],'Spine2':[(0,0,0),(-18,0,5),(-24,0,-5),(-8,0,0),(0,0,0)],'Head':[(0,0,0),(-10,0,5),(-16,0,-4),(-5,0,0),(0,0,0)]})}
    # Explicit original hand targets keep swings in front of the actor. The
    # previous Euler-only poses sent chop/mine impacts behind the +Z-facing body.
    contacts={
        'Chop':{'Right':[(-20,172,10),(-17,108,37),(-21,94,10)],'Left':[(-7,150,13),(-1,118,29),(20,94,8)]},
        'Mine':{'Right':[(-18,174,0),(-14,103,39),(-21,94,10)],'Left':[(-5,155,7),(-1,119,31),(20,94,8)]},
        'Attack':{'Right':[(-38,132,12),(-5,118,43),(-15,94,18)],'Left':[(17,119,12),(20,116,17),(20,94,8)]}}
    for name,(duration,channels) in actions.items():
        clip={'name':name,'samplers':[],'channels':[],'extras':{'provenance':'Original Oathmere authored skeletal keyframes; not a Mixamo download'}}
        times=[[duration*f] for f in [0,.28,.46,.72,1]];time=d.accessor(times,'SCALAR',bounds=True)
        poses=[]
        for frame in range(5):
            pose=copy.deepcopy(nodes)
            for (node,path),value in initial.items():
                short=nodes[node]['name'].removeprefix('mixamorig_')
                pose[node][path]=quaternion(value,euler(*channels.get(short,[(0,0,0)]*5)[frame])) if path=='rotation' else value[:]
            if name in contacts and 0<frame<4:
                for side,keys in contacts[name].items():
                    aim_arm(pose,names,side,keys[frame-1],(-40,137,9) if side=='Right' else (40,137,9))
            poses.append(pose)
        # All source tracks are keyed, so blends never leave residual locomotion
        # on legs/fingers. Feet remain in the stable source relaxed idle pose.
        for (node,path),value in initial.items():
            rows=[pose[node][path] for pose in poses]
            short=nodes[node]['name'].removeprefix('mixamorig_')
            if node==names['Hips'] and path=='translation':
                for row in rows:row[0]=nodes[node]['translation'][0];row[2]=nodes[node]['translation'][2]
            sampler={'input':time,'output':d.accessor(rows,{'rotation':'VEC4','translation':'VEC3','scale':'VEC3'}[path]),'interpolation':'LINEAR'}
            clip['channels'].append({'sampler':len(clip['samplers']),'target':{'node':node,'path':path}});clip['samplers'].append(sampler)
        clips.append(clip)
    return clips


def generate(source,output,prefabs=None):
    g=json.loads(source.read_text())
    for name,guide in [('TravellerAnimated',False),('GuideAnimated',True)]:
        d=Document();d.g['nodes']=copy.deepcopy(g['nodes']);skin=copy.deepcopy(g['skins'][0])
        skin['inverseBindMatrices']=d.accessor(read_accessor(g,source.parent,skin['inverseBindMatrices']),'MAT4');d.g['skins']=[skin]
        material={'name':name+'_VertexPalette','pbrMetallicRoughness':{'baseColorFactor':[1,1,1,1],'metallicFactor':0,'roughnessFactor':.88},'doubleSided':False}
        d.g['materials']=[material]
        d.g['meshes']=[{'name':name,'primitives':[geo.emit(d,0) for geo in character_geometry(d.g['nodes'],skin,guide)]}]
        # Source scaffold has no stock meshes. One scene mesh node with four
        # primitives yields Model/ToolAxe/ToolPickaxe/ToolSword mesh indices 0..3.
        root=g['scenes'][0]['nodes'][0];mesh_node=len(d.g['nodes'])
        d.g['nodes'].append({'name':name,'mesh':0,'skin':0});d.g['nodes'][root].setdefault('children',[]).append(mesh_node)
        d.g['scenes']=[{'nodes':[root]}];d.g['scene']=0
        d.g['animations']=animation_clips(d,g,source.parent,d.g['nodes'])
        d.write(output,name)
        if prefabs:
            prefabs.mkdir(parents=True,exist_ok=True)
            text="[scene]\nversion = 16\nkind = '3d'\nfeatures = ['meshes_3d','lighting_3d']\n\n[[entities]]\nname = '"+name+"'\nposition = [0,0,0]\n\n"
            for index,child in enumerate(['Model','ToolAxe','ToolPickaxe','ToolSword']):
                text+="[[entities]]\nname = '"+child+"'\nparent = 0\nposition = [0,0,0]\nscale = [0.01,0.01,0.01]\nmesh_renderer = true\n[entities.mesh]\nkind = 'model'\npath = 'project://assets/models/characters/"+name+".gltf'\nindex = "+str(index)+"\n[entities.material]\nbase_color = [1,1,1,1]\nvertex_color = true\nroughness = 0.88\nmetallic = 0\nreceive_shadows = true\n[entities.skinned]\nclip = 0\nlooping = true\nspeed = 1.0\ntime = 0.0\n\n"
            (prefabs/(name+'.prefab.toml')).write_text(text.rstrip()+'\n',encoding='utf-8')


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--source',type=Path,default=DEFAULT_SOURCE)
    parser.add_argument('--output',type=Path,default=ROOT/'game/assets/models/characters')
    parser.add_argument('--prefabs',type=Path,help='Optional prefab output directory')
    parser.add_argument('--import-source',type=Path,help='Extract minimal rig and original clip samples from a compatible Human.gltf')
    args=parser.parse_args()
    if args.import_source:import_source(args.import_source,args.source.parent)
    generate(args.source,args.output,args.prefabs)


if __name__=='__main__':main()
