import test from 'node:test';
import assert from 'node:assert/strict';
import {readFile} from 'node:fs/promises';
import path from 'node:path';
import {characterActivities,characterOrbitGesture,validateCharacterView,closestFullResource,discoverFullResource,stationaryPoseGuard,qualifyCharacters} from '../character_browser_route.mjs';

test('explicit character action selection is bounded and rejects unknown scopes before input',async()=>{
 assert.deepEqual(characterActivities('both').map(a=>a.label),['chop','mine']);
 assert.deepEqual(characterActivities('mine').map(a=>a.label),['mine']);
 assert.deepEqual(characterActivities('chop').map(a=>a.label),['chop']);
 for(const action of ['', 'attack','Mine',null])assert.throws(()=>characterActivities(action),/Character action must be/);
 let input=false;
 await assert.rejects(qualifyCharacters({}, {action:'attack',pixel:async()=>{input=true;}}),/Character action must be/);
 assert.equal(input,false);
 assert.equal(validateCharacterView('front'),'front');assert.equal(validateCharacterView('rear'),'rear');
 assert.throws(()=>validateCharacterView('side'),/Character view must be/);
 await assert.rejects(qualifyCharacters({}, {view:'side',pixel:async()=>{input=true;}}),/Character view must be/);
 assert.equal(input,false);
});

test('half-turn uses physical render-pixel sensitivity and real CSS mapping across DPR and HUD scales',()=>{
 for(const [size,rect,sidebar] of [
  [{w:1280,h:720,displayScale:1},{x:0,y:0,width:1280,height:720},1052],
  [{w:2560,h:1440,displayScale:2},{x:0,y:0,width:1280,height:720},2104],
  [{w:2748,h:1546,displayScale:2.000323467572376},{x:33,y:57,width:1374,height:772.875},2292]
 ]){
  const gesture=characterOrbitGesture(size,{sidebar:[sidebar,0,size.w-sidebar,size.h],scale:3,cameraOrbit:{yawPerPhysicalPixel:.25/size.displayScale,normalizedToDisplayPoints:true,displayScale:size.displayScale}});
  assert.ok(Math.abs(gesture.end[0]-gesture.start[0]-720*size.displayScale)<1e-9);assert.equal(gesture.end[1]-gesture.start[1],0);
  assert.equal(gesture.degreesPerPhysicalPixel,.25/size.displayScale);assert.equal(gesture.degrees,180);
  assert.ok(gesture.start[0]>0&&gesture.end[0]<sidebar);
  const css=p=>[rect.x+p[0]*rect.width/size.w,rect.y+p[1]*rect.height/size.h];
  const start=css(gesture.start),end=css(gesture.end);
  assert.ok(Math.abs((end[0]-start[0])*size.w/rect.width/size.displayScale-720)<1e-9,'Actual CSS displacement normalizes display density without dividing by authored HudScale');
 }
});

test('actual front-view helper uses selected density-aware sensitivity and acknowledges middle down before moving',async()=>{
 const source=await readFile(new URL('../qualify_browser.mjs',import.meta.url),'utf8');
 const helper=source.slice(source.indexOf('async function characterFrontView('),source.indexOf('async function cameraChecks('));
 for(const density of [1,2]){
  const size={w:1280*density,h:720*density,displayScale:density},raw={x:0,y:0,buttons:0};const calls=[];
  const client={camera:{yaw:225,pitch:42,distance:18,fov:45},wire:{commandPackets:[]},page:{mouse:{up:async()=>{raw.buttons=0;calls.push('up');},down:async()=>{raw.buttons=4;calls.push('down');}},evaluate:async()=>({...raw})}};
  const geometry={sidebar:[1052*density,0,228*density,720*density],scale:3,cameraOrbit:{yawPerPhysicalPixel:.25/density,normalizedToDisplayPoints:true,displayScale:density}};
  const factory=new Function('canvasSize','hudLayout','characterOrbitGesture','inputFrames','dragPointer','pause','assert',helper+';return characterFrontView;');
  const run=factory(async()=>size,async()=>geometry,characterOrbitGesture,async()=>{calls.push('ack');return {};},async(_,point)=>{raw.x=point[0];raw.y=point[1];calls.push('move');},async()=>{},assert);
  const evidence=await run(client);
  assert.equal(evidence.delta[0],720*density);assert.equal(evidence.delta[1],0);assert.equal(evidence.expectedCamera.yaw,45);
  assert.deepEqual(calls.slice(0,6),['up','ack','move','down','ack','move']);
  assert.equal(client.wire.commandPackets.length,0);
 }
});

test('nearest resource requires available full authored capacity and stable tie order',()=>{
 const world={resources:[{id:5,kind:'tree',x:1,z:0,capacity:5},{id:4,kind:'tree',x:-1,z:0,capacity:5},{id:3,kind:'tree',x:0,z:0,capacity:5},{id:2,kind:'ore',x:0,z:0,capacity:4}]};
 const resources=[{id:5,available:true,remaining:5},{id:4,available:true,remaining:5},{id:3,available:true,remaining:4},{id:2,available:true,remaining:4}];
 assert.equal(closestFullResource(world,{resources},{x:0,z:0},'tree').id,4);
 resources[1].available=false;assert.equal(closestFullResource(world,{resources},{x:0,z:0},'tree').id,5);
 resources[0].remaining=4;assert.equal(closestFullResource(world,{resources},{x:0,z:0},'tree'),null);
 assert.equal(closestFullResource(world,{resources},{x:NaN,z:0},'ore'),null);
 assert.equal(closestFullResource(world,{resources:[]},{x:0,z:0},'ore'),null);
});

test('resource outside snapshot interest is approached by Atlas before waiting for real full visibility',async()=>{
 const calls=[],world={resources:[{id:1,kind:'tree',x:0,z:0,capacity:3},{id:4,kind:'ore',x:23.5,z:14.5,capacity:4,respawnSeconds:15}]};
 const actor={x:0,z:0};const client={wire:{state:{tick:100,resources:[{id:1,available:true,remaining:3}]}}};const result={};
 const resource=await discoverFullResource(client,'ore',{world,own:()=>actor,result,
  atlasApproach:async(_,candidate)=>{calls.push('Atlas reachable approach');assert.equal(candidate.id,4);assert.equal(client.wire.state.resources.some(r=>r.id===4),false);actor.x=21.5;actor.z=13.5;client.wire.state.resources.push({id:4,available:false,remaining:0});},
  until:async(check,label)=>{calls.push(label);if(!check()){client.wire.state.resources.find(r=>r.id===4).available=true;client.wire.state.resources.find(r=>r.id===4).remaining=4;}assert.ok(check());}
 });
 assert.equal(resource.id,4);assert.equal(calls[0],'Atlas reachable approach');
 assert.ok(calls.some(label=>label.includes('visibility')));assert.ok(calls.some(label=>label.includes('regrowth')));
 assert.equal(result.discoveries[0].fullRemaining,4);
});

test('a visible partially depleted vein is not treated as full or assumed to regrow',async()=>{
 const world={resources:[{id:4,kind:'ore',x:1,z:0,capacity:4},{id:5,kind:'ore',x:3,z:0,capacity:4}]};
 const client={wire:{state:{resources:[{id:4,available:true,remaining:2}]}}};const approached=[];
 const resource=await discoverFullResource(client,'ore',{world,own:()=>({x:0,z:0}),atlasApproach:async(_,r)=>{approached.push(r.id);client.wire.state.resources.push({id:5,available:true,remaining:4});},until:async check=>assert.ok(check()),result:{}});
 assert.equal(resource.id,5);assert.deepEqual(approached,[5]);
});

test('actual Atlas discovery helper travels to planner walkable approach, never a blocked resource center',async()=>{
 const source=await readFile(new URL('../qualify_browser.mjs',import.meta.url),'utf8');
 const helper=source.slice(source.indexOf('async function characterAtlasApproach('),source.indexOf('async function cameraChecks('));
 const calls=[],world={},client={};
 const own=()=>({x:0.5,z:-9.5});
 const navigation={route:(from,to,radius)=>{assert.deepEqual(from,[.5,-9.5]);assert.deepEqual(to,[23.5,14.5]);assert.equal(radius,2);return [[19.5,12.5],[21.5,13.5]];}};
 const travel=async(c,x,z)=>{assert.equal(c,client);calls.push([x,z]);};
 const factory=new Function('own','navigation','panelsAtlasTravel','world','until','pause','pixel','key','hudLayout',helper+';return characterAtlasApproach;');
 await factory(own,navigation,travel,world,()=>{},()=>{},()=>{},()=>{},()=>{})(client,{id:4,x:23.5,z:14.5});
 assert.deepEqual(calls,[[21.5,13.5]]);
});

test('stationary pose requires authoritative active target, equipped tool, finite coordinates and settled motion',()=>{
 const guard=stationaryPoseGuard('gather',{tool:'bronze_axe',resource:{id:5040,x:-12,z:-23}});
 const active={phase:'active',target:5040};
 const largeOakActor={x:-10.256057108294808,z:-22.03114283794156,action:'gather',equipment:[{slot:'weapon',item:'bronze_axe'}]};
 assert.equal(guard(largeOakActor,0,active),false);assert.equal(guard(largeOakActor,800,active),true,'Server-active large oak at its authored1.995m reach is valid');
 assert.equal(guard(largeOakActor,900,{phase:'active',target:5039}),false,'A different picked resource cannot qualify');
 assert.equal(guard(largeOakActor,1000,{phase:'approaching',target:5040}),false,'Approaching is not an active stationary gather');
 const ordinary=stationaryPoseGuard('gather',{tool:'bronze_axe'});
 const actor={x:1,z:0,action:'gather',equipment:[{slot:'weapon',item:'bronze_axe'}]};
 assert.equal(ordinary(actor,0),false);assert.equal(ordinary(actor,799),false);assert.equal(ordinary(actor,800),true);
 actor.x=1.1;assert.equal(ordinary(actor,1000),false);assert.equal(ordinary(actor,1800),true);
 actor.action='move';assert.equal(ordinary(actor,2000),false);actor.action='gather';assert.equal(ordinary(actor,3000),false);
 actor.equipment=[];assert.equal(ordinary(actor,5000),false);actor.equipment=[{slot:'weapon',item:'bronze_axe'}];
 actor.x=NaN;assert.equal(ordinary(actor,10000),false);actor.x=1;
 assert.equal(ordinary(actor,11000),false);assert.equal(ordinary(actor,11800),true);
 const creep=stationaryPoseGuard('gather');
 for(let i=0;i<20;i++)assert.equal(creep({action:'gather',x:i*.004,z:0},i*100),false,'Cumulative slow drift cannot qualify as stationary');
});

test('bounded route captures actual gathering and stops then Home-resets before next projection',async()=>{
 for(const selection of ['both','mine','chop'])for(const view of ['rear','front']){
 const calls=[],actor={x:0,z:0,action:'idle',xp:0,equipment:[]},inventory={log:0,ore:0};
 const world={resources:[{id:1,kind:'tree',x:1,z:0,capacity:5},{id:3,kind:'tree',x:-2,z:0,capacity:3,harvestTree:true,collisionRadius:1.625},{id:2,kind:'ore',x:2,z:0,capacity:4}]};
 const client={wire:{state:{resources:world.resources.map(r=>({id:r.id,available:true,remaining:r.capacity})),skills:{woodcutting:0,mining:0}},commandPackets:[]},camera:{}};
 let now=0;
 const api={world,own:()=>actor,count:(_,item)=>inventory[item]??0,until:async check=>{for(let n=0;n<20&&!check();n++)now+=100;assert.ok(check());},pause:async()=>{},
  equip:async(_,tool)=>{calls.push('equip:'+tool);actor.equipment=[{slot:'weapon',item:tool}];},
  pixel:async()=>{calls.push('stop');actor.action='idle';client.wire.state.action={phase:'idle',target:0};client.wire.commandPackets.push({type:'stop'});},hudLayout:async()=>({stop:[1,2]}),
  key:async(_,key)=>calls.push(key),inputFrames:async()=>{},
  walkNear:async()=>{assert.equal(actor.action,'idle');calls.push('walk');},
  click:async(_,x)=>{calls.push('click');actor.x=x===1?-3.995:x;actor.action='gather';const target=x===1?3:2;client.wire.state.action={phase:'active',target};client.wire.commandPackets.push({type:'gather',target});},
  poseFrames:async(_,label,action,options)=>{calls.push('capture:'+label);assert.equal(action,'gather');assert.equal(actor.action,'gather');assert.equal(options.resource.id,label==='chop'?3:2,'Capture follows real picked target');assert.equal(options.resetCamera,false);assert.equal(options.phases,2);assert.equal(options.fromCanvasFrame,true);assert.equal(options.frameFormat,'jpeg');assert.equal(options.pageFrame,true);assert.equal(options.settleMs,0);assert.equal(options.width,360);assert.equal(options.height,420);inventory[label==='chop'?'log':'ore']++;actor.xp+=10;return {label};},
  frontView:async()=>{assert.equal(actor.action,'idle');calls.push('front orbit');return {degrees:180};},record:()=>{},result:{},now:()=>now,action:selection,view};
 await qualifyCharacters(client,api);
 const selected=characterActivities(selection);
 assert.equal(api.result.selection,selection);assert.equal(api.result.view,view);assert.equal(api.result.status,'passed');assert.equal(api.result.activities.length,selected.length);
 assert.deepEqual(api.result.activities.map(a=>a.label),selected.map(a=>a.label));
 for(const activity of selected){const at=calls.indexOf('capture:'+activity.label);assert.deepEqual(calls.slice(at+1,at+3),['stop','Home']);}
 assert.ok(api.result.activities.every(a=>a.receipt.itemDelta===1&&a.receipt.xpDelta===10));
 if(selection!=='mine'){assert.equal(api.result.attempts[0].requestedTarget,1);assert.equal(api.result.attempts[0].gatherPacket.target,3);}
 assert.deepEqual(calls.filter(x=>x.startsWith('equip:')),selected.map(a=>'equip:'+a.tool));
 assert.equal(calls.filter(x=>x==='front orbit').length,view==='front'?selected.length:0);
 for(let at=0;at<calls.length;at++)if(calls[at]==='front orbit')assert.equal(calls[at+1],'click','Orbit finishes before gather projection');
 assert.ok(!client.wire.commandPackets.some(p=>p.type==='attack'||p.type==='talk'));
 }
});

test('existing poseFrames captures only after its stationary guard and preserves real crop/phase ordering',async()=>{
 const source=await readFile(new URL('../qualify_browser.mjs',import.meta.url),'utf8');
 const poseSource=source.slice(source.indexOf('async function poseFrames('),source.indexOf('async function canvasSize('));
 const calls=[],actor={x:1,z:0,action:'gather',equipment:[{slot:'weapon',item:'bronze_axe'}]},report={};let now=0,settled=false;
 const canvas={boundingBox:async()=>({x:10,y:20,width:1440,height:1000}),evaluate:async()=>({w:2880,h:2000}),screenshot:async()=>{assert.ok(settled);calls.push('canvas');return Buffer.from('canvas');}};
 const client={wire:{state:{tick:5,action:{phase:'active',target:1}}},page:{locator:()=>canvas,mouse:{move:async()=>calls.push('zoom pointer'),wheel:async()=>calls.push('zoom')},screenshot:async options=>{assert.ok(settled);calls.push('phase');assert.deepEqual(options.clip,{x:640,y:415,width:180,height:210});return Buffer.from('pixels');},evaluate:async()=>20}};
 const factory=new Function('assert','stationaryPoseGuard','own','until','pause','inputFrames','path','logs','report','key','Date',poseSource+';return poseFrames;');
 const pose=factory(assert,stationaryPoseGuard,()=>actor,async check=>{assert.equal(check(),false);now=800;assert.equal(check(),true);settled=true;calls.push('stationary');},async()=>{},async()=>{},path,'captures',report,async()=>calls.push('Home'),{now:()=>now});
 const result=await pose(client,'chop','gather',{resource:{id:1,x:0,z:0},tool:'bronze_axe',width:360,height:420,phases:3,fullCanvas:true,resetCamera:false});
 assert.deepEqual(calls,['zoom pointer','zoom','stationary','canvas','phase','phase','phase']);
 assert.equal(result.captures.length,3);assert.equal(result.changedPixels,20);
 assert.equal(report.animationFrames[0],result);
 assert.ok(result.captures.every(phase=>phase.action==='gather'&&phase.tick===5));
});

test('character captures two active full frames before deriving exact crops, with no extra screenshot or700ms delay',async()=>{
 const source=await readFile(new URL('../qualify_browser.mjs',import.meta.url),'utf8');
 const poseSource=source.slice(source.indexOf('async function poseFrames('),source.indexOf('async function canvasSize('));
 const calls=[],actor={x:1,z:0,action:'gather',equipment:[{slot:'weapon',item:'bronze_axe'}]},report={};let now=0,frames=0;
 const canvas={boundingBox:async()=>({x:10,y:20,width:1440,height:1000}),evaluate:async()=>({w:2880,h:2000}),screenshot:async()=>assert.fail('Character full-frame capture must avoid locator stable/scroll waits')};
 const originalBitmap=globalThis.createImageBitmap,originalCanvas=globalThis.OffscreenCanvas;
 globalThis.createImageBitmap=async()=>({width:2880,height:2000});
 globalThis.OffscreenCanvas=class {
  constructor(width,height){assert.deepEqual([width,height],[360,420]);}
  getContext(){return {imageSmoothingEnabled:true,drawImage(...args){assert.deepEqual(args.slice(1),[1260,790,360,420,0,0,360,420]);}};}
  async convertToBlob(){return new Blob(['crop bytes']);}
 };
 try{
  const client={wire:{state:{tick:5,action:{phase:'active',target:1}}},page:{locator:()=>canvas,mouse:{move:async()=>{},wheel:async()=>{}},screenshot:async options=>{assert.equal(options.type,'jpeg');assert.equal(options.quality,85);assert.equal(options.scale,'device');assert.deepEqual(options.clip,{x:10,y:20,width:1440,height:1000});calls.push('full frame');frames++;return Buffer.from('captured JPEG');},evaluate:async(fn,args)=>{
   if(Array.isArray(args))return 20;
   assert.equal(frames,2,'Both authoritative active frames captured before crop work');calls.push('derive crop');actor.action='idle';return await fn(args);
  }}};
  const factory=new Function('assert','stationaryPoseGuard','own','until','pause','inputFrames','path','logs','report','key','Date','writeFile',poseSource+';return poseFrames;');
  const pose=factory(assert,stationaryPoseGuard,()=>actor,async check=>{assert.equal(check(),false);now=800;assert.equal(check(),true);},async ms=>assert.notEqual(ms,700,'No redundant settle consumes the three-charge lifetime'),async()=>{},path,'captures',report,async()=>{}, {now:()=>now},async()=>calls.push('save crop'));
  const result=await pose(client,'chop','gather',{resource:{id:1},tool:'bronze_axe',width:360,height:420,phases:2,fullCanvas:true,fromCanvasFrame:true,pageFrame:true,frameFormat:'jpeg',settleMs:0,resetCamera:false});
  assert.deepEqual(calls,['full frame','full frame','derive crop','save crop','derive crop','save crop']);
  assert.equal(result.captures.length,2);assert.equal(result.changedPixels,20);assert.ok(result.captures.every(c=>c.action==='gather'));
  assert.ok(result.captures.every(c=>c.canvasScreenshot.endsWith('.jpg')));
  assert.equal(report.animationAttempts[0].status,'passed');
  for(const stage of ['zoom','stationary','settle','capture phase 0','capture phase 1'])assert.ok(report.animationAttempts[0].timings.some(t=>t.stage===stage&&Number.isFinite(t.wallMs)));
 }finally{globalThis.createImageBitmap=originalBitmap;globalThis.OffscreenCanvas=originalCanvas;}
});

test('expired action during screenshot remains a failure with complete wall/tick provenance',async()=>{
 const source=await readFile(new URL('../qualify_browser.mjs',import.meta.url),'utf8');
 const poseSource=source.slice(source.indexOf('async function poseFrames('),source.indexOf('async function canvasSize('));
 let now=0;const report={},actor={x:1,z:0,action:'gather',equipment:[{slot:'weapon',item:'bronze_axe'}]};
 const client={wire:{state:{tick:100,action:{phase:'active',target:1}}},page:{
  locator:()=>({boundingBox:async()=>({x:0,y:0,width:1440,height:1000}),evaluate:async()=>({w:2880,h:2000})}),
  mouse:{move:async()=>{},wheel:async()=>{now+=100;client.wire.state.tick+=2;}},
  screenshot:async()=>{now+=1200;client.wire.state.tick+=24;actor.action='idle';client.wire.state.action={phase:'idle',target:0};return Buffer.from('JPEG');},
  evaluate:async()=>assert.fail('An expired active window must never derive or validate a crop')
 }};
 const factory=new Function('assert','stationaryPoseGuard','own','until','pause','inputFrames','path','logs','report','key','Date','writeFile',poseSource+';return poseFrames;');
 const pose=factory(assert,stationaryPoseGuard,()=>actor,async check=>{assert.equal(check(),false);now+=800;client.wire.state.tick+=16;assert.equal(check(),true);},async()=>{},async()=>{},path,'captures',report,async()=>{}, {now:()=>now},async()=>assert.fail());
 await assert.rejects(pose(client,'chop','gather',{resource:{id:1},tool:'bronze_axe',width:360,height:420,phases:2,fullCanvas:true,fromCanvasFrame:true,pageFrame:true,frameFormat:'jpeg',settleMs:0,resetCamera:false}),/Authoritative activity remains active/);
 const attempt=report.animationAttempts[0];assert.equal(attempt.status,'failed');assert.equal(attempt.wallMs,2100);
 const capture=attempt.timings.find(t=>t.stage==='capture phase 0');assert.equal(capture.wallMs,1200);assert.equal(capture.ticks,24);assert.equal(capture.before.action,'gather');assert.equal(capture.after.action,'idle');
 assert.equal(attempt.captures.length,1);assert.equal(attempt.captures[0].activeAfter,false);assert.equal(attempt.captures[0].finished.action,'idle');
});
