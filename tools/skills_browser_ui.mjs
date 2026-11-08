import assert from 'node:assert/strict';

// Inspect the real game canvas at desktop and compact sizes, without test hooks.
export async function qualifySkillsUi(client,{pixel,bagLayout,pause,logs}){
 const results=[];
 for(const width of [1440,900,640]){
  await client.page.setViewportSize({width,height:1000});await pause(400);
  const l=await bagLayout(client),tab=(l.width-28)/2,before=client.wire.commands.length;
  await pixel(client,l.x+16+tab*1.5,l.y+107);await pause(200);
  const height=Math.min(Math.max(156+7*l.cell,370),l.size.h-16),step=height<350?22:30;
  await pixel(client,l.x+30,l.y+124+2*step+8);await pause(200);
  assert.equal(client.wire.commands.length,before,'Skills tab and selection never send gameplay');
  const detailsY=l.y+124+4*step+6;
  assert.ok(detailsY<l.y+height && l.y+height<=l.size.h,'Skill details fit the actual canvas');
  const screenshot=`${logs}/webgpu-skills-ui-${width}.png`;
  await client.page.screenshot({path:screenshot});
  await pixel(client,l.x+12+tab/2,l.y+107);await pause(200);
  assert.equal(client.wire.commands.length,before,'Bag tab never sends gameplay');
  results.push({viewportWidth:width,canvas:l.size,panelHeight:height,detailsY,screenshot});
 }
 return results;
}
