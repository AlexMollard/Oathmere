"""Presentation-only banks and stonework retain the authoritative map contract."""
import importlib.util
import json
import math
from pathlib import Path
import unittest

ROOT=Path(__file__).resolve().parents[2]
spec=importlib.util.spec_from_file_location('generate_art',ROOT/'tools/generate_art.py')
art=importlib.util.module_from_spec(spec)
spec.loader.exec_module(art)


class ShorePresentation(unittest.TestCase):
    def test_damp_bank_is_inward_irregular_opaque_and_above_water(self):
        world=json.loads((ROOT/'game/assets/world/world.json').read_text())
        pond=world['water'][0];mesh=art.Mesh();art.pond(mesh,pond)
        self.assertTrue('soil' in mesh.parts,'an inner damp bank should mask the rectangular water edge')
        lip=[v for v in mesh.parts['soil'] if abs(v[1]+.058)<1e-6]
        self.assertGreater(len(lip),30)
        insets=[min(v[0]-pond['minX'],pond['maxX']-v[0],v[2]-pond['minZ'],pond['maxZ']-v[2]) for v in lip]
        self.assertGreater(max(insets)-min(insets),.3,'shoreline must vary inwards rather than trace a parallel rectangle')
        self.assertGreater(max(insets),.8,'corner coverage rounds the visible water silhouette')
        for material in ('earth','soil'):
            for v in mesh.parts[material]:
                self.assertTrue(pond['minX']-1e-6<=v[0]<=pond['maxX']+1e-6)
                self.assertTrue(pond['minZ']-1e-6<=v[2]<=pond['maxZ']+1e-6)
                self.assertGreater(v[1],-.075+.01,'opaque lip must cover water without coplanar overlap')
                self.assertEqual(len(v),8,'bank materials stay opaque and do not alter terrain blend fields')
        self.assertLess(sum(len(v)//3 for v in mesh.parts.values()),2600)

    def test_boundary_stones_are_segmented_with_recessed_mortar_and_same_bounds(self):
        mesh=art.Mesh();art.boundary_wall(mesh,-8,-14,-3,-14)
        self.assertTrue('stonedark' in mesh.parts,'recessed stone core should show through course joints')
        vertices=[v for part in mesh.parts.values() for v in part]
        self.assertTrue(all(-8.5<=v[0]<=-2.5 and -14.5<=v[2]<=-13.5 for v in vertices))
        self.assertTrue(any(abs(v[2]+14)>.40 for v in vertices),'rubble explains the reserved one-metre obstacle')
        self.assertAlmostEqual(max(v[1] for v in vertices),.85)
        self.assertGreater(len({round(v[0],3) for v in mesh.parts['stone']}),10)
        self.assertLess(sum(len(v)//3 for v in mesh.parts.values()),800)
        self.assertEqual(mesh.scenery,[{'id':5000,'kind':'prop','name':'Boundary wall','examine':'Low dry-stone walls frame the old lanes and the fields beyond.','x':-5.5,'z':-14.0,'radius':.6,'minX':-8.5,'maxX':-2.5,'minZ':-14.5,'maxZ':-13.5,'blocksMovement':True}])

    def test_whole_village_records_and_world_bytes_are_unchanged_and_deterministic(self):
        path=ROOT/'game/assets/world/world.json';before=path.read_bytes();world=json.loads(before)
        left=art.village(world);right=art.village(world)
        self.assertEqual(left.scenery,world['scenery'])
        self.assertEqual(left.scenery,right.scenery)
        self.assertEqual(left.parts,right.parts)
        self.assertEqual(path.read_bytes(),before)
        for vertices in left.parts.values():
            for vertex in vertices:
                self.assertTrue(all(math.isfinite(v) for v in vertex))


if __name__=='__main__':
    unittest.main()
