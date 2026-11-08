import assert from 'node:assert/strict';

// Failures are supplied by the root's verified, owned QA host controller. This
// module never sends game packets or obtains credentials from production code.
export async function qualifyNetwork(a,api){
 const {own,until,pause,pixel,record,hudLayout,networkCycle}=api;
 assert.equal(typeof networkCycle,'function','Supply an owned QA networkCycle callback');
 const events={sockets:0,closed:0,hellos:0,welcomes:0,states:0,commands:[],errors:[]};
 const observeSocket=socket=>{
  events.sockets++;
  socket.on('close',()=>events.closed++);
  function packet(payload){
   try{
    if(typeof payload==='string'||payload.length<=8)return null;
    return JSON.parse(Buffer.from(payload).subarray(8).toString('utf8'));
   }catch{return null;}
  }
  socket.on('framesent',({payload})=>{
   const p=packet(payload);if(!p)return;
   if(p.type==='hello')events.hellos++;
   else events.commands.push(p);
  });
  socket.on('framereceived',({payload})=>{
   const p=packet(payload);if(!p)return;
   if(p.type==='welcome')events.welcomes++;
   if(p.type==='state')events.states++;
  });
 };
 const pageError=error=>events.errors.push(error.stack||String(error));
 a.page.on('websocket',observeSocket);a.page.on('pageerror',pageError);
 const stable=()=>{
  const s=a.wire.state,p=own(a);
  return {player:s.you,position:{x:p.x,z:p.z},appearance:structuredClone(p.appearance),bagSlots:structuredClone(s.bagSlots),inventory:structuredClone(p.inventory),equipment:structuredClone(p.equipment),hp:p.hp,xp:p.xp,skills:{...s.skills},legacyXp:s.legacyXp,adventureStage:s.adventureStage,questComplete:s.questComplete,contractsCompleted:s.contractsCompleted,runEnabled:s.movement?.runEnabled};
 };
 async function idle(){await until(()=>own(a)?.action==='idle'&&(!a.wire.state.action||a.wire.state.action.phase==='idle'),'idle profile before network failure');}
 async function shot(label){record(label,a);if(api.screenshot)await a.page.screenshot({path:api.screenshot.replace(/\.png$/,`-${label}.png`)});}
 async function recovered(saved,before,label){
  await until(()=>events.hellos>before.hellos&&events.welcomes>before.welcomes&&events.states>=before.states+2&&a.wire.state?.you===saved.player,'automatic hello/welcome '+label,120);
  await idle();
  assert.deepEqual(stable(),saved,'Automatic recovery preserves exact authoritative profile: '+label);
  assert.equal(a.wire.commandPackets.length,before.commands,'Recovery cannot replay any gameplay command');
  assert.equal(events.commands.length,before.observedCommands,'New transport sends hello only during recovery');
  assert.equal(events.errors.length,0,events.errors.join('\n'));
  await shot(label);
 }
 try{
  await idle();
  const saved=stable();
  for(let cycle=1;cycle<=3;cycle++){
   const before={hellos:events.hellos,welcomes:events.welcomes,states:events.states,commands:a.wire.commandPackets.length,observedCommands:events.commands.length,closed:a.wire.closed};
   await networkCycle({renderer:'browser',cycle,label:'network-auto-cycle-'+cycle});
   await until(()=>a.wire.closed>before.closed,'real socket closed during outage',60);
   await recovered(saved,before,'network-auto-cycle-'+cycle);
  }
  if(api.freezeCheck!==false){
   const before={hellos:events.hellos,welcomes:events.welcomes,states:events.states,commands:a.wire.commandPackets.length,observedCommands:events.commands.length,closed:a.wire.closed};
   const ticks=await a.page.evaluate(()=>aetherRuntime.ticks);
   const cdp=await a.page.context().newCDPSession(a.page);
   try{
    await cdp.send('Page.setWebLifecycleState',{state:'frozen'});
    // Short waits let the root keep communicating while this deliberate stall
    // fills the real transport queue beyond its bounded receive capacity.
    for(let elapsed=0;elapsed<75000;elapsed+=5000)await pause(5000);
   }finally{
    await cdp.send('Page.setWebLifecycleState',{state:'active'});
    await cdp.detach();
   }
   const resumedSnapshots=a.wire.snapshots;
   await until(async()=>a.wire.snapshots>=resumedSnapshots+2&&await a.page.evaluate(initial=>aetherRuntime.ticks>initial+2,ticks),'frozen page automatically resumes healthy gameplay',120);
   await pause(5000);
   if(a.wire.closed>before.closed || events.hellos>before.hellos) await recovered(saved,before,'network-frozen-page-auto-recovered');
   else {const fresh=a.wire.snapshots;await until(()=>a.wire.snapshots>=fresh+10,'resumed socket continues receiving fresh snapshots',30);}
   await idle();assert.deepEqual(stable(),saved,'Frozen page retains exact profile');
   assert.equal(a.wire.commandPackets.length,before.commands,'Frozen page cannot replay intents');
   assert.equal(events.commands.length,before.observedCommands,'Frozen page recovery sends no gameplay commands');
   if(events.hellos>before.hellos)assert.ok(events.welcomes>before.welcomes,'Overflow reconnect completes hello/welcome');
   await shot(events.hellos>before.hellos?'network-frozen-page-auto-recovered':'network-frozen-page-resumed-healthy');
  }
  const l=await hudLayout(a),closed=a.wire.closed;
  await pixel(a,...l.disconnect);await until(()=>a.wire.closed>closed,'manual disconnect closes socket');
  const manual={hellos:events.hellos,sockets:events.sockets,commands:a.wire.commandPackets.length};
  for(let elapsed=0;elapsed<25000;elapsed+=1000){
   await pause(1000);
   assert.equal(events.hellos,manual.hellos,'Manual Disconnect must suppress automatic hello');
   assert.equal(events.sockets,manual.sockets,'Manual Disconnect must suppress new transports');
   assert.equal(a.wire.commandPackets.length,manual.commands,'Manual disconnect cannot replay intents');
  }
  const welcome=events.welcomes,states=events.states;
  await pixel(a,...(await hudLayout(a)).reconnect);
  await until(()=>events.welcomes>welcome&&events.states>states&&a.wire.state.you===saved.player,'explicit reconnect resumes profile',60);
  await idle();assert.deepEqual(stable(),saved,'Manual reconnect preserves exact profile');
  assert.equal(events.commands.length,0,'Network qualification must send no gameplay commands');
  assert.equal(events.errors.length,0,events.errors.join('\n'));
  await shot('network-manual-disconnect-stayed-disconnected');
  return {...events,commands:events.commands.length,profile:saved};
 }finally{
  a.page.off('websocket',observeSocket);a.page.off('pageerror',pageError);
 }
}
