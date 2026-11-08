import assert from 'node:assert/strict';
import path from 'node:path';
import {writeFile} from 'node:fs/promises';
import {hudGeometry} from './hud_browser_route.mjs';

// Qualification-only screenshots and the existing wire stream; no gameplay bridge.
export async function captureAdventureAnimation(a,api,label,action,targetId){
 const {own,pause}=api,deadline=Date.now()+6000;let previous;
 while(Date.now()<deadline){
  const actor=own(a),activity=a.wire.state?.action;
  if(actor?.action===action&&activity?.phase==='active'&&activity.target===targetId){
   if(previous&&Math.hypot(actor.x-previous.x,actor.z-previous.z)<.005)break;
   previous={x:actor.x,z:actor.z};
  }else previous=undefined;
  await pause(80);
 }
 assert.ok(previous&&Date.now()<deadline,'Bounded stationary active animation '+label);
 const canvas=a.page.locator('#canvas'),rect=await canvas.boundingBox(),size=await canvas.evaluate(c=>({w:c.width,h:c.height}));
 const scale=rect.height/size.h,clip={x:rect.x+rect.width/2-72*scale,y:rect.y+rect.height/2-96*scale,width:144*scale,height:192*scale};
 const directory=path.dirname(api.screenshot),prefix=path.join(directory,'webgpu-adventure-animation-'+label);
 const observe=()=>({tick:a.wire.state.tick,x:own(a).x,z:own(a).z,action:own(a).action,activity:{...a.wire.state.action}});
 const before=observe(),first=await a.page.screenshot({path:prefix+'-a.png',clip});
 await pause(120);
 const second=await a.page.screenshot({path:prefix+'-b.png',clip}),after=observe();
 assert.equal(after.action,action,'Action remains active during rendered proof '+label);assert.equal(after.activity.target,targetId);
 assert.equal(after.activity.phase,'active','Short work proof finishes before receipt '+label);
 assert.ok(Math.hypot(after.x-before.x,after.z-before.z)<.03,'Actor remains stationary for rendered skeletal proof '+label);
 const changedPixels=await a.page.evaluate(async([first,second])=>{
  async function pixels(value){const bitmap=await createImageBitmap(await(await fetch('data:image/png;base64,'+value)).blob());const surface=new OffscreenCanvas(bitmap.width,bitmap.height),context=surface.getContext('2d');context.drawImage(bitmap,0,0);return context.getImageData(0,0,bitmap.width,bitmap.height).data;}
  const x=await pixels(first),y=await pixels(second);let changed=0;
  for(let i=0;i<x.length;i+=4)if(Math.max(Math.abs(x[i]-y[i]),Math.abs(x[i+1]-y[i+1]),Math.abs(x[i+2]-y[i+2]))>20)changed++;
  return changed;
 },[first.toString('base64'),second.toString('base64')]);
 assert.ok(changedPixels>=10,'Rendered stationary actor changes across real animation frames '+JSON.stringify({label,changedPixels}));
 const evidence={label,proof:'rendered stationary actor pixels during authoritative activity; no private browser clip bridge',changedPixels,clip,before,after};
 await writeFile(prefix+'.json',JSON.stringify(evidence,null,2));
 (a.adventureAnimation??=[]).push(evidence);api.animationEvidence?.(evidence);api.record('adventure animation '+label,a);
 return evidence;
}

// The caller supplies ordinary browser input and observed network snapshots.
export async function qualifyAdventure(a,api){
 const {world,own,count,until,pause,walkNear,click,pixel,itemPixel,equip,record}=api;
 const stage=()=>a.wire.state.adventureStage;
 const sampled=new Set();
 async function stop(){
  const size=await a.page.locator('#canvas').evaluate(c=>({w:c.width,h:c.height}));
  await pixel(a,...hudGeometry(size).stop);
  await until(()=>own(a).action==='idle','stop action');
 }
 async function station(id,changed){
  const s=world.stations.find(s=>s.id===id);
  await walkNear(a,s.x,s.z,2);await click(a,s.x,.7,s.z);
  if((id===601||id===602)&&!sampled.has(id)){
   await captureAdventureAnimation(a,api,id===601?'Work-smelt':'Hammer-anvil','interact',id);sampled.add(id);
  }
  await until(changed,s.kind+' completes');
 }
 async function gather(kind,item,quantity){
  if(count(a,item)>=quantity)return;
  await equip(a,kind==='tree'?'bronze_axe':'bronze_pickaxe');
  const r=world.resources.find(r=>r.kind===kind);
  await walkNear(a,r.x,r.z,2);
  const deadline=Date.now()+100000;
  while(count(a,item)<quantity){
   assert.ok(Date.now()<deadline,'Gather quota '+item);
   if(own(a).action==='idle'){
    await click(a,r.x,kind==='tree'?1.5:.5,r.z);
    if(!sampled.has(kind)){await captureAdventureAnimation(a,api,kind==='tree'?'Chop-tree':'Mine-ore','gather',r.id);sampled.add(kind);}
   }
   await pause(300);
  }
  await stop();
 }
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
 const loaves=1+Math.max(0,Math.ceil((90-own(a).hp)/25));
 for(let n=1;n<=loaves;n++)await station(603,()=>count(a,'bread')>=n);
 while(own(a).hp<90){const bread=count(a,'bread');await itemPixel(a,'bread');await until(()=>count(a,'bread')===bread-1,'eat before battle');await pause(1100);}
 await equip(a,'copper_sword');const w=world.warden;
 await walkNear(a,w.x,w.z,2);await click(a,w.x,1,w.z);
 await until(()=>stage()===2&&own(a).action==='attack'&&own(a).hp<=75&&Math.hypot(own(a).x-w.x,own(a).z-w.z)<=1.7,'Warden damages player');
 const before={hp:own(a).hp,bread:count(a,'bread')};await itemPixel(a,'bread');
 await until(()=>count(a,'bread')===before.bread-1,'eat during combat');
 assert.ok(own(a).hp>before.hp,'Food restores health during battle');record('adventure ate in combat',a);
 await until(()=>stage()===3,'Mire Warden defeated',60);record('adventure Warden defeated',a);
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
}
