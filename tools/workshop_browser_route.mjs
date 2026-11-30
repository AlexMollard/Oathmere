import assert from 'node:assert/strict';
import path from 'node:path';
import {adventureActions} from './adventure_browser_route.mjs';
import {showWorldHud} from './qualification_ui.mjs';
import {qualifyWorkshopJourney} from './workshop_journey_route.mjs';

export function insideWorkshop(actor,house){return actor.x>=house.minX&&actor.x<house.maxX&&actor.z>=house.minZ&&actor.z<house.maxZ;}
export function workshopLowerWallPoint(house,cameraPosition){
 assert.ok(house.id===303&&cameraPosition[0]>house.maxX,'Opposite view must face the retained east lower wall');
 return [house.maxX,.3,(house.minZ+house.maxZ)/2];
}

export async function qualifyWorkshop(client,api){
 const {world,own,count,until,pause,click,walkNear,key,pixel,hudLayout,logs,result={}}=api;
 const house=world.buildings.find(value=>value.id===303),furnace=world.stations.find(value=>value.id===601),actor=()=>own(client);
 assert.ok(house?.enterable&&house.facing==='west'&&furnace?.name==='Village furnace','Authored workshop303 and named furnace601 required');
 Object.assign(result,{status:'failed',scope:'Ordinary workshop entry, settled smelting, opposite camera and exterior restoration',visualReview:'pending',captures:[],animation:[]});
 const originalTracking=client.qualificationTrackHudVisibility,originalVisibility=client.qualificationHudVisibility;client.qualificationTrackHudVisibility=true;
 const nav={key,pixel,pause,layout:()=>hudLayout(client)},actions=adventureActions(client,{...api,screenshot:path.join(logs,'webgpu-workshop.png'),animationEvidence:evidence=>result.animation.push(evidence)});
 const door={x:house.minX-1.25,z:(house.minZ+house.maxZ)/2};
 async function photo(label,inside){
  const canvas=client.page.locator('#canvas'),rect=await canvas.boundingBox(),backing=await canvas.evaluate(c=>({width:c.width,height:c.height}));
  const observe=()=>({tick:client.wire.state.tick,x:actor().x,z:actor().z,action:actor().action,inside:insideWorkshop(actor(),house),camera:{...client.camera}}),before=observe();
  assert.equal(before.inside,inside);const filename=path.join(logs,'webgpu-workshop-'+label+'.jpg');
  await client.page.screenshot({path:filename,clip:rect,type:'jpeg',quality:85,scale:'css'});
  const after=observe();assert.equal(after.inside,inside);result.captures.push({label,path:filename,backing,css:rect,before,after,visualReview:'pending'});
 }
 try{
  await client.page.setViewportSize({width:1440,height:1000});await pause(450);await showWorldHud(client,nav);
  await key(client,'Home',100);client.camera={yaw:225,pitch:42,distance:18,fov:45};
  const party=(await hudLayout(client)).partyToggleRect;assert.ok(Array.isArray(party)&&party.length===4,'Compiled actual Party control required');
  const partyCommands=client.wire.commandPackets.length,partyPoint=[party[0]+party[2]/2,party[1]+party[3]/2];
  await pixel(client,...partyPoint);await pause(150);await photo('empty-party-open',false);
  await pixel(client,...partyPoint);await pause(150);await photo('empty-party-closed',false);
  await pixel(client,...partyPoint);await pause(100);await key(client,'Escape',100);
  assert.equal(client.wire.commandPackets.length,partyCommands,'Empty Party help and Escape send no gameplay command');result.partyHelp={commandDelta:0,expectedCopy:['PARTY 0/4 (* leader)','Right-click player: Invite'],visualReview:'pending'};
  if(client.wire.state.adventureStage===0){await actions.gather('tree','log',5);await walkNear(client,world.guide.x,world.guide.z,2);await click(client,world.guide.x,1,world.guide.z);await until(()=>client.wire.state.adventureStage===1,'ordinary village repair for workshop');}
  assert.equal(client.wire.state.adventureStage,1,'Workshop route uses only ordinary fresh repair progress');
  await actions.gather('tree','log',1);await actions.gather('ore','ore',2);await actions.stop();
  await showWorldHud(client,nav);await walkNear(client,door.x,door.z,.5);await photo('exterior-before',false);
  await walkNear(client,furnace.x,furnace.z,1.6);await until(()=>actor().action==='idle'&&insideWorkshop(actor(),house),'ordinary workshop303 entry');await photo('interior-default',true);
  const before={logs:count(client,'log'),ore:count(client,'ore'),bars:count(client,'copper_bar'),xp:actor().xp,coins:count(client,'coin')},start=client.wire.commandPackets.length;
  await actions.station(601,()=>count(client,'copper_bar')===before.bars+1);
  assert.ok(client.wire.commandPackets.slice(start).some(packet=>packet.type==='interact'&&packet.target===601),'Actual named furnace601 receives the ordinary station interaction');
  assert.deepEqual([count(client,'log'),count(client,'ore'),count(client,'copper_bar'),actor().xp,count(client,'coin')],[before.logs-1,before.ore-2,before.bars+1,before.xp+20,before.coins],'Actual smelt exchange preserves authored recipe');result.smelt={before,after:{tick:client.wire.state.tick,logs:count(client,'log'),ore:count(client,'ore'),bars:count(client,'copper_bar'),xp:actor().xp}};
  await actions.stop();const orbitCommands=client.wire.commandPackets.length;result.opposite=await api.frontView(client);assert.equal(client.wire.commandPackets.length,orbitCommands,'Opposite camera orbit emits no gameplay command');await photo('interior-opposite',true);
  result.lowerWall=await api.examineLowerWall(client,house,photo);
  await walkNear(client,door.x,door.z,.5);await until(()=>actor().action==='idle'&&!insideWorkshop(actor(),house),'ordinary workshop exit');await photo('exterior-restored',false);
  if(api.journey===true){result.journey={};await qualifyWorkshopJourney(client,{...api,actions,result:result.journey});}
  result.status='passed';return result;
 }catch(error){result.error=error.message;throw error;}
 finally{await actions.stop();client.qualificationTrackHudVisibility=originalTracking;client.qualificationHudVisibility=originalVisibility;}
}
