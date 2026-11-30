import assert from 'node:assert/strict';
import {createHash} from 'node:crypto';
import path from 'node:path';
import {resizeRecipeCanvas as resizeGameCanvas} from './station_recipe_browser_route.mjs';

// Refuse to generate QA chat if another server participant could receive it,
// including an online player outside the local interest radius.
export function ownedSocialAudienceReady(clients){
 assert.equal(clients.length,2,'Social UI qualification owns exactly two clients');
 const ids=clients.map(client=>client.wire.state?.you);
 assert.ok(ids.every(id=>Number.isSafeInteger(id)&&id>0)&&new Set(ids).size===2,'Two distinct owned profile identities required');
 let ready=true;
 for(const client of clients){
  const state=client.wire.state;
  assert.ok(Number.isSafeInteger(state.onlineCount)&&state.onlineCount>0,'Authoritative total online count required before QA chat');
  assert.ok(state.onlineCount<=ids.length,'Refusing QA chat: another profile is online');
  assert.ok(Array.isArray(state.players)&&state.players.every(player=>ids.includes(player.id)),'Refusing QA chat: an unowned player is visible');
  ready&&=state.onlineCount===ids.length&&new Set(state.players.map(player=>player.id)).size===ids.length;
 }
 return ready;
}

export function physicalChatClip(canvas,extent,rect){
 assert.ok([canvas.x,canvas.y,canvas.width,canvas.height,extent.w,extent.h,...rect].every(Number.isFinite),'Finite chat capture coordinates required');
 assert.ok(canvas.width>0&&canvas.height>0&&extent.w>0&&extent.h>0&&rect[2]>0&&rect[3]>0,'Positive chat capture extent required');
 assert.ok(rect[0]>=0&&rect[1]>=0&&rect[0]+rect[2]<=extent.w+.02&&rect[1]+rect[3]<=extent.h+.02,'Chat capture stays inside the actual canvas');
 return {x:canvas.x+rect[0]*canvas.width/extent.w,y:canvas.y+rect[1]*canvas.height/extent.h,width:rect[2]*canvas.width/extent.w,height:rect[3]*canvas.height/extent.h};
}

export async function qualifySocialUi(receiver,api){
 const {openSecond,until,pause,pixel,key,inputFrames,hudLayout,hardwareAdapter,logs,result={}}=api;
 let owned,peer;
 Object.assign(result,{status:'running',steps:[],captures:[],peerClosed:false});
 const event=(client,player,text)=>client.wire.socialEvents?.find(value=>value.kind==='chat'&&value.player===player&&value.text===text);
 const digest=bytes=>createHash('sha256').update(bytes).digest('hex');
 const settle=async client=>{await client.page.bringToFront();await inputFrames(client,3);await pause(200);};
 const click=async(client,...point)=>{await client.page.bringToFront();await pixel(client,...point);};
 const shot=async label=>{const file=path.join(logs,'webgpu-social-ui-'+label+'.jpg');await receiver.page.locator('#canvas').screenshot({path:file});result.captures.push(file);return file;};
 async function crop(rect,label){
  const layout=await hudLayout(receiver),canvas=await receiver.page.locator('#canvas').boundingBox();
  const file=path.join(logs,'webgpu-social-ui-'+label+'.png');
  const bytes=await receiver.page.screenshot({path:file,clip:physicalChatClip(canvas,layout.size,rect)});
  result.captures.push(file);return bytes;
 }
 function guard(){assert.ok(ownedSocialAudienceReady([receiver,peer]),'Both owned clients must observe the complete two-profile audience before QA chat');}
 async function send(from,to,text){
  guard();const before=from.wire.commandPackets.length;
  await pause(1100); // Respect the real server chat cooldown, even on fast clients.
  await from.page.bringToFront();await from.page.locator('#canvas').focus();await key(from,'Enter',80);
  await from.page.keyboard.type(text,{delay:12});await inputFrames(from,2);
  guard();await key(from,'Enter',80);
  await until(()=>event(to,from.wire.state.you,text),'authoritative social receipt '+text);
  const sent=from.wire.commandPackets.slice(before);
  assert.deepEqual(sent.map(packet=>packet.type),['chat'],'Typing/submitting chat sends only the ordinary chat command');
  assert.equal(sent[0].text,text);await settle(to);
  result.steps.push({step:'authoritative-chat',sender:from.wire.state.you,text,event:event(to,from.wire.state.you,text)});
 }
 try{
  await receiver.page.setViewportSize({width:1280,height:720});await settle(receiver);
  owned=await openSecond();peer=owned.client;
  await until(()=>ownedSocialAudienceReady([receiver,peer]),'only the two owned QA profiles online');
  await resizeGameCanvas(receiver,pause,1280,720);await settle(receiver);
  result.profiles=[receiver.wire.state.you,peer.wire.state.you];
  result.receiverAdapter=await receiver.page.evaluate(()=>aetherRuntime.adapter);
  result.peerAdapter=await peer.page.evaluate(()=>aetherRuntime.adapter);
  assert.ok(hardwareAdapter(result.receiverAdapter)&&hardwareAdapter(result.peerAdapter),'Both owned clients require real hardware WebGPU adapters');
  const starts=new Map([receiver,peer].map(client=>[client,client.wire.commandPackets.length]));
  // Select Nearby with actual controls; both profiles are freshly joined at spawn.
  for(const client of [receiver,peer]){const layout=await hudLayout(client);await click(client,...layout.chat.normal.channels[0].center);}
  const nonce='QA'+Date.now().toString(36);
  for(let i=1;i<=7;i++)await send(peer,receiver,`${nonce} ${i} hello`);
  let layout=await hudLayout(receiver);
  assert.ok(layout.chat.normal.rows>=7,'Default chat exposes at least seven authored rows');
  result.default={canvas:layout.size,rows:layout.chat.normal.rows,image:await shot('default-seven')};
  for(let i=8;i<=10;i++)await send(peer,receiver,`${nonce} ${i} hello`);
  let shortNormal=layout.chat.normal,shortReading=layout.chat.normalReading;
  await click(receiver,shortNormal.log[0]+shortNormal.log[2]/2,shortNormal.log[1]+shortNormal.log[3]/2);
  await receiver.page.mouse.wheel(0,-120);await settle(receiver);
  const shortRow=rect=>[rect[0],rect[1],Math.min(rect[2],layout.chat.expandedReading.log[2]),layout.chat.expandedReading.lineHeight];
  const shortAnchor=await crop(shortRow(shortReading.log),'short-history-normal-anchor');
  await click(receiver,...shortReading.expandCenter);await settle(receiver);
  assert.equal(digest(await crop(shortRow(layout.chat.expandedReading.log),'short-history-expanded-anchor')),digest(shortAnchor),'More preserves the first row when history is shorter than expanded capacity');
  await click(receiver,...layout.chat.expandedReading.olderCenter);await settle(receiver);
  assert.notEqual(digest(await crop(shortRow(layout.chat.expandedReading.log),'short-history-older-row')),digest(shortAnchor),'Older can reach the row above a pinned page even when total history fits expanded capacity');
  result.shortHistory={image:await shot('short-history-older'),anchorSha256:digest(shortAnchor)};
  // Newer reaches the following boundary; unlike a conditional Latest control,
  // its disabled target remains inside the expanded rail at either boundary.
  await click(receiver,...layout.chat.expanded.newerCenter);await settle(receiver);
  await click(receiver,...layout.chat.expanded.expandCenter);await settle(receiver);
  for(let i=11;i<=24;i++)await send(peer,receiver,`${nonce} ${i} hello`);
  await click(receiver,...layout.chat.normal.expandCenter);await settle(receiver);layout=await hudLayout(receiver);
  assert.ok(layout.chat.expanded.rows>=12,'Expanded chat exposes at least twelve authored rows');
  result.expanded={rows:layout.chat.expanded.rows,receivedQaMessages:24,image:await shot('expanded-twelve')};
  let expanded=layout.chat.expanded,reading=layout.chat.expandedReading;
  assert.ok(expanded.older?.[2]>0&&reading.latest?.[2]>0,'Selected package exposes separate authored history controls');
  const latest=await crop(expanded.log,'history-latest');
  await click(receiver,...expanded.olderCenter);await settle(receiver);
  const older=await crop(reading.log,'history-older-page');
  assert.notEqual(digest(older),digest(latest),'Ordinary Older click reveals actual received history');
  await click(receiver,...reading.olderCenter);await settle(receiver);
  const firstPage=await crop(reading.log,'history-first-page');
  await click(receiver,...reading.olderCenter);await settle(receiver);
  assert.equal(digest(await crop(reading.log,'history-first-page-bounded')),digest(firstPage),'Older stops at the beginning without changing received text');
  await click(receiver,...reading.newerCenter);await settle(receiver);
  const anchored=await crop(reading.log,'history-anchor-before'),unreadBefore=await crop(reading.latest,'unread-before'),sizeBefore=await crop(reading.expand,'size-before');
  assert.notEqual(digest(anchored),digest(firstPage),'Newer advances the actual history page');
  await send(peer,receiver,`${nonce} unread arrival`);
  const anchoredAfter=await crop(reading.log,'history-anchor-after'),unreadAfter=await crop(reading.latest,'unread-after');
  assert.equal(digest(anchoredAfter),digest(anchored),'New actual chat preserves the scrolled history pixels');
  assert.notEqual(digest(unreadAfter),digest(unreadBefore),'New message changes the unread control while history is anchored');
  assert.equal(digest(await crop(reading.expand,'size-after')),digest(sizeBefore),'Unread arrival does not change the size control');
  result.history={anchoredSha256:digest(anchored),afterSha256:digest(anchoredAfter),unreadBeforeSha256:digest(unreadBefore),unreadAfterSha256:digest(unreadAfter),image:await shot('history-unread')};
  const firstLine=rect=>[rect[0],rect[1],Math.min(reading.log[2],rect[2]),reading.lineHeight];
  const anchorLine=await crop(firstLine(reading.log),'anchor-line-expanded');
  await click(receiver,...reading.expandCenter);await settle(receiver);layout=await hudLayout(receiver);
  const normalReading=layout.chat.normalReading;
  assert.equal(digest(await crop(firstLine(normalReading.log),'anchor-line-collapsed')),digest(anchorLine),'Less keeps the short-message reading anchor instead of jumping to unread arrivals');
  result.readingCollapsed={image:await shot('collapsed-unread'),anchorSha256:digest(anchorLine)};
  await click(receiver,...normalReading.expandCenter);await settle(receiver);
  assert.equal(digest(await crop(firstLine(reading.log),'anchor-line-reexpanded')),digest(anchorLine),'More remains a size action while unread, preserving the reading position');
  await click(receiver,...reading.latestCenter);await settle(receiver);
  assert.notEqual(digest(await crop(expanded.log,'history-returned-latest')),digest(anchoredAfter),'Separate Latest returns to received new messages');
  result.returnedLatest={image:await shot('latest-expanded')};
  await click(receiver,...expanded.expandCenter);await settle(receiver);
  layout=await hudLayout(receiver);const normal=layout.chat.normal,nearReading=layout.chat.normalReading;
  await click(receiver,normal.log[0]+normal.log[2]/2,normal.log[1]+normal.log[3]/2);
  await receiver.page.mouse.wheel(0,-120);await settle(receiver);
  const nearAnchor=await crop(firstLine(nearReading.log),'near-latest-anchor');
  await send(peer,receiver,`${nonce} near latest unread`);
  assert.equal(digest(await crop(firstLine(nearReading.log),'near-latest-unread')),digest(nearAnchor),'Near-latest unread arrivals retain the normal reading anchor');
  await click(receiver,...nearReading.expandCenter);await settle(receiver);
  assert.equal(digest(await crop(firstLine(reading.log),'near-latest-expanded-anchor')),digest(nearAnchor),'Expanding near latest does not consume unread by silently following the tail');
  result.nearLatest={image:await shot('near-latest-expanded-unread'),anchorSha256:digest(nearAnchor)};
  const unreadModalBefore=await crop(reading.latest,'unread-before-modal');
  await click(receiver,...layout.tabs.skills);await settle(receiver);await shot('skills-unread-history');
  await key(receiver,'Escape',80);await settle(receiver);
  assert.equal(digest(await crop(firstLine(reading.log),'anchor-after-modal')),digest(nearAnchor),'Closing a modal restores the identified reading row');
  assert.equal(digest(await crop(reading.latest,'unread-after-modal')),digest(unreadModalBefore),'Modal restoration retains the unread control');
  await resizeGameCanvas(receiver,pause,1216,684);await settle(receiver);
  const resized=(await hudLayout(receiver)).chat.expandedReading;
  assert.equal(digest(await crop(firstLine(resized.log),'anchor-after-resize')),digest(nearAnchor),'Actual normal resize retains the identified reading row at unchanged typography');
  result.readingResize={canvas:(await hudLayout(receiver)).size,image:await shot('resized-unread-history'),anchorSha256:digest(nearAnchor)};
  await resizeGameCanvas(receiver,pause,1280,720);await settle(receiver);
  await click(receiver,...reading.latestCenter);await settle(receiver);
  await click(receiver,...expanded.expandCenter);await settle(receiver);
  guard();const commands=receiver.wire.commandPackets.length,draft=`${nonce} draft kept`;
  await receiver.page.locator('#canvas').focus();await key(receiver,'Enter',80);
  await receiver.page.keyboard.type(draft,{delay:12});await inputFrames(receiver,2);
  await click(receiver,...(await hudLayout(receiver)).tabs.skills);await settle(receiver);await shot('skills-draft');
  assert.equal(receiver.wire.commandPackets.length,commands,'Opening Skills retains the draft without sending it or world commands');
  await key(receiver,'Enter',80);await settle(receiver);
  await key(receiver,'ArrowRight',80);await key(receiver,'ArrowLeft',80);
  assert.equal(receiver.wire.commandPackets.length,commands,'Enter resumes chat focus from Skills without submitting or moving');
  await shot('resumed-draft');guard();await key(receiver,'Enter',80);
  await until(()=>event(peer,receiver.wire.state.you,draft),'unchanged draft submitted after modal chat resume');
  assert.deepEqual(receiver.wire.commandPackets.slice(commands).map(packet=>packet.type),['chat']);
  assert.equal(receiver.wire.commandPackets.at(-1).text,draft,'Resumed textbox retained the exact draft');
  result.draft={text:draft,receipt:event(peer,receiver.wire.state.you,draft),image:await shot('draft-received')};
  for(const size of [{w:834,h:469},{w:640,h:360}]){
   await resizeGameCanvas(receiver,pause,size.w,size.h);await settle(receiver);layout=await hudLayout(receiver);
   assert.ok(layout.compact,'Compact reader check uses an actual compact canvas');
   await shot('compact-'+size.w+'-default');
   await click(receiver,...layout.chat.normal.expandCenter);await settle(receiver);
   expanded=layout.chat.expanded;reading=layout.chat.expandedReading;
   await click(receiver,...expanded.olderCenter);await settle(receiver);
   const before=await crop(reading.log,'compact-'+size.w+'-anchor-before');
   await send(peer,receiver,`${nonce} compact ${size.w} arrival`);
   assert.equal(digest(await crop(reading.log,'compact-'+size.w+'-anchor-after')),digest(before),'Compact history preserves actual received text while unread');
   result.steps.push({step:'compact-reader',size,rows:expanded.rows,image:await shot('compact-'+size.w+'-unread')});
   await click(receiver,...reading.latestCenter);await settle(receiver);
   assert.notEqual(digest(await crop(expanded.log,'compact-'+size.w+'-latest')),digest(before),'Compact Latest changes anchored history to the new tail');
   await shot('compact-'+size.w+'-latest');
   const expandedPixels=await crop(expanded.panel,'compact-'+size.w+'-expanded-panel');
   await click(receiver,...expanded.expandCenter);await settle(receiver);
   assert.notEqual(digest(await crop(expanded.panel,'compact-'+size.w+'-collapsed-panel')),digest(expandedPixels),'Compact Less actually returns space to the world');
   await shot('compact-'+size.w+'-collapsed');
  }
  await resizeGameCanvas(receiver,pause,1280,720);await settle(receiver);
  for(const tab of ['journal','skills','gear']){
   await key(receiver,'Escape',80);await key(receiver,'Escape',80);await settle(receiver);layout=await hudLayout(receiver);
   const before=receiver.wire.commandPackets.length;await click(receiver,...layout.tabs[tab]);await settle(receiver);
   result.steps.push({step:'persistent-tab-'+tab,image:await shot('tab-'+tab)});
   assert.equal(receiver.wire.commandPackets.length,before,'Persistent tabs are local UI actions');
  }
  await key(receiver,'Escape',80);await key(receiver,'Escape',80);await settle(receiver);
  for(const client of [receiver,peer])assert.ok(client.wire.commandPackets.slice(starts.get(client)).every(packet=>packet.type==='chat'),'Social UI route emits no world gameplay commands');
  result.status='passed';return result;
 }catch(error){result.status='failed';result.failure=error.stack??String(error);throw error;}
 finally{
  if(owned){try{if(peer)await peer.page.close();}finally{await owned.close();result.peerClosed=true;}}
 }
}
