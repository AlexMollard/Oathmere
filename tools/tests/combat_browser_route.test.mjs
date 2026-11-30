import test from 'node:test';
import assert from 'node:assert/strict';
import {readFile} from 'node:fs/promises';
import {CombatLedger,validateMelee,assertCycleImpacts,qualifyCombat,qualifyRecoveredRematch,qualifyTinyHud,worldClickHudRects,tinyWorldHudRects,assertCompactCanvas} from '../combat_browser_route.mjs';
import {prepareHudGeometry,hudGeometry} from '../hud_geometry.mjs';
import {cameraDragRequest,tinyHudGesture} from '../qualification_geometry.mjs';

const idle=()=>({phase:'idle',target:0,sequence:0,startTick:0,impactTick:0,recoveryEndTick:0,outcome:'none',damage:0,style:'body'});
const cycle=(phase='windup',outcome='none',damage=0)=>({phase,target:201,sequence:10,startTick:10,impactTick:19,recoveryEndTick:42,outcome,damage,style:'sword'});
function packet(tick,melee=idle(),hp=30){return {v:1,type:'state',tick,you:1000,players:[{id:1000,x:0,z:0,hp:100,xp:0,action:'attack',melee,lastDeathTick:0,inventory:[],equipment:[]}],enemies:[{id:201,hp,maxHp:30,alive:hp>0,melee:idle()}],skills:{combat:0}};}

test('exact authoritative melee schema rejects old metadata and malformed timing',()=>{
 assert.throws(()=>validateMelee(undefined),/authoritative melee/);
 assert.deepEqual(validateMelee(idle()),idle());
 assert.deepEqual(validateMelee(cycle()),cycle());
 for(const bad of [{...cycle(),impactTick:10},{...cycle(),sequence:11},{...cycle(),recoveryEndTick:999},{...cycle(),damage:6},{...cycle('recovery','hit',6),damage:0},{...cycle(),target:-1},{...cycle(),extra:true}])assert.throws(()=>validateMelee(bad));
 assert.doesNotThrow(()=>validateMelee(cycle('idle','cancelled')));
});

test('bounded ledger observes every receiving packet and records privacy/schema failures',()=>{
 const ledger=new CombatLedger({maximum:3,target:201});
 for(let tick=1;tick<=5;tick++)ledger.observe(packet(tick));
 assert.equal(ledger.samples.length,3);assert.equal(ledger.samples[0].tick,3);assert.equal(ledger.dropped,2);
 const old=packet(6);delete old.players[0].melee;ledger.observe(old);assert.match(ledger.errors.at(-1),/authoritative melee/);
 const leaked=packet(7);leaked.players.push({id:1001,hp:100,x:0,z:0,action:'idle',melee:idle(),lastDeathTick:0,inventory:[]});ledger.observe(leaked);
 assert.match(ledger.errors.at(-1),/private/);
});

test('cycle validation proves one contact at deadline and rejects early/duplicated damage',()=>{
 const ledger=new CombatLedger({target:201});
 for(let tick=10;tick<=22;tick++)ledger.observe(packet(tick,tick<19?cycle():cycle('recovery','hit',6),tick<19?30:24));
 const receipt=assertCycleImpacts(ledger.samples,1000,201,10,{damage:6});
 assert.equal(receipt.impactTick,19);assert.equal(receipt.hpBefore,30);assert.equal(receipt.hpAfter,24);
 const early=structuredClone(ledger.samples);early.find(s=>s.tick===18).enemies[0].hp=24;
 assert.throws(()=>assertCycleImpacts(early,1000,201,10,{damage:6}),/before impact/);
 const doubled=structuredClone(ledger.samples);doubled.find(s=>s.tick===20).enemies[0].hp=18;
 assert.throws(()=>assertCycleImpacts(doubled,1000,201,10,{damage:6}),/one impact/);
});

function rematchFixture({die=false,repeatReward=false}={}){
 const state=packet(100),actor=state.players[0],enemy=state.enemies[0],calls=[],result={};
 Object.assign(actor,{hp:100,xp:30,lastDeathTick:90,action:'idle',inventory:[{item:'coin',count:2}]});Object.assign(enemy,{hp:10,alive:true});state.skills.combat=30;
 const client={wire:{state,commandPackets:[]}},push=packet=>client.wire.commandPackets.push(packet);let fighting=false,killedAt=0;
 const api={world:{slime:{id:201,x:7,z:8}},own:()=>actor,count:(_,item)=>actor.inventory.find(value=>value.item===item)?.count??0,result,
  openBackpack:async()=>calls.push('bag'),closePanels:async()=>calls.push('world'),equip:async(_,item)=>{calls.push('equip:'+item);actor.equipment=[{slot:'weapon',item}];push({type:'equip',item});},
  atlasApproach:async()=>{calls.push('atlas');push({type:'move',x:6,z:8});},click:async(_,x,y,z)=>{calls.push('click');assert.deepEqual([x,y,z],[7,.5,8]);actor.action='attack';fighting=true;push({type:'attack',target:201});},
  stop:async()=>{calls.push('stop');actor.action='idle';push({type:'stop'});},
  until:async predicate=>{for(let i=0;i<100;i++){if(predicate())return;state.tick++;if(fighting&&!killedAt){if(die){actor.lastDeathTick++;actor.action='idle';fighting=false;}else{enemy.hp=0;enemy.alive=false;actor.hp=84;actor.xp+=30;actor.inventory[0].count+=2;state.skills.combat+=30;killedAt=state.tick;}}else if(repeatReward&&killedAt&&state.tick===killedAt+1)actor.inventory[0].count+=2;}assert.fail('Bounded rematch fixture did not complete');}};
 return {client,api,calls,result,actor};
}
test('recovered rematch uses ordinary reequip Atlas attack and separate one-time rewards',async()=>{
 const fixture=rematchFixture();await qualifyRecoveredRematch(fixture.client,fixture.api);
 assert.deepEqual(fixture.calls,['bag','equip:bronze_sword','world','atlas','click','stop']);
 assert.equal(fixture.result.status,'passed');assert.equal(fixture.result.before.hp,100);assert.equal(fixture.result.before.xp,30);
 assert.deepEqual(fixture.result.reward,{coins:2,xp:30,combatXp:30});assert.equal(fixture.result.after.lastDeathTick,90);assert.equal(fixture.result.after.hp,84);
 assert.ok(fixture.result.packets.every(packet=>['move','equip','attack','stop'].includes(packet.type)));
});
test('recovered rematch preserves failure and stops on another death or duplicate reward',async()=>{
 for(const options of [{die:true},{repeatReward:true}]){
  const fixture=rematchFixture(options);await assert.rejects(()=>qualifyRecoveredRematch(fixture.client,fixture.api));
  assert.equal(fixture.result.status,'failed');assert.equal(fixture.actor.action,'idle');assert.ok(fixture.result.error);
 }
 const source=await readFile(new URL('../combat_browser_route.mjs',import.meta.url),'utf8');
 assert.ok(source.indexOf("await fastCapture('death-recovery-compact'")<source.indexOf('await qualifyRecoveredRematch(client,'),'Measured death receipt precedes ordinary cleanup/rematch');
 const complete=source.indexOf("await fastCapture('recovery-rematch-complete',{full:true})");
 assert.ok(complete>source.indexOf('await qualifyRecoveredRematch(client,')&&complete<source.indexOf('result.checks.recoveryReturnToPlay=true'),'Actual full-canvas completion capture follows the awaited rematch reward observation without adding gameplay input');
});

test('old package fails closed before gameplay and observer is restored',async()=>{
 const state=packet(1);delete state.players[0].melee;
 let inputs=0;const previous=()=>{};const client={wire:{state,commandPackets:[],combatObserver:previous}};
 const result={};await assert.rejects(qualifyCombat(client,{world:{slime:{id:201}},own:()=>state.players[0],count:()=>0,result,pixel:async()=>{inputs++;},hudLayout:async()=>({stop:[1,1]}),until:async predicate=>assert.ok(predicate())}),/authoritative melee/);
 assert.equal(result.status,'failed');assert.equal(inputs,0);assert.equal(client.wire.combatObserver,previous);
});

test('a normal input failure remains failed and restores the bounded receiving observer',async()=>{
 const state=packet(1),original=()=>{},client={wire:{state,commandPackets:[],combatObserver:original}};
 const inputs=[],geometry={tabs:{skills:[2,2],bag:[3,3]},detailClose:[4,4],stop:[1,1]};
 const result={};
 await assert.rejects(qualifyCombat(client,{
  world:{slime:{id:201}},own:()=>state.players[0],count:()=>0,result,atlasApproach:async()=>{},
  hudLayout:async()=>geometry,key:async()=>{},pause:async()=>{},
  pixel:async(_,x,y)=>{inputs.push([x,y]);if(x===1&&y===1)state.players[0].action='idle';},
  until:async predicate=>assert.ok(predicate()),
  equip:async()=>{throw new Error('ordinary equipment fixture rejected');}
 }),/ordinary equipment fixture rejected/);
 assert.equal(result.status,'failed');assert.equal(client.wire.combatObserver,original);
 assert.ok(inputs.some(point=>point[0]===1));assert.equal(result.ledger.maximum,6000);
 assert.equal(result.visualReview,'pending');
});

test('combat routing is exclusive and observes receiving wire without editing frozen camera helpers',async()=>{
 const source=await readFile(new URL('../qualify_browser.mjs',import.meta.url),'utf8');
 assert.match(source,/wire\.combatObserver\?\.\(packet\)/);
 assert.match(source,/OATHMERE_COMBAT_ONLY==='1'/);
 assert.equal((source.match(/OATHMERE_COMBAT_ONLY!=='1'/g)||[]).length,2);
 const wrapper=await readFile(new URL('../qualify_ui_page.py',import.meta.url),'utf8');
 assert.match(wrapper,/"combat": "OATHMERE_COMBAT_ONLY"/);
 const route=await readFile(new URL('../combat_browser_route.mjs',import.meta.url),'utf8');
 assert.doesNotMatch(route,/\.send\(|aetherTest|SendCommand|scene\.|fetch\(/);
});

test('closed compact backpack does not block the baseline world target, but visible HUD still does',()=>{
 const geometry={compact:true,sidebar:[392,-16,424,396],map:[640,16,176,212],region:[16,16,320,56],objectiveRect:[16,88,320,144],bottom:[16,206,344,246],activity:[0,0,0,0],tabRects:[[416,396,90,56],[514,396,90,56],[612,396,90,56],[710,396,90,56]]};
 const point=[463.25625218483145,253.7404089665245],contains=([x,y,w,h])=>point[0]>=x&&point[0]<=x+w&&point[1]>=y&&point[1]<=y+h;
 assert.ok(worldClickHudRects(geometry).some(contains),'Unknown visibility remains conservative');
 assert.ok(!worldClickHudRects(geometry,{backpackOpen:false}).some(contains),'Known ordinary Skills Close hides compact sidebar');
 assert.ok(worldClickHudRects(geometry,{backpackOpen:true}).some(contains),'Open compact backpack blocks that same point');
 assert.ok(worldClickHudRects({...geometry,compact:false},{backpackOpen:false}).some(contains),'Desktop backpack remains visible without drawer flag');
 assert.ok(worldClickHudRects(geometry,{backpackOpen:false}).some(([x,y,w,h])=>680>=x&&680<=x+w&&80>=y&&80<=y+h),'Visible minimap stays protected');
 assert.throws(()=>worldClickHudRects(geometry,{skillsOpen:true}),/modal/);
});

test('compact qualification measures actual backing, CSS and HUD sizes rather than page viewport',()=>{
 assert.throws(()=>assertCompactCanvas({backing:{width:832,height:468},css:{width:416,height:234},logical:{width:416,height:234},compact:true}),/at least 640/);
 const measured={backing:{width:1668,height:938},css:{width:834,height:469},logical:{width:834,height:469},compact:true};
 assert.equal(assertCompactCanvas(measured),measured);
 assert.throws(()=>assertCompactCanvas({...measured,logical:{width:639,height:469}}),/at least 640/);
 assert.throws(()=>assertCompactCanvas({...measured,compact:false}),/compact/);
});

test('selected compiled C# layout reports actual compact mode at renderer density',()=>{
 prepareHudGeometry();
 const tiny=hudGeometry({w:832,h:468,displayScale:2},'reference');
 const compact=hudGeometry({w:1668,h:938,displayScale:2},'reference');
 const desktop=hudGeometry({w:2748,h:1546,displayScale:2},'reference');
 assert.equal(tiny.compact,true);assert.equal(compact.compact,true);assert.equal(desktop.compact,false);
 assert.equal(compact.size.w/compact.scale,834);assert.equal(compact.size.h/compact.scale,469);
 for(const displayScale of [1,2]){
  const actual=hudGeometry({w:1280*displayScale,h:720*displayScale,displayScale},'reference').cameraOrbit;
  assert.ok(actual.pitchPerPhysicalPixel<0,'Actual selected game uses signed negative pitch');
  assert.deepEqual(cameraDragRequest(actual),[80*displayScale,40*displayScale]);
  assert.ok(cameraDragRequest(actual).every(Number.isFinite),'Actual C# contract never generates NaN pointer input');
 }
});

test('tiny UI route records416 canvas and verifies blocked camera gestures through ordinary ground input',async()=>{
 let viewport={width:1440,height:1000};const actor=packet(1).players[0],captures=[];
 const client={wire:{commandPackets:[]},page:{setViewportSize:async value=>{viewport=value;},viewportSize:()=>viewport,locator:()=>({boundingBox:async()=>({x:112,y:43,width:416,height:234}),evaluate:async()=>({width:832,height:468})}),screenshot:async options=>{captures.push(options);}}};
 const result={};
 await qualifyTinyHud(client,{own:()=>actor,key:async()=>{},pixel:async()=>{},pause:async()=>{},logs:'ignored',
  hudLayout:async()=>({scale:2,compact:true,size:{displayScale:2},tabs:{skills:[1,1]},detailClose:[2,2]}),tinyCameraChecks:async(target,receipt)=>{target.wire.commandPackets.push({type:'move',x:1,z:1});Object.assign(receipt,{status:'passed',checks:[{control:'Menu'},{control:'Stop'}]});},result});
 assert.equal(result.status,'passed');assert.equal(result.combatQualified,false);assert.equal(result.canvas.logical.width,416);
 assert.equal(captures.length,1);assert.match(captures[0].path,/tiny-world-hud/);
 assert.throws(()=>assertCompactCanvas(result.canvas),/at least 640/);
 assert.equal(client.wire.commandPackets.length,1);assert.equal(result.cameraControls.status,'passed');
 assert.equal(client.qualificationTrackHudVisibility,undefined);assert.equal(client.qualificationHudVisibility,undefined);
});
test('tiny blocked camera gestures remain inside actual compiled Menu and Stop at both densities',async()=>{
 for(const displayScale of [1,2]){
  const actual=hudGeometry({w:416*displayScale,h:234*displayScale,displayScale},'reference');
  for(const rect of [actual.sessionToggleRect,actual.controlRects[3]]){
   const gesture=tinyHudGesture(rect,actual.cameraOrbit.displayScale);
   for(const [x,y] of [gesture.start,gesture.end])assert.ok(x>rect[0]&&x<rect[0]+rect[2]&&y>rect[1]&&y<rect[1]+rect[3]);
   assert.ok((gesture.end[0]-gesture.start[0])*actual.cameraOrbit.yawPerPhysicalPixel>=9,'Leaking this real pointer gesture would materially rotate the independent ray');
  }
 }
 const source=await readFile(new URL('../qualify_browser.mjs',import.meta.url),'utf8'),tiny=source.slice(source.indexOf('async function tinyCameraChecks('),source.indexOf('async function buildingViews('));
 assert.match(tiny,/sessionToggleRect/);assert.match(tiny,/controlRects\?\.\[3\]/);assert.match(tiny,/await inputFrames\(client\)/);
 assert.ok(tiny.indexOf('receipt.downTicks=await inputFrames')<tiny.indexOf('await dragPointer(client,gesture.end)'));
 assert.match(tiny,/mouse\.wheel\(0,100\)/);assert.match(tiny,/projectRelativeTarget/);assert.match(tiny,/tinyWorldHudRects/);assert.match(tiny,/await ground\(client/);
 assert.equal((tiny.match(/key\(client,'Home'/g)||[]).length,1,'No reset may hide a leaked camera change before either independent ground oracle');
});
test('tiny ground guard excludes actual compiled Party and every live header control',()=>{
 for(const displayScale of [1,2]){
  const geometry=hudGeometry({w:416*displayScale,h:234*displayScale,displayScale},'reference'),rects=tinyWorldHudRects(geometry,{backpackOpen:false});
  assert.deepEqual(geometry.partyToggleRect.map(value=>value/displayScale),[208,162,84,24]);
  const inside=([x,y])=>rects.some(([left,top,width,height])=>x>=left&&x<=left+width&&y>=top&&y<=top+height);
  assert.ok(inside([239.39*displayScale,169.56*displayScale]),'Previously selected world point is the actual Party button');
  for(const rect of [geometry.partyToggleRect,geometry.sessionToggleRect,geometry.controlRects[3],geometry.chat.normal.panel])assert.ok(inside([rect[0]+rect[2]/2,rect[1]+rect[3]/2]));
 }
});

test('camera-only drag uses selected compiled density and never missing renderer-size density',async()=>{
 const oldSize={w:2748,h:1546};assert.ok(Number.isNaN(80*oldSize.displayScale),'Old invocation really produced NaN');
 for(const displayScale of [1,2]){
  const contract={displayScale,yawPerPhysicalPixel:.25/displayScale,pitchPerPhysicalPixel:-.2/displayScale};
  assert.deepEqual(cameraDragRequest(contract),[80*displayScale,40*displayScale]);
  assert.equal(cameraDragRequest(contract)[0]*contract.yawPerPhysicalPixel,20);
 }
 for(const bad of [{},{displayScale:NaN},{displayScale:0},{displayScale:2,yawPerPhysicalPixel:0,pitchPerPhysicalPixel:.2}])assert.throws(()=>cameraDragRequest(bad),/compiled camera/);
 const source=await readFile(new URL('../qualify_browser.mjs',import.meta.url),'utf8'),camera=source.slice(source.indexOf('async function cameraChecks('),source.indexOf('async function buildingViews('));
 assert.match(camera,/cameraDragRequest\(orbitContract\)/);assert.doesNotMatch(camera,/size\.displayScale/);
 assert.match(camera,/project|ground\(client,world\.spawn/);
 assert.match(source,/OATHMERE_CAMERA_ONLY==='1'/);assert.match(source,/OATHMERE_TINY_UI_ONLY==='1'/);
});
