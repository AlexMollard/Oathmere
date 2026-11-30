import assert from 'node:assert/strict';
import {chooseHudTab} from './qualification_ui.mjs';
import {startStationRecipe} from './station_recipe_browser_ui.mjs';

export async function qualifySkillsPanel(a,api,label){
 const {bagLayout,own,count,pixel,pause,record,key}=api;
 const layout=await bagLayout(a),sequence=a.wire.commands.length,equipment=JSON.stringify(own(a).equipment);
 assert.ok(count(a,'bronze_sword')>0,'Starter sword supplies hidden inventory hit target');
 const index=a.wire.state.bagSlots.indexOf('bronze_sword');assert.ok(index>=0,'Hidden target is an actual authoritative bag slot');
 await chooseHudTab(a,'skills',{key,pixel,pause,layout:bagLayout});
 await pixel(a,...layout.slot(index));await pause(200);
 assert.equal(a.wire.commands.length,sequence,'Skills modal/hidden inventory produces no world intent');
 assert.equal(JSON.stringify(own(a).equipment),equipment,'Hidden item cannot equip');
 record(label,a);
 const image=api.screenshot?.replace(/\.png$/,`-${label}.png`);
 if(image)await a.page.screenshot({path:image});
 await chooseHudTab(a,'bag',{key,pixel,pause,layout:bagLayout});
 assert.equal(a.wire.commands.length,sequence,'Bag tab produces no world intent');
}

// Observe ordinary snapshots and use only the qualifier's real canvas input.
export async function qualifySkills(a,api){
 const {world,own,count,until,pause,walkNear,click,pixel,itemPixel,equip,record,bagLayout,key}=api;
 const stage=()=>a.wire.state.adventureStage;
 const skills=()=>({...a.wire.state.skills});
 const expected=(woodcutting,mining,smithing,combat)=>({woodcutting,mining,smithing,combat});
 const check=(...xp)=>assert.deepEqual(skills(),expected(...xp),'Actual earned skill XP');
 async function approach(value,height=.7){await walkNear(a,value.x,value.z,2);return [value.x,height,value.z];}
 async function stop(){
  await pixel(a,...(await bagLayout(a)).stop);
  await until(()=>own(a).action==='idle','stop gathering');
 }
 async function gather(kind,item,quantity){
  await equip(a,kind==='tree'?'bronze_axe':'bronze_pickaxe');
  const resource=world.resources.find(r=>r.kind===kind),at=await approach(resource,kind==='tree'?1.5:.5);
  const deadline=Date.now()+150000;
  while(count(a,item)<quantity){
   assert.ok(Date.now()<deadline,'Gather quota '+item);
   if(own(a).action==='idle')await click(a,...at);
   await pause(250);
  }
  await stop();assert.equal(count(a,item),quantity,'Gather exact quota');
 }
 async function station(identifier,changed){
  const fixture=world.stations.find(s=>s.id===identifier);
  await approach(fixture);
  if(identifier===601||identifier===602){
   const recipe=world.recipes.find(value=>value.target===identifier&&value.command==='interact');
   assert.ok(recipe,'Actual base station recipe required');await startStationRecipe(a,api,identifier,recipe.id);
  }else await click(a,fixture.x,.7,fixture.z);
  await until(changed,'station '+identifier);
 }
 async function specialty(identifier,changed){
  const recipe=world.recipes.find(r=>r.id===identifier),fixture=world.stations.find(s=>s.id===recipe.target);
  await click(a,...await approach(fixture),'right');await pause(200);
  // Client order: primary interaction, all specialties, Walk here, Examine, Cancel.
  const recipes=world.recipes.filter(r=>r.target===recipe.target&&r.command==='work');
  const row=1+recipes.findIndex(r=>r.id===identifier);
  const before=a.wire.commandPackets.length;
  await key(a,'Home',80);for(let index=0;index<row;index++)await key(a,'ArrowDown',80);
  assert.equal(a.wire.commandPackets.length,before,'Keyboard menu selection does not start work');
  await key(a,'Enter',80);
  await until(changed,recipe.name);
  const packet=a.wire.commandPackets.findLast(p=>p.type==='work');
  assert.equal(packet?.target,recipe.target);assert.equal(packet?.recipe,identifier,'Real specialty work command');
 }
 async function guide(next){await click(a,...await approach(world.guide,1));await until(()=>stage()===next,'guide stage '+next);}
 async function panel(label){
  await qualifySkillsPanel(a,api,label);
 }
 await a.page.setViewportSize({width:1440,height:1000});await pause(400);
 assert.equal(stage(),0,'Skills route requires fresh profile');check(0,0,0,0);assert.equal(a.wire.state.legacyXp,0);
 await gather('tree','log',5);check(50,0,0,0);await panel('woodcutting-level-two');
 await guide(1);assert.equal(count(a,'coin'),5);
 await gather('tree','log',4);await gather('ore','ore',8);check(90,120,0,0);
 for(let n=1;n<=4;n++){await station(601,()=>count(a,'copper_bar')===n);check(90,120,n*20,0);}
 await station(602,()=>count(a,'copper_sword')===1);check(90,120,110,0);
 await specialty('tempered_sword',()=>a.wire.state.skills.smithing===155);check(90,120,155,0);assert.equal(count(a,'coin'),0);
 const before={inventory:JSON.stringify(own(a).inventory),skills:skills(),rejects:a.wire.rejections.length};
 await itemPixel(a,'tempered_sword');
 await until(()=>a.wire.rejections.length>before.rejects,'Combat level rejects early tempered wield');
 assert.ok(!own(a).equipment?.some(e=>e.item==='tempered_sword'));
 assert.equal(JSON.stringify(own(a).inventory),before.inventory);assert.deepEqual(skills(),before.skills);
 record('skills rejected early tempered wield',a);
 await equip(a,'copper_sword');await guide(2);
 for(const xp of [30,60]){
  await until(()=>a.wire.state.enemies.some(e=>e.id===world.slime.id&&e.alive),'slime respawn',35);
  await click(a,...await approach(world.slime,.5));
  await until(()=>a.wire.state.skills.combat===xp,'slime kill',60);check(90,120,155,xp);
 }
 await equip(a,'tempered_sword');await panel('tempered-unlocked');
 for(const n of [1,2])await station(603,()=>count(a,'bread')===n);
 assert.equal(count(a,'coin'),0);
 // Respect the station's shared one-second action cooldown before food.
 await pause(1100);
 while(own(a).hp<100){
  const bread=count(a,'bread');assert.ok(bread>0,'Two loaves heal before Warden');
  await itemPixel(a,'bread');await until(()=>count(a,'bread')===bread-1,'eat before Warden');await pause(1100);
 }
 await click(a,...await approach(world.warden,1));await until(()=>stage()===3,'defeat Warden',60);check(90,120,155,160);
 await guide(4);await gather('tree','log',4);await gather('ore','ore',4);
 for(const n of [1,2])await station(601,()=>count(a,'copper_bar')===n);
 const order={coins:count(a,'coin'),logs:count(a,'log'),bars:count(a,'copper_bar')};
 await specialty('artisan_contract',()=>a.wire.state.skills.smithing===275);check(130,180,275,160);
 assert.equal(count(a,'coin'),order.coins+20);assert.equal(count(a,'log'),order.logs-2);assert.equal(count(a,'copper_bar'),order.bars-2);
 await panel('artisan-order');
 const saved={skills:skills(),legacy:a.wire.state.legacyXp,xp:own(a).xp,coins:count(a,'coin'),inventory:own(a).inventory,equipment:own(a).equipment,player:a.wire.state.you,stage:stage()};
 await a.page.reload();await a.page.waitForFunction(()=>aetherRuntime.rendererReady);
 a.wire.state=null;a.wire.welcome=null;await a.page.locator('#start').click();
 await until(()=>a.wire.welcome&&a.wire.state,'reload skill profile');
 assert.deepEqual({skills:skills(),legacy:a.wire.state.legacyXp,xp:own(a).xp,coins:count(a,'coin'),inventory:own(a).inventory,equipment:own(a).equipment,player:a.wire.state.you,stage:stage()},saved,'Reload preserves exact skill progress');
 record('skills reload preserved exact progress',a);
 assert.ok(a.wire.commands.includes('work'),'Specialty work used real client input');
}
