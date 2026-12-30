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
import anime_heads
import character_gear
import work_motion
import worn_cloth

ROOT=Path(__file__).resolve().parents[1]
CLIPS=['Idle','Walk','Run','Chop','Mine','Attack','Hit','Work','Hammer','Death','UnarmedAttack','Fish']
MODEL='OathmereAdultModular'
SKIN_COLORS=[[.60,.415,.33,1],[.49,.30,.21,1],[.40,.225,.145,1],[.19,.105,.07,1]]
HAIR_COLORS=[[.055,.045,.05,1],[.25,.095,.05,1],[.62,.42,.20,1],[.46,.47,.50,1]]

def cel(role):
    """People are drawn, the world is not: two-tone light, cold shade and ink, soft enough to sit in the dusk."""
    kind,shade={'skin':('skin',[.56,.45,.47]),'hair':('hair',[.40,.38,.55]),'eyes':('eyes',[.72,.70,.82]),'gear':('cloth',[.46,.48,.66])}.get(role,('cloth',[.42,.42,.60]))
    return ['[entities.material.anime]',f"role = '{kind}'",f'shade_color = {shade}','shade_threshold = 0.08','shade_softness = 0.16','terminator_color = [0.24, 0.05, 0.03]',
            'rim_color = [0.16, 0.18, 0.24]','rim_width = 0.008','outline_color = [0.03, 0.025, 0.04]',f"outline_width = {0.0 if role=='eyes' else 2.0}",*(['highlight_color = [0.30, 0.31, 0.34]','highlight_size = 0.16'] if role=='gear' else ['highlight_color = [0.0, 0.0, 0.0]','highlight_size = 0.3']),'normal_strength = 0.9']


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

def anatomical_grip(pose,side='r'):
    """The frame a held haft occupies in the curled palm.

    Derived from this rig's four curled fingers: +Y runs up the haft, out past the
    index finger, and -X, a tool's cutting edge, faces along the forearm away from the elbow.
    """
    inverse=np.linalg.inv(pose['hand_'+side])
    fingers=[np.mean([(inverse@pose[f'{finger}_{segment}_{side}'])[:3,3]
                       for segment in ('01','02','03','04_leaf')],axis=0)
             for finger in ('index','middle','ring','pinky')]
    shaft=work_motion.unit(fingers[0]-fingers[-1]);back=-work_motion.perp([0,1,0],shaft)
    grip=np.eye(4);grip[:3,:3]=np.column_stack((back,shaft,np.cross(back,shaft)))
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

def authored(doc,canonical,label,grips,finger_grip):
    """Bake one of our own work swings; see work_motion for how the body follows the tool."""
    names,bind,_,parents=canonical;joints=doc.doc['skins'][0]['joints'];index={n:i for i,n in enumerate(joints)}
    times,frames,slack=work_motion.solve(names,bind,grips,label)
    if slack<0:raise ValueError(f'{label} asks an arm or leg to reach {-slack:.3f}m too far')
    rest=[mat(matrix(doc.doc['nodes'][i]))for i in joints];rotations=[[]for _ in names];translations=[[]for _ in names];hands=[]
    for frame in frames:
        posed=[]
        for j,name in enumerate(names):
            parent=index.get(parents.get(joints[j]));pw=posed[parent]if parent is not None else np.eye(4)
            local=np.linalg.inv(pw)@frame[name]if name in frame else finger_grip.get(name,rest[j])
            posed.append(pw@local);q=matrixq(local)
            if rotations[j]and np.dot(rotations[j][-1],q)<0:q=-q
            rotations[j].append(q.tolist());translations[j].append(local[:3,3].tolist())
        hands.append(posed[names.index('hand_r')][:3,3])
    new={'name':label,'channels':[],'samplers':[],'extras':{'sourceClip':'Oathmere work_motion'}};clock=doc.accessor([(float(t),)for t in times],'SCALAR',bounds=True)
    for j,node in enumerate(joints):
        for path,keys,kind in [('rotation',rotations[j],'VEC4')]+([('translation',translations[j],'VEC3')]if names[j]in ('root','pelvis')else []):
            new['samplers'].append({'input':clock,'output':doc.accessor(keys,kind),'interpolation':'LINEAR'});new['channels'].append({'sampler':len(new['samplers'])-1,'target':{'node':node,'path':path}})
    doc.doc['animations'].append(new)
    return {'name':label,'sourceClip':'Oathmere work_motion','duration':float(times[-1]),'maxHandTravelMetres':float(np.max(np.linalg.norm(np.asarray(hands)-hands[0],axis=1))),'maxRootPlanarTravel':0.0}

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
    primitives=[];parts=[];materials=[];texture_cache={};garments={}
    def texture(path,gray=False):
        key=(str(path),bool(gray))
        if key in texture_cache:return texture_cache[key]
        target='Q_'+digest(path.read_bytes())[:12]+('_gray'if gray else '')+'.png'
        outfit=next((name for name in ('Peasant','Ranger') if path.name.startswith('T_'+name+'_') and path.name.endswith('BaseColor.png')),None)
        if outfit:image=worn_cloth.worn(path,*[find(source,f'T_{outfit}_{kind}.png') for kind in ('Normal','ORM')]).convert('RGBA')
        elif gray=='skin':image=worn_cloth.skin(path,path.with_name(path.name.split('_Dark')[0]+'_Normal.png')).convert('RGBA')
        else:image=Image.open(path).convert('RGBA');image.thumbnail((512,512),Image.Resampling.LANCZOS)
        if gray and gray!='skin':
            ar=np.asarray(image).copy();lum=np.dot(ar[:,:,:3],[.2126,.7152,.0722]);positive=lum[lum>8];median=np.median(positive)if len(positive)else 128;lum=np.clip(lum/max(median,1)*220,0,255).astype('uint8');ar[:,:,:3]=lum[:,:,None];image=Image.fromarray(ar)
        image.save(out/target);idx=len(d.doc['images']);d.doc['images'].append({'uri':target});d.doc['textures'].append({'source':idx});texture_cache[key]=(idx,target);return idx,target
    def material(asset,path,index,role):
        original=asset.doc['materials'][index];pbr=original.get('pbrMetallicRoughness',{});tex=pbr.get('baseColorTexture');image_path=None
        if tex is not None:image_path=source_image(path.parent,asset.doc['images'][asset.doc['textures'][tex['index']]['source']]['uri'])
        gray=role if role in ('skin','hair') else False;image_index,image_name=texture(image_path,gray)if image_path else (None,None)
        key=(image_name,role)
        if key in materials:return materials.index(key)
        materials.append(key);m={'name':MODEL+'Material'+str(len(materials)-1),'doubleSided':True,'pbrMetallicRoughness':{'baseColorFactor':SKIN_COLORS[1]if role=='skin'else HAIR_COLORS[0]if role=='hair'else [1,1,1,1],'metallicFactor':0,'roughnessFactor':.88}}
        if image_index is not None:m['pbrMetallicRoughness']['baseColorTexture']={'index':image_index}
        for field in ['normalTexture','occlusionTexture']:
            if field in original:
                src=original[field]['index'];im=source_image(path.parent,asset.doc['images'][asset.doc['textures'][src]['source']]['uri']);idx,_=texture(im);m[field]={'index':idx}
        d.doc['materials'].append(m);return len(materials)-1
    def drawn(name,role):
        # The drawn sheets ship as authored: no recolour, cut-out edges.
        target='A_'+name+'.png'
        if (target,role)in materials:return materials.index((target,role))
        (out/target).write_bytes((anime_heads.ART/(name+'.png')).read_bytes());index=len(d.doc['images']);d.doc['images'].append({'uri':target});d.doc['textures'].append({'source':index});materials.append((target,role))
        m={'name':MODEL+'Material'+str(len(materials)-1),'doubleSided':True,'pbrMetallicRoughness':{'baseColorFactor':SKIN_COLORS[1]if role=='skin'else HAIR_COLORS[0]if role=='hair'else [1,1,1,1],'metallicFactor':0,'roughnessFactor':.88,'baseColorTexture':{'index':index}}}
        if role!='skin':m.update(alphaMode='MASK',alphaCutoff=.5)
        d.doc['materials'].append(m);return len(materials)-1
    def sheet(name):
        """One small colour sheet per gear material; the client swaps them on the same meshes."""
        target='G_'+name+'.png';Image.fromarray(character_gear.sheet(name)).save(out/target,optimize=True);return target
    sheets={name:sheet(name) for name in character_gear.SHEETS}
    def gear():
        if (sheets['iron'],'gear')in materials:return materials.index((sheets['iron'],'gear'))
        index=len(d.doc['images']);d.doc['images'].append({'uri':sheets['iron']});d.doc['textures'].append({'source':index});materials.append((sheets['iron'],'gear'));d.doc['materials'].append({'name':MODEL+'Material'+str(len(materials)-1),'doubleSided':True,'pbrMetallicRoughness':{'baseColorFactor':[1,1,1,1],'metallicFactor':0,'roughnessFactor':.88,'baseColorTexture':{'index':index}}});return len(materials)-1
    def add(name,g,mi,body=None,slot=None,outfit=None,hair=None,role=None):
        garments[name]=g;index=len(primitives);primitives.append(d.primitive(g,mi));parts.append({'name':name,'index':index,'bodyType':body,'slot':slot,'outfit':outfit,'hair':hair,'colorRole':role,'material':mi,'albedo':materials[mi][0],'triangles':len(g['indices'])//3})
    # Head extends below the garment's neckline, retaining the original collar.
    heads=[]
    for sex,base,body in [('Male',base_m,0),('Female',base_f,1)]:
        path=find(source,'Superhero_'+sex+'_FullBody.gltf');p=base.doc['meshes'][2]['primitives'][0];g=geometry(base,p,canonical);pos=np.asarray(g['POSITION']);tri=np.asarray(g['indices']).reshape(-1,3)
        # Coordinate cuts retained clavicle/upper-arm skin that pierced clothing.
        heads.append((sex,base,path,anime_heads.head_part(body,'skin',names,tw),material(base,path,p['material'],'skin'),body))
    sex,base,path,g,mi,body=heads[0];add('Model',g,drawn('male_skin','skin'),0,role='skin')
    # Preserve legacy tool indices. Recreate original KayKit source transforms.
    kay=ROOT/'third_party/kaykit/source'
    kay_manifest=json.loads((kay/'source-manifest.json').read_text())
    for entry in kay_manifest['files']:
        if entry['path'].startswith(('tools/','animations/','adventurers/'))and digest(safe_child(kay,entry['path']).read_bytes())!=entry['sha256']:raise ValueError('KayKit SHA256 mismatch: '+entry['path'])
    checks=[];ual1=Asset.load(find(source,'UAL1_Standard.glb'));skills=Asset.load(kay/'animations/Rig_Medium_Tools.glb')
    checks.append(motion(d,canonical,ual1,'Idle','Idle_Loop'))
    reference=sample(Asset(d.doc,[d.binary]),d.doc['animations'][0],0)
    finger_grip={name:np.linalg.inv(reference[d.doc['nodes'][parents[node]]['name']])@reference[name]
                 for name,node in zip(names,d.doc['skins'][0]['joints']) if name.startswith(FINGER_PREFIXES)}
    grip=anatomical_grip(reference);hand=tw[tm['hand_r']]
    held=character_gear.tools(names)
    def tool(label):
        place=hand@grip;held[label].move(place)
        if label=='BowDrawn':held[label].string=[place[:3,:3]@np.asarray(t)+place[:3,3] for t in held[label].tips];character_gear.nock(held[label],names,tw)
        add('Tool'+label,held[label].geometry(),gear(),slot='weapon',role='gear')
    for label in ('Axe','Pickaxe','Sword','Hammer'):tool(label)
    for sex,base,path,g,mi,body in heads:
        look=('male','female')[body]
        if body:add('FemaleHead',g,drawn(look+'_skin','skin'),body,role='skin')
        for label,part,role in [('Eyes','eyes','eyes'),('Brows','brows','hair')]:add(sex+label,anime_heads.head_part(body,part,names,tw),drawn(look+'_'+part,role),body,role=role)
    female_skin_splits=[]
    for body,sex in enumerate(['Male','Female']):
        for outfit in ['Peasant','Ranger']:
            path=find(source,sex+'_'+outfit+'.gltf');a=Asset.load(path)
            for mesh in a.doc['meshes']:
                token=mesh['name'].removeprefix(sex+'_').replace('Body_Belt_1.001','Body_Belt_2')
                slot='head'if 'Head'in token else 'feet'if 'Feet'in token else 'legs'if 'Legs'in token else 'hands'if 'Bracer'in token else 'body'
                for pi,p in enumerate(mesh['primitives']):
                    original=a.doc['materials'][p['material']]['name'];role='skin'if 'Regular'in original else 'clothing';g=anime_heads.slim(geometry(a,p,canonical),body,names,tw)
                    name=sex+token.replace('_','')+('Skin'if role=='skin'else '')
                    # Female Peasant export wrongly combines skin and sleeve into one
                    # material. Match original bare-arm vertices to the base mesh,
                    # split only matching triangles, and restore their original UVs.
                    if sex=='Female'and outfit=='Peasant'and 'Arms'in token:
                        bp=base_f.doc['meshes'][2]['primitives'][0];bg=anime_heads.slim(geometry(base_f,bp,canonical),body,names,tw);ref=np.asarray(bg['POSITION']);pos=np.asarray(g['POSITION']);nearest=[];dist=[]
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
        for value,style in enumerate(anime_heads.STYLES):add(sex+'Hair'+str(value),anime_heads.hair_part(value,body,names,tw),drawn(anime_heads.SHEET.get(style,style),'hair'),body,hair=value,role='hair')
        path=next(p for p in source.rglob('Hair_Beard.gltf')if 'Rigged to Head Bone'in str(p));a=Asset.load(path);p=a.doc['meshes'][0]['primitives'][0];add(sex+'Beard',geometry(a,p,canonical),material(a,path,p['material'],'hair'),body,role='hair')
    grips={'r':grip,'l':anatomical_grip(reference,'l')}
    for label,a,original in [('Walk',ual1,'Walk_Loop'),('Run',ual1,'Jog_Fwd_Loop'),('Chop',None,''),('Mine',None,''),('Attack',ual1,'Sword_Attack'),('Hit',ual1,'Hit_Chest'),('Work',skills,'Working_A'),('Hammer',None,''),('Death',ual1,'Death01')]:
        checks.append(authored(d,canonical,label,grips,finger_grip) if a is None else motion(d,canonical,a,label,original,finger_grip if label=='Work' else None))
    d.doc['meshes']=[{'name':MODEL,'primitives':primitives}]
    # Append after the existing ten clips.
    # Punch_Cross supplies its own finger animation; no Idle grasp fallback.
    checks.append(motion(d,canonical,ual1,'UnarmedAttack','Punch_Cross'))
    for label in ('Fish','Shoot','Kindle'):checks.append(authored(d,canonical,label,grips,finger_grip))
    for label in ('Mace','Dagger','Rod','Bow','BowDrawn'):tool(label)
    for body,sex in enumerate(['Male','Female']):
        feet='RangerFeetBoots'if body==0 else 'RangerFeet'
        fit={key:garments[sex+n] for key,n in {'body':'PeasantBody','rangerbody':'RangerBody','legs':'PeasantLegs','feet':'PeasantFeet','rangerlegs':'RangerLegs','rangerfeet':feet,'arms':'PeasantArms','rangerarms':'RangerArms','bracer':'RangerArmsBracer','skin':'PeasantArmsSkin'}.items()}
        for slot,g in character_gear.plate(body,names,tw,fit).items():add(sex+'Plate'+slot.title(),g,gear(),body,slot,'Plate',role='gear')
        # Under a breastplate only the collar, armholes and hem of the shirt can show; the rest would pierce it.
        shirt=garments[sex+'PeasantBody'];pos=np.asarray(shirt['POSITION']);tri=np.asarray(shirt['indices']).reshape(-1,3)
        covered=(pos[:,1]>.975)&(pos[:,1]<1.475)&~((np.abs(pos[:,0])>.135)&(pos[:,1]>1.34))
        add(sex+'PlateShirt',subset(shirt,~covered[tri].all(axis=1)),next(p['material'] for p in parts if p['name']==sex+'PeasantBody'),body,'body','Plate',role='clothing')
        add(sex+'LeatherGloves',character_gear.gloves(names,tw,fit['skin']),gear(),body,'hands','Leather',role='gear')
    add('Shield',character_gear.shield(names,tw),gear(),None,'offhand','Plate',role='gear');add('Ward',character_gear.charm(names),gear(),None,'trinket','Plate',role='gear')
    node=len(d.doc['nodes']);d.doc['nodes'].append({'name':MODEL,'mesh':0,'skin':0});d.doc['nodes'][d.doc['scenes'][0]['nodes'][0]].setdefault('children',[]).append(node)
    d.write(out/(MODEL+'.gltf'))
    # Source colorways are separate textures, so the client can switch without
    # tinting skin or requiring per-outfit material shaders.
    colorways={}
    for outfit,alternate in [('Peasant','T_Peasant_2_BaseColor.png'),('Ranger','T_Ranger_3_BaseColor.png')]:
        colorways[outfit]=[texture(find(source,'T_'+outfit+'_BaseColor.png'))[1],texture(find(source,alternate))[1]]
    cloth=np.asarray(Image.open(out/colorways['Ranger'][0]).convert('RGB'),float);gray=cloth@[.2126,.7152,.0722]
    for hide,dye in (('Hound',[1.05,.88,.82]),('Boar',[.92,.58,.50])):
        target='G_'+hide.lower()+'_clothes.png';Image.fromarray(np.clip((cloth*.12+gray[:,:,None]*.88)*dye,0,255).astype('uint8')).save(out/target,optimize=True);colorways[hide]=[target]*2
    for prefab,sex,outfit in [('TravellerAnimated','Male','Peasant'),('GuideAnimated','Female','Peasant')]:
        lines=['[scene]','version = 16',"kind = '3d'","features = ['meshes_3d','lighting_3d']",'','[[entities]]',f"name = '{prefab}'",'position = [0,0,0]','']
        for part in parts:
            role=part['colorRole'];color=SKIN_COLORS[1]if role=='skin'else HAIR_COLORS[0]if role=='hair'else [1,1,1,1]
            visible=(part['bodyType']==(0 if sex=='Male'else 1)and ((part['slot']is None and part['hair']is None and not part['name'].endswith('Beard'))or part['outfit']=='Peasant'or part['hair']==0))
            part.setdefault('defaultVisible',{})[prefab]=bool(visible)
            lines+=['[[entities]]',f"name = '{part['name']}'",'parent = 0',f'position = [0,{.003967255353927612*scale:.9f},0]',f'scale = [{scale:.9f},{scale:.9f},{scale:.9f}]','mesh_renderer = true','[entities.mesh]',"kind = 'model'",f"path = 'project://assets/vendor/quaternius/{MODEL}.gltf'",f"index = {part['index']}",'[entities.material]',f'base_color = {color}',f"albedo = 'project://assets/vendor/quaternius/{part['albedo']}'",*(['alpha_mask = true','alpha_cutoff = 0.5'] if part['albedo'].startswith('A_') and role!='skin' else []),'roughness = 0.88','metallic = 0','receive_shadows = true',*cel(role),'[entities.skinned]','clip = 0','looping = true','speed = 1.0','time = 0.0','']
        (project/'assets/prefabs').mkdir(parents=True,exist_ok=True);(project/'assets/prefabs'/(prefab+'.prefab.toml')).write_text('\n'.join(lines),encoding='utf8')
    for path in source.rglob('*.txt'):
        if 'License'in path.name:
            target=out/'licenses'/(path.parts[len(source.parts)]+'-'+path.name);target.parent.mkdir(parents=True,exist_ok=True);target.write_bytes(path.read_bytes())
    for group in ['tools','animations','adventurers']:(out/'licenses'/('kaykit-'+group+'-License.txt')).write_bytes((kay/group/'License.txt').read_bytes())
    (out/'CREDITS.txt').write_text('Adult models, textures and UAL motion: Quaternius, CC0-1.0. Tools and Pickaxing/Working_A/Hammering: Kay Lousberg / KayKit, CC0-1.0. Adapted offline with rest-aware retargeting; originals outside assets in third_party.\n')
    bind_error=max(float(np.max(np.abs(w@np.linalg.inv(w)-np.eye(4))))for w in tw)
    avatar=Asset.load(out/(MODEL+'.gltf'))
    collar_overlaps=[]
    for sex,head in [('Male','Model'),('Female','FemaleHead')]:
        def positions(name):
            part=next(p for p in parts if p['name']==name)
            return np.asarray(avatar.read(avatar.doc['meshes'][0]['primitives'][part['index']]['attributes']['POSITION']))
        collar_overlaps.append(float((positions(sex+'PeasantBody')[:,1].max()-positions(head)[:,1].min())*scale))
    report={'schemaVersion':1,'model':MODEL+'.gltf','license':'CC0-1.0','joints':65,'heightMetres':1.75,'prefabScale':scale,'headCollarOverlapMetres':min(collar_overlaps),'maxBindIdentityError':bind_error,'parts':parts,'clips':[c['name'] for c in d.doc['animations']],'motionChecks':checks,'skinColors':SKIN_COLORS,'hairColors':HAIR_COLORS,'colorways':colorways,'gearSheets':sheets,'femaleSkinSplits':female_skin_splits,'sourceManifestSha256':digest((source/'source-manifest.json').read_bytes()),'kaykitManifestSha256':digest((kay/'source-manifest.json').read_bytes()),'outputs':[]}
    report['footContacts']=foot_contacts(avatar,parts)
    report['handGrip']={'joint':'hand_r','referenceClip':'Idle','toolShaftAxis':'+Y','toolEdgeAxis':'-X','localTransform':flat(grip),'missingFingerSource':'Idle_Loop'}
    for path in sorted(out.rglob('*')):
        if path.is_file()and path.name!='import-manifest.json' and path.suffix not in ('.mesh','.skel','.animset','.material'):report['outputs'].append({'path':path.relative_to(project).as_posix(),'sha256':digest(path.read_bytes()),'bytes':path.stat().st_size})
    write_json(out/'import-manifest.json',report);return report

if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__);p.add_argument('--staging',type=Path,default=ROOT/'third_party/quaternius/source');p.add_argument('--output',type=Path,default=ROOT/'game');a=p.parse_args();r=import_assets(a.staging.resolve(),a.output.resolve());print(json.dumps({'parts':len(r['parts']),'clips':r['clips'],'motion':r['motionChecks'],'femaleSkinSplits':r['femaleSkinSplits'],'bytes':sum(x['bytes']for x in r['outputs'])},indent=2))
