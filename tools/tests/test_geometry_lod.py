import collections
import copy
import hashlib
import json
import math
from pathlib import Path
import tempfile
import tomllib
import unittest

from tools import geometry_lod as lod,presentation_scene
from tools.import_kaykit import Asset

ROOT=Path(__file__).resolve().parents[2]


class GeometryLodChecks(unittest.TestCase):
 def test_reviewed_far_tree_reduces_triangles_and_retains_material_seams(self):
  source=ROOT/'game/assets'/lod.TREE_SOURCE;before=(source.read_bytes(),source.with_suffix('.bin').read_bytes())
  original=Asset.load(source)
  with tempfile.TemporaryDirectory() as folder:
   target=Path(folder)/'WoodlandTreeB_Lod1.gltf';report=lod.build_tree_lod(source,target);far=Asset.load(target)
   self.assertEqual(sum(s['sourceTriangles'] for s in report['parts']),220)
   self.assertEqual(sum(s['triangles'] for s in report['parts']),114)
   self.assertEqual(far.doc['materials'],original.doc['materials'])
   self.assertEqual(far.doc['extras']['oathmereTreeParts'],{'Trunk':0,'Canopy':1})
   for near_mesh,far_mesh in zip(original.doc['meshes'],far.doc['meshes']):
    a=near_mesh['primitives'][0];b=far_mesh['primitives'][0]
    indices=[int(row[0]) for row in original.read(a['indices'])];positions=original.read(a['attributes']['POSITION'])
    near_bounds=lod._bounds([positions[i] for i in indices]);far_positions=far.read(b['attributes']['POSITION']);far_indices=[int(row[0]) for row in far.read(b['indices'])]
    self.assertEqual(near_bounds,lod._bounds([far_positions[i] for i in far_indices]))
    self.assertTrue(all(math.isfinite(n) for p in far_positions for n in p))
    edges=lod._edges(lod._faces(far_indices,far_positions),far_positions)
    self.assertTrue(all(count<=2 for count in edges.values()),'No non-manifold clustering seams')
    source_boundary=sum(count==1 for count in lod._edges(lod._faces(indices,positions),positions).values())
    self.assertLessEqual(sum(count==1 for count in edges.values()),source_boundary,'Do not open holes')
    for attribute in ('NORMAL','TEXCOORD_0'):
     self.assertLessEqual(set(far.read(b['attributes'][attribute])),set(original.read(a['attributes'][attribute])),'Retain authored attribute values rather than blending palette regions')
   canopy=report['parts'][1];self.assertLessEqual(canopy['maxDisplacement'],canopy['diagonal']*.085)
   first=(target.read_bytes(),target.with_suffix('.bin').read_bytes());lod.build_tree_lod(source,target)
   self.assertEqual(first,(target.read_bytes(),target.with_suffix('.bin').read_bytes()))
  self.assertEqual(before,(source.read_bytes(),source.with_suffix('.bin').read_bytes()))

 def test_bands_cover_every_distance_exactly_once_and_tiny_assets_stay_original(self):
  levels=lod.levels(lod.TREE_SOURCE)
  for distance in (0,47.999,48,48.001,1000):
   active=[r for r in levels if distance>=r[2] and (r[3]==0 or distance<r[3])]
   self.assertEqual(len(active),1)
   self.assertEqual(active[0][0],'' if distance<48 else '_LOD1')
  for source in ('vendor/kaykit/environment/tree_single_A.gltf','vendor/kaykit/environment/rock_single_A.gltf'):
   self.assertEqual(lod.levels(Path(source)),(('',Path(source),0,0),))

 def test_scene_keeps_owner_transform_and_material_consistent_between_levels(self):
  assets=ROOT/'game/assets';world_path=assets/'world/world.json';before=hashlib.sha256(world_path.read_bytes()).digest();world=json.loads(world_path.read_text())
  source=[p for p in presentation_scene.placements(assets,world) if p['model']=='tree_single_B.gltf']
  scene=tomllib.loads(presentation_scene.scene_preamble()+presentation_scene.scene_additions(assets,world));entities={e['name']:e for e in scene['entities']}
  self.assertEqual(len(source),235)
  for p in source:
   for role in ('Trunk','Canopy'):
    near=entities[role+'_'+str(p['instanceKey'])];far=entities[role+'_'+str(p['instanceKey'])+'_LOD1']
    self.assertEqual(near['lod_level'],{'min_distance':0,'max_distance':48.0})
    self.assertEqual(far['lod_level'],{'min_distance':48.0,'max_distance':0})
    for key in ('position','euler','scale','material'):self.assertEqual(near[key],far[key])
    self.assertEqual(near['mesh']['index'],far['mesh']['index'])
    self.assertEqual(far['mesh']['path'],'project://assets/'+lod.TREE_TARGET.as_posix())
  self.assertEqual(before,hashlib.sha256(world_path.read_bytes()).digest(),'Rendering LOD never changes resource or scenery identities')


if __name__=='__main__':unittest.main()
