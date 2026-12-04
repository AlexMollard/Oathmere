import test from 'node:test';
import assert from 'node:assert/strict';
import {prepareHudGeometry,hudGeometry,contextGeometry,partyGeometry} from '../hud_geometry.mjs';
import {contextRect,contextRowPoint,skillModalGeometry,gearWeaponPoint,sessionControls} from '../qualification_geometry.mjs';
import {qualifySkillsUi} from '../skills_browser_ui.mjs';
import {qualifyBackpackUi} from '../backpack_browser_ui.mjs';
import {qualifyBackpack} from '../backpack_browser_route.mjs';
import {qualifySkillsPanel} from '../skills_browser_route.mjs';
import {characterOrbitGesture} from '../character_browser_route.mjs';

prepareHudGeometry();
const sizes=[{w:1280,h:720,displayScale:1},{w:2560,h:1440,displayScale:2},{w:1148,h:646,displayScale:646/322.875}];
test('front-view physical orbit derives sensitivity from compiled selected game source across HUD densities',()=>{
 for(const size of [{w:1280,h:720,displayScale:1},{w:2560,h:1440,displayScale:2},{w:2748,h:1546,displayScale:2.000323467572376}]){
  const geometry=hudGeometry(size,'reference');assert.ok(Math.abs(geometry.cameraOrbit.yawPerPhysicalPixel-.25/size.displayScale)<.000001);
  assert.equal(geometry.cameraOrbit.normalizedToDisplayPoints,true);
  const gesture=characterOrbitGesture(size,geometry);assert.ok(Math.abs(gesture.end[0]-gesture.start[0]-720*size.displayScale)<.001);assert.equal(gesture.degrees,180);
 }
});
test('full backpack route addresses source-authored slots through real reorder checks',async()=>{
 for(const size of sizes){
  const layout=hudGeometry(size,'reference');
  const client={wire:{state:{bagSlots:['bronze_axe','bronze_pickaxe','bronze_sword',...Array(25).fill('')],skills:{},legacyXp:0},commandPackets:[]}};
  const player={inventory:{bronze_axe:1,bronze_pickaxe:1,bronze_sword:1},equipment:[],hp:100,xp:0};
  let source;
  const index=point=>layout.slotRects.findIndex((_,i)=>layout.slot(i).every((v,n)=>Math.abs(v-point[n])<.01));
  const api={world:{},own:()=>player,count:()=>0,pause:async()=>{},key:async()=>{},pixel:async()=>{},bagLayout:async()=>layout,until:async(check)=>assert.ok(check()),record:label=>{if(label==='holes')throw new Error('Bounded route reached source-authored holes');},beginDrag:async(_,point)=>{source=index(point);assert.ok(source>=0,'Drag starts at an actual authored slot center');},moveDrag:async()=>{},endDrag:async(_,point)=>{const to=index(point);assert.ok(to>=0,'Drop targets actual authored slot');[client.wire.state.bagSlots[source],client.wire.state.bagSlots[to]]=[client.wire.state.bagSlots[to],client.wire.state.bagSlots[source]];client.wire.commandPackets.push({type:'reorder',from:source,to});}};
  await assert.rejects(qualifyBackpack(client,api),/Bounded route reached source-authored holes/);
  assert.deepEqual(client.wire.commandPackets,[{type:'reorder',from:0,to:1},{type:'reorder',from:0,to:10}]);
 }
});
test('context actions use compiled authored geometry at edges and display density',()=>{
 for(const size of sizes){
  const at={x:size.w-2,y:size.h-2,size},metadata={width:340,titleLines:2,actionLines:2};
  const actual=contextRect(at,7,metadata,'reference');
  const expected=contextGeometry(size,[at.x,at.y],7,metadata,'reference');
  assert.deepEqual(actual.panel,expected.panel);
  assert.deepEqual(contextRowPoint(actual,0),expected.row(0));
  assert.ok(actual.headerHeight>25*Number(hudGeometry(size,'reference').scale));
  assert.ok(actual.rowHeight>24*Number(hudGeometry(size,'reference').scale));
  assert.ok(actual.panel[0]>=0 && actual.panel[1]>=0);
  assert.ok(actual.panel[0]+actual.panel[2]<=size.w && actual.panel[1]+actual.panel[3]<=size.h);
  assert.throws(()=>contextRowPoint(actual,actual.scroll+actual.visibleRows),/visible/);
 }
});
test('Gear modal and session actions resolve actual source controls across densities',()=>{
 for(const size of sizes){
  const layout=hudGeometry(size,'reference');
  assert.deepEqual(gearWeaponPoint(layout),layout.gear.slots[0]);
  assert.notDeepEqual(gearWeaponPoint(layout),layout.weapon,'Modal target is distinct from persistent vitals shortcut');
  assert.deepEqual(sessionControls(layout),{toggle:layout.sessionToggle,name:layout.name,disconnect:layout.disconnect,reconnect:layout.reconnect});
  for(const point of [layout.disconnect,layout.reconnect]){
   assert.ok(point[0]>=layout.session[0]&&point[0]<=layout.session[0]+layout.session[2]);
   assert.ok(point[1]>=layout.session[1]&&point[1]<=layout.session[1]+layout.session[3]);
  }
  assert.throws(()=>gearWeaponPoint({...layout,gear:undefined}),/Gear/);
  assert.throws(()=>sessionControls({...layout,sessionToggle:undefined}),/session/);
 }
});
test('full skills modal probe addresses source tabs and actual authoritative hidden slot',async()=>{
 for(const size of sizes){
  const layout=hudGeometry(size,'reference'),clicks=[];
  const client={wire:{commands:[],state:{bagSlots:['',...Array(8).fill(''),'bronze_sword',...Array(18).fill('')]}}};
  await qualifySkillsPanel(client,{bagLayout:async()=>layout,own:()=>({equipment:[]}),count:()=>1,pixel:async(_,x,y)=>clicks.push([x,y]),key:async()=>{},pause:async()=>{},record:()=>{}},'bounded-skills');
  assert.deepEqual(clicks,[layout.tabs.skills,layout.slot(9),layout.tabs.skills,layout.detailClose,layout.tabs.bag]);
 }
});
test('backpack qualification closes modals and proves restored authoritative reorder at every width',async()=>{
 for(const density of [1,2]){
  let current,modal='gear',bag=false,dragged=null;
  const initial=['bronze_axe','bronze_pickaxe',...Array(26).fill('')],starts=[],actions=[];
  const player={inventory:[{item:'bronze_axe',count:1},{item:'bronze_pickaxe',count:1}],equipment:[],hp:100,xp:0};
  const client={wire:{commandPackets:[],state:{bagSlots:[...initial]}},page:{async setViewportSize(size){current={w:size.width*density,h:size.height*density,displayScale:density};},async screenshot(){}}};
  const layout=()=>hudGeometry(current,'reference'),same=(a,b)=>a?.every((n,i)=>Math.abs(n-b[i])<.02);
  const api={own:()=>player,until:async check=>assert.ok(check()),pixel:async(_,x,y)=>{
   const l=layout(),point=[x,y];actions.push(['click',point]);
   if(modal){if(modal==='skills'&&same(l.detailClose,point)){modal=false;bag=false;}return;}
   if(same(l.tabs.skills,point)){modal='skills';return;}
   if(same(l.tabs.bag,point))bag=!bag;
  },bagLayout:async()=>layout(),pause:async()=>{},logs:'unused-pure-test',beginDrag:async(_,point)=>{
   assert.equal(modal,false,'A hidden Bag target cannot be qualified as a drag');assert.equal(bag,true,'Bag must be explicitly open before dragging');
   const l=layout();dragged=l.slotRects.findIndex((_,i)=>same(l.slot(i),point));assert.ok(dragged>=0);starts.push(point);
  },moveDrag:async()=>{},endDrag:async(_,point)=>{
   if(dragged===null)return;const l=layout(),to=l.slotRects.findIndex((_,i)=>same(l.slot(i),point));assert.ok(to>=0);
   [client.wire.state.bagSlots[dragged],client.wire.state.bagSlots[to]]=[client.wire.state.bagSlots[to],client.wire.state.bagSlots[dragged]];
   client.wire.commandPackets.push({type:'reorder',from:dragged,to});dragged=null;
  },key:async(_,key)=>{actions.push(['key',key]);if(key==='Escape'){modal=false;dragged=null;}}};
  const results=await qualifyBackpackUi(client,api);
  assert.equal(results.length,3);assert.deepEqual(client.wire.state.bagSlots,initial);
  assert.deepEqual(client.wire.commandPackets,Array.from({length:3},()=>[{type:'reorder',from:0,to:1},{type:'reorder',from:1,to:0}]).flat());
  assert.equal(starts.length,9,'Cancelled ghost plus two authoritative drags at each width');
  assert.deepEqual(actions.slice(0,2),[['key','Escape'],['key','Escape']],'Modal input owners are closed before any persistent tab click');
 }
});
test('skills qualification uses centered Detail and bounded Content rather than sidebar',async()=>{
 for(const size of sizes){
  const geometry=hudGeometry(size,'reference'),modal=skillModalGeometry(geometry);
  assert.deepEqual(modal.panel,geometry.skills?.detail??geometry.detail);
  assert.deepEqual(modal.content,geometry.skills?(geometry.skills.list??geometry.skills.detail):geometry.content);
  assert.notDeepEqual(modal.panel,geometry.sidebar);
  assert.throws(()=>skillModalGeometry({...geometry,skillGuideRects:[[size.w+10,0,20,20]]}),/outside/);
 }
 let current;
 const clicks=[],client={wire:{commands:[]},page:{async setViewportSize(size){current={w:size.width,h:size.height,displayScale:1};},async screenshot(){}}};
 const result=await qualifySkillsUi(client,{pixel:async(_,x,y)=>clicks.push([x,y]),key:async()=>{},bagLayout:async()=>hudGeometry(current,'reference'),pause:async()=>{},logs:'unused-pure-test'});
 assert.equal(result.length,3);
 for(let i=0;i<result.length;i++){
  const geometry=hudGeometry(result[i].canvas,'reference');
  assert.deepEqual(result[i].panel,geometry.skills?.detail??geometry.detail);
  assert.deepEqual(clicks[i*5+1],geometry.skillTile(2));
 }
});

test('party board controls come from the compiled layout and stay on the canvas',()=>{
 for(const size of sizes){
  const solo=partyGeometry(size,{names:['Alex (you)'],invites:0,inParty:true},'reference');
  const invited=partyGeometry(size,{names:['Alex (you)','Wren'],invites:2,inParty:true},'reference');
  for(const party of [solo,invited])for(const key of ['close','chat','leave','button']){
   if(key==='close'&&!party.titled){assert.equal(party.close,null);continue;}
   const [x,y]=party[key];
   assert.ok(x>0&&y>0&&x<size.w&&y<size.h,'party control on canvas: '+key);
  }
  assert.equal(solo.accept,null);
  for(const key of ['accept','decline','next'])assert.ok(invited[key].every(Number.isFinite),'invite control: '+key);
 }
});
