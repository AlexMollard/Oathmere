import assert from 'node:assert/strict';
import {chooseHudTab} from './qualification_ui.mjs';

export async function qualifyBackpackUi(client,api){
 const {pixel,bagLayout,pause,logs,beginDrag,moveDrag,endDrag,key,until,own}=api;
 const results=[];
 for(const width of [1440,900,640]){
  await client.page.setViewportSize({width,height:1000});await pause(400);
  const l=await bagLayout(client),before=client.wire.commandPackets.length;
  await chooseHudTab(client,'bag',{key,pixel,pause,layout:bagLayout});
  const savedSlots=[...client.wire.state.bagSlots],saved=JSON.stringify(savedSlots),inventory=structuredClone(own(client).inventory),equipment=structuredClone(own(client).equipment);
  assert.ok(savedSlots[0]&&savedSlots[1]&&savedSlots[0]!==savedSlots[1],'Fresh distinct occupied slots are required for observable reorder');
  const point=index=>l.slot(index);
  await beginDrag(client,point(0));await moveDrag(client,point(1));await pause(120);
  assert.equal(client.wire.commandPackets.length,before,'Held compact drag cannot activate an item');
  const ghost=`${logs}/webgpu-backpack-ghost-${width}.png`;
  await client.page.screenshot({path:ghost});
  if(client.page.locator)await client.page.locator('#canvas').screenshot({path:ghost.replace(/\.png$/,'-canvas.png')});
  await key(client,'Escape',80);await endDrag(client,point(1));await pause(200);
  assert.equal(client.wire.commandPackets.length,before,'Compact drag cancellation emits no intent');
  assert.equal(JSON.stringify(client.wire.state.bagSlots),saved);
  // No-intent alone could pass while a modal silently swallowed every drag.
  // Prove the actual server accepted both drags and restore exact original order.
  const swapped=[...savedSlots];[swapped[0],swapped[1]]=[swapped[1],swapped[0]];
  async function drag(from,to){await beginDrag(client,point(from));await moveDrag(client,point(to));await endDrag(client,point(to));}
  await drag(0,1);await until(()=>JSON.stringify(client.wire.state.bagSlots)===JSON.stringify(swapped),'visible backpack authoritative swap');
  await drag(1,0);await until(()=>JSON.stringify(client.wire.state.bagSlots)===saved,'visible backpack exact reorder restoration');
  const packets=client.wire.commandPackets.slice(before);
  assert.deepEqual(packets.map(({type,from,to})=>({type,from,to})),[{type:'reorder',from:0,to:1},{type:'reorder',from:1,to:0}],'Only the two real reorder commands are emitted');
  assert.deepEqual(own(client).inventory,inventory,'Reorder roundtrip preserves exact inventory');
  assert.deepEqual(own(client).equipment,equipment,'Reorder roundtrip preserves exact equipment');
  await chooseHudTab(client,'skills',{key,pixel,pause,layout:bagLayout});
  await chooseHudTab(client,'bag',{key,pixel,pause,layout:bagLayout});
  assert.equal(client.wire.commandPackets.length,before+2,'Modal/tab switching emits no additional intent');
  const image=`${logs}/webgpu-backpack-ui-${width}.png`;
  await client.page.screenshot({path:image});
  const canvasScreenshot=client.page.locator ? image.replace(/\.png$/,'-canvas.png') : null;
  if(canvasScreenshot)await client.page.locator('#canvas').screenshot({path:canvasScreenshot});
  results.push({viewportWidth:width,canvas:l.size,ghost,image,canvasScreenshot,reorderRoundtrip:packets,restoredSlots:[...client.wire.state.bagSlots],noOtherWorldIntent:true});
 }
 return results;
}
