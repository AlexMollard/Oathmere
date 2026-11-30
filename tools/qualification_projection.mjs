// Independent qualification math over the authored terrain lattice. Callers pass
// object heights relative to terrain, matching game Position()/resource placement.
export function terrainHeight(world,x,z){
 const terrain=world.terrain;if(!terrain)return 0;
 const {xs,zs,heights}=terrain;
 if(!Number.isFinite(x)||!Number.isFinite(z)||x<xs[0]||x>xs.at(-1)||z<zs[0]||z>zs.at(-1))return 0;
 function cell(axis,value){let low=0,high=axis.length-1;while(high-low>1){const middle=(low+high)>>1;if(value<axis[middle])high=middle;else low=middle;}return Math.min(low,axis.length-2);}
 const ix=cell(xs,x),iz=cell(zs,z),u=(x-xs[ix])/(xs[ix+1]-xs[ix]),v=(z-zs[iz])/(zs[iz+1]-zs[iz]);
 const a=heights[iz*xs.length+ix],b=heights[(iz+1)*xs.length+ix],c=heights[(iz+1)*xs.length+ix+1],d=heights[iz*xs.length+ix+1];
 return u<=v ? a+(c-b)*u+(b-a)*v : a+(d-a)*u+(c-d)*v;
}

export function projectRelativeTarget(world,actor,target,camera,size){
 const yaw=camera.yaw*Math.PI/180,pitch=camera.pitch*Math.PI/180;
 const forward=[-Math.sin(yaw)*Math.cos(pitch),-Math.sin(pitch),-Math.cos(yaw)*Math.cos(pitch)];
 const floor=(world.buildings??[]).some(b=>b.enterable&&actor.x>=b.minX&&actor.x<b.maxX&&actor.z>=b.minZ&&actor.z<b.maxZ) ? .04 : 0;
 const focus=[actor.x,terrainHeight(world,actor.x,actor.z)+floor+.8,actor.z];
 const position=focus.map((value,i)=>value-forward[i]*camera.distance);
 position[1]=Math.max(position[1],terrainHeight(world,position[0],position[2])+1);
 const point=[target[0],terrainHeight(world,target[0],target[2])+target[1],target[2]],d=point.map((value,i)=>value-position[i]);
 const right=[Math.cos(yaw),0,-Math.sin(yaw)],up=[-Math.sin(yaw)*Math.sin(pitch),Math.cos(pitch),-Math.cos(yaw)*Math.sin(pitch)];
 const dot=value=>value.reduce((sum,component,i)=>sum+component*d[i],0),depth=dot(forward);
 if(!(depth>0))throw new Error('Qualification target is behind camera');
 const focal=size.h/(2*Math.tan(camera.fov*Math.PI/360));
 return {position,forward,focus,target:point,screen:[size.w/2+dot(right)*focal/depth,size.h/2-dot(up)*focal/depth]};
}
