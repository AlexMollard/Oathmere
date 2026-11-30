import copy,json,math,tempfile,tomllib,unittest
from pathlib import Path
from tools import generate_art as art,lived_world,world_landmarks as landmarks
from tools.import_kaykit import Asset

ROOT=Path(__file__).resolve().parents[2]

def solid_at(points,y,z):
 crossings=[]
 for i in range(0,len(points),3):
  a,b,c=points[i:i+3];d=(b[2]-c[2])*(a[1]-c[1])+(c[1]-b[1])*(a[2]-c[2])
  if abs(d)<1e-10:continue
  u=((b[2]-c[2])*(y-c[1])+(c[1]-b[1])*(z-c[2]))/d;v=((c[2]-a[2])*(y-c[1])+(a[1]-c[1])*(z-c[2]))/d
  if min(u,v,1-u-v)>1e-7:crossings.append(a[0]*u+b[0]*v+c[0]*(1-u-v))
 return len(crossings)>=2

class WorldLandmarkTests(unittest.TestCase):
 @classmethod
 def setUpClass(cls):
  cls.original=json.loads((ROOT/'game/assets/world/world.json').read_text())
  cls.world=landmarks.compose(copy.deepcopy(cls.original))
  cls.world['scenery']=art.village(cls.world,scenery_only=True).scenery
  cls.directory=tempfile.TemporaryDirectory();cls.assets=Path(cls.directory.name)/'assets'
  landmarks.generate(cls.assets,cls.world)
 @classmethod
 def tearDownClass(cls):cls.directory.cleanup()

 def test_preserves_every_existing_identity_and_terrain_sample(self):
  for key in self.original:
   if key not in ('scenery','landmarks','worldLandmarks'):self.assertEqual(self.original[key],self.world[key],key)
  old={p['id']:p for p in self.original['scenery']};new={p['id']:p for p in self.world['scenery']}
  self.assertEqual(len(new),len(self.world['scenery']))
  self.assertEqual(old,{i:new[i] for i in old})
  self.assertEqual(self.world,landmarks.compose(copy.deepcopy(self.world)))

 def test_real_bounds_examines_and_clearance_match_all_three_instances(self):
  before={**self.original,'scenery':[p for p in self.original['scenery'] if not p.get('worldLandmark')]}
  clear=lived_world._blocks(before);scene=tomllib.loads(landmarks.scene_additions(self.world))
  self.assertEqual(len(self.world['worldLandmarks']),3)
  for record in self.world['worldLandmarks']:
   self.assertTrue(record['examine'])
   entities=[e for e in scene['entities'] if e['name'].startswith(record['name']+' /')]
   self.assertEqual(len(entities),len(landmarks.meshes_for(record['model'])))
   self.assertTrue(all(e['position']==[record['x'],record['pickBaseY'],record['z']] for e in entities))
   self.assertEqual(sum(p['target']==record['id'] for p in self.world['landmarks'] if 'target' in p),1)
   for i in range(32):
    t=i*math.tau/32
    self.assertTrue(clear(record['x']+record['radius']*math.cos(t),record['z']+record['radius']*math.sin(t)),record['name'])
   for path in self.original['paths']:self.assertGreater(art.path_distance(record['x'],record['z'],path),record['radius']+.4)
   for resident in self.original['residents']:
    stops=resident.get('routine',[resident])
    for a,b in zip(stops,stops[1:]+stops[:1]):self.assertGreater(lived_world._segment_clearance(record['x'],record['z'],a,b),record['radius']+.9)
   if record['model']!='GreywatchBeacon':self.assertGreater(math.hypot(record['x']-29,record['z']+29),record['radius']+9.5)

 def test_metric_silhouette_and_buried_solid_foundation(self):
  watch=self.world['worldLandmarks'][0];mesh=Asset.load(self.assets/'models/GreywatchBeacon.gltf');points=[]
  for m in mesh.doc['meshes']:
   for p in m['primitives']:points.extend(mesh.read(p['attributes']['POSITION']))
  self.assertAlmostEqual(max(v[0] for v in points)-min(v[0] for v in points),2.4,places=5)
  self.assertAlmostEqual(max(v[1] for v in points)-min(v[1] for v in points),5.25156855,places=5)
  corners=[art.triangulated_ground_height(watch['x']+dx,watch['z']+dz,self.world) for dx,dz in ((-1.2,-1.2),(-1.2,1.2),(1.2,-1.2),(1.2,1.2))]
  self.assertEqual(watch['pickBaseY'],min(corners))
  self.assertGreater(max(corners)-min(corners),.8)
  self.assertTrue(solid_at(points,.5,.123),'Solid foundation must not imply a walkable ground doorway')

 def test_atlas_destinations_are_clear_approaches_not_solid_landmark_centres(self):
  clear=lived_world._blocks(self.world)
  for record in self.world['worldLandmarks']:
   target=next(p for p in self.world['landmarks'] if p.get('target')==record['id'])
   self.assertTrue(clear(target['x'],target['z']),record['name'])
   self.assertLess(math.hypot(target['x']-record['x'],target['z']-record['z']),4)

 def test_source_surfaces_and_two_metre_stone_projection_survive_derivation(self):
  expected={'GreywatchBeacon':350,'WardenWestWard':184,'WardenEastWard':184}
  for name,count in expected.items():
   a=Asset.load(self.assets/'models'/f'{name}.gltf');observed=0
   for m in a.doc['meshes']:
    for p in m['primitives']:
     vertices=a.read(p['attributes']['POSITION']);normals=a.read(p['attributes']['NORMAL']);uv=a.read(p['attributes']['TEXCOORD_0']);observed+=len(vertices)//3
     for v,n,t in zip(vertices,normals,uv):
      self.assertTrue(all(math.isfinite(x) for x in (*v,*n,*t)))
      self.assertAlmostEqual(sum(x*x for x in n),1,places=5)
      axis=max(range(3),key=lambda i:abs(n[i]));expected_uv=((v[2],-v[1]) if axis==0 else (v[0],v[2]) if axis==1 else (v[0],-v[1]))
      for actual,value in zip(t,expected_uv):self.assertAlmostEqual(actual,value/2,places=5)
   self.assertEqual(observed,count)
   self.assertTrue(all('medieval_blocks_03' in image['uri'] for image in a.doc['images']))
   self.assertTrue(all((self.assets/'models'/image['uri']).resolve().is_file() for image in a.doc['images']))

 def test_offline_reproduction_is_deterministic_and_source_hash_bound(self):
  before={str(p.relative_to(self.assets)):p.read_bytes() for p in self.assets.rglob('*') if p.is_file()}
  landmarks.generate(self.assets,self.world)
  self.assertEqual(before,{str(p.relative_to(self.assets)):p.read_bytes() for p in self.assets.rglob('*') if p.is_file()})
  source=json.loads((landmarks.SOURCE.parent/'provenance.json').read_text())
  self.assertEqual(source['archiveSha256'],landmarks.ARCHIVE_SHA)
  self.assertIn('Creative Commons Zero',source['license'])

if __name__=='__main__':unittest.main()
