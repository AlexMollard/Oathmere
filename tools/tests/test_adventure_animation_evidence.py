"""Deterministic checks for observational qualification, without a running app."""
import importlib.util
import subprocess
from pathlib import Path
from types import SimpleNamespace
import unittest

ROOT=Path(__file__).resolve().parents[2]


class AdventureAnimationEvidence(unittest.TestCase):
    def test_browser_active_canvas_and_stationary_pixel_receipts(self):
        result=subprocess.run(['node','--test','--test-name-pattern','adventure active canvas',str(ROOT/'tools/tests/warden_browser_route.test.mjs')],cwd=ROOT,text=True,capture_output=True,timeout=30)
        self.assertEqual(result.returncode,0,result.stdout+result.stderr)
        self.assertIn('# pass 3',result.stdout)

    def setUp(self):
        spec=importlib.util.spec_from_file_location('tools.adventure_evidence',ROOT/'tools/adventure_native_route.py')
        self.route=importlib.util.module_from_spec(spec);spec.loader.exec_module(self.route)
        self.clock=0
        def sleep(delta):self.clock+=delta
        self.route.time=SimpleNamespace(monotonic=lambda:self.clock,sleep=sleep)
        self.base={'AnimationPose':'Work','AnimationClip':7,'AnimationClipCount':10,'AnimationTime':.1,
                   'AnimationTransitions':1,'AnimationModelId':123,'CurrentAction':'interact','ActionPhase':'active',
                   'ActionTarget':601,'ActionProgressTicks':1,'ActionTotalTicks':40,'PlayerX':0,'PlayerZ':0,'ServerTick':1}

    def api(self,states):
        pending=iter(states);last=states[-1];records=[];report={}
        def state():
            nonlocal last
            last=next(pending,last);return last
        return {'state':state,'record':lambda label,data:records.append((label,data)),'report':report}

    def test_real_clip_clock_pair_records_bounded_observations(self):
        api=self.api([self.base,{**self.base,'AnimationTime':.2,'ServerTick':3}])
        result=self.route.capture_animation_pair(api,'Work','smelt','interact',601,timeout=.5)
        self.assertEqual(result['first']['AnimationTime'],.1)
        self.assertEqual(result['second']['AnimationTime'],.2)
        self.assertEqual(api['report']['adventureAnimation'],[result])
        self.assertLess(self.clock,.5)

    def test_frozen_clip_or_approach_or_wrong_target_cannot_pass(self):
        for changes in ({},{'ActionPhase':'approaching'},{'ActionTarget':602},{'AnimationClipCount':6},{'AnimationClip':0}):
            self.clock=0
            with self.subTest(changes=changes),self.assertRaises(AssertionError):
                self.route.capture_animation_pair(self.api([{**self.base,**changes}]),'Work','smelt','interact',601,timeout=.3)

    def test_run_uses_real_pose_clock_while_actual_position_advances(self):
        first={**self.base,'AnimationPose':'Run','AnimationClip':2,'CurrentAction':'walking','ActionPhase':'approaching'}
        second={**first,'AnimationTime':.2,'PlayerX':.4}
        result=self.route.capture_animation_pair(self.api([first,second]),'Run','run','walking',timeout=.5,moving=True)
        self.assertTrue(result['moving'])

    def test_stationary_run_pose_is_not_proof_of_actual_running(self):
        first={**self.base,'AnimationPose':'Run','AnimationClip':2,'CurrentAction':'walking','ActionPhase':'approaching'}
        second={**first,'AnimationTime':.2}
        with self.assertRaises(AssertionError):
            self.route.capture_animation_pair(self.api([first,second]),'Run','run','walking',timeout=.5,moving=True)


if __name__=='__main__':unittest.main()
