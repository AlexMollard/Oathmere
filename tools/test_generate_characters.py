"""Character asset contract; validates emitted glTF independently of generator code."""
import json
import copy
import math
from pathlib import Path
import struct
import subprocess
import sys
import tempfile
import tomllib
import unittest

ROOT = Path(__file__).resolve().parents[1]


def accessor(gltf, folder, index):
    a = gltf['accessors'][index]
    v = gltf['bufferViews'][a['bufferView']]
    data = (folder / gltf['buffers'][v['buffer']]['uri']).read_bytes()
    fmt, size = {5126: ('f', 4), 5123: ('H', 2), 5125: ('I', 4)}[a['componentType']]
    count = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}[a['type']]
    start = v.get('byteOffset', 0) + a.get('byteOffset', 0)
    stride = v.get('byteStride', count * size)
    return [struct.unpack_from('<' + fmt * count, data, start + i * stride) for i in range(a['count'])]


def mul(a,b):
    return [sum(a[k*4+r]*b[c*4+k] for k in range(4)) for c in range(4) for r in range(4)]


def world_matrices(nodes,roots):
    result={}
    def visit(i,parent):
        n=nodes[i];x,y,z,w=n.get('rotation',[0,0,0,1]);t=n.get('translation',[0,0,0])
        local=[1-2*(y*y+z*z),2*(x*y+z*w),2*(x*z-y*w),0,2*(x*y-z*w),1-2*(x*x+z*z),2*(y*z+x*w),0,2*(x*z+y*w),2*(y*z-x*w),1-2*(x*x+y*y),0,*t,1]
        result[i]=mul(parent,local)
        for child in n.get('children',[]):visit(child,result[i])
    for root in roots:visit(root,[float(i%5==0) for i in range(16)])
    return result


class CharacterContract(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.tmp = tempfile.TemporaryDirectory()
        cls.output = Path(cls.tmp.name)

    @classmethod
    def tearDownClass(cls):
        cls.tmp.cleanup()

    def generate(self, name):
        out = self.output / name
        result = subprocess.run([sys.executable, str(ROOT / 'tools/generate_characters.py'), '--output', str(out), '--prefabs', str(out / 'prefabs')], capture_output=True, text=True)
        self.assertEqual(result.returncode, 0, result.stderr)
        return out

    def test_generated_assets_are_deterministic_and_self_contained(self):
        a, b = self.generate('a'), self.generate('b')
        files = sorted(p.relative_to(a) for p in a.rglob('*') if p.is_file())
        self.assertIn(Path('TravellerAnimated.gltf'), files)
        for relative in files:
            self.assertEqual((a / relative).read_bytes(), (b / relative).read_bytes(), str(relative))
        for model in ['TravellerAnimated', 'GuideAnimated']:
            g = json.loads((a / (model + '.gltf')).read_text())
            self.assertTrue(all(model in m['name'] for m in g['materials']))
            self.assertFalse(g.get('images'))
            self.assertEqual(len(g['meshes']), 1)
            self.assertEqual(len(g['meshes'][0]['primitives']), 4)
            for primitive in g['meshes'][0]['primitives'][1:]:
                self.assertTrue(all(w == (1.,0.,0.,0.) for w in accessor(g,a,primitive['attributes']['WEIGHTS_0'])))
                for js in accessor(g,a,primitive['attributes']['JOINTS_0']):
                    self.assertEqual(g['nodes'][g['skins'][0]['joints'][js[0]]]['name'],'mixamorig_RightHand')

    def test_weights_bind_pose_units_and_topology(self):
        out = self.generate('skin')
        for name in ['TravellerAnimated', 'GuideAnimated']:
            g = json.loads((out / (name + '.gltf')).read_text())
            p = g['meshes'][0]['primitives'][0]
            positions = accessor(g, out, p['attributes']['POSITION'])
            weights = accessor(g, out, p['attributes']['WEIGHTS_0'])
            joints = accessor(g, out, p['attributes']['JOINTS_0'])
            normals = accessor(g, out, p['attributes']['NORMAL'])
            colors = accessor(g, out, p['attributes']['COLOR_0'])
            self.assertTrue(170 < max(p[1] for p in positions) - min(p[1] for p in positions) < 190)
            self.assertTrue(-2 < min(p[1] for p in positions) < 2)
            self.assertGreater(len(set(colors)), 5)
            self.assertEqual(len(positions), len(weights))
            self.assertTrue(all(all(math.isfinite(v) and v >= 0 for v in w) and abs(sum(w)-1) < 1e-5 for w in weights))
            self.assertTrue(all(all(0 <= j < len(g['skins'][0]['joints']) for j in row) for row in joints))
            self.assertTrue(all(abs(sum(v*v for v in n)-1) < 1e-4 for n in normals))
            indices = [v[0] for v in accessor(g, out, p['indices'])]
            self.assertEqual(len(indices) % 3, 0)
            self.assertTrue(all(0 <= v < len(positions) for v in indices))
            # Independent column-major bind matrix inversion: translation and rotation
            # of every joint times its inverse bind must be identity.
            def mul(a, b):
                return [sum(a[k*4+r]*b[c*4+k] for k in range(4)) for c in range(4) for r in range(4)]
            def world(i, parent):
                n = g['nodes'][i]
                x,y,z,w = n.get('rotation', [0,0,0,1]); t=n.get('translation',[0,0,0])
                local=[1-2*(y*y+z*z),2*(x*y+z*w),2*(x*z-y*w),0,2*(x*y-z*w),1-2*(x*x+z*z),2*(y*z+x*w),0,2*(x*z+y*w),2*(y*z-x*w),1-2*(x*x+y*y),0,*t,1]
                result=mul(parent,local); worlds[i]=result
                for child in n.get('children',[]): world(child,result)
            identity=[float(i%5==0) for i in range(16)]; worlds={}
            for node in g['scenes'][0]['nodes']: world(node,identity)
            for joint, inv in zip(g['skins'][0]['joints'],accessor(g,out,g['skins'][0]['inverseBindMatrices'])):
                self.assertLess(max(abs(a-b) for a,b in zip(mul(worlds[joint],inv),identity)), .001)

    def test_named_clips_are_skeletal_normalized_in_place_and_change_pose(self):
        out = self.generate('clips')
        g = json.loads((out / 'TravellerAnimated.gltf').read_text())
        self.assertEqual([a['name'] for a in g['animations']], ['Idle','Walk','Chop','Mine','Attack','Hit'])
        for clip in g['animations']:
            moving = set()
            for ch in clip['channels']:
                sampler = clip['samplers'][ch['sampler']]
                times = accessor(g,out,sampler['input'])
                values = accessor(g,out,sampler['output'])
                self.assertEqual(len(times), len(values))
                self.assertTrue(all(a[0] < b[0] for a,b in zip(times,times[1:])))
                self.assertTrue(all(math.isfinite(v) for row in values for v in row))
                node = g['nodes'][ch['target']['node']]['name']
                if ch['target']['path']=='rotation':
                    self.assertTrue(all(abs(sum(v*v for v in row)-1)<1e-5 for row in values))
                    if max(max(abs(a-b) for a,b in zip(values[0],v)) for v in values) > .01: moving.add(node)
                if node == 'mixamorig_Hips' and ch['target']['path']=='translation':
                    self.assertLess(max(v[0] for v in values)-min(v[0] for v in values),1e-5)
                    self.assertLess(max(v[2] for v in values)-min(v[2] for v in values),1e-5)
            self.assertGreaterEqual(len(moving), 3, clip['name'])
            if clip['name'] in ['Chop','Mine','Attack','Hit']:
                self.assertIn('mixamorig_RightArm', moving)

    def test_prefab_contract_and_mocap_source_fidelity(self):
        out = self.generate('source')
        for name in ['TravellerAnimated','GuideAnimated']:
            generated_prefab = (out / 'prefabs' / (name+'.prefab.toml')).read_bytes()
            # This generator remains a legacy/reference fixture. Production
            # prefabs now come from the separately verified KayKit importer.
            self.assertEqual(generated_prefab, (self.generate('source-repeat') / 'prefabs' / (name+'.prefab.toml')).read_bytes())
            prefab = tomllib.loads(generated_prefab.decode('utf-8'))
            self.assertEqual(prefab['scene']['features'],['meshes_3d','lighting_3d'])
            self.assertEqual([e['name'] for e in prefab['entities'][1:]], ['Model','ToolAxe','ToolPickaxe','ToolSword'])
            for i,e in enumerate(prefab['entities'][1:]):
                self.assertEqual(e['scale'],[.01,.01,.01])
                self.assertEqual(e['parent'],0)
                self.assertEqual(e['mesh']['index'],i)
                self.assertIn('skinned',e)
                self.assertIs(e['material'].get('vertex_color'),True)
        source_folder = ROOT / 'game/assets/models/characters/source'
        source = json.loads((source_folder/'MixamoMotion.gltf').read_text())
        generated = json.loads((out/'TravellerAnimated.gltf').read_text())
        self.assertFalse(source.get('meshes'))
        for old,new in zip(source['animations'],generated['animations'][:2]):
            self.assertEqual(len(old['channels']),len(new['channels']))
            for oldch,newch in zip(old['channels'],new['channels']):
                self.assertEqual(oldch['target'],newch['target'])
                os,ns=old['samplers'][oldch['sampler']],new['samplers'][newch['sampler']]
                self.assertEqual(accessor(source,source_folder,os['input']),accessor(generated,out,ns['input']))
                oldvalues,newvalues=accessor(source,source_folder,os['output']),accessor(generated,out,ns['output'])
                if oldch['target']['path']=='rotation':
                    for a,b in zip(oldvalues,newvalues):self.assertLess(1-abs(sum(x*y for x,y in zip(a,b))),1e-6)
                elif oldch['target']['path']=='translation' and source['nodes'][oldch['target']['node']]['name']=='mixamorig_Hips':
                    self.assertEqual([v[1] for v in oldvalues],[v[1] for v in newvalues])
                else:self.assertEqual(oldvalues,newvalues)

    def test_deformed_tools_follow_hand_and_action_feet_stay_fixed(self):
        out=self.generate('deformation')
        g=json.loads((out/'TravellerAnimated.gltf').read_text())
        skin=g['skins'][0];joints=skin['joints']
        inverse=accessor(g,out,skin['inverseBindMatrices'])
        tool=g['meshes'][0]['primitives'][1]
        tool_position=accessor(g,out,tool['attributes']['POSITION'])[0]
        hand_joint=accessor(g,out,tool['attributes']['JOINTS_0'])[0][0]
        feet=[i for i,n in enumerate(g['nodes']) if n['name'] in ['mixamorig_RightFoot','mixamorig_LeftFoot']]
        for clip in g['animations']:
            tracks=[(ch['target'],accessor(g,out,clip['samplers'][ch['sampler']]['output'])) for ch in clip['channels']]
            count=len(tracks[0][1]);tool_samples=[];foot_samples=[]
            for frame in [0,count//2,count-1]:
                nodes=copy.deepcopy(g['nodes'])
                for target,values in tracks:nodes[target['node']][target['path']]=values[frame]
                world=world_matrices(nodes,g['scenes'][0]['nodes'])
                hand=mul(world[joints[hand_joint]],inverse[hand_joint])
                tool_samples.append(tuple(sum(hand[k*4+r]*tool_position[k] for k in range(3))+hand[12+r] for r in range(3)))
                foot_samples.append([world[f][12:15] for f in feet])
            self.assertGreater(math.dist(tool_samples[0],tool_samples[1]),2,clip['name'])
            if clip['name'] in ['Chop','Mine','Attack','Hit']:
                self.assertEqual(foot_samples[0],foot_samples[1])
                self.assertEqual(foot_samples[0],foot_samples[2])

    def test_readable_human_proportions_and_forward_action_contacts(self):
        out=self.generate('silhouette')
        for name in ['TravellerAnimated','GuideAnimated']:
            g=json.loads((out/(name+'.gltf')).read_text());skin=g['skins'][0]
            body=g['meshes'][0]['primitives'][0]
            points=accessor(g,out,body['attributes']['POSITION'])
            js=accessor(g,out,body['attributes']['JOINTS_0']);ws=accessor(g,out,body['attributes']['WEIGHTS_0'])
            joint_names=[g['nodes'][i]['name'].removeprefix('mixamorig_') for i in skin['joints']]
            def region(names):
                return [p for p,j,w in zip(points,js,ws) if sum(v for i,v in zip(j,w) if joint_names[i] in names)>.95]
            head=region({'Head'});chest=region({'Spine1','Spine2'})
            head_width=max(p[0] for p in head)-min(p[0] for p in head)
            chest_width=max(p[0] for p in chest)-min(p[0] for p in chest)
            self.assertTrue(26<=head_width<=34,head_width)
            self.assertTrue(48<=chest_width<=62,chest_width)
            self.assertLessEqual(len(accessor(g,out,body['indices']))//3,2200)
            hand=next(i for i,n in enumerate(g['nodes']) if n['name']=='mixamorig_RightHand')
            for clip in g['animations'][2:]:
                nodes=copy.deepcopy(g['nodes'])
                for ch in clip['channels']:
                    values=accessor(g,out,clip['samplers'][ch['sampler']]['output'])
                    self.assertEqual(values[0],values[-1],clip['name'])
                    nodes[ch['target']['node']][ch['target']['path']]=values[2]
                pos=world_matrices(nodes,g['scenes'][0]['nodes'])[hand][12:15]
                if clip['name'] in ['Chop','Mine','Attack']:
                    self.assertGreater(pos[2],20,(clip['name'],pos))
                    self.assertTrue(85<pos[1]<140,(clip['name'],pos))

    def test_held_tool_solids_face_outwards_for_backface_culling(self):
        out=self.generate('tool-culling')
        g=json.loads((out/'TravellerAnimated.gltf').read_text())
        for primitive in g['meshes'][0]['primitives'][1:]:
            points=accessor(g,out,primitive['attributes']['POSITION'])
            triangles=list(zip(points[::3],points[1::3],points[2::3]))
            remaining=set(range(len(triangles)))
            while remaining:
                group={remaining.pop()};vertices=set(triangles[next(iter(group))])
                while True:
                    neighbours={i for i in remaining if vertices.intersection(triangles[i])}
                    if not neighbours:break
                    group.update(neighbours);remaining.difference_update(neighbours)
                    for i in neighbours:vertices.update(triangles[i])
                volume=0
                for i in group:
                    a,b,c=triangles[i]
                    volume+=sum(a[k]*(b[(k+1)%3]*c[(k+2)%3]-b[(k+2)%3]*c[(k+1)%3]) for k in range(3))/6
                self.assertGreater(volume,.1,'Every closed held-tool solid must have outward winding')


if __name__ == '__main__':
    unittest.main()
