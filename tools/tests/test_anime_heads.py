"""Drawn heads and hairstyles stay wearable on both bodies."""
import json
from pathlib import Path
import sys
import unittest
import numpy as np
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
import anime_heads as h
import import_modular_characters as m

class AnimeHeadTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        folder=m.ROOT/'game/assets/vendor/quaternius'
        cls.asset=m.Asset.load(folder/'OathmereAdultModular.gltf');cls.manifest=json.loads((folder/'import-manifest.json').read_text())
        world,_=m.worlds(cls.asset.doc);nodes=[cls.asset.doc['nodes'][i] for i in cls.asset.doc['skins'][0]['joints']]
        cls.names=[n['name'] for n in nodes];cls.world=[m.mat(world[i]) for i in cls.asset.doc['skins'][0]['joints']]

    def test_every_saved_hair_choice_exists_for_both_bodies(self):
        for body in (0,1):
            self.assertEqual(sorted(p['hair'] for p in self.manifest['parts'] if p['bodyType']==body and p['hair'] is not None),[0,1,2,3,4,5])

    def test_heads_and_hair_are_finite_bound_and_fit_the_skull(self):
        crown=self.world[self.names.index('Head')][:3,3]
        for body in (0,1):
            skin=np.array(h.head_part(body,'skin',self.names,self.world)['POSITION'])-crown
            for index,style in enumerate(h.STYLES):
                with self.subTest(body=body,style=style):
                    g=h.hair_part(index,body,self.names,self.world);P=np.array(g['POSITION'])-crown;W=np.array(g['WEIGHTS_0'])
                    self.assertTrue(np.isfinite(P).all());np.testing.assert_allclose(W.sum(1),1,atol=1e-9);self.assertGreaterEqual(W.min(),0)
                    self.assertLess(max(g['indices']),len(P));self.assertGreater(P[:,1].max(),skin[:,1].max())
                    self.assertLess(P[:,1].max(),.29,'The source hair accessories must stay out')

    def test_slimming_keeps_joints_hands_and_feet_exact(self):
        J=self.names.index
        for limb,end in (('lowerarm_l','hand_l'),('calf_r','foot_r')):
            tip=self.world[J(end)][:3,3]+[.03,.02,.01]
            for joint in (end,limb):
                g={'POSITION':[tip.tolist()],'JOINTS_0':[[J(joint),0,0,0]],'WEIGHTS_0':[[1,0,0,0]]}
                if joint==end:np.testing.assert_allclose(h.slim(g,0,self.names,self.world)['POSITION'][0],tip,atol=1e-9)
        a,b=(self.world[J(n)][:3,3] for n in ('thigh_l','calf_l'));middle=(a+b)/2
        g=h.slim({'POSITION':[middle.tolist()],'JOINTS_0':[[J('thigh_l'),0,0,0]],'WEIGHTS_0':[[1,0,0,0]]},0,self.names,self.world)
        np.testing.assert_allclose(g['POSITION'][0],middle,atol=1e-9)

if __name__=='__main__':unittest.main()
