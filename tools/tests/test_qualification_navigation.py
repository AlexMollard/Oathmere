"""Exercise pure planner functions without opening a browser or launching a game."""
import ast
from collections import deque
import json
import math
from pathlib import Path
import subprocess
import unittest

ROOT=Path(__file__).resolve().parents[2]

def native_navigation(world):
    tree=ast.parse((ROOT/'tools/qualify_native.py').read_text())
    node=next(n for n in tree.body if isinstance(n,ast.FunctionDef) and n.name=='qualification_navigation')
    scope=dict(math=math,deque=deque)
    exec(compile(ast.Module(body=[node],type_ignores=[]),'navigation','exec'),scope)
    return scope['qualification_navigation'](world)

def browser_routes(world,requests):
    source=(ROOT/'tools/qualify_browser.mjs').read_text()
    source=source[source.index('function qualificationNavigation('):source.index('const navigation=qualificationNavigation(world);')]
    script=source+"\nconst {world,requests}=JSON.parse(require('fs').readFileSync(0,'utf8'));const nav=qualificationNavigation(world);console.log(JSON.stringify({step:nav.step,routes:requests.map(r=>nav.route(...r))}));"
    result=subprocess.run(['node','-e',script],input=json.dumps(dict(world=world,requests=requests)),text=True,capture_output=True,check=True)
    return json.loads(result.stdout)

class QualificationNavigationTests(unittest.TestCase):
    def test_actual_indoor_story_stations_and_parity(self):
        world=json.loads((ROOT/'game/assets/world/world.json').read_text())
        step,clear,center,route=native_navigation(world)
        self.assertEqual(step,.5)
        origin=[world['spawn']['x'],world['spawn']['z']]
        requests=[]
        for station_id in (601,602,603):
            station=next(s for s in world['stations'] if s['id']==station_id)
            target=[station['x'],station['z']]
            points=route(origin,target,2)
            self.assertTrue(points,station_id)
            self.assertLessEqual(math.dist(points[-1],target),2)
            house=next(b for b in world['buildings'] if b.get('enterable') and b['minX']<target[0]<b['maxX'] and b['minZ']<target[1]<b['maxZ'])
            self.assertTrue(house['minX']<points[-1][0]<house['maxX'] and house['minZ']<points[-1][1]<house['maxZ'],station_id)
            requests.append([origin,target,2])
        browser=browser_routes(world,requests)
        self.assertEqual(browser['step'],step)
        self.assertEqual(browser['routes'],[[list(p) for p in route(*request)] for request in requests])

    def test_doorway_all_facings_and_blocked_furniture(self):
        for facing in ('north','south','east','west'):
            world=dict(bounds=dict(minX=-8,maxX=8,minZ=-8,maxZ=8,cellSize=1),buildings=[dict(minX=-3,maxX=3,minZ=-3,maxZ=3,enterable=True,wallThickness=.25,doorWidth=1.4,facing=facing)],water=[],resources=[],scenery=[dict(minX=-.5,maxX=.5,minZ=-.5,maxZ=.5,blocksMovement=True)])
            _,clear,center,route=native_navigation(world)
            origin=dict(north=[0,5],south=[0,-5],east=[5,0],west=[-5,0])[facing]
            points=route(origin,[1.75,1.75],.4)
            self.assertTrue(points)
            self.assertFalse(clear((16,16)),'Furniture is blocked with actor clearance')
            self.assertEqual(browser_routes(world,[[origin,[1.75,1.75],.4]])['routes'][0],[list(p) for p in points])

if __name__=='__main__': unittest.main()
