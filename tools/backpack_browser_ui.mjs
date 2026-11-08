import assert from 'node:assert/strict';

export async function qualifyBackpackUi(client,api){
 const {pixel,bagLayout,pause,logs,beginDrag,moveDrag,endDrag,key}=api;
 const results=[];
 for(const width of [1440,900,640]){
  await client.page.setViewportSize({width,height:1000});await pause(400);
  const l=await bagLayout(client),before=client.wire.commandPackets.length;
  const saved=JSON.stringify(client.wire.state.bagSlots);
  const point=index=>[l.x+12+(index%4)*(l.width-24)/4+((l.width-24)/4-3)/2,l.y+132+Math.floor(index/4)*l.cell+(l.cell-3)/2];
  await beginDrag(client,point(0));await moveDrag(client,point(1));await pause(120);
  assert.equal(client.wire.commandPackets.length,before,'Held compact drag cannot activate an item');
  const ghost=`${logs}/webgpu-backpack-ghost-${width}.png`;
  await client.page.screenshot({path:ghost});
  await key(client,'Escape',80);await endDrag(client,point(1));await pause(200);
  assert.equal(client.wire.commandPackets.length,before,'Compact drag cancellation emits no intent');
  assert.equal(JSON.stringify(client.wire.state.bagSlots),saved);
  const tab=(l.width-28)/2;
  await pixel(client,l.x+16+tab*1.5,l.y+107);await pause(120);
  await pixel(client,l.x+12+tab/2,l.y+107);await pause(120);
  assert.equal(client.wire.commandPackets.length,before,'Tab switching emits no intent');
  const image=`${logs}/webgpu-backpack-ui-${width}.png`;
  await client.page.screenshot({path:image});
  results.push({viewportWidth:width,canvas:l.size,ghost,image,noWorldIntent:true});
 }
 return results;
}
