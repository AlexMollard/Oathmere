import assert from 'node:assert/strict';

// A compact modal owns its input; persistent tabs beneath it are not targets.
// Closing a Skills window through its visible Close also clears the drawer flag,
// so a following Bag click opens it instead of toggling an unknown prior state.
// Esc ends chat editing or closes the top layer (or opens the menu when nothing is open);
// Shift+Esc then closes every layer, the menu included, without opening anything.
// Test doubles without a page keyboard model Escape as closing everything, so they take the plain second Escape.
export async function closeEverything(client,{key,pause}){
 await key(client,'Escape',80);
 const keyboard=client.page?.keyboard;
 if(keyboard){await keyboard.down('Shift');await key(client,'Escape',80);await keyboard.up('Shift');}
 else await key(client,'Escape',80);
 await pause(120);
}

export async function showWorldHud(client,{key,pixel,pause,layout}){
 await closeEverything(client,{key,pause});
 let geometry=await layout(client);
 await pixel(client,...geometry.tabs.skills);await pause(150);
 geometry=await layout(client);
 assert.ok(Array.isArray(geometry.detailClose)&&geometry.detailClose.every(Number.isFinite),'Authored visible Skills close control required');
 await pixel(client,...geometry.detailClose);await pause(150);
 // This completed ordinary Close path sets BackpackOpen=false in the game.
 // Keep test-side input geometry honest without reading private script fields.
 if(client.qualificationTrackHudVisibility)client.qualificationHudVisibility={backpackOpen:false,skillsOpen:false,journalOpen:false,gearOpen:false,appearanceOpen:false,suppliesOpen:false,sessionOpen:false,mapExpanded:false,contextOpen:false};
}

export async function chooseHudTab(client,name,{key,pixel,pause,layout}){
 if(name==='bag')await showWorldHud(client,{key,pixel,pause,layout});
 else await closeEverything(client,{key,pause});
 const geometry=await layout(client);
 assert.ok(Array.isArray(geometry.tabs[name]),'Authored persistent tab required: '+name);
 await pixel(client,...geometry.tabs[name]);await pause(150);
 if(client.qualificationTrackHudVisibility)client.qualificationHudVisibility={backpackOpen:name==='bag',skillsOpen:name==='skills',journalOpen:name==='journal',gearOpen:name==='gear',appearanceOpen:false,suppliesOpen:false,sessionOpen:false,mapExpanded:false,contextOpen:false};
}
