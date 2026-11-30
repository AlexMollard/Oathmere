import assert from 'node:assert/strict';
import {recipeGeometry} from './hud_geometry.mjs';

export function stationRecipes(world,target){
 const recipes=world.recipes.filter(value=>value.target===target);
 assert.ok(recipes.length>0,'Station must resolve an authored recipe catalog');
 for(const recipe of recipes)assert.ok(['interact','work'].includes(recipe.command),'Recipe catalog command is required');
 return recipes;
}

export function assertRecipeSubmission(packets,recipe){
 assert.equal(packets.length,1,'One Craft activation sends exactly one command');
 assert.equal(packets[0].type,recipe.command,'Craft follows the authoritative catalog command');
 assert.equal(packets[0].target,recipe.target,'Craft preserves selected station identity');
 if(recipe.command==='work')assert.equal(packets[0].recipe,recipe.id,'Specialty command preserves selected recipe identity');
}

export async function stationRecipeGeometry(client,api,detail){
 if(api.recipeLayout)return api.recipeLayout(detail);
 const size=await client.page.locator('#canvas').evaluate(canvas=>{
  const rect=canvas.getBoundingClientRect();
  return {w:canvas.width,h:canvas.height,displayScale:Math.max(canvas.width/rect.width,canvas.height/rect.height)};
 });
 return recipeGeometry(size,detail);
}

export async function openStationRecipes(client,api,target,point){
 stationRecipes(api.world,target);
 const station=api.world.stations.find(value=>value.id===target);
 assert.ok(station,'Authored station required');
 const start=client.wire.commandPackets.length;
 const at=point??[station.x,.7,station.z];assert.ok(at.length===3&&at.every(Number.isFinite),'Finite authored station point required');
 await api.click(client,...at);await api.pause(150);
 assert.equal(client.wire.commandPackets.length,start,'Opening a recipe view sends no gameplay command');
}

export async function selectStationRecipe(client,api,target,recipeId){
 const recipes=stationRecipes(api.world,target),index=recipes.findIndex(value=>value.id===recipeId);
 assert.ok(index>=0,'Selected recipe must exist in the station catalog');
 const start=client.wire.commandPackets.length;
 const layout=await stationRecipeGeometry(client,api,false),rows=layout.rows.length;
 assert.ok(rows>0,'Visible recipe list required');
 if(layout.compact){
  for(let page=1;page<Math.ceil(recipes.length/rows);page++){await api.pixel(client,...layout.previous);await api.pause(100);}
  for(let page=0;page<Math.floor(index/rows);page++){await api.pixel(client,...layout.next);await api.pause(100);}
 }else assert.ok(index<rows,'Normal recipe selection must be visible');
 await api.pixel(client,...layout.rows[index%rows]);await api.pause(150);
 assert.equal(client.wire.commandPackets.length,start,'Selecting a recipe sends no gameplay command');
 return recipes[index];
}

// Select through the compiled production layout and ordinary canvas input.
export async function startStationRecipe(client,api,target,recipeId){
 const start=client.wire.commandPackets.length;
 await openStationRecipes(client,api,target);
 const recipe=await selectStationRecipe(client,api,target,recipeId);
 await api.pixel(client,...(await stationRecipeGeometry(client,api,true)).craft);
 await api.until(()=>client.wire.commandPackets.length>start,'explicit recipe Craft command');
 assertRecipeSubmission(client.wire.commandPackets.slice(start),recipe);
 return recipe;
}
