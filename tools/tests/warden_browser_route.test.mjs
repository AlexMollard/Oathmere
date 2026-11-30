import test from 'node:test';
import assert from 'node:assert/strict';
import {readFile} from 'node:fs/promises';
import path from 'node:path';
import {wardenBreadStock,wardenDodgePoint,assertWardenDodge,assertWardenBodyWindup} from '../adventure_browser_route.mjs';

test('preparation reserves two combat loaves plus actual pre-healing, without invented currency',()=>{
 assert.equal(wardenBreadStock(100),2);assert.equal(wardenBreadStock(90),3);assert.equal(wardenBreadStock(50),4);
 for(const hp of [0,101,NaN])assert.throws(()=>wardenBreadStock(hp));
});
const sample=(tick,hp,x=3,phase='windup')=>({tick,hp,x,z:0,attack:{kind:'slam',phase,sequence:1,startTick:10,impactTick:34,recoveryEndTick:54,x:0,z:0,radius:1.8}});
test('ordinary dodge proves fixed warning deadlines, actual out-of-area position and unchanged impact health',()=>{
 const samples=[sample(10,76,0),sample(20,76,2.1),sample(33,76),sample(34,76,3,'recovery')];
 const receipt=assertWardenDodge(samples,1);assert.equal(receipt.damageAvoided,18);assert.equal(receipt.impactTick,34);
 const inside=structuredClone(samples);inside.at(-1).x=1.8;assert.throws(()=>assertWardenDodge(inside,1),/outside/);
 const hit=structuredClone(samples);hit.at(-1).hp=58;assert.throws(()=>assertWardenDodge(hit,1),/unchanged/);
 const dragged=structuredClone(samples);dragged[1].attack.x=1;assert.throws(()=>assertWardenDodge(dragged,1),/fixed/);
 const early=structuredClone(samples);early[0].attack.impactTick=33;assert.throws(()=>assertWardenDodge(early,1),/24/);
});
test('late Warden body image stays in the same pre-impact windup after dodge input',async()=>{
 const attack=sample(10,76).attack;assert.doesNotThrow(()=>assertWardenBodyWindup(sample(26,76),attack));
 for(const receipt of [sample(25,76),sample(34,76,3,'recovery'),{...sample(27,76),attack:{...attack,sequence:2}}])assert.throws(()=>assertWardenBodyWindup(receipt,attack));
 const source=await readFile(new URL('../adventure_browser_route.mjs',import.meta.url),'utf8');
 assert.ok(source.indexOf('result.dodgeInput=await api.dodge')<source.indexOf("await photo('windup-body'"));
 assert.match(source,/attack\.startTick\+16/);
});
test('dodge planner reserves a short walkable escape that still permits a recovery contact',()=>{
 const world={bounds:{minX:-10,minZ:-10},warden:{x:0,z:0}},navigation={step:.5,walkable:()=>true,center:([x,z])=>[-10+(x+.5)*.5,-10+(z+.5)*.5],route:(_from,to)=>[to]};
 for(const actor of [{x:-1.5,z:0},{x:1.5,z:0},{x:0,z:-1.5},{x:0,z:1.5}]){
  const attack={...actor,radius:1.8},plan=wardenDodgePoint(world,navigation,actor,attack);
  assert.ok(plan.outside>=1.95);assert.ok(plan.reach<=1.55);assert.ok(plan.distance<=2.6);
 }
 assert.throws(()=>wardenDodgePoint(world,{...navigation,walkable:()=>false},{x:-1.5,z:0},{x:-1.5,z:0,radius:1.8}),/walkable dodge/);
 assert.throws(()=>wardenDodgePoint(world,{...navigation,route:()=>{throw new Error('No walkable approach: disconnected');}},{x:-1.5,z:0},{x:-1.5,z:0,radius:1.8}),/walkable dodge/);
});
test('authored Warden approach has a reachable escape using the existing obstacle-aware planner',async()=>{
 const source=await readFile(new URL('../qualify_browser.mjs',import.meta.url),'utf8'),world=JSON.parse(await readFile(new URL('../../game/assets/world/world.json',import.meta.url),'utf8'));
 const definition=source.slice(source.indexOf('function qualificationNavigation(world){'),source.indexOf('const navigation=qualificationNavigation(world);'));
 const navigation=Function(definition+';return qualificationNavigation;')()(world),approach=navigation.route([world.guide.x,world.guide.z],[world.warden.x,world.warden.z],1.6).at(-1);
 const actor={x:approach[0],z:approach[1]},plan=wardenDodgePoint(world,navigation,actor,{...actor,radius:1.8});
 assert.ok(plan.outside>=1.95&&plan.reach<=1.55&&plan.distance<=2.6);
});
test('Warden qualification remains ordinary and explicitly observes warning/dodge/opening',async()=>{
 const source=await readFile(new URL('../adventure_browser_route.mjs',import.meta.url),'utf8');
 assert.match(source,/wardenBreadStock/);assert.match(source,/api\.dodge/);assert.match(source,/api\.attackNow/);
 assert.match(source,/combatObserver/);assert.match(source,/recoveryEndTick/);
 assert.doesNotMatch(source,/\.send\(|aetherTest|scene\.set|replenish\(/);
 const wrapper=await readFile(new URL('../qualify_ui_page.py',import.meta.url),'utf8'),browser=await readFile(new URL('../qualify_browser.mjs',import.meta.url),'utf8');
 assert.match(wrapper,/"adventure": "OATHMERE_ADVENTURE_ONLY"/);
 assert.match(browser,/dodge:wardenDodge,attackNow:wardenAttackNow/);
 const fast=browser.slice(browser.indexOf('async function immediateWorldInput('),browser.indexOf("const itemOrder="));
 assert.match(fast,/projectRelativeTarget/);assert.match(fast,/worldClickHudRects/);assert.match(fast,/await pixel/);assert.doesNotMatch(fast,/pause\(900\)|\.send\(/);
});

async function animationFixture({expireCanvas=false,expireAt=0,moveCanvas=false,progressTicks=2,totalTicks=40}={}){
 const source=await readFile(new URL('../adventure_browser_route.mjs',import.meta.url),'utf8'),definition=source.slice(source.indexOf('export async function captureAdventureAnimation('),source.indexOf('// The caller supplies ordinary browser input')).replace('export ','');
 let now=0;const captures=[],saved=[],published=[],actor={x:1,z:2,action:'gather'},client={wire:{state:{tick:10,action:{phase:'active',target:1,progressTicks,totalTicks}}}};
 const rect={x:12,y:36,width:1440,height:1000};
 client.page={locator:()=>({boundingBox:async()=>rect,evaluate:async()=>({w:2880,h:2000})}),screenshot:async options=>{captures.push(options);client.wire.state.tick++;client.wire.state.action.progressTicks++;if(expireCanvas&&options.type==='jpeg'||captures.length===expireAt){actor.action='idle';client.wire.state.action.phase='idle';}if(moveCanvas&&options.type==='jpeg')actor.x+=.1;return Buffer.from('recorded pixels');},evaluate:async()=>23};
 const capture=Function('assert','path','writeFile','Date',definition+';return captureAdventureAnimation;')(assert,path,async(file,content)=>saved.push({file,content:JSON.parse(content)}),{now:()=>now});
 const api={own:()=>actor,pause:async ms=>{now+=ms;const elapsed=Math.max(1,Math.round(ms/50));client.wire.state.tick+=elapsed;client.wire.state.action.progressTicks+=elapsed;},screenshot:path.join('recorded','adventure.png'),record:()=>{},animationEvidence:evidence=>published.push(evidence)};
 return {capture,client,api,actor,captures,saved,published,rect};
}
test('adventure active canvas JPEG keeps real work HUD dimensions and two stationary PNG pixel proof frames',async()=>{
 for(const [label,action,target] of [['Chop-tree','gather',1],['Mine-ore','gather',2],['Work-smelt','interact',601],['Hammer-anvil','interact',602]]){
  const fixture=await animationFixture({totalTicks:action==='gather'?20:40});fixture.actor.action=action;fixture.client.wire.state.action.target=target;
  const evidence=await fixture.capture(fixture.client,fixture.api,label,action,target);
  assert.equal(fixture.captures.length,3);const jpeg=fixture.captures.find(capture=>capture.type==='jpeg');
  assert.ok(jpeg);assert.equal(jpeg.scale,'css');assert.equal(jpeg.quality,78);assert.deepEqual(jpeg.clip,fixture.rect);assert.match(jpeg.path,/-canvas\.jpg$/);
  assert.equal(fixture.captures.filter(capture=>capture.path.endsWith('.png')).length,2);assert.equal(evidence.changedPixels,23);
  assert.deepEqual(evidence.canvas.backing,{width:2880,height:2000});assert.deepEqual(evidence.canvas.css,fixture.rect);
  for(const receipt of [evidence.canvas,...evidence.frames]){
   assert.equal(receipt.before.activity.phase,'active');assert.equal(receipt.after.activity.phase,'active');assert.equal(receipt.before.activity.target,target);assert.equal(receipt.after.activity.target,target);
   assert.ok(receipt.after.tick>receipt.before.tick);assert.equal(receipt.before.x,receipt.after.x);assert.equal(receipt.before.z,receipt.after.z);
   assert.ok(receipt.before.activity.progressTicks>=8&&receipt.after.activity.progressTicks>=8,'No image is accepted inside the three-tick presentation buffer and initial work blend');
  }
  assert.equal(evidence.status,'passed');assert.equal(fixture.published.length,1);assert.equal(fixture.saved.at(-1).content.status,'passed');
 }
});
test('adventure active canvas refuses a late current-cycle window without waiting for a different charge',async()=>{
 const fixture=await animationFixture({progressTicks:18,totalTicks:20});
 await assert.rejects(()=>fixture.capture(fixture.client,fixture.api,'Mine-ore','gather',1),/window/);
 assert.equal(fixture.captures.length,0);assert.equal(fixture.published.length,0);
});
test('adventure active canvas expiration fails with before/after receipts and cannot publish a pixel proof',async()=>{
 const fixture=await animationFixture({expireCanvas:true});
 await assert.rejects(()=>fixture.capture(fixture.client,fixture.api,'Work-smelt','gather',1),/active/);
 assert.equal(fixture.published.length,0);assert.equal(fixture.captures.length,1);
 const evidence=fixture.saved.at(-1).content;assert.equal(evidence.status,'failed');assert.equal(evidence.canvas.before.activity.phase,'active');assert.equal(evidence.canvas.after.activity.phase,'idle');
 const moved=await animationFixture({moveCanvas:true});await assert.rejects(()=>moved.capture(moved.client,moved.api,'Chop-tree','gather',1),/stationary/);assert.equal(moved.published.length,0);assert.ok(moved.saved.at(-1).content.canvas.after.x>moved.saved.at(-1).content.canvas.before.x);
 const ended=await animationFixture({expireAt:3});await assert.rejects(()=>ended.capture(ended.client,ended.api,'Mine-ore','gather',1),/active/);assert.equal(ended.published.length,0);assert.equal(ended.saved.at(-1).content.frames.at(-1).after.activity.phase,'idle');
});
