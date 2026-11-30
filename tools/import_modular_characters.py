"""Offline adult modular avatar adapter. Requires numpy and Pillow; never downloads.

Reviewed originals live outside assets/. Source hashes are checked before import.
The one canonical rig is the Regular male Peasant, uniformly scaled to 1.75m.
Meshes are rebound using weighted target-bind * inverse(source-bind); animations
transfer world-space anatomical rotation deltas before recovering target locals.
"""
from __future__ import annotations
import argparse, copy, hashlib, json, math, shutil
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw
from import_kaykit import Asset, Document, digest, write_json, safe_child, worlds, matrix
from ui_item_icons import copy_reviewed_item_icon

ROOT=Path(__file__).resolve().parents[1]
CLIPS=['Idle','Walk','Run','Chop','Mine','Attack','Hit','Work','Hammer','Death','UnarmedAttack']
MODEL='OathmereAdultModular'
SKIN_COLORS=[[.86,.67,.50,1],[.64,.43,.29,1],[.39,.24,.16,1],[.22,.13,.09,1]]
HAIR_COLORS=[[.12,.085,.06,1],[.28,.14,.065,1],[.53,.39,.18,1],[.30,.31,.30,1]]

def mat(v):return np.asarray(v,float).reshape(4,4,order='F')
def flat(v):return np.asarray(v).flatten(order='F').tolist()
def qnorm(q):return np.asarray(q,float)/np.linalg.norm(q)
def qmul(a,b):
    x,y,z,w=a;X,Y,Z,W=b
    return qnorm([w*X+x*W+y*Z-z*Y,w*Y-x*Z+y*W+z*X,w*Z+x*Y-y*X+z*W,w*W-x*X-y*Y-z*Z])
def qinv(q):return np.asarray([-q[0],-q[1],-q[2],q[3]])/np.dot(q,q)
def qaxis(axis,angle):return np.r_[np.asarray(axis)*math.sin(angle/2),math.cos(angle/2)]
def qmatrix(q):return mat(matrix({'rotation':q}))
def matrixq(m):
    # Largest-diagonal conversion also remains stable for near-180-degree turns.
    m=np.asarray(m)[:3,:3];m=m/np.linalg.norm(m,axis=0)
    values=[1+m[0,0]-m[1,1]-m[2,2],1-m[0,0]+m[1,1]-m[2,2],1-m[0,0]-m[1,1]+m[2,2],1+np.trace(m)]
    i=int(np.argmax(values));q=np.zeros(4);q[i]=math.sqrt(max(values[i],0))/2;s=4*q[i]
    if i==3:q[:3]=[(m[2,1]-m[1,2])/s,(m[0,2]-m[2,0])/s,(m[1,0]-m[0,1])/s]
    else:
        j,k=(i+1)%3,(i+2)%3;q[j]=(m[j,i]+m[i,j])/s;q[k]=(m[k,i]+m[i,k])/s;q[3]=(m[k,j]-m[j,k])/s
    return qnorm(q)
def retarget_world_rotation(source_rest,source_animated,target_rest):return qmul(qmul(source_animated,qinv(source_rest)),target_rest)

def retarget_world_translation(source_rest,source_animated,target_rest,parent_world,scale,lock_planar=False):
    # A glTF rig's parent axes need not match world axes (the canonical root
    # rotates local Y into world Z). Transfer motion in world space first.
    offset=(source_animated[:3,3]-source_rest[:3,3])*scale
    if lock_planar:offset[[0,2]]=0
    wanted=target_rest[:3,3]+offset
    return (np.linalg.inv(parent_world)@np.r_[wanted,1])[:3]

def warp_vertices(positions,normals,joints,weights,source_world,target_world):
    transforms=np.array([b@np.linalg.inv(a)for a,b in zip(source_world,target_world)])
    blend=np.sum(transforms[joints]*weights[:,:,None,None],axis=1)
    p=np.einsum('nij,nj->ni',blend,np.c_[positions,np.ones(len(positions))])[:,:3]
    n=np.einsum('nij,nj->ni',np.linalg.inv(blend[:,:3,:3]).transpose(0,2,1),normals)
    n/=np.maximum(np.linalg.norm(n,axis=1)[:,None],1e-12)
    return p,n

def rig(asset):
    d=asset.doc;s=d['skins'][0];w,parents=worlds(d);names=[d['nodes'][j]['name']for j in s['joints']]
    return names,[mat(w[j])for j in s['joints']],{names[i]:i for i in range(len(names))},parents

def foot_contacts(asset,parts):
    """Every unique low shoe vertex, including interior weighted support points."""
    world,parents=worlds(asset.doc);nodes={n.get('name'):i for i,n in enumerate(asset.doc['nodes'])};profiles=[]
    skin=asset.doc['skins'][0]['joints']
    for body in (0,1):
        for outfit in ('Peasant','Ranger'):
            selected=[p for p in parts if p['bodyType']==body and p['outfit']==outfit and p['slot']=='feet']
            attributes=[asset.doc['meshes'][0]['primitives'][p['index']]['attributes'] for p in selected]
            positions=np.concatenate([np.asarray(asset.read(a['POSITION'])) for a in attributes])
            joints=np.concatenate([np.asarray(asset.read(a['JOINTS_0']),int) for a in attributes])
            weights=np.concatenate([np.asarray(asset.read(a['WEIGHTS_0'])) for a in attributes])
            profile={'bodyType':body,'outfit':outfit}
            for side,sign in [('left',1),('right',-1)]:
                shoe=np.where(positions[:,0]*sign>0)[0];minimum=positions[shoe,1].min();sole=shoe[positions[shoe,1]<=minimum+.025]
                # UV seams duplicate vertices; retain distinct skin influences
                # even when bind positions coincide. A projected boundary hull
                # misses interior vertices that deform lower during a stride.
                unique={}
                for index in sole:
                    key=tuple(positions[index])+tuple(joints[index])+tuple(weights[index])
                    unique.setdefault(key,index)
                supports=[unique[key] for key in sorted(unique)]
                if len(supports)>96:raise ValueError('Foot support profile exceeds the bounded solver capacity')
                suffix='l' if sign==1 else 'r';ankle=mat(world[nodes['foot_'+suffix]])
                inverse=np.linalg.inv(ankle)
                profile[side]=[np.round((inverse@np.r_[positions[index],1])[:3],8).tolist() for index in supports]
                profile[side+'SoleHeight']=round(float(ankle[1,3]-minimum),8)
                vertices=[];anchors={nodes[prefix+suffix] for prefix in ('thigh_','calf_','foot_')}
                for index in supports:
                    influences=[]
                    for joint,weight in zip(joints[index],weights[index]):
                        if weight<=0:continue
                        node=skin[joint];anchor=node
                        while anchor not in anchors and anchor in parents:anchor=parents[anchor]
                        if anchor not in anchors:raise ValueError('Sole skin influence is outside its leg chain')
                        point=(np.linalg.inv(mat(world[node]))@np.r_[positions[index],1])[:3]
                        influences.append({'joint':asset.doc['nodes'][node]['name'],'anchor':asset.doc['nodes'][anchor]['name'],'position':np.round(point,8).tolist(),'weight':round(float(weight),8)})
                    vertices.append({'influences':influences})
                profile[side+'Vertices']=vertices
            profiles.append(profile)
    return profiles

def source_image(parent,uri):
    path=safe_child(parent,uri)
    # Reviewed Standard glTFs contain three stale *_Normal_png.png URIs.
    # The unchanged archive supplies the corresponding *_Normal.png files.
    if not path.exists() and uri.endswith('_Normal_png.png'):path=safe_child(parent,uri.replace('_Normal_png.png','_Normal.png'))
    return path

def stage(staging,destination):
    manifest=staging/'source-manifest.json'
    if manifest.exists():
        info=json.loads(manifest.read_text())
        for entry in info['files']:
            original=safe_child(staging,entry['path']);data=original.read_bytes()
            if digest(data)!=entry['sha256']:raise ValueError('Source SHA256 mismatch: '+entry['path'])
            target=safe_child(destination,entry['path'])
            if original.resolve()!=target.resolve():target.parent.mkdir(parents=True,exist_ok=True);target.write_bytes(data)
        write_json(destination/'source-manifest.json',info);return info
    selected=[];packs=[]
    groups=[('universal-base-characters','base'),('modular-character-outfits-fantasy','outfits'),('universal-animation-library','ual1'),('universal-animation-library-2','ual2')]
    for slug,group in groups:
        meta=json.loads((staging/(slug+'-provenance.json')).read_text());packs.append(meta)
        archive_root=staging/slug
        if group=='base':paths=[p for p in archive_root.rglob('*.gltf')if 'FullBody' in p.name or 'Rigged to Head Bone' in str(p)]
        elif group=='outfits':paths=[p for p in archive_root.rglob('*.gltf')if p.parent.name=='Outfits']
        else:paths=[next(archive_root.rglob('UAL'+group[-1]+'_Standard.glb'))]
        files=set(paths)
        for p in paths:
            if p.suffix=='.gltf':
                d=json.loads(p.read_text())
                for x in d.get('buffers',[])+d.get('images',[]):
                    if 'uri'in x:files.add(source_image(p.parent,x['uri']))
        if group=='outfits':files.update(p for p in archive_root.rglob('*.png')if p.name in ['T_Peasant_2_BaseColor.png','T_Ranger_3_BaseColor.png'])
        files.update(p for p in archive_root.rglob('*.txt')if 'License' in p.name)
        for p in sorted(files):
            rel=group+'/'+p.relative_to(archive_root).as_posix();target=destination/rel;target.parent.mkdir(parents=True,exist_ok=True);target.write_bytes(p.read_bytes())
            selected.append({'path':rel,'sha256':digest(p.read_bytes()),'bytes':p.stat().st_size,'url':meta['source']+'#upload-'+meta['uploadId']})
    info={'schemaVersion':1,'license':'CC0-1.0','packs':packs,'files':selected};write_json(destination/'source-manifest.json',info);return info

def find(source,name):return next(source.rglob(name))
def geometry(asset,p,canonical):
    names,sw,_,_=rig(asset);tn,tw,tm,_=canonical
    joints=np.asarray(asset.read(p['attributes']['JOINTS_0']),int);weights=np.asarray(asset.read(p['attributes']['WEIGHTS_0']),float)
    if 'JOINTS_1'in p['attributes']:
        joints=np.c_[joints,asset.read(p['attributes']['JOINTS_1'])].astype(int);weights=np.c_[weights,asset.read(p['attributes']['WEIGHTS_1'])]
        order=np.argsort(-weights,axis=1)[:,:4];joints=np.take_along_axis(joints,order,axis=1);weights=np.take_along_axis(weights,order,axis=1)
    weights/=np.maximum(weights.sum(axis=1)[:,None],1e-12)
    targets=[tw[tm[n]]for n in names]
    pos,norm=warp_vertices(np.array(asset.read(p['attributes']['POSITION'])),np.array(asset.read(p['attributes']['NORMAL'])),joints,weights,sw,targets)
    return {'POSITION':pos.tolist(),'NORMAL':norm.tolist(),'TEXCOORD_0':asset.read(p['attributes']['TEXCOORD_0']),'JOINTS_0':[[tm[names[j]]for j in row]for row in joints],'WEIGHTS_0':weights.tolist(),'indices':[int(x[0])for x in asset.read(p['indices'])]}

def subset(g,triangles):
    idx=np.asarray(g['indices']).reshape(-1,3)[triangles].ravel();unique,inv=np.unique(idx,return_inverse=True)
    out={k:[g[k][i]for i in unique]for k in g if k!='indices'};out['indices']=inv.tolist();return out

def head_geometry(g,names):
    """Keep the anatomical neck/head, omitting the full-body shoulder skin."""
    joints=np.asarray(g['JOINTS_0'],int);weights=np.asarray(g['WEIGHTS_0'],float)
    dominant=joints[np.arange(len(joints)),np.argmax(weights,axis=1)]
    neck=np.isin(dominant,[names.index('neck_01'),names.index('Head')])
    return subset(g,np.all(neck[np.asarray(g['indices']).reshape(-1,3)],axis=1))

def large_surface_triangles(positions,triangles,minimum=500):
    """Keep continuous arm surfaces, excluding separate cuff buckles/straps."""
    parents=list(range(len(positions)));weld={}
    def representative(i):
        while parents[i]!=i:parents[i]=parents[parents[i]];i=parents[i]
        return i
    for i,p in enumerate(positions):
        other=weld.setdefault(tuple(np.round(p,5)),i);parents[representative(i)]=representative(other)
    for t in triangles:
        for i in t[1:]:parents[representative(int(i))]=representative(int(t[0]))
    roots=[representative(int(t[0]))for t in triangles];counts={}
    for value in roots:counts[value]=counts.get(value,0)+1
    return np.array([counts[r]>=minimum for r in roots])

def sample(asset,animation,time):
    nodes=copy.deepcopy(asset.doc['nodes'])
    for c in animation['channels']:
        s=animation['samplers'][c['sampler']];times=np.asarray(asset.read(s['input'])).ravel();values=np.asarray(asset.read(s['output']));i=max(0,min(int(np.searchsorted(times,time))-1,len(times)-1));j=min(i+1,len(times)-1)
        t=0 if times[j]==times[i] else max(0,min(1,(time-times[i])/(times[j]-times[i])))
        a,b=values[i],values[j]
        if c['target']['path']=='rotation' and np.dot(a,b)<0:b=-b
        value=a*(1-t)+b*t
        if c['target']['path']=='rotation':value=qnorm(value)
        nodes[c['target']['node']][c['target']['path']]=value.tolist()
    doc={'nodes':nodes,'scenes':asset.doc['scenes'],'scene':asset.doc.get('scene',0)};w,_=worlds(doc)
    return {nodes[i]['name']:mat(v)for i,v in w.items()}

KAY_MAP={'root':'root','pelvis':'hips','spine_01':'spine','spine_03':'chest','Head':'head'}
for side,suffix in [('l','l'),('r','r')]:
    for dst,src in [('upperarm','upperarm'),('lowerarm','lowerarm'),('hand','wrist'),('thigh','upperleg'),('calf','lowerleg'),('foot','foot'),('ball','toes')]:KAY_MAP[dst+'_'+side]=src+'.'+suffix

FINGER_PREFIXES=('thumb_','index_','middle_','ring_','pinky_')

def anatomical_grip(pose):
    """Place the source tool's +Y shaft through the authored curled palm.

    Wrist-local frames are not interchangeable between the KayKit mitten rig
    and Quaternius' articulated hands. Derive the grasp from this rig's actual
    four curled fingers, with the tool head toward the index/thumb side.
    """
    inverse=np.linalg.inv(pose['hand_r'])
    fingers=[np.mean([(inverse@pose[f'{finger}_{segment}_r'])[:3,3]
                       for segment in ('01','02','03','04_leaf')],axis=0)
             for finger in ('index','middle','ring','pinky')]
    shaft=fingers[0]-fingers[-1];shaft/=np.linalg.norm(shaft)
    normal=np.cross([0,1,0],shaft);normal/=np.linalg.norm(normal)
    grip=np.eye(4);grip[:3,:3]=np.column_stack((normal,shaft,np.cross(normal,shaft)))
    grip[:3,3]=np.mean(fingers,axis=0)
    return grip

def motion(doc,canonical,asset,label,original,finger_grip=None):
    clip=next(a for a in asset.doc['animations']if a['name']==original);src_names,src_world,src_map,_=rig(asset);target_names,target_world,_,parents=canonical
    target_nodes=doc.doc['skins'][0]['joints'];byname={n:src_world[i]for i,n in enumerate(src_names)}
    mapping=KAY_MAP if 'hips'in src_names else {n:n for n in target_names}
    duration=max(asset.read(s['input'])[-1][0]for s in clip['samplers']);times=np.linspace(0,duration,max(2,round(duration*30)+1));rotations=[[]for _ in target_names];translations=[[]for _ in target_names];hands=[]
    rest_local=[mat(matrix(doc.doc['nodes'][i]))for i in target_nodes];target_node_map={n:i for i,n in enumerate(target_nodes)}
    scale=target_world[1][1,3]/max(abs(src_world[src_map.get('pelvis',src_map.get('hips',1))][1,3]),.01)
    for time in times:
        pose=sample(asset,clip,float(time));posed=[]
        for j,name in enumerate(target_names):
            parent=target_node_map.get(parents.get(target_nodes[j]));pw=posed[parent]if parent is not None else np.eye(4)
            local=rest_local[j].copy();source=mapping.get(name)
            if source in pose and source in byname:
                wanted=retarget_world_rotation(matrixq(byname[source]),matrixq(pose[source]),matrixq(target_world[j]));local[:3,:3]=qmatrix(qmul(qinv(matrixq(pw)),wanted))[:3,:3]
                if name in ('root','pelvis'):
                    local[:3,3]=retarget_world_translation(byname[source],pose[source],target_world[j],pw,scale,name=='root')
            elif finger_grip is not None and name.startswith(FINGER_PREFIXES):
                # KayKit's mitten animation has no finger channels. Preserve
                # the authored UAL grasp instead of returning to open bind hands.
                local[:3,:3]=finger_grip[name][:3,:3]
            posed.append(pw@local);rotations[j].append(matrixq(local).tolist());translations[j].append(local[:3,3].tolist())
        hands.append(posed[target_names.index('hand_r')][:3,3])
    new={'name':label,'channels':[],'samplers':[],'extras':{'sourceClip':original,'retarget':'anatomical world rotation and pelvis translation deltas, target rest bone lengths, world root XZ locked'}}
    input_index=doc.accessor([(float(t),)for t in times],'SCALAR',bounds=True)
    for j,node in enumerate(target_nodes):
        for path,keys,kind in [('rotation',rotations[j],'VEC4')]+([('translation',translations[j],'VEC3')]if target_names[j]in ('root','pelvis')else []):
            new['samplers'].append({'input':input_index,'output':doc.accessor(keys,kind),'interpolation':'LINEAR'});new['channels'].append({'sampler':len(new['samplers'])-1,'target':{'node':node,'path':path}})
    doc.doc['animations'].append(new)
    return {'name':label,'sourceClip':original,'duration':duration,'maxHandTravelMetres':float(np.max(np.linalg.norm(np.asarray(hands)-hands[0],axis=1))),'maxRootPlanarTravel':0.0}

def constrain_mining_offhand(doc,shaft_butt,shaft_head):
    """Bake only Mine's arm rotations; gameplay needs no per-frame solver.

    Match the articulated palm, not the wrist origin. The shortest swing retains
    authored roll, and the authored elbow's projected pole selects the bend.
    Four samples per original interval also constrain ordinary LINEAR quaternion
    interpolation between keys. Reject unreachable/singular poses explicitly.
    """
    asset=Asset(doc.doc,[doc.binary]);clip=next(c for c in doc.doc['animations']if c['name']=='Mine')
    idle=next(c for c in doc.doc['animations']if c['name']=='Idle');reference=sample(asset,idle,0)
    grip=anatomical_grip(reference);nodes={n['name']:i for i,n in enumerate(doc.doc['nodes'])}
    _,parents=worlds(doc.doc)
    def fingers(pose,side):
        return np.array([np.mean([pose[f'{finger}_{segment}_{side}'][:3,3]for segment in ('01','02','03','04_leaf')],axis=0)for finger in ('index','middle','ring','pinky')])
    left=fingers(reference,'l');right=fingers(reference,'r')
    palm_local=(np.linalg.inv(reference['hand_l'])@np.r_[left.mean(axis=0),1])[:3]
    axis_local=reference['hand_l'][:3,:3].T@(left[0]-left[-1]);axis_local/=np.linalg.norm(axis_local)
    skin=doc.doc['skins'][0];names=[doc.doc['nodes'][j]['name']for j in skin['joints']]
    palette=np.array([reference[name]@mat(ib)for name,ib in zip(names,asset.read(skin['inverseBindMatrices']))])
    extents={side:[float('inf'),-float('inf')]for side in ('l','r')}
    # Landmark widths alone miss gloves, thumb skin and wrist fittings. Measure
    # the actual weighted surfaces across BOTH bodies and every clothing variant.
    for mesh in doc.doc['meshes']:
        for index,primitive in enumerate(mesh['primitives']):
            if 1<=index<=4:continue # Stable rigid tool slots are not hand surfaces.
            attrs=primitive['attributes'];joints=np.array(asset.read(attrs['JOINTS_0']),int);weights=np.array(asset.read(attrs['WEIGHTS_0']))
            masks={side:np.sum(np.array([name=='hand_'+side or name.startswith(FINGER_PREFIXES)and name.endswith('_'+side)for name in names])[joints]*weights,axis=1)>.55 for side in ('l','r')}
            if not any(mask.any()for mask in masks.values()):continue
            points=np.c_[asset.read(attrs['POSITION']),np.ones(len(joints))]
            posed=sum(np.einsum('nij,nj->ni',palette[joints[:,i]],points)*weights[:,i,None]for i in range(4))[:,:3]
            for side,centers in [('l',left),('r',right)]:
                if not masks[side].any():continue
                axis=centers[0]-centers[-1];axis/=np.linalg.norm(axis);projection=(posed[masks[side]]-centers.mean(axis=0))@axis
                extents[side][0]=min(extents[side][0],float(projection.min()));extents[side][1]=max(extents[side][1],float(projection.max()))
    if not all(np.isfinite(value).all()and value[0]<value[1]for value in extents.values()):
        raise ValueError('Mining hand surfaces are missing or non-finite')
    offset=extents['r'][1]-extents['l'][0]+.012
    # Support hand above the primary grip: the lower butt is too short for two
    # adult hands without overlap. Both outer surfaces must fit the bare wood.
    if extents['r'][0]<shaft_butt+.001 or offset+extents['l'][1]>shaft_head-.001:
        raise ValueError('Mining pickaxe has insufficient finite haft for both palms')
    duration=max(asset.read(s['input'])[-1][0]for s in clip['samplers'])
    original_times=asset.read(clip['samplers'][0]['input'])
    times=np.linspace(0,duration,(len(original_times)-1)*4+1)
    keys={name:[]for side in ('l','r')for name in ('upperarm_'+side,'lowerarm_'+side,'hand_'+side)}
    minimum_margin=float('inf');minimum_pole=float('inf');displacements=[]
    def swing(before,after):
        before=before/np.linalg.norm(before);after=after/np.linalg.norm(after);dot=float(np.clip(before@after,-1,1))
        if dot<-1+1e-8:raise ValueError('Mining arm has an ambiguous antiparallel swing')
        return qmatrix(qnorm(np.r_[np.cross(before,after),1+dot]))[:3,:3]
    def shared_translation(left_center,left_radius,right_center,right_radius):
        # Project the authored frame's zero displacement onto the intersection
        # of both wrist reach balls. This is the closest feasible primary grip,
        # not a sequence-dependent iterative nudge of the dominant hand.
        centers=(left_center,right_center);radii=(left_radius,right_radius)
        if all(np.linalg.norm(c)<=r for c,r in zip(centers,radii)):return np.zeros(3)
        for center,radius,other,other_radius in ((left_center,left_radius,right_center,right_radius),(right_center,right_radius,left_center,left_radius)):
            norm=np.linalg.norm(center)
            candidate=center*(1-radius/norm) if norm>radius else np.zeros(3)
            if np.linalg.norm(candidate-other)<=other_radius:return candidate
        delta=right_center-left_center;distance=np.linalg.norm(delta)
        if distance>=left_radius+right_radius or distance<=abs(left_radius-right_radius):
            raise ValueError('Mining palms have no common reachable held-tool frame')
        direction=delta/distance;along=(left_radius**2-right_radius**2+distance**2)/(2*distance)
        center=left_center+direction*along;radius=math.sqrt(max(0,left_radius**2-along**2))
        radial=center-direction*(center@direction)
        if np.linalg.norm(radial)<1e-8:raise ValueError('Mining common reach circle has an ambiguous nearest point')
        return center-radial/np.linalg.norm(radial)*radius
    for time in times:
        pose=sample(asset,clip,float(time));frame=pose['hand_r']@grip
        current=pose['hand_l'][:3,:3];rotation=swing(current@axis_local,frame[:3,1])@current
        target_palm=frame[:3,3]+frame[:3,1]*offset;target_wrist=target_palm-rotation@palm_local
        targets={'l':target_wrist,'r':pose['hand_r'][:3,3]}
        lengths={side:(np.linalg.norm(pose['lowerarm_'+side][:3,3]-pose['upperarm_'+side][:3,3]),np.linalg.norm(pose['hand_'+side][:3,3]-pose['lowerarm_'+side][:3,3]))for side in ('l','r')}
        displacement=shared_translation(pose['upperarm_l'][:3,3]-targets['l'],sum(lengths['l'])-.01,pose['upperarm_r'][:3,3]-targets['r'],sum(lengths['r'])-.01)
        displacements.append(float(np.linalg.norm(displacement)))
        for side in ('l','r'):
            shoulder=pose['upperarm_'+side][:3,3];elbow=pose['lowerarm_'+side][:3,3];wrist=pose['hand_'+side][:3,3]
            desired=targets[side]+displacement;upper_length,lower_length=lengths[side]
            delta=desired-shoulder;distance=np.linalg.norm(delta);direction=delta/distance
            margin=min(upper_length+lower_length-distance,distance-abs(upper_length-lower_length));minimum_margin=min(minimum_margin,float(margin))
            if margin<=1e-6:raise ValueError(f'Mining {side} wrist is unreachable at {time:.6f}s (margin {margin:.6f}m)')
            pole=elbow-shoulder;pole-=direction*(pole@direction);pole_length=np.linalg.norm(pole);minimum_pole=min(minimum_pole,float(pole_length))
            if pole_length<1e-5:raise ValueError(f'Mining {side} elbow pole is singular at {time:.6f}s')
            along=(upper_length**2-lower_length**2+distance**2)/(2*distance)
            wanted_elbow=shoulder+direction*along+pole/pole_length*math.sqrt(max(0,upper_length**2-along**2))
            upper=swing(elbow-shoulder,wanted_elbow-shoulder)@pose['upperarm_'+side][:3,:3]
            lower=swing(wrist-elbow,desired-wanted_elbow)@pose['lowerarm_'+side][:3,:3]
            parent=doc.doc['nodes'][parents[nodes['upperarm_'+side]]]['name']
            wanted_rotation=rotation if side=='l'else pose['hand_r'][:3,:3]
            for name,local in [('upperarm_'+side,pose[parent][:3,:3].T@upper),('lowerarm_'+side,upper.T@lower),('hand_'+side,lower.T@wanted_rotation)]:
                quaternion=matrixq(local)
                if keys[name]and np.dot(keys[name][-1],quaternion)<0:quaternion=-quaternion
                keys[name].append(quaternion.tolist())
    input_index=doc.accessor([(float(t),)for t in times],'SCALAR',bounds=True)
    for channel in clip['channels']:
        name=doc.doc['nodes'][channel['target']['node']]['name']
        if channel['target']['path']=='rotation'and name in keys:
            sampler=clip['samplers'][channel['sampler']]
            sampler.update({'input':input_index,'output':doc.accessor(keys[name],'VEC4'),'interpolation':'LINEAR'})
    result={'clip':'Mine','joints':list(keys),'keyCount':len(times),'palmOffsetAlongHaft':float(offset),'finiteButt':float(shaft_butt),'finiteHead':float(shaft_head),'handSurfaceExtents':extents,'minimumReachMargin':minimum_margin,'minimumPoleLength':minimum_pole,'maximumPrimaryGripTranslation':max(displacements),'rmsPrimaryGripTranslation':float(np.sqrt(np.mean(np.square(displacements)))),'method':'offline two-bone palm/shaft constraint, closest common reachable frame, authored poles and minimal-swing roll'}
    clip['extras']['offhandConstraint']=result
    return result

def render_icon(asset,parts,indices,folder,destination,size=64):
    """Orthographic CPU triangle render of the actual textured armor geometry."""
    points=[];faces=[];rotation=qmatrix(qaxis([0,1,0],-.35))[:3,:3]
    for index in indices:
        p=asset.doc['meshes'][0]['primitives'][index];pos=np.array(asset.read(p['attributes']['POSITION']))@rotation.T;uv=np.array(asset.read(p['attributes']['TEXCOORD_0']));normal=np.array(asset.read(p['attributes']['NORMAL']))@rotation.T
        image=np.array(Image.open(folder/parts[index]['albedo']).convert('RGB'));offset=len(points);points.extend(pos)
        for tri in np.array(asset.read(p['indices']),int).reshape(-1,3):
            coord=np.mean(uv[tri],axis=0);x=int(np.clip(coord[0]*image.shape[1],0,image.shape[1]-1));y=int(np.clip(coord[1]*image.shape[0],0,image.shape[0]-1));n=np.mean(normal[tri],axis=0);lighting=.45+.55*max(0,float(np.dot(n/ max(np.linalg.norm(n),1e-8),[.3,.5,.812])))
            color=np.clip(image[y,x]*lighting*1.3,0,255).astype(int);faces.append((tri+offset,tuple(color.tolist())+(255,)))
    pixels=size*2;points=np.asarray(points);xy=points[:,:2];minimum=xy.min(axis=0);maximum=xy.max(axis=0);factor=(pixels*.859375)/max(maximum-minimum);screen=(xy-(minimum+maximum)/2)*factor+[size,size];screen[:,1]=pixels-screen[:,1]
    im=Image.new('RGBA',(pixels,pixels));draw=ImageDraw.Draw(im)
    for tri,color in sorted(faces,key=lambda f:float(np.mean(points[f[0],2]))):draw.polygon([tuple(screen[i])for i in tri],fill=color)
    destination.parent.mkdir(parents=True,exist_ok=True);im.resize((size,size),Image.Resampling.LANCZOS).save(destination)

def import_assets(staging,project):
    source=project.parent/'third_party/quaternius/source';provenance=stage(staging,source);out=project/'assets/vendor/quaternius';out.mkdir(parents=True,exist_ok=True)
    male=Asset.load(find(source,'Male_Peasant.gltf'));canonical=rig(male);names,tw,tm,parents=canonical
    base_m=Asset.load(find(source,'Superhero_Male_FullBody.gltf'));base_f=Asset.load(find(source,'Superhero_Female_FullBody.gltf'))
    height=1.8100767135620117-(-.003967255353927612);scale=1.75/height
    # Uniformly scale the canonical skeleton and rebound vertices together.
    d=Document();d.doc['asset']['generator']='Oathmere adult modular CC0 adapter';d.doc['nodes']=copy.deepcopy(male.doc['nodes']);d.doc['scenes']=copy.deepcopy(male.doc['scenes'])
    for n in d.doc['nodes']:n.pop('mesh',None);n.pop('skin',None)
    skin=copy.deepcopy(male.doc['skins'][0]);d.doc['skins']=[skin]
    skin['inverseBindMatrices']=d.accessor([flat(np.linalg.inv(w))for w in tw],'MAT4')
    primitives=[];parts=[];materials=[];texture_cache={}
    def texture(path,gray=False):
        key=(str(path),gray)
        if key in texture_cache:return texture_cache[key]
        target='Q_'+digest(path.read_bytes())[:12]+('_gray'if gray else '')+'.png';image=Image.open(path).convert('RGBA');image.thumbnail((512,512),Image.Resampling.LANCZOS)
        if gray:
            ar=np.asarray(image).copy();lum=np.dot(ar[:,:,:3],[.2126,.7152,.0722]);positive=lum[lum>8];median=np.median(positive)if len(positive)else 128;lum=np.clip(lum/max(median,1)*220,0,255).astype('uint8');ar[:,:,:3]=lum[:,:,None];image=Image.fromarray(ar)
        image.save(out/target);idx=len(d.doc['images']);d.doc['images'].append({'uri':target});d.doc['textures'].append({'source':idx});texture_cache[key]=(idx,target);return idx,target
    def material(asset,path,index,role):
        original=asset.doc['materials'][index];pbr=original.get('pbrMetallicRoughness',{});tex=pbr.get('baseColorTexture');image_path=None
        if tex is not None:image_path=source_image(path.parent,asset.doc['images'][asset.doc['textures'][tex['index']]['source']]['uri'])
        gray=role in ('skin','hair');image_index,image_name=texture(image_path,gray)if image_path else (None,None)
        key=(image_name,role)
        if key in materials:return materials.index(key)
        materials.append(key);m={'name':MODEL+'Material'+str(len(materials)-1),'doubleSided':True,'pbrMetallicRoughness':{'baseColorFactor':SKIN_COLORS[1]if role=='skin'else HAIR_COLORS[0]if role=='hair'else [1,1,1,1],'metallicFactor':0,'roughnessFactor':.88}}
        if image_index is not None:m['pbrMetallicRoughness']['baseColorTexture']={'index':image_index}
        for field in ['normalTexture','occlusionTexture']:
            if field in original:
                src=original[field]['index'];im=source_image(path.parent,asset.doc['images'][asset.doc['textures'][src]['source']]['uri']);idx,_=texture(im);m[field]={'index':idx}
        d.doc['materials'].append(m);return len(materials)-1
    def add(name,g,mi,body=None,slot=None,outfit=None,hair=None,role=None):
        index=len(primitives);primitives.append(d.primitive(g,mi));parts.append({'name':name,'index':index,'bodyType':body,'slot':slot,'outfit':outfit,'hair':hair,'colorRole':role,'material':mi,'albedo':materials[mi][0],'triangles':len(g['indices'])//3})
    # Head extends below the garment's neckline, retaining the original collar.
    heads=[]
    for sex,base,body in [('Male',base_m,0),('Female',base_f,1)]:
        path=find(source,'Superhero_'+sex+'_FullBody.gltf');p=base.doc['meshes'][2]['primitives'][0];g=geometry(base,p,canonical);pos=np.asarray(g['POSITION']);tri=np.asarray(g['indices']).reshape(-1,3)
        # Coordinate cuts retained clavicle/upper-arm skin that pierced clothing.
        heads.append((sex,base,path,head_geometry(g,names),material(base,path,p['material'],'skin'),body))
    sex,base,path,g,mi,body=heads[0];add('Model',g,mi,0,role='skin')
    # Preserve legacy tool indices. Recreate original KayKit source transforms.
    kay=ROOT/'third_party/kaykit/source'
    kay_manifest=json.loads((kay/'source-manifest.json').read_text())
    for entry in kay_manifest['files']:
        if entry['path'].startswith(('tools/','animations/','adventurers/'))and digest(safe_child(kay,entry['path']).read_bytes())!=entry['sha256']:raise ValueError('KayKit SHA256 mismatch: '+entry['path'])
    checks=[];ual1=Asset.load(find(source,'UAL1_Standard.glb'));ual2=Asset.load(find(source,'UAL2_Standard.glb'));skills=Asset.load(kay/'animations/Rig_Medium_Tools.glb')
    checks.append(motion(d,canonical,ual1,'Idle','Idle_Loop'))
    reference=sample(Asset(d.doc,[d.binary]),d.doc['animations'][0],0)
    finger_grip={name:np.linalg.inv(reference[d.doc['nodes'][parents[node]]['name']])@reference[name]
                 for name,node in zip(names,d.doc['skins'][0]['joints']) if name.startswith(FINGER_PREFIXES)}
    grip=anatomical_grip(reference);hand=tw[tm['hand_r']]
    for label,file,size in [('Axe','tools/axe.gltf',.65),('Pickaxe','tools/pickaxe.gltf',.5),('Sword','adventurers/sword_1handed.gltf',.5),('Hammer','tools/hammer.gltf',.65)]:
        path=kay/file;a=Asset.load(path);p=a.doc['meshes'][0]['primitives'][0];transform=hand@grip@np.diag([size,size,size,1]);pp=np.asarray(a.read(p['attributes']['POSITION']));nn=np.asarray(a.read(p['attributes']['NORMAL']));pp=(transform@np.c_[pp,np.ones(len(pp))].T).T[:,:3];nn=(transform[:3,:3]@nn.T).T;nn/=np.linalg.norm(nn,axis=1)[:,None]
        if label=='Pickaxe':
            original=np.array(a.read(p['attributes']['POSITION']));radius=np.linalg.norm(original[:,[0,2]],axis=1)
            shaft_butt=float(original[:,1].min()*size)
            shaft_head=float(original[radius>2*radius[original[:,1]<=0].max(),1].min()*size)
        g={'POSITION':pp.tolist(),'NORMAL':nn.tolist(),'TEXCOORD_0':a.read(p['attributes']['TEXCOORD_0']),'JOINTS_0':[[tm['hand_r'],0,0,0]]*len(pp),'WEIGHTS_0':[[1,0,0,0]]*len(pp),'indices':[int(x[0])for x in a.read(p['indices'])]};add('Tool'+label,g,material(a,path,p.get('material',0),'tool'),slot='weapon')
    for sex,base,path,g,mi,body in heads:
        if body:add('FemaleHead',g,mi,body,role='skin')
        for mesh_index,label,role in [(1,'Eyes','eyes'),(0,'Brows','hair')]:
            p=base.doc['meshes'][mesh_index]['primitives'][0];add(sex+label,geometry(base,p,canonical),material(base,path,p['material'],role),body,role=role)
    female_skin_splits=[]
    for body,sex in enumerate(['Male','Female']):
        for outfit in ['Peasant','Ranger']:
            path=find(source,sex+'_'+outfit+'.gltf');a=Asset.load(path)
            for mesh in a.doc['meshes']:
                token=mesh['name'].removeprefix(sex+'_').replace('Body_Belt_1.001','Body_Belt_2')
                slot='head'if 'Head'in token else 'feet'if 'Feet'in token else 'legs'if 'Legs'in token else 'body'
                for pi,p in enumerate(mesh['primitives']):
                    original=a.doc['materials'][p['material']]['name'];role='skin'if 'Regular'in original else 'clothing';g=geometry(a,p,canonical)
                    name=sex+token.replace('_','')+('Skin'if role=='skin'else '')
                    # Female Peasant export wrongly combines skin and sleeve into one
                    # material. Match original bare-arm vertices to the base mesh,
                    # split only matching triangles, and restore their original UVs.
                    if sex=='Female'and outfit=='Peasant'and 'Arms'in token:
                        bp=base_f.doc['meshes'][2]['primitives'][0];bg=geometry(base_f,bp,canonical);ref=np.asarray(bg['POSITION']);pos=np.asarray(g['POSITION']);nearest=[];dist=[]
                        for start in range(0,len(pos),128):
                            dd=np.sum((pos[start:start+128,None,:]-ref[None,:,:])**2,axis=2);ii=np.argmin(dd,axis=1);nearest.extend(ii.tolist());dist.extend(dd[np.arange(len(ii)),ii].tolist())
                        ii=np.array(g['indices']).reshape(-1,3)
                        # Exposed forearms/hands lie beyond the three-quarter sleeve
                        # hem in the reviewed T-pose. Keep all triangles past that
                        # hem; the nearest-base UV transfer does not recolor sleeves.
                        mask=np.all(np.abs(pos[ii,0])>.50,axis=1)&large_surface_triangles(pos,ii)
                        if mask.sum()<100:raise ValueError('Female bare-arm isolation failed')
                        cloth=subset(g,~mask);bare=copy.deepcopy(g);bare['TEXCOORD_0']=[bg['TEXCOORD_0'][i]for i in nearest];bare=subset(bare,mask)
                        add(name,cloth,material(a,path,p['material'],'clothing'),body,slot,outfit,role='clothing');add(name+'Skin',bare,heads[1][4],body,slot,outfit,role='skin');female_skin_splits.append({'skinTriangles':int(mask.sum()),'clothTriangles':int((~mask).sum())});continue
                    add(name,g,material(a,path,p['material'],role),body,slot,outfit,role=role)
        for value,original in [(1,'Hair_Buzzed'),(2,'Hair_SimpleParted'),(3,'Hair_Buns'),(4,'Hair_Long'),(5,'Hair_BuzzedFemale'),(None,'Hair_Beard')]:
            path=next(p for p in source.rglob(original+'.gltf')if 'Rigged to Head Bone'in str(p));a=Asset.load(path);p=a.doc['meshes'][0]['primitives'][0];g=geometry(a,p,canonical)
            add(sex+('Beard'if value is None else 'Hair'+str(value)),g,material(a,path,p['material'],'hair'),body,hair=value,role='hair')
    for label,a,original in [('Walk',ual1,'Walk_Loop'),('Run',ual1,'Jog_Fwd_Loop'),('Chop',ual2,'TreeChopping_Loop'),('Mine',skills,'Pickaxing'),('Attack',ual1,'Sword_Attack'),('Hit',ual1,'Hit_Chest'),('Work',skills,'Working_A'),('Hammer',skills,'Hammering'),('Death',ual1,'Death01')]:checks.append(motion(d,canonical,a,label,original,finger_grip if label in ('Mine','Work','Hammer') else None))
    d.doc['meshes']=[{'name':MODEL,'primitives':primitives}]
    mining_offhand=constrain_mining_offhand(d,shaft_butt,shaft_head)
    # Append after the existing ten clips AND their mining constraint payload.
    # Punch_Cross supplies its own finger animation; no Idle grasp fallback.
    checks.append(motion(d,canonical,ual1,'UnarmedAttack','Punch_Cross'))
    node=len(d.doc['nodes']);d.doc['nodes'].append({'name':MODEL,'mesh':0,'skin':0});d.doc['nodes'][d.doc['scenes'][0]['nodes'][0]].setdefault('children',[]).append(node)
    d.write(out/(MODEL+'.gltf'))
    # Source colorways are separate textures, so the client can switch without
    # tinting skin or requiring per-outfit material shaders.
    colorways={}
    for outfit,alternate in [('Peasant','T_Peasant_2_BaseColor.png'),('Ranger','T_Ranger_3_BaseColor.png')]:
        colorways[outfit]=[texture(find(source,'T_'+outfit+'_BaseColor.png'))[1],texture(find(source,alternate))[1]]
    for prefab,sex,outfit in [('TravellerAnimated','Male','Peasant'),('GuideAnimated','Female','Peasant')]:
        lines=['[scene]','version = 16',"kind = '3d'","features = ['meshes_3d','lighting_3d']",'','[[entities]]',f"name = '{prefab}'",'position = [0,0,0]','']
        for part in parts:
            role=part['colorRole'];color=SKIN_COLORS[1]if role=='skin'else HAIR_COLORS[0]if role=='hair'else [1,1,1,1]
            visible=(part['bodyType']==(0 if sex=='Male'else 1)and ((part['slot']is None and part['hair']is None and not part['name'].endswith('Beard'))or part['outfit']=='Peasant'or part['hair']==2))
            part.setdefault('defaultVisible',{})[prefab]=bool(visible)
            lines+=['[[entities]]',f"name = '{part['name']}'",'parent = 0',f'position = [0,{.003967255353927612*scale:.9f},0]',f'scale = [{scale:.9f},{scale:.9f},{scale:.9f}]','mesh_renderer = true','[entities.mesh]',"kind = 'model'",f"path = 'project://assets/vendor/quaternius/{MODEL}.gltf'",f"index = {part['index']}",'[entities.material]',f'base_color = {color}',f"albedo = 'project://assets/vendor/quaternius/{part['albedo']}'",'roughness = 0.88','metallic = 0','receive_shadows = true','[entities.skinned]','clip = 0','looping = true','speed = 1.0','time = 0.0','']
        (project/'assets/prefabs').mkdir(parents=True,exist_ok=True);(project/'assets/prefabs'/(prefab+'.prefab.toml')).write_text('\n'.join(lines),encoding='utf8')
    for path in source.rglob('*.txt'):
        if 'License'in path.name:
            target=out/'licenses'/(path.parts[len(source.parts)]+'-'+path.name);target.parent.mkdir(parents=True,exist_ok=True);target.write_bytes(path.read_bytes())
    for group in ['tools','animations','adventurers']:(out/'licenses'/('kaykit-'+group+'-License.txt')).write_bytes((kay/group/'License.txt').read_bytes())
    (out/'CREDITS.txt').write_text('Adult models, textures and UAL motion: Quaternius, CC0-1.0. Tools and Pickaxing/Working_A/Hammering: Kay Lousberg / KayKit, CC0-1.0. Adapted offline with rest-aware retargeting; originals outside assets in third_party.\n')
    bind_error=max(float(np.max(np.abs(w@np.linalg.inv(w)-np.eye(4))))for w in tw)
    avatar=Asset.load(out/(MODEL+'.gltf'));icons=[]
    collar_overlaps=[]
    for sex,head in [('Male','Model'),('Female','FemaleHead')]:
        def positions(name):
            part=next(p for p in parts if p['name']==name)
            return np.asarray(avatar.read(avatar.doc['meshes'][0]['primitives'][part['index']]['attributes']['POSITION']))
        collar_overlaps.append(float((positions(sex+'PeasantBody')[:,1].max()-positions(head)[:,1].min())*scale))
    for item,wanted in [('ranger_hood',['MaleRangerHeadHood']),('ranger_body',['MaleRangerBody','MaleRangerBodyBelt1','MaleRangerBodyBelt2','MaleRangerAccPauldron']),('ranger_legs',['MaleRangerLegs']),('ranger_boots',['MaleRangerFeetBoots'])]:
        path=project/'assets/ui/items'/(item+'.png');copy_reviewed_item_icon(item,path);icons.append(path)
    report={'schemaVersion':1,'model':MODEL+'.gltf','license':'CC0-1.0','joints':65,'heightMetres':1.75,'prefabScale':scale,'headCollarOverlapMetres':min(collar_overlaps),'maxBindIdentityError':bind_error,'parts':parts,'clips':CLIPS,'motionChecks':checks,'skinColors':SKIN_COLORS,'hairColors':HAIR_COLORS,'colorways':colorways,'femaleSkinSplits':female_skin_splits,'sourceManifestSha256':digest((source/'source-manifest.json').read_bytes()),'kaykitManifestSha256':digest((kay/'source-manifest.json').read_bytes()),'outputs':[]}
    report['footContacts']=foot_contacts(avatar,parts)
    report['handGrip']={'joint':'hand_r','referenceClip':'Idle','toolShaftAxis':'+Y','localTransform':flat(grip),'missingFingerSource':'Idle_Loop'}
    report['miningOffhand']=mining_offhand
    for path in sorted(out.rglob('*')):
        if path.is_file()and path.name!='import-manifest.json' and path.suffix not in ('.mesh','.skel','.animset','.material'):report['outputs'].append({'path':path.relative_to(project).as_posix(),'sha256':digest(path.read_bytes()),'bytes':path.stat().st_size})
    for path in icons:report['outputs'].append({'path':path.relative_to(project).as_posix(),'sha256':digest(path.read_bytes()),'bytes':path.stat().st_size})
    write_json(out/'import-manifest.json',report);return report

if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__);p.add_argument('--staging',type=Path,default=ROOT/'third_party/quaternius/source');p.add_argument('--output',type=Path,default=ROOT/'game');a=p.parse_args();r=import_assets(a.staging.resolve(),a.output.resolve());print(json.dumps({'parts':len(r['parts']),'clips':r['clips'],'motion':r['motionChecks'],'femaleSkinSplits':r['femaleSkinSplits'],'bytes':sum(x['bytes']for x in r['outputs'])},indent=2))
