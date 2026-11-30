import assert from 'node:assert/strict';

export function characterActivities(selection){
 assert.ok(['mine','chop','both'].includes(selection),'Character action must be mine, chop or both');
 return [{kind:'tree',tool:'bronze_axe',item:'log',skill:'woodcutting',label:'chop',height:1.5},{kind:'ore',tool:'bronze_pickaxe',item:'ore',skill:'mining',label:'mine',height:.5}].filter(activity=>selection==='both'||activity.label===selection);
}

export function validateCharacterView(view){
 assert.ok(['front','rear'].includes(view),'Character view must be front or rear');return view;
}

export function characterOrbitGesture(size,geometry){
 const sensitivity=geometry.cameraOrbit?.yawPerPhysicalPixel;
 assert.ok(Number.isFinite(sensitivity)&&sensitivity>0,'Compiled game camera sensitivity required');
 const delta=180/sensitivity,endX=Math.min(size.w*.75,geometry.sidebar[0]-16*(size.displayScale??1));
 const blocked=[geometry.sidebar,geometry.map,geometry.region,geometry.objectiveRect,geometry.bottom,geometry.activity].filter(Array.isArray);
 for(const fraction of [.45,.55,.35]){
  const start=[endX-delta,size.h*fraction],end=[endX,start[1]];
  const clear=([x,y])=>x>0&&x<size.w&&y>0&&y<size.h&&!blocked.some(([a,b,w,h])=>x>=a&&x<=a+w&&y>=b&&y<=b+h);
  if(clear(start)&&clear(end))return {start,end,degrees:180,degreesPerPhysicalPixel:sensitivity,hudScale:geometry.scale,displayScale:geometry.cameraOrbit.displayScale,contract:geometry.cameraOrbit.normalizedToDisplayPoints?'Compiled OrbitDrag normalizes physical input by effective display density, independent of authored HUD scale':'Legacy package OrbitDrag uses raw physical pixels'};
 }
 throw new Error('No unobscured physical half-turn gesture fits current viewport');
}

export function closestFullResource(world,snapshot,actor,kind){
 if(!Number.isFinite(actor?.x)||!Number.isFinite(actor?.z))return null;
 const available=new Map((snapshot?.resources??[]).map(resource=>[resource.id,resource]));
 return (world.resources??[]).filter(resource=>{
  const state=available.get(resource.id);
  return resource.kind===kind && Number.isFinite(resource.x) && Number.isFinite(resource.z)
   && Number.isInteger(resource.capacity) && resource.capacity>0
   && state?.available===true && state.remaining>=resource.capacity;
 }).sort((a,b)=>Math.hypot(a.x-actor.x,a.z-actor.z)-Math.hypot(b.x-actor.x,b.z-actor.z)||a.id-b.id)[0]??null;
}

export async function discoverFullResource(client,kind,{world,own,until,atlasApproach,result={}}){
 let full=closestFullResource(world,client.wire.state,own(client),kind);
 if(full)return full;
 assert.equal(typeof atlasApproach,'function','Unknown resource state requires ordinary Atlas discovery');
 const actor=own(client);
 const candidates=world.resources.filter(resource=>resource.kind===kind).sort((a,b)=>Math.hypot(a.x-actor.x,a.z-actor.z)-Math.hypot(b.x-actor.x,b.z-actor.z)||a.id-b.id);
 let approaches=0;
 for(const candidate of candidates){
  const observed=client.wire.state.resources.find(resource=>resource.id===candidate.id);
  // Partial available nodes do not replenish until exhausted. Discover another
  // node rather than pretending those missing charges will grow while we wait.
  if(observed?.available && observed.remaining>0 && observed.remaining<candidate.capacity)continue;
  assert.ok(approaches++<3,'Character discovery exhausted three authored approaches without a known full resource');
  const discovery={kind,target:candidate.id,tick:client.wire.state.tick,previouslyVisible:!!observed};
  (result.discoveries??=[]).push(discovery);
  await atlasApproach(client,candidate);
  await until(()=>client.wire.state.resources.some(resource=>resource.id===candidate.id),'receiving '+kind+' resource visibility');
  full=closestFullResource(world,client.wire.state,own(client),kind);
  if(!full){
   const visible=client.wire.state.resources.find(resource=>resource.id===candidate.id);
   discovery.remaining=visible.remaining;
   if(visible.available && visible.remaining>0)continue;
   await until(()=>!!(full=closestFullResource(world,client.wire.state,own(client),kind)),'full '+kind+' authoritative regrowth',Math.max(20,(candidate.respawnSeconds??45)+5));
  }
  discovery.fullTarget=full.id;discovery.fullRemaining=client.wire.state.resources.find(resource=>resource.id===full.id).remaining;
  return full;
 }
 throw new Error('No known full '+kind+' resource after ordinary Atlas discovery');
}

// A gather intent is public while walking. The server's active phase proves
// target-specific reach (large harvest trees extend it beyond1.6m). Require that
// actual target, equipped tool and continuous stillness before comparing poses.
export function stationaryPoseGuard(action,{resource,tool,stableMs=800}={}){
 let previous,stableSince;
 return (actor,now,activity)=>{
  const valid=actor?.action===action && Number.isFinite(actor.x) && Number.isFinite(actor.z)
   && (!tool||actor.equipment?.some(e=>e.slot==='weapon'&&e.item===tool))
   && (!resource||activity?.phase==='active'&&activity.target===resource.id);
  if(!valid){previous=undefined;stableSince=undefined;return false;}
  if(!previous||Math.hypot(actor.x-previous.x,actor.z-previous.z)>.005){stableSince=now;previous={x:actor.x,z:actor.z};}
  return Number.isFinite(now)&&now-stableSince>=stableMs;
 };
}

// Bounded BEFORE/AFTER art evidence. All commands come through ordinary input;
// the existing snapshot observer supplies the receiving player's receipts.
export async function qualifyCharacters(client,api){
 const selection=api.action??'both',activities=characterActivities(selection);
 const view=validateCharacterView(api.view??'rear');
 const {world,own,count,until,pause,walkNear,click,equip,pixel,key,inputFrames,hudLayout,poseFrames,record,result={}}=api;
 Object.assign(result,{status:'running',selection,view,activities:[],attempts:[],views:[]});
 const start=client.wire.commandPackets.length;
 async function stopAndReset(){
  await pixel(client,...(await hudLayout(client)).stop);
  await until(()=>own(client)?.action==='idle','character capture stop');
  await key(client,'Home',100);await inputFrames(client,3);await pause(900);
  client.camera={yaw:225,pitch:42,distance:18,fov:45};
 }
 try{
  await stopAndReset();
  for(const activity of activities){
   await equip(client,activity.tool);
   let resource=await discoverFullResource(client,activity.kind,api);
   await walkNear(client,resource.x,resource.z,2);
   const remaining=client.wire.state.resources.find(value=>value.id===resource.id);
   assert.ok(remaining?.available && remaining.remaining>=resource.capacity,'Selected resource remains full before real gathering');
   await until(()=>own(client)?.action==='idle','character approach settled before camera input');
   if(view==='front')result.views.push(await api.frontView(client));
   const before={item:count(client,activity.item),xp:own(client).xp,skill:client.wire.state.skills?.[activity.skill]??0,tick:client.wire.state.tick};
   const fullBeforeClick=new Set(world.resources.filter(value=>value.kind===activity.kind&&client.wire.state.resources.some(state=>state.id===value.id&&state.available&&state.remaining>=value.capacity)).map(value=>value.id));
   const attempt={label:activity.label,requestedTarget:resource.id,tick:client.wire.state.tick};result.attempts.push(attempt);
   const commandStart=client.wire.commandPackets.length;
   await click(client,resource.x,activity.height,resource.z);
   await until(()=>client.wire.commandPackets.length>commandStart,'real '+activity.label+' primary input packet');
   const packets=client.wire.commandPackets.slice(commandStart);
   assert.equal(packets.length,1,'One character click sends one actual primary command');
   const gatherPacket=packets[0];attempt.gatherPacket=structuredClone(gatherPacket);
   assert.equal(gatherPacket.type,'gather','Projected resource produces an ordinary gather input');
   assert.ok(fullBeforeClick.has(gatherPacket.target),'Actual picked resource was available and full at click time');
   resource=world.resources.find(value=>value.id===gatherPacket.target);
   assert.ok(resource?.kind===activity.kind,'Actual gather target has the requested resource kind');
   await until(()=>own(client)?.action==='gather' && client.wire.state.action?.phase==='active' && client.wire.state.action.target===resource.id,'character '+activity.label+' authoritative active target');
   attempt.active={tick:client.wire.state.tick,target:client.wire.state.action.target,x:own(client).x,z:own(client).z};
   const capture=await poseFrames(client,activity.label,'gather',{width:360,height:420,phases:2,phaseMs:180,zoomWheel:-400,fullCanvas:true,fromCanvasFrame:true,pageFrame:true,frameFormat:'jpeg',settleMs:0,resetCamera:false,resource,tool:activity.tool});
   await until(()=>count(client,activity.item)>before.item && own(client).xp>before.xp,'authoritative '+activity.label+' item and XP receipt');
   const actor=own(client);
   const receipt={item:activity.item,itemDelta:count(client,activity.item)-before.item,xpDelta:actor.xp-before.xp,skill:activity.skill,skillDelta:(client.wire.state.skills?.[activity.skill]??0)-before.skill,tickBefore:before.tick,tickAfter:client.wire.state.tick,action:actor.action,equipment:structuredClone(actor.equipment??[])};
   result.activities.push({label:activity.label,resource:{id:resource.id,kind:resource.kind,x:resource.x,z:resource.z,capacity:resource.capacity},capture,receipt});
   record('characters '+activity.label+' earned receipt',client);
   await stopAndReset();
  }
  result.packets=client.wire.commandPackets.slice(start);
  assert.ok(result.packets.every(packet=>['stop','equip','move','gather'].includes(packet.type)),'Character route sends only stop, equip, movement and gathering');
  result.status='passed';return result;
 }finally{
  // A failed pose guard must not leave the QA traveller harvesting unattended.
  if(own(client)?.action!=='idle')await stopAndReset();
 }
}
