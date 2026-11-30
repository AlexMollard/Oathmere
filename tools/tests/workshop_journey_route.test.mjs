import test from 'node:test';
import assert from 'node:assert/strict';
import {readFile} from 'node:fs/promises';
import {assertSupplyJourneyEligibility,assertFoodSetupBudget,qualifyWorkshopJourney} from '../workshop_journey_route.mjs';

const eligible={stage:2,bread:0,coins:1,warden:{x:31.5,z:-26.5},actor:{hp:100,x:.5,z:-9.5,action:'idle',equipment:[{slot:'weapon',item:'copper_sword'}]}};
test('earned supply objective accepts one natural kill but rejects full supplies, missing blade or active battle',()=>{
 assert.doesNotThrow(()=>assertSupplyJourneyEligibility(eligible));assert.doesNotThrow(()=>assertSupplyJourneyEligibility({...eligible,coins:3}));
 for(const change of [{coins:4},{bread:1},{stage:1},{actor:{...eligible.actor,hp:0}},{actor:{...eligible.actor,action:'attack'}},{actor:{...eligible.actor,equipment:[]}},{actor:{...eligible.actor,x:31.5,z:-26.5}}])assert.throws(()=>assertSupplyJourneyEligibility({...eligible,...change}));
});
test('food setup budget preserves survival, actual rewards and fewer than four coins',()=>{
 const before={coins:1,xp:100,combatXp:0,lastDeathTick:0};
 for(const kills of [0,1])assert.doesNotThrow(()=>assertFoodSetupBudget(before,{coins:1+2*kills,xp:100+30*kills,combatXp:30*kills,lastDeathTick:0,hp:100}));
 for(const change of [{coins:5,xp:160,combatXp:60},{hp:0},{lastDeathTick:20},{xp:101},{coins:2}])assert.throws(()=>assertFoodSetupBudget(before,{coins:1,xp:100,combatXp:0,lastDeathTick:0,hp:100,...change}));
});
test('ordinary continuation reuses adventure work, takes committed hits before food, and proves Journal plus move-only Travel',async()=>{
 const world={guide:{x:2.5,z:0},slime:{id:201,x:24.5,z:-16.5},warden:{x:31.5,z:-26.5},landmarks:[]};
 const actor={id:1,x:7.75,z:-3,hp:100,maxHp:100,xp:100,lastDeathTick:0,action:'idle',equipment:[]},bag={log:0,ore:0,copper_bar:1,copper_sword:0,bread:0,coin:5};
 const enemy={id:201,alive:true,hp:30,maxHp:30,melee:{phase:'idle',sequence:0,target:0}},calls=[];let ownRecoveryEnd=0,recoveryWaits=0;
 const client={camera:{yaw:45},wire:{state:{tick:100,adventureStage:1,skills:{combat:0},enemies:[]},commandPackets:[]},page:{locator:()=>({boundingBox:async()=>({x:0,y:0,width:1280,height:720}),evaluate:async()=>({width:1280,height:720})}),screenshot:async options=>{calls.push('photo:'+options.path);}}};
 const packet=(type,extra={})=>client.wire.commandPackets.push({type,...extra});
 const geometry={tabs:{skills:[10,10],journal:[20,10],bag:[30,10]},detailClose:[40,10],journeyTrack:[50,10],mapControls:[[0,0],[0,0],[0,0],[0,0],[0,0],[60,10]]};
 const actions={gather:async(kind,item,quota)=>{calls.push('gather:'+item);bag[item]=Math.max(bag[item],quota);},station:async(id,done)=>{calls.push('station:'+id);packet('interact',{target:id});if(id===601){bag.log--;bag.ore-=2;bag.copper_bar++;actor.xp+=20;}if(id===602){bag.copper_bar-=2;bag.copper_sword++;actor.xp+=30;}if(id===603){bag.coin-=2;bag.bread++;}assert.ok(done());},stop:async()=>{if(actor.action==='idle')return;calls.push('stop');packet('stop');actor.action='idle';actor.melee={phase:'idle',recoveryEndTick:0};client.wire.state.tick=enemy.melee.impactTick;actor.hp-=8;actor.hit={tick:client.wire.state.tick,damage:8};enemy.melee.phase='recovery';}};
 const result={};await qualifyWorkshopJourney(client,{world,own:()=>actor,count:(_,item)=>bag[item]??0,actions,logs:'recorded',result,record:()=>{},pause:async()=>{},until:async(predicate,label)=>{if(label==='received own reserved recovery boundary before idle Eat'){assert.equal(predicate(),false,'victim damage arrives before reserved player cooldown ends');assert.equal(calls.filter(value=>value==='eat').length,recoveryWaits,'no bread input while cooldown remains');client.wire.state.tick=ownRecoveryEnd-1;assert.equal(predicate(),false,'one tick early is still rejected');client.wire.state.tick=ownRecoveryEnd;recoveryWaits++;}assert.ok(predicate());},hudLayout:async()=>geometry,key:async()=>{},
  equip:async(_,item)=>{calls.push('equip:'+item);actor.equipment=[{slot:'weapon',item}];packet('equip',{item});},
  walkNear:async(_,x,z)=>{calls.push('walk');actor.x=x;actor.z=z;actor.action='idle';packet('move',{x,z});if(x===world.slime.x)client.wire.state.enemies=[enemy];},
  click:async(_,x)=>{if(x===world.guide.x){packet('talk',{target:101});client.wire.state.adventureStage=2;}else{calls.push('attack');packet('attack',{target:201});actor.action='attack';client.wire.state.tick+=20;ownRecoveryEnd=client.wire.state.tick+32;actor.melee={phase:'windup',sequence:client.wire.state.tick,startTick:client.wire.state.tick,impactTick:client.wire.state.tick+9,recoveryEndTick:ownRecoveryEnd,target:201};enemy.melee={phase:'windup',sequence:client.wire.state.tick,startTick:client.wire.state.tick,impactTick:client.wire.state.tick+6,target:actor.id};}},
  itemPixel:async(_,item)=>{assert.equal(item,'bread');assert.ok(client.wire.state.tick>=ownRecoveryEnd,'idle Eat must not be emitted before the received player recovery boundary');assert.ok(actor.hp<100,'Food must not be consumed at full health');calls.push('eat');packet('eat',{item});bag.bread--;actor.hp=Math.min(100,actor.hp+25);},
  pixel:async(_,x)=>{if(x===60)packet('move',{x:world.slime.x,z:world.slime.z});}
 });
 assert.equal(result.status,'passed');assert.equal(bag.bread,0);assert.equal(bag.coin,1);assert.deepEqual(result.journalPackets,[]);assert.deepEqual(result.travel.packets.map(p=>p.type),['move']);
 assert.ok(calls.indexOf('station:601')<calls.indexOf('station:602'));assert.equal(calls.filter(c=>c==='eat').length,2);
 assert.deepEqual(calls.filter(c=>['attack','stop','eat'].includes(c)),['attack','stop','eat','attack','stop','eat']);
 assert.equal(result.food.every(receipt=>receipt.hit.damage>0&&receipt.after.hp>receipt.before.hp),true);
 assert.equal(result.captures.length,2);assert.equal(result.captures.every(c=>c.visualReview==='pending'),true);
 assert.equal(client.wire.state.enemies.length,1,'Unknown distant Slime becomes visible only after ordinary approach');
 assert.equal(recoveryWaits,2,'both idle Eat inputs wait the captured player boundary even after Stop clears current melee');
});
test('continuation remains opt-in and uses compiled selected-source Journal footer, no private gameplay bridge',async()=>{
 const helper=await readFile(new URL('../workshop_journey_route.mjs',import.meta.url),'utf8'),route=await readFile(new URL('../workshop_browser_route.mjs',import.meta.url),'utf8'),layout=await readFile(new URL('../hud-layout/Program.cs',import.meta.url),'utf8');
 assert.match(route,/if\(api\.journey===true\)/);assert.ok(route.indexOf("await photo('exterior-restored'")<route.indexOf('await qualifyWorkshopJourney'));
 assert.match(layout,/journeyTrack=Center\(StoryPanelLayout\.Journal/);assert.match(layout,/detailClose,journeyTrack,health/);assert.match(helper,/geometry\.journeyTrack/);
 assert.doesNotMatch(helper,/\.send\(|testBridge|scene\.set|\.wire\.state\.[\w.]+\s*=(?![=>])/);
});
