"""Render reviewed 256px inventory icons from existing licensed game geometry.

Authoring-only: run with Python 3.13 and the installed offline bpy module.
Runtime imports copy the reviewed PNG derivatives and never need Blender.
"""
from __future__ import annotations
import argparse
import hashlib
import json
from pathlib import Path

ROOT=Path(__file__).resolve().parents[1]
ARMOR={
 'ranger_hood':['MaleRangerHeadHood'],
 'ranger_body':['MaleRangerBody','MaleRangerBodyBelt1','MaleRangerBodyBelt2','MaleRangerAccPauldron'],
 'ranger_legs':['MaleRangerLegs'],
 'ranger_boots':['MaleRangerFeetBoots'],
}
NAMES=tuple(ARMOR)

def digest(path):return hashlib.sha256(Path(path).read_bytes()).hexdigest()

def proof_sheet(before,after,destination):
 from PIL import Image,ImageDraw
 sheet=Image.new('RGB',(1080,690),'#242a2b');draw=ImageDraw.Draw(sheet)
 for index,name in enumerate(NAMES):
  x=index%3*360;y=index//3*230;draw.text((x+12,y+8),name,fill='#eee9df')
  for column,folder in enumerate((Path(before),Path(after))):
   with Image.open(folder/(name+'.png')) as image:
    icon=image.convert('RGBA').resize((128,128),Image.Resampling.LANCZOS);sheet.paste(icon,(x+12+column*150,y+34),icon)
   draw.text((x+12+column*150,y+169),'before' if column==0 else 'after',fill='#d5b77c')
  with Image.open(Path(after)/(name+'.png')) as image:
   icon=image.convert('RGBA').resize((40,40),Image.Resampling.LANCZOS);sheet.paste(icon,(x+298,y+183),icon)
 sheet.save(destination)

def render_all(destination):
 import bpy
 from mathutils import Vector
 from import_kaykit import Asset
 destination=Path(destination);destination.mkdir(parents=True,exist_ok=True)
 vendor=ROOT/'game/assets/vendor/quaternius';avatar=Asset.load(vendor/'OathmereAdultModular.gltf')
 parts=json.loads((vendor/'import-manifest.json').read_text())['parts']
 source_paths={vendor/'OathmereAdultModular.gltf',vendor/'OathmereAdultModular.bin',vendor/'licenses/outfits-License_Standard.txt'}
 def material(name,color,metal=0,texture=None):
  value=bpy.data.materials.new(name);value.use_nodes=True;shader=value.node_tree.nodes.get('Principled BSDF');shader.inputs['Base Color'].default_value=color;shader.inputs['Roughness'].default_value=.48 if metal else .72;shader.inputs['Metallic'].default_value=metal
  if texture:
   source_paths.add(texture);image=value.node_tree.nodes.new('ShaderNodeTexImage');image.image=bpy.data.images.load(str(texture),check_existing=True);value.node_tree.links.new(image.outputs['Color'],shader.inputs['Base Color'])
  return value
 def mesh_object(name,positions,faces,materials,uvs=None):
  # glTF's Y-up coordinates become Blender's Z-up; front remains towards camera.
  data=bpy.data.meshes.new(name);data.from_pydata([(p[0],-p[2],p[1]) for p in positions],[],faces);data.update();obj=bpy.data.objects.new(name,data);bpy.context.scene.collection.objects.link(obj)
  for value in materials:data.materials.append(value)
  if uvs:
   layer=data.uv_layers.new()
   for polygon in data.polygons:
    for index in polygon.loop_indices:
     value=uvs[data.loops[index].vertex_index];layer.data[index].uv=(value[0],1-value[1])
  return obj
 def gltf_object(asset,path,primitive,name):
  attrs=primitive['attributes'];positions=asset.read(attrs['POSITION']);indices=[v[0] for v in asset.read(primitive['indices'])];faces=[indices[i:i+3] for i in range(0,len(indices),3)]
  original=asset.doc['materials'][primitive.get('material',0)].get('pbrMetallicRoughness',{});texture=None
  if 'baseColorTexture' in original:
   index=asset.doc['textures'][original['baseColorTexture']['index']]['source'];texture=(path.parent/asset.doc['images'][index]['uri']).resolve()
  value=material(name,original.get('baseColorFactor',[1,1,1,1]),texture=texture)
  return mesh_object(name,positions,faces,[value],asset.read(attrs['TEXCOORD_0']))
 results=[]
 for name in NAMES:
  bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
  scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.device='CPU';scene.cycles.samples=48;scene.cycles.use_denoising=True;scene.render.film_transparent=True;scene.render.use_freestyle=False
  scene.render.resolution_x=512;scene.render.resolution_y=512;scene.render.resolution_percentage=100;scene.render.image_settings.file_format='PNG';scene.render.image_settings.color_mode='RGBA'
  scene.world.use_nodes=True;scene.world.node_tree.nodes['Background'].inputs['Color'].default_value=(.55,.53,.49,1);scene.world.node_tree.nodes['Background'].inputs['Strength'].default_value=.7;scene.view_settings.view_transform='AgX';scene.view_settings.exposure=.7;objects=[]
  for part in parts:
   if part['name'] in ARMOR[name]:objects.append(gltf_object(avatar,vendor/'OathmereAdultModular.gltf',avatar.doc['meshes'][0]['primitives'][part['index']],part['name']))
  bpy.context.view_layer.update()
  corners=[obj.matrix_world@v.co for obj in objects for v in obj.data.vertices]
  low=Vector(tuple(min(p[i] for p in corners) for i in range(3)));high=Vector(tuple(max(p[i] for p in corners) for i in range(3)));center=(low+high)/2;span=max(high-low)
  camera_data=bpy.data.cameras.new('IconCamera');camera=bpy.data.objects.new('IconCamera',camera_data);scene.collection.objects.link(camera)
  direction=Vector((2,-8,3));camera.location=center+direction.normalized()*span*5;camera.rotation_euler=(center-camera.location).to_track_quat('-Z','Y').to_euler();camera_data.type='ORTHO'
  right=camera.rotation_euler.to_matrix()@Vector((1,0,0));up=camera.rotation_euler.to_matrix()@Vector((0,1,0));projected=[(right.dot(p-center),up.dot(p-center)) for p in corners]
  camera_data.ortho_scale=max(max(p[i] for p in projected)-min(p[i] for p in projected) for i in (0,1))/.82;scene.camera=camera
  for label,offset,power,size in [('Key',(-3,-4,6),180,3),('Fill',(4,-1,2),55,4),('Rim',(1,4,4),90,3)]:
   data=bpy.data.lights.new(label,'AREA');data.energy=power*span*span;data.shape='DISK';data.size=size*span;light=bpy.data.objects.new(label,data);scene.collection.objects.link(light);light.location=center+Vector(offset)*span;light.rotation_euler=(center-light.location).to_track_quat('-Z','Y').to_euler()
  path=destination/(name+'.png');scene.render.filepath=str(path);bpy.ops.render.render(write_still=True)
  from PIL import Image
  with Image.open(path) as rendered:
   # Premultiplied resampling keeps transparent edges clean on dark slate.
   rendered.convert('RGBa').resize((256,256),Image.Resampling.LANCZOS).convert('RGBA').save(path,optimize=True)
  results.append(dict(name=name,path=path.name,sha256=digest(path),width=256,height=256))
 preserved=[dict(path=p.relative_to(ROOT).as_posix(),sha256=digest(p)) for p in sorted((ROOT/'game/assets/ui/items').glob('*.png')) if p.stem not in NAMES]
 receipt=dict(schemaVersion=1,renderer='Blender '+bpy.app.version_string+' Cycles CPU, 48 samples, orthographic 512 -> premultiplied 256 RGBA',toolSha256=digest(__file__),sources=[dict(path=p.relative_to(ROOT).as_posix(),sha256=digest(p)) for p in sorted(source_paths)],outputs=results,preservedIcons=preserved)
 (destination/'provenance.json').write_text(json.dumps(receipt,indent=2)+'\n',encoding='utf-8')
 return receipt

if __name__=='__main__':
 parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--output',type=Path,required=True);parser.add_argument('--proof-before',type=Path);parser.add_argument('--proof-only',action='store_true');args=parser.parse_args()
 if not args.proof_only:render_all(args.output.resolve())
 if args.proof_before:proof_sheet(args.proof_before,args.output,args.output/'before-after.png')
