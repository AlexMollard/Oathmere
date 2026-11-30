import test from 'node:test';
import assert from 'node:assert/strict';
import {panelEconomy,assertPanelPackets,assertEquipmentFeedbackPackets,qualifyEquipmentFeedback,panelsAtlasTravel,captureSuppliesPanel} from '../panels_browser_ui.mjs';
import {prepareHudGeometry,dialogueGeometry,hudGeometry,fittedMapPoint} from '../hud_geometry.mjs';

prepareHudGeometry();
test('dialogue uses real proportional glyph advances and source paging at both densities',()=>{
 const descriptor={speaker:'Iven',role:'Smith',story:'',body:'W'.repeat(180)};
 const one=dialogueGeometry({w:1280,h:720},descriptor,'reference');
 const two=dialogueGeometry({w:2560,h:1440,displayScale:2},descriptor,'reference');
 const narrow=dialogueGeometry({w:1280,h:720},{...descriptor,body:'i'.repeat(180)},'reference');
 assert.ok(one.bodyLines>narrow.bodyLines,'Wide glyphs wrap sooner than narrow glyphs; no average-character estimate');
 assert.deepEqual(one.pages,two.pages);
 assert.deepEqual(two.panel,one.panel.map(value=>value*2));
 const long=dialogueGeometry({w:640,h:360},{...descriptor,body:'A long authored response. '.repeat(120)},'reference');
 assert.ok(long.pages.length>1,'Actual compact body rows produce multiple pages');
 assert.throws(()=>dialogueGeometry({w:1280,h:720},{...descriptor,body:'x'.repeat(8193)}),/Bounded/);
});

test('panel gallery refuses economy commands and unrelated conversations',()=>{
 assert.doesNotThrow(()=>assertPanelPackets([{type:'move',x:1,z:2},{type:'talk',target:103},{type:'stop'}],[101,103]));
 for(const type of ['story','use','gather','attack','equip','appearance','drop'])assert.throws(()=>assertPanelPackets([{type}],[101,103]),/must not mutate/);
 assert.throws(()=>assertPanelPackets([{type:'talk',target:104}],[101,103]),/conversation targets/);
});
test('economy snapshot ignores navigation but detects XP, slot and appearance changes',()=>{
 const client={wire:{state:{bagSlots:['axe',''],skills:[1,2],legacyXp:0,adventureStage:0,localStories:[]}}};
 const player={x:1,z:2,inventory:[{item:'axe',count:1}],equipment:[],xp:0,appearance:{bodyType:0}};
 const before=panelEconomy(client,()=>player);player.x=40;assert.deepEqual(panelEconomy(client,()=>player),before);
 player.appearance.bodyType=1;assert.notDeepEqual(panelEconomy(client,()=>player),before);player.appearance.bodyType=0;
 client.wire.state.bagSlots.reverse();assert.notDeepEqual(panelEconomy(client,()=>player),before);
});

test('equipment feedback uses visible Bag and Gear, exactly two packets and exact restore',async()=>{
 let modal='',bag=false,size={w:1280,h:720};const captures=[];
 const client={wire:{state:{bagSlots:['bronze_axe','bronze_pickaxe','bronze_sword',...Array(25).fill('')],skills:{smithing:0},adventureStage:0},commandPackets:[]},page:{async setViewportSize(value){size={w:value.width,h:value.height};}}};
 const player={inventory:[{item:'bronze_pickaxe',count:1}],equipment:[],xp:0,appearance:{bodyType:0}},initial=panelEconomy(client,()=>player);
 const layout=()=>hudGeometry(size,'reference'),same=(a,b)=>a.every((value,i)=>Math.abs(value-b[i])<.01);
 const result=await qualifyEquipmentFeedback(client,{world:{items:[{id:'bronze_pickaxe',name:'Bronze pickaxe'}]},own:()=>player,until:async check=>assert.ok(check()),pause:async()=>{},inputFrames:async()=>{},hudLayout:async()=>layout(),shot:async label=>{assert.equal(modal,'','Feedback capture must show world HUD, not a modal');assert.equal(bag,false,'Feedback capture must expose Social instead of hiding it beneath Bag');captures.push(label);},key:async()=>{modal='';},pixel:async(_,x,y)=>{
  const l=layout(),point=[x,y];
  if(modal==='skills'){if(same(point,l.detailClose)){modal='';bag=false;}return;}
  if(modal==='gear'){
   assert.ok(same(point,l.gear.weapon),'Unequip targets actual Gear weapon, not covered persistent shortcut');player.equipment=[];client.wire.state.bagSlots[1]='bronze_pickaxe';client.wire.commandPackets.push({type:'unequip',slot:'weapon'});return;
  }
  if(same(point,l.tabs.skills)){modal='skills';return;}
  if(same(point,l.tabs.gear)){modal='gear';return;}
  if(same(point,l.tabs.bag)){bag=!bag;return;}
  assert.equal(bag,true);assert.ok(same(point,l.slot(1)));player.equipment=[{slot:'weapon',item:'bronze_pickaxe'}];client.wire.state.bagSlots[1]='';client.wire.commandPackets.push({type:'equip',item:'bronze_pickaxe',slot:1});
 }});
 assert.equal(result.authoredName,'Bronze pickaxe');assert.deepEqual(panelEconomy(client,()=>player),initial);
 assert.deepEqual(captures,['equipment-feedback-equipped','equipment-feedback-unequipped']);
 const valid=[{type:'equip',item:'bronze_pickaxe',slot:1},{type:'unequip',slot:'weapon'}];
 assert.doesNotThrow(()=>assertEquipmentFeedbackPackets(valid,1));
 assert.throws(()=>assertEquipmentFeedbackPackets([...valid,{type:'equip',item:'bronze_pickaxe',slot:1}],1),/exactly two/);
 assert.throws(()=>assertEquipmentFeedbackPackets([{...valid[0],item:'copper_sword'},valid[1]],1));
 assert.throws(()=>assertEquipmentFeedbackPackets([valid[0],{...valid[1],equipment:'body'}],1));
});

test('panel navigation uses Atlas controls and rejects auto-interact even with populated stations',async()=>{
 const world={bounds:{minX:-100,maxX:100,minZ:-100,maxZ:100},stations:[{id:604,x:2.5,z:1.5}],resources:[{id:1,kind:'tree',x:2.5,z:1.5}]};
 const layout=hudGeometry({w:2560,h:1440,displayScale:2},'reference'),target=[2.5,1.5],point=fittedMapPoint(layout.size,world.bounds,...target),same=(a,b)=>a.every((value,i)=>Math.abs(value-b[i])<.02);
 for(const injected of [false,true]){
  let atlas=false,fit=false,selected=false;const actor={x:0,z:0,action:'idle'},client={wire:{commandPackets:[]}};
  const api={world,own:()=>actor,until:async check=>assert.ok(check()),pause:async()=>{},hudLayout:async()=>layout,key:async(_,key)=>{atlas=key==='KeyM';},pixel:async(_,x,y)=>{
   assert.ok(atlas,'Navigation clicks only the expanded Atlas, not a projected world station');
   const at=[x,y];if(same(at,layout.mapControls[2])){fit=true;return;}
   if(same(at,point)){assert.ok(fit);selected=true;return;}
   assert.ok(same(at,layout.mapControls[5])&&selected);client.wire.commandPackets.push({type:injected?'interact':'move',target:injected?604:undefined});actor.x=target[0];actor.z=target[1];
  }};
  if(injected)await assert.rejects(panelsAtlasTravel(client,...target,api),/only one move/);
  else {await panelsAtlasTravel(client,...target,api);assert.deepEqual(client.wire.commandPackets.map(packet=>packet.type),['move']);}
 }
});

test('supplies gallery opens only actual Gear footer and shop Close at both widths/densities',async()=>{
 for(const density of [1,2])for(const width of [1280,640]){
  const layout=hudGeometry({w:width*density,h:720*density,displayScale:density},'reference'),events=[];
  let shop=false;const client={wire:{state:{bagSlots:[],skills:{}},commandPackets:[]}},player={inventory:[],equipment:[],xp:0};
  const same=(a,b)=>a.every((value,i)=>Math.abs(value-b[i])<.01);
  await captureSuppliesPanel(client,{own:()=>player,hudLayout:async()=>layout,pause:async()=>{},shot:async()=>{assert.equal(shop,true);events.push('actual-shop-capture');},pixel:async(_,x,y)=>{
   const point=[x,y];if(!shop){assert.ok(same(point,layout.gear.supplies));shop=true;events.push('open');}
   else {assert.ok(same(point,layout.gear.shopClose),'No Buy or Walk button may be clicked');shop=false;events.push('close');}
  }},'supplies');
  assert.deepEqual(events,['open','actual-shop-capture','close']);assert.deepEqual(client.wire.commandPackets,[]);
 }
});
