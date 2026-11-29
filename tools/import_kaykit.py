"""Reproduce the curated CC0 KayKit assets offline, preserving original geometry/motion.

--staging accepts the reviewed online staging directory for the first import, or
the checked-in third_party/kaykit/source directory for later reproducible imports.
--output is an Oathmere project directory (containing assets/). No network access.
"""
from __future__ import annotations
import argparse
import copy
import hashlib
import itertools
import json
import math
from pathlib import Path
import struct

ROOT = Path(__file__).resolve().parents[1]
CLIPS = [('Idle','Idle'),('Walk','Walking_A'),('Run','Running_A'),('Chop','Chopping'),('Mine','Pickaxing'),('Attack','1H_Melee_Attack_Chop'),('Hit','Hit_A'),('Work','Working_A'),('Hammer','Hammering'),('Death','Death_A')]
IDENTITY = [float(i % 5 == 0) for i in range(16)]

def digest(data):
    return hashlib.sha256(data).hexdigest()

def write_json(path, value):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(value, indent=2, ensure_ascii=True)+'\n', encoding='utf-8')

def safe_child(root, relative):
    target = (root / relative).resolve()
    if not target.is_relative_to(root.resolve()) or Path(relative).is_absolute():
        raise ValueError('Source path leaves curated root')
    return target

class Asset:
    def __init__(self, doc, buffers):
        self.doc, self.buffers = doc, buffers

    @classmethod
    def load(cls, path):
        data = path.read_bytes()
        if len(data) > 20*1024*1024:
            raise ValueError('Oversized source asset')
        if path.suffix == '.glb':
            magic,version,size = struct.unpack_from('<III',data)
            if magic != 0x46546c67 or version != 2 or size != len(data):
                raise ValueError('Invalid GLB header')
            offset,doc,binary = 12,None,None
            while offset < len(data):
                length,kind = struct.unpack_from('<II',data,offset)
                chunk = data[offset+8:offset+8+length]
                if len(chunk) != length:
                    raise ValueError('Truncated GLB chunk')
                if kind == 0x4e4f534a:
                    doc = json.loads(chunk)
                elif kind == 0x004e4942:
                    binary = chunk
                offset += 8+length
            return cls(doc,[binary])
        doc = json.loads(data)
        return cls(doc,[safe_child(path.parent,b['uri']).read_bytes() for b in doc['buffers']])

    def read(self, index):
        a = self.doc['accessors'][index]
        if 'sparse' in a:
            raise ValueError('Sparse source accessors not supported')
        view = self.doc['bufferViews'][a['bufferView']]
        fmt,size = {5126:('f',4),5125:('I',4),5123:('H',2),5121:('B',1)}[a['componentType']]
        count = {'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4,'MAT4':16}[a['type']]
        offset = view.get('byteOffset',0)+a.get('byteOffset',0)
        stride = view.get('byteStride',count*size)
        if offset + max(0,a['count']-1)*stride + count*size > len(self.buffers[view['buffer']]):
            raise ValueError('Source accessor exceeds buffer')
        return [struct.unpack_from('<'+fmt*count,self.buffers[view['buffer']],offset+i*stride) for i in range(a['count'])]

def multiply(a,b):
    return [sum(a[k*4+r]*b[c*4+k] for k in range(4)) for c in range(4) for r in range(4)]

def matrix(node):
    if 'matrix' in node:
        return node['matrix']
    x,y,z,w = node.get('rotation',[0,0,0,1])
    value=[1-2*(y*y+z*z),2*(x*y+z*w),2*(x*z-y*w),0,2*(x*y-z*w),1-2*(x*x+z*z),2*(y*z+x*w),0,2*(x*z+y*w),2*(y*z-x*w),1-2*(x*x+y*y),0,*node.get('translation',[0,0,0]),1]
    for column,scale in enumerate(node.get('scale',[1,1,1])):
        for row in range(3):
            value[column*4+row] *= scale
    return value

def point(transform, value, direction=False):
    return tuple(sum(transform[k*4+r]*value[k] for k in range(3))+(0 if direction else transform[12+r]) for r in range(3))

def normalize(value):
    length=math.sqrt(sum(v*v for v in value))
    return tuple(v/length for v in value) if length else tuple(value)

def worlds(doc):
    result,parents={},{}
    def visit(index,parent):
        node=doc['nodes'][index];result[index]=multiply(parent,matrix(node))
        for child in node.get('children',[]):
            parents[child]=index
            visit(child,result[index])
    for root in doc['scenes'][doc.get('scene',0)]['nodes']:
        visit(root,IDENTITY)
    return result,parents

class Document:
    def __init__(self):
        self.doc={'asset':{'version':'2.0','generator':'Oathmere CC0 KayKit import adapter (original geometry and motion by Kay Lousberg)'},'scene':0,'scenes':[],'nodes':[],'meshes':[],'skins':[],'animations':[],'materials':[],'textures':[],'images':[],'buffers':[],'bufferViews':[],'accessors':[]}
        self.binary=bytearray()

    def accessor(self, values, kind, component=5126, bounds=False):
        while len(self.binary)%4:
            self.binary.append(0)
        start=len(self.binary);fmt={5126:'f',5123:'H',5125:'I'}[component]
        for row in values:
            self.binary.extend(struct.pack('<'+fmt*len(row),*row))
        view=len(self.doc['bufferViews']);self.doc['bufferViews'].append({'buffer':0,'byteOffset':start,'byteLength':len(self.binary)-start})
        accessor={'bufferView':view,'componentType':component,'count':len(values),'type':kind}
        if bounds:
            accessor['min']=[min(row[i] for row in values) for i in range(len(values[0]))]
            accessor['max']=[max(row[i] for row in values) for i in range(len(values[0]))]
        self.doc['accessors'].append(accessor)
        return len(self.doc['accessors'])-1

    def primitive(self, geometry, material):
        attrs={}
        for key,kind,component in [('POSITION','VEC3',5126),('NORMAL','VEC3',5126),('TEXCOORD_0','VEC2',5126),('JOINTS_0','VEC4',5123),('WEIGHTS_0','VEC4',5126)]:
            attrs[key]=self.accessor(geometry[key],kind,component,key=='POSITION')
        return {'attributes':attrs,'indices':self.accessor([(i,) for i in geometry['indices']],'SCALAR',5125),'material':material}

    def write(self, path):
        self.doc['buffers']=[{'uri':path.stem+'.bin','byteLength':len(self.binary)}]
        path.parent.mkdir(parents=True,exist_ok=True)
        path.with_suffix('.bin').write_bytes(self.binary)
        path.write_text(json.dumps(self.doc,separators=(',',':'))+'\n',encoding='utf-8')

def empty_geometry():
    return {k:[] for k in ['POSITION','NORMAL','TEXCOORD_0','JOINTS_0','WEIGHTS_0','indices']}

def append_geometry(target,asset,primitive,transform=None,joint=None):
    attributes=primitive['attributes'];offset=len(target['POSITION'])
    positions=asset.read(attributes['POSITION']);normals=asset.read(attributes['NORMAL'])
    if transform is not None:
        positions=[point(transform,p) for p in positions]
        normals=[normalize(point(transform,n,True)) for n in normals]
    target['POSITION'].extend(positions);target['NORMAL'].extend(normals)
    target['TEXCOORD_0'].extend(asset.read(attributes['TEXCOORD_0']))
    target['JOINTS_0'].extend(asset.read(attributes['JOINTS_0']) if joint is None else [(joint,0,0,0)]*len(positions))
    target['WEIGHTS_0'].extend(asset.read(attributes['WEIGHTS_0']) if joint is None else [(1,0,0,0)]*len(positions))
    target['indices'].extend(offset+int(row[0]) for row in asset.read(primitive['indices']))

def stage_sources(staging,destination):
    manifest_path=staging/'source-manifest.json'
    if manifest_path.is_file():
        manifest=json.loads(manifest_path.read_text())
        sources=[(entry,safe_child(staging,entry['path']).read_bytes()) for entry in manifest['files']]
        if any(digest(data)!=entry['sha256'] for entry,data in sources):
            raise ValueError('Curated source SHA256 mismatch')
    else:
        sources=[];packs=[]
        def add(path,name,url,expected=None):
            data=path.read_bytes()
            if expected and digest(data)!=expected:
                raise ValueError('Reviewed staging SHA256 mismatch')
            sources.append(({'path':name,'url':url,'sha256':digest(data),'bytes':len(data)},data))
        for repo,group in [('KayKit-Character-Pack-Adventures-1.0','adventurers'),('KayKit-Medieval-Hexagon-Pack-1.0','environment')]:
            root=staging/repo;meta=json.loads((root/'source-manifest.json').read_text())
            packs.append({'name':repo,'source':meta['repo'],'commit':meta['commit'],'license':'CC0-1.0'})
            for entry in meta['files']:
                name=Path(entry['path']).name
                keep=group=='environment' and name.endswith(('.gltf','.bin','.png'))
                keep|=group=='adventurers' and name in ['Rogue.glb','Rogue_Hooded.glb','sword_1handed.gltf','sword_1handed.bin','knight_texture.png']
                keep|=entry['path']=='LICENSE.txt'
                if keep:
                    output=group+'/'+('License.txt' if entry['path']=='LICENSE.txt' else name)
                    if not any(e['path']==output for e,_ in sources):
                        add(root/entry['path'],output,entry['url'],entry['sha256'])
        for slug,group,folder,selected in [('kaykit-character-animations','animations','animations-free1.1',{'Rig_Medium_Tools.glb','License.txt'}),('rpg-tools-bits','tools','rpg-tools',{'axe.gltf','axe.bin','pickaxe.gltf','pickaxe.bin','hammer.gltf','hammer.bin','tools_bits_texture.png','License.txt'})]:
            meta=json.loads((staging/(slug+'-provenance.json')).read_text());packs.append(meta)
            for path in sorted((staging/folder).rglob('*')):
                if path.is_file() and path.name in selected:
                    add(path,group+'/'+path.name,meta['source']+'#upload-'+meta['uploadId'])
        manifest={'schemaVersion':1,'license':'CC0-1.0','packs':packs,'files':[e for e,_ in sorted(sources,key=lambda item:item[0]['path'])]}
    for entry,data in sources:
        path=safe_child(destination,entry['path']);path.parent.mkdir(parents=True,exist_ok=True);path.write_bytes(data)
    write_json(destination/'source-manifest.json',manifest)
    return manifest

def character(source,output,prefabs,name,source_name):
    runtime_name='KayKit'+name
    actor=Asset.load(source/'adventurers'/source_name);tools=Asset.load(source/'animations/Rig_Medium_Tools.glb')
    a=actor.doc;d=Document();d.doc['nodes']=copy.deepcopy(a['nodes']);d.doc['scenes']=copy.deepcopy(a['scenes'])
    for node in d.doc['nodes']:
        node.pop('mesh',None);node.pop('skin',None)
    skin=copy.deepcopy(a['skins'][0]);skin['inverseBindMatrices']=d.accessor(actor.read(skin['inverseBindMatrices']),'MAT4');d.doc['skins']=[skin]
    matrices,parents=worlds(a);joint_map={node:i for i,node in enumerate(skin['joints'])};names={node.get('name'):i for i,node in enumerate(a['nodes'])}
    body=empty_geometry()
    for index,node in enumerate(a['nodes']):
        if 'mesh' not in node or ('skin' not in node and 'Cape' not in node.get('name','')):
            continue
        joint=None;transform=None
        if 'skin' not in node:
            parent=parents[index]
            while parent not in joint_map:
                parent=parents[parent]
            joint=joint_map[parent];transform=matrices[index]
        for primitive in a['meshes'][node['mesh']]['primitives']:
            append_geometry(body,actor,primitive,transform,joint)
    # Embedded character atlas becomes a portable external PNG; original source is retained.
    image=a['images'][0];view=a['bufferViews'][image['bufferView']];texture_name=name+'_atlas.png'
    (output/texture_name).write_bytes(actor.buffers[view['buffer']][view.get('byteOffset',0):view.get('byteOffset',0)+view['byteLength']])
    atlas_names=[texture_name,'tools_bits_texture.png','knight_texture.png']
    for image_name in atlas_names[1:]:
        original=source/('tools' if image_name.startswith('tools_') else 'adventurers')/image_name
        (output/image_name).write_bytes(original.read_bytes())
    for image_name in atlas_names:
        index=len(d.doc['images']);d.doc['images'].append({'uri':image_name});d.doc['textures'].append({'source':index})
        material_name=runtime_name+['Atlas','ToolsAtlas','SwordAtlas'][index]
        d.doc['materials'].append({'name':material_name,'doubleSided':True,'pbrMetallicRoughness':{'baseColorTexture':{'index':index},'metallicFactor':0,'roughnessFactor':.65}})
    primitives=[d.primitive(body,0)]
    hand=names['handslot.r'];hand_joint=joint_map[hand]
    for tool,filename,scale,material in [('Axe','tools/axe.gltf',.65,1),('Pickaxe','tools/pickaxe.gltf',.5,1),('Sword','adventurers/sword_1handed.gltf',.5,2),('Hammer','tools/hammer.gltf',.65,1)]:
        asset=Asset.load(source/filename);geometry=empty_geometry();tool_matrix=multiply(matrices[hand],matrix({'scale':[scale]*3}))
        for mesh in asset.doc['meshes']:
            for primitive in mesh['primitives']:
                append_geometry(geometry,asset,primitive,tool_matrix,hand_joint)
        primitives.append(d.primitive(geometry,material))
    d.doc['meshes']=[{'name':name,'primitives':primitives}]
    mesh_node=len(d.doc['nodes']);d.doc['nodes'].append({'name':name,'mesh':0,'skin':0});d.doc['nodes'][d.doc['scenes'][0]['nodes'][0]].setdefault('children',[]).append(mesh_node)
    actor_clips={clip['name']:clip for clip in a['animations']};tool_clips={clip['name']:clip for clip in tools.doc['animations']}
    for label,original in CLIPS:
        asset=actor if original in actor_clips else tools;clip=(actor_clips if asset is actor else tool_clips)[original]
        new={'name':label,'channels':[],'samplers':[],'extras':{'sourceClip':original,'creator':'Kay Lousberg / KayKit','adaptation':'canonical name; normalized rotations; root/hips planar translation locked'}}
        for channel in clip['channels']:
            target=channel['target'];node=names[asset.doc['nodes'][target['node']]['name']];sampler=clip['samplers'][channel['sampler']]
            keys=asset.read(sampler['output']);kind=asset.doc['accessors'][sampler['output']]['type']
            if target['path']=='rotation':
                keys=[normalize(key) for key in keys]
            if target['path']=='translation' and a['nodes'][node].get('name') in ('root','hips'):
                keys=[(keys[0][0],value[1],keys[0][2]) for value in keys]
            new['samplers'].append({'input':d.accessor(asset.read(sampler['input']),'SCALAR',bounds=True),'output':d.accessor(keys,kind),'interpolation':sampler.get('interpolation','LINEAR')})
            new['channels'].append({'sampler':len(new['samplers'])-1,'target':{'node':node,'path':target['path']}})
        d.doc['animations'].append(new)
    d.write(output/(runtime_name+'.gltf'))
    height=max(p[1] for p in body['POSITION'])-min(p[1] for p in body['POSITION']);scale=1.8/height
    minimum=min(p[1] for p in body['POSITION']);lines=["[scene]","version = 16","kind = '3d'","features = ['meshes_3d','lighting_3d']","","[[entities]]",f"name = '{name}'","position = [0,0,0]",""]
    for i,child in enumerate(['Model','ToolAxe','ToolPickaxe','ToolSword','ToolHammer']):
        image=atlas_names[[0,1,1,2,1][i]]
        lines.extend(["[[entities]]",f"name = '{child}'","parent = 0",f"position = [0,{-minimum*scale:.9f},0]",f"scale = [{scale:.9f},{scale:.9f},{scale:.9f}]","mesh_renderer = true","[entities.mesh]","kind = 'model'",f"path = 'project://assets/vendor/kaykit/characters/{runtime_name}.gltf'",f"index = {i}","[entities.material]","base_color = [1,1,1,1]",f"albedo = 'project://assets/vendor/kaykit/characters/{image}'","roughness = 0.65","metallic = 0","receive_shadows = true","[entities.skinned]","clip = 0","looping = true","speed = 1.0","time = 0.0",""])
    prefabs.mkdir(parents=True,exist_ok=True);(prefabs/(name+'.prefab.toml')).write_text('\n'.join(lines),encoding='utf-8')
    return {'name':name,'runtimeModel':runtime_name+'.gltf','source':source_name,'sourceBodyHeight':height,'prefabScale':scale,'height':1.8,'bodyVertices':len(body['POSITION']),'joints':len(skin['joints']),'clips':[label for label,_ in CLIPS]}

def import_assets(staging,project):
    vendor=project/'assets/vendor/kaykit';source=project.parent/'third_party/kaykit/source'
    manifest=stage_sources(staging,source)
    models=vendor/'characters';models.mkdir(parents=True,exist_ok=True)
    characters=[character(source,models,project/'assets/prefabs',name,original) for name,original in [('TravellerAnimated','Rogue.glb'),('GuideAnimated','Rogue_Hooded.glb')]]
    environment=vendor/'environment';environment.mkdir(parents=True,exist_ok=True)
    bounds=[]
    for path in sorted((source/'environment').glob('*')):
        if path.suffix not in ('.gltf','.bin','.png'):
            continue
        if path.suffix=='.gltf':
            asset=Asset.load(path);matrices,_=worlds(asset.doc);points=[]
            # Material keys are package-global. Prefix each derived static model;
            # preserve the reviewed original file unchanged outside assets/.
            derived=copy.deepcopy(asset.doc)
            for index,material in enumerate(derived.get('materials',[])):
                material['name']='KayKit_'+path.stem+'_'+str(index)+'_'+material.get('name','Material')
            if path.stem in ('tree_single_A','tree_single_B'):
                if __package__:from .canopy_meshes import split_tree
                else:from canopy_meshes import split_tree
                partitioned,binary=split_tree(asset,path)
                partitioned['materials']=derived['materials'];derived=partitioned
                (environment/path.with_suffix('.bin').name).write_bytes(binary)
            (environment/path.name).write_text(json.dumps(derived,separators=(',',':'))+'\n',encoding='utf-8')
            for index,node in enumerate(asset.doc['nodes']):
                if 'mesh' not in node:
                    continue
                for primitive in asset.doc['meshes'][node['mesh']]['primitives']:
                    points.extend(point(matrices[index],p) for p in asset.read(primitive['attributes']['POSITION']))
            minimum=[min(p[i] for p in points) for i in range(3)];maximum=[max(p[i] for p in points) for i in range(3)]
            bounds.append({'model':path.name,'projectUri':'project://assets/vendor/kaykit/environment/'+path.name,'min':minimum,'max':maximum,'size':[maximum[i]-minimum[i] for i in range(3)]})
        else:
            (environment/path.name).write_bytes(path.read_bytes())
    for group in ('adventurers','animations','environment','tools'):
        target=vendor/'licenses'/(group+'-License.txt');target.parent.mkdir(parents=True,exist_ok=True)
        target.write_bytes((source/group/'License.txt').read_bytes())
    write_json(vendor/'provenance.json',manifest)
    (vendor/'CREDITS.txt').write_text('Models, textures and source animations: Kay Lousberg / KayKit. Licensed CC0-1.0.\nOathmere adaptation: merged skin primitives, tool binding, clip aliases and planar motion lock.\nOriginal reviewed sources: repository third_party/kaykit/source (outside the packable asset tree).\nSee provenance.json and licenses/ for pinned source identities and original creator notices.\n',encoding='utf-8')
    report={'license':'CC0-1.0','creator':'Kay Lousberg / KayKit','characters':characters,'environmentBounds':bounds,'sourceManifestSha256':digest((source/'source-manifest.json').read_bytes()),'outputs':[]}
    for path in sorted(vendor.rglob('*')):
        if path.is_file() and path!=vendor/'import-manifest.json' and path.suffix.lower() in ('.gltf','.bin','.png','.glb','.json','.txt'):
            report['outputs'].append({'path':path.relative_to(project).as_posix(),'sha256':digest(path.read_bytes()),'bytes':path.stat().st_size})
    for entry in characters:
        path=project/'assets/prefabs'/(entry['name']+'.prefab.toml')
        report['outputs'].append({'path':path.relative_to(project).as_posix(),'sha256':digest(path.read_bytes()),'bytes':path.stat().st_size})
    write_json(vendor/'import-manifest.json',report)
    return report

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--staging',type=Path,default=ROOT/'third_party/kaykit/source')
    parser.add_argument('--output',type=Path,default=ROOT/'game')
    args=parser.parse_args();report=import_assets(args.staging.resolve(),args.output.resolve())
    print(json.dumps({'characters':report['characters'],'environmentModels':len(report['environmentBounds'])},indent=2))

if __name__=='__main__':
    main()
