import assert from 'node:assert/strict';
import {hudGeometry,fittedMapPoint} from './hud_geometry.mjs';
import {contextRowPoint,gearWeaponPoint} from './qualification_geometry.mjs';
import {chooseHudTab,showWorldHud} from './qualification_ui.mjs';
export {hudGeometry};

export async function qualifyHudPanels(a,{layout,pause,shot,pixel,key,assertLocal}){
 const tab=async name=>chooseHudTab(a,name,{key,pixel,pause,layout});
 const worldHud=async()=>showWorldHud(a,{key,pixel,pause,layout});
 for(const viewport of [{width:1440,height:1000},{width:900,height:800},{width:640,height:600}]){
  await a.page.setViewportSize(viewport);await pause(450);const l=await layout(),suffix=String(viewport.width);
  for(const [x,y,w,h] of [l.sidebar,...Array.from({length:28},(_,i)=>l.slotRect(i))])assert.ok(x>=0&&y>=0&&x+w<=l.size.w+.1&&y+h<=l.size.h+.1,'HUD bounds '+JSON.stringify({viewport,rect:[x,y,w,h],size:l.size}));
  await tab('bag');await shot('bag-'+suffix);
  for(const name of ['skills','journal']){
   await tab(name);
   if(name==='skills'){
    for(let i=0;i<4;i++)await pixel(a,...l.skillTile(i));
    for(let i=1;i<l.skillGuidePages;i++)await pixel(a,...l.skillGuideNext);
    await shot('skills-level-twenty-'+suffix);
   }
   await pixel(a,...l.slot(2));await pause(150);assertLocal('Hidden bag/tab cannot emit intent');await shot(name+'-'+suffix);
  }
  await worldHud();await pixel(a,...l.objective);await shot('objective-journal-'+suffix);assertLocal('Objective opens locally');
  await worldHud();await pixel(a,...l.mapTitle);await pause(150);await shot('expanded-map-'+suffix);await pixel(a,...l.mapClose);await pause(150);assertLocal('Map title/close remain local');
 }
 await a.page.setViewportSize({width:1440,height:1000});await pause(450);const l=await layout();
 await worldHud();await pixel(a,...l.sessionToggle);await pause(150);await pixel(a,...l.name);await key(a,'KeyJ',100);await key(a,'KeyK',100);await key(a,'KeyM',100);await shot('name-captures-j-k-m');assertLocal('Captured keys emit no world input');await key(a,'Escape',100);
 for(const binding of ['KeyJ','KeyK']){await key(a,binding,100);await shot('keyboard-'+binding);await key(a,binding,100);}
 await tab('bag');
}

export async function qualifyHud(a,api){
 const {world,own,count,until,pause,walkNear,click,pixel,key,record,beginDrag,moveDrag,endDrag,menuRow,contextRect}=api;
 const layout=async()=>api.hudLayout?await api.hudLayout(a):hudGeometry(await a.page.locator('#canvas').evaluate(c=>({w:c.width,h:c.height})));
 const slots=()=>[...a.wire.state.bagSlots];
 const economic=()=>({bag:slots(),inventory:structuredClone(own(a).inventory),equipment:structuredClone(own(a).equipment),skills:{...a.wire.state.skills},xp:own(a).xp,hp:own(a).hp,legacy:a.wire.state.legacyXp});
 async function shot(label){record(label,a);if(api.screenshot)await a.page.screenshot({path:api.screenshot.replace(/\.png$/,`-${label}.png`)});}
 async function tab(name){await chooseHudTab(a,name,{key,pixel,pause,layout});}
 async function drag(from,to){await beginDrag(a,from);await moveDrag(a,to);await endDrag(a,to);}
 async function placed(expected){await until(()=>JSON.stringify(slots())===JSON.stringify(expected),'HUD authoritative slots');}
 async function stop(){await pixel(a,...(await layout()).stop);await until(()=>a.wire.state.action.phase==='idle','stop activity');}
 async function mapTravel(x,z){
  await key(a,'KeyM',100);await pause(150);
  const l=await layout();
  await pixel(a,...l.mapControls[2]);await pause(150);
  await pixel(a,...fittedMapPoint(l.size,world.bounds,x,z));await pause(150);
  await pixel(a,...l.mapControls[5]);await pause(150);
 }
 const expected=['bronze_axe','bronze_pickaxe','bronze_sword',...Array(25).fill('')];
 assert.deepEqual(slots(),expected,'Fresh HUD profile');
 await tab('bag');
 let l=await layout(),before=economic(),commands=a.wire.commandPackets.length;
 await beginDrag(a,l.slot(0));await moveDrag(a,l.slot(1));await shot('drag-ghost');
 assert.equal(a.wire.commandPackets.length,commands,'Held drag stays local');
 await endDrag(a,l.slot(1));[expected[0],expected[1]]=[expected[1],expected[0]];await placed(expected);
 assert.deepEqual({...economic(),bag:before.bag},before,'Swap changes placement only');
 await drag(l.slot(0),l.slot(10));expected[10]=expected[0];expected[0]='';await placed(expected);
 commands=a.wire.commandPackets.length;before=economic();
 await drag(l.slot(10),[l.x+l.width-2,l.y+4]);await pause(200);
 assert.equal(a.wire.commandPackets.length,commands,'Invalid HUD release cancels without intent');assert.deepEqual(economic(),before);
 for(const cancel of ['escape','right','offcanvas']){
  commands=a.wire.commandPackets.length;await beginDrag(a,l.slot(10));await moveDrag(a,l.slot(9));
  let destination=l.slot(9);
  if(cancel==='escape')await key(a,'Escape',100);
  else if(cancel==='right')await pixel(a,...destination,'right');
  else {destination=[-8,-8];await moveDrag(a,destination);}
  await endDrag(a,destination);await pause(150);
  assert.equal(a.wire.commandPackets.length,commands,'Drag cancel emits no world intent: '+cancel);assert.deepEqual(economic(),before);
 }
 await tab('gear');l=await layout();
 await drag(l.slot(1),gearWeaponPoint(l));await until(()=>own(a).equipment?.some(e=>e.item==='bronze_axe'),'HUD equipment drag');expected[1]='';await placed(expected);
 await pixel(a,...l.gear.close);await pause(150);
 const tree=world.resources.find(r=>r.kind==='tree');await walkNear(a,tree.x,tree.z,2);
 const deadline=Date.now()+100000;
 while(count(a,'log')<1){assert.ok(Date.now()<deadline,'Earn log after regrowth');if(own(a).action==='idle')await click(a,tree.x,1.5,tree.z);await pause(200);}
 l=await layout();await pixel(a,...l.stop);await until(()=>own(a).action==='idle','stop after earned log');
 expected[0]='log';await placed(expected);assert.equal(count(a,'log'),1);assert.equal(a.wire.state.skills.woodcutting,10);
 const dropBefore=economic(),groundBefore=a.wire.state.groundItems.map(g=>g.id);
 await drag(l.slot(0),[l.size.w*.5,l.size.h*.6]);
 await until(()=>count(a,'log')===0&&a.wire.state.groundItems.some(g=>!groundBefore.includes(g.id)&&g.item==='log'),'World drag drops earned log');
 const drop=a.wire.state.groundItems.find(g=>!groundBefore.includes(g.id)&&g.item==='log');
 assert.ok(Math.hypot(drop.x-own(a).x,drop.z-own(a).z)<.2,'Server places drop at player');
 assert.deepEqual(a.wire.state.skills,dropBefore.skills,'Drop awards no skill XP');
 await click(a,drop.x,.35,drop.z);await until(()=>count(a,'log')===1&&!a.wire.state.groundItems.some(g=>g.id===drop.id),'Pick world drag drop back up');
 assert.deepEqual(economic(),dropBefore,'Drop/pickup preserves exact items/slots/XP');record('HUD world drag drop pickup',a);
 // The toggle and map send ordinary commands; movement/energy remain server-owned.
 if(a.wire.state.movement.runEnabled){await pixel(a,...(await layout()).run);await until(()=>!a.wire.state.movement.runEnabled,'disable initial run');}
 await until(()=>a.wire.state.movement.energy>=50,'run energy available',60);
 await pixel(a,...(await layout()).run);await until(()=>a.wire.state.movement.runEnabled,'enable running');
 const energy=a.wire.state.movement.energy;
 await mapTravel(world.spawn.x-3,world.spawn.z+3);
 await until(()=>a.wire.state.movement.running&&a.wire.state.movement.energy<energy,'running drains energy');await shot('running-energy');
 await pixel(a,...(await layout()).run);await until(()=>!a.wire.state.movement.runEnabled&&!a.wire.state.movement.running,'walking toggle');await stop();
 const low=a.wire.state.movement.energy;await until(()=>a.wire.state.movement.energy>low,'idle restores energy',20);
 const walking={x:own(a).x,z:own(a).z};await mapTravel(world.spawn.x+3,world.spawn.z+3);
 await until(()=>!a.wire.state.movement.running&&!a.wire.state.movement.runEnabled&&Math.hypot(own(a).x-walking.x,own(a).z-walking.z)>.5,'walking moves without running');await shot('walking-regeneration');await stop();
 // Show approach and actual authoritative timed progress, then one smelt receipt.
 l=await layout();await pixel(a,...l.slot(slots().indexOf('bronze_pickaxe')));await until(()=>own(a).equipment?.some(e=>e.item==='bronze_pickaxe'),'equip pickaxe');
 const ore=world.resources.filter(r=>r.kind==='ore').reduce((near,r)=>!near||Math.hypot(r.x-own(a).x,r.z-own(a).z)<Math.hypot(near.x-own(a).x,near.z-own(a).z)?r:near,null);assert.ok(ore,'Authored ore required');await walkNear(a,ore.x,ore.z,6);
 const mining={ore:count(a,'ore'),xp:a.wire.state.skills.mining};await click(a,ore.x,.5,ore.z);
 await until(()=>a.wire.state.action.phase==='approaching'&&a.wire.state.action.target===ore.id,'gather approaching');await shot('gather-approaching');
 await until(()=>a.wire.state.action.phase==='active'&&a.wire.state.action.progressTicks>0&&a.wire.state.action.totalTicks>0,'gather authoritative progress');await shot('gather-progress');
 await until(()=>count(a,'ore')>=mining.ore+2,'earn two ore');await stop();
 assert.equal(a.wire.state.skills.mining-mining.xp,(count(a,'ore')-mining.ore)*15,'Exact mining receipts');await shot('mining-receipt');
 const furnace=world.stations.find(s=>s.id===601);await walkNear(a,furnace.x,furnace.z,6);
 const smithing={bars:count(a,'copper_bar'),ore:count(a,'ore'),logs:count(a,'log'),xp:a.wire.state.skills.smithing};await click(a,furnace.x,.7,furnace.z);
 await until(()=>a.wire.state.action.phase==='approaching'&&a.wire.state.action.target===601,'smelting approaching');
 await until(()=>a.wire.state.action.phase==='active'&&a.wire.state.action.progressTicks>0&&a.wire.state.action.totalTicks>0,'smelting authoritative progress');await shot('smelting-progress');
 await until(()=>count(a,'copper_bar')===smithing.bars+1,'smelting receipt');
 assert.equal(a.wire.state.skills.smithing,smithing.xp+20);assert.equal(count(a,'ore'),smithing.ore-2);assert.equal(count(a,'log'),smithing.logs-1);await shot('smelting-receipt');
 before=economic();commands=a.wire.commandPackets.length;
 await qualifyHudPanels(a,{layout,pause,shot,pixel,key,assertLocal:message=>{
  assert.equal(a.wire.commandPackets.length,commands,message);assert.deepEqual(economic(),before);
 }});
 l=await layout();
 // Delay full tooltip while keeping the pointer over an actual occupied item.
 await moveDrag(a,l.slot(2));await pause(450);await shot('hover-tooltip');
 await pixel(a,...l.slot(2),'right');await pause(150);const at=a.lastInput;
 const menu=contextRect({...at,size:at.canvas},5);
 await moveDrag(a,contextRowPoint(menu,0));await shot('context-hover');
 await menuRow(a,menu,3);await pause(150);
 assert.equal(a.wire.commandPackets.length,commands,'Local HUD/context actions emit no world command');assert.deepEqual(economic(),before);
 const saved={economy:economic(),player:a.wire.state.you};
 await a.page.reload();await a.page.waitForFunction(()=>aetherRuntime.rendererReady);a.wire.state=null;a.wire.welcome=null;
 await a.page.locator('#start').click();await until(()=>a.wire.welcome&&a.wire.state,'HUD reload reconnect');
 assert.deepEqual({economy:economic(),player:a.wire.state.you},saved,'HUD reload preserves slots/items/skills');
 record('HUD reload exact authoritative state',a);
}
