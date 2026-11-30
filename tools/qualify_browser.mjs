import assert from 'node:assert/strict';
import {createRequire} from 'node:module';
import {mkdir,writeFile,readFile} from 'node:fs/promises';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
import {isHardwareAdapter} from '../engine/AetherCore/tools/experiments/rust-webgpu/browser-checks.mjs';
import {qualifyAdventure,wardenDodgePoint} from './adventure_browser_route.mjs';
import {qualifyWorkshop,workshopLowerWallPoint} from './workshop_browser_route.mjs';
import {qualifyStationRecipes} from './station_recipe_browser_route.mjs';
import {qualifySkills} from './skills_browser_route.mjs';
import {qualifySkillsUi} from './skills_browser_ui.mjs';
import {qualifySocialUi} from './social_browser_ui.mjs';
import {qualifyPanelsUi,panelsAtlasTravel} from './panels_browser_ui.mjs';
import {qualifyCharacters,characterOrbitGesture,stationaryPoseGuard} from './character_browser_route.mjs';
import {qualifyCombat,qualifyTinyHud,worldClickHudRects,tinyWorldHudRects} from './combat_browser_route.mjs';
import {qualifyBackpack} from './backpack_browser_route.mjs';
import {qualifyBackpackUi} from './backpack_browser_ui.mjs';
import {qualifyHud,hudGeometry} from './hud_browser_route.mjs';
import {prepareHudGeometry} from './hud_geometry.mjs';
import {contextRect,contextRowPoint,sessionControls,cameraDragRequest,tinyHudGesture} from './qualification_geometry.mjs';
import {projectRelativeTarget} from './qualification_projection.mjs';
import {qualifyNetwork} from './network_browser_route.mjs';
import {spawn} from 'node:child_process';

const require=createRequire(import.meta.url);
const {chromium}=require(process.env.AETHER_PLAYWRIGHT_MODULE || 'playwright');
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..');
const world=JSON.parse(await readFile(process.env.OATHMERE_WORLD_FILE || path.join(root,'game/assets/world/world.json'),'utf8'));
const url=process.env.OATHMERE_URL || 'http://127.0.0.1:18991/';
const logs=path.resolve(process.env.OATHMERE_REPORT_DIR || path.join(root,'logs/oathmere'));
const report={status:'failed',steps:[],errors:[],consoleErrors:[]};
let browser,activeClient,networkFaultWindow=false;
const pause=ms=>new Promise(resolve=>setTimeout(resolve,ms));
async function until(check,label,seconds=35){
 const end=Date.now()+seconds*1000;
 while(Date.now()<end){if(await check())return;await pause(100);}
 throw new Error('Timed out: '+label);
}
async function open(context){
 const page=await context.newPage();
 const wire={state:null,welcome:null,commands:[],commandPackets:[],commandResults:[],closed:0,snapshots:0,rejections:[],socialEvents:[]};
 page.on('pageerror',e=>report.errors.push(e.stack));
 page.on('console',m=>{if(m.type()==='error'){
  if(networkFaultWindow && /^WebSocket connection to 'ws:\/\/127\.0\.0\.1:8790\//.test(m.text()))(report.expectedNetworkDiagnostics??=[]).push(m.text());
  else report.consoleErrors.push(m.text());
 }});
 page.on('websocket',socket=>{
  socket.on('framereceived',({payload})=>{
   if(typeof payload==='string' || payload.length<=8 || payload[1]!==3)return;
   try{
    const packet=JSON.parse(payload.subarray(8).toString('utf8'));
    if(packet.type==='welcome')wire.welcome={player:packet.player};
    if(packet.type==='state'){wire.state=packet;wire.snapshots++;wire.combatObserver?.(packet);}
    if(packet.type==='error')wire.rejections.push(packet.message);
    if(packet.type==='command_result'){wire.commandResults.push(packet);if(wire.commandResults.length>256)wire.commandResults.shift();}
    if(packet.type==='social'&&packet.event){wire.socialEvents.push(packet.event);if(wire.socialEvents.length>256)wire.socialEvents.shift();}
   }catch{}
  });
  socket.on('framesent',({payload})=>{
   if(typeof payload==='string' || payload.length<=8)return;
   try{const packet=JSON.parse(payload.subarray(8).toString('utf8'));if(packet.type!=='hello'){wire.commands.push(packet.type);wire.commandPackets.push(packet);}}catch{}
  });
  socket.on('close',()=>wire.closed++);
 });
 await page.goto(url);
 await page.waitForFunction(()=>globalThis.aetherRuntime?.rendererReady || globalThis.aetherRuntime?.status==='failed',undefined,{timeout:60000});
 assert.notEqual(await page.evaluate(()=>aetherRuntime.status),'failed',JSON.stringify(await page.evaluate(()=>aetherRuntime.diagnostics)));
 await page.locator('#start').click();
 await until(()=>wire.welcome && wire.state,'join');
 await page.waitForFunction(()=>aetherRuntime.ticks>5);
 return {page,wire,camera:{yaw:225,pitch:42,distance:18,fov:45}};
}
function own(client){return client.wire.state?.players.find(p=>p.id===client.wire.state.you);}
function count(client,item){return own(client)?.inventory?.find(i=>i.item===item)?.count || 0;}
function record(step,client){report.steps.push({step,player:client.wire.state.you,tick:client.wire.state.tick,hp:own(client).hp,xp:own(client).xp,coins:count(client,'coin'),logs:count(client,'log'),ore:count(client,'ore'),visible:client.wire.state.players.length});}
async function poseFrames(client,label,action,options={}){
 const state=()=>({tick:client.wire.state.tick,action:own(client)?.action,serverAction:structuredClone(client.wire.state.action)});
 const attempt={label,action,startedAt:Date.now(),started:state(),status:'running',timings:[],captures:[]};
 (report.animationAttempts??=[]).push(attempt);
 async function measured(stage,work){
  const start=Date.now(),before=state();
  try{return await work();}
  finally{const after=state();attempt.timings.push({stage,wallMs:Date.now()-start,ticks:after.tick-before.tick,before,after});}
 }
 try{
 // Observe the rendered body during stationary public activity. This reads pixels
 // and the existing network stream; it adds no bridge to production gameplay.
 const canvas=client.page.locator('#canvas');
 const rect=await canvas.boundingBox();
 const size=await canvas.evaluate(c=>({w:c.width,h:c.height}));
 // Use a real zoom gesture; leaf-only occlusion now reveals the gathering body.
 await measured('zoom',async()=>{await client.page.mouse.move(rect.x+rect.width*.45,rect.y+rect.height*.5);await client.page.mouse.wheel(0,options.zoomWheel??-200);await inputFrames(client);});
 const stationary=stationaryPoseGuard(action,{resource:options.resource,tool:options.tool});
 await measured('stationary',async()=>await until(()=>stationary(own(client),Date.now(),client.wire.state.action),'stationary animation '+label));
 // Public gather intent starts while walking to the resource. Only compare poses
 // once that authoritative movement and the following camera have settled.
 const initial={x:own(client).x,z:own(client).z};await measured('settle',async()=>await pause(options.settleMs??700));
 assert.equal(own(client).action,action);
 const scale=rect.height/size.h;
 const width=options.width??144,height=options.height??192,phases=options.phases??2;
 assert.ok(Number.isInteger(phases)&&phases>=2&&phases<=4,'Animation capture requires two to four phases');
 assert.ok(width>0&&height>0&&width<=size.w&&height<=size.h,'Actor crop fits actual canvas');
 const clip={x:rect.x+rect.width/2-width/2*scale,y:rect.y+rect.height/2-height/2*scale,width:width*scale,height:height*scale};
 const frameFormat=options.frameFormat??'png',frameExtension=frameFormat==='jpeg'?'jpg':'png';
 const canvasScreenshot=options.fullCanvas?path.join(logs,`webgpu-animation-${label}-canvas.${frameExtension}`):undefined;
 if(canvasScreenshot&&!options.fromCanvasFrame)await canvas.screenshot({path:canvasScreenshot});
 const images=[],rawFrames=[],captures=attempt.captures;
 function checkActivePhase(){
  const actor=own(client);
  assert.equal(actor.action,action,'Authoritative activity remains active for each pose');
  assert.ok(Math.hypot(actor.x-initial.x,actor.z-initial.z)<.03,'Each captured phase remains stationary');
  if(options.tool)assert.ok(actor.equipment?.some(e=>e.slot==='weapon'&&e.item===options.tool),'Actual equipped gathering tool remains present');
  if(options.resource)assert.ok(client.wire.state.action?.phase==='active'&&client.wire.state.action.target===options.resource.id,'Server confirms active gathering on actual picked target for every phase');
  return actor;
 }
 for(let phase=0;phase<phases;phase++){
  if(phase>0)await pause(options.phaseMs??220);
  const actor=checkActivePhase(),tick=client.wire.state.tick;
  const screenshot=path.join(logs,`webgpu-animation-${label}-${String.fromCharCode(97+phase)}.png`);
  const fullFrame=options.fromCanvasFrame ? (phase===0?canvasScreenshot:path.join(logs,`webgpu-animation-${label}-${String.fromCharCode(97+phase)}-canvas.${frameExtension}`)) : undefined;
  const capture={phase,screenshot,canvasScreenshot:fullFrame,tick,action:actor.action,x:actor.x,z:actor.z,started:state(),activeAfter:false};captures.push(capture);
  await measured('capture phase '+phase,async()=>{
   if(options.fromCanvasFrame)rawFrames.push(options.pageFrame
    ? await client.page.screenshot({path:fullFrame,clip:rect,type:frameFormat,...(frameFormat==='jpeg'?{quality:85}:{}),scale:'device'})
    : await canvas.screenshot({path:fullFrame}));
   else images.push(await client.page.screenshot({path:screenshot,clip}));
  });
  capture.finishedTick=client.wire.state.tick;capture.finished=state();
  checkActivePhase();
  capture.activeAfter=true;
 }
 assert.equal(own(client).action,action);
 assert.ok(Math.hypot(own(client).x-initial.x,own(client).z-initial.z)<.03,'Skeletal proof actor remains stationary');
 // Derive closeups from the same already-captured full-frame pixels afterwards.
 // Encoding a second screenshot during each one-second gather charge wastes the
 // finite active window; this does not freeze gameplay or accept an idle frame.
 for(let phase=0;phase<rawFrames.length;phase++){
  const cropped=await measured('derive crop '+phase,async()=>await client.page.evaluate(async ({image,mime,rect,clip})=>{
   const bitmap=await createImageBitmap(await (await fetch('data:'+mime+';base64,'+image)).blob());
   const x=Math.round((clip.x-rect.x)*bitmap.width/rect.width),y=Math.round((clip.y-rect.y)*bitmap.height/rect.height);
   const width=Math.round(clip.width*bitmap.width/rect.width),height=Math.round(clip.height*bitmap.height/rect.height);
   if(width<=0||height<=0||x<0||y<0||x+width>bitmap.width||y+height>bitmap.height)throw new Error('Actor crop lies outside captured full canvas');
   const surface=new OffscreenCanvas(width,height),context=surface.getContext('2d');context.imageSmoothingEnabled=false;
   context.drawImage(bitmap,x,y,width,height,0,0,width,height);
   const bytes=new Uint8Array(await (await surface.convertToBlob({type:'image/png'})).arrayBuffer());let binary='';
   for(let offset=0;offset<bytes.length;offset+=32768)binary+=String.fromCharCode(...bytes.subarray(offset,offset+32768));
   return btoa(binary);
  },{image:rawFrames[phase].toString('base64'),mime:'image/'+frameFormat,rect,clip}));
  const image=Buffer.from(cropped,'base64');images.push(image);await writeFile(captures[phase].screenshot,image);
 }
 const [first,second]=images;
 const changed=await client.page.evaluate(async ([a,b])=>{
  async function pixels(value){const bitmap=await createImageBitmap(await (await fetch('data:image/png;base64,'+value)).blob());const surface=new OffscreenCanvas(bitmap.width,bitmap.height);const context=surface.getContext('2d');context.drawImage(bitmap,0,0);return context.getImageData(0,0,bitmap.width,bitmap.height).data;}
  const x=await pixels(a),y=await pixels(b);let changed=0;
  for(let i=0;i<x.length;i+=4)if(Math.max(Math.abs(x[i]-y[i]),Math.abs(x[i+1]-y[i+1]),Math.abs(x[i+2]-y[i+2]))>20)changed++;
  return changed;
 },[first.toString('base64'),second.toString('base64')]);
 assert.ok(changed>=10,'Rendered actor region must change across skeletal poses: '+JSON.stringify({label,changed}));
 const evidence={label,action,changedPixels:changed,clip,stationary:{...initial},canvasScreenshot,derivedFromCanvasFrames:!!options.fromCanvasFrame,captures};
 (report.animationFrames??=[]).push(evidence);
 if(options.resetCamera!==false){await key(client,'Home',100);client.camera={yaw:225,pitch:42,distance:18,fov:45};}
 attempt.status='passed';attempt.wallMs=Date.now()-attempt.startedAt;
 return evidence;
 }catch(error){attempt.status='failed';attempt.wallMs=Date.now()-attempt.startedAt;attempt.error=error.message;throw error;}
}
async function canvasSize(client){return await client.page.locator('#canvas').evaluate(c=>{
 const rect=c.getBoundingClientRect();return {w:c.width,h:c.height,displayScale:rect.width>0&&rect.height>0?Math.max(c.width/rect.width,c.height/rect.height):1};
});}
async function pixel(client,x,y,button='left'){
 const canvas=client.page.locator('#canvas');const rect=await canvas.boundingBox();
 const size=await canvasSize(client);
 client.lastInput={x,y,canvas:size,css:rect};
 await client.page.mouse.up({button});
 await client.page.mouse.move(rect.x+x*rect.width/size.w,rect.y+y*rect.height/size.h);
 await inputFrames(client);
 await client.page.mouse.down({button});await inputFrames(client);
 await client.page.mouse.up({button});await inputFrames(client);
}
async function dragPointer(client,position){
 const canvas=client.page.locator('#canvas'),rect=await canvas.boundingBox();
 const size=await canvasSize(client);
 client.lastInput={x:position[0],y:position[1],canvas:size,css:rect};
 await client.page.mouse.move(rect.x+position[0]*rect.width/size.w,rect.y+position[1]*rect.height/size.h);
 await inputFrames(client);
}
async function beginDrag(client,position){
 await client.page.mouse.up({button:'left'});await inputFrames(client);
 await dragPointer(client,position);
 await client.page.mouse.down({button:'left'});await inputFrames(client);
}
async function moveDrag(client,position){await dragPointer(client,position);}
async function endDrag(client,position){
 await dragPointer(client,position);
 await client.page.mouse.up({button:'left'});await inputFrames(client);
}
async function click(client,x,y,z,button='left'){
 // Following camera settles onto the grounded local player's displayed position.
 // y is a relative object offset; the independent oracle adds authored terrain once.
 await pause(900);
 const size=await canvasSize(client);
 const {position,forward,focus,target,screen}=projectRelativeTarget(world,own(client),[x,y,z],client.camera,size);
 assert.ok(screen[0]>0 && screen[0]<size.w && screen[1]>0 && screen[1]<size.h,'Target inside actual canvas: '+JSON.stringify({x,y,z,screen,size}));
 const geometry=hudGeometry(size);
 const hud=worldClickHudRects(geometry,client.qualificationHudVisibility);
 assert.ok(!hud.some(([px,py,w,h])=>screen[0]>=px && screen[0]<=px+w && screen[1]>=py && screen[1]<=py+h),'Target unobscured by HUD: '+JSON.stringify(screen));
 client.lastProjection={position,forward,focus,target,screen,size,expectedCamera:client.camera};
 await pixel(client,...screen,button);
}
async function immediateWorldInput(client,x,y,z){
 // Warning/recovery windows cannot wait for the ordinary travel helper's camera settle.
 // Keep the same independent projection and active HUD obstruction checks.
 const size=await canvasSize(client),projection=projectRelativeTarget(world,own(client),[x,y,z],client.camera,size),screen=projection.screen;
 assert.ok(screen[0]>0&&screen[0]<size.w&&screen[1]>0&&screen[1]<size.h,'Timed target inside actual canvas');
 assert.ok(!worldClickHudRects(hudGeometry(size),client.qualificationHudVisibility).some(([px,py,w,h])=>screen[0]>=px&&screen[0]<=px+w&&screen[1]>=py&&screen[1]<=py+h),'Timed target unobscured by active HUD');
 client.lastProjection={...projection,size,expectedCamera:client.camera};
 const start=client.wire.commandPackets.length;await pixel(client,...screen);
 await until(()=>client.wire.commandPackets.length>start,'ordinary timed world input',2);
 return {tick:client.wire.state.tick,screen,packet:structuredClone(client.wire.commandPackets[start])};
}
const itemOrder=['bronze_axe','bronze_pickaxe','bronze_sword','log','ore','coin','copper_bar','copper_sword','bread','tempered_sword','warden_blade'];
function bagSlots(client){return client.wire.state?.bagSlots ?? itemOrder.flatMap(item=>{const n=count(client,item);return n>0 ? item==='coin' ? [item] : Array(Math.min(n,28)).fill(item) : [];}).slice(0,28);}
async function bagLayout(client){
 return await hudLayout(client);
}
async function hudLayout(client){return hudGeometry(await canvasSize(client));}
async function itemPixel(client,item,button='left'){
 const l=await bagLayout(client),index=bagSlots(client).indexOf(item);assert.ok(index>=0,'Backpack contains '+item);
 const [x,y]=l.slot(index);
 await pixel(client,x,y,button);return {x,y,size:l.size};
}
async function menuRow(client,rect,row){await pixel(client,...contextRowPoint(rect,row));await pause(200);}
async function equip(client,item){
 if(own(client).equipment?.some(e=>e.item===item))return;
 await itemPixel(client,item);await until(()=>own(client).equipment?.some(e=>e.item===item),'equip '+item);
}
async function inventoryChecks(client){
 await equip(client,'bronze_sword');
 const l=await bagLayout(client),weapon={x:l.weapon[0],y:l.weapon[1],size:l.size};
 const before=client.wire.commands.length;
 const contextEvent=client.page.evaluate(()=>new Promise((resolve,reject)=>{
  const timer=setTimeout(()=>reject(new Error('No trusted canvas contextmenu event')),3000);
  document.addEventListener('contextmenu',event=>{
   clearTimeout(timer);resolve({cancelled:event.defaultPrevented,target:event.target.id,trusted:event.isTrusted});
  },{once:true});
 }));
 await pixel(client,weapon.x,weapon.y,'right');await pause(200);
 const observedMenu=await contextEvent;
 assert.deepEqual(observedMenu,{cancelled:true,target:'canvas',trusted:true},'Canvas cancels the browser context menu');
 report.browserContextMenu=observedMenu;
 await client.page.screenshot({path:path.join(logs,'webgpu-equipped-context.png')});
 await menuRow(client,contextRect(weapon,3),1); // Equipped Examine.
 assert.equal(client.wire.commands.length,before,'Examine does not send an intent');
 await pixel(client,weapon.x,weapon.y);
 await until(()=>!own(client).equipment?.length,'unequip sword');
 const previous=client.wire.state.groundItems.length;
 const itemAt=await itemPixel(client,'bronze_sword','right');await pause(150);
 await menuRow(client,contextRect(itemAt,5),2); // Drop one, after Equip and Use.
 await until(()=>client.wire.state.groundItems.length>previous,'authoritative drop');
 const drop=client.wire.state.groundItems.find(g=>g.item==='bronze_sword' && Math.hypot(g.x-own(client).x,g.z-own(client).z)<1);
 assert.ok(drop,'Dropped sword appears at own position');
 await click(client,drop.x,.35,drop.z);
 await until(()=>count(client,'bronze_sword')>=1 && !client.wire.state.groundItems.some(g=>g.id===drop.id),'actual pickup');
 record('equip unequip drop pickup',client);
 const commands=client.wire.commands.length;
 const at=await itemPixel(client,'bronze_axe','right');await pause(150);
 await key(client,'ArrowRight');await key(client,'Home',100);
 await pixel(client,l.size.w*.5,l.size.h*.25); // Outside close consumes the click.
 assert.equal(client.wire.commands.length,commands,'Open menu and closing click do not move player');
 await itemPixel(client,'bronze_axe','right');await key(client,'Escape',100);
 assert.equal(client.wire.commands.length,commands,'Escape closes menu without intent');
 // The menu starts at the backpack's right edge. Shrink while it is open, then
 // prove the next normal item click equips rather than merely dismissing stale UI.
 const previousViewport=client.page.viewportSize();
 await itemPixel(client,'bronze_axe','right');await pause(150);
 await client.page.setViewportSize({width:1000,height:600});await pause(450);
 assert.equal(client.wire.commands.length,commands,'Resize closes context without an intent');
 await client.page.screenshot({path:path.join(logs,'webgpu-resize-context-closed.png')});
 await equip(client,'bronze_axe');
 assert.equal(client.wire.commandPackets.at(-1).type,'equip','First post-resize item click works');
 await client.page.setViewportSize(previousViewport);await pause(450);
 report.inventoryInput={equipment:true,dropId:drop.id,pickup:true,examineNoIntent:true,outsideCloseNoIntent:true,escapeNoIntent:true,resizeClosesMenu:true};
 await equip(client,'bronze_axe');
}
async function key(client,name,ms=250){await client.page.keyboard.down(name);await pause(ms);await client.page.keyboard.up(name);await pause(150);}
async function inputFrames(client,frames=2){
 const initial=await client.page.evaluate(()=>aetherRuntime.ticks);
 await client.page.waitForFunction(({initial,frames})=>aetherRuntime.ticks>=initial+frames,{initial,frames});
 return {initial,acknowledged:await client.page.evaluate(()=>aetherRuntime.ticks)};
}
async function ground(client,x,z){
 const before=client.wire.commandPackets.length;
 // Valid world menus end in Walk here, Examine, Cancel. Keyboard selection
 // intentionally walks without first starting work on an overlapping model.
 await click(client,x,0,z,'right');
 for(const name of ['End','ArrowUp','ArrowUp'])await key(client,name,80);
 assert.equal(client.wire.commandPackets.length,before,'Selecting Walk here sends no gameplay command');
 await key(client,'Enter',80);
 await until(()=>client.wire.commandPackets.length>before,'explicit Walk here intent');
 assert.equal(client.wire.commandPackets.length,before+1,'Intentional walking sends exactly one command');
 const packet=client.wire.commandPackets.at(-1);
 assert.equal(packet.type,'move');assert.ok(Math.abs(packet.x-x)<.3 && Math.abs(packet.z-z)<.3,'Perspective ground ray agrees with independent projection: '+JSON.stringify({packet,x,z,camera:client.camera}));
 await until(()=>Math.abs(own(client).x-x)<.3 && Math.abs(own(client).z-z)<.3,'ground arrival');
 record('perspective ground ray',client);
}
// Pure navigation model mirrors the server's padded wall/furniture obstacles.
function qualificationNavigation(world){
 const b=world.bounds,pad=.22,step=(b.cellSize??1)*(world.buildings.some(r=>r.enterable)?.5:1),rectangles=[...world.water],circles=[];
 const wall=(minX,maxX,minZ,maxZ)=>rectangles.push({minX,maxX,minZ,maxZ});
 for(const r of world.buildings){
  if(!r.enterable){rectangles.push(r);continue;}
  const {minX,maxX,minZ,maxZ,wallThickness:t,doorWidth:d,facing}=r,mx=(minX+maxX)/2,mz=(minZ+maxZ)/2;
  for(const side of ['north','south']){const z=side==='north'?maxZ-t:minZ;if(facing===side){wall(minX,mx-d/2,z,z+t);wall(mx+d/2,maxX,z,z+t);}else wall(minX,maxX,z,z+t);}
  for(const side of ['east','west']){const x=side==='east'?maxX-t:minX;if(facing===side){wall(x,x+t,minZ,mz-d/2);wall(x,x+t,mz+d/2,maxZ);}else wall(x,x+t,minZ,maxZ);}
 }
 for(const r of world.resources)circles.push({...r,radius:r.collisionRadius??.45});
 for(const r of world.scenery??[])if(r.blocksMovement){if('minX' in r)rectangles.push(r);else circles.push({...r,radius:r.radius??.5});}
 const center=cell=>[b.minX+(cell[0]+.5)*step,b.minZ+(cell[1]+.5)*step];
 function walkable(cell){const [x,z]=center(cell);return x>=b.minX && x<b.maxX && z>=b.minZ && z<b.maxZ && !rectangles.some(r=>x>=r.minX-pad && x<=r.maxX+pad && z>=r.minZ-pad && z<=r.maxZ+pad) && !circles.some(r=>Math.hypot(x-r.x,z-r.z)<=r.radius+pad);}
 function route(from,to,radius){
  const start=[Math.floor((from[0]-b.minX)/step),Math.floor((from[1]-b.minZ)/step)],key=p=>p.join(','),queue=[start],parents=new Map([[key(start),null]]);let finish;
  for(let head=0;head<queue.length;head++){
   const cell=queue[head],at=center(cell);if(Math.hypot(at[0]-to[0],at[1]-to[1])<=radius && walkable(cell)){finish=cell;break;}
   for(const [dx,dz] of [[1,0],[-1,0],[0,1],[0,-1],[1,1],[-1,1],[1,-1],[-1,-1]]){const next=[cell[0]+dx,cell[1]+dz];if(!parents.has(key(next)) && walkable(next) && (!dx || !dz || walkable([cell[0]+dx,cell[1]]) && walkable([cell[0],cell[1]+dz]))){parents.set(key(next),cell);queue.push(next);}}
  }
  if(!finish)throw new Error('No walkable approach: '+JSON.stringify({from,to,radius}));
  const result=[];for(let cell=finish;parents.get(key(cell));cell=parents.get(key(cell)))result.push(center(cell));return result.reverse();
 }
 return {step,center,walkable,route};
}
const navigation=qualificationNavigation(world);
async function wardenDodge(client,attack){
 const selected=wardenDodgePoint(world,navigation,own(client),attack),[x,z]=selected.point;
 const input=await immediateWorldInput(client,x,0,z);
 assert.equal(input.packet.type,'move','Dodge uses an actual unobscured ground click');
 assert.ok(Math.abs(input.packet.x-x)<.3&&Math.abs(input.packet.z-z)<.3,'Dodge ray agrees with independent ground projection');
 return {...selected,...input};
}
async function wardenAttackNow(client,warden){
 const input=await immediateWorldInput(client,warden.x,1,warden.z);
 assert.equal(input.packet.type,'attack');assert.equal(input.packet.target,warden.id);return input;
}
async function workshopLowerWall(client,house,photo){
 const camera=projectRelativeTarget(world,own(client),[house.maxX,.3,(house.minZ+house.maxZ)/2],client.camera,await canvasSize(client));
 const point=workshopLowerWallPoint(house,camera.position),commands=client.wire.commandPackets.length;await click(client,...point,'right');await pause(150);
 await photo('lower-wall-examine-menu',true);
 const at=client.lastInput;await menuRow(client,contextRect({...at,size:at.canvas},3),1);
 assert.equal(client.wire.commandPackets.length,commands,'Actual lower-wall Examine stays local');
 return {point,camera:camera.position,expectedHouse:house.name,expectedAction:'Examine',commandDelta:0,visualReview:'pending'};
}
function walkable(cell){return navigation.walkable(cell);}
async function walkNear(client,x,z,radius=4){
 if(world.stations.some(s=>Math.hypot(s.x-x,s.z-z)<.01) && world.buildings.some(b=>b.enterable && x>b.minX && x<b.maxX && z>b.minZ && z<b.maxZ))radius=Math.min(radius,2);
 const actor=own(client),route=navigation.route([actor.x,actor.z],[x,z],radius);
 for(let i=0;i<route.length;i+=3){const point=route[Math.min(i+2,route.length-1)];await ground(client,...point);}
}
async function characterAtlasApproach(client,resource){
 const actor=own(client),route=navigation.route([actor.x,actor.z],[resource.x,resource.z],2);
 // Atlas must target a planner-confirmed walkable approach, never the resource's
 // blocked center. Travel sends one ordinary move and closes the Atlas itself.
 const [x,z]=route.at(-1)??[actor.x,actor.z];
 await panelsAtlasTravel(client,x,z,{world,own,until,pause,pixel,key,hudLayout});
}
async function characterFrontView(client){
 const size=await canvasSize(client),geometry=await hudLayout(client),gesture=characterOrbitGesture(size,geometry);
 const commands=client.wire.commandPackets.length;
 await client.page.mouse.up({button:'middle'});await inputFrames(client);
 await dragPointer(client,gesture.start);
 await client.page.mouse.down({button:'middle'});const downTicks=await inputFrames(client,3);
 const start=await client.page.evaluate(()=>({x:aetherInput.x,y:aetherInput.y,buttons:aetherInput.buttons}));
 assert.ok(start.buttons&4,'Production input acknowledges held middle button before orbit');
 await dragPointer(client,[start.x+gesture.end[0]-gesture.start[0],start.y]);
 const end=await client.page.evaluate(()=>({x:aetherInput.x,y:aetherInput.y,buttons:aetherInput.buttons}));
 await client.page.mouse.up({button:'middle'});await inputFrames(client,3);await pause(900);
 const delta=[end.x-start.x,end.y-start.y];
 assert.ok(Math.abs(delta[0]*gesture.degreesPerPhysicalPixel-180)<.025&&Math.abs(delta[1])<.1,'Measured production render-pixel drag is exactly a horizontal half-turn');
 assert.equal(client.wire.commandPackets.length,commands,'Front-view middle-drag sends no gameplay intent');
 client.camera={...client.camera,yaw:(client.camera.yaw+delta[0]*gesture.degreesPerPhysicalPixel)%360};
 return {view:'front',gesture,start,end,delta,downTicks,expectedCamera:{...client.camera},verification:'Measured production input and following wire-target projection; rendered front angle requires screenshot review'};
}
async function cameraChecks(client){
 const canvas=client.page.locator('#canvas'),rect=await canvas.boundingBox(),size=await canvas.evaluate(c=>({w:c.width,h:c.height}));
 await canvas.focus();
 await client.page.mouse.move(rect.x+rect.width*.5,rect.y+rect.height*.45);
 const before=client.wire.commands.length;
 await key(client,'ArrowRight');await key(client,'ArrowUp');
 await client.page.screenshot({path:path.join(logs,'webgpu-camera-arrows.png')});
 assert.equal(client.wire.commands.length,before,'Camera keys emit no gameplay intents');
 await key(client,'Home',100);
 await client.page.mouse.down({button:'middle'});
 // Down must reach OnUpdate before movement: the script deliberately anchors on
 // the pressed frame. Sending CDP moves immediately can anchor at the first step.
 const downTicks=await inputFrames(client);
 const dragStart=await client.page.evaluate(()=>({x:aetherInput.x,y:aetherInput.y,buttons:aetherInput.buttons}));
 assert.ok(dragStart.buttons&4,'Production input sees middle button held');
 // Focus/screenshot can scroll the page by a CSS pixel. Project from the actual
 // anchored render position and current canvas rect, rather than an earlier rect.
 const dragRect=await canvas.boundingBox();
 const orbitContract=(await hudLayout(client)).cameraOrbit,dragRequest=cameraDragRequest(orbitContract);
 await client.page.mouse.move(dragRect.x+(dragStart.x+dragRequest[0])*dragRect.width/size.w,dragRect.y+(dragStart.y+dragRequest[1])*dragRect.height/size.h,{steps:4});
 const moveTicks=await inputFrames(client);
 const dragEnd=await client.page.evaluate(()=>({x:aetherInput.x,y:aetherInput.y,buttons:aetherInput.buttons}));
 await client.page.mouse.up({button:'middle'});await inputFrames(client);
 await client.page.mouse.wheel(0,100);await inputFrames(client);
 const dragPixels=[dragEnd.x-dragStart.x,dragEnd.y-dragStart.y];
 assert.ok(Math.abs(dragPixels[0]-dragRequest[0])<.1 && Math.abs(dragPixels[1]-dragRequest[1])<.1,'Actual production drag matches requested80x40 display points: '+JSON.stringify({dragStart,dragEnd,dragRequest}));
 client.camera={yaw:225+dragPixels[0]*orbitContract.yawPerPhysicalPixel,pitch:42+dragPixels[1]*orbitContract.pitchPerPhysicalPixel,distance:20,fov:45};
 assert.equal(client.wire.commands.length,before,'Middle drag and wheel emit no gameplay intents');
 await client.page.screenshot({path:path.join(logs,'webgpu-camera-orbit-zoom.png')});
 report.cameraInput={dragPixels,dragRequest,displayScale:orbitContract.displayScale,orbitContract,dragStart,dragEnd,downTicks,moveTicks,wheelPixels:100,expectedPose:{...client.camera}};
 // A real ground intent with the independent moved-camera projection proves both controls and picking.
 await ground(client,world.spawn.x-2,world.spawn.z+2);
 report.cameraInput.groundIntent=client.wire.commandPackets.at(-1);
 await key(client,'Home',100);client.camera={yaw:225,pitch:42,distance:18,fov:45};
 await ground(client,world.spawn.x-2,world.spawn.z+4);
 await client.page.screenshot({path:path.join(logs,'webgpu-camera-reset.png')});
 const connection=sessionControls(await hudLayout(client));
 const commands=client.wire.commands.length;
 await pixel(client,...connection.toggle);await pause(150);
 await pixel(client,...connection.name);
 await key(client,'ArrowRight');await key(client,'ArrowUp');
 assert.equal(client.wire.commands.length,commands,'Nickname HUD captures input');
 await key(client,'Escape',100);
 await key(client,'Escape',100); // Release textbox editing, then close the session panel.
 await ground(client,world.spawn.x-1,world.spawn.z+5); // The default projection must still match after typing arrows.
 report.cameraInput.nicknameCapture=true;
 const beforeHorizon=client.wire.commands.length;
 await key(client,'ArrowDown',700);await pause(900);await inputFrames(client);
 client.camera={yaw:225,pitch:15,distance:18,fov:45};
 assert.equal(client.wire.commands.length,beforeHorizon,'Low-angle orbit emits no gameplay intent');
 await canvas.screenshot({path:path.join(logs,'webgpu-camera-horizon.png')});
 report.cameraInput.horizon={...client.camera,topRayElevationDegrees:7.5};
 await key(client,'Home',100);client.camera={yaw:225,pitch:42,distance:18,fov:45};
}
async function tinyCameraChecks(client,result={status:'failed',checks:[]}){
 await key(client,'Home',100);client.camera={yaw:225,pitch:42,distance:18,fov:45};
 const geometry=await hudLayout(client),density=geometry.cameraOrbit?.displayScale,size=await canvasSize(client);
 const controls=[['Menu',geometry.sessionToggleRect],['Stop',geometry.controlRects?.[3]]];
 const canvas=client.page.locator('#canvas');await canvas.focus();
 for(const [control,rect] of controls){
  const gesture=tinyHudGesture(rect,density),commands=client.wire.commandPackets.length,receipt={control,rect,gesture,expectedCamera:{...client.camera}};
  result.checks.push(receipt);
  await dragPointer(client,gesture.start);await client.page.mouse.down({button:'middle'});
  receipt.downTicks=await inputFrames(client);
  receipt.start=await client.page.evaluate(()=>({x:aetherInput.x,y:aetherInput.y,buttons:aetherInput.buttons}));
  assert.ok(receipt.start.buttons&4,'Tiny '+control+' drag acknowledges production middle-down before movement');
  await dragPointer(client,gesture.end);
  receipt.end=await client.page.evaluate(()=>({x:aetherInput.x,y:aetherInput.y,buttons:aetherInput.buttons}));
  await client.page.mouse.up({button:'middle'});await inputFrames(client);
  await client.page.mouse.wheel(0,100);receipt.wheelTicks=await inputFrames(client);receipt.wheelPixels=100;
  for(const point of [receipt.start,receipt.end])assert.ok(point.x>=rect[0]&&point.x<=rect[0]+rect[2]&&point.y>=rect[1]&&point.y<=rect[1]+rect[3],'Actual production pointer remains over compiled '+control);
  assert.ok(Math.abs(receipt.end.x-receipt.start.x-(gesture.end[0]-gesture.start[0]))<.2,'Tiny blocked-camera gesture actually moved the production pointer');
  assert.equal(client.wire.commandPackets.length,commands,'Middle drag/wheel over '+control+' emits no gameplay intent');
  // Choose only planner-confirmed nearby ground whose independent default-camera
  // projection lies in the small remaining world area, outside every active HUD.
  const actor=own(client),b=world.bounds,step=navigation.step,cell=[Math.floor((actor.x-b.minX)/step),Math.floor((actor.z-b.minZ)/step)],candidates=[];
  const blocked=tinyWorldHudRects(geometry,client.qualificationHudVisibility);
  for(let dx=-8;dx<=8;dx++)for(let dz=-8;dz<=8;dz++){
   const at=[cell[0]+dx,cell[1]+dz];if(!navigation.walkable(at))continue;
   const point=navigation.center(at),distance=Math.hypot(point[0]-actor.x,point[1]-actor.z);if(distance<2||distance>4)continue;
   const projection=projectRelativeTarget(world,actor,[point[0],0,point[1]],client.camera,size),screen=projection.screen;
   if(!screen.every(Number.isFinite)||screen[0]<8*density||screen[0]>size.w-8*density||screen[1]<8*density||screen[1]>size.h-8*density||blocked.some(([x,y,w,h])=>w>0&&h>0&&screen[0]>=x-4*density&&screen[0]<=x+w+4*density&&screen[1]>=y-4*density&&screen[1]<=y+h+4*density))continue;
   candidates.push({point,screen,distance});
  }
  candidates.sort((a,b)=>b.distance-a.distance||a.point[0]-b.point[0]||a.point[1]-b.point[1]);
  assert.ok(candidates.length,'Tiny viewport needs unobscured nearby walkable ground to prove unchanged camera without weakening active HUD guards');
  receipt.ground=candidates[0];await ground(client,...receipt.ground.point);
  receipt.groundIntent=structuredClone(client.wire.commandPackets.at(-1));receipt.projection=structuredClone(client.lastProjection);
  assert.ok(client.wire.commandPackets.slice(commands).every(packet=>packet.type==='move'),'Tiny oracle uses ordinary unobscured ground only');
  receipt.status='passed';
 }
 result.status='passed';return result;
}
async function buildingViews(client){
 const canvas=client.page.locator('#canvas');
 report.buildingViews=[];
 for(let view=0;view<4;view++){
  await pause(250);
  const image=path.join(logs,`webgpu-buildings-${view}.png`);
  await canvas.screenshot({path:image});
  report.buildingViews.push({image,yaw:(225+90*view)%360});
  if(view===3)break;
  const rect=await canvas.boundingBox(),size=await canvas.evaluate(c=>({w:c.width,h:c.height}));
  await client.page.mouse.move(rect.x+rect.width*.3,rect.y+rect.height*.5);
  await client.page.mouse.down({button:'middle'});await inputFrames(client);
  const start=await client.page.evaluate(()=>({x:aetherInput.x,y:aetherInput.y}));
  const current=await canvas.boundingBox();
  const quarterTurn=90/(await hudLayout(client)).cameraOrbit.yawPerPhysicalPixel;
  await client.page.mouse.move(current.x+(start.x+quarterTurn)*current.width/size.w,current.y+start.y*current.height/size.h,{steps:6});
  await inputFrames(client);await client.page.mouse.up({button:'middle'});await inputFrames(client);
 }
 await key(client,'Home',100);client.camera={yaw:225,pitch:42,distance:18,fov:45};
}
await mkdir(logs,{recursive:true});
try{
 report.layout=prepareHudGeometry();
 browser=await chromium.launch({...(process.env.AETHER_CHROME_EXECUTABLE ? {executablePath:path.resolve(process.env.AETHER_CHROME_EXECUTABLE)} : {channel:'chrome'}),headless:true,args:['--enable-gpu']});
 report.browserVersion=browser.version();
 const deviceScaleFactor=Number(process.env.OATHMERE_DEVICE_SCALE_FACTOR || (process.env.OATHMERE_CHARACTERS_ONLY==='1'?2:1));
 assert.ok(Number.isFinite(deviceScaleFactor) && deviceScaleFactor>=1 && deviceScaleFactor<=3,'Device scale factor must be between one and three');
 report.deviceScaleFactor=deviceScaleFactor;
 const context=await browser.newContext({viewport:{width:1440,height:1000},deviceScaleFactor});
 const a=await open(context);
 activeClient=a;
 report.adapter=await a.page.evaluate(()=>aetherRuntime.adapter);
 assert.ok(isHardwareAdapter(report.adapter),'Hardware WebGPU required');
 await until(()=>a.page.evaluate(()=>aetherRuntime.meshDraws>0),'visible village geometry');
 report.meshDraws=await a.page.evaluate(()=>aetherRuntime.meshDraws);
 assert.equal(await a.page.evaluate(()=>typeof globalThis.aetherTest),'undefined');
 report.initialOtherPlayers=a.wire.state.players.filter(p=>p.id!==a.wire.state.you).map(p=>p.id);
 if(process.env.OATHMERE_EXPECT_NATIVE==='1')assert.ok(report.initialOtherPlayers.length>0,'Expected the separately launched Vulkan client');
 assert.ok(a.wire.state.players.filter(player=>player.id!==a.wire.state.you).every(player=>
  ['inventory','xp','slotsUsed','bagSlots','skills','skillXp','legacyXp','adventureStage','contractsCompleted'].every(field=>!(field in player))),
  'Remote players expose no private inventory or progression');
 report.remoteProgressPrivate=true;
 record('join',a);
 if(process.env.OATHMERE_RECIPES_ONLY!=='1' && process.env.OATHMERE_WORKSHOP_ONLY!=='1' && process.env.OATHMERE_TINY_UI_ONLY!=='1' && process.env.OATHMERE_CAMERA_ONLY!=='1' && process.env.OATHMERE_COMBAT_ONLY!=='1' && process.env.OATHMERE_CHARACTERS_ONLY!=='1' && process.env.OATHMERE_ADVENTURE_ONLY!=='1' && process.env.OATHMERE_SKILLS_ONLY!=='1' && process.env.OATHMERE_SKILLS_UI_ONLY!=='1' && process.env.OATHMERE_BACKPACK_ONLY!=='1' && process.env.OATHMERE_BACKPACK_UI_ONLY!=='1' && process.env.OATHMERE_HUD_ONLY!=='1' && process.env.OATHMERE_SOCIAL_UI_ONLY!=='1' && process.env.OATHMERE_PANELS_UI_ONLY!=='1'){
 await inventoryChecks(a);
 await cameraChecks(a);
 await buildingViews(a);
 await walkNear(a,world.spawn.x,world.spawn.z+5);
 await ground(a,world.spawn.x,world.spawn.z+5);
 const tree=world.resources.findLast(r=>r.kind==='tree');let ore=world.resources.find(r=>r.kind==='ore');
 await until(()=>a.wire.state.resources.some(r=>r.id===tree.id && r.remaining>=5),'regrown qualification tree');
 await walkNear(a,tree.x,tree.z);
 await click(a,tree.x,1.5,tree.z);
 await until(()=>own(a)?.action==='gather' && Math.hypot(own(a).x-tree.x,own(a).z-tree.z)<=1.6,'tree arrival');
 await poseFrames(a,'chop','gather');
 await until(()=>count(a,'log')>=5,'five logs');record('five logs',a);
 await walkNear(a,world.guide.x,world.guide.z);
 const useLog=await itemPixel(a,'log','right');await pause(150);
 await menuRow(a,contextRect(useLog,4),0);
 await click(a,world.guide.x,1,world.guide.z);
 await until(()=>a.wire.state?.questComplete && count(a,'coin')>=5,'quest reward');record('quest reward',a);
 await equip(a,'bronze_pickaxe');
 await walkNear(a,ore.x,ore.z);
 // This is a persistent shared world: the native journey can leave this vein
 // partly harvested. Pose proof needs a complete activity window, not a fresh
 // server. Prefer another full nearby vein; otherwise empty and regrow this one.
 if((a.wire.state.resources.find(r=>r.id===ore.id)?.remaining??0)<3){
  const full=a.wire.state.resources.find(r=>r.remaining>=3 && world.resources.some(w=>w.id===r.id&&w.kind==='ore'));
  if(full){ore=world.resources.find(r=>r.id===full.id);await walkNear(a,ore.x,ore.z);}
  else{
   if(a.wire.state.resources.find(r=>r.id===ore.id)?.remaining>0){await click(a,ore.x,.5,ore.z);await until(()=>a.wire.state.resources.find(r=>r.id===ore.id)?.remaining===0,'finish partial shared vein');}
   await until(()=>a.wire.state.resources.find(r=>r.id===ore.id)?.remaining>=3,'shared ore regrowth',30);
  }
 }
 await click(a,ore.x,.5,ore.z);
 await until(()=>own(a)?.action==='gather' && Math.hypot(own(a).x-ore.x,own(a).z-ore.z)<=1.6,'ore arrival');
 await poseFrames(a,'mine','gather');
 await until(()=>count(a,'ore')>=1,'copper');record('copper',a);
 await equip(a,'bronze_sword');
 await walkNear(a,world.slime.x,world.slime.z);
 await click(a,world.slime.x,.5,world.slime.z);
 await until(()=>count(a,'coin')>=7,'combat reward');assert.ok(own(a).hp<100);record('combat reward',a);
 await a.page.screenshot({path:path.join(logs,'webgpu-gameplay.png')});
 const tick=a.wire.state.tick,closed=a.wire.closed;
 const water=world.water[0],blocked=[water.minX+.5,water.minZ+.5];
 await walkNear(a,...blocked);
 await click(a,blocked[0],0,blocked[1]);
 await until(()=>a.wire.rejections.some(m=>/blocked/i.test(m)),'authoritative water rejection');
 await until(()=>a.wire.state.tick>tick+12,'blocked click feedback');
 assert.equal(a.wire.closed,closed,'Rejected gameplay must preserve the session');record('blocked click stays connected',a);
 const secondContext=await browser.newContext({viewport:{width:1440,height:1000}});
 const b=await open(secondContext);
 await until(()=>a.wire.state.players.some(p=>p.id===b.wire.state.you),'shared presence');
 assert.notEqual(a.wire.state.you,b.wire.state.you);
 assert.ok(a.wire.state.players.filter(p=>p.id!==a.wire.state.you).every(p=>!('inventory' in p) && !('xp' in p) && !('slotsUsed' in p)),'Remote progress remains private');
 record('second browser joins',a);
 await b.page.close();await secondContext.close();
 await until(()=>!a.wire.state.players.some(p=>p.id===b.wire.state.you),'leave propagation');record('second browser leaves',a);
 const player=a.wire.state.you;
 await a.page.setViewportSize({width:900,height:800});await pause(300);
 await a.page.screenshot({path:path.join(logs,'webgpu-compact.png')});
 const connection=sessionControls(await hudLayout(a));
 await pixel(a,...connection.toggle);await pause(150);
 await pixel(a,...connection.disconnect);
 await until(()=>a.wire.closed>closed,'Disconnect button');
 a.wire.state=null;a.wire.welcome=null;
 await pixel(a,...connection.reconnect);
 await until(()=>a.wire.welcome && a.wire.state,'Reconnect button');
 assert.equal(a.wire.state.you,player);assert.equal(count(a,'coin'),7);record('reconnect preserves profile',a);
 await until(()=>a.page.evaluate(()=>aetherRuntime.platform?.committedWrites>0),'credential storage');
 await a.page.reload();
 await a.page.waitForFunction(()=>aetherRuntime.rendererReady);
 a.wire.state=null;a.wire.welcome=null;
 await a.page.locator('#start').click();
 await until(()=>a.wire.welcome && a.wire.state,'reload resumes saved profile');
 assert.equal(a.wire.state.you,player);assert.equal(count(a,'coin'),7);record('reload preserves profile',a);
 }
 if(process.env.OATHMERE_RECIPES_ONLY==='1'){
  report.stationRecipes={};await qualifyStationRecipes(a,{world,own,count,until,pause,walkNear,click,pixel,itemPixel,key,equip,hudLayout,logs,record,result:report.stationRecipes});
 }
 else if(process.env.OATHMERE_WORKSHOP_ONLY==='1'){
  report.workshop={};await qualifyWorkshop(a,{world,own,count,until,pause,walkNear,click,pixel,itemPixel,key,equip,hudLayout,logs,record,frontView:characterFrontView,examineLowerWall:workshopLowerWall,journey:process.env.OATHMERE_WORKSHOP_JOURNEY==='1',result:report.workshop});
 }
 else if(process.env.OATHMERE_TINY_UI_ONLY==='1'){
  report.tinyHud={};await qualifyTinyHud(a,{own,pause,pixel,key,hudLayout,tinyCameraChecks,logs,result:report.tinyHud});
 }
 else if(process.env.OATHMERE_CAMERA_ONLY==='1'){
  report.cameraOnly={status:'running'};await cameraChecks(a);report.cameraOnly.status='passed';
 }
 else if(process.env.OATHMERE_COMBAT_ONLY==='1'){
  report.combat={};await qualifyCombat(a,{world,own,count,until,pause,atlasApproach:characterAtlasApproach,frontView:characterFrontView,click,pixel,itemPixel,equip,key,inputFrames,hudLayout,logs,result:report.combat});
 }
 else if(process.env.OATHMERE_CHARACTERS_ONLY==='1'){
  report.characters={worldFixture:path.join(root,'game/assets/world/world.json'),scope:'Character presentation against the existing host; not a latest-world qualification'};await qualifyCharacters(a,{world,own,count,until,pause,walkNear,atlasApproach:characterAtlasApproach,frontView:characterFrontView,click,pixel,equip,key,inputFrames,hudLayout,poseFrames,record,action:process.env.OATHMERE_CHARACTER_ACTION??'both',view:process.env.OATHMERE_CHARACTER_VIEW??'rear',result:report.characters});
 }
 else if(process.env.OATHMERE_PANELS_UI_ONLY==='1'){
  report.panelsUi={};await qualifyPanelsUi(a,{world,own,until,pause,walkNear,click,pixel,key,inputFrames,hudLayout,logs,result:report.panelsUi});
 }
 else if(process.env.OATHMERE_SOCIAL_UI_ONLY==='1'){
  report.socialUi={};
  await qualifySocialUi(a,{until,pause,pixel,key,inputFrames,hudLayout,hardwareAdapter:isHardwareAdapter,logs,result:report.socialUi,openSecond:async()=>{
   const peerContext=await browser.newContext({viewport:{width:640,height:360},deviceScaleFactor});
   try{return {client:await open(peerContext),close:async()=>await peerContext.close()};}
   catch(error){await peerContext.close();throw error;}
  }});
 }
 else if(process.env.OATHMERE_HUD_ONLY==='1')await qualifyHud(a,{world,own,count,until,pause,walkNear,click,pixel,itemPixel,equip,record,bagLayout,hudLayout,menuRow,contextRect,beginDrag,moveDrag,endDrag,key,logs,screenshot:path.join(logs,'webgpu-hud.png')});
 else if(process.env.OATHMERE_BACKPACK_UI_ONLY==='1')report.backpackUi=await qualifyBackpackUi(a,{pixel,bagLayout,pause,logs,beginDrag,moveDrag,endDrag,key,until,own});
 else if(process.env.OATHMERE_BACKPACK_ONLY==='1')await qualifyBackpack(a,{world,own,count,until,pause,walkNear,click,pixel,itemPixel,equip,record,bagLayout,menuRow,contextRect,beginDrag,moveDrag,endDrag,key,logs,screenshot:path.join(logs,'webgpu-backpack.png')});
 else if(process.env.OATHMERE_SKILLS_UI_ONLY==='1')report.skillsUi=await qualifySkillsUi(a,{pixel,bagLayout,pause,logs,key});
 else if(process.env.OATHMERE_SKILLS_ONLY==='1')await qualifySkills(a,{world,own,count,until,pause,walkNear,click,pixel,itemPixel,equip,record,bagLayout,menuRow,contextRect,key,screenshot:path.join(logs,'webgpu-skills.png')});
 else if(world.stations){report.adventure={};await qualifyAdventure(a,{world,own,count,until,pause,walkNear,click,pixel,itemPixel,equip,record,dodge:wardenDodge,attackNow:wardenAttackNow,result:report.adventure,screenshot:path.join(logs,'webgpu-adventure.png')});}
 if(process.env.OATHMERE_RECIPES_ONLY!=='1' && process.env.OATHMERE_WORKSHOP_ONLY!=='1' && process.env.OATHMERE_TINY_UI_ONLY!=='1' && process.env.OATHMERE_CAMERA_ONLY!=='1' && process.env.OATHMERE_COMBAT_ONLY!=='1' && process.env.OATHMERE_CHARACTERS_ONLY!=='1' && process.env.OATHMERE_ADVENTURE_ONLY!=='1' && process.env.OATHMERE_SKILLS_ONLY!=='1' && process.env.OATHMERE_SKILLS_UI_ONLY!=='1' && process.env.OATHMERE_BACKPACK_ONLY!=='1' && process.env.OATHMERE_BACKPACK_UI_ONLY!=='1' && process.env.OATHMERE_HUD_ONLY!=='1' && process.env.OATHMERE_SOCIAL_UI_ONLY!=='1' && process.env.OATHMERE_PANELS_UI_ONLY!=='1')for(const command of ['move','gather','use','attack','equip','unequip','drop','pickup'])assert.ok(a.wire.commands.includes(command),'Actual client sent '+command);
 if(process.env.OATHMERE_NETWORK_CHECKS==='1'){
  const cycleHelper=process.env.OATHMERE_NETWORK_CYCLE_HELPER;
  assert.ok(cycleHelper,'Provide an explicit owned QA host cycle helper');
  const networkCycle=async({label})=>await new Promise((resolve,reject)=>{
   const child=spawn(process.env.OATHMERE_PYTHON||'python',['-X','utf8',cycleHelper,label],{cwd:root,windowsHide:true});
   let output='';child.stdout.on('data',d=>output+=d);child.stderr.on('data',d=>output+=d);
   child.on('error',reject);child.on('close',code=>code===0?resolve():reject(new Error('Owned network cycle failed: '+output)));
  });
  networkFaultWindow=true;
  try{report.network=await qualifyNetwork(a,{own,until,pause,pixel,record,hudLayout,networkCycle,screenshot:path.join(logs,'webgpu-network.png')});}
  finally{networkFaultWindow=false;}
 }
 assert.equal(report.errors.length,0,report.errors.join('\n'));
 assert.equal(report.consoleErrors.length,0,report.consoleErrors.join('\n'));
 report.snapshots=a.wire.snapshots;report.commands=a.wire.commands;
 report.status='passed';await context.close();
}catch(error){
 report.error=error.stack;
 if(activeClient){
  report.lastState=activeClient.wire.state;report.commands=activeClient.wire.commands;report.rejections=activeClient.wire.rejections;report.lastInput=activeClient.lastInput;report.lastProjection=activeClient.lastProjection;
  await activeClient.page.screenshot({path:path.join(logs,'webgpu-failure.png')}).catch(()=>{});
 }
}
finally{
 await browser?.close();report.browserClosed=!browser || !browser.isConnected();
 await writeFile(path.join(logs,'browser-gameplay.json'),JSON.stringify(report,null,2));
 console.log(JSON.stringify({status:report.status,report:path.join(logs,'browser-gameplay.json'),error:report.error,tinyHud:report.tinyHud,cameraOnly:report.cameraOnly,combat:report.combat?{status:report.combat.status,checks:report.combat.checks,captures:report.combat.captures?.map(capture=>({label:capture.label,path:capture.path})),ledger:{samples:report.combat.ledger?.samples?.length,dropped:report.combat.ledger?.dropped,errors:report.combat.ledger?.errors},normalCanvas:report.combat.normalCanvas,compactCanvas:report.combat.compactCanvas}:undefined},null,2));process.exitCode=report.status==='passed'?0:1;
}
