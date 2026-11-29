"""Actual authored geometry: disjoint wall skins and anatomical clothing coverage."""
from pathlib import Path
import collections
import json
import sys
import unittest
import numpy as np
ROOT=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(ROOT/'tools'))
import house_interiors as houses
import import_modular_characters as avatar

def cross(a,b,c):return (b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
def overlap(subject,clip):
 if cross(*clip)<0:clip=list(reversed(clip))
 for a,b in zip(clip,clip[1:]+clip[:1]):
  result=[]
  for p,q in zip(subject,subject[1:]+subject[:1]):
   cp,cq=cross(a,b,p),cross(a,b,q)
   if cp>=-1e-9:result.append(p)
   if (cp>0 and cq<0)or(cp<0 and cq>0):
    t=cp/(cp-cq);result.append(tuple(p[i]+(q[i]-p[i])*t for i in range(2)))
  subject=result
  if not subject:return 0
 return abs(sum(a[0]*b[1]-b[0]*a[1]for a,b in zip(subject,subject[1:]+subject[:1])))/2

def seams(mesh,accept):
 planes=collections.defaultdict(list);result=[]
 for color,vertices in mesh.parts.items():
  for i in range(0,len(vertices),3):
   face=vertices[i:i+3];normal=face[0][3:6];axis=max(range(3),key=lambda a:abs(normal[a]))
   if abs(normal[axis])<.999999:continue
   key=(axis,round(face[0][axis],7),round(normal[axis]));axes=[a for a in range(3)if a!=axis]
   triangle=[(v[axes[0]],v[axes[1]])for v in face]
   for other,prior in planes[key]:
    if accept(key,color,other)and overlap(triangle,prior)>1e-7:result.append((key,color,other))
   planes[key].append((color,triangle))
 return result

class SurfaceSeamTests(unittest.TestCase):
 def test_house_foundation_and_plaster_have_no_coplanar_area(self):
  world=json.loads((ROOT/'game/assets/world/world.json').read_text())
  for building in world['buildings']:
   structure,_=houses.meshes(building)
   self.assertFalse(seams(structure,lambda key,a,b:{a,b}=={'plaster','stonedark'}),building['id'])

 def test_windows_have_no_coplanar_crossbars_or_glass_edges(self):
  world=json.loads((ROOT/'game/assets/world/world.json').read_text())
  for facing in ('north','south','east','west'):
   structure,_=houses.meshes({**world['buildings'][0],'facing':facing})
   self.assertFalse(seams(structure,lambda key,a,b:key[0]!=1 and abs(key[1])>3 and a in ('woodlight','eye')and b in ('woodlight','eye')),facing)

 def test_head_extraction_rejects_torso_and_shoulders(self):
  g={'POSITION':[[0,0,0]]*6,'JOINTS_0':[[i,0,0,0]for i in (0,0,1,2,2,2)],'WEIGHTS_0':[[1,0,0,0]]*6,'indices':[0,1,2,3,4,5]}
  result=avatar.head_geometry(g,['neck_01','Head','clavicle_l'])
  self.assertEqual(result['indices'],[0,1,2])
  self.assertEqual(len(result['POSITION']),3)

 def test_actual_heads_do_not_keep_shoulder_skin_beneath_clothes(self):
  folder=ROOT/'game/assets/vendor/quaternius';model=avatar.Asset.load(folder/'OathmereAdultModular.gltf')
  report=json.loads((folder/'import-manifest.json').read_text());parts={p['name']:p for p in report['parts']}
  names=[model.doc['nodes'][j]['name']for j in model.doc['skins'][0]['joints']]
  for head in ('Model','FemaleHead'):
   primitive=model.doc['meshes'][0]['primitives'][parts[head]['index']]
   joints=np.asarray(model.read(primitive['attributes']['JOINTS_0']));weights=np.asarray(model.read(primitive['attributes']['WEIGHTS_0']))
   dominant=joints[np.arange(len(joints)),np.argmax(weights,axis=1)]
   self.assertTrue(all(names[i]in ('neck_01','Head')for i in dominant),head)
   positions=np.asarray(model.read(primitive['attributes']['POSITION']))
   self.assertGreater(len(positions),1000)
   self.assertLess(np.abs(positions[positions[:,1]<1.56,0]).max(),.10)
  self.assertGreater(report['headCollarOverlapMetres'],.02)

if __name__=='__main__':unittest.main()
