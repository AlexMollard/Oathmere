import test from 'node:test';
import assert from 'node:assert/strict';
import {readFile} from 'node:fs/promises';

test('ordinary world walking selects existing Walk here through keyboard context navigation without speculative work',async()=>{
 const source=await readFile(new URL('../qualify_browser.mjs',import.meta.url),'utf8');
 const definition=source.slice(source.indexOf('async function ground('),source.indexOf('// Pure navigation model'));
 const events=[],actor={x:0,z:0},client={wire:{commandPackets:[]}};
 let selected=0,open=false;
 const click=async(_,x,y,z,button)=>{assert.equal(button,'right');open=true;selected=0;events.push('menu');};
 const key=async(_,name)=>{assert.ok(open);events.push(name);if(name==='End')selected=5;else if(name==='ArrowUp')selected--;else if(name==='Enter'){assert.equal(selected,3);client.wire.commandPackets.push({type:'move',x:2,z:3});actor.x=2;actor.z=3;open=false;}};
 const ground=Function('assert','click','key','until','own','record',definition+';return ground;')(assert,click,key,async check=>assert.ok(check()),()=>actor,()=>{});
 await ground(client,2,3);
 assert.deepEqual(events,['menu','End','ArrowUp','ArrowUp','Enter']);
 assert.deepEqual(client.wire.commandPackets,[{type:'move',x:2,z:3}]);
});
