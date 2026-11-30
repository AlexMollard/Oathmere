"""Independent FK, modularity and source-integrity checks for adult avatars."""
import sys
from pathlib import Path
import unittest
import tempfile
import subprocess
import os
import numpy as np
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
import import_modular_characters as m

class HandGripTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.project=Path(os.environ.get('OATHMERE_AVATAR_TEST_PROJECT',m.ROOT/'game'))
        cls.asset=m.Asset.load(cls.project/'assets/vendor/quaternius/OathmereAdultModular.gltf')
        cls.clips={c['name']:c for c in cls.asset.doc['animations']}
        cls.bind,_=m.worlds(cls.asset.doc)
        cls.nodes={n['name']:i for i,n in enumerate(cls.asset.doc['nodes'])}

    def test_actual_tools_cross_the_curled_palm_in_the_correct_rig_frame(self):
        a=self.asset;reference=m.sample(a,self.clips['Idle'],0);grip=m.anatomical_grip(reference)
        self.assertGreater(grip[2,1],.9,'tool head must point toward index, not through palm normal')
        self.assertLess(abs(grip[0,1]),.1)
        self.assertTrue(-.06<grip[0,3]<-.015 and .075<grip[1,3]<.12,'grip belongs inside this articulated palm')
        for index,file,size in [(1,'tools/axe.gltf',.65),(2,'tools/pickaxe.gltf',.5),(3,'adventurers/sword_1handed.gltf',.5),(4,'tools/hammer.gltf',.65)]:
            with self.subTest(tool=file):
                source=m.Asset.load(m.ROOT/'third_party/kaykit/source'/file);p=source.doc['meshes'][0]['primitives'][0]
                positions=np.array(source.read(p['attributes']['POSITION']))
                target=a.doc['meshes'][0]['primitives'][index]['attributes'];actual=np.array(a.read(target['POSITION']))
                expected=(m.mat(self.bind[self.nodes['hand_r']])@grip@np.diag([size,size,size,1])@np.c_[positions,np.ones(len(positions))].T).T[:,:3]
                np.testing.assert_allclose(actual,expected,atol=1e-6)
                weights=np.array(a.read(target['WEIGHTS_0']));joints=np.array(a.read(target['JOINTS_0']))
                self.assertTrue(np.all(weights[:,0]==1) and np.all(weights[:,1:]==0))
                skin=a.doc['skins'][0]['joints'];self.assertTrue(np.all(joints[:,0]==skin.index(self.nodes['hand_r'])))

    def test_missing_kaykit_fingers_reuse_authored_closed_grip(self):
        a=self.asset;reference=m.sample(a,self.clips['Idle'],0);_,parents=m.worlds(a.doc)
        for label in ('Mine','Work','Hammer'):
            for time in (0,.25,.5,.75):
                pose=m.sample(a,self.clips[label],time)
                for name,node in self.nodes.items():
                    if not name.startswith(m.FINGER_PREFIXES):continue
                    parent=a.doc['nodes'][parents[node]]['name']
                    np.testing.assert_allclose(np.linalg.inv(pose[parent])@pose[name],np.linalg.inv(reference[parent])@reference[name],atol=1e-6,err_msg=label+'/'+name)

    def test_tool_contact_follows_animated_hand_without_slipping(self):
        a=self.asset;reference=m.sample(a,self.clips['Idle'],0);grip=m.anatomical_grip(reference)
        skin=a.doc['skins'][0];inverse=[m.mat(v) for v in a.read(skin['inverseBindMatrices'])]
        tools=[]
        for index,file,size in [(1,'tools/axe.gltf',.65),(2,'tools/pickaxe.gltf',.5),(3,'adventurers/sword_1handed.gltf',.5),(4,'tools/hammer.gltf',.65)]:
            source=m.Asset.load(m.ROOT/'third_party/kaykit/source'/file);p=source.doc['meshes'][0]['primitives'][0]
            original=np.array(source.read(p['attributes']['POSITION']));expected=(grip@np.diag([size,size,size,1])@np.c_[original,np.ones(len(original))].T).T
            attrs=a.doc['meshes'][0]['primitives'][index]['attributes'];positions=np.array(a.read(attrs['POSITION']))
            tools.append((np.c_[positions,np.ones(len(positions))],np.array(a.read(attrs['JOINTS_0']),int),np.array(a.read(attrs['WEIGHTS_0'])),expected))
        for label in ('Idle','Walk','Run','Chop','Mine','Attack','Work','Hammer'):
            for time in (0,.25,.5,.75):
                pose=m.sample(a,self.clips[label],time)
                palette=np.array([pose[a.doc['nodes'][node]['name']]@ib for node,ib in zip(skin['joints'],inverse)])
                for positions,joints,weights,expected in tools:
                    skinned=sum(np.einsum('nij,nj->ni',palette[joints[:,i]],positions)*weights[:,i,None] for i in range(4))
                    local=(np.linalg.inv(pose['hand_r'])@skinned.T).T
                    np.testing.assert_allclose(local,expected,atol=1e-6)

    def test_fallback_does_not_replace_authored_finger_animation(self):
        source=m.ROOT/'third_party/quaternius/source'
        male=m.Asset.load(m.find(source,'Male_Peasant.gltf'));canonical=m.rig(male)
        fallback={name:m.qmatrix(m.qaxis([1,0,0],1.1)) for name in canonical[0] if name.startswith(m.FINGER_PREFIXES)}
        for file,original in [('UAL1_Standard.glb','Sword_Attack'),('UAL2_Standard.glb','TreeChopping_Loop')]:
            asset=m.Asset.load(m.find(source,file));outputs=[]
            for grip in (None,fallback):
                document=m.Document();document.doc['nodes']=m.copy.deepcopy(male.doc['nodes']);document.doc['skins']=m.copy.deepcopy(male.doc['skins']);document.doc['scenes']=m.copy.deepcopy(male.doc['scenes'])
                m.motion(document,canonical,asset,'Proof',original,grip)
                outputs.append((document.doc['animations'],bytes(document.binary)))
            self.assertEqual(outputs[0],outputs[1],original+' must retain its authored finger channels exactly')

class RetargetTests(unittest.TestCase):
    def test_actual_shoe_contact_profiles_preserve_weighted_bind_positions(self):
        root=Path(__file__).resolve().parents[2];folder=root/'game/assets/vendor/quaternius'
        asset=m.Asset.load(folder/'OathmereAdultModular.gltf');world,parents=m.worlds(asset.doc)
        manifest=m.json.loads((folder/'import-manifest.json').read_text());profiles=manifest['footContacts']
        self.assertEqual({(p['bodyType'],p['outfit']) for p in profiles},{(b,o) for b in (0,1) for o in ('Peasant','Ranger')})
        node={n.get('name'):i for i,n in enumerate(asset.doc['nodes'])}
        for profile in profiles:
            parts=[part for part in manifest['parts'] if part['bodyType']==profile['bodyType'] and part['outfit']==profile['outfit'] and part['slot']=='feet']
            attributes=[asset.doc['meshes'][0]['primitives'][p['index']]['attributes'] for p in parts]
            positions=np.concatenate([np.asarray(asset.read(a['POSITION'])) for a in attributes])
            source_joints=np.concatenate([np.asarray(asset.read(a['JOINTS_0']),int) for a in attributes])
            source_weights=np.concatenate([np.asarray(asset.read(a['WEIGHTS_0'])) for a in attributes])
            for side,sign in [('left',1),('right',-1)]:
                ankle=m.mat(world[node['foot_'+('l' if sign==1 else 'r')]])
                supports=np.array([(ankle@np.r_[point,1])[:3] for point in profile[side]])
                shoe=positions[positions[:,0]*sign>0];minimum=shoe[:,1].min();sole=shoe[shoe[:,1]<=minimum+.025]
                self.assertGreaterEqual(len(supports),3);self.assertLessEqual(len(supports),96)
                np.testing.assert_allclose(supports[:,[0,2]].min(axis=0),sole[:,[0,2]].min(axis=0),atol=2e-7)
                np.testing.assert_allclose(supports[:,[0,2]].max(axis=0),sole[:,[0,2]].max(axis=0),atol=2e-7)
                # Check every low source vertex, including those inside the XZ
                # boundary that the old hull discarded despite distinct weights.
                for point in sole:self.assertLess(np.min(np.linalg.norm(supports-point,axis=1)),2e-7)
                self.assertAlmostEqual(profile[side+'SoleHeight'],ankle[1,3]-minimum,places=7)
                self.assertEqual(len(supports),len(profile[side+'Vertices']))
                for expected,vertex in zip(supports,profile[side+'Vertices']):
                    self.assertGreaterEqual(len(vertex['influences']),1);self.assertLessEqual(len(vertex['influences']),4)
                    total=sum(i['weight'] for i in vertex['influences']);self.assertAlmostEqual(total,1,places=6)
                    actual=sum((m.mat(world[node[i['joint']]])@np.r_[i['position'],1])[:3]*i['weight'] for i in vertex['influences'])
                    np.testing.assert_allclose(actual,expected,atol=2e-7)
                    self.assertLess(np.min(np.linalg.norm(positions-expected,axis=1)),2e-7)
                    source=int(np.argmin(np.linalg.norm(positions-expected,axis=1)))
                    weighted={asset.doc['nodes'][asset.doc['skins'][0]['joints'][joint]]['name']:weight for joint,weight in zip(source_joints[source],source_weights[source]) if weight>0}
                    self.assertEqual(set(weighted),{influence['joint'] for influence in vertex['influences']})
                    suffix='l' if sign==1 else 'r';anchors={node[prefix+suffix] for prefix in ('thigh_','calf_','foot_')}
                    for influence in vertex['influences']:
                        self.assertAlmostEqual(influence['weight'],weighted[influence['joint']],places=7)
                        ancestor=node[influence['joint']]
                        while ancestor not in anchors:ancestor=parents[ancestor]
                        self.assertEqual(influence['anchor'],asset.doc['nodes'][ancestor]['name'])

    def test_bind_warp_respects_inverse_bind_and_target_pose(self):
        source=np.eye(4);source[:3,3]=[1,2,0]
        target=np.eye(4);target[:3,3]=[3,5,0]
        positions=np.array([[1,2,0],[1,3,0]],float)
        normals=np.array([[0,1,0],[0,1,0]],float)
        p,n=m.warp_vertices(positions,normals,np.array([[0]*4]*2),np.array([[1,0,0,0]]*2),[source],[target])
        np.testing.assert_allclose(p,[[3,5,0],[3,6,0]],atol=1e-6)
        np.testing.assert_allclose(n,normals,atol=1e-6)

    def test_world_rotation_retarget_preserves_anatomical_motion(self):
        q=m.qaxis([0,0,1],np.pi/2)
        rest=m.qaxis([1,0,0],np.pi/3)
        out=m.retarget_world_rotation(rest,m.qmul(q,rest),[0,0,0,1])
        np.testing.assert_allclose(m.qmatrix(out),m.qmatrix(q),atol=1e-6)

    def test_pelvis_translation_respects_rotated_parent_axes(self):
        source_rest=np.eye(4);source_animated=np.eye(4);source_animated[:3,3]=[.04,.02,-.03]
        target_rest=np.eye(4);target_rest[:3,3]=[.1,.95,-.04]
        parent=m.qmatrix(m.qaxis([1,0,0],-np.pi/2))
        local=m.retarget_world_translation(source_rest,source_animated,target_rest,parent,2)
        np.testing.assert_allclose((parent@np.r_[local,1])[:3],[.18,.99,-.10],atol=1e-7)
        root=m.retarget_world_translation(source_rest,source_animated,target_rest,parent,2,True)
        np.testing.assert_allclose((parent@np.r_[root,1])[:3],[.1,.99,-.04],atol=1e-7)

    def test_output_contract_and_measured_bind(self):
        root=Path(__file__).resolve().parents[2]
        manifest=m.json.loads((root/'game/assets/vendor/quaternius/import-manifest.json').read_text())
        self.assertEqual(manifest['clips'],['Idle','Walk','Run','Chop','Mine','Attack','Hit','Work','Hammer','Death'])
        self.assertEqual(manifest['joints'],65)
        self.assertAlmostEqual(manifest['heightMetres'],1.75,places=5)
        self.assertGreater(manifest['headCollarOverlapMetres'],.01)
        self.assertLess(manifest['maxBindIdentityError'],1e-5)
        self.assertEqual([p['name']for p in manifest['parts'][:5]],['Model','ToolAxe','ToolPickaxe','ToolSword','ToolHammer'])
        self.assertEqual(len({p['name']for p in manifest['parts']}),len(manifest['parts']))
        for clip in manifest['motionChecks']:
            self.assertGreater(clip['maxHandTravelMetres'],.002,clip['name'])
            self.assertLess(clip['maxRootPlanarTravel'],1e-6)
        for value in manifest['outputs']:
            data=(root/'game'/value['path']).read_bytes()
            self.assertEqual(m.digest(data),value['sha256'])

    def test_actual_bind_matrices_pose_motion_and_metric_collar(self):
        root=Path(__file__).resolve().parents[2];folder=root/'game/assets/vendor/quaternius'
        a=m.Asset.load(folder/'OathmereAdultModular.gltf');d=a.doc;skin=d['skins'][0];world,_=m.worlds(d)
        inverse=[np.array(x).reshape(4,4,order='F')for x in a.read(skin['inverseBindMatrices'])]
        for node,ib in zip(skin['joints'],inverse):np.testing.assert_allclose(np.array(world[node]).reshape(4,4,order='F')@ib,np.eye(4),atol=2e-6)
        manifest=m.json.loads((folder/'import-manifest.json').read_text());parts={p['name']:p for p in manifest['parts']};primitives=d['meshes'][0]['primitives']
        head=np.array(a.read(primitives[parts['Model']['index']]['attributes']['POSITION']));body=np.array(a.read(primitives[parts['MalePeasantBody']['index']]['attributes']['POSITION']));feet=np.array(a.read(primitives[parts['MalePeasantFeet']['index']]['attributes']['POSITION']))
        self.assertGreater(body[:,1].max()-head[:,1].min(),.02)
        self.assertAlmostEqual((head[:,1].max()-feet[:,1].min())*manifest['prefabScale'],1.75,places=5)
        motion_signatures=set()
        for clip in d['animations']:
            duration=max(a.read(s['input'])[-1][0]for s in clip['samplers']);poses=[m.sample(a,clip,t*duration)for t in [0,.25,.5,.75,1]]
            hand=np.array([p['hand_r'][:3,3]for p in poses]);self.assertGreater(np.ptp(hand,axis=0).max(),.001)
            motion_signatures.add(tuple(np.round(hand.ravel(),4)))
            # Root motion is locked in world XZ, not in a rotated parent's
            # local axes. Pelvis weight shifts remain part of the authored pose.
            root_positions=np.array([p['root'][:3,3]for p in poses])
            np.testing.assert_allclose(root_positions[:,[0,2]],np.tile(root_positions[0,[0,2]],(len(poses),1)),atol=1e-7)
            if clip['name']=='Idle':
                source=m.Asset.load(m.find(root/'third_party/quaternius/source','UAL1_Standard.glb'))
                original=next(c for c in source.doc['animations']if c['name']=='Idle_Loop')
                source_pose=[m.sample(source,original,t*duration)for t in [0,.25,.5,.75,1]]
                source_rig=m.rig(source);target_rig=m.rig(a)
                scale=target_rig[1][1][1,3]/abs(source_rig[1][1][1,3])
                expected=np.array([p['pelvis'][:3,3]for p in source_pose])*scale
                actual=np.array([p['pelvis'][:3,3]for p in poses])
                np.testing.assert_allclose(actual-actual[0],expected-expected[0],atol=3e-4)
            # Actual FK skinning of a head vertex remains finite and bounded in
            # every action, catching wrongly addressed joints or inverse binds.
            primitive=primitives[0];joints=a.read(primitive['attributes']['JOINTS_0']);weights=a.read(primitive['attributes']['WEIGHTS_0']);position=np.r_[head[0],1]
            for pose in poses:
                value=sum(weights[0][k]*(pose[d['nodes'][skin['joints'][joints[0][k]]]['name']]@inverse[joints[0][k]]@position)for k in range(4))
                self.assertTrue(np.isfinite(value).all());self.assertLess(np.linalg.norm(value[:3]),4)
        self.assertEqual(len(motion_signatures),10,'skill clips must remain distinct motions')

    def test_corrupt_sources_fail_before_import(self):
        with tempfile.TemporaryDirectory()as temporary:
            folder=Path(temporary);(folder/'part.bin').write_bytes(b'changed')
            m.write_json(folder/'source-manifest.json',{'files':[{'path':'part.bin','sha256':m.digest(b'original')}]})
            with self.assertRaisesRegex(ValueError,'SHA256'):m.stage(folder,folder/'out')

    def test_both_collars_overlap_and_eyes_follow_the_head(self):
        root=Path(__file__).resolve().parents[2];folder=root/'game/assets/vendor/quaternius'
        a=m.Asset.load(folder/'OathmereAdultModular.gltf');report=m.json.loads((folder/'import-manifest.json').read_text())
        parts={p['name']:p for p in report['parts']};names=[a.doc['nodes'][j]['name']for j in a.doc['skins'][0]['joints']]
        def primitive(name):return a.doc['meshes'][0]['primitives'][parts[name]['index']]
        for sex,head_name in [('Male','Model'),('Female','FemaleHead')]:
            head=np.array(a.read(primitive(head_name)['attributes']['POSITION']));body=np.array(a.read(primitive(sex+'PeasantBody')['attributes']['POSITION']))
            overlap=(body[:,1].max()-head[:,1].min())*report['prefabScale']
            self.assertGreater(overlap,.02,sex+' anatomical neck must overlap its actual shirt neckline')
            eyes=primitive(sex+'Eyes');pos=np.array(a.read(eyes['attributes']['POSITION']));joints=np.array(a.read(eyes['attributes']['JOINTS_0']));weights=np.array(a.read(eyes['attributes']['WEIGHTS_0']))
            self.assertTrue(np.isfinite(pos).all());self.assertGreater(len(pos),100)
            np.testing.assert_allclose(np.sum(weights*(joints==names.index('Head')),axis=1),1,atol=1e-5)
            self.assertTrue(np.all(pos.min(axis=0)>=head.min(axis=0)-1e-4));self.assertTrue(np.all(pos.max(axis=0)<=head.max(axis=0)+1e-4))
            print(sex,'collar overlap metres',round(overlap,6),'eyes rigidly weighted to Head')

    def test_offline_reproduction(self):
        root=Path(__file__).resolve().parents[2]
        with tempfile.TemporaryDirectory()as temporary:
            out=Path(temporary)/'game';r=m.import_assets(root/'third_party/quaternius/source',out)
            current=m.json.loads((root/'game/assets/vendor/quaternius/import-manifest.json').read_text())
            self.assertEqual(r,current)
            for entry in r['outputs']:self.assertEqual((out/entry['path']).read_bytes(),(root/'game'/entry['path']).read_bytes())

if __name__=='__main__':unittest.main()
