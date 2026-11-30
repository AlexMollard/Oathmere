"""Metric articulated stone-and-timber Warden, exported through ordinary glTF skinning."""
import json
import math
import struct

if __package__:
 from . import generate_art as base
else:
 import generate_art as base


class WardenMesh(base.Mesh):
 def __init__(self):
  super().__init__()
  self.bones=[('root',None,(0,0,0)),('pelvis','root',(0,.78,0)),('spine','pelvis',(0,.95,0)),('Head','spine',(0,1.30,0))]
  for side,sign in (('l',1),('r',-1)):
   self.bones.extend([(f'thigh_{side}','pelvis',(sign*.17,.63,0)),(f'calf_{side}',f'thigh_{side}',(sign*.21,.40,.04)),(f'foot_{side}',f'calf_{side}',(sign*.22,.15,.06)),(f'ball_{side}',f'foot_{side}',(sign*.22,.08,.27)),(f'upperarm_{side}','spine',(sign*.34,1.13,0)),(f'lowerarm_{side}',f'upperarm_{side}',(sign*.57,.79,.015)),(f'hand_{side}',f'lowerarm_{side}',(sign*.55,.53,.08))])
  self.joint='pelvis'
  self.vertex_joints={}

 def triangle(self,a,b,c,color,vertex_colors=None):
  before=len(self.parts.get(color,()))
  super().triangle(a,b,c,color,vertex_colors)
  self.vertex_joints.setdefault(color,[]).extend([self.joint]*(len(self.parts.get(color,()))-before))

 def save(self,name):
  colors=super().save(name)
  folder=base.ASSETS/'models'
  document=json.loads((folder/f'{name}.gltf').read_text())
  data=bytearray((folder/f'{name}.bin').read_bytes())
  names={bone[0]:i for i,bone in enumerate(self.bones)}
  offset=len(document['nodes'])

  def accessor(values,kind,component=5126):
   while len(data)%4:data.append(0)
   start=len(data)
   for value in values:data.extend(struct.pack('<'+('f' if component==5126 else 'H')*len(value),*value))
   view=len(document['bufferViews'])
   document['bufferViews'].append({'buffer':0,'byteOffset':start,'byteLength':len(data)-start})
   index=len(document['accessors'])
   document['accessors'].append({'bufferView':view,'componentType':component,'count':len(values),'type':kind})
   return index

  inverse=[]
  for bone,parent,position in self.bones:
   origin=(0,0,0) if parent is None else self.bones[names[parent]][2]
   node={'name':bone,'translation':[position[i]-origin[i] for i in range(3)]}
   children=[offset+i for i,item in enumerate(self.bones) if item[1]==bone]
   if children:node['children']=children
   document['nodes'].append(node)
   x,y,z=position
   inverse.append((1,0,0,0,0,1,0,0,0,0,1,0,-x,-y,-z,1))
  document['skins']=[{'name':'Warden articulated timber frame','skeleton':offset,'joints':list(range(offset,offset+len(self.bones))),'inverseBindMatrices':accessor(inverse,'MAT4')}]
  document['scenes'][0]['nodes'].append(offset)
  for i,color in enumerate(colors):
   document['nodes'][i]['name']='MireWarden '+color
   attributes=document['meshes'][i]['primitives'][0]['attributes']
   attributes['JOINTS_0']=accessor([(names[joint],0,0,0) for joint in self.vertex_joints[color]],'VEC4',5123)
   attributes['WEIGHTS_0']=accessor([(1,0,0,0)]*len(self.parts[color]),'VEC4')
   document['nodes'][i]['skin']=0

  def rotation(x=0,y=0,z=0):
   # Hamilton product, XYZ local Euler angles in radians.
   sx,cx=math.sin(x/2),math.cos(x/2);sy,cy=math.sin(y/2),math.cos(y/2);sz,cz=math.sin(z/2),math.cos(z/2)
   return (sx*cy*cz+cx*sy*sz,cx*sy*cz-sx*cy*sz,cx*cy*sz+sx*sy*cz,cx*cy*cz-sx*sy*sz)

  document['animations']=[]
  for clip,duration in [('Idle',3.2),('Walk',1.12),('Run',.76),('Attack',1.25),('Hit',.45),('Death',1.5)]:
   times=[duration*i/48 for i in range(49)]
   animation={'name':clip,'channels':[],'samplers':[]}
   time_accessor=accessor([(t,) for t in times],'SCALAR')
   document['accessors'][time_accessor].update(min=[0],max=[duration])
   for bone in names:
    rotations=[]
    for t in times:
     phase=t/duration;wave=math.sin(phase*math.tau);x=y=z=0
     if clip=='Idle':
      if bone=='spine':x=.018*wave
      elif bone=='Head':y=.025*wave
      elif bone.startswith('upperarm_'):z=(1 if bone.endswith('_l') else -1)*.015*wave
     elif clip in ('Walk','Run'):
      sign=1 if bone.endswith('_l') else -1
      leg=wave*sign;amplitude=.32 if clip=='Walk' else .5
      if bone.startswith('thigh_'):x=amplitude*leg
      elif bone.startswith('calf_'):x=-.62*max(0,-leg)
      elif bone.startswith('foot_'):x=-amplitude*leg+.31*max(0,-leg)
      elif bone.startswith('upperarm_'):x=-amplitude*.65*leg
      elif bone=='spine':z=.025*wave
     elif clip=='Attack':
      strike=math.sin(math.pi*phase)**2
      if bone=='upperarm_r':x=-1.35*strike;z=-.18*strike
      elif bone=='lowerarm_r':x=-.7*strike
      elif bone=='spine':y=-.18*strike
     elif clip=='Hit':
      if bone=='spine':x=-.16*math.sin(math.pi*phase)
      elif bone=='Head':x=-.12*math.sin(math.pi*phase)
     elif clip=='Death':
      if bone=='pelvis':x=-1.3*(phase*phase*(3-2*phase))
      elif bone=='calf_l' or bone=='calf_r':x=-.5*phase
     rotations.append(rotation(x,y,z))
    animation['samplers'].append({'input':time_accessor,'output':accessor(rotations,'VEC4'),'interpolation':'LINEAR'})
    animation['channels'].append({'sampler':len(animation['samplers'])-1,'target':{'node':offset+names[bone],'path':'rotation'}})
   document['animations'].append(animation)
  document['buffers'][0]['byteLength']=len(data)
  document['asset']['generator']='Oathmere original Warden with articulated timber frame'
  (folder/f'{name}.bin').write_bytes(data)
  (folder/f'{name}.gltf').write_text(json.dumps(document,separators=(',',':'))+'\n',encoding='utf-8')
  contacts={}
  for side in ('l','r'):
   joint='foot_'+side;origin=self.bones[names[joint]][2]
   points=[vertex[:3] for color,vertices in self.parts.items() for vertex,bone in zip(vertices,self.vertex_joints[color]) if bone==joint]
   minimum=min(p[1] for p in points)
   bottom=sorted({tuple(round(p[i]-origin[i],8) for i in range(3)) for p in points if p[1]<=minimum+.025})
   contacts['left' if side=='l' else 'right']=bottom
   contacts[('left' if side=='l' else 'right')+'SoleHeight']=round(origin[1]-minimum,8)
   contacts[('left' if side=='l' else 'right')+'Vertices']=[{'influences':[{'joint':joint,'anchor':joint,'position':point,'weight':1}]} for point in bottom]
  (folder/f'{name}.contacts.json').write_text(json.dumps(contacts,separators=(',',':'))+'\n',encoding='utf-8')
  return colors


def prefab(mesh):
 colors=mesh.save('MireWarden')
 # Every material primitive samples the same rig and animation clock.
 records=base.mesh_entities('MireWarden',colors,0).split('\n[[entities]]')[1:]
 text=''.join('\n[[entities]]'+record+'[entities.skinned]\nclip = 0\nlooping = true\nspeed = 1.0\ntime = 0.0\n' for record in records)
 path=base.ASSETS/'prefabs/MireWarden.prefab.toml'
 path.parent.mkdir(parents=True,exist_ok=True)
 path.write_text("[scene]\nversion = 16\nkind = '3d'\nfeatures = ['meshes_3d','lighting_3d']\n[[entities]]\nname = 'MireWarden'\nposition = [0,0,0]\n"+text,encoding='utf-8')
