import test from 'node:test';
import assert from 'node:assert/strict';
import {prepareHudGeometry,hudGeometry} from '../hud_geometry.mjs';
import {qualifyHudPanels} from '../hud_browser_route.mjs';

prepareHudGeometry();
test('HUD tail closes compact drawers before world controls and opens Session before name input',async()=>{
 let size={w:1440,h:1000},modal='',bag=true,session=false,nameFocus=false;
 const geometry=()=>hudGeometry(size,'reference'),same=(a,b)=>a.every((value,i)=>Math.abs(value-b[i])<.02);
 const client={wire:{commandPackets:[]},page:{async setViewportSize(next){size={w:next.width,h:next.height};}}};
 const seen=[];
 const api={layout:async()=>geometry(),pause:async()=>{},shot:async label=>seen.push(label),
  key:async(_,key)=>{if(key==='Escape'){modal='';session=false;nameFocus=false;}else if(nameFocus)return;else if(key==='KeyJ'||key==='KeyK')modal=modal ? '' : key;},
  pixel:async(_,x,y)=>{
   const l=geometry(),point=[x,y];
   if(modal){if(modal==='skills'&&same(l.detailClose,point)){modal='';bag=false;}else if(modal==='map'&&same(l.mapClose,point))modal='';return;}
   if(same(l.tabs.skills,point)){modal='skills';return;}
   if(same(l.tabs.journal,point)){modal='journal';return;}
   if(same(l.tabs.bag,point)){bag=!bag;return;}
   if(same(l.objective,point)||same(l.mapTitle,point)){
    assert.equal(bag,false,'World HUD controls must be visible rather than behind compact Bag');modal=same(l.mapTitle,point)?'map':'journal';return;
   }
   if(same(l.sessionToggle,point)){session=!session;return;}
   if(same(l.name,point)){assert.equal(session,true,'Name editor must be inside an explicitly open Session');nameFocus=true;}
  },assertLocal:()=>{}};
 await qualifyHudPanels(client,api);
 assert.ok(seen.includes('expanded-map-640'));assert.ok(seen.includes('name-captures-j-k-m'));
});
