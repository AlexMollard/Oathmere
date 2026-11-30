"""Exercise actual generated skin matrices and articulated creature motion."""
import json
from pathlib import Path
import sys
import tempfile
import unittest

import numpy as np

sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
import creature_rig
import generate_adventure_art as adventure
import generate_art as base
import import_modular_characters as model


class WardenRigTests(unittest.TestCase):
 def setUp(self):
  self.temp=tempfile.TemporaryDirectory()
  self.addCleanup(self.temp.cleanup)
  original=base.ASSETS
  self.addCleanup(setattr,base,'ASSETS',original)
  base.ASSETS=Path(self.temp.name)
  self.mesh=adventure.warden()
  creature_rig.prefab(self.mesh)
  self.asset=model.Asset.load(base.ASSETS/'models/MireWarden.gltf')
  self.doc=self.asset.doc
  self.world,_=model.worlds(self.doc)
  self.skin=self.doc['skins'][0]
  self.inverse=[np.array(value).reshape(4,4,order='F') for value in self.asset.read(self.skin['inverseBindMatrices'])]
  self.by_name={self.doc['nodes'][node]['name']:index for index,node in enumerate(self.skin['joints'])}

 def test_bind_skin_preserves_every_authored_vertex_and_material(self):
  self.assertEqual(len(self.doc['meshes']),7)
  for index,mesh in enumerate(self.doc['meshes']):
   attributes=mesh['primitives'][0]['attributes']
   positions=np.array(self.asset.read(attributes['POSITION']))
   joints=np.array(self.asset.read(attributes['JOINTS_0']),int)
   weights=np.array(self.asset.read(attributes['WEIGHTS_0']))
   self.assertEqual(positions.shape[0],joints.shape[0])
   np.testing.assert_allclose(weights.sum(axis=1),1)
   self.assertGreaterEqual(joints.min(),0)
   self.assertLess(joints.max(),len(self.skin['joints']))
   for joint in np.unique(joints[:,0]):
    matrix=np.array(self.world[self.skin['joints'][joint]]).reshape(4,4,order='F')@self.inverse[joint]
    selected=positions[joints[:,0]==joint]
    transformed=(matrix@np.c_[selected,np.ones(len(selected))].T).T[:,:3]
    np.testing.assert_allclose(transformed,selected,atol=2e-7)
   self.assertEqual(self.doc['nodes'][index]['skin'],0)
  prefab=(base.ASSETS/'prefabs/MireWarden.prefab.toml').read_text()
  self.assertEqual(prefab.count('[entities.skinned]'),7)
  self.assertEqual(prefab.count('parent = 0'),7)

 def test_two_bone_leg_contacts_have_anatomical_metric_lengths(self):
  for side in ('l','r'):
   chain=['pelvis','thigh_'+side,'calf_'+side,'foot_'+side,'ball_'+side]
   for parent,child in zip(chain,chain[1:]):
    parent_node=self.skin['joints'][self.by_name[parent]]
    child_node=self.skin['joints'][self.by_name[child]]
    self.assertIn(child_node,self.doc['nodes'][parent_node]['children'])
   hip,knee,ankle=[np.array(self.world[self.skin['joints'][self.by_name[name]]]).reshape(4,4,order='F')[:3,3] for name in chain[1:4]]
   self.assertGreater(np.linalg.norm(hip-knee),.23)
   self.assertGreater(np.linalg.norm(knee-ankle),.23)
   self.assertLess(np.linalg.norm(hip-knee),.30)
   self.assertLess(np.linalg.norm(knee-ankle),.30)
   self.assertGreater(knee[2],hip[2])
  weighted={name:0 for name in self.by_name}
  for mesh in self.doc['meshes']:
   for joint in self.asset.read(mesh['primitives'][0]['attributes']['JOINTS_0']):
    weighted[self.doc['nodes'][self.skin['joints'][joint[0]]]['name']]+=1
  for side in ('l','r'):
   for part in ('thigh_','calf_','foot_'):self.assertGreater(weighted[part+side],0)
  contacts=json.loads((base.ASSETS/'models/MireWarden.contacts.json').read_text())
  for side,suffix in [('left','l'),('right','r')]:
   self.assertGreaterEqual(len(contacts[side]),3)
   self.assertLessEqual(len(contacts[side]),32)
   ankle=self.mesh.bones[self.by_name['foot_'+suffix]][2]
   for point,vertex in zip(contacts[side],contacts[side+'Vertices']):
    influence=vertex['influences'][0]
    self.assertEqual(influence['joint'],'foot_'+suffix)
    self.assertEqual(influence['anchor'],influence['joint'])
    self.assertEqual(influence['weight'],1)
    np.testing.assert_allclose(point,influence['position'])
    self.assertGreaterEqual(point[1]+ankle[1],.006-1e-7)

 def test_actual_fk_idle_plants_feet_walk_articulates_and_attack_moves_hand(self):
  clips={clip['name']:clip for clip in self.doc['animations']}
  self.assertEqual(set(clips),{'Idle','Walk','Run','Attack','Hit','Death'})
  for name,clip in clips.items():
   duration=max(self.asset.read(sampler['input'])[-1][0] for sampler in clip['samplers'])
   poses=[model.sample(self.asset,clip,duration*t) for t in (0,.125,.25,.375,.5,.625,.75,.875,1)]
   for pose in poses:
    for matrix in pose.values():self.assertTrue(np.isfinite(matrix).all())
    np.testing.assert_allclose(pose['root'],np.eye(4),atol=1e-7)
    for side in ('l','r'):
     for parent,child in [('thigh_','calf_'),('calf_','foot_')]:
      length=np.linalg.norm(pose[parent+side][:3,3]-pose[child+side][:3,3])
      rest=np.linalg.norm(self.mesh.bones[self.by_name[parent+side]][2]-np.array(self.mesh.bones[self.by_name[child+side]][2]))
      self.assertAlmostEqual(length,rest,places=6)
   if name=='Idle':
    for side in ('l','r'):
     feet=np.array([pose['foot_'+side][:3,3] for pose in poses])
     np.testing.assert_allclose(feet,np.tile(feet[0],(len(feet),1)),atol=1e-7)
   if name in ('Walk','Run'):
    foot=np.array([pose['foot_l'][:3,3] for pose in poses])
    self.assertGreater(np.ptp(foot[:,2]),.08)
    self.assertGreater(np.ptp(foot[:,1]),.025)
   if name=='Attack':
    hand=np.array([pose['hand_r'][:3,3] for pose in poses])
    self.assertGreater(np.ptp(hand,axis=0).max(),.3)

 def test_export_is_deterministic(self):
  before={path.name:path.read_bytes() for path in Path(self.temp.name).rglob('*') if path.is_file()}
  creature_rig.prefab(adventure.warden())
  after={path.name:path.read_bytes() for path in Path(self.temp.name).rglob('*') if path.is_file()}
  self.assertEqual(before,after)


if __name__=='__main__':unittest.main()
