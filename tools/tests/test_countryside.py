"""Authored route and surface contracts, independent of the large mesh export."""
import copy
import json
import math
from pathlib import Path
import unittest
import tempfile
from tools import generate_art as art
from tools.expand_world import expand

ROOT=Path(__file__).resolve().parents[2]

class CountrysideTests(unittest.TestCase):
 def test_route_distance_uses_segments_round_joins_and_legacy_rectangles(self):
  route=dict(points=[[0,0],[10,10],[20,10]],width=4)
  self.assertAlmostEqual(art.path_distance(5,5,route),-2)
  self.assertAlmostEqual(art.path_distance(10,12,route),0)
  self.assertGreater(art.path_distance(0,10,route),4)
  self.assertAlmostEqual(art.path_distance(-2,0,route),0)
  rect=dict(minX=-1,maxX=1,minZ=-3,maxZ=3)
  self.assertEqual(art.path_distance(0,0,rect),-1)
  self.assertEqual(art.path_distance(3,0,rect),2)

 def test_authored_routes_soils_and_vignettes_are_idempotent(self):
  source=json.loads((ROOT/'game/assets/world/world.json').read_text())
  first=expand(copy.deepcopy(source));second=expand(copy.deepcopy(first))
  self.assertEqual(first,second)
  routes=[p for p in first['paths'] if 'points' in p]
  self.assertGreaterEqual(len(routes),7)
  legacy=[p for p in first['paths'] if 'points' not in p]
  for route in routes:
   if route['name'].removeprefix('Countryside ') in ('Greywatch pilgrim road','King road','Fen causeway','Quarry cart road'):
    self.assertLessEqual(min(art.path_distance(*route['points'][0],p) for p in legacy),0,route['name'])
  through=[p for p in routes if not p.get('livedWorld')];foot=[p for p in routes if p.get('livedWorld')]
  self.assertGreaterEqual(len(through),7);self.assertEqual(len(foot),7)
  self.assertTrue(all(len(p['points'])>=4 and 2<=p['width']<=4 for p in through))
  self.assertTrue(all(len(p['points'])>=3 and p['width']==1.8 for p in foot))
  self.assertGreaterEqual(len(first['groundCover']),5)
  props=[p for p in first['dressing'] if p.get('vignette')]
  self.assertTrue({'resource_lumber','barrel','sack','wheelbarrow','tree_single_A_cut'}<=set(p['model'] for p in props))
  self.assertGreaterEqual(len(first['dressing']),100)
  self.assertEqual(len({p['id'] for p in first['dressing']}),len(first['dressing']))
  for p in props:
   self.assertGreater(min(math.hypot(p['x']-r['x'],p['z']-r['z'])-p['radius'] for r in first['resources'] if not r.get('harvestTree')),1.2)
  for route in routes:
   for prop in first['dressing']:
    centreline=art.path_distance(prop['x'],prop['z'],route)+route['width']/2
    self.assertGreater(centreline,prop['radius']+.22,(route['name'],prop['id']))

 def test_soil_fields_are_smooth_and_never_repaint_the_starting_village(self):
  world=expand(json.loads((ROOT/'game/assets/world/world.json').read_text()))
  for x,z in ((0,0),(-39,0),(39,39)):
   self.assertEqual(art.ground_cover(x,z,world),0)
  for patch in world['groundCover']:
   x,z=patch['x'],patch['z']
   self.assertGreater(art.ground_cover(x,z,world),.2)
   self.assertLess(abs(art.ground_cover(x+.01,z,world)-art.ground_cover(x,z,world)),.01)

 def test_atlas_raster_follows_a_diagonal_instead_of_its_bounding_box(self):
  from tools.countryside import atlas_paths
  from PIL import Image
  world=dict(bounds=dict(minX=0,maxX=20,minZ=0,maxZ=20),paths=[dict(points=[[2,2],[18,18]],width=2)])
  with tempfile.TemporaryDirectory() as folder:
   output=Path(folder)/'paths.png';atlas_paths(world,output,200)
   with Image.open(output) as image:
    self.assertEqual(image.getpixel((100,100))[3],255)
    self.assertEqual(image.getpixel((20,20))[3],0)
    self.assertEqual(image.getpixel((20,180))[3],255)

if __name__=='__main__':unittest.main()
