import assert from 'node:assert/strict';
import path from 'node:path';
import {writeFile} from 'node:fs/promises';
import {hudGeometry} from './hud_browser_route.mjs';
import {startStationRecipe} from './station_recipe_browser_ui.mjs';

export function wardenBreadStock(hp){
 assert.ok(Number.isInteger(hp)&&hp>0&&hp<=100,'Actual living health required for Warden preparation');
 return 2+Math.ceil((100-hp)/25);
}
export function wardenDodgePoint(world,navigation,actor,attack){
 const bounds=world.bounds,step=navigation.step,candidates=[];
 const cell=[Math.floor((actor.x-bounds.minX)/step),Math.floor((actor.z-bounds.minZ)/step)],span=Math.ceil(2.6/step);
 for(let dx=-span;dx<=span;dx++)for(let dz=-span;dz<=span;dz++){
  const at=[cell[0]+dx,cell[1]+dz];if(!navigation.walkable(at))continue;
  const point=navigation.center(at),outside=Math.hypot(point[0]-attack.x,point[1]-attack.z),reach=Math.hypot(point[0]-world.warden.x,point[1]-world.warden.z);
  if(outside<attack.radius+.15||reach>1.55||reach<.8||Math.hypot(point[0]-actor.x,point[1]-actor.z)>2.6)continue;
  let route;
  try{route=navigation.route([actor.x,actor.z],point,.01);}catch(error){if(error.message.startsWith('No walkable approach:'))continue;throw error;}
  let distance=0,previous=[actor.x,actor.z];
  for(const next of route){distance+=Math.hypot(next[0]-previous[0],next[1]-previous[1]);previous=next;}
  if(distance<=2.6)candidates.push({point,route,distance,outside,reach});
 }
 candidates.sort((a,b)=>a.distance-b.distance||a.reach-b.reach||a.point[0]-b.point[0]||a.point[1]-b.point[1]);
 assert.ok(candidates.length,'A nearby walkable dodge stays outside marked ground and within ordinary recovery attack reach');
 return candidates[0];
}
export function assertWardenDodge(samples,sequence){
 const cycle=samples.filter(sample=>sample.attack?.sequence===sequence),first=cycle[0];
 assert.ok(first,'Receiving Warden warning exists');const attack=first.attack;
 assert.equal(attack.impactTick-attack.startTick,24,'Warning lasts exactly 24 ticks');assert.equal(attack.recoveryEndTick-attack.impactTick,20);
 assert.equal(attack.radius,1.8);
 for(const sample of cycle)assert.deepEqual([sample.attack.x,sample.attack.z,sample.attack.impactTick,sample.attack.recoveryEndTick],[attack.x,attack.z,attack.impactTick,attack.recoveryEndTick],'Slam keeps its fixed ground and deadlines');
 const before=cycle.filter(sample=>sample.tick<attack.impactTick).at(-1),after=cycle.find(sample=>sample.tick>=attack.impactTick);
 assert.ok(before&&after&&after.attack.phase==='recovery','Actual slam impact and recovery were received');
 assert.ok(Math.hypot(after.x-attack.x,after.z-attack.z)>attack.radius,'Ordinary dodge moved outside marked ground before impact');
 assert.equal(after.hp,before.hp,'Dodge keeps health unchanged across actual impact');
 return {sequence,startTick:attack.startTick,impactTick:attack.impactTick,recoveryEndTick:attack.recoveryEndTick,center:{x:attack.x,z:attack.z},before,after,damageAvoided:18};
}
export function assertWardenBodyWindup(sample,attack){
 assert.ok(sample&&sample.attack?.phase==='windup','Warden body image must remain in authoritative windup');
 assert.equal(sample.attack.sequence,attack.sequence,'Body image belongs to the same warning');
 assert.ok(sample.tick>=attack.startTick+16&&sample.tick<attack.impactTick,'Body image lies in the late pre-impact windup window');
}

export async function qualifyWardenBattle(a,api){
 const {own,count,until,pause,click,itemPixel,world,result={}}=api,w=world.warden;
 Object.assign(result,{status:'failed',samples:[],captures:[],food:[],visualReview:'pending'});
 assert.equal(typeof api.dodge,'function','Ordinary fast Walk here projection required');
 assert.equal(typeof api.attackNow,'function','Ordinary recovery-window attack picker required');
 const enemy=()=>a.wire.state.enemies.find(value=>value.id===w.id),original=a.wire.combatObserver,commandStart=a.wire.commandPackets.length;
 const observe=packet=>{
  original?.(packet);
  if(packet.type!=='state')return;
  const player=packet.players.find(value=>value.id===packet.you),warden=packet.enemies.find(value=>value.id===w.id);
  if(!player||!warden)return;
  if(result.samples.length===2000)result.samples.shift();
  result.samples.push({tick:packet.tick,x:player.x,z:player.z,hp:player.hp,stage:packet.adventureStage,bread:player.inventory.find(item=>item.item==='bread')?.count??0,attack:structuredClone(warden.attack),melee:structuredClone(player.melee),hit:structuredClone(player.hit),enemyHp:warden.hp});
 };
 async function photo(label,guard){
  const rect=await a.page.locator('#canvas').boundingBox(),width=Math.min(640,rect.width),height=Math.min(480,rect.height);
  const before=result.samples.at(-1),file=path.join(path.dirname(api.screenshot),'webgpu-warden-'+label+'.jpg');
  guard?.(before);
  await a.page.screenshot({path:file,type:'jpeg',quality:78,scale:'css',clip:{x:rect.x+(rect.width-width)/2,y:rect.y+(rect.height-height)/2,width,height}});
  const capture={label,path:file,before,after:result.samples.at(-1),visualReview:'pending'};result.captures.push(capture);guard?.(capture.after);
 }
 try{
  assert.ok(count(a,'bread')>=2,'Two actual combat loaves remain after preparation');
  assert.ok(enemy()?.alive&&enemy().hp===enemy().maxHp,'Warden must begin this measured encounter fully alive');
  const baseline={tick:a.wire.state.tick,coins:count(a,'coin'),xp:own(a).xp,combatXp:a.wire.state.skills.combat,hp:own(a).hp,bread:count(a,'bread'),death:own(a).lastDeathTick,stage:a.wire.state.adventureStage};
  result.baseline=baseline;a.wire.combatObserver=observe;observe(a.wire.state);
  await click(a,w.x,1,w.z);
  await until(()=>enemy()?.attack?.phase==='windup','real Warden marked slam warning',25);
  const attack=structuredClone(enemy().attack);result.warning=attack;
  assert.equal(attack.impactTick-attack.startTick,24);assert.equal(attack.recoveryEndTick-attack.impactTick,20);
  await photo('windup');
  result.dodgeInput=await api.dodge(a,attack);
  await until(()=>a.wire.state.tick>=attack.startTick+16,'late Warden body windup after ordinary dodge input',2);
  await photo('windup-body',sample=>assertWardenBodyWindup(sample,attack));
  await until(()=>a.wire.state.tick>=attack.impactTick&&enemy()?.attack?.phase==='recovery','actual fixed-area impact and opening',4);
  result.dodge=assertWardenDodge(result.samples,attack.sequence);await photo('dodged-impact');
  await api.attackNow(a,w);
  await until(()=>own(a).action==='attack'&&enemy().attack.phase==='recovery','ordinary attack intent during Warden opening',3);
  await until(()=>result.samples.some(sample=>sample.tick>=attack.impactTick&&sample.tick<attack.recoveryEndTick&&sample.melee?.target===w.id&&sample.melee.outcome==='hit'&&sample.melee.impactTick>=attack.impactTick),'real player contact inside recovery window',3);
  result.opening=result.samples.find(sample=>sample.tick>=attack.impactTick&&sample.tick<attack.recoveryEndTick&&sample.melee?.target===w.id&&sample.melee.outcome==='hit'&&sample.melee.impactTick>=attack.impactTick);
  await pause(150);await photo('recovery-contact');
  const deadline=Date.now()+60000;
  while(a.wire.state.adventureStage===2){
   assert.ok(Date.now()<deadline,'Prepared ordinary Warden encounter remains bounded');
   assert.equal(own(a).lastDeathTick,baseline.death,'Preserve a real failed attempt instead of inventing healing or progress');
   if(own(a).hp<=75&&count(a,'bread')>0){
    const before={tick:a.wire.state.tick,hp:own(a).hp,bread:count(a,'bread')},start=a.wire.commandPackets.length;
    await itemPixel(a,'bread');
    await until(()=>a.wire.commandPackets.length>start,'ordinary bread input');
    assert.equal(a.wire.commandPackets[start].type,'eat','Food comes from ordinary backpack action');
    await until(()=>count(a,'bread')===before.bread-1||a.wire.state.adventureStage===3,'queued bread consumption');
    if(count(a,'bread')===before.bread-1)result.food.push({before,after:{tick:a.wire.state.tick,hp:own(a).hp,bread:count(a,'bread')}});
   }else await pause(80);
  }
  assert.equal(a.wire.state.adventureStage,3);assert.ok(result.food.length>0,'Actual food consumption was observed during the battle');
  result.reward={tick:a.wire.state.tick,coins:count(a,'coin')-baseline.coins,xp:own(a).xp-baseline.xp,combatXp:a.wire.state.skills.combat-baseline.combatXp};
  assert.deepEqual([result.reward.coins,result.reward.xp,result.reward.combatXp],[15,100,100],'Solo Warden retains exact reward pool');
  await until(()=>a.wire.state.tick>=result.reward.tick+20,'Warden reward replay observation',3);
  assert.deepEqual([count(a,'coin')-baseline.coins,own(a).xp-baseline.xp,a.wire.state.skills.combat-baseline.combatXp],[15,100,100],'Held attack cannot repeat the Warden reward');
  await photo('defeated');result.packets=structuredClone(a.wire.commandPackets.slice(commandStart));
  assert.ok(result.packets.every(packet=>['attack','move','eat','stop'].includes(packet.type)),'Encounter uses ordinary gameplay controls only');
  result.status='passed';return result;
 }catch(error){result.error=error.message;throw error;}
 finally{
  a.wire.combatObserver=original;
  if(own(a)?.action!=='idle')await api.stop();
 }
}

// Qualification-only screenshots and the existing wire stream; no gameplay bridge.
export async function captureAdventureAnimation(a,api,label,action,targetId){
 const {own,pause}=api,deadline=Date.now()+6000,settleTicks=8,captureWindowTicks=8;let previous,cycleStartTick;
 while(Date.now()<deadline){
  const actor=own(a),activity=a.wire.state?.action;
  if(actor?.action===action&&activity?.phase==='active'&&activity.target===targetId){
   assert.ok(Number.isSafeInteger(activity.progressTicks)&&Number.isSafeInteger(activity.totalTicks)&&activity.progressTicks>=0&&activity.progressTicks<=activity.totalTicks,'Actual work progress and duration required');
   const start=a.wire.state.tick-activity.progressTicks;
   if(cycleStartTick===undefined)cycleStartTick=start;
   assert.equal(start,cycleStartTick,'Settled work proof stays in the original active window');
   assert.ok(activity.totalTicks-activity.progressTicks>=captureWindowTicks,'Enough current-cycle capture window must remain');
   if(previous&&Math.hypot(actor.x-previous.x,actor.z-previous.z)<.005&&activity.progressTicks>=settleTicks)break;
   previous={x:actor.x,z:actor.z};
  }else{assert.equal(cycleStartTick,undefined,'Active work window expired while waiting for presentation to settle');previous=undefined;}
  await pause(80);
 }
 assert.ok(previous&&Date.now()<deadline,'Bounded stationary active animation '+label);
 const canvas=a.page.locator('#canvas'),rect=await canvas.boundingBox(),size=await canvas.evaluate(c=>({w:c.width,h:c.height}));
 const scale=rect.height/size.h,clip={x:rect.x+rect.width/2-72*scale,y:rect.y+rect.height/2-96*scale,width:144*scale,height:192*scale};
 const directory=path.dirname(api.screenshot),prefix=path.join(directory,'webgpu-adventure-animation-'+label);
 const observe=()=>({tick:a.wire.state.tick,x:own(a).x,z:own(a).z,action:own(a).action,activity:{...a.wire.state.action}});
 const before=observe(),evidence={status:'failed',label,proof:'rendered stationary actor pixels during authoritative activity; no private browser clip bridge',settleTicks,captureWindowTicks,cycleStartTick,clip,before,frames:[],canvas:{path:prefix+'-canvas.jpg',backing:{width:size.w,height:size.h},css:rect,captureScale:'css',visualReview:'pending'}};
 function active(sample){
  assert.equal(sample.action,action,'Action remains active during rendered proof '+label);assert.equal(sample.activity.target,targetId);
  assert.equal(sample.activity.phase,'active','Short work proof finishes before receipt '+label);
  assert.ok(sample.activity.progressTicks>=settleTicks,'Work image waits beyond presentation buffer and initial blend');
  assert.equal(sample.tick-sample.activity.progressTicks,cycleStartTick,'Every image remains in the same work cycle');
  assert.ok(Math.hypot(sample.x-before.x,sample.z-before.z)<.03,'Actor remains stationary for rendered skeletal proof '+label);
 }
 async function frame(receipt,options){
  receipt.before=observe();active(receipt.before);
  const pixels=await a.page.screenshot(options);receipt.after=observe();active(receipt.after);return pixels;
 }
 try{
 assert.ok(before.activity.totalTicks-before.activity.progressTicks>=captureWindowTicks,'Enough current-cycle capture window remains before the first image');
 await frame(evidence.canvas,{path:evidence.canvas.path,clip:rect,type:'jpeg',quality:78,scale:'css'});
 const firstReceipt={path:prefix+'-a.png'},secondReceipt={path:prefix+'-b.png'};evidence.frames.push(firstReceipt);
 const first=await frame(firstReceipt,{path:firstReceipt.path,clip});
 await pause(120);evidence.frames.push(secondReceipt);
 const second=await frame(secondReceipt,{path:secondReceipt.path,clip});evidence.after=secondReceipt.after;
 const changedPixels=await a.page.evaluate(async([first,second])=>{
  async function pixels(value){const bitmap=await createImageBitmap(await(await fetch('data:image/png;base64,'+value)).blob());const surface=new OffscreenCanvas(bitmap.width,bitmap.height),context=surface.getContext('2d');context.drawImage(bitmap,0,0);return context.getImageData(0,0,bitmap.width,bitmap.height).data;}
  const x=await pixels(first),y=await pixels(second);let changed=0;
  for(let i=0;i<x.length;i+=4)if(Math.max(Math.abs(x[i]-y[i]),Math.abs(x[i+1]-y[i+1]),Math.abs(x[i+2]-y[i+2]))>20)changed++;
  return changed;
 },[first.toString('base64'),second.toString('base64')]);
 assert.ok(changedPixels>=10,'Rendered stationary actor changes across real animation frames '+JSON.stringify({label,changedPixels}));
 evidence.changedPixels=changedPixels;evidence.status='passed';
 (a.adventureAnimation??=[]).push(evidence);api.animationEvidence?.(evidence);api.record('adventure animation '+label,a);
 return evidence;
 }catch(error){evidence.status='failed';evidence.error=error.message;throw error;}
 finally{await writeFile(prefix+'.json',JSON.stringify(evidence,null,2));}
}

// The caller supplies ordinary browser input and observed network snapshots.
export function availableHarvestResource(world,state,kind,minimum){
 return world.resources.find(resource=>resource.kind===kind&&state?.resources?.some(value=>value.id===resource.id&&value.available&&value.remaining>=minimum));
}

export function adventureActions(a,api){
 const {world,own,count,until,pause,walkNear,click,pixel,itemPixel,equip,record}=api;
 const sampled=new Set();
 async function stop(){
  if(own(a)?.action==='idle')return;
  const size=await a.page.locator('#canvas').evaluate(c=>({w:c.width,h:c.height}));
  await pixel(a,...hudGeometry(size).stop);
  await until(()=>own(a).action==='idle','stop action');
 }
 async function station(id,changed){
  const s=world.stations.find(s=>s.id===id);
  await walkNear(a,s.x,s.z,2);
  if(id===601||id===602){
   const recipe=world.recipes.find(value=>value.target===id&&value.command==='interact');
   assert.ok(recipe,'Actual base station recipe required');await startStationRecipe(a,api,id,recipe.id);
  }else await click(a,s.x,.7,s.z);
  if((id===601||id===602)&&!sampled.has(id)){
   await captureAdventureAnimation(a,api,id===601?'Work-smelt':'Hammer-anvil','interact',id);sampled.add(id);
  }
  await until(changed,s.kind+' completes');
 }
 async function gather(kind,item,quantity){
  if(count(a,item)>=quantity)return;
  await equip(a,kind==='tree'?'bronze_axe':'bronze_pickaxe');
  let r=availableHarvestResource(world,a.wire.state,kind,sampled.has(kind)?1:2)??availableHarvestResource(world,a.wire.state,kind,1)??world.resources.find(r=>r.kind===kind);
  await walkNear(a,r.x,r.z,2);
  const deadline=Date.now()+100000;
  while(count(a,item)<quantity){
   assert.ok(Date.now()<deadline,'Gather quota '+item);
   if(own(a).action==='idle'){
    const candidate=availableHarvestResource(world,a.wire.state,kind,sampled.has(kind)?1:2)??availableHarvestResource(world,a.wire.state,kind,1);
    if(candidate&&candidate.id!==r.id){r=candidate;await walkNear(a,r.x,r.z,2);}
    const received=a.wire.state.resources.find(value=>value.id===r.id);
    if(!received?.available){await pause(300);continue;}
    const timedCycle=received.remaining>=2;
    await click(a,r.x,kind==='tree'?1.5:.5,r.z);
    if(!sampled.has(kind)&&timedCycle){await captureAdventureAnimation(a,api,kind==='tree'?'Chop-tree':'Mine-ore','gather',r.id);sampled.add(kind);}
   }
   await pause(300);
  }
  await stop();
 }
 return {stop,station,gather};
}

export async function qualifyAdventure(a,api){
 const {world,own,count,until,pause,walkNear,click,pixel,itemPixel,equip,record}=api;
 const stage=()=>a.wire.state.adventureStage,result=api.result??{};result.status='failed';
 const {stop,station,gather}=adventureActions(a,api);
 await a.page.setViewportSize({width:1440,height:1000});await pause(400);
 if(stage()===0){
  await gather('tree','log',5);
  await walkNear(a,world.guide.x,world.guide.z,2);await click(a,world.guide.x,1,world.guide.z);
  await until(()=>stage()===1,'repair village');record('adventure repaired village',a);
 }
 assert.equal(stage(),1,'Fresh profile completed only the repair quest');
 await gather('tree','log',2);await gather('ore','ore',4);
 for(const n of [1,2])await station(601,()=>count(a,'copper_bar')>=n);
 await station(602,()=>count(a,'copper_sword')>=1);record('adventure crafted copper sword',a);
 await walkNear(a,world.guide.x,world.guide.z,2);await click(a,world.guide.x,1,world.guide.z);
 await until(()=>stage()===2,'guide sends player to Warden');
 const loaves=wardenBreadStock(own(a).hp);
 assert.ok(count(a,'coin')>=loaves*2,'Actual coins cover two battle loaves and any required pre-healing');
 for(let n=1;n<=loaves;n++)await station(603,()=>count(a,'bread')>=n);
 while(own(a).hp<100){const bread=count(a,'bread');await itemPixel(a,'bread');await until(()=>count(a,'bread')===bread-1,'eat before battle');await pause(1100);}
 await equip(a,'copper_sword');const w=world.warden;
 await walkNear(a,w.x,w.z,2);
 result.warden={};await qualifyWardenBattle(a,{...api,stop,result:result.warden});record('adventure Warden warning, dodge, opening and exact reward',a);
 await walkNear(a,world.guide.x,world.guide.z,2);await click(a,world.guide.x,1,world.guide.z);
 await until(()=>stage()===4,'story reward');record('adventure story complete',a);
 const complete={coins:count(a,'coin'),xp:own(a).xp};await pause(1200);
 await click(a,world.guide.x,1,world.guide.z);await pause(1500);
 assert.equal(count(a,'coin'),complete.coins,'Story reward cannot repeat');assert.equal(own(a).xp,complete.xp);
 await gather('tree','log',3);await gather('ore','ore',2);
 const contract={logs:count(a,'log'),ore:count(a,'ore'),coins:count(a,'coin'),xp:own(a).xp,n:a.wire.state.contractsCompleted};
 await station(604,()=>a.wire.state.contractsCompleted===contract.n+1);
 assert.equal(count(a,'log'),contract.logs-3);assert.equal(count(a,'ore'),contract.ore-2);
 assert.equal(count(a,'coin'),contract.coins+10);assert.equal(own(a).xp,contract.xp+40);record('adventure repeatable contract',a);
 const player=a.wire.state.you,coins=count(a,'coin');
 await a.page.screenshot({path:api.screenshot});
 await a.page.reload();await a.page.waitForFunction(()=>aetherRuntime.rendererReady);
 a.wire.state=null;a.wire.welcome=null;await a.page.locator('#start').click();
 await until(()=>a.wire.welcome&&a.wire.state,'adventure reload reconnect');
 assert.equal(a.wire.state.you,player);assert.equal(stage(),4);assert.equal(a.wire.state.contractsCompleted,contract.n+1);assert.equal(count(a,'coin'),coins);
 record('adventure reload preserved',a);
 for(const command of ['interact','eat'])assert.ok(a.wire.commands.includes(command),'Real client sent '+command);
 result.status='passed';return result;
}
