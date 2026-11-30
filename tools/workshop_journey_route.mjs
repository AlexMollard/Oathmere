import assert from 'node:assert/strict';
import path from 'node:path';
import {chooseHudTab,showWorldHud} from './qualification_ui.mjs';

export function assertSupplyJourneyEligibility({stage,actor,bread,coins,warden}){
 assert.equal(stage,2,'Real guide progress must reach Warden preparation');
 assert.equal(bread,0,'Both ordinary battle loaves must actually be consumed');
 assert.ok(Number.isSafeInteger(coins)&&coins>=0&&coins<4,'Actual funds must require earning supply coins');
 assert.ok(actor.hp>0&&actor.action==='idle','Journey proof begins alive and stopped');
 assert.ok(actor.equipment.some(value=>value.slot==='weapon'&&['copper_sword','tempered_sword','warden_blade'].includes(value.item)),'Keep a valid actual blade equipped');
 assert.ok(Math.hypot(actor.x-warden.x,actor.z-warden.z)>=12,'Retreat from the Warden warning override');
}
export function assertFoodSetupBudget(before,after){
 assert.ok(after.hp>0,'Preserve failed food setup instead of recovering or inventing health');
 assert.equal(after.lastDeathTick,before.lastDeathTick,'Food setup must not cross death/recovery');
 const kills=(after.coins-before.coins)/2;
 assert.ok(Number.isInteger(kills)&&kills>=0&&kills<=1&&after.coins<4,'At most one actual slime kill may fund this objective');
 assert.equal(after.xp,before.xp+30*kills,'Only exact ordinary slime XP may change during food setup');
 assert.equal(after.combatXp,before.combatXp+30*kills,'Actual combat XP matches the same ordinary reward');
}

// Ordinary UI actions and receiving snapshots only. No gameplay field writes.
export async function qualifyWorkshopJourney(client,api){
 const {world,own,count,actions,until,pause,walkNear,click,pixel,itemPixel,equip,key,hudLayout,logs,result={}}=api;
 assert.ok(actions?.gather&&actions?.station&&actions?.stop,'Reuse the existing adventure actions');
 assert.equal(typeof itemPixel,'function','Existing ordinary backpack item helper required');
 const actor=()=>own(client),enemy=()=>client.wire.state.enemies.find(value=>value.id===world.slime.id);
 const nav={key,pixel,pause,layout:()=>hudLayout(client)},commands=client.wire.commandPackets,start=commands.length;
 const summary=()=>({tick:client.wire.state.tick,stage:client.wire.state.adventureStage,x:actor().x,z:actor().z,hp:actor().hp,xp:actor().xp,combatXp:client.wire.state.skills.combat,coins:count(client,'coin'),bread:count(client,'bread'),lastDeathTick:actor().lastDeathTick,action:actor().action,equipment:structuredClone(actor().equipment)});
 Object.assign(result,{status:'failed',scope:'Naturally earned stage2 supply objective; rendered Journal and ordinary Atlas route',food:[],captures:[],before:summary(),visualReview:'pending'});
 async function photo(label,expectedCopy){
  const canvas=client.page.locator('#canvas'),rect=await canvas.boundingBox(),before=summary(),filename=path.join(logs,'webgpu-workshop-journey-'+label+'.jpg');
  await client.page.screenshot({path:filename,clip:rect,type:'jpeg',quality:85,scale:'css'});
  result.captures.push({path:filename,label,before,after:summary(),expectedCopy,visualReview:'pending'});
 }
 try{
  assert.equal(client.wire.state.adventureStage,1,'Continuation follows ordinary workshop repair');
  assert.equal(count(client,'copper_bar'),1,'Measured workshop provided the first bar');
  await actions.gather('tree','log',1);await actions.gather('ore','ore',2);
  await actions.station(601,()=>count(client,'copper_bar')===2);await actions.stop();
  await actions.station(602,()=>count(client,'copper_sword')>=1);await actions.stop();
  await walkNear(client,world.guide.x,world.guide.z,2);await click(client,world.guide.x,1,world.guide.z);
  await until(()=>client.wire.state.adventureStage===2,'ordinary guide accepts the crafted blade');
  assert.equal(count(client,'coin'),5,'Use the real village-repair reward for food');
  for(let bread=1;bread<=2;bread++)await actions.station(603,()=>count(client,'bread')===bread);
  await actions.stop();await chooseHudTab(client,'bag',nav);await equip(client,'copper_sword');await showWorldHud(client,nav);
  const budget=summary();assert.equal(budget.coins,1);assert.equal(budget.bread,2);result.foodBudget=budget;
  const guard=()=>assertFoodSetupBudget(budget,summary());
  for(let loaf=0;loaf<2;loaf++){
   await showWorldHud(client,nav);await walkNear(client,world.slime.x,world.slime.z,1.35);
   await until(()=>{guard();return enemy()?.alive;},'receiving nearby ordinary slime alive or naturally respawned',(world.slime.respawnSeconds??15)+10);
   await until(()=>actor().action==='idle','settled within ordinary slime reach');
   const before=summary(),oldSequence=enemy().melee?.sequence??0,startAttack=commands.length;
   await click(client,world.slime.x,.5,world.slime.z);
   await until(()=>{guard();return enemy()?.melee?.phase==='windup'&&enemy().melee.sequence>oldSequence&&enemy().melee.target===actor().id;},'actual committed enemy windup before Stop',6);
   const committed=structuredClone(enemy().melee);assert.ok(client.wire.state.tick<committed.impactTick,'Observe a real pending enemy strike');
   assert.ok(commands.slice(startAttack).some(packet=>packet.type==='attack'&&packet.target===world.slime.id),'Ordinary attack established the committed response');
   const reservedMelee=structuredClone(actor().melee);
   assert.ok(reservedMelee?.target===world.slime.id&&reservedMelee.startTick>=before.tick&&Number.isSafeInteger(reservedMelee.recoveryEndTick)&&reservedMelee.recoveryEndTick>reservedMelee.impactTick,'Capture this actual player melee cooldown before Stop');
   await actions.stop();
   await until(()=>{guard();return actor().hit?.tick>=committed.impactTick&&actor().hit.damage>0&&actor().hp<before.hp;},'actual committed victim damage while stopped',6);
   const damaged=summary(),hit=structuredClone(actor().hit),bread=count(client,'bread');
   assert.ok(damaged.hp>0&&damaged.hp<actor().maxHp,'Eat only after actual nonfatal damage');
   await until(()=>{guard();return client.wire.state.tick>=reservedMelee.recoveryEndTick;},'received own reserved recovery boundary before idle Eat');
   const eatReadyTick=client.wire.state.tick;
   await chooseHudTab(client,'bag',nav);const eatStart=commands.length;await itemPixel(client,'bread');
   await until(()=>{guard();return count(client,'bread')===bread-1&&actor().hp>damaged.hp;},'ordinary idle bread heals actual damage');
   assert.ok(commands.slice(eatStart).some(packet=>packet.type==='eat'&&packet.item==='bread'),'Food came from existing backpack Eat input');
   result.food.push({before:damaged,after:summary(),hit,committed,reservedMelee,eatReadyTick,attackPackets:structuredClone(commands.slice(startAttack,eatStart)),eatPackets:structuredClone(commands.slice(eatStart))});
   await pause(1100);
  }
  await actions.stop();await showWorldHud(client,nav);await walkNear(client,world.guide.x,world.guide.z,2);
  await until(()=>actor().action==='idle','ordinary retreat before Journal');guard();
  assertSupplyJourneyEligibility({stage:client.wire.state.adventureStage,actor:actor(),bread:count(client,'bread'),coins:count(client,'coin'),warden:world.warden});
  result.earned=summary();const journalStart=commands.length;
  await chooseHudTab(client,'journal',nav);await photo('earned-supply-goal',['Earn supply coins','Meadow slimes reward 2 coins each']);
  const geometry=await hudLayout(client);assert.ok(Array.isArray(geometry.journeyTrack)&&geometry.journeyTrack.length===2,'Compiled selected-source Journal footer required');
  await pixel(client,...geometry.journeyTrack);await pause(250);await photo('slime-objective-atlas',['Earn supply coins','Slime meadow','Travel']);
  result.journalPackets=structuredClone(commands.slice(journalStart));assert.deepEqual(result.journalPackets,[],'Journal and Show on map emit no gameplay command');
  const destination=world.landmarks?.find(value=>value.target===world.slime.id)??world.slime,travelStart=commands.length;
  await pixel(client,...(await hudLayout(client)).mapControls[5]);await until(()=>commands.length>travelStart,'ordinary Travel to resolved slime objective');
  const packets=structuredClone(commands.slice(travelStart));assert.deepEqual(packets.map(packet=>packet.type),['move'],'Objective Travel emits only movement, never attack');
  assert.ok(Math.hypot(packets[0].x-destination.x,packets[0].z-destination.z)<.05,'Travel destination agrees with authored/fallback slime identity');
  result.travel={destination:{x:destination.x,z:destination.z},packets,tick:client.wire.state.tick};result.status='passed';return result;
 }catch(error){result.error=error.message;throw error;}
 finally{await actions.stop();result.after=summary();result.packets=structuredClone(commands.slice(start));}
}
