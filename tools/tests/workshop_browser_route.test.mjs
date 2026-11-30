import test from 'node:test';
import assert from 'node:assert/strict';
import path from 'node:path';
import {readFile} from 'node:fs/promises';
import {insideWorkshop,workshopLowerWallPoint} from '../workshop_browser_route.mjs';

test('workshop bounds use the actual house volume and preserve outside edges',()=>{
 const house={minX:9,maxX:15,minZ:-6,maxZ:0};assert.ok(insideWorkshop({x:12,z:-3},house));
 for(const actor of [{x:8.99,z:-3},{x:15,z:-3},{x:12,z:0}])assert.equal(insideWorkshop(actor,house),false);
});
test('opposite lower-wall probe selects the camera-facing retained east band rather than the anvil-occluded west wall',()=>{
 const house={id:303,minX:9,maxX:15,minZ:-6,maxZ:0};
 assert.deepEqual(workshopLowerWallPoint(house,[20.371103,12.884352,6.477905]),[15,.3,-3]);
 assert.throws(()=>workshopLowerWallPoint(house,[2,12,-10]),/Opposite view/);
});
test('workshop pass reuses ordinary preparation and validates station601 receipt before orbit and exit',async()=>{
 const source=await readFile(new URL('../workshop_browser_route.mjs',import.meta.url),'utf8'),definition=source.slice(source.indexOf('export async function qualifyWorkshop')).replace('export ','');
 const house={id:303,enterable:true,facing:'west',minX:9,maxX:15,minZ:-6,maxZ:0},furnace={id:601,name:'Village furnace',x:13,z:-4.5},actor={x:0,z:0,xp:100,action:'idle'},bag={log:0,ore:0,copper_bar:0,coin:5},calls=[],captures=[];
 const client={camera:{yaw:225},wire:{state:{tick:10,adventureStage:0},commandPackets:[]},page:{setViewportSize:async()=>{},locator:()=>({boundingBox:async()=>({x:0,y:0,width:1280,height:720}),evaluate:async()=>({width:1280,height:720})}),screenshot:async options=>{captures.push(options);}}};
 const actions={stop:async()=>{actor.action='idle';},gather:async(kind,item,quota)=>{calls.push('gather:'+item+':'+quota);bag[item]=Math.max(bag[item],quota);},station:async(id,done)=>{calls.push('station:'+id);bag.log--;bag.ore-=2;bag.copper_bar++;actor.xp+=20;client.wire.commandPackets.push({type:'interact',target:id});assert.ok(done());}};
 const qualify=Function('assert','path','adventureActions','showWorldHud','insideWorkshop',definition+';return qualifyWorkshop;')(assert,path,()=>actions,async()=>{},insideWorkshop);
 const result={};await qualify(client,{world:{buildings:[house],stations:[furnace],guide:{x:1,z:1}},own:()=>actor,count:(_,item)=>bag[item]??0,until:async predicate=>assert.ok(predicate()),pause:async()=>{},key:async()=>{},pixel:async()=>{},hudLayout:async()=>({partyToggleRect:[1,1,84,24]}),logs:'recorded',result,
  click:async()=>{calls.push('guide');client.wire.state.adventureStage=1;bag.log=0;},walkNear:async(_,x,z)=>{calls.push(x===13?'enter':'outside');actor.x=x===13?12:x;actor.z=x===13?-3:z;},frontView:async()=>{calls.push('orbit');client.camera.yaw=45;return {view:'front'};},examineLowerWall:async(_,__,photo)=>{calls.push('lower-wall');await photo('lower-wall-examine-menu',true);return {commandDelta:0};}});
 assert.deepEqual(calls,['gather:log:5','outside','guide','gather:log:1','gather:ore:2','outside','enter','station:601','orbit','lower-wall','outside']);
 assert.equal(result.status,'passed');assert.deepEqual(captures.map(capture=>path.basename(capture.path)),['webgpu-workshop-empty-party-open.jpg','webgpu-workshop-empty-party-closed.jpg','webgpu-workshop-exterior-before.jpg','webgpu-workshop-interior-default.jpg','webgpu-workshop-interior-opposite.jpg','webgpu-workshop-lower-wall-examine-menu.jpg','webgpu-workshop-exterior-restored.jpg']);
 assert.ok(result.captures.every(capture=>capture.before.inside===capture.after.inside));assert.equal(result.smelt.after.bars,1);assert.equal(result.smelt.after.xp,120);
 assert.equal(client.qualificationTrackHudVisibility,undefined);assert.equal(client.qualificationHudVisibility,undefined);
 assert.doesNotMatch(source,/\.send\(|scene\.set|teleport|replenish|testBridge/);
});
test('workshop browser opt-in excludes unrelated default routes',async()=>{
 const browser=await readFile(new URL('../qualify_browser.mjs',import.meta.url),'utf8'),wrapper=await readFile(new URL('../qualify_ui_page.py',import.meta.url),'utf8');
 assert.equal((browser.match(/OATHMERE_WORKSHOP_ONLY!=='1'/g)||[]).length,2);assert.match(browser,/OATHMERE_WORKSHOP_ONLY==='1'/);assert.match(wrapper,/"workshop": "OATHMERE_WORKSHOP_ONLY"/);
 assert.match(browser,/process\.env\.OATHMERE_WORLD_FILE/);assert.match(wrapper,/"--world"/);
});
