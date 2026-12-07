import copy
import json
import math
from pathlib import Path
import tempfile
import tomllib
import unittest
from tools import ground_grass as grass,generate_art as art,world_density
from tools.import_kaykit import Asset

ROOT=Path(__file__).resolve().parents[2]

def covered(x,z,vertices):
 for i in range(0,len(vertices),3):
  a,b,c=vertices[i:i+3];d=(b[2]-c[2])*(a[0]-c[0])+(c[0]-b[0])*(a[2]-c[2])
  if abs(d)<1e-10:continue
  u=((b[2]-c[2])*(x-c[0])+(c[0]-b[0])*(z-c[2]))/d
  v=((c[2]-a[2])*(x-c[0])+(a[0]-c[0])*(z-c[2]))/d
  if min(u,v,1-u-v)>=-1e-7:return True
 return False

class GroundGrassChecks(unittest.TestCase):
 @classmethod
 def setUpClass(cls):
  cls.world=json.loads((ROOT/'game/assets/world/world.json').read_text())

 def test_growth_source_uses_canonical_height_diagonal_and_control_channels(self):
  points,colors,indices=grass.surface(self.world);t=self.world['terrain'];nx=len(t['xs'])
  self.assertEqual([p[1] for p in points],t['heights'])
  self.assertEqual(indices[:6],[0,nx,nx+1,0,nx+1,1])
  self.assertEqual(len(indices),6*(nx-1)*(len(t['zs'])-1))
  self.assertTrue(all(0<=c<=1 and math.isfinite(c) for color in colors for c in color))
  self.assertGreater(len(set(colors)),100)
  self.assertNotEqual(colors[0],art.grass_tint(points[0][0],points[0][2]))

 def test_roads_houses_water_and_work_are_excluded(self):
  vertices,_,_=grass.exclusions(self.world)
  for box in self.world['water']+self.world['buildings']:
   self.assertTrue(covered((box['minX']+box['maxX'])/2,(box['minZ']+box['maxZ'])/2,vertices))
  for path in self.world['paths']:
   if 'points' in path:
    for a,b in zip(path['points'],path['points'][1:]):self.assertTrue(covered((a[0]+b[0])/2,(a[1]+b[1])/2,vertices))
   else:self.assertTrue(covered((path['minX']+path['maxX'])/2,(path['minZ']+path['maxZ'])/2,vertices))
  for prop in self.world['resources']+self.world['stations']:
   self.assertTrue(covered(prop['x'],prop['z'],vertices),prop['id'])

 def test_export_is_indexed_deterministic_and_uses_shared_engine_descriptor(self):
  with tempfile.TemporaryDirectory() as folder:
   root=Path(folder);grass.generate(root,self.world)
   before={p.name:p.read_bytes() for p in root.rglob('*') if p.is_file()}
   grass.generate(root,self.world);self.assertEqual(before,{p.name:p.read_bytes() for p in root.rglob('*') if p.is_file()})
   for name in ('GrassGrowth','GrassExclusions'):
    asset=Asset.load(root/'models'/f'{name}.gltf');primitive=asset.doc['meshes'][0]['primitives'][0]
    points=asset.read(primitive['attributes']['POSITION']);colors=asset.read(primitive['attributes']['COLOR_0']);indices=asset.read(primitive['indices'])
    self.assertTrue(all(0<=i[0]<len(points) for i in indices));self.assertEqual(len(colors),len(points))
    self.assertLess(sum(len(b) for b in asset.buffers),16*1024*1024)
  descriptor=tomllib.loads(grass.scene_descriptor(self.world))['entities'][0]
  self.assertNotIn('mesh',descriptor);s=descriptor['grass'];self.assertTrue(s['surface_mask'])
  self.assertGreaterEqual(s['spacing'],.1,'Engine grass validation floor')

 def test_full_density_reaches_the_player_and_rings_fit_the_tile_pool(self):
  s=tomllib.loads(grass.scene_descriptor(self.world))['entities'][0]['grass']
  self.assertGreater(s['lod_distances'][0],18*math.cos(math.radians(42))+3,'Default orbit keeps the player inside the full-density ring')
  _,colors,_=grass.surface(self.world);mask=sum(c[0] for c in colors)/len(colors)
  self.assertGreater(mask,.65,'Typical meadow is a full sward, not scattered blades')
  # Mirrors GrassRingLayout: rings double from lod_distances.x until one reaches the draw distance, at most 8
  r0,spacing,far=s['lod_distances'][0],s['spacing'],s['draw_distance'];rings=1
  while rings<8 and r0*2**(rings-1)<far:rings+=1
  self.assertGreaterEqual(r0*2**(rings-1),far,'Outermost ring reaches the draw distance')
  # Each ring's 32-cell tiles scale with its spacing, so every ring needs about the same tile count; the pool holds 1024
  tiles=sum(math.pi*((min(r0*2**k,far) if k+1<rings else far)/(32*spacing*2**k)+math.sqrt(2))**2 for k in range(rings))
  self.assertLess(tiles,1024,'Selected tiles fit the engine grass pool without dropping far rings')

if __name__=='__main__':unittest.main()
