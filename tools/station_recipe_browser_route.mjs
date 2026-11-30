import assert from 'node:assert/strict';
import path from 'node:path';
import {adventureActions} from './adventure_browser_route.mjs';
import {showWorldHud} from './qualification_ui.mjs';
import {openStationRecipes,selectStationRecipe,stationRecipeGeometry,startStationRecipe,assertRecipeSubmission} from './station_recipe_browser_ui.mjs';

export function recipeEconomy(client,own){
 const state=client.wire.state,player=own(client);
 return structuredClone({inventory:player.inventory,skills:state.skills,xp:player.xp,stage:state.adventureStage,bag:state.bagSlots,equipment:player.equipment});
}

export async function resizeRecipeCanvas(client,pause,width,height){
 assert.ok([width,height].every(value=>Number.isFinite(value)&&value>0),'Positive finite canvas size required');
 let viewport={width:640,height:Math.max(700,Math.ceil(height+128))};
 for(let attempt=0;attempt<3;attempt++){
  await client.page.setViewportSize(viewport);await pause(350);
  const rect=await client.page.locator('#canvas').boundingBox();
  if(Math.abs(rect.width-width)<1&&Math.abs(rect.height-height)<1)return rect;
  viewport={width:Math.round(viewport.width+width-rect.width),height:Math.max(320,Math.round(viewport.height+height-rect.height))};
 }
 throw new Error('The ordinary browser viewport did not yield the requested game canvas');
}

// Earn Smithing 2 and forge the newly available sword through ordinary controls.
export async function qualifyStationRecipes(client,api){
 const {world,own,count,until,pause,pixel,key,click,walkNear,hudLayout,logs,result={}}=api;
 Object.assign(result,{status:'failed',visualReview:'pending',captures:[],inspections:[],stationProbes:[]});
 const actions=adventureActions(client,{...api,screenshot:path.join(logs,'webgpu-recipes.png')});
 const nav={key,pixel,pause,layout:hudLayout};
 async function photo(label){
  const canvas=client.page.locator('#canvas'),rect=await canvas.boundingBox(),backing=await canvas.evaluate(c=>({width:c.width,height:c.height}));
  const filename=path.join(logs,'webgpu-recipes-'+label+'.jpg'),before=recipeEconomy(client,own);
  await client.page.screenshot({path:filename,clip:rect,type:'jpeg',quality:85,scale:'css'});
  const after=recipeEconomy(client,own);assert.deepEqual(after,before,'Inspecting a recipe cannot mutate player economy');
  result.captures.push({label,path:filename,css:rect,backing,before,after,visualReview:'pending'});
 }
 async function inspect(recipeId,label,{locked=false,alreadyOpen=false}={}){
  const initial=recipeEconomy(client,own),start=client.wire.commandPackets.length;
  if(!alreadyOpen)await openStationRecipes(client,api,602);
  const list=await stationRecipeGeometry(client,api,false);
  if(list.compact)await photo(label+'-list');
  await selectStationRecipe(client,api,602,recipeId);await photo(label+'-detail');
  const detail=await stationRecipeGeometry(client,api,true);
  if(detail.bodyRows<6){await pixel(client,...detail.next);await pause(150);await photo(label+'-detail-next');}
  if(locked){await pixel(client,...(await stationRecipeGeometry(client,api,true)).craft);await pause(200);}
  await pixel(client,...(await stationRecipeGeometry(client,api,true)).close);await pause(150);
  assert.equal(client.wire.commandPackets.length,start,'Inspection, unavailable Craft and Close send no gameplay command');
  assert.deepEqual(recipeEconomy(client,own),initial);
  result.inspections.push({recipe:recipeId,label,commandDelta:0,economyUnchanged:true,locked});
 }
 async function inspectTiny(recipeId,label,locked=false){
  const start=client.wire.commandPackets.length;
  await openStationRecipes(client,api,602);
  await resizeRecipeCanvas(client,pause,416,234);
  await pixel(client,...(await stationRecipeGeometry(client,api,true)).back);await pause(150);
  await inspect(recipeId,label,{locked,alreadyOpen:true});
  assert.equal(client.wire.commandPackets.length,start,'Opening before a tiny resize and adapting the modal sends no gameplay command');
 }
 async function stationProbe(target,point,label,outside=false){
  const station=world.stations.find(value=>value.id===target);await walkNear(client,station.x,station.z,1.4);
  const before=recipeEconomy(client,own),start=client.wire.commandPackets.length;
  if(outside){await click(client,...point,'right');await pause(150);await photo(label);await key(client,'Escape',80);}
  else {await openStationRecipes(client,api,target,point);await photo(label);await pixel(client,...(await stationRecipeGeometry(client,api,false)).close);}
  await pause(150);assert.equal(client.wire.commandPackets.length,start,'Station edge inspection and outside-model context send no gameplay command');
  assert.deepEqual(recipeEconomy(client,own),before);result.stationProbes.push({target,point,label,outside,commandDelta:0,expected:outside?'Nearest other scene target without station actions':'Recipe panel for '+station.name,visualReview:'pending'});
 }
 try{
  assert.equal(client.wire.state.adventureStage,0,'Recipe route requires a fresh ordinary profile');
  await client.page.setViewportSize({width:1440,height:1000});await pause(450);await showWorldHud(client,nav);
  const anvil=world.stations.find(value=>value.id===602);await walkNear(client,anvil.x,anvil.z,2);
  await stationProbe(602,[12.14,.85,-4.76],'anvil-visible-bench-edge');
  await stationProbe(602,[10.8,2.8,-4.5],'anvil-outside-model',true);
  await stationProbe(601,[12.40,.65,-4.93],'furnace-visible-jamb-edge');
  await stationProbe(601,[13,3.2,-4.5],'furnace-outside-model',true);
  await walkNear(client,anvil.x,anvil.z,1.4);
  await inspect('tempered_sword','locked-normal',{locked:true});
  await client.page.setViewportSize({width:900,height:650});await pause(450);
  await inspect('warden_blade','locked-compact',{locked:true});
  await inspectTiny('tempered_sword','locked-tiny',true);
  await client.page.setViewportSize({width:1440,height:1000});await pause(450);await showWorldHud(client,nav);
  await actions.gather('tree','log',5);await walkNear(client,world.guide.x,world.guide.z,2);await click(client,world.guide.x,1,world.guide.z);
  await until(()=>client.wire.state.adventureStage===1,'ordinary repair supplies five crafting coins');
  await actions.gather('tree','log',4);await actions.gather('ore','ore',8);
  for(let n=1;n<=4;n++){await actions.station(601,()=>count(client,'copper_bar')===n);await actions.stop();}
  await actions.station(602,()=>count(client,'copper_sword')===1);await actions.stop();
  assert.equal(client.wire.state.skills.smithing,110,'Smithing 2 is earned through four bars and one sword');
  assert.equal(count(client,'copper_bar'),2);assert.equal(count(client,'coin'),5);
  await inspect('tempered_sword','unlocked-normal');
  await client.page.setViewportSize({width:900,height:650});await pause(450);await inspect('tempered_sword','unlocked-compact');
  await inspectTiny('tempered_sword','unlocked-tiny');
  await client.page.setViewportSize({width:1440,height:1000});await pause(450);
  const before={bars:count(client,'copper_bar'),coins:count(client,'coin'),swords:count(client,'tempered_sword'),xp:own(client).xp,smithing:client.wire.state.skills.smithing},start=client.wire.commandPackets.length;
  const recipe=await startStationRecipe(client,api,602,'tempered_sword');
  const command=client.wire.commandPackets[start];
  await until(()=>client.wire.commandResults.some(value=>value.seq===command.seq&&value.accepted===true),'exact private crafting acceptance');
  await until(()=>count(client,'tempered_sword')===before.swords+1,'ordinary tempered sword completion');
  await actions.stop();
  const after={bars:count(client,'copper_bar'),coins:count(client,'coin'),swords:count(client,'tempered_sword'),xp:own(client).xp,smithing:client.wire.state.skills.smithing};
  assert.deepEqual(after,{bars:before.bars-2,coins:before.coins-5,swords:before.swords+1,xp:before.xp+45,smithing:before.smithing+45},'Exact existing tempered transaction');
  assertRecipeSubmission(client.wire.commandPackets.slice(start).filter(value=>value.type!=='stop'),recipe);
  result.craft={recipe:recipe.id,before,after,command,acceptance:client.wire.commandResults.find(value=>value.seq===command.seq)};
  await inspect('tempered_sword','completed-needs-materials',{locked:true});
  result.status='passed';return result;
 }catch(error){result.error=error.message;throw error;}
 finally{if(own(client)?.action!=='idle')await actions.stop();}
}
