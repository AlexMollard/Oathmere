import {execFileSync} from 'node:child_process';
import path from 'node:path';
import {fileURLToPath} from 'node:url';

const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..');
const tool=path.join(root,'tools/hud-layout/bin/Release/net10.0/HudLayoutTool.dll');
const cache=new Map();
const center=r=>[r[0]+r[2]/2,r[1]+r[3]/2];
const invoke=(size,scale,request={})=>JSON.parse(execFileSync(process.env.OATHMERE_DOTNET || 'dotnet',[tool,String(size.w),String(size.h),String(scale),JSON.stringify({displayScale:size.displayScale??1,...request})],{encoding:'utf8',windowsHide:true}));

export function prepareHudGeometry(){
 const gameScripts=path.resolve(process.env.OATHMERE_LAYOUT_SCRIPTS || path.join(root,'game/scripts'));
 execFileSync(process.env.OATHMERE_DOTNET || 'dotnet',['build',path.join(root,'tools/hud-layout/HudLayoutTool.csproj'),'-c','Release','-p:GameScripts='+gameScripts],{stdio:'pipe',windowsHide:true});
 cache.clear();
 return {gameScripts,scale:process.env.OATHMERE_HUD_SCALE || '1',contract:'Compiled authored C# layout; physical hit coordinates'};
}

// Test-side geometry comes from the game's actual compiled C# layout types.
// Set the scale explicitly for the package under test; old packages use one.
export function hudGeometry(size,scale=process.env.OATHMERE_HUD_SCALE || 1){
 const displayScale=size.displayScale??1;
 if(![size.w,size.h,displayScale].every(n=>Number.isFinite(n)&&n>0) || (scale!=='reference' && !(Number.isFinite(Number(scale))&&Number(scale)>0)))throw new Error('Positive finite HUD dimensions and scale required');
 const key=JSON.stringify([size.w,size.h,scale,displayScale]);
 if(!cache.has(key)){
  const data=invoke(size,scale);
  cache.set(key,{...data,slotRect:i=>data.slotRects[i],slot:i=>center(data.slotRects[i]),controlRect:i=>data.controlRects[i],skillTileRect:i=>data.skillTileRects[i],skillTile:i=>center(data.skillTileRects[i]),chatLayout:(expanded,reading=false)=>data.chat?.[(expanded?'expanded':'normal')+(reading?'Reading':'')]});
 }
 return cache.get(key);
}

// Pointer/output rectangles are physical pixels. Width is an authored canvas-unit
// measurement, and titleLines/actionLines come from the measured runtime labels.
export function contextGeometry(size,pointer,rows,metadata={},scale=process.env.OATHMERE_HUD_SCALE || 1){
 if(!Array.isArray(pointer)||pointer.length!==2||!pointer.every(Number.isFinite)||!Number.isInteger(rows)||rows<1)throw new Error('Finite physical pointer and positive context row count required');
 hudGeometry(size,scale);
 const data=invoke(size,scale,{context:{...metadata,pointer,rows}}).context;
 if(!data)throw new Error('The selected package source does not support authored context geometry');
 return {...data,rowRect:i=>data.rowRects[i],row:i=>data.rowCenters[i]};
}

export function dialogueGeometry(size,copy,scale=process.env.OATHMERE_HUD_SCALE || 1){
 hudGeometry(size,scale);
 const gameScripts=path.resolve(process.env.OATHMERE_LAYOUT_SCRIPTS || path.join(root,'game/scripts'));
 // titleFont/bodyFont serve older package sources; Ember dialogue sources measure in the Metamorphous and Source Sans 3 faces they draw.
 const font=name=>path.resolve(gameScripts,'../assets/fonts/'+name+'.fontcurves');
 const descriptor={...copy,titleFont:font('Cinzel'),bodyFont:path.join(root,'engine/AetherCore/resources/fonts/Roboto-Regular.fontcurves'),
  headingFont:font('Metamorphous'),regularFont:font('SourceSans3-Regular'),boldFont:font('SourceSans3-Bold'),semiBoldFont:font('SourceSans3-SemiBold')};
 for(const key of ['speaker','role','story','body'])if(typeof descriptor[key]!=='string'||descriptor[key].length>8192)throw new Error('Bounded authored dialogue text required');
 const result=invoke(size,scale,{dialogue:descriptor}).dialogue;
 if(!result)throw new Error('The selected package source does not support authored dialogue geometry');
 return {...result,fonts:{title:descriptor.titleFont,body:descriptor.bodyFont,heading:descriptor.headingFont,regular:descriptor.regularFont,bold:descriptor.boldFont,semiBold:descriptor.semiBoldFont}};
}

// Party board controls for a roster ({names,invites,inParty}); names are measured in the shipped Source Sans 3 Bold.
export function partyGeometry(size,roster,scale=process.env.OATHMERE_HUD_SCALE || 1){
 hudGeometry(size,scale);
 const gameScripts=path.resolve(process.env.OATHMERE_LAYOUT_SCRIPTS || path.join(root,'game/scripts'));
 const font=path.resolve(gameScripts,'../assets/fonts/SourceSans3-Bold.fontcurves');
 const result=invoke(size,scale,{party:{...roster,font}}).party;
 if(!result)throw new Error('The selected package source does not support authored party geometry');
 return result;
}

export function recipeGeometry(size,detail=false,scale=process.env.OATHMERE_HUD_SCALE || 1){
 hudGeometry(size,scale);
 const result=invoke(size,scale,{recipe:{detail}}).stationRecipe;
 if(!result)throw new Error('The selected package source does not support authored recipe geometry');
 return result;
}

export function fittedMapPoint(size,bounds,x,z,scale=process.env.OATHMERE_HUD_SCALE || 1){
 const request={displayScale:size.displayScale??1,minimum:[bounds.minX,bounds.minZ],maximum:[bounds.maxX,bounds.maxZ],point:[x,z]};
 return JSON.parse(execFileSync(process.env.OATHMERE_DOTNET || 'dotnet',[tool,String(size.w),String(size.h),String(scale),JSON.stringify(request)],{encoding:'utf8',windowsHide:true})).worldPoint;
}
