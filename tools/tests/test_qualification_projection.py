"""Independent authored-height projection checks; no browser or live game."""
import bisect
import ast
import json
import math
from pathlib import Path
import subprocess
import unittest
from types import SimpleNamespace

ROOT=Path(__file__).resolve().parents[2]
CAMERA=dict(yaw=225,pitch=42,distance=18,fov=45)

def project(world,actor,target,size=None):
    script="import {projectRelativeTarget} from './tools/qualification_projection.mjs';let s='';for await(const c of process.stdin)s+=c;const a=JSON.parse(s);console.log(JSON.stringify(projectRelativeTarget(a.world,a.actor,a.target,a.camera,a.size)));"
    result=subprocess.run(['node','--input-type=module','-e',script],cwd=ROOT,input=json.dumps(dict(world=world,actor=actor,target=target,camera=CAMERA,size=size or dict(w=1374,h=773))),text=True,capture_output=True,check=True)
    return json.loads(result.stdout)

class QualificationProjectionTests(unittest.TestCase):
    def native_click(self,current,point,width=None,height=None):
        source=ast.parse((ROOT/'tools/qualify_native.py').read_text())
        functions=[node for node in source.body if isinstance(node,(ast.FunctionDef,ast.AsyncFunctionDef)) and node.name in ('dot','cross','click')]
        inputs=[];camera=dict(projection='perspective',position=[0,0,10],forward=[0,0,-1],fovDegrees=90)
        namespace=dict(math=math,state=lambda:current,call=lambda method:camera,args=SimpleNamespace(width=width,height=height),pixel=lambda position,button:inputs.append((position,button)))
        exec(compile(ast.Module(body=functions,type_ignores=[]),'actual-native-click','exec'),namespace)
        namespace['click'](point,'right');self.assertEqual(len(inputs),1);self.assertEqual(inputs[0][1],'right');return inputs[0][0]

    def test_actual_native_click_uses_physical_target_when_hud_units_differ_at_dpr1_and2(self):
        for width,height,hud_width,hud_height in ((1280,720,960,540),(2560,1440,1280,720),(2560,1421,1297.1147,720)):
            current=dict(ScreenWidth=width,ScreenHeight=height,HudWidth=hud_width,HudHeight=hud_height)
            with self.subTest(physical=(width,height)):
                self.assertEqual(self.native_click(current,[0,0,0]),[width/2,height/2])
                actual=self.native_click(current,[2,1,0]);expected=[width/2+height*.1,height/2-height*.05]
                for got,wanted in zip(actual,expected):self.assertAlmostEqual(got,wanted,places=8)

    def test_actual_native_click_explicit_size_is_physical_input_target_override(self):
        current=dict(ScreenWidth=2560,ScreenHeight=1421,HudWidth=1297.1147,HudHeight=720)
        actual=self.native_click(current,[2,1,0],1920,1080)
        for got,wanted in zip(actual,[1068,486]):self.assertAlmostEqual(got,wanted,places=8)

    def test_logged_hill_failure_is_exact_flat_oracle_error(self):
        world=json.loads((ROOT/'game/assets/world/world.json').read_text())
        result=project(world,dict(x=53.974236,z=6.0119815),[55.75,0,6.25])
        self.assertAlmostEqual(result['focus'][1],1.765021520912,places=9)
        self.assertAlmostEqual(result['target'][1],1.42836125,places=9)
        # Retain the failed oracle's original ray direction, but originate it at
        # the real elevated camera. Intersect a separately derived triangle plane.
        origin=result['position']; old=[44.515546581022335,12.844350914459449,-3.446707918977661]
        direction=[55.75-old[0],-old[1],6.25-old[2]]
        terrain=world['terrain']; xs,zs,h=terrain['xs'],terrain['zs'],terrain['heights']
        ix=bisect.bisect_right(xs,55.418262)-1;iz=bisect.bisect_right(zs,5.96367)-1
        a=h[iz*len(xs)+ix];b=h[(iz+1)*len(xs)+ix];c=h[(iz+1)*len(xs)+ix+1];d=h[iz*len(xs)+ix+1]
        width,depth=xs[ix+1]-xs[ix],zs[iz+1]-zs[iz]
        upper=(55.418262-xs[ix])/width<=(5.96367-zs[iz])/depth
        sx,sz=((c-b)/width,(b-a)/depth) if upper else ((d-a)/width,(c-d)/depth)
        distance=(a+sx*(origin[0]-xs[ix])+sz*(origin[2]-zs[iz])-origin[1])/(direction[1]-sx*direction[0]-sz*direction[2])
        hit=[origin[i]+direction[i]*distance for i in range(3)]
        self.assertLess(abs(hit[0]-55.418262),1e-6)
        self.assertLess(abs(hit[2]-5.96367),1e-6)
        self.assertGreater(abs(hit[0]-55.75),.3)
        self.assertNotEqual(result['screen'],[635.217578731118,369.43688501173017])
        # The corrected physical pixel independently unprojects through the
        # intended elevated target, rather than relaxing the existing .3m gate.
        yaw,pitch=math.radians(225),math.radians(42)
        right=[math.cos(yaw),0,-math.sin(yaw)];up=[-math.sin(yaw)*math.sin(pitch),math.cos(pitch),-math.cos(yaw)*math.sin(pitch)]
        tangent=math.tan(math.radians(22.5));screen=result['screen'];forward=result['forward']
        ray=[forward[i]+right[i]*(2*screen[0]/1374-1)*tangent*1374/773+up[i]*(1-2*screen[1]/773)*tangent for i in range(3)]
        expected=[55.75,1.42836125,6.25];travel=sum((expected[i]-origin[i])*forward[i] for i in range(3))
        for i in range(3):self.assertAlmostEqual(origin[i]+ray[i]*travel,expected[i],places=9)

    def test_flat_projection_remains_unchanged_and_offsets_are_relative(self):
        actor=dict(x=2,z=3);point=[4,1.5,5];size=dict(w=1280,h=720)
        result=project({},actor,point,size)
        yaw,pitch=math.radians(225),math.radians(42)
        forward=[-math.sin(yaw)*math.cos(pitch),-math.sin(pitch),-math.cos(yaw)*math.cos(pitch)]
        origin=[2-18*forward[0],.8-18*forward[1],3-18*forward[2]]
        delta=[point[i]-origin[i] for i in range(3)]
        right=[math.cos(yaw),0,-math.sin(yaw)];up=[-math.sin(yaw)*math.sin(pitch),math.cos(pitch),-math.cos(yaw)*math.sin(pitch)]
        dot=lambda v:sum(x*y for x,y in zip(v,delta));focal=720/(2*math.tan(math.radians(22.5)))
        expected=[640+dot(right)*focal/dot(forward),360-dot(up)*focal/dot(forward)]
        self.assertEqual(result['position'],origin)
        for actual,wanted in zip(result['screen'],expected):self.assertAlmostEqual(actual,wanted,places=10)
        elevated=dict(terrain=dict(xs=[-20,20],zs=[-20,20],heights=[3,3,3,3]))
        hill=project(elevated,actor,point,size)
        self.assertEqual(hill['target'][1],4.5)
        self.assertAlmostEqual(hill['focus'][1],3.8)
        self.assertEqual(hill['screen'],result['screen'])

    def test_exact_triangle_choice_edges_house_focus_and_camera_floor(self):
        world=dict(terrain=dict(xs=[-20,20],zs=[-20,20],heights=[0,0,0,8]),buildings=[dict(enterable=True,minX=-1,maxX=1,minZ=-1,maxZ=1)])
        inside=project(world,dict(x=0,z=0),[0,1,0])
        self.assertAlmostEqual(inside['focus'][1],4.84)
        self.assertEqual(inside['target'][1],5)
        upper=project(world,dict(x=0,z=0),[-10,0,10]);lower=project(world,dict(x=0,z=0),[10,0,-10])
        self.assertEqual(upper['target'][1],2)
        self.assertEqual(lower['target'][1],2)
        outside=project(world,dict(x=1,z=0),[0,0,0])
        self.assertAlmostEqual(outside['focus'][1],4.8)
        slope=dict(terrain=dict(xs=[-20,20],zs=[-20,20],heights=[80,0,0,-80]))
        clamped=project(slope,dict(x=0,z=0),[1,0,1])
        self.assertAlmostEqual(clamped['position'][1],-2*clamped['position'][0]-2*clamped['position'][2]+1)

if __name__=='__main__':unittest.main()
