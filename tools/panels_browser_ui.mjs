import assert from 'node:assert/strict';
import path from 'node:path';
import {chooseHudTab,showWorldHud} from './qualification_ui.mjs';
import {dialogueGeometry,fittedMapPoint} from './hud_geometry.mjs';

export function panelEconomy(client,own){
 const player=own(client),state=client.wire.state;
 return structuredClone({inventory:player.inventory,equipment:player.equipment,xp:player.xp,appearance:player.appearance,bag:state.bagSlots,skills:state.skills,legacyXp:state.legacyXp,adventureStage:state.adventureStage,questComplete:state.questComplete,localStories:state.localStories});
}
export function assertPanelPackets(packets,allowedTargets){
 for(const packet of packets){
  assert.ok(['move','talk','stop'].includes(packet.type),'Panel gallery must not mutate gameplay: '+packet.type);
  if(packet.type==='talk')assert.ok(allowedTargets.includes(packet.target),'Only explicitly owned gallery conversation targets allowed');
 }
}

export function assertEquipmentFeedbackPackets(packets,slot){
 assert.equal(packets.length,2,'Equipment feedback probe sends exactly two commands');
 assert.deepEqual({type:packets[0].type,item:packets[0].item,slot:packets[0].slot},{type:'equip',item:'bronze_pickaxe',slot});
 assert.deepEqual({type:packets[1].type,slot:packets[1].slot,equipment:packets[1].equipment},{type:'unequip',slot:'weapon',equipment:undefined});
}

export async function qualifyEquipmentFeedback(client,{world,own,until,pause,pixel,key,inputFrames,hudLayout,shot}){
 const saved=panelEconomy(client,own),start=client.wire.commandPackets.length;
 const slot=saved.bag.indexOf('bronze_pickaxe');
 assert.deepEqual(saved.bag,['bronze_axe','bronze_pickaxe','bronze_sword',...Array(25).fill('')],'Equipment feedback requires untouched starter slots for exact restoration');
 assert.deepEqual(saved.equipment,[],'Equipment feedback starts unequipped');
 const item=world.items.find(value=>value.id==='bronze_pickaxe');assert.ok(item?.name,'Authored pickaxe display name required');
 await client.page.setViewportSize({width:1280,height:720});await inputFrames(client,3);
 const nav={key,pixel,pause,layout:hudLayout};await chooseHudTab(client,'bag',nav);
 await pixel(client,...(await hudLayout(client)).slot(slot));
 await until(()=>own(client).equipment.some(value=>value.slot==='weapon'&&value.item===item.id),'authoritative feedback equip');
 await showWorldHud(client,nav);
 await shot('equipment-feedback-equipped');
 await chooseHudTab(client,'gear',nav);await pixel(client,...(await hudLayout(client)).gear.weapon);
 await until(()=>own(client).equipment.length===0&&JSON.stringify(client.wire.state.bagSlots)===JSON.stringify(saved.bag),'authoritative feedback unequip and original slots');
 await showWorldHud(client,nav);
 await shot('equipment-feedback-unequipped');
 const packets=client.wire.commandPackets.slice(start);assertEquipmentFeedbackPackets(packets,slot);
 assert.deepEqual(panelEconomy(client,own),saved,'Equipment feedback restores exact profile state');
 return {status:'passed',item:item.id,authoredName:item.name,packets,exactProfileRestored:true,presentation:'Captured actual canvas; authored display name requires visual inspection'};
}

export async function panelsAtlasTravel(client,x,z,{world,own,until,pause,pixel,key,hudLayout}){
 const start=client.wire.commandPackets.length;
 await key(client,'Escape',80);await key(client,'Escape',80);
 await key(client,'KeyM',100);await pause(150);const layout=await hudLayout(client);
 await pixel(client,...layout.mapControls[2]);await pause(150);
 await pixel(client,...fittedMapPoint(layout.size,world.bounds,x,z));await pause(150);
 await pixel(client,...layout.mapControls[5]);
 await until(()=>client.wire.commandPackets.length>start,'Atlas ordinary move command');
 assert.deepEqual(client.wire.commandPackets.slice(start).map(packet=>packet.type),['move'],'Panel Atlas travel emits only one move, never station/resource interaction');
 await until(()=>Math.hypot(own(client).x-x,own(client).z-z)<=3&&own(client).action==='idle','Atlas arrival near resident',45);
 assert.deepEqual(client.wire.commandPackets.slice(start).map(packet=>packet.type),['move'],'Arrival adds no automatic interaction');
}

export async function captureSuppliesPanel(client,{own,pixel,pause,hudLayout,shot},label){
 const start=client.wire.commandPackets.length,saved=panelEconomy(client,own),layout=await hudLayout(client);
 assert.ok(Array.isArray(layout.gear.supplies)&&Array.isArray(layout.gear.shopClose),'Authored Gear supplies and shop Close controls required');
 await pixel(client,...layout.gear.supplies);await pause(200);await shot(label);
 await pixel(client,...layout.gear.shopClose);await pause(150);
 assert.equal(client.wire.commandPackets.length,start,'Opening and closing Elowen supplies never sends Buy, travel or other intent');
 assert.deepEqual(panelEconomy(client,own),saved,'Supplies viewing preserves exact economy and profile');
}

// All input is ordinary client input. No private UI state or authored quest
// response is injected; captures remain subject to human visual review.
export async function qualifyPanelsUi(client,api){
 const {world,own,until,pause,click,pixel,key,inputFrames,hudLayout,logs,result={}}=api;
 Object.assign(result,{status:'running',steps:[],captures:[]});
 const start=client.wire.commandPackets.length,before=panelEconomy(client,own);
 const nav={key,pixel,pause,layout:hudLayout};
 const settle=async()=>{await inputFrames(client,3);await pause(200);};
 const shot=async label=>{
  await settle();const screenshot=path.join(logs,'webgpu-panels-'+label+'.png'),canvasScreenshot=screenshot.replace(/\.png$/,'-canvas.png');
  await client.page.screenshot({path:screenshot});await client.page.locator('#canvas').screenshot({path:canvasScreenshot});
  const capture={label,screenshot,canvasScreenshot,canvas:(await hudLayout(client)).size};result.captures.push(capture);return capture;
 };
 const close=async()=>{await key(client,'Escape',80);await key(client,'Escape',80);await settle();};
 try{
  await client.page.bringToFront();
  result.equipmentFeedback=await qualifyEquipmentFeedback(client,{world,own,until,pause,pixel,key,inputFrames,hudLayout,shot});
  if(process.env.OATHMERE_PANELS_EQUIPMENT_ONLY==='1'){
   assert.deepEqual(panelEconomy(client,own),before);result.packets=client.wire.commandPackets.slice(start);result.economyUnchanged=true;result.status='passed';return result;
  }
  if(client.wire.state.adventureStage===0&&!client.wire.state.questComplete && !(own(client).inventory??[]).some(item=>item.item==='log'&&item.count>=5)){
   await close();await panelsAtlasTravel(client,world.guide.x,world.guide.z,api);await click(client,world.guide.x,1,world.guide.z);
   await until(()=>client.wire.state.message?.startsWith('Elowen:'),'real Guide feedback');
   result.steps.push({step:'guide-feedback',message:client.wire.state.message,dialogueModal:false});await shot('guide-feedback');
  }else result.steps.push({step:'guide-feedback',status:'not-exercised',reason:'Nonfresh Guide progress could accept supplies or award a reward'});
  const resident=world.residents.find(value=>value.id===103);
  assert.ok(resident,'Authored Iven103 required');
  assert.ok(!(world.localStories??[]).some(story=>story.giver===103||story.steps.some(step=>step.resident===103)),'Iven must have no story response before opening Journal');
  // Atlas navigation sends move directly; a world ground probe could select a station.
  await close();await panelsAtlasTravel(client,resident.x,resident.z,api);
  const actor=client.wire.state.residents?.find(value=>value.id===resident.id)??resident;
  await click(client,actor.x,1,actor.z);
  await until(()=>client.wire.state.conversation?.target===resident.id,'real Iven conversation');
  const conversation=structuredClone(client.wire.state.conversation);
  const descriptor={speaker:resident.name,role:resident.role[0].toUpperCase()+resident.role.slice(1),story:'',body:conversation.text};
  // Calculate each layout from actual compiled source and authored font advances.
  let layout=await hudLayout(client),dialogue=dialogueGeometry(layout.size,descriptor);
  await shot('iven-dialogue');
  if(dialogue.pages.length>1){await pixel(client,...dialogue.next);await shot('iven-dialogue-page-2');await pixel(client,...dialogue.previous);}
  result.steps.push({step:'actual-conversation',conversation,pages:dialogue.pages.length,pagingExercised:dialogue.pages.length>1});
  result.dialogueGeometry={...dialogue,fonts:dialogue.fonts};
  await pixel(client,...dialogue.about);await settle();
  dialogue=dialogueGeometry((await hudLayout(client)).size,{...descriptor,body:resident.dialogue});await shot('iven-about');
  await pixel(client,...dialogue.about);await settle();
  dialogue=dialogueGeometry((await hudLayout(client)).size,descriptor);
  await pixel(client,...dialogue.action);await shot('journal-from-real-response');
  result.steps.push({step:'safe-response',action:'Open journal',noAuthoredStoryForResident:true});
  for(const width of [1280,640]){
   await client.page.setViewportSize({width,height:720});await settle();
   await chooseHudTab(client,'journal',nav);await shot('journal-'+width);
   await chooseHudTab(client,'gear',nav);layout=await hudLayout(client);await shot('gear-'+width);
   await captureSuppliesPanel(client,{own,pixel,pause,hudLayout,shot},'elowen-supplies-'+width);
   await pixel(client,...layout.gear.appearance);await shot('appearance-'+width);
   await pixel(client,...layout.gear.cancel);await close();
   layout=await hudLayout(client);await pixel(client,...layout.sessionToggle);await shot('session-'+width);await close();
   await key(client,'KeyM',80);await shot('atlas-'+width);await close();
  }
  assert.deepEqual(panelEconomy(client,own),before,'Panel viewing and ordinary conversation preserve inventory, XP, equipment, appearance and quest progress');
  const packets=client.wire.commandPackets.slice(start);assertEquipmentFeedbackPackets(packets.slice(0,2),1);assertPanelPackets(packets.slice(2),[103,101]);
  result.packets=packets;result.economyUnchanged=true;result.status='passed';return result;
 }catch(error){result.error=error.stack;result.packets=client.wire.commandPackets.slice(start);throw error;}
}
