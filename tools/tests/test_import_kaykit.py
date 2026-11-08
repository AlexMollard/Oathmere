"""Offline checks against the curated, licensed source subset and imported assets."""
import importlib.util
import json
import math
from pathlib import Path
import subprocess
import sys
import tempfile
import tomllib
import unittest

ROOT = Path(__file__).resolve().parents[2]
SCRIPT = ROOT / 'tools/import_kaykit.py'
SOURCE = ROOT / 'third_party/kaykit/source'


class KayKitImport(unittest.TestCase):
    def test_packable_tree_contains_only_unique_runtime_names(self):
        with tempfile.TemporaryDirectory() as temporary:
            out=Path(temporary)/'game';self.run_import(out)
            vendor=out/'assets/vendor/kaykit'
            self.assertFalse((vendor/'source').exists(), 'original review sources must not be baked or packed')
            materials=set()
            for path in vendor.rglob('*.gltf'):
                self.assertNotIn(path.stem, ('TravellerAnimated','GuideAnimated','Rogue','Rogue_Hooded','Rig_Medium_Tools'))
                doc=json.loads(path.read_text())
                for material in doc.get('materials',[]):
                    self.assertNotIn(material['name'],materials, 'material package names must be globally unique')
                    materials.add(material['name'])

    def run_import(self, destination):
        result = subprocess.run([sys.executable, str(SCRIPT), '--staging', str(SOURCE), '--output', str(destination)], capture_output=True, text=True)
        self.assertEqual(result.returncode, 0, result.stderr)

    def test_offline_reproduction_and_prefab_contract(self):
        with tempfile.TemporaryDirectory() as temporary:
            a, b = Path(temporary)/'a', Path(temporary)/'b'
            self.run_import(a)
            self.run_import(b)
            files = sorted(x.relative_to(a) for x in a.rglob('*') if x.is_file())
            self.assertTrue(files)
            for relative in files:
                self.assertEqual((a/relative).read_bytes(), (b/relative).read_bytes(), str(relative))
            spec = importlib.util.spec_from_file_location('import_kaykit', SCRIPT)
            module = importlib.util.module_from_spec(spec)
            spec.loader.exec_module(module)
            for name in ('TravellerAnimated', 'GuideAnimated'):
                prefab = tomllib.loads((a/f'assets/prefabs/{name}.prefab.toml').read_text())
                self.assertEqual([x['name'] for x in prefab['entities']], [name, 'Model', 'ToolAxe', 'ToolPickaxe', 'ToolSword', 'ToolHammer'])
                folder = a/'assets/vendor/kaykit/characters'
                asset = module.Asset.load(folder/('KayKit'+name+'.gltf'))
                doc = asset.doc
                self.assertEqual([x['name'] for x in doc['animations']], ['Idle','Walk','Run','Chop','Mine','Attack','Hit','Work','Hammer','Death'])
                self.assertEqual(len(doc['skins'][0]['joints']), 41)
                self.assertEqual(len(doc['meshes']), 1)
                primitives = doc['meshes'][0]['primitives']
                self.assertEqual(len(primitives), 5)
                positions = asset.read(primitives[0]['attributes']['POSITION'])
                height = max(x[1] for x in positions)-min(x[1] for x in positions)
                self.assertAlmostEqual(height*prefab['entities'][1]['scale'][1], 1.8, places=5)
                self.assertGreater(len(positions), 1000)
                for entity in prefab['entities'][1:]:
                    self.assertNotIn('vertex_color',entity['material'])
                    self.assertTrue(entity['material']['albedo'].startswith('project://assets/vendor/kaykit/characters/'))
                joints = doc['skins'][0]['joints']
                # Independent bind-pose multiplication catches mismatched rigs or
                # skin indices after merging the source body/tool primitives.
                def multiply(a,b):
                    return [sum(a[k*4+r]*b[c*4+k] for k in range(4)) for c in range(4) for r in range(4)]
                worlds={}
                def visit(index,parent):
                    n=doc['nodes'][index];x,y,z,w=n.get('rotation',[0,0,0,1]);t=n.get('translation',[0,0,0]);s=n.get('scale',[1,1,1])
                    local=[1-2*(y*y+z*z),2*(x*y+z*w),2*(x*z-y*w),0,2*(x*y-z*w),1-2*(x*x+z*z),2*(y*z+x*w),0,2*(x*z+y*w),2*(y*z-x*w),1-2*(x*x+y*y),0,*t,1]
                    for column in range(3):
                        for row in range(3):
                            local[column*4+row]*=s[column]
                    worlds[index]=multiply(parent,local)
                    for child in n.get('children',[]):
                        visit(child,worlds[index])
                identity=[float(i%5==0) for i in range(16)]
                for index in doc['scenes'][0]['nodes']:
                    visit(index,identity)
                for joint,inverse in zip(joints,asset.read(doc['skins'][0]['inverseBindMatrices'])):
                    self.assertLess(max(abs(x-y) for x,y in zip(multiply(worlds[joint],inverse),identity)),1e-4)
                for primitive in primitives:
                    self.assertIn('TEXCOORD_0',primitive['attributes'])
                    self.assertNotIn('COLOR_0',primitive['attributes'])
                    for weights,indices in zip(asset.read(primitive['attributes']['WEIGHTS_0']),asset.read(primitive['attributes']['JOINTS_0'])):
                        self.assertAlmostEqual(sum(weights),1,places=5)
                        self.assertTrue(all(0<=index<len(joints) for index in indices))
                for primitive in primitives[1:]:
                    for indices in asset.read(primitive['attributes']['JOINTS_0']):
                        self.assertEqual(doc['nodes'][joints[int(indices[0])]]['name'],'handslot.r')
                for animation in doc['animations']:
                    for channel in animation['channels']:
                        sampler=animation['samplers'][channel['sampler']]
                        keys=asset.read(sampler['output'])
                        if channel['target']['path']=='rotation':
                            self.assertTrue(all(abs(sum(v*v for v in key)-1)<1e-4 for key in keys))
                        if channel['target']['path']=='translation' and doc['nodes'][channel['target']['node']]['name'] in ('root','hips'):
                            self.assertTrue(all(abs(key[0]-keys[0][0])<1e-6 and abs(key[2]-keys[0][2])<1e-6 for key in keys))
                self.assertTrue(any('Kay Lousberg' in x.read_text(errors='replace') for x in (a/'assets/vendor/kaykit/licenses').rglob('*License*')))

    def test_keyframes_retain_source_motion_and_tampering_rejected(self):
        with tempfile.TemporaryDirectory() as temporary:
            out = Path(temporary)/'project'
            self.run_import(out)
            spec = importlib.util.spec_from_file_location('import_kaykit', SCRIPT)
            module = importlib.util.module_from_spec(spec)
            spec.loader.exec_module(module)
            result=module.Asset.load(out/'assets/vendor/kaykit/characters/KayKitTravellerAnimated.gltf')
            source=module.Asset.load(SOURCE/'adventurers/Rogue.glb')
            original=next(a for a in source.doc['animations'] if a['name']=='Running_A')
            imported=next(a for a in result.doc['animations'] if a['name']=='Run')
            self.assertGreater(len(imported['channels']),20)
            for old,new in zip(original['channels'],imported['channels']):
                old_sampler=original['samplers'][old['sampler']]
                new_sampler=imported['samplers'][new['sampler']]
                self.assertEqual(source.read(old_sampler['input']),result.read(new_sampler['input']))
                if old['target']['path']!='rotation' and source.doc['nodes'][old['target']['node']]['name'] not in ('root','hips'):
                    self.assertEqual(source.read(old_sampler['output']),result.read(new_sampler['output']))
            tools=module.Asset.load(SOURCE/'animations/Rig_Medium_Tools.glb')
            for label,original_name in [('Chop','Chopping'),('Mine','Pickaxing'),('Work','Working_A'),('Hammer','Hammering')]:
                original=next(a for a in tools.doc['animations'] if a['name']==original_name)
                imported=next(a for a in result.doc['animations'] if a['name']==label)
                self.assertEqual(len(original['channels']),len(imported['channels']))
                self.assertGreater(max(tools.doc['accessors'][s['input']]['count'] for s in original['samplers']),10)
                for old,new in zip(original['channels'],imported['channels']):
                    old_sampler=original['samplers'][old['sampler']];new_sampler=imported['samplers'][new['sampler']]
                    self.assertEqual(tools.read(old_sampler['input']),result.read(new_sampler['input']))
                    self.assertEqual(tools.doc['nodes'][old['target']['node']]['name'],result.doc['nodes'][new['target']['node']]['name'])
                    if old['target']['path']=='rotation':
                        for expected,actual in zip(tools.read(old_sampler['output']),result.read(new_sampler['output'])):
                            magnitude=math.sqrt(sum(x*x for x in expected))
                            self.assertTrue(all(abs(e/magnitude-a)<1e-6 for e,a in zip(expected,actual)))
                    elif tools.doc['nodes'][old['target']['node']]['name'] not in ('root','hips'):
                        self.assertEqual(tools.read(old_sampler['output']),result.read(new_sampler['output']))
            source_root=out.parent/'third_party/kaykit/source'
            manifest=json.loads((source_root/'source-manifest.json').read_text())
            target=source_root/manifest['files'][0]['path']
            target.write_bytes(target.read_bytes()+b'tampered')
            failed=subprocess.run([sys.executable,str(SCRIPT),'--staging',str(source_root),'--output',str(Path(temporary)/'bad')],capture_output=True,text=True)
            self.assertNotEqual(failed.returncode,0)
            self.assertIn('SHA256',failed.stderr)

    def test_environment_dependencies_and_manifest_paths_are_bounded(self):
        with tempfile.TemporaryDirectory() as temporary:
            out=Path(temporary)/'project';self.run_import(out)
            folder=out/'assets/vendor/kaykit/environment'
            for path in folder.glob('*.gltf'):
                doc=json.loads(path.read_text())
                for resource in doc.get('buffers',[])+doc.get('images',[]):
                    dependency=(folder/resource['uri']).resolve()
                    self.assertTrue(dependency.is_relative_to(folder.resolve()))
                    self.assertTrue(dependency.is_file())
            source=out.parent/'third_party/kaykit/source';manifest=json.loads((source/'source-manifest.json').read_text())
            manifest['files'][0]['path']='../escaped'
            (source/'source-manifest.json').write_text(json.dumps(manifest))
            failed=subprocess.run([sys.executable,str(SCRIPT),'--staging',str(source),'--output',str(Path(temporary)/'bad')],capture_output=True,text=True)
            self.assertNotEqual(failed.returncode,0)
            self.assertIn('leaves curated root',failed.stderr)


if __name__=='__main__':
    unittest.main()
