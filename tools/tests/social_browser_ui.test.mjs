import test from 'node:test';
import assert from 'node:assert/strict';
import {ownedSocialAudienceReady,physicalChatClip,qualifySocialUi} from '../social_browser_ui.mjs';

const client=id=>({wire:{state:{you:id,onlineCount:2,players:[{id:101},{id:102}]},commandPackets:[],socialEvents:[]}});
test('QA chat requires two distinct owned profiles and complete authoritative audience',()=>{
 const a=client(101),b=client(102);
 assert.equal(ownedSocialAudienceReady([a,b]),true);
 a.wire.state.onlineCount=1;a.wire.state.players=[{id:101}];
 assert.equal(ownedSocialAudienceReady([a,b]),false,'Wait for join propagation without sending');
 a.wire.state.onlineCount=3;
 assert.throws(()=>ownedSocialAudienceReady([a,b]),/another profile/,'A distant unknown player also blocks QA messages');
 a.wire.state.onlineCount=2;a.wire.state.players=[{id:101},{id:103}];
 assert.throws(()=>ownedSocialAudienceReady([a,b]),/unowned/);
 a.wire.state.players=[{id:101},{id:102}];delete a.wire.state.onlineCount;
 assert.throws(()=>ownedSocialAudienceReady([a,b]),/online count/);
 assert.throws(()=>ownedSocialAudienceReady([client(101),client(101)]),/distinct/);
});
test('physical chat crops use actual CSS/backing ratio including density and page offset',()=>{
 assert.deepEqual(physicalChatClip({x:10,y:20,width:640,height:360},{w:1280,h:720},[100,200,400,80]),{x:60,y:120,width:200,height:40});
 assert.throws(()=>physicalChatClip({x:0,y:0,width:640,height:360},{w:1280,h:720},[1200,0,400,80]),/inside/);
 assert.throws(()=>physicalChatClip({x:0,y:0,width:0,height:360},{w:1280,h:720},[0,0,400,80]),/Positive/);
});
test('foreign audience aborts before keyboard/chat and closes the second owned client',async()=>{
 const receiver=client(101),peer=client(102),result={};let pageClosed=false,contextClosed=false;
 receiver.wire.state.onlineCount=3;
 receiver.page={async setViewportSize(){},async bringToFront(){}};
 peer.page={async close(){pageClosed=true;}};
 await assert.rejects(qualifySocialUi(receiver,{result,logs:'unused-pure-test',openSecond:async()=>({client:peer,close:async()=>{contextClosed=true;}}),until:async check=>check(),inputFrames:async()=>{},pause:async()=>{},pixel:async()=>assert.fail('Must not click/send with a foreign audience')}),/another profile/);
 assert.equal(pageClosed,true);assert.equal(contextClosed,true);assert.equal(result.peerClosed,true);
 assert.equal(result.status,'failed');assert.deepEqual(receiver.wire.commandPackets,[]);assert.deepEqual(peer.wire.commandPackets,[]);
});
