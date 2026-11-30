import test from 'node:test';
import assert from 'node:assert/strict';
import {recipeEconomy,resizeRecipeCanvas} from '../station_recipe_browser_route.mjs';

test('recipe inspection snapshot detects item, skill and equipment changes but permits navigation',()=>{
 const client={wire:{state:{skills:{smithing:0},adventureStage:0,bagSlots:['ore']}}},player={inventory:[{item:'ore',count:2}],equipment:[],xp:0,x:0};
 const initial=recipeEconomy(client,()=>player);player.x=3;
 assert.deepEqual(recipeEconomy(client,()=>player),initial);
 player.inventory[0].count--;assert.notDeepEqual(recipeEconomy(client,()=>player),initial);
 player.inventory[0].count++;player.equipment.push({item:'axe',slot:'weapon'});assert.notDeepEqual(recipeEconomy(client,()=>player),initial);
});

test('tiny capture requests the actual game canvas size rather than grading a larger inset canvas',async()=>{
 let viewport;const client={page:{setViewportSize:async value=>{viewport=value;},locator:()=>({boundingBox:async()=>({width:viewport.width-66,height:(viewport.width-66)*9/16})})}};
 const rect=await resizeRecipeCanvas(client,async()=>{},416,234);
 assert.deepEqual(rect,{width:416,height:234});assert.equal(viewport.width,482);
 await assert.rejects(resizeRecipeCanvas({page:{setViewportSize:async()=>{},locator:()=>({boundingBox:async()=>({width:800,height:600})})}},async()=>{},416,234),/requested game canvas/);
});

test('normal canvas resizing keeps the complete input target inside the browser viewport',async()=>{
 let viewport;const client={page:{setViewportSize:async value=>{viewport=value;},locator:()=>({boundingBox:async()=>({x:33,y:57,width:viewport.width-66,height:(viewport.width-66)*9/16})})}};
 const rect=await resizeRecipeCanvas(client,async()=>{},1280,720);
 assert.ok(rect.y+rect.height<=viewport.height,'Bottom-row controls must remain inside the real viewport');
});

test('resizing adapts to the shipped shell height cap as well as its width inset',async()=>{
 let viewport;const client={page:{setViewportSize:async value=>{viewport=value;},locator:()=>({boundingBox:async()=>{const width=Math.min(viewport.width-66,(viewport.height-148)*16/9);return {x:33,y:57,width,height:width*9/16};}})}};
 const rect=await resizeRecipeCanvas(client,async()=>{},1280,720);
 assert.equal(rect.width,1280);assert.equal(rect.height,720);
 assert.ok(rect.y+rect.height<=viewport.height);
});
