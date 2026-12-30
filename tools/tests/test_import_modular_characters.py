"""Independent FK, modularity and source-integrity checks for adult avatars."""
import sys
from pathlib import Path
import unittest
import unittest.mock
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
        self.assertLess(abs(grip[0,1]),.1);self.assertLess(grip[1,0],-.9,'the cutting edge must face away from the elbow')
        self.assertTrue(-.06<grip[0,3]<-.015 and .075<grip[1,3]<.12,'grip belongs inside this articulated palm')
        drawn=m.character_gear.tools(['hand_r']);manifest=m.json.loads((m.ROOT/'game/assets/vendor/quaternius/import-manifest.json').read_text())
        for index,name in [(p['index'],p['name'][4:]) for p in manifest['parts'] if p['name'].startswith('Tool')]:
            with self.subTest(tool=name):
                positions=np.array(drawn[name].geometry()['POSITION'])
                target=a.doc['meshes'][0]['primitives'][index]['attributes'];actual=np.array(a.read(target['POSITION']))
                expected=(m.mat(self.bind[self.nodes['hand_r']])@grip@np.c_[positions,np.ones(len(positions))].T).T[:,:3]
                weights=np.array(a.read(target['WEIGHTS_0']));joints=np.array(a.read(target['JOINTS_0']))
                body=len(expected);self.assertEqual(len(actual)>body,name=='BowDrawn','only the drawn bow adds a string and an arrow after its body')
                np.testing.assert_allclose(actual[:body],expected,atol=1e-6)
                self.assertTrue(np.all(weights[:,0]==1) and np.all(weights[:,1:]==0))
                skin=a.doc['skins'][0]['joints'];self.assertTrue(np.all(joints[:body,0]==skin.index(self.nodes['hand_r'])));self.assertTrue(np.all(np.isin(joints[body:,0],[skin.index(self.nodes[hand]) for hand in ('hand_r','hand_l')])))

    def test_missing_kaykit_fingers_reuse_authored_closed_grip(self):
        a=self.asset;reference=m.sample(a,self.clips['Idle'],0);_,parents=m.worlds(a.doc)
        for label in ('Chop','Mine','Work','Hammer','Fish','Kindle'):
            for time in (0,.25,.5,.75):
                pose=m.sample(a,self.clips[label],time)
                for name,node in self.nodes.items():
                    if not name.startswith(m.FINGER_PREFIXES):continue
                    parent=a.doc['nodes'][parents[node]]['name']
                    np.testing.assert_allclose(np.linalg.inv(pose[parent])@pose[name],np.linalg.inv(reference[parent])@reference[name],atol=1e-6,err_msg=label+'/'+name)

    def test_appended_unarmed_attack_is_authored_punch_with_finite_skin_and_locked_root(self):
        a=self.asset;self.assertEqual(list(self.clips),['Idle','Walk','Run','Chop','Mine','Attack','Hit','Work','Hammer','Death','UnarmedAttack','Fish','Shoot','Kindle'])
        clip=self.clips['UnarmedAttack'];self.assertEqual(clip['extras']['sourceClip'],'Punch_Cross')
        duration=max(a.read(s['input'])[-1][0]for s in clip['samplers']);self.assertAlmostEqual(duration,1,places=6)
        source=m.Asset.load(m.find(m.ROOT/'third_party/quaternius/source','UAL1_Standard.glb'))
        proof=m.Document();proof.doc['nodes']=m.copy.deepcopy(a.doc['nodes']);proof.doc['skins']=m.copy.deepcopy(a.doc['skins']);proof.doc['scenes']=m.copy.deepcopy(a.doc['scenes'])
        m.motion(proof,m.rig(a),source,'UnarmedAttack','Punch_Cross')
        expected=m.Asset(proof.doc,[proof.binary]);reference=proof.doc['animations'][0]
        # Independently regenerate the source's full authored channels, including
        # fingers. A closed Idle fallback must not replace the actual punch grip.
        for actual,wanted in zip(clip['channels'],reference['channels']):
            self.assertEqual(actual['target'],wanted['target'])
            aa=clip['samplers'][actual['sampler']];bb=reference['samplers'][wanted['sampler']]
            np.testing.assert_allclose(a.read(aa['output']),expected.read(bb['output']),atol=1e-6)
        inverse=[m.mat(v)for v in a.read(a.doc['skins'][0]['inverseBindMatrices'])]
        primitive=a.doc['meshes'][0]['primitives'][11];attrs=primitive['attributes']
        positions=np.c_[a.read(attrs['POSITION']),np.ones(a.doc['accessors'][attrs['POSITION']]['count'])]
        joints=np.array(a.read(attrs['JOINTS_0']),int);weights=np.array(a.read(attrs['WEIGHTS_0']))
        roots=[];knuckles=[]
        for time in np.linspace(0,duration,61):
            pose=m.sample(a,clip,float(time));roots.append(pose['root'][:3,3]);knuckles.append(pose['middle_03_r'][:3,3])
            palette=np.array([pose[a.doc['nodes'][n]['name']]@ib for n,ib in zip(a.doc['skins'][0]['joints'],inverse)])
            skin=sum(np.einsum('nij,nj->ni',palette[joints[:,i]],positions)*weights[:,i,None]for i in range(4))
            self.assertTrue(np.isfinite(skin).all());self.assertLess(np.abs(skin[:,:3]).max(),4)
        self.assertLess(np.ptp(np.array(roots)[:,[0,2]],axis=0).max(),1e-7)
        self.assertGreater(np.ptp(np.array(knuckles)[:,2]),.5,'Punch must drive the actual right fist forward')

    def test_appending_punch_preserves_existing_ten_clips_and_binary_payload(self):
        a=self.asset;document=m.Document();document.doc=m.copy.deepcopy(a.doc);document.binary=bytearray(a.buffers[0])
        document.doc['animations']=document.doc['animations'][:10]
        before=m.copy.deepcopy(document.doc);payload=bytes(document.binary)
        source=m.Asset.load(m.find(m.ROOT/'third_party/quaternius/source','UAL1_Standard.glb'))
        m.motion(document,m.rig(a),source,'UnarmedAttack','Punch_Cross')
        self.assertEqual(document.doc['animations'][:10],before['animations'])
        self.assertEqual(document.binary[:len(payload)],payload)
        for name in ('nodes','meshes','skins','materials','images','textures'):
            self.assertEqual(document.doc.get(name),before.get(name))
        self.assertEqual(len(document.doc['animations']),11)

    def swing(self,label,count=None):
        a=self.asset;clip=self.clips[label];duration=max(a.read(s['input'])[-1][0]for s in clip['samplers']);count=count or round(duration*120)
        return [m.sample(a,clip,float(t))for t in np.linspace(0,duration,count+1)]

    def test_both_hands_stay_on_the_haft_through_every_two_handed_job(self):
        reference=m.sample(self.asset,self.clips['Idle'],0);grips={side:m.anatomical_grip(reference,side)for side in ('l','r')};drawn=m.character_gear.tools(['hand_r'])
        for label,tool in (('Chop','Axe'),('Mine','Pickaxe'),('Fish','Rod')):
            butt=np.array(drawn[tool].geometry()['POSITION'])[:,1].min();previous=None;poses=self.swing(label,90)
            for pose in poses:
                held=pose['hand_r']@grips['r'];support=pose['hand_l']@grips['l'];local=(np.linalg.inv(held)@support[:,3])[:3]
                self.assertLess(np.linalg.norm(local[[0,2]]),.006,label+' support hand misses the haft')
                self.assertTrue(butt+.030<local[1]<-.115,label+' support hand needs its own bare haft')
                self.assertGreater(held[:3,1]@support[:3,1],.999,label+' support palm must wrap the haft')
                for side in ('l','r'):
                    for x,y in (('upperarm_','lowerarm_'),('lowerarm_','hand_')):self.assertAlmostEqual(np.linalg.norm(pose[x+side][:3,3]-pose[y+side][:3,3]),np.linalg.norm(reference[x+side][:3,3]-reference[y+side][:3,3]),places=5)
                elbow=pose['lowerarm_l'][:3,3]
                if previous is not None:self.assertLess(np.linalg.norm(elbow-previous),.12,label+' elbow flips')
                previous=elbow
            for name in ('hand_l','hand_r','spine_03','foot_l'):np.testing.assert_allclose(poses[0][name],poses[-1][name],atol=1e-6,err_msg=label+' loop seam')

    def test_the_cutting_edge_leads_and_lands_in_front_of_planted_feet(self):
        grip=m.anatomical_grip(m.sample(self.asset,self.clips['Idle'],0))
        for label,head in (('Chop',.40),('Mine',.485),('Hammer',.262)):
            poses=self.swing(label);frames=[p['hand_r']@grip for p in poses];heads=np.array([(f@[0,head,0,1])[:3]for f in frames]);step=np.diff(heads,axis=0);fast=int(np.argmax(np.linalg.norm(step,axis=1)))
            self.assertGreater(-frames[fast][:3,0]@m.work_motion.unit(step[fast]),.8,label+' must strike with its edge')
            strike=heads[np.argmax(heads[:,2])];self.assertGreater(strike[2],.50,label+' must reach forward');self.assertTrue(.75<strike[1]<1.15,label+' must land at working height');self.assertLess(abs(strike[0]),.20)
            for side in ('l','r'):self.assertLess(np.ptp([p['foot_'+side][:3,3]for p in poses],axis=0).max(),2e-3,label+' foot slides')

    def test_a_swing_out_of_reach_is_refused(self):
        a=self.asset;canonical=m.rig(a);reference=m.sample(a,self.clips['Idle'],0);grips={side:m.anatomical_grip(reference,side)for side in ('l','r')};spec=m.work_motion.CLIPS['Chop']
        with unittest.mock.patch.dict(spec,palm=((0,1.4,.9),)*3),self.assertRaisesRegex(ValueError,'too far'):m.authored(m.Document(),canonical,'Chop',grips,{}) if 0 else m.authored(self.copied(),canonical,'Chop',grips,{})

    def copied(self):
        value=m.Document();value.doc=m.copy.deepcopy(self.asset.doc);value.binary=bytearray(self.asset.buffers[0]);return value

    def test_tool_contact_follows_animated_hand_without_slipping(self):
        a=self.asset;reference=m.sample(a,self.clips['Idle'],0);grip=m.anatomical_grip(reference)
        skin=a.doc['skins'][0];inverse=[m.mat(v) for v in a.read(skin['inverseBindMatrices'])]
        tools=[]
        drawn=m.character_gear.tools(['hand_r'])
        for index,name in enumerate(('Axe','Pickaxe','Sword','Hammer'),1):
            original=np.array(drawn[name].geometry()['POSITION']);expected=(grip@np.c_[original,np.ones(len(original))].T).T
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

    def test_plate_clears_the_body_it_covers_and_both_builds_share_every_piece(self):
        a=self.asset;manifest=m.json.loads((m.ROOT/'game/assets/vendor/quaternius/import-manifest.json').read_text());parts={p['name']:p for p in manifest['parts']}
        def points(name):return np.array(a.read(a.doc['meshes'][0]['primitives'][parts[name]['index']]['attributes']['POSITION']))
        for sex in ('Male','Female'):
            with self.subTest(body=sex):
                for slot in ('Head','Body','Hands','Legs','Feet'):
                    part=parts[sex+'Plate'+slot];self.assertEqual((part['slot'],part['outfit'],part['colorRole']),(slot.lower(),'Plate','gear'))
                    self.assertTrue(np.isfinite(points(part['name'])).all());self.assertLess(part['triangles'],8000)
                # Seen from the front, the breastplate stands outside the shirt at the chest and the helm outside the skull.
                for plate,under,lo,hi in ((sex+'PlateBody',sex+'PeasantBody',1.25,1.38),(sex+'PlateHead','Model' if sex=='Male' else 'FemaleHead',1.78,1.80)):
                    p,q=points(plate),points(under);front=lambda x:x[(x[:,1]>lo)&(x[:,1]<hi)&(np.abs(x[:,0])<.06)][:,2].max();self.assertGreater(front(p),front(q)+.004,plate)
                self.assertGreater(points(sex+'PlateFeet')[:,1].min(),-.005,'plate must not reach below the sole')
        for sex in ('Male','Female'):self.assertTrue(0<parts[sex+'PlateShirt']['triangles']<parts[sex+'PeasantBody']['triangles']*.7,'cloth hidden by the breastplate must not be drawn')
        self.assertEqual({p['bodyType'] for n,p in parts.items() if n in ('Shield','Ward')},{None})
        for sheet in [*manifest['gearSheets'].values(),*manifest['colorways']['Hound']]:self.assertTrue((m.ROOT/'game/assets/vendor/quaternius'/sheet).is_file(),sheet)

    def test_fallback_does_not_replace_authored_finger_animation(self):
        source=m.ROOT/'third_party/quaternius/source'
        male=m.Asset.load(m.find(source,'Male_Peasant.gltf'));canonical=m.rig(male)
        fallback={name:m.qmatrix(m.qaxis([1,0,0],1.1)) for name in canonical[0] if name.startswith(m.FINGER_PREFIXES)}
        for file,original in [('UAL1_Standard.glb','Sword_Attack'),('UAL2_Standard.glb','TreeChopping_Loop'),('UAL1_Standard.glb','Punch_Cross')]:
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
        self.assertEqual(manifest['clips'],['Idle','Walk','Run','Chop','Mine','Attack','Hit','Work','Hammer','Death','UnarmedAttack','Fish','Shoot','Kindle'])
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
        self.assertEqual(len(motion_signatures),14,'skill clips must remain distinct motions')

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
            # Publisher bake caches are consumers, not authored importer outputs.
            # Importing beside them must remain identical to a fresh source-only folder.
            caches=[out/'assets/vendor/quaternius'/('OathmereAdultModular'+extension) for extension in ('.mesh','.skel','.animset')]
            material=out/'assets/vendor/quaternius/materials/PreviousBake.material';material.parent.mkdir(exist_ok=True);caches.append(material)
            for path in caches:path.write_bytes(b'existing bake cache')
            self.assertEqual(m.import_assets(root/'third_party/quaternius/source',out),r)
            for path in caches:self.assertEqual(path.read_bytes(),b'existing bake cache')

if __name__=='__main__':unittest.main()
