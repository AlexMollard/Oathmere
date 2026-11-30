import assert from 'node:assert/strict';
import {gearWeaponPoint} from './qualification_geometry.mjs';
import {chooseHudTab} from './qualification_ui.mjs';

// No browser test bridge: real mouse/keyboard input and ordinary wire snapshots.
export async function qualifyBackpack(a,api){
 const {world,own,count,until,pause,walkNear,click,pixel,record,bagLayout,menuRow,contextRect,beginDrag,moveDrag,endDrag,key}=api;
 const slots=()=>{const value=a.wire.state.bagSlots;assert.equal(value?.length,28,'Private root bagSlots');return [...value];};
 const economic=()=>({inventory:structuredClone(own(a).inventory),equipment:structuredClone(own(a).equipment),hp:own(a).hp,xp:own(a).xp,skills:{...a.wire.state.skills},legacy:a.wire.state.legacyXp});
 async function point(index){return (await bagLayout(a)).slot(index);}
 async function weapon(){return gearWeaponPoint(await bagLayout(a));}
 async function screenshot(label){record(label,a);if(api.screenshot)await a.page.screenshot({path:api.screenshot.replace(/\.png$/,`-${label}.png`)});}
 async function drag(from,to){await beginDrag(a,from);await moveDrag(a,to);await endDrag(a,to);}
 async function placed(expected){await until(()=>JSON.stringify(a.wire.state.bagSlots)===JSON.stringify(expected),'authoritative bag placement');}
 const initial=['bronze_axe','bronze_pickaxe','bronze_sword',...Array(25).fill('')];
 assert.deepEqual(slots(),initial,'Fresh starter placement required');assert.ok(!own(a).equipment?.length);
 const original=economic(),expected=[...initial];
 await chooseHudTab(a,'bag',{key,pixel,pause,layout:bagLayout});
 let sequence=a.wire.commandPackets.length;
 await beginDrag(a,await point(0));await pause(400);
 assert.equal(a.wire.commandPackets.length,sequence,'Press cannot equip');
 await moveDrag(a,await point(1));await screenshot('drag-ghost');
 assert.equal(a.wire.commandPackets.length,sequence,'Held drag cannot send command');
 await endDrag(a,await point(1));[expected[0],expected[1]]=[expected[1],expected[0]];await placed(expected);
 assert.deepEqual(economic(),original,'Swap preserves items/equipment/XP');
 assert.deepEqual(a.wire.commandPackets.slice(sequence).map(p=>({type:p.type,from:p.from,to:p.to})),[{type:'reorder',from:0,to:1}]);
 sequence=a.wire.commandPackets.length;
 await drag(await point(0),await point(10));expected[10]=expected[0];expected[0]='';await placed(expected);
 assert.deepEqual(economic(),original);assert.equal(a.wire.commandPackets.length,sequence+1);
 await screenshot('holes');
 for(const cancel of ['outside','escape','skills']){
  sequence=a.wire.commandPackets.length;
  await beginDrag(a,await point(10));await moveDrag(a,await point(9));
  let destination=await point(9);
  if(cancel==='outside'){destination=[-8,-8];await moveDrag(a,destination);} // Outside canvas cancels; valid world release drops.
  else await key(a,cancel==='escape'?'Escape':'KeyK',100);
  await endDrag(a,destination);await pause(300);
  assert.deepEqual(slots(),expected,'Cancelled drag retains placement');assert.deepEqual(economic(),original);
  assert.equal(a.wire.commandPackets.length,sequence,'Cancelled drag sends no world intent: '+cancel);
  if(cancel==='skills'){await chooseHudTab(a,'bag',{key,pixel,pause,layout:bagLayout});}
  record('backpack cancel '+cancel,a);
 }
 sequence=a.wire.commandPackets.length;
 await beginDrag(a,await point(2));await pause(400);
 assert.ok(!own(a).equipment?.length);assert.equal(a.wire.commandPackets.length,sequence,'Click holds until release');
 await endDrag(a,await point(2));await until(()=>own(a).equipment?.some(e=>e.item==='bronze_sword'),'click release equips');
 expected[2]='';await placed(expected);assert.equal(a.wire.commandPackets.at(-1).slot,2);
 await chooseHudTab(a,'gear',{key,pixel,pause,layout:bagLayout});
 await drag(await point(1),await weapon());await until(()=>own(a).equipment?.some(e=>e.item==='bronze_axe'),'drag to equipped area');
 expected[1]='bronze_sword';await placed(expected);assert.equal(a.wire.commandPackets.at(-1).slot,1);
 await drag(await weapon(),await point(5));await until(()=>!own(a).equipment?.length,'drag equipped back to empty slot');
 expected[5]='bronze_axe';await placed(expected);assert.equal(a.wire.commandPackets.at(-1).type,'unequip');assert.equal(a.wire.commandPackets.at(-1).slot,5);
 // Context actions remain available after gestures; Examine sends no world packet.
 sequence=a.wire.commandPackets.length;await pixel(a,...await point(1),'right');await pause(200);
 const at=a.lastInput;await menuRow(a,contextRect({...at,size:at.canvas},5),3);await pause(150);
 assert.equal(a.wire.commandPackets.length,sequence,'Context Examine remains local');
 await drag(await point(5),await weapon());await until(()=>own(a).equipment?.some(e=>e.item==='bronze_axe'),'equip axe for earned receipt');expected[5]='';await placed(expected);
 await pixel(a,...(await bagLayout(a)).gear.close);await pause(150);
 const tree=world.resources.find(r=>r.kind==='tree');await walkNear(a,tree.x,tree.z,2);
 const deadline=Date.now()+100000;
 while(count(a,'log')<1){assert.ok(Date.now()<deadline,'Regrown tree receipt');if(own(a).action==='idle')await click(a,tree.x,1.5,tree.z);await pause(200);}
 await pixel(a,...(await bagLayout(a)).stop);await until(()=>own(a).action==='idle','stop after one log');
 expected[0]='log';await placed(expected);assert.equal(count(a,'log'),1);assert.equal(a.wire.state.skills.woodcutting,10);
 assert.ok(a.wire.state.players.filter(p=>p.id!==a.wire.state.you).every(p=>!('bagSlots' in p)),'Remote slot privacy');
 await screenshot('earned-log-stable-placement');
 const saved={slots:slots(),economy:economic(),player:a.wire.state.you};
 await a.page.reload();await a.page.waitForFunction(()=>aetherRuntime.rendererReady);
 a.wire.state=null;a.wire.welcome=null;await a.page.locator('#start').click();await until(()=>a.wire.welcome&&a.wire.state,'reload backpack profile');
 assert.deepEqual({slots:slots(),economy:economic(),player:a.wire.state.you},saved,'Reload preserves exact backpack placement');
 record('backpack reload exact placement',a);
}
