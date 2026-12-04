import assert from 'node:assert/strict';
import {contextGeometry} from './hud_geometry.mjs';

export function cameraDragRequest(orbitContract){
 assert.ok(orbitContract&&Number.isFinite(orbitContract.displayScale)&&orbitContract.displayScale>0&&Number.isFinite(orbitContract.yawPerPhysicalPixel)&&orbitContract.yawPerPhysicalPixel!==0&&Number.isFinite(orbitContract.pitchPerPhysicalPixel)&&orbitContract.pitchPerPhysicalPixel!==0,'Selected compiled camera density and sensitivity required');
 return [80*orbitContract.displayScale,40*orbitContract.displayScale];
}
export function tinyHudGesture(rect,density){
 assert.ok(Array.isArray(rect)&&rect.length===4&&rect.every(Number.isFinite)&&Number.isFinite(density)&&density>0&&rect[2]>16*density&&rect[3]>12*density,'Actual compiled tiny control rectangle and density required');
 return {start:[rect[0]+4*density,rect[1]+rect[3]/2-4*density],end:[rect[0]+rect[2]-4*density,rect[1]+rect[3]/2+4*density]};
}

// All layout numbers come from compiled game C#. Optional metadata describes
// measured multiline labels; callers must not assume the old fixed menu rows.
export function contextRect(at,rows,metadata={},scale){
 const size=at.size??at.canvas;
 const menu=contextGeometry(size,[at.x,at.y],rows,metadata,scale);
 return {...menu,x:menu.panel[0],y:menu.panel[1],size};
}

export function contextRowPoint(menu,actionIndex){
 assert.ok(Number.isInteger(actionIndex),'Context action index must be an integer');
 const visibleIndex=actionIndex-menu.scroll;
 assert.ok(visibleIndex>=0 && visibleIndex<menu.visibleRows,'Context action must be visible; scroll the actual menu before selecting it');
 const point=menu.row(visibleIndex);
 assert.ok(Array.isArray(point) && point.length===2 && point.every(Number.isFinite),'Authored context row has a finite physical center');
 return point;
}

export function gearWeaponPoint(layout){
 const {panel,weapon}=layout.gear??{};
 assert.ok(Array.isArray(panel)&&panel.length===4&&Array.isArray(weapon)&&weapon.length===2,'Authored Gear modal geometry is required');
 assert.ok(weapon.every(Number.isFinite)&&weapon[0]>=panel[0]&&weapon[0]<=panel[0]+panel[2]&&weapon[1]>=panel[1]&&weapon[1]<=panel[1]+panel[3],'Gear weapon target is inside its actual modal');
 return weapon;
}

export function sessionControls(layout){
 const controls={toggle:layout.sessionToggle,name:layout.name,disconnect:layout.disconnect,reconnect:layout.reconnect};
 for(const [name,point] of Object.entries(controls))assert.ok(Array.isArray(point)&&point.length===2&&point.every(Number.isFinite),'Authored session control required: '+name);
 return controls;
}

export function skillModalGeometry(layout){
 const valid=rect=>Array.isArray(rect)&&rect.length===4&&rect.every(Number.isFinite)&&rect[2]>0&&rect[3]>0;
 const contains=(outer,inner)=>inner[0]>=outer[0]-.02&&inner[1]>=outer[1]-.02&&inner[0]+inner[2]<=outer[0]+outer[2]+.02&&inner[1]+inner[3]<=outer[1]+outer[3]+.02;
 // Ember Skills: a detail panel beside a SKILLS list (one inline panel on tiny canvases), not a centred modal.
 if(layout.skills){
  const panel=layout.skills.detail,content=layout.skills.list??panel;
  assert.ok(valid(panel)&&valid(content),'Skills qualification requires Ember detail/list geometry');
  for(const rect of [panel,content])assert.ok(contains([0,0,layout.size.w,layout.size.h],rect),'Skills panel is outside actual canvas');
  for(const rect of layout.skillTileRects)assert.ok(valid(rect)&&contains(content,rect),'Skill tile is outside the SKILLS list');
  for(const rect of layout.skillGuideRects)assert.ok(valid(rect)&&contains(panel,rect),'Skill level tile is outside the detail panel');
  return {panel,content};
 }
 const {detail:panel,content}=layout;
 assert.ok(valid(panel)&&valid(content),'Skills qualification requires approved Detail/Content geometry');
 assert.ok(contains([0,0,layout.size.w,layout.size.h],panel),'Skills modal is outside actual canvas');
 assert.ok(Math.abs(panel[0]+panel[2]/2-layout.size.w/2)<.02&&Math.abs(panel[1]+panel[3]/2-layout.size.h/2)<.02,'Skills Detail is centered on the actual canvas');
 assert.ok(contains(panel,content),'Skills Content is outside Detail');
 for(const rect of [...layout.skillTileRects,...layout.skillGuideRects])assert.ok(valid(rect)&&contains(content,rect),'Skill tile/unlock row is outside Content');
 return {panel,content};
}
