import test from 'node:test';
import assert from 'node:assert/strict';
import {assertRecipeSubmission,stationRecipes,startStationRecipe} from '../station_recipe_browser_ui.mjs';
import {prepareHudGeometry,recipeGeometry} from '../hud_geometry.mjs';

const catalog=[
 {id:'copper_sword',target:602,command:'interact'},
 {id:'tempered_sword',target:602,command:'work'},
 {id:'copper_bar',target:601,command:'interact'},
 {id:'artisan_contract',target:604,command:'work'}
];

test('station selection uses the actual catalog order and preserves recipe identity',()=>{
 assert.deepEqual(stationRecipes({recipes:catalog},602).map(value=>value.id),['copper_sword','tempered_sword']);
 assert.throws(()=>stationRecipes({recipes:[{id:'invented',target:602}]},602),/command/);
 assert.throws(()=>stationRecipes({recipes:catalog},999),/catalog/);
});

test('Craft sends exactly the catalog command and target, with specialty identity',()=>{
 assert.doesNotThrow(()=>assertRecipeSubmission([{type:'interact',target:602,seq:8}],catalog[0]));
 assert.doesNotThrow(()=>assertRecipeSubmission([{type:'work',target:602,recipe:'tempered_sword',seq:9}],catalog[1]));
 for(const packets of [[],[{type:'interact',target:602},{type:'interact',target:602}],[{type:'move',x:1,z:2}],[{type:'interact',target:601}],[{type:'work',target:602,recipe:'warden_blade'}]])
  assert.throws(()=>assertRecipeSubmission(packets,catalog[1]));
});

test('ordinary station opening and recipe selection send nothing before explicit Craft',async()=>{
 for(const compact of [false,true]){
  const client={wire:{commandPackets:[]}},events=[];
  const layout=detail=>({compact,rows:[[10,20],[10,40],[10,60]],craft:detail||!compact?[80,90]:[0,0]});
  let selected=false;
  await startStationRecipe(client,{world:{stations:[{id:602,x:1,z:2}],recipes:catalog},pause:async()=>{},until:async check=>assert.ok(check()),recipeLayout:async detail=>layout(detail),click:async(_,x,y,z)=>{assert.deepEqual([x,y,z],[1,.7,2]);events.push('open');},pixel:async(_,x,y)=>{
   if(x===10){assert.equal(y,40);selected=true;events.push('select');}
   else {assert.ok(selected);assert.deepEqual([x,y],[80,90]);events.push('craft');client.wire.commandPackets.push({type:'work',target:602,recipe:'tempered_sword'});}
  }},602,'tempered_sword');
  assert.deepEqual(events,['open','select','craft']);
 }
});

test('a missed station opening cannot silently become a ground move',async()=>{
 const client={wire:{commandPackets:[]}};
 await assert.rejects(startStationRecipe(client,{world:{stations:[{id:602,x:1,z:2}],recipes:catalog},pause:async()=>{},click:async()=>client.wire.commandPackets.push({type:'move'}),recipeLayout:async()=>{throw new Error('Must not select after unintended command');}},602,'copper_sword'),/Opening a recipe view sends no gameplay command/);
});

test('tiny selection pages the real list before choosing a recipe beyond the visible rows',async()=>{
 let first=2,selected=false;const client={wire:{commandPackets:[]}},recipes=[catalog[0],catalog[1],{id:'warden_blade',target:602,command:'work'}];
 await startStationRecipe(client,{world:{stations:[{id:602,x:1,z:2}],recipes},pause:async()=>{},until:async check=>assert.ok(check()),click:async()=>{},recipeLayout:async detail=>({compact:true,rows:detail?[]:[[10,20],[10,40]],previous:[1,1],next:[2,2],craft:[80,90]}),pixel:async(_,x,y)=>{
  if(x===1){first=0;return;}
  if(x===2){first=2;return;}
  if(x===10){assert.equal(first,2);assert.equal(y,20);selected=true;return;}
  assert.ok(selected);client.wire.commandPackets.push({type:'work',target:602,recipe:'warden_blade'});
 }},602,'warden_blade');
});

test('actual recipe layout keeps visible controls inside normal, compact and tiny viewports at both densities',()=>{
 prepareHudGeometry();
 for(const density of [1,2])for(const [width,height] of [[1280,720],[640,360],[416,234]])for(const detail of [false,true]){
  const size={w:width*density,h:height*density,displayScale:density},layout=recipeGeometry(size,detail,'reference');
  const [x,y,w,h]=layout.panel;
  assert.ok(x>=0&&y>=0&&x+w<=size.w+.01&&y+h<=size.h+.01,'Panel stays within the actual viewport');
  assert.ok(layout.font>0&&layout.bodyRows>=1);
  if(!layout.compact||!detail)for(const rect of layout.rowRects.filter(value=>value[2]>0))assert.ok(rect[3]>=38*size.displayScale,'A two-line 16px label needs 32px plus its six-pixel inset');
  for(const point of [layout.close,...(!layout.compact||detail?[layout.craft,layout.previous,layout.next]:layout.rows)])
   assert.ok(point[0]>=x&&point[0]<=x+w&&point[1]>=y&&point[1]<=y+h,'Every visible control stays inside its modal');
  if(layout.compact&&detail)assert.ok(layout.rowRects.every(rect=>rect.every(value=>value===0)),'Hidden list rows own no hitbox');
 }
});
