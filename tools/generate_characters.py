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
        self.g={'asset':{'version':'2.0','generator':'Oathmere original character generator v1'},'accessors':[],'bufferViews':[]}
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

    def emit(self,d,material):
        return {'attributes':{'POSITION':d.accessor(self.positions,'VEC3',bounds=True),'NORMAL':d.accessor(self.normals,'VEC3'),'COLOR_0':d.accessor(self.colors,'VEC4'),'JOINTS_0':d.accessor(self.joints,'VEC4',5123),'WEIGHTS_0':d.accessor(self.weights,'VEC4')},'indices':d.accessor([[i] for i in range(len(self.positions))],'SCALAR',5125),'material':material,'mode':4}


def character_geometry(nodes,skin,guide):
    transforms=worlds(nodes);byname={n['name'].removeprefix('mixamorig_'):i for i,n in enumerate(nodes)}
    joint_map={nodes[j]['name'].removeprefix('mixamorig_'):i for i,j in enumerate(skin['joints'])}
    def pos(name):return tuple(transforms[byname[name]][12:15])
    body=Geometry(joint_map)
    skin_color=(.64,.43,.29) if not guide else (.78,.59,.41)
    cloth=(.17,.30,.39) if not guide else (.32,.40,.25)
    trim=(.74,.57,.27);leather=(.24,.15,.09);pants=(.21,.23,.22);hair=(.14,.09,.06) if not guide else (.59,.57,.50)
    def torso_ring(y,r,d,w,z=0):return ((0,y,z),(1,0,0),(0,0,-1),r,d,w)
    # The tunic overlaps trousers, with a raised collar and separate leather belt.
    body.tube([torso_ring(91,18,11,{'Hips':1}),torso_ring(108,16,10,{'Hips':.5,'Spine':.5}),torso_ring(127,22,12,{'Spine1':.5,'Spine2':.5}),torso_ring(142,19,10,{'Spine2':1})],cloth)
    body.tube([torso_ring(103,17,11,{'Hips':.7,'Spine':.3}),torso_ring(108,17,11,{'Hips':.5,'Spine':.5})],leather)
    body.box((0,105,11.7),(3,2.4,1),trim,{'Hips':.6,'Spine':.4})
    body.tube([torso_ring(142,9,7,{'Spine2':1}),torso_ring(150,7,6,{'Neck':1})],trim)
    for side in ['Left','Right']:
        upper,fore,hand=[side+x for x in ['Arm','ForeArm','Hand']]
        a,b,c=pos(upper),pos(fore),pos(hand)
        direction=unit(sub(c,a));u=(0,0,1);v=unit(cross(direction,u))
        body.tube([(a,u,v,9,9,{upper:1}),(add(scale(a,.15),scale(b,.85)),u,v,7,7,{upper:.3,fore:.7}),(add(scale(b,.2),scale(c,.8)),u,v,5.5,5.5,{fore:1})],cloth)
        body.tube([(b,u,v,6,6,{fore:1}),(c,u,v,4.8,4.8,{hand:1}),(add(c,scale(direction,10)),u,v,5,4,{hand:1})],skin_color)
        hip,knee,ankle=[side+x for x in ['UpLeg','Leg','Foot']]
        a,b,c=pos(hip),pos(knee),pos(ankle)
        body.tube([(a,(1,0,0),(0,0,1),9,10,{hip:1}),(b,(1,0,0),(0,0,1),7,7,{hip:.3,knee:.7}),(add(c,(0,12,0)),(1,0,0),(0,0,1),6,6,{knee:1})],pants)
        body.tube([(add(c,(0,18,0)),(1,0,0),(0,0,1),6.6,6.6,{knee:1}),(add(c,(0,0,1)),(1,0,0),(0,0,1),7,8,{ankle:1})],leather)
        # Grounded soles and forward (+Z) toes, bound to foot joint.
        body.box((c[0],4,5),(7,4,12),leather,{ankle:1})
        body.box((c[0],1.2,5),(7.3,1.2,12.3),(.12,.10,.08),{ankle:1})
    head=pos('Head');center=(head[0],165,head[2])
    body.tube([torso_ring(151,7,7,{'Head':1},center[2]),torso_ring(158,10,9,{'Head':1},center[2]),torso_ring(172,10,9,{'Head':1},center[2]),torso_ring(179,6,6,{'Head':1},center[2])],skin_color)
    body.tube([torso_ring(172,10.6,9.6,{'Head':1},center[2]),torso_ring(179,8,8,{'Head':1},center[2]),torso_ring(183,1,1,{'Head':1},center[2])],hair)
    for x in [-3.7,3.7]:
        body.box((x,166,center[2]+8.6),(1,1.2,.7),(.07,.09,.08),{'Head':1})
    body.box((0,162,center[2]+9.3),(1.8,2,2),skin_color,{'Head':1})
    # Shoulder cape/backpack and belt pouch distinguish a clothed traveller.
    body.box((0,128,-13),(12,13,4),leather if not guide else (.24,.30,.17),{'Spine1':.4,'Spine2':.6})
    body.box((13,99,10),(5,7,3),leather,{'Hips':1})
    if guide:
        body.box((0,154,center[2]+6),(7,5,3),hair,{'Head':1})
        body.box((0,136,12.5),(2.1,3,1.5),trim,{'Spine2':1})
    # Tool meshes share the exact skeleton and are rigidly weighted to RightHand.
    # Local +Y points out of the hand, making the grip follow all wrist keys.
    tool_transform=transforms[byname['RightHand']];tools=[]
    for name in ['Axe','Pickaxe','Sword']:
        geo=Geometry(joint_map);w={'RightHand':1}
        geo.box((0,9,0),(1.5,18,1.5),leather,w,tool_transform)
        if name=='Axe':
            geo.box((5,24,0),(8,5,2),(.52,.58,.59),w,tool_transform)
            geo.box((12,24,0),(1.5,6,2.3),(.76,.79,.77),w,tool_transform)
        elif name=='Pickaxe':
            geo.box((0,24,0),(16,2,2),(.47,.53,.55),w,tool_transform)
        else:
            geo.box((0,26,0),(2.5,17,1),(.69,.74,.75),w,tool_transform)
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
    for name,(duration,channels) in actions.items():
        clip={'name':name,'samplers':[],'channels':[],'extras':{'provenance':'Original Oathmere authored skeletal keyframes; not a Mixamo download'}}
        times=[[duration*f] for f in [0,.28,.46,.72,1]];time=d.accessor(times,'SCALAR',bounds=True)
        # All source tracks are keyed, so blends never leave residual locomotion
        # on legs/fingers. Feet remain in the stable source relaxed idle pose.
        for (node,path),value in initial.items():
            rows=[value[: ] for _ in times]
            short=nodes[node]['name'].removeprefix('mixamorig_')
            if path=='rotation':rows=[quaternion(value,euler(*angles)) for angles in channels.get(short,[(0,0,0)]*5)]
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
