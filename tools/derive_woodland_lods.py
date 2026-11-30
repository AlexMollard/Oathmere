"""Derive reviewed static nature LODs with Blender 5.3; normal imports need no Blender.

Use a Python environment containing bpy==5.3.0. Inputs are the unmodified curated
glTF sources; generated files are reviewed and hash-pinned before runtime import.
"""
from pathlib import Path
import argparse
import hashlib
import json
import tempfile

MODELS=('Pine_1','Pine_5','CommonTree_2','TwistedTree_1')
RATIOS=((1,.70),(2,.45))


def derive(staging,output):
 import bpy
 import bmesh
 if bpy.app.version_string!='5.3.0':raise ValueError('Reviewed derivative tool requires Blender 5.3.0')
 staging=Path(staging).resolve();output=Path(output).resolve();output.mkdir(parents=True,exist_ok=True)
 records=[]
 for name in MODELS:
  source=staging/(name+'.gltf')
  original=json.loads(source.read_text())
  original_triangles=sum(original['accessors'][p['indices']]['count']//3 for mesh in original['meshes'] for p in mesh['primitives'])
  for level,ratio in RATIOS:
   bpy.ops.wm.read_factory_settings(use_empty=True)
   bpy.ops.import_scene.gltf(filepath=str(source))
   meshes=[obj for obj in bpy.context.selected_objects if obj.type=='MESH']
   if len(meshes)!=1:raise ValueError('Reviewed nature source must have one active mesh: '+name)
   # Separate semantic surfaces: retain every foliage card for crown opacity.
   bpy.context.view_layer.objects.active=meshes[0]
   bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT')
   bpy.ops.mesh.separate(type='MATERIAL');bpy.ops.object.mode_set(mode='OBJECT')
   pieces=[obj for obj in bpy.context.selected_objects if obj.type=='MESH']
   if len(pieces)!=2:raise ValueError('Expected two independent semantic surfaces')
   for piece in pieces:
    materials={piece.data.materials[p.material_index].name for p in piece.data.polygons}
    if len(materials)!=1:raise ValueError('Mixed semantic tree surface')
    if next(iter(materials)).startswith('Leaves_'):continue
    if not next(iter(materials)).startswith('Bark_'):raise ValueError('Unknown tree surface')
    # glTF splits coincident vertices at UV/normal seams. Collapse must see the
    # continuous bark surface, while UVs and AO remain on their face corners.
    mesh=bmesh.new();mesh.from_mesh(piece.data)
    bmesh.ops.remove_doubles(mesh,verts=list(mesh.verts),dist=1e-6)
    mesh.to_mesh(piece.data);mesh.free();piece.data.update()
    bpy.context.view_layer.objects.active=piece;piece.data.calc_loop_triangles()
    modifier=piece.modifiers.new('Reviewed static LOD','DECIMATE')
    modifier.ratio=ratio
    modifier.use_collapse_triangulate=True
    bpy.ops.object.modifier_apply(modifier=modifier.name)
   bpy.context.view_layer.objects.active=pieces[0];bpy.ops.object.join()
   target=output/(name+'_Lod'+str(level)+'.gltf')
   bpy.ops.export_scene.gltf(filepath=str(target),export_format='GLTF_SEPARATE',use_selection=True,
    export_apply=True,export_animations=False,export_materials='EXPORT',export_image_format='AUTO',export_tangents=True,
    # MATERIAL mode can synthesize white COLOR_0 despite shaded mesh corners.
    # Export the retained source AO explicitly, matching the original glTF.
    export_vertex_color='ACTIVE',export_all_vertex_colors=False)
   document=json.loads(target.read_text())
   triangles=sum(document['accessors'][p['indices']]['count']//3 for mesh in document['meshes'] for p in mesh['primitives'])
   materials=[m['name'] for m in document['materials']]
   if len(document['meshes'])!=1 or len(document['meshes'][0]['primitives'])!=2 or len(materials)!=2 or not 0<triangles<original_triangles:
    raise ValueError('Derivative lost semantic surfaces or failed to reduce geometry: '+name)
   records.append(dict(model=name,level=level,ratio=ratio,sourceTriangles=original_triangles,triangles=triangles,
    sourceSha256=hashlib.sha256(source.read_bytes()).hexdigest(),path=target.name,materials=materials))
 return records


def hashes(root):
 return {path.relative_to(root).as_posix():hashlib.sha256(path.read_bytes()).hexdigest() for path in sorted(root.rglob('*')) if path.is_file()}


def main():
 parser=argparse.ArgumentParser(description=__doc__)
 parser.add_argument('--staging',type=Path,required=True)
 parser.add_argument('--output',type=Path,required=True)
 parser.add_argument('--check-deterministic',action='store_true')
 args=parser.parse_args();records=derive(args.staging,args.output)
 if args.check_deterministic:
  with tempfile.TemporaryDirectory(prefix='oathmere-tree-lods-') as folder:
   comparison=Path(folder);second=derive(args.staging,comparison)
   if records!=second or hashes(args.output)!=hashes(comparison):raise ValueError('Nondeterministic tree derivatives')
 print(json.dumps(dict(tool='Blender 5.3.0',models=records,files=hashes(args.output)),indent=2))


if __name__=='__main__':main()
