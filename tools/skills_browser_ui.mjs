import assert from 'node:assert/strict';
import {skillModalGeometry} from './qualification_geometry.mjs';
import {chooseHudTab} from './qualification_ui.mjs';

// Inspect the real game canvas at desktop and compact sizes, without test hooks.
export async function qualifySkillsUi(client,{pixel,bagLayout,pause,logs,key}){
 const results=[];
 for(const width of [1440,900,640]){
  await client.page.setViewportSize({width,height:1000});await pause(400);
  const l=await bagLayout(client),before=client.wire.commands.length;
  await chooseHudTab(client,'skills',{key,pixel,pause,layout:bagLayout});
  await pixel(client,...l.skillTile(2));await pause(200);
  assert.equal(client.wire.commands.length,before,'Skills tab and selection never send gameplay');
  const {panel,content}=skillModalGeometry(l),height=panel[3],detailsY=l.skillGuideRects[0][1];
  const screenshot=`${logs}/webgpu-skills-ui-${width}.png`;
  await client.page.screenshot({path:screenshot});
  const canvasScreenshot=client.page.locator ? screenshot.replace(/\.png$/,'-canvas.png') : null;
  if(canvasScreenshot)await client.page.locator('#canvas').screenshot({path:canvasScreenshot});
  await chooseHudTab(client,'bag',{key,pixel,pause,layout:bagLayout});
  assert.equal(client.wire.commands.length,before,'Bag tab never sends gameplay');
  results.push({viewportWidth:width,canvas:l.size,panel,content,panelHeight:height,detailsY,screenshot,canvasScreenshot});
 }
 return results;
}
