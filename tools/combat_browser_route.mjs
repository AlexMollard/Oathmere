import assert from 'node:assert/strict';
import path from 'node:path';
import {chooseHudTab,showWorldHud} from './qualification_ui.mjs';

const fields=['phase','target','sequence','startTick','impactTick','recoveryEndTick','outcome','damage','style'];
const privateFields=['inventory','xp','inventorySlots','slotsUsed','pendingCoins','bagSlots','skills','skillXp','legacyXp','adventureStage','contractsCompleted'];
export function worldClickHudRects(geometry,visibility){
 // The Ember ribbon and XP pill (absent below desktop / when too narrow) also take pointer input.
 const rectangles=[geometry.map,geometry.region,geometry.objectiveRect,geometry.bottom,geometry.activity,geometry.ribbon,geometry.xpPill];
 if(visibility){
  assert.equal(typeof geometry.compact,'boolean','Selected compiled HUD layout must expose compact mode');
  assert.ok(!['skillsOpen','journalOpen','gearOpen','appearanceOpen','suppliesOpen','sessionOpen','mapExpanded','contextOpen'].some(key=>visibility[key]),'Ordinary world click cannot bypass an open modal');
  rectangles.push(geometry.vitals,...geometry.tabRects??[]);
 }
 // Match BackpackVisible from the selected game's ordinary closed-modal flow.
 // Without that known flow, retain the conservative historical rectangle.
 if(!visibility||!geometry.compact||visibility.backpackOpen)rectangles.push(geometry.sidebar);
 return rectangles.filter(rect=>Array.isArray(rect)&&rect.length===4&&rect.every(Number.isFinite)&&rect[2]>0&&rect[3]>0);
}
export function tinyWorldHudRects(geometry,visibility){
 const header=[geometry.partyToggleRect,geometry.sessionToggleRect,geometry.controlRects?.[3]];
 assert.ok(header.every(rect=>Array.isArray(rect)&&rect.length===4&&rect.every(Number.isFinite)&&rect[2]>0&&rect[3]>0),'Tiny ground oracle requires actual compiled Party, Menu and Stop rectangles');
 return [...worldClickHudRects(geometry,visibility),geometry.chat?.normal?.panel,...header].filter(rect=>Array.isArray(rect)&&rect.length===4&&rect.every(Number.isFinite)&&rect[2]>0&&rect[3]>0);
}
export function assertCompactCanvas(measurement){
 for(const dimensions of [measurement.backing,measurement.css,measurement.logical])assert.ok(dimensions&&[dimensions.width,dimensions.height].every(value=>Number.isFinite(value)&&value>0),'Actual game canvas dimensions are finite');
 assert.ok(measurement.css.width>=640&&measurement.css.height>=360&&measurement.logical.width>=640&&measurement.logical.height>=360,'Compact game canvas must be at least 640x360 in CSS and authored HUD units');
 assert.equal(measurement.compact,true,'Actual authored layout must be compact');
 return measurement;
}
export async function measureGameCanvas(client,hudLayout){
 const canvas=client.page.locator('#canvas'),css=await canvas.boundingBox(),backing=await canvas.evaluate(c=>({width:c.width,height:c.height}));
 const geometry=await hudLayout(client);
 return {viewport:client.page.viewportSize(),backing,css,logical:{width:backing.width/geometry.scale,height:backing.height/geometry.scale},hudScale:geometry.scale,displayScale:geometry.size?.displayScale,compact:geometry.compact};
}
export async function qualifyTinyHud(client,api){
 const {own,key,pixel,pause,hudLayout,logs,result={}}=api;
 Object.assign(result,{status:'failed',scope:'Tiny 416x234 HUD and blocked-camera input qualification with ordinary ground movement; not compact combat qualification',combatQualified:false,visualReview:'pending',captures:[]});
 const before=JSON.stringify(own(client)),commands=client.wire.commandPackets.length,originalVisibility=client.qualificationHudVisibility,originalTracking=client.qualificationTrackHudVisibility;
 const economic=actor=>JSON.stringify({hp:actor.hp,xp:actor.xp,inventory:actor.inventory,equipment:actor.equipment});
 const economy=economic(own(client));client.qualificationTrackHudVisibility=true;
 try{
  await client.page.setViewportSize({width:640,height:360});await pause(450);
  await showWorldHud(client,{key,pixel,pause,layout:()=>hudLayout(client)});
  const canvas=await measureGameCanvas(client,hudLayout);
  assert.ok(Math.abs(canvas.css.width-416)<1&&Math.abs(canvas.css.height-234)<1,'Tiny route must capture the actual hosted 416x234 game stage');
  assert.equal(client.wire.commandPackets.length,commands,'Tiny HUD capture emits no gameplay intent');
  assert.equal(JSON.stringify(own(client)),before,'Tiny HUD viewing preserves authoritative player state');
  assert.equal(typeof api.tinyCameraChecks,'function','Tiny route requires actual blocked camera gesture and independent ground oracle');
  result.cameraControls={status:'failed',checks:[]};await api.tinyCameraChecks(client,result.cameraControls);
  assert.equal(result.cameraControls.status,'passed');
  assert.ok(client.wire.commandPackets.slice(commands).every(packet=>packet.type==='move'),'Tiny camera qualification emits only ordinary ground movement');
  assert.equal(economic(own(client)),economy,'Tiny camera input preserves health, XP and belongings');
  const screenshot=path.join(logs,'webgpu-tiny-world-hud.jpg');
  await client.page.screenshot({path:screenshot,clip:canvas.css,type:'jpeg',quality:85,scale:'css'});
  result.canvas=canvas;result.captures.push({path:screenshot,canvas,visualReview:'pending'});result.status='passed';return result;
 }catch(error){result.error=error.message;throw error;}
 finally{client.qualificationHudVisibility=originalVisibility;client.qualificationTrackHudVisibility=originalTracking;}
}
export function validateMelee(value){
 assert.ok(value&&typeof value==='object','Receiving server must expose authoritative melee metadata');
 assert.deepEqual(Object.keys(value).sort(),[...fields].sort(),'Exact public melee descriptor');
 for(const key of ['target','sequence','startTick','impactTick','recoveryEndTick','damage'])assert.ok(Number.isSafeInteger(value[key])&&value[key]>=0,'Bounded melee '+key);
 assert.ok(['idle','windup','recovery'].includes(value.phase));assert.ok(['none','hit','miss','cancelled'].includes(value.outcome));
 assert.ok(['body','unarmed','sword','axe','pickaxe'].includes(value.style),'Bounded public animation family');
 assert.equal(value.damage>0,value.outcome==='hit','Only a resolved hit has positive actual damage');
 if(value.sequence===0)assert.ok(value.phase==='idle'&&value.target===0&&value.startTick===0&&value.impactTick===0&&value.recoveryEndTick===0&&value.outcome==='none'&&value.damage===0,'Zero idle melee has no invented event');
 else assert.ok(value.target>0&&value.sequence===value.startTick&&value.startTick<value.impactTick&&value.impactTick<value.recoveryEndTick&&value.recoveryEndTick-value.startTick<=200,'Valid authoritative melee deadlines');
 return value;
}
function actorSummary(actor){
 return {id:actor.id,x:actor.x,z:actor.z,hp:actor.hp,xp:actor.xp,action:actor.action,melee:structuredClone(validateMelee(actor.melee)),lastDeathTick:actor.lastDeathTick??0,hit:actor.hit?structuredClone(actor.hit):undefined,equipment:structuredClone(actor.equipment??[])};
}
export class CombatLedger{
 constructor({maximum=6000,target}={}){
  assert.ok(Number.isInteger(maximum)&&maximum>0&&maximum<=12000);this.maximum=maximum;this.target=target;this.samples=[];this.errors=[];this.dropped=0;this.observers=new Set();
 }
 observe(packet){
  if(packet.type!=='state')return;
  try{
   for(const actor of packet.players)if(actor.id!==packet.you)assert.ok(privateFields.every(key=>!(key in actor)),'Remote actors expose no private progression');
   const sample={tick:packet.tick,you:packet.you,players:packet.players.map(actorSummary),enemies:packet.enemies.map(enemy=>({...actorSummary(enemy),alive:enemy.alive,maxHp:enemy.maxHp})),coins:packet.players.find(p=>p.id===packet.you)?.inventory?.find(i=>i.item==='coin')?.count??0,combatXp:packet.skills?.combat??0};
   if(this.samples.at(-1)?.tick>=sample.tick)return;
   if(this.samples.length===this.maximum){this.samples.shift();this.dropped++;}
   this.samples.push(sample);for(const observer of this.observers)observer(sample);
  }catch(error){if(this.errors.length<16)this.errors.push(error.message);}
 }
}
export function assertCycleImpacts(samples,player,target,sequence,{damage}={}){
 const relevant=samples.filter(s=>s.players.find(p=>p.id===player)?.melee?.sequence===sequence);
 assert.ok(relevant.length>0,'Receiving ledger contains the selected cycle');
 const first=relevant[0],cycle=first.players.find(p=>p.id===player).melee;
 assert.equal(cycle.target,target);assert.equal(cycle.impactTick-cycle.startTick,9);assert.equal(cycle.recoveryEndTick-cycle.startTick,32);
 const hpBefore=first.enemies.find(e=>e.id===target).hp;
 for(const sample of relevant.filter(s=>s.tick<cycle.impactTick))assert.equal(sample.enemies.find(e=>e.id===target).hp,hpBefore,'No enemy HP damage before impact deadline');
 const resolved=relevant.find(s=>s.players.find(p=>p.id===player).melee.outcome==='hit');
 assert.ok(resolved&&resolved.tick>=cycle.impactTick,'One authoritative contact resolves at or after its deadline');
 const event=resolved.players.find(p=>p.id===player).melee;
 if(damage!==undefined)assert.equal(event.damage,damage,'Actual damage matches ordinary equipped or unarmed damage');
 for(const sample of relevant.filter(s=>s.tick>=cycle.impactTick))assert.equal(sample.enemies.find(e=>e.id===target).hp,hpBefore-event.damage,'Exactly one impact per cycle');
 return {player,target,sequence,startTick:cycle.startTick,impactTick:cycle.impactTick,recoveryEndTick:cycle.recoveryEndTick,observedImpactTick:resolved.tick,damage:event.damage,hpBefore,hpAfter:hpBefore-event.damage};
}

export async function qualifyRecoveredRematch(client,api){
 const {world,own,count,until,equip,click,stop,result={}}=api,target=world.slime.id,actor=()=>own(client),enemy=()=>client.wire.state.enemies.find(value=>value.id===target),commandStart=client.wire.commandPackets.length;
 const snapshot=()=>({tick:client.wire.state.tick,hp:actor().hp,xp:actor().xp,coins:count(client,'coin'),combatXp:client.wire.state.skills.combat,lastDeathTick:actor().lastDeathTick});
 Object.assign(result,{status:'failed',scope:'Separate ordinary recovery, reequip and return-to-play rematch',before:snapshot()});
 const safe=()=>assert.equal(actor().lastDeathTick,result.before.lastDeathTick,'Recovered sword rematch must not cause another death');
 try{
  assert.equal(result.before.hp,100,'Rematch begins with actual recovered health');
  await api.openBackpack(client);await equip(client,'bronze_sword');
  assert.ok(actor().equipment.some(value=>value.slot==='weapon'&&value.item==='bronze_sword'),'Ordinary starter sword is really equipped after recovery');
  await api.closePanels(client);await api.atlasApproach(client,world.slime);
  await until(()=>{safe();return !!enemy();},'receiving rematch slime after ordinary Atlas return');
  assert.ok(enemy().alive&&enemy().hp>0&&enemy().hp<enemy().maxHp,'Finish the actual wounded living slime without resetting its fixture');
  result.target={id:target,hp:enemy().hp,maxHp:enemy().maxHp,tick:client.wire.state.tick};
  const start=client.wire.commandPackets.length;await click(client,world.slime.x,.5,world.slime.z);
  await until(()=>client.wire.commandPackets.length>start,'ordinary recovery rematch attack packet');
  assert.equal(client.wire.commandPackets[start].type,'attack');assert.equal(client.wire.commandPackets[start].target,target);
  await until(()=>{safe();return !enemy()?.alive;},'held recovered sword rematch finishes wounded slime',30);
  await until(()=>{safe();return count(client,'coin')===result.before.coins+2&&actor().xp===result.before.xp+30;},'separate exact rematch reward');
  const rewardTick=client.wire.state.tick;
  await until(()=>{safe();return client.wire.state.tick>=rewardTick+20;},'rematch reward replay observation');
  result.after=snapshot();result.reward={coins:result.after.coins-result.before.coins,xp:result.after.xp-result.before.xp,combatXp:result.after.combatXp-result.before.combatXp};
  assert.deepEqual(result.reward,{coins:2,xp:30,combatXp:30},'Cleanup/rematch grants its own exact additional reward once');
  await stop();assert.equal(actor().action,'idle','Rematch ends stopped');
  assert.ok(client.wire.commandPackets.slice(commandStart).every(packet=>['equip','move','attack','stop'].includes(packet.type)),'Recovery rematch uses only ordinary equipment, travel and combat controls');
  result.status='passed';return result;
 }catch(error){result.error=error.message;throw error;}
 finally{
  if(actor()?.action!=='idle')await stop();
  result.packets=structuredClone(client.wire.commandPackets.slice(commandStart));
 }
}

// Ordinary input and receiving wire only. Pixel files are evidence for review;
// this route never labels their animation/contact quality as visually verified.
export async function qualifyCombat(client,api){
 const {world,own,count,until,pause,pixel,key,equip,click,hudLayout,logs,result={}}=api;
 Object.assign(result,{status:'failed',scope:'Ordinary slime combat; Warden and full graphics quality remain outside this route',visualReview:'pending',captures:[],cycles:[],checks:{},sources:['Ordinary mouse/keyboard input','Every received state packet','Fast JPEG phase captures']});
 const originalObserver=client.wire.combatObserver,originalVisibility=client.qualificationHudVisibility,originalTracking=client.qualificationTrackHudVisibility,ledger=new CombatLedger({target:world.slime.id}),pending=new Set();
 const target=world.slime.id,enemy=()=>client.wire.state.enemies.find(e=>e.id===target),actor=()=>own(client),id=()=>client.wire.state.you;
 const layout=async()=>hudLayout(client),navigation={key,pixel,pause,layout};
 let began=false;
 async function canvasMeasurement(){
  return await measureGameCanvas(client,hudLayout);
 }
 function observe(packet){originalObserver?.(packet);ledger.observe(packet);}
 function check(){assert.deepEqual(ledger.errors,[],'All receiving combat metadata and privacy validate');}
 async function stop(){
  if(actor()?.action==='idle'){check();return;}
  await pixel(client,...(await layout()).stop);await until(()=>actor()?.action==='idle','combat Stop acknowledgement');check();
 }
 async function fastCapture(label,{full=false,sequence,phase}={}){
  const canvas=client.page.locator('#canvas'),rect=await canvas.boundingBox();
  const width=full?rect.width:Math.min(520,rect.width),height=full?rect.height:Math.min(420,rect.height);
  const clip={x:rect.x+(rect.width-width)/2,y:rect.y+(rect.height-height)/2,width,height};
  const before={tick:client.wire.state.tick,actor:actorSummary(actor()),enemy:structuredClone(enemy()??null)};
  if(sequence!==undefined)assert.equal(before.actor.melee.sequence,sequence,'Phase capture still belongs to the selected authoritative cycle');
  if(phase)assert.equal(before.actor.melee.phase,phase,'Phase capture request remains inside its authoritative phase');
  const filename=path.join(logs,'webgpu-combat-'+label+'.jpg');
  await client.page.screenshot({path:filename,clip,type:'jpeg',quality:72,scale:'css'});
  const capture={label,path:filename,clip,canvas:await canvasMeasurement(),before,after:{tick:client.wire.state.tick,actor:actorSummary(actor()),enemy:structuredClone(enemy()??null)},visualReview:'pending'};
  result.captures.push(capture);return capture;
 }
 function armPhases(label,minimumSequence=0){
  let sequence=0,impact=false;const jobs=[];
  function schedule(name,delay=0,phase='recovery'){
   const selected=sequence;
   const job=(async()=>{if(delay)await pause(delay);return await fastCapture(label+'-'+name,{sequence:selected,phase});})();
   pending.add(job);jobs.push(job);job.catch(error=>{if(ledger.errors.length<16)ledger.errors.push('Phase capture: '+error.message);}).finally(()=>pending.delete(job));
  }
  const observer=sample=>{
   const melee=sample.players.find(p=>p.id===sample.you)?.melee;
   if(!sequence&&melee?.phase==='windup'&&melee.sequence>minimumSequence){sequence=melee.sequence;schedule('windup',150,'windup');}
   if(sequence&&melee?.sequence===sequence&&melee.outcome==='hit'&&!impact){impact=true;schedule('contact',150);schedule('recovery',450);ledger.observers.delete(observer);}
  };
  ledger.observers.add(observer);
  return {get sequence(){return sequence;},finish:async()=>{await Promise.all(jobs);ledger.observers.delete(observer);assert.ok(sequence&&impact,'Phase capture includes real windup and resolved impact');}};
 }
 async function hitTarget(){
  const before=client.wire.commandPackets.length;await click(client,world.slime.x,.5,world.slime.z);
  await until(()=>client.wire.commandPackets.length>before,'ordinary slime attack packet');
  const command=client.wire.commandPackets[before];assert.equal(command.type,'attack');assert.equal(command.target,target);
  return command;
 }
 async function reclick(){
  const point=client.lastProjection?.screen;assert.ok(point?.length===2,'Actual first-hit projection available for bounded reclick');
  const before=client.wire.commandPackets.length;await pixel(client,...point);
  await until(()=>client.wire.commandPackets.length>before,'ordinary same-target reclick');
  const command=client.wire.commandPackets[before];assert.equal(command.type,'attack');assert.equal(command.target,target);return command;
 }
 try{
  validateMelee(actor()?.melee);assert.equal(typeof api.atlasApproach,'function','Ordinary Atlas approach helper required');
  assert.equal(count(client,'coin'),0,'Fresh qualification profile has no coins');assert.equal(actor().xp,0,'Fresh qualification profile has no XP');
  client.wire.combatObserver=observe;ledger.observe(client.wire.state);check();began=true;client.qualificationTrackHudVisibility=true;
  await showWorldHud(client,navigation);await stop();await chooseHudTab(client,'bag',navigation);await equip(client,'bronze_sword');await showWorldHud(client,navigation);
  await api.atlasApproach(client,world.slime);
  await until(()=>!!enemy(),'receiving slime interest after Atlas travel');
  assert.ok(!enemy().alive||enemy().hp===enemy().maxHp,'A living partially damaged slime must be finished through ordinary play before a fresh measured encounter; this route never replenishes it');
  await until(()=>enemy()?.alive&&enemy().hp===enemy().maxHp,'ordinary full slime respawn',(world.slime.respawnSeconds??30)+10);
  assert.ok(!client.wire.state.players.some(p=>p.id!==id()&&p.action==='attack'&&p.melee?.target===target),'Slime qualification needs an uncontested ordinary encounter');
  await until(()=>actor().action==='idle','Atlas approach settled');
  if(api.frontView)result.frontView=await api.frontView(client);
  const baseline={tick:client.wire.state.tick,hp:actor().hp,xp:actor().xp,coins:count(client,'coin'),combatXp:client.wire.state.skills?.combat??0,player:id()};
  result.normalCanvas=await canvasMeasurement();
  result.baseline=baseline;const commandStart=client.wire.commandPackets.length,phases=armPhases('sword');
  await hitTarget();await until(()=>phases.sequence>0,'first authoritative sword windup');
  const first=structuredClone(actor().melee);await reclick();
  assert.equal(actor().melee.sequence,first.sequence,'Same-target reclick preserves the active cycle');
  await until(()=>ledger.samples.some(s=>s.players.find(p=>p.id===id()).melee.sequence===first.sequence&&s.players.find(p=>p.id===id()).melee.outcome==='hit'),'first sword contact');
  await phases.finish();check();
  await until(()=>actor().melee.phase==='windup'&&actor().melee.sequence>first.sequence,'held attack begins next windup');
  const cancelled=structuredClone(actor().melee),hpBeforeCancel=enemy().hp;
  assert.equal(cancelled.startTick-first.startTick,32,'Held attacks use exact thirty-two-tick cadence');
  await stop();
  assert.equal(actor().melee.sequence,cancelled.sequence);assert.equal(actor().melee.outcome,'cancelled','Stop acknowledges pre-impact cancellation');
  assert.ok(client.wire.state.tick<cancelled.impactTick,'Stop arrived before the selected impact deadline');
  await reclick();
  await until(()=>client.wire.state.tick>=cancelled.recoveryEndTick-1,'reserved recovery boundary');
  assert.equal(enemy().hp,hpBeforeCancel,'Stop and early reclick cannot bypass reserved recovery or apply cancelled damage');
  await until(()=>actor().melee.sequence>cancelled.sequence,'fresh full windup after reserved recovery');
  assert.equal(actor().melee.startTick,cancelled.recoveryEndTick,'Reclick cannot restart early');
  await until(()=>!enemy()?.alive,'held sword combat kills slime',30);
  await until(()=>count(client,'coin')===baseline.coins+2&&actor().xp===baseline.xp+30,'exact slime kill reward');
  result.cycles.push(assertCycleImpacts(ledger.samples,id(),target,first.sequence,{damage:6}));
  const afterKill={tick:client.wire.state.tick,hp:actor().hp,xp:actor().xp,coins:count(client,'coin'),combatXp:client.wire.state.skills.combat};
  assert.equal(afterKill.combatXp-baseline.combatXp,30);await until(()=>client.wire.state.tick>=afterKill.tick+20,'one-time reward observation');
  assert.equal(count(client,'coin'),afterKill.coins);assert.equal(actor().xp,afterKill.xp);result.sword={cancelled,hpBeforeCancel,afterKill,packets:structuredClone(client.wire.commandPackets.slice(commandStart))};
  await fastCapture('sword-kill-normal',{full:true});
  Object.assign(result.checks,{serverWindup:true,exactCycle:true,reclickStable:true,cancelledImpact:true,recoveryReserved:true,heldKillRewardOnce:true,privateProgress:true});
  await stop();await client.page.setViewportSize({width:900,height:650});await pause(450);
  result.compactCanvas=assertCompactCanvas(await canvasMeasurement());
  await chooseHudTab(client,'gear',navigation);const gear=await layout();
  assert.ok(Array.isArray(gear.gear?.weapon),'Compiled ordinary gear weapon picker required');
  await pixel(client,...gear.gear.weapon);await until(()=>!actor().equipment.some(e=>e.slot==='weapon'),'ordinary unequip for unarmed combat');
  await showWorldHud(client,navigation);
  await until(()=>enemy()?.alive&&enemy().hp===enemy().maxHp,'slime respawn for ordinary unarmed attempt',(world.slime.respawnSeconds??30)+10);
  const unarmedBefore={tick:client.wire.state.tick,hp:actor().hp,xp:actor().xp,coins:count(client,'coin'),lastDeathTick:actor().lastDeathTick};
  const punch=armPhases('punch',actor().melee.sequence);await hitTarget();
  await until(()=>punch.sequence>0,'unarmed authoritative windup');await until(()=>actor().melee.sequence===punch.sequence&&actor().melee.outcome==='hit','unarmed contact');await punch.finish();
  result.cycles.push(assertCycleImpacts(ledger.samples,id(),target,punch.sequence,{damage:2}));
  await fastCapture('punch-health-compact',{full:true});
  await until(()=>actor().lastDeathTick>unarmedBefore.lastDeathTick,'ordinary unarmored unarmed defeat and recovery',35);
  assert.equal(actor().action,'idle');assert.equal(actor().hp,100);assert.equal(count(client,'coin'),unarmedBefore.coins);assert.equal(actor().xp,unarmedBefore.xp);
  assert.ok(Math.hypot(actor().x-world.spawn.x,actor().z-world.spawn.z)<.05,'Death recovers at actual authoritative spawn');
  await fastCapture('death-recovery-compact',{full:true});
  result.unarmed={before:unarmedBefore,after:{tick:client.wire.state.tick,hp:actor().hp,xp:actor().xp,coins:count(client,'coin'),lastDeathTick:actor().lastDeathTick},viewport:client.page.viewportSize()};
  Object.assign(result.checks,{unarmed:true,deathRecovery:true,compactCaptures:true});check();
  result.cleanupRematch={};await qualifyRecoveredRematch(client,{world,own,count,until,equip,click,stop,atlasApproach:api.atlasApproach,openBackpack:()=>chooseHudTab(client,'bag',navigation),closePanels:()=>showWorldHud(client,navigation),result:result.cleanupRematch});
  await fastCapture('recovery-rematch-complete',{full:true});
  result.checks.recoveryReturnToPlay=true;check();
  const packets=client.wire.commandPackets.slice(commandStart);assert.ok(packets.every(p=>['move','stop','attack','equip','unequip'].includes(p.type)),'Combat route sends only ordinary bounded gameplay actions');
  result.status='passed';return result;
 }catch(error){result.error=error.message;throw error;}
 finally{
  ledger.observers.clear();await Promise.allSettled([...pending]);
  result.ledger={maximum:ledger.maximum,dropped:ledger.dropped,errors:[...ledger.errors],samples:ledger.samples};
  let cleanupFailure;
  if(began)await stop().catch(error=>{cleanupFailure=error;result.cleanupError=error.message;result.status='failed';});
  client.wire.combatObserver=originalObserver;
  client.qualificationHudVisibility=originalVisibility;client.qualificationTrackHudVisibility=originalTracking;
  if(cleanupFailure)throw cleanupFailure;
 }
}
