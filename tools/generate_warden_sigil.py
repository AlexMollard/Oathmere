"""Portable skinned warning annulus with surface-following control points."""
import json
import math
import struct
from pathlib import Path


def generate(root):
    points=[];indices=[]
    def point(angle,radius):return [math.sin(angle)*radius,0,math.cos(angle)*radius]
    for i in range(32):points.extend([point(i*math.tau/32,1),point(i*math.tau/32,.967)])
    for i in range(32):
        a=2*i;b=2*((i+1)%32);indices.extend([a,b,a+1,b,b+1,a+1])
    for i in range(8):
        angle=i*math.tau/8;start=len(points)
        points.extend([point(angle-.028,.95),point(angle+.028,.95),point(angle,.85)])
        indices.extend([start,start+1,start+2])
    data=bytearray();views=[];accessors=[]
    def accessor(values,kind,component=5126):
        while len(data)%4:data.append(0)
        offset=len(data)
        for value in values:data.extend(struct.pack('<'+('H' if component==5123 else 'f')*len(value),*value))
        view=len(views);views.append(dict(buffer=0,byteOffset=offset,byteLength=len(data)-offset))
        index=len(accessors);accessors.append(dict(bufferView=view,componentType=component,count=len(values),type=kind));return index
    position=accessor(points,'VEC3');accessors[position].update(min=[min(p[i] for p in points) for i in range(3)],max=[max(p[i] for p in points) for i in range(3)])
    normals=accessor([(0,1,0)]*len(points),'VEC3')
    joints=accessor([(i,0,0,0) for i in range(len(points))],'VEC4',5123)
    weights=accessor([(1,0,0,0)]*len(points),'VEC4');triangles=accessor([(i,) for i in indices],'SCALAR',5123)
    identity=(1,0,0,0,0,1,0,0,0,0,1,0,0,0,0,1);inverse=accessor([identity]*len(points),'MAT4')
    times=accessor([(0,),(1,)],'SCALAR');accessors[times].update(min=[0],max=[1]);values=accessor([(0,0,0),(0,0,0)],'VEC3')
    root_node=len(points);mesh_node=root_node+1
    document=dict(asset=dict(version='2.0',generator='Oathmere surface-following Warden sigil'),buffers=[dict(uri='WardenSigil.bin',byteLength=len(data))],bufferViews=views,accessors=accessors,
        materials=[dict(name='Warden amber omen',doubleSided=True,pbrMetallicRoughness=dict(baseColorFactor=[.95,.42,.055,1],metallicFactor=0,roughnessFactor=.9),emissiveFactor=[1,.35,.04])],
        meshes=[dict(primitives=[dict(attributes=dict(POSITION=position,NORMAL=normals,JOINTS_0=joints,WEIGHTS_0=weights),indices=triangles,material=0)])],
        nodes=[dict(name='Sigil'+str(i)) for i in range(len(points))]+[dict(name='SigilRoot',children=list(range(len(points)))),dict(name='WardenSigil',mesh=0,skin=0)],
        skins=[dict(skeleton=root_node,joints=list(range(len(points))),inverseBindMatrices=inverse)],animations=[dict(name='Idle',samplers=[dict(input=times,output=values,interpolation='LINEAR')],channels=[dict(sampler=0,target=dict(node=0,path='translation'))])],scenes=[dict(nodes=[root_node,mesh_node])],scene=0)
    (root/'models/WardenSigil.gltf').write_text(json.dumps(document,separators=(',',':'))+'\n')
    (root/'models/WardenSigil.bin').write_bytes(data)
    (root/'prefabs/WardenSigil.prefab.toml').write_text("""[scene]
version = 16
kind = '3d'
features = ['meshes_3d','lighting_3d']
[[entities]]
name = 'WardenSigil'
position = [0,0,0]
[[entities]]
name = 'Model'
parent = 0
position = [0,0,0]
[entities.mesh]
kind = 'model'
path = 'project://assets/models/WardenSigil.gltf'
index = 0
[entities.material]
base_color = [0.95,0.42,0.055,1]
emissive = [1,0.35,0.04]
roughness = 0.9
[entities.skinned]
clip = 0
looping = true
speed = 0
time = 0
""")


if __name__=='__main__':generate(Path(__file__).resolve().parents[1]/'game/assets')
